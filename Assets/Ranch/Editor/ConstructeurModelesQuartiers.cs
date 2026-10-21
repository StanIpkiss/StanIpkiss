using UnityEngine;

namespace Ranch.Editeur
{
    // Les modèles des quartiers de Beckwood (prefabs créés une fois, jamais écrasés) : maisons, motel, fast-food,
    // supermarché, concessionnaire, école, bus scolaire, église, kiosque, banc, terrain de football, arène de rodéo,
    // garage, élévateur à grain, coopérative, entrepôt, croix de passage à niveau, wagon-trémie. Chacun a sa façade
    // (ou son avant) vers +Z, et son origine au sol.
    public static partial class ConstructeurScene
    {
        // ───── Outils des modèles ─────

        static GameObject Boite(Transform parent, string nom, float x, float y, float z, float lx, float ly, float lz, Material materiau, bool collider = false) =>
            Bloc(PrimitiveType.Cube, nom, parent, new Vector3(x, y, z), new Vector3(lx, ly, lz), materiau, collider);

        // Un panneau écrit : une planche et son texte, sur sa face +Z (tournée de « angle » degrés autour de Y).
        static void PanneauEcrit(Transform parent, string nom, Vector3 position, Vector2 taille, string texte, Material fond, Color lettres,
            float hauteurLettres, float angle = 0f)
        {
            var support = Vide(nom, parent, position);
            support.localRotation = Quaternion.Euler(0f, angle, 0f);
            Bloc(PrimitiveType.Cube, "Planche", support, Vector3.zero, new Vector3(taille.x, taille.y, 0.12f), fond, false);
            var ecriture = Vide("Ecriture", support, new Vector3(0f, 0f, 0.06f));
            Ecrire(ecriture, texte, taille * 0.92f, hauteurLettres, lettres);
        }

        // Le triangle du pignon d'un toit à deux pans : un carré tourné de 45°, aplati à la hauteur du toit (sa moitié
        // basse est cachée dans le mur). « selonX » : le faîte est selon X (pignons aux deux bouts en X).
        static void Pignon(Transform parent, Vector3 position, float demiLargeur, float montee, Material materiau, bool selonX)
        {
            var pignon = Vide("Pignon", parent, position);
            pignon.localScale = new Vector3(1f, montee / demiLargeur, 1f);
            float cote = demiLargeur * Mathf.Sqrt(2f);
            var triangle = Bloc(PrimitiveType.Cube, "Triangle", pignon, Vector3.zero,
                selonX ? new Vector3(0.12f, cote, cote) : new Vector3(cote, cote, 0.12f), materiau, false);
            triangle.transform.localRotation = selonX ? Quaternion.Euler(45f, 0f, 0f) : Quaternion.Euler(0f, 0f, 45f);
        }

        // Un toit à deux pans au-dessus de murs de « largeur » (X) × « profondeur » (Z), le faîte selon X, et ses
        // deux pignons.
        static void ToitDeuxPans(Transform parent, float x, float hautMurs, float z, float largeur, float profondeur, float pente,
            Material toit, Material pignons)
        {
            float demi = profondeur / 2f, angle = pente * Mathf.Deg2Rad;
            float montee = demi * Mathf.Tan(angle), longueur = demi / Mathf.Cos(angle) + 0.4f;
            foreach (float cote in new[] { 1f, -1f })
            {
                var pan = Boite(parent, "Toit", x, hautMurs + montee / 2f, z + cote * demi / 2f, largeur + 0.6f, 0.18f, longueur, toit);
                pan.transform.localRotation = Quaternion.Euler(cote * pente, 0f, 0f);
            }
            foreach (float cote in new[] { 1f, -1f })
                Pignon(parent, new Vector3(x + cote * (largeur / 2f - 0.07f), hautMurs, z), demi, montee, pignons, true);
        }

        static Material MatBlanc => MateriauExistant("MoulureBois", new Color(0.93f, 0.92f, 0.88f));
        static Material MatVitre => MateriauExistant("Vitrine", new Color(0.15f, 0.18f, 0.22f));
        static Material MatNoir => MateriauExistant("MetalNoir", new Color(0.08f, 0.08f, 0.08f));
        static Material MatBeton => MateriauExistant("Trottoir", new Color(0.62f, 0.6f, 0.57f));
        static Material MatAsphalte => MateriauExistant("AsphalteVille", new Color(0.19f, 0.19f, 0.2f));
        static Material MatToit => MateriauExistant("ToitArdoise", new Color(0.3f, 0.3f, 0.33f));
        static Material MatSombre => MateriauExistant("Socle", new Color(0.25f, 0.22f, 0.2f));
        static Material MatRouge => MateriauExistant("RougeEnseigne", new Color(0.7f, 0.12f, 0.1f));
        static Material MatGrisMetal => MateriauExistant("TolesGrises", new Color(0.6f, 0.62f, 0.63f));

        // Des lignes de places de parking, perpendiculaires au bord : de « x0 » à « x1 », tous les « pas » mètres.
        static void LignesParking(Transform parent, float x0, float x1, float pas, float z, float longueur)
        {
            for (float x = x0; x <= x1 + 0.01f; x += pas)
                Boite(parent, "Ligne", x, 0.045f, z, 0.12f, 0.01f, longueur, MatBlanc);
        }

        // ───── Le quartier résidentiel ─────

