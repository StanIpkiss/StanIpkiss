using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Le ranch des Hill, en maquettes visuelles (aucun script de jeu : on visualise) : une énorme maison à colonnes,
    // une arène de rodéo, une écurie et ses chevaux, un poulailler et ses poules, un pâturage de vaches et de taureaux.
    // Chaque élément est un prefab (Prefabs/Ferme ; les animaux décoratifs dans Prefabs/Decor), créé une fois, jamais
    // écrasé. Pour une carte déjà construite : Migrations/AmenagementRanchHill.
    public static partial class ConstructeurScene
    {
        // Les éléments du ranch, dans le repère du domaine (vu de l'entrée : à droite, vers l'entrée), face à l'entrée.
        static readonly (string nom, System.Func<Transform> modele, float aDroite, float devant)[] ElementsRanchHill =
        {
            ("GrandeMaisonHill", ConstruireModeleGrandeMaisonHill, -18f, -26f),
            ("ArenaRodeoHill", ConstruireModeleArenaRodeo, 40f, 16f),
            ("EcurieHill", ConstruireModeleEcurie, 44f, -32f),
            ("PoulaillerHill", ConstruireModelePoulaillerHill, 8f, -36f),
            ("PaturageHill", ConstruireModelePaturageHill, -45f, 14f),
        };

        // Pose dans le domaine les éléments du ranch qui n'y sont pas encore ; « faits » reçoit leurs noms.
        static void AmenagerRanchHill(Transform domaine, Quaternion versEntree, System.Collections.Generic.List<string> faits = null)
        {
            foreach (var (nom, modele, aDroite, devant) in ElementsRanchHill)
            {
                if (domaine.Find(nom)) continue;
                var objet = PoserDansDomaine(nom, modele, domaine, DansLeDomaine(versEntree, aDroite, devant), versEntree);
                objet.name = nom;
                faits?.Add(nom);
            }
        }

        // ───── L'énorme maison ─────

        // Une demeure de style colonial : un corps central à deux étages, deux ailes, un portique de six colonnes sur
        // toute la hauteur, des rangées de fenêtres, des cheminées en pierre, un perron. Façade vers +Z.
        static Transform ConstruireModeleGrandeMaisonHill()
        {
            var r = new GameObject("GrandeMaisonHill").transform;
            var murs = MateriauExistant("MurManoir", new Color(0.94f, 0.92f, 0.86f));
            var pierre = MateriauExistant("PierreManoir", new Color(0.55f, 0.5f, 0.45f));
            var porte = MateriauExistant("PorteManoir", new Color(0.3f, 0.18f, 0.1f));
            var volets = MateriauExistant("VoletsManoir", new Color(0.16f, 0.24f, 0.2f));

            // Le corps central (18 × 10 × 16) et les deux ailes (12 × 7 × 13), sur un soubassement de pierre.
            Boite(r, "Soubassement", 0f, 0.4f, 0f, 43f, 0.8f, 16.4f, pierre, true);
            Boite(r, "Corps", 0f, 5.8f, 0f, 18f, 10f, 16f, murs, true);
            ToitDeuxPans(r, 0f, 10.8f, 0f, 18f, 16f, 32f, MatToit, murs);
            foreach (float x in new[] { -15f, 15f })
            {
                Boite(r, "Aile", x, 4.3f, -1f, 12f, 7f, 13f, murs, true);
                ToitDeuxPans(r, x, 7.8f, -1f, 12f, 13f, 30f, MatToit, murs);
                Boite(r, "Cheminee", x + Mathf.Sign(x) * 4.5f, 10f, -3f, 1.4f, 5f, 1.4f, pierre);
            }
            // Les fenêtres à volets : deux rangées sur le corps, une sur les ailes.
            void Fenetre(float x, float y, float z)
            {
                Boite(r, "Fenetre", x, y, z, 1.3f, 2f, 0.06f, MatVitre);
                foreach (float c in new[] { -1f, 1f }) Boite(r, "Volet", x + c * 0.95f, y, z + 0.02f, 0.55f, 2.1f, 0.06f, volets);
            }
            foreach (float y in new[] { 3.4f, 7.6f })
                foreach (float x in new[] { -6.5f, -3.5f, 3.5f, 6.5f })
                    Fenetre(x, y, 8.03f);
            Fenetre(0f, 7.6f, 8.03f);
            foreach (float x in new[] { -18.5f, -15f, -11.5f, 11.5f, 15f, 18.5f }) Fenetre(x, 3.6f, 5.53f);

            // Le portique : un perron, six colonnes, un fronton, la double porte.
            Boite(r, "Perron", 0f, 0.5f, 10f, 16f, 1f, 4f, pierre, true);
            foreach (float marche in new[] { 0f, 1f })
                Boite(r, "Marche", 0f, 0.15f + marche * 0.3f, 12.4f - marche * 0.4f, 8f, 0.3f, 0.8f, pierre, true);
            for (int i = 0; i < 6; i++)
                Bloc(PrimitiveType.Cylinder, "Colonne", r, new Vector3(-6.5f + i * 2.6f, 5.6f, 11.3f), new Vector3(0.7f, 4.6f, 0.7f), MatBlanc);
            Boite(r, "Entablement", 0f, 10.4f, 10.3f, 17f, 0.8f, 4.4f, MatBlanc);
            var fronton = Vide("Fronton", r, new Vector3(0f, 10.8f, 12.3f));
            fronton.localScale = new Vector3(1f, 0.28f, 1f);
            Bloc(PrimitiveType.Cube, "Triangle", fronton, Vector3.zero, new Vector3(12f, 12f, 0.3f), MatBlanc, false)
                .transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            Boite(r, "Porte", 0f, 2.4f, 8.04f, 2.6f, 3.6f, 0.08f, porte);
            PanneauEcrit(r, "Nom", new Vector3(0f, 10.4f, 12.53f), new Vector2(6f, 0.6f), "HILL", MatBlanc, new Color(0.7f, 0.55f, 0.2f), 0.45f);
            return r;
        }

        // ───── L'arène de rodéo ─────

        // Une arène de 34 × 22 m : un sol de sable, une barrière de bois haute, une entrée, des gradins sur un long côté,
        // la cabine du speaker sur pilotis (« HILL RODEO »), quatre stalles de départ au fond, quatre projecteurs.
        static Transform ConstruireModeleArenaRodeo()
        {
            var r = new GameObject("ArenaRodeoHill").transform;
            var bois = MateriauExistant("BoisArene", new Color(0.42f, 0.28f, 0.17f));
            var sable = MateriauExistant("SableArene", new Color(0.78f, 0.66f, 0.48f));
            const float L = 34f, P = 22f;
            Boite(r, "Sable", 0f, 0.03f, 0f, L, 0.06f, P, sable);

            // La barrière : trois lisses, un poteau tous les 2,5 m ; l'entrée au milieu du côté avant.
            void Barriere(Vector3 a, Vector3 b)
            {
                Vector3 ab = b - a;
                var rotation = Quaternion.LookRotation(ab.normalized);
                foreach (float h in new[] { 0.5f, 1.1f, 1.7f })
                    Bloc(PrimitiveType.Cube, "Lisse", r, (a + b) / 2f + Vector3.up * h, new Vector3(0.1f, 0.15f, ab.magnitude), bois)
                        .transform.localRotation = rotation;
                int n = Mathf.Max(1, Mathf.RoundToInt(ab.magnitude / 2.5f));
                for (int i = 0; i <= n; i++)
                    Bloc(PrimitiveType.Cube, "Poteau", r, Vector3.Lerp(a, b, i / (float)n) + Vector3.up * 1f, new Vector3(0.2f, 2f, 0.2f), bois);
            }
            float x = L / 2f, z = P / 2f;
            Barriere(new Vector3(-x, 0f, -z), new Vector3(x, 0f, -z));
            Barriere(new Vector3(-x, 0f, -z), new Vector3(-x, 0f, z));
            Barriere(new Vector3(x, 0f, -z), new Vector3(x, 0f, z));
            Barriere(new Vector3(-x, 0f, z), new Vector3(-2.5f, 0f, z));
            Barriere(new Vector3(2.5f, 0f, z), new Vector3(x, 0f, z));

            // Les gradins, le long du côté gauche (dehors), quatre rangs.
            for (int rang = 0; rang < 4; rang++)
                Boite(r, "Gradin", -x - 2f - rang * 0.9f, 0.35f + rang * 0.45f, 0f, 0.9f, 0.7f + rang * 0.9f, 20f, MatGrisMetal, true);

            // La cabine du speaker, sur pilotis, au coin du fond.
            var cabine = Vide("CabineSpeaker", r, new Vector3(x - 3f, 0f, -z - 3f));
            foreach (float cx in new[] { -1.2f, 1.2f })
                foreach (float cz in new[] { -1.2f, 1.2f })
                    Boite(cabine, "Pilotis", cx, 1.6f, cz, 0.2f, 3.2f, 0.2f, bois);
            Boite(cabine, "Cabine", 0f, 4.4f, 0f, 3f, 2.4f, 3f, bois, true);
            Boite(cabine, "Vitre", 0f, 4.6f, 1.52f, 2.4f, 1f, 0.05f, MatVitre);
            Boite(cabine, "Toit", 0f, 5.7f, 0f, 3.6f, 0.15f, 3.6f, MatToit);
            PanneauEcrit(cabine, "Enseigne", new Vector3(0f, 6.4f, 1.6f), new Vector2(3.4f, 0.7f), "HILL RODEO", MatNoir, new Color(0.96f, 0.79f, 0.32f), 0.4f);

            // Les stalles de départ, au fond : quatre couloirs étroits fermés par une porte.
            for (int i = 0; i < 4; i++)
            {
                float sx = -6f + i * 2.4f;
                foreach (float c in new[] { -1.2f, 1.2f })
                    Boite(r, "Cloison", sx + c, 1f, -z - 2f, 0.12f, 2f, 4f, bois, true);
                Boite(r, "Porte", sx, 1f, -z + 0.05f, 2.2f, 1.8f, 0.1f, MateriauExistant("RougeEnseigne", new Color(0.7f, 0.12f, 0.1f)));
            }

            // Les projecteurs, aux quatre coins.
            foreach (float cx in new[] { -x - 1f, x + 1f })
                foreach (float cz in new[] { -z - 1f, z + 1f })
                {
                    Boite(r, "Mat", cx, 4.5f, cz, 0.25f, 9f, 0.25f, MatGrisMetal);
                    Boite(r, "Projecteur", cx, 9.1f, cz, 1.2f, 0.5f, 0.5f, MatNoir);
                }
            return r;
        }

        // ───── L'écurie ─────

        // Une longue écurie de bois rouge (26 × 10 m) à toit à deux pans, huit portes de box à croisillons blancs, un
        // lanterneau et sa girouette au milieu du faîte ; devant, un paddock clôturé de blanc avec trois chevaux.
        static Transform ConstruireModeleEcurie()
        {
            var r = new GameObject("EcurieHill").transform;
            var bois = MateriauExistant("BoisEcurie", new Color(0.45f, 0.2f, 0.13f));
            var blanc = MatBlanc;
            Boite(r, "Murs", 0f, 2.75f, 0f, 26f, 5.5f, 10f, bois, true);
            ToitDeuxPans(r, 0f, 5.5f, 0f, 26f, 10f, 35f, MateriauExistant("ToitGrangeSombre", new Color(0.25f, 0.22f, 0.2f)), bois);
            for (int i = 0; i < 8; i++)
            {
                float px = -10.5f + i * 3f;
                Boite(r, "Box", px, 1.3f, 5.03f, 2.2f, 2.5f, 0.08f, MateriauExistant("BoisSombre", new Color(0.33f, 0.21f, 0.12f)));
                foreach (float angle in new[] { 48f, -48f })
                    Boite(r, "Croisillon", px, 1.3f, 5.09f, 3.2f, 0.14f, 0.04f, blanc).transform.localRotation = Quaternion.Euler(0f, 0f, angle);
                Boite(r, "Cadre", px, 2.62f, 5.07f, 2.4f, 0.14f, 0.05f, blanc);
            }
            Boite(r, "Lanterneau", 0f, 9.2f, 0f, 2.4f, 1.6f, 2.4f, bois);
            Boite(r, "ToitLanterneau", 0f, 10.1f, 0f, 3f, 0.15f, 3f, MatToit);
            Boite(r, "Girouette", 0f, 10.9f, 0f, 0.05f, 1.4f, 0.05f, MatNoir);
            Boite(r, "Fleche", 0f, 11.4f, 0f, 1.2f, 0.06f, 0.06f, MatNoir);

            // Le paddock devant (26 × 9 m), et trois chevaux.
            var blancCloture = MateriauExistant("ClotureBlanche", new Color(0.95f, 0.95f, 0.93f));
            Troncon(r, new Vector3(-13f, 0f, 5.5f), new Vector3(-13f, 0f, 14.5f), blancCloture);
            Troncon(r, new Vector3(13f, 0f, 5.5f), new Vector3(13f, 0f, 14.5f), blancCloture);
            Troncon(r, new Vector3(-13f, 0f, 14.5f), new Vector3(-2f, 0f, 14.5f), blancCloture);
            Troncon(r, new Vector3(2f, 0f, 14.5f), new Vector3(13f, 0f, 14.5f), blancCloture);
            var cheval = PrefabModele("ChevalDecor", ConstruireModeleCheval, "Decor");
            foreach (var (cx, cz, angle) in new[] { (-7f, 9f, 30f), (1f, 11f, 160f), (8f, 8f, 260f) })
                PoserDans(cheval, r, new Vector3(cx, 0f, cz), angle);
            return r;
        }

        // ───── Le poulailler ─────

        // Un poulailler soigné : la cabane blanche sur pieds, toit rouge, rampe, pondoirs sur le côté ; un enclos grillagé
        // devant, et cinq poules.
        static Transform ConstruireModelePoulaillerHill()
        {
            var r = new GameObject("PoulaillerHill").transform;
            var blanc = MatBlanc;
            var rouge = MateriauExistant("GrangeRouge", new Color(0.62f, 0.16f, 0.12f));
            foreach (float cx in new[] { -2.6f, 2.6f })
                foreach (float cz in new[] { -1.6f, 1.6f })
                    Boite(r, "Pied", cx, 0.35f, cz - 2f, 0.15f, 0.7f, 0.15f, blanc);
            Boite(r, "Cabane", 0f, 1.85f, -2f, 6f, 2.3f, 4f, blanc, true);
            ToitDeuxPans(r, 0f, 3f, -2f, 6f, 4f, 30f, rouge, blanc);
            Boite(r, "Pondoirs", 3.4f, 1.4f, -2f, 0.8f, 0.9f, 2.6f, rouge);
            Boite(r, "Rampe", 0f, 0.4f, 0.6f, 0.7f, 0.06f, 1.6f, MateriauExistant("BoisSombre", new Color(0.33f, 0.21f, 0.12f)))
                .transform.localRotation = Quaternion.Euler(-28f, 0f, 0f);
            Boite(r, "Trappe", 0f, 1.1f, 0.03f, 0.7f, 0.6f, 0.05f, MatSombre);

            // L'enclos grillagé (8 × 6 m) : des poteaux, une lisse en haut, un grillage très fin (gris, transparent de loin).
            var grillage = MateriauExistant("Grillage", new Color(0.55f, 0.57f, 0.58f));
            void Cote(Vector3 a, Vector3 b)
            {
                Vector3 ab = b - a;
                var rotation = Quaternion.LookRotation(ab.normalized);
                Bloc(PrimitiveType.Cube, "Lisse", r, (a + b) / 2f + Vector3.up * 1.6f, new Vector3(0.06f, 0.06f, ab.magnitude), blanc).transform.localRotation = rotation;
                Bloc(PrimitiveType.Cube, "Grillage", r, (a + b) / 2f + Vector3.up * 0.8f, new Vector3(0.01f, 1.6f, ab.magnitude), grillage).transform.localRotation = rotation;
                int n = Mathf.Max(1, Mathf.RoundToInt(ab.magnitude / 2f));
                for (int i = 0; i <= n; i++)
                    Bloc(PrimitiveType.Cube, "Poteau", r, Vector3.Lerp(a, b, i / (float)n) + Vector3.up * 0.85f, new Vector3(0.1f, 1.7f, 0.1f), blanc, false);
            }
            Cote(new Vector3(-4f, 0f, 0f), new Vector3(-4f, 0f, 6f));
            Cote(new Vector3(4f, 0f, 0f), new Vector3(4f, 0f, 6f));
            Cote(new Vector3(-4f, 0f, 6f), new Vector3(4f, 0f, 6f));
            var poule = PrefabModele("PouleDecor", ConstruireModelePouleDecor, "Decor");
            foreach (var (cx, cz, angle) in new[] { (-2f, 2f, 20f), (1.5f, 3f, 200f), (-0.5f, 4.5f, 120f), (2.5f, 1.5f, 300f), (-3f, 4.8f, 80f) })
                PoserDans(poule, r, new Vector3(cx, 0f, cz), angle);
            return r;
        }

        // ───── Le pâturage des vaches et des taureaux ─────

        // Un grand pâturage (28 × 38 m) clôturé de blanc, ouvert vers l'avant, avec un abreuvoir, un râtelier plein de
        // foin, sept vaches et deux taureaux.
        static Transform ConstruireModelePaturageHill()
        {
            var r = new GameObject("PaturageHill").transform;
            var blanc = MateriauExistant("ClotureBlanche", new Color(0.95f, 0.95f, 0.93f));
            const float X = 14f, Z = 19f;
            Troncon(r, new Vector3(-X, 0f, -Z), new Vector3(X, 0f, -Z), blanc);
            Troncon(r, new Vector3(-X, 0f, -Z), new Vector3(-X, 0f, Z), blanc);
            Troncon(r, new Vector3(X, 0f, -Z), new Vector3(X, 0f, Z), blanc);
            Troncon(r, new Vector3(-X, 0f, Z), new Vector3(-2.5f, 0f, Z), blanc);
            Troncon(r, new Vector3(2.5f, 0f, Z), new Vector3(X, 0f, Z), blanc);

            Boite(r, "Abreuvoir", 8f, 0.35f, -8f, 3f, 0.7f, 1f, MatGrisMetal, true);
            Boite(r, "Eau", 8f, 0.62f, -8f, 2.8f, 0.04f, 0.8f, MateriauExistant("EauPiscine", new Color(0.2f, 0.62f, 0.82f)));
            var foin = MateriauExistant("FoinDecor", new Color(0.82f, 0.7f, 0.38f));
            Boite(r, "Ratelier", -8f, 0.9f, -10f, 3f, 1.8f, 1.6f, MateriauExistant("BoisSombre", new Color(0.33f, 0.21f, 0.12f)), true);
            Boite(r, "Foin", -8f, 1.9f, -10f, 2.8f, 0.6f, 1.4f, foin);

            var vache = PrefabModele("VacheDecor", ConstruireModeleVache, "Decor");
            var taureau = PrefabModele("TaureauDecor", ConstruireModeleTaureau, "Decor");
            foreach (var (cx, cz, angle) in new[] { (-6f, 6f, 40f), (-2f, 10f, 190f), (3f, 4f, 100f), (6f, 12f, 250f), (-9f, -3f, 330f), (2f, -6f, 15f), (-4f, -12f, 160f) })
                PoserDans(vache, r, new Vector3(cx, 0f, cz), angle);
            foreach (var (cx, cz, angle) in new[] { (9f, 0f, 210f), (-10f, 13f, 70f) })
                PoserDans(taureau, r, new Vector3(cx, 0f, cz), angle);
            return r;
        }

        // ───── Les animaux décoratifs (immobiles, sans script) ─────

        // Une vache noire et blanche (pivot au sol, la tête vers +Z).
        static Transform ConstruireModeleVache()
        {
            var r = new GameObject("VacheDecor").transform;
            var robe = MateriauExistant("RobeVacheBlanche", new Color(0.93f, 0.92f, 0.88f));
            var taches = MateriauExistant("RobeVacheNoire", new Color(0.1f, 0.1f, 0.1f));
            var rose = MateriauExistant("MuseauVache", new Color(0.85f, 0.6f, 0.58f));
            Animal(r, robe, taches, corps: new Vector3(0.9f, 0.95f, 1.9f), hautCorps: 1.05f, pattes: 0.7f);
            Boite(r, "Tache", 0.3f, 1.25f, 0.2f, 0.32f, 0.5f, 0.7f, taches);
            Boite(r, "Tache", -0.25f, 1.05f, -0.45f, 0.42f, 0.55f, 0.5f, taches);
            Boite(r, "Museau", 0f, 1.2f, 1.47f, 0.32f, 0.22f, 0.12f, rose);
            return r;
        }

        // Un taureau noir, massif, aux cornes claires.
        static Transform ConstruireModeleTaureau()
        {
            var r = new GameObject("TaureauDecor").transform;
            var robe = MateriauExistant("RobeTaureau", new Color(0.12f, 0.09f, 0.08f));
            var corne = MateriauExistant("CorneTaureau", new Color(0.88f, 0.84f, 0.72f));
            Animal(r, robe, robe, corps: new Vector3(1.15f, 1.25f, 2.2f), hautCorps: 1.2f, pattes: 0.75f);
            Boite(r, "Bosse", 0f, 1.95f, 0.55f, 0.9f, 0.35f, 0.7f, robe);
            foreach (float c in new[] { -1f, 1f })
                Boite(r, "Corne", c * 0.38f, 1.62f, 1.4f, 0.4f, 0.09f, 0.09f, corne).transform.localRotation = Quaternion.Euler(0f, 0f, c * 25f);
            return r;
        }

        // Le corps commun d'une vache ou d'un taureau : tronc, quatre pattes, tête basse, queue.
        static void Animal(Transform r, Material robe, Material sabots, Vector3 corps, float hautCorps, float pattes)
        {
            Boite(r, "Corps", 0f, hautCorps, 0f, corps.x, corps.y, corps.z, robe);
            foreach (float px in new[] { -corps.x * 0.32f, corps.x * 0.32f })
                foreach (float pz in new[] { -corps.z * 0.38f, corps.z * 0.38f })
                {
                    Boite(r, "Patte", px, pattes / 2f, pz, 0.2f, pattes, 0.22f, robe);
                    Boite(r, "Sabot", px, 0.05f, pz, 0.22f, 0.1f, 0.24f, sabots);
                }
            Boite(r, "Tete", 0f, hautCorps + 0.2f, corps.z / 2f + 0.35f, corps.x * 0.5f, corps.y * 0.5f, 0.6f, robe);
            Boite(r, "Queue", 0f, hautCorps - 0.1f, -corps.z / 2f - 0.03f, 0.06f, 0.8f, 0.06f, robe);
        }

        // Un cheval bai, crinière et queue sombres (pivot au sol, la tête vers +Z).
        static Transform ConstruireModeleCheval()
        {
            var r = new GameObject("ChevalDecor").transform;
            var robe = MateriauExistant("RobeCheval", new Color(0.45f, 0.26f, 0.14f));
            var crins = MateriauExistant("CrinsCheval", new Color(0.12f, 0.08f, 0.06f));
            Boite(r, "Corps", 0f, 1.35f, 0f, 0.65f, 0.75f, 1.8f, robe);
            foreach (float px in new[] { -0.22f, 0.22f })
                foreach (float pz in new[] { -0.7f, 0.7f })
                {
                    Boite(r, "Patte", px, 0.5f, pz, 0.15f, 1f, 0.17f, robe);
                    Boite(r, "Sabot", px, 0.05f, pz, 0.17f, 0.1f, 0.19f, crins);
                }
            var cou = Boite(r, "Cou", 0f, 1.85f, 0.95f, 0.35f, 0.95f, 0.45f, robe);
            cou.transform.localRotation = Quaternion.Euler(30f, 0f, 0f);
            Boite(r, "Criniere", 0f, 1.95f, 0.85f, 0.1f, 0.9f, 0.2f, crins).transform.localRotation = Quaternion.Euler(30f, 0f, 0f);
            Boite(r, "Tete", 0f, 2.25f, 1.35f, 0.3f, 0.32f, 0.65f, robe).transform.localRotation = Quaternion.Euler(25f, 0f, 0f);
            Boite(r, "Queue", 0f, 1.2f, -0.98f, 0.12f, 0.8f, 0.12f, crins).transform.localRotation = Quaternion.Euler(-15f, 0f, 0f);
            return r;
        }

        // Une poule blanche (la forme de la poule du jeu, sans son script).
        static Transform ConstruireModelePouleDecor()
        {
            var r = new GameObject("PouleDecor").transform;
            var plumes = MateriauExistant("PoulePlumes", new Color(0.93f, 0.9f, 0.82f));
            var crete = MateriauExistant("PouleCrete", new Color(0.85f, 0.15f, 0.12f));
            var bec = MateriauExistant("PouleBec", new Color(0.95f, 0.65f, 0.15f));
            Boite(r, "Corps", 0f, 0.26f, 0f, 0.26f, 0.24f, 0.36f, plumes);
            foreach (float x in new[] { -0.06f, 0.06f }) Boite(r, "Patte", x, 0.07f, 0.02f, 0.03f, 0.14f, 0.03f, bec);
            Boite(r, "Queue", 0f, 0.38f, -0.18f, 0.16f, 0.18f, 0.06f, plumes).transform.localRotation = Quaternion.Euler(-30f, 0f, 0f);
            Boite(r, "Tete", 0f, 0.42f, 0.2f, 0.13f, 0.15f, 0.13f, plumes);
            Boite(r, "Bec", 0f, 0.41f, 0.29f, 0.05f, 0.04f, 0.06f, bec);
            Boite(r, "Crete", 0f, 0.52f, 0.2f, 0.03f, 0.06f, 0.1f, crete);
            return r;
        }
    }
}
