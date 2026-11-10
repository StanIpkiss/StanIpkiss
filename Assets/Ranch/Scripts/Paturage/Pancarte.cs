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
        protected virtual bool SourisLibre => false;
        public bool SeClique => SourisLibre;

        public virtual string Decrire(Mains mains, out bool peutAgir)
        {
            peutAgir = false;
            if (mains.Recipient.EnMain) return mains.LibererRecipient;
            if (mains.Brouette) return mains.LibererBrouette;
            if (mains.BeteMenee) return $"Les mains sont prises par le licol de {mains.BeteMenee.Nom}";
            if (!fiche) return null;
            peutAgir = true;
            return poulailler
                ? $"Prendre la pancarte ({poulailler.NombreDePoules} / {poulailler.MaxPoules} poules)"
                : $"Prendre la pancarte ({paturage.Occupants} / {paturage.CapaciteBetes} bêtes)";
        }

        public virtual void Interagir(Mains mains)
        {
            porteur = mains;
            mains.Pancarte = this;
            CommencerLecture(mains);
            panneau.gameObject.SetActive(false);
            if (poulailler) fiche.Afficher(poulailler);
            else fiche.Afficher(paturage);
        }

        public virtual void Remettre()
        {
            if (!porteur) return;
            porteur.Pancarte = null;
            porteur = null;
            FinLecture();
            panneau.gameObject.SetActive(true);
            fiche.Cacher();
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
            if (SourisLibre) StartCoroutine(ReverrouillerLeCurseur());
        }

        // La caméra : en plongée pendant la lecture. Le regard reste bloqué tant qu'elle n'est pas revenue (le joueur ne la voit pas sursauter).
        void LateUpdate()
        {
            if (!camera) return;
            poids = Mathf.MoveTowards(poids, lue ? 1f : 0f, Time.deltaTime / DureeCamera);
            if (poids <= 0f && !lue)
            {
                if (appliquee)
                {
                    camera.localPosition = positionBase;
                    camera.localRotation = rotationBase;
                    var joueur = camera.GetComponentInParent<Joueur>();
                    if (joueur) joueur.RegardBloque = false;
                    appliquee = false;
                }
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
