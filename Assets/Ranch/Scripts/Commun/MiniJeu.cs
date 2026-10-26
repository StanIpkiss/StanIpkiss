using UnityEngine;
using UnityEngine.InputSystem;

namespace Ranch
{
    // Base commune des gestes en mini-jeu (remplir ou vider le seau, prendre
    // du foin à la fourche) : [E] braque la caméra sur le lieu du geste, la
    // souris règle la HAUTEUR et l'INCLINAISON de l'outil, [E] fait repartir.
    // Chaque mini-jeu décide seulement de l'outil tenu et de ce qu'il produit.
    // Repère : l'outil est tenu dans le plan YZ, la caméra regarde depuis -X.
    public abstract class MiniJeu : MonoBehaviour, IInteractif
    {
        // Un facteur sur toute la souris, propre à chaque mini-jeu (1 : celui des réglages ; plus petit : plus doux).
        protected virtual float FacteurSouris => 1f;

        // Valeurs « normales » (sensibilité 1) : la souris travaille en pixels, la molette en unités de défilement.
        const float MetresParPixel = 0.003f;
        const float DegresParPixel = 0.25f;
        const float DegresParUniteMolette = 0.05f;

        [Tooltip("Vitesse de l'outil et mode d'inclinaison (communs à tous les mini-jeux).")]
        [SerializeField] protected ReglagesRanch reglages;

        [Tooltip("Repère du mini-jeu (vide = cet objet). L'outil est tenu dans son plan YZ, la caméra regarde depuis -X.")]
        [SerializeField] Transform repere;

        [Header("Mini-jeu")]
        [Tooltip("Position de départ de l'outil le long de Z local.")]
        [SerializeField] protected float distanceOutil = 0.75f;
        [Tooltip("Si l'outil se déplace aussi sur les côtés : position min / max le long de Z local.")]
        [SerializeField] protected Vector2 limitesDistance = new Vector2(0.5f, 3f);
        [Tooltip("Hauteur du point tenu (ouverture du seau, tête de la fourche) : min / max.")]
        [SerializeField] protected Vector2 limitesHauteur = new Vector2(0.4f, 1.4f);
        [SerializeField] protected float hauteurDepart = 0.4f;
        [Tooltip("Vitesse à laquelle la souris (haut/bas) monte ou descend l'outil, pour ce mini-jeu : 1 = normal, " +
                 "0,5 = deux fois plus lent, 2 = deux fois plus rapide. S'ajoute au réglage général « sensibilité de déplacement ».")]
        [SerializeField, Min(0.01f)] float vitesseHauteur = 1f;
        [Tooltip("Vitesse à laquelle la souris (ou la molette) incline l'outil, pour ce mini-jeu : 1 = normal, " +
                 "0,5 = deux fois plus lent, 2 = deux fois plus rapide. S'ajoute aux réglages généraux d'inclinaison.")]
        [SerializeField, Min(0.01f)] float vitesseInclinaison = 1f;
        [Tooltip("Inclinaison de l'outil en degrés.")]
        [SerializeField] protected Vector2 limitesInclinaison = new Vector2(-60f, 80f);
        [SerializeField] Key toucheSortie = Key.E;

        [Header("Caméra pendant le mini-jeu (repère local)")]
        [SerializeField] Vector3 positionCadrage = new Vector3(-1.5f, 1.25f, 0.5f);
        [SerializeField] Vector3 pointVise = new Vector3(0f, 0.95f, 0.5f);
        [SerializeField] float dureeCamera = 0.4f;

        protected Mains mains;
        protected bool actif;
        protected float hauteur, inclinaison, distance;

        Transform cameraJoueur;
        Vector3 cameraPositionLocale;
        Quaternion cameraRotationLocale;
        int frameEntree;
        float poidsCamera;

        protected virtual Transform Repere => repere ? repere : transform;

        // ───── Un employé peut faire le même geste (sans caméra ni souris) : chaque mini-jeu le pilote ─────

        // L'employé qui s'en sert (null : personne).
        protected Employe utilisateur;
        public Employe Utilisateur => utilisateur;
        // Le geste est en cours (joueur ou employé).
        protected bool EnCours => actif || utilisateur;
        public bool Libre => !actif && !utilisateur;

