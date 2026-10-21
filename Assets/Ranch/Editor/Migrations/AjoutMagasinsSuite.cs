using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // Menu « Ranch > Migrations > Tutoriel : magasins de la ville et textes de la suite (carte ouverte) » (relançable) : met à jour
    // « TutorielSuite » dans la carte principale ouverte :
    // - il n'y a plus de dialogue : seul le texte sous la boussole dit quoi faire (les répliques de toutes les étapes sont vidées) ;
    // - John reçoit les 110 € au tout début (étape du terrain), puis achète le terrain à la pancarte (40 €) ;
    // - il doit PARTIR acheter : une poule et un sac de 5 kg chez Reed (REED FEED & SUPPLY), un panier et un seau à la quincaillerie
    //   (BECKWOOD HARDWARE). Chaque magasin a son marchand devant sa façade (l'ancien marchand près du terrain est retiré) ;
    // - les étapes de l'eau, de la nourriture, de l'œuf et de l'éclosion expliquent le geste dans le texte sous la boussole ;
    // - la pancarte reçoit son composant (PanneauTerrain), et la clôture et le chemin sont refaits (Ton terrain : refaire…).
    // Ne déplace rien de ce que tu as bougé à la main. Les textes que tu avais écrits dans les étapes sont remplacés (plus de dialogue).
    public static partial class ConstructeurScene
    {
        const string NomMarchandAlimentation = "MarchandAlimentation", NomMarchandMateriel = "MarchandMateriel",
            NomMenuAlimentation = "MenuBoutiqueAlimentation", NomMenuMateriel = "MenuBoutiqueMateriel";

        // Menu « Ranch > Migrations > Tutoriel : la boucle de jeu (carte ouverte) » : remet la suite dans l'ordre de la boucle de gameplay
        // (acheter le terrain, regarder le PC, les achats en ville, la poule au poulailler, l'eau, les graines, la fin) et branche le PC.
        [MenuItem("Ranch/Migrations/Tutoriel : la boucle de jeu (carte ouverte)")]
        public static void PoserBoucleDeJeuTutoriel()
        {
            MettreAJourSuiteTutoriel();
            PoserMaisonDuTerrain();
        }

        // La suite dans l'ordre de la boucle de gameplay : terrain, PC, seau, panier, sac de graines (quincaillerie puis Reed : un seul trajet par
        // magasin), poule (achetée puis posée dans le poulailler), eau, graines dans la mangeoire, fin. Les étapes des œufs et de la couvaison
        // restent dans la scène mais sont désactivées (pour plus tard). Crée les étapes « Regarder le PC » et « Fin » si elles manquent.
        const string NomEtapeOeufsReste = "EtapeOeufsReste";

        static void OrdonnerSuiteTutoriel(GameObject racine, MenuBoutiqueTutoriel alimentation)
        {
            MomentTutoriel Trouver(string nom)
            {
                var t = racine.transform.Find(nom);
                return t ? t.GetComponent<MomentTutoriel>() : null;
            }
            var terrain = Trouver("EtapeTerrain");
            if (!terrain) return;
            var joueur = Object.FindAnyObjectByType<Joueur>(FindObjectsInactive.Include);
            var ui = new SerializedObject(terrain).FindProperty("ui").objectReferenceValue as InterfaceCinematique;
            var mains = joueur ? joueur.GetComponent<Mains>() : null;
            if (!joueur || !mains || !ui) return;
            var pc = Trouver("EtapeRegarderPC");
            if (!pc)
            {
                pc = EtapeSuite<EtapeRegarderPC>(racine.transform, "EtapeRegarderPC", joueur, mains, ui, null);
                Undo.RegisterCreatedObjectUndo(pc.gameObject, "Tutoriel : regarder le PC");
            }
            var fin = Trouver("EtapeFinSuite");
            if (!fin)
            {
                fin = EtapeSuite<EtapeFinSuite>(racine.transform, "EtapeFinSuite", joueur, mains, ui, null);
                Undo.RegisterCreatedObjectUndo(fin.gameObject, "Tutoriel : fin");
            }
            // La vente des œufs chez Reed (créée si elle manque) : la boutique d'alimentation les rachète.
            var vente = Trouver("EtapeVendreOeufs");
            if (!vente)
            {
                vente = EtapeSuite<EtapeVendreOeufs>(racine.transform, "EtapeVendreOeufs", joueur, mains, ui, null);
                Undo.RegisterCreatedObjectUndo(vente.gameObject, "Tutoriel : vendre les œufs");
            }
            if (alimentation)
            {
                Lier(vente, "boutique", alimentation);
                Lier(vente, "vendeur", alimentation.transform);
            }
            // Les œufs : trois dans le panier, puis faire éclore un œuf (il en reste 2), puis le reste des œufs (3 de plus : 5 en tout, une seconde étape « œufs »), puis la vente.
            var oeufsPremiers = Trouver("EtapeOeufs");
            var oeufsReste = Trouver(NomEtapeOeufsReste);
            if (!oeufsReste && oeufsPremiers)
            {
                oeufsReste = EtapeSuite<EtapeOeufs>(racine.transform, NomEtapeOeufsReste, joueur, mains, ui, null);
                Undo.RegisterCreatedObjectUndo(oeufsReste.gameObject, "Tutoriel : le reste des œufs");
                Lier(oeufsReste, "poulailler", new SerializedObject(oeufsPremiers).FindProperty("poulailler").objectReferenceValue);
            }
            var ordre = new[]
            {
                terrain, pc, Trouver("EtapeAchatSeau"), Trouver("EtapeAchatPanier"), Trouver("EtapeAchatSac"), Trouver("EtapeAchatPoule"),
                Trouver("EtapeEau"), Trouver("EtapeMangeoire"), oeufsPremiers, Trouver("EtapeCouvaison"), oeufsReste, vente, fin,
            };
            MomentTutoriel precedent = null;
            foreach (var etape in ordre)
            {
                if (!etape) continue;
                if (precedent) Lier(etape, "precedent", precedent);
                precedent = etape;
            }
            // Les étapes des œufs et de l'éclosion font partie de la boucle (activées).
            foreach (var nom in new[] { "EtapeOeufs", "EtapeCouvaison", NomEtapeOeufsReste })
            {
                var t = racine.transform.Find(nom);
                if (t && !t.gameObject.activeSelf)
                {
                    Undo.RecordObject(t.gameObject, "Tutoriel : les œufs");
                    t.gameObject.SetActive(true);
                }
            }
            // Trois œufs d'abord, déposés dans les nids dès que l'étape commence (pas d'attente). Un œuf éclot (il en reste 2 dans le panier),
            // puis les 3 autres : 5 œufs dans le panier, à vendre.
            if (oeufsPremiers)
            {
                // Six œufs dans les nids dès le début (le panier n'en prend que 3 pour passer l'étape : les 3 autres attendent).
                Regler(oeufsPremiers.GetComponent<EtapeOeufs>(), "oeufsAuPanier", p => p.intValue = 3);
                Regler(oeufsPremiers.GetComponent<EtapeOeufs>(), "oeufsAuDepart", p => p.intValue = 6);
            }
            if (oeufsReste)
            {
                Regler(oeufsReste.GetComponent<EtapeOeufs>(), "oeufsAuPanier", p => p.intValue = 5);
                Regler(oeufsReste.GetComponent<EtapeOeufs>(), "oeufsAuDepart", p => p.intValue = 0);
                Regler(oeufsReste, "mission", p => p.stringValue = "Prendre le reste des œufs");
            }
            Debug.Log("Ranch : suite du tutoriel dans l'ordre : terrain, PC, seau, panier, sac de graines, poule (et poulailler), eau, graines, 3 œufs, éclosion, le reste des œufs, vente, fin.");
        }

        // Ce qui se vend chez Reed (REED FEED & SUPPLY) : la poule et le sac ; le reste (panier, seau) est à la quincaillerie.
        static bool ChezReed(MenuBoutiqueTutoriel.Objet objet) =>
            objet == MenuBoutiqueTutoriel.Objet.Poule || objet == MenuBoutiqueTutoriel.Objet.Sac || objet == MenuBoutiqueTutoriel.Objet.Oeuf;

        [MenuItem("Ranch/Migrations/Tutoriel : magasins de la ville et textes de la suite (carte ouverte)")]
        public static void MettreAJourSuiteTutoriel()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Ranch : quitte le mode Play avant cette migration.");
                return;
            }
            var racine = GameObject.Find(NomSuiteTutoriel);
            var interfaceJeu = Object.FindAnyObjectByType<InterfaceJeu>(FindObjectsInactive.Include);
            var prefabPoule = TrouverPrefab("Poule");
            var reed = TrouverDansScene(t => t.name == "REED FEED & SUPPLY");
            var quincaillerie = TrouverDansScene(t => t.name == "BECKWOOD HARDWARE");
            if (!racine || !interfaceJeu || !prefabPoule || !prefabPoule.GetComponent<Poule>() || !reed || !quincaillerie)
            {
                var manque = new List<string>();
                if (!racine) manque.Add($"« {NomSuiteTutoriel} » (lance d'abord « Tutoriel : la suite dans la carte principale »)");
                if (!interfaceJeu) manque.Add("l'interface du jeu");
                if (!prefabPoule || !prefabPoule.GetComponent<Poule>()) manque.Add("le prefab Poule");
                if (!reed) manque.Add("le magasin « REED FEED & SUPPLY »");
                if (!quincaillerie) manque.Add("le magasin « BECKWOOD HARDWARE »");
                Debug.LogWarning($"Ranch : mise à jour de la suite du tutoriel impossible. Scène ouverte : « {EditorSceneManager.GetActiveScene().name} ». " +
                                 $"Il manque : {string.Join(", ", manque)}.");
                return;
            }
            var reglages = ChargerOuCreerReglages();
            var m = CreerMateriaux();
            var canvas = interfaceJeu.GetComponentInParent<Canvas>(true).rootCanvas;

            // La pancarte du terrain (son composant, ajouté s'il manque) et le poulailler.
            var panneau = GameObject.Find(NomPanneauTonTerrain);
            PanneauTerrain panneauTerrain = null;
            if (panneau)
            {
                panneauTerrain = panneau.GetComponent<PanneauTerrain>();
                if (!panneauTerrain) panneauTerrain = Undo.AddComponent<PanneauTerrain>(panneau);
            }
            var poulaillerObjet = GameObject.Find(NomPoulaillerTonTerrain);
            var poulailler = poulaillerObjet ? poulaillerObjet.GetComponent<Poulailler>() : null;

            // Les anciens marchands (celui du terrain, et ceux d'une mise à jour précédente) et leurs menus sont refaits.
            // La place des marchands déjà posés en ville (peut-être déplacés par toi) : les nouveaux y reviennent, pour ne pas défaire tes déplacements.
            var anciennesPlaces = new Dictionary<string, (Vector3 position, Quaternion rotation)>();
            foreach (var ancien in Object.FindObjectsByType<MenuBoutiqueTutoriel>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var vend = new SerializedObject(ancien).FindProperty("vend");
                if (vend == null || vend.arraySize == 0) continue;
                for (int i = 0; i < vend.arraySize; i++)
                {
                    var objetVendu = (MenuBoutiqueTutoriel.Objet)vend.GetArrayElementAtIndex(i).enumValueIndex;
                    anciennesPlaces[ChezReed(objetVendu) ? "alimentation" : "materiel"] = (ancien.transform.position, ancien.transform.rotation);
                }
            }
            // Les marchands se retrouvent par leur composant (leur nom de scène n'est pas toujours gardé) : un reste sans panneau lié ferait une
            // erreur au lancement (« panneau not assigned »).
            foreach (var ancien in Object.FindObjectsByType<MenuBoutiqueTutoriel>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (ancien) Undo.DestroyObjectImmediate(ancien.gameObject);
            DetruireParNom("MarchandBoutique", "MenuBoutique", NomMarchandAlimentation, NomMarchandMateriel, NomMenuAlimentation, NomMenuMateriel);

            // Les deux magasins (la photo de la poule est prise une seule fois).
            var imagePoule = Photographier(prefabPoule, "Poule");
            var alimentation = PoserMagasinSuite(m, reglages, canvas, reed, NomMarchandAlimentation, NomMenuAlimentation, "Magasin d'alimentation",
                new[] { MenuBoutiqueTutoriel.Objet.Poule, MenuBoutiqueTutoriel.Objet.Sac, MenuBoutiqueTutoriel.Objet.Oeuf }, panneauTerrain, poulailler, prefabPoule, imagePoule, "Parler au marchand (REED FEED & SUPPLY)");
            var materiel = PoserMagasinSuite(m, reglages, canvas, quincaillerie, NomMarchandMateriel, NomMenuMateriel, "Matériel",
                new[] { MenuBoutiqueTutoriel.Objet.Panier, MenuBoutiqueTutoriel.Objet.Seau }, panneauTerrain, poulailler, prefabPoule, imagePoule, "Parler au marchand (BECKWOOD HARDWARE)");

            if (anciennesPlaces.TryGetValue("alimentation", out var placeAlimentation)) alimentation.transform.SetPositionAndRotation(placeAlimentation.position, placeAlimentation.rotation);
            if (anciennesPlaces.TryGetValue("materiel", out var placeMateriel)) materiel.transform.SetPositionAndRotation(placeMateriel.position, placeMateriel.rotation);

            // Les étapes : plus de dialogue, les achats vers le bon magasin, les gestes expliqués sous la boussole.
            foreach (var etape in Object.FindObjectsByType<MomentTutoriel>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!etape.transform.IsChildOf(racine.transform)) continue;
                ViderRepliques(etape);
                switch (etape)
                {
                    case EtapeTerrain terrain:
                        if (panneauTerrain) Lier(terrain, "panneau", panneauTerrain);
                        Regler(terrain, "argentRecu", p => p.intValue = ArgentRecuTutoriel);
                        break;
                    case EtapeAchat achat:
                        var objet = (MenuBoutiqueTutoriel.Objet)new SerializedObject(achat).FindProperty("achat").enumValueIndex;
                        bool chezReed = ChezReed(objet);
                        var menu = chezReed ? alimentation : materiel;
                        Lier(achat, "boutique", menu);
                        Lier(achat, "vendeur", menu.transform);
                        if (poulailler) Lier(achat, "poulailler", poulailler);
                        Regler(achat, "lieu", p => p.stringValue = chezReed ? "Reed" : "Quincaillerie");
                        // L'argent est donné une fois, au début (étape du terrain).
                        Regler(achat, "argentRecu", p => p.intValue = 0);
                        break;
                    case EtapeEauPoules eau:
                        Regler(eau, "mission", p => p.stringValue = "Prendre de l'eau et la verser dans l'abreuvoir");
                        break;
                    case EtapeMangeoire mangeoire:
                        Regler(mangeoire, "mission", p => p.stringValue = "Verser le sac de graines dans la mangeoire");
                        break;
                    case EtapeOeufs oeufs:
                        // Le premier : le texte par défaut (« Ramasser les œufs (n/3) ») ; le second : le reste des œufs.
                        Regler(oeufs, "mission", p => p.stringValue = oeufs.name == NomEtapeOeufsReste ? "Prendre le reste des œufs" : "");
                        break;
                    case EtapeCouvaison couvaison:
                        Regler(couvaison, "mission", p => p.stringValue = "Faire éclore un œuf : nid vide [E]");
                        break;
                }
            }

            OrdonnerSuiteTutoriel(racine, alimentation);

            // La clôture et son lien avec la pancarte (la propriété déjà posée n'est pas redessinée : elle ne change pas à chaque migration).
            CompleterTonTerrain();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("Ranch : suite du tutoriel mise à jour : deux magasins en ville (Reed : poule et sac ; quincaillerie : panier et seau), " +
                      "plus de dialogue (texte sous la boussole), 110 € au début, terrain à la pancarte. Enregistre la scène.");
        }

        // Un marchand devant la façade d'un magasin de la ville (comme celui de Reed dans le tutoriel de la ferme), avec sa boutique :
        // son menu, son panneau, ce qu'il vend. Retourne son menu (sur le PNJ).
        static MenuBoutiqueTutoriel PoserMagasinSuite(Materiaux m, ReglagesRanch reglages, Canvas canvas, Transform batiment, string nomPnj,
            string nomMenu, string titre, MenuBoutiqueTutoriel.Objet[] vend, PanneauTerrain terrain, Poulailler poulailler,
            GameObject prefabPoule, Sprite imagePoule, string invite)
        {
            Vector3 devant = batiment.TransformPoint(new Vector3(1.5f, 0f, ProfondeurCommerce / 2f + 1.3f));
            Vector3 rue = batiment.TransformPoint(new Vector3(1.5f, 0f, ProfondeurCommerce / 2f + 6f));
            var pnj = ConstruirePnj(m, nomPnj, AuSol(devant), rue, m.boisRatelier);
            // D'abord les deux rôles sur le prefab du PNJ (chaque ajout au prefab remet l'instance à jour et efface les liens vers la
            // scène d'un composant déjà relié) ; ensuite seulement, les liens vers la scène.
            var menu = RoleDuPnj<MenuBoutiqueTutoriel>(pnj, f => Lier(f, "reglages", reglages));
            var vendeur = RoleDuPnj<VendeurMenu>(pnj, v => Regler(v, "invite", p => p.stringValue = invite));
            // Comme tous les commerçants : des heures d'ouverture (sans elles, le magasin ne ferme jamais et « Aller dormir » ne se déclenche pas).
            RoleDuPnj<HorairesOuverture>(pnj);
            Lier(menu, "reglages", reglages);
            ConstruireMagasin(canvas.transform, menu, nomMenu);
            Lier(vendeur, "menu", menu);
            Regler(menu, "vend", p =>
            {
                p.arraySize = vend.Length;
                for (int i = 0; i < vend.Length; i++) p.GetArrayElementAtIndex(i).enumValueIndex = (int)vend[i];
            });
            Regler(menu, "titreMagasin", p => p.stringValue = titre);
            if (terrain) Lier(menu, "terrain", terrain);
            Lier(menu, "modelePoule", prefabPoule.GetComponent<Poule>());
            Lier(menu, "imagePoule", imagePoule);
            if (poulailler) Lier(menu, "poulailler", poulailler);
            return menu;
        }

        // Les répliques de l'étape (explication, rappels, fin) sont vidées : plus de dialogue, seulement le texte sous la boussole.
        static void ViderRepliques(Object etape)
        {
            foreach (var champ in new[] { "explication", "rappels", "fin" })
                Regler(etape, champ, p => p.arraySize = 0);
        }

        // Détruit les objets de la scène (même cachés) qui portent un de ces noms.
        static void DetruireParNom(params string[] noms)
        {
            var aDetruire = new List<GameObject>();
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (t && !EditorUtility.IsPersistent(t) && System.Array.IndexOf(noms, t.name) >= 0) aDetruire.Add(t.gameObject);
            foreach (var objet in aDetruire)
                if (objet) Undo.DestroyObjectImmediate(objet);
        }
    }
}
