using UnityEngine;

namespace Ranch
{
    // LA PLANCHETTE DE L'EMPLOYÉ (2026-12-23, Benjamin : « il faudrait qu'il ait une petite pancarte dans la main, c'est fictif, on s'en fiche qu'il n'y a rien
    // d'écrit ; et il compte tout ») : dans sa main gauche, devant lui ; à chaque bête comptée, sa main droite y fait un trait. Il ouvre un portillon : le bras se
    // libère, elle reste dans la main. Les bras : GestePnj.PoserBras, après l'animation. PROVISOIRE : trois pavés créés au lancement, le vrai modèle plus tard.
    [DefaultExecutionOrder(910)]
    public class PlanchettePnj : MonoBehaviour
    {
        [Tooltip("Où est la main qui la tient : devant lui, au-dessus de son bassin, et vers sa gauche (m).")]
        [SerializeField] float devant = 0.3f, hauteur = 0.2f, gauche = 0.12f;
        [Tooltip("Le milieu de la planchette depuis la main : vers sa droite, vers le haut, devant (m).")]
        [SerializeField] Vector3 prise = new Vector3(0.1f, 0.05f, 0.06f);
        [Tooltip("De combien elle est couchée (degrés ; 0 : debout, 90 : à plat).")]
        [SerializeField, Range(0f, 90f)] float couchee = 50f;
        [Tooltip("Le temps du trait à chaque bête comptée (s).")]
        [SerializeField, Min(0.1f)] float secondesTrait = 0.7f;

        Animator animator;
        GestePnj geste;
        Transform planchette, bassin, epauleG, coudeG, mainG, epauleD, coudeD, mainD;
        float poids, poidsTrait, finTrait;

        public static PlanchettePnj Donner(Transform pnj)
        {
            var racine = CorpsPnj.De(pnj).transform;
            var p = racine.GetComponent<PlanchettePnj>();
            return p ? p : racine.gameObject.AddComponent<PlanchettePnj>();
        }

        // Une bête de plus : un trait.
        public void Compter()
        {
            finTrait = Mathf.Max(finTrait, Time.time) + secondesTrait;   // (deux bêtes à la fois : deux traits, l'un après l'autre)
            // (les yeux sur la feuille, le temps du trait)
            if (!regard) regard = GetComponentInChildren<RegardConversation>();
            if (regard && planchette) regard.Fixer(planchette, Vector3.zero, finTrait - Time.time, true);
        }
        RegardConversation regard;

        bool Os()
        {
            if (animator && mainG) return true;
            animator = GetComponentInChildren<Animator>();
            if (!animator || !animator.isHuman) return false;
            bassin = animator.GetBoneTransform(HumanBodyBones.Hips);
            epauleG = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            coudeG = animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            mainG = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            epauleD = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            coudeD = animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
            mainD = animator.GetBoneTransform(HumanBodyBones.RightHand);
            if (!mainG || !mainD || !bassin) return false;
            Creer();
            return true;
        }

        // Dans la main (l'os) : sa taille ne dépend pas de l'échelle du squelette.
        void Creer()
        {
            if (planchette) Destroy(planchette.gameObject);
            planchette = new GameObject("Planchette").transform;
            planchette.SetParent(mainG, false);
            var e = mainG.lossyScale;
            planchette.localScale = new Vector3(1f / Mathf.Max(0.0001f, Mathf.Abs(e.x)), 1f / Mathf.Max(0.0001f, Mathf.Abs(e.y)), 1f / Mathf.Max(0.0001f, Mathf.Abs(e.z)));
            Pave("Planche", Vector3.zero, new Vector3(0.23f, 0.32f, 0.012f), new Color(0.42f, 0.27f, 0.15f));
            Pave("Feuille", new Vector3(0f, -0.012f, 0.008f), new Vector3(0.2f, 0.27f, 0.004f), new Color(0.93f, 0.91f, 0.84f));
            Pave("Pince", new Vector3(0f, 0.145f, 0.012f), new Vector3(0.1f, 0.03f, 0.018f), new Color(0.55f, 0.56f, 0.58f));
        }

        void Pave(string nom, Vector3 p, Vector3 taille, Color couleur)
        {
            var o = GameObject.CreatePrimitive(PrimitiveType.Cube);
            o.name = nom;
            DestroyImmediate(o.GetComponent<Collider>());
            o.transform.SetParent(planchette, false);
            o.transform.localPosition = p;
            o.transform.localScale = taille;
            o.GetComponent<Renderer>().material.color = couleur;
        }

        void LateUpdate()
        {
            if (!Os()) return;
            if (!geste) geste = GetComponentInChildren<GestePnj>();
            bool libre = !(geste && geste.EnCours);   // (sa main ouvre quelque chose)
            poids = Mathf.MoveTowards(poids, libre ? 1f : 0f, Time.deltaTime / 0.3f);
            poidsTrait = Mathf.MoveTowards(poidsTrait, libre && Time.time < finTrait && !DialoguePnj.Parle(transform) ? 1f : 0f, Time.deltaTime / 0.2f);
            if (poids <= 0f) return;   // (elle suit la main, comme elle y était)
            Vector3 avant = DeuxMainsPnj.Avant(transform, animator), droite = Vector3.Cross(Vector3.up, avant);
            Vector3 cible = transform.position + avant * devant - droite * gauche;
            cible.y = bassin.position.y + hauteur;
            float p = Mathf.SmoothStep(0f, 1f, poids);
            GestePnj.PoserBras(epauleG, coudeG, mainG, cible, Vector3.down - droite * 0.6f, p);
            // la feuille vers son visage
            var pose = Quaternion.LookRotation(-avant, Vector3.up) * Quaternion.Euler(-couchee, 0f, 0f);
            planchette.position = Vector3.Lerp(planchette.position, mainG.position + droite * prise.x + Vector3.up * prise.y + avant * prise.z, p);
            planchette.rotation = Quaternion.Slerp(planchette.rotation, pose, p);
            if (poidsTrait <= 0f) return;
            // la main droite va et vient sur la feuille
            Vector3 trait = planchette.position - avant * 0.06f + Vector3.up * 0.06f + droite * (0.03f + 0.025f * Mathf.Sin(Time.time * 14f));
            GestePnj.PoserBras(epauleD, coudeD, mainD, trait, Vector3.down + droite * 0.6f, Mathf.SmoothStep(0f, 1f, poidsTrait));
        }

        void OnDestroy()
        {
            if (planchette) Destroy(planchette.gameObject);
        }
    }
}