        // Où se tient celui qui fait le geste (du côté d'où regarde la caméra du mini-jeu), et le point qu'il regarde.
        public virtual Vector3 PlaceDuGeste => Repere.TransformPoint(-0.7f, 0f, distanceOutil);
        public Vector3 PointDuGeste => Repere.TransformPoint(0f, hauteurDepart, distanceOutil);

        public abstract string Decrire(Mains mainsDuJoueur, out bool peutAgir);

        public virtual void Interagir(Mains mainsDuJoueur)
        {
            if (actif || utilisateur || mainsDuJoueur.Occupe) return;
            // Un mini-jeu créé par code (la brosse) n'a pas de réglages posés dans l'éditeur : ceux que la scène référence.
            if (!reglages)
            {
                var trouves = Resources.FindObjectsOfTypeAll<ReglagesRanch>();
                reglages = trouves.Length > 0 ? trouves[0] : ScriptableObject.CreateInstance<ReglagesRanch>();
            }
            mains = mainsDuJoueur;
            cameraJoueur = mains.CameraJoueur;
            if (poidsCamera <= 0f)
            {
                cameraPositionLocale = cameraJoueur.localPosition;
                cameraRotationLocale = cameraJoueur.localRotation;
            }

            actif = true;
            frameEntree = Time.frameCount;
            hauteur = hauteurDepart;
            inclinaison = 0f;
            distance = distanceOutil;
            mains.Joueur.RegardBloque = true;
            mains.MiniJeuEnCours = true;
            mains.Consigne = TexteConsigne();
            Commencer();
        }

        // Vrai si la souris déplace aussi l'outil sur les côtés (la fourche va du tas à la brouette).
        protected virtual bool DeplacementHorizontal => false;

        // Faux si l'outil ne s'incline pas (la fourche reste à l'horizontale).
        protected virtual bool InclinaisonActive => true;

        // Faux pendant un moment où la souris sert à autre chose (cliquer sur le bouchon de l'abreuvoir) : l'outil reste
        // où il est.
        protected virtual bool OutilALaSouris => true;

        protected virtual string TexteConsigne()
        {
            if (DeplacementHorizontal)
                return reglages.modeInclinaison == ModeInclinaison.Souris
                    ? "Souris : déplacer    Molette : incliner    [E] Repartir"
                    : $"Souris : déplacer    [{reglages.toucheInclinaison}] maintenu + souris : incliner    [E] Repartir";
            return reglages.modeInclinaison == ModeInclinaison.Souris
                ? "Souris haut/bas : hauteur    gauche/droite : inclinaison    [E] Repartir"
                : $"Souris haut/bas : hauteur    [{reglages.toucheInclinaison}] maintenu + souris gauche/droite : inclinaison    [E] Repartir";
        }

        // Au début du mini-jeu (après que mains est connu).
        protected virtual void Commencer() { }

        // Chaque frame pendant le mini-jeu : placer l'outil selon hauteur et inclinaison.
        protected abstract void PlacerOutil();

        // À la sortie : rendre l'outil et ce qu'il porte.
        protected abstract void Terminer();

        // Chaque frame, mini-jeu actif ou non (l'eau coule, l'outil revient en place...).
        protected abstract void MettreAJour();

        // Hauteur la plus basse permise (l'eau dormante y fait flotter le seau).
        protected virtual float HauteurMinimale(float inclinaisonActuelle) => limitesHauteur.x;

        // Le cadrage de la caméra (repère local) : fixe par défaut, un mini-jeu peut le faire suivre l'outil.
        protected virtual Vector3 PositionCadrage => positionCadrage;
        protected virtual Vector3 PointVise => pointVise;

        // Le « haut » de l'écran : celui du monde, sauf pour un mini-jeu vu d'en haut (la caméra regarde droit vers le bas : il faut dire où est le haut de l'image).
        protected virtual Vector3 HautCamera => Vector3.up;

        protected virtual void Update()
        {
            if (actif) Piloter();
            MettreAJour();
        }

