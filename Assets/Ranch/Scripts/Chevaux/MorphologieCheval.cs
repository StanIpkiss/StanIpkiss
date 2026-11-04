using UnityEngine;

namespace Ranch
{
    // La morphologie du cheval (2026-11-02, voir Docs/Chevaux.md « Morphologies ») : le modèle de base est l'Équilibré ; « Athletique » et
    // « Robuste » sont des blend shapes (shape keys de Blender, Horses/Scripts/morpho_shapekeys.py) sur tous ses maillages posés sur la peau
    // (corps, crinière, queue, pelage et son LOD). Ce composant leur donne à tous le même poids. Les curseurs se bougent aussi en jeu (essai).
    // Pas encore branché sur les stats ni sur l'entraînement : c'est un réglage à la main.
    public class MorphologieCheval : MonoBehaviour
    {
        [Tooltip("0 : Équilibré ; 1 : Athlétique complet (ventre levretté, cou et pattes fins, tronc étroit).")]
        [SerializeField, Range(0f, 1f)] float athletique;
        [Tooltip("0 : Équilibré ; 1 : Robuste complet (cou, poitrail, tronc, croupe et pattes épais, ventre plus bas).")]
        [SerializeField, Range(0f, 1f)] float robuste;

        public const string Athletique = "Athletique", Robuste = "Robuste";

        public float PoidsAthletique => athletique;
        public float PoidsRobuste => robuste;

        public void Regler(float athletique, float robuste)
        {
            this.athletique = Mathf.Clamp01(athletique);
            this.robuste = Mathf.Clamp01(robuste);
        }

        // Les blend shapes de chaque maillage : (rendu, indice, true = Athletique / false = Robuste), trouvées une fois.
        readonly System.Collections.Generic.List<(SkinnedMeshRenderer rendu, int indice, bool athletique)> formes =
            new System.Collections.Generic.List<(SkinnedMeshRenderer, int, bool)>();

        void Awake()
        {
            foreach (var rendu in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var maillage = rendu.sharedMesh;
                if (!maillage) continue;
                for (int f = 0; f < maillage.blendShapeCount; f++)
                {
                    // Le nom peut arriver préfixé par le maillage (« Corps.Athletique ») selon l'import.
                    string nom = maillage.GetBlendShapeName(f);
                    if (nom.EndsWith(Athletique)) formes.Add((rendu, f, true));
                    else if (nom.EndsWith(Robuste)) formes.Add((rendu, f, false));
                }
            }
        }

        // À chaque image, après l'Animator : ses clips remettaient les poids à 0 (mesuré le 2026-11-02 : poids 0 au bout d'une seconde alors
        // qu'ils avaient été posés au Start). Bouger un curseur en jeu change donc le cheval tout de suite.
        void LateUpdate() => Appliquer();

        void Appliquer()
        {
            foreach (var (rendu, indice, estAthletique) in formes)
                if (rendu) rendu.SetBlendShapeWeight(indice, (estAthletique ? athletique : robuste) * 100f);
        }
    }
}
