using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ranch.Editeur
{
    // Migration (scène ouverte : la carte principale) : des montagnes qui ont du relief à l'écran.
    // - Ombres : le soleil projette ses ombres jusqu'à 1,5 km (réglages URP du projet), les crêtes ombrent les vallées.
    // - Lumière ambiante plus contrastée : les faces à l'ombre sont plus sombres.
    // - Brume plus légère (l'objet Ambiance) : les montagnes ne sont plus délavées.
    // - Montagnes découpées : arêtes et ravines sur les sommets (seulement au-delà de la pente du bord : la zone jouable
    //   ne bouge pas), les sapins posés dessus sont remis sur le sol. Fait une seule fois, même si on la relance.
    // - Neige et roche repeintes : la neige reste sur les sommets, la roche ressort sur les arêtes.
    public static partial class ConstructeurScene
    {
        // Étiquette posée sur le terrain une fois les montagnes découpées (pour ne pas les découper deux fois).
        const string EtiquetteMontagnes = "RanchMontagnesDecoupees";

        [MenuItem("Ranch/Migrations/Montagnes découpées et ombres lointaines")]
        public static void AmeliorerMontagnes()
        {
            var terrain = Object.FindAnyObjectByType<Terrain>();
            if (!terrain || terrain.terrainData.terrainLayers.Length != 7)
            {
                Debug.LogWarning("Ranch : ouvre la carte principale (son terrain « Relief » à 7 couches) avant cette migration.");
                return;
            }
            var faits = new List<string>();
            OmbresLointaines(faits);
            AmbianceContrastee();
            faits.Add("lumière ambiante contrastée");
            var ambiance = Object.FindAnyObjectByType<Ambiance>(FindObjectsInactive.Include);
            if (ambiance)
            {
                Regler(ambiance, "debutBrume", p => p.floatValue = 120f);
                Regler(ambiance, "finBrume", p => p.floatValue = 2600f);
                faits.Add("brume plus légère");
            }
            terrain.shadowCastingMode = ShadowCastingMode.On;

            var donnees = terrain.terrainData;
            var etiquettes = new List<string>(AssetDatabase.GetLabels(donnees));
            if (!etiquettes.Contains(EtiquetteMontagnes))
            {
                DecouperMontagnes(terrain);
                int reposes = ReposerPaysage(terrain);
                etiquettes.Add(EtiquetteMontagnes);
                AssetDatabase.SetLabels(donnees, etiquettes.ToArray());
                faits.Add($"montagnes découpées ({reposes} arbres et rochers reposés)");
            }
            RepeindreMontagnes(terrain);
            faits.Add("neige et roche repeintes");

            EditorUtility.SetDirty(donnees);
            AssetDatabase.SaveAssetIfDirty(donnees);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log($"Ranch : montagnes mises à jour ({string.Join(", ", faits)}). Enregistre la scène.");
        }

        // Remplace la part des montagnes faite avec les crêtes lisses par celle des crêtes d'aujourd'hui (Cretes).
        static void DecouperMontagnes(Terrain terrain)
        {
            var donnees = terrain.terrainData;
            int n = donnees.heightmapResolution;
            var hauteurs = donnees.GetHeights(0, 0, n, n);
            Vector3 origine = terrain.transform.position;
            float pas = donnees.size.x / (n - 1), hauteurMax = donnees.size.y;
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    float x = origine.x + i * pas, z = origine.z + j * pas;
                    float avant = HauteurMontagnes(x, z, CretesLisses);
                    if (avant <= 0f) continue;
                    float ecart = HauteurMontagnes(x, z, Cretes) - avant;
                    hauteurs[j, i] = Mathf.Clamp01(hauteurs[j, i] + ecart / hauteurMax);
                }
            donnees.SetHeights(0, 0, hauteurs);
        }

        // Les arbres et rochers du paysage posés là où le relief a changé, remis sur le sol (comme à leur plantation).
        static int ReposerPaysage(Terrain terrain)
        {
            var paysage = GameObject.Find("Paysage");
            if (!paysage) return 0;
            float origineY = terrain.transform.position.y;
            int reposes = 0;
            foreach (Transform objet in paysage.transform)
            {
                Vector3 position = objet.position;
                if (HorsZone(position.x, position.z) <= LargeurBord) continue;
                position.y = terrain.SampleHeight(position) + origineY - 0.1f;
                objet.position = position;
                reposes++;
            }
            return reposes;
        }
    }
}
