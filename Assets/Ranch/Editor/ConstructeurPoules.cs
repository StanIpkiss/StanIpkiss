using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Les poules : les prefabs Animaux/Poule, Poulailler/ (les trois poulaillers, l'œuf…) et Objets/Panier (créés
    // une fois, jamais écrasés). Pour les poulaillers créés avant le ramassage : Migrations/AjoutRamassageOeufs.
    public static partial class ConstructeurScene
    {
        // Les trois tailles de poulailler : dimensions de l'enclos (X, Z) et nombre de nids.
        static readonly (string nom, Vector2 taille, int nids)[] Poulaillers =
        {
            ("PoulaillerPetit", new Vector2(3f, 3f), 2),
            ("PoulaillerMoyen", new Vector2(5f, 4f), 4),
            ("PoulaillerGrand", new Vector2(7f, 5f), 6),
        };

        // La cabane du poulailler, contre le grillage du fond (repère du poulailler).
        const float ProfondeurCabane = 1f, HauteurCabane = 1.1f;
        static float FondCabane(Vector2 taille) => taille.y / 2f - 0.05f;

        // Crée les prefabs qui n'existent pas. Ceux qui existent ne sont pas touchés, sauf un lien vide vers les
        // réglages sur la poule, qui est rempli (aucune valeur réglée n'est changée).
        [OutilRanch("Ranch/Créer les prefabs des poules et poulaillers")]
        public static void CreerPrefabsPoules()
        {
            var crees = new System.Collections.Generic.List<string>();
            bool Creer(string nom) { bool nouveau = !TrouverPrefab(nom); if (nouveau) crees.Add(nom); return nouveau; }

            var reglages = ChargerOuCreerReglages();
            bool pouleExistait = !Creer("Poule");
            var poule = ConstruirePrefabPoule(reglages);
            string chemin = AssetDatabase.GetAssetPath(poule);
            if (pouleExistait)
                ModifierPrefab(chemin, contenu =>
                {
                    var p = contenu.GetComponent<Poule>();
                    if (!p || new SerializedObject(p).FindProperty("reglages").objectReferenceValue) return false;
                    Lier(p, "reglages", reglages);
                    crees.Add("lien Poule → réglages");
                    return true;
                });

            Creer("Oeuf");
            var oeuf = PrefabModele("Oeuf", ConstruireModeleOeuf, DossierPoulailler);
            Creer(PrefabCouverture);
            var couverture = PrefabModele(PrefabCouverture, ConstruireModeleCouverture, DossierPoulailler);
            Creer(PrefabOeufAuSol);
            var oeufAuSol = PrefabModele(PrefabOeufAuSol, ConstruireModeleOeufAuSol, DossierPoulailler);
            var mangeoire = PreparerGraines(reglages, crees);
            PreparerAbreuvoirsPoules(reglages, crees);
            var abreuvoir = PrefabAbreuvoirDesPoules(reglages);
            Creer(PrefabBarrierePoulailler);
            var barriere = PrefabBarriereDuPoulailler();
            var coffre = PrefabCoffre(crees);
            GameObject dernier = null;
            for (int i = 0; i < Poulaillers.Length; i++)
            {
                var (nom, taille, nids) = Poulaillers[i];
                int cases = CasesCoffresPoulaillers[i];
                Creer(nom);
                dernier = PrefabModele(nom, () => ConstruireModelePoulailler(nom, taille, nids, oeuf, couverture, oeufAuSol, mangeoire, abreuvoir,
                    barriere, coffre, cases, reglages), DossierPoulailler);
            }
            Creer("Panier");
            PrefabModele("Panier", ConstruireModelePanier, DossierObjets);

            AssetDatabase.SaveAssets();
            Selection.activeObject = dernier;
            EditorGUIUtility.PingObject(dernier);
            Debug.Log(crees.Count == 0
                ? "Ranch : les prefabs des poules, poulaillers et du panier existent déjà, rien n'est touché."
                : $"Ranch : fait : {string.Join(", ", crees)} (Prefabs/Animaux, Prefabs/Objets). " +
                  "Pose un poulailler, des poules dedans et un panier dans une scène.");
        }

        static Poule ConstruirePrefabPoule(ReglagesRanch reglages) =>
            PrefabModele("Poule", () => ConstruireModelePoule(reglages), DossierAnimaux).GetComponent<Poule>();

        static Transform ConstruireModelePoule(ReglagesRanch reglages)
        {
            CreerDossier("Assets", "Ranch");
            CreerDossier(DossierRanch, "Genere");
            CreerDossier(DossierGenere, "Materiaux");
            var plumes = Materiau("PoulePlumes", new Color(0.93f, 0.9f, 0.82f));
            var crete = Materiau("PouleCrete", new Color(0.85f, 0.15f, 0.12f));
            var bec = Materiau("PouleBec", new Color(0.95f, 0.65f, 0.15f));

            // Pivot au sol (entre les pattes) : l'échelle liée au poids ne la fait pas s'enfoncer dans le sol.
            // Taille d'une poule adulte (poids max) ; le poussin est la même forme en plus petit.
            var racine = new GameObject("Poule");
            var t = racine.transform;

            Bloc(PrimitiveType.Cube, "Corps", t, new Vector3(0f, 0.26f, 0f), new Vector3(0.26f, 0.24f, 0.36f), plumes, false);
            foreach (var x in new[] { -0.06f, 0.06f })
                Bloc(PrimitiveType.Cube, "Patte", t, new Vector3(x, 0.07f, 0.02f), new Vector3(0.03f, 0.14f, 0.03f), bec, false);
            // Plumes de la queue, relevées à l'arrière.
            var queue = Bloc(PrimitiveType.Cube, "Queue", t, new Vector3(0f, 0.38f, -0.18f), new Vector3(0.16f, 0.18f, 0.06f), plumes, false);
            queue.transform.localRotation = Quaternion.Euler(-30f, 0f, 0f);

            // La tête est un pivot vide (à la base du cou) : on la fait plonger pour picorer.
            var tete = Vide("Tete", t, new Vector3(0f, 0.34f, 0.14f));
            Bloc(PrimitiveType.Cube, "Crane", tete, new Vector3(0f, 0.08f, 0.06f), new Vector3(0.13f, 0.15f, 0.13f), plumes, false);
            Bloc(PrimitiveType.Cube, "Bec", tete, new Vector3(0f, 0.07f, 0.15f), new Vector3(0.05f, 0.04f, 0.06f), bec, false);
            Bloc(PrimitiveType.Cube, "Crete", tete, new Vector3(0f, 0.18f, 0.06f), new Vector3(0.03f, 0.06f, 0.1f), crete, false);
            Bloc(PrimitiveType.Cube, "Barbillon", tete, new Vector3(0f, 0.01f, 0.12f), new Vector3(0.03f, 0.05f, 0.03f), crete, false);

            // Un corps qui bute sur les clôtures et les autres bêtes (comme le bœuf).
            var corpsPhysique = racine.AddComponent<CharacterController>();
            corpsPhysique.radius = 0.15f;
            corpsPhysique.height = 0.42f;
            corpsPhysique.center = new Vector3(0f, 0.22f, 0f);
            // Pas de marche à gravir ni de pente : une bête ne peut pas monter sur une autre.
            corpsPhysique.stepOffset = 0f;
            corpsPhysique.slopeLimit = 5f;
            corpsPhysique.skinWidth = 0.015f;
            corpsPhysique.minMoveDistance = 0f;

            var poule = racine.AddComponent<Poule>();
            Lier(poule, "reglages", reglages);
            Lier(poule, "tete", tete);
            return t;
        }

        // Pivot sous l'œuf : posé sur la paille du nid.
        static Transform ConstruireModeleOeuf()
        {
            var racine = new GameObject("Oeuf");
            Bloc(PrimitiveType.Sphere, "Coquille", racine.transform, new Vector3(0f, 0.03f, 0f), new Vector3(0.045f, 0.06f, 0.045f),
                MateriauExistant("Oeuf", new Color(0.96f, 0.9f, 0.78f)), false);
            return racine.transform;
        }

        // Un enclos grillagé (repère : centre de l'enclos, l'entrée au sud, vers -Z) avec, au fond, une cabane
        // ouverte devant sur toute la largeur, et ses nids alignés contre le mur du fond.
        static Transform ConstruireModelePoulailler(string nom, Vector2 taille, int nombreNids, GameObject oeuf, GameObject couverture,
            GameObject oeufAuSol, GameObject mangeoire, GameObject abreuvoir, GameObject barriere, GameObject coffre, int casesCoffre,
            ReglagesRanch reglages)
        {
            var bois = MateriauExistant("BoisSombre", new Color(0.33f, 0.21f, 0.12f));
            var grillage = MateriauExistant("Metal", new Color(0.55f, 0.57f, 0.6f));
            var murs = MateriauExistant("MurGrange", new Color(0.62f, 0.2f, 0.14f));
            var toit = MateriauExistant("ToitGrange", new Color(0.25f, 0.22f, 0.22f));
            var paille = MateriauExistant("Foin", new Color(0.9f, 0.78f, 0.25f));

            var racine = new GameObject(nom);
            var t = racine.transform;
            float demiX = taille.x / 2f, demiZ = taille.y / 2f;

            // Le grillage : des poteaux et trois fils visibles, et un mur invisible qui retient les poules.
            const float HauteurGrillage = 1f, LargeurEntree = LargeurEntreePoulailler;
            var grille = Vide("Grillage", t, Vector3.zero);
            void Cote(string nomCote, Vector3 debut, Vector3 fin)
            {
                Vector3 milieu = (debut + fin) / 2f, sens = fin - debut;
                float longueur = sens.magnitude;
                var rotation = Quaternion.LookRotation(sens);
                foreach (var y in new[] { 0.1f, 0.55f, 0.98f })
                    Bloc(PrimitiveType.Cube, "Fil", grille, milieu + Vector3.up * y, new Vector3(0.02f, 0.02f, longueur), grillage, false)
                        .transform.localRotation = rotation;
                var mur = Vide(nomCote, grille, milieu + Vector3.up * HauteurGrillage / 2f);
                mur.localRotation = rotation;
                mur.gameObject.AddComponent<BoxCollider>().size = new Vector3(0.05f, HauteurGrillage, longueur);
                int poteaux = Mathf.Max(1, Mathf.CeilToInt(longueur / 1.5f));
                for (int i = 0; i <= poteaux; i++)
                    Bloc(PrimitiveType.Cube, "Poteau", grille, Vector3.Lerp(debut, fin, i / (float)poteaux) + Vector3.up * HauteurGrillage / 2f,
                        new Vector3(0.08f, HauteurGrillage, 0.08f), bois);
            }
            Cote("Nord", new Vector3(-demiX, 0f, demiZ), new Vector3(demiX, 0f, demiZ));
            Cote("Est", new Vector3(demiX, 0f, demiZ), new Vector3(demiX, 0f, -demiZ));
            Cote("Ouest", new Vector3(-demiX, 0f, -demiZ), new Vector3(-demiX, 0f, demiZ));
            Cote("SudEst", new Vector3(demiX, 0f, -demiZ), new Vector3(LargeurEntree / 2f, 0f, -demiZ));
            Cote("SudOuest", new Vector3(-LargeurEntree / 2f, 0f, -demiZ), new Vector3(-demiX, 0f, -demiZ));

            // La cabane, contre le grillage du fond : ouverte devant, les poules y entrent de face.
            const float Epaisseur = 0.06f;
            float fond = FondCabane(taille);
            var cabane = Vide("Cabane", t, Vector3.zero);
            Bloc(PrimitiveType.Cube, "MurFond", cabane, new Vector3(0f, HauteurCabane / 2f, fond), new Vector3(taille.x - 0.1f, HauteurCabane, Epaisseur), murs);
            foreach (var x in new[] { -1f, 1f })
                Bloc(PrimitiveType.Cube, "MurCote", cabane, new Vector3(x * (demiX - 0.05f), HauteurCabane / 2f, fond - ProfondeurCabane / 2f),
                    new Vector3(Epaisseur, HauteurCabane, ProfondeurCabane), murs);
            var toiture = Bloc(PrimitiveType.Cube, "Toit", cabane, new Vector3(0f, HauteurCabane + 0.05f, fond - ProfondeurCabane / 2f + 0.05f),
                new Vector3(taille.x + 0.1f, 0.06f, ProfondeurCabane + 0.3f), toit);
            toiture.transform.localRotation = Quaternion.Euler(-8f, 0f, 0f);

            // Les nids : un tas de paille chacun, répartis sur la largeur ; l'œuf est posé sur le pivot « Nid ».
            var nids = new Transform[nombreNids];
            float zNid = fond - 0.3f;
            for (int i = 0; i < nombreNids; i++)
            {
                float x = Mathf.Lerp(-demiX, demiX, (i + 0.5f) / nombreNids);
                Bloc(PrimitiveType.Cube, "Paille", cabane, new Vector3(x, 0.03f, zNid), new Vector3(0.4f, 0.06f, 0.4f), paille, false);
                nids[i] = Vide("Nid", cabane, new Vector3(x, 0.06f, zNid));
            }

            var poulailler = racine.AddComponent<Poulailler>();
            Regler(poulailler, "taille", p => p.vector2Value = taille);
            Lier(poulailler, "modeleOeuf", oeuf);
            Lier(poulailler, "modeleCouverture", couverture);
            Lier(poulailler, "modeleOeufAuSol", oeufAuSol);
            var prefabPoule = TrouverPrefab("Poule");
            if (prefabPoule) Lier(poulailler, "modelePoule", prefabPoule.GetComponent<Poule>());
            Regler(poulailler, "nids", p =>
            {
                p.arraySize = nids.Length;
                for (int i = 0; i < nids.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = nids[i];
            });
            foreach (var nid in nids) AjouterRamassage(nid, reglages);
            AjouterMangeoire(t, taille, mangeoire);
            AjouterAbreuvoirPoule(t, taille, abreuvoir);
            AjouterBarrierePoulailler(t, taille, barriere);
            AjouterCoffre(t, taille, coffre, casesCoffre);
            AjouterPancartePoulailler(t, taille);
            return t;
        }

        // La pancarte du poulailler, la même que celle qu'on tient en main (planche de 0,3 × 0,42 m dans son cadre sombre, voir
        // ConstruirePancarteEnMain) : accrochée dehors sur le grillage de devant, à gauche de l'entrée (du côté opposé aux
        // gonds de la barrière), qu'on prend en main pour lire les poules (voir Pancarte, FichePancarte).
        static void AjouterPancartePoulailler(Transform poulailler, Vector2 taille)
        {
            var bois = MateriauExistant("BoisSombre", new Color(0.33f, 0.21f, 0.12f));
            var planche = MateriauExistant("Cloture", new Color(0.93f, 0.91f, 0.86f));
            float x = -(taille.x / 2f + LargeurEntreePoulailler / 2f) / 2f;
            var pancarte = Vide("Pancarte", poulailler, new Vector3(x, 0f, -taille.y / 2f - 0.03f));
            var panneau = AccrocherPanneau(pancarte, 0.55f, bois, planche);
            var composant = pancarte.gameObject.AddComponent<Pancarte>();
            Lier(composant, "poulailler", poulailler.GetComponent<Poulailler>());
            Lier(composant, "panneau", panneau);
        }

        // Le ramassage sur un nid : un collider pour le viser (les poules le traversent, voir Poulailler.LaisserPasser)
        // et le mini-jeu, la caméra au-dessus du nid, un peu en avant, penchée sur lui.
        static void AjouterRamassage(Transform nid, ReglagesRanch reglages)
        {
            var prise = nid.gameObject.AddComponent<BoxCollider>();
            prise.center = new Vector3(0f, 0.04f, 0f);
            prise.size = new Vector3(0.4f, 0.12f, 0.4f);

            var ramassage = nid.gameObject.AddComponent<RamassageOeufs>();
            Lier(ramassage, "reglages", reglages);
            Regler(ramassage, "positionCadrage", p => p.vector3Value = new Vector3(0f, 0.75f, -0.3f));
            Regler(ramassage, "pointVise", p => p.vector3Value = Vector3.zero);
        }

        const string PrefabCouverture = "CouvertureNid", PrefabOeufAuSol = "OeufAuSol";

        // L'œuf pondu par terre : le même œuf, avec un collider pour le viser et de quoi le ramasser.
        static Transform ConstruireModeleOeufAuSol()
        {
            var t = ConstruireModeleOeuf();
            t.name = PrefabOeufAuSol;
            var prise = t.gameObject.AddComponent<SphereCollider>();
            prise.center = new Vector3(0f, 0.03f, 0f);
            prise.radius = 0.05f;
            t.gameObject.AddComponent<OeufAuSol>();
            return t;
        }

        // Le foin et les plumes qui recouvrent un œuf pondu (pivot : celui de l'œuf, posé sur la paille) :
        // chaque brin et chaque plume est un enfant direct, que le ramassage écarte d'un clic.
        static Transform ConstruireModeleCouverture()
        {
            var foin = MateriauExistant("Foin", new Color(0.9f, 0.78f, 0.25f));
            var plume = MateriauExistant("PoulePlumes", new Color(0.93f, 0.9f, 0.82f));
            var racine = new GameObject(PrefabCouverture);
            var t = racine.transform;
            // Toujours la même disposition (le nid tourne au hasard à chaque œuf) : les brins croisés couvrent l'œuf.
            var hasard = new System.Random(7);
            float Entre(float min, float max) => min + (float)hasard.NextDouble() * (max - min);
            for (int i = 0; i < 6; i++)
            {
                var brin = Bloc(PrimitiveType.Cube, "Foin", t, new Vector3(Entre(-0.03f, 0.03f), 0.066f + i * 0.004f, Entre(-0.03f, 0.03f)),
                    new Vector3(0.14f, 0.008f, 0.022f), foin, false);
                brin.transform.localRotation = Quaternion.Euler(Entre(-8f, 8f), i * 30f + Entre(-10f, 10f), Entre(-8f, 8f));
            }
            for (int i = 0; i < 3; i++)
            {
                var morceau = Bloc(PrimitiveType.Cube, "Plume", t, new Vector3(Entre(-0.03f, 0.03f), 0.095f + i * 0.004f, Entre(-0.03f, 0.03f)),
                    new Vector3(0.035f, 0.004f, 0.09f), plume, false);
                morceau.transform.localRotation = Quaternion.Euler(Entre(-15f, 15f), i * 60f + Entre(0f, 40f), Entre(-15f, 15f));
            }
            return t;
        }

        // Les œufs visibles du panier : tous couchés sur le fond (dessus du fond : 8 mm), cinq en cercle la pointe vers
        // le bord, le sixième au milieu. Un œuf (4,5 × 6 cm) couché presque à plat dépasse de 2,3 cm sous son centre.
        const int NombreOeufsPanier = 6;
        static void PlaceOeufPanier(int i, out Vector3 position, out Quaternion rotation)
        {
            const float DessusDuFond = 0.008f, Inclinaison = 80f, RayonCercle = 0.07f;
            float demiHauteur = Mathf.Sqrt(Mathf.Pow(0.03f * Mathf.Cos(Inclinaison * Mathf.Deg2Rad), 2f)
                                           + Mathf.Pow(0.0225f * Mathf.Sin(Inclinaison * Mathf.Deg2Rad), 2f));
            float y = DessusDuFond + demiHauteur;
            float angle = i < 5 ? i * 72f : 36f;
            position = (i < 5 ? Quaternion.Euler(0f, angle, 0f) * Vector3.forward * RayonCercle : Vector3.zero) + Vector3.up * y;
            rotation = Quaternion.Euler(0f, angle, 0f) * Quaternion.Euler(Inclinaison, 0f, 0f);
        }

        // Le panier à œufs en fil de fer, ajouré (pivot sous le fond) : un fond, des barreaux, deux cercles,
        // une anse ; six œufs visibles (cachés, montrés selon le contenu). Sa photo sert d'image d'inventaire.
        static Transform ConstruireModelePanier()
        {
            const float Rayon = 0.12f, Hauteur = 0.14f;
            var metal = MateriauExistant("PanierMetal", new Color(0.32f, 0.34f, 0.36f));
            var materiauOeuf = MateriauExistant("Oeuf", new Color(0.96f, 0.9f, 0.78f));

            var racine = new GameObject("Panier");
            var t = racine.transform;
            var fil = Vide("Fil", t, Vector3.zero);
            Bloc(PrimitiveType.Cylinder, "Fond", fil, new Vector3(0f, 0.004f, 0f), new Vector3(Rayon * 2f, 0.004f, Rayon * 2f), metal, false);
            const int Barreaux = 14;
            for (int i = 0; i < Barreaux; i++)
            {
                float angle = i * 360f / Barreaux;
                Vector3 direction = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
                Bloc(PrimitiveType.Cube, "Barreau", fil, direction * Rayon + Vector3.up * Hauteur / 2f, new Vector3(0.007f, Hauteur, 0.007f), metal, false);
                // Deux cercles (en bas et en haut), faits de petits segments entre les barreaux.
                Vector3 milieu = Quaternion.Euler(0f, angle + 180f / Barreaux, 0f) * Vector3.forward * Rayon;
                float segment = 2f * Mathf.PI * Rayon / Barreaux + 0.004f;
                foreach (var y in new[] { 0.04f, Hauteur })
                    Bloc(PrimitiveType.Cube, "Cercle", fil, milieu + Vector3.up * y, new Vector3(segment, 0.008f, 0.008f), metal, false)
                        .transform.localRotation = Quaternion.Euler(0f, angle + 180f / Barreaux, 0f);
            }
            // L'anse : un arc au-dessus, d'un côté à l'autre.
            const int Morceaux = 9;
            for (int i = 0; i < Morceaux; i++)
            {
                float a = (i + 0.5f) / Morceaux * Mathf.PI;
                var morceau = Bloc(PrimitiveType.Cube, "Anse", fil, new Vector3(Mathf.Cos(a) * Rayon, Hauteur + Mathf.Sin(a) * Rayon * 1.1f, 0f),
                    new Vector3(0.009f, Rayon * Mathf.PI / Morceaux + 0.006f, 0.009f), metal, false);
                morceau.transform.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg);
            }

            var oeufs = new GameObject[NombreOeufsPanier];
            for (int i = 0; i < oeufs.Length; i++)
            {
                PlaceOeufPanier(i, out Vector3 place, out Quaternion rotation);
                oeufs[i] = Bloc(PrimitiveType.Sphere, "Oeuf", t, place, new Vector3(0.045f, 0.06f, 0.045f), materiauOeuf, false);
                oeufs[i].transform.localRotation = rotation;
            }
            var ouverture = Vide("Ouverture", t, Vector3.up * Hauteur);

            var prise = racine.AddComponent<BoxCollider>();
            prise.center = new Vector3(0f, Hauteur / 2f, 0f);
            prise.size = new Vector3(Rayon * 2.2f, Hauteur + 0.02f, Rayon * 2.2f);

            var panier = racine.AddComponent<Panier>();
            // En main, en bas à gauche de l'écran.
            Regler(panier, "positionEnMain", p => p.vector3Value = new Vector3(-0.25f, -0.22f, 0.6f));
            Regler(panier, "oeufsVisibles", p =>
            {
                p.arraySize = oeufs.Length;
                for (int i = 0; i < oeufs.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = oeufs[i];
            });
            Lier(panier, "ouverture", ouverture);
            Regler(panier, "rayonOuverture", p => p.floatValue = Rayon);
            Lier(panier, "prise", prise);

            // Photo pour la case d'inventaire, prise avant de cacher les œufs (un panier plein se reconnaît mieux).
            Lier(panier, "image", Photographier(racine, "Panier"));
            foreach (var oeuf in oeufs) oeuf.SetActive(false);
            return t;
        }

        // Le matériau « nom » s'il existe déjà (sa couleur n'est pas touchée), sinon créé de cette couleur.
        static Material MateriauExistant(string nom, Color couleur)
        {
            CreerDossier("Assets", "Ranch");
            CreerDossier(DossierRanch, "Genere");
            CreerDossier(DossierGenere, "Materiaux");
            var existant = AssetDatabase.LoadAssetAtPath<Material>($"{DossierMateriaux}/{nom}.mat");
            return existant ? existant : Materiau(nom, couleur);
        }
    }
}
