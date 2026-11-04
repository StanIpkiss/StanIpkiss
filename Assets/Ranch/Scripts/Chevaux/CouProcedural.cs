using UnityEngine;

namespace Ranch
{
    // Le cheval qui mange à toute hauteur (2026-10-28, animation procédurale, Docs/Procedural.md ; Benjamin : « juste, il faut que ça soit à la bonne
    // hauteur » ; « attention aux déformations, il peut reculer et garder une bonne forme »). Trois étages :
    //  1. le contrôleur mélange les deux clips entiers (idle_eating, la tête au sol ; idle_main, la tête haute) selon la hauteur du repas
    //     (`ChevalAnimation.HauteurRepasVoulue`) : dos, cou et pattes bougent ensemble comme dans les clips, les sabots restent posés ;
    //  2. le cou (neck_1 → neck_2 → head, ChaineProcedurale) amène le bout du museau sur le repas, dans ses limites naturelles (les derniers
    //     centimètres), au rythme du clip (`ChevalAnimation.PhaseTeteEnBas`) ;
    //  3. ce qui manque, le cheval le rattrape en se plaçant (`PorteePour` : où se tenir pour cette hauteur ; Cheval.AuMeuble).
    // Tourne après l'Animator (ordre -50 : avant le regard et la crinière).
    [DefaultExecutionOrder(-50)]
    public class CouProcedural : MonoBehaviour
    {
        [Tooltip("Vitesse (par seconde) à laquelle le cou prend la pose voulue, et la quitte.")]
        [SerializeField, Min(0.1f)] float vitesseFondu = 3f;
        [Tooltip("Où se tenir pour manger : là où sa bouche tombe naturellement avec le mélange des clips (sans tirer sur le cou) : distance (m, devant son " +
                 "centre) tête au sol, et ce qu'elle gagne au mélange 1 (tête haute). Point de départ mesuré au banc (CouProceduralPortee : 1,12 au sol, 1,58 au " +
                 "mélange 0,46) ; le cheval l'affine ensuite lui-même en mangeant (où tombe vraiment sa bouche).")]
        [SerializeField] float porteeAuSol = 1.12f, porteeParMelange = 0.9f;
        [Tooltip("Le bout du museau dans le repère de l'os « head ». Zéro : trouvé tout seul dans le maillage du corps (au démarrage).")]
        [SerializeField] Vector3 boucheDansTete;
        [SerializeField] ChaineProcedurale chaine = new ChaineProcedurale { angleMax = new[] { 20f, 25f, 25f }, part = new[] { 0.6f, 0.8f, 0.6f } };

        Cheval cheval;
        ChevalAnimation animationCheval;
        Transform tete;
        float poids;
        // Hauteur de la bouche (repère du cheval) tête au sol (idle_eating) et tête haute (idle_main) : relevées sur lui ; de quoi choisir le mélange.
        float boucheAuSol = 0.13f, boucheHaute = 1.73f;
        Vector3 derniereCible;

        public bool Pret => chaine.Liee;
        public float Poids => poids;
        // Le bout du museau, là où il est à cette image (après ce script).
        public Vector3 Bouche => chaine.Liee ? chaine.Bout : transform.position;
        // Où en est le clip (0 tête haute, 1 tête en bas), à la dernière image.
        public float Phase { get; private set; }
        // Ce qui manque pour que la bouche atteigne le repas, dans le repère du cheval (z : devant ; négatif : trop près, il doit reculer).
        public Vector3 ResteLocal { get; private set; }
        public float EcartRestant => ResteLocal.magnitude;
        public float Deformation => chaine.Deformation;
        // La bouche avant le calcul du cou (le mélange des clips seul), dans le repère du cheval : là où son geste tombe naturellement.
        public Vector3 BoucheBaseLocale { get; private set; }
        public string HauteursPoses => $"bouche tête au sol {boucheAuSol:F2} m, tête haute {boucheHaute:F2} m";

        // Pour les essais : un point à atteindre imposé (null : celui du cheval).
        public Vector3? CibleForcee { get; set; }

        // Où se tenir pour manger à cette hauteur (m au-dessus de ses pieds) : la distance devant son centre où sa bouche tombe naturellement (le mélange
        // des clips pour cette hauteur), corrigée de ce qu'il a vu en mangeant. (Avant : une formule « au mieux pour le calcul », 1,85 m : sa bouche, qui
        // tombait à 1,6 m, restait sur la rambarde, le cou à sa limite, Benjamin, 2026-10-28.)
        public float PorteePour(float hauteur) => porteeAuSol + porteeParMelange * MelangePour(hauteur) + correctionPortee;
        float correctionPortee;

        // Le mélange des clips (0 : tête au sol, 1 : tête haute) qui met la bouche à cette hauteur.
        float MelangePour(float hauteur) => Mathf.Clamp01((hauteur - boucheAuSol) / Mathf.Max(0.05f, boucheHaute - boucheAuSol));

        void Start()
        {
            cheval = GetComponent<Cheval>();
            animationCheval = GetComponent<ChevalAnimation>();
            Transform n1 = null, n2 = null;
            foreach (var t in GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "neck_1") n1 = t;
                else if (t.name == "neck_2") n2 = t;
                else if (t.name == "head") tete = t;
            }
            if (!n1 || !n2 || !tete)
            {
                Debug.LogWarning("Ranch : CouProcedural : os du cou introuvables (neck_1, neck_2, head) : pas de cou procédural.", this);
                enabled = false;
                return;
            }
            if (boucheDansTete == Vector3.zero) boucheDansTete = TrouverBouche();
            // Le cou seul : pas le dos (les pattes avant pendent de spine_4 : plier le dos levait les pattes avant, Benjamin, 2026-10-28).
            chaine.Lier(new[] { n1, n2, tete }, boucheDansTete);
        }

