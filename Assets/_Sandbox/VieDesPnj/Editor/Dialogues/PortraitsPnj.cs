using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // La photo d'un personnage (sa fiche) pour l'éditeur de dialogues : le personnage modulable habillé selon sa fiche, dans une scène
    // d'aperçu à part (PreviewRenderUtility : rien dans la scène ouverte), photographié de face en gros plan sur la tête, fond crème.
    // Gardée en mémoire tant que la fiche ne change pas (sa Version).
    public static class PortraitsPnj
    {
        const string CheminPrefab = "Assets/_Sandbox/VieDesPnj/Prefabs/PnjModulaire.prefab";
        const int Taille = 128;
        static readonly Dictionary<ProfilPnj, (int version, Texture2D image)> cache = new Dictionary<ProfilPnj, (int, Texture2D)>();

        public static Texture2D Obtenir(ProfilPnj fiche)
        {
            if (!fiche) return null;
            if (cache.TryGetValue(fiche, out var deja) && deja.image && deja.version == fiche.Version) return deja.image;
            var image = Photographier(fiche);
            // l'ancienne photo n'est PAS détruite : la liste des personnages ou une carte l'affiche peut-être encore (2026-11-13, Benjamin :
            // « quand je clique sur un personnage, sa photo s'enlève » — la fiche relue change de Version, l'ancienne image était détruite)
            cache[fiche] = (fiche.Version, image);
            return image;
        }

        // Une photo à part, jamais gardée en mémoire (PortraitsCommercants) : sa taille, son fond, la distance (m).
        public static Texture2D Nouvelle(ProfilPnj fiche, int taille, Color fond, float distance) => Photographier(fiche, taille, fond, distance);

        static Texture2D Photographier(ProfilPnj fiche) => Photographier(fiche, Taille, StyleRanch.CremeClair, 0.95f);

        static Texture2D Photographier(ProfilPnj fiche, int taille, Color fond, float distance)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CheminPrefab);
            if (!prefab) return null;
            var apercu = new PreviewRenderUtility();
            GameObject pnj = null;
            try
            {
                pnj = apercu.InstantiatePrefabInScene(prefab);
                var apparence = pnj.GetComponent<ApparencePnj>();
                if (!apparence) return null;
                apparence.Profil = fiche;   // l'habille (pièces, couleurs, formes) dans la scène d'aperçu

                var animator = pnj.GetComponentInChildren<Animator>();
                Transform tete = null;
                foreach (var t in pnj.GetComponentsInChildren<Transform>(true))
                    if (t.name == "head") { tete = t; break; }
                Vector3 centre = tete ? tete.position + Vector3.up * 0.09f : pnj.transform.position + Vector3.up * 1.65f;
                Vector3 devant = pnj.transform.forward;

                apercu.camera.fieldOfView = 22f;
                apercu.camera.nearClipPlane = 0.05f;
                apercu.camera.farClipPlane = 20f;
                apercu.camera.clearFlags = CameraClearFlags.SolidColor;
                apercu.camera.backgroundColor = fond;
                apercu.camera.transform.position = centre + (devant * 1f + pnj.transform.right * 0.25f + Vector3.up * 0.05f).normalized * distance;
                apercu.camera.transform.LookAt(centre);
                apercu.lights[0].intensity = 1.3f;
                apercu.lights[0].transform.rotation = Quaternion.LookRotation(-devant + Vector3.down * 0.6f + pnj.transform.right * 0.4f);
                apercu.lights[1].intensity = 0.5f;
                apercu.ambientColor = new Color(0.5f, 0.5f, 0.5f);

                apercu.BeginStaticPreview(new Rect(0, 0, taille, taille));
                apercu.Render(true);
                var image = apercu.EndStaticPreview();
                image.name = "Portrait " + fiche.nom;
                image.hideFlags = HideFlags.HideAndDontSave;
                apparence.Retirer();
                return image;
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"Dialogues : photo de « {fiche.nom} » impossible : {e.Message}");
                return null;
            }
            finally
            {
                apercu.Cleanup();
            }
        }
    }
}
