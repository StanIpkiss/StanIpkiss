using UnityEngine;
using UnityEngine.InputSystem;

namespace Ranch
{
    // Déplacement à la première personne : marcher, sprinter, s'accroupir, sauter. Lit le clavier/souris
    // directement (nouveau Input System) : un prototype n'a pas besoin d'un asset d'actions.
    // Au sol, la vitesse suit deux courbes (démarrage, arrêt) ; la caméra balance au rythme des pas, penche un peu
    // en pas de côté, s'élargit en sprint et se tasse à l'atterrissage.
    // Tout se règle sur le prefab Joueur.
    [RequireComponent(typeof(CharacterController))]
    public class Joueur : MonoBehaviour
    {
        [SerializeField] Transform cameraJoueur;
        [SerializeField] float vitesseMarche = 5f;
        [Tooltip("Degrés par pixel de mouvement de souris.")]
        [SerializeField] float sensibiliteSouris = 0.12f;
        [SerializeField] float gravite = -20f;
        [Tooltip("Accélération en l'air (m/s²) : on garde un peu de contrôle pendant un saut.")]
        [SerializeField, Min(0f)] float accelerationAir = 8f;

        [Header("Courbes de vitesse (au sol)")]
        [Tooltip("Part de la vitesse (0 à 1, verticalement) selon l'élan (0 à 1, horizontalement) quand on démarre.")]
        [SerializeField] AnimationCurve courbeDemarrage = new AnimationCurve(new Keyframe(0f, 0f, 0f, 2.2f), new Keyframe(1f, 1f, 0f, 0f));
        [Tooltip("Secondes pour passer de l'arrêt à pleine vitesse (le long de la courbe de démarrage).")]
        [SerializeField, Min(0.01f)] float dureeDemarrage = 0.35f;
        [Tooltip("Part de la vitesse selon l'élan quand on lâche les touches : l'élan redescend de 1 à 0 (lu de droite à gauche).")]
        [SerializeField] AnimationCurve courbeArret = new AnimationCurve(new Keyframe(0f, 0f, 0f, 0f), new Keyframe(1f, 1f, 2f, 0f));
        [Tooltip("Secondes pour passer de pleine vitesse à l'arrêt (le long de la courbe d'arrêt).")]
        [SerializeField, Min(0.01f)] float dureeArret = 0.25f;
        [Tooltip("Degrés par seconde pour changer de direction en marchant (au-delà de 90°, on freine d'abord).")]
        [SerializeField, Min(1f)] float vitesseVirage = 720f;
        [Tooltip("Secondes pour passer d'une allure à l'autre (marche, sprint, accroupi).")]
        [SerializeField, Min(0.01f)] float dureeChangementAllure = 0.25f;

        [Header("Caméra")]
        [Tooltip("Longueur d'un pas (m) : le balancement suit la distance parcourue.")]
        [SerializeField, Min(0.1f)] float longueurPas = 0.9f;
        [Tooltip("Petit rebond vertical (m) à chaque pas, à la vitesse de marche (0 : aucun).")]
        [SerializeField, Min(0f)] float rebondPas = 0.004f;
        [Tooltip("Balancement de gauche à droite (m) sur deux pas, à la vitesse de marche.")]
        [SerializeField, Min(0f)] float balancementCote = 0.012f;
        [Tooltip("Degrés dont la caméra roule de gauche à droite avec le balancement.")]
        [SerializeField, Min(0f)] float roulisPas = 0.4f;
        [Tooltip("Degrés de penché de la caméra en pas de côté.")]
        [SerializeField, Min(0f)] float penchePasDeCote = 1.5f;
        [Tooltip("Degrés de champ de vision en plus à pleine vitesse de sprint.")]
        [SerializeField, Min(0f)] float champSprint = 6f;
        [Tooltip("Tassement de la caméra (m) par m/s de vitesse de chute à l'atterrissage.")]
        [SerializeField, Min(0f)] float tassementAtterrissage = 0.012f;
        [Tooltip("Tassement maximum (m) à l'atterrissage.")]
        [SerializeField, Min(0f)] float tassementMax = 0.2f;
        [Tooltip("Secondes pour que la caméra revienne après un atterrissage.")]
        [SerializeField, Min(0.01f)] float dureeRetourAtterrissage = 0.15f;