        // Le bout du museau : parmi les sommets du corps portés par l'os « head », ceux qui vont le plus loin vers le museau (la direction moyenne de la
        // tête depuis l'os), en pose de liaison.
        Vector3 TrouverBouche()
        {
            SkinnedMeshRenderer corps = null;
            foreach (var r in GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (r.name == "Corps") corps = r;
            var maillage = corps ? corps.sharedMesh : null;
            int indice = corps ? System.Array.IndexOf(corps.bones, tete) : -1;
            if (!maillage || !maillage.isReadable || indice < 0) return Vector3.forward * 0.5f;
            var sommets = maillage.vertices;
            var poidsOs = maillage.boneWeights;
            var liaison = maillage.bindposes[indice];
            var locaux = new System.Collections.Generic.List<Vector3>();
            for (int i = 0; i < sommets.Length && i < poidsOs.Length; i++)
            {
                var w = poidsOs[i];
                float p = (w.boneIndex0 == indice ? w.weight0 : 0f) + (w.boneIndex1 == indice ? w.weight1 : 0f)
                        + (w.boneIndex2 == indice ? w.weight2 : 0f) + (w.boneIndex3 == indice ? w.weight3 : 0f);
                if (p >= 0.9f) locaux.Add(liaison.MultiplyPoint3x4(sommets[i]));
            }
            if (locaux.Count == 0) return Vector3.forward * 0.5f;
            Vector3 centre = Vector3.zero;
            foreach (var l in locaux) centre += l;
            Vector3 axe = (centre / locaux.Count).normalized;
            locaux.Sort((a, b) => Vector3.Dot(b, axe).CompareTo(Vector3.Dot(a, axe)));
            Vector3 bout = Vector3.zero;
            int n = Mathf.Min(8, locaux.Count);
            for (int i = 0; i < n; i++) bout += locaux[i];
            return bout / n;
        }

        // Pour le voir travailler (vue Scène, cheval sélectionné, en Play) : les os du cou (vert : pose des clips ; rouge : à sa limite), le bout du
        // museau (blanc) et le repas visé (jaune).
        void OnDrawGizmosSelected()
        {
            if (!Application.isPlaying || !chaine.Liee || poids <= 0f) return;
            Gizmos.color = Color.Lerp(Color.green, Color.red, chaine.Deformation);
            var lesOs = chaine.Os;
            for (int i = 0; i < lesOs.Length - 1; i++) Gizmos.DrawLine(lesOs[i].position, lesOs[i + 1].position);
            Gizmos.DrawLine(lesOs[lesOs.Length - 1].position, Bouche);
            foreach (var o in lesOs) Gizmos.DrawSphere(o.position, 0.04f);
            Gizmos.color = Color.white;
            Gizmos.DrawSphere(Bouche, 0.05f);
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(derniereCible, 0.08f);
        }

        void LateUpdate()
        {
            if (!chaine.Liee || !cheval || !animationCheval) return;
            float dt = Time.deltaTime;
            bool repas = cheval.PointRepas(out Vector3 cible);
            if (CibleForcee is Vector3 forcee) { cible = forcee; repas = true; }
            poids = Mathf.MoveTowards(poids, repas ? 1f : 0f, vitesseFondu * dt);
            Phase = animationCheval.PhaseTeteEnBas;

            // Les hauteurs de bouche des deux clips, relevées sur lui : tête haute au repos (immobile), tête au sol en broutant au sol.
            float hauteurBouche = transform.InverseTransformPoint(Bouche).y;
            if (poids <= 0f && animationCheval.EnRepos && Mathf.Abs(cheval.Vitesse) < 0.1f) boucheHaute = Mathf.Lerp(boucheHaute, hauteurBouche, 0.02f);

            if (poids <= 0f)
            {
                animationCheval.HauteurRepasVoulue = 0f;
                ResteLocal = Vector3.zero;
                return;
            }
            if (!repas) cible = derniereCible;   // il relève la tête : la pose s'efface vers le dernier point
            derniereCible = cible;

            // 1. le mélange des clips pour cette hauteur ; 2. le cou fait le reste, au rythme du clip, dans ses limites.
            float hauteurCible = transform.InverseTransformPoint(cible).y;
            animationCheval.HauteurRepasVoulue = MelangePour(hauteurCible);
            float tirage = Phase * poids;
            Vector3 bouche = Bouche;
            if (Phase > 0.99f && animationCheval.HauteurRepasVoulue < 0.02f) boucheAuSol = Mathf.Lerp(boucheAuSol, hauteurBouche, 0.02f);
            chaine.Resoudre(Vector3.Lerp(bouche, cible, tirage));
            BoucheBaseLocale = transform.InverseTransformPoint(chaine.BoutBase);
            // Tête en bas, le mélange des clips suivi : où tombe vraiment sa bouche sans le cou ; la distance où se tenir s'y ajuste peu à peu.
            if (Phase > 0.95f && poids > 0.95f && Mathf.Abs(animationCheval.HauteurRepasLissee - animationCheval.HauteurRepasVoulue) < 0.02f)
            {
                float prevue = porteeAuSol + porteeParMelange * animationCheval.HauteurRepasVoulue;
                correctionPortee = Mathf.Clamp(Mathf.Lerp(correctionPortee, BoucheBaseLocale.z - prevue, 0.02f), -0.4f, 0.4f);
            }
            ResteLocal = transform.InverseTransformVector(cible - Bouche);
        }
    }
}
