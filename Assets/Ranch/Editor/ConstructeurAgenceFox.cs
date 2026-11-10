using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ranch.Editeur
{
    // L'agence immobilière des Fox (2026-11-07, Benjamin : « le pré sera une agence immobilière avec un parking ») : à la place de l'ancien Terrain A,
    // à côté de leur villa (qui reste leur QG). Style de la villa : béton blanc, bois sombre, verre, lignes droites. Un pavillon vitré sous un grand toit
    // plat, l'enseigne « FOX REALTY », un parking avec ses places, ses lampadaires et des berlines, des bacs de haies, trois mâts aux couleurs des Fox,
    // un totem à l'entrée. Le tout tourné vers la voie la plus proche. Prefab Ville/AgenceFox (créé une fois, jamais écrasé).
    public static partial class ConstructeurScene
    {
        static readonly LieuCarte AgenceFoxCarte = new LieuCarte("Agence des Fox", 100, 200, 62, 48);

        static void ConstruireAgenceFox(Transform parent)
        {
            var lieu = AgenceFoxCarte;
            var domaine = PreparerDomaine(parent, lieu, out var entree, out var versEntree);
            // Au niveau du sol (le lieu n'a pas de hauteur à lui : son replat suit le relief).
            var relief = GameObject.Find("Relief");
            var terrain = relief ? relief.GetComponent<Terrain>() : null;
            if (terrain)
            {
                var c = domaine.position;
                c.y = terrain.SampleHeight(c) + terrain.transform.position.y;
                domaine.position = c;
            }
            PoserDansDomaine("AgenceFox", ConstruireModeleAgenceFox, domaine, Vector3.zero, versEntree, 0f, DossierVille);
            // Des berlines garées, le nez vers l'allée (les places du premier rang, côté entrée).
            var voitures = ModelesVoitures();
            var garees = new[] { (voitures[4], -14.3f), (voitures[4], -9.1f), (voitures[3], 1.3f), (voitures[4], 11.7f) };
            foreach (var (voiture, x) in garees)
                PoserDans(voiture, domaine, versEntree * new Vector3(x, 0f, 17.5f), versEntree.eulerAngles.y + 180f);
            // Plus d'herbe sous le parking et le pavillon (rien n'est gardé : l'agence et les voitures comptent).
            if (terrain) DegagerHerbeDans(terrain, new Rect(domaine.position.x - 34f, domaine.position.z - 34f, 68f, 68f));
        }

        // Pour la carte déjà construite : retire le Terrain A (piquets, pancarte ; sa clôture part avec le décor de la vallée, qui ne l'a plus dans sa
        // liste) et pose l'agence. Rejouable : l'ancienne agence est refaite.
        internal static string PoserAgenceFox(Scene scene)
        {
            Transform lieux = null;
            foreach (var racine in scene.GetRootGameObjects())
            {
                var fox = racine.name == "Domaine des Fox" ? racine.transform : racine.transform.Find("Domaine des Fox");
                if (fox) { lieux = fox.parent; break; }
            }
            if (!lieux) return "Agence des Fox : domaine des Fox introuvable, rien posé.";
            foreach (string nom in new[] { AgenceFoxCarte.nom, "Piquets Terrain A", "À vendre Terrain A" })
            {
                var ancien = lieux.Find(nom);
                if (ancien) Object.DestroyImmediate(ancien.gameObject);
            }
            ConstruireAgenceFox(lieux);
            return "Agence des Fox posée à la place du Terrain A.";
        }

        [MenuItem("Ranch/Migrations/Fox : agence immobilière à la place du terrain A (carte ouverte)")]
        static void MigrerAgenceFox()
        {
            var scene = SceneManager.GetActiveScene();
            string bilan = PoserAgenceFox(scene);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("Ranch : " + bilan + " La clôture de l'ancien terrain part au prochain « Refaire les montagnes ».");
        }

        // L'agence et son parking, l'entrée vers +Z (la voie). 44 x 44 m : elle tient dans le lieu quel que soit son sens.
        static Transform ConstruireModeleAgenceFox()
        {
            var racine = new GameObject("AgenceFox").transform;
            var blanc = MateriauExistant("BetonClair", new Color(0.85f, 0.85f, 0.83f));
            var bois = MateriauExistant("BoisSombreVilla", new Color(0.22f, 0.16f, 0.12f));
            var couleurFox = new Color(0.92f, 0.45f, 0.12f);
            var orange = MateriauExistant("OrangeFox", couleurFox);
            var ligne = MateriauExistant("LigneParking", new Color(0.92f, 0.92f, 0.9f));
            var haie = MateriauExistant("HaieTaillee", new Color(0.16f, 0.3f, 0.14f));

            // Le parking : deux rangées de 16 places de part et d'autre d'une allée, ouvert côté voie.
            Boite(racine, "Parking", 0f, 0.04f, 11.5f, 44f, 0.08f, 20f, MatAsphalte, true);
            for (int rang = 0; rang < 2; rang++)
            {
                float z = rang == 0 ? 17.5f : 4.5f;
                for (int i = 0; i <= 16; i++)
                    Boite(racine, "Ligne", -20.8f + i * 2.6f, 0.085f, z, 0.12f, 0.01f, 4.8f, ligne);
            }
            Boite(racine, "BordureAllee", 0f, 0.085f, 11f, 41.6f, 0.01f, 0.12f, ligne);

            // L'esplanade devant l'agence, et les bacs de haies qui la bordent.
            Boite(racine, "Esplanade", 0f, 0.08f, -0.5f, 32f, 0.16f, 5f, MatBeton, true);
            foreach (float x in new[] { -13f, -7f, 7f, 13f })
            {
                Boite(racine, "Bac", x, 0.4f, 1.6f, 4f, 0.8f, 1.1f, MatSombre, true);
                Boite(racine, "Haie", x, 1.05f, 1.6f, 3.7f, 0.5f, 0.85f, haie);
            }

            // Le pavillon : un rez-de-chaussée de béton blanc, toute la façade vitrée, un volume de bois sombre qui monte plus haut, un grand toit
            // plat qui avance au-dessus de l'entrée sur deux poteaux.
            Boite(racine, "Pavillon", -3f, 2.1f, -12f, 22f, 4.2f, 16f, blanc, true);
            Boite(racine, "Facade", -3f, 2f, -3.98f, 20f, 3.4f, 0.04f, MatVitre);
            Boite(racine, "Porte", -6f, 1.35f, -3.94f, 2.6f, 2.7f, 0.05f, MatNoir);
            Boite(racine, "Bois", 11f, 2.6f, -12f, 6f, 5.2f, 16f, bois, true);
            Boite(racine, "BaieBois", 11f, 2.4f, -3.98f, 3.6f, 3f, 0.04f, MatVitre);
            Boite(racine, "Toit", -1f, 4.35f, -10.5f, 30f, 0.25f, 19f, blanc);
            foreach (float x in new[] { -15f, 9f })
                Boite(racine, "Poteau", x, 2.12f, -1.6f, 0.22f, 4.24f, 0.22f, MatNoir, true);
            PanneauEcrit(racine, "Enseigne", new Vector3(-3f, 5.05f, -1.4f), new Vector2(11f, 1.15f), "FOX REALTY", MatNoir, couleurFox, 0.8f);

            // Le totem de l'entrée, côté voie.
            Boite(racine, "Totem", -19.5f, 1.9f, 21.6f, 1.6f, 3.8f, 0.5f, blanc, true);
            PanneauEcrit(racine, "PlaqueTotem", new Vector3(-19.5f, 2.6f, 21.9f), new Vector2(1.3f, 1.6f), "FOX\n<size=45%>REALTY</size>", MatNoir, couleurFox, 0.42f);

            // Les lampadaires du parking.
            foreach (float x in new[] { -21.5f, 21.5f })
                foreach (float z in new[] { 4.5f, 17.5f })
                {
                    Boite(racine, "Lampadaire", x, 2.6f, z, 0.16f, 5.2f, 0.16f, MatNoir, true);
                    Boite(racine, "Lampe", x - Mathf.Sign(x) * 0.6f, 5.15f, z, 1.4f, 0.14f, 0.45f, MatNoir);
                }

            // Trois mâts, des drapeaux orange.
            foreach (float x in new[] { 15f, 17f, 19f })
            {
                Boite(racine, "Mat", x, 4f, 0.5f, 0.12f, 8f, 0.12f, MatGrisMetal, true);
                Boite(racine, "Drapeau", x + 0.85f, 7.2f, 0.5f, 1.6f, 1f, 0.03f, orange);
            }
            return racine;
        }
    }
}
