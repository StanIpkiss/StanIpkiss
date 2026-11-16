using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Ranch.Editeur
{
    // « Ranch > PNJ > Poser le boucher (boutique BUTCHER, carte principale) » (2026-11-10, demande de Benjamin : il a ajouté la
    // boucherie à côté de la pizzeria). Sur la scène ouverte (CartePrincipale) :
    //  - copie du fichier de la scène avant (Sauvegardes/CartePrincipale-avant-boucher.unity) ;
    //  - trouve l'enseigne « BUTCHER » (la plus proche d'une enseigne « PIZZA » s'il y en a plusieurs) ;
    //  - pose le boucher (prefab Prefabs/NPC/PnjBoucher, ses prix et paliers dessus, ses horaires) : derrière le comptoir si la
    //    boutique a une pièce aménagée (« PlaceCommercant » à moins de 12 m), sinon sur le trottoir devant la boutique, tourné
    //    vers la rue ; rangé sous « PNJ de Beckwood » ;
    //  - la fiche de vente (MenuVente, sur le canvas de l'interface) si la scène n'en a pas : sans elle, il n'achète rien ;
    //  - relançable : un boucher déjà près de l'enseigne n'est pas reposé (il est sélectionné).
    // La scène est marquée modifiée : Benjamin regarde, déplace s'il veut, et enregistre (Ctrl+S).
    public static partial class ConstructeurScene
    {
        const string EnseigneBoucher = "BUTCHER", EnseignePizza = "PIZZA";
        const string SauvegardeAvantBoucher = "Sauvegardes/CartePrincipale-avant-boucher.unity";

        [OutilRanch("Ranch/PNJ/Poser le boucher (boutique BUTCHER, carte principale)")]
        public static void PoserBoucherCarte()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError("Boucher : sortir du mode Play d'abord."); return; }
            if (scene.name != "CartePrincipale") { Debug.LogError("Boucher : ouvrir la scène CartePrincipale d'abord."); return; }

            var enseigne = TrouverEnseigne(EnseigneBoucher, EnseignePizza);
            if (!enseigne) { Debug.LogError($"Boucher : aucune enseigne « {EnseigneBoucher} » dans la scène."); return; }

            foreach (var b in Object.FindObjectsByType<Boucher>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (Vector3.Distance(b.transform.position, enseigne.position) < 25f)
                {
                    Debug.Log($"Boucher : déjà posé devant « {EnseigneBoucher} » ({b.name}) : rien de fait.", b);
                    Selection.activeGameObject = b.gameObject;
                    EditorGUIUtility.PingObject(b.gameObject);
                    return;
                }

            if (!string.IsNullOrEmpty(scene.path) && File.Exists(scene.path))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(SauvegardeAvantBoucher));
                File.Copy(scene.path, SauvegardeAvantBoucher, true);
            }

            var faits = new List<string>();
            var reglages = ChargerOuCreerReglages();

            // la fiche de vente d'abord (le boucher s'y relie en naissant)
            if (!Object.FindAnyObjectByType<MenuVente>(FindObjectsInactive.Include))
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
                    var menu = new GameObject("MenuVente").AddComponent<MenuVente>();
                    Undo.RegisterCreatedObjectUndo(menu.gameObject, "Fiche de vente");
                    Lier(menu, "reglages", reglages);
                    ConstruireFicheVente(racineCanvas, menu);
                    faits.Add("fiche de vente ajoutée à l'interface");
                }
                else Debug.LogWarning("Boucher : pas d'interface (InterfaceJeu) dans la scène : fiche de vente non ajoutée, il n'achètera rien.");
            }

            // sa place : derrière le comptoir si la boutique est aménagée, sinon devant elle sur le trottoir
            Vector3 position, regarde;
            var comptoir = PlaceCommercantPres(enseigne.position, 12f);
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
                faits.Add("sur le trottoir devant la boutique, tourné vers la rue (la boutique n'a pas de pièce aménagée)");
            }

            var boucher = ConstruireBoucher(null, reglages, position, regarde);
            Undo.RegisterCreatedObjectUndo(boucher.gameObject, "Boucher");
            var racine = GameObject.Find("PNJ de Beckwood");
            if (!racine)
            {
                racine = new GameObject("PNJ de Beckwood");
                Undo.RegisterCreatedObjectUndo(racine, "PNJ de Beckwood");
            }
            boucher.transform.SetParent(racine.transform, true);
            faits.AddRange(DonnerHorairesAuxCommercants());

            EditorSceneManager.MarkSceneDirty(scene);
            Selection.activeGameObject = boucher.gameObject;
            EditorGUIUtility.PingObject(boucher.gameObject);
            if (SceneView.lastActiveSceneView) SceneView.lastActiveSceneView.Frame(new Bounds(position + Vector3.up, Vector3.one * 6f), false);
            Debug.Log($"Boucher posé ({string.Join(", ", faits)}) à {position}. Copie de la scène d'avant : {SauvegardeAvantBoucher}. " +
                      "Le déplacer si besoin, puis enregistrer la scène (Ctrl+S).", boucher);
        }

        // L'enseigne dont le texte est exactement « texte » ; s'il y en a plusieurs, la plus proche d'une enseigne « voisine ».
        static Transform TrouverEnseigne(string texte, string voisine)
        {
            var trouvees = new List<Transform>();
            var voisines = new List<Transform>();
            foreach (var t in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                string s = (t.text ?? "").Trim();
                if (string.Equals(s, texte, System.StringComparison.OrdinalIgnoreCase)) trouvees.Add(t.transform);
                else if (string.Equals(s, voisine, System.StringComparison.OrdinalIgnoreCase)) voisines.Add(t.transform);
            }
            foreach (var t in Object.FindObjectsByType<TextMesh>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (string.Equals((t.text ?? "").Trim(), texte, System.StringComparison.OrdinalIgnoreCase)) trouvees.Add(t.transform);
            if (trouvees.Count <= 1 || voisines.Count == 0) return trouvees.Count > 0 ? trouvees[0] : null;
            Transform meilleure = null;
            float meilleur = float.MaxValue;
            foreach (var e in trouvees)
                foreach (var v in voisines)
                {
                    float d = Vector3.Distance(e.position, v.position);
                    if (d < meilleur) { meilleur = d; meilleure = e; }
                }
            return meilleure;
        }

        static Transform PlaceCommercantPres(Vector3 point, float rayon)
        {
            Transform meilleure = null;
            float meilleur = rayon;
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (t.name != "PlaceCommercant") continue;
                var a = t.position; a.y = point.y;
                float d = Vector3.Distance(a, point);
                if (d < meilleur) { meilleur = d; meilleure = t; }
            }
            return meilleure;
        }

        // Le sol sous ce point (à hauteur d'enseigne) : le plus haut collider non trigger touché à plus de 2 m sous elle (pas
        // l'auvent), sinon le terrain.
        static Vector3 Sol(Vector3 point)
        {
            Physics.SyncTransforms();
            float plafond = point.y - 2f;
            bool trouve = false;
            float haut = float.MinValue;
            foreach (var h in Physics.RaycastAll(new Vector3(point.x, point.y + 1f, point.z), Vector3.down, 60f, ~0, QueryTriggerInteraction.Ignore))
                if (h.point.y < plafond && h.point.y > haut) { haut = h.point.y; trouve = true; }
            if (trouve) return new Vector3(point.x, haut, point.z);
            var terrain = Terrain.activeTerrain;
            if (terrain) point.y = terrain.SampleHeight(point) + terrain.transform.position.y;
            return point;
        }
    }
}
