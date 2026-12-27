using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ranch
{
    // Le corps du joueur (modèle animé JoueurModele, voir Docs/Joueur.md « Corps du joueur ») : il suit le déplacement du Joueur (marche,
    // course, recul, pas de côté, accroupi, saut, chute) et se voit en première personne en baissant les yeux. La tête est rendue partout
    // SAUF par la caméra du joueur (calque « TeteJoueur », retiré de son masque : la caméra est dedans) ; une copie « ombre seulement » garde
    // l'ombre de la tête dans sa vue. Sans ce calque dans le projet, la tête ne projette que son ombre. À cheval, au volant ou assis, le corps
    // est caché en attendant ses poses.
    // Posé sur la racine du prefab Joueur, à côté de Joueur. Le corps lui-même est le nœud « CorpsAnime ».
    // Après les objets tenus (le Lasso se place à l'ordre 100) : les mains se posent sur eux là où ils sont à cette image.
    [DefaultExecutionOrder(200)]
    public partial class CorpsJoueur : MonoBehaviour
    {
        // Le calque de la tête (créé dans le projet par l'éditeur, AjoutModeleJoueur.AssurerCalqueTete).
        public const string CalqueTete = "TeteJoueur";

        [SerializeField] Animator animator;
        [Tooltip("Rendus de la tête (tête, chapeau, barbe, lunettes) : invisibles pour la caméra du joueur seulement.")]
        [SerializeField] Renderer[] tete = new Renderer[0];

        [Header("Vitesse propre des animations (m/s, pied posé, mesurée sous Blender)")]
        [SerializeField, Min(0.1f)] float vitesseMarche = 1.53f;
        [Tooltip("Course devant (Run_1), mais aussi de côté (Strafe_Run) et en arrière (Run_Back), faites à partir d'elle.")]
        [SerializeField, Min(0.1f)] float vitesseCourse = 3.88f;
        [SerializeField, Min(0.1f)] float vitesseRecul = 1.53f;
        [SerializeField, Min(0.1f)] float vitessePasDeCote = 0.68f;
        [Tooltip("Marche accroupie, devant et derrière (Crouch_Walk, Crouch_Walk_Back).")]
        [SerializeField, Min(0.1f)] float vitesseAccroupi = 1.36f;
        [Tooltip("Pas de côté accroupi (Crouch_Strafe).")]
        [SerializeField, Min(0.1f)] float vitesseAccroupiCote = 0.99f;
        [Tooltip("Vitesse du joueur (m/s) à partir de laquelle on joue la course pure (devant, de côté, en arrière) : la même que la " +
                 "position des courses dans le mélange « Deplacement » du contrôleur. En dessous, marche et course se mélangent.")]
        [SerializeField, Min(0.1f)] float seuilCourse = 4f;
        [Tooltip("La lecture accélère ou ralentit pour suivre la vitesse du joueur, entre ces bornes (au-delà, les pieds glissent un peu " +
                 "plutôt que de pédaler).")]
        [SerializeField, Min(0.1f)] float lectureMin = 0.8f;
        [SerializeField, Min(0.1f)] float lectureMax = 2.1f;

        [Header("Sous la caméra")]
        [Tooltip("Distance horizontale (m) de la caméra devant l'os de la tête, tenue quoi que fasse l'animation (course penchée, accroupi) : " +
                 "le corps glisse de quelques centimètres sous la caméra. Plus petit : on voit plus de son torse en baissant les yeux, mais " +
                 "on risque de voir l'intérieur du col.")]
        [SerializeField] float cameraDevantTete = 0.10f;
        [Tooltip("En baissant les yeux, la caméra avance d'autant en plus (m, regard à la verticale), comme la tête qui se penche : on voit " +
                 "son torse et ses pieds, pas l'intérieur du col.")]
        [SerializeField, Min(0f)] float avanceRegardBas = 0.30f;
        [Tooltip("Secondes pour que le corps se recale sous la caméra.")]
        [SerializeField, Min(0f)] float lissageRecalage = 0.05f;

        [Header("Virage sur place (la souris tourne le regard)")]
        [Tooltip("À l'arrêt, le corps ne suit pas le regard tant que l'écart reste sous cet angle (degrés) : seule la tête (la caméra) tourne. " +
                 "Au-delà, il fait un pas de rotation (Turn_L / Turn_R) jusqu'à se remettre face au regard.")]
        [SerializeField, Range(10f, 120f)] float seuilVirage = 50f;
        [Tooltip("Le pas de rotation s'arrête quand le corps est à moins de cet angle du regard (degrés).")]
        [SerializeField, Range(1f, 30f)] float finVirage = 8f;
        [Tooltip("Vitesse de lecture du pas de rotation (1 : un quart de tour en 0,87 s).")]
        [SerializeField, Min(0.1f)] float lectureVirage = 1.2f;
        [Tooltip("En marchant, secondes pour que le corps se remette face au regard.")]
        [SerializeField, Min(0f)] float lissageCorpsEnMarche = 0.1f;
        [Tooltip("Part de l'écart corps-regard que prend le buste (0 à 1) : les épaules suivent le regard au-dessus des hanches, les jambes " +
                 "restent et font leur pas de rotation. 1 : épaules toujours face au regard (le bras qui tient un objet ne se tord pas).")]
        [SerializeField, Range(0f, 1f)] float torsionBuste = 1f;
        [Tooltip("Torsion du buste au plus (degrés), au-delà de laquelle le pas de rotation rattrape.")]
        [SerializeField, Range(0f, 120f)] float torsionMax = 90f;

        [Header("Mains sur les objets tenus")]
        [Tooltip("Secondes pour que la main arrive sur un objet pris (ou reparte quand on le range).")]
        [SerializeField, Min(0.01f)] float lissageMains = 0.15f;
        [Tooltip("Où pointe le coude (repère du joueur : x vers l'extérieur, y en haut, z devant).")]
        [SerializeField] Vector3 directionCoude = new Vector3(0.6f, -1f, -0.3f);

        [Header("Réactions")]
        [Tooltip("Secondes pour que l'animation suive un changement de vitesse ou de direction.")]
        [SerializeField, Min(0f)] float lissage = 0.1f;
        [Tooltip("Vitesse verticale (m/s) au moment de quitter le sol au-delà de laquelle c'est un saut (pas une marche qu'on descend).")]
        [SerializeField, Min(0f)] float vitesseSaut = 1.5f;

        Joueur joueur;
        Mains mains;
        CharacterController controleur;
        Transform cameraJoueur, osTete, corps;
        Renderer[] rendus;
        bool visible = true, etaitAuSol = true, controleurValide;
        float enLAir;
        Vector3 positionPrecedente;
        // Le cap du corps (degrés, monde), séparé de celui du regard (la racine du joueur, que la souris tourne).
        float lacetCorps;
        bool enVirage;
        int sensVirage;
        float debutVirage;

        static readonly int EtatDeplacement = Animator.StringToHash("Deplacement");
        static readonly int EtatTurnL = Animator.StringToHash("Turn_L");
        static readonly int EtatTurnR = Animator.StringToHash("Turn_R");

        static readonly int Avant = Animator.StringToHash("Avant");
        static readonly int Cote = Animator.StringToHash("Cote");
        static readonly int AccroupiP = Animator.StringToHash("Accroupi");
        static readonly int AuSol = Animator.StringToHash("AuSol");
        static readonly int EnLAir = Animator.StringToHash("EnLAir");
        static readonly int Saute = Animator.StringToHash("Saute");

        // Pour le banc d'essai et le réglage : la vitesse de lecture du moment.
        public float Lecture => animator ? animator.speed : 1f;
        public Animator Animateur => animator;
        public float CameraDevantTete { get => cameraDevantTete; set => cameraDevantTete = value; }
        public float AvanceRegardBas { get => avanceRegardBas; set => avanceRegardBas = value; }
        // Écart (degrés) entre le regard et le corps : 0 = le corps fait face au regard.
        public float EcartCorpsRegard => Mathf.DeltaAngle(lacetCorps, transform.eulerAngles.y);
        public bool EnVirage => enVirage;
        // Un écran où sa main compte (MenuMise : l'argent qu'il montre) : son corps reste visible pendant qu'il est ouvert.
        public bool VisibleMalgreMenu { get; set; }

        // Le corps tout de suite face au regard (après une téléportation : lit, chargement, cinématique).
        public void AlignerCorps()
        {
            lacetCorps = transform.eulerAngles.y;
            enVirage = false;
        }
        // Une main posée ailleurs que sur un objet tenu (la caresse du cheval) : le point (monde) où va le poignet, donné à CHAQUE image (il est oublié
        // après) ; la main y va et en revient en douceur (`lissageMains`). La droite, ou la gauche si la droite tient un objet (voir PoserMainLibre).
        public Vector3? MainDroiteSur { get; set; }
        float poidsMainLibre;
        Vector3 cibleMainLibre;
        // Pour le banc : la distance (m) restante entre le poignet droit et la cible de la main libre, et la part de la main posée (0 à 1).
        public float ErreurMainLibre { get; private set; }
        public float PoidsMainLibre => poidsMainLibre;
        // La main libre peut-elle toucher ce point ? (Le bras tendu à 95 % depuis l'épaule de la main qui servira : la droite, ou la gauche si la droite tient un
        // objet.) Sinon elle se tend vers lui sans l'atteindre.
        public string DiagnosticAtteinte { get; private set; }

        public bool AtteintMainLibre(Vector3 point)
        {
            // Ce qu'a fait la main à l'image d'avant : posée (poids), le poignet sur sa cible (le bras et l'avance du corps ont suffi), près de ce point.
            bool atteint = poidsMainLibre > 0.8f && ErreurMainLibre < 0.06f && (point - cibleMainLibre).magnitude < 0.3f;
            if (DiagnostiquerMains) DiagnosticAtteinte = $"poids {poidsMainLibre:F2}, poignet à {ErreurMainLibre * 100f:F1} cm de sa cible, avance du corps {avanceLissee:F2} m, cible à {(point - cibleMainLibre).magnitude:F2} m : {(atteint ? "touche" : "ne touche pas")}";
            return atteint;
        }

        // La main qui sert de main libre (la droite, ou la gauche quand la droite tient un objet).
        public Transform MainLibre => (mainLibreGauche ? brasGauche : brasDroit) is { Length: > 2 } b ? b[2] : null;
        // La main libre est-elle la gauche (la droite tient un objet) ? Y en a-t-il une (pas d'objet à deux mains) ? (Le téléphone, 2026-11-18.)
        public bool MainLibreGauche => prise.valide;
        public bool MainLibreDisponible => !prise.valide || !prise.deuxMains;

        // L'épaule de la main libre et la longueur de son bras (m) : pour choisir un geste au coude plié (RemiseArgent).
        public bool BrasMainLibre(out Vector3 epaule, out float longueur)
        {
            var b = mainLibreGauche ? brasGauche : brasDroit;
            epaule = Vector3.zero;
            longueur = 0f;
            if (b == null || b.Length < 3 || !b[0] || !b[1] || !b[2]) return false;
            epaule = b[0].position;
            longueur = (b[1].position - b[0].position).magnitude + (b[2].position - b[1].position).magnitude;
            return true;
        }

        // Pour le banc : l'objet tenu dont les mains suivent la prise, et la distance (m) restante entre chaque poignet et sa cible.
        public PriseEnMain PriseTenue { get; private set; }
        public float ErreurPoignetDroit { get; private set; }
        public float ErreurPoignetGauche { get; private set; }
        public string DiagnosticMains { get; private set; }
        public bool DiagnostiquerMains { get; set; }   // le banc l'allume pour lire DiagnosticMains

        Transform[] brasDroit, brasGauche;   // haut du bras, avant-bras, main
        Transform doigtDroit, doigtGauche;   // la base des majeurs : donne la direction des doigts
        Transform pouceDroit, pouceGauche;   // la base des pouces : fixe la rotation de la main autour des doigts
        float poidsDroit, poidsGauche;

        void Awake()
        {
            joueur = GetComponent<Joueur>();
            mains = GetComponent<Mains>();
            controleur = GetComponent<CharacterController>();
            if (!animator || !joueur || !controleur)
            {
                Debug.LogError("CorpsJoueur : il faut un Animator lié, et Joueur et CharacterController sur le même objet.", this);
                enabled = false;
                return;
            }
            // Un contrôleur sans ses paramètres (vide, ou pas celui du déplacement) : une erreur claire, une fois, plutôt que des milliers.
            controleurValide = false;
            if (animator.runtimeAnimatorController)
                foreach (var p in animator.parameters)
                    if (p.nameHash == Avant) controleurValide = true;
            if (!controleurValide)
                Debug.LogError($"CorpsJoueur : le contrôleur « {(animator.runtimeAnimatorController ? animator.runtimeAnimatorController.name : "aucun")} » " +
                               "n'a pas les paramètres du déplacement (Avant, Cote, Accroupi…) : le corps reste immobile. Relancer « Ranch > Migrations > " +
                               "Joueur : importer le modèle animé (Modular Man) ».", this);
            positionPrecedente = transform.position;
            var cam = GetComponentInChildren<Camera>(true);
            cameraJoueur = cam ? cam.transform : null;
            int calque = LayerMask.NameToLayer(CalqueTete);
            foreach (var r in tete)
            {
                if (!r) continue;
                if (calque < 0 || !cam)
                {
                    r.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
                    continue;
                }
                // Une caméra ne dessine pas non plus l'ombre d'un calque qu'elle ignore : une copie « ombre seulement », sur le calque d'origine
                // et collée aux mêmes os, garde l'ombre de la tête dans la vue du joueur.
                if (r is SkinnedMeshRenderer peau) CopieOmbre(peau);
                r.gameObject.layer = calque;
            }
            if (calque >= 0 && cam) cam.cullingMask &= ~(1 << calque);
            rendus = animator.GetComponentsInChildren<Renderer>(true);
            // La boîte du corps recalculée à chaque image sur les os : avec la main portée au visage (et les bras posés sur les objets par IK),
            // elle sortait du champ de la caméra alors que la main était à l'écran, et Unity cessait de dessiner le corps (mesuré : 100 images
            // sur 108 en fumant, « la main et la cigarette disparaissent par moments »). Un seul personnage : le coût est négligeable.
            foreach (var r in rendus)
                if (r is SkinnedMeshRenderer peau) peau.updateWhenOffscreen = true;
            osTete = animator.GetBoneTransform(HumanBodyBones.Head);
            // Le nœud qui porte le corps, juste sous la racine du joueur.
            corps = animator.transform;
            while (corps.parent && corps.parent != transform) corps = corps.parent;
            // La rotation de racine du quart de tour (Turn_L / Turn_R) tourne le cap du corps ; les autres clips sont sur place.
            brasDroit = new[] { animator.GetBoneTransform(HumanBodyBones.RightUpperArm), animator.GetBoneTransform(HumanBodyBones.RightLowerArm), animator.GetBoneTransform(HumanBodyBones.RightHand) };
            brasGauche = new[] { animator.GetBoneTransform(HumanBodyBones.LeftUpperArm), animator.GetBoneTransform(HumanBodyBones.LeftLowerArm), animator.GetBoneTransform(HumanBodyBones.LeftHand) };
            doigtDroit = animator.GetBoneTransform(HumanBodyBones.RightMiddleProximal);
            doigtGauche = animator.GetBoneTransform(HumanBodyBones.LeftMiddleProximal);
            pouceDroit = animator.GetBoneTransform(HumanBodyBones.RightThumbProximal);
            pouceGauche = animator.GetBoneTransform(HumanBodyBones.LeftThumbProximal);
            lacetCorps = transform.eulerAngles.y;
            animator.applyRootMotion = true;
            var racine = animator.GetComponent<RacineCorps>();
            if (!racine) racine = animator.gameObject.AddComponent<RacineCorps>();
            racine.Tourne = rotation =>
            {
                if (enVirage) lacetCorps += Mathf.DeltaAngle(0f, rotation.eulerAngles.y);
            };
        }

        // Le buste (colonne : bas, poitrine, haut de poitrine) prend l'écart entre le corps et le regard, réparti sur ses os, autour de la
        // verticale : les épaules suivent la caméra, les hanches et les jambes restent (le pas de rotation les rattrape au-delà du seuil).
        static readonly (HumanBodyBones os, float part)[] Colonne =
            { (HumanBodyBones.Spine, 0.3f), (HumanBodyBones.Chest, 0.35f), (HumanBodyBones.UpperChest, 0.35f) };

        // L'angle se mesure sur la pose réelle après l'animation (la ligne des épaules), pas sur l'écart corps-regard : le pas de rotation
        // tourne déjà le buste en avance (mesuré : coude déplacé de 13 cm pendant un quart de tour avec l'écart seul).
        void TordreBuste()
        {
            if (brasDroit[0] == null || brasGauche[0] == null) return;
            Vector3 epaules = Vector3.ProjectOnPlane(brasDroit[0].position - brasGauche[0].position, Vector3.up);
            if (epaules.sqrMagnitude < 1e-4f) return;
            float ecartEpaules = Vector3.SignedAngle(epaules, transform.right, Vector3.up);
            float angle = Mathf.Clamp(ecartEpaules * torsionBuste, -torsionMax, torsionMax);
            if (Mathf.Abs(angle) < 0.01f) return;
            float reste = 0f;
            foreach (var (os, part) in Colonne)
            {
                var t = animator.GetBoneTransform(os);
                if (!t) { reste += part; continue; }   // squelette sans cet os : sa part va au suivant
                t.rotation = Quaternion.AngleAxis(angle * (part + reste), Vector3.up) * t.rotation;
                reste = 0f;
            }
        }

        static void CopieOmbre(SkinnedMeshRenderer peau)
        {
            var copie = new GameObject(peau.name + " (ombre)");
            copie.layer = peau.gameObject.layer;
            copie.transform.SetParent(peau.transform.parent, false);
            copie.transform.SetLocalPositionAndRotation(peau.transform.localPosition, peau.transform.localRotation);
            copie.transform.localScale = peau.transform.localScale;
            var ombre = copie.AddComponent<SkinnedMeshRenderer>();
            ombre.sharedMesh = peau.sharedMesh;
            ombre.bones = peau.bones;
            ombre.rootBone = peau.rootBone;
            ombre.sharedMaterials = peau.sharedMaterials;
            ombre.localBounds = peau.localBounds;
            ombre.updateWhenOffscreen = peau.updateWhenOffscreen;
            ombre.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            ombre.receiveShadows = false;
        }

        // Après l'animation : le corps glisse sous la caméra pour que la tête garde sa place (horizontalement) derrière elle. Pas quand
        // une cinématique tient la caméra ailleurs.
        void LateUpdate()
        {
            if (!visible) return;
            if (EnSelle) { PoserEnSelle(); return; }
            if (TireAuVolant) { PoserAuVolant(); return; }
            // L'avance vers la main libre de l'image d'avant est retirée : le recalage sous la caméra se fait sur le corps droit (elle est remise après).
            corps.position -= avanceMainLibre;
            avanceMainLibre = Vector3.zero;
            corps.localRotation = Quaternion.Euler(0f, Mathf.DeltaAngle(transform.eulerAngles.y, lacetCorps), 0f);
            TordreBuste();
            if (!cameraJoueur || !osTete || cameraJoueur.parent != transform) return;
            Vector3 cam = transform.InverseTransformPoint(cameraJoueur.position);
            Vector3 tete = transform.InverseTransformPoint(osTete.position);
            float baisse = Mathf.Max(0f, Mathf.Sin(Mathf.DeltaAngle(0f, cameraJoueur.localEulerAngles.x) * Mathf.Deg2Rad));   // 0 devant, 1 à la verticale
            Vector3 ecart = new Vector3(cam.x - tete.x, 0f, cam.z - cameraDevantTete - avanceRegardBas * baisse - tete.z);
            float part = lissageRecalage <= 0f ? 1f : 1f - Mathf.Exp(-Time.deltaTime / lissageRecalage);
            Vector3 p = corps.localPosition + ecart * part;
            // Le CharacterController flotte de sa marge (skin width) au-dessus du sol : les pieds, eux, doivent toucher.
            p.y = -controleur.skinWidth / Mathf.Max(0.0001f, transform.lossyScale.y);
            corps.localPosition = p;
            AvancerVersMainLibre();
            MainsSurObjet();
            PoserPoings();
            AgiterLesMains();
        }

        // ───── les POINGS dans la vue (2026-11-14, Benjamin : « on ne voit pas du tout qu'il est en train de frapper ») : la caméra est dans
        // la tête, les bras du clip restent sous la vue ; pendant la garde et un coup, les mains sont menées DEVANT la caméra (cinématique
        // inverse du bras, comme pour un objet tenu) : la garde, les deux poings levés ; un coup, le poing part droit devant puis revient. Les
        // autres joueurs voient la même chose (le bras va vraiment devant). ─────
        const float CoupAller = 0.09f, CoupTenu = 0.07f, CoupRetour = 0.2f;
        float debutCoupVue = -10f, poidsGardeVue;
        bool coupVueDroit;

        // Un coup de poing vu par le joueur (PoingsJoueur).
        public void Coup(bool droit)
        {
            debutCoupVue = Time.time;
            coupVueDroit = droit;
        }

        void PoserPoings()
        {
            if (!cameraJoueur || brasDroit == null || brasGauche == null || prise.valide) return;
            var c = cameraJoueur;
            Vector3 f = c.forward, r = c.right, u = c.up;
            Vector3 gardeDroite = c.position + f * 0.3f - u * 0.17f + r * 0.13f;
            Vector3 gardeGauche = c.position + f * 0.3f - u * 0.17f - r * 0.13f;
            float t = Time.time - debutCoupVue;
            bool coup = t < CoupAller + CoupTenu + CoupRetour;
            poidsGardeVue = Mathf.MoveTowards(poidsGardeVue, Garde || coup ? 1f : 0f, Time.deltaTime / 0.12f);
            if (poidsGardeVue <= 0.001f) return;

            // le poing qui frappe : de sa garde au point d'impact, droit devant la caméra, puis retour
            Vector3 impact = c.position + f * 0.55f - u * 0.06f;
            Vector3 frappe = coupVueDroit ? gardeDroite : gardeGauche;
            if (coup)
            {
                float k = t < CoupAller ? t / CoupAller : t < CoupAller + CoupTenu ? 1f : 1f - (t - CoupAller - CoupTenu) / CoupRetour;
                k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(k));
                frappe = Vector3.Lerp(frappe, impact + r * (coupVueDroit ? 0.03f : -0.03f), k);
            }
            PoserBras(brasDroit, coup && coupVueDroit ? frappe : gardeDroite, 1f, poidsGardeVue);
            PoserBras(brasGauche, coup && !coupVueDroit ? frappe : gardeGauche, -1f, poidsGardeVue);
        }

        [Tooltip("La main libre trop loin (la caresse : le joueur ne peut pas se coller au cheval) : le corps s'avance vers elle de cette distance au plus (m), " +
                 "sous la caméra (la tête n'est pas dans la vue du joueur ; les autres le voient se pencher).")]
        [SerializeField, Min(0f)] float avanceMainLibreMax = 0.3f;
        Vector3 avanceMainLibre;
        float avanceLissee;

        // Le corps s'avance (à l'horizontale) juste assez pour que la main libre atteigne sa cible (bras tendu à 90 %), puis revient.
        void AvancerVersMainLibre()
        {
            var bras = mainLibreGauche ? brasGauche : brasDroit;
            float voulu = 0f;
            Vector3 sens = Vector3.zero;
            if (poidsMainLibre > 0.01f && bras != null && bras.Length > 2 && bras[0] && bras[1] && bras[2])
            {
                float longueur = (bras[1].position - bras[0].position).magnitude + (bras[2].position - bras[1].position).magnitude;
                Vector3 vers = cibleMainLibre - bras[0].position;
                Vector3 plat = Vector3.ProjectOnPlane(vers, Vector3.up);
                float hauteur = vers.y, portee = longueur * 0.9f;
                // L'avance horizontale qui met la cible à portée (la hauteur ne change pas).
                float horizontaleVoulue = Mathf.Sqrt(Mathf.Max(0f, portee * portee - hauteur * hauteur));
                voulu = Mathf.Clamp(plat.magnitude - horizontaleVoulue, 0f, avanceMainLibreMax);
                sens = plat.sqrMagnitude > 1e-6f ? plat.normalized : Vector3.zero;
            }
            avanceLissee = Mathf.Lerp(avanceLissee, voulu * poidsMainLibre, 1f - Mathf.Exp(-Time.deltaTime / Mathf.Max(0.01f, lissageMains)));
            avanceMainLibre = sens * avanceLissee;
            corps.position += avanceMainLibre;
        }

        // L'objet tenu (enfant de la caméra, avec une PriseEnMain) : les poignets vont sur ses points de prise, par cinématique inverse du bras
        // (épaule -> coude -> poignet, le coude vers `directionCoude`). La main garde l'orientation de l'animation par rapport à l'avant-bras.
        void MainsSurObjet()
        {
            // La PriseEnMain de l'objet tenu, recherchée seulement quand ce qui est sous la caméra change (un objet pris, rangé, activé : nombre
            // d'objets, ou prise qui n'est plus active), et au plus tard toutes les 0,2 s : avant, une recherche dans toute la caméra à chaque image.
            int compte = cameraJoueur.hierarchyCount;
            if (compte != comptePrises || (PriseTenue && !PriseTenue.isActiveAndEnabled) || Time.time >= prochaineRecherchePrise)
            {
                comptePrises = compte;
                prochaineRecherchePrise = Time.time + 0.2f;
                PriseTenue = null;
                cameraJoueur.GetComponentsInChildren(false, prisesTrouvees);
                foreach (var p in prisesTrouvees)
                    if (p.isActiveAndEnabled) { PriseTenue = p; break; }
            }
            prise = TrouverPrise();
            float part = 1f - Mathf.Exp(-Time.deltaTime / lissageMains);
            poidsDroit = Mathf.Lerp(poidsDroit, prise.valide ? 1f : 0f, part);
            poidsGauche = Mathf.Lerp(poidsGauche, prise.valide && prise.deuxMains ? 1f : 0f, part);
            ErreurPoignetDroit = ErreurPoignetGauche = 0f;
            RapprocherPointDeTenue();
            PoserMainLibre(part);
            if (!prise.valide) return;
            ErreurPoignetDroit = PoserBras(brasDroit, prise.poignetDroit, 1f, poidsDroit);
            if (prise.doigts) OrienterMain(brasDroit[2], doigtDroit, pouceDroit, prise.doigtsDroits, poidsDroit);
            if (prise.deuxMains)
            {
                ErreurPoignetGauche = PoserBras(brasGauche, prise.poignetGauche, -1f, poidsGauche);
                if (prise.doigts) OrienterMain(brasGauche[2], doigtGauche, pouceGauche, prise.doigtsGauches, poidsGauche);
            }
        }

        // La main libre (MainDroiteSur) : la droite si elle est vide, sinon la gauche si l'objet tenu ne prend qu'une main (la cigarette, le lasso…) ; rien
        // avec un objet à deux mains. Le point de cette image, puis oublié (celui qui la pose le redonne à chaque image).
        void PoserMainLibre(float part)
        {
            bool gauche = prise.valide;
            bool possible = !prise.valide || !prise.deuxMains;
            bool voulue = MainDroiteSur.HasValue && possible;
            if (voulue) cibleMainLibre = MainDroiteSur.Value;
            MainDroiteSur = null;
            // Changer de main (on prend ou on range un objet) : la main repart de sa pose.
            if (gauche != mainLibreGauche) poidsMainLibre = 0f;
            mainLibreGauche = gauche;
            poidsMainLibre = Mathf.Lerp(poidsMainLibre, voulue ? 1f : 0f, part);
            var bras = gauche ? brasGauche : brasDroit;
            ErreurMainLibre = poidsMainLibre > 0.001f && possible ? PoserBras(bras, cibleMainLibre, gauche ? -1f : 1f, poidsMainLibre) : 0f;
            if (PaumeVers.HasValue)
            {
                paumeMainLibre = PaumeVers.Value;
                // Les doigts : le sens donné, sinon celui du geste naturel (de l'épaule vers la cible, couché sur le poil).
                doigtsMainLibre = DoigtsSens ?? (bras[0] ? cibleMainLibre - bras[0].position : doigtsMainLibre);
            }
            PaumeVers = DoigtsSens = null;
            if (poidsMainLibre > 0.001f && possible && paumeMainLibre.sqrMagnitude > 0f)
            {
                var doigt = gauche ? doigtGauche : doigtDroit;
                OrienterPaume(bras[2], doigt, gauche ? pouceGauche : pouceDroit, gauche, doigtsMainLibre, paumeMainLibre, poidsMainLibre);
                // Pour le banc : l'écart (degrés) entre les doigts réels et voulus (le sens de la paume se juge à l'image, voir OrienterPaume).
                if (bras[2] && doigt) ErreurDoigtsDegres = Vector3.Angle(doigt.position - bras[2].position, Vector3.ProjectOnPlane(doigtsMainLibre, paumeMainLibre));
            }
        }
        public float ErreurDoigtsDegres { get; private set; }
        bool mainLibreGauche;

        // L'orientation de la main libre (avec MainDroiteSur, à chaque image) : la paume tournée vers ce sens (vers le poil), les doigts dans ce sens (le long du poil).
        public Vector3? PaumeVers { get; set; }
        public Vector3? DoigtsSens { get; set; }
        Vector3 paumeMainLibre, doigtsMainLibre = Vector3.forward;

        // La main posée à plat : la paume vers « paume », les doigts vers « doigts » (redressés pour être perpendiculaires à la paume). La paume, dans le
        // repère de la main : doigts × pouce pour la main droite, l'inverse pour la gauche. (Le repli des doigts de la pose de repos ne la donne PAS : essayé le
        // 2026-10-28, la main était à l'envers, vu par Benjamin.)
        public static void OrienterPaume(Transform main, Transform doigt, Transform pouce, bool gauche, Vector3 doigts, Vector3 paume, float poids)
        {
            if (!main || !doigt || !pouce) return;
            Vector3 dL = main.InverseTransformDirection(doigt.position - main.position);
            Vector3 pL = main.InverseTransformDirection(pouce.position - main.position);
            Vector3 paumeL = Vector3.Cross(dL, pL) * (gauche ? -1f : 1f);
            Vector3 dW = Vector3.ProjectOnPlane(doigts, paume);
            if (dL.sqrMagnitude < 1e-8f || paumeL.sqrMagnitude < 1e-8f || dW.sqrMagnitude < 1e-8f) return;
            // La rotation qui envoie (doigts, paume) de la main sur (doigts, paume) voulus.
            Quaternion locale = Quaternion.LookRotation(dL, paumeL);
            Quaternion voulue = Quaternion.LookRotation(dW, paume) * Quaternion.Inverse(locale);
            main.rotation = Quaternion.Slerp(main.rotation, voulue, poids);
        }

        // La main entièrement orientée : les doigts vers ce point, le pouce vers le joueur (vers l'arrière du corps, à l'horizontale). Avec les doigts seuls, la main
        // pouvait tourner librement autour d'eux quand le bras bougeait (« le bras fait des rotations bizarres »).
        // « versPouce » : une autre direction pour le pouce (monde).
        void OrienterMain(Transform main, Transform doigt, Transform pouce, Vector3 vers, float poids, Vector3? versPouce = null)
        {
            if (!main || !doigt) return;
            Vector3 doigtsMonde = vers - main.position;
            if (doigtsMonde.sqrMagnitude < 1e-6f) return;
            Quaternion voulue;
            if (pouce)
            {
                // Les deux directions dans le repère de la main (fixes), puis dans le monde (voulues) : une rotation complète.
                Vector3 doigtsLocal = main.InverseTransformDirection(doigt.position - main.position);
                Vector3 pouceLocal = main.InverseTransformDirection(pouce.position - main.position);
                // Le pouce vers le joueur, à l'horizontale (repère du corps, pas de la caméra) : avec la caméra, la main tournait quand on
                // levait ou baissait les yeux (« il faudrait que la main reste fixe »).
                Vector3 pouceVoulu = versPouce ?? -transform.forward;
                // L envoie (avant, haut) sur (doigts, pouce) dans le repère de la main ; M sur (doigts, pouce) voulus dans le monde :
                // la rotation de la main est M · L⁻¹.
                Quaternion local = Quaternion.LookRotation(doigtsLocal, pouceLocal);
                Quaternion monde = Quaternion.LookRotation(doigtsMonde, pouceVoulu);
                voulue = monde * Quaternion.Inverse(local);
            }
            else voulue = Quaternion.FromToRotation(doigt.position - main.position, doigtsMonde) * main.rotation;
            main.rotation = Quaternion.Slerp(main.rotation, voulue, poids);
        }

        // Ce que tiennent les mains à cette image (dans le monde).
        struct Prise
        {
            public bool valide, doigts, deuxMains;
            public Vector3 poignetDroit, doigtsDroits, poignetGauche, doigtsGauches;
        }
        Prise prise;
        int comptePrises = -1;
        float prochaineRecherchePrise;
        readonly List<PriseEnMain> prisesTrouvees = new List<PriseEnMain>();
        // Les rendus de l'objet tenu sans PriseEnMain, gardés tant que c'est le même objet (avant : recherchés à chaque image).
        Transform objetDesRendus;
        readonly List<Renderer> rendusObjet = new List<Renderer>();

        // Largeur (m) au-delà de laquelle un objet sans PriseEnMain se tient à deux mains (une poule dans les bras).
        const float LargeurDeuxMains = 0.35f;

        // La prise de l'objet tenu : sa PriseEnMain s'il en a une ; sinon, une prise automatique (aucun objet tenu ne flotte, CLAUDE.md) :
        // le poignet sous l'objet, les doigts vers son centre, et les deux mains dessous s'il est large.
        Prise TrouverPrise()
        {
            var p = new Prise();
            ObjetSansPrise = null;
            if (PriseTenue)
            {
                p.valide = true;
                p.poignetDroit = PriseTenue.PoignetDroit;
                p.doigts = PriseTenue.OrienteDoigtsDroits;
                p.doigtsDroits = PriseTenue.DoigtsDroits;
                p.deuxMains = PriseTenue.DeuxMains;
                p.poignetGauche = PriseTenue.PoignetGauche;
                p.doigtsGauches = PriseTenue.DoigtsGauches;
                return p;
            }
            var point = mains ? mains.PointDeTenue : null;
            if (!point || point == cameraJoueur) return p;
            foreach (Transform enfant in point)
            {
                if (!enfant.gameObject.activeInHierarchy) continue;
                bool trouve = false;
                var boite = new Bounds();
                if (enfant != objetDesRendus)
                {
                    objetDesRendus = enfant;
                    enfant.GetComponentsInChildren(false, rendusObjet);
                }
                foreach (var r in rendusObjet)
                {
                    if (!r) continue;
                    if (!r.enabled || r.shadowCastingMode == ShadowCastingMode.ShadowsOnly || r is ParticleSystemRenderer || r is LineRenderer) continue;
                    // Un maillage animé a une boîte élargie (pour ne pas disparaître de l'écran : 1,1 m de large pour la poule) : on prend
                    // celle de son maillage, à sa vraie taille.
                    Bounds b = r.bounds;
                    if (r is SkinnedMeshRenderer peau && peau.sharedMesh) b = BoiteMonde(peau.sharedMesh.bounds, peau.transform);
                    if (!trouve) { boite = b; trouve = true; }
                    else boite.Encapsulate(b);
                }
                if (!trouve) continue;
                ObjetSansPrise = enfant;
                Vector3 dessous = new Vector3(boite.center.x, boite.min.y - 0.04f, boite.center.z);
                Vector3 droite = Vector3.ProjectOnPlane(cameraJoueur.right, Vector3.up).normalized;
                float largeur = Mathf.Abs(Vector3.Dot(boite.size, new Vector3(Mathf.Abs(droite.x), 0f, Mathf.Abs(droite.z))));
                p.valide = true;
                p.doigts = true;
                p.deuxMains = largeur > LargeurDeuxMains;
                float ecartMains = p.deuxMains ? largeur * 0.3f : 0f;
                p.poignetDroit = dessous + droite * ecartMains;
                p.poignetGauche = dessous - droite * ecartMains;
                p.doigtsDroits = boite.center + droite * ecartMains * 0.5f;
                p.doigtsGauches = boite.center - droite * ecartMains * 0.5f;
                return p;
            }
            return p;
        }

        // Une boîte locale (d'un maillage) passée dans le monde : la boîte alignée qui contient ses huit coins.
        static Bounds BoiteMonde(Bounds locale, Transform repere)
        {
            var b = new Bounds(repere.TransformPoint(locale.center), Vector3.zero);
            for (int i = 0; i < 8; i++)
                b.Encapsulate(repere.TransformPoint(locale.center + Vector3.Scale(locale.extents,
                    new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1))));
            return b;
        }

        // Pour le banc : l'objet tenu sans PriseEnMain (prise automatique), s'il y en a un.
        public Transform ObjetSansPrise { get; private set; }

        // Le point de tenue (où s'accrochent les objets) vient vers l'épaule juste assez pour que chaque poignet atteigne sa prise (90 % du
        // bras), et revient à zéro quand ce n'est plus nécessaire. Calculé sur la place que le script de l'objet lui donne (sans ce décalage) :
        // pas de dérive. Appliqué à l'image suivante, en douceur ; les objets se placent autour, leurs gestes et leur dessin restent justes.
        void RapprocherPointDeTenue()
        {
            var point = mains ? mains.PointDeTenue : null;
            if (!point || point == cameraJoueur) return;
            Vector3 voulu = Vector3.zero;
            if (prise.valide)
            {
                voulu = DecalagePourAtteindre(brasDroit, prise.poignetDroit, point.localPosition);
                if (prise.deuxMains)
                {
                    Vector3 gauche = DecalagePourAtteindre(brasGauche, prise.poignetGauche, point.localPosition);
                    if (gauche.sqrMagnitude > voulu.sqrMagnitude) voulu = gauche;
                }
            }
            // (2026-12-04, Benjamin : « je n'ai pas le panier ! » ; signalement F11 + Logs/Tests/objet_en_main.txt : en regardant le nid,
            // 68° vers le bas, l'épaule est loin derrière la main voulue : le point reculait de 0,60 m, le panier (0,60 m devant la caméra)
            // arrivait DANS la caméra, profondeur 0,00 : invisible) : le recul s'arrête quand l'objet tenu sortirait de l'image ; le bras
            // s'étire alors au plus loin. (Même jour, 2e essai : 35 cm fixes ne suffisaient pas : le panier, 22 cm sous le centre de la
            // vue, sortait par le bas de l'écran.) La profondeur minimale de chaque objet : assez loin pour que son centre reste dans
            // `PartImageVisible` de l'image (hauteur et largeur, selon le champ de vue), et jamais moins que `DevantCameraMin`.
            var cam = cameraJoueur ? cameraJoueur.GetComponent<Camera>() : null;
            float tanV = cam ? Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * PartImageVisible : 0.45f;
            float tanH = cam ? tanV * cam.aspect : 0.8f;
            float zMin = float.MinValue;
            foreach (Transform enfant in point)
            {
                if (!enfant.gameObject.activeInHierarchy) continue;
                Vector3 l = enfant.localPosition;
                // (sa place dans la vue = la sienne + celle du point de tenue ; même jour, 3e essai : le signe était faux, le panier restait au bas
                // de l'écran, centre à −0,03 de l'image)
                float profondeur = Mathf.Max(DevantCameraMin, Mathf.Abs(l.y + voulu.y) / Mathf.Max(0.05f, tanV), Mathf.Abs(l.x + voulu.x) / Mathf.Max(0.05f, tanH));
                zMin = Mathf.Max(zMin, profondeur - l.z);
            }
            if (zMin > float.MinValue) voulu.z = Mathf.Max(voulu.z, zMin);
            point.localPosition = Vector3.Lerp(point.localPosition, voulu, 1f - Mathf.Exp(-Time.deltaTime / LissagePointDeTenue));
        }

        // Un objet tenu reste au moins à cette distance devant la caméra (m), même si la main ne l'atteint plus tout à fait.
        const float DevantCameraMin = 0.35f;
        // La part de l'image (de son centre vers ses bords) où le centre d'un objet tenu doit rester (0,75 : pas collé au bord).
        const float PartImageVisible = 0.75f;

        // Rapide : l'épaule bouge avec la course (mesuré : 7 à 8 cm de retard avec 0,15 s).
        const float LissagePointDeTenue = 0.05f;
        // Le poignet visé à 90 % du bras au plus : de la marge pour les mouvements de l'épaule en marchant.
        const float PartDuBras = 0.9f;

        // Décalage (repère de la caméra) qui met le poignet voulu à portée de l'épaule, mesuré sans le décalage actuel. D'abord en RECULANT
        // seulement (même hauteur, même côté) : l'objet reste bas dans la vue ; vers l'épaule seulement si reculer ne suffit pas (l'épaule est
        // presque à hauteur des yeux : y ramener l'objet le collait à la caméra, constaté chez Benjamin avec la poule).
        Vector3 DecalagePourAtteindre(Transform[] bras, Vector3 poignetVoulu, Vector3 decalageActuel)
        {
            if (bras[0] == null || bras[1] == null || bras[2] == null) return Vector3.zero;
            float portee = PartDuBras * ((bras[1].position - bras[0].position).magnitude + (bras[2].position - bras[1].position).magnitude);
            Vector3 epaule = cameraJoueur.InverseTransformPoint(bras[0].position);
            Vector3 sans = cameraJoueur.InverseTransformPoint(poignetVoulu) - decalageActuel;
            Vector3 vers = sans - epaule;
            if (vers.magnitude <= portee) return Vector3.zero;
            float reste = portee * portee - vers.x * vers.x - vers.y * vers.y;
            if (reste > 0.0025f) return new Vector3(0f, 0f, epaule.z + Mathf.Sqrt(reste) - sans.z);
            return epaule + vers.normalized * portee - sans;
        }

        // Deux segments : le coude est placé à l'intersection des deux sphères (longueurs du bras), dans le plan qui contient la direction du
        // coude ; puis chaque os est tourné au plus court vers sa nouvelle direction. Le poids rapproche la cible de la pose animée.
        // Rend la distance restante entre le poignet et la cible (bras trop court : > 0).
        // « versCoude » : où pointe le coude (monde) ; sinon, le réglage habituel.
        float PoserBras(Transform[] bras, Vector3 cible, float cote, float poids, Vector3? versCoude = null)
        {
            if (poids < 0.001f || bras[0] == null || bras[1] == null || bras[2] == null) return 0f;
            Transform haut = bras[0], bas = bras[1], main = bras[2];
            Vector3 voulu = Vector3.Lerp(main.position, cible, poids);
            Vector3 epaule = haut.position;
            float a = (bas.position - epaule).magnitude, b = (main.position - bas.position).magnitude;
            Vector3 vers = voulu - epaule;
            float c = Mathf.Clamp(vers.magnitude, 0.01f, (a + b) * 0.999f);
            Vector3 e = vers.normalized;
            float x = (a * a - b * b + c * c) / (2f * c);
            float h = Mathf.Sqrt(Mathf.Max(a * a - x * x, 0f));
            Vector3 pole = versCoude ?? (EnSelle ? rotationBuste : transform.rotation) * (new Vector3(directionCoude.x * cote, directionCoude.y, directionCoude.z));
            Vector3 n = (pole - e * Vector3.Dot(pole, e)).normalized;
            Vector3 coude = epaule + e * x + n * h;
            float avant = (main.position - cible).magnitude;
            haut.rotation = Quaternion.FromToRotation(bas.position - epaule, coude - epaule) * haut.rotation;
            float coudeRate = (bas.position - coude).magnitude;
            bas.rotation = Quaternion.FromToRotation(main.position - bas.position, epaule + e * c - bas.position) * bas.rotation;
            float apres = (main.position - cible).magnitude;
            if (cote > 0f && DiagnostiquerMains)   // (texte construit seulement pour le banc : sinon une chaîne par image)
                DiagnosticMains = $"poids {poids:F2}, bras {a:F2}+{b:F2}, épaule-cible {(cible - epaule).magnitude:F2}, avant {avant:F2}, coude raté de {coudeRate:F3}, après {apres:F3}, " +
                                  $"main {main.name} (parent {main.parent.name}), avant-bras {bas.name} (parent {bas.parent.name}), haut {haut.name}";
            return apres;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            CompterAgitation(dt);
            Vector3 vitesse = (transform.position - positionPrecedente) / dt;
            positionPrecedente = transform.position;

            // Caché à cheval, au volant, assis, et pendant un mini-jeu (Benjamin, 2026-10-26 : « pendant les mini-jeux, le joueur n'a pas
            // besoin de voir son corps ni ses mains » : le corps visible, c'est pour le gameplay de base).
            // (2026-12-20) en selle, il se voit (CorpsJoueurSelle) ; caché seulement le temps de monter et de descendre
            bool cache = mains && ((mains.Monture && !EnSelle) || (mains.Vehicule && !TireAuVolant) || mains.Siege || (mains.MiniJeuEnCours && !VisibleMalgreMenu));
            if (cache == visible)
            {
                visible = !cache;
                foreach (var r in rendus) if (r) r.enabled = visible;
            }
            // Pendant un mini-jeu, il n'y a pas de bras à faire atteindre l'objet : le point de tenue revient à zéro, l'objet est exactement là
            // où son script le met devant la caméra (2026-11-16 : le décalage gardé d'avant le mini-jeu sortait le panier de l'image au
            // ramassage des œufs).
            if (mains && mains.MiniJeuEnCours && mains.PointDeTenue && mains.PointDeTenue != cameraJoueur) mains.PointDeTenue.localPosition = Vector3.zero;
            if (!EnSelle) chevalMesure = null;
            if (!cache && EnSelle && controleurValide && AnimatorPret()) { ReposEnSelle(dt); return; }
            if (!cache && TireAuVolant && controleurValide && AnimatorPret()) { ReposAuVolant(); return; }   // (le bras par la fenêtre : CorpsJoueurVolant)
            if (cache || !controleurValide || !AnimatorPret())
            {
                lacetCorps = transform.eulerAngles.y;
                enVirage = false;
                return;
            }

            Vector3 locale = transform.InverseTransformDirection(new Vector3(vitesse.x, 0f, vitesse.z));
            if (locale.sqrMagnitude > 400f) locale = Vector3.zero;   // téléporté (lit, sauvegarde) : pas une vitesse
            bool auSol = controleur.isGrounded;
            enLAir = auSol ? 0f : enLAir + dt;
            if (etaitAuSol && !auSol && vitesse.y > vitesseSaut) animator.SetTrigger(Saute);
            etaitAuSol = auSol;

            animator.SetFloat(Avant, locale.z, lissage, dt);
            animator.SetFloat(Cote, locale.x, lissage, dt);
            animator.SetBool(AccroupiP, joueur.Accroupi);
            animator.SetBool(AuSol, auSol);
            animator.SetFloat(EnLAir, enLAir);
            // un coup, la garde, un K.O. (le combat : PoingsJoueur) : les clips du pack, puis retour au déplacement
            if (GererCombat()) return;
            Virage(locale.magnitude, enLAir < 0.15f, dt);   // « au sol » clignote parfois une image : on le tolère
            animator.speed = enVirage ? lectureVirage : VitesseDeLecture(locale, auSol);
        }

        // ───── le COMBAT (2026-11-14, Docs/Combat.md) : les clips de combat du contrôleur (Jab_1, Punch_1, Fight_idle_1, Hit, Dying_1) ─────
        int geste;              // l'état d'un coup en cours (0 : aucun)
        bool gardeJouee, koJoue;

        // La garde levée (clic droit tenu) : la pose de combat.
        public bool Garde { get; set; }
        // Au sol, K.O.
        public bool KO { get; set; }

        // Joue un coup (ou un sursaut) une fois, puis revient au déplacement (ou à la garde). Faux si le contrôleur n'a pas cet état.
        public bool JouerGeste(string etat)
        {
            if (!animator || !controleurValide) return false;
            int h = Animator.StringToHash(etat);
            if (!animator.HasState(0, h)) return false;
            if (enVirage) { enVirage = false; }
            animator.speed = 1f;
            animator.CrossFadeInFixedTime(h, 0.06f, 0, 0f);
            geste = h;
            return true;
        }

        static readonly int EtatGarde = Animator.StringToHash("Fight_idle_1"), EtatKO = Animator.StringToHash("Dying_1");

        // Vrai : le combat tient l'animation (ni virage ni vitesse de marche).
        bool GererCombat()
        {
            if (KO)
            {
                if (!koJoue && animator.HasState(0, EtatKO)) { animator.speed = 1f; animator.CrossFadeInFixedTime(EtatKO, 0.1f, 0, 0f); }
                koJoue = true;
                geste = 0;
                return true;
            }
            if (koJoue) { koJoue = false; animator.CrossFadeInFixedTime(EtatDeplacement, 0.3f, 0); }

            if (geste != 0)
            {
                var info = animator.GetCurrentAnimatorStateInfo(0);
                bool fini = info.shortNameHash == geste && info.normalizedTime >= 0.9f && !animator.IsInTransition(0);
                if (!fini) return true;
                geste = 0;
                gardeJouee = false;
                if (!Garde) animator.CrossFadeInFixedTime(EtatDeplacement, 0.15f, 0);
            }
            if (Garde)
            {
                if (!gardeJouee && animator.HasState(0, EtatGarde)) { animator.speed = 1f; animator.CrossFadeInFixedTime(EtatGarde, 0.12f, 0, 0f); }
                gardeJouee = true;
                return true;
            }
            if (gardeJouee) { gardeJouee = false; animator.CrossFadeInFixedTime(EtatDeplacement, 0.15f, 0); }
            return false;
        }

        // À l'arrêt (debout, au sol) : le corps reste où il est tant que le regard s'en écarte peu ; au-delà de `seuilVirage`, un pas de
        // rotation (Turn_L / Turn_R, dont la rotation de racine tourne le corps), répété s'il reste du chemin, arrêté dès que le corps fait face.
        // En marchant, accroupi ou en l'air : le corps suit le regard en douceur.
        float enMouvement;   // secondes depuis que le joueur bouge (marche, accroupi, en l'air)

        void Virage(float vitesse, bool auSol, float dt)
        {
            float ecart = EcartCorpsRegard;   // + : le regard est à droite du corps
            bool bouge = vitesse >= 0.2f || !auSol || joueur.Accroupi;
            enMouvement = bouge ? enMouvement + dt : 0f;
            // Une image isolée (un « au sol » qui clignote, un à-coup) ne fait pas suivre le corps : 0,1 s de vrai mouvement.
            bool surPlace = enMouvement < 0.1f;
            if (!surPlace)
            {
                if (enVirage) ArreterVirage();
                lacetCorps += ecart * (lissageCorpsEnMarche <= 0f ? 1f : 1f - Mathf.Exp(-dt / lissageCorpsEnMarche));
                return;
            }
            if (enVirage)
            {
                if (Mathf.Abs(ecart) < finVirage || (int)Mathf.Sign(ecart) != sensVirage)
                {
                    ArreterVirage();
                    return;
                }
                if (Time.time - debutVirage > 4f)
                {
                    // Garde-fou : l'animation ne tourne pas le corps (rotation de racine absente) : on le remet face au regard.
                    lacetCorps = transform.eulerAngles.y;
                    ArreterVirage();
                    return;
                }
                // Le quart de tour est allé au bout et il reste du chemin : un autre pas.
                int etat = sensVirage > 0 ? EtatTurnR : EtatTurnL;
                var info = animator.GetCurrentAnimatorStateInfo(0);
                if (info.shortNameHash == etat && info.normalizedTime >= 0.95f && !animator.IsInTransition(0))
                    animator.CrossFadeInFixedTime(etat, 0.1f, 0, 0f);
                return;
            }
            if (Mathf.Abs(ecart) > seuilVirage)
            {
                enVirage = true;
                sensVirage = ecart > 0f ? 1 : -1;
                debutVirage = Time.time;
                animator.CrossFadeInFixedTime(sensVirage > 0 ? EtatTurnR : EtatTurnL, 0.15f, 0, 0f);
            }
        }

        void ArreterVirage()
        {
            enVirage = false;
            animator.CrossFadeInFixedTime(EtatDeplacement, 0.25f, 0);
        }

        // L'Animator a-t-il (encore) ses paramètres ? Sinon : UNE ligne de diagnostic (ce qui joue vraiment), et plus aucun appel. Mis en place
        // le 2026-10-26 : chez Benjamin, l'Animator perdait ses paramètres en jeu alors que le contrôleur était complet (pas reproduit au banc).
        bool diagnosticFait;
        bool AnimatorPret()
        {
            if (animator.isInitialized && animator.parameterCount > 0) return true;
            if (!diagnosticFait)
            {
                diagnosticFait = true;
                var c = animator.runtimeAnimatorController;
                string chemin = animator.transform.name;
                for (var t = animator.transform.parent; t; t = t.parent) chemin = t.name + "/" + chemin;
                Debug.LogError($"CorpsJoueur DIAGNOSTIC : l'Animator « {chemin} » (id {animator.GetInstanceID()}) n'a plus ses paramètres à {Time.time:F2} s : " +
                               $"initialisé={animator.isInitialized}, actif={animator.isActiveAndEnabled}, paramètres={animator.parameterCount}, " +
                               $"contrôleur={(c ? c.name + " (id " + c.GetInstanceID() + ", " + c.animationClips.Length + " clips)" : "aucun")}, " +
                               $"avatar={(animator.avatar ? animator.avatar.name + (animator.avatar.isValid ? " valide" : " INVALIDE") + (animator.avatar.isHuman ? " humain" : "") : "aucun")}, " +
                               $"accroupi={joueur.Accroupi}, au sol={controleur.isGrounded}, scène={gameObject.scene.name}.", this);
            }
            return false;
        }

        // La vitesse du joueur sur celle de l'animation qui joue (chaque direction pèse selon sa part du déplacement), entre les bornes.
        // Debout, chaque direction a sa version marchée et sa version courue : entre les deux, le mélange va à la vitesse voulue.
        float VitesseDeLecture(Vector3 locale, bool auSol)
        {
            float v = locale.magnitude;
            if (v < 0.2f || !auSol) return 1f;
            float a = Mathf.Max(locale.z, 0f) / v, r = Mathf.Max(-locale.z, 0f) / v, c = Mathf.Abs(locale.x) / v;
            a *= a; r *= r; c *= c;
            float propre;
            if (joueur.Accroupi) propre = ((a + r) * vitesseAccroupi + c * vitesseAccroupiCote) / Mathf.Max(0.0001f, a + r + c);
            else propre = (a * Propre(v, vitesseMarche) + r * Propre(v, vitesseRecul) + c * Propre(v, vitessePasDeCote)) / Mathf.Max(0.0001f, a + r + c);
            return Mathf.Clamp(v / propre, lectureMin, lectureMax);
        }

        // Vitesse propre du mélange marche (posée à sa vitesse propre) / course (posée à seuilCourse) pour la vitesse v du joueur.
        float Propre(float v, float marche)
        {
            if (v <= marche) return marche;
            if (v >= seuilCourse) return vitesseCourse;
            return Mathf.Lerp(marche, vitesseCourse, (v - marche) / Mathf.Max(0.01f, seuilCourse - marche));
        }
    }
}