        // Une maison de plain-pied de 9 × 8 m (toit à deux pans, cheminée, porche sur deux poteaux, porte et deux
        // fenêtres), avec son garage à droite (toit plat, porte basculante).
        static Transform ConstruireModeleMaisonResidence(string nom, Color couleur)
        {
            var racine = new GameObject(nom).transform;
            var mur = MateriauExistant("Bardage" + nom, couleur);
            Boite(racine, "Murs", -2f, 1.5f, 0f, 9f, 3f, 8f, mur, true);
            ToitDeuxPans(racine, -2f, 3f, 0f, 9f, 8f, 30f, MatToit, mur);
            Boite(racine, "Cheminee", -5f, 4.3f, -1.5f, 0.7f, 2.6f, 0.7f, MateriauExistant("BriqueRouge", new Color(0.58f, 0.27f, 0.2f)));
            Boite(racine, "Porte", -2f, 1.05f, 4.02f, 1f, 2.1f, 0.05f, MatSombre);
            foreach (float x in new[] { -5f, 1f })
            {
                Boite(racine, "Fenetre", x, 1.6f, 4.02f, 1.3f, 1.2f, 0.04f, MatVitre);
                Boite(racine, "Encadrement", x, 1.6f, 4.01f, 1.5f, 1.4f, 0.03f, MatBlanc);
            }
            // Le porche.
            Boite(racine, "Porche", -2f, 0.15f, 5f, 6f, 0.3f, 2f, MatBeton, true);
            foreach (float x in new[] { -4.7f, 0.7f })
                Boite(racine, "Poteau", x, 1.6f, 5.8f, 0.15f, 2.6f, 0.15f, MatBlanc);
            Boite(racine, "AuventPorche", -2f, 2.95f, 5f, 6.4f, 0.12f, 2.2f, MatToit);
            // Le garage.
            Boite(racine, "Garage", 5f, 1.4f, -1f, 5f, 2.8f, 6f, mur, true);
            Boite(racine, "ToitGarage", 5f, 2.88f, -1f, 5.3f, 0.15f, 6.3f, MatToit);
            Boite(racine, "PorteGarage", 5f, 1.15f, 2.02f, 3.8f, 2.2f, 0.05f, MatBlanc);
            return racine;
        }

        // ───── La route commerciale ─────

        // Le motel : une aile de 8 chambres sous une coursive couverte, la réception au bout, le parking devant et la
        // grande enseigne « MOTEL » (« VACANCY » dessous).
        static Transform ConstruireModeleMotel()
        {
            var racine = new GameObject("Motel").transform;
            var mur = MateriauExistant("MurMotel", new Color(0.86f, 0.78f, 0.62f));
            var porte = MateriauExistant("PorteMotel", new Color(0.45f, 0.2f, 0.18f));
            Boite(racine, "Chambres", 2f, 1.7f, 0f, 32f, 3.4f, 9f, mur, true);
            Boite(racine, "Toit", 2f, 3.5f, 0.3f, 32.6f, 0.2f, 10.2f, MatToit);
            Boite(racine, "Coursive", 2f, 3.1f, 5.7f, 32f, 0.12f, 2.4f, MatToit);
            for (float x = -13.5f; x <= 17.6f; x += 6.2f)
                Boite(racine, "Poteau", x, 1.55f, 6.8f, 0.15f, 3.1f, 0.15f, MatBlanc);
            for (int r = 0; r < 8; r++)
            {
                float x = -12f + 4f * r;
                Boite(racine, "Porte", x - 0.7f, 1.05f, 4.52f, 0.95f, 2.1f, 0.05f, porte);
                Boite(racine, "Fenetre", x + 0.8f, 1.6f, 4.52f, 1.4f, 1f, 0.04f, MatVitre);
            }
            Boite(racine, "Reception", -20f, 1.9f, 1.5f, 12f, 3.8f, 12f, mur, true);
            Boite(racine, "ToitReception", -20f, 3.9f, 1.5f, 12.6f, 0.2f, 12.6f, MatToit);
            Boite(racine, "VitreReception", -20f, 1.6f, 7.52f, 6f, 1.8f, 0.04f, MatVitre);
            Boite(racine, "Parking", -4f, 0.02f, 12.25f, 44f, 0.04f, 9.5f, MatAsphalte);
            LignesParking(racine, -14f, 18f, 4f, 10f, 4f);
            Boite(racine, "Mat", -24f, 4f, 15f, 0.35f, 8f, 0.35f, MatNoir, true);
            PanneauEcrit(racine, "Enseigne", new Vector3(-24f, 7.6f, 15f), new Vector2(5f, 1.6f), "MOTEL", MatRouge, Color.white, 1.1f);
            PanneauEcrit(racine, "Vacancy", new Vector3(-24f, 6.3f, 15f), new Vector2(3.6f, 0.7f), "VACANCY",
                MateriauExistant("VertEnseigne", new Color(0.1f, 0.4f, 0.22f)), Color.white, 0.45f);
            return racine;
        }

