#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using UnityEngine;

namespace Ranch.Tests
{
    // Où apparaît le joueur : dans la scène ouverte (jouée telle quelle), sa position à chaque image du début ; un saut est noté avec
    // l'image où il arrive. Liste aussi les scripts du joueur. Sert à trouver ce qui le déplace au lancement.
    public class JoueurApparition : Scenario
    {
        public override string Description => "le joueur apparaît là où il est posé dans la scène";
        public override float DureeMax => 10f;

        public override IEnumerator Jouer(Banc banc)
        {
            var joueur = Object.FindAnyObjectByType<Joueur>();
            banc.Verifier(joueur, "un joueur dans la scène");
            if (!joueur) yield break;
            banc.Note($"scripts du joueur : {string.Join(", ", joueur.GetComponents<MonoBehaviour>().Select(m => m.GetType().Name))}");
            banc.Note($"joueurs dans la scène : {Object.FindObjectsByType<Joueur>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length}");
            Vector3 avant = joueur.transform.position;
            banc.Note($"au début de l'essai ({Time.frameCount}e image) : {avant:F2}");
            for (int i = 0; i < 180; i++)
            {
                yield return null;
                var p = joueur.transform.position;
                if ((p - avant).magnitude > 1f) banc.Note($"SAUT image {Time.frameCount} : {avant:F2} -> {p:F2}");
                avant = p;
            }
            banc.Note($"à la fin : {avant:F2}");
            // ce qui se trouve là où il atterrit (un repère, un lit, un véhicule...)
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)
                         .Where(t => !t.IsChildOf(joueur.transform) && Vector3.Distance(t.position, avant) < 2.5f)
                         .OrderBy(t => Vector3.Distance(t.position, avant)).Take(15))
                banc.Note($"près : {t.name} (racine {t.root.name}) à {Vector3.Distance(t.position, avant):F2} m : " +
                          string.Join(", ", t.GetComponents<MonoBehaviour>().Select(m => m.GetType().Name)));
        }
    }
}
#endif
