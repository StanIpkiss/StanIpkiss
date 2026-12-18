using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace Ranch
{
    // Un PNJ TÉMOIN (Docs/Loi.md ; 2026-11-14, Benjamin : « un système de témoin, qui va servir pour un meurtre, etc. » ; « chaque PNJ peut
    // réagir différemment selon ses caractéristiques : appeler, fuir, vouloir confronter, s'en ficher »). Posé tout seul sur chaque PNJ
    // habillé au chargement d'une scène (comme RegardConversation) et sur les promeneurs. Il regarde les délits en cours (Delits.EnCours) :
    //  - il VOIT l'auteur s'il est assez près (moins loin la nuit), dans son champ de vision (son avant RÉEL : OrientationPnj), ou il
    //    l'ENTEND (tout près, ou le bruit du délit) ; rien entre eux (un mur, une maison) ; vu pendant `tempsPourReconnaitre` : un « ! »
    //    au-dessus de sa tête, il s'en souvient (souvenir « vu_delit ») et RÉAGIT, une fois par délit, selon son CARACTÈRE (CaracterePnj :
    //    les chances, puis un tirage) :
    //    · APPELER : il s'arrête, se tourne vers l'auteur, téléphone (geste, icône) `dureeAppelTemoin` ; fini : le délit est DÉNONCÉ ; il ne
    //      rappelle plus pour la même affaire. Pendant l'appel, [E] sur lui : SON dialogue (l'appel s'arrête pendant qu'on parle ; cartes
    //      « Il raccroche », « Le joueur lui arrache son téléphone », selon son caractère) ; sans dialogue : arracher le téléphone au
    //      hasard (il lâche, ou il se bat) ;
    //    · FUIR : il court loin de l'auteur, puis reprend sa vie ;
    //    · CONFRONTER : un sanguin vient se BATTRE (CombattantPnj) ; les autres viennent lui PARLER (son dialogue) ; sans dialogue, ou s'il
    //      ne l'atteint pas, il appelle ; s'il le revoit continuer ensuite, il appelle ;
    //    · S'EN FICHER : il a vu, il continue (il s'en souvient).
    //  - La victime d'une agression n'est pas témoin : elle se défend (CombattantPnj).
    public class TemoinPnj : MonoBehaviour
    {
        // Ce qu'il fait d'un délit : selon son caractère (le jeu), ou toujours la même chose (essais).
        public enum Choix { SelonSonCaractere, ToujoursAppeler, ToujoursFuir, ToujoursConfronter, ToujoursSenFicher }

        [Header("Ce qu'il voit")]
        [Tooltip("Il voit un délit jusqu'à cette distance (m), de jour.")]
        [SerializeField] float distanceVueJour = 35f;
        [Tooltip("La nuit, seulement jusqu'à cette distance (m).")]
        [SerializeField] float distanceVueNuit = 12f;
        [Tooltip("Son champ de vision : degrés de chaque côté de son avant.")]
        [SerializeField] float champ = 75f;
        [Tooltip("Tout près (m), il remarque l'auteur même dans son dos (il l'entend).")]
        [SerializeField] float distanceRemarque = 4f;
        [Tooltip("Il doit le voir ce temps (s) pour comprendre ce qui se passe.")]
        [SerializeField] float tempsPourReconnaitre = 0.6f;
        [Tooltip("La nuit : de cette heure…")]
        [SerializeField] float heureNuitDebut = 20.5f;
        [Tooltip("… à cette heure.")]
        [SerializeField] float heureNuitFin = 6f;

        [Header("Ce qu'il fait")]
        [Tooltip("Décoché : il ne voit rien (un PNJ qui ne doit jamais être témoin).")]
        [FormerlySerializedAs("appelle")]
        [SerializeField] bool reagit = true;
        [Tooltip("Selon son caractère (le jeu), ou toujours la même réaction (essais).")]
        [SerializeField] Choix reaction = Choix.SelonSonCaractere;
        [Tooltip("Il fuit jusqu'à cette distance (m) de l'auteur.")]
        [SerializeField] float distanceFuite = 18f;

        [Header("Lecture (en Play)")]
        [SerializeField] string etat = "rien vu";
        [SerializeField] string chances;

        const float Intervalle = 0.2f;
        public const string SouvenirDelit = "vu_delit";

        // Posé tout seul sur chaque PNJ habillé (pas le personnage de la cabine d'essayage ni ce qui est sous le joueur).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Brancher()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= Poser;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += Poser;
        }

        static void Poser(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
        {
            foreach (var apparence in FindObjectsByType<ApparencePnj>(FindObjectsSortMode.None))
            {
                if (apparence.GetComponentInParent<TemoinPnj>()) continue;
                if (apparence.GetComponentInParent<Mains>() || apparence.GetComponentInParent<Joueur>() || apparence.GetComponentInParent<CabineEssayage>()) continue;
                apparence.gameObject.AddComponent<TemoinPnj>();
            }
        }

        enum Etat { Rien, Appelle, Fuit, VaVoir, Parle }

        static ReglagesRanch Reglages => ReglagesRanch.Charges;
        float DureeAppel => Reglages ? Reglages.dureeAppelTemoin : 5f;

        Transform racine, tete;
        Animator animator;
        Temps temps;
        ActeDelit vise, acteEnCours;
        float vu, prochainRegard, debutEtat, prochainOrdre, finAppelA;
        Etat etatActuel;
        bool corpsPris;
        IconeAppel icone;
        Vector3 dernierBut;
        // les délits auxquels il a déjà réagi ; par CHOSE (la voiture, la victime) : ce dont il a parlé au joueur (le revoir continuer : il
        // appelle), ce qu'il a oublié, ce pour quoi il a déjà appelé (« une fois qu'ils ont appelé, ils ne doivent pas rappeler »)
        readonly HashSet<ActeDelit> reagis = new HashSet<ActeDelit>();
        readonly HashSet<object> confrontes = new HashSet<object>();
        readonly HashSet<object> pardonnes = new HashSet<object>();
        readonly HashSet<object> appelesPour = new HashSet<object>();
        readonly RaycastHit[] impacts = new RaycastHit[16];

        static object Cle(ActeDelit a) => a.objet ? (object)a.objet : a;

        // Il est pris par sa réaction (sa routine attend).
        public bool Occupe => etatActuel != Etat.Rien;
        public bool EnAppel => etatActuel == Etat.Appelle;
        // Lecture (essais) : ce qu'il fait, ses chances.
        public string EtatLu => etat;
        public string ChancesLues => chances;

        public static bool OccupeDe(Transform t)
        {
            var temoin = De(t);
            return (temoin && temoin.Occupe) || CombattantPnj.OccupeDe(t);
        }

        public static TemoinPnj De(Transform t)
        {
            var r = t ? DialoguePnj.RacineDe(t) : null;
            return r ? r.GetComponentInChildren<TemoinPnj>() : null;
        }

        void Start()
        {
            racine = DialoguePnj.RacineDe(transform);
            temps = FindAnyObjectByType<Temps>();
            chances = CaracterePnj.De(racine).TexteChances();
        }

        bool Nuit
        {
            get
            {
                if (!temps) return false;
                float h = temps.Heure % 24f;
                return h >= heureNuitDebut || h < heureNuitFin;
            }
        }

        Vector3 Yeux
        {
            get
            {
                if (!animator) animator = racine ? racine.GetComponentInChildren<Animator>() : null;
                if (!tete && animator && animator.isHuman) tete = animator.GetBoneTransform(HumanBodyBones.Head);
                return tete ? tete.position : racine.position + Vector3.up * 1.6f;
            }
        }

        CorpsPnj Corps => CorpsPnj.De(racine);
        CaracterePnj Caractere => CaracterePnj.De(racine);

        void Update()
        {
            if (!racine) return;
            switch (etatActuel)
            {
                case Etat.Appelle: SuivreAppel(); return;
                case Etat.Fuit: Fuir(); return;
                case Etat.VaVoir: AllerVoir(); return;
                case Etat.Parle: Parler(); return;
            }
            if (!reagit || Time.time < prochainRegard || CombattantPnj.OccupeDe(racine)) return;
            prochainRegard = Time.time + Intervalle;

            // le délit qu'il voit (pas encore dénoncé, et auquel il n'a pas déjà réagi, sauf s'il lui a parlé et que ça continue)
            ActeDelit voit = null;
            foreach (var acte in Delits.EnCours)
            {
                if (acte.denonce)
                {
                    if (acteMesure != acte) Mesurer(acte, "le délit était déjà dénoncé par un autre");
                    continue;
                }
                if (pardonnes.Contains(Cle(acte)) || appelesPour.Contains(Cle(acte))) continue;
                if (acte.victime && (acte.victime == racine || acte.victime.IsChildOf(racine))) continue;   // la victime se défend (CombattantPnj)
                if (reagis.Contains(acte) && !confrontes.Contains(Cle(acte))) continue;
                var motif = Pourquoi(acte);
                mVu = vu + Intervalle;
                Mesurer(acte, motif);   // (la phrase n'est fabriquée que si on la lit : BilanDe)
                if (motif == Motif.Voit) { voit = acte; break; }
            }

            if (voit == null)
            {
                vu = Mathf.Max(0f, vu - Intervalle);
                if (vu <= 0f) { vise = null; etat = "rien vu"; }
                return;
            }
            if (voit != vise) { vise = voit; vu = 0f; }
            vu += Intervalle;
            etat = $"voit : {voit.delit?.genre} ({vu:0.0} s)";
            if (vu >= tempsPourReconnaitre) Reagir(voit);
        }

        // ───── réagir ─────

        void Reagir(ActeDelit acte)
        {
            vu = 0f;
            vise = null;
            // (2026-11-29, Benjamin : « l'employé s'en va, il ne faut pas ») : l'employé d'une boutique du joueur ne fuit pas, n'appelle pas et
            // ne s'en mêle pas quand son patron se bat (contre ceux qui rackettent la boutique) : il reste à son poste
            if (CommerceAVendre.EstEmployeDuJoueur(racine)) { etat = "employé du joueur : reste à son poste"; return; }
            // il lui a déjà parlé (ou l'a frappé), et l'autre continue : il appelle
            if (confrontes.Remove(Cle(acte))) { reagis.Add(acte); Mesurer(acte, "l'a revu continuer → appelle"); Appeler(acte); return; }
            reagis.Add(acte);
            IconeAppel.Alerte(racine, 1.2f);
            var choix = Tirer();
            Retenir(choix);
            Mesurer(acte, $"L'A VU → {choix} ({Caractere.TexteChances()})");
            switch (choix)
            {
                case ReactionTemoin.Appeler: Appeler(acte); break;
                case ReactionTemoin.Fuir: CommencerFuite(acte); break;
                case ReactionTemoin.Confronter:
                    // un sanguin vient le battre, les autres lui parlent (2026-11-14, Benjamin : « ça dépend du tempérament : un PNJ
                    // agressif, dur, peut venir battre le joueur »)
                    if (Random.value < Caractere.ChanceSeBattre) CommencerBagarre(acte);
                    else CommencerConfrontation(acte);
                    break;
                default: etat = "a vu, s'en fiche"; break;
            }
        }

        // Ce qu'il a vu change ce qu'il pense du joueur (2026-11-14, Benjamin : « relier la mémoire » ; MemoirePnj) : il s'en souvient
        // (« vu_delit »), il lui fait moins confiance ; s'il a fui, il en a peur. Ses dialogues le lisent (« Sa confiance… », « Sa peur… »,
        // « Il vient de voir le joueur commettre un délit »).
        void Retenir(ReactionTemoin choix)
        {
            var dialogue = racine.GetComponentInChildren<DialoguePnj>();
            if (!dialogue) return;
            string id = dialogue.Identifiant;
            MemoirePnj.Retenir(id, SouvenirDelit, 0.6f);
            MemoirePnj.ChangerRelation(id, MemoirePnj.Sentiment.Confiance, -(Reglages ? Reglages.confiancePerdueTemoin : 10f));
            if (choix == ReactionTemoin.Fuir) MemoirePnj.ChangerRelation(id, MemoirePnj.Sentiment.Peur, Reglages ? Reglages.peurGagneeTemoin : 10f);
        }

        ReactionTemoin Tirer()
        {
            switch (reaction)
            {
                case Choix.ToujoursAppeler: return ReactionTemoin.Appeler;
                case Choix.ToujoursFuir: return ReactionTemoin.Fuir;
                case Choix.ToujoursConfronter: return ReactionTemoin.Confronter;
                case Choix.ToujoursSenFicher: return ReactionTemoin.SenFicher;
                default: return Caractere.TirerReaction();
            }
        }

        void Passer(Etat e)
        {
            etatActuel = e;
            debutEtat = Time.time;
        }

        // debout, il s'arrête et se tourne ; assis ou occupé (RegardConversation), il reste comme il est
        bool PrendreLeCorps()
        {
            var regard = racine.GetComponentInChildren<RegardConversation>();
            if (regard && regard.ResteASonAction) return false;
            if (!corpsPris) Corps.Suspendre();
            corpsPris = true;
            return true;
        }

        void RendreLeCorps()
        {
            if (!corpsPris) return;
            corpsPris = false;
            Corps.Courir(false);
            Corps.Reprendre();
        }

        // ───── APPELER ─────

        void Appeler(ActeDelit acte)
        {
            acteEnCours = acte;
            Passer(Etat.Appelle);
            finAppelA = Time.time + DureeAppel;
            etat = $"appelle : {acte.delit?.genre}";
            if (icone) Destroy(icone.gameObject);
            icone = IconeAppel.Montrer(racine);   // le joueur voit qu'il appelle (2026-11-14, Benjamin : « aucun feedback »)
            if (PrendreLeCorps())
            {
                Corps.Courir(false);
                if (acte.auteur) Corps.FaireFace(acte.auteur.position - racine.position);
            }
            // le geste : il sort son téléphone et le garde à l'oreille jusqu'à la fin de l'appel (SuivreAppel)
            var geste = GestePnj.De(racine);
            if (geste && acte.auteur) geste.Telephoner(racine, acte.auteur, 9999f, () => FinAppel(acte));
        }

        // Au bout de `dureeAppelTemoin`, il raccroche et le délit est dénoncé (la police : plus tard, Sauvegardes/Police-retiree).
        void SuivreAppel()
        {
            if (Time.time < finAppelA) return;
            var geste = GestePnj.De(racine);
            if (geste && geste.EnCours) { geste.Raccrocher(); finAppelA = float.MaxValue; return; }   // « fini » viendra du geste
            FinAppel(acteEnCours);   // sans squelette : tout de suite
        }

        void FinAppel(ActeDelit acte)
        {
            if (etatActuel != Etat.Appelle) return;
            if (icone) Destroy(icone.gameObject);
            icone = null;
            etat = "a appelé";
            Passer(Etat.Rien);
            if (acte != null) appelesPour.Add(Cle(acte));   // il ne rappellera pas pour ça
            Delits.Denoncer(acte, this);
            RendreLeCorps();
        }

        // L'appel s'arrête sans rien dénoncer (il a raccroché, on le frappe).
        void ArreterAppel(string pourquoi)
        {
            var geste = GestePnj.De(racine);
            if (geste) geste.CouperAppel();
            if (icone) Destroy(icone.gameObject);
            icone = null;
            if (acteEnCours != null) pardonnes.Add(Cle(acteEnCours));
            etat = pourquoi;
            Mesurer(acteEnCours, pourquoi);
            Passer(Etat.Rien);
            RendreLeCorps();
        }

        // On le frappe pendant son appel : il lâche l'appel (il se défend : CombattantPnj).
        public void Interrompre()
        {
            if (EnAppel) ArreterAppel("frappé pendant son appel");
            else if (etatActuel != Etat.Rien) { Passer(Etat.Rien); RendreLeCorps(); }
        }

        // A-t-il un dialogue (pour venir parler au joueur) ?
        bool ADialogue
        {
            get
            {
                var d = racine ? racine.GetComponentInChildren<DialoguePnj>() : null;
                if (d) return d.PeutParler;
                var vendeur = racine ? racine.GetComponent<VendeurMenu>() : null;
                var apparence = racine ? racine.GetComponentInChildren<ApparencePnj>() : null;
                return vendeur && apparence && apparence.Profil && apparence.Profil.dialogue;
            }
        }

        // ───── FUIR ─────

        void CommencerFuite(ActeDelit acte)
        {
            acteEnCours = acte;
            Passer(Etat.Fuit);
            etat = "fuit";
            if (!PrendreLeCorps()) { Passer(Etat.Rien); return; }
            Corps.Courir(true);
            Corps.AllerA(PointDeFuite(acte));
        }

        // Loin de l'auteur, sur un sol libre (en face de lui, sinon un peu de côté).
        Vector3 PointDeFuite(ActeDelit acte)
        {
            var depuis = acte != null && acte.auteur ? acte.auteur.position : racine.position - Corps.Avant;
            var dir = Vector3.ProjectOnPlane(racine.position - depuis, Vector3.up);
            if (dir.sqrMagnitude < 0.01f) dir = -Corps.Avant;
            dir.Normalize();
            var ignores = new[] { racine };
            foreach (float angle in new[] { 0f, 30f, -30f, 60f, -60f, 90f, -90f })
            {
                var p = racine.position + Quaternion.AngleAxis(angle, Vector3.up) * dir * distanceFuite;
                p = QuartierResidentiel.AuSol(p, racine.position.y);
                if (Chemin.Libre(p, 0.3f, ignores)) return p;
            }
            return racine.position + dir * distanceFuite * 0.5f;
        }

        void Fuir()
        {
            if (!Corps.Arrive && Time.time - debutEtat < 12f) return;
            etat = "a fui";
            Passer(Etat.Rien);
            RendreLeCorps();
        }

        // ───── CONFRONTER : se battre (sanguin) ou parler ─────

        Mains mainsCache;   // les mains du joueur (re-cherchées si détruites)

        void CommencerBagarre(ActeDelit acte)
        {
            if (acte != null) confrontes.Add(Cle(acte));   // après la bagarre, s'il le revoit recommencer : il appelle
            Bagarre(acte);
        }

        void Bagarre(ActeDelit acte)
        {
            etat = "se bat";
            var mains = FindAnyObjectByType<Mains>();
            var combattant = CombattantPnj.De(racine);
            if (combattant && acte?.auteur) combattant.Engager(acte.auteur, mains);
            else Appeler(acte);
        }

        void CommencerConfrontation(ActeDelit acte)
        {
            acteEnCours = acte;
            Passer(Etat.VaVoir);
            etat = "va voir le joueur";
            prochainOrdre = 0f;
            if (!PrendreLeCorps()) { Appeler(acte); return; }   // assis : il ne se lève pas, il appelle
        }

        void AllerVoir()
        {
            var acte = acteEnCours;
            if (!mainsCache) mainsCache = FindAnyObjectByType<Mains>();   // cherché une fois, pas à chaque image
            var mains = mainsCache;
            var joueur = acte?.auteur;
            // il ne l'atteint pas (en voiture, trop loin, trop long) : il appelle
            if (!joueur || !mains || mains.Vehicule || Time.time - debutEtat > 12f) { RendreLeCorps(); Appeler(acte); return; }
            var vers = Vector3.ProjectOnPlane(racine.position - joueur.position, Vector3.up);
            if (vers.magnitude <= 2.2f)
            {
                var dialogue = racine.GetComponentInChildren<DialoguePnj>();
                if (!ADialogue) { RendreLeCorps(); Appeler(acte); return; }
                confrontes.Add(Cle(acte));
                Corps.Arreter();
                Passer(Etat.Parle);
                etat = "parle au joueur";
                var vendeur = racine.GetComponent<VendeurMenu>();
                if (vendeur) vendeur.Aborder(mains);
                else if (dialogue) dialogue.Interagir(mains);
                return;
            }
            // il marche vers lui (le but suit le joueur)
            var but = joueur.position + vers.normalized * 1.6f;
            if (Time.time >= prochainOrdre || (but - dernierBut).sqrMagnitude > 1f)
            {
                prochainOrdre = Time.time + 0.5f;
                dernierBut = but;
                but.y = racine.position.y;
                Corps.AllerA(but, -vers);
            }
        }

        void Parler()
        {
            if (DialoguePnj.Parle(racine) || Time.time - debutEtat < 0.5f) return;
            // la conversation est finie : il reprend sa vie (s'il revoit le joueur continuer, il appelle)
            etat = "lui a parlé";
            Passer(Etat.Rien);
            RendreLeCorps();
        }

        // ───── depuis son dialogue (cartes « Les témoins ») ─────

        // Il appelle maintenant, pour ce qu'il vient de voir.
        public void AppelerDepuisDialogue()
        {
            var acte = acteEnCours;
            if (acte == null || acte.denonce || EnAppel) return;
            if (etatActuel == Etat.Parle) RendreLeCorps();
            Appeler(acte);
        }

        // Il oublie ce qu'il a vu (le joueur l'a payé, l'a convaincu ou lui a fait peur) : plus d'appel pour ce délit.
        public void Oublier()
        {
            if (acteEnCours != null) { pardonnes.Add(Cle(acteEnCours)); confrontes.Remove(Cle(acteEnCours)); }
            var dialogue = racine ? racine.GetComponentInChildren<DialoguePnj>() : null;
            if (dialogue) MemoirePnj.Oublier(dialogue.Identifiant, SouvenirDelit);
            if (EnAppel) ArreterAppel("a oublié, il raccroche");
            etat = "a oublié";
        }

        // Essai (EssaiTemoins) : il oublie tout, pour revoir la scène.
        public void EssaiRemettre()
        {
            reagis.Clear();
            confrontes.Clear();
            pardonnes.Clear();
            appelesPour.Clear();
            var geste = racine ? GestePnj.De(racine) : null;
            if (geste) geste.CouperAppel();
            if (icone) Destroy(icone.gameObject);
            icone = null;
            if (etatActuel != Etat.Rien) RendreLeCorps();
            Passer(Etat.Rien);
            etat = "rien vu";
            if (racine) chances = Caractere.TexteChances();
            var combattant = racine ? racine.GetComponent<CombattantPnj>() : null;
            if (combattant) combattant.Remettre();
        }

        // ───── voir ─────

        bool Voit(ActeDelit acte) => Pourquoi(acte) == Motif.Voit;

        // Ce qui empêche (ou non) de voir l'auteur ; Texte : une phrase déjà écrite (raisonActe).
        enum Motif { Texte, Voit, SansAuteur, TropLoin, PasDeCeCote, Cache }

        // Les chiffres du dernier motif, pour fabriquer la phrase seulement à la lecture (BilanDe).
        float mDistance, mPortee, mAngle, mEntend, mVu;
        bool mNuit;
        string mObstacle;

        // MESURE (2026-11-14, Benjamin : « il n'y a qu'un PNJ qui me voit ») : ce qui l'empêche de voir l'auteur (Voit : il le voit).
        // Aucune chaîne fabriquée ici (appelé toutes les 0,2 s par PNJ et par délit) : on garde les chiffres.
        Motif Pourquoi(ActeDelit acte)
        {
            if (!acte.auteur) return Motif.SansAuteur;
            var yeux = Yeux;
            var cible = acte.auteur.position + Vector3.up * 1.2f;
            var vers = cible - yeux;
            float distance = vers.magnitude;
            bool nuit = Nuit;
            float portee = nuit ? distanceVueNuit : distanceVueJour;
            mDistance = distance; mPortee = portee; mNuit = nuit;
            if (distance > portee) return Motif.TropLoin;
            var plat = Vector3.ProjectOnPlane(vers, Vector3.up);
            var avant = OrientationPnj.Avant(animator, racine);
            float angle = Vector3.Angle(avant, plat);
            // il l'ENTEND (tout près, ou le bruit du délit : forcer une portière) : il se retourne, l'angle ne compte plus
            float entend = Mathf.Max(distanceRemarque, acte.delit != null ? acte.delit.bruit : 0f);
            mAngle = angle; mEntend = entend;
            if (distance > entend && angle > champ) return Motif.PasDeCeCote;
            var obstacle = Obstacle(yeux, cible, acte);
            mObstacle = obstacle ? obstacle.name : null;   // le nom figé : un obstacle détruit ensuite garde son nom dans le bilan
            return obstacle ? Motif.Cache : Motif.Voit;
        }

        // Ce qui cache l'auteur : le premier obstacle touché, s'il n'est ni lui ni ce qu'il vole (null : rien ne le cache).
        Transform Obstacle(Vector3 de, Vector3 a, ActeDelit acte)
        {
            var vers = a - de;
            float d = vers.magnitude;
            int n = Physics.RaycastNonAlloc(de, vers / d, impacts, d, ~0, QueryTriggerInteraction.Ignore);
            float plusProche = d;
            Transform obstacle = null;
            for (int i = 0; i < n; i++)
            {
                var t = impacts[i].transform;
                if (t == racine || t.IsChildOf(racine)) continue;
                if (impacts[i].distance < plusProche) { plusProche = impacts[i].distance; obstacle = t; }
            }
            if (!obstacle) return null;
            if (obstacle == acte.auteur || obstacle.IsChildOf(acte.auteur) || acte.auteur.IsChildOf(obstacle)) return null;
            if (acte.objet && (obstacle == acte.objet || obstacle.IsChildOf(acte.objet))) return null;
            if (acte.victime && (obstacle == acte.victime || obstacle.IsChildOf(acte.victime))) return null;
            return obstacle;
        }

        // Ce que la mesure a vu pendant ce délit : sa réaction, sinon la dernière raison de ne pas voir.
        string raisonActe;
        Motif motifActe;
        ActeDelit acteMesure;
        public string BilanDe(ActeDelit acte)
        {
            if (!isActiveAndEnabled) return "pas là (chez lui, ou désactivé)";
            if (acteMesure != acte) return "rien regardé (sa routine, ou déjà occupé)";
            switch (motifActe)
            {
                case Motif.SansAuteur: return "pas d'auteur";
                case Motif.Voit: return $"le voit ({mVu:0.0} s)";
                case Motif.TropLoin: return $"trop loin ({mDistance:0} m > {mPortee:0} m{(mNuit ? ", nuit" : "")})";
                case Motif.PasDeCeCote: return $"ne regarde pas par là ({mAngle:0}° > {champ:0}°, à {mDistance:0} m ; entend à {mEntend:0} m)";
                case Motif.Cache: return $"caché par « {mObstacle ?? "?"} » (à {mDistance:0} m)";
            }
            if (string.IsNullOrEmpty(raisonActe)) return "rien regardé (sa routine, ou déjà occupé)";
            return raisonActe;
        }

        void Mesurer(ActeDelit acte, string raison)
        {
            acteMesure = acte;
            motifActe = Motif.Texte;
            raisonActe = raison;
        }

        // Même chose avec un motif de vue : sa phrase n'est écrite qu'à la lecture.
        void Mesurer(ActeDelit acte, Motif motif)
        {
            acteMesure = acte;
            motifActe = motif;
        }

        // (2026-11-17, relecture) Désactivé ou détruit en tenant le corps (appel, fuite, venir parler) : le corps est rendu (les prises
        // sont comptées : sans ça, il restait suspendu pour toujours), son icône d'appel part, et il n'est plus occupé (son cerveau
        // attendait la fin de son occupation).
        void OnDisable()
        {
            if (etatActuel != Etat.Rien) Passer(Etat.Rien);
            if (icone) Destroy(icone.gameObject);
            icone = null;
            if (!corpsPris) return;
            corpsPris = false;
            // le corps qui existe (jamais en ajouter un pendant une destruction : CorpsPnj.De en poserait un)
            var c = racine ? DialoguePnj.RacineDe(racine).GetComponent<CorpsPnj>() : null;
            if (!c) return;
            c.Courir(false);
            c.Reprendre();
        }

        void OnDestroy()
        {
            if (icone) Destroy(icone.gameObject);
        }
    }
}
