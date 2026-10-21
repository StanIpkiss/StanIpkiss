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

        // Étape de la suite du tutoriel (carte principale) : sert à la distinguer des étapes de la ferme de Stanley.
        public bool SeulementApresLeTutoriel => seulementApresLeTutoriel;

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

        // La boussole montre le but (faux : rien, par exemple pendant un trajet imposé).
        protected virtual bool BoussoleVisible => true;

        // [F9] marche en ce moment (pas au milieu d'un geste : il serait laissé à moitié fait).
        protected virtual bool PeutPasser => !mains.Occupe;

        IEnumerator Start()
        {
            yield return null;
            Preparer();
            // La suite commence quand la carte s'est ouverte à la fin du tutoriel, ou tout de suite dans une scène qui n'a pas le tutoriel de la
            // ferme (la carte principale lancée seule) ; dans la scène du tutoriel (elle a la cinématique d'arrivée), elle attend.
            if (seulementApresLeTutoriel)
            {
                bool tutorielDeLaFerme = FindFirstObjectByType<CinematiqueArrivee>(FindObjectsInactive.Include) != null;
                if (tutorielDeLaFerme) yield return new WaitUntil(() => ArriveeApresTutoriel.SuiteActive);
            }
            if (precedent) yield return new WaitUntil(() => precedent.Terminee);
            Debug.Log($"Ranch : tutoriel : « {name} » commence.", this);
            Commencee = true;
            DebloquerUneFois();
            yield return Deroulement();
            ui.Taire();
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
            if (!Commencee || Terminee) return;
            if (stanley && !stanleyMarche) RegarderJohn(120f);
            // La boussole montre où aller, et la mission.
            if (BoussoleVisible) Boussole.Viser(But, string.IsNullOrWhiteSpace(mission) ? Mission : mission);
            else Boussole.Effacer();
            var clavier = Keyboard.current;
            if (clavier == null || !clavier[touchePasser].wasPressedThisFrame || !PeutPasser) return;
            PasserMaintenant();
        }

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
            ui.Taire();
            Finir();
            return true;
        }

        protected override bool AuBut(Vector3 but) => DistanceAPlat(joueur.transform.position, but) < distanceBut;
        protected float DistanceBut => distanceBut;

        // L'objet de ce type dans l'inventaire (null : aucun).
        protected T DansLInventaire<T>() where T : class, IObjetInventaire
        {
            foreach (var objet in mains.Inventaire.Cases)
                if (objet is T trouve) return trouve;
            return null;
        }
    }
}
