using System.IO;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Les retouches du terrain à la main (2026-11-07, Benjamin : « si je fais une retouche tu peux save ? ») : les passes de la carte (« Refaire les
    // montagnes », « Tout refaire ») repartent d'une copie du relief et recalculent tout, ce qui effaçait ce qui était sculpté à la main.
    //  - À la fin de chaque passe, le terrain qu'elle a calculé est gardé (Sauvegardes/Relief-sans-retouches.bin).
    //  - Au début de la passe suivante, ce qui en diffère, ce sont les retouches : elles sont gardées (Relief-retouches.bin, toutes, anciennes comprises).
    //  - À la fin de la passe, elles sont remises par-dessus le nouveau terrain ; le paysage et les bêtes posés dessus suivent.
    // Il faut une passe faite avec ce code avant la première retouche (sans terrain de référence, rien n'est gardé). « Oublier mes retouches » les efface.
    public static partial class ConstructeurScene
    {
        const string FichierSansRetouches = "Relief-sans-retouches.bin", FichierRetouches = "Relief-retouches.bin", FichierAvantPasse = "Relief-avant-derniere-passe.bin";

        static Terrain TerrainDeLaCarte()
        {
            var objet = GameObject.Find("Relief");
            return objet ? objet.GetComponent<Terrain>() : null;
        }

        static float[,] LireHauteurs(string chemin, int n)
        {
            if (!File.Exists(chemin) || new FileInfo(chemin).Length != (long)n * n * 4) return null;
            var h = new float[n, n];
            using (var lecteur = new BinaryReader(new BufferedStream(File.OpenRead(chemin))))
                for (int j = 0; j < n; j++)
                    for (int i = 0; i < n; i++) h[j, i] = lecteur.ReadSingle();
            return h;
        }

        static void EcrireHauteurs(string chemin, float[,] h)
        {
            int n = h.GetLength(0);
            using (var ecrivain = new BinaryWriter(new BufferedStream(File.Create(chemin))))
                for (int j = 0; j < n; j++)
                    for (int i = 0; i < n; i++) ecrivain.Write(h[j, i]);
        }

        // Au début d'une passe, avant tout : les retouches = le terrain actuel moins celui que la dernière passe avait calculé.
        static void GarderRetouches()
        {
            var terrain = TerrainDeLaCarte();
            if (!terrain) return;
            var donnees = terrain.terrainData;
            int n = donnees.heightmapResolution;
            var actuel = donnees.GetHeights(0, 0, n, n);
            // Toujours, avant tout : une copie complète du terrain tel qu'il est (2026-11-07 : des sculptures ont été perdues, prises pour la référence
            // puis écrasées par la passe ; il n'en restait aucune copie). « Revenir au terrain d'avant la dernière passe » la remet.
            EcrireHauteurs(CheminSauvegardeSud(FichierAvantPasse), actuel);
            var reference = LireHauteurs(CheminSauvegardeSud(FichierSansRetouches), n);
            if (reference == null)
            {
                Debug.Log("Ranch : pas encore de terrain de référence : les retouches à la main seront gardées à partir de la prochaine passe (le terrain d'avant est copié).");
                return;
            }
            var retouches = new float[n, n];
            int cases = 0;
            float plus = 0f;
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    float d = actuel[j, i] - reference[j, i];
                    if (Mathf.Abs(d) < 1e-5f) continue;
                    retouches[j, i] = d;
                    cases++;
                    plus = Mathf.Max(plus, Mathf.Abs(d));
                }
            string chemin = CheminSauvegardeSud(FichierRetouches);
            if (cases == 0)
            {
                if (File.Exists(chemin)) File.Delete(chemin);
                Debug.Log("Ranch : aucune retouche du terrain à la main.");
                return;
            }
            EcrireHauteurs(chemin, retouches);
            Debug.Log($"Ranch : retouches du terrain à la main gardées : {cases} cases, jusqu'à {plus * donnees.size.y:0.0} m.");
        }

        // À la fin d'une passe : son terrain devient la référence, puis les retouches y sont remises.
        static void RemettreRetouches()
        {
            var terrain = TerrainDeLaCarte();
            if (!terrain) return;
            var donnees = terrain.terrainData;
            int n = donnees.heightmapResolution;
            var calcule = donnees.GetHeights(0, 0, n, n);
            EcrireHauteurs(CheminSauvegardeSud(FichierSansRetouches), calcule);
            var retouches = LireHauteurs(CheminSauvegardeSud(FichierRetouches), n);
            if (retouches == null) return;

            var objets = ObjetsSurLeSolDe(-1000f, 1500f, -700f, 1500f);
            var ancienSol = new float[objets.Count];
            for (int k = 0; k < objets.Count; k++) ancienSol[k] = terrain.SampleHeight(objets[k].position);
            var final = new float[n, n];
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++) final[j, i] = Mathf.Clamp01(calcule[j, i] + retouches[j, i]);
            donnees.SetHeights(0, 0, final);
            terrain.Flush();
            int recales = 0;
            for (int k = 0; k < objets.Count; k++)
            {
                float d = terrain.SampleHeight(objets[k].position) - ancienSol[k];
                if (Mathf.Abs(d) < 0.01f) continue;
                objets[k].position += Vector3.up * d;
                recales++;
            }
            EditorUtility.SetDirty(donnees);
            AssetDatabase.SaveAssetIfDirty(donnees);
            Debug.Log($"Ranch : retouches du terrain à la main remises ({recales} objets du paysage recalés).");
        }

        // (La commande « le terrain actuel sert de référence » est retirée le 2026-11-07 : cliquée après avoir sculpté, elle faisait prendre les
        // sculptures pour le calcul des passes, et la passe suivante les effaçait. La référence vient maintenant toujours d'une passe.)

        // Si une passe a abîmé le terrain : il revient tel qu'il était juste avant elle (sculptures comprises). Le paysage n'est pas recalé.
        [OutilRanch("Ranch/Outils/Terrain : revenir au terrain d'avant la dernière passe")]
        static void RevenirAvantPasse()
        {
            var terrain = TerrainDeLaCarte();
            if (!terrain)
            {
                Debug.LogWarning("Ranch : pas de terrain « Relief » dans la scène ouverte (ouvre CartePrincipale).");
                return;
            }
            var donnees = terrain.terrainData;
            var avant = LireHauteurs(CheminSauvegardeSud(FichierAvantPasse), donnees.heightmapResolution);
            if (avant == null)
            {
                Debug.LogWarning("Ranch : pas de copie du terrain d'avant la dernière passe.");
                return;
            }
            Undo.RegisterCompleteObjectUndo(donnees, "Terrain d'avant la dernière passe");
            donnees.SetHeights(0, 0, avant);
            terrain.Flush();
            EditorUtility.SetDirty(donnees);
            Debug.Log("Ranch : le terrain est revenu à son état d'avant la dernière passe (sculptures comprises). Ctrl + Z pour annuler.");
        }

        [OutilRanch("Ranch/Outils/Terrain : oublier mes retouches à la main")]
        static void OublierRetouches()
        {
            string chemin = CheminSauvegardeSud(FichierRetouches);
            if (File.Exists(chemin)) File.Delete(chemin);
            Debug.Log("Ranch : retouches à la main oubliées : la prochaine passe ne les remettra pas (le terrain actuel ne change pas d'ici là).");
        }
    }
}
