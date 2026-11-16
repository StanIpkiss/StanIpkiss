using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Débogage (en Play) : écrit dans la console tout ce qui est visible tout près de la caméra du joueur (à moins
    // d'un mètre), du plus proche au plus loin, avec son chemin dans la hiérarchie, sa position et sa taille.
    // Sert à trouver l'objet qui bouche la vue.
    static class DiagnosticCamera
    {
        [OutilRanch("Ranch/Débogage/Qu'est-ce qui bouche la vue ?")]
        static void Lister()
        {
            if (!Application.isPlaying)
            {
                Debug.LogWarning("Ranch : lance le jeu (Play) puis relance cette commande.");
                return;
            }
            var camera = Camera.main;
            if (!camera)
            {
                Debug.LogWarning("Ranch : pas de caméra principale (tag MainCamera).");
                return;
            }
            Vector3 oeil = camera.transform.position;
            var proches = new List<(float distance, Renderer rendu)>();
            foreach (var rendu in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (!rendu.enabled || !rendu.gameObject.activeInHierarchy) continue;
                float distance = Vector3.Distance(rendu.bounds.ClosestPoint(oeil), oeil);
                if (distance <= 1f) proches.Add((distance, rendu));
            }
            proches.Sort((a, b) => a.distance.CompareTo(b.distance));

            var texte = new StringBuilder($"Ranch : {proches.Count} objets visibles à moins d'1 m de la caméra ({Chemin(camera.transform)}, " +
                                          $"position {oeil}) :\n");
            foreach (var (distance, rendu) in proches)
            {
                var t = rendu.transform;
                texte.Append($"- {distance:0.00} m : {Chemin(t)} · position {t.position} · taille {rendu.bounds.size}\n");
            }
            Debug.Log(texte.ToString(), camera);
        }

        static string Chemin(Transform t)
        {
            string chemin = t.name;
            for (var parent = t.parent; parent; parent = parent.parent) chemin = parent.name + "/" + chemin;
            return chemin;
        }
    }
}
