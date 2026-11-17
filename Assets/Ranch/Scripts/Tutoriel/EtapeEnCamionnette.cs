using System.Collections;
using UnityEngine;

namespace Ranch
{
    // Base des étapes où John conduit la camionnette de Stanley avec son père à côté (aller au marché, rentrer à la
    // ferme). Stanley marche jusqu'à sa portière (côté passager) et monte ; la camionnette ne part pas sans lui. Une fois
    // arrivés (selon l'étape), quand John descend, Stanley descend aussi, à sa portière.
    public abstract class EtapeEnCamionnette : EtapeAvecStanley
    {
        [Header("La camionnette")]
        [Tooltip("Le véhicule de Stanley (depuis le 2026-11-16 : le pick-up 4x4, avec ses portières ; n'importe quel véhicule marche).")]
        [SerializeField] protected Vehicule camionnette;
        [Tooltip("John au volant : Stanley monte dès qu'il est à moins de ces mètres de sa portière.")]
        [SerializeField, Min(0.2f)] float distanceMontee = 4f;
        [Tooltip("John au volant : au plus tard après ces secondes d'attente, Stanley est monté.")]
        [SerializeField, Min(0f)] float attenteMax = 5f;
        [Tooltip("Vitesse de Stanley jusqu'à la camionnette (× sa vitesse de marche).")]
        [SerializeField, Min(0.1f)] float presse = 1.4f;

        [Header("Répliques de la camionnette")]
        [Tooltip("Vers la camionnette : John va ailleurs ou traîne.")]
        [SerializeField] protected Replique[] rappelsCamionnette =
        {
            new Replique("Stanley", "La camionnette, John. Elle est dans la cour."),
            new Replique("Stanley", "Allez, prends le volant."),
        };
        [Tooltip("John est au volant mais Stanley n'est pas encore monté (la camionnette attend).")]
        [SerializeField] Replique[] attendsMoi = { new Replique("Stanley", "Attends-moi, fiston ! Mes jambes ne vont plus aussi vite.") };

        // Le véhicule de Stanley (les Hill en prennent une copie : EtapeHillALaFerme).
        public Vehicule Vehicule => camionnette;

        protected bool stanleyDansLaCamionnette;
        bool attendsMoiDit;

        protected bool AuVolant => camionnette && mains.Vehicule == camionnette;
        protected Vector3 PositionDeJohn => AuVolant ? camionnette.transform.position : joueur.transform.position;
        protected bool EnRouteEnsemble => AuVolant && stanleyDansLaCamionnette;

        // Arrivés : quand John descend, Stanley descend aussi.
        protected abstract bool Arrives { get; }

        // La portière passager (à droite : le conducteur monte à gauche).
        protected Vector3 Portiere => camionnette.transform.TransformPoint(new Vector3(1.8f, 0f, 0.6f));

        // Stanley part vers sa portière en disant « avant » ; puis l'étape attend que John soit au volant avec lui
        // (rappels s'il va ailleurs). La camionnette peut alors rouler.
        protected IEnumerator PartirEnCamionnette(Replique[] avant)
        {
            attendsMoiDit = false;
            // Déjà à bord (resté dans le pick-up pendant les courses, étape d'avant) : il ne remonte pas.
            if (stanleyABord)
            {
                stanleyDansLaCamionnette = true;
                Debug.Log("Ranch : tutoriel : Stanley est déjà dans le pick-up.", this);
            }
            else StartCoroutine(MonterDansLaCamionnette());
            yield return Dire(avant, () => true);
            ui.Taire();
            yield return AttendreEnRappelant(() => EnRouteEnsemble, rappelsCamionnette, () => camionnette.transform.position);
            ui.Taire();
            camionnette.Immobilise = false;
        }

