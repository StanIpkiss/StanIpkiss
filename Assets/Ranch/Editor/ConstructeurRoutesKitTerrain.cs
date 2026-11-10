using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Le terrain sous les routes du pack (ConstructeurRoutesKit). Les tuiles sont plates en largeur, le terrain ne l'est pas :
    // sur une pente, un bord de route s'enfonce dans le sol et l'autre flotte, et les jonctions (plates) sortent de terre
    // ou l'inverse. Le terrain est donc aplani sous chaque tuile (comme on fait une plate-forme pour une vraie route) et
    // raccordé au relief sur quelques mètres ; l'herbe sous les tuiles est enlevée (elle sortait des trottoirs).
    public static partial class ConstructeurScene
    {
        const float MargeRaccordRouteKit = 6f;

        // Un rectangle posé sous la route : son centre, son axe « u » (x, z dans la scène), ses demi-dimensions le long de u
        // et en travers, et la hauteur de la chaussée à ses deux bouts (le long de u).
        class SurfaceKit
        {
            public Vector2 centre, axe;
            public float demiU, demiV, hauteurA, hauteurB;
        }

        // L'emprise d'une jonction (le rectangle qui l'entoure, un peu plus large que ce qu'elle couvre) : le repère de la
        // tuile, x → (cos, -sin) et z → (sin, cos), est celui de l'axe de la surface et de sa perpendiculaire.
        static SurfaceKit SurfaceDeJonctionKit(ContexteKit k, NoeudKit n)
        {
            float lacet = n.lacet * Mathf.Deg2Rad;
            Vector2 x = new Vector2(Mathf.Cos(lacet), -Mathf.Sin(lacet)), z = new Vector2(Mathf.Sin(lacet), Mathf.Cos(lacet));
            float demiX = AplatirKit(BrasModeleKit, n.haX, n.qX, 2, 0, 1), demiZ = AplatirKit(BrasModeleKit, n.haZ, n.qZ, 2, 0, 1), centreZ = 0f;
            if (n.genre == "T")
            {
                // De l'autre côté de la route principale (bord du trottoir, 4 m dans le modèle) au bout du bras.
                float debutZ = -AplatirKit(4f, n.haZ, n.qZ, 2, 0, 1), finZ = demiZ;
                centreZ = (debutZ + finZ) / 2f * k.coteT;
                demiZ = (finZ - debutZ) / 2f;
            }
            float surface = n.hauteur + SurfaceSurSolKit;
            return new SurfaceKit
            {
                centre = n.position + z * centreZ, axe = x, demiU = demiX, demiV = demiZ, hauteurA = surface, hauteurB = surface,
            };
        }

        // Aplanit « hauteurs » (hauteurs du terrain, normalisées comme TerrainData.GetHeights : j le long de z, i le long
        // de x) sous les surfaces : à 8 cm sous la chaussée, raccordé au relief sur MargeRaccordRouteKit. Pur calcul.
        static int AplanirKit(float[,] hauteurs, Vector2 origine, float taille, float hauteurMax, float ySol, List<SurfaceKit> surfaces)
        {
            int n = hauteurs.GetLength(0), modifiees = 0;
            float pas = taille / (n - 1);
            var poids = new float[n, n];
            var cible = new float[n, n];
            foreach (var s in surfaces)
            {
                if (s == null) continue;
                Vector2 perp = new Vector2(-s.axe.y, s.axe.x);
                float rayon = Mathf.Sqrt((s.demiU + MargeRaccordRouteKit) * (s.demiU + MargeRaccordRouteKit) + (s.demiV + MargeRaccordRouteKit) * (s.demiV + MargeRaccordRouteKit));
                int i0 = Mathf.Max(0, Mathf.FloorToInt((s.centre.x - rayon - origine.x) / pas)), i1 = Mathf.Min(n - 1, Mathf.CeilToInt((s.centre.x + rayon - origine.x) / pas));
                int j0 = Mathf.Max(0, Mathf.FloorToInt((s.centre.y - rayon - origine.y) / pas)), j1 = Mathf.Min(n - 1, Mathf.CeilToInt((s.centre.y + rayon - origine.y) / pas));
                for (int j = j0; j <= j1; j++)
                    for (int i = i0; i <= i1; i++)
                    {
                        Vector2 d = new Vector2(origine.x + i * pas, origine.y + j * pas) - s.centre;
                        float u = Vector2.Dot(d, s.axe), v = Vector2.Dot(d, perp);
                        float hors = new Vector2(Mathf.Max(0f, Mathf.Abs(u) - s.demiU), Mathf.Max(0f, Mathf.Abs(v) - s.demiV)).magnitude;
                        float w = hors <= 0f ? 1f : 1f - Mathf.SmoothStep(0f, 1f, hors / MargeRaccordRouteKit);
                        if (w <= poids[j, i]) continue;
                        poids[j, i] = w;
                        cible[j, i] = Mathf.Lerp(s.hauteurA, s.hauteurB, Mathf.Clamp01((u + s.demiU) / (2f * s.demiU))) - 0.08f;
                    }
            }
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    if (poids[j, i] <= 0f) continue;
                    float actuelle = hauteurs[j, i] * hauteurMax + ySol;
                    hauteurs[j, i] = (Mathf.Lerp(actuelle, cible[j, i], poids[j, i]) - ySol) / hauteurMax;
                    modifiees++;
                }
            return modifiees;
        }

        static void AplanirTerrainKit(Terrain terrain, List<SurfaceKit> surfaces)
        {
            var donnees = terrain.terrainData;
            SauvegarderReliefKit(donnees);
            Undo.RegisterCompleteObjectUndo(donnees, "Aplanir le terrain sous les routes");
            int n = donnees.heightmapResolution;
            var hauteurs = donnees.GetHeights(0, 0, n, n);
            Vector3 origine = terrain.transform.position;
            int modifiees = AplanirKit(hauteurs, new Vector2(origine.x, origine.z), donnees.size.x, donnees.size.y, origine.y, surfaces);
            donnees.SetHeights(0, 0, hauteurs);
            terrain.Flush();
            EditorUtility.SetDirty(donnees);
            AssetDatabase.SaveAssetIfDirty(donnees);
            Debug.Log($"Ranch : terrain aplani sous les routes ({modifiees} points de la grille de hauteurs).");
        }

        // Une copie du relief avant de le toucher : Sauvegardes/Relief-avant-routes.asset, à côté du dossier Assets, faite une
        // seule fois (la plus ancienne reste). Pour revenir en arrière : remplacer Genere/Carte/Relief.asset par cette copie,
        // Unity fermé.
        static void SauvegarderReliefKit(TerrainData donnees)
        {
            string chemin = AssetDatabase.GetAssetPath(donnees);
            if (string.IsNullOrEmpty(chemin)) return;
            string racine = Path.GetDirectoryName(Application.dataPath), dossier = Path.Combine(racine, "Sauvegardes");
            string copie = Path.Combine(dossier, "Relief-avant-routes.asset");
            if (File.Exists(copie)) return;
            Directory.CreateDirectory(dossier);
            File.Copy(Path.Combine(racine, chemin), copie);
            Debug.Log($"Ranch : copie du relief avant les routes dans {copie}.");
        }

        // Retire du paysage (pins, armoise, rochers) ce qui est sous une tuile : les routes plus larges qu'avant passent sur
        // des endroits où l'on avait laissé pousser des arbres. Annulable (Ctrl+Z).
        static int RetirerPaysageKit(List<SurfaceKit> surfaces)
        {
            var paysage = GameObject.Find("Paysage");
            if (!paysage) return 0;
            var aRetirer = new List<GameObject>();
            foreach (Transform objet in paysage.transform)
            {
                var p = new Vector2(objet.position.x, objet.position.z);
                foreach (var s in surfaces)
                {
                    if (s == null) continue;
                    Vector2 d = p - s.centre, perp = new Vector2(-s.axe.y, s.axe.x);
                    if (Mathf.Abs(Vector2.Dot(d, s.axe)) <= s.demiU + 1.5f && Mathf.Abs(Vector2.Dot(d, perp)) <= s.demiV + 1.5f) { aRetirer.Add(objet.gameObject); break; }
                }
            }
            foreach (var objet in aRetirer) Undo.DestroyObjectImmediate(objet);
            return aRetirer.Count;
        }

        // Efface la peinture d'asphalte de l'ancien tracé (le sol sombre qui dépassait d'un bout de route ou d'un côté) partout
        // où il n'y a plus de route : elle prend le sol du voisinage (herbe, terre…). Sous les rubans, rien ne change.
        static void RepeindreSolKit(Terrain terrain, List<SurfaceKit> surfaces)
        {
            var donnees = terrain.terrainData;
            var couches = donnees.terrainLayers;
            int asphalte = -1;
            for (int l = 0; l < couches.Length; l++) if (couches[l] && couches[l].name.Contains("Asphalte")) asphalte = l;
            if (asphalte < 0) return;
            int n = donnees.alphamapResolution, nombre = couches.Length;
            Undo.RegisterCompleteObjectUndo(donnees, "Repeindre le sol des anciennes routes");
            var poids = donnees.GetAlphamaps(0, 0, n, n);
            Vector3 origine = terrain.transform.position;
            float cote = donnees.size.x / n;
            var sous = new bool[n, n];
            foreach (var s in surfaces)
            {
                if (s == null) continue;
                Vector2 perp = new Vector2(-s.axe.y, s.axe.x);
                float rayon = Mathf.Sqrt(s.demiU * s.demiU + s.demiV * s.demiV) + 2f;
                int i0 = Mathf.Max(0, Mathf.FloorToInt((s.centre.x - rayon - origine.x) / cote)), i1 = Mathf.Min(n - 1, Mathf.CeilToInt((s.centre.x + rayon - origine.x) / cote));
                int j0 = Mathf.Max(0, Mathf.FloorToInt((s.centre.y - rayon - origine.z) / cote)), j1 = Mathf.Min(n - 1, Mathf.CeilToInt((s.centre.y + rayon - origine.z) / cote));
                for (int j = j0; j <= j1; j++)
                    for (int i = i0; i <= i1; i++)
                    {
                        Vector2 d = new Vector2(origine.x + (i + 0.5f) * cote, origine.z + (j + 0.5f) * cote) - s.centre;
                        if (Mathf.Abs(Vector2.Dot(d, s.axe)) <= s.demiU + 1f && Mathf.Abs(Vector2.Dot(d, perp)) <= s.demiV + 1f) sous[j, i] = true;
                    }
            }
            // Le sol voisin le plus proche (sans asphalte, hors des routes) : on le cherche en s'éloignant case par case.
            int Voisin(int j, int i)
            {
                for (int r = 1; r <= 12; r++)
                    foreach (var (dj, di) in new[] { (0, r), (0, -r), (r, 0), (-r, 0), (r, r), (-r, -r), (r, -r), (-r, r) })
                    {
                        int jj = j + dj, ii = i + di;
                        if (jj < 0 || ii < 0 || jj >= n || ii >= n || sous[jj, ii] || poids[jj, ii, asphalte] > 0.05f) continue;
                        int meilleur = 0;
                        for (int l = 1; l < nombre; l++) if (poids[jj, ii, l] > poids[jj, ii, meilleur]) meilleur = l;
                        return meilleur;
                    }
                return 0;
            }
            var aRepeindre = new List<(int j, int i, int source)>();
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                    if (!sous[j, i] && poids[j, i, asphalte] > 0.01f) aRepeindre.Add((j, i, Voisin(j, i)));
            foreach (var (j, i, source) in aRepeindre)
            {
                poids[j, i, source] += poids[j, i, asphalte];
                poids[j, i, asphalte] = 0f;
            }
            donnees.SetAlphamaps(0, 0, poids);
            EditorUtility.SetDirty(donnees);
            AssetDatabase.SaveAssetIfDirty(donnees);
            Debug.Log($"Ranch : sol repeint là où l'ancien asphalte dépassait ({aRepeindre.Count} cases).");
        }

        // Enlève l'herbe sous les tuiles (et à « marge » m autour, 30 cm par défaut).
        static void EffacerHerbeKit(Terrain terrain, List<SurfaceKit> surfaces, float marge = 0.3f)
        {
            var donnees = terrain.terrainData;
            int n = donnees.detailWidth, nombre = donnees.detailPrototypes.Length;
            if (n == 0 || nombre == 0) return;
            Undo.RegisterCompleteObjectUndo(donnees, "Enlever l'herbe sous les routes");
            var couches = new int[nombre][,];
            for (int l = 0; l < nombre; l++) couches[l] = donnees.GetDetailLayer(0, 0, n, n, l);
            Vector3 origine = terrain.transform.position;
            float cote = donnees.size.x / n;
            foreach (var s in surfaces)
            {
                if (s == null) continue;
                Vector2 perp = new Vector2(-s.axe.y, s.axe.x);
                float rayon = Mathf.Sqrt(s.demiU * s.demiU + s.demiV * s.demiV) + 1f + marge;
                int i0 = Mathf.Max(0, Mathf.FloorToInt((s.centre.x - rayon - origine.x) / cote)), i1 = Mathf.Min(n - 1, Mathf.CeilToInt((s.centre.x + rayon - origine.x) / cote));
                int j0 = Mathf.Max(0, Mathf.FloorToInt((s.centre.y - rayon - origine.z) / cote)), j1 = Mathf.Min(n - 1, Mathf.CeilToInt((s.centre.y + rayon - origine.z) / cote));
                for (int j = j0; j <= j1; j++)
                    for (int i = i0; i <= i1; i++)
                    {
                        Vector2 d = new Vector2(origine.x + (i + 0.5f) * cote, origine.z + (j + 0.5f) * cote) - s.centre;
                        if (Mathf.Abs(Vector2.Dot(d, s.axe)) > s.demiU + marge + cote * 0.5f || Mathf.Abs(Vector2.Dot(d, perp)) > s.demiV + marge + cote * 0.5f) continue;
                        for (int l = 0; l < nombre; l++) couches[l][j, i] = 0;
                    }
            }
            for (int l = 0; l < nombre; l++) donnees.SetDetailLayer(0, 0, l, couches[l]);
            EditorUtility.SetDirty(donnees);
            AssetDatabase.SaveAssetIfDirty(donnees);
        }

        // Les surfaces des routes posées, gardées sur le disque (Sauvegardes/Routes-surfaces.bin) : SemerHerbeCarte (HerbeCarte.cs) ressème l'herbe
        // après la pose des routes et doit l'enlever exactement au même endroit (2026-11-08 : sa première version lisait les maillages, et pour ceux
        // qu'elle ne pouvait pas lire, vidait tout leur rectangle englobant : l'herbe disparaissait entre deux routes).
        const string FichierSurfacesKit = "Routes-surfaces.bin";

        static void EnregistrerSurfacesKit(List<SurfaceKit> surfaces)
        {
            using (var ecrivain = new System.IO.BinaryWriter(System.IO.File.Create(CheminSauvegardeSud(FichierSurfacesKit))))
            {
                int nombre = 0;
                foreach (var s in surfaces) if (s != null) nombre++;
                ecrivain.Write(nombre);
                foreach (var s in surfaces)
                {
                    if (s == null) continue;
                    ecrivain.Write(s.centre.x); ecrivain.Write(s.centre.y); ecrivain.Write(s.axe.x); ecrivain.Write(s.axe.y);
                    ecrivain.Write(s.demiU); ecrivain.Write(s.demiV);
                }
            }
        }

        // Les surfaces gardées par la dernière pose des routes ; null si elles n'ont jamais été enregistrées (refaire les tuiles du pack).
        static List<SurfaceKit> LireSurfacesKit()
        {
            string chemin = CheminSauvegardeSud(FichierSurfacesKit);
            if (!System.IO.File.Exists(chemin)) return null;
            var surfaces = new List<SurfaceKit>();
            using (var lecteur = new System.IO.BinaryReader(System.IO.File.OpenRead(chemin)))
            {
                int nombre = lecteur.ReadInt32();
                for (int k = 0; k < nombre; k++)
                    surfaces.Add(new SurfaceKit
                    {
                        centre = new Vector2(lecteur.ReadSingle(), lecteur.ReadSingle()), axe = new Vector2(lecteur.ReadSingle(), lecteur.ReadSingle()),
                        demiU = lecteur.ReadSingle(), demiV = lecteur.ReadSingle(),
                    });
            }
            return surfaces;
        }
    }
}