        // Le supermarché : une grande boîte avec son bandeau rouge « FOOD MART », l'entrée vitrée sous un auvent, et le
        // parking de deux rangées devant, avec deux lampadaires.
        static Transform ConstruireModeleSupermarche()
        {
            var racine = new GameObject("Supermarche").transform;
            var mur = MateriauExistant("MurSupermarche", new Color(0.82f, 0.8f, 0.74f));
            Boite(racine, "Batiment", 0f, 3.5f, -8f, 46f, 7f, 22f, mur, true);
            Boite(racine, "Bande", 0f, 6.9f, 3.04f, 46.2f, 0.5f, 0.1f, MatRouge);
            PanneauEcrit(racine, "Enseigne", new Vector3(0f, 5.8f, 3f), new Vector2(18f, 1.6f), "FOOD MART", MatRouge, Color.white, 1.2f);
            Boite(racine, "Entree", 0f, 1.7f, 3.03f, 12f, 3.2f, 0.04f, MatVitre);
            foreach (float x in new[] { -15f, 15f })
                Boite(racine, "Vitrine", x, 1.6f, 3.03f, 8f, 2.2f, 0.04f, MatVitre);
            Boite(racine, "Auvent", 0f, 3.6f, 4.2f, 14f, 0.25f, 2.5f, MatRouge);
            Boite(racine, "Parking", 0f, 0.02f, 12f, 46f, 0.04f, 18f, MatAsphalte);
            LignesParking(racine, -21f, 21f, 3f, 10.5f, 5f);
            LignesParking(racine, -21f, 21f, 3f, 17.5f, 5f);
            foreach (float x in new[] { -12f, 12f })
            {
                Boite(racine, "Lampadaire", x, 4f, 14f, 0.25f, 8f, 0.25f, MatNoir, true);
                Boite(racine, "Lampe", x, 8f, 14f, 1.2f, 0.2f, 0.4f, MateriauExistant("GlobeLampe", new Color(1f, 0.96f, 0.85f)));
            }
            Boite(racine, "AbriChariots", 8f, 0.5f, 14f, 3f, 1f, 1.2f, MatNoir, true);
            return racine;
        }

        // Le fast-food : une petite salle vitrée sous un bandeau rouge, le guichet du drive sur le côté, son parking et
        // l'enseigne « BURGERS » sur son mât.
        static Transform ConstruireModeleFastFood()
        {
            var racine = new GameObject("FastFood").transform;
            var mur = MateriauExistant("MurFastFood", new Color(0.9f, 0.86f, 0.78f));
            var jaune = MateriauExistant("JauneEnseigne", new Color(0.98f, 0.78f, 0.1f));
            Boite(racine, "Salle", 0f, 2.25f, -2f, 16f, 4.5f, 11f, mur, true);
            Boite(racine, "Bandeau", 0f, 4.6f, -2f, 16.4f, 0.9f, 11.4f, MatRouge);
            Boite(racine, "Vitres", -1f, 1.6f, 3.53f, 11f, 2.2f, 0.04f, MatVitre);
            Boite(racine, "Porte", 6.3f, 1.1f, 3.53f, 1.2f, 2.2f, 0.05f, MatSombre);
            Boite(racine, "GuichetDrive", 8.03f, 1.4f, -3f, 0.04f, 1f, 1.6f, MatVitre);
            Boite(racine, "Parking", -1f, 0.02f, 7.75f, 22f, 0.04f, 8.5f, MatAsphalte);
            LignesParking(racine, -11f, 9f, 3f, 9.5f, 4.5f);
            Boite(racine, "Mat", -10f, 4f, 10f, 0.35f, 8f, 0.35f, MatNoir, true);
            PanneauEcrit(racine, "Enseigne", new Vector3(-10f, 7.8f, 10f), new Vector2(4.6f, 1.8f), "BURGERS", jaune, new Color(0.7f, 0.1f, 0.08f), 1f);
            return racine;
        }

        // Le concessionnaire de pick-ups : la salle d'exposition vitrée (« BECKWOOD TRUCKS »), l'atelier à côté, le
        // parking d'exposition devant et ses drapeaux (les pick-ups sont posés dans la scène).
        static Transform ConstruireModeleConcessionnaire()
        {
            var racine = new GameObject("Concessionnaire").transform;
            var bleu = MateriauExistant("BleuEnseigne", new Color(0.13f, 0.3f, 0.55f));
            Boite(racine, "Exposition", 6f, 3f, -6f, 24f, 6f, 12f, MatBlanc, true);
            Boite(racine, "Vitres", 6f, 2.6f, 0.03f, 23f, 4.6f, 0.04f, MatVitre);
            PanneauEcrit(racine, "Enseigne", new Vector3(6f, 5.5f, 0.1f), new Vector2(20f, 1f), "BECKWOOD TRUCKS", bleu, Color.white, 0.75f);
            Boite(racine, "Atelier", -13f, 2.5f, -6f, 14f, 5f, 12f, MatGrisMetal, true);
            Boite(racine, "PorteAtelier", -13f, 2f, 0.03f, 5f, 4f, 0.05f, MatBlanc);
            Boite(racine, "Parking", 0f, 0.02f, 7f, 40f, 0.04f, 14f, MatAsphalte);
            var couleurs = new[] { MatRouge, bleu, MatBlanc };
            for (int i = 0; i < 6; i++)
            {
                float x = -18f + 7f * i;
                Boite(racine, "Mat", x, 3f, 13.5f, 0.08f, 6f, 0.08f, MatGrisMetal);
                Boite(racine, "Drapeau", x + 0.75f, 5.4f, 13.5f, 1.4f, 0.9f, 0.03f, couleurs[i % couleurs.Length]);
            }
            return racine;
        }

        // ───── Les équipements ─────

