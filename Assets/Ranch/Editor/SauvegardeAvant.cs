using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // La copie de sécurité commune AVANT qu'un outil écrase du travail de Benjamin (règle « copie avant écrasement », 2026-11-07).
    // Sauvegardes/Avant-<sujet>_<date>/ : chaque fichier donné, à son nom (avec son .meta), jamais écrasé (un dossier daté par passage).
    // On garde les DernieresCopies plus récentes par sujet ; les plus vieilles partent (le disque ne se remplit pas).
    //   string dossier = SauvegardeAvant.Faire("reconstruction-carte", scene.path, AssetDatabase.GetAssetPath(terrainData));
    // Rend le dossier de la copie (à citer dans le message), ou null si rien n'a pu être copié.
    public static class SauvegardeAvant
    {
        public const string Racine = "Sauvegardes";
        public const int DernieresCopies = 5;

        public static string Faire(string sujet, params string[] chemins)
        {
            if (chemins == null || chemins.Length == 0) return null;
            // ce qui n'est encore qu'en mémoire (terrain modifié, prefab ouvert) part d'abord sur le disque
            AssetDatabase.SaveAssets();
            string date = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");
            string dossier = Path.Combine(Racine, $"Avant-{sujet}_{date}");
            int copies = 0;
            foreach (var chemin in chemins)
            {
                if (string.IsNullOrEmpty(chemin) || !File.Exists(chemin)) continue;
                Directory.CreateDirectory(dossier);
                string cible = Path.Combine(dossier, Path.GetFileName(chemin));
                // deux fichiers du même nom (deux TerrainData « Relief.asset » de dossiers différents) : le second prend un suffixe
                for (int n = 2; File.Exists(cible); n++)
                    cible = Path.Combine(dossier, $"{Path.GetFileNameWithoutExtension(chemin)}_{n}{Path.GetExtension(chemin)}");
                File.Copy(chemin, cible);
                if (File.Exists(chemin + ".meta")) File.Copy(chemin + ".meta", cible + ".meta");
                copies++;
            }
            if (copies == 0) return null;
            Ranger(sujet, dossier);
            Debug.Log($"[Copie de sécurité] {copies} fichier(s) dans {dossier}");
            return dossier;
        }

        // Combien on en garde : plus pour ce qui ne se refait pas (une partie, des sculptures), moins pour le reste.
        static int AGarder(string sujet) =>
            sujet == "nouvelle-partie" || sujet == "retouches-terrain" ? 15 : DernieresCopies;

        // Garde les plus récentes de ce sujet. Seulement les dossiers faits ici (nom exact « Avant-<sujet>_<date> ») :
        // un dossier renommé à la main n'est jamais touché, ni celui qu'on vient de faire.
        static void Ranger(string sujet, string dossierFait)
        {
            if (!Directory.Exists(Racine)) return;
            var motif = new System.Text.RegularExpressions.Regex(
                "^Avant-" + System.Text.RegularExpressions.Regex.Escape(sujet) + @"_\d{4}-\d{2}-\d{2}_\d{2}-\d{2}-\d{2}$");
            var dossiers = Array.FindAll(Directory.GetDirectories(Racine), d => motif.IsMatch(Path.GetFileName(d)));
            int garder = AGarder(sujet);
            if (dossiers.Length <= garder) return;
            Array.Sort(dossiers, StringComparer.Ordinal);   // la date dans le nom trie du plus vieux au plus récent
            string fait = Path.GetFullPath(dossierFait);
            for (int i = 0; i < dossiers.Length - garder; i++)
            {
                if (string.Equals(Path.GetFullPath(dossiers[i]), fait, StringComparison.OrdinalIgnoreCase)) continue;
                try { Directory.Delete(dossiers[i], true); }
                catch (Exception e) { Debug.LogWarning($"[Copie de sécurité] {dossiers[i]} non retiré : {e.Message}"); }
            }
        }
    }
}
