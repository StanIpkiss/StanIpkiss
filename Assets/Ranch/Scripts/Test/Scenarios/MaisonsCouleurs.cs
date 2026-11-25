#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Ranch.Tests
{
    // Diagnostic des couleurs des maisons (Docs/Maisons.md) : les mêmes vues de près (pierres du soubassement, planches d'un mur, tôle)
    // 1) en lumière NEUTRE (aucun soleil, ambiance plate blanche, aucun post-traitement) : l'image montre la couleur de base telle que le
    //    shader la calcule, à comparer aux couleurs des sommets de Blender ;
    // 2) sous l'AMBIANCE DU JEU (profil Genere/Ambiance.asset : ACES, saturation, ton chaud ; soleil et ambiance de la carte principale).
    public class MaisonsCouleurs : Scenario
    {
        public override string Description => "couleurs des maisons : lumière neutre (chaîne d'export) puis ambiance du jeu";
        public override float DureeMax => 30f;

        static Vector3 U(float x, float y, float z) => new Vector3(-x, z, -y);   // repère Blender -> Unity

        public override IEnumerator Jouer(Banc banc)
        {
            yield return banc.ChargerScene("Assets/Ranch/Scenes/Vitrines/VitrineMaisons.unity");
            var cams = new[]
            {
                banc.Camera("pierres", U(31.0f, 4.9f, 0.40f), U(31.0f, 5.9f, 0.38f), 30f),
                banc.Camera("mur", U(15.0f, 11.4f, 1.3f), U(15.0f, 10.0f, 1.3f), 30f),
                banc.Camera("mur_loin", U(15.0f, 16.0f, 1.6f), U(15.0f, 10.0f, 1.3f), 22f),
                banc.Camera("mur_biais", U(13.0f, 11.6f, 1.6f), U(16.5f, 10.0f, 1.2f), 40f),
                banc.Camera("ensemble", U(26f, -7f, 7f), U(26f, 9f, 1f), 55f),
            };
            var soleils = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l => l.type == LightType.Directional).ToList();

            // 1) neutre
            foreach (var s in soleils) s.enabled = false;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Color.white;
            RenderSettings.ambientIntensity = 1f;
            RenderSettings.fog = false;
            foreach (var c in cams) { c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = Color.black; c.GetUniversalAdditionalCameraData().renderPostProcessing = false; }
            DynamicGI.UpdateEnvironment();
            yield return banc.Attendre(0.4f);
            banc.Capturer("neutre", 640, 360);

            // 2) ambiance du jeu
            foreach (var s in soleils) { s.enabled = true; s.intensity = 1.2f; }
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.62f, 0.76f);
            RenderSettings.ambientEquatorColor = new Color(0.42f, 0.42f, 0.4f);
            RenderSettings.ambientGroundColor = new Color(0.2f, 0.18f, 0.15f);
            var profil = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Ranch/Genere/Ambiance.asset");
            banc.Verifier(profil != null, "profil d'ambiance du jeu trouvé");
            var volume = new GameObject("Ambiance du jeu").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profil;
            foreach (var c in cams) c.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            DynamicGI.UpdateEnvironment();
            yield return banc.Attendre(0.4f);
            banc.Capturer("jeu", 640, 360);
        }
    }
}
#endif
