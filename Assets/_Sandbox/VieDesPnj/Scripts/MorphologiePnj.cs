using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // La morphologie d'un PNJ.
    //  - Corps : formes faites dans Blender sur CHAQUE pièce (Personnages/Scripts/morphologies_pnj.py) : Mince, Fort, Large, Etroit,
    //    Muscle. La même forme est poussée sur toutes les pièces portées : les habits restent ajustés entre eux.
    //  - Taille : échelle du modèle entre tailleMin et tailleMax (les pieds restent au sol). Ce n'est pas une forme : elle change la
    //    longueur des os.
    //  - Tête : un peu plus petite ou plus grosse.
    // Les valeurs tirées sont dans l'inspecteur : on peut les bouger en Play pour juger l'effet.
    public class MorphologiePnj : MonoBehaviour
    {
        [SerializeField] Transform modele;

        [Header("Taille (1 = 1,79 m, le modèle du pack)")]
        [SerializeField] float tailleMin = 0.93f;
        [SerializeField] float tailleMax = 1.07f;

        [Header("Tirage du corps")]
        [Tooltip("Corpulence de -1 (mince) à 1 (fort) ; tirée comme la moyenne de deux tirages : les extrêmes sont rares.")]
        [SerializeField] Vector2 corpulence = new Vector2(-1f, 1f);
        [Tooltip("Carrure de -1 (étroit) à 1 (large).")]
        [SerializeField] Vector2 carrure = new Vector2(-1f, 1f);
        [SerializeField, Range(0f, 1f)] float chanceMuscle = 0.25f;
        [Tooltip("Un musclé a les épaules un peu plus larges.")]
        [SerializeField] float carrureDuMuscle = 0.3f;
        [SerializeField] Vector2 tete = new Vector2(0.97f, 1.03f);

        [Header("Bras écartés (après l'animation)")]
        [Tooltip("Degrés d'écart des bras pour un PNJ tout à fait « Fort » (le ventre ne touche plus les avant-bras).")]
        [SerializeField] float ecartBrasFort = 8f;
        [Tooltip("Degrés d'écart des bras pour un PNJ tout à fait « Muscle » (gros bras).")]
        [SerializeField] float ecartBrasMuscle = 5f;

        [Header("Tiré pour ce PNJ (modifiable en Play)")]
        [SerializeField] float tailleTiree = 1f;
        [SerializeField, Range(-1f, 1f)] float corpulenceTiree;
        [SerializeField, Range(-1f, 1f)] float carrureTiree;
        [SerializeField, Range(0f, 1f)] float muscleTire;
        [SerializeField] float teteTiree = 1f;

        Transform osTete;
        Vector3 echelleTete = Vector3.one, echelleModele = Vector3.one;
        bool pret;
        readonly List<SkinnedMeshRenderer> pieces = new List<SkinnedMeshRenderer>();

        public void Tirer(System.Random hasard)
        {
            tailleTiree = Mathf.Lerp(tailleMin, tailleMax, (float)hasard.NextDouble());
            corpulenceTiree = Mathf.Lerp(corpulence.x, corpulence.y, (float)((hasard.NextDouble() + hasard.NextDouble()) * 0.5));
            carrureTiree = Mathf.Lerp(carrure.x, carrure.y, (float)((hasard.NextDouble() + hasard.NextDouble()) * 0.5));
            muscleTire = hasard.NextDouble() < chanceMuscle ? Mathf.Lerp(0.4f, 1f, (float)hasard.NextDouble()) : 0f;
            if (muscleTire > 0f) carrureTiree = Mathf.Clamp(carrureTiree + carrureDuMuscle * muscleTire, -1f, 1f);
            teteTiree = Mathf.Lerp(tete.x, tete.y, (float)hasard.NextDouble());
            pieces.Clear();   // relues à la prochaine image (les pièces viennent d'être changées)
        }

        // La morphologie d'une fiche (personnage créé à la main), sans hasard.
        public void Imposer(float taille, float corpulence, float carrure, float muscle, float tete)
        {
            tailleTiree = taille;
            corpulenceTiree = Mathf.Clamp(corpulence, -1f, 1f);
            carrureTiree = Mathf.Clamp(carrure, -1f, 1f);
            muscleTire = Mathf.Clamp01(muscle);
            teteTiree = tete;
            pieces.Clear();
        }

        void Preparer()
        {
            pret = true;
            if (!modele)
            {
                var animator = GetComponentInChildren<Animator>();
                if (animator) modele = animator.transform;
            }
            if (!modele) return;
            echelleModele = modele.localScale;
            foreach (var t in modele.GetComponentsInChildren<Transform>(true))
            {
                switch (t.name)
                {
                    case "head": osTete = t; echelleTete = t.localScale; break;
                    case "upperarm_l": brasG = t; break;
                    case "upperarm_r": brasD = t; break;
                    case "hand_l": mainG = t; break;
                    case "hand_r": mainD = t; break;
                    case "spine_03": colonne = t; break;
                }
            }
        }

        Transform brasG, brasD, mainG, mainD, colonne;

        // Écarte le bras du corps de « angle » degrés, autour de l'axe avant du PNJ : on garde le sens qui éloigne la main de la colonne.
        void Ecarter(Transform bras, Transform main, float angle)
        {
            if (!bras || !main || !colonne || angle <= 0f) return;
            Vector3 axe = transform.forward, cote = transform.right;
            Vector3 pivot = bras.position, versMain = main.position - pivot;
            var plus = Quaternion.AngleAxis(angle, axe);
            var moins = Quaternion.AngleAxis(-angle, axe);
            float dPlus = Mathf.Abs(Vector3.Dot(pivot + plus * versMain - colonne.position, cote));
            float dMoins = Mathf.Abs(Vector3.Dot(pivot + moins * versMain - colonne.position, cote));
            bras.rotation = (dPlus >= dMoins ? plus : moins) * bras.rotation;
        }

        void LateUpdate()
        {
            if (!pret) Preparer();
            if (!modele) return;
            modele.localScale = echelleModele * tailleTiree;
            if (osTete) osTete.localScale = echelleTete * teteTiree;
            // un ventre fort ou de gros bras écartent les bras (2026-11-09 : l'avant-bras rentrait dans le ventre « Fort »)
            float ecart = ecartBrasFort * Mathf.Max(0f, corpulenceTiree) + ecartBrasMuscle * muscleTire;
            Ecarter(brasG, mainG, ecart);
            Ecarter(brasD, mainD, ecart);

            if (pieces.Count == 0) modele.GetComponentsInChildren(false, pieces);
            float fort = Mathf.Max(0f, corpulenceTiree) * 100f, mince = Mathf.Max(0f, -corpulenceTiree) * 100f;
            float large = Mathf.Max(0f, carrureTiree) * 100f, etroit = Mathf.Max(0f, -carrureTiree) * 100f;
            float muscle = muscleTire * 100f;
            foreach (var piece in pieces)
            {
                if (!piece) continue;
                var maillage = piece.sharedMesh;
                if (!maillage || maillage.blendShapeCount == 0) continue;
                Pousser(piece, maillage, "Fort", fort);
                Pousser(piece, maillage, "Mince", mince);
                Pousser(piece, maillage, "Large", large);
                Pousser(piece, maillage, "Etroit", etroit);
                Pousser(piece, maillage, "Muscle", muscle);
            }
        }

        // Le nom exact, ou « ….Fort » si l'import FBX a préfixé le nom de la forme.
        static void Pousser(SkinnedMeshRenderer piece, Mesh maillage, string forme, float poids)
        {
            int i = maillage.GetBlendShapeIndex(forme);
            if (i < 0)
                for (int j = 0; j < maillage.blendShapeCount; j++)
                    if (maillage.GetBlendShapeName(j).EndsWith("." + forme)) { i = j; break; }
            if (i >= 0) piece.SetBlendShapeWeight(i, poids);
        }
    }
}