        [Header("Sprint")]
        [SerializeField] Key toucheSprint = Key.LeftShift;
        [Tooltip("Vitesse en sprintant (m/s), seulement en avançant.")]
        [SerializeField] float vitesseSprint = 8f;

        [Header("Accroupi")]
        [SerializeField] Key toucheAccroupi = Key.LeftCtrl;
        [Tooltip("Coché : accroupi tant que la touche est enfoncée. Décoché : la touche bascule debout / accroupi.")]
        [SerializeField] bool accroupiMaintenu = true;
        [Tooltip("Hauteur du corps accroupi (m) ; debout, c'est celle du CharacterController.")]
        [SerializeField, Min(0.5f)] float hauteurAccroupi = 1.1f;
        [Tooltip("Vitesse accroupi (m/s).")]
        [SerializeField] float vitesseAccroupi = 2.2f;
        [Tooltip("Secondes pour s'accroupir ou se relever.")]
        [SerializeField, Min(0.01f)] float dureeAccroupi = 0.15f;

        [Header("Saut")]
        [SerializeField] Key toucheSaut = Key.Space;
        [Tooltip("Hauteur du saut (m).")]
        [SerializeField, Min(0f)] float hauteurSaut = 1.1f;
        [Tooltip("On peut encore sauter pendant ce temps (s) après avoir quitté le sol (au bord d'un talus) : le saut " +
                 "ne rate pas d'un rien.")]
        [SerializeField, Min(0f)] float tempsGraceSaut = 0.12f;

        CharacterController controleur;
        Camera vue;
        Mains mains;
        float inclinaisonCamera;

        // L'objet en main empêche-t-il de sprinter (IEmpecheDeCourir) ?
        bool EmpecheDeCourir()
        {
            if (!mains) mains = GetComponent<Mains>();
            if (mains && mains.Porte && mains.Porte.EmpecheDeCourir) return true;
            return mains && mains.Inventaire && mains.Inventaire.EnMain is IEmpecheDeCourir objet && objet.EmpecheDeCourir;
        }

        // Une bête à la corde (2026-12-19, Benjamin : à pied, « faut pas que ça soit autant facile qu'un cheval, mais il faut qu'on puisse y arriver ») :
        // il court à SON allure à elle. Elle reste donc toujours derrière lui, la corde ne s'étire pas.
        float VitesseDeCourse
        {
            get
            {
                var reglages = ReglagesRanch.Charges;
                return reglages && mains && mains.BetesMenees.Count > 0 ? Mathf.Min(vitesseSprint, Mathf.Max(vitesseMarche, reglages.allureAvecBete)) : vitesseSprint;
            }
        }

        // La corde d'une bête, tendue : elle le retient (CordeTendue).
        public CordeTendue Corde { get; } = new CordeTendue();

        // Un objet porté à deux mains (carton, meuble) ralentit la marche.
        float FacteurPortage
        {
            get
            {
                if (!mains) mains = GetComponent<Mains>();
                if (mains && mains.Porte) return mains.Porte.FacteurVitesse;
                return mains ? TroncRanch.Frein(mains) : 1f;   // (un tronc au bout du lasso, à pied)
            }
        }
        float vitesseVerticale;
        Vector3 vitesseHorizontale;
        float dernierSol = float.NegativeInfinity;
        // Debout : la hauteur du corps et de la caméra au départ ; « hauteur » est celle du moment.
        float hauteurDebout, cameraDebout, cameraCote, cameraFond, hauteur;
        bool veutAccroupi;

        // Au sol : l'élan (0 à 1) le long de la courbe en cours, la direction suivie, la vitesse de l'allure du moment.
        float elan;
        bool demarre;
        Vector3 directionSuivie;
        float vitesseAllure, changementAllure;
        bool etaitAuSol = true;

