using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // LA LIVRAISON À PROTÉGER (Docs/LivraisonProtegee.md ; 2026-12-27, Benjamin : « on va partir sur ça, j'aime beaucoup »). Du ranch à l'abattoir, la
    // remorque pleine. Deux dangers : les chocs (la remorque s'abîme : DegatsRemorque) et les Hill (GuetHill) :
    // un groupe attend, caché, les autres roulent ; s'il a fait un peu de route sans que personne le voie, un de ceux qui roulent vient à sa rencontre.
    // Les barrages posés sur les routes : REFUSÉS au 16e essai (« il y a des barrages partout, impossible de les traverser ») ; éteints (AvecBarrages).
    //  - À l'abattoir : gagné, plus rien ne lui arrive ; pas de message, il continue à jouer.
    //  - K.O. : les Hill le jettent dans une poubelle (ScenePoubelle), un message dit combien de bêtes ils ont prises (jamais toutes) ; on recommence.
    //  - AU DÉPART, LE JEU REGARDE CE QU'IL A (2026-12-27, Benjamin : « il faut que le jeu il sache qu'est-ce qu'il a au moment de la livraison ») : sans rien,
    //    c'est la confrontation d'origine ; avec une arme (AvecArme), ils sont armés aussi. Jamais des armes contre ses poings.
    //    Avec un homme de main (AvecHomme ; HommeDeJohn) : un groupe de plus, plus nerveux (ReglagesLivraison.nerveux), et quand un groupe le poursuit
    //    depuis un moment, un autre vient aussi (17e essai : « ajouter de la difficulté […] un peu plus nerveuse […] un peu plus nombreux »).
    //    Avec une escorte (Escorte ; VoitureDEscorte) : une ou deux voitures à lui le suivent ; les Hill comme avec un homme de main.
    //  - LA BOUCLE COMPLÈTE (2026-12-28) : LivraisonBoucle.cs. Du pâturage au paiement ; la livraison commence quand il part avec ses bêtes.
    // Neuf, sans rien de l'ancien vol (VolDeBetes) ni de l'ancienne patrouille : Benjamin n'en était pas satisfait. Pas de sauvegarde (essai).
    // (avant les véhicules)
    [DefaultExecutionOrder(-40)]
    public partial class LivraisonProtegee : MonoBehaviour
    {
        public enum Moment { Preparation, Route, Perdue, Gagnee, Ranch }   // (Ranch : la boucle complète, pas de livraison en cours)

        [Header("Le convoi")]
        [SerializeField] VehiculeAMoteur pickUp;
        [SerializeField] Remorque remorque;
        [SerializeField] Bovin vache, taureau;
        [Tooltip("Combien de taureaux dans la remorque ; le reste : des vaches.")]
        [SerializeField, Min(0)] int taureaux = 1;
        [SerializeField] Texture2D imageVache, imageTaureau;

        [Header("Le trajet")]
        [SerializeField] CarteLivraison carte;
        [SerializeField] Transform depart;
        [Tooltip("Son avant : le sens dans lequel on arrive.")]
        [SerializeField] Transform arrivee;
        [SerializeField, Min(3f)] float rayonArrivee = 16f;

        [Header("Les Hill")]
        [Tooltip("Un groupe éteint de la scène : copié à chaque poste, à chaque départ.")]
        [SerializeField] GuetHill modeleGuet;
        [SerializeField] ReglagesLivraison reglages;

        [HideInInspector] public int version;

        const string Cle = "livraison_protegee";

        public static LivraisonProtegee Actuelle { get; private set; }
        public Moment EnCours { get; private set; } = Moment.Preparation;
        public VehiculeAMoteur PickUp => pickUp;
        public Joueur Joueur { get; private set; }
        public CarteLivraison Carte => carte;
        public ReglagesLivraison Reglages => reglages;
        public PisteDeFuite Piste { get; } = new PisteDeFuite();
        public DegatsRemorque Degats { get; private set; }
        // Ce qu'il avait au départ : un pistolet dans son sac.
        public bool AvecArme { get; private set; }
        // Les bêtes de cette livraison. Aucune ne se perd en route : ils n'en prennent que quand il est K.O. (Benjamin : « le vol des bêtes, il se fait que
        // quand on est mort »).
        class Chargee { public Bovin bovin; public bool taureau, volee; }
        readonly List<Chargee> chargees = new List<Chargee>();
        // (l'essai) Avec quoi il part : retenu d'un lancement à l'autre.
        const string CleArme = "livraison_arme";
        public static bool ArmeVoulue { get => PlayerPrefs.GetInt(CleArme, 0) == 1; set => PlayerPrefs.SetInt(CleArme, value ? 1 : 0); }
        const string CleHomme = "livraison_homme";
        public static bool HommeVoulu { get => PlayerPrefs.GetInt(CleHomme, 0) == 1; set => PlayerPrefs.SetInt(CleHomme, value ? 1 : 0); }
        const string CleEscorte = "livraison_escorte";
        public static int EscorteVoulue { get => PlayerPrefs.GetInt(CleEscorte, 0); set => PlayerPrefs.SetInt(CleEscorte, value); }
        // Une des voitures roule devant lui (la dernière de la liste), les autres derrière.
        const string CleDevant = "livraison_escorte_devant";
        public static bool DevantVoulu { get => PlayerPrefs.GetInt(CleDevant, 0) == 1; set => PlayerPrefs.SetInt(CleDevant, value ? 1 : 0); }
        // Les voitures de ses hommes, qui le suivent.
        readonly List<VoitureDEscorte> escorte = new List<VoitureDEscorte>();
        public IReadOnlyList<VoitureDEscorte> Escorte => escorte;
        int nombreEscorte;
        bool escorteDevant;
        public bool EscorteDevant => nombreEscorte > 0 && escorteDevant;
        public int EscorteDerriere => nombreEscorte - (EscorteDevant ? 1 : 0);
        bool EstDevant(int rang) => escorteDevant && rang == nombreEscorte - 1;
        // Il n'est pas seul : les Hill sont plus nombreux et plus vifs.
        bool Accompagne => AvecHomme || nombreEscorte > 0;
        // Tous ses hommes : à côté de lui, et dans les voitures.
        readonly List<HommeDeMain> amis = new List<HommeDeMain>();
        public List<HommeDeMain> Amis
        {
            get
            {
                amis.Clear();
                if (Allie) amis.Add(Allie);
                foreach (var e in escorte) if (e) amis.AddRange(e.Hommes);
                return amis;
            }
        }
        public IEnumerable<VehiculeAMoteur> Voitures()
        {
            yield return pickUp;
            foreach (var g in groupes) if (g) yield return g.PickUp;
            foreach (var e in escorte) if (e) yield return e.PickUp;
        }
        // Son homme de main, armé, à côté de lui.
        public bool AvecHomme { get; private set; }
        public int NombreEscorte => nombreEscorte;
        // Qui vient, où, armé ou pas (la boucle ; null ailleurs : tout le monde, armé).
        public EquipeLivraison Equipe { get; private set; }
        public bool ADesArmes => SonPistolet();
        public int BetesChargees => remorque.NombreBetes;
        public Remorque Remorque => remorque;
        // Un pick-up et deux hommes, éteints : les voitures de ses hommes en sont des copies.
        public GuetHill ModeleDeVoiture => modeleGuet;
        HommeDeJohn sonHomme;
        public HommeDeMain Allie => sonHomme ? sonHomme.Homme : null;
        // Les Hill sont en train de le sortir de force.
        public bool EstArrache => sortie;
        public IReadOnlyList<GuetHill> Groupes => groupes;
        public HommesEtVoitures Hommes => hommes;
        // Le nez contre un pick-up des Hill, il pousse.
        public bool PousseUnHill => chocs && chocs.Pousse;
        public bool AuVolant => mains && mains.Vehicule == pickUp;
        public float LongueurConvoi => remorque.LongueurDerriere;
        public BoxCollider CaisseRemorque => remorque.GetComponent<BoxCollider>();
        // Tout près de l'abattoir (ou déjà livré) : les Hill laissent tomber.
        public bool AlAbri => EnCours == Moment.Gagnee || EnCours == Moment.Ranch || (boucle && (PresDuRanch(Joueur.transform.position) || EnVille(Joueur.transform.position))) || Plat(Joueur.transform.position - arrivee.position).magnitude < reglages.finDePoursuite;
        public float Reste => Joueur ? Plat(Joueur.transform.position - arrivee.position).magnitude : 0f;
        public string DernierResultat { get; private set; } = "";

        readonly List<GuetHill> groupes = new List<GuetHill>();
        Mains mains;
        Vie vie;
        BilanLivraison ecran;
        EcranRemorque remorqueEcran;
        ScenePoubelle scene;
        Carambolages chocs;
        CabineSecouee cabine;
        HommesEtVoitures hommes;
        PareChocs pareChocs;
        SortiDeForce sortie;
        GuetHill quiBarre;
        float prochainsRoles;
        bool bloque, etaitAuVolant;

        static Vector3 Plat(Vector3 v) { v.y = 0f; return v; }

        // ───── Le journal : Logs/Tests/livraison_protegee.txt ─────

#if UNITY_EDITOR
        static System.IO.StreamWriter journal;
#endif
        public static void Noter(string quoi)
        {
            Debug.Log($"Livraison : {quoi}");
#if UNITY_EDITOR
            try
            {
                if (journal == null)
                {
                    System.IO.Directory.CreateDirectory("Logs/Tests");
                    // (la partie d'avant reste à côté)
                    const string chemin = "Logs/Tests/livraison_protegee.txt";
                    if (System.IO.File.Exists(chemin)) System.IO.File.Copy(chemin, "Logs/Tests/livraison_protegee_avant.txt", true);
                    journal = new System.IO.StreamWriter(chemin, false) { AutoFlush = true };
                    void Fermer(UnityEditor.PlayModeStateChange e)
                    {
                        if (e != UnityEditor.PlayModeStateChange.ExitingPlayMode) return;
                        UnityEditor.EditorApplication.playModeStateChanged -= Fermer;
                        journal?.Dispose();
                        journal = null;
                    }
                    UnityEditor.EditorApplication.playModeStateChanged += Fermer;
                }
                journal.WriteLine($"{Time.time,7:0.0}s {quoi}");
            }
            catch (System.Exception) { }
#endif
        }

        // Les balles des Hill et de l'homme de John, au journal.
        public static void NoterUnTirDePnj(string ligne) { if (ligne.Contains("tir n°") || ligne.Contains("lâche")) Noter(ligne); }

        // ───── Qui vise qui (TireurHill, TirPassager) ─────

        static readonly List<Transform> cibles = new List<Transform>();
        const float ZoneDeCombat = 60f;        // m autour de John : au-delà, son homme ne s'occupe pas d'eux
        const float AdresseAllie = 1.2f;       // (1 : ReglagesRanch > Armes)

        // Pour les Hill : John et son homme. Pour l'homme de John : les Hill qui se battent.
        public List<Transform> Cibles(bool pourLAllie)
        {
            cibles.Clear();
            if (!pourLAllie)
            {
                if (AViser(Joueur.transform)) cibles.Add(Joueur.transform);
                foreach (var a in Amis) if (a && AViser(a.transform) && Plat(a.transform.position - Joueur.transform.position).magnitude < ZoneDeCombat) cibles.Add(a.transform);
                return cibles;
            }
            if (EnCours != Moment.Route || AlAbri) return cibles;
            foreach (var g in groupes)
            {
                if (!g || !(g.Rencontre || g.EnChasse || g.EtapeEnCours == GuetHill.Etape.EnPanne)) continue;
                foreach (var h in g.Hommes)
                    if (h && !h.AuSol && AViser(h.transform) && Plat(h.transform.position - Joueur.transform.position).magnitude < ZoneDeCombat) cibles.Add(h.transform);
            }
            return cibles;
        }

        // Son homme est gravement blessé et désarmé : ils visent plutôt John (m ajoutés à sa distance).
        // Et ses hommes à lui visent d'abord le Hill qui s'en prend à la remorque.
        public float Delaisse(Transform t) => sonHomme && sonHomme.Blesse && t == sonHomme.transform ? 10f : EnBelier(t) ? -40f : 0f;
        bool EnBelier(Transform t)
        {
            foreach (var g in groupes)
                if (g && g.Pilote && g.Pilote.EnBelier) foreach (var h in g.Hommes) if (h && h.transform == t) return true;
            return false;
        }
        // Un Hill s'en prend à la remorque, et ce n'est pas lui que ce tireur vise.
        public bool PlusUrgent(Transform cible)
        {
            foreach (var g in groupes) if (g && g.Pilote && g.Pilote.EnBelier) return !EnBelier(cible);
            return false;
        }

        // Encore debout (ou assis), vivant.
        public static bool AViser(Transform t)
        {
            if (!t || !t.gameObject.activeInHierarchy) return false;
            var v = Vie.De(t);
            return !v || !(v.EstKO || v.Mort);
        }

        // SES HOMMES DÉPENDENT DE LUI (2026-12-28, Benjamin : « s'il s'éloigne trop de ses hommes de main, il y a plus de chances qu'il meure ») : les Hill les
        // touchent moins quand John est près d'eux, plus quand il les laisse seuls.
        float Risque(Transform homme)
            => Mathf.Lerp(reglages.risqueACoteDeToi, reglages.risqueLoinDeToi, Mathf.InverseLerp(reglages.distancesHommes.x, reglages.distancesHommes.y, Plat(homme.position - Lui.position).magnitude));

        // Comme il vise celui-là. La cabine protège un peu ; penché dehors, John n'est plus protégé.
        public float Adresse(bool allie, Transform cible)
        {
            if (allie) return AdresseAllie * (ArmePnj.VoitureDe(cible) ? 0.8f : 1f);
            bool abrite = cible == Joueur.transform ? AuVolant && !(Joueur.TryGetComponent(out TirParLaVitre t) && t.Dehors) : ArmePnj.VoitureDe(cible);
            return reglages.Precision * (abrite ? reglages.precisionDansLaCabine : 1f) * (cible == Joueur.transform ? 1f : Risque(cible));
        }

        // ───── Le départ ─────

        void Awake()
        {
            Actuelle = this;
            Pistolet.Evenement += NoterUnTir;
        }

        // Ses tirs, dans le journal.
        void NoterUnTir(string quoi) => Noter($"pistolet, {(AuVolant ? $"au volant à {pickUp.Vitesse * 3.6f:0} km/h" : "à pied")} : {quoi}");

        void OnDestroy()
        {
            if (Actuelle == this) Actuelle = null;
            Pistolet.Evenement -= NoterUnTir;
            if (vie) vie.KoDebut -= Tomber;
            if (pareChocs) pareChocs.Choc -= SentirUnMur;
            Bloquer(false);
        }

        IEnumerator Start()
        {
            ecran = BilanLivraison.Creer();   // (l'écran est noir dès la première image)
            modeleGuet.gameObject.SetActive(false);
            yield return null;
            yield return null;
            Joueur = Joueur.Actuel;
            mains = Joueur.GetComponentInChildren<Mains>();
            vie = Vie.De(Joueur);
            vie.KoDebut += Tomber;
            Degats = remorque.GetComponent<DegatsRemorque>();
            if (!Degats) Degats = remorque.gameObject.AddComponent<DegatsRemorque>();
            ReperePoursuite.Creer(groupes, mains.CameraJoueur);
            pareChocs = PareChocs.De(pickUp);
            Retroviseurs.De(pickUp);
            cabine = CabineSecouee.De(Joueur);
            cabine.MonterDans(pickUp.transform);
            pareChocs.Choc += SentirUnMur;
            chocs = gameObject.AddComponent<Carambolages>();
            chocs.Preparer(pareChocs, remorque, groupes, reglages);
            chocs.Choc += Degats.Heurtee;
            chocs.Choc += SentirUnCoup;
            hommes = gameObject.AddComponent<HommesEtVoitures>();
            hommes.Preparer(this, pareChocs, remorque);
            hommes.Renverse += SentirUnHomme;
            hommes.RouleDessus += () => { if (AuVolant && !sortie) cabine.Cogner(Vector3.zero, 3f); };
            yield return Depart();
        }

        IEnumerator Depart() => boucle ? PreparerBoucle() : Preparer();

        // Tout remettre au départ : le convoi, la remorque intacte et pleine, les Hill à de nouveaux carrefours.
        IEnumerator Preparer()
        {
            EnCours = Moment.Preparation;
            Bloquer(true);
            ecran.Noir(true, 0.35f);
            while (!ecran.ToutNoir) yield return null;

            RangerLaLivraison();
            ViderLaRemorque();
            vie.Remettre();
            RamenerLeConvoi(depart.position, depart.rotation);
            Equiper();
            remorque.PorteParPnj(false);
            remorque.AUnPnj = true;   // (rien à charger ni à décharger pendant la route)
            Piste.Effacer();

            var betes = new List<Bovin>();
            for (int i = 0; i < remorque.PlacesBetes; i++)
            {
                var modele = i >= remorque.PlacesBetes - taureaux ? taureau : vache;
                betes.Add(Instantiate(modele, depart.position + depart.right * 6f + depart.forward * (i * 3f), depart.rotation));
            }
            yield return null;   // (leur Start d'abord)
            yield return null;
            foreach (var b in betes) remorque.ChargerParPnj(b);
            foreach (var b in betes) chargees.Add(new Chargee { bovin = b, taureau = b.SexeBete == Bovin.Sexe.Taureau });
            Degats.Preparer(reglages, pareChocs);
            var tournees = new List<(GuetHill groupe, CarteLivraison.Poste poste)>();
            var placer = PlacerLesHill(tournees);
            while (placer.MoveNext()) yield return placer.Current;

            remorqueEcran = EcranRemorque.Creer(Degats);
            if (AvecHomme)
            {
                sonHomme = HommeDeJohn.Creer(this, modeleGuet.Hommes[1]);
                yield return null;   // (son Start d'abord)
                sonHomme.Traversable();
                sonHomme.Asseoir();
            }
            for (int i = 0; i < nombreEscorte; i++) escorte.Add(VoitureDEscorte.Creer(this, modeleGuet, i, EstDevant(i)));
            if (escorte.Count > 0)
            {
                yield return null;   // (leurs Start d'abord)
                foreach (var e in escorte) { e.Embarquer(); chocs.Escorte.Add(e.Pilote); }
            }
            AuVolantMaintenant();
            Objectifs.Ajouter(Cle, "Livrer les bêtes à l'abattoir");
            Objectifs.Placer(Cle, arrivee);
            yield return new WaitForSeconds(0.4f);   // (tout se pose au sol)
            LancerLesTournees(tournees);
            if (barrage != null) Barrer(barrage.AuDepart(() => Random.value), false);
            Bloquer(false);
            Degats.Actif = chocs.Actif = true;
            EnCours = Moment.Route;
            ecran.Noir(false, 0.7f);
            Noter($"DÉPART {(nombreEscorte > 0 ? $"AVEC UNE ESCORTE : {Placement}" : AvecHomme ? "AVEC UNE ARME ET UN HOMME DE MAIN" : AvecArme ? "AVEC UNE ARME" : "SANS ARME")} : {remorque.NombreBetes} bêtes, {groupes.Count} pick-up des Hill");
        }

        // Plus rien de la livraison d'avant : ni les Hill, ni ses hommes, ni la poubelle.
        void RangerLaLivraison()
        {
            if (scene) scene.Finir();
            scene = null;
            if (sortie) sortie.Annuler();
            sortie = null;
            chocs.Actif = false;
            cabine.Calmer();
            if (remorqueEcran) Destroy(remorqueEcran.gameObject);
            foreach (var g in groupes) if (g) g.Retirer();
            groupes.Clear();
            if (sonHomme) Destroy(sonHomme.gameObject);
            sonHomme = null;
            foreach (var e in escorte) if (e) e.Retirer();
            escorte.Clear();
            chocs.Escorte.Clear();
            hommes.Oublier();
            quiBarre = null;
            dernierCarrefour = -1;
            Degats.Actif = false;
            chargees.Clear();
        }

        // Les Hill à de nouveaux carrefours. « tournees » : ceux qui rouleront (LancerLesTournees, quand tout est posé au sol).
        IEnumerator PlacerLesHill(List<(GuetHill groupe, CarteLivraison.Poste poste)> tournees)
        {
            reglages.niveau = nombreEscorte > 1 ? 2 : Accompagne ? 1 : 0;
            carte.RetenirRoute(passages);   // (la livraison d'avant)
            passages.Clear();
            var postes = carte.TirerPostes(AvecBarrages ? PlacementBarrage.GroupesMax : reglages.Groupes, out string bilan);
            Noter("placement : " + bilan);
            // qui attend : de préférence celui qui est embusqué ; les autres roulent
            barrage = AvecBarrages ? carte.NouveauBarrage() : null;
            barrageVu = false;
            Rabatteur = null;
            dejaVu = CombatArrete = false;
            Renfort = null;
            dejaVenus.Clear();
            dernierTroncon = new Vector2Int(-1, -1);
            int roulent = barrage != null ? 0 : Mathf.Min(reglages.QuiRoulent, postes.Count);
            for (int i = postes.Count - 1; i > 0; i--) { int k = Random.Range(0, i + 1); (postes[i], postes[k]) = (postes[k], postes[i]); }
            postes.Sort((a, b) => (a.route >= 0 ? 1 : 0).CompareTo(b.route >= 0 ? 1 : 0));
            for (int i = 0; i < postes.Count; i++)
            {
                var place = postes[i].place;
                var g = Poster(place, $"Hill, groupe {i + 1}");
                if (barrage != null)
                {
                    g.Binome = Poster(place, g.name + " bis");
                    g.Binome.Binome = g;
                    continue;
                }
                Noter($"{g.name} : {(i < roulent ? "roule, parti de : " : "posté ")}{postes[i].nom}");
                if (i < roulent) tournees.Add((g, postes[i]));
                if (boucle) yield return null;   // (il joue déjà : un groupe par image)
                if ((AvecArme ? reglages.pickUpParGroupe : reglages.pickUpSansArme) < 2 || !DerriereLui(place, out var second)) continue;
                g.Binome = Poster(second, g.name + " bis");
                g.Binome.Binome = g;
            }
        }

        void LancerLesTournees(List<(GuetHill groupe, CarteLivraison.Poste poste)> tournees)
        {
            foreach (var (g, poste) in tournees)
            {
                carte.DebutDeTournee(poste, out var p, out var sens);
                g.PartirEnTournee(p, sens, false);
                if (g.Binome) g.Binome.PartirEnTournee(p - sens * 13f, sens, true);
            }
        }

        GuetHill Poster(Transform place, string nom)
        {
            var g = Instantiate(modeleGuet, place.position, place.rotation);
            g.name = nom;
            g.gameObject.SetActive(true);
            EnHill(g);
            g.Preparer(this, reglages, place);
            groupes.Add(g);
            return g;
        }

        // Les vrais hommes des Hill, dans leur tenue (2026-12-28, Benjamin : « je les reconnais pas du tout » : ils étaient habillés au hasard, comme n'importe
        // qui). Jamais deux fois le même homme tant qu'il en reste, ni la même tenue dans une voiture.
        readonly List<ProfilPnj> hillAVenir = new List<ProfilPnj>();
        void EnHill(GuetHill g)
        {
            GameObject tenue = null;
            foreach (var h in g.Hommes)
            {
                if (hillAVenir.Count == 0)
                    foreach (var f in reglages.visagesHill)
                        if (f) hillAVenir.Insert(Random.Range(0, hillAVenir.Count + 1), f);
                if (hillAVenir.Count == 0) { Noter("les Hill n'ont pas de fiches (ReglagesLivraison, « Visages Hill ») : habillés au hasard"); return; }
                int i = Mathf.Max(0, hillAVenir.FindIndex(f => f.tenueDeClan != tenue));
                var fiche = hillAVenir[i];
                hillAVenir.RemoveAt(i);
                tenue = fiche.tenueDeClan;
                var apparence = h.GetComponentInChildren<ApparencePnj>(true);
                if (apparence) apparence.Profil = fiche;
            }
        }

        // Le deuxième pick-up d'un groupe : garé derrière le premier, sinon à côté. Faux : pas la place.
        static bool DerriereLui(Transform place, out Transform second)
        {
            second = place.Find("Deuxième pick-up");
            if (second) return true;
            foreach (var la in new[] { new Vector3(0f, 0f, -7.5f), new Vector3(-3.4f, 0f, -6.5f), new Vector3(3.4f, 0f, -6.5f), new Vector3(-3.8f, 0f, -1f), new Vector3(3.8f, 0f, -1f) })
            {
                Vector3 p = place.TransformPoint(la);
                if (Physics.CheckBox(p + Vector3.up * 1.4f, new Vector3(1.25f, 0.9f, 2.6f), place.rotation, ~0, QueryTriggerInteraction.Ignore)) continue;
                second = new GameObject("Deuxième pick-up").transform;
                second.SetParent(place, false);
                second.localPosition = la;
                return true;
            }
            return false;
        }

        // ───── Ce qu'il a sur lui ─────

        Pistolet SonPistolet()
        {
            if (mains.Inventaire) foreach (var c in mains.Inventaire.Cases) if (c is Pistolet p) return p;
            return null;
        }

        // L'essai lui donne (ou lui retire) le pistolet, chargeur plein ; puis le jeu regarde ce qu'il a, comme il le fera dans la vraie partie.
        void Equiper()
        {
            var sac = mains.Inventaire;
            var arme = SonPistolet();
            if (sac && ArmeVoulue && !arme)
            {
                arme = sac.NouveauPistolet();
                if (arme && !sac.Ajouter(arme, false)) sac.Remplacer(0, arme)?.Ranger();
            }
            else if (sac && !ArmeVoulue && arme)
            {
                MainsVides();
                sac.Retirer(arme);
                Destroy(arme.gameObject);
            }
            if (ArmeVoulue && arme) arme.RestaurerBalles(-1);
            AvecArme = ArmeVoulue && arme;
            AvecHomme = AvecArme && HommeVoulu;
            LireLEscorte();
        }

        void LireLEscorte()
        {
            nombreEscorte = AvecArme ? Mathf.Clamp(EscorteVoulue, 0, 2) : 0;
            escorteDevant = DevantVoulu;
        }

        // Pour le journal et la fenêtre d'essai.
        public string Placement => nombreEscorte == 0 ? "aucune voiture" : !escorteDevant ? $"{nombreEscorte} voiture(s) derrière" : nombreEscorte == 1 ? "une voiture devant" : "une voiture devant, une derrière";

        // Le pistolet en main avant de monter : il le reprend tout seul en descendant (InventaireJoueur.ReprendreEnDescendant).
        void ArmeEnMain()
        {
            var sac = mains.Inventaire;
            var arme = SonPistolet();
            if (!sac || !arme) return;
            for (int i = 0; i < sac.Cases.Count; i++)
                if (ReferenceEquals(sac.Cases[i], arme) && sac.CaseEnMain != i) sac.Choisir(i);
        }

        void ViderLaRemorque()
        {
            foreach (var b in new List<Bovin>(remorque.Betes))
            {
                if (!b) continue;
                remorque.Liberer(b);
                Destroy(b.gameObject);
            }
        }

        void RamenerLeConvoi(Vector3 position, Quaternion rotation)
        {
            if (mains.Vehicule) mains.Vehicule.Descendre();
            var corps = pickUp.Corps;
            if (corps) corps.enabled = false;
            position.y = TrajetVoiture.HauteurSol(position, position.y) + 0.03f;
            pickUp.transform.SetPositionAndRotation(position, rotation);
            if (corps) corps.enabled = true;
            pickUp.Arreter();
            pickUp.Immobilise = false;
            PareChocs.De(pickUp).Calmer();
            foreach (var p in Portieres()) p.Fermer();
            if (!remorque.Accrochee) remorque.AccrocherA(pickUp);
            remorque.Redresser();
        }

        // Celles du pick-up (ni le hayon, ni la remorque). Un Hill a pu en laisser une ouverte.
        IEnumerable<PieceOuvrante> Portieres()
        {
            foreach (var p in pickUp.GetComponentsInChildren<PieceOuvrante>(true))
                if (!p.PorteDuCoffre && !p.GetComponentInParent<Remorque>()) yield return p;
        }

        // Au volant, le regard droit devant le pick-up.
        void AuVolantMaintenant()
        {
            if (AvecArme) ArmeEnMain(); else MainsVides();
            pickUp.MettreAuVolant(mains);
            mains.CameraJoueur.rotation = pickUp.transform.rotation;
            Joueur.ReprendreRegard();
        }

        // Ni marcher, ni regarder, ni frapper ; l'interface du jeu cachée.
        void Bloquer(bool oui)
        {
            if (bloque == oui) return;
            bloque = oui;
            if (mains)
            {
                mains.MiniJeuEnCours = oui;
                mains.MenuOuvert = oui;
                if (mains.Joueur) mains.Joueur.RegardBloque = oui;
            }
            InterfaceJeu.Masquer(oui);
        }

        // ───── La route ─────

        void Update()
        {
            if (boucle && EnCours != Moment.Preparation && EnCours != Moment.Perdue) SuivreLaBoucle();
            if (EnCours == Moment.Ranch && AvecSesHommes && AuVolant) Piste.Marquer(pickUp.transform.position);   // (il s'en va : ses voitures suivent ses traces)
            if (EnCours != Moment.Route && EnCours != Moment.Gagnee) return;
            NoterLaVueAccroupi();
            if (EnCours == Moment.Route) NoterLeTrajet();
            else if (!boucle) RetirerLesHillPasVus();
            if (AuVolant && !etaitAuVolant) foreach (var p in Portieres()) if (p.Ouverte) p.FermerDoucement();   // (il est remonté)
            etaitAuVolant = AuVolant;
            // contre leur pick-up, pied au plancher : ça force, on le sent
            cabine.Force = AuVolant && !sortie && chocs.Pousse;
            if (barrage != null && !barrageVu && EnCours == Moment.Route && Time.time >= prochaineRoute) { prochaineRoute = Time.time + 0.2f; SurveillerSaRoute(); }
            // (en ville, arrêté : ses traces d'avant sont oubliées. Il fait des allers-retours dans la même rue, son escorte reprenait celles de l'aller)
            if (EnCours == Moment.Gagnee && (!AuVolant || Mathf.Abs(pickUp.Vitesse) < 1.3f)) Piste.Effacer();
            else Piste.Marquer(AuVolant ? pickUp.transform.position : Joueur.transform.position);
            if (Time.time >= prochainsRoles)
            {
                prochainsRoles = Time.time + 0.5f;
                Roles();
                RolesEscorte();
            }
            // le pick-up et sa remorque à l'abattoir
            if (EnCours == Moment.Route && AuVolant && (Plat(pickUp.transform.position - arrivee.position).magnitude < rayonArrivee || (boucle && EnVille(pickUp.transform.position)))) Gagner();
        }

        // Au journal, chaque fois qu'il vise accroupi : la hauteur de ses yeux et le plus grand saut de sa vue en une image (« la caméra est buggée » ; 28/12).
        float viseBas, yeuxMin, sautMax, vieAvant, pencheAvant;
        void NoterLaVueAccroupi()
        {
            var oeil = mains ? mains.CameraJoueur : null;
            if (!oeil || !vie) return;
            float penche = Mathf.DeltaAngle(0f, oeil.localEulerAngles.x);
            if (Joueur.Accroupi && Joueur.ZoomVisee > 0f)
            {
                if (viseBas <= 0f) { yeuxMin = 9f; sautMax = 0f; vieAvant = vie.Valeur; pencheAvant = penche; }
                viseBas += Time.deltaTime;
                yeuxMin = Mathf.Min(yeuxMin, oeil.localPosition.y);
                if (Mathf.Abs(penche - pencheAvant) > Mathf.Abs(sautMax)) sautMax = penche - pencheAvant;
                pencheAvant = penche;
            }
            else if (viseBas > 0f)
            {
                if (viseBas > 0.5f) Noter($"visée accroupie {viseBas:0.0} s : yeux au plus bas à {yeuxMin:0.00} m, plus grand saut de la vue en une image {sautMax:0.0}° (+ : vers le bas), vie {vieAvant:0} → {vie.Valeur:0}");
                viseBas = 0f;
            }
        }

        // ───── Le barrage sur sa route ─────

        static readonly bool AvecBarrages = false;
        PlacementBarrage barrage;
        bool barrageVu;
        float prochaineRoute;
        Vector2Int dernierTroncon;
        const float PasseInapercu = 180f;   // m : plus loin, il ne voit pas un pick-up se poser

        // Un groupe au barrage l'a vu : c'est fait pour cette livraison, plus aucun ne bouge.
        public void BarrageVu()
        {
            if (barrageVu) return;
            barrageVu = true;
            Noter($"BARRAGE : à {(carte.Ranch - pickUp.transform.position).magnitude:0} m du ranch, {Reste:0} m de l'abattoir (à vol d'oiseau)");
        }

        void SurveillerSaRoute()
        {
            if (!carte.SurQuelleRoute(pickUp.transform.position, pickUp.transform.forward, out int de, out int vers)) return;
            var ici = new Vector2Int(de, vers);
            if (ici == dernierTroncon) return;
            dernierTroncon = ici;
            var lieux = barrage.Engage(de, vers);
            if (lieux != null) Barrer(lieux, true);
        }

        // Le voit-il d'ici ? (une haie, une maison entre les deux : non)
        bool SousSesYeux(Vector3 p, float jusqua = PasseInapercu)
        {
            Vector3 oeil = mains.CameraJoueur.position, vers = p + Vector3.up * 1.2f - oeil;
            if (vers.magnitude > jusqua) return false;
            foreach (var t in Physics.RaycastAll(oeil, vers.normalized, vers.magnitude, ~0, QueryTriggerInteraction.Ignore))
                if (!t.collider.GetComponentInParent<Vehicule>() && !t.collider.GetComponentInParent<Remorque>() && !t.collider.GetComponentInParent<Joueur>() && !t.collider.GetComponentInParent<HommeDeMain>()) return false;
            return true;
        }

        // Un groupe en travers de chacune de ces routes, sans qu'il voie rien apparaître ni disparaître.
        void Barrer(List<PlacementBarrage.Lieu> lieux, bool discret)
        {
            var places = new List<(Vector3 p, Vector3 sens)>();
            foreach (var l in lieux)
            {
                var p = carte.PlaceDuBarrage(l, out var sens);
                if (discret && SousSesYeux(p)) { Noter($"barrage : route {l.de}-{l.vers} sous ses yeux, plus tard"); return; }
                places.Add((p, sens));
            }
            var libres = groupes.FindAll(g => g.Binome && groupes.IndexOf(g) < groupes.IndexOf(g.Binome)
                && (g.EtapeEnCours == GuetHill.Etape.Guette || g.EtapeEnCours == GuetHill.Etape.Barre) && !(discret && SousSesYeux(g.PickUp.transform.position)));
            if (libres.Count < places.Count) { Noter("barrage : pas assez de groupes hors de sa vue, plus tard"); return; }
            string ou = "";
            for (int i = 0; i < places.Count; i++)
            {
                libres[i].Barrer(places[i].p, places[i].sens, 1f);
                libres[i].Binome.Barrer(places[i].p, places[i].sens, -1f);
                ou += $" {lieux[i].de}-{lieux[i].vers}";
            }
            barrage.Pose(lieux);
            Noter($"barrage posé sur{ou} (la route n° {barrage.Rang} après le ranch)");
        }

        // Au journal : chaque carrefour passé, et où en sont les Hill.
        int dernierCarrefour = -1;
        readonly HashSet<int> passages = new HashSet<int>();
        void NoterLeTrajet()
        {
            int i = carte.CarrefourLePlusProche(Joueur.transform.position, out float loin);
            if (i == dernierCarrefour || loin > 12f) return;
            dernierCarrefour = i;
            passages.Add(i);
            string hill = "";
            foreach (var g in groupes) hill += $" ; {g.name} {g.Etat}";
            Noter($"carrefour {i} à {Mathf.Abs(pickUp.Vitesse) * 3.6f:0} km/h, remorque à {Degats.Etat:0} %{hill}");
        }

        // Combien le frappent en ce moment.
        public int HommesQuiFrappent
        {
            get
            {
                int n = 0;
                foreach (var g in groupes) foreach (var h in g.Hommes) if (h && !h.AuSol && h.EnBagarre) n++;
                return n;
            }
        }

        // L'étau : un seul passe devant, le plus proche ; les autres restent sur le côté et tapent.
        void Roles()
        {
            GuetHill mieux = null;
            float d = float.MaxValue;
            foreach (var g in groupes)
            {
                if (g.EtapeEnCours != GuetHill.Etape.Poursuit) continue;
                float e = g.Distance - (g == quiBarre ? 12f : 0f) - (g.Pilote.EnBarrage ? 1000f : 0f);   // (il garde sa place : ils n'échangent pas sans arrêt)
                if (e < d) { d = e; mieux = g; }
            }
            quiBarre = mieux;
            VenirALui(mieux);
            foreach (var g in groupes) g.Role(g == mieux ? PiloteTraqueHill.Consigne.Barrer : mieux && g == mieux.Binome ? PiloteTraqueHill.Consigne.Fermer : PiloteTraqueHill.Consigne.Flanquer);
        }

        // Ses voitures : chacune son Hill (celui qui lui barre la route d'abord), sinon derrière lui.
        readonly List<PiloteTraqueHill> enChasse = new List<PiloteTraqueHill>();
        void RolesEscorte()
        {
            if (escorte.Count == 0) return;
            enChasse.Clear();
            if (EnCours == Moment.Route && !AlAbri) foreach (var g in groupes) if (g.EtapeEnCours == GuetHill.Etape.Poursuit) enChasse.Add(g.Pilote);
            PiloteTraqueHill.Repartir(chocs.Escorte, enChasse);
        }

        // ───── Ils viennent à lui ─────

        const float PartAvant = 0.85f;   // il reste cette part du trajet (à vol d'oiseau) : un groupe vient (banc.exe tournee entier : poursuivi 90 % au lieu de 75)
        bool dejaVu;
        float vuA;
        readonly HashSet<GuetHill> dejaVenus = new HashSet<GuetHill>();   // (ceux qui l'ont poursuivi : semés, on ne les rappelle pas)
        // Le groupe qui roule vers lui ; il doit quand même le voir pour le poursuivre.
        public GuetHill Rabatteur { get; private set; }

        // IL SE BAT À L'ARRÊT (2026-12-28, Benjamin : « quand on se combat arrêté, y a plein de Hill qui viennent » ; journal : 4 pick-up de plus en 23 s, K.O.) :
        // plus aucun groupe n'est appelé, celui qui venait s'en va. Il reprend la route : le suivant attend de nouveau AutreGroupe.
        // Mais UN pick-up, un seul, vient en renfort s'il n'est pas seul (2026-12-28, « c'est trop facile » ; son idée : « ou alors 1 voiture qui est appelée,
        // c'est tout ») : celui qui venait déjà, sinon le mieux placé après AutreGroupe secondes. Son deuxième pick-up ne vient pas.
        public GuetHill Renfort { get; private set; }
        public bool CombatArrete { get; private set; }
        float arreteDepuis = -1f;
        const float ArretSur = 1.5f, RepartA = 5f;   // s ; m/s (percuté ou au ralenti une seconde, il n'est pas arrêté)
        void SuivreLArret()
        {
            float v = Mathf.Abs(pickUp.Vitesse);
            if (AuVolant && v > 1.3f) arreteDepuis = -1f;
            else if (arreteDepuis < 0f) arreteDepuis = Time.time;
            bool avant = CombatArrete;
            if (!dejaVu || EnCours != Moment.Route || (AuVolant && v > RepartA)) CombatArrete = false;
            else if (arreteDepuis >= 0f && Time.time - arreteDepuis > ArretSur) CombatArrete = true;
            if (CombatArrete) vuA = Time.time;
            if (!CombatArrete) Renfort = null;
            else if (!avant && reglages.nerveux && Rabatteur) Appeler(Rabatteur);
            if (CombatArrete != avant) Noter(CombatArrete ? "il se bat à l'arrêt : un pick-up en renfort au plus" : "il repart : un autre groupe peut venir");
        }

        void Appeler(GuetHill g)
        {
            Renfort = g;
            Noter($"{g.name} : vient en renfort, un seul pick-up, à {g.Distance:0} m");
        }

        void VenirALui(GuetHill enChasse)
        {
            SuivreLArret();
            int apresLui = 0;
            foreach (var g in groupes)
            {
                if (!g.EnChasse) continue;
                if (!dejaVu) vuA = Time.time;
                dejaVu = true;
                dejaVenus.Add(g);
                if (!(g.Binome && g.Binome.EnChasse && groupes.IndexOf(g.Binome) < groupes.IndexOf(g))) apresLui++;
            }
            bool encoreUn = Accompagne && dejaVu && apresLui < reglages.GroupesEnsemble && Time.time - vuA > reglages.AutreGroupe;
            // (tant qu'il reste quelqu'un à combattre : pas de renfort une fois le calme revenu)
            bool renfort = CombatArrete && reglages.nerveux && !Renfort && apresLui > 0 && Time.time - arreteDepuis > reglages.AutreGroupe && !AlAbri;
            if (!renfort && (CombatArrete || ((enChasse || dejaVu) && !encoreUn) || EnCours != Moment.Route || AlAbri || Reste > PartAvant * (arrivee.position - carte.Ranch).magnitude)) { Rabatteur = null; return; }
            // celui qui peut lui couper la route le plus tôt
            peuvent.Clear();
            lieux.Clear();
            foreach (var g in groupes)
            {
                if (g.EtapeEnCours != GuetHill.Etape.Tourne || g.Second || dejaVenus.Contains(g)) continue;
                peuvent.Add(g);
                lieux.Add(g.PickUp.transform.position);
            }
            int qui = carte.QuiPeutVenir(lieux, peuvent.IndexOf(Rabatteur), Lui.position, Lui.forward, Mathf.Abs(pickUp.Vitesse), VitesseRabatteur);
            var mieux = qui >= 0 ? peuvent[qui] : null;
            if (renfort) { if (mieux) Appeler(mieux); return; }
            if (mieux && mieux != Rabatteur) Noter($"{mieux.name} vient à sa rencontre, à {mieux.Distance:0} m");
            Rabatteur = mieux;
        }

        readonly List<GuetHill> peuvent = new List<GuetHill>();
        readonly List<Vector3> lieux = new List<Vector3>();
        Transform Lui => AuVolant ? pickUp.transform : Joueur.transform;
        float VitesseRabatteur => reglages.vitesseTournee / 3.6f * CarteLivraison.VitessePresse * 0.8f;   // (les virages)
        public List<Vector3> CheminPourLeCouper(Vector3 de) => carte.Couper(de, Lui.position, Lui.forward, Mathf.Abs(pickUp.Vitesse), VitesseRabatteur, out _);

        // Ce qu'il tenait est rangé (le seau, au départ d'une partie) : sorti du pick-up, il a ses poings.
        void MainsVides()
        {
            var sac = mains.Inventaire;
            if (sac && sac.CaseEnMain >= 0) sac.Choisir(sac.CaseEnMain);
        }

        // Un mur, une haie : la cabine l'encaisse aussi. Un coup des Hill : pareil, plus fort s'ils l'ont fait exprès.
        void SentirUnMur(float force, Collider contre) { if (AuVolant) cabine.Cogner(-pickUp.transform.forward * force); }
        void SentirUnCoup(Carambolages.Coup c) { if (AuVolant && !sortie) cabine.Cogner(c.pousse, c.parEux ? c.force : c.force * 0.5f); }
        // Il en a renversé un : un choc sourd, un peu de vitesse en moins ; les autres l'ont vu.
        void SentirUnHomme(GuetHill groupe, HommeDeMain qui, float vitesse)
        {
            Noter($"{groupe.name} : un homme renversé à {vitesse * 3.6f:0} km/h");
            groupe.Alerter();
            if (!AuVolant || sortie) return;
            Vector3 dv = -pickUp.transform.forward * (pickUp.Vitesse * 0.07f);
            pickUp.Heurter(-pickUp.Vitesse * 0.07f);
            cabine.Cogner(dv * 2f, vitesse * 0.4f);
        }
        // Le Hill accroché à sa portière tire dessus.
        public void Secouer(Vector3 dv) { if (AuVolant && !sortie) cabine.Cogner(dv); }

        // La portière est ouverte : dehors, de force (SortiDeForce). « cote » : -1, celle du conducteur.
        public void SortirDuVehicule(HommeDeMain par, float cote, System.Action debout)
        {
            if (!AuVolant || sortie) return;
            cabine.Calmer();
            sortie = SortiDeForce.Lancer(mains, pickUp, par, cote, MainsVides, () => { sortie = null; debout?.Invoke(); });
        }

        // ───── Gagné ─────

        // Pas de message, rien ne s'arrête (Benjamin : « j'aimerais pas que tu me mettes le menu, j'aimerais continuer à jouer ») : l'objectif se coche, il
        // garde le volant, les Hill le laissent tranquille (AlAbri). Recommencer : la fenêtre d'essai.
        void Gagner()
        {
            EnCours = Moment.Gagnee;
            carte.RetenirRoute(passages);
            Objectifs.Cocher(Cle);
            if (boucle) Degats.Actif = false;   // (il recule au quai)
            foreach (var b in remorque.Betes) if (b) b.AbimeTransport = 100f - Degats.Etat;   // (le commerçant paye selon l'état du transport)
            DernierResultat = $"réussie : {remorque.NombreBetes} bêtes, remorque à {Degats.Etat:0} %";
            Noter("LIVRAISON " + DernierResultat);
        }

        List<BilanLivraison.Bete> Liste()
        {
            var liste = new List<BilanLivraison.Bete>();
            foreach (var b in chargees) liste.Add(new BilanLivraison.Bete { image = b.taureau ? imageTaureau : imageVache, volee = b.volee });
            return liste;
        }

        // ───── Perdu ─────

        void Tomber()
        {
            if (EnCours == Moment.Route) StartCoroutine(Perdre());
        }

        IEnumerator Perdre()
        {
            EnCours = Moment.Perdue;
            carte.RetenirRoute(passages);
            Degats.Actif = chocs.Actif = false;
            if (sortie) sortie.Annuler();
            sortie = null;
            cabine.Calmer();
            Noter("K.O.");
            // ceux qui l'ont mis à terre ; les plus proches d'abord
            Vector3 ici = Joueur.transform.position;
            var presents = new List<GuetHill>(groupes);
            presents.Sort((a, b) => Plat(a.PickUp.transform.position - ici).sqrMagnitude.CompareTo(Plat(b.PickUp.transform.position - ici).sqrMagnitude));
            var surPlace = presents.FindAll(g => g.EtapeEnCours == GuetHill.Etape.Affronte);
            foreach (var g in groupes) g.Figer();
            if (AuVolant) pickUp.Immobilise = true;   // (touché au volant : le pick-up s'arrête)
            yield return new WaitForSeconds(AuVolant ? 0.7f : 1.4f);

            ecran.Noir(true, 0.5f);
            while (!ecran.ToutNoir) yield return null;
            Bloquer(true);
            Objectifs.Retirer(Cle);

            // combien ils en prennent, et lesquelles
            if (boucle) NoterLeChargement();
            var restantes = new List<Bovin>();
            foreach (var b in remorque.Betes) if (b) restantes.Add(b);
            var vendeur = boucle ? NegociationCommercant.PerdueEnRoute(restantes) : null;
            int total = chargees.Count, prises = Mathf.Max(0, Mathf.Min(reglages.Volees(total, Random.value), restantes.Count - 1));
            for (int i = 0; i < prises; i++)
            {
                var b = restantes[Random.Range(0, restantes.Count)];
                restantes.Remove(b);
                foreach (var c in chargees) if (c.bovin == b) c.volee = true;
                remorque.Liberer(b);
                Destroy(b.gameObject);
            }
            if (boucle) RendreAuPaturage(restantes);
            var liste = Liste();
            DernierResultat = $"perdue : les Hill ont pris {prises} bête(s) sur {total}";
            Noter("LIVRAISON " + DernierResultat);

            // la poubelle : deux hommes debout au plus, les autres hors de la scène ; le convoi l'attend déjà au départ
            vie.Remettre();
            RamenerLeConvoi(depart.position, depart.rotation);
            if (sonHomme) sonHomme.gameObject.SetActive(false);
            foreach (var e in escorte) e.Cacher();
            MainsVides();
            var poubelle = carte.PoubelleLaPlusProche(ici);
            if (poubelle)
            {
                CacherJohn(poubelle.transform.position);
                var porteurs = Porteurs(surPlace.Count > 0 ? surPlace : presents);
                RangerLesHill(poubelle, porteurs, surPlace.Count > 0 ? surPlace[0] : presents.Count > 0 ? presents[0] : null);
                scene = ScenePoubelle.Creer(poubelle, porteurs, Joueur);
            }
            yield return new WaitForSeconds(1.3f);   // (le voile du K.O. s'efface derrière le nôtre)
            if (scene)
            {
                ecran.Noir(false, 0.9f);   // (il rouvre les yeux)
                yield return scene.Jouer();
                yield return new WaitForSeconds(0.5f);
            }
            string phrase = total == 0 ? "" : prises == 0 ? Langue.T("Les Hill t'ont laissé ta seule bête")
                : prises == 1 ? string.Format(Langue.T("Les Hill t'ont pris 1 bête sur {0}"), total)
                : string.Format(Langue.T("Les Hill t'ont pris {0} bêtes sur {1}"), prises, total);
            string annulee = vendeur ? string.Format(Langue.T(vendeur.Contrat == null ? "Ta vente avec {0} est annulée : il faut la renégocier" : "Ta livraison pour {0} est annulée"), vendeur.Nom) : "";
            ecran.Montrer("Livraison perdue", phrase, liste, boucle ? "Continuer" : "Recommencer la livraison", () => StartCoroutine(Depart()), annulee);
        }

        static List<HommeDeMain> Porteurs(List<GuetHill> dans)
        {
            var hommes = new List<HommeDeMain>();
            foreach (var g in dans)
                foreach (var h in g.Valides())
                    if (hommes.Count < 2) hommes.Add(h);
            return hommes;
        }

        // Le vrai John pendant la scène (on n'y voit que sa copie) : sous la poubelle, pour que les sons et les distances restent justes.
        void CacherJohn(Vector3 pres)
        {
            Joueur.GetComponent<CharacterController>().enabled = false;
            Joueur.transform.position = pres + Vector3.down * 5f;
        }

        // Le pick-up des Hill garé à côté de la poubelle ; les autres Hill et leurs pick-up, trop près : hors de la vue.
        void RangerLesHill(PoubelleHill poubelle, List<HommeDeMain> porteurs, GuetHill groupe)
        {
            var t = poubelle.transform;
            Vector3 milieu = t.position + t.forward * 3f;
            foreach (var g in groupes)
            {
                foreach (var h in g.Hommes)
                    if (!porteurs.Contains(h) && Plat(h.transform.position - milieu).magnitude < 16f) h.gameObject.SetActive(false);
                if (g != groupe && Plat(g.PickUp.transform.position - milieu).magnitude < 16f) g.PickUp.gameObject.SetActive(false);
            }
            if (!groupe) return;
            var v = groupe.PickUp;
            Vector3 place = t.position + t.right * 8.2f + t.forward * 1.6f;
            place.y = TrajetVoiture.HauteurSol(place, place.y) + 0.03f;
            v.Arreter();
            if (v.Corps) v.Corps.enabled = false;
            v.transform.SetPositionAndRotation(place, Quaternion.LookRotation(t.right));
            if (v.Corps) v.Corps.enabled = true;
        }

        // ───── La fenêtre d'essai ─────

        public string Etat
        {
            get
            {
                switch (EnCours)
                {
                    case Moment.Preparation: return "On met tout en place…";
                    case Moment.Perdue: return "Perdue : K.O.";
                    case Moment.Gagnee: return boucle && sansBetes ? "Parti avec tes hommes, sans bêtes : pas de Hill." : boucle ? "En ville : les Hill ne te font plus rien." : "Gagnée : à l'abattoir.";
                    case Moment.Ranch: return "Pas de livraison en cours : pas de Hill sur les routes.";
                }
                string s = $"En route : l'abattoir est à {Reste:0} m. " + (AuVolant ? $"{Mathf.Abs(pickUp.Vitesse) * 3.6f:0} km/h" : "À pied");
                return s + (AlAbri ? ". Les Hill n'approchent plus." : ".");
            }
        }

        public bool Prete => EnCours == Moment.Route;

        public void Recommencer()
        {
            if (EnCours == Moment.Preparation || !ecran || remorque.EnDescente) return;
            StopAllCoroutines();
            ecran.Fermer();
            if (boucle) { MenuNegociation.FermerMaintenant(); MenuDialogue.FermerMaintenant(); }
            StartCoroutine(Depart());
        }

        // Juste avant l'abattoir.
        public void EssaiAbattoir()
        {
            if (Prete) StartCoroutine(AllerDevantLAbattoir());
        }

        IEnumerator AllerDevantLAbattoir()
        {
            Degats.Actif = false;   // (le saut d'un point à l'autre n'est pas un choc)
            RamenerLeConvoi(arrivee.position - arrivee.forward * 38f, arrivee.rotation);
            Piste.Effacer();
            foreach (var e in escorte) e.Replacer();
            AuVolantMaintenant();
            yield return new WaitForSeconds(0.5f);
            if (Prete) Degats.Actif = true;
        }
    }
}
