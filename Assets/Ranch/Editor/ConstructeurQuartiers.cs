using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Les quartiers de Beckwood autour du centre-ville, posés sur la carte principale (coordonnées du plan, voir
    // ConstructeurCartePrincipale). La route commerciale à l'entrée de la ville (motel, fast-food, supermarché,
    // concessionnaire), le quartier résidentiel au nord (des maisons sur leur lot : allée, clôture blanche, boîte aux
    // lettres, parfois un pick-up et un arbre), les équipements à l'est (école et son bus, église, parc, terrain de
    // football, arène de rodéo), la zone agricole et industrielle au sud (garage, élévateur à grain, coopérative,
    // entrepôt, voie ferrée et ses wagons, casse auto). Les bâtiments sont des prefabs (ConstructeurModelesQuartiers).
    public static partial class ConstructeurScene
    {
        // ───── Outils ─────

        static Transform Groupe(Transform parent, string nom)
        {
            var groupe = new GameObject(nom).transform;
            groupe.SetParent(parent, false);
            return groupe;
        }

        // Une instance du prefab « nom » au point (px, py) du plan, tournée de « angle » degrés (0 : sa façade, +Z,
        // regarde le nord ; 90 l'est ; 180 le sud ; 270 l'ouest).
        static Transform PoserModele(string nom, System.Func<Transform> modele, Transform parent, float px, float py, float angle,
            string dossier = DossierVille)
        {
            var objet = InstancierPrefab(nom, modele, Plan(px, py), Quaternion.Euler(0f, angle, 0f), dossier);
            objet.SetParent(parent, true);
            return objet;
        }

        // Une instance d'un prefab déjà fait, dans le repère d'un parent.
        static GameObject PoserDans(GameObject prefab, Transform parent, Vector3 position, float angle, float echelle = 1f)
        {
            var objet = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            objet.transform.SetLocalPositionAndRotation(position, Quaternion.Euler(0f, angle, 0f));
            if (echelle != 1f) objet.transform.localScale = Vector3.one * echelle;
            return objet;
        }

        // Une dalle plate (asphalte, gravier…) entre deux points du plan, le dessus à « dessus » m.
        static void DallePlan(Transform parent, string nom, float px0, float py0, float px1, float py1, float dessus, Material materiau)
        {
            Vector3 a = Plan(px0, py0), b = Plan(px1, py1);
            Bloc(PrimitiveType.Cube, nom, parent, new Vector3((a.x + b.x) / 2f, dessus - 0.04f, (a.z + b.z) / 2f),
                new Vector3(Mathf.Abs(b.x - a.x), 0.08f, Mathf.Abs(b.z - a.z)), materiau, false);
        }

        // Une allée plate (gravier, terre…) de « largeur » m entre deux points du repère de « parent », au ras du sol.
        static void AlleeEntre(Transform parent, Vector3 a, Vector3 b, float largeur, Material materiau)
        {
            Vector3 ab = b - a;
            ab.y = 0f;
            if (ab.sqrMagnitude < 0.01f) return;
            var allee = Bloc(PrimitiveType.Cube, "Allee", parent, (a + b) / 2f + Vector3.up * 0.03f,
                new Vector3(largeur, 0.06f, ab.magnitude + largeur * 0.5f), materiau, false);
            allee.transform.localRotation = Quaternion.LookRotation(ab.normalized);
        }

        static GameObject[] ModelesVoitures() => new[]
        {
            PrefabModele("PickUpRouge", () => ConstruireModelePickUp("PickUpRouge", new Color(0.62f, 0.12f, 0.1f)), DossierVehicules),
            PrefabModele("PickUpGris", () => ConstruireModelePickUp("PickUpGris", new Color(0.6f, 0.6f, 0.6f)), DossierVehicules),
            PrefabModele("PickUpBleu", () => ConstruireModelePickUp("PickUpBleu", new Color(0.16f, 0.27f, 0.5f)), DossierVehicules),
            PrefabModele("BerlineBlanche", () => ConstruireModeleBerline("BerlineBlanche", new Color(0.9f, 0.9f, 0.88f)), DossierVehicules),
            PrefabModele("BerlineNoire", () => ConstruireModeleBerline("BerlineNoire", new Color(0.12f, 0.12f, 0.13f)), DossierVehicules),
        };

        // ───── La route commerciale ─────

        // À l'entrée de la ville, de part et d'autre de la route qui arrive du col : au nord le motel et le supermarché
        // (le parking devant, côté route), au sud le fast-food et le concessionnaire de pick-ups.
        static void ConstruireRouteCommerciale(Transform parent)
        {
            var quartier = Groupe(parent, "Route commerciale");
            var hasard = new System.Random(5);
            var voitures = ModelesVoitures();
            PoserModele("Motel", ConstruireModeleMotel, quartier, 370f, 389f, 180f);
            var supermarche = PoserModele("Supermarche", ConstruireModeleSupermarche, quartier, 421f, 391f, 180f);
            PoserModele("FastFood", ConstruireModeleFastFood, quartier, 360f, 448f, 0f);
            var concession = PoserModele("Concessionnaire", ConstruireModeleConcessionnaire, quartier, 415f, 449f, 0f);

            // Les pick-ups à vendre, en deux rangées sur le parking du concessionnaire.
            for (int i = 0; i < 8; i++)
                PoserDans(voitures[i % 3], concession, new Vector3(-17f + i * 4.6f, 0f, i % 2 == 0 ? 5f : 10.5f), 0f);
            // Des voitures sur les places du supermarché.
            for (int i = 0; i < 14; i++)
            {
                if (hasard.NextDouble() < 0.45) continue;
                float x = -19.5f + (i % 7) * 6f, z = i < 7 ? 10.5f : 17.5f;
                PoserDans(voitures[hasard.Next(voitures.Length)], supermarche, new Vector3(x, 0f, z), i < 7 ? 0f : 180f);
            }
        }

        // ───── Le quartier résidentiel ─────

        // Trois rues d'ouest en est (Oak Street, ajoutée le 2026-10-16 pour une ville serrée comme sur le plan de Benjamin,
        // Elm Street, Pine Street), coupées par 1st et 2nd Avenue : des lots de 18 m de chaque côté, entre les avenues.
        static readonly float[] RuesResidentielles = { 245f, 295f, 345f };
        static readonly (float debut, float fin)[] TronconsResidentiels = { (455f, 486f), (498f, 564f), (576f, 640f) };
        const float LargeurLot = 18f;
        static readonly (string nom, Color couleur)[] CouleursMaisons =
        {
            ("Blanche", new Color(0.92f, 0.91f, 0.88f)), ("Bleue", new Color(0.55f, 0.66f, 0.76f)), ("Jaune", new Color(0.88f, 0.8f, 0.55f)),
            ("Verte", new Color(0.6f, 0.7f, 0.58f)), ("Grise", new Color(0.62f, 0.62f, 0.6f)),
        };

        // Chaque lot, dans son repère (la maison au milieu, sa façade vers la rue, +Z) : la maison et son garage,
        // l'allée du garage et le chemin de la porte, la clôture blanche (coupée pour les deux), la boîte aux lettres,
        // parfois un pick-up dans l'allée et un arbre dans le jardin.
        static void ConstruireQuartierResidentiel(Materiaux m, Transform parent)
        {
            var quartier = Groupe(parent, "Quartier résidentiel");
            ConstruireRuesResidentielles(quartier);
            var hasard = new System.Random(21);
            var blanc = MateriauExistant("ClotureBlanche", new Color(0.95f, 0.95f, 0.93f));
            var beton = MateriauExistant("Trottoir", new Color(0.62f, 0.6f, 0.57f));
            var noir = MateriauExistant("MetalNoir", new Color(0.08f, 0.08f, 0.08f));
            var arbre = PrefabModele("Arbre", () => ConstruireModeleArbre(m), "Decor");
            var voitures = ModelesVoitures();
            int numero = 0;
            foreach (float rue in RuesResidentielles)
                foreach (float cote in new[] { -1f, 1f })
                    foreach (var (debut, fin) in TronconsResidentiels)
                    {
                        int lots = Mathf.FloorToInt((fin - debut) / LargeurLot);
                        float marge = (fin - debut - lots * LargeurLot) / 2f;
                        for (int k = 0; k < lots; k++)
                        {
                            float px = debut + marge + LargeurLot * (k + 0.5f), py = rue + cote * 15f;
                            var lot = Groupe(quartier, "Lot");
                            lot.SetPositionAndRotation(Plan(px, py), Quaternion.Euler(0f, cote < 0f ? 180f : 0f, 0f));
                            var (nomCouleur, couleur) = CouleursMaisons[numero++ % CouleursMaisons.Length];
                            string nom = "Maison" + nomCouleur;
                            PoserDans(PrefabModele(nom, () => ConstruireModeleMaisonResidence(nom, couleur), DossierVille), lot, Vector3.zero, 0f);

                            // (L'allée et le chemin s'arrêtent au bord du trottoir, à 9,5 m du milieu du lot : ils ne le traversent pas.)
                            Bloc(PrimitiveType.Cube, "Allee", lot, new Vector3(5f, 0.03f, 5.75f), new Vector3(3.6f, 0.06f, 7.5f), beton, false);
                            Bloc(PrimitiveType.Cube, "Chemin", lot, new Vector3(-2f, 0.03f, 7.75f), new Vector3(1.2f, 0.06f, 3.5f), beton, false);
                            Troncon(lot, new Vector3(-8.5f, 0f, 9.5f), new Vector3(-2.9f, 0f, 9.5f), blanc);
                            Troncon(lot, new Vector3(-1.1f, 0f, 9.5f), new Vector3(2.9f, 0f, 9.5f), blanc);
                            Bloc(PrimitiveType.Cube, "PoteauBoite", lot, new Vector3(-6.8f, 0.6f, 10.8f), new Vector3(0.1f, 1.2f, 0.1f), noir, false);
                            Bloc(PrimitiveType.Cube, "BoiteAuxLettres", lot, new Vector3(-6.8f, 1.3f, 10.8f), new Vector3(0.25f, 0.28f, 0.5f), noir, false);
                            if (hasard.NextDouble() < 0.55) PoserDans(voitures[hasard.Next(voitures.Length)], lot, new Vector3(5f, 0f, 6.8f), 0f);
                            if (hasard.NextDouble() < 0.6) PoserDans(arbre, lot, new Vector3(-6f, 0f, 6.5f), (float)hasard.NextDouble() * 360f, 0.7f);
                        }
                    }
        }

        // Les rues du quartier, comme au centre-ville : pour Elm et Pine (d'ouest en est), de l'asphalte net et une ligne
        // jaune discontinue ; un trottoir de chaque côté des rues et de 1st et 2nd Avenue (avec collider : on y monte),
        // coupés aux carrefours. L'asphalte des avenues et de la route de Stanley est posé avec les autres routes.
        const float DemiRueResidentielle = 4f, TrottoirResidentiel = 1.5f;
        static readonly (float x, float nord, float sud, bool trottoirs)[] AvenuesResidentielles =
        {
            (449f, 241f, 413f, false), (492f, 241f, 392f, true), (570f, 241f, 392f, true),
        };
        const float DebutRuesResidentielles = 445f, FinRuesResidentielles = 641f;

        static void ConstruireRuesResidentielles(Transform quartier)
        {
            // Avec le pack RoadKit, les rues sont faites de ses tuiles (ConstructeurRoutesKit) : ni dalles ni trottoirs ici.
            if (KitRoutesDisponible()) return;
            var rues = Groupe(quartier, "Rues");
            var asphalte = MatAsphalte;
            var dalle = MatBeton;
            var jaune = MateriauExistant("LigneJaune", new Color(0.95f, 0.75f, 0.12f));
            const float d = DemiRueResidentielle, t = TrottoirResidentiel;

            void Plaque(string nom, float px0, float py0, float px1, float py1, float dessus, float epaisseur, Material materiau, bool collider)
            {
                Vector3 a = Plan(px0, py0), b = Plan(px1, py1);
                Bloc(PrimitiveType.Cube, nom, rues, new Vector3((a.x + b.x) / 2f, dessus - epaisseur / 2f, (a.z + b.z) / 2f),
                    new Vector3(Mathf.Abs(b.x - a.x), epaisseur, Mathf.Abs(b.z - a.z)), materiau, collider);
            }
            bool DansUneRue(float py) { foreach (float rue in RuesResidentielles) if (Mathf.Abs(py - rue) < d + t) return true; return false; }

            // Les rues d'ouest en est, leur ligne jaune et leurs trottoirs, coupés aux avenues.
            foreach (float rue in RuesResidentielles)
            {
                Plaque("Rue", DebutRuesResidentielles, rue - d, FinRuesResidentielles, rue + d, 0.04f, 0.08f, asphalte, false);
                var bornes = new System.Collections.Generic.List<float> { DebutRuesResidentielles };
                foreach (var avenue in AvenuesResidentielles) { bornes.Add(avenue.x - d); bornes.Add(avenue.x + d); }
                bornes.Add(FinRuesResidentielles);
                bornes.Sort();
                for (int k = 0; k + 1 < bornes.Count; k += 2)
                {
                    float x0 = bornes[k], x1 = bornes[k + 1];
                    if (x1 - x0 < 2f) continue;
                    for (float x = x0 + 3f; x + 3f < x1 - 2f; x += 6f)
                        Plaque("LigneJaune", x, rue - 0.06f, x + 3f, rue + 0.06f, 0.05f, 0.02f, jaune, false);
                    foreach (float cote in new[] { -1f, 1f })
                    {
                        float y0 = rue + cote * d, y1 = rue + cote * (d + t);
                        // D'un bord d'avenue à l'autre : il couvre aussi les coins des trottoirs des avenues.
                        Plaque("Trottoir", x0, y0, x1, y1, 0.12f, 0.12f, dalle, true);
                    }
                }
            }

            // Les trottoirs des avenues, du nord au sud, entre les rues (l'asphalte des avenues est celui des routes de la
            // carte, ConstructeurRoutes).
            foreach (var (x, nord, sud, trottoirs) in AvenuesResidentielles)
            {
                var bornes = new System.Collections.Generic.List<float> { nord };
                foreach (float rue in RuesResidentielles)
                    if (rue > nord && rue < sud) { bornes.Add(rue - d); bornes.Add(rue + d); }
                bornes.Add(sud);
                for (int k = 0; k + 1 < bornes.Count; k += 2)
                {
                    float y0 = bornes[k], y1 = bornes[k + 1];
                    if (!trottoirs) continue;
                    foreach (float cote in new[] { -1f, 1f })
                    {
                        // Entre les trottoirs des rues (ils vont déjà jusqu'au bord de l'avenue).
                        float debut = DansUneRue(y0) ? y0 + t : y0, fin = DansUneRue(y1) ? y1 - t : y1;
                        if (fin - debut > 1f) Plaque("Trottoir", x + cote * d, debut, x + cote * (d + t), fin, 0.12f, 0.12f, dalle, true);
                    }
                }
            }
        }

        // ───── Les équipements ─────

        // À l'est, le long de la rue des équipements (3rd Avenue) : l'école et son bus, l'église, le parc et son
        // kiosque, le terrain de football, l'arène de rodéo.
        static void ConstruireEquipements(Materiaux m, Transform parent)
        {
            var quartier = Groupe(parent, "Équipements");
            PoserModele("Ecole", ConstruireModeleEcole, quartier, 680f, 300f, 270f);
            PoserModele("BusScolaire", ConstruireModeleBusScolaire, quartier, 655f, 292f, 0f, DossierVehicules);
            PoserModele("Eglise", ConstruireModeleEglise, quartier, 690f, 355f, 270f);
            PoserModele("TerrainFootball", ConstruireModeleTerrainFootball, quartier, 700f, 418f, 0f);
            PoserModele("AreneRodeo", ConstruireModeleAreneRodeo, quartier, 700f, 490f, 0f);
            // Un quartier serré comme sur le plan de Benjamin (2026-10-16) : les parkings de l'école, de l'église et de
            // l'arène le long de la rue, le gymnase derrière l'école, les courts de tennis entre le terrain de football et
            // l'arène, le terrain de baseball sous l'arène.
            foreach (var (y0, y1) in new[] { (276f, 324f), (340f, 370f), (470f, 510f) })
            {
                DallePlan(quartier, "Parking", 650f, y0, 668f, y1, 0.05f, MatAsphalte);
                for (float y = y0 + 1.5f; y < y1 - 1f; y += 3f)
                    DallePlan(quartier, "LigneParking", 658f, y, 667f, y + 0.12f, 0.06f, MatBlanc);
            }
            PoserModele("Gymnase", ConstruireModeleGymnase, quartier, 720f, 298f, 270f);
            PoserModele("CourtsTennis", ConstruireModeleCourtsTennis, quartier, 700f, 453f, 0f);
            PoserModele("TerrainBaseball", ConstruireModeleTerrainBaseball, quartier, 700f, 553f, 0f);

            // Le parc : deux allées en croix, le kiosque au milieu, des bancs et des arbres.
            var parc = Groupe(quartier, "Parc");
            var gravier = MateriauExistant("Gravier", new Color(0.7f, 0.66f, 0.58f));
            DallePlan(parc, "Allee", 708f, 358f, 748f, 362f, 0.04f, gravier);
            DallePlan(parc, "Allee", 726f, 336f, 730f, 384f, 0.04f, gravier);
            PoserModele("Kiosque", ConstruireModeleKiosque, parc, 728f, 360f, 0f);
            var banc = PrefabModele("Banc", ConstruireModeleBanc, DossierVille);
            foreach (var (px, py, angle) in new[] { (716f, 356.5f, 180f), (740f, 356.5f, 180f), (716f, 363.5f, 0f), (740f, 363.5f, 0f) })
                PoserDans(banc, parc, Plan(px, py), angle);
            var arbre = PrefabModele("Arbre", () => ConstruireModeleArbre(m), "Decor");
            foreach (var (px, py) in new[] { (713f, 341f), (743f, 341f), (713f, 379f), (743f, 379f), (720f, 348f), (738f, 372f) })
                PoserDans(arbre, parc, Plan(px, py), px * 13f, 0.9f);
        }

        // ───── La zone agricole et industrielle ─────

        // Au sud du centre-ville, le long de la rue industrielle : le garage, l'élévateur à grain près des rails, la
        // coopérative agricole, l'entrepôt ; la voie ferrée d'ouest en est, ses passages à niveau et quatre wagons ; la
        // casse auto derrière les rails.
        static void ConstruireZoneIndustrielle(Transform parent)
        {
            var quartier = Groupe(parent, "Zone agricole et industrielle");
            PoserModele("GarageAuto", ConstruireModeleGarageAuto, quartier, 470f, 537f, 0f);
            PoserModele("ElevateurGrain", ConstruireModeleElevateurGrain, quartier, 515f, 560f, 0f);
            PoserModele("Cooperative", ConstruireModeleCooperative, quartier, 566f, 548f, 0f);
            PoserModele("Entrepot", ConstruireModeleEntrepot, quartier, 620f, 545f, 0f);
            ConstruireVoieFerree(quartier);
            ConstruireCasse(quartier);
        }

        // La voie : le ballast, deux rails et des traverses, de la route commerciale au bord est ; une croix de
        // Saint-André de chaque côté des deux passages à niveau ; quatre wagons-trémies devant l'élévateur.
        static void ConstruireVoieFerree(Transform parent)
        {
            var voie = Groupe(parent, "Voie ferrée");
            // Au milieu de son lieu (VoieFerreeCarte : descendue de 17 m le 2026-10-16, la route du tour passe au nord).
            float py = VoieFerreeCarte.CentrePlan.y;
            const float debut = 342f, fin = 750f;
            var ballast = MateriauExistant("Ballast", new Color(0.5f, 0.47f, 0.43f));
            var acier = MateriauExistant("Rail", new Color(0.35f, 0.33f, 0.31f));
            var bois = MateriauExistant("Traverse", new Color(0.3f, 0.22f, 0.16f));
            Vector3 a = Plan(debut, py), b = Plan(fin, py);
            float longueur = fin - debut, xMilieu = (a.x + b.x) / 2f;
            Bloc(PrimitiveType.Cube, "Ballast", voie, new Vector3(xMilieu, 0.1f, a.z), new Vector3(longueur, 0.2f, 3.4f), ballast, false);
            foreach (float dz in new[] { -0.72f, 0.72f })
                Bloc(PrimitiveType.Cube, "Rail", voie, new Vector3(xMilieu, 0.3f, a.z + dz), new Vector3(longueur, 0.14f, 0.08f), acier, false);
            for (float x = a.x + 0.5f; x < b.x; x += 2.5f)
                Bloc(PrimitiveType.Cube, "Traverse", voie, new Vector3(x, 0.22f, a.z), new Vector3(0.25f, 0.08f, 2.6f), bois, false);

            var croix = PrefabModele("CroixSaintAndre", ConstruireModeleCroixSaintAndre, DossierVille);
            foreach (float px in new[] { 492f, 570f })
            {
                PoserDans(croix, voie, Plan(px - 5f, py - 4f), 0f);
                PoserDans(croix, voie, Plan(px + 5f, py + 4f), 180f);
            }
            var wagon = PrefabModele("WagonTremie", ConstruireModeleWagonTremie, DossierVehicules);
            foreach (float px in new[] { 506f, 522f, 538f, 554f })
                PoserDans(wagon, voie, Plan(px, py, 0.3f), 90f);
        }

        // La casse auto : un haut mur de tôle autour du terrain (une entrée à l'ouest, vers la route) et des épaves
        // en vrac, certaines empilées.
        static void ConstruireCasse(Transform parent)
        {
            var casse = Groupe(parent, "Casse auto");
            var tole = MateriauExistant("ToleRouillee", new Color(0.45f, 0.33f, 0.25f));
            Vector3 c = CasseCarte.Centre;
            float x = CasseCarte.Taille.x / 2f, z = CasseCarte.Taille.y / 2f;
            const float hauteur = 2.5f, entree = 3f;
            Bloc(PrimitiveType.Cube, "Mur", casse, c + new Vector3(0f, hauteur / 2f, z), new Vector3(2f * x, hauteur, 0.1f), tole);
            Bloc(PrimitiveType.Cube, "Mur", casse, c + new Vector3(0f, hauteur / 2f, -z), new Vector3(2f * x, hauteur, 0.1f), tole);
            Bloc(PrimitiveType.Cube, "Mur", casse, c + new Vector3(x, hauteur / 2f, 0f), new Vector3(0.1f, hauteur, 2f * z), tole);
            float morceau = z - entree;
            Bloc(PrimitiveType.Cube, "Mur", casse, c + new Vector3(-x, hauteur / 2f, entree + morceau / 2f), new Vector3(0.1f, hauteur, morceau), tole);
            Bloc(PrimitiveType.Cube, "Mur", casse, c + new Vector3(-x, hauteur / 2f, -entree - morceau / 2f), new Vector3(0.1f, hauteur, morceau), tole);

            var hasard = new System.Random(9);
            var voitures = ModelesVoitures();
            for (int i = 0; i < 14; i++)
            {
                var position = c + new Vector3((float)(hasard.NextDouble() * 2 - 1) * (x - 4f), 0f, (float)(hasard.NextDouble() * 2 - 1) * (z - 4f));
                var epave = PoserDans(voitures[hasard.Next(voitures.Length)], casse, position, (float)hasard.NextDouble() * 360f);
                if (i % 4 == 0)
                {
                    // Une épave posée sur une autre, de travers.
                    var dessus = PoserDans(voitures[hasard.Next(voitures.Length)], casse, position + Vector3.up * 1.5f, (float)hasard.NextDouble() * 360f);
                    dessus.transform.localRotation *= Quaternion.Euler(0f, 0f, 8f);
                }
                else epave.transform.localRotation *= Quaternion.Euler((float)(hasard.NextDouble() * 10 - 5), 0f, (float)(hasard.NextDouble() * 10 - 5));
            }
        }
    }
}