        // Caméra : la phase des pas, la force du balancement, le penché, le tassement d'atterrissage, le champ de départ.
        float hausseVisee;   // m : accroupi et en visant, il se redresse un peu
        const float HausseVisee = 0.17f;
        float phasePas, forceBalancement, penche, tassement, retourTassement, champDeBase;

        // Pendant un geste (puiser, verser) on peut regarder mais pas marcher.
        public bool DeplacementBloque { get; set; }

        // Pendant un mini-jeu, la souris sert au geste et la caméra est cadrée ailleurs.
        public bool RegardBloque { get; set; }

        public bool Accroupi => hauteur < hauteurDebout - 0.01f;

        // Hauteur des yeux au-dessus des pieds, debout : un cheval y pose les yeux de son cavalier.
        public float HauteurYeux => cameraDebout;

        // Ce qui porte le joueur (un cheval) fait bouger son regard : tangage et roulis (degrés), champ de vision en
        // plus. Celui qui le porte les remet à zéro quand il descend.
        public float TangagePorte { get; set; }
        public float RoulisPorte { get; set; }
        public float ChampPorte { get; set; }
        // Et sa place : le déplacement de la caméra (mètres, en repère monde).
        public Vector3 DecalagePorte { get; set; }

        // Une secousse du regard (degrés : tangage, roulis), par exemple une bête qui tire sur la corde du lasso. Celui
        // qui secoue la remet à zéro quand il a fini.
        public Vector2 SecousseCamera { get; set; }

        // La VISÉE d'une arme (Pistolet, 2026-11-30) : degrés de champ de vision en moins (0 : rien), remis à zéro par l'arme rangée.
        public float ZoomVisee { get; set; }

        // Le RECUL d'un tir : le regard monte de « degres » (il y reste : au joueur de redescendre, comme une vraie arme).
        public void Recul(float degres) => inclinaisonCamera = Mathf.Clamp(inclinaisonCamera - degres, -85f, 85f);

        // Le joueur de la scène (celui que les bêtes fuient quand il les pousse : voir Bovin).
        public static Joueur Actuel { get; private set; }

        void OnDestroy()
        {
            if (Actuel == this) Actuel = null;
        }

        void Awake()
        {
            Actuel = this;
            controleur = GetComponent<CharacterController>();
            hauteurDebout = hauteur = controleur.height;
            cameraDebout = cameraJoueur.localPosition.y;
            cameraCote = cameraJoueur.localPosition.x;
            cameraFond = cameraJoueur.localPosition.z;
            vue =cameraJoueur.GetComponent<Camera>();
            if (vue) champDeBase = vue.fieldOfView;
            vitesseAllure = vitesseMarche;
            directionSuivie = transform.forward;
        }

        void Start()
        {
            VerrouillerCurseur();
        }

