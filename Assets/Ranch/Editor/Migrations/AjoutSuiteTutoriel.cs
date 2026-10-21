using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // Menu « Ranch > Migrations > Tutoriel : la suite dans la carte principale (carte ouverte) » : pose dans la carte principale
    // ouverte la suite du tutoriel, qui commence quand la carte s'ouvre à la fin du tutoriel (ArriveeApresTutoriel). Il faut que
    // « DepartApresTutoriel » et la petite propriété soient posés (« Mettre à jour la carte ouverte », puis « Ton terrain :
    // refaire la petite propriété »). Elle pose, sur la petite propriété et autour :
    // - un petit poulailler, vide (PoulaillerPetit) et une source d'eau ;
    // - la pancarte « À VENDRE » (on y achète le terrain) ; les marchands de la ville (poule, sac, panier, seau) viennent de MettreAJourSuiteTutoriel ;
    // - l'objet « TutorielSuite » avec les étapes : acheter le terrain, recevoir 110 €, acheter une poule, un sac, un panier, un
    //   seau, puis l'eau, la nourriture, ramasser un œuf et le faire éclore (le narrateur, c'est John).
    // Les étapes ne commencent que si la carte s'ouvre à la fin du tutoriel. On ne peut pas la relancer sur une carte qui a déjà
    // « TutorielSuite » (supprime-le d'abord pour la refaire : tes textes seraient perdus). Rien d'autre n'est touché.
    public static partial class ConstructeurScene
    {
        const string NomSuiteTutoriel = "TutorielSuite";
        const string Narrateur = "John";
        const int ArgentRecuTutoriel = 110;

        [MenuItem("Ranch/Migrations/Tutoriel : la suite dans la carte principale (carte ouverte)")]
        public static void PoserSuiteTutoriel()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Ranch : quitte le mode Play avant cette migration.");
                return;
            }
            if (GameObject.Find(NomSuiteTutoriel))
            {
                Debug.Log($"Ranch : « {NomSuiteTutoriel} » existe déjà dans cette scène, rien n'est touché (supprime-le pour le refaire).");
                return;
            }
            var repere = GameObject.Find(ArriveeApresTutoriel.NomRepere);
            var joueur = Object.FindAnyObjectByType<Joueur>(FindObjectsInactive.Include);
            var interfaceJeu = Object.FindAnyObjectByType<InterfaceJeu>(FindObjectsInactive.Include);
            var prefabPoulailler = TrouverPrefab(Poulaillers[0].nom);
            var prefabPoule = TrouverPrefab("Poule");
            if (!repere || !joueur || !interfaceJeu || !prefabPoulailler || !prefabPoule || !prefabPoule.GetComponent<Poule>())
            {
                // Dit précisément ce qui manque (et quelle scène est ouverte) : sans cela, on ne sait pas quoi réparer.
                var manque = new System.Collections.Generic.List<string>();
                if (!repere) manque.Add($"le repère « {ArriveeApresTutoriel.NomRepere} » (« Ranch > Mettre à jour la carte ouverte », puis enregistre la scène)");
                if (!joueur) manque.Add("le joueur (composant Joueur)");
                if (!interfaceJeu) manque.Add("l'interface du jeu (InterfaceJeu)");
                if (!prefabPoulailler) manque.Add($"le prefab {Poulaillers[0].nom}");
                if (!prefabPoule || !prefabPoule.GetComponent<Poule>()) manque.Add("le prefab Poule");
                Debug.LogWarning($"Ranch : la suite du tutoriel n'est pas posée. Scène ouverte : « {EditorSceneManager.GetActiveScene().name} » " +
                                 $"(il faut CartePrincipale). Il manque : {string.Join(", ", manque)}.");
                return;
            }
            var reglages = ChargerOuCreerReglages();
            var m = CreerMateriaux();

            // L'interface du jeu : les clics des menus, la boussole (comme pour le tutoriel de la ferme).
            var canvas = interfaceJeu.GetComponentInParent<Canvas>(true).rootCanvas;
            FabriqueUI.AssurerClics(canvas);
            var boussole = Object.FindAnyObjectByType<Boussole>(FindObjectsInactive.Include);
            if (!boussole) ConstruireBoussole(canvas.transform);
            else if (!boussole.AUneMission) AjouterTexteMission(boussole);

            // La petite propriété : alignée sur la route, devant le repère (voir « refaire la petite propriété »).
            var g = CalculerTonTerrain(repere.transform, Poulaillers[0].taille);

            // Une tentative précédente qui s'est arrêtée en route a pu laisser des morceaux (poulailler, source, pancarte, marchand,
            // menu) : on les retire avant de tout poser, sinon ils seraient en double.
            string retires = NettoyerSuitePartielle(g);

            // Le poulailler, vide, l'entrée vers la route ; la source dans le coin avant de la propriété.
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefabPoulailler);
            instance.name = NomPoulaillerTonTerrain;
            instance.transform.SetPositionAndRotation(AuSol(g.poulailler), Quaternion.LookRotation(g.avant));
            var poulailler = instance.GetComponent<Poulailler>();
            Regler(poulailler, "oeufsAuDepart", p => p.intValue = 0);
            var transformSource = ConstruireSource(m, reglages, AuSol(g.centre));
            var source = transformSource.GetComponentInChildren<Source>(true);
            // Les places posées sont notées : la commande « refaire la petite propriété » ne déplacera pas ce que tu bouges ensuite.
            NoterPlaceCalculee("poulailler", instance.transform.position);
            NoterPlaceCalculee("source", transformSource.position);

            // La pancarte « À VENDRE » au bord de la propriété, côté route.
            var panneau = ConstruirePanneauTexte(m, "AVendre", AuSol(g.devant), -g.avant, "À VENDRE");
            panneau.name = NomPanneauTonTerrain;
            NoterPlaceCalculee("pancarte", panneau.transform.position);
            // On achète le terrain en visant cette pancarte ([E]) : la clôture se forme alors (RefaireTonTerrain la pose et la relie).
            var panneauTerrain = panneau.AddComponent<PanneauTerrain>();   // relié à l'étape du terrain plus bas

            // Les marchands et leurs boutiques (Reed, la quincaillerie) sont posés par MettreAJourSuiteTutoriel, plus bas : les étapes d'achat y sont reliées.

            // Les étapes, l'une après l'autre.
            var racine = new GameObject(NomSuiteTutoriel).transform;
            var ui = ConstruireInterfaceCinematique(racine);
            var mains = joueur.GetComponent<Mains>();

            var terrain = EtapeSuite<EtapeTerrain>(racine, "EtapeTerrain", joueur, mains, ui, null);
            Lier(terrain, "panneau", panneauTerrain);
            Regler(terrain, "seulementApresLeTutoriel", p => p.boolValue = true);
            RepliquesTerrain(terrain);

            var achatPoule = EtapeAchatSuite(racine, "EtapeAchatPoule", joueur, mains, ui, terrain, MenuBoutiqueTutoriel.Objet.Poule, poulailler);
            Regler(achatPoule, "argentRecu", p => p.intValue = ArgentRecuTutoriel);
            RegleRepliques(achatPoule, "explication",
                $"On vient de me verser {ArgentRecuTutoriel} € : de quoi démarrer.",
                "Le poulailler est vide. Achète une poule au marchand : elle arrive dans tes bras.",
                "Pose-la ensuite dans le poulailler avec [G].");
            RegleRepliques(achatPoule, "rappels", "La poule s'achète à la boutique, chez le marchand.", "Pose la poule dans le poulailler avec [G].");
            RegleRepliques(achatPoule, "fin", "Une poule, c'est un début.");

            var achatSac = EtapeAchatSuite(racine, "EtapeAchatSac", joueur, mains, ui, achatPoule, MenuBoutiqueTutoriel.Objet.Sac, poulailler);
            RegleRepliques(achatSac, "explication", "Les poules ont faim : achète un sac de graines de 5 kg.");
            RegleRepliques(achatSac, "rappels", "Les graines sont à la boutique : prends le sac de 5 kg.");
            RegleRepliques(achatSac, "fin", "Voilà de quoi les nourrir.");

            var achatPanier = EtapeAchatSuite(racine, "EtapeAchatPanier", joueur, mains, ui, achatSac, MenuBoutiqueTutoriel.Objet.Panier, poulailler);
            RegleRepliques(achatPanier, "explication", "Pour ramasser les œufs, il me faut un panier.");
            RegleRepliques(achatPanier, "rappels", "Le panier est à la boutique.");
            RegleRepliques(achatPanier, "fin", "Un panier, c'est prêt.");

            var achatSeau = EtapeAchatSuite(racine, "EtapeAchatSeau", joueur, mains, ui, achatPanier, MenuBoutiqueTutoriel.Objet.Seau, poulailler);
            RegleRepliques(achatSeau, "explication", "Et un seau, pour apporter l'eau.");
            RegleRepliques(achatSeau, "rappels", "Le seau est à la boutique.");
            RegleRepliques(achatSeau, "fin", "J'ai tout ce qu'il faut. Je commence par l'eau.");

            var eau = EtapeSuite<EtapeEauPoules>(racine, "EtapeEau", joueur, mains, ui, achatSeau);
            Lier(eau, "poulailler", poulailler);
            if (source) Lier(eau, "source", source);
            RegleRepliques(eau, "explication",
                "L'eau d'abord. Remplis le seau à la source, près du terrain.",
                "Puis à l'abreuvoir du poulailler : ouvre le bouchon et verse le seau dedans.");
            RegleRepliques(eau, "rappels", "La source est près du poulailler. Prends le seau en main.", "Verse l'eau dans l'abreuvoir du poulailler.");
            RegleRepliques(eau, "fin", "Elle ne manquera pas d'eau.");

            var mangeoire = EtapeSuite<EtapeMangeoire>(racine, "EtapeMangeoire", joueur, mains, ui, eau);
            Lier(mangeoire, "poulailler", poulailler);
            RegleRepliques(mangeoire, "explication",
                "Maintenant la nourriture. Entre dans le poulailler et remplis la mangeoire avec le sac de graines.",
                "Prends le sac en main : il faut couper le haut du sac avant de verser.");
            RegleRepliques(mangeoire, "rappels", "La mangeoire est dans le poulailler.", "Prends le sac de graines en main et remplis la mangeoire.");
            RegleRepliques(mangeoire, "fin", "Voilà. Elle va pouvoir manger.");

            var oeufs = EtapeSuite<EtapeOeufs>(racine, "EtapeOeufs", joueur, mains, ui, mangeoire);
            Lier(oeufs, "poulailler", poulailler);
            Regler(oeufs, "oeufsAuPanier", p => p.intValue = 1);
            RegleRepliques(oeufs, "explication",
                "Un œuf dans un nid ! Prends le panier en main et ramasse-le.",
                "Écarte la paille et les plumes, puis porte l'œuf jusqu'au panier.");
            RegleRepliques(oeufs, "rappels", "Les nids sont dans la cabane du poulailler.", "Prends le panier en main pour ramasser l'œuf.");
            RegleRepliques(oeufs, "fin", "Mon premier œuf !");

            var couvaison = EtapeSuite<EtapeCouvaison>(racine, "EtapeCouvaison", joueur, mains, ui, oeufs);
            Lier(couvaison, "poulailler", poulailler);
            RegleRepliques(couvaison, "explication",
                "On peut aussi faire éclore un œuf : panier en main, avec un œuf dedans, vise un nid vide et appuie sur [E].",
                "S'il reste de la place dans le poulailler, l'œuf éclora au bout de quelques minutes : un poussin, puis une poule de plus.");
            RegleRepliques(couvaison, "rappels", "Panier en main, vise un nid vide et appuie sur [E].");
            RegleRepliques(couvaison, "fin", "Voilà le poulailler qui grandit. À moi de jouer, maintenant !");

            // Tout est remis à sa place : le chemin d'entrée, les piquets alignés sur la route, le poulailler, la source, la
            // pancarte et le marchand (même commande que « Ton terrain : refaire la petite propriété »).
            // Les deux magasins de la ville, les textes sous la boussole (sans dialogue) et la clôture : voir MettreAJourSuiteTutoriel.
            MettreAJourSuiteTutoriel();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Selection.activeGameObject = racine.gameObject;
            Debug.Log($"Ranch : suite du tutoriel posée (« {NomSuiteTutoriel} » à la racine de la hiérarchie, poulailler, source, marchand et pancarte devant le repère){retires}. " +
                      "Enregistre la scène. Elle ne se joue que si la carte s'ouvre à la fin du tutoriel.");
        }

        // Menu « Ranch > Migrations > Tutoriel : réparer la boutique (carte ouverte) » : même chose que « magasins de la ville et textes de la suite »
        // (les liens perdus de la boutique sont refaits en même temps que les deux magasins).
        [MenuItem("Ranch/Migrations/Tutoriel : réparer la boutique (carte ouverte)")]
        public static void ReparerBoutiqueTutoriel() => MettreAJourSuiteTutoriel();

        // Retire ce qu'une pose précédente (inachevée) a laissé : les objets de la suite par leur nom, et les sources posées sur la
        // petite propriété (pas celles du reste de la carte). Rend ce qui a été retiré, pour le journal.
        static string NettoyerSuitePartielle(GeometrieTonTerrain g)
        {
            var noms = new System.Collections.Generic.HashSet<string>
            {
                NomPoulaillerTonTerrain, NomPanneauTonTerrain, NomMarchandBoutique, "MenuBoutique", NomSuiteTutoriel,
                "MarchandAlimentation", "MarchandMateriel", "MenuBoutiqueAlimentation", "MenuBoutiqueMateriel",
            };
            var aDetruire = new System.Collections.Generic.List<GameObject>();
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (EditorUtility.IsPersistent(t)) continue;
                if (noms.Contains(t.name)) aDetruire.Add(t.gameObject);
                else if (t.GetComponent<Source>() && Vector3.Distance(t.position, g.centre) < 25f)
                {
                    // Toute la source, pas seulement l'objet qui porte le composant.
                    aDetruire.Add(RacineDeSource(t).gameObject);
                }
            }
            int retires = 0;
            foreach (var objet in aDetruire)
            {
                // Déjà détruit avec son parent.
                if (!objet) continue;
                Undo.DestroyObjectImmediate(objet);
                retires++;
            }
            return retires > 0 ? $" ({retires} reste(s) d'une pose précédente retiré(s))" : "";
        }

        // Une étape de la suite : ses acteurs (John, ses mains, l'écran des répliques) et l'étape qui la précède.
        static T EtapeSuite<T>(Transform racine, string nom, Joueur joueur, Mains mains, InterfaceCinematique ui, MomentTutoriel precedent) where T : MomentTutoriel
        {
            var etape = new GameObject(nom).AddComponent<T>();
            etape.transform.SetParent(racine, false);
            Lier(etape, "joueur", joueur);
            Lier(etape, "mains", mains);
            Lier(etape, "ui", ui);
            if (precedent) Lier(etape, "precedent", precedent);
            return etape;
        }

        static EtapeAchat EtapeAchatSuite(Transform racine, string nom, Joueur joueur, Mains mains, InterfaceCinematique ui, MomentTutoriel precedent,
            MenuBoutiqueTutoriel.Objet objet, Poulailler poulailler)
        {
            var etape = EtapeSuite<EtapeAchat>(racine, nom, joueur, mains, ui, precedent);
            Regler(etape, "achat", p => p.enumValueIndex = (int)objet);
            // La boutique et le vendeur sont reliés par MettreAJourSuiteTutoriel (le magasin de la ville où l'objet se vend).
            Lier(etape, "poulailler", poulailler);
            return etape;
        }

        // Les répliques d'un champ (explication, rappels, fin) : tout est dit par le narrateur.
        static void RegleRepliques(Object etape, string champ, params string[] textes) => RegleRepliquesDe(etape, champ, Narrateur, textes);

        // Les mêmes, dites par quelqu'un d'autre (Stanley pour l'étape du terrain).
        static void RegleRepliquesDe(Object etape, string champ, string qui, params string[] textes) => Regler(etape, champ, p =>
        {
            p.arraySize = textes.Length;
            for (int i = 0; i < textes.Length; i++)
            {
                var element = p.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("qui").stringValue = qui;
                element.FindPropertyRelative("texte").stringValue = textes[i];
            }
        });

        // L'étape du terrain : Stanley dit à John d'acheter le terrain, à la pancarte « À VENDRE ».
        const string Stanley = "Stanley";
        static void RepliquesTerrain(Object terrain)
        {
            RegleRepliquesDe(terrain, "explication", Stanley,
                "John, tu vois ce terrain à vendre ? C'est là que tu vas t'installer.",
                "Va devant la pancarte « À VENDRE » et achète-le : appuie sur [E].");
            RegleRepliquesDe(terrain, "rappels", Stanley, "La pancarte est au bord de la route, devant le terrain.", "Appuie sur [E] devant la pancarte pour acheter le terrain.");
            RegleRepliquesDe(terrain, "fin", Stanley, "Voilà, il est à toi. Regarde : les clôtures se dressent. Il ne manque plus que les poules.");
        }
    }
}
