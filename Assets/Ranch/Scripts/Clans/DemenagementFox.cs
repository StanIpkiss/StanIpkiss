using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Ranch
{
    // LE DÉMÉNAGEMENT d'un locataire des Fox (2026-11-28, Benjamin : mission d'immobilier, le point A ; essai : scène Essais/Demenagement) :
    // les affaires du locataire (cartons, meubles : ObjetTransportable) sont devant son ancien logement ; le joueur les porte à deux mains,
    // les range dans le coffre d'un véhicule (CoffreVehicule, le système de stock : 6 cases dans la benne du pick-up), conduit et les porte
    // DANS la nouvelle maison. Un objet compte quand il est posé, immobile, dans la PIÈCE (boîte `centre`/`taille`, repère de
    // cet objet ; gizmo vert). Tout dedans : la mission est faite.
    //  - Objectif « Déménager les affaires du locataire · 3 / 8 » ; sa destination sur la boussole : l'objet à aller chercher le plus
    //    proche (au sol hors de la maison), sinon la maison.
    //  - Journal Logs/Tests/demenagement.txt (éditeur) : chaque étape, où sont les affaires (au sol, portée, coffre, maison) quand ça change.
    public class DemenagementFox : MonoBehaviour
    {
        public enum Etat { Aucun, EnCours, Fini }

        [Header("La mission")]
        [Tooltip("Les affaires du locataire à déménager.")]
        [SerializeField] List<ObjetTransportable> affaires = new List<ObjetTransportable>();
        [Tooltip("Le centre de la pièce de la nouvelle maison (repère de cet objet).")]
        [SerializeField] Vector3 centre = Vector3.zero;
        [Tooltip("La taille de la pièce (m) : un objet posé dedans compte.")]
        [SerializeField] Vector3 taille = new Vector3(6f, 3f, 6f);
        [Tooltip("Coché : la mission commence toute seule au Play (la scène d'essai).")]
        [SerializeField] bool commencerSeule;

        [Header("La zone de dépôt (cadre au sol)")]
        [Tooltip("La couleur du cadre qui montre où déposer les affaires (comme les cernes jaunes des mini-jeux).")]
        [SerializeField] Color couleurZone = new Color(1f, 0.82f, 0.25f, 1f);
        [Tooltip("Épaisseur du trait (m).")]
        [SerializeField, Min(0.01f)] float epaisseurZone = 0.07f;
        [Tooltip("Retrait du cadre par rapport aux bords de la pièce (m), pour qu'il ne passe pas sous les murs.")]
        [SerializeField, Min(0f)] float retraitZone = 0.25f;
        [Tooltip("Opacité du cadre : au repos, et quand le joueur porte une affaire (il pulse doucement).")]
        [SerializeField, Range(0f, 1f)] float opaciteRepos = 0.35f, opacitePorte = 0.9f;

        [Header("État (lecture en Play)")]
        [SerializeField] Etat etat;
        [SerializeField] int dedans;

        // L'objectif : le sien (scène d'essai) ; celui de la mission du contrat des Fox sur la carte principale (Configurer).
        string cle = "demenagement_fox", texte = "Déménager les affaires du locataire";
        bool pourContrat;
        const string Journal = "Logs/Tests/demenagement.txt";

        // Posée par un contrat (Fox : le déménagement ; Reed : les caisses d'armes, les pièces de la casse ; 2026-11-29 : une livraison
        // réutilisable) : ses affaires, sa zone (repère de cet objet), l'objectif ; fait : « quandFini » (le service du contrat compte) ;
        // « enCours » faux : le contrat s'est arrêté, la livraison aussi.
        public void Configurer(List<ObjetTransportable> lesAffaires, Vector3 centreZone, Vector3 tailleZone, string cleObjectif, string texteObjectif,
            System.Action fini = null, System.Func<bool> contratEnCours = null)
        {
            affaires = new List<ObjetTransportable>(lesAffaires);
            centre = centreZone;
            taille = tailleZone;
            retraitZone = 0.1f;
            cle = cleObjectif;
            texte = texteObjectif;
            pourContrat = true;
            quandFini = fini ?? (() => ContratFox.ServiceReussi(GenreServiceFox.Demenagement));
            enCours = contratEnCours ?? (() => ContratFox.EnCours);
        }

        System.Action quandFini;
        System.Func<bool> enCours;

        static DemenagementFox instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() => instance = null;

        public static DemenagementFox Actuel => instance;
        public static bool Finie => instance && instance.etat == Etat.Fini;
        public static bool EnCours => instance && instance.etat == Etat.EnCours;
        public Etat EtatActuel => etat;
        public int Dedans => dedans;
        public int Total => affaires.Count;
        public IReadOnlyList<ObjetTransportable> Affaires => affaires;

        float prochainControle;

        // la dernière posée (le contrat en repose une au chargement : l'ancienne n'est détruite qu'à la fin de l'image)
        void Awake() => instance = this;
        void OnDestroy() { if (instance == this) instance = null; }

        void Start()
        {
            if (commencerSeule) Commencer();
        }

        // Où sont les affaires (au sol, portée, dans un coffre, dans la maison) : notée au journal quand ça change.
        string repartitionNotee;

        string Repartition()
        {
            int sol = 0, porte = 0, range = 0, maison = 0;
            foreach (var a in affaires)
            {
                if (!a) continue;
                if (DansLaMaison(a)) maison++;
                else if (a.EtatActuel == ObjetTransportable.Etat.Porte) porte++;
                else if (a.EtatActuel == ObjetTransportable.Etat.Range) range++;
                else sol++;
            }
            return $"au sol {sol}, portée {porte}, dans un coffre {range}, dans la maison {maison}";
        }

        public void Commencer()
        {
            if (etat != Etat.Aucun) return;
            etat = Etat.EnCours;
#if UNITY_EDITOR
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Journal));
                File.WriteAllText(Journal, $"Essai du déménagement — {System.DateTime.Now:yyyy-MM-dd HH:mm:ss}\n");
            }
            catch (System.Exception) { }