        // L'école : un bâtiment de brique à deux niveaux (des rangées de fenêtres, une corniche), l'entrée sous un
        // portique à colonnes, le nom « BECKWOOD SCHOOL », des marches et le mât du drapeau.
        static Transform ConstruireModeleEcole()
        {
            var racine = new GameObject("Ecole").transform;
            var brique = MateriauExistant("BriqueRouge", new Color(0.58f, 0.27f, 0.2f));
            var pierre = MateriauExistant("MoulurePierre", new Color(0.86f, 0.82f, 0.72f));
            Boite(racine, "Batiment", 0f, 4f, 0f, 54f, 8f, 16f, brique, true);
            for (float x = -24f; x <= 24.1f; x += 4f)
            {
                if (Mathf.Abs(x) < 5f) continue;
                foreach (float y in new[] { 2f, 5.6f })
                {
                    Boite(racine, "Fenetre", x, y, 8.03f, 2.2f, 1.8f, 0.04f, MatVitre);
                    Boite(racine, "Linteau", x, y + 1.05f, 8.05f, 2.5f, 0.25f, 0.1f, pierre);
                }
            }
            Boite(racine, "Corniche", 0f, 7.9f, 8.2f, 54.4f, 0.4f, 0.5f, pierre);
            Boite(racine, "Portique", 0f, 4.2f, 10f, 9f, 0.35f, 4f, pierre);
            Boite(racine, "Fronton", 0f, 4.8f, 11.8f, 9.4f, 0.9f, 0.4f, pierre);
            foreach (float x in new[] { -3.6f, -1.2f, 1.2f, 3.6f })
                Boite(racine, "Colonne", x, 2.1f, 11.6f, 0.5f, 4.2f, 0.5f, pierre, true);
            Boite(racine, "Portes", 0f, 1.3f, 8.03f, 3f, 2.6f, 0.05f, MatSombre);
            Boite(racine, "Marches", 0f, 0.15f, 12.6f, 8f, 0.3f, 1.6f, MatBeton, true);
            PanneauEcrit(racine, "Nom", new Vector3(0f, 6.9f, 8.1f), new Vector2(16f, 1.1f), "BECKWOOD SCHOOL",
                MateriauExistant("BandeauVertSombre", new Color(0.1f, 0.22f, 0.16f)), new Color(0.96f, 0.79f, 0.32f), 0.8f);
            Boite(racine, "MatDrapeau", 10f, 5f, 14f, 0.12f, 10f, 0.12f, MatGrisMetal, true);
            Boite(racine, "Drapeau", 10.85f, 9.3f, 14f, 1.6f, 1f, 0.03f, MateriauExistant("BleuEnseigne", new Color(0.13f, 0.3f, 0.55f)));
            return racine;
        }

        // Le bus scolaire jaune, l'avant vers +Z.
        static Transform ConstruireModeleBusScolaire()
        {
            var racine = new GameObject("BusScolaire").transform;
            var jaune = MateriauExistant("JauneBus", new Color(0.98f, 0.72f, 0.05f));
            Boite(racine, "Caisse", 0f, 1.75f, 0f, 2.5f, 2.3f, 10.5f, jaune, true);
            Boite(racine, "Capot", 0f, 1.2f, 5.9f, 2.3f, 1.2f, 1.3f, jaune, true);
            Boite(racine, "Toit", 0f, 3f, 0f, 2.4f, 0.25f, 10.4f, jaune);
            foreach (float cote in new[] { -1f, 1f })
            {
                Boite(racine, "Vitres", cote * 1.26f, 2.25f, -0.5f, 0.04f, 0.8f, 8.5f, MatVitre);
                Boite(racine, "Bande", cote * 1.27f, 1.5f, 0f, 0.03f, 0.12f, 10.5f, MatNoir);
            }
            Boite(racine, "PareBrise", 0f, 2.3f, 5.26f, 2.2f, 0.9f, 0.04f, MatVitre);
            Boite(racine, "PareChocs", 0f, 0.7f, 6.6f, 2.5f, 0.3f, 0.2f, MatNoir);
            AjouterRoues(racine, 0.5f, 1.1f, 3.6f);
            return racine;
        }

        // L'église de bois blanc : la nef sous un toit pentu, ses fenêtres hautes, le clocher devant (le beffroi, la
        // flèche en gradins, la croix) et la porte rouge.
        static Transform ConstruireModeleEglise()
        {
            var racine = new GameObject("Eglise").transform;
            var blanc = MatBlanc;
            Boite(racine, "Nef", 0f, 3f, 0f, 12f, 6f, 22f, blanc, true);
            // Le toit : le faîte selon la nef (Z), les pans penchés de 45°, les pignons aux deux bouts.
            float montee = 6f, longueur = 6f / Mathf.Cos(45f * Mathf.Deg2Rad) + 0.4f;
            foreach (float cote in new[] { 1f, -1f })
            {
                var pan = Boite(racine, "Toit", cote * 3f, 6f + montee / 2f, 0f, longueur, 0.2f, 22.6f, MatToit);
                pan.transform.localRotation = Quaternion.Euler(0f, 0f, -cote * 45f);
            }
            foreach (float cote in new[] { 1f, -1f })
                Pignon(racine, new Vector3(0f, 6f, cote * 10.93f), 6f, montee, blanc, false);
            for (float z = -8f; z <= 8.1f; z += 4f)
                foreach (float cote in new[] { -1f, 1f })
                    Boite(racine, "Fenetre", cote * 6.03f, 3f, z, 0.04f, 2.8f, 1.1f, MatVitre);
            Boite(racine, "Clocher", 0f, 6f, 12.5f, 4f, 12f, 4f, blanc, true);
            Boite(racine, "Beffroi", 0f, 9.5f, 14.52f, 1.6f, 2f, 0.04f, MatVitre);
            Boite(racine, "Fleche", 0f, 12.6f, 12.5f, 3.4f, 1.2f, 3.4f, MatToit);
            Boite(racine, "Fleche", 0f, 14f, 12.5f, 2.4f, 1.6f, 2.4f, MatToit);
            Boite(racine, "Fleche", 0f, 15.8f, 12.5f, 1.4f, 2f, 1.4f, MatToit);
            Boite(racine, "Fleche", 0f, 17.6f, 12.5f, 0.6f, 1.6f, 0.6f, MatToit);
            Boite(racine, "Croix", 0f, 19f, 12.5f, 0.12f, 1.2f, 0.12f, MatNoir);
            Boite(racine, "Croix", 0f, 19.2f, 12.5f, 0.6f, 0.12f, 0.12f, MatNoir);
            Boite(racine, "Porte", 0f, 1.5f, 14.53f, 1.8f, 3f, 0.05f, MateriauExistant("PorteEglise", new Color(0.5f, 0.12f, 0.1f)));
            return racine;
        }

