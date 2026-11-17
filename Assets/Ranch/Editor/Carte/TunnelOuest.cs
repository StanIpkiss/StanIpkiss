using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // Essai du 2026-11-06 : la sortie ouest du fleuve. Le lit creusé dans le relief y était décalé d'une trentaine de mètres par
    // rapport à l'eau (FleuveCarte), ce qui laissait une grande entaille lisse et cachait l'eau. On rebouche l'entaille, on creuse le
    // lit sous l'eau, et les montagnes qui sont hors de la zone jouable reprennent leur forme autour d'une gorge étroite.
    // À poser après le désert. Fenêtre : FenetreReliefSud.
    public static partial class ConstructeurScene
    {
        const float TunnelX0 = -220f, TunnelX1 = 300f, TunnelY0 = 240f, TunnelY1 = 640f;
        const string BaseReliefTunnel = "Relief-tunnel-base.bin", NomGroupeTunnel = "Tunnel de la voie";

        // L'axe du lit décalé, relevé dans le relief (plan).
        static readonly Vector2[] AncienLitOuest =
        {
            new Vector2(240, 560), new Vector2(223, 540), new Vector2(198, 510), new Vector2(170, 480), new Vector2(140, 450), new Vector2(110, 420),
            new Vector2(78, 390), new Vector2(47, 360), new Vector2(9, 330), new Vector2(-48, 300),
        };

        static float DistancePolyligne(Vector2 p, Vector2[] ligne)
        {
            float d = float.MaxValue;
            for (int k = 0; k < ligne.Length - 1; k++) d = Mathf.Min(d, DistanceSegment(p, ligne[k], ligne[k + 1]));
            return d;
        }

        // La hauteur voulue en un point (m), à partir du sol actuel « h ».
        static float SolOuest(float h, float x, float z)
        {
            float px = x + DemiPlan, py = DemiPlan - z;
            var p = new Vector2(px, py);
            float dVoie = DistanceTraces(p, VoiesOuest());
            float dLieu = float.MaxValue;
            foreach (var lieu in TousLesLieux) dLieu = Mathf.Min(dLieu, lieu.Distance(x, z));
            float garde = Lisse((Mathf.Min(dVoie, dLieu) - 7f) / 20f);

            float dFleuve = DistancePolyligne(p, FleuveCarte), dAncien = DistancePolyligne(p, AncienLitOuest);
            float naturel = HauteurNaturelle(x, z);
            // L'entaille rebouchée.
            float cible = Mathf.Lerp(Mathf.Max(h, naturel), h, Lisse((dAncien - 16f) / 30f));
            // Les montagnes reprennent leur forme, seulement hors de la zone jouable : le désert ne bouge pas.
            float ouest = Lisse((45f - px) / 30f) * Lisse(HorsZoneDesert(x, z) / 40f);
            cible = Mathf.Lerp(cible, naturel, ouest);
            // Le lit, sous l'eau, et ses rives : douces dans la vallée, une paroi de gorge dans les montagnes.
            float bruit = BruitMesa(x, z, 0.03f, 17f);
            float rive = dFleuve < 10f ? -5f + 5.2f * Lisse(dFleuve / 10f) : 0.2f + (dFleuve - 10f) * Mathf.Lerp(0.5f, 0.6f + 0.6f * bruit, ouest);
            cible = Mathf.Min(cible, rive);
            return Mathf.Lerp(h, cible, garde);
        }

        static List<(Vector2 a, Vector2 b)> voiesOuest;
        static List<(Vector2 a, Vector2 b)> VoiesOuest()
        {
            if (voiesOuest != null) return voiesOuest;
            voiesOuest = new List<(Vector2, Vector2)>();
            void Ajouter(Vector2[] trace)
            {
                for (int k = 0; k < trace.Length - 1; k++)
                {
                    Vector2 a = trace[k], b = trace[k + 1];
                    if (Mathf.Max(a.x, b.x) < TunnelX0 || Mathf.Min(a.x, b.x) > TunnelX1 || Mathf.Max(a.y, b.y) < TunnelY0 || Mathf.Min(a.y, b.y) > TunnelY1) continue;
                    voiesOuest.Add((a, b));
                }
            }
            foreach (var trace in RoutesCarte) Ajouter(trace);
            foreach (var trace in PistesCarte) Ajouter(trace);
            foreach (var trace in PistesDesert) Ajouter(trace);
            return voiesOuest;
        }

        internal static string AppliquerTunnel(bool poser)
        {
            var objet = GameObject.Find("Relief");
            var terrain = objet ? objet.GetComponent<Terrain>() : null;
            if (!terrain) return "Pas de terrain « Relief » dans la scène ouverte : ouvre CartePrincipale.";
            // La vallée de l'ouest repart du sol de la gorge.
            if (File.Exists(CheminSauvegardeSud(BaseReliefFinition))) return "La vallée de l'ouest est posée : utilise « Refaire la gorge et les montagnes ».";
            string chemin = CheminSauvegardeSud(BaseReliefTunnel);
            if (!poser && !File.Exists(chemin)) return "La gorge n'est pas posée.";

            var donnees = terrain.terrainData;
            int n = donnees.heightmapResolution;
            float pas = donnees.size.x / (n - 1), hauteurMax = donnees.size.y;
            Vector3 origine = terrain.transform.position;
            int i0 = Mathf.Clamp(Mathf.FloorToInt((TunnelX0 - DemiPlan - origine.x) / pas), 0, n - 1), i1 = Mathf.Clamp(Mathf.CeilToInt((TunnelX1 - DemiPlan - origine.x) / pas), 0, n - 1);
            int j0 = Mathf.Clamp(Mathf.FloorToInt((DemiPlan - TunnelY1 - origine.z) / pas), 0, n - 1), j1 = Mathf.Clamp(Mathf.CeilToInt((DemiPlan - TunnelY0 - origine.z) / pas), 0, n - 1);
            int largeur = i1 - i0 + 1, hauteur = j1 - j0 + 1;

            float[,] base_;
            if (File.Exists(chemin))
            {
                base_ = new float[hauteur, largeur];
                using var lecteur = new BinaryReader(File.OpenRead(chemin));
                for (int j = 0; j < hauteur; j++)
                    for (int i = 0; i < largeur; i++) base_[j, i] = lecteur.ReadSingle();
            }
            else
            {
                base_ = donnees.GetHeights(i0, j0, largeur, hauteur);
                using var ecrivain = new BinaryWriter(File.Create(chemin));
                for (int j = 0; j < hauteur; j++)
                    for (int i = 0; i < largeur; i++) ecrivain.Write(base_[j, i]);
            }

            float[,] nouvelles = base_;
            if (poser)
            {
                voiesOuest = null;
                nouvelles = new float[hauteur, largeur];
                for (int j = 0; j < hauteur; j++)
                    for (int i = 0; i < largeur; i++)
                    {
                        float x = origine.x + (i0 + i) * pas, z = origine.z + (j0 + j) * pas;
                        float px = x + DemiPlan, py = DemiPlan - z, h = base_[j, i] * hauteurMax + origine.y;
                        float bord = Lisse(Mathf.Min(Mathf.Min(Mathf.Min(px - TunnelX0, TunnelX1 - px), TunnelY1 - py), py - TunnelY0) / 40f);
                        nouvelles[j, i] = Mathf.Clamp01((Mathf.Lerp(h, SolOuest(h, x, z), bord) - origine.y) / hauteurMax);
                    }
            }

            var objets = ObjetsSurLeSolDe(TunnelX0, TunnelX1, TunnelY0, TunnelY1);
            var ancienSol = new float[objets.Count];
            for (int k = 0; k < objets.Count; k++) ancienSol[k] = terrain.SampleHeight(objets[k].position);
            donnees.SetHeights(i0, j0, nouvelles);
            terrain.Flush();
            int caches = 0;
            for (int k = 0; k < objets.Count; k++)
            {
                Vector3 position = objets[k].position;
                position.y += terrain.SampleHeight(position) - ancienSol[k];
                objets[k].position = position;
                if (objets[k].name.EndsWith(" (tunnel)"))
                {
                    objets[k].name = objets[k].name.Replace(" (tunnel)", "");
                    objets[k].gameObject.SetActive(true);
                }
                if (!poser || !objets[k].gameObject.activeSelf) continue;
                if (DistancePolyligne(new Vector2(position.x + DemiPlan, DemiPlan - position.z), FleuveCarte) < 12f)
                {
                    objets[k].name += " (tunnel)";
                    objets[k].gameObject.SetActive(false);
                    caches++;
                }
            }

            // Le tunnel et ses rails, retirés à la demande de Benjamin (2026-11-06). (Leur prefab n'est plus supprimé à chaque passe depuis
            // le 2026-11-17, audit : ce nettoyage effaçait tout prefab nommé TunnelTrain, même un nouveau.)
            var lieux = GameObject.Find("Lieux");
            var ancien = lieux ? lieux.transform.Find(NomGroupeTunnel) : null;
            if (ancien) Object.DestroyImmediate(ancien.gameObject);

            if (!poser) File.Delete(chemin);
            EditorUtility.SetDirty(donnees);
            AssetDatabase.SaveAssetIfDirty(donnees);
            EditorSceneManager.MarkSceneDirty(terrain.gameObject.scene);
            string bilan = poser ? $"Gorge : lit du fleuve refait sous l'eau, {caches} objets cachés, {objets.Count} recalés." : "Gorge retirée : le sol d'avant est remis.";
            Debug.Log("Ranch : " + bilan);
            return bilan;
        }

        // Ce qui repose sur le sol dans ce rectangle du plan : le paysage et la faune.
        static List<Transform> ObjetsSurLeSolDe(float x0, float x1, float y0, float y1)
        {
            var objets = new HashSet<Transform>();
            var paysage = GameObject.Find("Paysage");
            if (paysage) foreach (Transform enfant in paysage.transform) objets.Add(enfant);
            var faune = GameObject.Find("Faune");
            if (faune)
            {
                foreach (var bete in faune.GetComponentsInChildren<Cervide>(true)) objets.Add(bete.transform);
                foreach (var bete in faune.GetComponentsInChildren<Animal>(true)) objets.Add(bete.transform);
            }
            var dedans = new List<Transform>();
            foreach (var t in objets)
            {
                float px = t.position.x + DemiPlan, py = DemiPlan - t.position.z;
                if (px >= x0 && px <= x1 && py >= y0 && py <= y1) dedans.Add(t);
            }
            return dedans;
        }
    }
}
