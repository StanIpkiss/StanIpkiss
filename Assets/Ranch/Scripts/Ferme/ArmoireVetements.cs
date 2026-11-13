using UnityEngine;

namespace Ranch
{
    // L'ARMOIRE À VÊTEMENTS du joueur (2026-11-11, Benjamin : « toutes les tenues achetées, récupérées, gagnées seront visibles dans une
    // armoire, et dans cette armoire il pourra s'habiller »). [E] : la garde-robe s'ouvre comme la cabine d'essayage (son personnage
    // devant l'armoire, caméra autour, onglets Chapeau, Haut, Pantalon, Chaussures, Lunettes, couleurs), mais seulement avec les
    // vêtements qu'il POSSÈDE (GardeRobe), sans prix ; ce qu'il choisit est sa tenue en partant (sauvegardée).
    // Prefab Prefabs/Ferme/ArmoireVetements (meuble provisoire : Benjamin fera le modèle) ; à poser dans la maison, son devant (+Z) vers la pièce.
    public class ArmoireVetements : MonoBehaviour, IInteractif
    {
        [Tooltip("Le catalogue des pièces (CataloguePiecesPnj) : rempli tout seul dans l'éditeur.")]
        [SerializeField] CataloguePiecesPnj catalogue;

        public string Decrire(Mains mains, out bool peutAgir)
        {
            peutAgir = catalogue && catalogue.prefabPersonnage;
            return "S'habiller";   // pas affiché (aucun texte d'aide) : le viseur s'entoure
        }

        public void Interagir(Mains mains)
        {
            if (catalogue) CabineEssayage.OuvrirArmoire(mains, transform, catalogue);
        }

#if UNITY_EDITOR
        void OnValidate()
        {
            if (!catalogue) catalogue = UnityEditor.AssetDatabase.LoadAssetAtPath<CataloguePiecesPnj>("Assets/_Sandbox/VieDesPnj/CataloguePiecesPnj.asset");
        }
#endif
    }
}