        // Le kiosque du parc : une estrade ronde, huit poteaux, un toit rond et son chapeau.
        static Transform ConstruireModeleKiosque()
        {
            var racine = new GameObject("Kiosque").transform;
            Bloc(PrimitiveType.Cylinder, "Estrade", racine, new Vector3(0f, 0.3f, 0f), new Vector3(6f, 0.3f, 6f), MatBlanc);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                Boite(racine, "Poteau", Mathf.Cos(a) * 2.7f, 1.9f, Mathf.Sin(a) * 2.7f, 0.15f, 2.6f, 0.15f, MatBlanc);
            }
            Bloc(PrimitiveType.Cylinder, "Toit", racine, new Vector3(0f, 3.3f, 0f), new Vector3(7f, 0.15f, 7f), MatToit, false);
            Bloc(PrimitiveType.Cylinder, "Chapeau", racine, new Vector3(0f, 3.8f, 0f), new Vector3(3f, 0.5f, 3f), MatToit, false);
            Bloc(PrimitiveType.Cylinder, "Pointe", racine, new Vector3(0f, 4.4f, 0f), new Vector3(0.8f, 0.4f, 0.8f), MatToit, false);
            return racine;
        }

        static Transform ConstruireModeleBanc()
        {
            var racine = new GameObject("Banc").transform;
            var bois = MateriauExistant("BoisRatelier", new Color(0.55f, 0.38f, 0.22f));
            Boite(racine, "Assise", 0f, 0.45f, 0f, 1.8f, 0.08f, 0.45f, bois, true);
            Boite(racine, "Dossier", 0f, 0.75f, -0.2f, 1.8f, 0.45f, 0.06f, bois);
            foreach (float x in new[] { -0.8f, 0.8f })
                Boite(racine, "Pied", x, 0.22f, 0f, 0.08f, 0.45f, 0.4f, MatNoir);
            return racine;
        }

        // Le terrain de football : la pelouse et ses lignes, les poteaux jaunes aux deux bouts, la tribune le long
        // d'un côté et quatre tours d'éclairage.
        static Transform ConstruireModeleTerrainFootball()
        {
            var racine = new GameObject("TerrainFootball").transform;
            var gazon = MateriauExistant("GazonStade", new Color(0.22f, 0.48f, 0.2f));
            var jaune = MateriauExistant("JauneEnseigne", new Color(0.98f, 0.78f, 0.1f));
            Boite(racine, "Pelouse", 0f, 0.03f, 0f, 60f, 0.06f, 30f, gazon);
            foreach (float z in new[] { -15f, 15f }) Boite(racine, "Ligne", 0f, 0.065f, z, 60f, 0.01f, 0.15f, MatBlanc);
            foreach (float x in new[] { -30f, 30f }) Boite(racine, "Ligne", x, 0.065f, 0f, 0.15f, 0.01f, 30f, MatBlanc);
            for (float x = -24f; x <= 24.1f; x += 6f) Boite(racine, "Ligne", x, 0.065f, 0f, 0.12f, 0.01f, 30f, MatBlanc);
            foreach (float x in new[] { -31f, 31f })
            {
                Boite(racine, "Poteau", x, 1.5f, 0f, 0.2f, 3f, 0.2f, jaune, true);
                Boite(racine, "Barre", x, 3f, 0f, 0.15f, 0.15f, 5.6f, jaune);
                foreach (float z in new[] { -2.8f, 2.8f }) Boite(racine, "Montant", x, 5f, z, 0.12f, 4f, 0.12f, jaune);
            }
            // La tribune : quatre gradins, du plus bas (près du terrain) au plus haut.
            for (int g = 0; g < 4; g++)
                Boite(racine, "Gradin", 0f, 0.25f * (g + 1), 17.2f + 1.4f * g, 40f, 0.5f * (g + 1), 1.4f, MatBeton, true);
            foreach (float x in new[] { -28f, 28f })
                foreach (float z in new[] { -13f, 23f })
                {
                    Boite(racine, "TourEclairage", x, 7.5f, z, 0.3f, 15f, 0.3f, MatGrisMetal, true);
                    Boite(racine, "Projecteurs", x, 15f, z, 2.5f, 1.2f, 0.4f, MateriauExistant("GlobeLampe", new Color(1f, 0.96f, 0.85f)));
                }
            return racine;
        }

