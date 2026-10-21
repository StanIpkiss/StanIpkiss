using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Les domaines des clans de Beckwood, sur la carte principale, chacun à son image :
    // - les Hill, le clan dominant : un ranch prospère, clôture blanche impeccable, grande maison, grange rouge, l'arche
    //   « HILL RANCH » ;
    // - les Reed, le plus vieux ranch de la vallée, presque ruiné : une vieille maison à étage au bois délavé, des
    //   fenêtres condamnées, une grange décolorée, une éolienne de pompage, une clôture qui tombe par endroits, un vieux
    //   pick-up, l'arche « REED RANCH · EST. 1868 » ;
    // - les Fox, les étrangers de l'immobilier : une villa moderne (béton blanc, bois sombre, grandes baies, piscine)
    //   derrière un muret, deux berlines noires, « FOX ESTATE » à l'entrée ; et leur grand panneau « WE BUY RANCHES » à
    //   l'entrée de la ville.
    public static partial class ConstructeurScene
    {
        // La base d'un domaine : sa racine (au centre, au niveau de son replat) et l'entrée, en face de la route la plus
        // proche (« entree » : dans le repère du domaine ; « versEntree » : tourné vers l'extérieur, côté route).
        static Transform PreparerDomaine(Transform parent, LieuCarte lieu, out Vector3 entree, out Quaternion versEntree)
        {
            var racine = new GameObject(lieu.nom).transform;
            racine.SetParent(parent, false);
            racine.position = lieu.Centre;
            entree = PointDuBord(lieu, PointDeVoieLePlusProche(lieu.Centre), 0f) - lieu.Centre;
            entree.y = 0f;
            versEntree = Quaternion.LookRotation(Mathf.Abs(entree.z) >= Mathf.Abs(entree.x)
                ? new Vector3(0f, 0f, Mathf.Sign(entree.z)) : new Vector3(Mathf.Sign(entree.x), 0f, 0f));
            AjouterRepereClan(racine);
            return racine;
        }

        // Les repères des clans dans la vue Scene (RepereCarte) : leur nom et leur couleur.
        static readonly (string domaine, string nom, Color couleur)[] ReperesClans =
        {
            ("Domaine des Hill", "Clan des Hill", new Color(0.96f, 0.79f, 0.32f)),
            ("Domaine des Reed", "Clan des Reed", new Color(0.6f, 0.85f, 0.5f)),
            ("Domaine des Fox", "Clan des Fox", new Color(1f, 0.5f, 0.15f)),
        };

        // Pose le repère d'un domaine de clan (s'il est dans la liste et n'en a pas déjà un). Vrai s'il en a posé un.
        static bool AjouterRepereClan(Transform domaine)
        {
            if (domaine.GetComponent<RepereCarte>()) return false;
            foreach (var (nomDomaine, nom, couleur) in ReperesClans)
            {
                if (domaine.name != nomDomaine) continue;
                var repere = domaine.gameObject.AddComponent<RepereCarte>();
                repere.nom = nom;
                repere.couleur = couleur;
                return true;
            }
            return false;
        }

        // Le tour d'un domaine, coupé à l'entrée : « troncon » pose chaque morceau (de a à b, repère du domaine). Les côtés
        // sont posés par morceaux d'environ 12 m ; « manque » : la part des morceaux qui manquent (une clôture qui tombe).
        static void TourDuDomaine(LieuCarte lieu, Vector3 entree, float manque, System.Random hasard, System.Action<Vector3, Vector3> troncon)
        {
            float x = lieu.Taille.x / 2f, z = lieu.Taille.y / 2f;
            var cotes = new[]
            {
                (new Vector3(-x, 0f, z), new Vector3(x, 0f, z)), (new Vector3(-x, 0f, -z), new Vector3(x, 0f, -z)),
                (new Vector3(-x, 0f, -z), new Vector3(-x, 0f, z)), (new Vector3(x, 0f, -z), new Vector3(x, 0f, z)),
            };
            const float demiEntree = 3.5f;
            void Morceaux(Vector3 a, Vector3 b)
            {
                int n = Mathf.Max(1, Mathf.RoundToInt(Vector3.Distance(a, b) / 12f));
                for (int i = 0; i < n; i++)
                    if (hasard.NextDouble() >= manque) troncon(Vector3.Lerp(a, b, i / (float)n), Vector3.Lerp(a, b, (i + 1) / (float)n));
            }
            foreach (var (a, b) in cotes)
            {
                Vector3 ab = b - a;
                float t = Mathf.Clamp01(Vector3.Dot(entree - a, ab) / ab.sqrMagnitude);
                Vector3 milieu = a + ab * t, dir = ab.normalized;
                if ((milieu - entree).sqrMagnitude > 0.5f)
                {
                    Morceaux(a, b);
                    continue;
                }
                if (Vector3.Distance(a, milieu) > demiEntree + 1f) Morceaux(a, milieu - dir * demiEntree);
                if (Vector3.Distance(milieu, b) > demiEntree + 1f) Morceaux(milieu + dir * demiEntree, b);
            }
        }

        // Un objet du domaine, à « position » dans son repère, tourné comme l'entrée (+ « angle » degrés).
        static Transform PoserDansDomaine(string nom, System.Func<Transform> modele, Transform domaine, Vector3 position, Quaternion versEntree,
            float angle = 0f, string dossier = DossierFerme)
        {
            var objet = InstancierPrefab(nom, modele, domaine.TransformPoint(position), versEntree * Quaternion.Euler(0f, angle, 0f), dossier);
            objet.SetParent(domaine, true);
            return objet;
        }

        // La position (repère du domaine) d'un point donné « devant » (vers l'entrée) et « a droite », vu de l'entrée.
        static Vector3 DansLeDomaine(Quaternion versEntree, float aDroite, float devant) => versEntree * new Vector3(-aDroite, 0f, devant);

        // ───── Les Hill ─────

        static void ConstruireDomaineHill(Transform parent)
        {
            var lieu = DomaineHillCarte;
            var domaine = PreparerDomaine(parent, lieu, out var entree, out var versEntree);
            var blanc = MateriauExistant("ClotureBlanche", new Color(0.95f, 0.95f, 0.93f));
            TourDuDomaine(lieu, entree, 0f, new System.Random(1), (a, b) => Troncon(domaine, a, b, blanc));
            PoserDansDomaine("ArcheHill", () => ConstruireModeleArche("ArcheHill", "HILL RANCH", MateriauExistant("BoisSombre", new Color(0.33f, 0.21f, 0.12f)),
                new Color(0.96f, 0.79f, 0.32f)), domaine, entree, versEntree);
            float profondeur = Mathf.Min(lieu.Taille.x, lieu.Taille.y) / 2f;
            // L'énorme maison, l'arène de rodéo, l'écurie, le poulailler, le pâturage (ConstructeurRanchHill).
            AmenagerRanchHill(domaine, versEntree);
            PoserDansDomaine("GrangeRouge", ConstruireModeleGrangeRouge, domaine, DansLeDomaine(versEntree, 22f, -profondeur * 0.3f), versEntree);
            // Des pick-ups neufs devant la maison.
            var voitures = ModelesVoitures();
            PoserDans(voitures[4], domaine, DansLeDomaine(versEntree, -10f, 2f), versEntree.eulerAngles.y + 90f);
            PoserDans(voitures[2], domaine, DansLeDomaine(versEntree, -4f, 2f), versEntree.eulerAngles.y + 90f);
            AlleesRanchHill(domaine, entree, versEntree);
        }

        // Les allées du ranch des Hill (plan de Benjamin, 2026-10-16) : de l'arche, une allée de gravier mène à un rond-point
        // et sa fontaine ; de là, des allées vont à la maison, à la grange, à l'arène et au pâturage ; d'autres à
        // l'écurie et au poulailler.
        static void AlleesRanchHill(Transform domaine, Vector3 entree, Quaternion versEntree)
        {
            var allees = Vide("Allees", domaine, Vector3.zero);
            var gravier = MateriauExistant("Gravier", new Color(0.7f, 0.66f, 0.58f));
            Vector3 versArche = versEntree * Vector3.forward;
            Vector3 rond = entree - versArche * 23f;
            const float rayon = 8f, largeur = 4f;
            Vector3 P(float aDroite, float devant) => DansLeDomaine(versEntree, aDroite, devant);
            // Le bord du rond-point, du côté de « cible ».
            Vector3 Bord(Vector3 cible) => rond + (cible - rond).normalized * rayon;
            AlleeEntre(allees, entree, rond + versArche * rayon, largeur, gravier);
            for (int i = 0; i < 20; i++)
            {
                float a0 = i * Mathf.PI * 2f / 20f, a1 = (i + 1) * Mathf.PI * 2f / 20f;
                AlleeEntre(allees, rond + new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)) * (rayon - largeur / 2f),
                    rond + new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)) * (rayon - largeur / 2f), largeur, gravier);
            }
            PoserDansDomaine("Fontaine", ConstruireModeleFontaine, domaine, rond, versEntree);
            AlleeEntre(allees, rond - versArche * rayon, P(-18f, -14f), largeur, gravier);
            foreach (var cible in new[] { P(22f, -5f), P(21f, 17f), P(-26f, 18f) })
                AlleeEntre(allees, Bord(cible), cible, largeur, gravier);
            AlleeEntre(allees, P(28f, -5f), P(44f, -20f), 3f, gravier);
            AlleeEntre(allees, P(-6f, -22f), P(4f, -30f), 3f, gravier);
        }

        // ───── Les Reed ─────

        static void ConstruireDomaineReed(Materiaux m, Transform parent)
        {
            var lieu = DomaineReedCarte;
            var domaine = PreparerDomaine(parent, lieu, out var entree, out var versEntree);
            var delave = MateriauExistant("BoisDelave", new Color(0.55f, 0.52f, 0.47f));
            var hasard = new System.Random(1868);
            // La clôture tombe par endroits.
            TourDuDomaine(lieu, entree, 0.3f, hasard, (a, b) => Troncon(domaine, a, b, delave));
            PoserDansDomaine("ArcheReed", () => ConstruireModeleArche("ArcheReed", "REED RANCH · EST. 1868", delave, new Color(0.9f, 0.84f, 0.7f)),
                domaine, entree, versEntree);
            float profondeur = Mathf.Min(lieu.Taille.x, lieu.Taille.y) / 2f;
            PoserDansDomaine("MaisonReed", ConstruireModeleMaisonReed, domaine, DansLeDomaine(versEntree, -18f, -profondeur * 0.2f), versEntree);
            PoserDansDomaine("GrangeDelavee", ConstruireModeleGrangeDelavee, domaine, DansLeDomaine(versEntree, 24f, -profondeur * 0.35f), versEntree);
            PoserDansDomaine("Eolienne", ConstruireModeleEolienne, domaine, DansLeDomaine(versEntree, 6f, -profondeur * 0.55f), versEntree, 30f);
            // Un vieux pick-up garé de travers, et des armoises qui gagnent la cour.
            var voitures = ModelesVoitures();
            var epave = PoserDans(voitures[0], domaine, DansLeDomaine(versEntree, 8f, 6f), versEntree.eulerAngles.y + 160f);
            epave.transform.localRotation *= Quaternion.Euler(0f, 0f, 3f);
            var armoise = PrefabModele("Armoise", ConstruireModeleArmoise, "Decor");
            for (int i = 0; i < 25; i++)
            {
                var position = new Vector3((float)(hasard.NextDouble() * 2 - 1) * lieu.Taille.x * 0.45f, 0f, (float)(hasard.NextDouble() * 2 - 1) * lieu.Taille.y * 0.45f);
                PoserDans(armoise, domaine, position, (float)hasard.NextDouble() * 360f, 0.7f + (float)hasard.NextDouble() * 0.6f);
            }
        }

        // ───── Les Fox ─────

        static void ConstruireDomaineFox(Materiaux m, Transform parent)
        {
            var lieu = DomaineFoxCarte;
            var domaine = PreparerDomaine(parent, lieu, out var entree, out var versEntree);
            var beton = MateriauExistant("BetonClair", new Color(0.85f, 0.85f, 0.83f));
            // Un muret de béton clair (avec collider) à la place d'une clôture.
            TourDuDomaine(lieu, entree, 0f, new System.Random(2), (a, b) =>
            {
                Vector3 ab = b - a;
                var muret = Bloc(PrimitiveType.Cube, "Muret", domaine, (a + b) / 2f + Vector3.up * 0.6f, new Vector3(0.3f, 1.2f, ab.magnitude), beton);
                muret.transform.localRotation = Quaternion.LookRotation(ab.normalized);
            });
            PoserDansDomaine("PortailFox", ConstruireModelePortailFox, domaine, entree, versEntree);
            PoserDansDomaine("VillaFox", ConstruireModeleVillaFox, domaine, DansLeDomaine(versEntree, 0f, -lieu.Taille.y * 0.12f), versEntree);
            var voitures = ModelesVoitures();
            foreach (float droite in new[] { 18f, 22f })
                PoserDans(voitures[4], domaine, DansLeDomaine(versEntree, droite, -2f), versEntree.eulerAngles.y);
        }

        // Le grand panneau des Fox, au bord de la route, juste avant la ville quand on arrive du col.
        static void ConstruirePanneauFox(Transform parent)
        {
            // Au bord de la route du tour, entre la colline du sud et la zone industrielle, face à ceux qui arrivent de l'ouest.
            var panneau = InstancierPrefab("PanneauPublicitaireFox", ConstruireModelePanneauPublicitaireFox, Plan(430f, 578f), Quaternion.Euler(0f, 270f, 0f), DossierVille);
            panneau.SetParent(parent, true);
        }

        // ───── Les modèles ─────

        // La grange rouge (12 × 16 m, toit sombre) : au ranch des Hill, au ranch du fleuve, aux champs de Stanley.
        static Transform ConstruireModeleGrangeRouge() => ConstruireModeleMaisonSimple("GrangeRouge", new Vector3(12f, 6.5f, 16f),
            MateriauExistant("GrangeRouge", new Color(0.62f, 0.16f, 0.12f)), MateriauExistant("ToitGrangeSombre", new Color(0.25f, 0.22f, 0.2f)), 40f);

        // La fontaine du rond-point des Hill : un bassin de pierre rempli d'eau, une colonne et sa vasque.
        static Transform ConstruireModeleFontaine()
        {
            var racine = new GameObject("Fontaine").transform;
            var pierre = MateriauExistant("PierreManoir", new Color(0.55f, 0.5f, 0.45f));
            var eau = MateriauExistant("EauFontaine", new Color(0.25f, 0.5f, 0.6f));
            Bloc(PrimitiveType.Cylinder, "Bassin", racine, new Vector3(0f, 0.35f, 0f), new Vector3(5f, 0.35f, 5f), pierre);
            Bloc(PrimitiveType.Cylinder, "Eau", racine, new Vector3(0f, 0.68f, 0f), new Vector3(4.4f, 0.03f, 4.4f), eau, false);
            Bloc(PrimitiveType.Cylinder, "Colonne", racine, new Vector3(0f, 1.4f, 0f), new Vector3(0.6f, 0.8f, 0.6f), pierre);
            Bloc(PrimitiveType.Cylinder, "Vasque", racine, new Vector3(0f, 2.25f, 0f), new Vector3(1.8f, 0.15f, 1.8f), pierre, false);
            return racine;
        }

        // L'arche d'entrée d'un ranch : deux poteaux, une poutre, et le nom du ranch sur une planche (face +Z, vers la route).
        static Transform ConstruireModeleArche(string nom, string texte, Material bois, Color lettres)
        {
            var racine = new GameObject(nom).transform;
            foreach (float x in new[] { -3.8f, 3.8f })
                Boite(racine, "Poteau", x, 2.8f, 0f, 0.35f, 5.6f, 0.35f, bois, true);
            Boite(racine, "Poutre", 0f, 5.5f, 0f, 8.6f, 0.35f, 0.35f, bois);
            // Les lettres rapetissent pour un long nom : la planche fait 6,8 m.
            float lettresHauteur = Mathf.Min(0.6f, 6.4f / (texte.Length * 0.62f));
            PanneauEcrit(racine, "Nom", new Vector3(0f, 4.6f, 0.1f), new Vector2(6.8f, 1f), texte, bois, lettres, lettresHauteur);
            return racine;
        }

        // La vieille maison des Reed : deux niveaux de bois délavé, un toit pentu, une cheminée, la véranda sur toute la
        // façade, des fenêtres dont certaines sont condamnées par des planches.
        static Transform ConstruireModeleMaisonReed()
        {
            var racine = new GameObject("MaisonReed").transform;
            var delave = MateriauExistant("BoisDelave", new Color(0.55f, 0.52f, 0.47f));
            var planches = MateriauExistant("PlanchesCondamnees", new Color(0.42f, 0.33f, 0.24f));
            var toit = MateriauExistant("ToitGrangeSombre", new Color(0.25f, 0.22f, 0.2f));
            Boite(racine, "Murs", 0f, 3.5f, 0f, 14f, 7f, 10f, delave, true);
            ToitDeuxPans(racine, 0f, 7f, 0f, 14f, 10f, 40f, toit, delave);
            Boite(racine, "Cheminee", 5f, 8.5f, -1.5f, 0.9f, 4f, 0.9f, MateriauExistant("BriqueRouge", new Color(0.58f, 0.27f, 0.2f)));
            // Les fenêtres : deux rangées de quatre ; une sur trois est condamnée.
            int n = 0;
            foreach (float y in new[] { 1.8f, 5f })
                foreach (float x in new[] { -5f, -2f, 2f, 5f })
                {
                    if (y < 3f && Mathf.Abs(x) < 3f) continue;
                    Boite(racine, "Fenetre", x, y, 5.02f, 1.1f, 1.5f, 0.04f, MatVitre);
                    if (n++ % 3 == 0)
                        foreach (float angle in new[] { 25f, -25f })
                        {
                            var planche = Boite(racine, "Planche", x, y, 5.06f, 1.5f, 0.2f, 0.04f, planches);
                            planche.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
                        }
                }
            Boite(racine, "Porte", 0f, 1.2f, 5.02f, 1.2f, 2.4f, 0.05f, MatSombre);
            // La véranda.
            Boite(racine, "Plancher", 0f, 0.25f, 6.5f, 14f, 0.5f, 3f, delave, true);
            Boite(racine, "AuventVeranda", 0f, 3.1f, 6.6f, 14.4f, 0.15f, 3.3f, toit);
            for (float x = -6.8f; x <= 6.9f; x += 3.4f)
                Boite(racine, "Poteau", x, 1.7f, 7.8f, 0.18f, 2.8f, 0.18f, delave);
            return racine;
        }

        // La grange décolorée des Reed : un rouge passé, un toit sombre, la grande porte à moitié ouverte.
        static Transform ConstruireModeleGrangeDelavee()
        {
            var racine = new GameObject("GrangeDelavee").transform;
            var rouge = MateriauExistant("RougeDelave", new Color(0.48f, 0.24f, 0.19f));
            var toit = MateriauExistant("ToitGrangeSombre", new Color(0.25f, 0.22f, 0.2f));
            Boite(racine, "Murs", 0f, 4f, 0f, 14f, 8f, 20f, rouge, true);
            // Le faîte selon la longueur (Z) : on construit le toit tourné d'un quart de tour.
            var toiture = Vide("Toiture", racine, Vector3.zero);
            toiture.localRotation = Quaternion.Euler(0f, 90f, 0f);
            ToitDeuxPans(toiture, 0f, 8f, 0f, 20f, 14f, 38f, toit, rouge);
            Boite(racine, "Ouverture", 0f, 2.6f, 10.02f, 5f, 5.2f, 0.04f, MatSombre);
            var battant = Boite(racine, "Battant", 3.6f, 2.6f, 11.1f, 2.5f, 5.2f, 0.12f, rouge);
            battant.transform.localRotation = Quaternion.Euler(0f, -60f, 0f);
            Boite(racine, "Battant", -1.25f, 2.6f, 10.08f, 2.5f, 5.2f, 0.12f, rouge);
            return racine;
        }

        // L'éolienne de pompage : quatre pieds qui se rejoignent en haut, la tête, la roue de pales et la girouette.
        static Transform ConstruireModeleEolienne()
        {
            var racine = new GameObject("Eolienne").transform;
            var acier = MateriauExistant("AcierGalvanise", new Color(0.62f, 0.63f, 0.62f));
            const float hauteur = 10f, ecart = 1.6f;
            foreach (float x in new[] { -ecart, ecart })
                foreach (float z in new[] { -ecart, ecart })
                {
                    var bas = new Vector3(x, 0f, z);
                    var haut = new Vector3(x * 0.15f, hauteur, z * 0.15f);
                    var pied = Boite(racine, "Pied", (bas.x + haut.x) / 2f, hauteur / 2f, (bas.z + haut.z) / 2f, 0.1f, Vector3.Distance(bas, haut), 0.1f, acier, true);
                    pied.transform.localRotation = Quaternion.FromToRotation(Vector3.up, (haut - bas).normalized);
                }
            Boite(racine, "Tete", 0f, hauteur + 0.3f, 0f, 0.5f, 0.5f, 1.2f, acier);
            var roue = Vide("Roue", racine, new Vector3(0f, hauteur + 0.3f, 0.75f));
            for (int i = 0; i < 12; i++)
            {
                var pale = Boite(roue, "Pale", 0f, 0f, 0f, 0.35f, 2.4f, 0.03f, acier);
                pale.transform.localRotation = Quaternion.Euler(0f, 0f, i * 30f);
                pale.transform.localPosition = pale.transform.localRotation * new Vector3(0f, 1.3f, 0f);
            }
            Boite(racine, "Queue", 0f, hauteur + 0.3f, -1.8f, 0.05f, 0.05f, 2.4f, acier);
            Boite(racine, "Girouette", 0f, hauteur + 0.5f, -3f, 0.04f, 1f, 1.4f, acier);
            return racine;
        }

        // La villa des Fox : deux volumes décalés (béton blanc en bas, bois sombre à l'étage, en porte-à-faux), de grandes
        // baies vitrées, des toits plats, une terrasse et une piscine devant, un garage.
        static Transform ConstruireModeleVillaFox()
        {
            var racine = new GameObject("VillaFox").transform;
            var blanc = MateriauExistant("BetonClair", new Color(0.85f, 0.85f, 0.83f));
            var bois = MateriauExistant("BoisSombreVilla", new Color(0.22f, 0.16f, 0.12f));
            var eau = MateriauExistant("EauPiscine", new Color(0.2f, 0.62f, 0.82f));
            Boite(racine, "RezDeChaussee", 0f, 2f, 0f, 24f, 4f, 12f, blanc, true);
            Boite(racine, "BaieBas", -2f, 1.9f, 6.02f, 16f, 3.2f, 0.04f, MatVitre);
            Boite(racine, "Etage", 4f, 5.75f, -1f, 18f, 3.5f, 10f, bois, true);
            Boite(racine, "BaieHaut", 4f, 5.7f, 4.02f, 14f, 2.6f, 0.04f, MatVitre);
            Boite(racine, "ToitBas", 0f, 4.05f, 0f, 24.4f, 0.12f, 12.4f, blanc);
            Boite(racine, "ToitHaut", 4f, 7.55f, -1f, 18.6f, 0.12f, 10.6f, blanc);
            Boite(racine, "Terrasse", 0f, 0.15f, 9f, 24f, 0.3f, 6f, MateriauExistant("Trottoir", new Color(0.62f, 0.6f, 0.57f)), true);
            Boite(racine, "Margelle", -3f, 0.33f, 15f, 13f, 0.06f, 6f, blanc);
            Boite(racine, "Piscine", -3f, 0.34f, 15f, 12f, 0.06f, 5f, eau);
            Boite(racine, "Garage", 15f, 1.6f, 2f, 6f, 3.2f, 8f, blanc, true);
            Boite(racine, "PorteGarage", 15f, 1.4f, 6.02f, 4.6f, 2.6f, 0.05f, bois);
            return racine;
        }

        // Le portail des Fox : deux hauts piliers de béton et la plaque « FOX ESTATE » (face +Z, vers la route).
        static Transform ConstruireModelePortailFox()
        {
            var racine = new GameObject("PortailFox").transform;
            var beton = MateriauExistant("BetonClair", new Color(0.85f, 0.85f, 0.83f));
            foreach (float x in new[] { -3.9f, 3.9f })
                Boite(racine, "Pilier", x, 1.4f, 0f, 0.8f, 2.8f, 0.8f, beton, true);
            PanneauEcrit(racine, "Plaque", new Vector3(-3.9f, 1.9f, 0.46f), new Vector2(0.7f, 0.5f), "FOX", MatNoir,
                new Color(0.95f, 0.55f, 0.2f), 0.3f);
            PanneauEcrit(racine, "Plaque", new Vector3(3.9f, 1.9f, 0.46f), new Vector2(0.7f, 0.5f), "ESTATE", MatNoir, Color.white, 0.16f);
            return racine;
        }

        // Le panneau publicitaire des Fox : deux mâts d'acier et un grand panneau blanc (face +Z).
        static Transform ConstruireModelePanneauPublicitaireFox()
        {
            var racine = new GameObject("PanneauPublicitaireFox").transform;
            var orange = MateriauExistant("OrangeFox", new Color(0.92f, 0.45f, 0.12f));
            foreach (float x in new[] { -3f, 3f })
                Boite(racine, "Mat", x, 3f, -0.2f, 0.25f, 6f, 0.25f, MatGrisMetal, true);
            PanneauEcrit(racine, "Panneau", new Vector3(0f, 6.6f, 0f), new Vector2(9f, 3.4f), "FOX REALTY\n<size=45%>WE BUY RANCHES · TOP PRICE</size>",
                MatBlanc, new Color(0.1f, 0.15f, 0.3f), 1.1f);
            Boite(racine, "Bande", 0f, 5.05f, 0.07f, 9f, 0.3f, 0.02f, orange);
            return racine;
        }
    }
}
