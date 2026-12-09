using UnityEngine;

namespace Ranch
{
    // Les GESTES d'un PNJ, en ANIMATION PROCÉDURALE (2026-11-13, Benjamin : « une action qu'on puisse voir : qu'il ouvre une porte » ; « il
    // n'est même pas orienté vers la porte » ; « oui, il faut garder ce type d'animation (procédurale) ») : posé tout seul (GestePnj.De) sur
    // l'objet de son Animator. Le geste s'adapte à l'objet réel (sa hauteur, son côté, son mouvement) : pas de clip figé.
    // Le CORPS (CorpsPnj, la base des déplacements) amène le PNJ et le tourne ; le geste ne fait que la main :
    // OUVRIR (IOuvrablePnj) :
    //  1. le corps va se placer face à l'objet, à portée de main (CorpsPnj.Suspendre, AllerA : marche, freinage, pas de rotation) ;
    //  2. il LÈVE la main du côté de la poignée vers IOuvrablePnj.PointDeMain ; main posée : l'objet s'ouvre ;
    //  3. la main ACCOMPAGNE l'objet qui pivote, le buste penché un peu ;
    //  4. il RELÂCHE la main ; le corps reprend son chemin (CorpsPnj.Reprendre).
    // Le bras : deux segments (épaule, coude, poignet), coude vers `directionCoude`, après l'animation (LateUpdate) ; comme les mains du
    // joueur (CorpsJoueur.PoserBras). Pendant un geste, il ne regarde pas le joueur (RegardConversation).
    public class GestePnj : MonoBehaviour
    {
        [Tooltip("Il se place à cette distance (m, à plat) de la poignée pour l'atteindre.")]
        [SerializeField] float distancePlace = 0.55f;
        [Tooltip("Temps (s) pour amener la main sur l'objet.")]
        [SerializeField] float tempsLever = 0.45f;
        [Tooltip("Temps (s) pendant lequel la main accompagne l'objet qui s'ouvre.")]
        [SerializeField] float tempsAccompagner = 0.45f;
        [Tooltip("Temps (s) pour ramener la main.")]
        [SerializeField] float tempsRelacher = 0.35f;
        [Tooltip("Le buste se penche vers l'objet de cet angle (degrés) quand la main y est.")]
        [SerializeField] float penche = 8f;
        [Tooltip("Direction du coude (repère du corps : x vers l'extérieur, y vers le haut, z vers l'avant).")]
        [SerializeField] Vector3 directionCoude = new Vector3(0.6f, -0.7f, -0.2f);

        [Header("Téléphoner (un témoin, Docs/Loi.md)")]
        [Tooltip("Temps (s) pour porter le téléphone à l'oreille, ou le ranger.")]
        [SerializeField] float tempsTelephone = 0.6f;
        [Tooltip("Pendant l'appel, la tête se tourne vers ce qu'il regarde, au plus de cet angle (degrés).")]
        [SerializeField] float angleTeteAppel = 55f;

        enum Phase { Aucune, SePlacer, Lever, Accompagner, Relacher, SortirTelephone, Appeler, RangerTelephone }

        Animator animator;
        CorpsPnj corps;
        IOuvrablePnj objet;
        Transform porteur;
        Vector3 depuis, dernierPoint;
        Phase phase;
        float debut, poids;
        bool droite;
        Transform epaule, coude, main, buste;

        public bool EnCours => phase != Phase.Aucune;

        public static GestePnj De(Transform pnj)
        {
            var animator = pnj ? pnj.GetComponentInChildren<Animator>(true) : null;
            var porteur = animator ? animator.gameObject : pnj ? pnj.gameObject : null;
            if (!porteur) return null;
            var geste = porteur.GetComponent<GestePnj>();
            if (!geste) geste = porteur.AddComponent<GestePnj>();   // (pas « ?? » : un composant absent est un faux null)
            return geste;
        }

