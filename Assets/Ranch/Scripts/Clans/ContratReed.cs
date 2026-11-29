using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Les services rendus aux Reed (sauvés en nombre : toujours ajouter à la fin).
    public enum ServiceReed { Voiture, Armes, Pieces }

    // LE CONTRAT DES REED (2026-11-29, Benjamin : « comme les Fox, un échange de services » ; Docs/VolReed.md) : le chef des Reed promet
    // d'effacer la dette envers les Hill contre 3 services, à faire en `joursContratClans` jours (3) :
    //  - ramener la voiture (VolReed : le pick-up posé devant une maison) ; livrer les caisses d'armes ; ramener les pièces de la casse
    //    (ces deux-là : leurs missions viennent ensuite ; en attendant, leur objectif est affiché, la fenêtre [F8] les marque faites) ;
    //  - LA DETTE EST EFFACÉE À LA FIN, quand les 3 sont faits (Dette.EffacerParReed) ; en attendant, les échéances des Hill continuent ;
    //  - UN SEUL CONTRAT À LA FOIS (avec celui des Fox : ContratsDesClans) ; on l'ANNULE chez le chef (Reed −`perteAnnulerContrat`, les
    //    services faits ne comptent plus) ;
    //  - la date passée : raté (Reed −`perteReedParServiceManque` par service manquant) ; la dette payée autrement avant : annulé sans perte ;
    //  - le statut : UN bilan à la fin (Reed +`gainReedParService` × faits, − les manqués s'il est raté), après la conversation en cours.
    // Posé tout seul dans les scènes de la dette.
    public class ContratReed : MonoBehaviour
    {
        // (sauvé en nombre : toujours ajouter à la fin)
        public enum Etat { Aucun, EnCours, Rempli, Rate, Annule }

        const string Prefixe = "contrat_reed_";
        // Les objectifs des services sans mission à eux (la voiture a les siens : VolReed)
        static readonly string[] Textes = { "Ramener la voiture aux Reed", "Livrer les caisses d'armes des Reed", "Ramener les pièces de la casse aux Reed" };

        static ContratReed instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() => instance = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Brancher() => PoseAutomatique.Abonner<ContratReed>("Contrat des Reed", scene =>
        {
            var r = ReglagesRanch.Charges;
            return r && r.scenesAvecDette != null && System.Array.IndexOf(r.scenesAvecDette, scene.name) >= 0;
        });

        [Header("État (lecture en Play)")]
        [SerializeField] Etat etat;
        [SerializeField] bool[] faits = new bool[3];
        [SerializeField] int jourLimite;

        Temps temps;
        static ReglagesRanch Reglages => ReglagesRanch.Charges;
        int Jour => temps ? temps.Jour : 1;

        // ───── Ce que le reste du jeu lit ─────

        public static Etat EtatActuel => instance ? instance.etat : Etat.Aucun;
        public static bool EnCours => EtatActuel == Etat.EnCours;
        public static int JourLimite => instance ? instance.jourLimite : 0;
        public static bool Fait(ServiceReed s) => instance && instance.faits[(int)s];
        public static int Faits { get { int n = 0; if (instance) foreach (bool f in instance.faits) if (f) n++; return n; } }
        public static int Restants => instance ? instance.faits.Length - Faits : 0;

        // Le chef peut proposer le contrat : une dette envers les Hill (ni payée, ni rachetée, ni effacée), et pas de contrat Reed en
        // cours (celui des Fox ne cache pas l'offre : il GRISE le choix, ContratsDesClans.Libre).
        public static bool PeutProposer => instance && instance.etat != Etat.EnCours && instance.etat != Etat.Rempli
                                           && Dette.Existe && !Dette.Finie && !Dette.Rachetee && !Dette.EffaceeParReed;
        public static bool PeutAccepter => PeutProposer && ContratsDesClans.Libre;

        // ───── Accepter (dialogue du chef : « Les Reed confient le vol d'une voiture ») ─────

        public static bool Accepter()
        {
            if (!PeutAccepter) return false;
            var r = Reglages;
            instance.etat = Etat.EnCours;
            instance.faits = new bool[3];
            instance.jourLimite = instance.Jour + (r ? Mathf.Max(1, r.joursContratClans) : 3) - 1;
            // la voiture : sa mission (ses objectifs à elle) ; les deux autres : leurs livraisons (objectif avec le compte)
            VolReed.Confier();
            Objectifs.Ajouter(Prefixe + (int)ServiceReed.Armes, Textes[(int)ServiceReed.Armes]);
            Objectifs.Ajouter(Prefixe + (int)ServiceReed.Pieces, Textes[(int)ServiceReed.Pieces]);
            instance.PoserLivraisons(null, null);
            Debug.Log($"Ranch : contrat des Reed accepté : 3 services avant la fin du jour {instance.jourLimite}.");
            return true;
        }

        // ───── Les livraisons (2026-11-29) : les CAISSES D'ARMES, posées devant le chef, à livrer à un acheteur devant une maison du
        // quartier au hasard ; les PIÈCES de la « Casse auto », à rapporter dans une zone près du chef. Les zones : là où rien ne gêne. ─────

        LivraisonClan armes, pieces;

        // Le repère du domaine des Reed : le chef, sinon l'objet « Domaine des Reed ».
        static Transform Domaine()
        {
            var chef = VolReed.Chef;
            if (chef) return chef;
            var d = GameObject.Find("Domaine des Reed");
            return d ? d.transform : null;
        }

        void PoserLivraisons(int[] sauveArmes, int[] sauvePieces)
        {
            var r = Reglages;
            var domaine = Domaine();
            if (!r || !domaine) { Debug.LogWarning("Ranch : contrat des Reed : pas de chef des Reed ni de « Domaine des Reed » dans la scène : pas de caisses ni de pièces."); return; }
            if (!faits[(int)ServiceReed.Armes] && !armes) armes = PoserArmes(r, domaine, sauveArmes);
            if (!faits[(int)ServiceReed.Pieces] && !pieces) pieces = PoserPieces(r, domaine, sauvePieces);
        }

        LivraisonClan PoserArmes(ReglagesRanch r, Transform domaine, int[] sauve)
        {
            if (r.caissesArmesReed == null || r.caissesArmesReed.Length == 0) { Debug.LogWarning("Ranch : contrat des Reed : pas de caisses d'armes (ReglagesRanch > Caisses Armes Reed ; lance une fois « TOUT LANCER : ramener la voiture aux Reed » pour créer les prefabs)."); return null; }
            // le départ : devant le chef, à sa droite
            ZonesLibres.Autour(domaine, new Vector2(5f, 3f), out var depart, out var tailleDepart);
            // l'arrivée : la pelouse libre d'une maison du quartier, au hasard ; l'acheteur devant sa porte
            var lots = QuartierResidentiel.Lots();
            Transform lot = null;
            Vector2 centre = default, taille = default;
            var ordre = new List<int>();
            for (int i = 0; i < lots.Count; i++) ordre.Add(i);
            for (int i = ordre.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); (ordre[i], ordre[j]) = (ordre[j], ordre[i]); }
            foreach (int i in ordre)
                if (ContratFox.ChercherZone(lots[i], out centre, out taille, null)) { lot = lots[i]; break; }
            if (!lot && lots.Count > 0) { lot = lots[0]; ContratFox.ChercherZone(lot, out centre, out taille, null); }
            Vector3 arrivee = lot ? QuartierResidentiel.AuSol(lot.TransformPoint(new Vector3(centre.x, 0f, centre.y)), lot.position.y) : domaine.position;
            Quaternion rot = lot ? lot.rotation : Quaternion.identity;
            Vector3 acheteur = lot ? QuartierResidentiel.DevantPorte(lot) : arrivee;
            Quaternion rotAcheteur = lot ? Quaternion.LookRotation(lot.forward, Vector3.up) : Quaternion.identity;
            return LivraisonClan.Creer("Caisses d'armes des Reed", r.caissesArmesReed, domaine, depart, tailleDepart, arrivee, rot, taille,
                r.acheteurArmesReed, acheteur, rotAcheteur, Prefixe + (int)ServiceReed.Armes, Textes[(int)ServiceReed.Armes],
                () => ServiceReussi(ServiceReed.Armes), () => EnCours, sauve);
        }

        LivraisonClan PoserPieces(ReglagesRanch r, Transform domaine, int[] sauve)
        {
            if (r.piecesCasseReed == null || r.piecesCasseReed.Length == 0) { Debug.LogWarning("Ranch : contrat des Reed : pas de pièces de la casse (ReglagesRanch > Pieces Casse Reed)."); return null; }
            var casse = GameObject.Find("Casse auto");
            if (!casse) { Debug.LogWarning("Ranch : contrat des Reed : pas de « Casse auto » dans la scène : pas de pièces."); return null; }
            ZonesLibres.Autour(casse.transform, Vector2.zero, out var depart, out var tailleDepart);
            // l'arrivée : près du chef, à sa gauche
            ZonesLibres.Autour(domaine, new Vector2(-5f, 3f), out var centre, out var taille);
            Vector3 arrivee = QuartierResidentiel.AuSol(domaine.TransformPoint(new Vector3(centre.x, 0f, centre.y)), domaine.position.y);
            return LivraisonClan.Creer("Pièces de la casse", r.piecesCasseReed, casse.transform, depart, tailleDepart, arrivee,
                Quaternion.Euler(0f, domaine.eulerAngles.y, 0f), taille, null, default, default,
                Prefixe + (int)ServiceReed.Pieces, Textes[(int)ServiceReed.Pieces], () => ServiceReussi(ServiceReed.Pieces), () => EnCours, sauve);
        }

        void RetirerLivraisons()
        {
            if (armes) armes.Retirer();
            if (pieces) pieces.Retirer();
            armes = pieces = null;
        }

        // Les lieux des livraisons (la fenêtre de debug y téléporte).
        public static Transform DepartArmes => instance && instance.armes ? instance.armes.Premier : null;
        public static Transform ZoneArmes => instance && instance.armes ? instance.armes.Zone : null;
        public static Transform DepartPieces => instance && instance.pieces ? instance.pieces.Premier : null;
        public static Transform ZonePieces => instance && instance.pieces ? instance.pieces.Zone : null;

        // Un service fait (la voiture prise par le chef, les caisses livrées, les pièces rapportées) : son objectif se coche ; les 3 : rempli.
        public static bool ServiceReussi(ServiceReed s)
        {
            if (!EnCours || instance.faits[(int)s]) return false;
            instance.faits[(int)s] = true;
            if (s != ServiceReed.Voiture) Objectifs.Cocher(Prefixe + (int)s);
            Debug.Log($"Ranch : contrat des Reed : service « {s} » fait ({Faits}/3).");
            if (Restants <= 0) instance.Remplir();
            return true;
        }

        // ───── Annuler (dialogue du chef) ─────

        public static bool Annuler() => instance && instance.Arreter(Etat.Annule, true);

        // Rempli : la dette est effacée, le bilan du statut.
        void Remplir()
        {
            etat = Etat.Rempli;
            Dette.EffacerParReed();
            Debug.Log("Ranch : contrat des Reed rempli : dette envers les Hill effacée.");
            StartCoroutine(Bilan(0, 0f));
        }

        // Arrête le contrat (annulé, raté, devenu sans objet) : objectifs retirés ou barrés, la voiture retirée.
        bool Arreter(Etat fin, bool coute)
        {
            if (etat != Etat.EnCours) return false;
            etat = fin;
            int manquants = Restants;
            for (int i = 1; i < faits.Length; i++)
            {
                if (faits[i]) continue;
                if (fin == Etat.Rate) Objectifs.Echouer(Prefixe + i, Textes[i]);
                else Objectifs.Retirer(Prefixe + i);
            }
            VolReed.Arreter(fin == Etat.Rate);
            RetirerLivraisons();
            var r = Reglages;
            if (fin == Etat.Annule && coute) StartCoroutine(Bilan(0, -(r ? r.perteAnnulerContrat : 10f), sansGains: true));
            else if (fin == Etat.Rate) StartCoroutine(Bilan(manquants, 0f));
            Debug.Log($"Ranch : contrat des Reed {(fin == Etat.Rate ? "raté" : "annulé")} ({Faits}/3 faits).");
            return true;
        }

        // Le statut chez les Reed, en une fois, après la conversation en cours (les barres se voient) : + gain × faits − perte × manqués
        // (+ « enPlus ») ; annulé : seulement la perte (les services faits ne comptent plus).
        IEnumerator Bilan(int manquants, float enPlus, bool sansGains = false)
        {
            var mains = FindAnyObjectByType<Mains>();
            for (float limite = Time.unscaledTime + 120f; mains && (mains.MenuOuvert || mains.Occupe) && Time.unscaledTime < limite;) yield return null;
            yield return new WaitForSecondsRealtime(0.5f);
            if (!mains) mains = FindAnyObjectByType<Mains>();
            if (!mains) yield break;
            var r = Reglages;
            // le gain : le total du contrat (pareil que les Fox), en part des services faits
            float gain = sansGains ? 0f : (r ? r.gainContratClans : 15f) * Faits / 3f;
            float reed = enPlus + gain - (r ? r.perteReedParServiceManque : 10f) * manquants;
            StatutSocial.Changer(mains, Clan.Reed, reed);
            Debug.Log($"Ranch : contrat des Reed : bilan Reed {reed:+0;-0}.");
        }

        // ───── Chaque image ─────

        void Awake()
        {
            if (instance && instance != this) { Destroy(this); return; }
            instance = this;
        }

        void OnDestroy() { if (instance == this) instance = null; }

        void Start() => temps = FindAnyObjectByType<Temps>();

        void Update()
        {
            if (etat != Etat.EnCours) return;
            // la dette réglée autrement (payée à la banque) : plus d'objet, annulé sans perte
            if (Dette.Finie && !Dette.EffaceeParReed) { Arreter(Etat.Annule, false); return; }
            if (Jour > jourLimite) Arreter(Etat.Rate, true);
        }

        // ───── Essai (fenêtre [F8], inspecteur de la mission) ─────

        // Tout recommencer : plus de contrat, objectifs retirés (sans statut).
        public static void EssaiRemettre()
        {
            if (!instance) return;
            for (int i = 1; i < 3; i++) Objectifs.Retirer(Prefixe + i);
            instance.RetirerLivraisons();
            instance.etat = Etat.Aucun;
            instance.faits = new bool[3];
        }

        public static bool EssaiFaire(ServiceReed s)
        {
            if (s == ServiceReed.Voiture && !Fait(ServiceReed.Voiture)) VolReed.EssaiTerminer();
            // une livraison marquée faite : ses objets retirés (sinon son compte réécrirait l'objectif coché)
            if (instance && s == ServiceReed.Armes && instance.armes) { instance.armes.Retirer(); instance.armes = null; }
            if (instance && s == ServiceReed.Pieces && instance.pieces) { instance.pieces.Retirer(); instance.pieces = null; }
            return ServiceReussi(s);
        }

        // ───── La sauvegarde ─────

        // état, jour limite, puis un par service (1 = fait) ; puis la livraison des armes et celle des pièces, chacune précédée de sa
        // longueur (0 : pas en cours). Null : pas de contrat ici.
        public static int[] Instantane()
        {
            if (!instance) return null;
            var v = new System.Collections.Generic.List<int> { (int)instance.etat, instance.jourLimite };
            foreach (bool f in instance.faits) v.Add(f ? 1 : 0);
            foreach (var l in new[] { instance.armes, instance.pieces })
            {
                var d = l ? l.Instantane() : new int[0];
                v.Add(d.Length);
                v.AddRange(d);
            }
            return v.ToArray();
        }

        // La livraison n° « rang » (0 armes, 1 pièces) dans les valeurs sauvées (null : absente).
        static int[] LivraisonSauvee(int[] valeurs, int rang)
        {
            int i = 5;
            for (int k = 0; k <= rang; k++)
            {
                if (i >= valeurs.Length) return null;
                int n = valeurs[i];
                if (k == rang) return n > 0 && i + 1 + n <= valeurs.Length ? Copie(valeurs, i + 1, n) : null;
                i += 1 + n;
            }
            return null;
        }

        static int[] Copie(int[] source, int debut, int n)
        {
            var c = new int[n];
            System.Array.Copy(source, debut, c, 0, n);
            return c;
        }

        // Relu AVANT VolReed (la voiture regarde si le contrat est en cours). Vide (ancienne partie) : une mission de la voiture en cours
        // devient un contrat en cours (les deux autres services à faire).
        public static void Restaurer(int[] valeurs)
        {
            if (!instance) return;
            if (valeurs == null || valeurs.Length < 2) return;
            instance.etat = (Etat)valeurs[0];
            instance.jourLimite = valeurs[1];
            instance.faits = new bool[3];
            for (int i = 0; i < 3 && 2 + i < valeurs.Length; i++) instance.faits[i] = valeurs[2 + i] == 1;
            if (instance.etat != Etat.EnCours) return;
            for (int i = 1; i < 3; i++)
                if (!instance.faits[i]) Objectifs.Ajouter(Prefixe + i, Textes[i]);
            // les livraisons, là où elles en étaient (absentes : reposées au départ) ; une image après, le chef est relu
            instance.StartCoroutine(instance.ReposerLivraisons(LivraisonSauvee(valeurs, 0), LivraisonSauvee(valeurs, 1)));
        }

        IEnumerator ReposerLivraisons(int[] a, int[] p)
        {
            yield return null;
            RetirerLivraisons();
            PoserLivraisons(a, p);
        }
    }

    // LES CONTRATS DES CLANS (2026-11-29, Benjamin : « un seul contrat à la fois ») : ce qui est commun aux Fox et aux Reed.
    public static class ContratsDesClans
    {
        // Aucun contrat en cours (ni Fox, ni Reed) : on peut en accepter un.
        public static bool Libre => !ContratFox.EnCours && !ContratReed.EnCours;

        // Le clan du contrat en cours (Aucun : rien).
        public static Clan EnCoursChez => ContratFox.EnCours ? Clan.Fox : ContratReed.EnCours ? Clan.Reed : Clan.Aucun;
    }
}
