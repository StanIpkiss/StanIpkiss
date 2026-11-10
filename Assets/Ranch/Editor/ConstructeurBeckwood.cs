using TMPro;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Le centre-ville de Beckwood, comme les petites villes du Montana : un petit quadrillage (Main Street et 2nd Street
    // d'ouest en est, coupées par 1st Avenue et 2nd Avenue), bordé de façades de commerces collées les unes aux autres
    // (brique rouge ou ocre, pierre, bois peint ; vitrines, auvents, corniches, enseignes en anglais). Des trottoirs, des
    // réverbères, des arbres, des voitures garées, des passages piétons, une station-service et une station de lavage.
    // Chaque bâtiment est un prefab (Prefabs/Ville/Commerce<style><travées>x<étages>) ; son enseigne est posée dessus
    // dans la scène (prefabs EnseigneTexte, EnseigneVerticale, Auvent<couleur>). Les commerces sont décrits dans
    // CommercesBeckwood : on change un nom, un style ou un ordre là, et on reconstruit la carte.
    public static partial class ConstructeurScene
    {
        enum StyleFacade { BriqueRouge, BriqueOcre, Pierre, BoisVert, BoisBleu, BoisGris, Lavage, StationService }

        // Le quadrillage, dans le repère de la scène (m). Les rues : leur axe et leur demi-largeur d'asphalte.
        const float ZMainStreet = -20f, ZSecondStreet = -74.5f, XPremiereAvenue = 92f, XDeuxiemeAvenue = 170f;
        const float DemiMainStreet = 7f, DemiSecondStreet = 5f, DemiAvenue = 6f;
        const float TrottoirMain = 3.5f, TrottoirEtroit = 3f;
        const float XOuestVille = 58f, XEstVille = 204f, ZNordVille = 8f, ZSudVille = -100f;
        // Une travée de façade (une vitrine, deux fenêtres par étage) et la profondeur des bâtiments.
        const float Travee = 3.5f, ProfondeurCommerce = 15f, HauteurRezDeChaussee = 4.5f, HauteurEtage = 3.6f;

        // Les quatre rangées de façades : où est la façade (z) et de quel côté elle regarde (+1 : vers le nord).
        static readonly (float zFacade, float sens)[] RangeesBeckwood =
        {
            (ZMainStreet + DemiMainStreet + TrottoirMain, -1f),     // Main Street, côté nord
            (ZMainStreet - DemiMainStreet - TrottoirMain, 1f),      // Main Street, côté sud
            (ZSecondStreet + DemiSecondStreet + TrottoirEtroit, -1f), // 2nd Street, côté nord (le dos du pâté de Main Street)
            (ZSecondStreet - DemiSecondStreet - TrottoirEtroit, 1f),  // 2nd Street, côté sud
        };

        // Les tronçons de chaque rangée, d'ouest en est, entre les avenues (x de début et de fin).
        static readonly (float debut, float fin)[] TronconsBeckwood =
        {
            (XOuestVille, XPremiereAvenue - DemiAvenue - TrottoirEtroit),
            (XPremiereAvenue + DemiAvenue + TrottoirEtroit, XDeuxiemeAvenue - DemiAvenue - TrottoirEtroit),
            (XDeuxiemeAvenue + DemiAvenue + TrottoirEtroit, XEstVille),
        };

        // Les commerces, par rangée puis par tronçon, d'ouest en est : enseigne, largeur en travées (3,5 m), étages,
        // style, couleur de l'auvent (null : pas d'auvent), mot de l'enseigne verticale (null : pas d'enseigne).
        // Le vendeur de matériel (BECKWOOD HARDWARE) et le boucher (MILLER'S BUTCHER) sont sur Main Street, comme l'agence
        // immobilière des Fox (FOX REALTY) ; les Reed ont gardé leur magasin d'aliments sur 2nd Street (REED FEED & SUPPLY).
        static readonly (string enseigne, int travees, int etages, StyleFacade style, string auvent, string drapeau)[][][] CommercesBeckwood =
        {
            new[]
            {
                new[] { ("BECKWOOD HARDWARE", 4, 2, StyleFacade.BriqueRouge, "Vert", "HARDWARE"), ("BOOTS & SADDLES", 3, 1, StyleFacade.BoisGris, "Bordeaux", (string)null) },
                new[]
                {
                    ("STOCKMAN DINER", 4, 2, StyleFacade.BriqueOcre, "Rouge", "DINER"), ("MILLER'S BUTCHER", 3, 2, StyleFacade.BriqueRouge, "Bordeaux", null),
                    ("BARBER", 2, 1, StyleFacade.BoisBleu, "Bleu", "BARBER"), ("GRAND HOTEL", 4, 3, StyleFacade.BriqueRouge, null, "HOTEL"),
                    ("ROXY THEATRE", 4, 2, StyleFacade.Pierre, "Noir", "ROXY"),
                },
                new[] { ("HILL NATIONAL BANK", 4, 2, StyleFacade.Pierre, (string)null, (string)null), ("DRUGSTORE", 3, 2, StyleFacade.BriqueOcre, "Vert", null) },
            },
            new[]
            {
                new[] { ("POST OFFICE", 4, 2, StyleFacade.Pierre, (string)null, (string)null), ("CAFE", 3, 1, StyleFacade.BoisVert, "Vert", null) },
                new[]
                {
                    ("MINT BAR", 4, 2, StyleFacade.BriqueRouge, "Noir", "MINT"), ("OUTDOOR SUPPLY", 3, 2, StyleFacade.BriqueRouge, "Bleu", "OUTDOOR"),
                    ("BAKERY", 2, 1, StyleFacade.BoisGris, "Rouge", null), ("GENERAL STORE", 4, 2, StyleFacade.BriqueOcre, "Vert", null),
                    ("FOX REALTY", 4, 2, StyleFacade.Pierre, "Noir", "FOX"),
                },
                new[] { ("SALOON", 4, 2, StyleFacade.BriqueRouge, (string)null, "SALOON"), ("BOOKS", 3, 1, StyleFacade.BoisBleu, "Bleu", null) },
            },
            new[]
            {
                new[] { ("LAUNDROMAT", 4, 1, StyleFacade.BoisGris, "Bleu", (string)null), ("TACKLE SHOP", 3, 1, StyleFacade.BoisVert, null, null) },
                new[]
                {
                    ("REED FEED & SUPPLY", 4, 1, StyleFacade.BoisGris, (string)null, "FEED"), ("ANTIQUES", 3, 2, StyleFacade.BriqueOcre, "Bordeaux", null),
                    ("TAILOR", 2, 1, StyleFacade.BoisBleu, "Noir", null), ("CITY HALL", 4, 2, StyleFacade.Pierre, null, null),
                    ("SHERIFF", 4, 1, StyleFacade.BriqueRouge, null, null),
                },
                new[] { ("LIBRARY", 4, 2, StyleFacade.Pierre, (string)null, (string)null), ("INSURANCE", 3, 1, StyleFacade.BoisGris, null, null) },
            },
            new[]
            {
                new[] { ("AUTO PARTS", 4, 1, StyleFacade.BoisGris, "Rouge", (string)null), ("PIZZA", 3, 1, StyleFacade.BriqueRouge, "Vert", "PIZZA") },
                new[]
                {
                    ("CAR WASH", 4, 1, StyleFacade.Lavage, (string)null, (string)null), ("MOTEL", 4, 1, StyleFacade.BoisBleu, null, "MOTEL"),
                    ("GROCERY", 4, 1, StyleFacade.BriqueOcre, "Vert", null), ("PAWN SHOP", 2, 1, StyleFacade.BoisGris, null, null),
                    ("FITNESS", 3, 1, StyleFacade.BoisGris, "Noir", null),
                },
                new[] { ("GAS", 7, 1, StyleFacade.StationService, (string)null, (string)null) },
            },
        };

        static readonly Color[] CouleursEnseignes =
        {
            new Color(0.96f, 0.79f, 0.32f), new Color(0.98f, 0.94f, 0.85f), new Color(0.62f, 0.95f, 0.8f), new Color(1f, 0.55f, 0.35f),
        };

        static void ConstruireBeckwood(Materiaux m, Transform parent)
        {
            var ville = new GameObject("Beckwood").transform;
            ville.SetParent(parent, false);
            ConstruireRuesBeckwood(ville);

            var hasard = new System.Random(11);
            int numero = 0;
            for (int r = 0; r < RangeesBeckwood.Length; r++)
            {
                var (zFacade, sens) = RangeesBeckwood[r];
                var rotation = sens > 0f ? Quaternion.identity : Quaternion.LookRotation(Vector3.back);
                float zCentre = zFacade - sens * ProfondeurCommerce / 2f;
                for (int t = 0; t < TronconsBeckwood.Length; t++)
                {
                    var (debut, fin) = TronconsBeckwood[t];
                    var commerces = CommercesBeckwood[r][t];
                    float total = 0f;
                    foreach (var c in commerces) total += c.travees * Travee;
                    float x = debut + (fin - debut - total) / 2f;
                    foreach (var commerce in commerces)
                    {
                        float largeur = commerce.travees * Travee;
                        var position = new Vector3(x + largeur / 2f, 0f, zCentre);
                        x += largeur;
                        PoserCommerce(ville, commerce, position, rotation, CouleursEnseignes[numero++ % CouleursEnseignes.Length]);
                    }
                }
            }
            ConstruireMobilierBeckwood(m, ville, hasard);

            var panneau = ConstruirePanneauTexte(m, "Beckwood", new Vector3(XOuestVille - 9f, 0f, ZMainStreet + DemiMainStreet + 2f), Vector3.left, "BECKWOOD");
            panneau.transform.SetParent(ville, true);
        }

        // Un commerce : son bâtiment (prefab), puis, posés dessus, son enseigne, son auvent et son enseigne verticale.
        static void PoserCommerce(Transform ville, (string enseigne, int travees, int etages, StyleFacade style, string auvent, string drapeau) c,
            Vector3 position, Quaternion rotation, Color couleur)
        {
            float largeur = c.travees * Travee, avant = ProfondeurCommerce / 2f;
            Transform batiment;
            if (c.style == StyleFacade.StationService)
                batiment = InstancierPrefab("StationService", ConstruireModeleStationService, position, rotation, DossierVille);
            else
            {
                string nom = $"Commerce{c.style}{c.travees}x{c.etages}";
                batiment = InstancierPrefab(nom, () => ConstruireModeleCommerce(nom, c.travees, c.etages, c.style), position, rotation, DossierVille);
            }
            batiment.name = c.enseigne;
            batiment.SetParent(ville, true);
            if (c.style == StyleFacade.StationService) return;

            // L'enseigne, sur le bandeau au-dessus des vitrines.
            var texte = (GameObject)PrefabUtility.InstantiatePrefab(PrefabModele("EnseigneTexte", ConstruireModeleEnseigneTexte, DossierVille), batiment);
            texte.transform.SetLocalPositionAndRotation(new Vector3(0f, HauteurRezDeChaussee - 0.55f, avant + 0.12f), Quaternion.identity);
            ReglerEcriture(texte.transform, c.enseigne, couleur, new Vector2(largeur - 0.8f, 0.8f));

            if (!string.IsNullOrEmpty(c.auvent))
            {
                string nomAuvent = "Auvent" + c.auvent;
                var auvent = (GameObject)PrefabUtility.InstantiatePrefab(PrefabModele(nomAuvent, () => ConstruireModeleAuvent(nomAuvent, CouleurAuvent(c.auvent)), DossierVille), batiment);
                auvent.transform.SetLocalPositionAndRotation(new Vector3(0f, HauteurRezDeChaussee - 1.05f, avant), Quaternion.identity);
                auvent.transform.localScale = new Vector3(largeur - 0.3f, 1f, 1f);
            }

            if (!string.IsNullOrEmpty(c.drapeau))
            {
                // Une lettre par ligne, sur une planche qui dépasse de la façade, à l'étage, près d'un bord. Les lettres
                // rapetissent sur un bâtiment bas : l'enseigne dépasse du toit d'un mètre et demi au plus.
                float toit = HauteurRezDeChaussee + (c.etages - 1) * HauteurEtage + 1f, bas = HauteurRezDeChaussee + 0.3f;
                float pas = Mathf.Min(0.62f, (Mathf.Max(2.6f, toit + 1.5f - bas) - 0.5f) / c.drapeau.Length);
                float hauteur = c.drapeau.Length * pas + 0.5f;
                var drapeau = (GameObject)PrefabUtility.InstantiatePrefab(PrefabModele("EnseigneVerticale", ConstruireModeleEnseigneVerticale, DossierVille), batiment);
                drapeau.transform.SetLocalPositionAndRotation(new Vector3(largeur / 2f - 1.1f, bas + hauteur / 2f, avant + 0.75f),
                    Quaternion.Euler(0f, 90f, 0f));
                var planche = drapeau.transform.Find("Planche");
                planche.localScale = new Vector3(planche.localScale.x, hauteur, planche.localScale.z);
                PrefabUtility.RecordPrefabInstancePropertyModifications(planche);
                ReglerEcriture(drapeau.transform, string.Join("\n", c.drapeau.ToCharArray()), couleur, new Vector2(0.8f, hauteur - 0.2f), pas * 80f);
            }
        }

        // Le texte de toutes les écritures d'une enseigne posée (instance de prefab) : contenu, couleur, taille du cadre
        // (et taille des lettres, en unités du canvas : 100 = 1 m, si elle est donnée).
        static void ReglerEcriture(Transform enseigne, string contenu, Color couleur, Vector2 taille, float tailleLettres = 0f)
        {
            foreach (var texte in enseigne.GetComponentsInChildren<TMP_Text>(true))
            {
                texte.text = contenu;
                texte.color = couleur;
                if (tailleLettres > 0f) texte.fontSize = tailleLettres;
                PrefabUtility.RecordPrefabInstancePropertyModifications(texte);
                var cadre = (RectTransform)texte.transform.parent;
                cadre.sizeDelta = taille * 100f;
                PrefabUtility.RecordPrefabInstancePropertyModifications(cadre);
            }
        }

        // ───── Les rues ─────

        // L'asphalte (sans collider : on roule sur le terrain plat), les lignes jaunes, les passages piétons et les
        // trottoirs (avec collider : on y monte), et la ruelle derrière les commerces de Main Street.
        static void ConstruireRuesBeckwood(Transform ville)
        {
            // Avec le pack RoadKit, les rues sont faites de ses tuiles (ConstructeurRoutesKit), élargies : ni dalles, ni lignes, ni
            // trottoirs, ni ruelle ici.
            if (KitRoutesDisponible()) return;
            var rues = new GameObject("Rues").transform;
            rues.SetParent(ville, false);
            var asphalte = MateriauExistant("AsphalteVille", new Color(0.19f, 0.19f, 0.2f));
            var jaune = MateriauExistant("LigneJaune", new Color(0.95f, 0.75f, 0.12f));
            var blanc = MateriauExistant("LigneBlanche", new Color(0.93f, 0.93f, 0.9f));
            var dalle = MateriauExistant("Trottoir", new Color(0.62f, 0.6f, 0.57f));
            var ruelle = MateriauExistant("Ruelle", new Color(0.42f, 0.38f, 0.33f));

            void Plaque(string nom, float x0, float x1, float z0, float z1, float dessus, float epaisseur, Material materiau, bool collider)
            {
                Bloc(PrimitiveType.Cube, nom, rues, new Vector3((x0 + x1) / 2f, dessus - epaisseur / 2f, (z0 + z1) / 2f),
                    new Vector3(Mathf.Abs(x1 - x0), epaisseur, Mathf.Abs(z1 - z0)), materiau, collider);
            }

            // Les rues d'ouest en est (Main Street déborde un peu vers la route qui arrive du col), puis les avenues
            // en morceaux, entre les rues (pas de plaques superposées).
            Plaque("Main Street", XOuestVille - 8f, XEstVille + 10f, ZMainStreet - DemiMainStreet, ZMainStreet + DemiMainStreet, 0.03f, 0.08f, asphalte, false);
            Plaque("2nd Street", XOuestVille, XEstVille, ZSecondStreet - DemiSecondStreet, ZSecondStreet + DemiSecondStreet, 0.03f, 0.08f, asphalte, false);
            foreach (float xa in new[] { XPremiereAvenue, XDeuxiemeAvenue })
            {
                float ouest = xa - DemiAvenue, est = xa + DemiAvenue;
                Plaque("Avenue", ouest, est, ZMainStreet + DemiMainStreet, ZNordVille, 0.03f, 0.08f, asphalte, false);
                Plaque("Avenue", ouest, est, ZSecondStreet + DemiSecondStreet, ZMainStreet - DemiMainStreet, 0.03f, 0.08f, asphalte, false);
                Plaque("Avenue", ouest, est, ZSudVille, ZSecondStreet - DemiSecondStreet, 0.03f, 0.08f, asphalte, false);
            }

            // Les lignes : une double ligne jaune sur Main Street, une ligne jaune discontinue sur 2nd Street et les
            // avenues, coupées aux carrefours.
            var morceauxX = new[] { (XOuestVille - 8f, XPremiereAvenue - DemiAvenue), (XPremiereAvenue + DemiAvenue, XDeuxiemeAvenue - DemiAvenue), (XDeuxiemeAvenue + DemiAvenue, XEstVille + 10f) };
            foreach (var (x0, x1) in morceauxX)
            {
                // (À 4,5 m des avenues : les passages piétons qui traversent la rue sont là.)
                foreach (float dz in new[] { -0.13f, 0.13f })
                    Plaque("LigneJaune", x0 + 4.5f, x1 - 4.5f, ZMainStreet + dz - 0.06f, ZMainStreet + dz + 0.06f, 0.04f, 0.02f, jaune, false);
                for (float x = Mathf.Max(x0, XOuestVille) + 4.5f; x + 3f < Mathf.Min(x1, XEstVille) - 4.5f; x += 6f)
                    Plaque("LigneJaune", x, x + 3f, ZSecondStreet - 0.06f, ZSecondStreet + 0.06f, 0.04f, 0.02f, jaune, false);
            }
            foreach (float xa in new[] { XPremiereAvenue, XDeuxiemeAvenue })
                foreach (var (z0, z1) in new[] { (ZMainStreet + DemiMainStreet, ZNordVille), (ZSecondStreet + DemiSecondStreet, ZMainStreet - DemiMainStreet), (ZSudVille, ZSecondStreet - DemiSecondStreet) })
                    for (float z = z0 + 4f; z + 3f < z1 - 1f; z += 6f)
                        Plaque("LigneJaune", xa - 0.06f, xa + 0.06f, z, z + 3f, 0.04f, 0.02f, jaune, false);

            // Les passages piétons, aux quatre côtés de chaque carrefour : des bandes blanches dans le sens de la marche.
            foreach (float xa in new[] { XPremiereAvenue, XDeuxiemeAvenue })
                foreach (var (zr, demi) in new[] { (ZMainStreet, DemiMainStreet), (ZSecondStreet, DemiSecondStreet) })
                {
                    foreach (float sz in new[] { 1f, -1f })
                    {
                        // En travers de l'avenue, juste avant le carrefour.
                        float zp = zr + sz * (demi + 1.6f);
                        for (float x = xa - DemiAvenue + 0.6f; x < xa + DemiAvenue - 0.4f; x += 1f)
                            Plaque("Passage", x, x + 0.5f, zp - 1.4f, zp + 1.4f, 0.04f, 0.02f, blanc, false);
                    }
                    foreach (float sx in new[] { 1f, -1f })
                    {
                        // En travers de la rue, dans le prolongement des trottoirs de l'avenue.
                        float xp = xa + sx * (DemiAvenue + TrottoirEtroit / 2f);
                        for (float z = zr - demi + 0.6f; z < zr + demi - 0.4f; z += 1f)
                            Plaque("Passage", xp - 1.4f, xp + 1.4f, z, z + 0.5f, 0.04f, 0.02f, blanc, false);
                    }
                }

            // Les trottoirs : le long de chaque rangée de façades (jusqu'au bord de l'avenue voisine), puis le long des
            // avenues, d'une rue à l'autre.
            const float dessus = 0.15f;
            var bandes = new[]
            {
                (ZMainStreet + DemiMainStreet, ZMainStreet + DemiMainStreet + TrottoirMain),
                (ZMainStreet - DemiMainStreet - TrottoirMain, ZMainStreet - DemiMainStreet),
                (ZSecondStreet + DemiSecondStreet, ZSecondStreet + DemiSecondStreet + TrottoirEtroit),
                (ZSecondStreet - DemiSecondStreet - TrottoirEtroit, ZSecondStreet - DemiSecondStreet),
            };
            foreach (var (z0, z1) in bandes)
                foreach (var (debut, fin) in TronconsBeckwood)
                {
                    float x0 = debut == XOuestVille ? debut : debut - TrottoirEtroit, x1 = fin == XEstVille ? fin : fin + TrottoirEtroit;
                    Plaque("Trottoir", x0, x1, z0, z1, dessus, dessus, dalle, true);
                }
            var paves = new[]
            {
                (bandes[0].Item2, ZNordVille),
                (bandes[2].Item2, bandes[1].Item1),
                (ZSudVille, bandes[3].Item1),
            };
            foreach (float xa in new[] { XPremiereAvenue, XDeuxiemeAvenue })
                foreach (var (z0, z1) in paves)
                {
                    Plaque("Trottoir", xa - DemiAvenue - TrottoirEtroit, xa - DemiAvenue, z0, z1, dessus, dessus, dalle, true);
                    Plaque("Trottoir", xa + DemiAvenue, xa + DemiAvenue + TrottoirEtroit, z0, z1, dessus, dessus, dalle, true);
                }

            // La ruelle entre les deux rangées du pâté du milieu (le dos des commerces).
            float zRuelleNord = RangeesBeckwood[1].zFacade - ProfondeurCommerce, zRuelleSud = RangeesBeckwood[2].zFacade + ProfondeurCommerce;
            foreach (var (debut, fin) in TronconsBeckwood)
                Plaque("Ruelle", debut, fin, zRuelleSud, zRuelleNord, 0.025f, 0.05f, ruelle, false);
        }

        // ───── Le mobilier ─────

        // Des réverbères le long des trottoirs, des arbres sur 2nd Street et les avenues, des voitures garées.
        static void ConstruireMobilierBeckwood(Materiaux m, Transform ville, System.Random hasard)
        {
            var mobilier = new GameObject("Mobilier").transform;
            mobilier.SetParent(ville, false);
            var reverbere = PrefabModele("Reverbere", ConstruireModeleReverbere, DossierVille);
            var arbre = PrefabModele("Arbre", () => ConstruireModeleArbre(m), "Decor");

            void Poser(GameObject prefab, Vector3 position, Quaternion rotation, float echelle = 1f)
            {
                var objet = (GameObject)PrefabUtility.InstantiatePrefab(prefab, mobilier);
                objet.transform.SetPositionAndRotation(position, rotation);
                if (echelle != 1f) objet.transform.localScale = Vector3.one * echelle;
            }
            bool PresDUnCarrefour(float x) => Mathf.Abs(x - XPremiereAvenue) < DemiAvenue + 5f || Mathf.Abs(x - XDeuxiemeAvenue) < DemiAvenue + 5f;

            // Le long des rues : un réverbère tous les 16 m au bord du trottoir ; sur 2nd Street, un arbre entre deux.
            var bords = new[]
            {
                (ZMainStreet + DemiMainStreet + 0.5f, false), (ZMainStreet - DemiMainStreet - 0.5f, false),
                (ZSecondStreet + DemiSecondStreet + 0.5f, true), (ZSecondStreet - DemiSecondStreet - 0.5f, true),
            };
            foreach (var (z, arbres) in bords)
                for (float x = XOuestVille + 4f; x < XEstVille - 2f; x += 8f)
                {
                    if (PresDUnCarrefour(x)) continue;
                    bool lampe = Mathf.RoundToInt((x - XOuestVille - 4f) / 8f) % 2 == 0;
                    if (lampe) Poser(reverbere, new Vector3(x, 0.15f, z), Quaternion.identity);
                    else if (arbres) Poser(arbre, new Vector3(x, 0.15f, z + Mathf.Sign(z - ZSecondStreet) * 0.6f), Quaternion.Euler(0f, x * 37f, 0f), 0.55f);
                }
            // Le long des avenues : des réverbères et des arbres.
            foreach (float xa in new[] { XPremiereAvenue, XDeuxiemeAvenue })
                foreach (float sx in new[] { -1f, 1f })
                    for (float z = ZNordVille - 4f; z > ZSudVille + 4f; z -= 9f)
                    {
                        bool dansUneRue = Mathf.Abs(z - ZMainStreet) < DemiMainStreet + TrottoirMain + 2f || Mathf.Abs(z - ZSecondStreet) < DemiSecondStreet + TrottoirEtroit + 2f;
                        if (dansUneRue) continue;
                        var position = new Vector3(xa + sx * (DemiAvenue + 0.5f), 0.15f, z);
                        if (Mathf.RoundToInt(z) % 2 == 0) Poser(reverbere, position, Quaternion.identity);
                        else Poser(arbre, position + new Vector3(sx * 0.6f, 0f, 0f), Quaternion.Euler(0f, z * 53f, 0f), 0.55f);
                    }

            // Les voitures, garées le long des trottoirs (à droite dans le sens de la circulation).
            var modeles = new[]
            {
                PrefabModele("PickUpRouge", () => ConstruireModelePickUp("PickUpRouge", new Color(0.62f, 0.12f, 0.1f)), DossierVehicules),
                PrefabModele("PickUpGris", () => ConstruireModelePickUp("PickUpGris", new Color(0.6f, 0.6f, 0.6f)), DossierVehicules),
                PrefabModele("PickUpBleu", () => ConstruireModelePickUp("PickUpBleu", new Color(0.16f, 0.27f, 0.5f)), DossierVehicules),
                PrefabModele("BerlineBlanche", () => ConstruireModeleBerline("BerlineBlanche", new Color(0.9f, 0.9f, 0.88f)), DossierVehicules),
                PrefabModele("BerlineNoire", () => ConstruireModeleBerline("BerlineNoire", new Color(0.12f, 0.12f, 0.13f)), DossierVehicules),
            };
            var files = new[]
            {
                (ZMainStreet + DemiMainStreet - 1.3f, Vector3.left, 0.65), (ZMainStreet - DemiMainStreet + 1.3f, Vector3.right, 0.65),
                (ZSecondStreet + DemiSecondStreet - 1.2f, Vector3.left, 0.35), (ZSecondStreet - DemiSecondStreet + 1.2f, Vector3.right, 0.35),
            };
            foreach (var (z, sensCirculation, remplissage) in files)
                for (float x = XOuestVille + 3f; x < XEstVille - 3f; x += 6.5f)
                {
                    if (PresDUnCarrefour(x) || hasard.NextDouble() > remplissage) continue;
                    var modele = modeles[hasard.Next(modeles.Length)];
                    Poser(modele, new Vector3(x + (float)(hasard.NextDouble() - 0.5), 0f, z), Quaternion.LookRotation(sensCirculation));
                }
        }

        // ───── Les modèles (prefabs) ─────

        static void MateriauxFacade(StyleFacade style, out Material mur, out Material moulure, out Material bandeau)
        {
            var moulurePierre = MateriauExistant("MoulurePierre", new Color(0.86f, 0.82f, 0.72f));
            var moulureBois = MateriauExistant("MoulureBois", new Color(0.93f, 0.92f, 0.88f));
            switch (style)
            {
                case StyleFacade.BriqueRouge:
                    mur = MateriauExistant("BriqueRouge", new Color(0.58f, 0.27f, 0.2f)); moulure = moulurePierre;
                    bandeau = MateriauExistant("BandeauVertSombre", new Color(0.1f, 0.22f, 0.16f)); break;
                case StyleFacade.BriqueOcre:
                    mur = MateriauExistant("BriqueOcre", new Color(0.76f, 0.55f, 0.32f)); moulure = moulurePierre;
                    bandeau = MateriauExistant("BandeauBordeaux", new Color(0.3f, 0.08f, 0.1f)); break;
                case StyleFacade.Pierre:
                    mur = MateriauExistant("PierreClaire", new Color(0.8f, 0.74f, 0.62f)); moulure = MateriauExistant("MoulureClaire", new Color(0.92f, 0.88f, 0.8f));
                    bandeau = MateriauExistant("BandeauNoir", new Color(0.1f, 0.1f, 0.11f)); break;
                case StyleFacade.BoisVert:
                    mur = MateriauExistant("BoisPeintVert", new Color(0.36f, 0.48f, 0.38f)); moulure = moulureBois;
                    bandeau = MateriauExistant("BandeauNoir", new Color(0.1f, 0.1f, 0.11f)); break;
                case StyleFacade.BoisBleu:
                    mur = MateriauExistant("BoisPeintBleu", new Color(0.38f, 0.5f, 0.6f)); moulure = moulureBois;
                    bandeau = MateriauExistant("BandeauNoir", new Color(0.1f, 0.1f, 0.11f)); break;
                default:
                    mur = MateriauExistant("BoisPeintGris", new Color(0.55f, 0.55f, 0.53f)); moulure = moulureBois;
                    bandeau = MateriauExistant("BandeauBordeaux", new Color(0.3f, 0.08f, 0.1f)); break;
            }
        }

        // Un commerce de « travees » travées et « etages » niveaux, la façade vers +Z : au rez-de-chaussée un socle,
        // des piliers, des vitrines, une porte et le bandeau de l'enseigne ; aux étages deux fenêtres par travée avec
        // appui et linteau ; en haut une corniche, et un fronton au milieu des façades en brique et en pierre. La
        // station de lavage a deux grandes portes de garage à la place des vitrines.
        static Transform ConstruireModeleCommerce(string nom, int travees, int etages, StyleFacade style)
        {
            var racine = new GameObject(nom).transform;
            MateriauxFacade(style, out var mur, out var moulure, out var bandeau);
            var vitre = MateriauExistant("Vitrine", new Color(0.15f, 0.18f, 0.22f));
            var socle = MateriauExistant("Socle", new Color(0.25f, 0.22f, 0.2f));
            float largeur = travees * Travee, avant = ProfondeurCommerce / 2f;
            float hauteur = HauteurRezDeChaussee + (etages - 1) * HauteurEtage + 1f;

            Bloc(PrimitiveType.Cube, "Murs", racine, new Vector3(0f, hauteur / 2f, 0f), new Vector3(largeur, hauteur, ProfondeurCommerce), mur);
            Bloc(PrimitiveType.Cube, "Socle", racine, new Vector3(0f, 0.25f, avant + 0.05f), new Vector3(largeur, 0.5f, 0.1f), socle, false);

            if (style == StyleFacade.Lavage)
            {
                // Deux grandes portes de lavage, chacune sur deux travées.
                for (int t = 0; t + 1 < travees; t += 2)
                {
                    float xp = -largeur / 2f + Travee * (t + 1);
                    Bloc(PrimitiveType.Cube, "PorteLavage", racine, new Vector3(xp, 1.8f, avant + 0.03f), new Vector3(Travee * 2f - 1f, 3.4f, 0.06f), vitre, false);
                }
            }
            else
            {
                int travePorte = travees / 2;
                for (int t = 0; t < travees; t++)
                {
                    float xt = -largeur / 2f + Travee * (t + 0.5f);
                    if (t == travePorte)
                    {
                        Bloc(PrimitiveType.Cube, "Porte", racine, new Vector3(xt, 1.35f, avant + 0.03f), new Vector3(1.2f, 2.5f, 0.06f), socle, false);
                        Bloc(PrimitiveType.Cube, "Imposte", racine, new Vector3(xt, 3.05f, avant + 0.03f), new Vector3(2.8f, 0.6f, 0.04f), vitre, false);
                        foreach (float cote in new[] { -1f, 1f })
                            Bloc(PrimitiveType.Cube, "Vitrine", racine, new Vector3(xt + cote * 1.1f, 1.7f, avant + 0.03f), new Vector3(0.6f, 2.4f, 0.04f), vitre, false);
                    }
                    else Bloc(PrimitiveType.Cube, "Vitrine", racine, new Vector3(xt, 1.75f, avant + 0.03f), new Vector3(2.8f, 2.5f, 0.04f), vitre, false);
                }
            }
            for (int t = 0; t <= travees; t++)
                Bloc(PrimitiveType.Cube, "Pilier", racine, new Vector3(-largeur / 2f + Travee * t, 1.9f, avant + 0.08f), new Vector3(0.3f, 3.8f, 0.16f), moulure, false);
            Bloc(PrimitiveType.Cube, "Bandeau", racine, new Vector3(0f, HauteurRezDeChaussee - 0.55f, avant + 0.06f), new Vector3(largeur - 0.2f, 0.9f, 0.12f), bandeau, false);

            for (int e = 1; e < etages; e++)
            {
                float bas = HauteurRezDeChaussee + (e - 1) * HauteurEtage;
                for (int t = 0; t < travees; t++)
                {
                    float xt = -largeur / 2f + Travee * (t + 0.5f);
                    foreach (float dx in new[] { -0.75f, 0.75f })
                    {
                        Bloc(PrimitiveType.Cube, "Fenetre", racine, new Vector3(xt + dx, bas + 1.75f, avant + 0.03f), new Vector3(0.8f, 1.7f, 0.04f), vitre, false);
                        Bloc(PrimitiveType.Cube, "Appui", racine, new Vector3(xt + dx, bas + 0.85f, avant + 0.07f), new Vector3(1f, 0.12f, 0.14f), moulure, false);
                        Bloc(PrimitiveType.Cube, "Linteau", racine, new Vector3(xt + dx, bas + 2.7f, avant + 0.06f), new Vector3(1f, 0.22f, 0.12f), moulure, false);
                    }
                }
            }

            Bloc(PrimitiveType.Cube, "Corniche", racine, new Vector3(0f, hauteur - 0.7f, avant + 0.2f), new Vector3(largeur + 0.3f, 0.4f, 0.4f), moulure, false);
            Bloc(PrimitiveType.Cube, "Couronnement", racine, new Vector3(0f, hauteur + 0.06f, avant - 0.15f), new Vector3(largeur, 0.12f, 0.4f), moulure, false);
            bool fronton = travees >= 3 && (style == StyleFacade.BriqueRouge || style == StyleFacade.BriqueOcre || style == StyleFacade.Pierre);
            if (fronton)
            {
                Bloc(PrimitiveType.Cube, "Fronton", racine, new Vector3(0f, hauteur + 0.45f, avant - 0.15f), new Vector3(largeur * 0.35f, 0.9f, 0.3f), mur, false);
                Bloc(PrimitiveType.Cube, "CornicheFronton", racine, new Vector3(0f, hauteur + 0.95f, avant - 0.1f), new Vector3(largeur * 0.35f + 0.25f, 0.14f, 0.4f), moulure, false);
            }
            // porte ouverte et pièce au rez-de-chaussée (Migrations/CommercesOuverts.cs) ; la station de lavage n'a pas de porte
            AmenagerRezDeChaussee(racine);
            return racine;
        }

        // L'enseigne au-dessus des vitrines : seulement l'écriture (le bandeau fait partie du bâtiment). Son texte, sa
        // couleur et sa largeur sont réglés sur chaque instance.
        static Transform ConstruireModeleEnseigneTexte()
        {
            var racine = new GameObject("EnseigneTexte").transform;
            Ecrire(racine, "ENSEIGNE", new Vector2(4f, 0.8f), 0.55f, CouleursEnseignes[0]);
            AjusterEcriture(racine, 0.2f);
            return racine;
        }

        // L'enseigne verticale qui dépasse de la façade : une planche sombre (sa hauteur est réglée sur chaque
        // instance), un bras qui la tient au mur, et les lettres sur ses deux faces.
        static Transform ConstruireModeleEnseigneVerticale()
        {
            var racine = new GameObject("EnseigneVerticale").transform;
            Bloc(PrimitiveType.Cube, "Planche", racine, Vector3.zero, new Vector3(1f, 1f, 0.16f), MateriauExistant("Enseigne", new Color(0.12f, 0.12f, 0.13f)), false);
            // Le bras, côté mur (l'enseigne est posée tournée d'un quart de tour : son +X va vers la façade).
            Bloc(PrimitiveType.Cube, "Bras", racine, new Vector3(0.6f, 0f, 0f), new Vector3(0.3f, 0.1f, 0.1f), MateriauExistant("MetalNoir", new Color(0.08f, 0.08f, 0.08f)), false);
            foreach (float cote in new[] { 1f, -1f })
            {
                var face = Vide(cote > 0f ? "Face" : "Dos", racine, new Vector3(0f, 0f, cote * 0.08f));
                face.localRotation = Quaternion.Euler(0f, cote > 0f ? 0f : 180f, 0f);
                Ecrire(face, "A\nB", new Vector2(0.8f, 1.2f), 0.5f, CouleursEnseignes[0]);
                var texte = face.GetComponentInChildren<TMP_Text>();
                texte.lineSpacing = -18f;
            }
            return racine;
        }

        // L'écriture d'une enseigne s'adapte à son cadre (taille de police automatique).
        static void AjusterEcriture(Transform support, float tailleMin)
        {
            var texte = support.GetComponentInChildren<TMP_Text>();
            texte.enableAutoSizing = true;
            texte.fontSizeMin = tailleMin * 100f;
            texte.fontSizeMax = texte.fontSize;
        }

        // Un auvent de toile d'un mètre de large (mis à la largeur de la façade par l'échelle de l'instance) : la
        // toile en pente, accrochée sous le bandeau, et sa bordure qui pend devant.
        static Transform ConstruireModeleAuvent(string nom, Color couleur)
        {
            var racine = new GameObject(nom).transform;
            var toile = MateriauExistant("Toile" + nom, couleur);
            var pente = Bloc(PrimitiveType.Cube, "Toile", racine, new Vector3(0f, -0.3f, 0.8f), new Vector3(1f, 0.05f, 1.75f), toile, false);
            pente.transform.localRotation = Quaternion.Euler(20f, 0f, 0f);
            Bloc(PrimitiveType.Cube, "Bordure", racine, new Vector3(0f, -0.75f, 1.62f), new Vector3(1f, 0.3f, 0.04f), toile, false);
            return racine;
        }

        static Color CouleurAuvent(string nom) => nom switch
        {
            "Vert" => new Color(0.13f, 0.4f, 0.25f),
            "Bleu" => new Color(0.13f, 0.3f, 0.55f),
            "Rouge" => new Color(0.62f, 0.13f, 0.12f),
            "Bordeaux" => new Color(0.4f, 0.1f, 0.14f),
            _ => new Color(0.12f, 0.12f, 0.12f),
        };

        // Un réverbère noir : un socle, un mât, un globe.
        static Transform ConstruireModeleReverbere()
        {
            var racine = new GameObject("Reverbere").transform;
            var noir = MateriauExistant("MetalNoir", new Color(0.08f, 0.08f, 0.08f));
            Bloc(PrimitiveType.Cylinder, "Socle", racine, new Vector3(0f, 0.25f, 0f), new Vector3(0.35f, 0.25f, 0.35f), noir, false);
            Bloc(PrimitiveType.Cylinder, "Mat", racine, new Vector3(0f, 2.3f, 0f), new Vector3(0.13f, 2.3f, 0.13f), noir);
            Bloc(PrimitiveType.Sphere, "Globe", racine, new Vector3(0f, 4.85f, 0f), new Vector3(0.5f, 0.6f, 0.5f), MateriauExistant("GlobeLampe", new Color(1f, 0.96f, 0.85f)), false);
            Bloc(PrimitiveType.Cylinder, "Chapeau", racine, new Vector3(0f, 5.2f, 0f), new Vector3(0.3f, 0.05f, 0.3f), noir, false);
            return racine;
        }

        // Un pick-up garé, l'avant vers +Z : châssis, cabine, benne, vitres, roues.
        static Transform ConstruireModelePickUp(string nom, Color couleur)
        {
            var racine = new GameObject(nom).transform;
            var peinture = MateriauExistant("Peinture" + nom, couleur);
            var vitre = MateriauExistant("Vitrine", new Color(0.15f, 0.18f, 0.22f));
            Bloc(PrimitiveType.Cube, "Caisse", racine, new Vector3(0f, 0.85f, 0f), new Vector3(1.95f, 0.75f, 5.4f), peinture);
            Bloc(PrimitiveType.Cube, "Cabine", racine, new Vector3(0f, 1.6f, 0.55f), new Vector3(1.85f, 0.8f, 2.3f), peinture);
            Bloc(PrimitiveType.Cube, "PareBrise", racine, new Vector3(0f, 1.62f, 1.71f), new Vector3(1.7f, 0.65f, 0.04f), vitre, false);
            Bloc(PrimitiveType.Cube, "Vitres", racine, new Vector3(0f, 1.65f, 0.55f), new Vector3(1.87f, 0.5f, 1.9f), vitre, false);
            foreach (float cote in new[] { -1f, 1f })
                Bloc(PrimitiveType.Cube, "Ridelle", racine, new Vector3(cote * 0.93f, 1.4f, -1.55f), new Vector3(0.1f, 0.35f, 2.2f), peinture, false);
            AjouterRoues(racine, 0.42f, 0.98f, 1.75f);
            return racine;
        }

        // Une berline garée, l'avant vers +Z.
        static Transform ConstruireModeleBerline(string nom, Color couleur)
        {
            var racine = new GameObject(nom).transform;
            var peinture = MateriauExistant("Peinture" + nom, couleur);
            var vitre = MateriauExistant("Vitrine", new Color(0.15f, 0.18f, 0.22f));
            Bloc(PrimitiveType.Cube, "Caisse", racine, new Vector3(0f, 0.7f, 0f), new Vector3(1.8f, 0.65f, 4.6f), peinture);
            Bloc(PrimitiveType.Cube, "Habitacle", racine, new Vector3(0f, 1.28f, -0.15f), new Vector3(1.65f, 0.55f, 2.4f), peinture);
            Bloc(PrimitiveType.Cube, "Vitres", racine, new Vector3(0f, 1.3f, -0.15f), new Vector3(1.67f, 0.4f, 2.2f), vitre, false);
            AjouterRoues(racine, 0.36f, 0.9f, 1.45f);
            return racine;
        }

        static void AjouterRoues(Transform racine, float rayon, float demiVoie, float demiEmpattement)
        {
            var pneu = MateriauExistant("Pneu", new Color(0.07f, 0.07f, 0.07f));
            foreach (float x in new[] { -demiVoie, demiVoie })
                foreach (float z in new[] { -demiEmpattement, demiEmpattement })
                {
                    var roue = Bloc(PrimitiveType.Cylinder, "Roue", racine, new Vector3(x, rayon, z), new Vector3(rayon * 2f, 0.12f, rayon * 2f), pneu, false);
                    roue.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                }
        }

        // La station-service, sur un lot de 24 × 15 m, l'entrée vers +Z : un grand auvent blanc sur quatre poteaux, deux
        // îlots de pompes, la petite boutique au fond et le panneau « GAS » au bord de la rue.
        static Transform ConstruireModeleStationService()
        {
            var racine = new GameObject("StationService").transform;
            var blanc = MateriauExistant("MoulureBois", new Color(0.93f, 0.92f, 0.88f));
            var rouge = MateriauExistant("RougeStation", new Color(0.72f, 0.12f, 0.1f));
            var beton = MateriauExistant("Trottoir", new Color(0.62f, 0.6f, 0.57f));
            var vitre = MateriauExistant("Vitrine", new Color(0.15f, 0.18f, 0.22f));
            var noir = MateriauExistant("MetalNoir", new Color(0.08f, 0.08f, 0.08f));

            Bloc(PrimitiveType.Cube, "Dalle", racine, new Vector3(0f, 0.02f, 0f), new Vector3(24f, 0.04f, 15f), MateriauExistant("AsphalteVille", new Color(0.19f, 0.19f, 0.2f)), false);
            Bloc(PrimitiveType.Cube, "Auvent", racine, new Vector3(-1f, 5.2f, 2f), new Vector3(15f, 0.5f, 8f), blanc);
            Bloc(PrimitiveType.Cube, "BandeRouge", racine, new Vector3(-1f, 5.2f, 2f), new Vector3(15.1f, 0.25f, 8.1f), rouge, false);
            foreach (float x in new[] { -6f, 4f })
                foreach (float z in new[] { -0.5f, 4.5f })
                    Bloc(PrimitiveType.Cube, "Poteau", racine, new Vector3(x, 2.5f, z), new Vector3(0.35f, 5f, 0.35f), blanc);
            foreach (float x in new[] { -4f, 2f })
            {
                Bloc(PrimitiveType.Cube, "Ilot", racine, new Vector3(x, 0.12f, 2f), new Vector3(1.2f, 0.24f, 4f), beton);
                foreach (float z in new[] { 1f, 3f })
                {
                    Bloc(PrimitiveType.Cube, "Pompe", racine, new Vector3(x, 0.95f, z), new Vector3(0.7f, 1.5f, 0.5f), rouge);
                    Bloc(PrimitiveType.Cube, "Ecran", racine, new Vector3(x, 1.3f, z), new Vector3(0.72f, 0.3f, 0.3f), vitre, false);
                }
            }
            // La boutique, au fond du lot.
            Bloc(PrimitiveType.Cube, "Boutique", racine, new Vector3(-1f, 1.8f, -5f), new Vector3(10f, 3.6f, 5f), blanc);
            Bloc(PrimitiveType.Cube, "Vitrine", racine, new Vector3(-1f, 1.6f, -2.47f), new Vector3(7f, 2.2f, 0.04f), vitre, false);
            Bloc(PrimitiveType.Cube, "BandeauBoutique", racine, new Vector3(-1f, 3.3f, -2.44f), new Vector3(10f, 0.5f, 0.06f), rouge, false);
            // Le panneau « GAS » sur son mât, au bord de la rue.
            Bloc(PrimitiveType.Cube, "Mat", racine, new Vector3(10f, 3f, 6.3f), new Vector3(0.25f, 6f, 0.25f), noir);
            var panneau = Vide("Panneau", racine, new Vector3(10f, 6.3f, 6.3f));
            Bloc(PrimitiveType.Cube, "Planche", panneau, Vector3.zero, new Vector3(2.4f, 1.4f, 0.12f), rouge, false);
            var ecriture = Vide("Ecriture", panneau, new Vector3(0f, 0f, 0.06f));
            Ecrire(ecriture, "GAS", new Vector2(2.2f, 1.2f), 0.8f, Color.white);
            return racine;
        }
    }
}
