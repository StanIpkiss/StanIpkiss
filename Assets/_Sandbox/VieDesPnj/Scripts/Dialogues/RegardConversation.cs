using UnityEngine;

namespace Ranch
{
    // Un PNJ REGARDE le joueur, de façon NATURELLE selon la situation (2026-11-13, Benjamin : « il se retourne vers nous, il arrête ce qu'il
    // fait, yeux dans les yeux » ; « un PNJ assis ne tourne pas tout son corps, il bouge sa tête : ça dépend du contexte, procédural » ;
    // « quand on est proche, il ne nous calcule pas » ; « quand il fait une action, il n'est pas obligé de me regarder »).
    // Posé tout seul sur chaque PNJ habillé (ApparencePnj) au chargement d'une scène.
    //  - la TÊTE (et le cou) suit les yeux du joueur ; le BUSTE prend une part de l'angle (bornée) ;
    //  - les PIEDS : c'est le CORPS (CorpsPnj, la base des déplacements) qui se tourne vers le joueur en conversation, s'il est Debout ;
    //  - en conversation : toujours ; hors conversation : le joueur à côté de lui, devant lui, et lui à l'arrêt, sans geste en cours.
    // Posture : Debout (il s'arrête et se tourne), Assis (tête et buste), Occupé (il continue son action : tête et buste, le barman).
    // Tout se vise avec l'avant RÉEL du corps (OrientationPnj). Le joueur s'éloigne au-delà de ReglagesRanch.distanceFinConversation : la
    // conversation s'arrête.
    public class RegardConversation : MonoBehaviour
    {
        public enum Posture { Debout, Assis, Occupe }

        [Tooltip("Debout : il s'arrête et se tourne vers le joueur s'il le faut (CorpsPnj). Assis : la tête et le buste. Occupé : il continue son action (tête et buste).")]
        [SerializeField] Posture posture = Posture.Debout;
        [Tooltip("Rotation maximale du cou + de la tête, à gauche ou à droite (degrés).")]
        [SerializeField] float angleMaxTete = 60f;
        [Tooltip("Rotation maximale de la tête vers le haut ou le bas (degrés).")]
        [SerializeField] float angleMaxHautBas = 30f;
        [Tooltip("Rotation maximale du buste, à gauche ou à droite (degrés).")]
        [SerializeField] float angleMaxBuste = 30f;
        [Tooltip("Part de l'angle prise par le buste (le reste par le cou et la tête).")]
        [Range(0f, 1f)] [SerializeField] float partBuste = 0.3f;
        [Tooltip("Part du cou dans ce que font le cou et la tête.")]
        [Range(0f, 1f)] [SerializeField] float partCou = 0.4f;
        [Tooltip("Temps (s) pour tourner la tête vers le joueur, ou la ramener.")]
        [SerializeField] float tempsRegard = 0.35f;

        [Header("Hors conversation : il remarque le joueur à côté de lui")]
        [Tooltip("Le joueur à moins de cette distance (m) et devant lui : il tourne la tête vers lui (sans bouger les pieds). 0 : jamais.")]
        [SerializeField] float distanceAttention = 3f;
        [Tooltip("Il ne le regarde plus au-delà de cette distance (m) (un peu plus loin que la distance d'attention : pas de va-et-vient).")]
        [SerializeField] float distanceFinAttention = 3.5f;
        [Tooltip("Le joueur doit être dans ce champ de vision (degrés de chaque côté de son avant) : il ne voit pas derrière lui.")]
        [SerializeField] float champAttention = 100f;

