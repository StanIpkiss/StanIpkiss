using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // Les Reed vivent dans le désert (2026-11-12, Benjamin : « les Reed ont tout le désert, les habitants sont de leur côté ; pas de
    // notoriété, presque pauvres : une grande famille qui vit dans le désert »). Commandes de la carte ouverte, Ctrl+Z défait chacune :
    //  - « Déplacer le ranch des Reed au centre de la vue Scene » ; « Déplacer la casse auto au centre de la vue Scene » : on se place dans
    //    la vue Scene au-dessus de l'endroit voulu, on lance : tout le groupe y va (son centre, mesuré sur ses bâtiments, sur le point visé ;
    //    même orientation) ; chaque pièce directe est reposée sur le sol à la même hauteur au-dessus de lui qu'avant. Le terrain n'est PAS
    //    modifié. Relançables ;
    //  - « Reed : garder seulement le désert » : retire leurs autres zones (ranch, casse) ; restent le désert et leur boutique en ville.
    public static partial class ConstructeurScene
    {
        [OutilRanch("Ranch/Migrations/Déplacer le ranch des Reed au centre de la vue Scene")]
        public static void DeplacerRanchReed() => DeplacerAuCentreDeLaVue(DomaineReedCarte.nom, DomaineReedCarte.Centre, "le ranch des Reed");

        [OutilRanch("Ranch/Migrations/Déplacer la casse auto au centre de la vue Scene")]
        public static void DeplacerCasseAuto() => DeplacerAuCentreDeLaVue(CasseCarte.nom, CasseCarte.Centre, "la casse auto");

        static void DeplacerAuCentreDeLaVue(string nom, Vector3 presDe, string quoi)
        {
            var vue = SceneView.lastActiveSceneView;
            if (!vue) { Debug.LogWarning("Ranch : pas de vue Scene ouverte, rien n'est touché."); return; }
            var groupeObjet = TrouverLePlusProche(nom, presDe);
            if (!groupeObjet) { Debug.LogWarning($"Ranch : « {nom} » introuvable dans la scène ouverte, rien n'est touché."); return; }

            Vector3 cible = vue.pivot;
            if (!EstDuDesert(cible)) Debug.LogWarning($"Ranch : le centre de la vue Scene n'est pas sur le sable ni la roche rouge du désert ; {quoi} y est déplacé(e) quand même (Ctrl+Z pour revenir).");

            // le centre du groupe, mesuré sur ses rendus (la racine d'un groupe peut être à l'origine de la scène)
            bool trouve = false;
            var boite = new Bounds();
            foreach (var r in groupeObjet.GetComponentsInChildren<Renderer>(true))
            {
                if (!trouve) { boite = r.bounds; trouve = true; }
                else boite.Encapsulate(r.bounds);
            }
            Vector3 centre = trouve ? boite.center : groupeObjet.position;
            Vector3 decalage = new Vector3(cible.x - centre.x, 0f, cible.z - centre.z);

            Undo.SetCurrentGroupName($"Déplacer {quoi}");
            int groupe = Undo.GetCurrentGroup();
            // la hauteur de chaque pièce au-dessus du sol, AVANT le déplacement
            var pieces = new List<(Transform t, float auDessus)>();
            foreach (Transform enfant in groupeObjet)
                pieces.Add((enfant, enfant.position.y - TerritoireClan.Sol(enfant.position, enfant.position.y)));

            Undo.RecordObject(groupeObjet, $"Déplacer {quoi}");
            groupeObjet.position += decalage;
            foreach (var (t, auDessus) in pieces)
            {
                Undo.RecordObject(t, $"Déplacer {quoi}");
                var p = t.position;
                t.position = new Vector3(p.x, TerritoireClan.Sol(p, p.y) + auDessus, p.z);
            }
            Undo.CollapseUndoOperations(groupe);
            EditorSceneManager.MarkSceneDirty(groupeObjet.gameObject.scene);
            Selection.activeGameObject = groupeObjet.gameObject;
            Debug.Log($"Ranch : {quoi} déplacé(e) en ({cible.x:0}, {cible.z:0}), chaque pièce reposée sur le sol. Ctrl+Z pour revenir ; enregistre la scène.");
        }

        [OutilRanch("Ranch/Migrations/Reed : garder seulement le désert (carte ouverte)")]
        public static void GarderSeulementDesertReed()
        {
            int retires = 0;
            foreach (var t in Object.FindObjectsByType<TerritoireClan>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (t.clan != Clan.Reed || t.name == NomZoneDesertReed || t.name == NomZoneBoutiqueReed) continue;
                Undo.DestroyObjectImmediate(t.gameObject);
                retires++;
            }
            if (retires > 0) EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log(retires > 0
                ? $"Ranch : {retires} zone(s) des Reed retirée(s) ; restent le désert et leur boutique en ville. Ctrl+Z pour revenir ; enregistre la scène."
                : "Ranch : les Reed n'ont déjà que le désert et leur boutique, rien n'est touché.");
        }
    }
}
