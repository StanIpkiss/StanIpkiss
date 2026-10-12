using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // La barrière du poulailler (prefab Poulailler/BarrierePoulailler, créé une fois, jamais écrasé) : un battant
    // de bois et de grillage qui ferme l'entrée de l'enclos (même script Barriere que les pâturages). Fermée au
    // départ. Elle prend les matériaux existants sans changer leurs couleurs.
    // Pour les poulaillers d'avant : Migrations/AjoutBarrieresPoulaillers.
    public static partial class ConstructeurScene
    {
        const string PrefabBarrierePoulailler = "BarrierePoulailler";
        // La largeur de l'entrée du poulailler (l'ouverture laissée dans le grillage, côté sud).
        const float LargeurEntreePoulailler = 1f;

        static GameObject PrefabBarriereDuPoulailler() =>
            PrefabModele(PrefabBarrierePoulailler, ConstruireModeleBarrierePoulailler, DossierPoulailler);

        // Pivot sur les gonds ; le battant s'étend vers -Z local sur la largeur de l'entrée.
        static Transform ConstruireModeleBarrierePoulailler()
        {
            const float largeur = LargeurEntreePoulailler, hauteur = 1f;
            var bois = MateriauExistant("BoisSombre", new Color(0.33f, 0.21f, 0.12f));
            var grillage = MateriauExistant("Metal", new Color(0.55f, 0.57f, 0.6f));
            var racine = new GameObject(PrefabBarrierePoulailler);
            var t = racine.transform;
            var battant = Vide("Battant", t, Vector3.zero);
            foreach (var y in new[] { 0.08f, hauteur - 0.05f })
                Bloc(PrimitiveType.Cube, "Traverse", battant, new Vector3(0f, y, -largeur / 2f), new Vector3(0.05f, 0.05f, largeur), bois, false);
            foreach (var z in new[] { -0.03f, -largeur + 0.03f })
                Bloc(PrimitiveType.Cube, "Montant", battant, new Vector3(0f, hauteur / 2f, z), new Vector3(0.05f, hauteur, 0.05f), bois, false);
            for (int i = 1; i <= 5; i++)
                Bloc(PrimitiveType.Cube, "Fil", battant, new Vector3(0f, hauteur / 2f, -largeur * i / 6f), new Vector3(0.012f, hauteur - 0.1f, 0.012f), grillage, false);
            // Un seul collider plein sur tout le battant : fermé, ni les poules ni le joueur ne passent entre les fils.
            var mur = battant.gameObject.AddComponent<BoxCollider>();
            mur.center = new Vector3(0f, hauteur / 2f, -largeur / 2f);
            mur.size = new Vector3(0.06f, hauteur, largeur);

            var barriere = racine.AddComponent<Barriere>();
            Lier(barriere, "battant", battant);
            Regler(barriere, "largeur", p => p.floatValue = largeur);
            return t;
        }

        // La barrière à l'entrée du poulailler (au sud), sur un emplacement du poulailler à sa place exacte :
        // les gonds au bout est de l'entrée, le battant vers l'ouest.
        static void AjouterBarrierePoulailler(Transform poulailler, Vector2 taille, GameObject modele)
        {
            var emplacement = Vide("EmplacementBarriere", poulailler, new Vector3(LargeurEntreePoulailler / 2f, 0f, -taille.y / 2f));
            emplacement.localRotation = Quaternion.LookRotation(Vector3.right);
            var barriere = (GameObject)PrefabUtility.InstantiatePrefab(modele, emplacement);
            barriere.name = PrefabBarrierePoulailler;
        }
    }
}
