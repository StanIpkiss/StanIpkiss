using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // L'herbe peinte à la main est sauvegardée toute seule (2026-11-10, Benjamin : « j'avais ajouté de l'herbe… ça me les a enlevés ;
    // quand j'ajoute de l'herbe, fais en sorte que ça sauvegarde »).
    // Hors Play, quand l'herbe du terrain de la carte (TerrainJeu.Principal) a changé et que le pinceau est posé depuis DelaiCalme s :
    //  1. le terrain est ENREGISTRÉ sur le disque (son asset, Relief.asset) : une herbe peinte ne reste plus seulement en mémoire ;
    //  2. une COPIE de toute l'herbe est écrite dans Sauvegardes/Herbe-peinte/herbe_<date>.bin.gz (compressée ; les CopiesGardees
    //     dernières sont gardées, les plus vieilles effacées).
    // « Ranch > Carte > Remettre l'herbe peinte… » : choisir une copie (la plus récente est proposée), l'herbe du terrain redevient
    // celle-là (une copie de l'herbe actuelle est faite avant, Ctrl+Z marche aussi). « Ranch > Carte > Sauvegarder l'herbe maintenant ».
    [InitializeOnLoad]
    public static class SauvegardeHerbePeinte
    {
        const string Dossier = "Sauvegardes/Herbe-peinte";
        const double DelaiCalme = 4.0;     // secondes sans changement avant d'enregistrer (pas à chaque coup de pinceau)
        const int CopiesGardees = 8;

        static TerrainData suivi;
        static int signatureVue = -1;
        static double changeA = -1;

        static SauvegardeHerbePeinte()
        {
            EditorApplication.update += Surveiller;
        }

        // L'herbe a-t-elle changé ? Une empreinte légère : le nombre de modifications de l'asset du terrain (Unity le compte).
        static double prochainCoup;

        static void Surveiller()
        {
            if (EditorApplication.timeSinceStartup < prochainCoup) return;
            prochainCoup = EditorApplication.timeSinceStartup + 0.5;
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            var donnees = DonneesCarte();
            if (!donnees || !EditorUtility.IsPersistent(donnees)) { suivi = null; return; }
            if (donnees != suivi)
            {
                suivi = donnees;
                signatureVue = EditorUtility.GetDirtyCount(donnees);
                changeA = -1;
                // pas encore de copie : la première, tout de suite (l'herbe d'aujourd'hui est protégée)
                if (!Directory.Exists(Dossier) || Directory.GetFiles(Dossier, "herbe_*.bin.gz").Length == 0)
                    Debug.Log($"Herbe : première copie de l'herbe de la carte dans {Ecrire(donnees)}.");
                return;
            }
            int signature = EditorUtility.GetDirtyCount(donnees);
            if (signature != signatureVue)
            {
                signatureVue = signature;
                changeA = EditorApplication.timeSinceStartup;   // on attend que le pinceau se pose
                return;
            }
            if (changeA < 0 || EditorApplication.timeSinceStartup - changeA < DelaiCalme) return;
            changeA = -1;
            if (!EditorUtility.IsDirty(donnees)) return;
            string copie = Ecrire(donnees);
            AssetDatabase.SaveAssetIfDirty(donnees);
            signatureVue = EditorUtility.GetDirtyCount(donnees);
            Debug.Log($"Herbe : terrain enregistré, copie de l'herbe dans {copie}.");
        }

        // Le terrain de la carte (« Relief ») seulement : pas celui d'une autre scène, ni les terrains de décor des montagnes.
        static TerrainData DonneesCarte()
        {
            var terrain = TerrainJeu.Principal;
            return terrain && terrain.name == "Relief" ? terrain.terrainData : null;
        }

        [OutilRanch("Ranch/Carte/Sauvegarder l'herbe maintenant")]
        static void SauvegarderMaintenant()
        {
            var donnees = DonneesCarte();
            if (!donnees) { Debug.LogError("Herbe : pas de terrain de carte dans la scène ouverte."); return; }
            string copie = Ecrire(donnees);
            AssetDatabase.SaveAssetIfDirty(donnees);
            Debug.Log($"Herbe : terrain enregistré, copie de l'herbe dans {copie}.");
        }

        [OutilRanch("Ranch/Carte/Remettre l'herbe peinte (choisir une copie)…")]
        static void Remettre()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError("Herbe : sortir du mode Play d'abord."); return; }
            var donnees = DonneesCarte();
            if (!donnees) { Debug.LogError("Herbe : pas de terrain de carte dans la scène ouverte."); return; }
            Directory.CreateDirectory(Dossier);
            string chemin = EditorUtility.OpenFilePanel("Remettre l'herbe peinte", Path.GetFullPath(Dossier), "gz");
            if (string.IsNullOrEmpty(chemin)) return;
            string avant = Ecrire(donnees, "avant-remise_");
            Undo.RegisterCompleteObjectUndo(donnees, "Remettre l'herbe peinte");
            string erreur = Lire(donnees, chemin);
            if (erreur != null) { Debug.LogError("Herbe : " + erreur); return; }
            EditorUtility.SetDirty(donnees);
            AssetDatabase.SaveAssetIfDirty(donnees);
            signatureVue = EditorUtility.GetDirtyCount(donnees);
            Debug.Log($"Herbe : remise depuis {Path.GetFileName(chemin)} et terrain enregistré. L'herbe d'avant : {avant} (Ctrl+Z marche aussi).");
        }

        // ───── le fichier : largeur, hauteur, nombre de couches, puis chaque couche (une valeur sur 2 octets par case), compressé ─────

        static string Ecrire(TerrainData donnees, string prefixe = "herbe_")
        {
            Directory.CreateDirectory(Dossier);
            int l = donnees.detailWidth, h = donnees.detailHeight, n = donnees.detailPrototypes.Length;
            string chemin = $"{Dossier}/{prefixe}{DateTime.Now:yyyy-MM-dd_HH-mm-ss}.bin.gz";
            using (var fichier = File.Create(chemin))
            using (var zip = new GZipStream(fichier, System.IO.Compression.CompressionLevel.Fastest))
            using (var b = new BinaryWriter(zip))
            {
                b.Write(l); b.Write(h); b.Write(n);
                var octets = new byte[l * h * 2];
                for (int c = 0; c < n; c++)
                {
                    var couche = donnees.GetDetailLayer(0, 0, l, h, c);
                    int k = 0;
                    for (int j = 0; j < h; j++)
                        for (int i = 0; i < l; i++)
                        {
                            int v = couche[j, i];
                            v = v < 0 ? 0 : v > 65535 ? 65535 : v;
                            octets[k++] = (byte)v;
                            octets[k++] = (byte)(v >> 8);
                        }
                    b.Write(octets);
                }
            }
            // les plus vieilles copies automatiques s'en vont
            foreach (var vieux in Directory.GetFiles(Dossier, "herbe_*.bin.gz").OrderByDescending(f => f).Skip(CopiesGardees)) File.Delete(vieux);
            return chemin;
        }

        static string Lire(TerrainData donnees, string chemin)
        {
            using (var fichier = File.OpenRead(chemin))
            using (var zip = new GZipStream(fichier, CompressionMode.Decompress))
            using (var b = new BinaryReader(zip))
            {
                int l = b.ReadInt32(), h = b.ReadInt32(), n = b.ReadInt32();
                if (l != donnees.detailWidth || h != donnees.detailHeight || n != donnees.detailPrototypes.Length)
                    return $"la copie ({l}×{h}, {n} sortes d'herbe) ne correspond plus au terrain ({donnees.detailWidth}×{donnees.detailHeight}, {donnees.detailPrototypes.Length}) : rien remis.";
                for (int c = 0; c < n; c++)
                {
                    var octets = b.ReadBytes(l * h * 2);
                    if (octets.Length < l * h * 2) return "copie incomplète : rien de plus remis.";
                    var couche = new int[h, l];
                    int k = 0;
                    for (int j = 0; j < h; j++)
                        for (int i = 0; i < l; i++, k += 2) couche[j, i] = octets[k] | (octets[k + 1] << 8);
                    donnees.SetDetailLayer(0, 0, c, couche);
                }
            }
            return null;
        }
    }
}