        // Le gymnase du lycée : un grand volume de brique (40 × 30 m, 9 m de haut), son entrée vitrée et son enseigne sur
        // la façade (+Z).
        static Transform ConstruireModeleGymnase()
        {
            var racine = new GameObject("Gymnase").transform;
            var brique = MateriauExistant("BriqueRouge", new Color(0.58f, 0.27f, 0.2f));
            Boite(racine, "Salle", 0f, 4.5f, 0f, 30f, 9f, 40f, brique, true);
            Boite(racine, "Toit", 0f, 9.1f, 0f, 30.4f, 0.2f, 40.4f, MatGrisMetal);
            Boite(racine, "Entree", 0f, 1.6f, 20.03f, 8f, 3.2f, 0.06f, MatVitre);
            PanneauEcrit(racine, "Enseigne", new Vector3(0f, 6.5f, 20.1f), new Vector2(16f, 1.6f), "BECKWOOD GYM", MatBlanc, new Color(0.58f, 0.15f, 0.12f), 1.1f);
            return racine;
        }

        // Deux courts de tennis côte à côte (30 × 28 m en tout) : le sol vert, les lignes blanches, les filets, le grillage
        // tout autour.
        static Transform ConstruireModeleCourtsTennis()
        {
            var racine = new GameObject("CourtsTennis").transform;
            var sol = MateriauExistant("SolTennis", new Color(0.25f, 0.45f, 0.38f));
            var grillage = MateriauExistant("Grillage", new Color(0.2f, 0.22f, 0.2f));
            Boite(racine, "Sol", 0f, 0.03f, 0f, 30f, 0.06f, 28f, sol);
            foreach (float zc in new[] { -6.5f, 6.5f })
            {
                foreach (float z in new[] { zc - 5.5f, zc + 5.5f }) Boite(racine, "Ligne", 0f, 0.065f, z, 24f, 0.01f, 0.1f, MatBlanc);
                foreach (float x in new[] { -12f, 12f }) Boite(racine, "Ligne", x, 0.065f, zc, 0.1f, 0.01f, 11f, MatBlanc);
                Boite(racine, "Filet", 0f, 0.5f, zc, 0.05f, 1f, 12f, MatBlanc);
            }
            foreach (float z in new[] { -14f, 14f }) Boite(racine, "Grillage", 0f, 1.5f, z, 30f, 3f, 0.05f, grillage, true);
            foreach (float x in new[] { -15f, 15f }) Boite(racine, "Grillage", x, 1.5f, 0f, 0.05f, 3f, 28f, grillage, true);
            return racine;
        }

        // Un terrain de baseball (44 × 44 m) : le gazon, le losange de terre et son carré de gazon, les quatre bases, le
        // grillage derrière le marbre (au sud, -Z).
        static Transform ConstruireModeleTerrainBaseball()
        {
            var racine = new GameObject("TerrainBaseball").transform;
            var gazon = MateriauExistant("GazonStade", new Color(0.22f, 0.48f, 0.2f));
            var terre = MateriauExistant("TerreBaseball", new Color(0.66f, 0.47f, 0.32f));
            var grillage = MateriauExistant("Grillage", new Color(0.2f, 0.22f, 0.2f));
            Boite(racine, "Gazon", 0f, 0.02f, 0f, 44f, 0.04f, 44f, gazon);
            var losange = Boite(racine, "Losange", 0f, 0.05f, -8f, 20f, 0.04f, 20f, terre);
            losange.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
            var carre = Boite(racine, "CarreGazon", 0f, 0.075f, -8f, 13f, 0.03f, 13f, gazon);
            carre.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
            foreach (var (bx, bz) in new[] { (0f, -19f), (11f, -8f), (0f, 3f), (-11f, -8f) })
                Boite(racine, "Base", bx, 0.12f, bz, 0.5f, 0.1f, 0.5f, MatBlanc);
            Boite(racine, "Grillage", 0f, 2f, -22f, 12f, 4f, 0.05f, grillage, true);
            return racine;
        }

