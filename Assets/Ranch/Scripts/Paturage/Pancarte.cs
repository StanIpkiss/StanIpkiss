using UnityEngine;

namespace Ranch
{
    // La pancarte accrochée à la clôture d'un pâturage ou au grillage d'un poulailler (et, dérivée, la fiche d'un cheval : FicheCheval). [E] : on la prend en
    // main ; la planche apparaît devant le joueur, avec ses bêtes (ou ses poules) écrites dessus (FichePancarte). Le joueur ne bouge plus tant qu'il la lit ;
    // [E] la raccroche (voir Interaction).
    //
    // LA LECTURE EST LA MÊME POUR TOUTES LES PANCARTES :
    //  - la caméra du joueur passe en PLONGÉE (elle monte un peu et regarde vers le bas, sur la planche), en douceur, puis revient comme avant ;
    //  - le regard est bloqué tant que la caméra n'est pas revenue ;
    //  - toute l'interface du joueur est cachée (argent, heure, inventaire, boussole, viseur) : voir FichePancarte ;
    //  - la planche se lève depuis les mains et flotte doucement comme portée à deux mains : voir FichePancarte.
    // LE PÂTURAGE, lui, n'a plus de planche (2026-12-23, Benjamin : « pas du tout lisible ») : la caméra se tourne vers le pré (VuePaturage).
    // Une pancarte dont la planche se clique (la fiche d'un cheval) libère aussi la souris (`SourisLibre`).
    public class Pancarte : MonoBehaviour, IInteractif
    {
        [Tooltip("Le pâturage de la pancarte (vide pour un poulailler).")]
        [SerializeField] Paturage paturage;
        [Tooltip("Le poulailler de la pancarte (vide pour un pâturage).")]
        [SerializeField] Poulailler poulailler;
        [Tooltip("Le panneau accroché, caché pendant qu'on le tient.")]
        [SerializeField] Transform panneau;
        [SerializeField] protected FichePancarte fiche;

        protected Mains porteur;

        // La caméra du joueur en plongée pendant la lecture.
        const float HausseCamera = 0.3f, AbaissementRegard = 24f, DureeCamera = 0.45f;
        Transform camera;
        Vector3 positionBase;
        Quaternion rotationBase;
        float poids;
        bool lue, appliquee;

        protected virtual void Awake()
        {
            if (!fiche) fiche = FindAnyObjectByType<FichePancarte>(FindObjectsInactive.Include);
        }

        // Vrai : la souris est libre pendant la lecture (la planche se clique).
        protected virtual bool SourisLibre => paturage;
        public bool SeClique => SourisLibre;

        public virtual string Decrire(Mains mains, out bool peutAgir)
        {
            peutAgir = false;
            if (mains.Recipient.EnMain) return mains.LibererRecipient;
            if (mains.Brouette) return mains.LibererBrouette;
            if (mains.BeteMenee) return $"Les mains sont prises par le licol de {mains.BeteMenee.Nom}";
            if (!fiche && !paturage) return null;
            peutAgir = true;
            return poulailler
                ? $"Prendre la pancarte ({poulailler.NombreDePoules} / {poulailler.MaxPoules} poules)"
                : $"Prendre la pancarte ({paturage.Occupants} / {paturage.CapaciteBetes} bêtes)";
        }

        public virtual void Interagir(Mains mains)
        {
            porteur = mains;
            mains.Pancarte = this;
            if (paturage) { vue = VuePaturage.Ouvrir(this, paturage, mains, VueFinie); return; }
            CommencerLecture(mains);
            panneau.gameObject.SetActive(false);
            fiche.Afficher(poulailler);
        }

        // La vue du pré (VuePaturage) : la pancarte reste prise tant que la caméra n'est pas revenue.
        VuePaturage vue;

        void VueFinie()
        {
            vue = null;
            if (porteur && porteur.Pancarte == this) porteur.Pancarte = null;
            porteur = null;
        }

        public virtual void Remettre()
        {
            if (vue) { vue.Fermer(); return; }
            if (!porteur) return;
            porteur.Pancarte = null;
            porteur = null;
            FinLecture();
            if (panneau) panneau.gameObject.SetActive(true);
            if (fiche) fiche.Cacher();
        }

