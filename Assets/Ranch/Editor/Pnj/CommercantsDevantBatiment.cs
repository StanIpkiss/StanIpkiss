using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // « Commerçants : les mettre devant leur bâtiment (carte principale) » (2026-11-29, Benjamin : « mets tous les commerçants devant leur
    // bâtiment, c'est pour que ce soit plus simple à voir »). Sur la scène ouverte (CartePrincipale), hors Play :
    //  - une copie de la scène d'abord (SauvegardeAvant « commercants-dehors ») ; Ctrl+Z défait tout ; la scène est marquée modifiée, pas
    //    enregistrée (Ctrl+S) ;
    //  - chaque COMMERÇANT (un PNJ qui vend ou achète : VendeurMenu, Acheteur, horaires d'ouverture) qui est À L'INTÉRIEUR (un toit
    //    au-dessus de lui) sort VERS LA ROUTE la plus proche (ReseauRoutier) : 1,5 m après le bord du toit, tourné vers la rue (les
    //    bâtiments de la carte n'ont pas de Porte : 1er essai, personne n'avait bougé) ;
    //  - pas touchés : ceux qui sont déjà dehors (le marché aux bêtes…), ceux qui vivent leur vie (CerveauPnj : le commerçant du General
    //    Store retournerait à son comptoir), et la banque et l'agence des Fox (banquier, secrétaire, patron : leurs missions passent par
    //    l'intérieur) ;
    //  - la console dit qui a bougé, de combien, et pourquoi les autres non.
    public static class CommercantsDevantBatiment
    {
        static readonly string[] PasCeuxLa = { "Banquier", "SecretaireFox", "PatronFox", "ChefReed" };

        [OutilRanch("Ranch/PNJ/Commerçants : les mettre devant leur bâtiment (carte principale)")]
        public static void Placer()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError("Commerçants devant leur bâtiment : sortir du mode Play d'abord."); return; }
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.name != "CartePrincipale") { Debug.LogError("Commerçants devant leur bâtiment : ouvrir la scène CartePrincipale d'abord."); return; }
            if (scene.isDirty && !EditorUtility.DisplayDialog("Commerçants devant leur bâtiment",
                    "La scène a des changements pas enregistrés. La copie de sécurité prend le fichier enregistré : continuer quand même ?", "Continuer", "Annuler")) return;
            string copie = SauvegardeAvant.Faire("commercants-dehors", scene.path);
            if (copie == null) { Debug.LogError("Commerçants devant leur bâtiment : la copie de sécurité de la scène a échoué : rien n'est touché."); return; }

            Physics.SyncTransforms();
            var reseau = ReseauRoutier.Charge;
            var vus = new HashSet<GameObject>();
            var bilan = new List<string>();
            int bouges = 0;
            Undo.SetCurrentGroupName("Commerçants devant leur bâtiment");
            foreach (var role in Commercants())
            {
                var racine = Racine(role);
                if (!racine || !vus.Add(racine)) continue;
                string nom = NomDe(racine);
                if (System.Array.Exists(PasCeuxLa, n => nom.Contains(n))) { bilan.Add($"{racine.name} : pas touché (banque ou agence des Fox)"); continue; }
                if (racine.GetComponentInChildren<CerveauPnj>(true)) { bilan.Add($"{racine.name} : pas touché (il vit sa vie : il retournerait à son comptoir)"); continue; }
                Vector3 p = racine.transform.position;
                if (!SousUnToit(p)) { bilan.Add($"{racine.name} : déjà dehors"); continue; }
                // 2026-11-29 (1er essai : 0 déplacé, les bâtiments de la carte n'ont pas de Porte) : on part du PNJ VERS LA ROUTE la plus
                // proche et on s'arrête dès qu'on n'est plus sous le toit, puis 1,5 m de plus (le trottoir devant la façade côté rue).
                if (reseau == null || !reseau.PlusProche(p, out _, out float distanceRoute, out _, out Vector3 route))
                { bilan.Add($"{racine.name} : pas de route trouvée (réseau routier) : pas touché"); continue; }
                Vector3 dehors = Vector3.ProjectOnPlane(route - p, Vector3.up);
                if (dehors.sqrMagnitude < 0.01f) { bilan.Add($"{racine.name} : déjà sur la route ?! pas touché"); continue; }
                dehors.Normalize();
                float maxi = Mathf.Min(40f, distanceRoute - 3f);
                float sortie = -1f;
                for (float t = 0.5f; t <= maxi; t += 0.5f)
                    if (!SousUnToit(p + dehors * t)) { sortie = t; break; }
                if (sortie < 0f) { bilan.Add($"{racine.name} : toujours sous un toit jusqu'à la route ({distanceRoute:0} m) : pas touché"); continue; }
                float pas = Mathf.Min(sortie + 1.5f, Mathf.Max(sortie, maxi));
                Vector3 place = p + dehors * pas;
                if (Physics.Raycast(new Vector3(place.x, p.y + 3f, place.z), Vector3.down, out var sol, 8f, ~0, QueryTriggerInteraction.Ignore)) place.y = sol.point.y;
                else place.y = p.y;
                Undo.RecordObject(racine.transform, "Commerçant devant son bâtiment");
                racine.transform.SetPositionAndRotation(place, Quaternion.LookRotation(dehors, Vector3.up));
                bouges++;
                bilan.Add($"{racine.name} : sorti côté rue ({pas:0.0} m ; route à {distanceRoute:0} m)");
            }
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log($"Commerçants devant leur bâtiment : {bouges} déplacé(s) (copie d'avant : {copie} ; Ctrl+Z défait tout ; enregistre avec Ctrl+S) :\n  " + string.Join("\n  ", bilan));
        }

        // Les PNJ qui vendent ou achètent (une fois chacun : leur racine).
        static IEnumerable<Component> Commercants()
        {
            foreach (var v in Object.FindObjectsByType<VendeurMenu>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) yield return v;
            foreach (var a in Object.FindObjectsByType<Acheteur>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) yield return a;
            foreach (var h in Object.FindObjectsByType<HorairesOuverture>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                if (h.GetComponentInParent<VendeurMenu>() || h.GetComponentInChildren<VendeurMenu>() || h.GetComponentInParent<Acheteur>()) yield return h;
        }

        // La racine du PNJ : l'instance de prefab la plus haute qui le contient, sinon l'objet lui-même.
        static GameObject Racine(Component c)
        {
            var r = PrefabUtility.GetOutermostPrefabInstanceRoot(c.gameObject);
            return r ? r : c.gameObject;
        }

        static string NomDe(GameObject racine)
        {
            var source = PrefabUtility.GetCorrespondingObjectFromSource(racine);
            return (source ? source.name + " " : "") + racine.name;
        }

        // Un toit (ou un plafond) au-dessus, à moins de 8 m : il est à l'intérieur.
        static bool SousUnToit(Vector3 p) =>
            Physics.Raycast(p + Vector3.up * 2.2f, Vector3.up, 8f, ~0, QueryTriggerInteraction.Ignore);
    }
}