        // Il marche jusqu'à sa portière et monte. John déjà au volant : il monte dès qu'il est assez près, ou au plus
        // tard après « attenteMax » secondes ; coincé en route (il n'avance plus), il monte aussi.
        IEnumerator MonterDansLaCamionnette()
        {
            if (!camionnette) yield break;
            stanleyMarche = true;
            float attente = 0f, immobile = 0f;
            string raison = "arrivé à la portière";
            while (true)
            {
                Vector3 cible = Portiere;
                Vector3 sens = cible - stanley.position;
                sens.y = 0f;
                if (sens.magnitude < 0.1f) break;
                if (AuVolant)
                {
                    attente += Time.deltaTime;
                    if (sens.magnitude < distanceMontee) { raison = "près de la portière, John au volant"; break; }
                    if (attente >= attenteMax) { raison = $"John attend au volant depuis {attenteMax:0} s"; break; }
                }
                Vector3 avant = stanley.position;
                stanley.rotation = Quaternion.RotateTowards(stanley.rotation, Quaternion.LookRotation(sens), 240f * Time.deltaTime);
                stanley.position = Vector3.MoveTowards(stanley.position, cible, vitesseStanley * presse * Time.deltaTime);
                immobile = (stanley.position - avant).sqrMagnitude < 0.000001f ? immobile + Time.deltaTime : 0f;
                if (immobile > 1f) { raison = "coincé en route"; break; }
                yield return null;
            }
            stanleyMarche = false;
            yield return AsseoirStanley();
            stanleyDansLaCamionnette = true;
            Noter($"Stanley est monté dans le pick-up ({raison}, {(assis ? (pose && pose.enabled ? "assis côté passager" : "côté passager (capsule, sans pose assise)") : "caché : le véhicule n'a pas de volant")})");
        }

        // ───── Stanley assis côté passager (2026-11-16, Benjamin : « Stanley ne monte pas avec le joueur, il disparaît ») ─────
        // Il ouvre la portière passager, s'assoit (PoseAssisePnj, la pose des PNJ conducteurs), elle se referme ; il suit la carrosserie.
        // Sans volant dans le véhicule (l'ancienne camionnette) ou sans squelette humain : caché, comme avant.

        [Header("Stanley passager")]
        [Tooltip("Le bassin de Stanley depuis le volant mis en miroir côté passager (repère du véhicule) : comme le PNJ conducteur.")]
        [SerializeField] Vector3 bassinDepuisVolant = new Vector3(0f, -0.38f, -0.55f);
        [Tooltip("Stanley sans squelette (capsule) : hauteur de son bassin debout (m) ; il est enfoncé d'autant sous le siège (monter : il " +
                 "dépasse plus haut de la cabine).")]
        [SerializeField, Min(0f)] float bassinDebout = 0.9f;

        // COMMUN à toutes les étapes en pick-up (2026-11-17 : Stanley reste dans le pick-up pendant les courses ; l'étape du retour, une
        // autre, doit savoir qu'il est déjà assis, sinon elle le faisait marcher depuis l'intérieur) : remis à zéro à chaque Play ET à chaque
        // scène chargée (2026-11-17, audit : après la fin du tutoriel ou un [F10] > Charger, le jeu croyait Stanley encore assis).
        static bool assis, stanleyABord;
        static PoseAssisePnj pose;
        static Transform parentStanley;
        static CorpsPnj corpsCoupe;
        static readonly System.Collections.Generic.List<Collider> collidersCoupes = new System.Collections.Generic.List<Collider>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Brancher()
        {
            RemettreAZero();
            // un seul abonnement (retiré puis remis : Play rapide, sans rechargement du code)
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= SceneChargee;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += SceneChargee;
        }

        // Une scène qui en REMPLACE une autre (pas une scène ajoutée) : le Stanley d'avant n'existe plus.
        static void SceneChargee(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
        {
            if (mode == UnityEngine.SceneManagement.LoadSceneMode.Single) RemettreAZero();
        }

        static void RemettreAZero()
        {
            assis = stanleyABord = false;
            pose = null;
            parentStanley = null;
            corpsCoupe = null;
            collidersCoupes.Clear();
        }

        // Stanley descend quand John descend, une fois arrivés ; une étape peut le garder à bord (les courses : il attend dans le pick-up).
        protected virtual bool StanleyDescendALArrivee => true;

        protected override bool StanleyAssis => assis;

        // Le repère du bassin côté passager, accroché à la carrosserie posée sur la route (null : pas de volant).
        Transform AssisePassager()
        {
            var sol = camionnette.GetComponent<RouesAuSol>();
            var parent = sol && sol.Modele ? sol.Modele : camionnette.transform;
            var deja = parent.Find("AssisePassager");
            if (deja) return deja;
            Transform volant = null;
            foreach (var t in camionnette.GetComponentsInChildren<Transform>(true))
                if (t.name == "SteeringWheel") { volant = t; break; }
            if (!volant) return null;
            var v = camionnette.transform;
            Vector3 local = v.InverseTransformPoint(volant.position);
            local.x = -local.x;
            var assise = new GameObject("AssisePassager").transform;
            assise.SetParent(parent, true);
            assise.SetPositionAndRotation(v.TransformPoint(local) + v.TransformVector(bassinDepuisVolant), Quaternion.LookRotation(v.forward));
            return assise;
        }

        // La portière passager : une pièce ouvrante qui n'est pas celle du conducteur, sur le côté droit.
        PieceOuvrante PortierePassager()
        {
            foreach (var p in camionnette.GetComponentsInChildren<PieceOuvrante>(true))
                if (!p.Entree && camionnette.transform.InverseTransformPoint(p.transform.position).x > 0.3f) return p;
            return null;
        }

        IEnumerator AsseoirStanley()
        {
            var assise = AssisePassager();
            if (!assise)
            {
                stanley.gameObject.SetActive(false);
                stanleyABord = true;
                yield break;
            }
            stanleyABord = true;
            var animator = stanley.GetComponentInChildren<Animator>();
            bool squelette = animator && animator.isHuman;
            var porte = PortierePassager();
            if (porte)
            {
                porte.Ouvrir();
                yield return new WaitForSeconds(porte.Duree * 0.85f);
            }
            collidersCoupes.Clear();
            foreach (var c in stanley.GetComponentsInChildren<Collider>())
                if (c.enabled) { c.enabled = false; collidersCoupes.Add(c); }
            corpsCoupe = stanley.GetComponentInChildren<CorpsPnj>();
            if (corpsCoupe && corpsCoupe.enabled) corpsCoupe.enabled = false; else corpsCoupe = null;
            parentStanley = stanley.parent;
            stanley.SetParent(assise.parent, true);
            if (squelette)
            {
                stanley.SetPositionAndRotation(assise.position, assise.rotation);
                pose = stanley.GetComponent<PoseAssisePnj>() ? stanley.GetComponent<PoseAssisePnj>() : stanley.gameObject.AddComponent<PoseAssisePnj>();
                pose.assise = assise;
                pose.mainGauche = pose.mainDroite = null;
                pose.enabled = true;
            }
            else
            {
                // Stanley provisoire (une capsule, sans squelette) : debout, enfoncé dans le siège pour que sa tête soit à hauteur d'un
                // passager assis (le bas est caché par la carrosserie).
                stanley.SetPositionAndRotation(assise.position - Vector3.up * bassinDebout, assise.rotation);
            }
            assis = true;
            if (porte) porte.FermerDoucement();
        }

        // Il se lève : plus de pose assise, il retrouve son parent, ses colliders et son corps.
        void LeverStanley()
        {
            if (!assis) return;
            assis = false;
            if (pose) pose.enabled = false;
            stanley.SetParent(parentStanley, true);
            foreach (var c in collidersCoupes) if (c) c.enabled = true;
            collidersCoupes.Clear();
            if (corpsCoupe) corpsCoupe.enabled = true;
            corpsCoupe = null;
            var porte = PortierePassager();
            if (porte)
            {
                porte.Ouvrir();
                StartCoroutine(FermerApres(porte, porte.Duree + 0.4f));
            }
        }

        static IEnumerator FermerApres(PieceOuvrante porte, float secondes)
        {
            yield return new WaitForSeconds(secondes);
            if (porte) porte.FermerDoucement();
        }

        protected override void Update()
        {
            base.Update();
            if (!Commencee || Terminee || !camionnette) return;
            // Au volant avant que Stanley soit monté : la camionnette l'attend.
            if (AuVolant && !stanleyDansLaCamionnette)
            {
                camionnette.Immobilise = true;
                if (!attendsMoiDit && attendsMoi.Length > 0)
                {
                    attendsMoiDit = true;
                    var replique = attendsMoi[0];
                    ui.Dire(replique.qui, replique.texte, attendre: false);
                }
            }
            // Arrivés et John descendu : Stanley descend aussi, à sa portière (sauf s'il attend dans le pick-up).
            if (Arrives && stanleyDansLaCamionnette && !AuVolant && StanleyDescendALArrivee) DescendreStanley();
        }

        protected void DescendreStanley()
        {
            stanleyDansLaCamionnette = false;
            stanleyABord = false;
            Noter("Stanley descend du pick-up");
            LeverStanley();
            stanley.SetPositionAndRotation(Portiere, Quaternion.LookRotation(camionnette.transform.right));
            stanley.gameObject.SetActive(true);
        }

        // Pour [F9] : la camionnette garée à « place », arrêtée, John descendu à côté (côté conducteur), Stanley
        // descendu à sa portière.
        protected void GarerEtDescendre(Transform place, bool descendreStanley = true)
        {
            stanleyMarche = false;
            if (!camionnette) return;
            if (AuVolant) camionnette.Descendre();
            camionnette.Immobilise = false;
            if (place)
            {
                camionnette.Restaurer(place.position, place.rotation, -1);
                camionnette.Arreter();
                var corps = joueur.transform;
                var controleur = corps.GetComponent<CharacterController>();
                if (controleur) controleur.enabled = false;
                corps.position = camionnette.transform.position - camionnette.transform.right * 2.2f + Vector3.up * 0.05f;
                if (controleur) controleur.enabled = true;
            }
            if (descendreStanley) DescendreStanley();
            else if (!stanleyABord)
            {
                // passé avant qu'il soit monté : il s'assoit tout de suite (il attend dans le pick-up)
                stanleyDansLaCamionnette = true;
                StartCoroutine(AsseoirStanley());
            }
        }
    }
}
