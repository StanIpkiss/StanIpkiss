using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Ranch.Editeur
{
    // L'ambiance de la carte principale : un Volume global (profil Genere/Ambiance.asset, créé une fois, jamais écrasé :
    // ses réglages sont les tiens) et le script Ambiance (la brume qui suit le soleil, le post-traitement de la caméra).
    // Pour une carte déjà construite : Migrations/AmeliorationAmbiance.
    public static partial class ConstructeurScene
    {
        const string CheminProfilAmbiance = DossierGenere + "/Ambiance.asset";

        // L'objet « Ambiance » dans la scène ouverte. Rien s'il y est déjà ; faux dans ce cas.
        static bool AjouterAmbiance()
        {
            if (Object.FindAnyObjectByType<Ambiance>(FindObjectsInactive.Include)) return false;
            var objet = new GameObject("Ambiance");
            var volume = objet.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = ProfilAmbiance();
            objet.AddComponent<Ambiance>();
            // Visible tout de suite dans la vue de la scène (en jeu, Ambiance la règle à chaque image).
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 120f;
            RenderSettings.fogEndDistance = 2600f;
            RenderSettings.fogColor = new Color(0.72f, 0.79f, 0.87f);
            return true;
        }

        // Des ombres jusqu'aux montagnes : sur chaque réglage URP du projet (un par niveau de qualité), les ombres du
        // soleil portent à 1,5 km, en 4 cascades (les premières, serrées, restent nettes près du joueur), sur une
        // carte d'ombres de 4096. Les noms des réglages modifiés vont dans « faits ».
        static void OmbresLointaines(System.Collections.Generic.List<string> faits)
        {
            var assets = new System.Collections.Generic.HashSet<UniversalRenderPipelineAsset>();
            if (GraphicsSettings.defaultRenderPipeline is UniversalRenderPipelineAsset parDefaut) assets.Add(parDefaut);
            for (int i = 0; i < QualitySettings.names.Length; i++)
                if (QualitySettings.GetRenderPipelineAssetAt(i) is UniversalRenderPipelineAsset niveau) assets.Add(niveau);
            foreach (var urp in assets)
            {
                urp.shadowDistance = 1500f;
                urp.shadowCascadeCount = 4;
                urp.cascade4Split = new Vector3(0.04f, 0.12f, 0.35f);
                var reglages = new SerializedObject(urp);
                var resolution = reglages.FindProperty("m_MainLightShadowmapResolution");
                if (resolution != null) resolution.intValue = 4096;
                reglages.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(urp);
                faits.Add($"ombres lointaines ({urp.name})");
            }
        }

        // Une lumière ambiante moins uniforme : les faces à l'ombre du soleil sont plus sombres (le relief se lit), le
        // ciel garde sa teinte bleue. CycleJourNuit part de ces couleurs pour le jour.
        static void AmbianceContrastee()
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.62f, 0.76f);
            RenderSettings.ambientEquatorColor = new Color(0.42f, 0.42f, 0.4f);
            RenderSettings.ambientGroundColor = new Color(0.2f, 0.18f, 0.15f);
        }

        // Un rendu chaud et contrasté, façon film : courbe de couleurs ACES, lueur autour du soleil et des reflets,
        // un peu plus de contraste et de couleur, une lumière légèrement dorée, des ombres à peine bleutées, les bords
        // de l'image assombris.
        static VolumeProfile ProfilAmbiance()
        {
            var profil = AssetDatabase.LoadAssetAtPath<VolumeProfile>(CheminProfilAmbiance);
            if (profil) return profil;
            CreerDossier(DossierRanch, "Genere");
            profil = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profil, CheminProfilAmbiance);

            T Ajouter<T>() where T : VolumeComponent
            {
                var effet = profil.Add<T>(true);
                effet.name = typeof(T).Name;
                effet.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(effet, profil);
                return effet;
            }

            Ajouter<Tonemapping>().mode.value = TonemappingMode.ACES;
            var couleurs = Ajouter<ColorAdjustments>();
            couleurs.postExposure.value = 0.3f;
            couleurs.contrast.value = 12f;
            couleurs.saturation.value = 12f;
            Ajouter<WhiteBalance>().temperature.value = 6f;
            var tons = Ajouter<SplitToning>();
            tons.shadows.value = new Color(0.44f, 0.5f, 0.58f);
            tons.highlights.value = new Color(0.58f, 0.52f, 0.44f);
            var lueur = Ajouter<Bloom>();
            lueur.threshold.value = 0.95f;
            lueur.intensity.value = 0.5f;
            lueur.scatter.value = 0.65f;
            lueur.highQualityFiltering.value = true;
            var vignette = Ajouter<Vignette>();
            vignette.intensity.value = 0.25f;
            vignette.smoothness.value = 0.4f;

            EditorUtility.SetDirty(profil);
            AssetDatabase.SaveAssets();
            return profil;
        }
    }
}
