using TMPro;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // CE QUE PLUSIEURS SCÈNES D'ESSAI PARTAGENT (2026-12-22, sorti des essais supprimés de la boucherie et de la vente des bêtes) : le local d'un
    // commerce (négociation, supermarché, abattoir) et le van remis à jour avant une scène.
    public static partial class ConstructeurScene
    {
        // Le local de la boucherie : 10 × 9 m, la façade côté rue (vers -Z) avec sa porte, l'enseigne au-dessus ; dedans, le comptoir, la
        // caisse dessus et la place du boucher derrière. Blockout (les vrais bâtiments viendront avec les assets).
        static Transform ConstruireLocalBoucherie(Materiaux m, Vector3 position, out Transform caisse, out Transform poste, string nom = "Boucherie", float L = 10f, float P = 9f)
        {
            var racine = new GameObject(nom).transform;
            racine.position = position;
            var mur = m.murMaison ? m.murMaison : m.boisPeint;
            var toit = m.toitGrange ? m.toitGrange : m.boisSombre;
            const float H = 4.2f, E = 0.25f, porte = 2.2f, hautPorte = 2.6f;
            float cote = (L - porte) / 2f;
            Bloc(PrimitiveType.Cube, "Mur du fond", racine, new Vector3(0f, H / 2f, P), new Vector3(L, H, E), mur);
            Bloc(PrimitiveType.Cube, "Mur gauche", racine, new Vector3(-L / 2f, H / 2f, P / 2f), new Vector3(E, H, P), mur);
            Bloc(PrimitiveType.Cube, "Mur droit", racine, new Vector3(L / 2f, H / 2f, P / 2f), new Vector3(E, H, P), mur);
            Bloc(PrimitiveType.Cube, "Façade gauche", racine, new Vector3(-(porte + cote) / 2f, H / 2f, 0f), new Vector3(cote, H, E), mur);
            Bloc(PrimitiveType.Cube, "Façade droite", racine, new Vector3((porte + cote) / 2f, H / 2f, 0f), new Vector3(cote, H, E), mur);
            Bloc(PrimitiveType.Cube, "Au-dessus de la porte", racine, new Vector3(0f, (H + hautPorte) / 2f, 0f), new Vector3(porte, H - hautPorte, E), mur);
            Bloc(PrimitiveType.Cube, "Toit", racine, new Vector3(0f, H + 0.15f, P / 2f), new Vector3(L + 0.6f, 0.3f, P + 0.6f), toit);
            Bloc(PrimitiveType.Cube, "Sol", racine, new Vector3(0f, 0.06f, P / 2f), new Vector3(L, 0.12f, P), m.roche ? m.roche : mur);

            // l'enseigne : un bandeau sombre au-dessus de la porte, le nom en lettres claires (côté rue)
            Bloc(PrimitiveType.Cube, "Enseigne", racine, new Vector3(0f, H - 0.55f, -0.2f), new Vector3(5.6f, 0.8f, 0.12f), m.boisSombre);
            var texte = new GameObject("Nom").AddComponent<TextMeshPro>();
            texte.transform.SetParent(racine, false);
            texte.transform.localPosition = new Vector3(0f, H - 0.55f, -0.28f);
            texte.text = nom.ToUpperInvariant();
            texte.font = StyleRanch.Titre ? StyleRanch.Titre : texte.font;
            texte.fontSize = 5f;
            texte.alignment = TextAlignmentOptions.Center;
            texte.color = new Color(0.97f, 0.9f, 0.7f);
            texte.rectTransform.sizeDelta = new Vector2(5.4f, 0.8f);
            texte.enableWordWrapping = false;

            Bloc(PrimitiveType.Cube, "Comptoir", racine, new Vector3(-2.2f, 0.55f, P - 3.5f), new Vector3(3f, 1.1f, 0.8f), m.boisSombre);
            caisse = Bloc(PrimitiveType.Cube, "Caisse", racine, new Vector3(-2.6f, 1.25f, P - 3.5f), new Vector3(0.5f, 0.3f, 0.4f), m.metal ? m.metal : m.boisSombre).transform;
            poste = Vide("Place du boucher", racine, new Vector3(-2.2f, 0.12f, P - 2.6f));
            poste.localRotation = Quaternion.LookRotation(Vector3.back);
            return racine;
        }

        // (2026-12-07) la remorque à bétail encore sans porte : elle devient le van d'abord (migration « Transformer la remorque à bétail en
        // van », copie d'avant dans Sauvegardes/) ; la remorque de la scène est une instance du prefab, elle suit.
        static void VanAJour()
        {
            var prefab = TrouverPrefab("Remorque");
            var remorque = prefab ? prefab.GetComponent<Remorque>() : null;
            if (remorque && !new SerializedObject(remorque).FindProperty("porte").objectReferenceValue) TransformerRemorqueEnVan();
        }
    }
}
