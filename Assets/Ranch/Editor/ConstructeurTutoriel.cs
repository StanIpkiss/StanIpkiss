using UnityEditor;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Ranch.Editeur
{
    // Le tutoriel : le ranch (ton pâturage, la parcelle de Walt derrière une barrière, la grange,
    // la source, le pick-up et sa remorque), la ville et ses trois bâtiments (magasin d'alimentation,
    // acheteur de bêtes, agence foncière), Walt, Beck et son pick-up noir, et le déroulé (Tutoriel).
    // Réutilise les briques de la scène de test et du niveau 1 (même classe, autres fichiers).
    public static partial class ConstructeurScene
    {
        const string CheminTutoriel = "Assets/Ranch/Tutoriel.unity";
        static string CleVersionTutoriel => "Ranch.VersionTutoriel." + Application.dataPath;

        static readonly Vector2 TailleParcelle = new Vector2(18f, 14f);
        // Ton pâturage, et la parcelle de Walt juste à l'est (un couloir de 2 m entre les deux barrières).
        static readonly Vector3 CentreRanchTuto = new Vector3(0f, 0f, 7f);
        static readonly Vector3 CentreParcelleWalt = new Vector3(20f, 0f, 7f);
        static readonly Vector3 PositionSourceTuto = new Vector3(6f, 0f, -7f);
        static readonly Vector3 PositionWalt = new Vector3(13.5f, 0f, -3f);
        // Beck arrive par le chemin, depuis l'est, et s'arrête dans la cour.
        static readonly Vector3 DepartBeck = new Vector3(44f, 0f, -21f);
        static readonly Vector3 ArretBeck = new Vector3(7f, 0f, -14f);

        [MenuItem("Ranch/Construire le tutoriel")]
        public static void ConstruireTutoriel()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Ranch : quitte le mode Play avant de construire le tutoriel.");
                return;
            }
            if (!ConfirmerReconstruction(CheminTutoriel)) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            CreerDossier("Assets", "Ranch");
            CreerDossier(DossierRanch, "Genere");
            CreerDossier(DossierGenere, "Materiaux");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Chargés APRÈS NewScene (voir Construire).
            var reglages = ChargerOuCreerReglages();
            var n = ChargerOuCreerNourritures();
            var m = CreerMateriaux();

            // Au départ : un taureau et une vache (pleine) dans ton pâturage ; la parcelle de Walt est à vendre.
            var carte = ConstruireCarte(m, reglages, n, "la parcelle de Walt", barriereOuverte: false,
                new[] { (false, new Vector3(-4f, 0f, 2f), Boeuf.Sexe.Taureau, false), (false, new Vector3(3f, 0f, 4f), Boeuf.Sexe.Vache, false) });
            var vache = System.Array.Find(carte.troupeau, b => new SerializedObject(b).FindProperty("sexe").enumValueIndex == (int)Boeuf.Sexe.Vache);
            var aVendre = ConstruirePanneauTexte(m, "AVendre", CentreParcelleWalt + new Vector3(-4f, 0f, -TailleParcelle.y / 2f - 1f),
                Vector3.back, "À VENDRE");

            // L'agent de l'agence foncière vend la parcelle de Walt.
            var agent = ConstruirePnj(m, "AgentFoncier", carte.positionAgent, carte.positionAgent + Vector3.right, m.carrosserie);
            EtalDuPnj(m, agent);
            var agence = RoleDuPnj<VenteParcelle>(agent);
            RoleDuPnj<HorairesOuverture>(agent);
            Lier(agence, "argent", carte.argent);
            Lier(agence, "parcelle", carte.parcelle);
            Lier(agence, "panneauAVendre", aVendre);

            // Walt près de sa parcelle ; Beck et son pick-up noir, cachés jusqu'à la fin.
            var walt = ConstruirePnj(m, "Walt", PositionWalt, PositionJoueur, m.robe);
            var pickUpBeck = InstancierPrefab("PickUpBeck", () =>
            {
                var modele = new GameObject("PickUpBeck").transform;
                ConstruireCarrosserie(m, modele, m.chapeauChien);
                return modele;
            }, DepartBeck, Quaternion.LookRotation(ArretBeck - DepartBeck), DossierVehicules);
            var arret = new GameObject("ArretBeck").transform;
            arret.position = ArretBeck;
            Vector3 cote = Vector3.Cross(Vector3.up, (ArretBeck - DepartBeck).normalized) * 2.5f;
            var beck = ConstruirePnj(m, "Beck", ArretBeck + cote, PositionJoueur, m.chapeauChien);

            var tutoriel = ConstruireInterfaceTutoriel(m, carte.canvas, reglages);
            Lier(tutoriel, "mains", Object.FindAnyObjectByType<Mains>());
            Lier(tutoriel, "argent", carte.argent);
            Lier(tutoriel, "temps", Object.FindAnyObjectByType<Temps>());
            Lier(tutoriel, "seau", Object.FindAnyObjectByType<Seau>(FindObjectsInactive.Include));
            Lier(tutoriel, "source", carte.source);
            Lier(tutoriel, "abreuvoir", carte.ranch.Abreuvoir);
            Lier(tutoriel, "ratelier", carte.ranch.Ratelier);
            Lier(tutoriel, "ranch", carte.ranch);
            Lier(tutoriel, "parcelle", carte.parcelle);
            Lier(tutoriel, "barriere", carte.barriere);
            Lier(tutoriel, "chien", Object.FindAnyObjectByType<Chien>());
            Lier(tutoriel, "grange", carte.stock);
            Lier(tutoriel, "brouette", Object.FindAnyObjectByType<Brouette>());
            Lier(tutoriel, "pickUp", carte.camionnette);
            Lier(tutoriel, "remorque", carte.remorque);
            Lier(tutoriel, "vache", vache);
            Lier(tutoriel, "modele", carte.modele);
            Lier(tutoriel, "marchandFoin", carte.marchandFoin);
            Lier(tutoriel, "tasFoin", carte.tasFoin);
            Lier(tutoriel, "acheteur", carte.acheteur.GetComponent<Acheteur>());
            Lier(tutoriel, "marche", carte.marche);
            Lier(tutoriel, "marchandBetes", carte.marchandBetes);
            Lier(tutoriel, "agence", agence);
            Lier(tutoriel, "walt", walt.transform);
            Lier(tutoriel, "pickUpBeck", pickUpBeck);
            Lier(tutoriel, "arretBeck", arret);
            Lier(tutoriel, "beck", beck);

            LierPancartes();
            DonnerHorairesAuxCommercants();
            EditorSceneManager.SaveScene(scene, CheminTutoriel);
            AssetDatabase.SaveAssets();
            EditorPrefs.SetInt(CleVersionTutoriel, VersionGenerateur);
            Debug.Log($"Ranch : tutoriel généré ({CheminTutoriel}). Appuie sur Play.");
        }

        // Le boucher, sur le trottoir est (face à la rue), entre la cour à foin et le bureau de poste.
        // (Propriété : CentreVille est dans un autre fichier, son initialisation pourrait venir après.)
        static Vector3 PositionBoucherVille => CentreVille + new Vector3(4f, 0f, -6f);

        // Ce que la carte commune met en place, pour que le tutoriel et le niveau 1 y branchent leur suite.
        class Carte
        {
            public Paturage ranch, parcelle;
            public Barriere barriere;
            public Boeuf modele;
            public Boeuf[] troupeau;
            public Grange stock;
            public Camionnette camionnette;
            public Remorque remorque;
            public Transform source, acheteur, canvas, marchandBetes;
            public Argent argent;
            public MenuMarche marche;
            public PosteDeGestion poste;
            public MarchandFoin marchandFoin;
            public Fournisseur tasFoin;
            // Où se tient l'agent de l'agence foncière (chaque scène y met le sien).
            public Vector3 positionAgent;
        }

        // La carte commune au tutoriel et au niveau 1 (qui en est la suite) : le sol et le décor, ton pâturage et
        // la parcelle voisine reliés par une barrière, la grange, la source, le pick-up et sa remorque, le joueur
        // (avec le chien), la ville et ses trois bâtiments. « troupeau » : (dans la parcelle ?, position par rapport
        // au centre du pâturage, sexe, veau ?).
        static Carte ConstruireCarte(Materiaux m, ReglagesRanch reglages, Nourritures n, string nomParcelle, bool barriereOuverte,
            (bool dansParcelle, Vector3 position, Boeuf.Sexe sexe, bool veau)[] troupeau)
        {
            var carte = new Carte();
            ConstruireEnvironnement(m, m.prairie);
            var temps = new GameObject("Temps").AddComponent<Temps>();
            Lier(temps, "reglages", reglages);
            ConstruireJourNuit(reglages, temps);

            // Ton pâturage : entrée au sud, barrière à l'est vers la parcelle voisine (ouverte vers l'ouest).
            carte.ranch = ConstruirePaturage(m, reglages, temps, n.herbe, "Paturage", CentreRanchTuto, TailleParcelle,
                sud: true, ouest: false, est: true, porteTroupeau: new Vector3(TailleParcelle.x / 2f, 0f, 0f), versInterieur: Vector3.left,
                nomAffiche: "ton pâturage");
            carte.parcelle = ConstruirePaturage(m, reglages, temps, n.herbe, "ParcelleWalt", CentreParcelleWalt, TailleParcelle,
                sud: false, ouest: true, est: false, porteTroupeau: new Vector3(-TailleParcelle.x / 2f, 0f, 0f), versInterieur: Vector3.right,
                nomAffiche: nomParcelle);
            // Chaque ouverture a sa barrière (celles des prefabs de pâturage). Pendant le tutoriel, les bêtes ne
            // s'échappent pas : toutes sont ouvertes, sauf celle que le tutoriel apprend à ouvrir (vers la parcelle).
            foreach (var paturage in new[] { carte.ranch, carte.parcelle })
                foreach (var autre in paturage.GetComponentsInChildren<Barriere>(true))
                    Regler(autre, "ouverteAuDepart", p => p.boolValue = true);
            carte.barriere = BarriereLaPlusProche(carte.ranch, CentreRanchTuto + new Vector3(TailleParcelle.x / 2f, 0f, 0f));
            if (carte.barriere) Regler(carte.barriere, "ouverteAuDepart", p => p.boolValue = barriereOuverte);
            else Debug.LogError("Ranch : les pâturages n'ont pas de barrière : lance d'abord « Ranch > Migrations > Ajouter les barrières des pâturages ».");

            carte.modele = ConstruirePrefabBoeuf(m, reglages);
            carte.troupeau = new Boeuf[troupeau.Length];
            for (int i = 0; i < troupeau.Length; i++)
            {
                var (dansParcelle, position, sexe, veau) = troupeau[i];
                var paturage = dansParcelle ? carte.parcelle : carte.ranch;
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(carte.modele.gameObject);
                instance.transform.SetPositionAndRotation(paturage.transform.position + position, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
                var bete = carte.troupeau[i] = instance.GetComponent<Boeuf>();
                Lier(bete, "paturage", paturage);
                Regler(bete, "sexe", p => p.enumValueIndex = (int)sexe);
                Regler(bete, "estNe", p => p.boolValue = veau);
            }

            carte.stock = ConstruireGrange(m, reglages, n.foinFaible, PositionGrange, out var placeStock);
            carte.camionnette = ConstruireCamionnette(m, reglages, carte.stock, placeStock, PositionCamionnette);
            carte.source = ConstruireSource(m, reglages, PositionSourceTuto);
            RendreDeplacable(carte.source.gameObject, "la source", "L'eau du ranch : remplis-y tes seaux et tes bonbonnes.");
            RendreDeplacable(carte.stock.transform.parent.gameObject, "la grange", "Le stock de foin, avec la place de la brouette et celle du pick-up.");
            ConstruireDecor(m);

            // Le joueur (et le chien) et l'acheteur de bêtes, sur la place.
            Vector3 positionAcheteur = CentreVille + new Vector3(-4f, 0f, -1.5f);
            carte.remorque = ConstruireRemorque(m, carte.camionnette);
            carte.argent = ConstruireJoueurEtVente(m, reglages, carte.remorque, PositionJoueur, avecChien: true,
                positionAcheteur, positionAcheteur + Vector3.right, out carte.acheteur, out carte.canvas);
            EtalDuPnj(m, carte.acheteur.gameObject);
            ConstruireNicheEtZoneDuChien(m);
            carte.marche = ConstruireMarchandBetes(m, reglages, carte.argent, carte.modele, carte.canvas, CentreVille + new Vector3(-4f, 0f, -4.5f), out carte.marchandBetes);
            ConstruireVilleCarte(m, reglages, n, carte.camionnette, carte.argent, carte.canvas, out carte.marchandFoin, out carte.tasFoin, out var placeTas);
            ConstruireBoucher(m, reglages, PositionBoucherVille, PositionBoucherVille + Vector3.left);
            ConstruireMaterielEau(m, reglages, carte, placeStock);
            carte.poste = ConstruireMaison(m, reglages);
            ConstruireLit(temps, carte.poste.transform.root, LitDansMaison, Quaternion.identity);
            ConstruireAffichageHeure(temps);
            ConstruireInventairePC(carte);
            carte.positionAgent = CentreVille + new Vector3(-4f, 0f, -10.5f);
            Regler(carte.camionnette, "places", p =>
            {
                p.arraySize = 2;
                p.GetArrayElementAtIndex(0).objectReferenceValue = placeStock;
                p.GetArrayElementAtIndex(1).objectReferenceValue = placeTas;
            });
            return carte;
        }

        // La niche du chien, près de la grange, et la zone du ranch (les pâturages et la cour, jusqu'au chemin) :
        // le chien n'en sort pas, il attend à sa niche quand le joueur part en ville.
        static void ConstruireNicheEtZoneDuChien(Materiaux m)
        {
            var niche = InstancierPrefab("Niche", () => ConstruireModeleNiche(m), new Vector3(-5.5f, 0f, -4f), Quaternion.LookRotation(Vector3.back), DossierAnimaux);
            RendreDeplacable(niche.gameObject, "la niche", "La niche du chien, et sa zone autour.");
            var chien = Object.FindAnyObjectByType<Chien>();
            Lier(chien, "niche", niche.Find("Attente"));
            // Deux rectangles : les pâturages et la source au nord ; la cour, la grange et le chemin devant le ranch.
            var zones = new[]
            {
                new Bounds(new Vector3(4f, 0f, 3f), new Vector3(54f, 10f, 30f)),
                new Bounds(new Vector3(-3.5f, 0f, -19f), new Vector3(39f, 10f, 14f)),
            };
            Regler(chien, "zonesRanch", p =>
            {
                p.arraySize = zones.Length;
                for (int i = 0; i < zones.Length; i++) p.GetArrayElementAtIndex(i).boundsValue = zones[i];
            });
        }

        // La niche (prefab Niche) : une caisse, un toit, une entrée, et devant la place où le chien attend.
        static Transform ConstruireModeleNiche(Materiaux m)
        {
            var niche = new GameObject("Niche").transform;
            Bloc(PrimitiveType.Cube, "Caisse", niche, new Vector3(0f, 0.45f, 0f), new Vector3(1f, 0.9f, 1.2f), m.boisRatelier);
            Bloc(PrimitiveType.Cube, "Toit", niche, new Vector3(0f, 0.95f, 0f), new Vector3(1.2f, 0.12f, 1.4f), m.toitGrange, false);
            Bloc(PrimitiveType.Cube, "Entree", niche, new Vector3(0f, 0.3f, 0.61f), new Vector3(0.45f, 0.5f, 0.02f), m.chapeauChien, false);
            Vide("Attente", niche, new Vector3(0f, 0f, 1.4f));
            return niche;
        }

        // La petite maison du ranch (prefab MaisonRanch), à l'ouest de ton pâturage, la porte vers le sud (la cour).
        // Son PC organise la propriété de la scène : branchée sur l'instance.
        static PosteDeGestion ConstruireMaison(Materiaux m, ReglagesRanch reglages)
        {
            var maison = InstancierPrefab("MaisonRanch", () => ConstruireModeleMaison(m, reglages), new Vector3(-18f, 0f, 5f), Quaternion.LookRotation(Vector3.back), DossierFerme);
            RendreDeplacable(maison.gameObject, "la maison", "Ta maison, avec le PC pour organiser le ranch.");
            var poste = maison.GetComponentInChildren<PosteDeGestion>();
            Lier(poste, "zone", ConstruireZoneRanch(m));
            return poste;
        }

        // Une pièce, une porte côté cour, une fenêtre, et dedans un bureau avec le PC (vue du ciel pour
        // gérer le ranch) et une chaise.
        static Transform ConstruireModeleMaison(Materiaux m, ReglagesRanch reglages)
        {
            const float largeur = 6f, profondeur = 5f, hauteur = 2.8f, mur = 0.15f, porte = 1.2f;
            var maison = new GameObject("MaisonRanch").transform;
            float x = largeur / 2f, z = profondeur / 2f;
            // Murs : le fond, les côtés, et la façade en deux morceaux de part et d'autre de la porte.
            Bloc(PrimitiveType.Cube, "MurFond", maison, new Vector3(0f, hauteur / 2f, -z), new Vector3(largeur, hauteur, mur), m.boisRatelier);
            Bloc(PrimitiveType.Cube, "MurGauche", maison, new Vector3(-x, hauteur / 2f, 0f), new Vector3(mur, hauteur, profondeur), m.boisRatelier);
            Bloc(PrimitiveType.Cube, "MurDroit", maison, new Vector3(x, hauteur / 2f, 0f), new Vector3(mur, hauteur, profondeur), m.boisRatelier);
            float cote = (largeur - porte) / 2f;
            Bloc(PrimitiveType.Cube, "Facade", maison, new Vector3(-x + cote / 2f, hauteur / 2f, z), new Vector3(cote, hauteur, mur), m.boisRatelier);
            Bloc(PrimitiveType.Cube, "Facade", maison, new Vector3(x - cote / 2f, hauteur / 2f, z), new Vector3(cote, hauteur, mur), m.boisRatelier);
            Bloc(PrimitiveType.Cube, "Linteau", maison, new Vector3(0f, hauteur - 0.3f, z), new Vector3(porte, 0.6f, mur), m.boisRatelier);
            Bloc(PrimitiveType.Cube, "Fenetre", maison, new Vector3(-x + cote / 2f, 1.5f, z + 0.08f), new Vector3(1f, 0.8f, 0.04f), m.vitre, false);
            Bloc(PrimitiveType.Cube, "Toit", maison, new Vector3(0f, hauteur + 0.1f, 0f), new Vector3(largeur + 0.6f, 0.2f, profondeur + 0.6f), m.toitGrange);
            Bloc(PrimitiveType.Cube, "Plancher", maison, new Vector3(0f, 0.02f, 0f), new Vector3(largeur - mur, 0.04f, profondeur - mur), m.boisSombre, false);
            // Une lampe : sous le toit, sans elle, on n'y voit rien.
            var lampe = new GameObject("Lampe").AddComponent<Light>();
            lampe.transform.SetParent(maison, false);
            lampe.transform.localPosition = new Vector3(0f, hauteur - 0.4f, 0f);
            lampe.type = LightType.Point;
            lampe.color = new Color(1f, 0.9f, 0.75f);
            lampe.intensity = 2f;
            lampe.range = 7f;

            // Le bureau contre le mur du fond, le PC dessus, la chaise devant.
            var bureau = Vide("Bureau", maison, new Vector3(1f, 0f, -z + 0.7f));
            Bloc(PrimitiveType.Cube, "Plateau", bureau, new Vector3(0f, 0.75f, 0f), new Vector3(1.6f, 0.06f, 0.8f), m.boisSombre);
            foreach (var (px, pz) in new[] { (-0.72f, -0.32f), (0.72f, -0.32f), (-0.72f, 0.32f), (0.72f, 0.32f) })
                Bloc(PrimitiveType.Cube, "Pied", bureau, new Vector3(px, 0.37f, pz), new Vector3(0.06f, 0.74f, 0.06f), m.boisSombre);
            var pc = Vide("PC", bureau, new Vector3(0f, 0.78f, -0.1f));
            Bloc(PrimitiveType.Cube, "Ecran", pc, new Vector3(0f, 0.3f, 0f), new Vector3(0.6f, 0.4f, 0.05f), m.chapeauChien);
            Bloc(PrimitiveType.Cube, "Dalle", pc, new Vector3(0f, 0.3f, 0.03f), new Vector3(0.54f, 0.34f, 0.01f), m.boisPeint, false);
            Bloc(PrimitiveType.Cube, "Pied", pc, new Vector3(0f, 0.05f, 0f), new Vector3(0.1f, 0.1f, 0.1f), m.chapeauChien);
            Bloc(PrimitiveType.Cube, "Clavier", pc, new Vector3(0f, 0.01f, 0.25f), new Vector3(0.45f, 0.02f, 0.15f), m.chapeauChien);
            var chaise = Vide("Chaise", maison, new Vector3(1f, 0f, -z + 1.6f));
            Bloc(PrimitiveType.Cube, "Assise", chaise, new Vector3(0f, 0.45f, 0f), new Vector3(0.5f, 0.06f, 0.5f), m.boisRatelier);
            Bloc(PrimitiveType.Cube, "Dossier", chaise, new Vector3(0f, 0.75f, 0.22f), new Vector3(0.5f, 0.6f, 0.06f), m.boisRatelier);

            // Le PC : vue du ciel au-dessus de la propriété, avec le contour des éléments qu'on déplace.
            var poste = pc.gameObject.AddComponent<PosteDeGestion>();
            Lier(poste, "reglages", reglages);
            var objetContour = new GameObject("Contour");
            objetContour.transform.SetParent(pc, false);
            var contour = objetContour.AddComponent<LineRenderer>();
            contour.sharedMaterial = Materiau("Contour", Color.white, nonEclaire: true);
            contour.useWorldSpace = true;
            contour.widthMultiplier = 0.35f;
            contour.shadowCastingMode = ShadowCastingMode.Off;
            Lier(poste, "contour", contour);
            return maison;
        }

        // Le panneau en vue du ciel (à gauche) : le stock, en lignes (image, nom, description) qui défilent,
        // et en bas la zone « Ranger dans le stock ». La propriété (modèles de terrain) est branchée par les
        // scènes qui vendent des terrains.
        static void ConstruireInventairePC(Carte carte)
        {
            var panneau = FabriqueUI.Panneau(carte.canvas, "InventairePC", new Color(0.1f, 0.08f, 0.06f, 0.92f));
            panneau.raycastTarget = true;
            FabriqueUI.Placer(panneau.rectTransform, new Vector2(0f, 0.5f), new Vector2(30f, 0f), new Vector2(440f, 660f));
            var titre = FabriqueUI.Texte(panneau.transform, "Titre", "", 24, TextAnchor.MiddleCenter, Color.white);
            titre.fontStyle = FontStyles.Bold;
            FabriqueUI.Placer(titre.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -12f), new Vector2(410f, 40f));

            // La liste qui défile (molette), entre le titre et la zone « Ranger dans le stock ».
            var vue = FabriqueUI.Rect("Vue", panneau.transform);
            FabriqueUI.Etirer(vue, 10f);
            vue.offsetMax = new Vector2(-10f, -58f);
            vue.offsetMin = new Vector2(10f, 100f);
            vue.gameObject.AddComponent<RectMask2D>();
            vue.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.01f);
            var contenu = FabriqueUI.Rect("Contenu", vue);
            contenu.anchorMin = new Vector2(0f, 1f);
            contenu.anchorMax = Vector2.one;
            contenu.pivot = new Vector2(0.5f, 1f);
            contenu.sizeDelta = Vector2.zero;
            var pile = contenu.gameObject.AddComponent<VerticalLayoutGroup>();
            pile.spacing = 4f;
            pile.childControlWidth = pile.childControlHeight = true;
            pile.childForceExpandWidth = true;
            pile.childForceExpandHeight = false;
            contenu.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var defile = vue.gameObject.AddComponent<ScrollRect>();
            defile.viewport = vue;
            defile.content = contenu;
            defile.horizontal = false;
            defile.movementType = ScrollRect.MovementType.Clamped;
            defile.scrollSensitivity = 30f;

            // Stock vide : une phrase en haut de la liste.
            var vide = FabriqueUI.Texte(vue, "Vide", "Ce que tu achètes à l'agence foncière arrive ici.", 17, TextAnchor.UpperCenter,
                new Color(1f, 1f, 1f, 0.6f));
            FabriqueUI.Placer(vide.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(380f, 60f));

            // Le modèle de ligne : image, nom (une ligne), description (deux lignes).
            var ligne = FabriqueUI.Bouton(contenu, "Element", "", 18, new Color(0.24f, 0.2f, 0.15f));
            Object.DestroyImmediate(ligne.transform.Find("Libelle").gameObject);
            ligne.gameObject.AddComponent<LayoutElement>().preferredHeight = 84f;
            var icone = FabriqueUI.Panneau(ligne.transform, "Image", Color.white);
            icone.preserveAspect = true;
            FabriqueUI.Placer(icone.rectTransform, new Vector2(0f, 0.5f), new Vector2(6f, 0f), new Vector2(72f, 72f));
            var nom = FabriqueUI.Texte(ligne.transform, "Nom", "", 19, TextAnchor.UpperLeft, Color.white);
            nom.fontStyle = FontStyles.Bold;
            FabriqueUI.Placer(nom.rectTransform, new Vector2(0f, 1f), new Vector2(90f, -6f), new Vector2(320f, 26f));
            nom.textWrappingMode = TextWrappingModes.NoWrap;
            nom.overflowMode = TextOverflowModes.Ellipsis;
            var description = FabriqueUI.Texte(ligne.transform, "Description", "", 15, TextAnchor.UpperLeft, new Color(1f, 1f, 1f, 0.8f));
            FabriqueUI.Placer(description.rectTransform, new Vector2(0f, 1f), new Vector2(90f, -34f), new Vector2(320f, 44f));
            description.overflowMode = TextOverflowModes.Ellipsis;

            // La zone « Ranger dans le stock », toujours en bas : active quand on tient un élément posé.
            var ranger = FabriqueUI.Bouton(panneau.transform, "Ranger", "", 18, new Color(0.22f, 0.38f, 0.55f));
            Object.DestroyImmediate(ranger.transform.Find("Libelle").gameObject);
            FabriqueUI.Placer((RectTransform)ranger.transform, new Vector2(0.5f, 0f), new Vector2(0f, 10f), new Vector2(420f, 80f));
            var titreRanger = FabriqueUI.Texte(ranger.transform, "Titre", "", 20, TextAnchor.MiddleCenter, Color.white);
            titreRanger.fontStyle = FontStyles.Bold;
            FabriqueUI.Placer(titreRanger.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -8f), new Vector2(400f, 30f));
            var detailRanger = FabriqueUI.Texte(ranger.transform, "Detail", "", 15, TextAnchor.UpperCenter, new Color(1f, 1f, 1f, 0.8f));
            FabriqueUI.Placer(detailRanger.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(400f, 34f));
            detailRanger.overflowMode = TextOverflowModes.Ellipsis;
            // Le nom de l'élément survolé, qui suit la souris.
            var etiquette = FabriqueUI.Texte(carte.canvas, "EtiquetteSurvol", "", 24, TextAnchor.UpperLeft, Color.white);
            etiquette.rectTransform.pivot = new Vector2(0f, 1f);
            etiquette.rectTransform.sizeDelta = new Vector2(400f, 34f);
            etiquette.textWrappingMode = TextWrappingModes.NoWrap;
            etiquette.fontStyle = FontStyles.Bold;
            FabriqueUI.Contourer(etiquette, new Color(0f, 0f, 0f, 0.9f));
            Lier(carte.poste, "etiquette", etiquette);
            Lier(carte.poste, "panneauInventaire", panneau.gameObject);
            Lier(carte.poste, "titreInventaire", titre);
            Lier(carte.poste, "listeElements", contenu);
            Lier(carte.poste, "modeleLigne", ligne);
            Lier(carte.poste, "texteVide", vide);
            Lier(carte.poste, "boutonRanger", ranger);
            Lier(carte.poste, "titreRanger", titreRanger);
            Lier(carte.poste, "detailRanger", detailRanger);
        }

        // La propriété du joueur : les pâturages, la maison, la grange, la source et l'emplacement libre au nord,
        // jusqu'au chemin (la ville reste dehors). Des piquets à tête rouge en marquent la limite, tous les 6 m.
        static readonly Vector3 CentreZoneRanch = new Vector3(4f, 0f, 8f);
        static readonly Vector2 TailleZoneRanch = new Vector2(56f, 54f);

        static ZoneRanch ConstruireZoneRanch(Materiaux m)
        {
            var racine = new GameObject("ZoneRanch");
            racine.transform.position = CentreZoneRanch;
            var t = racine.transform;
            float x = TailleZoneRanch.x / 2f, z = TailleZoneRanch.y / 2f;
            var coins = new[] { new Vector3(-x, 0f, -z), new Vector3(x, 0f, -z), new Vector3(x, 0f, z), new Vector3(-x, 0f, z) };
            for (int c = 0; c < 4; c++)
            {
                Vector3 a = coins[c], b = coins[(c + 1) % 4];
                int nombre = Mathf.Max(1, Mathf.RoundToInt(Vector3.Distance(a, b) / 6f));
                for (int i = 0; i < nombre; i++)
                {
                    var piquet = Vide("Piquet", t, Vector3.Lerp(a, b, i / (float)nombre));
                    Bloc(PrimitiveType.Cube, "Bois", piquet, new Vector3(0f, 0.4f, 0f), new Vector3(0.08f, 0.8f, 0.08f), m.boisRatelier, false);
                    Bloc(PrimitiveType.Cube, "Tete", piquet, new Vector3(0f, 0.85f, 0f), new Vector3(0.12f, 0.1f, 0.12f), m.toile, false);
                }
            }
            var objetTrace = new GameObject("Limite");
            objetTrace.transform.SetParent(t, false);
            var trace = objetTrace.AddComponent<LineRenderer>();
            trace.sharedMaterial = Materiau("Marqueur", new Color(1f, 0.85f, 0.1f), nonEclaire: true);
            trace.useWorldSpace = true;
            trace.widthMultiplier = 0.5f;
            trace.shadowCastingMode = ShadowCastingMode.Off;
            var zone = racine.AddComponent<ZoneRanch>();
            Regler(zone, "taille", p => p.vector2Value = TailleZoneRanch);
            Lier(zone, "trace", trace);
            return zone;
        }

        // Le vendeur de matériel, devant le General Store, et les véhicules qu'il vend (voiture citerne, quad) :
        // garés juste à côté du magasin (au nord, face à la rue), cachés jusqu'à l'achat : on les voit en sortant du menu.
        static void ConstruireMaterielEau(Materiaux m, ReglagesRanch reglages, Carte carte, Transform placeStock)
        {
            // La voiture citerne (prefab VoitureCiterne), cachée jusqu'à l'achat.
            var voiture = InstancierPrefab("VoitureCiterne", () => ConstruireModeleVoitureCiterne(m, reglages),
                CentreVille + new Vector3(7f, 0f, 16.5f), Quaternion.LookRotation(Vector3.left), DossierVehicules).GetComponent<VoitureCiterne>();
            voiture.gameObject.SetActive(false);

            // Le quad et sa remorque à foin (prefab Quad), caché jusqu'à l'achat, à côté de la voiture citerne.
            var quad = InstancierPrefab("Quad", () => ConstruireModeleQuad(m, reglages),
                CentreVille + new Vector3(7f, 0f, 20f), Quaternion.LookRotation(Vector3.left), DossierVehicules).GetComponent<Quad>();
            quad.gameObject.SetActive(false);

            // Le vendeur, sous l'auvent du General Store, tourné vers la rue (ouest).
            var menu = new GameObject("MenuMateriel").AddComponent<MenuMateriel>();
            Lier(menu, "reglages", reglages);
            Lier(menu, "argent", carte.argent);
            Lier(menu, "voitureCiterne", voiture.gameObject);
            Lier(menu, "quad", quad.gameObject);

            ConstruireMagasin(carte.canvas, menu, "MenuMateriel");
            ConstruireImagesMateriel(menu, voiture.gameObject, quad.gameObject, carte.ranch);
            Vector3 position = CentreVille + new Vector3(4f, 0f, 10f);
            var pnj = ConstruirePnj(m, "VendeurMateriel", position, position + Vector3.left, m.boisPeint);
            EtalDuPnj(m, pnj);
            var vendeur = RoleDuPnj<VendeurMenu>(pnj, v => Regler(v, "invite", p => p.stringValue = "Acheter du matériel (eau, foin)"));
            RoleDuPnj<HorairesOuverture>(pnj);
            Lier(vendeur, "menu", menu);
        }

        // La voiture citerne : châssis, cabine et roues, une cuve couchée derrière la cabine, le tuyau
        // sur son support et la pompe (boutons Marche / Arrêt).
        static Transform ConstruireModeleVoitureCiterne(Materiaux m, ReglagesRanch reglages)
        {
            var t = new GameObject("VoitureCiterne").transform;
            ConstruireCarrosserie(m, t, m.carrosserie);
            var voiture = AjouterConduite<VoitureCiterne>(t, reglages, "la voiture citerne");
            var cuve = Vide("Cuve", t, new Vector3(0f, 1.75f, -0.95f));
            cuve.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Bloc(PrimitiveType.Cylinder, "Reservoir", cuve, Vector3.zero, new Vector3(1.7f, 1.3f, 1.7f), m.cloture);
            var citerne = cuve.gameObject.AddComponent<Citerne>();
            Lier(citerne, "reglages", reglages);
            Lier(citerne, "voiture", voiture);
            var son = cuve.gameObject.AddComponent<AudioSource>();
            son.playOnAwake = false;
            son.spatialBlend = 1f;
            son.rolloffMode = AudioRolloffMode.Linear;
            son.minDistance = 2f;
            son.maxDistance = 25f;
            son.volume = 0.5f;
            Lier(citerne, "sonPompe", son);

            // La jauge, sur la face arrière de la cuve : une fente sombre où l'eau bleue monte avec le niveau,
            // et des repères blancs au quart, à la moitié et aux trois quarts.
            const float basJauge = 1.45f, hauteurJauge = 0.6f, arriere = -2.27f;
            Bloc(PrimitiveType.Cube, "FenteJauge", t, new Vector3(0f, basJauge + hauteurJauge / 2f, arriere),
                new Vector3(0.11f, hauteurJauge + 0.04f, 0.03f), m.chapeauChien, false);
            var jauge = Vide("JaugeCuve", t, new Vector3(0f, basJauge, arriere - 0.02f));
            Bloc(PrimitiveType.Cube, "EauJauge", jauge, new Vector3(0f, hauteurJauge / 2f, 0f), new Vector3(0.07f, hauteurJauge, 0.02f), m.eau, false);
            foreach (float part in new[] { 0.25f, 0.5f, 0.75f })
                Bloc(PrimitiveType.Cube, "Repere", t, new Vector3(0.075f, basJauge + hauteurJauge * part, arriere - 0.02f),
                    new Vector3(0.035f, 0.012f, 0.02f), m.cloture, false);
            Lier(citerne, "jauge", jauge);

            // Le tuyau, enroulé sur son support au flanc gauche, derrière la cabine.
            var gaine = Materiau("Tuyau", new Color(0.12f, 0.28f, 0.14f));
            var support = Vide("SupportTuyau", t, new Vector3(-1.2f, 1.15f, -1.6f));
            Bloc(PrimitiveType.Cube, "Equerre", t, new Vector3(-1.04f, 1.15f, -1.6f), new Vector3(0.08f, 0.5f, 0.5f), m.metal, false);
            foreach (float x in new[] { -1.12f, -1.2f, -1.28f })
                Bloc(PrimitiveType.Cylinder, "Enroulement", t, new Vector3(x, 1.15f, -1.6f), new Vector3(0.55f, 0.035f, 0.55f), gaine, false)
                    .transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            var priseSupport = support.gameObject.AddComponent<BoxCollider>();
            priseSupport.size = new Vector3(0.4f, 0.7f, 0.7f);

            // Son embout : on l'attrape par là quand le tuyau est posé ou dans la source.
            var bout = Vide("BoutTuyau", t, support.localPosition);
            Bloc(PrimitiveType.Cylinder, "Embout", bout, Vector3.zero, new Vector3(0.09f, 0.15f, 0.09f), m.metal, false)
                .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var priseBout = bout.gameObject.AddComponent<BoxCollider>();
            priseBout.size = new Vector3(0.3f, 0.3f, 0.45f);

            var objetTuyau = new GameObject("Tuyau");
            objetTuyau.transform.SetParent(t, false);
            var ligne = objetTuyau.AddComponent<LineRenderer>();
            ligne.sharedMaterial = Materiau("TuyauLigne", new Color(0.12f, 0.28f, 0.14f), nonEclaire: true);
            ligne.useWorldSpace = true;
            ligne.widthMultiplier = 0.07f;
            ligne.numCornerVertices = 2;
            ligne.shadowCastingMode = ShadowCastingMode.Off;
            ligne.positionCount = 0;
            var tuyau = objetTuyau.AddComponent<TuyauCiterne>();
            Lier(tuyau, "citerne", citerne);
            Lier(tuyau, "support", support);
            Lier(tuyau, "bout", bout);
            Lier(tuyau, "ligne", ligne);
            Lier(citerne, "tuyau", tuyau);
            Lier(voiture, "tuyau", tuyau);
            foreach (var (objet, estSupport) in new[] { (support.gameObject, true), (bout.gameObject, false) })
            {
                var poignee = objet.AddComponent<PoigneeTuyau>();
                Lier(poignee, "tuyau", tuyau);
                Regler(poignee, "support", p => p.boolValue = estSupport);
            }

            // La pompe : un pupitre au flanc droit, bouton MARCHE (vert) et ARRÊT (rouge), étiquetés.
            Bloc(PrimitiveType.Cube, "Pupitre", t, new Vector3(1.03f, 1.25f, -0.6f), new Vector3(0.06f, 0.45f, 0.6f), m.metal, false);
            foreach (var (nom, z, marche, couleur) in new[]
            {
                ("BoutonMarche", -0.75f, true, new Color(0.2f, 1f, 0.3f)),
                ("BoutonArret", -0.45f, false, new Color(1f, 0.2f, 0.15f)),
            })
            {
                var bouton = Bloc(PrimitiveType.Cube, nom, t, new Vector3(1.08f, 1.2f, z), new Vector3(0.06f, 0.14f, 0.14f), m.metal);
                var composant = bouton.AddComponent<BoutonPompe>();
                Lier(composant, "citerne", citerne);
                Regler(composant, "marche", p => p.boolValue = marche);
                Regler(composant, "couleurAllume", p => p.colorValue = couleur);
                Regler(composant, "couleurEteint", p => p.colorValue = couleur * 0.3f);
                var plaque = Vide("Plaque" + nom, t, new Vector3(1.07f, 1.38f, z));
                plaque.localRotation = Quaternion.Euler(0f, 90f, 0f);
                Ecrire(plaque, marche ? "MARCHE" : "ARRÊT", new Vector2(0.3f, 0.08f), 0.06f, Color.white);
            }
            return t;
        }

        // Le quad et sa remorque à foin : châssis et roues sans cabine, une selle, un guidon,
        // et une petite remorque derrière.
        static Transform ConstruireModeleQuad(Materiaux m, ReglagesRanch reglages)
        {
            var t = new GameObject("Quad").transform;
            ConstruireCarrosserie(m, t, m.carrosserie, avecCabine: false);
            var quad = AjouterConduite<Quad>(t, reglages, "le quad");
            Bloc(PrimitiveType.Cube, "Selle", t, new Vector3(0f, 1.25f, 0.3f), new Vector3(0.6f, 0.25f, 1.2f), m.chapeauChien, false);
            Bloc(PrimitiveType.Cube, "Guidon", t, new Vector3(0f, 1.6f, 1.2f), new Vector3(1.2f, 0.08f, 0.08f), m.metal, false);
            var remorque = Vide("RemorqueFoin", t, new Vector3(0f, 0f, -1.2f));
            Bloc(PrimitiveType.Cube, "Plateau", remorque, new Vector3(0f, 1.15f, 0f), new Vector3(1.9f, 0.08f, 1.8f), m.boisSombre);
            foreach (float x in new[] { -0.93f, 0.93f })
                Bloc(PrimitiveType.Cube, "Ridelle", remorque, new Vector3(x, 1.45f, 0f), new Vector3(0.06f, 0.5f, 1.8f), m.boisRatelier, false);
            Bloc(PrimitiveType.Cube, "Ridelle", remorque, new Vector3(0f, 1.45f, -0.9f), new Vector3(1.9f, 0.5f, 0.06f), m.boisRatelier, false);
            var niveau = Vide("NiveauFoin", remorque, new Vector3(0f, 1.19f, 0f));
            Bloc(PrimitiveType.Cube, "Foin", niveau, new Vector3(0f, 0.25f, 0f), new Vector3(1.8f, 0.5f, 1.7f), m.foin, false);
            var quadFoin = remorque.gameObject.AddComponent<QuadFoin>();
            Lier(quadFoin, "reglages", reglages);
            Lier(quadFoin, "quad", quad);
            Lier(quadFoin, "niveauFoin", niveau);
            return t;
        }

        // Cedar Gulch, petite ville du Montana (fictive), le long de la rue principale (X local = 0) :
        // trottoirs en planches, bâtiments à fausse façade typiques de l'Ouest. Les trois utiles, avec leur PNJ :
        // l'acheteur de bêtes (l'acheteur et le marchand de bêtes devant, l'enclos à bétail derrière),
        // l'agence foncière (son agent est posé par chaque scène) et le magasin d'alimentation (la cour
        // à foin devant : le tas payant, sa planche et le marchand). Le reste est du décor.
        static void ConstruireVilleCarte(Materiaux m, ReglagesRanch reglages, Nourritures n, Camionnette camionnette, Argent argent, Transform canvas,
            out MarchandFoin marchand, out Fournisseur tas, out Transform placeTas)
        {
            var ville = new GameObject("Ville").transform;
            ville.position = CentreVille;
            Bloc(PrimitiveType.Cube, "TrottoirOuest", ville, new Vector3(-3.75f, 0.03f, -3f), new Vector3(2.5f, 0.06f, 20f), m.boisRatelier, false);
            Bloc(PrimitiveType.Cube, "TrottoirEst", ville, new Vector3(3.75f, 0.03f, 3f), new Vector3(2.5f, 0.06f, 20f), m.boisRatelier, false);

            // À l'ouest de la rue (façades vers l'est).
            ConstruireBatiment(m, ville, "Saloon", new Vector3(-7.5f, 0f, 4f), Vector3.right, 6f, 3.6f, m.murGrange, "SALOON", porche: true);
            ConstruireBatiment(m, ville, "AcheteurBetes", new Vector3(-7.5f, 0f, -3f), Vector3.right, 6f, 3.2f, m.boisGris, "ABATTOIR", porche: false);
            ConstruireBatiment(m, ville, "AgenceFonciere", new Vector3(-7.5f, 0f, -10.5f), Vector3.right, 6f, 3.2f, m.murMaison, "AGENCE FONCIÈRE", porche: false);
            ConstruireEnclos(m, ville, new Vector3(-15f, 0f, -3f), new Vector2(8f, 10f));
            ConstruireChateauDEau(m, ville, new Vector3(-16f, 0f, -12f));

            // À l'est (façades vers l'ouest), en laissant libre l'entrée de la cour à foin (Z local -3 à -1).
            ConstruireBatiment(m, ville, "GeneralStore", new Vector3(7.5f, 0f, 10f), Vector3.left, 6f, 3.4f, m.boisPeint, "GENERAL STORE", porche: true);
            ConstruireBatiment(m, ville, "Diner", new Vector3(7.5f, 0f, 3.5f), Vector3.left, 6f, 3f, m.murMaison, "DINER", porche: true);
            ConstruireBatiment(m, ville, "PostOffice", new Vector3(7.5f, 0f, -11f), Vector3.left, 6f, 3f, m.boisGris, "POST OFFICE", porche: true);
            ConstruireBatiment(m, ville, "MagasinAlimentation", new Vector3(16.5f, 0f, -4f), Vector3.left, 8f, 4.2f, m.murGrange, "MAGASIN D'ALIMENTATION", porche: false);
            ConstruireEglise(m, ville, new Vector3(19f, 0f, 10f));
            ConstruireSilo(m, ville, new Vector3(21f, 0f, 2f));

            // Le panneau d'entrée, au bord du chemin qui arrive du ranch.
            PlacerDansVille("PanneauVille", () => ConstruireModelePanneauVille(m), ville, new Vector3(-14f, 0f, 15f), Vector3.left);

            // La cour à foin du magasin d'alimentation : le tas payant (la camionnette entre sur la planche
            // en roulant vers l'est) et le marchand, hors du cadrage du mini-jeu (caméra côté rue).
            tas = ConstruireTas(m, reglages, ville, new Vector3(7f, 0f, -5f), n.foinFaible, m.foinFaible, camionnette, out placeTas);
            Regler(tas, "payant", p => p.boolValue = true);
            Vector3 positionMarchand = ville.TransformPoint(new Vector3(11f, 0f, -5.5f));
            var pnj = ConstruirePnj(m, "MarchandFoin", positionMarchand, positionMarchand + Vector3.left, m.boisRatelier);
            EtalDuPnj(m, pnj);
            var image = PhotographierFoin(m, m.foinFaible);
            marchand = RoleDuPnj<MarchandFoin>(pnj, f =>
            {
                Lier(f, "reglages", reglages);
                Lier(f, "image", image);
            });
            RoleDuPnj<HorairesOuverture>(pnj);
            Lier(marchand, "argent", argent);
            Lier(marchand, "tas", tas);
            ConstruireMagasin(canvas, marchand, "MenuFoin");
            var vendeur = RoleDuPnj<VendeurMenu>(pnj, v => Regler(v, "invite", p => p.stringValue = "Acheter du foin"));
            Lier(vendeur, "menu", marchand);
        }

        const string DossierVille = "Ville";

        // Un élément de la ville (prefab de Prefabs/Ville, créé une seule fois), posé dans la ville, tourné vers « face ».
        static Transform PlacerDansVille(string nomPrefab, System.Func<Transform> construire, Transform ville, Vector3 position, Vector3 face)
        {
            var t = InstancierPrefab(nomPrefab, construire, Vector3.zero, Quaternion.identity, DossierVille);
            t.SetParent(ville, false);
            t.localPosition = position;
            t.localRotation = Quaternion.LookRotation(face);
            return t;
        }

        // Le panneau d'entrée de Cedar Gulch : deux poteaux et une planche peinte.
        static Transform ConstruireModelePanneauVille(Materiaux m)
        {
            var entree = new GameObject("PanneauVille").transform;
            foreach (float x in new[] { -1.8f, 1.8f })
                Bloc(PrimitiveType.Cube, "Poteau", entree, new Vector3(x, 1f, 0f), new Vector3(0.15f, 2f, 0.15f), m.boisSombre);
            var planche = Vide("Planche", entree, new Vector3(0f, 1.75f, 0.1f));
            Bloc(PrimitiveType.Cube, "Bois", planche, new Vector3(0f, 0f, -0.045f), new Vector3(4.2f, 1.1f, 0.08f), m.boisPeint, false);
            Ecrire(Vide("Nom", planche, new Vector3(0f, 0.18f, 0f)), "CEDAR GULCH", new Vector2(4f, 0.5f), 0.42f, Color.white);
            Ecrire(Vide("Sous-titre", planche, new Vector3(0f, -0.3f, 0f)), "Montana · 312 habitants", new Vector2(4f, 0.35f), 0.2f, Color.white);
            return entree;
        }

        // Un bâtiment de l'Ouest (prefab Batiment + nom), posé dans la ville, sa façade vers la rue.
        static Transform ConstruireBatiment(Materiaux m, Transform ville, string nom, Vector3 position, Vector3 versRue,
            float largeur, float hauteur, Material murs, string enseigne, bool porche) =>
            PlacerDansVille("Batiment" + nom, () => ConstruireModeleBatiment(m, nom, largeur, hauteur, murs, enseigne, porche), ville, position, versRue);

        // Murs, toit plat, fausse façade plus haute que le toit (avec l'enseigne), porte, deux fenêtres ;
        // si « porche », un auvent sur poteaux au-dessus du trottoir. La façade vers +Z.
        static Transform ConstruireModeleBatiment(Materiaux m, string nom, float largeur, float hauteur, Material murs, string enseigne, bool porche)
        {
            const float profondeur = 5f;
            var batiment = new GameObject(nom).transform;
            float avant = profondeur / 2f;
            Bloc(PrimitiveType.Cube, "Murs", batiment, new Vector3(0f, hauteur / 2f, 0f), new Vector3(largeur, hauteur, profondeur), murs);
            Bloc(PrimitiveType.Cube, "Toit", batiment, new Vector3(0f, hauteur + 0.1f, -0.1f), new Vector3(largeur + 0.3f, 0.2f, profondeur + 0.2f), m.toitGrange, false);
            Bloc(PrimitiveType.Cube, "FausseFacade", batiment, new Vector3(0f, hauteur + 0.7f, avant), new Vector3(largeur, 1.4f, 0.12f), murs, false);
            Bloc(PrimitiveType.Cube, "Corniche", batiment, new Vector3(0f, hauteur + 1.45f, avant), new Vector3(largeur + 0.2f, 0.12f, 0.25f), m.boisSombre, false);
            Bloc(PrimitiveType.Cube, "Porte", batiment, new Vector3(0f, 1f, avant + 0.02f), new Vector3(1.1f, 2f, 0.06f), m.boisSombre, false);
            foreach (float x in new[] { -largeur * 0.3f, largeur * 0.3f })
                Bloc(PrimitiveType.Cube, "Fenetre", batiment, new Vector3(x, 1.5f, avant + 0.02f), new Vector3(1f, 1f, 0.05f), m.vitre, false);
            if (porche)
            {
                Bloc(PrimitiveType.Cube, "Auvent", batiment, new Vector3(0f, 2.6f, avant + 1f), new Vector3(largeur, 0.08f, 2f), m.boisRatelier, false);
                foreach (float x in new[] { -largeur / 2f + 0.2f, largeur / 2f - 0.2f })
                    Bloc(PrimitiveType.Cube, "Poteau", batiment, new Vector3(x, 1.3f, avant + 1.8f), new Vector3(0.12f, 2.6f, 0.12f), m.boisSombre);
            }
            var panneau = Vide("Enseigne", batiment, new Vector3(0f, hauteur + 0.6f, avant + 0.07f));
            Bloc(PrimitiveType.Cube, "Planche", panneau, new Vector3(0f, 0f, -0.03f), new Vector3(largeur - 0.6f, 0.7f, 0.05f), m.boisSombre, false);
            Ecrire(panneau, enseigne, new Vector2(largeur - 0.8f, 0.6f), 0.34f, new Color(0.95f, 0.9f, 0.75f));
            return batiment;
        }

        // L'enclos à bétail de l'acheteur : une clôture en bois autour d'une aire de terre.
        static void ConstruireEnclos(Materiaux m, Transform ville, Vector3 centre, Vector2 taille) =>
            PlacerDansVille("Enclos", () => ConstruireModeleEnclos(m, taille), ville, centre, Vector3.forward);

        static Transform ConstruireModeleEnclos(Materiaux m, Vector2 taille)
        {
            var enclos = new GameObject("Enclos").transform;
            Bloc(PrimitiveType.Cube, "Terre", enclos, new Vector3(0f, 0.015f, 0f), new Vector3(taille.x, 0.02f, taille.y), m.terre, false);
            float x = taille.x / 2f, z = taille.y / 2f;
            Troncon(enclos, new Vector3(-x, 0f, -z), new Vector3(x, 0f, -z), m.boisRatelier);
            Troncon(enclos, new Vector3(x, 0f, -z), new Vector3(x, 0f, z), m.boisRatelier);
            Troncon(enclos, new Vector3(x, 0f, z), new Vector3(-x, 0f, z), m.boisRatelier);
            Troncon(enclos, new Vector3(-x, 0f, z), new Vector3(-x, 0f, -z), m.boisRatelier);
            return enclos;
        }

        // Le château d'eau : quatre pieds et une cuve ronde avec son chapeau.
        static void ConstruireChateauDEau(Materiaux m, Transform ville, Vector3 position) =>
            PlacerDansVille("ChateauDEau", () => ConstruireModeleChateauDEau(m), ville, position, Vector3.forward);

        static Transform ConstruireModeleChateauDEau(Materiaux m)
        {
            var chateau = new GameObject("ChateauDEau").transform;
            foreach (var (x, z) in new[] { (-1.2f, -1.2f), (1.2f, -1.2f), (-1.2f, 1.2f), (1.2f, 1.2f) })
                Bloc(PrimitiveType.Cube, "Pied", chateau, new Vector3(x, 3f, z), new Vector3(0.2f, 6f, 0.2f), m.boisSombre);
            Bloc(PrimitiveType.Cylinder, "Cuve", chateau, new Vector3(0f, 7f, 0f), new Vector3(3.4f, 1f, 3.4f), m.boisRatelier, false);
            Bloc(PrimitiveType.Cylinder, "Chapeau", chateau, new Vector3(0f, 8.15f, 0f), new Vector3(3.8f, 0.15f, 3.8f), m.toitGrange, false);
            return chateau;
        }

        // La petite église blanche, son clocher côté rue.
        static void ConstruireEglise(Materiaux m, Transform ville, Vector3 position) =>
            PlacerDansVille("Eglise", () => ConstruireModeleEglise(m), ville, position, Vector3.left);

        static Transform ConstruireModeleEglise(Materiaux m)
        {
            var eglise = new GameObject("Eglise").transform;
            Bloc(PrimitiveType.Cube, "Nef", eglise, new Vector3(0f, 2f, 0f), new Vector3(5f, 4f, 7f), m.cloture);
            Bloc(PrimitiveType.Cube, "Toit", eglise, new Vector3(0f, 4.1f, 0f), new Vector3(5.4f, 0.2f, 7.4f), m.toitGrange, false);
            Bloc(PrimitiveType.Cube, "Clocher", eglise, new Vector3(0f, 4f, 3.6f), new Vector3(1.8f, 8f, 1.8f), m.cloture);
            Bloc(PrimitiveType.Cube, "Fleche", eglise, new Vector3(0f, 8.6f, 3.6f), new Vector3(1.2f, 1.2f, 1.2f), m.toitGrange, false)
                .transform.localRotation = Quaternion.Euler(45f, 0f, 45f);
            Bloc(PrimitiveType.Cube, "Porte", eglise, new Vector3(0f, 1.1f, 4.52f), new Vector3(1.1f, 2.2f, 0.06f), m.boisSombre, false);
            return eglise;
        }

        // Le silo à grain en tôle, repère qu'on voit de loin.
        static void ConstruireSilo(Materiaux m, Transform ville, Vector3 position) =>
            PlacerDansVille("Silo", () => ConstruireModeleSilo(m), ville, position, Vector3.forward);

        static Transform ConstruireModeleSilo(Materiaux m)
        {
            var silo = new GameObject("Silo").transform;
            Bloc(PrimitiveType.Cylinder, "Cuve", silo, new Vector3(0f, 5f, 0f), new Vector3(3.6f, 5f, 3.6f), m.metal);
            Bloc(PrimitiveType.Cylinder, "Toit", silo, new Vector3(0f, 10.2f, 0f), new Vector3(3.9f, 0.2f, 3.9f), m.toitGrange, false);
            return silo;
        }

        // Un poteau et un panneau avec un texte (« À VENDRE ») : prefab Panneau + nom, tourné vers « face ».
        static GameObject ConstruirePanneauTexte(Materiaux m, string nom, Vector3 position, Vector3 face, string texte)
        {
            var t = InstancierPrefab("Panneau" + nom, () => ConstruireModelePanneauTexte(m, nom, texte), position, Quaternion.LookRotation(face), DossierVille);
            t.name = nom;
            return t.gameObject;
        }

        static Transform ConstruireModelePanneauTexte(Materiaux m, string nom, string texte)
        {
            var racine = new GameObject(nom).transform;
            Bloc(PrimitiveType.Cube, "Poteau", racine, new Vector3(0f, 0.7f, -0.05f), new Vector3(0.1f, 1.4f, 0.1f), m.boisSombre);
            var panneau = Vide("Panneau", racine, new Vector3(0f, 1.4f, 0f));
            Bloc(PrimitiveType.Cube, "Planche", panneau, Vector3.zero, new Vector3(1.4f, 0.6f, 0.05f), m.cloture, false);
            Ecrire(panneau, texte, new Vector2(1.3f, 0.5f), 0.28f, new Color(0.7f, 0.15f, 0.1f));
            return racine;
        }

        // Du texte posé sur la face avant (+Z) d'un objet : un canvas dans le monde, 1 unité d'UI = 1 cm.
        static void Ecrire(Transform support, string texte, Vector2 taille, float hauteurLettres, Color couleur)
        {
            var objet = new GameObject("Ecriture", typeof(RectTransform));
            objet.transform.SetParent(support, false);
            var canvas = objet.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            objet.AddComponent<CanvasScaler>().dynamicPixelsPerUnit = 4f;
            var rect = (RectTransform)objet.transform;
            rect.sizeDelta = taille * 100f;
            // Le canvas se lit depuis son -Z : retourné pour se lire depuis l'avant (+Z) du support.
            rect.localPosition = new Vector3(0f, 0f, 0.035f);
            rect.localRotation = Quaternion.Euler(0f, 180f, 0f);
            rect.localScale = Vector3.one * 0.01f;
            var ecrit = FabriqueUI.Texte(objet.transform, "Texte", texte, Mathf.RoundToInt(hauteurLettres * 100f), TextAnchor.MiddleCenter, couleur);
            FabriqueUI.Etirer(ecrit.rectTransform);
            ecrit.fontStyle = FontStyles.Bold;
            ecrit.textWrappingMode = TextWrappingModes.NoWrap;
        }

        // La barrière de pâturage (prefab Barriere) : un battant de deux lisses qui pivote sur ses gonds (à l'origine,
        // l'ouverture vers -Z) et, ouvert, se plaque contre la clôture. Chaque ouverture de pâturage en a une.
        // Prend le matériau existant sans changer sa couleur.
        static Transform ConstruireModeleBarriere()
        {
            var bois = MateriauExistant("BoisSombre", new Color(0.33f, 0.21f, 0.12f));
            var racine = new GameObject("Barriere").transform;
            var battant = Vide("Battant", racine, Vector3.zero);
            foreach (float y in new[] { 0.45f, 1.0f })
                Bloc(PrimitiveType.Cube, "Lisse", battant, new Vector3(0f, y, -LargeurPortail / 2f), new Vector3(0.1f, 0.14f, LargeurPortail), bois);
            Bloc(PrimitiveType.Cube, "Montant", battant, new Vector3(0f, 0.7f, -LargeurPortail + 0.1f), new Vector3(0.1f, 1.2f, 0.12f), bois);
            var barriere = racine.gameObject.AddComponent<Barriere>();
            Lier(barriere, "battant", battant);
            Regler(barriere, "largeur", p => p.floatValue = LargeurPortail);
            return racine;
        }

        // La barrière d'un pâturage la plus proche de ce point (null : aucune).
        static Barriere BarriereLaPlusProche(Paturage paturage, Vector3 point)
        {
            Barriere meilleure = null;
            float distance = float.MaxValue;
            foreach (var barriere in paturage.GetComponentsInChildren<Barriere>(true))
            {
                float d = (barriere.Milieu - point).sqrMagnitude;
                if (d < distance) { distance = d; meilleure = barriere; }
            }
            return meilleure;
        }

        // L'interface du tutoriel (objectif, dialogue, écran de fin), le marqueur et le Tutoriel lui-même.
        static Tutoriel ConstruireInterfaceTutoriel(Materiaux m, Transform canvas, ReglagesRanch reglages)
        {
            // Objectif, en haut à gauche.
            var objectif = FabriqueUI.Texte(canvas, "Objectif", "", 26, TextAnchor.UpperLeft, Color.white);
            FabriqueUI.Placer(objectif.rectTransform, new Vector2(0f, 1f), new Vector2(28f, -24f), new Vector2(900f, 140f));
            FabriqueUI.Contourer(objectif, new Color(0f, 0f, 0f, 0.85f));

            // Réplique du personnage, en bas au centre (au-dessus des consignes des mini-jeux).
            var dialogue = FabriqueUI.Panneau(canvas, "Dialogue", new Color(0.08f, 0.06f, 0.04f, 0.85f));
            FabriqueUI.Placer(dialogue.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 90f), new Vector2(1100f, 100f));
            var texteDialogue = FabriqueUI.Texte(dialogue.transform, "Texte", "", 24, TextAnchor.MiddleLeft, Color.white);
            FabriqueUI.Etirer(texteDialogue.rectTransform, 18f);

            // Écran noir de la fin, par-dessus tout.
            var noir = FabriqueUI.Panneau(canvas, "EcranNoir", Color.black);
            FabriqueUI.Etirer(noir.rectTransform);
            var groupe = noir.gameObject.AddComponent<CanvasGroup>();
            var texteNoir = FabriqueUI.Texte(noir.transform, "Texte", "", 44, TextAnchor.MiddleCenter, Color.white);
            FabriqueUI.Etirer(texteNoir.rectTransform);

            var objetTuto = new GameObject("Tutoriel");
            var ui = objetTuto.AddComponent<InterfaceTutoriel>();
            Lier(ui, "texteObjectif", objectif);
            Lier(ui, "panneauDialogue", dialogue.gameObject);
            Lier(ui, "texteDialogue", texteDialogue);
            Lier(ui, "ecranNoir", groupe);
            Lier(ui, "texteEcranNoir", texteNoir);

            // Le marqueur : un losange jaune, non éclairé, sans ombre.
            var marqueur = new GameObject("MarqueurObjectif").AddComponent<MarqueurObjectif>();
            var losange = Vide("Losange", marqueur.transform, Vector3.zero);
            var cube = Bloc(PrimitiveType.Cube, "Forme", losange, Vector3.zero, new Vector3(0.45f, 0.45f, 0.45f),
                Materiau("Marqueur", new Color(1f, 0.85f, 0.1f), nonEclaire: true), false);
            cube.transform.localRotation = Quaternion.Euler(45f, 0f, 45f);
            cube.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            Lier(marqueur, "visuel", losange);

            var tutoriel = objetTuto.AddComponent<Tutoriel>();
            Lier(tutoriel, "reglages", reglages);
            Lier(tutoriel, "ui", ui);
            Lier(tutoriel, "marqueur", marqueur);
            return tutoriel;
        }
    }
}
