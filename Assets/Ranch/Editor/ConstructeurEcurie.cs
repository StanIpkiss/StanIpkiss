using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // L'écurie : un bâtiment à charpente de bois, une allée au milieu et des box de chaque côté (prefab Chevaux/Ecurie), chaque box étant un
    // prefab (Chevaux/BoxEcurie : cloisons bois et barreaux, façade ouverte sur l'allée, mangeoire à foin et bac d'eau). Dans le bac à sable,
    // elle reçoit en plus un stock de foin (une grange et sa brouette) et deux chevaux dans les deux premiers box.
    // Prefabs créés une fois, jamais écrasés. Pour un bac à sable déjà construit : Migrations « Chevaux : l'écurie ».
    public static partial class ConstructeurScene
    {
        const string PrefabBoxEcurie = "BoxEcurie", PrefabEcurie = "Ecurie", NomStockFoinChevaux = "StockFoinChevaux";
        const string PrefabSelle = "Selle", PrefabBrosseBox = "BrosseDuBox";
        // Le pré à clôtures des premiers essais, remplacé par l'écurie.
        const string NomAncienPreChevaux = "PreChevaux";

        // Un box : LargeurBox le long de l'allée, ProfondeurBox du fond à l'allée (la façade est du côté +Z du box).
        const float LargeurBox = 4.5f, ProfondeurBox = 5f, HauteurBox = 2.4f, HauteurPanneau = 1.3f;
        const int BoxParCote = 2;
        const float LargeurAllee = 3.2f, LongueurVestibule = 4f, LargeurPorte = 3.4f;
        const float HauteurMurs = 3.2f, HauteurFlancs = 2.6f, PenteToit = 18f;
        const float LargeurEcurie = 2f * ProfondeurBox + LargeurAllee, LongueurEcurie = BoxParCote * LargeurBox + LongueurVestibule;

        // Dans le bac à sable, à l'est des pâturages : la porte au nord (+Z), les box au sud. Le stock de foin à l'ouest.
        static readonly Vector3 PositionEcurie = new Vector3(34f, 0f, 10f);
        static readonly Vector3 StockDansEcurie = new Vector3(-12.5f, 0f, -2f);

        // Box n° « i » (0 à 3) : les premiers à gauche de l'allée, les suivants à droite, tous tournés vers l'allée.
        static Vector3 CentreDuBox(int i, out Quaternion rotation)
        {
            float cote = i < BoxParCote ? -1f : 1f;
            int rang = i % BoxParCote;
            rotation = Quaternion.Euler(0f, -cote * 90f, 0f);
            return new Vector3(cote * (LargeurAllee / 2f + ProfondeurBox / 2f), 0f, -LongueurEcurie / 2f + LargeurBox / 2f + rang * LargeurBox);
        }

        // ───── Le box ─────

        static Transform ConstruireModeleBoxEcurie(Materiaux m, ReglagesRanch reglages)
        {
            var r = new GameObject(PrefabBoxEcurie).transform;
            var panneau = MateriauExistant("PanneauBoxBrun", new Color(0.36f, 0.22f, 0.17f));
            var metal = m.metal;
            float x = LargeurBox / 2f, z = ProfondeurBox / 2f;

            Bloc(PrimitiveType.Cube, "Paille", r, new Vector3(0f, 0.02f, 0f), new Vector3(LargeurBox - 0.2f, 0.03f, ProfondeurBox - 0.2f), m.foin, false);
            // Les deux cloisons (chacune dans son box : deux box voisins ont une double cloison, sans rien qui se superpose).
            foreach (float cote in new[] { -1f, 1f })
            {
                CloisonDeBox(r, cote * (x - 0.05f), panneau, metal);
                FacadeDeBox(r, cote, panneau, metal);
            }

            AjouterPorteDeBox(r, panneau, metal);
            AjouterEntretienDeBox(r, PrefabModele(PrefabSelle, () => ConstruireModeleSelle(m), DossierObjets),
                PrefabModele(PrefabBrosseBox, () => ConstruireModeleBrosseBox(m, reglages), DossierChevaux));

            AjouterFicheDeBox(r, PrefabModele(PrefabFicheCheval, ConstruireModeleFicheCheval, DossierChevaux));

            // La mangeoire à foin contre le fond (le cheval mange côté +Z), le bac d'eau contre la cloison de droite (le cheval boit côté -X).
            var ratelier = InstancierPrefab("Ratelier", () => ConstruireModeleRatelier(m, reglages), new Vector3(-0.6f, 0f, -z + 0.45f), Quaternion.identity, DossierPaturages);
            ratelier.SetParent(r, true);
            var abreuvoir = InstancierPrefab(NomPrefabAbreuvoir(GenreAbreuvoir.Simple), () => ConstruireModeleAbreuvoir(m, reglages, GenreAbreuvoir.Simple),
                new Vector3(x - 0.7f, 0f, -0.4f), Quaternion.Euler(0f, -90f, 0f), DossierPaturages);
            abreuvoir.SetParent(r, true);

            // Où le cheval se tient pour manger et boire.
            var placeManger = Vide("PlaceManger", r, new Vector3(-0.6f, 0f, -z + 1.8f));
            var placeBac = Vide("PlaceBac", r, new Vector3(x - 1.8f, 0f, -0.4f));

            var box = r.gameObject.AddComponent<BoxCheval>();
            Lier(box, "manger", ratelier.GetComponent<Ratelier>());
            Lier(box, "bac", abreuvoir.GetComponent<Abreuvoir>());
            Lier(box, "placeManger", placeManger);
            Lier(box, "placeBac", placeBac);
            Regler(box, "taille", p => p.vector2Value = new Vector2(LargeurBox, ProfondeurBox));
            return r;
        }

        // Une cloison : un panneau de bois plein jusqu'à 1,3 m, puis, au fond, du bois jusqu'en haut ; vers l'allée, des barreaux métalliques.
        static void CloisonDeBox(Transform r, float x, Material panneau, Material metal)
        {
            float d = ProfondeurBox, haut = HauteurBox - HauteurPanneau, plein = 2.2f, ajoure = d - plein;
            float centreAjoure = -d / 2f + plein + ajoure / 2f;
            Bloc(PrimitiveType.Cube, "CloisonBas", r, new Vector3(x, HauteurPanneau / 2f, 0f), new Vector3(0.1f, HauteurPanneau, d), panneau);
            Bloc(PrimitiveType.Cube, "CloisonFond", r, new Vector3(x, HauteurPanneau + haut / 2f, -d / 2f + plein / 2f), new Vector3(0.1f, haut, plein), panneau);
            int barreaux = Mathf.RoundToInt(ajoure / 0.25f);
            for (int i = 0; i < barreaux; i++)
                Bloc(PrimitiveType.Cube, "Barreau", r, new Vector3(x, HauteurPanneau + haut / 2f, -d / 2f + plein + ajoure * (i + 0.5f) / barreaux),
                    new Vector3(0.04f, haut, 0.04f), metal, false);
            Bloc(PrimitiveType.Cube, "LisseHaute", r, new Vector3(x, HauteurBox - 0.03f, centreAjoure), new Vector3(0.07f, 0.06f, ajoure), metal, false);
            Bloc(PrimitiveType.Cube, "LisseBasse", r, new Vector3(x, HauteurPanneau + 0.03f, centreAjoure), new Vector3(0.07f, 0.06f, ajoure), metal, false);
            Bloc(PrimitiveType.Cube, "Poteau", r, new Vector3(x, HauteurBox / 2f, d / 2f - 0.06f), new Vector3(0.12f, HauteurBox, 0.12f), metal, false);
        }

        // La façade, côté allée : de chaque côté de la porte (1,8 m, ouverte), un panneau de bois puis des barreaux.
        static void FacadeDeBox(Transform r, float cote, Material panneau, Material metal)
        {
            float porte = 0.9f, bord = LargeurBox / 2f - 0.1f, largeur = bord - porte, centre = cote * (porte + largeur / 2f);
            float z = ProfondeurBox / 2f - 0.05f, haut = HauteurBox - HauteurPanneau;
            Bloc(PrimitiveType.Cube, "FacadeBas", r, new Vector3(centre, HauteurPanneau / 2f, z), new Vector3(largeur, HauteurPanneau, 0.1f), panneau);
            int barreaux = Mathf.Max(3, Mathf.RoundToInt(largeur / 0.22f));
            for (int i = 0; i < barreaux; i++)
                Bloc(PrimitiveType.Cube, "Barreau", r, new Vector3(cote * (porte + largeur * (i + 0.5f) / barreaux), HauteurPanneau + haut / 2f, z),
                    new Vector3(0.04f, haut, 0.04f), metal, false);
            Bloc(PrimitiveType.Cube, "LisseHaute", r, new Vector3(centre, HauteurBox - 0.03f, z), new Vector3(largeur, 0.06f, 0.07f), metal, false);
            Bloc(PrimitiveType.Cube, "LisseBasse", r, new Vector3(centre, HauteurPanneau + 0.03f, z), new Vector3(largeur, 0.06f, 0.07f), metal, false);
            Bloc(PrimitiveType.Cube, "PoteauDePorte", r, new Vector3(cote * porte, HauteurBox / 2f, z), new Vector3(0.1f, HauteurBox, 0.1f), metal, false);
        }

        // La porte du box : deux vantaux coulissants (bois en bas, barreaux en haut), fermés dans l'ouverture de la façade, du côté de l'allée.
        // [E] les ouvre (PorteBox). Rien si le box en a déjà une.
        static void AjouterPorteDeBox(Transform box, Material panneau, Material metal)
        {
            if (box.Find("Porte")) return;
            var porte = Vide("Porte", box, Vector3.zero);
            float z = ProfondeurBox / 2f + 0.04f, moitie = 0.45f, haut = HauteurBox - HauteurPanneau;
            var vantaux = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                float cote = i == 0 ? -1f : 1f;
                var vantail = Vide(i == 0 ? "VantailGauche" : "VantailDroit", porte, new Vector3(cote * moitie, 0f, z));
                var collider = vantail.gameObject.AddComponent<BoxCollider>();
                collider.center = new Vector3(0f, HauteurBox / 2f, 0f);
                collider.size = new Vector3(2f * moitie, HauteurBox, 0.06f);
                Bloc(PrimitiveType.Cube, "Bas", vantail, new Vector3(0f, HauteurPanneau / 2f, 0f), new Vector3(2f * moitie, HauteurPanneau, 0.06f), panneau, false);
                const int barreaux = 4;
                for (int b = 0; b < barreaux; b++)
                    Bloc(PrimitiveType.Cube, "Barreau", vantail, new Vector3(-moitie + 2f * moitie * (b + 0.5f) / barreaux, HauteurPanneau + haut / 2f, 0f),
                        new Vector3(0.04f, haut, 0.04f), metal, false);
                Bloc(PrimitiveType.Cube, "LisseHaute", vantail, new Vector3(0f, HauteurBox - 0.03f, 0f), new Vector3(2f * moitie, 0.06f, 0.06f), metal, false);
                Bloc(PrimitiveType.Cube, "LisseBasse", vantail, new Vector3(0f, HauteurPanneau + 0.03f, 0f), new Vector3(2f * moitie, 0.06f, 0.06f), metal, false);
                vantaux[i] = vantail;
            }
            var composant = porte.gameObject.AddComponent<PorteBox>();
            Lier(composant, "vantailGauche", vantaux[0]);
            Lier(composant, "vantailDroit", vantaux[1]);
        }

        // ───── Selle et brosse ─────

        // La selle (prefab Objets/Selle) : une assise, un troussequin et un pommeau, deux quartiers qui pendent de chaque côté. Son pivot est
        // sous l'assise, au milieu : posée sur le haut du dos du cheval, les quartiers recouvrent ses flancs. Elle se prend et se tient devant soi.
        static Transform ConstruireModeleSelle(Materiaux m)
        {
            var cuir = MateriauExistant("CuirSelle", new Color(0.45f, 0.27f, 0.14f));
            var sombre = MateriauExistant("CuirSelleSombre", new Color(0.28f, 0.17f, 0.1f));
            var racine = new GameObject(PrefabSelle);
            var r = racine.transform;
            Bloc(PrimitiveType.Cube, "Assise", r, new Vector3(0f, 0.04f, 0f), new Vector3(0.36f, 0.08f, 0.52f), cuir, false);
            Bloc(PrimitiveType.Cube, "Troussequin", r, new Vector3(0f, 0.1f, -0.27f), new Vector3(0.36f, 0.14f, 0.07f), sombre, false);
            Bloc(PrimitiveType.Cube, "Pommeau", r, new Vector3(0f, 0.11f, 0.25f), new Vector3(0.12f, 0.16f, 0.08f), sombre, false);
            Bloc(PrimitiveType.Cube, "Panneau", r, new Vector3(0f, -0.02f, 0f), new Vector3(0.7f, 0.04f, 0.46f), sombre, false);
            foreach (float cote in new[] { -1f, 1f })
                Bloc(PrimitiveType.Cube, "Quartier", r, new Vector3(cote * 0.35f, -0.16f, 0f), new Vector3(0.04f, 0.32f, 0.42f), cuir, false);

            // Plus grande qu'elle : facile à viser sur son support.
            var prise = racine.AddComponent<BoxCollider>();
            prise.center = new Vector3(0f, -0.06f, 0f);
            prise.size = new Vector3(0.75f, 0.45f, 0.56f);

            var selle = racine.AddComponent<Selle>();
            Lier(selle, "prise", prise);
            Regler(selle, "positionEnMain", p => p.vector3Value = new Vector3(0.28f, -0.4f, 0.85f));
            Lier(selle, "image", Photographier(racine, PrefabSelle, copie => copie.transform.rotation = Quaternion.Euler(0f, 40f, 0f)));
            return r;
        }

        // La brosse du box (prefab Chevaux/BrosseDuBox) : accrochée au mur, à gauche du box (le fond du box est en -Z). 
        static Transform ConstruireModeleBrosseBox(Materiaux m, ReglagesRanch reglages)
        {
            var bois = m.boisRatelier;
            var poils = MateriauExistant("PoilsBrosse", new Color(0.8f, 0.72f, 0.55f));
            var cuir = MateriauExistant("CuirSelleSombre", new Color(0.28f, 0.17f, 0.1f));
            var racine = new GameObject(PrefabBrosseBox);
            var r = racine.transform;

            // Un crochet dans le mur (le mur est à -8 cm de la racine), la brosse à plat contre lui, ses poils vers le mur.
            Bloc(PrimitiveType.Cube, "Crochet", r, new Vector3(-0.05f, 0.07f, 0f), new Vector3(0.06f, 0.03f, 0.03f), m.metal, false);
            var brosse = Vide("Brosse", r, new Vector3(0.03f, 0f, 0f));
            brosse.localRotation = Quaternion.Euler(0f, -90f, 0f);
            Bloc(PrimitiveType.Cube, "Dos", brosse, new Vector3(0f, 0f, -0.01f), new Vector3(0.26f, 0.09f, 0.04f), bois, false);
            Bloc(PrimitiveType.Cube, "Poils", brosse, new Vector3(0f, 0f, 0.025f), new Vector3(0.24f, 0.07f, 0.03f), poils, false);
            Bloc(PrimitiveType.Cube, "Sangle", brosse, new Vector3(0f, 0f, -0.035f), new Vector3(0.16f, 0.03f, 0.012f), cuir, false);

            var prise = racine.AddComponent<BoxCollider>();
            prise.center = new Vector3(0.03f, 0f, 0f);
            prise.size = new Vector3(0.1f, 0.12f, 0.28f);

            // Un accessoire pour l'instant (le lavage se fait au tuyau d'arrosage).
            racine.AddComponent<BrosseBox>();
            return r;
        }

        // Dans un box : la selle sur son support (un bras contre le mur de gauche, que la selle enfourche) et la brosse accrochée plus haut.
        // Ce qui y est déjà n'est pas touché. Marche dans une scène comme dans le contenu d'un prefab.
        static void AjouterEntretienDeBox(Transform box, GameObject prefabSelle, GameObject prefabBrosse)
        {
            // Contre le mur de gauche (X négatif), vers le fond (Z négatif) : le bras, et la selle dessus.
            float murGauche = -(LargeurBox / 2f - 0.1f), fond = -ProfondeurBox / 2f;
            if (!box.Find("SupportSelle"))
            {
                var support = Vide("SupportSelle", box, new Vector3(murGauche + 0.3f, 1.02f, fond + 1.2f));
                Bloc(PrimitiveType.Cube, "Bras", support, Vector3.zero, new Vector3(0.6f, 0.05f, 0.1f), MateriauExistant("Metal", new Color(0.55f, 0.57f, 0.6f)), false);
                // Plus gros que le bras : facile à viser, selle en main.
                var prise = support.gameObject.AddComponent<BoxCollider>();
                prise.center = new Vector3(0f, 0.2f, 0f);
                prise.size = new Vector3(0.8f, 0.5f, 0.5f);
                support.gameObject.AddComponent<SupportSelle>();
                var selle = (GameObject)PrefabUtility.InstantiatePrefab(prefabSelle, box);
                selle.transform.SetLocalPositionAndRotation(support.localPosition + new Vector3(0f, 0.03f, 0f), Quaternion.Euler(0f, 90f, 0f));
            }
            if (!box.Find(PrefabBrosseBox))
            {
                var brosse = (GameObject)PrefabUtility.InstantiatePrefab(prefabBrosse, box);
                brosse.transform.SetLocalPositionAndRotation(new Vector3(murGauche + 0.08f, 1.6f, fond + 1.9f), Quaternion.identity);
            }
        }

        // Les box d'avant la selle et la brosse : leur prefab les reçoit (les écuries qui les contiennent les montrent aussitôt).
        static bool AjouterEntretienAuxBox()
        {
            var prefab = TrouverPrefab(PrefabBoxEcurie);
            if (!prefab) return false;
            var m = CreerMateriaux();
            var reglages = ChargerOuCreerReglages();
            var selle = PrefabModele(PrefabSelle, () => ConstruireModeleSelle(m), DossierObjets);
            var brosse = PrefabModele(PrefabBrosseBox, () => ConstruireModeleBrosseBox(m, reglages), DossierChevaux);
            bool change = false;
            ModifierPrefab(AssetDatabase.GetAssetPath(prefab), contenu =>
            {
                if (contenu.transform.Find("SupportSelle") && contenu.transform.Find(PrefabBrosseBox)) return false;
                AjouterEntretienDeBox(contenu.transform, selle, brosse);
                change = true;
                return true;
            });
            return change;
        }

        // Les box d'avant les portes : leur prefab reçoit la porte (les écuries qui les contiennent la montrent aussitôt).
        static bool AjouterPortesAuxBox()
        {
            var prefab = TrouverPrefab(PrefabBoxEcurie);
            if (!prefab) return false;
            bool change = false;
            var m = CreerMateriaux();
            ModifierPrefab(AssetDatabase.GetAssetPath(prefab), contenu =>
            {
                if (contenu.transform.Find("Porte")) return false;
                AjouterPorteDeBox(contenu.transform, MateriauExistant("PanneauBoxBrun", new Color(0.36f, 0.22f, 0.17f)), m.metal);
                change = true;
                return true;
            });
            return change;
        }

        // ───── Le bâtiment ─────

        static Transform ConstruireModeleEcurieChevaux(Materiaux m, ReglagesRanch reglages)
        {
            var r = new GameObject(PrefabEcurie).transform;
            var beton = MateriauExistant("BetonEcurie", new Color(0.66f, 0.64f, 0.6f));
            var bardage = MateriauExistant("BardageEcurie", new Color(0.62f, 0.45f, 0.28f));
            var charpente = MateriauExistant("CharpenteEcurie", new Color(0.78f, 0.6f, 0.38f));
            var porte = MateriauExistant("PorteEcurie", new Color(0.52f, 0.36f, 0.2f));
            float l = LargeurEcurie, longueur = LongueurEcurie, demiL = l / 2f, demiLong = longueur / 2f;
            float montee = demiL * Mathf.Tan(PenteToit * Mathf.Deg2Rad);

            // Le sol de l'allée (dalle fine, sans collider : on marche sur le terrain), les flancs (ouverts sous le toit : de la lumière et de
            // l'air), le fond et la façade avec sa grande porte.
            Bloc(PrimitiveType.Cube, "Sol", r, Vector3.zero, new Vector3(l + 0.5f, 0.06f, longueur + 0.5f), beton, false);
            foreach (float cote in new[] { -1f, 1f })
            {
                Bloc(PrimitiveType.Cube, "Flanc", r, new Vector3(cote * (demiL + 0.06f), HauteurFlancs / 2f, 0f), new Vector3(0.12f, HauteurFlancs, longueur + 0.24f), bardage);
                float cotePorte = LargeurPorte / 2f, largeurPan = demiL + 0.12f - cotePorte;
                Bloc(PrimitiveType.Cube, "FacadeMur", r, new Vector3(cote * (cotePorte + largeurPan / 2f), HauteurMurs / 2f, demiLong + 0.06f),
                    new Vector3(largeurPan, HauteurMurs, 0.12f), bardage);
                // Les deux vantaux de la porte coulissante, ouverts : rangés contre la façade, à l'extérieur.
                Bloc(PrimitiveType.Cube, "VantailPorte", r, new Vector3(cote * (cotePorte + LargeurPorte / 4f), 1.5f, demiLong + 0.18f),
                    new Vector3(LargeurPorte / 2f, 3f, 0.08f), porte, false);
            }
            Bloc(PrimitiveType.Cube, "LinteauPorte", r, new Vector3(0f, (3f + HauteurMurs) / 2f, demiLong + 0.06f), new Vector3(LargeurPorte, HauteurMurs - 3f, 0.12f), bardage);
            Bloc(PrimitiveType.Cube, "MurFond", r, new Vector3(0f, HauteurMurs / 2f, -demiLong - 0.06f), new Vector3(l + 0.24f, HauteurMurs, 0.12f), bardage);
            PignonEnPlanches(r, -demiLong - 0.06f, l + 0.24f, HauteurMurs, montee, bardage);
            PignonEnPlanches(r, demiLong + 0.06f, l + 0.24f, HauteurMurs, montee, bardage);

            // Le toit à deux pans, le faîte dans le sens de l'allée.
            foreach (float cote in new[] { -1f, 1f })
            {
                var pan = Bloc(PrimitiveType.Cube, "Toit", r, new Vector3(cote * demiL / 2f, HauteurMurs + montee / 2f + 0.06f, 0f),
                    new Vector3(demiL / Mathf.Cos(PenteToit * Mathf.Deg2Rad) + 0.5f, 0.12f, longueur + 0.8f), m.toitGrange, false);
                pan.transform.localRotation = Quaternion.Euler(0f, 0f, -cote * PenteToit);
            }

            // La charpente : cinq fermes (entrait, arbalétriers, poinçon, deux jambes de force).
            float faite = HauteurMurs + montee - 0.15f, entrait = HauteurMurs - 0.1f;
            for (int k = 0; k < 5; k++)
            {
                float z = -demiLong + 0.5f + k * (longueur - 1f) / 4f;
                PoutreEcurie(r, new Vector3(-demiL + 0.1f, entrait, z), new Vector3(demiL - 0.1f, entrait, z), 0.16f, charpente);
                PoutreEcurie(r, new Vector3(0f, entrait, z), new Vector3(0f, faite, z), 0.14f, charpente);
                foreach (float cote in new[] { -1f, 1f })
                {
                    PoutreEcurie(r, new Vector3(cote * demiL, entrait, z), new Vector3(0f, faite, z), 0.14f, charpente);
                    PoutreEcurie(r, new Vector3(0f, entrait, z), new Vector3(cote * demiL / 2f, (entrait + faite) / 2f, z), 0.11f, charpente);
                }
            }

            // Deux lampes sous la charpente : l'intérieur reste agréable même sans le soleil.
            foreach (float z in new[] { -demiLong * 0.45f, demiLong * 0.45f })
            {
                var lampe = new GameObject("Lumiere").AddComponent<Light>();
                lampe.transform.SetParent(r, false);
                lampe.transform.localPosition = new Vector3(0f, HauteurMurs, z);
                lampe.type = LightType.Point;
                lampe.range = 12f;
                lampe.intensity = 1.4f;
                lampe.color = new Color(1f, 0.93f, 0.8f);
                lampe.shadows = LightShadows.None;
            }

            for (int i = 0; i < 2 * BoxParCote; i++)
            {
                var centre = CentreDuBox(i, out var rotation);
                var box = InstancierPrefab(PrefabBoxEcurie, () => ConstruireModeleBoxEcurie(m, reglages), centre, rotation, DossierChevaux);
                box.name = $"Box{i + 1}";
                box.SetParent(r, true);
            }
            AjouterPosteLavage(r, PrefabModele(PrefabPosteLavage, () => ConstruireModelePosteLavage(m, reglages), DossierChevaux));
            return r;
        }

        // Le pignon : des planches debout de la hauteur du toit à cet endroit (en marches, cachées sous la tôle).
        static void PignonEnPlanches(Transform parent, float z, float largeur, float hautMurs, float montee, Material materiau)
        {
            const int planches = 20;
            float pas = largeur / planches, demi = largeur / 2f;
            for (int i = 0; i < planches; i++)
            {
                float x = -demi + pas * (i + 0.5f);
                float hauteur = montee * (1f - Mathf.Max(0f, Mathf.Abs(x) - pas / 2f) / demi);
                Bloc(PrimitiveType.Cube, "Planche", parent, new Vector3(x, hautMurs + hauteur / 2f, z), new Vector3(pas, hauteur, 0.12f), materiau, false);
            }
        }

        // Une poutre entre deux points.
        static void PoutreEcurie(Transform parent, Vector3 a, Vector3 b, float epaisseur, Material materiau)
        {
            var direction = b - a;
            var poutre = Bloc(PrimitiveType.Cube, "Poutre", parent, (a + b) / 2f, new Vector3(epaisseur, epaisseur, direction.magnitude), materiau, false);
            poutre.transform.localRotation = Quaternion.LookRotation(direction, Mathf.Abs(direction.normalized.y) > 0.99f ? Vector3.forward : Vector3.up);
        }

        // ───── Dans la scène ─────

        // L'écurie, son stock de foin (une grange et sa brouette) et deux chevaux dans les deux premiers box, s'ils ne sont pas dans la scène
        // ouverte ; « faits » reçoit ce qui est posé. Le pré des premiers essais est retiré : ses chevaux déménagent dans l'écurie.
        static void PoserEcurie(List<string> faits)
        {
            var reglages = ChargerOuCreerReglages();
            var m = CreerMateriaux();

            bool ancienRetire = false;
            var ancien = TrouverDansScene(t => t.name == NomAncienPreChevaux && !t.parent);
            if (ancien)
            {
                foreach (var cheval in ancien.GetComponentsInChildren<Cheval>(true)) cheval.transform.SetParent(null, true);
                Object.DestroyImmediate(ancien.gameObject);
                ancienRetire = true;
                faits.Add("ancien pré retiré");
            }

            var ecurie = TrouverDansScene(t => t.name == PrefabEcurie && !t.parent);
            if (!ecurie)
            {
                ecurie = InstancierPrefab(PrefabEcurie, () => ConstruireModeleEcurieChevaux(m, reglages), PositionEcurie, Quaternion.identity, DossierChevaux);
                ecurie.name = PrefabEcurie;
                faits.Add("écurie (4 box)");
            }
            if (!TrouverDansScene(t => t.name == NomStockFoinChevaux))
            {
                var n = ChargerOuCreerNourritures();
                var stock = ConstruireGrange(m, reglages, n.foinFaible, ecurie.TransformPoint(StockDansEcurie), out _);
                stock.transform.root.name = NomStockFoinChevaux;
                faits.Add("stock de foin et brouette");
            }
            for (int i = 0; i < 2; i++)
            {
                string nom = $"ChevalBox{i + 1}";
                var box = ecurie.Find($"Box{i + 1}");
                if (!box) continue;
                var place = box.TransformPoint(new Vector3(0f, 0.05f, 0.4f));
                var existant = TrouverDansScene(t => t.name == nom);
                if (existant)
                {
                    // Seulement ceux du pré qui vient d'être retiré : un cheval déplacé à la main n'est pas touché.
                    if (!ancienRetire) continue;
                    existant.SetPositionAndRotation(place, box.rotation);
                    faits.Add($"cheval {i + 1} déménagé dans le box {i + 1}");
                    continue;
                }
                var cheval = InstancierPrefab(PrefabCheval, ConstruireModeleChevalMonte, place, box.rotation, DossierChevaux);
                cheval.name = nom;
                faits.Add($"cheval dans le box {i + 1}");
            }
        }

        // Le cheval d'avant les besoins : sa mangeoire à foin et son bac se règlent avec les réglages du jeu (lien posé sur son prefab).
        static bool LierReglagesDuCheval()
        {
            var prefab = TrouverPrefab(PrefabCheval);
            if (!prefab) return false;
            bool change = false;
            ModifierPrefab(AssetDatabase.GetAssetPath(prefab), contenu =>
            {
                var cheval = contenu.GetComponent<Cheval>();
                if (!cheval) return false;
                var propriete = new SerializedObject(cheval).FindProperty("reglages");
                if (propriete == null || propriete.objectReferenceValue) return false;
                Lier(cheval, "reglages", ChargerOuCreerReglages());
                change = true;
                return true;
            });
            return change;
        }

        // Le prefab « prefab » reconstruit à neuf, au même endroit (même fichier : les instances des scènes le suivent).
        static void Reconstruire(GameObject prefab, System.Func<Transform> construire)
        {
            var modele = construire();
            PrefabUtility.SaveAsPrefabAsset(modele.gameObject, AssetDatabase.GetAssetPath(prefab));
            Object.DestroyImmediate(modele.gameObject);
        }

        [MenuItem("Ranch/Migrations/Chevaux : agrandir les box et support de selle (bac à sable)")]
        public static void AgrandirLesBox()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Ranch : quitte le mode Play avant cette migration.");
                return;
            }
            if (EditorSceneManager.GetActiveScene().path != CheminBacASable)
            {
                Debug.LogWarning($"Ranch : ouvre le bac à sable ({CheminBacASable}) avant cette migration (les chevaux des box y déménagent).");
                return;
            }
            var prefabBox = TrouverPrefab(PrefabBoxEcurie);
            var prefabEcurie = TrouverPrefab(PrefabEcurie);
            if (!prefabBox || !prefabEcurie)
            {
                Debug.LogWarning("Ranch : pas d'écurie à agrandir : lance d'abord « Chevaux : l'écurie, les portes et l'entretien ».");
                return;
            }
            var ancienneTaille = new SerializedObject(prefabBox.GetComponent<BoxCheval>()).FindProperty("taille").vector2Value;
            bool supportAJour = prefabBox.transform.Find("SupportSelle") && prefabBox.transform.Find("SupportSelle").GetComponent<SupportSelle>();
            if ((ancienneTaille - new Vector2(LargeurBox, ProfondeurBox)).sqrMagnitude < 0.0001f && supportAJour)
            {
                Debug.Log("Ranch : les box sont déjà à la bonne taille, avec leur support de selle interactif.");
                return;
            }

            // Les chevaux qui sont dans un box : où, dans le repère de ce box (pour les remettre au même endroit dans le nouveau).
            var ecurie = TrouverDansScene(t => t.name == PrefabEcurie && !t.parent);
            var chevaux = new List<(Transform cheval, int box, Vector3 local)>();
            if (ecurie)
                foreach (var c in Object.FindObjectsByType<Cheval>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    for (int i = 0; i < 2 * BoxParCote; i++)
                    {
                        var box = ecurie.Find($"Box{i + 1}");
                        if (!box) continue;
                        Vector3 local = box.InverseTransformPoint(c.transform.position);
                        if (Mathf.Abs(local.x) > ancienneTaille.x / 2f || Mathf.Abs(local.z) > ancienneTaille.y / 2f) continue;
                        chevaux.Add((c.transform, i, local));
                        break;
                    }

            // Le box d'abord (l'écurie en contient des instances), puis l'écurie : même fichiers, mêmes liens dans les scènes.
            var m = CreerMateriaux();
            var reglages = ChargerOuCreerReglages();
            Reconstruire(prefabBox, () => ConstruireModeleBoxEcurie(m, reglages));
            Reconstruire(prefabEcurie, () => ConstruireModeleEcurieChevaux(m, reglages));
            AssetDatabase.SaveAssets();

            foreach (var (cheval, i, local) in chevaux)
            {
                var centre = CentreDuBox(i, out var rotation);
                cheval.position = ecurie.TransformPoint(centre + rotation * local);
            }
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log($"Ranch : box agrandis ({LargeurBox} × {ProfondeurBox} m) et support de selle interactif ; prefabs BoxEcurie et Ecurie reconstruits " +
                      $"({chevaux.Count} cheval(aux) remis dans leur box). Enregistre la scène.");
        }

        [MenuItem("Ranch/Migrations/Chevaux : l'écurie, les portes et l'entretien (bac à sable)")]
        public static void AjouterEcurieChevaux()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Ranch : quitte le mode Play avant cette migration.");
                return;
            }
            if (EditorSceneManager.GetActiveScene().path != CheminBacASable)
            {
                Debug.LogWarning($"Ranch : ouvre le bac à sable ({CheminBacASable}) avant cette migration.");
                return;
            }
            var faits = new List<string>();
            if (LierReglagesDuCheval()) faits.Add("réglages liés au prefab du cheval");
            if (AjouterPortesAuxBox()) faits.Add("portes ajoutées au prefab des box");
            if (AjouterEntretienAuxBox()) faits.Add("selle et brosse ajoutées au prefab des box");
            PoserEcurie(faits);
            if (faits.Count == 0)
            {
                Debug.Log("Ranch : l'écurie est déjà dans le bac à sable, rien n'est ajouté.");
                return;
            }
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log($"Ranch : chevaux : {string.Join(", ", faits)}. Enregistre la scène. " +
                      "(Les prefabs BoxCheval et PreChevaux, remplacés par BoxEcurie et Ecurie, ne servent plus : tu peux les supprimer.)");
        }
    }
}
