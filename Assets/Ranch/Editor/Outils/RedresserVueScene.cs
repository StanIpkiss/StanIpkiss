using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // « Ranch > Outils > Redresser la vue Scene » (2026-11-14, Benjamin : « ma caméra de scène, je vois le paysage penché, c'est trop
    // bizarre »). Mesure d'abord, dans la console (« [Vue Scene] … ») : l'inclinaison sur le côté de la vue (roulis), son champ de vision,
    // perspective ou orthographique, 2D ; et les objets à la racine de la scène ouverte qui sont penchés (un terrain ou un parent tourné
    // ferait aussi un paysage penché). Puis redresse la VUE seulement (rien dans la scène n'est touché) : plus de roulis (même direction
    // regardée), perspective, 3D, champ de vision 60°.
    static class RedresserVueScene
    {
        [OutilRanch("Ranch/Outils/Redresser la vue Scene")]
        static void Redresser()
        {
            var vue = SceneView.lastActiveSceneView;
            if (!vue) { Debug.LogWarning("[Vue Scene] aucune vue Scene ouverte."); return; }

            var r = vue.rotation;
            Vector3 devant = r * Vector3.forward, haut = r * Vector3.up;
            // le roulis : l'angle entre le « haut » de la vue et le haut qu'elle aurait sans pencher
            Vector3 hautDroit = Vector3.ProjectOnPlane(Vector3.up, devant);
            float roulis = hautDroit.sqrMagnitude > 1e-6f ? Vector3.SignedAngle(hautDroit.normalized, haut, devant) : 0f;
            var reglages = vue.cameraSettings;
            Debug.Log($"[Vue Scene] avant : roulis {roulis:0.0}°, champ de vision {reglages.fieldOfView:0}°, " +
                      $"{(vue.orthographic ? "ORTHOGRAPHIQUE" : "perspective")}, {(vue.in2DMode ? "mode 2D" : "3D")}, " +
                      $"rotation {r.eulerAngles}, rotation bloquée : {vue.isRotationLocked}.");

            // des objets penchés à la racine de la scène (lecture seulement)
            var penches = new List<string>();
            foreach (var racine in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
            {
                var e = racine.transform.eulerAngles;
                float x = Mathf.DeltaAngle(0f, e.x), z = Mathf.DeltaAngle(0f, e.z);
                if (Mathf.Abs(x) > 0.5f || Mathf.Abs(z) > 0.5f) penches.Add($"« {racine.name} » ({x:0.0}°, {z:0.0}°)");
            }
            foreach (var t in Terrain.activeTerrains)
            {
                var e = t.transform.eulerAngles;
                if (Mathf.Abs(Mathf.DeltaAngle(0f, e.x)) > 0.5f || Mathf.Abs(Mathf.DeltaAngle(0f, e.z)) > 0.5f) penches.Add($"terrain « {t.name} » {e}");
            }
            Debug.Log(penches.Count == 0 ? "[Vue Scene] aucun objet penché à la racine de la scène (ni terrain)."
                                         : $"[Vue Scene] objets PENCHÉS à la racine (non touchés) : {string.Join(", ", penches)}.");

            // la vue redressée : même direction regardée, sans roulis
            vue.in2DMode = false;
            vue.orthographic = false;
            reglages.fieldOfView = 60f;
            vue.cameraSettings = reglages;
            if (Vector3.Cross(devant, Vector3.up).sqrMagnitude > 1e-6f) vue.rotation = Quaternion.LookRotation(devant, Vector3.up);
            vue.Repaint();
            Debug.Log("[Vue Scene] redressée : sans roulis, perspective, 3D, champ de vision 60°.");
        }
    }
}
