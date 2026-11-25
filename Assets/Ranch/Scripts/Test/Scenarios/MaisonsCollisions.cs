#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using UnityEngine;

namespace Ranch.Tests
{
    // Diagnostic (Docs/Maisons.md) : toutes les collisions dans le volume intérieur de la petite maison de la vitrine (hors sol, murs,
    // toit), avec leur pièce, leur taille et le haut ; et la position des châssis de fenêtre (ouverts ou fermés).
    public class MaisonsCollisions : Scenario
    {
        public override string Description => "collisions dans la petite maison et état des fenêtres";
        public override float DureeMax => 10f;

        public override IEnumerator Jouer(Banc banc)
        {
            yield return banc.ChargerScene("Assets/Ranch/Scenes/Vitrines/VitrineMaisons.unity");
            var maison = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).FirstOrDefault(t => t.name.StartsWith("PetiteMaison"));
            banc.Verifier(maison, "petite maison trouvée");
            if (!maison) yield break;
            // intérieur (repère Unity) : x -19.9..-14.1, z -9.9..-6.1, de 0,1 à 2,4 m
            var interieur = new Bounds(new Vector3(-17f, 1.25f, -8f), new Vector3(5.6f, 2.3f, 3.6f));
            foreach (var c in maison.GetComponentsInChildren<Collider>().Where(c => c.enabled && c.bounds.Intersects(interieur)))
            {
                var piece = c.transform.parent ? c.transform.parent.name : "-";
                var b = c.bounds;
                banc.Note($"{piece} / {c.name} : centre {b.center:F2} taille {b.size:F2}");
            }
            foreach (var f in maison.GetComponentsInChildren<FenetreGuillotine>())
                banc.Note($"fenêtre {f.transform.localPosition:F3}");
            foreach (var p in maison.GetComponentsInChildren<PorteMaison>())
                banc.Note($"porte {p.transform.localPosition:F3} rot {p.transform.localEulerAngles:F0}");
        }
    }
}
#endif
