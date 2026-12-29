using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // LE CORPS D'UN PNJ : la BASE de tous ses déplacements, en animation procédurale (2026-11-13, Benjamin : « ça fait très robotique » ;
    // « il faut une base solide, procédurale, pour qu'ensuite toutes les animations soient bien, pas régler chaque animation »).
    // Posé tout seul sur son porteur (CorpsPnj.De). Ceux qui le font bouger ne donnent que des ORDRES : suivre un chemin, aller à un point,
    // faire face à une direction, s'arrêter ; le corps s'en charge, toujours de la même façon :
    //  - il marche face à où il va (son avant RÉEL : OrientationPnj), en visant un point un peu en AVANT sur son chemin (`distanceVisee`) :
    //    les virages s'arrondissent au lieu de casser à chaque point ;
    //  - sa vitesse ACCÉLÈRE et FREINE en douceur (`acceleration`, `freinage`), ralentit dans un virage serré et en arrivant ;
    //  - à l'arrêt, un grand angle à prendre : des PAS DE ROTATION (Turn_L / Turn_R du contrôleur du joueur, leur rotation de racine) ; un
    //    petit : il pivote doucement ;
    //  - en marchant, sa TÊTE regarde où il va (le virage d'après), un peu en avance sur le corps ;
    //  - une chose FERMÉE devant lui (IOuvrablePnj : une porte) : le geste d'ouvrir (GestePnj), qui commande le corps le temps de le faire ;
    //  - en CONVERSATION (debout) : il s'arrête ; le joueur bien sur le côté : il se tourne vers lui (la tête suit : RegardConversation) ;
    //  - chaque PNJ a ses petites différences (vitesse, vivacité : `variation`), tirées une fois.
    // L'animation de marche passe par MarchePnj (le pas réel à la vitesse réelle).
    public class CorpsPnj : MonoBehaviour
    {
        [Header("Marche")]
        // (2026-12-21, Benjamin : « il marche trop lentement, les PNJ en général ») : 1,35 → 1,9 m/s, élan 1,8 → 3, freinage 2,2 → 3,2, virages plus vifs
        [Tooltip("Vitesse de marche (m/s ; le clip de marche avance à 1,53 ; à partir de 2,6, il court).")]
        [SerializeField] float vitesseMarche = 1.9f;
        // (2026-11-30, Benjamin : « les PNJ, il faudrait qu'ils puissent courir plus vite ; on dirait qu'ils font du sur place ») : 3,6 → 5,2 m/s,
        // et ils prennent leur élan vite (avant : 1,8 m/s², 2 s pour arriver à la course, en marche accélérée sur place)
        [Tooltip("Vitesse quand il court (m/s ; un témoin qui fuit, un combat). La course du contrôleur avance à 4 (lue jusqu'à 1,4 fois plus vite).")]
        [SerializeField] float vitesseCourse = 5.2f;
        [Tooltip("En courant : accélération au départ et freinage (m/s²).")]
        [SerializeField] float accelerationCourse = 7f;
        [SerializeField] float freinageCourse = 8f;
        [Tooltip("Accélération au départ (m/s²).")]
        [SerializeField] float acceleration = 3f;
        [Tooltip("Freinage (m/s²) : il ralentit à temps pour s'arrêter pile.")]
        [SerializeField] float freinage = 3.2f;
        [Tooltip("Il vise un point à cette distance (m) devant lui sur son chemin : plus grand = virages plus arrondis.")]
        [SerializeField] float distanceVisee = 0.9f;
        [Tooltip("Vitesse de virage en marchant (degrés par seconde).")]
        [SerializeField] float vitesseVirage = 200f;
        [Tooltip("Dans un virage plus serré que cet angle (degrés), il ralentit.")]
        [SerializeField] float angleRalentir = 35f;

        [Header("Se tourner sur place")]
        [Tooltip("À l'arrêt, au-delà de cet angle (degrés) : des pas de rotation (Turn_L / Turn_R) ; en dessous : il pivote doucement.")]
        [SerializeField] float anglePasDeRotation = 55f;
        [Tooltip("Il a fini de se tourner à moins de cet angle (degrés).")]
        [SerializeField] float finSeTourner = 6f;
        [Tooltip("Vitesse de lecture des pas de rotation (un quart de tour en 0,87 s à 1).")]
        [SerializeField] float lectureVirage = 1.45f;
        [Tooltip("Pivot doux (petits angles, ou sans les animations), degrés par seconde.")]
        [SerializeField] float vitessePivot = 190f;

        [Header("Conversation (debout)")]
        [Tooltip("Le joueur au-delà de cet angle (degrés) de son avant : il se tourne vers lui (en dessous : la tête et le buste suffisent).")]
        [SerializeField] float seuilFaceJoueur = 60f;

        [Header("La tête en marchant")]
        [Tooltip("Sa tête regarde où il va, au plus de cet angle (degrés) de chaque côté.")]
        [SerializeField] float angleTeteMarche = 35f;

        [Header("Le sol")]
        [Tooltip("En marchant, ses pieds suivent le sol (une pente, un trottoir, un porche) : marches de moins de 0,45 m.")]
        [SerializeField] bool suivreSol = true;

        [Header("Naturel")]
        [Tooltip("Petites différences d'un PNJ à l'autre (part de la vitesse et de la vivacité, tirée une fois).")]
        [Range(0f, 0.3f)] [SerializeField] float variation = 0.08f;

        static readonly int EtatTurnL = Animator.StringToHash("Turn_L"), EtatTurnR = Animator.StringToHash("Turn_R"),
            EtatDeplacement = Animator.StringToHash("Deplacement");

        Animator animator;
        Transform tete, cou;
        RegardConversation regard;
        float facteur = 1f;   // sa variation à lui

        // l'ordre en cours
        readonly List<Vector3> chemin = new List<Vector3>();
        int index;
        Vector3? faceFinale;
        // l'ordre gardé pendant un geste (Suspendre / Reprendre)
        readonly List<Vector3> cheminGarde = new List<Vector3>();
        int indexGarde;
        Vector3? faceGardee;
        // (2026-11-17, audit) les PRISES sont comptées : un geste, un témoin, un combat peuvent tenir le corps en même temps ; seule la
        // dernière à rendre la main relance l'ordre gardé (avant : le geste finissait, relançait l'ancien chemin, et le témoin qui le
        // croyait immobile le voyait repartir).
        int prises;
        bool suspendu => prises > 0;

        float vitesse;
        bool pasDeRotation, enVirage, faceJoueur;
        int sensVirage;
        float debutVirage, poidsTete;
        Vector3 pointRegard;

        // ───── ce que les autres lisent et commandent ─────

        // Le corps de ce PNJ (posé tout seul sur son porteur).
        public static CorpsPnj De(Transform t)
        {
            if (!t) return null;
            var racine = DialoguePnj.RacineDe(t);
            var corps = racine.GetComponent<CorpsPnj>();
            if (!corps) corps = racine.gameObject.AddComponent<CorpsPnj>();   // (pas « ?? » : un composant absent est un faux null)
            return corps;
        }

        public float Vitesse => vitesse;
        public bool Marche => vitesse > 0.05f || index < chemin.Count;
        public Vector3 Avant => OrientationPnj.Avant(Anim, transform);
        // Le chemin est fini (il peut encore se tourner vers sa face finale).
        public bool CheminFini => index >= chemin.Count;
        // Tout est fini : chemin fait, arrêté, face à ce qu'on lui a demandé.
        public bool Arrive => CheminFini && vitesse < 0.05f && !enVirage && (faceFinale == null || Mathf.Abs(AngleVers(faceFinale.Value)) < finSeTourner + 1f);

        public void SuivreChemin(IList<Vector3> points, Vector3? face = null)
        {
            chemin.Clear();
            if (points != null) chemin.AddRange(points);
            index = 0;
            faceFinale = face;
            actif = true;
        }

        public void AllerA(Vector3 point, Vector3? face = null) => SuivreChemin(new[] { point }, face);

        public void FaireFace(Vector3 direction) => FaireFace(direction, false);

        // vite : un combat (2026-11-14, Benjamin : « quand il est frappé, il n'est même pas orienté vers moi ») : un pivot rapide, SANS pas
        // de rotation (leurs clips se battaient avec ceux du combat).
        public void FaireFace(Vector3 direction, bool vite)
        {
            chemin.Clear();
            index = 0;
            faceFinale = Vector3.ProjectOnPlane(direction, Vector3.up);
            pivotVif = vite;
            if (vite && enVirage) ArreterVirage();
            actif = true;
        }

        public void Arreter()
        {
            chemin.Clear();
            index = 0;
            faceFinale = null;
            pivotVif = false;
        }

        // Recule d'un coup reçu (glisse en arrière, ~0,15 s ; sans toucher à son ordre en cours).
        public void Reculer(Vector3 depuis, float distance)
        {
            var dir = Vector3.ProjectOnPlane(transform.position - depuis, Vector3.up);
            if (dir.sqrMagnitude < 0.0001f) dir = -Avant;
            reculVitesse = dir.normalized * distance / 0.15f;
            reculFin = Time.time + 0.15f;
        }

        bool pivotVif;
        Vector3 reculVitesse;
        float reculFin = -1f;

        // Le poser d'un coup, face à cette direction (le PNJ apparaît, l'heure a sauté). L'ordre gardé pendant une prise est oublié : il
        // n'a plus de sens d'ici (sinon, à la fin de la prise, il repartirait sur un chemin de l'autre bout de la ville).
        public void Teleporter(Vector3 position, Vector3 face)
        {
            Arreter();
            cheminGarde.Clear();
            indexGarde = 0;
            faceGardee = null;
            ArreterVirage();
            vitesse = 0f;
            transform.position = position;
            transform.rotation = OrientationPnj.PourRegarder(transform, Anim, face, OrientationPnj.BiaisGarde(transform, Anim));
            MarchePnj.Regler(Anim, 0f);
        }

        // Un geste (ou un témoin, un combat) prend la main sur le corps, puis la rend : chaque Suspendre() doit avoir SON Reprendre().
        // La première prise garde l'ordre en cours ; les suivantes ne font que compter.
        public void Suspendre()
        {
            prises++;
            if (prises > 1) return;
            cheminGarde.Clear();
            cheminGarde.AddRange(chemin);
            indexGarde = index;
            faceGardee = faceFinale;
            Arreter();
        }

        // Un geste ou un témoin a la main sur lui : sa routine attend (elle ne donne pas d'ordre).
        public bool Suspendu => suspendu;

        // Il suit son chemin de PRÈS (2026-11-25, Benjamin : « ils montent sur les objets ») : il ne coupe presque plus les virages, pour un
        // PNJ qui travaille entre des objets (un employé). Sinon ses virages sont arrondis (`distanceVisee`).
        public bool Precis { get; set; }
        float DistanceVisee => Precis ? Mathf.Min(0.35f, distanceVisee) : distanceVisee;

        // Il court (un témoin qui fuit) au lieu de marcher, jusqu'à Courir(false).
        public bool Court { get; private set; }
        public void Courir(bool oui) => Court = oui;

        // Son allure de marche à lui (m/s ; 0 : celle du corps). 2026-11-29 : les hommes d'un clan qui rackettent marchent vite, « pressés et
        // sûrs d'eux » (Benjamin : « ils sont trop lents, trop calmes »).
        public float AllureMarche { get; set; }
        // Son allure de course à lui (m/s ; 0 : celle du corps). 2026-12-03 : les Hill qui poursuivent le joueur courent plus vite.
        public float AllureCourse { get; set; }

        // Il garde les yeux et son arme sur quelqu'un (ArmePnj ; 2026-12-27, Benjamin : « quand il tire ou il est touché, il bouge, mais son animation est
        // bloquée ») : il marche de côté ou à reculons, face à lui, et ses pieds suivent quand il pivote. Pas en courant.
        public Transform Visee { get => visee; set { visee = value; if (value) actif = true; } }
        Transform visee;
        float avantVise, coteVise;
        bool coteMis;
        static readonly int ParamAvant = Animator.StringToHash("Avant"), ParamCote = Animator.StringToHash("Cote");

        // (arrivé en courant, « Court » reste vrai : à l'arrêt, il se tourne quand même ; 2026-12-28, Benjamin : « quand il tire, il n'est pas en face »)
        bool EnVisant => visee && aCote && (!Court || CheminFini);
        bool aCote;

        // Une balle le touche : le buste part avec le coup, par-dessus ce que font ses jambes.
        public void Sursauter(Vector3 depuis)
        {
            sursautDebut = Time.time;
            var dir = Vector3.ProjectOnPlane(transform.position - depuis, Vector3.up);
            sursautVers = dir.sqrMagnitude < 0.0001f ? -Avant : dir.normalized;
            sursautCote = Random.value < 0.5f ? -1f : 1f;
        }
        const float DureeSursaut = 0.5f;
        float sursautDebut = -10f, sursautCote;
        Vector3 sursautVers;
        Transform buste;

        // Une prise rend la main ; seule la dernière relance l'ordre gardé (les autres prises commandent encore).
        public void Reprendre()
        {
            if (prises <= 0) return;
            prises--;
            if (prises > 0) return;
            pivotVif = false;
            chemin.Clear();
            chemin.AddRange(cheminGarde);
            index = indexGarde;
            faceFinale = faceGardee;
        }

        // ───── la mise en place ─────

        Animator Anim
        {
            get
            {
                if (!animator) animator = GetComponentInChildren<Animator>(true);   // (true : même un modèle encore inactif, en train de s'habiller)
                return animator;
            }
        }

        void Start()
        {
            var hasard = new System.Random(name.GetHashCode() ^ GetInstanceID());
            facteur = 1f + variation * (float)(hasard.NextDouble() * 2.0 - 1.0);
        }

        // Le squelette (tête, cou) et les pas de rotation : préparés à la première image où son Animator est actif (un modèle encore
        // inactif au lancement, un PnjModulaire qui s'habille en Play, n'a pas d'Animator prêt).
        bool pret;

        void Preparer()
        {
            var a = Anim;
            if (pret || !a || !a.isActiveAndEnabled) return;
            pret = true;
            if (a.isHuman)
            {
                tete = a.GetBoneTransform(HumanBodyBones.Head);
                cou = a.GetBoneTransform(HumanBodyBones.Neck);
                buste = a.GetBoneTransform(HumanBodyBones.Chest);
                if (!buste) buste = a.GetBoneTransform(HumanBodyBones.Spine);
            }
            foreach (var p in a.parameters) aCote |= p.nameHash == ParamCote;
            regard = GetComponentInChildren<RegardConversation>();
            pasDeRotation = a.HasState(0, EtatTurnL) && a.HasState(0, EtatTurnR) && a.HasState(0, EtatDeplacement);
            if (pasDeRotation)
            {
                var rc = a.GetComponent<RacineCorps>();
                if (!rc) rc = a.gameObject.AddComponent<RacineCorps>();
                rc.Tourne += TournerParAnimation;
            }
        }

        // ───── chaque image ─────

        float AngleVers(Vector3 direction)
        {
            direction = Vector3.ProjectOnPlane(direction, Vector3.up);
            return direction.sqrMagnitude < 0.0001f ? 0f : Vector3.SignedAngle(Avant, direction, Vector3.up);
        }

        // Il peut marcher en parlant (RemiseArgent : il s'approche du joueur pour le payer) ; à remettre à faux tout de suite après.
        public bool AvanceEnParlant { get; set; }

        bool EnConversationDebout()
        {
            if (AvanceEnParlant) return false;
            if (!DialoguePnj.Parle(transform)) return false;
            if (!regard) regard = GetComponentInChildren<RegardConversation>();
            return !(regard && regard.ResteASonAction);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            Preparer();
            if (Time.time < reculFin)
            {
                transform.position += reculVitesse * dt;
                CollerAuSol();
            }

            // en conversation, debout : il s'arrête, et se tourne vers le joueur s'il est bien sur le côté
            if (EnConversationDebout())
            {
                Freiner(dt);
                var mains = PontYarn.MainsEnCours;
                actif = true;
                if (mains)
                {
                    var joueur = mains.Joueur ? mains.Joueur.transform.position : mains.transform.position;
                    var vers = joueur - transform.position;
                    float angle = AngleVers(vers);
                    if (Mathf.Abs(angle) > seuilFaceJoueur) faceJoueur = true;
                    if (faceJoueur && SeTourner(vers, angle)) faceJoueur = false;   // presque face à lui : la tête et le buste finissent
                }
                Animer();
                return;
            }
            faceJoueur = false;

            if (EnVisant) { MarcherEnVisant(dt); return; }
            if (visee && CheminFini) { faceFinale = Plat(visee.position - transform.position); pivotVif = true; }   // (un corps sans pas de côté)
            if (coteMis)   // (il ne vise plus : le pas de côté se fond dans la marche)
            {
                coteVise = Mathf.MoveTowards(coteVise, 0f, 9f * dt);
                if (Anim) Anim.SetFloat(ParamCote, coteVise);
                coteMis = coteVise != 0f;
            }

            if (!CheminFini) Avancer(dt);
            else
            {
                Freiner(dt);
                if (vitesse < 0.05f && faceFinale.HasValue) SeTourner(faceFinale.Value, AngleVers(faceFinale.Value));
                else if (enVirage && !faceFinale.HasValue) ArreterVirage();
            }
            Animer();
        }

        // Il ne touche à l'animation que d'un PNJ qu'on fait bouger (un ordre reçu) : un PNJ animé autrement n'est pas dérangé.
        bool actif;

        void Animer()
        {
            if (actif && !enVirage) MarchePnj.Regler(Anim, vitesse);
        }

        // Face à celui qu'il vise ; ses jambes vont où il va (le mélange du contrôleur : devant, derrière, côtés, à leurs vraies vitesses).
        void MarcherEnVisant(float dt)
        {
            if (enVirage) ArreterVirage();
            if (!coteMis) avantVise = vitesse;
            float angle = AngleVers(visee.position - transform.position), pas = Mathf.Clamp(angle, -300f * dt, 300f * dt);
            transform.rotation = Quaternion.AngleAxis(pas, Vector3.up) * transform.rotation;
            var va = Vector3.zero;
            if (!CheminFini)
            {
                var position = transform.position;
                while (index < chemin.Count - 1 && Plat(chemin[index] - position).magnitude < DistanceVisee * 0.6f) index++;
                var vers = Plat(PointVise(position, out float reste) - position).normalized;
                float voulue = Mathf.Min(vitesseMarche * facteur, Mathf.Sqrt(2f * freinageCourse * Mathf.Max(0f, reste)));
                vitesse = Mathf.MoveTowards(vitesse, voulue, (voulue > vitesse ? accelerationCourse : freinageCourse) * dt);
                transform.position += vers * Mathf.Min(vitesse * dt, reste);
                va = vers * vitesse;
                if (reste < 0.04f) { index = chemin.Count; vitesse = 0f; }
                CollerAuSol();
            }
            else vitesse = 0f;
            Vector3 devant = Avant, droite = Vector3.Cross(Vector3.up, devant);
            float a = Vector3.Dot(va, devant), c = Vector3.Dot(va, droite);
            if (va == Vector3.zero && dt > 0f) c = Mathf.Clamp(pas / dt / 200f, -1f, 1f) * 0.68f;   // (il pivote sur place : il piétine)
            avantVise = Mathf.MoveTowards(avantVise, a, 9f * dt);
            coteVise = Mathf.MoveTowards(coteVise, c, 9f * dt);
            coteMis = true;
            var anim = Anim;
            if (!anim || !anim.isActiveAndEnabled) return;
            anim.speed = 1f;
            anim.SetFloat(ParamAvant, avantVise);
            anim.SetFloat(ParamCote, coteVise);
        }

        void Freiner(float dt)
        {
            vitesse = Mathf.MoveTowards(vitesse, 0f, freinage * facteur * dt);
            if (vitesse > 0f) transform.position += Avant * vitesse * dt;   // il finit son pas
        }

        // Suivre le chemin : viser un point en avant, tourner vers lui à vitesse bornée, régler la vitesse, avancer face à soi.
        void Avancer(float dt)
        {
            var position = transform.position;
            // les points atteints sont passés (le dernier : on y va pour de bon)
            while (index < chemin.Count - 1 && Plat(chemin[index] - position).magnitude < DistanceVisee * 0.6f) index++;

            var cible = PointVise(position, out float reste);
            var direction = Plat(cible - position);
            float angle = AngleVers(direction);

            // une chose fermée devant lui (une porte) : le geste d'ouvrir prend la main (il s'occupe d'approcher et de faire face)
            if (!suspendu)
            {
                var ouvrable = OuvrablesPnj.Devant(position, direction.sqrMagnitude > 0.0001f ? direction : Avant, 1.4f);
                if (ouvrable != null)
                {
                    var geste = GestePnj.De(transform);
                    if (geste && !geste.EnCours) { geste.Ouvrir(ouvrable, transform); return; }
                }
            }

            // à l'arrêt face à un grand angle : des pas de rotation d'abord (pas en combat ni en courant : il pivote vite)
            if (vitesse < 0.15f && Mathf.Abs(angle) > anglePasDeRotation && !pivotVif && !Court)
            {
                Freiner(dt);
                SeTourner(direction, angle);
                return;
            }
            if (enVirage) ArreterVirage();

            // tourner en marchant (plus vif quand il va lentement)
            float vif = Mathf.Lerp(vitesseVirage * 1.5f, vitesseVirage, Mathf.Clamp01(vitesse / Mathf.Max(0.1f, vitesseMarche))) * facteur;
            float pas = Mathf.Clamp(angle, -vif * dt, vif * dt);
            transform.rotation = Quaternion.AngleAxis(pas, Vector3.up) * transform.rotation;

            // la vitesse voulue : ralentir dans un virage serré et pour s'arrêter pile au bout
            float vMax = (Court ? (AllureCourse > 0f ? AllureCourse : vitesseCourse) : AllureMarche > 0f ? AllureMarche : vitesseMarche) * facteur;
            float virage = Mathf.Clamp01(1f - Mathf.Max(0f, Mathf.Abs(angle) - angleRalentir) / 60f);
            float voulue = vMax * Mathf.Lerp(0.25f, 1f, virage);
            float frein = Court ? freinageCourse : freinage, elan = Court ? accelerationCourse : acceleration;
            voulue = Mathf.Min(voulue, Mathf.Sqrt(2f * frein * Mathf.Max(0f, reste)));
            vitesse = Mathf.MoveTowards(vitesse, voulue, (voulue > vitesse ? elan : frein) * facteur * dt);

            // avancer face à soi ; tout près du but, droit dessus (pas de tour autour)
            var avance = Avant * vitesse * dt;
            if (index == chemin.Count - 1 && reste < 0.5f) avance = Vector3.ClampMagnitude(Plat(chemin[index] - position), vitesse * dt + 0.002f);
            transform.position += avance;

            // arrivé au dernier point
            if (index == chemin.Count - 1 && Plat(chemin[index] - transform.position).magnitude < 0.04f)
            {
                transform.position = new Vector3(chemin[index].x, transform.position.y, chemin[index].z);   // (sa hauteur reste la sienne)
                index = chemin.Count;
                vitesse = 0f;   // posé pile sur le but (le freinage l'y a amené presque arrêté) : pas de glissade après
            }
            pointRegard = cible + direction.normalized * 1.5f;
            CollerAuSol();
        }

        // Les pieds sur le sol sous lui (dehors : la pente, le trottoir) ; rien de touché, ou une marche trop haute : il garde sa hauteur.
        readonly RaycastHit[] sols = new RaycastHit[8];

        void CollerAuSol()
        {
            if (!suivreSol) return;
            var p = transform.position;
            int n = Physics.RaycastNonAlloc(p + Vector3.up * 0.8f, Vector3.down, sols, 1.6f, ~0, QueryTriggerInteraction.Ignore);
            float meilleur = float.MaxValue, y = p.y;
            for (int i = 0; i < n; i++)
            {
                var t = sols[i].transform;
                if (t == transform || t.IsChildOf(transform) || EstUnObjet(sols[i].collider)) continue;
                if (sols[i].distance < meilleur) { meilleur = sols[i].distance; y = sols[i].point.y; }
            }
            if (meilleur < float.MaxValue && Mathf.Abs(y - p.y) < 0.45f) transform.position = new Vector3(p.x, y, p.z);
        }

        // Un objet, pas un sol : on ne monte JAMAIS dessus (2026-11-25, Benjamin) : bac, râtelier, mangeoire, brouette, rangement, seau, sac,
        // panier, bête, joueur, autre PNJ, ce qui se pousse. (La réponse est gardée par collider.)
        static readonly Dictionary<int, bool> objets = new Dictionary<int, bool>();

        static bool EstUnObjet(Collider c)
        {
            int id = c.GetInstanceID();
            if (objets.TryGetValue(id, out bool oui)) return oui;
            if (objets.Count > 4000) objets.Clear();
            return objets[id] = c is CharacterController || (c.attachedRigidbody && !c.attachedRigidbody.isKinematic)
                || c.GetComponentInParent<Animal>() || c.GetComponentInParent<Employe>() || c.GetComponentInParent<CorpsPnj>()
                || c.GetComponentInParent<Abreuvoir>() || c.GetComponentInParent<Ratelier>() || c.GetComponentInParent<Mangeoire>()
                || c.GetComponentInParent<Brouette>() || c.GetComponentInParent<Stockage>() || c.GetComponentInParent<Recipient>()
                || c.GetComponentInParent<SacGraines>() || c.GetComponentInParent<Panier>();
        }

        // Le point visé : à `distanceVisee` devant lui le long du chemin (ou le dernier point) ; « reste » : la distance jusqu'au bout.
        Vector3 PointVise(Vector3 position, out float reste)
        {
            reste = Plat(chemin[index] - position).magnitude;
            for (int i = index; i < chemin.Count - 1; i++) reste += Plat(chemin[i + 1] - chemin[i]).magnitude;
            float a = DistanceVisee;
            var depart = position;
            for (int i = index; i < chemin.Count; i++)
            {
                var segment = Plat(chemin[i] - depart);
                float l = segment.magnitude;
                if (l >= a) return depart + segment.normalized * a;
                a -= l;
                depart = chemin[i];
            }
            return chemin[chemin.Count - 1];
        }

        static Vector3 Plat(Vector3 v) => Vector3.ProjectOnPlane(v, Vector3.up);

        // Se tourner vers une direction : pas de rotation (grand angle, s'il les a) ou pivot doux. Vrai quand c'est fait.
        bool SeTourner(Vector3 direction, float angle)
        {
            if (Mathf.Abs(angle) < finSeTourner) { ArreterVirage(); return true; }
            if (pivotVif)
            {
                // un combat : pivot rapide, sans pas de rotation
                float vif = 540f * Time.deltaTime;
                transform.rotation = Quaternion.AngleAxis(Mathf.Clamp(angle, -vif, vif), Vector3.up) * transform.rotation;
                return false;
            }
            if (pasDeRotation && (enVirage || Mathf.Abs(angle) > anglePasDeRotation))
            {
                if (!enVirage) CommencerVirage(angle > 0f ? 1 : -1);
                else if ((int)Mathf.Sign(angle) != sensVirage || Time.time - debutVirage > 4f) { ArreterVirage(); return false; }
                else
                {
                    int etat = sensVirage > 0 ? EtatTurnR : EtatTurnL;
                    var info = Anim.GetCurrentAnimatorStateInfo(0);
                    // (un coup reçu a pris la place de ses pas : il n'attend pas leur fin, figé)
                    if (info.shortNameHash != etat && Time.time - debutVirage > 0.4f && !Anim.IsInTransition(0)) { enVirage = false; Anim.speed = 1f; return false; }
                    if (info.shortNameHash == etat && info.normalizedTime >= 0.95f && !Anim.IsInTransition(0))
                    {
                        // le quart de tour est allé au bout : un autre s'il reste beaucoup, sinon le pivot doux finit
                        if (Mathf.Abs(angle) > anglePasDeRotation * 0.6f) Anim.CrossFadeInFixedTime(etat, 0.1f, 0, 0f);
                        else ArreterVirage();
                    }
                }
                return false;
            }
            if (enVirage) ArreterVirage();
            float pas = Mathf.Clamp(angle, -vitessePivot * facteur * Time.deltaTime, vitessePivot * facteur * Time.deltaTime);
            transform.rotation = Quaternion.AngleAxis(pas, Vector3.up) * transform.rotation;
            return false;
        }

        void CommencerVirage(int sens)
        {
            enVirage = true;
            sensVirage = sens;
            debutVirage = Time.time;
            vitesse = 0f;
            Anim.SetFloat("Avant", 0f);
            Anim.speed = lectureVirage * facteur;
            Anim.CrossFadeInFixedTime(sens > 0 ? EtatTurnR : EtatTurnL, 0.15f, 0, 0f);
        }

        void ArreterVirage()
        {
            if (!enVirage) return;
            enVirage = false;
            Anim.speed = 1f;
            Anim.CrossFadeInFixedTime(EtatDeplacement, 0.25f, 0);
        }

        // La rotation de racine des pas de rotation tourne le porteur (le corps suit).
        void TournerParAnimation(Quaternion delta)
        {
            if (!enVirage) return;
            float lacet = Mathf.DeltaAngle(0f, delta.eulerAngles.y);
            transform.rotation = Quaternion.AngleAxis(lacet, Vector3.up) * transform.rotation;
        }

        // En marchant : la tête regarde où il va (le point visé, un peu plus loin), en avance sur le corps. Pas pendant une conversation ni
        // un geste (RegardConversation et GestePnj s'en occupent alors).
        // Son GestePnj (celui que GestePnj.Occupe trouverait), gardé : on ne le cherche qu'à la naissance d'un GestePnj (GestePnj.Creations).
        GestePnj gesteGarde;
        int gestesVus = -1;

        bool GesteEnCours()
        {
            if (!gesteGarde && gestesVus != GestePnj.Creations)
            {
                var animatorDuPnj = GetComponentInChildren<Animator>();
                if (!animatorDuPnj) return false;   // (pas de corps animé pour l'instant : on cherchera à la prochaine image)
                gestesVus = GestePnj.Creations;
                gesteGarde = animatorDuPnj.GetComponent<GestePnj>();
            }
            return gesteGarde && gesteGarde.EnCours;
        }

        void LateUpdate()
        {
            float t = (Time.time - sursautDebut) / DureeSursaut;
            if (buste && t < 1f)
            {
                float force = Mathf.Min(1f, t / 0.12f) * (1f - t) * (1f - t) * 1.3f;
                buste.rotation = Quaternion.AngleAxis(30f * force, Vector3.Cross(Vector3.up, sursautVers)) * Quaternion.AngleAxis(22f * force * sursautCote, Vector3.up) * buste.rotation;
            }
            bool marcheLibre = vitesse > 0.2f && !CheminFini && !GesteEnCours() && !DialoguePnj.Parle(transform);
            poidsTete = Mathf.MoveTowards(poidsTete, marcheLibre ? Mathf.Clamp01(vitesse / 0.8f) : 0f, Time.deltaTime * 2.5f);
            if (poidsTete <= 0.001f || !tete) return;
            var vers = Plat(pointRegard - tete.position);
            if (vers.sqrMagnitude < 0.0001f) return;
            float lacet = Mathf.Clamp(Vector3.SignedAngle(Avant, vers, Vector3.up), -angleTeteMarche, angleTeteMarche) * poidsTete;
            if (cou) cou.rotation = Quaternion.AngleAxis(lacet * 0.4f, Vector3.up) * cou.rotation;
            tete.rotation = Quaternion.AngleAxis(lacet * (cou ? 0.6f : 1f), Vector3.up) * tete.rotation;
        }
    }
}
