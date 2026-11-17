using System.IO;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Les retouches du terrain à la main (2026-11-07, Benjamin : « si je fais une retouche tu peux save ? ») : les passes de la carte (« Refaire les
    // montagnes », « Tout refaire ») repartent d'une copie du relief et recalculent tout, ce qui effaçait ce qui était sculpté à la main.
    //  - À la fin de chaque passe, le terrain qu'elle a calculé est gardé (Sauvegardes/Relief-sans-retouches.bin).
    //  - Au début de la passe suivante, ce qui en diffère, ce sont les retouches : elles sont gardées (Relief-retouches.bin, toutes, anciennes comprises),
    //    puis le terrain est remis à cette référence, sans retouches, pour que les passes calculent (et gardent leurs bases) sans elles.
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
        // (Aussi appelée par « Construire la carte principale », sur le Relief.asset, avant d'ouvrir la nouvelle scène.)
        // Rend le terrain de référence (sans les retouches), ou null s'il n'y en a pas (ou pas de la bonne taille).
        static float[,] GarderRetouches(TerrainData donnees)
        {
            // 2026-11-17 (audit) : les fichiers des retouches sont réécrits ici à chaque passe ; leur version d'avant est d'abord copiée
            // (Sauvegardes/Avant-retouches-terrain_<date>/). Si la copie échoue, l'erreur arrête la passe avant qu'elle ne touche à rien.
            SauvegardeAvant.Faire("retouches-terrain", CheminSauvegardeSud(FichierAvantPasse), CheminSauvegardeSud(FichierRetouches),
                CheminSauvegardeSud(FichierSansRetouches));
            int n = donnees.heightmapResolution;
            var actuel = donnees.GetHeights(0, 0, n, n);
            // Toujours, avant tout : une copie complète du terrain tel qu'il est (2026-11-07 : des sculptures ont été perdues, prises pour la référence
            // puis écrasées par la passe ; il n'en restait aucune copie). « Revenir au terrain d'avant la dernière passe » la remet.
            EcrireHauteurs(CheminSauvegardeSud(FichierAvantPasse), actuel);
            var reference = LireHauteurs(CheminSauvegardeSud(FichierSansRetouches), n);
            if (reference == null)
            {
                Debug.Log("Ranch : pas encore de terrain de référence : les retouches à la main seront gardées à partir de la prochaine passe (le terrain d'avant est copié).");
                return null;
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
                return reference;
            }
            EcrireHauteurs(chemin, retouches);
            Debug.Log($"Ranch : retouches du terrain à la main gardées : {cases} cases, jusqu'à {plus * donnees.size.y:0.0} m.");
            return reference;
        }

        // Pose ces hauteurs sur tout le terrain ; le paysage et les bêtes posés dessus suivent le sol. Rend le nombre d'objets recalés.
        static int PoserHauteursRecalees(Terrain terrain, float[,] hauteurs)
        {
            var objets = ObjetsSurLeSolDe(-1000f, 1500f, -700f, 1500f);
            var ancienSol = new float[objets.Count];
            for (int k = 0; k < objets.Count; k++) ancienSol[k] = terrain.SampleHeight(objets[k].position);
            terrain.terrainData.SetHeights(0, 0, hauteurs);
            terrain.Flush();
            int recales = 0;
            for (int k = 0; k < objets.Count; k++)
            {
                float d = terrain.SampleHeight(objets[k].position) - ancienSol[k];
                if (Mathf.Abs(d) < 0.01f) continue;
                objets[k].position += Vector3.up * d;
                recales++;
            }
            return recales;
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

            var final = new float[n, n];
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++) final[j, i] = Mathf.Clamp01(calcule[j, i] + retouches[j, i]);
            int recales = PoserHauteursRecalees(terrain, final);
            EditorUtility.SetDirty(donnees);
            AssetDatabase.SaveAssetIfDirty(donnees);
            Debug.Log($"Ranch : retouches du terrain à la main remises ({recales} objets du paysage recalés).");
        }

        // Une chaîne de passes entre GarderRetouches et RemettreRetouches (2026-11-17, audit). « herbe » : garder aussi l'herbe peinte
        // (remise par SemerHerbeCarte, plus loin dans la chaîne).
        // 2026-11-17 (relecture) : sculptures doublées. Les passes capturent leur « base » (sud, désert, tunnel, finition) sur le terrain
        // tel qu'il est : avec les sculptures S dedans, puis RemettreRetouches ajoutait S une deuxième fois (après une reconstruction, ou
        // « Tout retirer » sans base posée). Maintenant, juste après GarderRetouches, le terrain est remis à la référence (le dernier terrain
        // calculé, sans S) : les passes ne voient jamais les sculptures, et S n'est ajouté qu'une fois, à la fin.
        static string AvecRetouches(System.Func<string> passes, bool herbe)
        {
            var terrain = TerrainDeLaCarte();
            float[,] reference = terrain ? GarderRetouches(terrain.terrainData) : null;
            if (herbe) GarderRetouchesHerbe();   // la peinture d'herbe à la main, avant que routes et désert ne touchent l'herbe (2026-11-09)
            // (GarderRetouches ne rend la référence que si elle a la taille du terrain.)
            bool remisALaReference = reference != null;
            if (remisALaReference)
            {
                int recales = PoserHauteursRecalees(terrain, reference);
                Debug.Log($"Ranch : terrain remis au dernier terrain calculé (sans les retouches à la main) avant les passes ({recales} objets recalés).");
            }
            string bilan;
            try
            {
                bilan = passes();
            }
            catch
            {
                // Le terrain remis à la référence : il est maintenant « ce que les passes ont calculé jusqu'à l'erreur », sans sculptures, et les
                // fichiers de base des passes décrivent ce même état. Il devient la référence et les sculptures sont remises dessus : tout
                // reste cohérent pour la passe suivante (rien n'est doublé). Sans référence, le terrain contient peut-être les sculptures :
                // il revient tel qu'il était avant la passe (Relief-avant-derniere-passe.bin), sans rien ajouter.
                Debug.LogError(remisALaReference
                    ? "Ranch : une passe du relief s'est arrêtée sur une erreur : les retouches à la main sont remises sur le terrain tel que la passe l'a laissé " +
                      "(copies d'avant dans Sauvegardes/Avant-passe-relief_<date>/ et Avant-retouches-terrain_<date>/)."
                    : "Ranch : une passe du relief s'est arrêtée sur une erreur : le terrain revient tel qu'il était avant la passe " +
                      "(copies d'avant dans Sauvegardes/Avant-passe-relief_<date>/ et Avant-retouches-terrain_<date>/).");
                try
                {
                    if (remisALaReference) RemettreRetouches();
                    else RemettreTerrainAvantPasse(terrain);
                }
                catch (System.Exception e) { Debug.LogException(e); }
                throw;
            }
            RemettreRetouches();
            return bilan;
        }

        // Le terrain d'avant la passe (copié par GarderRetouches), paysage recalé. Sans copie de la bonne taille : rien ne bouge.
        static void RemettreTerrainAvantPasse(Terrain terrain)
        {
            if (!terrain) return;
            var donnees = terrain.terrainData;
            var avant = LireHauteurs(CheminSauvegardeSud(FichierAvantPasse), donnees.heightmapResolution);
            if (avant == null)
            {
                Debug.LogWarning("Ranch : pas de copie du terrain d'avant la passe : le terrain reste tel que la passe l'a laissé.");
                return;
            }
            PoserHauteursRecalees(terrain, avant);
            EditorUtility.SetDirty(donnees);
            AssetDatabase.SaveAssetIfDirty(donnees);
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
