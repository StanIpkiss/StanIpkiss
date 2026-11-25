#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace Ranch.Tests
{
    // Le pelage non brossé des chevaux de la scène ouverte (Benjamin : « les poils n'apparaissent plus ») : pour chacun, l'état de Pelage (emmêlement
    // par zone), PelageModele, les rendus des mèches (trouvés, actifs, maillage, nombre de sommets), le désordre donné au shader, le LODGroup ; une image.
    public class ChevalPelageScene : Scenario
    {
        public override string Description => "pelage des chevaux de la scène ouverte : état, rendus des mèches, désordre donné au shader";
        public override float DureeMax => 20f;

        public override IEnumerator Jouer(Banc banc)
        {
            yield return banc.ChargerScene("Assets/Ranch/Scenes/BacASable.unity");
            yield return banc.Attendre(1.5f);
            const BindingFlags Prive = BindingFlags.Instance | BindingFlags.NonPublic;
            int n = 0;
            foreach (var cheval in Object.FindObjectsByType<Cheval>(FindObjectsSortMode.None))
            {
                var pelage = cheval.GetComponent<Pelage>();
                var emmelement = pelage ? (float[])typeof(Pelage).GetField("emmelement", Prive).GetValue(pelage) : null;
                var modele = cheval.GetComponentInChildren<PelageModele>(true);
                var rendus = cheval.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(r => r.name.StartsWith("Pelage")).ToList();
                var lod = cheval.GetComponentInChildren<LODGroup>(true);
                banc.Note($"{cheval.name} : Pelage {(pelage ? string.Join("/", emmelement.Select(v => v.ToString("F2"))) : "ABSENT")} ; PelageModele {(modele ? $"oui, désordre {modele.Desordre:F2}, mèches {modele.DesordreMeches:F2}" : "ABSENT")} ; " +
                          $"LODGroup {(lod ? "oui" : "non")} ; rendus : " +
                          string.Join(" | ", rendus.Select(r => $"{r.name} actif {r.enabled && r.gameObject.activeInHierarchy}, maillage {(r.sharedMesh ? $"{r.sharedMesh.name} {r.sharedMesh.vertexCount} sommets" : "AUCUN")}, matériau {(r.sharedMaterial ? r.sharedMaterial.name : "AUCUN")}, visible {r.isVisible}")));
                banc.Camera($"profil_{n++}", cheval.transform.TransformPoint(3.5f, 1.6f, 0f), cheval.transform.TransformPoint(0f, 1.3f, 0f), 35f);
            }
            banc.Capturer("pelages", 400, 225);

            // Le sens des faces des mèches (le shader ne dessine que leur devant) : vers l'extérieur du corps, ou vers l'intérieur ?
            var un = Object.FindObjectsByType<Cheval>(FindObjectsSortMode.None).First();
            var peaux = un.GetComponentsInChildren<SkinnedMeshRenderer>(true).ToDictionary(r => r.name);
            var corps = PeauCorps.De(peaux["Corps"]);
            foreach (var nom in new[] { "Pelage", "Pelage_LOD1" })
            {
                if (!peaux.TryGetValue(nom, out var r)) continue;
                var meches = PeauCorps.De(r);
                if (corps == null || meches == null) { banc.Note($"{nom} : maillage illisible"); continue; }
                var s = meches.Sommets;
                var tris = r.sharedMesh.triangles;
                int dehors = 0, dedans = 0;
                for (int t = 0; t < tris.Length; t += 3 * 7)   // un triangle sur 7
                {
                    Vector3 a = s[tris[t]], b = s[tris[t + 1]], c = s[tris[t + 2]], centre = (a + b + c) / 3f;
                    Vector3 devant = Vector3.Cross(b - a, c - a);
                    if (!corps.Distance(centre, corps.Voisins(centre, 0.15f), out _, out _, out var normalePeau)) continue;
                    if (Vector3.Dot(devant, normalePeau) >= 0f) dehors++; else dedans++;
                }
                banc.Note($"{nom} (cheval {un.name}) : faces dont le devant regarde dehors {dehors}, dedans {dedans}");
                banc.Verifier(dehors > dedans, $"{nom} : les mèches sont tournées vers l'extérieur ({dehors} dehors, {dedans} dedans)");
            }

            // La robe avec les taches est-elle dans le FBX ? La teinte non brossée du corps (UV0 = r, g ; UV1.x = b) : part des sommets qui s'écartent de la robe de base.
            var maillageCorps = peaux["Corps"].sharedMesh;
            var uv0 = new System.Collections.Generic.List<Vector2>();
            var uv1 = new System.Collections.Generic.List<Vector2>();
            maillageCorps.GetUVs(0, uv0);
            maillageCorps.GetUVs(1, uv1);
            int teintes = 0;
            float plusSombre = 1f, plusClair = 1f;
            for (int i = 0; i < uv0.Count && i < uv1.Count; i++)
            {
                float moyenne = (uv0[i].x + uv0[i].y + uv1[i].x) / 3f;
                if (Mathf.Abs(moyenne - 1f) > 0.05f) teintes++;
                plusSombre = Mathf.Min(plusSombre, moyenne);
                plusClair = Mathf.Max(plusClair, moyenne);
            }
            banc.Note($"robe non brossée dans le FBX : {teintes}/{uv0.Count} sommets du corps teintés (de ×{plusSombre:F2} à ×{plusClair:F2} de la robe de base)");
            banc.Verifier(teintes > uv0.Count / 10, $"la robe non brossée (taches) est dans le FBX ({teintes} sommets teintés sur {uv0.Count})");

            // Les deux robes à l'écran : le même cheval, emmêlé (taches + mèches) puis brossé (robe de base), de la même place.
            var leCheval = Object.FindObjectsByType<Cheval>(FindObjectsSortMode.None).FirstOrDefault(c => c.name == "Cheval") ?? un;
            var pelageCheval = leCheval.GetComponent<Pelage>();
            foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).Where(cm => cm.name.StartsWith("Caméra profil_"))) Object.Destroy(cam.gameObject);
            banc.Camera("robe", leCheval.transform.TransformPoint(-2.6f, 1.5f, 0f), leCheval.transform.TransformPoint(0f, 1.25f, 0f), 40f);
            typeof(Pelage).GetField("emmelement", Prive).SetValue(pelageCheval, new[] { 1f, 1f, 1f, 1f });
            yield return banc.Attendre(0.5f);
            banc.Capturer("robe_taches", 480, 270);
            typeof(Pelage).GetField("emmelement", Prive).SetValue(pelageCheval, new[] { 0f, 0f, 0f, 0f });
            yield return banc.Attendre(0.5f);
            banc.Capturer("robe_basique", 480, 270);
        }
    }
}
#endif
