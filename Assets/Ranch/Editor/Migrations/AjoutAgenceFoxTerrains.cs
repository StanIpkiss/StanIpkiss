using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // Migration « Agence des Fox : terrains à vendre (carte ouverte) » (2026-11-12, Benjamin : « les terres passent par les Fox » ; on
    // achète à l'agence près de leur villa). Relançable : ce qui est déjà posé est laissé tel quel. Ctrl+Z défait.
    //  - chaque pancarte « À vendre Terrain … » de la carte reçoit TerrainAVendre (nom, taille : celle du plan, sinon celle de ses piquets ;
    //    prix de base 0 = surface × ReglagesRanch > Agence des Fox > prix au m²) ;
    //  - l'agence des Fox (près de la villa) reçoit « Accueil de l'agence » : la porte du pavillon, qu'on vise et [E] (VendeurMenu) ouvre
    //    le menu de l'agence (MenuAgenceFox).
    public static partial class ConstructeurScene
    {
        const string NomAccueilFox = "Accueil de l'agence";

        [OutilRanch("Ranch/Migrations/Agence des Fox : terrains à vendre (carte ouverte)")]
        public static void AjouterAgenceFoxTerrains()
        {
            Undo.SetCurrentGroupName("Agence des Fox : terrains à vendre");
            int groupe = Undo.GetCurrentGroup();
            int terrains = 0;
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                // toutes les pancartes « À vendre … » de la carte : les terrains B à G, et aussi les grands terrains des collines et du sud
                // (Ranch de l'ouest, Ranch du col, Ranch de la prairie, Grand ranch ; 2026-11-12, Benjamin : « dans la partie haute, la colline, il
                // y a des terrains ») ; pas la pancarte de « Ton terrain » (le tutoriel : elle a sa propre vente, PanneauTerrain)
                if (!t.name.StartsWith("À vendre ") || t.name.StartsWith("À vendre :") || t.GetComponent<PanneauTerrain>()) continue;
                var terrain = t.GetComponent<TerrainAVendre>();
                if (terrain && terrain.centre != Vector3.zero) continue;   // déjà posé (et son centre : la carte de l'agence)
                string nom = t.name.Substring("À vendre ".Length);
                if (!terrain)
                {
                    terrain = Undo.AddComponent<TerrainAVendre>(t.gameObject);
                    terrain.nomTerrain = nom;
                    terrain.taille = TailleDuTerrain(nom);
                }
                else Undo.RecordObject(terrain, "Centre du terrain à vendre");
                terrain.centre = CentreDuTerrain(nom, t.position);
                EditorUtility.SetDirty(terrain);
                terrains++;
            }

            string accueil = "déjà posé";
            var agence = TrouverLePlusProche("AgenceFox", AgenceFoxCarte.Centre);
            if (!agence) accueil = "agence des Fox introuvable (lancer « Fox : agence immobilière à la place du terrain A »)";
            else if (!agence.Find(NomAccueilFox))
            {
                var objet = new GameObject(NomAccueilFox);
                Undo.RegisterCreatedObjectUndo(objet, NomAccueilFox);
                objet.transform.SetParent(agence, false);
                objet.transform.localPosition = new Vector3(-6f, 1.35f, -3.8f);   // la porte du pavillon (ConstruireModeleAgenceFox)
                // (plus de collider ni de VendeurMenu depuis le 2026-11-12 : la carte s'ouvre par la secrétaire, SecretaireFox, pas par la porte)
                objet.AddComponent<MenuAgenceFox>();
                accueil = "posé à l'agence (la carte s'ouvre par la secrétaire : prefab SecretaireFox)";
            }
            Undo.CollapseUndoOperations(groupe);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log($"Ranch : agence des Fox : {terrains} terrain(s) à vendre relié(s) ; accueil {accueil}. Enregistre la scène.");
        }

        // La taille d'un terrain à vendre : l'emprise de ses piquets dans la scène, sinon celle du plan du générateur, sinon 60 × 50 m.
        static Vector2 TailleDuTerrain(string nom)
        {
            if (EmpriseDesPiquets(nom, out var boite)) return new Vector2(Mathf.Round(boite.size.x), Mathf.Round(boite.size.z));
            var lieu = LieuDuPlan(nom);
            return lieu != null ? lieu.Taille : new Vector2(60f, 50f);
        }

        // Son centre : celui de ses piquets dans la scène, sinon celui du plan, sinon la pancarte.
        static Vector3 CentreDuTerrain(string nom, Vector3 pancarte)
        {
            if (EmpriseDesPiquets(nom, out var boite)) return boite.center;
            var lieu = LieuDuPlan(nom);
            return lieu != null ? lieu.Centre : pancarte;
        }

        // Le terrain à vendre de ce nom sur le plan des générateurs : terrains B à G, grands terrains de la vallée de l'ouest (ValleeOuest :
        // clôturés avec les autres, sans piquets), Grand ranch du sud (ReliefSud).
        static LieuCarte LieuDuPlan(string nom)
        {
            foreach (var lieu in TerrainsAVendreCarte)
                if (lieu.nom == nom) return lieu;
            foreach (var (n, x, y, l, p) in GrandsTerrainsOuest)
                if (n == nom) return new LieuCarte(n, x, y, l, p);
            if (nom == "Grand ranch") return new LieuCarte(nom, RanchX, RanchY, RanchLargeur, RanchProfondeur);
            return null;
        }

        static bool EmpriseDesPiquets(string nom, out Bounds boite)
        {
            boite = new Bounds();
            var piquets = GameObject.Find("Piquets " + nom);
            if (!piquets) return false;
            bool trouve = false;
            foreach (var r in piquets.GetComponentsInChildren<Renderer>(true))
            {
                if (!trouve) { boite = r.bounds; trouve = true; }
                else boite.Encapsulate(r.bounds);
            }
            return trouve;
        }
    }
}