        // Le PNJ de ce corps fait-il un geste ?
        public static bool Occupe(Transform t)
        {
            var animator = t ? t.GetComponentInChildren<Animator>() : null;
            var geste = animator ? animator.GetComponent<GestePnj>() : null;
            return geste && geste.EnCours;
        }

        // Combien de GestePnj sont nés depuis le début du Play : CorpsPnj ne cherche le sien que si ce nombre a bougé (voir CorpsPnj.LateUpdate).
        public static int Creations { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void OublierLesCreations() => Creations = 0;

        void Awake()
        {
            animator = GetComponent<Animator>();
            Creations++;
        }

        // (2026-11-17, audit) Coupé en pleine ouverture : il rend sa prise sur le corps (les prises sont comptées : sans ça, le corps
        // resterait suspendu pour toujours).
        void OnDisable() => ArreterOuverture();

        bool Ouvre => phase == Phase.SePlacer || phase == Phase.Lever || phase == Phase.Accompagner || phase == Phase.Relacher;

        // L'objet ouvert a disparu (détruit pendant le geste) ? Une interface ne voit pas un objet Unity détruit : comparaison Unity.
        bool ObjetPerdu => objet == null || (objet is Object u && !u);

        // Le geste d'ouverture s'arrête net : la main redescend, la prise sur le corps est rendue UNE fois (phase remise à Aucune).
        void ArreterOuverture()
        {
            if (!Ouvre) return;
            poids = 0f;
            objet = null;
            phase = Phase.Aucune;
            if (corps) corps.Reprendre();
        }

        // Ouvre cet objet (il est devant). Sans effet si un geste est déjà en cours. « pnj » : ce qui le porte.
        public void Ouvrir(IOuvrablePnj o, Transform pnj)
        {
            if (EnCours || o == null) return;
            objet = o;
            porteur = pnj ? pnj : transform;
            corps = CorpsPnj.De(porteur);
            poids = 0f;
            // sa place : en face de la poignée, de son côté, à portée de main ; face à elle
            var poignee = o.PointDeMain(porteur.position);
            var recul = Vector3.ProjectOnPlane(porteur.position - poignee, Vector3.up);
            if (recul.sqrMagnitude < 0.0001f) recul = -corps.Avant;
            var place = poignee + recul.normalized * distancePlace;
            place.y = porteur.position.y;
            corps.Suspendre();
            corps.AllerA(place, -recul);
            Passer(Phase.SePlacer);
        }

        // ───── Téléphoner (2026-11-14, Benjamin : « s'il voit le joueur, il passe un coup de fil ») : la main droite porte un téléphone à
        // l'oreille (bras en deux segments, comme pour une porte), la tête tournée vers ce qu'il regarde ; « fini » à la fin. Le CORPS est
        // commandé par celui qui demande (TemoinPnj : il s'arrête et se tourne). Faux sans squelette humanoïde (une capsule).
        Transform regardeAppel, tete, telephone;
        float dureeAppel;
        System.Action finAppel;

        public bool Telephoner(Transform pnj, Transform regarde, float duree, System.Action fini)
        {
            if (EnCours || !animator || !animator.isHuman) return false;
            porteur = pnj ? pnj : transform;
            regardeAppel = regarde;
            dureeAppel = duree;
            finAppel = fini;
            droite = true;
            epaule = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            coude = animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
            main = animator.GetBoneTransform(HumanBodyBones.RightHand);
            buste = null;
            tete = animator.GetBoneTransform(HumanBodyBones.Head);
            if (!main || !tete) return false;
            // le téléphone : un petit pavé sombre dans la main
            var t = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(t.GetComponent<Collider>());
            t.name = "Telephone";
            t.transform.SetParent(main, false);
            t.transform.localPosition = new Vector3(0f, 0.08f, 0.02f);
            t.transform.localScale = new Vector3(0.07f, 0.14f, 0.012f);
            var rendu = t.GetComponent<Renderer>();
            rendu.material.color = new Color(0.08f, 0.08f, 0.09f);
            telephone = t.transform;
            poids = 0f;
            Passer(Phase.SortirTelephone);
            return true;
        }

        void Passer(Phase p)
        {
            phase = p;
            debut = Time.time;
        }

        float Avancement(float duree) => Mathf.Clamp01((Time.time - debut) / Mathf.Max(0.01f, duree));

        // Le bras du côté du point de main (la poignée à sa droite : main droite).
        void ChoisirBras()
        {
            var point = objet.PointDeMain(depuis);
            var vers = Vector3.ProjectOnPlane(point - porteur.position, Vector3.up);
            droite = Vector3.SignedAngle(OrientationPnj.Avant(animator, transform), vers, Vector3.up) >= -5f;
            epaule = coude = main = buste = null;
            if (!animator || !animator.isHuman) return;
            epaule = animator.GetBoneTransform(droite ? HumanBodyBones.RightUpperArm : HumanBodyBones.LeftUpperArm);
            coude = animator.GetBoneTransform(droite ? HumanBodyBones.RightLowerArm : HumanBodyBones.LeftLowerArm);
            main = animator.GetBoneTransform(droite ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
            buste = animator.GetBoneTransform(HumanBodyBones.Spine);
        }

        void Update()
        {
            // (2026-11-17, relecture) la porte détruite pendant le geste (OuvrirPar, PointDeMain sur un objet mort) : le geste finit
            // proprement, le corps repart
            if (Ouvre && ObjetPerdu) { ArreterOuverture(); return; }
            switch (phase)
            {
                case Phase.SePlacer:
                    // le corps se place (marche, freine, se tourne) ; garde-fou 4 s
                    if (corps.Arrive || Time.time - debut > 4f)
                    {
                        depuis = porteur.position;
                        ChoisirBras();
                        Passer(Phase.Lever);
                    }
                    break;
                case Phase.Lever:
                    poids = Douceur(Avancement(tempsLever));
                    if (Avancement(tempsLever) >= 1f || !main)
                    {
                        objet.OuvrirPar(depuis);   // la main est posée : l'objet s'ouvre
                        Passer(Phase.Accompagner);
                    }
                    break;
                case Phase.Accompagner:
                    poids = 1f;
                    if (Avancement(tempsAccompagner) >= 1f) Passer(Phase.Relacher);
                    break;
                case Phase.Relacher:
                    poids = 1f - Douceur(Avancement(tempsRelacher));
                    if (Avancement(tempsRelacher) >= 1f)
                    {
                        poids = 0f;
                        objet = null;
                        Passer(Phase.Aucune);
                        corps.Reprendre();   // il repart sur son chemin
                    }
                    break;
                case Phase.SortirTelephone:
                    poids = Douceur(Avancement(tempsTelephone));
                    if (Avancement(tempsTelephone) >= 1f) Passer(Phase.Appeler);
                    break;
                case Phase.Appeler:
                    poids = 1f;
                    if (Avancement(dureeAppel) >= 1f) Passer(Phase.RangerTelephone);
                    break;
                case Phase.RangerTelephone:
                    poids = 1f - Douceur(Avancement(tempsTelephone));
                    if (Avancement(tempsTelephone) >= 1f)
                    {
                        poids = 0f;
                        if (telephone) Destroy(telephone.gameObject);
                        telephone = null;
                        Passer(Phase.Aucune);
                        var fini = finAppel;
                        finAppel = null;
                        fini?.Invoke();
                    }
                    break;
            }
        }

        bool Appel => phase == Phase.SortirTelephone || phase == Phase.Appeler || phase == Phase.RangerTelephone;

        // Coupe l'appel tout de suite (on lui a pris son téléphone) : le téléphone disparaît, la main redescend (sans « fini »).
        public void CouperAppel()
        {
            if (!Appel) return;
            if (telephone) Destroy(telephone.gameObject);
            telephone = null;
            finAppel = null;
            poids = 0f;
            Passer(Phase.Aucune);
        }

        // L'appel est fini (le témoin décide quand : TemoinPnj, l'appel s'arrête pendant une conversation) : il range son téléphone,
        // puis « fini ».
        public void Raccrocher()
        {
            if (phase == Phase.SortirTelephone || phase == Phase.Appeler) Passer(Phase.RangerTelephone);
        }

        // L'appel : la tête vers ce qu'il regarde (bornée), puis la main à l'oreille droite.
        void PoserAppel()
        {
            var avant = OrientationPnj.Avant(animator, transform);
            if (tete && regardeAppel)
            {
                var vers = Vector3.ProjectOnPlane(regardeAppel.position + Vector3.up * 1.4f - tete.position, Vector3.up);
                if (vers.sqrMagnitude > 0.0001f)
                {
                    float lacet = Mathf.Clamp(Vector3.SignedAngle(avant, vers, Vector3.up), -angleTeteAppel, angleTeteAppel) * Mathf.Max(poids, 0.5f);
                    tete.rotation = Quaternion.AngleAxis(lacet, Vector3.up) * tete.rotation;
                }
            }
            var droiteCorps = Vector3.Cross(Vector3.up, avant);
            var oreille = tete.position + droiteCorps * 0.11f + Vector3.up * 0.01f;
            var pole = Quaternion.LookRotation(avant) * new Vector3(0.8f, -0.6f, 0.1f);
            PoserBras(epaule, coude, main, oreille, pole, poids);
            // le téléphone contre la joue : il suit la main, tourné vers la tête
            if (telephone) telephone.rotation = Quaternion.LookRotation(-droiteCorps, Vector3.up);
        }

        static float Douceur(float t) => t * t * (3f - 2f * t);

        // Après l'animation : le buste se penche un peu, le bras va au point de main (qui suit l'objet quand il s'ouvre).
        void LateUpdate()
        {
            if (Appel) { if (main && tete) PoserAppel(); }
            else if (poids > 0.001f && !ObjetPerdu && main) PoserOuvrir();
        }

        void PoserOuvrir()
        {
            var point = phase == Phase.Relacher ? dernierPoint : objet.PointDeMain(depuis);
            dernierPoint = point;
            var avant = OrientationPnj.Avant(animator, transform);
            if (buste && penche > 0f)
            {
                var axe = Vector3.Cross(Vector3.up, avant);   // vers la droite du corps : pencher en avant
                buste.rotation = Quaternion.AngleAxis(penche * poids, axe) * buste.rotation;
            }
            var repere = Quaternion.LookRotation(avant);
            var pole = repere * new Vector3(directionCoude.x * (droite ? 1f : -1f), directionCoude.y, directionCoude.z);
            PoserBras(epaule, coude, main, point, pole, poids);
        }

        // Deux segments : le coude à l'intersection des deux sphères (longueurs du bras), dans le plan du pôle ; chaque os tourné au plus
        // court vers sa nouvelle direction. Le poids rapproche la cible de la pose animée.
        public static void PoserBras(Transform haut, Transform bas, Transform main, Vector3 cible, Vector3 pole, float poids)
        {
            if (!haut || !bas || !main) return;
            Vector3 voulu = Vector3.Lerp(main.position, cible, poids);
            Vector3 epaule = haut.position;
            float a = (bas.position - epaule).magnitude, b = (main.position - bas.position).magnitude;
            Vector3 vers = voulu - epaule;
            float c = Mathf.Clamp(vers.magnitude, 0.01f, (a + b) * 0.999f);
            Vector3 e = vers.normalized;
            float x = (a * a - b * b + c * c) / (2f * c);
            float h = Mathf.Sqrt(Mathf.Max(a * a - x * x, 0f));
            Vector3 n = (pole - e * Vector3.Dot(pole, e)).normalized;
            Vector3 coude = epaule + e * x + n * h;
            haut.rotation = Quaternion.FromToRotation(bas.position - epaule, coude - epaule) * haut.rotation;
            bas.rotation = Quaternion.FromToRotation(main.position - bas.position, epaule + e * c - bas.position) * bas.rotation;
        }
    }
}
