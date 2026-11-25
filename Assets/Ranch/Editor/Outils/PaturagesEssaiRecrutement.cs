using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // Les PÂTURAGES de la scène d'essai du recrutement (2026-11-24, Benjamin : « peux-tu ajouter tous les pâturages actuels ? je vais
    // tester pour voir s'il réussit à automatiser ») : TerrainNiveau1 à 4, trois vaches dans chacun (elles vident l'abreuvoir et le
    // râtelier), une grange et trois brouettes (une par candidat), l'écurie et ses chevaux. « Ton terrain » s'agrandit pour tout contenir.
    // Ajoutés une seule fois (EssaiRecrutement.VersionPaturages), après une copie de la scène dans Sauvegardes/Scenes-essai/.
    // Les objets déjà posés (maison, poulailler, source, candidats, joueur) ne bougent pas.
    public static partial class ConstructeurScene
    {
        static readonly Vector3 CentreTerrainEssai = new Vector3(0f, 0f, -15f);
        static readonly Vector2 TailleTerrainEssai = new Vector2(92f, 62f);
        const int VachesParPaturageEssai = 3;

        // Version 2 (2026-11-24, Benjamin : « tu as mis 2 pâturages pareil, laisse-en 1 et ajoute les chevaux » ; « les brouettes à l'extérieur, je
        // ne veux pas ») : plus de niveau 3 (18 × 14 et 20 × 16 se ressemblaient), l'écurie et ses quatre chevaux à sa place, les brouettes
        // dans la grange.
        // Version 3 (2026-11-25) : un coffre par box (dans le prefab BoxEcurie).
        const int VersionPaturagesEssai = 3;

        // Les brouettes dans la grange, côte à côte au fond à droite : la place devant le stock et la planche du pick-up restent libres.
        static Vector3 PlaceBrouetteEssai(int i) => new Vector3(21.4f + i * 1.1f, 0f, -16f);

        // Vrai si la scène a changé.
        static bool AjouterPaturagesEssai()
        {
            var essai = Object.FindAnyObjectByType<EssaiRecrutement>();
            if (!essai || essai.VersionPaturages >= VersionPaturagesEssai) return false;
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            AjouterCoffresAuxBox();
            if (essai.VersionPaturages == 2)
            {
                Regler(essai, "versionPaturages", p => p.intValue = VersionPaturagesEssai);
                EditorSceneManager.MarkSceneDirty(scene);
                return true;
            }
            CopierSceneEssai(scene.path);

            if (!Object.FindAnyObjectByType<Paturage>(FindObjectsInactive.Include))
            {
                AgrandirTerrainEssai();
                // Autour d'une cour (z de −28 à −11) : les deux grands au nord, barrière au sud ; les petits au sud, barrière au nord.
                PoserPaturageEssai(scene, 4, new Vector3(-29f, 0f, 2f), 0f);
                PoserPaturageEssai(scene, 3, new Vector3(32f, 0f, 3f), 0f);
                PoserPaturageEssai(scene, 2, PlaceNiveau2Essai, 180f);
                PoserPaturageEssai(scene, 1, new Vector3(13f, 0f, -33f), 180f);
                PoserGrangeEssai(scene);
            }
            else
            {
                // celles qui sont encore là où je les avais posées (dehors) : une brouette déplacée à la main n'est pas touchée
                foreach (var b in Object.FindObjectsByType<Brouette>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    for (int i = 0; i < 3; i++)
                        if ((b.transform.position - new Vector3(5f + i * 2f, 0f, -15f)).sqrMagnitude < 0.01f)
                        {
                            b.transform.position = PlaceBrouetteEssai(i);
                            break;
                        }
            }
            PoserChevauxEssai(scene);

            // l'eau : la source de la scène ; une seulement s'il n'y en a pas
            if (!Object.FindAnyObjectByType<Source>(FindObjectsInactive.Include))
            {
                var prefab = TrouverPrefab("Source");
                if (prefab) ((GameObject)PrefabUtility.InstantiatePrefab(prefab, scene)).transform.position = new Vector3(13.5f, 0f, -4.2f);
                else Debug.LogWarning("Essai du recrutement : pas de prefab Source : pas d'eau à prendre.");
            }

            Regler(essai, "versionPaturages", p => p.intValue = VersionPaturagesEssai);
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("Essai du recrutement : 4 pâturages (niveaux 1 à 4) avec leurs vaches, une grange et ses 3 brouettes, une écurie et ses chevaux.");
            return true;
        }

        // (2026-11-25 : le 18 × 14 m est supprimé ; les pâturages vont de 1 à 4)
        static readonly Vector3 PlaceNiveau2Essai = new Vector3(-7f, 0f, -36f);

        // L'écurie du jeu (4 box, porte vers la cour), un cheval dans chaque box.
        static void PoserChevauxEssai(UnityEngine.SceneManagement.Scene scene)
        {
            var prefab = TrouverPrefab(PrefabEcurie);
            var modele = TrouverPrefab(PrefabCheval);
            if (!prefab || !modele) { Debug.LogWarning("Essai du recrutement : pas de prefab Ecurie ou Cheval."); return; }
            var ecurie = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            ecurie.transform.SetPositionAndRotation(new Vector3(-30f, 0f, -35f), Quaternion.identity);
            foreach (var box in ecurie.GetComponentsInChildren<BoxCheval>(true))
            {
                var cheval = (GameObject)PrefabUtility.InstantiatePrefab(modele, scene);
                cheval.name = $"Cheval{box.name}";
                cheval.transform.SetPositionAndRotation(box.transform.TransformPoint(new Vector3(0f, 0.05f, 0.4f)), box.transform.rotation);
            }
        }

        static void CopierSceneEssai(string chemin)
        {
            if (string.IsNullOrEmpty(chemin) || !File.Exists(chemin)) return;
            const string dossier = "Sauvegardes/Scenes-essai";
            Directory.CreateDirectory(dossier);
            string copie = $"{dossier}/{Path.GetFileNameWithoutExtension(chemin)}_{System.DateTime.Now:yyyy-MM-dd_HHmmss}.unity";
            File.Copy(chemin, copie, true);
            Debug.Log($"Essai du recrutement : copie de la scène avant l'ajout des pâturages : {copie}");
        }

        // « Ton terrain » : sa zone recentrée et agrandie, ses piquets reposés sur la nouvelle limite, et la vue du PC qui peut reculer assez
        // pour tout montrer (réglages de cette scène seulement).
        static void AgrandirTerrainEssai()
        {
            foreach (var zone in Object.FindObjectsByType<ZoneRanch>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (zone.name != "Zone de ton terrain") continue;
                var t = zone.transform;
                Material bois = null, tete = null;
                for (int i = t.childCount - 1; i >= 0; i--)
                {
                    var enfant = t.GetChild(i);
                    if (enfant.name != "Piquet") continue;
                    var rendus = enfant.GetComponentsInChildren<Renderer>(true);
                    if (rendus.Length >= 2) { bois = rendus[0].sharedMaterial; tete = rendus[1].sharedMaterial; }
                    Object.DestroyImmediate(enfant.gameObject);
                }
                t.SetPositionAndRotation(CentreTerrainEssai, Quaternion.identity);
                Regler(zone, "taille", p => p.vector2Value = TailleTerrainEssai);
                float x = TailleTerrainEssai.x / 2f, z = TailleTerrainEssai.y / 2f;
                var coins = new[] { new Vector3(-x, 0f, -z), new Vector3(x, 0f, -z), new Vector3(x, 0f, z), new Vector3(-x, 0f, z) };
                for (int c = 0; bois && tete && c < 4; c++)
                {
                    Vector3 a = coins[c], b = coins[(c + 1) % 4];
                    int nombre = Mathf.Max(1, Mathf.RoundToInt(Vector3.Distance(a, b) / 6f));
                    for (int i = 0; i < nombre; i++)
                        PoserPiquet(t, t.TransformPoint(Vector3.Lerp(a, b, i / (float)nombre)), bois, tete, false);
                }
                foreach (var poste in Object.FindObjectsByType<PosteDeGestion>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    if (poste.Zone == zone)
                        Regler(poste, "limitesHauteur", p => p.vector2Value = new Vector2(p.vector2Value.x, Mathf.Max(p.vector2Value.y, 140f)));
            }
        }

        static void PoserPaturageEssai(UnityEngine.SceneManagement.Scene scene, int niveau, Vector3 position, float rotationY)
        {
            var prefab = TrouverPrefab(NomPrefabTerrain(niveau));
            if (!prefab) { Debug.LogWarning($"Essai du recrutement : pas de prefab {NomPrefabTerrain(niveau)}."); return; }
            var objet = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            objet.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, rotationY, 0f));
            var paturage = objet.GetComponent<Paturage>();

            var modele = TrouverPrefab("Vache");
            if (!modele || !paturage) { Debug.LogWarning("Essai du recrutement : pas de prefab Vache : le pâturage reste vide."); return; }
            int nombre = Mathf.Min(VachesParPaturageEssai, paturage.CapaciteBetes);
            for (int i = 0; i < nombre; i++)
            {
                var vache = (GameObject)PrefabUtility.InstantiatePrefab(modele, scene);
                var local = new Vector3((i - (nombre - 1) / 2f) * 2.5f, 0f, paturage.Taille.y * 0.15f);
                vache.transform.SetPositionAndRotation(paturage.transform.TransformPoint(local), Quaternion.Euler(0f, 70f * i, 0f));
                var bovin = vache.GetComponent<Bovin>();
                if (bovin) Lier(bovin, "paturage", paturage);
            }
        }

        // La grange, ouverte au sud (vers la cour), pleine de foin moyen ; les brouettes dedans (PlaceBrouetteEssai).
        static void PoserGrangeEssai(UnityEngine.SceneManagement.Scene scene)
        {
            var prefab = TrouverPrefab("Grange");
            if (!prefab) { Debug.LogWarning("Essai du recrutement : pas de prefab Grange : pas de foin."); return; }
            var objet = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            objet.transform.SetPositionAndRotation(new Vector3(18f, 0f, -17f), Quaternion.Euler(0f, 90f, 0f));
            var grange = objet.GetComponentInChildren<Grange>(true);
            var foin = AssetDatabase.LoadAssetAtPath<Nourriture>($"{DossierNourritures}/FoinMoyen.asset");
            if (grange && foin) Lier(grange, "nourritureDepart", foin);

            var modele = TrouverPrefab("Brouette");
            if (!modele || !grange || !grange.EmplacementBrouette) { Debug.LogWarning("Essai du recrutement : pas de brouette posée."); return; }
            for (int i = 0; i < 3; i++)
            {
                var b = (GameObject)PrefabUtility.InstantiatePrefab(modele, scene);
                b.transform.SetPositionAndRotation(PlaceBrouetteEssai(i), Quaternion.LookRotation(Vector3.back));
                var brouette = b.GetComponent<Brouette>();
                if (!brouette) continue;
                Regler(brouette, "emplacements", p =>
                {
                    p.arraySize = 1;
                    p.GetArrayElementAtIndex(0).objectReferenceValue = grange.EmplacementBrouette;
                });
            }
        }
    }
}