        // Posé tout seul sur chaque PNJ habillé au chargement d'une scène ; pas le personnage de la cabine d'essayage ni ce qui est sous le
        // joueur.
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
                if (apparence.GetComponent<RegardConversation>()) continue;
                if (apparence.GetComponentInParent<Mains>() || apparence.GetComponentInParent<Joueur>() || apparence.GetComponentInParent<CabineEssayage>()) continue;
                apparence.gameObject.AddComponent<RegardConversation>();
            }
        }

        // Tous les PNJ habillés de la scène (une porte regarde si l'un d'eux est encore à côté avant de se refermer).
        public static readonly System.Collections.Generic.List<RegardConversation> Tous = new System.Collections.Generic.List<RegardConversation>();
        void OnEnable() => Tous.Add(this);
        void OnDisable() => Tous.Remove(this);

        // Il ne s'arrête pas et ne se tourne pas (CorpsPnj, RoutineCommercant le lisent) : assis ou occupé.
        public bool ResteASonAction => posture != Posture.Debout;

        static Mains joueurProche;
        Mains derniereCible;
        bool remarque;
        Animator animator;
        Transform tete, cou, buste, racine;
        float poids;

        void Start()
        {
            animator = GetComponentInChildren<Animator>();
            if (animator && animator.isHuman)
            {
                tete = animator.GetBoneTransform(HumanBodyBones.Head);
                cou = animator.GetBoneTransform(HumanBodyBones.Neck);
                buste = animator.GetBoneTransform(HumanBodyBones.UpperChest);
                if (!buste) buste = animator.GetBoneTransform(HumanBodyBones.Chest);
            }
            if (!tete) tete = Chercher(transform, "head");
            if (!cou) cou = Chercher(transform, "neck_01");
            if (!buste) buste = Chercher(transform, "spine_03");
            racine = DialoguePnj.RacineDe(transform);
            // le corps (la base des déplacements) est là dès le début : c'est lui qui se tourne vers le joueur en conversation
            CorpsPnj.De(transform);
        }

        static Transform Chercher(Transform t, string nom)
        {
            if (t.name.ToLowerInvariant() == nom) return t;
            foreach (Transform enfant in t)
            {
                var r = Chercher(enfant, nom);
                if (r) return r;
            }
            return null;
        }

        bool EnConversation => DialoguePnj.Parle(transform);

        // L'avant RÉEL du corps (mesuré sur ses hanches : OrientationPnj), pas celui de l'objet qui le porte.
        Vector3 AvantCorps => OrientationPnj.Avant(animator, transform);
        Transform Modele => animator ? animator.transform : transform;

        static Vector3 Yeux(Mains mains)
        {
            var camera = mains ? mains.GetComponentInChildren<Camera>() : null;
            if (camera) return camera.transform.position;
            var cam = Camera.main;
            return cam ? cam.transform.position : (mains ? mains.transform.position + Vector3.up * 1.6f : Vector3.zero);
        }

        static Vector3 PositionJoueur(Mains mains) => mains.Joueur ? mains.Joueur.transform.position : mains.transform.position;

        // Hors conversation : le joueur est-il à côté de lui, devant lui ? Lui à l'arrêt et sans geste (« quand il fait une action, il n'est
        // pas obligé de me regarder »).
        bool Remarque()
        {
            if (distanceAttention <= 0f) return false;
            if (!joueurProche) joueurProche = FindAnyObjectByType<Mains>();
            if (!joueurProche) return false;
            // (2026-12-04, mesure des performances : la distance d'abord, elle ne coûte rien ; le corps et le geste ensuite, seulement pour
            // le PNJ à côté du joueur : 22 PNJ × GetComponent à chaque image faisaient 10 Ko d'allocations par image. Même résultat.)
            var vers = Vector3.ProjectOnPlane(PositionJoueur(joueurProche) - Modele.position, Vector3.up);
            if (vers.magnitude > (remarque ? distanceFinAttention : distanceAttention)) return false;
            var corps = racine ? racine.GetComponent<CorpsPnj>() : null;
            if ((corps && corps.Marche) || GestePnj.Occupe(racine ? racine : transform)) return false;
            return Vector3.Angle(AvantCorps, vers) <= champAttention;
        }

        // CE QU'IL FAIT L'OCCUPE (2026-12-23, l'employé de l'abattoir, Benjamin : « il faudrait qu'il se concentre sur les bêtes et pas sur le joueur ») : la tête
        // suit cette chose pendant ce temps, pas le joueur à côté de lui ; une conversation passe avant. « court » : un coup d'œil, qui passe avant le reste.
        Transform chose, choseCourte;
        Vector3 decalage, decalageCourt;
        float finChose, finCourte;
        Vector3 point;
        public void Fixer(Transform quoi, Vector3 dessus, float secondes, bool court = false)
        {
            if (court) { choseCourte = quoi; decalageCourt = dessus; finCourte = Time.time + secondes; }
            else { chose = quoi; decalage = dessus; finChose = Time.time + secondes; }
        }
        bool Fixe(out Vector3 p)
        {
            p = Vector3.zero;
            if (choseCourte && Time.time < finCourte) p = choseCourte.position + decalageCourt;
            else if (chose && Time.time < finChose) p = chose.position + decalage;
            else return false;
            return true;
        }

        // Qui regarder : le joueur de la conversation, sinon celui qui est à côté.
        Mains Cible => EnConversation ? PontYarn.MainsEnCours : remarque ? joueurProche : null;

        void Update()
        {
            bool parle = EnConversation;
            bool fixe = !parle && Fixe(out _);
            remarque = !parle && !fixe && Remarque();
            poids = Mathf.MoveTowards(poids, parle || remarque || fixe ? 1f : 0f, Time.deltaTime / Mathf.Max(0.01f, tempsRegard));
            if (!parle) return;
            var mains = PontYarn.MainsEnCours;
            if (!mains) return;
            // le joueur s'en va : la conversation s'arrête
            var r = ReglagesRanch.Charges;
            // (2026-11-30 : le jeu libre pendant une réplique sans choix ; caché au-delà de la zone par le présentateur, fini plus loin)
            float fin = r ? r.distanceAbandonDialogue : 20f;
            var ecart = Vector3.ProjectOnPlane(PositionJoueur(mains) - (racine ? racine.position : transform.position), Vector3.up);
            if (ecart.magnitude > fin && MenuDialogue.Ouverte) MenuDialogue.FermerMaintenant();
            // plus loin que la zone : le dialogue se cache, il revient quand le joueur revient (tous les dialogues, employés compris)
            else if (MenuDialogue.Ouverte) MenuDialogue.Pause(ecart.magnitude > DialoguePnj.LimiteZone);
        }

        // Après l'animation : le buste, le cou et la tête se partagent l'angle vers les yeux du joueur, dans le repère du corps.
        void LateUpdate()
        {
            if (poids <= 0f || !tete) return;
            bool fixe = Fixe(out var voulu) && !EnConversation;
            if (!fixe)
            {
                var mains = Cible;
                if (!mains && !derniereCible)
                {
                    if (point == Vector3.zero) return;   // (il n'a encore rien regardé)
                    voulu = point;
                }
                else
                {
                    if (!mains) mains = derniereCible;   // (en revenant, il ramène la tête depuis le dernier regardé)
                    derniereCible = mains;
                    voulu = Yeux(mains);
                }
            }
            else derniereCible = null;
            // (d'une chose à l'autre, la tête tourne, elle ne saute pas ; le joueur seul : comme avant, tout de suite)
            bool change = fixe || Time.time < finChose + 0.6f || Time.time < finCourte + 0.6f;
            point = change && point != Vector3.zero ? Vector3.Lerp(point, voulu, 1f - Mathf.Exp(-9f * Time.deltaTime)) : voulu;
            var vers = point - tete.position;
            if (vers.sqrMagnitude < 0.0001f) return;
            var corps = Quaternion.LookRotation(AvantCorps);
            var local = Quaternion.Inverse(corps) * vers.normalized;
            float cote = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
            float hautBas = Mathf.Clamp(-Mathf.Asin(Mathf.Clamp(local.y, -1f, 1f)) * Mathf.Rad2Deg, -angleMaxHautBas, angleMaxHautBas);

            // le buste prend une part (bornée), le cou et la tête le reste (bornés)
            float coteBuste = buste ? Mathf.Clamp(cote * partBuste, -angleMaxBuste, angleMaxBuste) : 0f;
            float coteTete = Mathf.Clamp(cote - coteBuste, -angleMaxTete, angleMaxTete);
            if (buste)
                buste.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.AngleAxis(coteBuste, Vector3.up), poids) * buste.rotation;

            var tourne = corps * Quaternion.Euler(hautBas, coteTete, 0f) * Quaternion.Inverse(corps);   // en repère monde
            float partTete = cou ? 1f - partCou : 1f;
            if (cou) cou.rotation = Quaternion.Slerp(Quaternion.identity, tourne, poids * partCou) * cou.rotation;
            tete.rotation = Quaternion.Slerp(Quaternion.identity, tourne, poids * partTete) * tete.rotation;
        }
    }
}