        // L'arène de rodéo : la piste de terre, la barrière de tubes (l'entrée à l'ouest, sous l'arche « RODEO »), la
        // tribune couverte au sud avec la cabine du speaker, les stalles de départ à l'est, quatre mâts d'éclairage.
        static Transform ConstruireModeleAreneRodeo()
        {
            var racine = new GameObject("AreneRodeo").transform;
            var terre = MateriauExistant("TerreArene", new Color(0.58f, 0.45f, 0.32f));
            var tube = MatGrisMetal;
            var bois = MateriauExistant("BoisSombre", new Color(0.33f, 0.21f, 0.12f));
            const float demiX = 30f, demiZ = 18f, entree = 2.5f;
            Boite(racine, "Piste", 0f, 0.04f, 0f, 2f * demiX, 0.08f, 2f * demiZ, terre);

            void Barriere(Vector3 a, Vector3 b)
            {
                Vector3 ab = b - a;
                float longueur = ab.magnitude;
                var rotation = Quaternion.LookRotation(ab / longueur);
                foreach (float y in new[] { 0.6f, 1.2f, 1.8f })
                {
                    var lisse = Boite(racine, "Tube", (a.x + b.x) / 2f, y, (a.z + b.z) / 2f, 0.08f, 0.08f, longueur, tube, true);
                    lisse.transform.localRotation = rotation;
                }
                int poteaux = Mathf.Max(1, Mathf.RoundToInt(longueur / 3f));
                for (int i = 0; i <= poteaux; i++)
                {
                    Vector3 p = Vector3.Lerp(a, b, i / (float)poteaux);
                    Boite(racine, "Poteau", p.x, 1f, p.z, 0.15f, 2f, 0.15f, tube);
                }
            }
            Barriere(new Vector3(-demiX, 0f, -demiZ), new Vector3(demiX, 0f, -demiZ));
            Barriere(new Vector3(-demiX, 0f, demiZ), new Vector3(demiX, 0f, demiZ));
            Barriere(new Vector3(demiX, 0f, -demiZ), new Vector3(demiX, 0f, demiZ));
            Barriere(new Vector3(-demiX, 0f, -demiZ), new Vector3(-demiX, 0f, -entree));
            Barriere(new Vector3(-demiX, 0f, entree), new Vector3(-demiX, 0f, demiZ));

            // La tribune, au sud de la piste : cinq gradins qui montent en s'éloignant, un toit, la cabine du speaker.
            for (int g = 0; g < 5; g++)
                Boite(racine, "Gradin", 0f, 0.3f * (g + 1), -demiZ - 1.75f - 1.5f * g, 36f, 0.6f * (g + 1), 1.5f, MatBeton, true);
            Boite(racine, "ToitTribune", 0f, 6f, -26f, 36f, 0.25f, 7f, MatToit);
            foreach (float x in new[] { -17f, 17f })
                Boite(racine, "PoteauTribune", x, 3f, -29f, 0.25f, 6f, 0.25f, tube, true);
            Boite(racine, "CabineSpeaker", 0f, 4.8f, -28.5f, 4f, 2.4f, 3f, MatBlanc, true);
            Boite(racine, "VitreSpeaker", 0f, 5f, -26.98f, 3f, 1f, 0.04f, MatVitre);

            // Les stalles de départ, contre la barrière est.
            Boite(racine, "FondStalles", demiX + 3f, 0.9f, 0f, 0.1f, 1.8f, 15f, bois, true);
            for (float z = -7.5f; z <= 7.6f; z += 2.5f)
                Boite(racine, "Separation", demiX + 1.5f, 0.9f, z, 3f, 1.8f, 0.1f, bois, true);

            // L'arche de l'entrée.
            foreach (float z in new[] { -entree - 0.5f, entree + 0.5f })
                Boite(racine, "PoteauArche", -demiX - 1f, 2.6f, z, 0.3f, 5.2f, 0.3f, bois, true);
            PanneauEcrit(racine, "Arche", new Vector3(-demiX - 1f, 5.4f, 0f), new Vector2(7f, 1.2f), "RODEO", bois, new Color(0.98f, 0.92f, 0.78f), 0.9f, 270f);

            foreach (float x in new[] { -demiX, demiX })
                foreach (float z in new[] { -demiZ - 1f, demiZ + 1f })
                {
                    Boite(racine, "MatEclairage", x, 6f, z, 0.3f, 12f, 0.3f, tube, true);
                    Boite(racine, "Projecteurs", x, 12f, z, 2.2f, 1f, 0.4f, MateriauExistant("GlobeLampe", new Color(1f, 0.96f, 0.85f)));
                }
            return racine;
        }

        // ───── La zone agricole et industrielle ─────

        // Le garage : un bâtiment de parpaing, trois portes d'atelier, le bureau, le bandeau « AUTO REPAIR » et l'aire
        // bétonnée devant.
        static Transform ConstruireModeleGarageAuto()
        {
            var racine = new GameObject("GarageAuto").transform;
            var mur = MateriauExistant("MurParpaing", new Color(0.8f, 0.76f, 0.66f));
            Boite(racine, "Batiment", 0f, 2.5f, 0f, 26f, 5f, 14f, mur, true);
            Boite(racine, "Toit", 0f, 5.05f, 0f, 26.3f, 0.15f, 14.3f, MatGrisMetal);
            foreach (float x in new[] { -8f, -3.5f, 1f })
                Boite(racine, "PorteAtelier", x, 1.9f, 7.03f, 3.6f, 3.6f, 0.05f, MatBlanc);
            Boite(racine, "Bureau", 7.5f, 1.6f, 7.03f, 4f, 1.6f, 0.04f, MatVitre);
            Boite(racine, "Porte", 11f, 1.1f, 7.03f, 1f, 2.2f, 0.05f, MatSombre);
            PanneauEcrit(racine, "Enseigne", new Vector3(0f, 4.3f, 7.1f), new Vector2(14f, 1.1f), "AUTO REPAIR",
                MateriauExistant("BleuEnseigne", new Color(0.13f, 0.3f, 0.55f)), Color.white, 0.8f);
            Boite(racine, "Aire", 0f, 0.03f, 10f, 26f, 0.06f, 6f, MatBeton);
            return racine;
        }

        // L'élévateur à grain : six silos de béton (deux rangées de trois), la haute tour de manutention avec sa
        // cabine et le mot « GRAIN », et la galerie qui court sur les silos.
        static Transform ConstruireModeleElevateurGrain()
        {
            var racine = new GameObject("ElevateurGrain").transform;
            var beton = MateriauExistant("BetonSilo", new Color(0.8f, 0.78f, 0.73f));
            foreach (float x in new[] { -3f, 3f })
                foreach (float z in new[] { -6f, 0f, 6f })
                {
                    Bloc(PrimitiveType.Cylinder, "Silo", racine, new Vector3(x, 11f, z), new Vector3(6f, 11f, 6f), beton);
                    Bloc(PrimitiveType.Cylinder, "Chapeau", racine, new Vector3(x, 22.2f, z), new Vector3(6.3f, 0.2f, 6.3f), MatGrisMetal, false);
                }
            Boite(racine, "Tour", -10f, 16f, 0f, 6f, 32f, 6f, beton, true);
            Boite(racine, "Cabine", -10f, 33.5f, 0f, 7f, 3f, 7f, MatGrisMetal);
            PanneauEcrit(racine, "Enseigne", new Vector3(-10f, 26f, 3.07f), new Vector2(5.4f, 1.2f), "GRAIN", MatRouge, Color.white, 0.9f);
            Boite(racine, "Galerie", 0f, 23f, 0f, 2f, 1.5f, 18f, MatGrisMetal);
            Boite(racine, "Passerelle", -5f, 23f, 0f, 8f, 1.5f, 2f, MatGrisMetal);
            return racine;
        }