        // ───── La lecture (la même pour toutes les pancartes) ─────

        // À appeler quand on prend la pancarte (porteur et mains.Pancarte posés) : la caméra se prépare à plonger, le regard est bloqué.
        protected void CommencerLecture(Mains mains)
        {
            camera = mains.CameraJoueur;
            positionBase = camera.localPosition;
            rotationBase = camera.localRotation;
            lue = true;
            SonsInterface.Sons.pancartes.prise.Jouer();
            mains.Joueur.RegardBloque = true;
        }

        // À appeler quand on la raccroche : la caméra revient (LateUpdate), le regard est libéré à la fin.
        protected void FinLecture()
        {
            lue = false;
            SonsInterface.Sons.pancartes.raccrochage.Jouer();
            if (!SourisLibre) return;
            // (Désactivée, elle ne peut plus lancer de coroutine : le curseur est reverrouillé tout de suite.)
            if (isActiveAndEnabled) StartCoroutine(ReverrouillerLeCurseur());
            else
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        // Désactivée (ou détruite) pendant la lecture : son LateUpdate ne ramènerait plus la caméra, qui restait en plongée avec le regard bloqué.
        // La pancarte est raccrochée, et la caméra revient tout de suite à sa place, le regard libre.
        // Sortie du Play, jeu quitté ou scène déchargée : pas de son de raccrochage ni de panneau réactivé (tout disparaît), seulement le regard et la caméra rendus.
        void OnDisable()
        {
            if (vue) { vue.Couper(); return; }
            if (!lue && !appliquee) return;
            if (applicationQuittee || !gameObject.scene.isLoaded)
            {
                if (porteur && porteur.Pancarte == this) porteur.Pancarte = null;
                porteur = null;
                lue = false;
                RendreLaCamera();
                return;
            }
            if (porteur && fiche) Remettre();
            else if (porteur)
            {
                porteur.Pancarte = null;
                porteur = null;
                FinLecture();
            }
            lue = false;
            RendreLaCamera();
        }

        // Le jeu se ferme (ou le Play s'arrête dans l'éditeur) : Application.quitting arrive avant les OnDisable. Play rapide remet ce drapeau à faux.
        static bool applicationQuittee;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void EcouterLaFermeture()
        {
            applicationQuittee = false;
            Application.quitting -= QuandLeJeuSeFerme;
            Application.quitting += QuandLeJeuSeFerme;
        }

        static void QuandLeJeuSeFerme() => applicationQuittee = true;

        // La caméra à sa place d'avant la lecture, et le regard libéré.
        void RendreLaCamera()
        {
            poids = 0f;
            if (!camera)
            {
                appliquee = false;
                return;
            }
            if (appliquee)
            {
                camera.localPosition = positionBase;
                camera.localRotation = rotationBase;
                appliquee = false;
            }
            var joueur = camera.GetComponentInParent<Joueur>();
            if (joueur) joueur.RegardBloque = false;
        }

        // La caméra : en plongée pendant la lecture. Le regard reste bloqué tant qu'elle n'est pas revenue (le joueur ne la voit pas sursauter).
        void LateUpdate()
        {
            if (!camera) return;
            poids = Mathf.MoveTowards(poids, lue ? 1f : 0f, Time.deltaTime / DureeCamera);
            if (poids <= 0f && !lue)
            {
                if (appliquee) RendreLaCamera();
                return;
            }
            appliquee = true;
            float s = Mathf.SmoothStep(0f, 1f, poids);
            camera.localPosition = positionBase + Vector3.up * (HausseCamera * s);
            camera.localRotation = rotationBase * Quaternion.Euler(AbaissementRegard * s, 0f, 0f);
        }

        // Dans l'éditeur, Échap libère le curseur juste après qu'on l'a verrouillé : on le reverrouille quelques images.
        System.Collections.IEnumerator ReverrouillerLeCurseur()
        {
            for (int i = 0; i < 3; i++)
            {
                yield return null;
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }
    }
}
