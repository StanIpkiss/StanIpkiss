using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Un personnage renommé (sa fiche enregistrée) : ses dialogues suivent (2026-11-09, demande de Benjamin).
    // Le jeu lit déjà le nom sur la fiche à chaque réplique (#qui:<identifiant>) ; ici, on réécrit aussi les .yarn où il parle (leur
    // nom de secours) et la fenêtre « Ranch > Dialogues » reprend son nom (liste, cartes).
    public class RenommagePersonnages : AssetPostprocessor
    {
        static void OnPostprocessAllAssets(string[] importes, string[] supprimes, string[] deplaces, string[] anciens)
        {
            var fiches = new HashSet<ProfilPnj>();
            foreach (var chemin in importes)
                if (chemin.EndsWith(".asset") && AssetDatabase.GetMainAssetTypeAtPath(chemin) == typeof(ProfilPnj))
                {
                    var f = AssetDatabase.LoadAssetAtPath<ProfilPnj>(chemin);
                    if (f) fiches.Add(f);
                }
            if (fiches.Count == 0) return;
            // après l'import en cours (écrire un .yarn relance un import)
            EditorApplication.delayCall += () =>
            {
                foreach (var f in fiches) NommerLeFichier(f);
                ExportYarn.ReecrireCeuxDe(fiches);
                foreach (var fenetre in Resources.FindObjectsOfTypeAll<FenetreDialogues>()) fenetre.Rafraichir();
            };
        }

        // Le fichier de la fiche porte le nom du personnage (« Commercant1.asset ») ; un nom déjà pris par une autre fiche : on laisse.
        static void NommerLeFichier(ProfilPnj f)
        {
            if (!f || string.IsNullOrWhiteSpace(f.nom)) return;
            string chemin = AssetDatabase.GetAssetPath(f);
            var nom = new System.Text.StringBuilder();
            foreach (char c in f.nom.Trim()) nom.Append(System.Array.IndexOf(System.IO.Path.GetInvalidFileNameChars(), c) >= 0 ? '_' : c);
            if (string.IsNullOrEmpty(chemin) || System.IO.Path.GetFileNameWithoutExtension(chemin) == nom.ToString()) return;
            string erreur = AssetDatabase.RenameAsset(chemin, nom.ToString());
            if (!string.IsNullOrEmpty(erreur)) Debug.LogWarning($"PNJ : le fichier de « {f.nom} » garde son nom ({erreur}).", f);
        }
    }
}
