using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // Migration (scène ouverte : la carte principale ; on peut la relancer) : le ranch des Hill en maquettes visuelles
    // (ConstructeurRanchHill) : l'énorme maison remplace la petite « GrandeMaison », puis l'arène de rodéo, l'écurie, le
    // poulailler et le pâturage sont posés s'ils n'y sont pas. L'herbe est enlevée sous ce qui vient d'être posé. Rien
    // d'autre n'est touché.
    public static partial class ConstructeurScene
    {
        [MenuItem("Ranch/Migrations/Ranch des Hill (maquettes : maison, rodéo, écurie, poulailler, pâturage)")]
        public static void AmenagerRanchHillSceneOuverte()
        {
            var domaine = TrouverDansScene(t => t.name == DomaineHillCarte.nom);
            var arche = domaine ? TrouverSous(domaine, "ArcheHill") : null;
            if (!domaine || !arche)
            {
                Debug.LogWarning("Ranch : ouvre la carte principale (il faut le « Domaine des Hill » et son arche).");
                return;
            }
            var faits = new System.Collections.Generic.List<string>();
            // La petite maison de maquette laisse la place à la grande.
            var ancienne = domaine.Find("GrandeMaison");
            if (ancienne)
            {
                Undo.DestroyObjectImmediate(ancienne.gameObject);
                faits.Add("petite maison retirée");
            }
            AmenagerRanchHill(domaine, Quaternion.LookRotation(Horizontal(arche.forward)), faits);

            var terrain = Object.FindAnyObjectByType<Terrain>();
            if (terrain) DegagerHerbe(terrain, GameObject.Find("Paysage")?.transform, GameObject.Find("Routes")?.transform);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log(faits.Count == 0
                ? "Ranch : le ranch des Hill a déjà tous ses éléments, rien n'est ajouté."
                : $"Ranch : ranch des Hill : {string.Join(", ", faits)}. Enregistre la scène, puis reconstruis le tutoriel (Ranch > Construire le tutoriel) pour qu'il les ait aussi.");
        }
    }
}
