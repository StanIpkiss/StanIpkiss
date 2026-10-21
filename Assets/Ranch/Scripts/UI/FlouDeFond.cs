using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Ranch
{
    // Floute la scène derrière un menu : l'interface reste nette (elle est dessinée par-dessus). C'est un volume global
    // de profondeur de champ (flou gaussien), créé à la première utilisation, qui apparaît et disparaît en fondu. Les
    // post-effets de la caméra du joueur sont allumés le temps du flou, puis remis comme avant.
    public class FlouDeFond : MonoBehaviour
    {
        const float DureeFondu = 0.2f;
        static FlouDeFond instance;

        Volume volume;
        bool voulu;
        UniversalAdditionalCameraData donneesCamera;
        bool postEffetsAvant, aRemettre;

        public static void Activer(bool actif, Camera camera)
        {
            if (!instance)
            {
                if (!actif) return;
                instance = new GameObject("FlouDeFond").AddComponent<FlouDeFond>();
            }
            instance.Changer(actif, camera);
        }

        void Awake()
        {
            volume = gameObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 100f;
            volume.weight = 0f;
            var profil = ScriptableObject.CreateInstance<VolumeProfile>();
            var flou = profil.Add<DepthOfField>(true);
            flou.mode.Override(DepthOfFieldMode.Gaussian);
            // Tout ce qui est à plus de quelques centimètres est flou, au plus fort.
            flou.gaussianStart.Override(0f);
            flou.gaussianEnd.Override(0.3f);
            flou.gaussianMaxRadius.Override(1.5f);
            flou.highQualitySampling.Override(true);
            volume.sharedProfile = profil;
        }

        void Changer(bool actif, Camera camera)
        {
            voulu = actif;
            if (!actif || !camera) return;
            var donnees = camera.GetUniversalAdditionalCameraData();
            if (!aRemettre)
            {
                donneesCamera = donnees;
                postEffetsAvant = donnees.renderPostProcessing;
                aRemettre = true;
            }
            donnees.renderPostProcessing = true;
        }

        void Update()
        {
            volume.weight = Mathf.MoveTowards(volume.weight, voulu ? 1f : 0f, Time.unscaledDeltaTime / DureeFondu);
            if (voulu || volume.weight > 0f || !aRemettre) return;
            if (donneesCamera) donneesCamera.renderPostProcessing = postEffetsAvant;
            aRemettre = false;
        }
    }
}
