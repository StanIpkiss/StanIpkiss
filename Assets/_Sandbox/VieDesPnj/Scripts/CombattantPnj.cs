using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Un PNJ qui SE BAT (Docs/Combat.md ; 2026-11-14, Benjamin : « le PNJ doit vraiment se battre, donc il faut un système de combat » ; « un
    // PNJ agressif, dur, peut venir battre le joueur ») : posé tout seul (CombattantPnj.De) sur un PNJ qu'on frappe ou qui attaque. Les
    // animations sont les vraies du contrôleur (Fight_idle_1, Jab_1, Punch_1, Hit, Dying_1) ; ses déplacements passent par son corps
    // (CorpsPnj). Sa vie : Vie.
    //  - FRAPPÉ par le joueur (PrendreCoup) : il perd de la vie (garde levée selon son caractère : moins) ; c'est une AGRESSION (un délit :
    //    les autres témoins réagissent) ; s'il ne se battait pas, il choisit : se défendre (CaracterePnj.ChanceSeBattre, un peu plus quand
    //    on le frappe) ou fuir ; un témoin qui appelait lâche son appel.
    //  - EN COMBAT (Engager) : il court jusqu'au joueur, se met en garde, frappe toutes les 1 à 1,8 s (plus vite s'il est sanguin) ; le coup
    //    touche si le joueur est encore à portée (Vie du joueur : `degatsPoingPnj`) ; il abandonne si le joueur part loin ou monte en
    //    voiture ; il FUIT quand sa vie passe sous son seuil (plus haut s'il a peur) ; joueur K.O. : il a gagné, il s'en va.
    //  - K.O. : au sol (Dying_1) `dureeKO`, puis il se relève et s'éloigne.
    public class CombattantPnj : MonoBehaviour
    {
        enum Etat { Rien, Combat, Fuite, KO }

        static readonly int EtatGarde = Animator.StringToHash("Fight_idle_1"), EtatJab = Animator.StringToHash("Jab_1"),
            EtatPunch = Animator.StringToHash("Punch_1"), EtatHit = Animator.StringToHash("Hit"), EtatKO = Animator.StringToHash("Dying_1"),
            EtatDeplacement = Animator.StringToHash("Deplacement");

        [Header("Lecture (en Play)")]
        [SerializeField] string etat = "calme";

        Etat etatActuel;
        Transform adversaire;
        Mains mainsAdversaire;
        Vie vie;
        Animator animator;
        CorpsPnj corps;
        float debut, prochainCoup, impactA = -1f, finGeste, prochainOrdre, derniereAgression = -10f;
        bool corpsPris, enGarde, droit;
        Vector3 dernierBut;

        static ReglagesRanch R => ReglagesRanch.Charges;
        public const string SouvenirFrappe = "frappe_par_joueur";
        Transform dernierFrappeur;

        public bool EnCombat => etatActuel == Etat.Combat;

        // (2026-12-03, Benjamin : « dans une bagarre, il ne faut pas pouvoir parler et dialoguer ; là, tu ne peux plus riposter » : un
        // dialogue ouvert bloque les poings) : quelqu'un se bat-il contre le joueur en ce moment ? (DialoguePnj : aucune conversation alors)
        static readonly HashSet<CombattantPnj> engages = new HashSet<CombattantPnj>();
        public static bool QuelquUnSeBatContreLeJoueur
        {
            get
            {
                engages.RemoveWhere(c => !c || !c.EnCombat || !c.mainsAdversaire);
                return engages.Count > 0;
            }
        }

        public bool Occupe => etatActuel != Etat.Rien;
        // Il a perdu (il fuit, ou il est au sol).
        public bool Battu => etatActuel == Etat.Fuite || etatActuel == Etat.KO;

        // Le combattant de ce PNJ (posé s'il manque) ; null si ce n'est pas un PNJ (le joueur, un mur, une bête).
        public static CombattantPnj De(Transform t)
        {
            if (!t || t.GetComponentInParent<Joueur>()) return null;
            var racine = DialoguePnj.RacineDe(t);
            var c = racine.GetComponent<CombattantPnj>();
            if (c) return c;
            bool pnj = racine.GetComponent<VendeurMenu>() || racine.GetComponent<CorpsPnj>()
                       || LuiMeme(racine, racine.GetComponentInChildren<ApparencePnj>()) || LuiMeme(racine, racine.GetComponentInChildren<TemoinPnj>());
            return pnj ? racine.gameObject.AddComponent<CombattantPnj>() : null;
        }

        // (2026-12-27, 17e essai de Benjamin : « la voiture, elle faisait que des tonneaux ») Celui trouvé sous cet objet est-il cet objet, ou seulement ASSIS
        // DEDANS ? Une balle dans la caisse d'un pick-up trouvait son passager : la voiture devenait « un PNJ », avec une vie, et s'enfuyait en courant.
        static bool LuiMeme(Transform racine, Component trouve)
        {
            if (!trouve || racine.GetComponent<Vehicule>() || racine.GetComponent<Remorque>()) return false;
            var assis = trouve.GetComponentInParent<PoseAssisePnj>();
            return !(assis && assis.enabled && assis.transform != racine && assis.transform.IsChildOf(racine));
        }

        public static bool OccupeDe(Transform t)
        {
            var r = t ? DialoguePnj.RacineDe(t) : null;
            var c = r ? r.GetComponent<CombattantPnj>() : null;
            return c && c.Occupe;
        }

        void Awake()
        {
            vie = Vie.De(this);
            vie.Touche += Touche;
            vie.KoDebut += TomberKO;
            vie.KoFin += Relever;
            vie.Meurt += Mourir;
        }

        Animator Anim => animator ? animator : animator = GetComponentInChildren<Animator>();
        CorpsPnj Corps => corps ? corps : corps = CorpsPnj.De(transform);
        CaracterePnj Caractere => CaracterePnj.De(transform);

        // ───── ce que les autres demandent ─────

        // Assis dans un véhicule : il ne peut ni se battre, ni fuir, ni tomber par terre (2026-12-27, les balles à travers la vitre).
        PoseAssisePnj SurSonSiege => TryGetComponent(out PoseAssisePnj p) && p.enabled ? p : null;

        // Le joueur le frappe (arme : une balle, 2026-11-30 : elle peut TUER, Vie.Mort ; un K.O. au sol peut encore être tué).
        public void PrendreCoup(float degats, Transform frappeur, Mains mains, bool arme = false)
        {
            if (vie.Mort || (etatActuel == Etat.KO && !arme)) return;
            // une agression (un délit que les autres voient), une fois toutes les 2 s ; une balle s'entend de loin
            if (Time.time - derniereAgression > 2f)
            {
                derniereAgression = Time.time;
                var clan = StatutSocial.ClanIci(this);
                Delits.Ponctuel(arme ? new Delit(GenreDelit.Agression, clan, clan == Clan.Aucun ? 0f : 10f, 40f)
                                     : new Delit(GenreDelit.Agression, clan, clan == Clan.Aucun ? 0f : 5f, 10f), frappeur, 1.5f, transform);
            }
            // il s'en souvient : il a peur du joueur, il s'en méfie (sa mémoire ; ses dialogues le lisent)
            var dialogue = GetComponentInChildren<DialoguePnj>();
            if (dialogue && frappeur && frappeur.GetComponentInParent<Joueur>())
            {
                MemoirePnj.Retenir(dialogue.Identifiant, SouvenirFrappe, 0.8f);
                MemoirePnj.ChangerRelation(dialogue.Identifiant, MemoirePnj.Sentiment.Peur, R ? R.peurFrappe : 15f);
                MemoirePnj.ChangerRelation(dialogue.Identifiant, MemoirePnj.Sentiment.Confiance, -(R ? R.confianceFrappe : 20f));
            }
            dernierFrappeur = frappeur;
            // en combat, il pare parfois (selon son caractère)
            bool pare = EnCombat && !arme && Random.value < ChanceGarde;
            vie.Garde = pare;
            parBalle = arme;
            vie.Encaisser(degats, frappeur, arme);
            vie.Garde = false;
            parBalle = false;
            if (vie.EstKO || SurSonSiege) return;
            // (2026-11-30) il tient une arme (ArmePnj) : il encaisse, mais ne part ni aux poings ni en courant ; c'est celui qui le
            // commande qui décide
            if (ArmePnj.Tient(transform) || HommeDeMain.Ami(transform)) return;
            // une balle : on ne charge pas un homme armé à mains nues ; il fuit (sauf ceux qui ne fuient jamais)
            if (arme && !NeFuitPas && etatActuel == Etat.Combat) { Fuir(frappeur); return; }
            if (etatActuel != Etat.Rien) return;
            // un témoin qui appelait lâche son appel
            var temoin = TemoinPnj.De(transform);
            if (temoin) temoin.Interrompre();
            // il se défend, ou il fuit (une balle : il fuit)
            if (NeFuitPas || (!arme && Random.value < Mathf.Clamp01(Caractere.ChanceSeBattre * 1.3f))) Engager(frappeur, mains);
            else Fuir(frappeur);
        }

        // Il se bat contre lui.
        public void Engager(Transform contre, Mains mains)
        {
            if (!contre || etatActuel == Etat.KO) return;
            adversaire = contre;
            mainsAdversaire = mains;
            etatActuel = Etat.Combat;
            if (mains) engages.Add(this);
            debut = Time.time;
            prochainCoup = Time.time + 0.6f;
            enGarde = false;
            etat = "se bat";
            PrendreCorps();
        }

        // ───── chaque image ─────

        float ChanceGarde => 0.15f + Caractere.peur / 400f + Caractere.temperament / 500f;
        // Il ne fuit jamais et répond toujours aux coups : il se bat jusqu'au K.O. (les hommes des Hill, 2026-11-25).
        public bool NeFuitPas { get; set; }
        float SeuilFuite => NeFuitPas ? 0f : 0.15f + Caractere.peur / 400f;   // sa vie sous cette part : il fuit

        void Update()
        {
            if (impactA >= 0f && Time.time >= impactA) { impactA = -1f; ToucherAdversaire(); }
            RevenirApresUnCoup();
            switch (etatActuel)
            {
                case Etat.Combat: Combattre(); break;
                case Etat.Fuite:
                    if (Corps.Arrive || Time.time - debut > 10f) Finir("s'est enfui");
                    break;
            }
        }

        void Combattre()
        {
            var vieAdversaire = adversaire ? Vie.De(adversaire) : null;
            if (!adversaire || (mainsAdversaire && mainsAdversaire.Vehicule) || Time.time - debut > 45f) { Finir("abandonne"); return; }
            if (vieAdversaire && vieAdversaire.EstKO) { Finir("a gagné"); return; }
            if (vie.Part < SeuilFuite) { Fuir(adversaire); return; }

            var vers = Vector3.ProjectOnPlane(transform.position - adversaire.position, Vector3.up);
            float distance = vers.magnitude;
            if (distance > 15f) { Finir("l'a perdu de vue"); return; }

            if (distance > 1.5f)
            {
                // il va vers lui (en courant s'il est loin) : d'abord sortir de la pose de combat (sinon il glisse)
                if (Time.time < finGeste) return;
                if (horsDeplacement) Jouer(EtatDeplacement, 0.15f);
                enGarde = false;
                Corps.Courir(distance > 4f);
                var but = adversaire.position + vers.normalized * 1.2f;
                if (Time.time >= prochainOrdre || (but - dernierBut).sqrMagnitude > 0.5f)
                {
                    prochainOrdre = Time.time + 0.3f;
                    dernierBut = but;
                    but.y = transform.position.y;
                    Corps.AllerA(but, -vers);
                }
                return;
            }

            // au contact : face à lui (pivot vif, sans pas de rotation), en garde, il frappe
            Corps.Courir(false);
            Corps.FaireFace(-vers, true);
            if (Time.time < finGeste) return;
            if (!enGarde) { Jouer(EtatGarde, 0.15f); enGarde = true; }
            if (Time.time >= prochainCoup)
            {
                droit = !droit;
                Jouer(droit ? EtatPunch : EtatJab, 0.06f);
                finGeste = Time.time + 0.7f;
                impactA = Time.time + 0.3f;
                enGarde = false;
                float vif = Caractere.temperament / 100f;
                prochainCoup = Time.time + Mathf.Lerp(1.8f, 1f, vif) * Random.Range(0.85f, 1.15f);
            }
        }

        // Un coup (reçu ou donné) joue une seule fois : à la fin, il revient en garde (au contact, en combat) ou à son déplacement (marcher,
        // courir) ; hors combat, jamais dans une pose de combat (2026-11-14, Benjamin : « quand il est frappé, il ne marche plus, ses
        // animations de course ne fonctionnent plus »).
        void RevenirApresUnCoup()
        {
            var a = Anim;
            if (!a || !a.isActiveAndEnabled || etatActuel == Etat.KO || a.IsInTransition(0)) return;
            var info = a.GetCurrentAnimatorStateInfo(0);
            int h = info.shortNameHash;
            // il marche ou court, hors combat : ses jambes d'abord (le coup reçu dure 1,8 s : il glissait, figé dans cette pose)
            if (h == EtatHit && etatActuel == Etat.Rien && !Corps.CheminFini) { Jouer(EtatDeplacement, 0.15f); return; }
            bool auContact = EnCombat && adversaire && Vector3.Distance(adversaire.position, transform.position) <= 1.7f;
            if ((h == EtatHit || h == EtatJab || h == EtatPunch) && info.normalizedTime >= 0.9f)
            {
                Jouer(auContact ? EtatGarde : EtatDeplacement, 0.15f);
                enGarde = auContact;
            }
            else if (h == EtatGarde && !auContact)
            {
                Jouer(EtatDeplacement, 0.15f);
                enGarde = false;
            }
        }

        void ToucherAdversaire()
        {
            if (!EnCombat || !adversaire) return;
            if (Vector3.Distance(adversaire.position, transform.position) > 2f) return;   // il a reculé : raté
            var v = Vie.De(adversaire);
            if (v) v.Encaisser(R ? R.degatsPoingPnj : 12f, transform);
        }

        void Fuir(Transform loinDe)
        {
            etatActuel = Etat.Fuite;
            debut = Time.time;
            etat = "fuit";
            enGarde = false;
            PrendreCorps();
            Jouer(EtatDeplacement, 0.2f);
            var dir = Vector3.ProjectOnPlane(transform.position - (loinDe ? loinDe.position : transform.position - transform.forward), Vector3.up).normalized;
            var p = QuartierResidentiel.AuSol(transform.position + dir * 15f, transform.position.y);
            Corps.Courir(true);
            Corps.AllerA(p);
        }

        // Il arrête de se battre aux poings (il sort une arme : ArmePnj).
        public void Cesser(string pourquoi) { if (etatActuel == Etat.Combat || etatActuel == Etat.Fuite) Finir(pourquoi); }

        void Finir(string pourquoi)
        {
            etatActuel = Etat.Rien;
            etat = pourquoi;
            enGarde = false;
            impactA = -1f;
            Jouer(EtatDeplacement, 0.25f);
            RendreCorps();
        }

        // ───── coups reçus, K.O. ─────

        // Un coup reçu (2026-11-14, Benjamin : « quand on tape, il faut un feedback de hit : qu'il est touché ») : il encaisse (Hit), recule
        // d'un pas sous le choc, et se tourne vers celui qui l'a frappé.
        bool parBalle;
        void Touche(float degats, Transform frappeur)
        {
            if (vie.EstKO) return;
            if (SurSonSiege is { } siege) { if (frappeur) siege.Sursauter(frappeur.position); return; }
            if (vie.Valeur <= 0f) return;   // (il tombe : pas de geste avant)
            // une balle, sur un homme qui ne fuit pas : le buste part avec ; en mouvement, il continue sur ses jambes
            if (parBalle && NeFuitPas && frappeur)
            {
                Corps.Sursauter(frappeur.position);
                if (!Corps.CheminFini || Corps.Vitesse > 0.5f || HommeDeMain.Ami(transform)) return;   // (l'homme de John riposte : pas figé dans ce geste)
            }
            Jouer(EtatHit, 0.05f);
            finGeste = Time.time + 0.45f;
            enGarde = false;
            impactA = -1f;   // un coup reçu coupe le sien
            if (frappeur)
            {
                Corps.Reculer(frappeur.position, parBalle ? 0.15f : 0.35f);
                if (EnCombat) Corps.FaireFace(frappeur.position - transform.position, true);   // (en fuite : il continue de fuir)
            }
        }

        void TomberKO()
        {
            etatActuel = Etat.KO;
            etat = "K.O.";
            // le joueur l'a mis K.O. : une bagarre gagnée, ça se sait (la renommée) ; pas un mort (ce n'est pas une bagarre)
            if (!vie.Mort && dernierFrappeur && dernierFrappeur.GetComponentInParent<Joueur>())
                Renommee.Changer(dernierFrappeur, R ? R.renommeeBagarreGagnee : 1f);
            impactA = -1f;
            PrendreCorps();
            var arme = ArmePnj.Sur(transform);
            if (arme) arme.Lacher(SensDuCoup * 0.8f);
            if (SurSonSiege is { } siege) { siege.Seffondrer(); return; }
            elan = vie.Mort ? Vector3.ClampMagnitude(Corps.Avant * Corps.Vitesse, 4f) : Vector3.zero;
            Corps.Arreter();
            Corps.Courir(false);
            if (!vie.Mort) Jouer(EtatKO, 0.1f);   // (mort : Mourir, tout de suite après)
        }

        Vector3 elan;
        Vector3 SensDuCoup => dernierFrappeur ? Vector3.ProjectOnPlane(transform.position - dernierFrappeur.position, Vector3.up).normalized : -Corps.Avant;

        // (2026-12-27, Benjamin : « un rigid body et pas une animation », « instantané ») il s'écroule, corps physique ; sans les os qu'il faut : l'animation.
        void Secrouler()
        {
            if (SurSonSiege) return;
            AssisePnj.Colliders(transform, false);   // (sa capsule debout)
            if (!CorpsFauche.Tomber(transform, SensDuCoup, elan)) Jouer(EtatKO, 0.05f);
        }

        // MORT (2026-11-30, l'arme de poing) : il s'écroule et reste au sol ; plus rien ne le fait bouger, parler ni regarder ;
        // c'est un MEURTRE (les témoins le voient et l'entendent de loin ; le shérif, plus tard).
        void Mourir()
        {
            if (etatActuel != Etat.KO) TomberKO();
            etat = "mort";
            if (!TryGetComponent(out CorpsFauche _)) Secrouler();
            Debug.Log($"Ranch : {name} est mort.", this);
            if (dernierFrappeur && dernierFrappeur.GetComponentInParent<Joueur>())
            {
                var clan = StatutSocial.ClanIci(this);
                Delits.Ponctuel(new Delit(GenreDelit.Meurtre, clan, clan == Clan.Aucun ? 0f : 30f, 40f), dernierFrappeur, 3f, transform);
            }
            var racine = DialoguePnj.RacineDe(transform);
            eteints.Clear();
            foreach (var b in racine.GetComponentsInChildren<MonoBehaviour>(true))
                if (b.enabled && (b is RegardConversation || b is TemoinPnj || b is CerveauPnj || b is FlanerPnj || b is DialoguePnj || b is RoutineCommercant))
                {
                    b.enabled = false;
                    eteints.Add(b);
                }
        }

        // ce que sa mort a éteint (l'essai le relève : Remettre)
        readonly System.Collections.Generic.List<MonoBehaviour> eteints = new System.Collections.Generic.List<MonoBehaviour>();

        void Relever()
        {
            Jouer(EtatDeplacement, 0.4f);
            etatActuel = Etat.Rien;
            // sonné, il s'éloigne
            if (adversaire) Fuir(adversaire);
            else Finir("s'est relevé");
        }

        // ───── le corps ─────

        bool horsDeplacement;   // une pose ou un coup joue (pas le déplacement)

        void Jouer(int etatAnim, float transition)
        {
            var a = Anim;
            if (!a || !a.isActiveAndEnabled || !a.HasState(0, etatAnim)) return;
            a.speed = 1f;
            a.CrossFadeInFixedTime(etatAnim, transition, 0, 0f);
            horsDeplacement = etatAnim != EtatDeplacement;
        }

        void PrendreCorps()
        {
            if (corpsPris) return;
            corpsPris = true;
            Corps.Suspendre();
        }

        void RendreCorps()
        {
            if (!corpsPris) return;
            corpsPris = false;
            Corps.Courir(false);
            Corps.Reprendre();
        }

        // (2026-11-17, relecture) Désactivé ou détruit en tenant le corps (combat, fuite, K.O.) : le corps est rendu (les prises sont
        // comptées : sans ça, il restait suspendu pour toujours) et il n'est plus occupé (son cerveau attendait la fin du combat).
        void OnDisable()
        {
            engages.Remove(this);
            etatActuel = Etat.Rien;
            etat = "calme";
            enGarde = false;
            impactA = -1f;
            if (!corpsPris) return;
            corpsPris = false;
            // le corps déjà connu, sinon celui qui existe (jamais en ajouter un pendant une destruction)
            var c = corps ? corps : DialoguePnj.RacineDe(transform).GetComponent<CorpsPnj>();
            if (!c) return;
            c.Courir(false);
            c.Reprendre();
        }

        // Essai : calme, vie pleine.
        public void Remettre()
        {
            vie.Remettre();
            if (TryGetComponent(out CorpsFauche tombe)) { tombe.Defaire(); AssisePnj.Colliders(transform, true); }
            foreach (var b in eteints) if (b) b.enabled = true;
            eteints.Clear();
            Finir("calme");
        }
    }
}
