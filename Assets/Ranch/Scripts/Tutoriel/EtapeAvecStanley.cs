using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Ranch
{
    // Base des étapes où Stanley explique un geste à John (le coffre, la mangeoire, l'eau, les œufs) : elle commence quand
    // la précédente est finie ; Stanley explique (ses répliques passent seules) et ce qu'il faut pour le geste se débloque
    // (voir ActionsJoueur) ; s'il va ailleurs ou traîne, Stanley le rappelle ; une fois le geste réussi, Stanley conclut.
    // [F9] la passe (le résultat est réglé d'office). Chaque étape dit ce qu'elle prépare, débloque et attend.
    public abstract class EtapeAvecStanley : MomentTutoriel
    {
        [Header("L'étape")]
        [Tooltip("L'étape d'avant : celle-ci commence quand elle est finie.")]
        [SerializeField] protected MomentTutoriel precedent;
        [Tooltip("John est arrivé là où on l'attend à moins de ces mètres : Stanley ne le relance pas tant qu'il y est.")]
        [SerializeField, Min(0.5f)] float distanceBut = 2.5f;

        [Tooltip("La mission écrite sous la boussole pendant l'étape (vide : celle prévue par l'étape).")]
        [SerializeField] string mission;

        [Header("Répliques")]
        [Tooltip("Stanley explique (elles passent seules). Dès la première, ce qu'il faut pour le geste se débloque.")]
        [SerializeField] protected Replique[] explication;
        [Tooltip("John va ailleurs, ou traîne : Stanley le rappelle (dans l'ordre, puis on recommence).")]
        [SerializeField] protected Replique[] rappels;
        [Tooltip("John a réussi.")]
        [SerializeField] protected Replique[] fin;

        [Tooltip("Coché (la première étape de la suite du tutoriel dans la carte principale) : elle ne commence que si la carte s'est " +
                 "ouverte à la fin du tutoriel. Sans cela, elle commencerait dès le lancement de la carte.")]
        [SerializeField] bool seulementApresLeTutoriel;

        [Header("Commandes")]
        [SerializeField] Key touchePasser = Key.F9;

        protected bool Commencee { get; private set; }

        // Étape de la suite du tutoriel (carte principale) : sert à la distinguer des étapes de la ferme de Stanley. Une étape peut l'être
        // d'office (EtapeTerrain : la case était décochée dans la carte, 2026-11-17 ; dans la copie du tutoriel, elle serait partie en pleine
        // ferme de Stanley).
        public bool SeulementApresLeTutoriel => seulementApresLeTutoriel || PremiereDeLaSuite;
        protected virtual bool PremiereDeLaSuite => false;

        // Les étapes de la suite du tutoriel de la scène, dans l'ordre (la première est celle qui ne commence qu'après le tutoriel, puis
        // chacune suit son « precedent ») ; vide sans suite. Pour la sauvegarde de la carte principale.
        public static System.Collections.Generic.List<EtapeAvecStanley> SuiteDuTutoriel()
        {
            var toutes = FindObjectsByType<EtapeAvecStanley>(FindObjectsSortMode.None);
            var liste = new System.Collections.Generic.List<EtapeAvecStanley>();
            var courante = System.Array.Find(toutes, e => e.SeulementApresLeTutoriel);
            while (courante && liste.Count < toutes.Length)
            {
                liste.Add(courante);
                var avant = courante;
                courante = System.Array.Find(toutes, e => e.precedent == avant);
            }
            return liste;
        }

        // Au lancement (une image après : tout le monde a fait son Start) : ce que l'étape met en place d'avance.
        protected virtual void Preparer() { }

        // Quand elle commence : ce qui se débloque (ActionsJoueur.Permettre…).
        protected abstract void Debloquer();

        // Le geste est réussi.
        protected abstract bool Reussie();

        // Où John doit aller (pour les rappels et la boussole).
        protected abstract Vector3 But { get; }

        // La mission prévue par l'étape (elle peut changer en cours d'étape).
        protected abstract string Mission { get; }

        // [F9] : le résultat est réglé d'office.
        protected virtual void Passer() { }

        // Debloquer() n'est pas toujours rejouable (EtapeTerrain prête 110 € et vide l'inventaire) : il ne passe qu'une fois par étape,
        // même si [F9] (ou le chargement d'une sauvegarde) la passe après son début.
        bool debloquee;

        void DebloquerUneFois()
        {
            if (debloquee) return;
            debloquee = true;
            Debloquer();
        }

        // Stanley est assis (dans un véhicule) : il ne se tourne pas vers John.
        protected virtual bool StanleyAssis => false;

        // La boussole montre le but (faux : rien, par exemple pendant un trajet imposé).
        protected virtual bool BoussoleVisible => true;

        // [F9] marche en ce moment (pas au milieu d'un geste : il serait laissé à moitié fait).
        protected virtual bool PeutPasser => !mains.Occupe;

        // TOUT le tutoriel se fait dans la scène du tutoriel (2026-11-17, Benjamin : « on fait tout dans le tutoriel, et ensuite on continue
        // dans la carte principale ») : les étapes de Ton terrain (« TutorielSuite ») ne tournent plus dans la carte principale, qui reprend
        // la partie du tutoriel (Sauvegarde.TransmettreA). Le groupe s'y coupe tout seul.
        public const string NomGroupeSuite = "TutorielSuite";

        void Awake()
        {
            if (transform.root.name != NomGroupeSuite) return;
            if (FindFirstObjectByType<CinematiqueArrivee>(FindObjectsInactive.Include)) return;
            transform.root.gameObject.SetActive(false);
        }

        IEnumerator Start()
        {
            yield return null;
            RetrouverActeurs();
            Preparer();
            // (ancien fonctionnement, sans étape d'avant reliée) la première étape de la suite attend l'ouverture de la carte à la fin du tutoriel.
            // Depuis le 2026-11-17, dans le tutoriel elle suit l'arrivée (« precedent »).
            if (SeulementApresLeTutoriel && !precedent)
            {
                bool tutorielDeLaFerme = FindFirstObjectByType<CinematiqueArrivee>(FindObjectsInactive.Include) != null;
                if (tutorielDeLaFerme) yield return new WaitUntil(() => ArriveeApresTutoriel.SuiteActive);
            }
            if (precedent) yield return new WaitUntil(() => precedent.Terminee);
            Noter($"« {name} » commence");
            Commencee = true;
            DebloquerUneFois();
            yield return Deroulement();
            if (ui) ui.Taire();
            Finir();
        }

        // Le déroulé : Stanley explique, John fait le geste (rappels s'il va ailleurs), Stanley conclut. Une étape en
        // plusieurs temps (aller au marchand…) a le sien.
        protected virtual IEnumerator Deroulement()
        {
            yield return Dire(explication, () => true, stopSi: Reussie);
            ui.Taire();
            yield return AttendreEnRappelant(Reussie, rappels, () => But);
            ui.Taire();
            yield return Dire(fin, () => true);
        }

        protected virtual void Update()
        {
            if (!Commencee || Terminee || !joueur || !mains) return;
            if (stanley && !stanleyMarche && !StanleyAssis) RegarderJohn(120f);
            // La mission = un OBJECTIF (2026-11-17, Benjamin : « les missions avec le système de mission actuel, niveau UI ») : la phrase à
            // gauche avec sa case (Objectifs), cochée quand l'étape est finie ; la boussole ne montre plus que la flèche.
            // Ancienne mission de la couvaison encore posée dans la scène, avec sa touche (règle « aucun texte d'aide », retirée le 2026-12-21).
            if (mission == "Faire éclore un œuf : nid vide [E]") mission = "Faire éclore un œuf";
            string texte = string.IsNullOrWhiteSpace(mission) ? Mission : mission;
            MontrerObjectif(texte);
            if (BoussoleVisible) Boussole.Viser(But);
            else Boussole.Effacer();
            var clavier = Keyboard.current;
            if (clavier == null || !clavier[touchePasser].wasPressedThisFrame || !PeutPasser) return;
            PasserParF9();
        }

        // ───── L'objectif de l'étape ─────

        string objectifMontre;
        // Le texte brut vu au dernier passage : la regex de SansTouches ne tourne que s'il change (appelé chaque image).
        string objectifBrut;

        // Affiche (ou change) l'objectif de l'étape ; vide : rien. Un objectif ne dit jamais quelle touche : les « [E] » sont retirés.
        void MontrerObjectif(string texte)
        {
            // (pendant le chargement d'une sauvegarde, les étapes passées d'office ne montrent rien)
            if (Sauvegarde.Reprise) return;
            if (texte == objectifBrut) return;
            objectifBrut = texte;
            texte = SansTouches(texte);
            if (texte == objectifMontre) return;
            objectifMontre = texte;
            if (string.IsNullOrWhiteSpace(texte)) Objectifs.Retirer(CleObjectif);
            else Objectifs.Ajouter(CleObjectif, texte);
        }

        public static string SansTouches(string texte) =>
            string.IsNullOrEmpty(texte) ? texte : System.Text.RegularExpressions.Regex.Replace(texte, @"\s*\[[^\]]*\]", "").Trim();

        // [F9] dans le jeu : passe l'étape ; une étape peut sauter à un moment précis à la place (les Hill : jusqu'au trajet). Le chargement
        // d'une sauvegarde, lui, passe toujours l'étape entière (PasserMaintenant).
        protected virtual void PasserParF9() => PasserMaintenant();

        public override MomentTutoriel Precedent => precedent;
        public override bool EnCours => Commencee && !Terminee;

        // [F9], ou le chargement d'une sauvegarde du tutoriel : le résultat est réglé d'office.
        public override bool PasserMaintenant()
        {
            if (!Commencee || Terminee) return false;
            Debug.Log($"Ranch : tutoriel : « {name} » passée.", this);
            StopAllCoroutines();
            DebloquerUneFois();
            Passer();
            if (ui) ui.Taire();
            Finir();
            return true;
        }

        protected override bool AuBut(Vector3 but) => DistanceAPlat(joueur.transform.position, but) < distanceBut;
        protected float DistanceBut => distanceBut;

        // John repart de zéro : l'inventaire est vidé (les objets restent cachés dans la scène : ils servent de modèles aux achats).
        protected void ViderLInventaire()
        {
            var inventaire = mains.Inventaire;
            // L'objet en main : rangé d'abord (sinon il resterait visible dans la main, sans case).
            if (inventaire.CaseEnMain >= 0) inventaire.Choisir(inventaire.CaseEnMain);
            foreach (var objet in new System.Collections.Generic.List<IObjetInventaire>(inventaire.Cases))
            {
                if (objet == null) continue;
                inventaire.Retirer(objet);
                objet.Ranger();
            }
        }

        // L'objet de ce type dans l'inventaire (null : aucun).
        protected T DansLInventaire<T>() where T : class, IObjetInventaire
        {
            foreach (var objet in mains.Inventaire.Cases)
                if (objet is T trouve) return trouve;
            return null;
        }
    }
}