#endif
            affaires.RemoveAll(a => !a);
            CreerZone();
            dedans = Compter();
            Objectifs.Ajouter(cle, TexteObjectif());
            Noter($"mission commencée : {affaires.Count} affaire(s) ({Liste()}), {dedans} déjà dans la maison");
        }

        // Arrêtée sans être finie (l'essai du contrat marque son service fait) : plus d'objectif ni de zone.
        public void Arreter()
        {
            if (etat != Etat.EnCours) return;
            etat = Etat.Aucun;
            if (zone) zone.enabled = false;
            Noter("mission arrêtée (essai : service marqué fait)");
        }

        string TexteObjectif() => $"{texte} · {dedans} / {affaires.Count}";

        string Liste()
        {
            var noms = new List<string>();
            foreach (var a in affaires) noms.Add(a.Nom);
            return string.Join(", ", noms);
        }

        // ───── La zone de dépôt (2026-11-28, Benjamin : « faut la destination pour déposer les objets ») : un cadre jaune au sol de la
        // pièce, comme les cernes des mini-jeux (« l'endroit où le mettre est signalé ») ; plus net quand on porte une affaire ; retiré
        // quand la mission est faite. ─────
        LineRenderer zone;

        void CreerZone()
        {
            if (zone) return;
            var o = new GameObject("Zone de dépôt");
            o.transform.SetParent(transform, false);
            zone = o.AddComponent<LineRenderer>();
            zone.loop = true;
            zone.useWorldSpace = true;
            zone.positionCount = 4;
            zone.alignment = LineAlignment.View;
            zone.widthMultiplier = epaisseurZone;
            zone.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            zone.receiveShadows = false;
            zone.sharedMaterial = MateriauxPartages.Trait();
            // au ras du sol de la pièce (le plancher sous son centre, sinon le bas de la boîte)
            Vector3 c = transform.TransformPoint(centre);
            float sol = transform.TransformPoint(centre - Vector3.up * taille.y * 0.5f).y;
            if (Physics.Raycast(c, Vector3.down, out RaycastHit impact, taille.y, ~0, QueryTriggerInteraction.Ignore)) sol = impact.point.y;
            float hx = Mathf.Max(0.1f, taille.x * 0.5f - retraitZone), hz = Mathf.Max(0.1f, taille.z * 0.5f - retraitZone);
            Vector3 PointAuSol(float x, float z)
            {
                var p = transform.TransformPoint(centre + new Vector3(x, 0f, z));
                p.y = sol + 0.03f;
                return p;
            }
            zone.SetPosition(0, PointAuSol(-hx, -hz));
            zone.SetPosition(1, PointAuSol(hx, -hz));
            zone.SetPosition(2, PointAuSol(hx, hz));
            zone.SetPosition(3, PointAuSol(-hx, hz));
        }

        void AnimerZone()
        {
            if (!zone) return;
            zone.enabled = etat == Etat.EnCours;
            if (!zone.enabled) return;
            bool porte = Joueur.Actuel && Joueur.Actuel.TryGetComponent(out Mains mains) && mains.Porte && affaires.Contains(mains.Porte);
            float a = porte ? Mathf.Lerp(opaciteRepos, opacitePorte, 0.5f + 0.5f * Mathf.Sin(Time.time * 4f)) : opaciteRepos;
            var c = new Color(couleurZone.r, couleurZone.g, couleurZone.b, a);
            zone.startColor = zone.endColor = c;
        }

        void Update()
        {
            AnimerZone();
            if (etat != Etat.EnCours || Time.time < prochainControle) return;
            prochainControle = Time.time + 0.5f;
            // le contrat des Fox n'est plus en cours (raté à la date : sa croix est déjà mise) : la mission s'arrête
            if (pourContrat && enCours != null && !enCours())
            {
                etat = Etat.Aucun;
                if (zone) zone.enabled = false;
                Noter("mission arrêtée : le contrat n'est plus en cours");
                return;
            }
            string repartition = Repartition();
            if (repartition != repartitionNotee) { repartitionNotee = repartition; Noter(repartition); }
            int n = Compter();
            if (n != dedans)
            {
                Noter($"{n} / {affaires.Count} dans la maison");
                dedans = n;
                Objectifs.Ajouter(cle, TexteObjectif());
            }
            if (dedans >= affaires.Count && affaires.Count > 0)
            {
                etat = Etat.Fini;
                // le service du contrat compte (il coche l'objectif de la mission) ; sinon (essai) notre objectif se coche
                if (pourContrat && quandFini != null) quandFini();
                else Objectifs.Cocher(cle);
                Noter("MISSION FAITE : tout est dans la maison");
                return;
            }
            Objectifs.Placer(cle, Destination());
        }

        // Dans la pièce, posé et immobile.
        public bool DansLaMaison(ObjetTransportable a)
        {
            if (!a || !a.Immobile) return false;
            Vector3 local = transform.InverseTransformPoint(a.Bornes().center) - centre;
            return Mathf.Abs(local.x) <= taille.x * 0.5f && Mathf.Abs(local.y) <= taille.y * 0.5f && Mathf.Abs(local.z) <= taille.z * 0.5f;
        }

        int Compter()
        {
            int n = 0;
            foreach (var a in affaires) if (DansLaMaison(a)) n++;
            return n;
        }

        // Où aller : la ZONE DE DÉPÔT dès qu'une affaire est portée ou dans un coffre (on la livre) ; sinon l'affaire au sol hors de la
        // maison la plus proche du joueur (à aller chercher) ; sinon la zone.
        Transform Destination()
        {
            var cible = zone ? zone.transform : transform;
            foreach (var a in affaires)
                if (a && (a.EtatActuel == ObjetTransportable.Etat.Porte || a.EtatActuel == ObjetTransportable.Etat.Range)) return cible;
            var joueur = Joueur.Actuel;
            Vector3 ici = joueur ? joueur.transform.position : transform.position;
            Transform meilleur = null;
            float d2 = float.MaxValue;
            foreach (var a in affaires)
            {
                if (!a || a.EtatActuel != ObjetTransportable.Etat.AuSol || DansLaMaison(a)) continue;
                float d = (a.transform.position - ici).sqrMagnitude;
                if (d < d2) { d2 = d; meilleur = a.transform; }
            }
            return meilleur ? meilleur : cible;
        }

        void Noter(string quoi)
        {
            string ligne = $"[{Time.timeSinceLevelLoad:0.0} s] {quoi}";
            if (!quoi.StartsWith("(mesure)")) Debug.Log("Ranch : déménagement : " + ligne, this);
#if UNITY_EDITOR
            try { File.AppendAllText(Journal, ligne + "\n"); } catch (System.Exception) { }
#endif
        }

        void OnDrawGizmos()
        {
            // vert : la pièce de la nouvelle maison (un objet posé dedans compte)
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(0.2f, 0.9f, 0.3f, 0.8f);
            Gizmos.DrawWireCube(centre, taille);
        }
    }
}
