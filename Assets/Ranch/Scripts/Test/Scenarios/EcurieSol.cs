#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using UnityEngine;

namespace Ranch.Tests
{
    // Le sol de l'écurie pour le bruit des sabots (SolSonore) : dans la scène ouverte, sous chaque écurie (« Ecurie ») et chaque box (BoxCheval), un rayon
    // vers le bas comme celui des sabots ; ce qu'il touche et le sol qu'en tire SolSonore.Lire. L'allée et le vestibule doivent sonner Béton.
    public class EcurieSol : Scenario
    {
        public override string Description => "le sol de l'écurie sonne béton sous les sabots";
        public override float DureeMax => 10f;

        public override IEnumerator Jouer(Banc banc)
        {
            yield return null;
            var ecuries = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t.name == "Ecurie").ToList();
            banc.Verifier(ecuries.Count > 0, $"une écurie dans la scène ({ecuries.Count})");
            foreach (var e in ecuries)
            {
                // L'allée : au milieu, sur la longueur.
                int beton = 0, total = 0;
                for (float z = -8f; z <= 8f; z += 2f)
                {
                    var point = e.TransformPoint(new Vector3(0f, 0f, z));
                    var (sol, touche) = Lire(point);
                    total++;
                    if (sol == TypeSol.Beton) beton++;
                    if (z == -8f || z == 0f) banc.Note($"{e.name} allée z {z:+0;-0} : touche « {touche} » -> {sol}");
                }
                banc.Verifier(beton == total, $"{e.name} : l'allée sonne Béton ({beton}/{total} points)");
            }
            foreach (var box in Object.FindObjectsByType<BoxCheval>(FindObjectsSortMode.None).Take(4))
            {
                var (sol, touche) = Lire(box.transform.position);
                banc.Note($"box {box.name} : touche « {touche} » -> {sol}");
            }
        }

        static (TypeSol sol, string touche) Lire(Vector3 point)
        {
            if (!Physics.Raycast(point + Vector3.up * 0.5f, Vector3.down, out var h, 2f, ~0, QueryTriggerInteraction.Ignore)) return (TypeSol.Terre, "rien");
            var rendu = h.collider.GetComponent<Renderer>();
            var parent = h.collider.transform.parent;
            return (SolSonore.Lire(h.collider, h.point), $"{h.collider.name} ({h.collider.GetType().Name}, matériau « {(rendu && rendu.sharedMaterial ? rendu.sharedMaterial.name : "-")} », " +
                    $"parent « {(parent ? parent.name : "-")} », SolSonore {(h.collider.GetComponentInParent<SolSonore>() ? "oui" : "non")})");
        }
    }
}
#endif