        static void VerrouillerCurseur()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        void Update()
        {
            var clavier = Keyboard.current;
            var souris = Mouse.current;

            // Dans l'éditeur, Échap libère le curseur : un clic dans la vue Game le recapture.
            // Pas pendant un menu : le clic sert alors aux boutons.
            if (!RegardBloque && souris != null && souris.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked)
                VerrouillerCurseur();

            bool libre = !DeplacementBloque && clavier != null && controleur.enabled;
            Vector2 direction = Vector2.zero;
            if (libre)
            {
                // Touches PHYSIQUES : wKey = la touche en haut à gauche, donc Z sur AZERTY
                // et W sur QWERTY. ZQSD et WASD marchent sans rien configurer.
                if (clavier.wKey.isPressed) direction.y += 1f;
                if (clavier.sKey.isPressed) direction.y -= 1f;
                if (clavier.dKey.isPressed) direction.x += 1f;
                if (clavier.aKey.isPressed) direction.x -= 1f;
            }

            if (!RegardBloque)
            {
                if (souris != null)
                {
                    // Le delta souris est déjà par frame : pas de Time.deltaTime ici.
                    Vector2 delta = souris.delta.ReadValue() * sensibiliteSouris;
                    transform.Rotate(0f, delta.x, 0f);
                    inclinaisonCamera = Mathf.Clamp(inclinaisonCamera - delta.y, -85f, 85f);
                }
            }

            float versLaBete = Corde.Tourner(transform.forward, Time.deltaTime);   // (toujours appelée : la secousse s'y éteint)
            if (!RegardBloque) transform.Rotate(0f, versLaBete, 0f);
            Accroupir(libre && AccroupiVoulu(clavier));

            bool auSol = controleur.isGrounded;
            if (auSol) dernierSol = Time.time;

            // Allure voulue : accroupi, sprint (en avançant, debout, au sol), ou marche ; on passe de l'une à l'autre en douceur.
            // Pas avec un objet qui l'en empêche en main (la longe : IEmpecheDeCourir).
            bool sprint = libre && !Accroupi && auSol && direction.y > 0f && clavier[toucheSprint].isPressed && !EmpecheDeCourir();
            float allure = (Accroupi ? vitesseAccroupi : sprint ? VitesseDeCourse : vitesseMarche) * FacteurPortage;
            vitesseAllure = Mathf.SmoothDamp(vitesseAllure, allure, ref changementAllure, dureeChangementAllure);
            Vector3 voulue = Vector3.ClampMagnitude(transform.forward * direction.y + transform.right * direction.x, 1f);

            if (auSol && !etaitAuSol)
            {
                // Atterrissage : la caméra se tasse selon la chute, et l'élan reprend la vitesse qu'on avait en l'air.
                tassement = -Mathf.Min(tassementMax, Mathf.Max(0f, -vitesseVerticale - 4f) * tassementAtterrissage);
                ReprendreElan();
            }
            if (auSol) Avancer(voulue);
            else vitesseHorizontale = Vector3.MoveTowards(vitesseHorizontale, voulue * vitesseAllure, accelerationAir * Time.deltaTime);
            etaitAuSol = auSol;

            // Saut : au sol (ou juste après l'avoir quitté), debout.
            if (libre && clavier[toucheSaut].wasPressedThisFrame && !Accroupi && Time.time - dernierSol <= tempsGraceSaut && vitesseVerticale <= 0f)
            {
                vitesseVerticale = Mathf.Sqrt(2f * -gravite * hauteurSaut);
                dernierSol = float.NegativeInfinity;
            }
            else if (auSol && vitesseVerticale < 0f) vitesseVerticale = -2f;
            vitesseVerticale += gravite * Time.deltaTime;

            if (!mains || !mains.Monture) vitesseHorizontale = Corde.Retenir(mains, transform.position, vitesseHorizontale, Time.deltaTime);
            Vector3 deplacement = vitesseHorizontale;
            deplacement.y = vitesseVerticale;
            if (controleur.enabled)
            {
                var contacts = controleur.Move(deplacement * Time.deltaTime);
                // La tête touche un plafond : le saut s'arrête là.
                if ((contacts & CollisionFlags.Above) != 0 && vitesseVerticale > 0f) vitesseVerticale = 0f;
            }
            else
            {
                vitesseHorizontale = Vector3.zero;
                elan = 0f;
            }

            AnimerCamera(auSol, direction.x);
        }

