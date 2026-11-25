#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ranch.Tests
{
    // L'éclairage des maisons et du mobilier faits dans Blender (Docs/Maisons.md), dans la scène VitrineMaisons (construite par
    // « Ranch > Construire la vitrine des maisons ») : vues de jour (soleil), puis de nuit (soleil et lumière ambiante presque éteints,
    // seules les lumières des luminaires). Compte les luminaires et leurs lumières.
    public class VitrineMaisons : Scenario
    {
        public override string Description => "vitrine des maisons : vues de jour et de nuit, lumières des luminaires";
        public override float DureeMax => 30f;

        // repère Unity = (-x, z, -y) de Blender
        static Vector3 U(float x, float y, float z) => new Vector3(-x, z, -y);

        public override IEnumerator Jouer(Banc banc)
        {
            yield return banc.ChargerScene("Assets/Ranch/Scenes/Vitrines/VitrineMaisons.unity");
            var lumieres = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l => l.type != LightType.Directional).ToList();
            banc.Note($"{lumieres.Count} lumières de luminaires : {string.Join(", ", lumieres.Select(l => l.transform.parent ? l.transform.parent.name : l.name).Distinct())}");
            banc.Verifier(lumieres.Count >= 17, $"les 17 luminaires posés ont leur lumière ({lumieres.Count})");

            banc.Camera("ensemble", U(26f, -7f, 7f), U(26f, 9f, 1f), 55f);
            banc.Camera("veranda", U(35f, -1.5f, 2.6f), U(35f, 8f, 2f), 55f);
            banc.Camera("sejour", U(33.0f, 8.6f, 2.4f), U(31.5f, 12.6f, 1.4f), 70f);
            // ce qui se trouve devant la petite maison (des grilles y paraissaient sur les premières images)
            var point = U(17f, 4.8f, 0.05f);
            var la = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)
                           .Where(r => r.bounds.Contains(point) && r.GetComponentInParent<Terrain>() == null && r.name != "Sol")
                           .Select(r => r.name + " <- " + r.transform.root.name + (r.transform.parent ? "/" + r.transform.parent.name : "")).ToList();
            banc.Note($"devant la petite maison : {la.Count} rendu(s) : {string.Join(" ; ", la.Take(10))}");
            banc.Camera("chambre", U(36.6f, 10.6f, 2.3f), U(39.4f, 13.4f, 0.8f), 70f);
            banc.Camera("petite", U(19.4f, 6.5f, 2.0f), U(15.0f, 9.4f, 1.0f), 70f);
            banc.Camera("devant_petite", U(17f, 1.0f, 5.0f), U(17f, 4.5f, 0f), 60f);
            yield return banc.Attendre(0.5f);
            banc.Capturer("jour", 960, 540);

            foreach (var s in Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l => l.type == LightType.Directional))
                s.intensity = 0.03f;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.03f, 0.035f, 0.05f);
            RenderSettings.skybox = null;
            foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
            {
                c.clearFlags = CameraClearFlags.SolidColor;
                c.backgroundColor = new Color(0.02f, 0.025f, 0.04f);
            }
            DynamicGI.UpdateEnvironment();
            yield return banc.Attendre(0.5f);
            banc.Capturer("nuit", 960, 540);
        }
    }
}
#endif