        void Piloter()
        {
            var souris = Mouse.current;
            var clavier = Keyboard.current;
            bool inclinaisonALaSouris = reglages.modeInclinaison == ModeInclinaison.Souris;
            // Mode touche : touche enfoncée, la souris oriente et l'outil garde sa hauteur ;
            // relâchée, la souris le monte/descend et il garde son inclinaison.
            bool orienter = inclinaisonALaSouris
                || (clavier != null && clavier[reglages.toucheInclinaison].isPressed);
            if (!OutilALaSouris) souris = null;
            if (souris != null && DeplacementHorizontal)
            {
                // La souris déplace l'outil comme une main ; l'inclinaison passe par la molette
                // (mode Souris) ou par la touche maintenue + souris (mode Touche).
                Vector2 delta = souris.delta.ReadValue() * FacteurSouris;
                bool toucheTenue = InclinaisonActive && !inclinaisonALaSouris && orienter;
                if (toucheTenue) inclinaison += delta.x * DegresParPixel * reglages.sensibiliteInclinaison * vitesseInclinaison;
                else
                {
                    // Vue depuis -X : la droite de l'écran est vers -Z local.
                    distance -= delta.x * MetresParPixel * reglages.sensibiliteDeplacement;
                    hauteur += delta.y * MetresParPixel * reglages.sensibiliteDeplacement * vitesseHauteur;
                }
                if (InclinaisonActive && inclinaisonALaSouris) inclinaison += souris.scroll.ReadValue().y * DegresParUniteMolette * reglages.sensibiliteMolette * vitesseInclinaison;
                distance = Mathf.Clamp(distance, limitesDistance.x, limitesDistance.y);
            }
            else if (souris != null)
            {
                Vector2 delta = souris.delta.ReadValue() * FacteurSouris;
                if (inclinaisonALaSouris || !orienter) hauteur += delta.y * MetresParPixel * reglages.sensibiliteDeplacement * vitesseHauteur;
                if (orienter) inclinaison += delta.x * DegresParPixel * reglages.sensibiliteInclinaison * vitesseInclinaison;
            }
            inclinaison = Mathf.Clamp(inclinaison, limitesInclinaison.x, limitesInclinaison.y);
            hauteur = Mathf.Max(HauteurMinimale(inclinaison), Mathf.Min(hauteur, limitesHauteur.y));

            PlacerOutil();

            // La frame d'entrée, [E] est la touche qui vient d'ouvrir le mini-jeu.
            if (Time.frameCount != frameEntree && clavier != null && clavier[toucheSortie].wasPressedThisFrame) Quitter();
        }

        // Fin du mini-jeu ([E], ou le mini-jeu décide qu'il est fini) : la caméra revient au joueur.
        protected void Quitter()
        {
            if (!actif) return;
            actif = false;
            mains.Consigne = null;
            Terminer();
        }

        protected Vector3 VersMonde(Vector2 plan) => Repere.TransformPoint(0f, plan.y, plan.x);

        // Émission continue : « parSeconde » particules par seconde au point donné.
        protected static void Emettre(ParticleSystem systeme, Vector3 position, float parSeconde, ref float accumulateur)
        {
            accumulateur += parSeconde * Time.deltaTime;
            int nombre = (int)accumulateur;
            accumulateur -= nombre;
            if (nombre <= 0) return;
            systeme.transform.SetPositionAndRotation(position, Quaternion.LookRotation(Vector3.up, Vector3.forward));
            systeme.Emit(nombre);
        }

        // La caméra glisse de la tête du joueur au cadrage de profil, et inversement.
        protected virtual void LateUpdate()
        {
            if (!cameraJoueur || (!actif && poidsCamera <= 0f)) return;
            poidsCamera = Mathf.MoveTowards(poidsCamera, actif ? 1f : 0f, Time.deltaTime / Mathf.Max(dureeCamera, 0.0001f));

            Transform tete = cameraJoueur.parent;
            Vector3 cadrage = Repere.TransformPoint(PositionCadrage);
            Quaternion vise = Quaternion.LookRotation(Repere.TransformPoint(PointVise) - cadrage, HautCamera);
            float s = Mathf.SmoothStep(0f, 1f, poidsCamera);
            cameraJoueur.SetPositionAndRotation(
                Vector3.Lerp(tete.TransformPoint(cameraPositionLocale), cadrage, s),
                Quaternion.Slerp(tete.rotation * cameraRotationLocale, vise, s));

            if (!actif && poidsCamera <= 0f)
            {
                cameraJoueur.localPosition = cameraPositionLocale;
                cameraJoueur.localRotation = cameraRotationLocale;
                mains.Joueur.RegardBloque = false;
                mains.MiniJeuEnCours = false;
            }
        }
    }
}
