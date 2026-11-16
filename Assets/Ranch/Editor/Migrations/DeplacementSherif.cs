using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // Migration (2026-11-12, Benjamin : « mets le bâtiment du shérif à la place du grand bâtiment bleu, sur le terrain à côté de Beckwood
    // Co-op, avec une pastille pour que je puisse le voir ») — carte ouverte, tout se défait avec Ctrl+Z :
    //  - le hangar de la zone industrielle (« Entrepot », le plus proche du plan 620, 545) est DÉSACTIVÉ (pas supprimé : le réactiver le
    //    rend) ;
    //  - le bâtiment SHERIFF du centre-ville (avec son enseigne) va à sa place : même orientation, sa façade sur la ligne de celle du
    //    hangar ; il passe dans le groupe du hangar ;
    //  - une pastille de la vue Scene (RepereCarte) « Bureau du shérif » ;
    //  - les zones des Hill sont retracées (le shérif a sa propre zone des Hill).
    // Relancée : si le shérif a déjà sa pastille, rien n'est touché.
    public static partial class ConstructeurScene
    {
        const string NomBureauSherif = "Bureau du shérif";

        [OutilRanch("Ranch/Migrations/Déplacer le bureau du shérif (carte ouverte)")]
        public static void DeplacerBureauSherif()
        {
            var sherif = TrouverLePlusProche("SHERIFF", new Vector3(XDeuxiemeAvenue, 0f, ZSecondStreet));
            if (!sherif) { Debug.LogWarning("Ranch : bâtiment SHERIFF introuvable dans la scène ouverte, rien n'est touché."); return; }
            if (sherif.GetComponent<RepereCarte>()) { Debug.Log("Ranch : le bureau du shérif est déjà déplacé (il a sa pastille), rien n'est touché."); return; }
            var hangar = TrouverLePlusProche("Entrepot", Plan(620f, 545f));
            if (!hangar) { Debug.LogWarning("Ranch : le hangar de la zone industrielle (Entrepot) est introuvable dans la scène ouverte, rien n'est touché."); return; }

            Undo.SetCurrentGroupName("Déplacer le bureau du shérif");
            int groupe = Undo.GetCurrentGroup();
            // la façade du hangar est à 10 m devant son centre, celle d'un commerce à la moitié de sa profondeur
            Vector3 position = hangar.position + hangar.rotation * new Vector3(0f, 0f, 10f - ProfondeurCommerce / 2f);
            Undo.SetTransformParent(sherif, hangar.parent, "Déplacer le bureau du shérif");
            Undo.RecordObject(sherif, "Déplacer le bureau du shérif");
            sherif.SetPositionAndRotation(position, hangar.rotation);
            Undo.RecordObject(hangar.gameObject, "Cacher le hangar");
            hangar.gameObject.SetActive(false);
            var repere = Undo.AddComponent<RepereCarte>(sherif.gameObject);
            repere.nom = NomBureauSherif;
            repere.couleur = new Color(0.35f, 0.6f, 1f);
            repere.hauteur = 30f;
            if (Object.FindAnyObjectByType<TerritoireClan>(FindObjectsInactive.Include)) RetracerTerritoiresHill();
            Undo.CollapseUndoOperations(groupe);
            EditorSceneManager.MarkSceneDirty(sherif.gameObject.scene);
            Selection.activeGameObject = sherif.gameObject;
            Debug.Log("Ranch : bureau du shérif déplacé à la place du hangar (désactivé, pas supprimé), pastille posée. Ctrl+Z pour revenir ; enregistre la scène.");
        }

        // L'objet de ce nom le plus proche de ce point (actifs et inactifs), dans la scène ouverte.
        static Transform TrouverLePlusProche(string nom, Vector3 pres)
        {
            Transform meilleur = null;
            float distance = float.MaxValue;
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (t.name != nom) continue;
                float d = new Vector2(t.position.x - pres.x, t.position.z - pres.z).sqrMagnitude;
                if (d < distance) { distance = d; meilleur = t; }
            }
            return meilleur;
        }
    }
}