        // La coopérative agricole : un grand bâtiment de tôle bleue, deux portes de chargement, le bureau, le bandeau
        // « BECKWOOD CO-OP », le quai, et deux cuves de carburant couchées sur le côté.
        static Transform ConstruireModeleCooperative()
        {
            var racine = new GameObject("Cooperative").transform;
            var bleu = MateriauExistant("TolesBleues", new Color(0.42f, 0.5f, 0.6f));
            Boite(racine, "Batiment", 0f, 4f, 0f, 40f, 8f, 24f, bleu, true);
            Boite(racine, "Toit", 0f, 8.1f, 0f, 40.4f, 0.2f, 24.4f, MatGrisMetal);
            foreach (float x in new[] { -8f, 8f })
                Boite(racine, "PorteChargement", x, 2.6f, 12.03f, 6f, 5.2f, 0.05f, MatBlanc);
            Boite(racine, "Bureau", 13f, 1.6f, 12.03f, 2.4f, 1.2f, 0.04f, MatVitre);
            Boite(racine, "Porte", 16f, 1.1f, 12.03f, 1f, 2.2f, 0.05f, MatSombre);
            PanneauEcrit(racine, "Enseigne", new Vector3(0f, 6.6f, 12.1f), new Vector2(22f, 1.6f), "BECKWOOD CO-OP", MatRouge, Color.white, 1.1f);
            Boite(racine, "Quai", 0f, 0.6f, 13f, 20f, 1.2f, 2f, MatBeton, true);
            foreach (float x in new[] { 24f, 28f })
            {
                var cuve = Bloc(PrimitiveType.Cylinder, "Cuve", racine, new Vector3(x, 2.2f, 0f), new Vector3(3f, 5f, 3f), MatBlanc);
                cuve.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                foreach (float z in new[] { -3f, 3f }) Boite(racine, "Support", x, 0.4f, z, 2f, 0.8f, 0.4f, MatBeton);
            }
            return racine;
        }

        // L'entrepôt : un grand hangar de tôle grise sous un toit à faible pente, trois portes roulantes et une porte.
        static Transform ConstruireModeleEntrepot()
        {
            var racine = new GameObject("Entrepot").transform;
            var tole = MatGrisMetal;
            Boite(racine, "Hangar", 0f, 4.5f, 0f, 36f, 9f, 20f, tole, true);
            ToitDeuxPans(racine, 0f, 9f, 0f, 36f, 20f, 10f, MateriauExistant("ToitGrangeSombre", new Color(0.25f, 0.22f, 0.2f)), tole);
            foreach (float x in new[] { -11f, 0f, 11f })
                Boite(racine, "PorteRoulante", x, 2.6f, 10.03f, 4.5f, 5.2f, 0.05f, MatBlanc);
            Boite(racine, "Porte", 15.5f, 1.1f, 10.03f, 1f, 2.2f, 0.05f, MatSombre);
            return racine;
        }

        // La croix de Saint-André d'un passage à niveau : un poteau, deux planches blanches en X, deux feux rouges.
        static Transform ConstruireModeleCroixSaintAndre()
        {
            var racine = new GameObject("CroixSaintAndre").transform;
            Boite(racine, "Poteau", 0f, 2f, 0f, 0.12f, 4f, 0.12f, MatGrisMetal, true);
            foreach (float angle in new[] { 45f, -45f })
            {
                var planche = Boite(racine, "Planche", 0f, 3.6f, 0.08f, 2.2f, 0.25f, 0.05f, MatBlanc);
                planche.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            }
            foreach (float x in new[] { -0.35f, 0.35f })
                Bloc(PrimitiveType.Sphere, "Feu", racine, new Vector3(x, 2.7f, 0.1f), Vector3.one * 0.25f, MatRouge, false);
            return racine;
        }

        // Un wagon-trémie de 15 m, l'avant vers +Z : la caisse, ses trémies dessous, le châssis, deux bogies.
        static Transform ConstruireModeleWagonTremie()
        {
            var racine = new GameObject("WagonTremie").transform;
            var gris = MateriauExistant("GrisWagon", new Color(0.55f, 0.55f, 0.52f));
            Boite(racine, "Caisse", 0f, 2.6f, 0f, 3.1f, 2.6f, 13f, gris, true);
            foreach (float z in new[] { -3f, 3f }) Boite(racine, "Tremie", 0f, 1f, z, 2.6f, 0.8f, 5f, gris);
            Boite(racine, "Chassis", 0f, 1.1f, 0f, 2.8f, 0.3f, 15f, MatNoir);
            foreach (float z in new[] { -5.5f, 5.5f }) Boite(racine, "Bogie", 0f, 0.5f, z, 2.4f, 0.6f, 2.6f, MatNoir);
            AjouterRoues(racine, 0.42f, 0.72f, 4.7f);
            AjouterRoues(racine, 0.42f, 0.72f, 6.3f);
            return racine;
        }
    }
}