        // Au sol : l'élan monte le long de la courbe de démarrage tant qu'on appuie, redescend le long de la courbe
        // d'arrêt quand on lâche. Pour faire demi-tour, on freine d'abord, puis on repart dans l'autre sens.
        void Avancer(Vector3 voulue)
        {
            bool appuie = voulue.sqrMagnitude > 0.01f;
            if (appuie)
            {
                Vector3 sens = voulue.normalized;
                if (elan > 0.05f && Vector3.Dot(sens, directionSuivie) < 0f) appuie = false;
                else directionSuivie = elan <= 0.05f ? sens : Vector3.RotateTowards(directionSuivie, sens, vitesseVirage * Mathf.Deg2Rad * Time.deltaTime, 0f);
            }
            if (appuie != demarre)
            {
                // On change de courbe : l'élan est replacé pour garder la même vitesse (pas d'à-coup).
                float part = Part();
                demarre = appuie;
                elan = ElanPour(demarre ? courbeDemarrage : courbeArret, part);
            }
            elan = Mathf.Clamp01(elan + (demarre ? Time.deltaTime / dureeDemarrage : -Time.deltaTime / dureeArret));
            // En diagonale au clavier comme en droite : la vitesse ne dépend que de l'élan (et d'un appui partiel).
            float appui = demarre ? Mathf.Clamp01(voulue.magnitude) : 1f;
            vitesseHorizontale = directionSuivie * (Part() * appui * vitesseAllure);
        }

        float Part() => Mathf.Clamp01((demarre ? courbeDemarrage : courbeArret).Evaluate(elan));

        // En touchant le sol, l'élan reprend la vitesse horizontale qu'on avait (on ne s'arrête pas net après un saut).
        void ReprendreElan()
        {
            Vector3 v = vitesseHorizontale;
            v.y = 0f;
            if (v.sqrMagnitude > 0.0001f) directionSuivie = v.normalized;
            elan = ElanPour(demarre ? courbeDemarrage : courbeArret, Mathf.Clamp01(v.magnitude / Mathf.Max(0.01f, vitesseAllure)));
        }

        // L'élan qui donne cette part de vitesse sur la courbe (courbe croissante de 0 à 1).
        static float ElanPour(AnimationCurve courbe, float part)
        {
            float bas = 0f, haut = 1f;
            for (int i = 0; i < 16; i++)
            {
                float milieu = (bas + haut) / 2f;
                if (courbe.Evaluate(milieu) < part) bas = milieu;
                else haut = milieu;
            }
            return (bas + haut) / 2f;
        }

        // Le regard, le balancement des pas, le penché en pas de côté, le tassement d'atterrissage et le champ du sprint.
        // Rien quand un mini-jeu ou le PC tient la caméra ailleurs.
        void AnimerCamera(bool auSol, float pasDeCote)
        {
            float vitesse = new Vector2(vitesseHorizontale.x, vitesseHorizontale.z).magnitude;
            float dt = Time.deltaTime;

            // La phase avance avec la distance parcourue ; un cycle complet = deux pas (gauche, droite).
            phasePas += vitesse * dt / longueurPas * Mathf.PI;
            float voulue = auSol && controleur.enabled ? Mathf.Clamp(vitesse / Mathf.Max(0.01f, vitesseMarche), 0f, 1.4f) : 0f;
            forceBalancement = Mathf.Lerp(forceBalancement, voulue, 1f - Mathf.Exp(-10f * dt));
            if (forceBalancement < 0.01f) phasePas = 0f;
            float haut = (Mathf.Cos(2f * phasePas) - 1f) * 0.5f * rebondPas * forceBalancement;
            float cote = Mathf.Sin(phasePas) * balancementCote * forceBalancement;
            float roulis = -Mathf.Sin(phasePas) * roulisPas * forceBalancement;

            penche = Mathf.Lerp(penche, -pasDeCote * penchePasDeCote * Mathf.Min(1f, vitesse / Mathf.Max(0.01f, vitesseMarche)), 1f - Mathf.Exp(-8f * dt));
            tassement = Mathf.SmoothDamp(tassement, 0f, ref retourTassement, dureeRetourAtterrissage);

            bool tenue = !RegardBloque && cameraJoueur.parent == transform;
            if (vue)
            {
                float sprint = Mathf.InverseLerp(vitesseMarche, vitesseSprint, vitesse);
                float champ = champDeBase + (tenue ? sprint * champSprint + ChampPorte - ZoomVisee : 0f);
                vue.fieldOfView = tenue ? Mathf.Lerp(vue.fieldOfView, champ, 1f - Mathf.Exp(-6f * dt)) : champDeBase;
            }
            if (!tenue) return;
            // (2026-12-28, Benjamin : accroupi en visant, la caméra « va vers trop le bas » : les yeux étaient à 0,90 m, plus bas qu'un capot)
            bool redresse = Accroupi && ZoomVisee > 0f && (hausseVisee > 0f || PlaceAuDessus(HausseVisee));
            hausseVisee = Mathf.MoveTowards(hausseVisee, redresse ? HausseVisee : 0f, dt * 1.1f);
            Vector3 porte = transform.InverseTransformDirection(DecalagePorte + Corde.Decalage);
            cameraJoueur.localPosition = new Vector3(cameraCote + cote + porte.x, cameraDebout - (hauteurDebout - hauteur) + Mathf.Min(hausseVisee, hauteurDebout - hauteur) + haut + tassement + porte.y, cameraFond + porte.z);
            regardDroit = Quaternion.Euler(inclinaisonCamera + TangagePorte + SecousseCamera.x + Corde.Secousse.x, 0f,
                penche + roulis + RoulisPorte + SecousseCamera.y + Corde.Choc * 1.2f + Corde.Secousse.y);
            cameraJoueur.localRotation = regardDroit;
        }

