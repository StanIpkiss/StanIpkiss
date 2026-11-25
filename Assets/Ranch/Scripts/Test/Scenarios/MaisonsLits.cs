#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using UnityEngine;

namespace Ranch.Tests
{
    // Les lits de la vitrine des maisons (Docs/Maisons.md) vus de près : couverture, revers, matelas, oreillers ; rendus actifs du lit.
    public class MaisonsLits : Scenario
    {
        public override string Description => "lits de la vitrine : couverture et revers visibles";
        public override float DureeMax => 15f;

        static Vector3 U(float x, float y, float z) => new Vector3(-x, z, -y);   // repère Blender -> Unity

        public override IEnumerator Jouer(Banc banc)
        {
            yield return banc.ChargerScene("Assets/Ranch/Scenes/Vitrines/VitrineMaisons.unity");
            foreach (var nom in new[] { "Lit_Simple", "Lit_Double" })
            {
                var lit = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).FirstOrDefault(t => t.name == nom && t.GetComponent<CouleursPersonnalisables>());
                if (!lit) { banc.Note(nom + " absent de la vitrine"); continue; }
                var rendus = lit.GetComponentsInChildren<Renderer>().Where(r => r.enabled && r.name.EndsWith("LOD0")).Select(r => r.name + (r.isVisible ? "" : " (pas vu)"));
                banc.Note($"{nom} à {lit.position} : LOD0 actifs {string.Join(", ", rendus)}");
                banc.Verifier(lit.GetComponentsInChildren<Renderer>().Any(r => r.name.Contains("Couverture")), nom + " a sa couverture");
            }
            banc.Camera("lit_petite", U(18.2f, 7.0f, 1.9f), U(19.33f, 8.6f, 0.5f), 55f);
            banc.Camera("lit_grande", U(37.0f, 10.4f, 2.4f), U(38.4f, 12.6f, 1.2f), 55f);
            yield return banc.Attendre(0.5f);
            banc.Capturer("lits", 800, 450);
        }
    }
}
#endif
