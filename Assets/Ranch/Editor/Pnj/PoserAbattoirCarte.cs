using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Ranch.Editeur
{
    // « Ranch > PNJ > Poser l'abattoir (boutique Slaughterhouse, carte principale) » (2026-11-10, demande de Benjamin : « on va s'occuper de
    // l'abattoir ; mettre le PNJ de l'abattoir »). Même recette que le boucher (PoserBoucherCarte), sur la scène ouverte (CartePrincipale) :
    //  - copie du fichier de la scène avant (Sauvegardes/CartePrincipale-avant-abattoir.unity) ;
    //  - trouve l'enseigne « Slaughterhouse » (la plus proche de « BUTCHER » s'il y en a plusieurs) et SON bâtiment (le parent qui a la
    //    pièce « PieceRdc » : les commerces sont déjà aménagés, porte + pièce + comptoir, migration « Commerces : porte et pièce ») ;
    //  - pose l'abattoir (prefab Prefabs/NPC/PnjAbattoir, ses prix dessus) derrière le comptoir de CE bâtiment (« PlaceCommercant »),
    //    sinon sur le trottoir devant l'enseigne ; rangé sous « PNJ de Beckwood », avec ses horaires ;
    //  - la fiche de vente (MenuVente) si la scène n'en a pas : sans elle, il n'achète rien ;
    //  - relançable : un abattoir déjà près de l'enseigne n'est pas reposé (il est sélectionné).
    // La scène est marquée modifiée : Benjamin regarde, déplace s'il veut, et enregistre (Ctrl+S).
    public static partial class ConstructeurScene
    {
        const string EnseigneAbattoir = "Slaughterhouse";
        const string SauvegardeAvantAbattoir = "Sauvegardes/CartePrincipale-avant-abattoir.unity";

        [OutilRanch("Ranch/PNJ/Poser l'abattoir (boutique Slaughterhouse, carte principale)")]
        public static void PoserAbattoirCarte()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError("Abattoir : sortir du mode Play d'abord."); return; }
            if (scene.name != "CartePrincipale") { Debug.LogError("Abattoir : ouvrir la scène CartePrincipale d'abord."); return; }
            if (!TrouverPrefab(PrefabAbattoir)) { Debug.LogError($"Abattoir : prefab {PrefabAbattoir} introuvable (Prefabs/NPC)."); return; }

            var enseigne = TrouverEnseigne(EnseigneAbattoir, EnseigneBoucher);
            if (!enseigne) { Debug.LogError($"Abattoir : aucune enseigne « {EnseigneAbattoir} » dans la scène."); return; }

            foreach (var a in Object.FindObjectsByType<Abattoir>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (Vector3.Distance(a.transform.position, enseigne.position) < 25f)
                {
                    Debug.Log($"Abattoir : déjà posé devant « {EnseigneAbattoir} » ({a.name}) : rien de fait.", a);
                    Selection.activeGameObject = a.gameObject;
                    EditorGUIUtility.PingObject(a.gameObject);
                    return;
                }

            if (!string.IsNullOrEmpty(scene.path) && File.Exists(scene.path))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(SauvegardeAvantAbattoir));
                File.Copy(scene.path, SauvegardeAvantAbattoir, true);
            }

            var faits = new System.Collections.Generic.List<string>();
            var reglages = ChargerOuCreerReglages();

            // la fiche de vente d'abord (l'abattoir s'y relie en naissant)
            var menu = Object.FindAnyObjectByType<MenuVente>(FindObjectsInactive.Include);
            if (!menu)
            {
                var interfaceJeu = Object.FindAnyObjectByType<InterfaceJeu>(FindObjectsInactive.Include);
                var canvas = interfaceJeu ? (interfaceJeu.GetComponentInParent<Canvas>(true) ?? interfaceJeu.GetComponentInChildren<Canvas>(true)) : null;
                if (canvas)
                {
                    var racineCanvas = canvas.rootCanvas ? canvas.rootCanvas.transform : canvas.transform;
                    if (!Object.FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>(FindObjectsInactive.Include))
                        Undo.RegisterCreatedObjectUndo(new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem),
                            typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule)), "EventSystem");
                    if (!racineCanvas.GetComponent<GraphicRaycaster>()) Undo.AddComponent<GraphicRaycaster>(racineCanvas.gameObject);
                    menu = new GameObject("MenuVente").AddComponent<MenuVente>();
                    Undo.RegisterCreatedObjectUndo(menu.gameObject, "Fiche de vente");
                    Lier(menu, "reglages", reglages);
                    ConstruireFicheVente(racineCanvas, menu);
                    faits.Add("fiche de vente ajoutée à l'interface");
                }
                else Debug.LogWarning("Abattoir : pas d'interface (InterfaceJeu) dans la scène : fiche de vente non ajoutée, il n'achètera rien.");
            }

            // sa place : derrière le comptoir de SON bâtiment (pas celui du voisin), sinon devant la boutique sur le trottoir
            Vector3 position, regarde;
            var comptoir = PlaceCommercantDuBatiment(enseigne) ?? PlaceCommercantPres(enseigne.position, 12f);
            if (comptoir)
            {
                position = comptoir.position;
                regarde = comptoir.position + comptoir.forward;
                faits.Add("derrière le comptoir");
            }
            else
            {
                Vector3 dehors = -enseigne.forward;   // le côté lisible d'une enseigne regarde vers -Z : la rue
                dehors.y = 0f;
                if (dehors.sqrMagnitude < 0.01f) dehors = Vector3.forward;
                dehors.Normalize();
                position = Sol(enseigne.position + dehors * 2.2f);
                regarde = position + dehors;
                faits.Add("sur le trottoir devant la boutique, tourné vers la rue (pas de pièce aménagée trouvée)");
            }

            var abattoir = ConstruireAcheteur(null, reglages, Object.FindAnyObjectByType<Remorque>(), menu, position, regarde);
            Undo.RegisterCreatedObjectUndo(abattoir.gameObject, "Abattoir");
            var racine = GameObject.Find("PNJ de Beckwood");
            if (!racine)
            {
                racine = new GameObject("PNJ de Beckwood");
                Undo.RegisterCreatedObjectUndo(racine, "PNJ de Beckwood");
            }
            abattoir.SetParent(racine.transform, true);
            faits.AddRange(DonnerHorairesAuxCommercants());

            EditorSceneManager.MarkSceneDirty(scene);
            Selection.activeGameObject = abattoir.gameObject;
            EditorGUIUtility.PingObject(abattoir.gameObject);
            if (SceneView.lastActiveSceneView) SceneView.lastActiveSceneView.Frame(new Bounds(position + Vector3.up, Vector3.one * 6f), false);
            Debug.Log($"Abattoir posé ({string.Join(", ", faits)}) à {position}. Copie de la scène d'avant : {SauvegardeAvantAbattoir}. " +
                      "Le déplacer si besoin, puis enregistrer la scène (Ctrl+S).", abattoir);
        }

        // La place du commerçant du bâtiment qui porte cette enseigne : le premier parent qui a une pièce aménagée (« PieceRdc »).
        static Transform PlaceCommercantDuBatiment(Transform enseigne)
        {
            for (var t = enseigne.parent; t; t = t.parent)
            {
                var place = t.Find("PieceRdc/PlaceCommercant");
                if (place) return place;
            }
            return null;
        }
    }
}