        // Le regard sans la pente du véhicule.
        Quaternion regardDroit = Quaternion.identity;

        // Au volant : le regard penche avec la cabine (Vehicule, après AnimerCamera). Rien quand un mini-jeu ou un menu tient la caméra.
        public void PencherRegard(Quaternion penteMonde)
        {
            if (RegardBloque || cameraJoueur.parent != transform) return;
            cameraJoueur.localRotation = Quaternion.Inverse(transform.rotation) * penteMonde * transform.rotation * regardDroit;
        }

        // Après une cinématique qui a tenu la caméra : le corps prend le cap de la caméra, le regard son inclinaison,
        // et le joueur repart à l'arrêt.
        public void ReprendreRegard()
        {
            Vector3 angles = cameraJoueur.eulerAngles;
            transform.rotation = Quaternion.Euler(0f, angles.y, 0f);
            inclinaisonCamera = Mathf.Clamp(Mathf.DeltaAngle(0f, angles.x), -85f, 85f);
            cameraJoueur.localRotation = Quaternion.Euler(inclinaisonCamera, 0f, 0f);
            vitesseHorizontale = Vector3.zero;
            vitesseVerticale = 0f;
            elan = 0f;
            demarre = false;
            etaitAuSol = true;
        }

        // Maintenu : enfoncée = accroupi. Bascule : chaque appui change d'état.
        bool AccroupiVoulu(Keyboard clavier)
        {
            if (accroupiMaintenu) return clavier[toucheAccroupi].isPressed;
            if (clavier[toucheAccroupi].wasPressedThisFrame) veutAccroupi = !veutAccroupi;
            return veutAccroupi;
        }

        // Le corps rapetisse (pieds au sol), la caméra descend d'autant. On ne se relève pas sous un obstacle.
        void Accroupir(bool voulu)
        {
            if (!controleur.enabled) voulu = false;
            float cible = voulu ? hauteurAccroupi : hauteurDebout;
            if (cible > hauteur && !PlaceAuDessus(hauteurDebout - hauteur)) cible = hauteur;
            hauteur = Mathf.MoveTowards(hauteur, cible, (hauteurDebout - hauteurAccroupi) / dureeAccroupi * Time.deltaTime);
            controleur.height = hauteur;
            controleur.center = new Vector3(controleur.center.x, hauteur / 2f, controleur.center.z);
            // La caméra descend d'autant : voir AnimerCamera.
        }

        // Y a-t-il la place de grandir de « montee » au-dessus de la tête ?
        bool PlaceAuDessus(float montee)
        {
            if (montee <= 0.001f) return true;
            float rayon = controleur.radius * 0.95f;
            Vector3 tete = transform.position + Vector3.up * (hauteur - controleur.radius);
            return !Physics.SphereCast(tete, rayon, Vector3.up, out _, montee, ~0, QueryTriggerInteraction.Ignore);
        }
    }
}
