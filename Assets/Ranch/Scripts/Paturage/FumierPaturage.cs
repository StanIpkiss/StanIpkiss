using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Ce que la sauvegarde garde d'un pâturage à fumier (Sauvegarde.PaturageSauve). « present » faux : une ancienne partie, rien à remettre.
    [System.Serializable]
    public class EtatFumier
    {
        [System.Serializable]
        public class Tas { public string quoi; public Vector3 position; public float angle, quantite, age; }   // (repère du pâturage)
        [System.Serializable]
        public class Bete { public int numero, jour; public float heure; }   // le jour de son dernier tas, l'heure du prochain

        public bool present;
        public List<Tas> tas = new List<Tas>();
        public List<Bete> betes = new List<Bete>();
        // par case de HerbePaturage : l'herbe, les repousses à venir, le dégoût, où on a épandu
        public float[] pousse, engrais, degout;
        public bool[] epandue, frais;
    }

    // LE FUMIER D'UN PÂTURAGE (prototype, 2026-12-16, Docs/Fumier.md). Posé sur un Paturage : sans ce composant, rien ne change.
    //  - ses bêtes font du fumier : des tas au sol, qu'on voit s'accumuler ;
    //  - trop de fumier pour la place : elles perdent de la santé (par à-coups, comme sans eau : Detresse) ; propre : elle remonte ;
    //  - ramassé à la fourche (Fourche, clic gauche), chargé dans la brouette, composté dans le bac (BacCompost) ou tel quel, épandu ici (clic gauche tenu en poussant la brouette) : l'herbe repousse
    //    là où il est tombé, même avec des bêtes dessus (HerbePaturage).
    [RequireComponent(typeof(Paturage), typeof(HerbePaturage))]
    public class FumierPaturage : MonoBehaviour
    {
        [SerializeField] Nourriture fumier;
        [SerializeField] TasFumier modeleTas;

        [Header("Les bêtes")]
        [Tooltip("UNE fois par jour, chaque bête fait un tas, le matin à partir de cette heure ; puis plus rien jusqu'au lendemain.")]
        [SerializeField, Range(0f, 23f)] float heureDesTas = 7f;
        [Tooltip("Elles ne le font pas toutes à la même seconde : étalé sur ces heures de jeu (1 h = 37 s réelles).")]
        [SerializeField, Range(0f, 6f)] float etaleSur = 1f;
        [Tooltip("Ce que fait une bête à chaque fois (unités ; la brouette en contient 80).")]
        [SerializeField, Min(1f)] float quantiteParTas = 10f;
        [Tooltip("Un tas grossit jusque-là quand une bête recommence à côté : moins de tas, plus gros.")]
        [SerializeField, Min(1f)] float quantiteMaxTas = 20f;
        [SerializeField, Min(0f)] float rayonMemeTas = 1.5f;

        [Header("La santé")]
        [Tooltip("Ce que le pâturage supporte : un tas de 10 pour ce nombre de m². Au-delà, les bêtes perdent de la santé.")]
        [SerializeField, Min(1f)] float m2ParTas = 40f;
        [Tooltip("Santé perdue à chaque fois.")]
        [SerializeField, Min(0f)] float perteSante = 5f;
        [Tooltip("Secondes entre deux pertes : juste au-dessus de la limite, puis au double de la limite et plus.")]
        [SerializeField, Min(1f)] float secondesPerteSale = 90f;
        [SerializeField, Min(1f)] float secondesPerteTresSale = 35f;
        [Tooltip("Santé gagnée par minute dans un pâturage propre (moins de la moitié de la limite), si la bête n'a ni faim ni soif.")]
        [SerializeField, Min(0f)] float santeParMinutePropre = 3f;

        [Header("L'épandage")]
        [Tooltip("Herbe rendue par unité de fumier FRAIS (l'herbe va de 0 à 100).")]
        [SerializeField, Min(0f)] float herbeParUniteFrais = 1f;
        [Tooltip("Minutes pendant lesquelles les bêtes refusent de brouter là où on a épandu du fumier frais.")]
        [SerializeField, Min(0f)] float minutesDegout = 5f;
        [Tooltip("Herbe rendue par unité de COMPOST.")]
        [SerializeField, Min(0f)] float herbeParUnite = 3f;
        [Tooltip("Secondes pour vider une brouette de 80, si le sol a de la place pour tout prendre.")]
        [SerializeField, Min(0.5f)] float secondesPourVider = 10f;

        class Suivi { public int jour; public float heure, gene; }   // jour : celui de son dernier tas

        static readonly List<FumierPaturage> tous = new List<FumierPaturage>();
        readonly Dictionary<Bovin, Suivi> suivis = new Dictionary<Bovin, Suivi>();
        readonly List<TasFumier> tas = new List<TasFumier>();
        readonly Dictionary<int, EtatFumier.Bete> relues = new Dictionary<int, EtatFumier.Bete>();   // (chargement : par numéro de bête)
        readonly List<(Transform motte, float debut, float taille)> mottes = new List<(Transform, float, float)>();
        float prochaineMotte;
        float prochainBruit;
        const float DureeMiette = 4f;

        public Paturage Paturage { get; private set; }
        public HerbePaturage Herbe { get; private set; }
        public float Limite => Paturage.Taille.x * Paturage.Taille.y / m2ParTas * 10f;
        public float Quantite { get { float q = 0f; foreach (var t in tas) if (t) q += t.Quantite; return q; } }
        public int NombreTas { get { tas.RemoveAll(t => !t); return tas.Count; } }
        // 0 : aucun fumier ; 1 : la limite ; au-delà, les bêtes en souffrent.
        public float Salete => Quantite / Mathf.Max(1f, Limite);
        public Nourriture Fumier => fumier;

        void Awake()
        {
            Paturage = GetComponent<Paturage>();
            Herbe = GetComponent<HerbePaturage>();
        }

        void OnEnable() => tous.Add(this);
        void OnDisable() => tous.Remove(this);

        void Update()
        {
            tas.RemoveAll(t => !t);
            float minutes = Paturage.DeltaMinutes;
            float salete = Salete;
            foreach (var bete in Bovin.Toutes)
            {
                if (!bete || !bete.AuJoueur || bete.Paturage != Paturage || !Paturage.Contient(bete.transform.position)) continue;
                if (!suivis.TryGetValue(bete, out var suivi))
                    suivis[bete] = suivi = new Suivi { jour = Temps.JourActuel, heure = heureDesTas + Random.value * etaleSur };   // (arrivée aujourd'hui : demain)
                if (relues.Count > 0 && relues.TryGetValue(bete.Numero, out var relue))
                {
                    suivi.jour = relue.jour;
                    suivi.heure = relue.heure;
                    relues.Remove(bete.Numero);
                }

                if (Temps.JourActuel < suivi.jour) suivi.jour = Temps.JourActuel;   // (une partie d'avant rechargée)
                if (Temps.JourActuel > suivi.jour && Temps.Horloge.Heure >= suivi.heure)
                {
                    suivi.jour = Temps.JourActuel;
                    suivi.heure = heureDesTas + Random.value * etaleSur;
                    // derrière elle
                    Salir(bete.transform.position - bete.transform.forward * 0.9f, quantiteParTas);
                }

                if (salete > 1f)
                {
                    suivi.gene += minutes * 60f / Mathf.Lerp(secondesPerteSale, secondesPerteTresSale, salete - 1f);
                    if (suivi.gene >= 1f)
                    {
                        suivi.gene = 0f;
                        bete.ChangerSante(-perteSante);
                    }
                }
                else
                {
                    suivi.gene = 0f;
                    if (salete < 0.5f && bete.Soif > 40f && bete.Faim > 40f) bete.ChangerSante(santeParMinutePropre * minutes);
                }
            }

            // les miettes épandues disparaissent vite dans l'herbe (2026-12-16 : grosses et longues, Benjamin les prenait pour des tas)
            for (int i = mottes.Count - 1; i >= 0; i--)
            {
                var (motte, debut, taille) = mottes[i];
                float reste = 1f - (Time.time - debut) / DureeMiette;
                if (motte && reste > 0f) { motte.localScale = new Vector3(taille, taille * 0.35f, taille) * Mathf.Sqrt(reste); continue; }
                if (motte) Destroy(motte.gameObject);
                mottes.RemoveAt(i);
            }
        }

        // Du fumier ici : le tas d'à côté grossit, sinon un nouveau.
        public void Salir(Vector3 position, float quantite, float age = 0f)
        {
            if (!modeleTas || !fumier) return;
            Vector3 demi = new Vector3(Paturage.Taille.x / 2f - 0.8f, 0f, Paturage.Taille.y / 2f - 0.8f);
            Vector3 local = transform.InverseTransformPoint(position);
            position = transform.TransformPoint(new Vector3(Mathf.Clamp(local.x, -demi.x, demi.x), 0f, Mathf.Clamp(local.z, -demi.z, demi.z)));
            position.y = TerrainJeu.Sol(position, transform.position.y) + 0.02f;
            foreach (var t in tas)
                if (t && t.Quantite + quantite <= quantiteMaxTas + 0.01f && (t.transform.position - position).sqrMagnitude < rayonMemeTas * rayonMemeTas)
                {
                    t.Grossir(quantite);
                    return;
                }
            var nouveau = Instantiate(modeleTas, position, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), transform);
            nouveau.Poser(this, fumier, quantite, age);
            tas.Add(nouveau);
            Herbe.AplatirSous(nouveau.transform);
        }

        // Jeté par terre à la fourche : du fumier dans un pâturage le salit, comme celui des bêtes ; ailleurs (ou du compost), un tas qu'on peut
        // reprendre et qui ne gêne personne.
        public static bool Jeter(Nourriture quoi, Vector3 ou, float quantite)
        {
            if (tous.Count == 0 || !quoi || quantite <= 0f) return false;
            var lieu = tous[0];
            foreach (var l in tous) if (l.Paturage.Contient(ou)) lieu = l;
            if (!lieu.modeleTas) return false;
            bool dedans = lieu.Paturage.Contient(ou);
            if (dedans && quoi.type == TypeNourriture.Fumier) { lieu.Salir(ou, quantite); return true; }
            var nouveau = Instantiate(lieu.modeleTas, ou, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), lieu.transform);
            nouveau.Poser(lieu, quoi, quantite, 0f);
            if (dedans) lieu.Herbe.AplatirSous(nouveau.transform);
            return true;
        }

        // ───── L'épandage : la brouette pleine de fumier, poussée dans le pâturage, clic gauche tenu (Interaction) ─────

        public static FumierPaturage PourEpandre(Mains mains)
        {
            var brouette = mains.Brouette;
            if (!brouette || brouette.Contenu.Vide || !brouette.Contenu.nourriture.PourLaTerre) return null;
            foreach (var lieu in tous)
                if (lieu.Paturage.Contient(brouette.transform.position) && lieu.Herbe.PeutEpandre(brouette.transform.position)) return lieu;
            return null;
        }

        public void Epandre(Brouette brouette, float secondes)
        {
            // le sol ne prend que ce qu'il peut : sur place, ça ralentit ; en avançant, ça coule
            float voulu = Mathf.Min(brouette.Contenu.quantite, 80f / secondesPourVider * secondes);
            bool frais = brouette.Contenu.nourriture.type == TypeNourriture.Fumier;
            float rendu = frais ? herbeParUniteFrais : herbeParUnite;
            float verse = rendu > 0f ? Herbe.Epandre(brouette.transform.position, voulu * rendu, frais ? minutesDegout : 0f, frais) / rendu : 0f;
            var couleur = brouette.Contenu.nourriture.CouleurDebug;
            brouette.Contenu.Retirer(verse);
            if (Time.time < prochaineMotte || verse <= 0f) return;
            prochaineMotte = Time.time + 0.08f;
            float taille = Random.Range(0.02f, 0.045f);
            Vector2 autour = Random.insideUnitCircle * 0.55f;
            Vector3 ou = brouette.transform.position + new Vector3(autour.x, 0f, autour.y);
            ou.y = TerrainJeu.Sol(ou, transform.position.y) + 0.02f;
            var motte = new GameObject("Motte de fumier").transform;
            motte.SetParent(transform, true);
            motte.SetPositionAndRotation(ou, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            motte.gameObject.AddComponent<MeshFilter>().sharedMesh = FormeFumier.Dome(mottes.Count);
            var visuel = motte.gameObject.AddComponent<MeshRenderer>();
            visuel.sharedMaterial = modeleTas.GetComponent<MeshRenderer>().sharedMaterial;
            var bloc = new MaterialPropertyBlock();
            bloc.SetColor("_BaseColor", couleur);
            visuel.SetPropertyBlock(bloc);
            motte.localScale = new Vector3(taille, taille * 0.35f, taille);
            mottes.Add((motte, Time.time, taille));
            if (Time.time >= prochainBruit)
            {
                prochainBruit = Time.time + 0.6f;
                AudioSource.PlayClipAtPoint(FormeFumier.Bruit, ou, 0.5f);
            }
        }

        // ───── La sauvegarde ─────

        public EtatFumier Sauver()
        {
            var etat = new EtatFumier { present = true };
            foreach (var t in TasFumier.Tous)   // (ceux jetés à côté du pâturage aussi)
                if (t && t.Lieu == this && t.Fumier && t.Quantite >= 0.5f)
                    etat.tas.Add(new EtatFumier.Tas
                    {
                        quoi = t.Fumier.name, position = transform.InverseTransformPoint(t.transform.position),
                        angle = t.transform.localEulerAngles.y, quantite = t.Quantite, age = t.Age,
                    });
            foreach (var (bete, suivi) in suivis)
                if (bete) etat.betes.Add(new EtatFumier.Bete { numero = bete.Numero, jour = suivi.jour, heure = suivi.heure });
            if (Herbe) Herbe.Sauver(etat);
            return etat;
        }

        // « nommee » : la fiche (fumier, compost) de ce nom. Après Paturage.RestaurerHerbe.
        public void Restaurer(EtatFumier etat, System.Func<string, Nourriture> nommee)
        {
            if (etat == null || !etat.present || !Paturage) return;
            foreach (var t in new List<TasFumier>(TasFumier.Tous)) if (t && t.Lieu == this) Destroy(t.gameObject);
            tas.Clear();
            suivis.Clear();
            relues.Clear();
            foreach (var b in etat.betes) relues[b.numero] = b;
            foreach (var s in etat.tas)
            {
                var quoi = nommee(s.quoi);
                if (!quoi || !modeleTas) continue;
                var t = Instantiate(modeleTas, transform.TransformPoint(s.position), Quaternion.identity, transform);
                t.transform.localRotation = Quaternion.Euler(0f, s.angle, 0f);
                t.Poser(this, quoi, s.quantite, s.age);
                bool dedans = Paturage.Contient(t.transform.position);
                if (dedans && quoi.type == TypeNourriture.Fumier) tas.Add(t);
                if (dedans) Herbe.AplatirSous(t.transform);
            }
            Herbe.Restaurer(etat);
        }

        // ───── L'essai ─────

        public void EssaiSalir(int nombre)
        {
            for (int i = 0; i < nombre; i++) Salir(Paturage.PointAleatoire(), quantiteParTas, Random.Range(0f, 4f));
        }

        public void EssaiNettoyer()
        {
            foreach (var t in tas) if (t) Destroy(t.gameObject);
            tas.Clear();
        }
    }
}
