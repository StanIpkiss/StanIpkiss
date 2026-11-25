using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Ranch.Editeur
{
    // Niveau 1 : la suite du tutoriel, le vrai début du jeu. Même carte que le tutoriel (ConstruireCarte),
    // dans l'état où il se termine : les deux terrains, la barrière ouverte, le troupeau dans la parcelle,
    // (sans chien : le joueur oriente les bêtes lui-même). Sans Walt ni objectifs ; l'agence foncière vend des terrains (Propriete), la partie se sauvegarde.
    // Réutilise les briques de la scène de test et du tutoriel (même classe, autres fichiers).
    public static partial class ConstructeurScene
    {
        const string CheminNiveau1 = "Assets/Ranch/Scenes/Niveau1.unity";
        static string CleVersionNiveau1 => "Ranch.VersionNiveau1." + Application.dataPath;


        // La ville : une rue nord-sud (X local = 0) ; le chemin du ranch arrive par le nord.
        static readonly Vector3 CentreVille = new Vector3(24f, 0f, -32f);
        const float LargeurChemin = 5f;
        // Le chemin part de la cour du ranch (devant la camionnette) vers l'est, jusqu'à la rue.
        const float ZChemin = -21f;
        static readonly Vector3[] Arbres =
        {
            new Vector3(-40f, 0f, 32f), new Vector3(-28f, 0f, 40f), new Vector3(-36f, 0f, 8f), new Vector3(36f, 0f, 40f),
            new Vector3(40f, 0f, 14f), new Vector3(14f, 0f, 42f), new Vector3(-40f, 0f, -30f), new Vector3(-24f, 0f, -38f),
            new Vector3(-4f, 0f, -40f), new Vector3(42f, 0f, -10f), new Vector3(2f, 0f, -36f), new Vector3(42f, 0f, -42f),
        };

        [OutilRanch("Ranch/Construire le niveau 1")]
        public static void ConstruireNiveau1()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Ranch : quitte le mode Play avant de construire le niveau.");
                return;
            }
            if (!ConfirmerReconstruction(CheminNiveau1)) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            CreerDossier("Assets", "Ranch");
            CreerDossier(DossierRanch, "Genere");
            CreerDossier(DossierGenere, "Materiaux");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Chargés APRÈS NewScene (voir Construire).
            var reglages = ChargerOuCreerReglages();
            var n = ChargerOuCreerNourritures();
            var m = CreerMateriaux();

            // La fin du tutoriel : la parcelle de Walt est à toi, la barrière est ouverte, et le troupeau
            // (taureau, vache, jeune veau) broute l'herbe fraîche de la nouvelle parcelle.
            var carte = ConstruireCarte(m, reglages, n, "ta nouvelle parcelle", barriereOuverte: true, new[]
            {
                (true, new Vector3(-4f, 0f, 2f), Bovin.Sexe.Taureau, false),
                (true, new Vector3(3f, 0f, 4f), Bovin.Sexe.Vache, false),
                (true, new Vector3(0f, 0f, -2f), Bovin.Sexe.Vache, true),
            });

            // L'agence foncière vend des terrains pour l'emplacement libre de la propriété.
            var propriete = ConstruirePropriete(m, reglages, n, carte);
            ConstruireVendeurTerrains(m, reglages, propriete, carte.canvas, carte.positionAgent);
            AjouterOuvrierPresDuJoueur(reglages);

            LierPancartes();
            DonnerHorairesAuxCommercants();
            ConstruireSauvegarde(reglages, n, carte.modele, carte.camionnette, carte.stock);
            EditorSceneManager.SaveScene(scene, CheminNiveau1);
            AssetDatabase.SaveAssets();
            EditorPrefs.SetInt(CleVersionNiveau1, VersionGenerateur);
            Debug.Log($"Ranch : niveau 1 généré ({CheminNiveau1}). Appuie sur Play.");
        }

        // La propriété : le nombre max de terrains, et un modèle (prefab) de terrain par niveau. Un terrain acheté
        // à l'agence attend dans la propriété choisie ; on le pose au PC, où l'on veut dans la zone du ranch.
        static Propriete ConstruirePropriete(Materiaux m, ReglagesRanch reglages, Nourritures n, Carte carte)
        {
            var propriete = new GameObject("Propriete").AddComponent<Propriete>();
            var modeles = ModelesTerrain(m, reglages, n);
            Lier(propriete, "reglages", reglages);
            Regler(propriete, "modelesTerrain", p =>
            {
                p.arraySize = modeles.Length;
                for (int i = 0; i < modeles.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = modeles[i];
            });
            LierModelesPoulailler(propriete);
            Lier(carte.poste, "propriete", propriete);
            return propriete;
        }

        // Le vendeur de terrains et son magasin (un produit par niveau de ReglagesRanch).
        static void ConstruireVendeurTerrains(Materiaux m, ReglagesRanch reglages, Propriete propriete,
            Transform canvas, Vector3 position)
        {
            var menu = new GameObject("MenuTerrains").AddComponent<MenuTerrains>();
            Lier(menu, "reglages", reglages);
            Lier(menu, "propriete", propriete);
            ConstruireMagasin(canvas, menu, "MenuTerrains");
            var modeles = new Paturage[reglages.niveauxTerrain.Length];
            for (int i = 0; i < modeles.Length; i++) modeles[i] = propriete.ModeleTerrain(i + 1);
            var images = PhotographierTerrains(modeles);
            LierImages(menu, "images", images);
            ConstruireVendeur(m, "VendeurTerrains", position, m.feuillage, menu, "Acheter un terrain");
        }

        // Le marchand de bêtes et son magasin (veaux, adultes). La bête achetée apparaît
        // devant l'étal, côté rue, déjà au licol.
        static MenuMarche ConstruireMarchandBetes(Materiaux m, ReglagesRanch reglages, Bovin modele,
            Transform canvas, Vector3 position, out Transform pnj)
        {
            var menu = new GameObject("MenuMarche").AddComponent<MenuMarche>();
            var arrivee = Vide("ArriveeBetes", menu.transform, position + Vector3.right * 3.5f);
            arrivee.rotation = Quaternion.LookRotation(Vector3.right);
            Lier(menu, "reglages", reglages);
            Lier(menu, "modele", modele);
            Lier(menu, "pointArrivee", arrivee);
            ConstruireMagasin(canvas, menu, "MenuMarche");
            LierImages(menu, "images", ImagesBetes());
            var poule = TrouverPrefab("Poule");
            if (poule && poule.GetComponent<Poule>())
            {
                Lier(menu, "modelePoule", poule.GetComponent<Poule>());
                Lier(menu, "imagePoule", Photographier(poule, "Poule"));
            }
            pnj = ConstruireVendeur(m, "MarchandBetes", position, m.robe, menu, "Acheter une bête").transform;
            return menu;
        }

        // Un PNJ derrière son étal, tourné vers la rue (est), qui ouvre son menu avec [E].
        static GameObject ConstruireVendeur(Materiaux m, string nom, Vector3 position, Material habit, MenuPnj menu, string invite)
        {
            var pnj = ConstruirePnj(m, nom, position, position + Vector3.right, habit);
            EtalDuPnj(m, pnj);
            var vendeur = RoleDuPnj<VendeurMenu>(pnj, v => Regler(v, "invite", p => p.stringValue = invite));
            RoleDuPnj<HorairesOuverture>(pnj);
            Lier(vendeur, "menu", menu);
            return pnj;
        }

        // Le chemin de terre du ranch à la ville et quelques arbres sur les bords (loin des passages).
        static void ConstruireDecor(Materiaux m)
        {
            var decor = new GameObject("Decor").transform;
            float debut = PositionGrange.x + 2f, fin = CentreVille.x + LargeurChemin / 2f;
            // Bandes plates sans collider, juste au-dessus du sol : on roule dessus sans rien sentir.
            Bloc(PrimitiveType.Cube, "Chemin", decor, new Vector3((debut + fin) / 2f, 0.01f, ZChemin),
                new Vector3(fin - debut, 0.02f, LargeurChemin), m.terre, false);
            float sud = -48f;
            Bloc(PrimitiveType.Cube, "Rue", decor, new Vector3(CentreVille.x, 0.012f, (ZChemin + LargeurChemin / 2f + sud) / 2f),
                new Vector3(LargeurChemin, 0.02f, ZChemin + LargeurChemin / 2f - sud), m.terre, false);

            // Les arbres : un seul prefab (Prefabs/Decor/Arbre), posé à chaque emplacement.
            foreach (var position in Arbres)
                InstancierPrefab("Arbre", () => ConstruireModeleArbre(m), position, Quaternion.identity, "Decor").SetParent(decor, true);
        }

        static Transform ConstruireModeleArbre(Materiaux m)
        {
            var arbre = new GameObject("Arbre").transform;
            Bloc(PrimitiveType.Cylinder, "Tronc", arbre, new Vector3(0f, 1.2f, 0f), new Vector3(0.4f, 1.2f, 0.4f), m.boisSombre);
            Bloc(PrimitiveType.Sphere, "Feuillage", arbre, new Vector3(0f, 3.2f, 0f), new Vector3(3f, 2.6f, 3f), m.feuillage, false);
            return arbre;
        }

        // Un étal devant un PNJ : comptoir et auvent rouge sur quatre poteaux.
        // Enfant du PNJ : viser le comptoir, c'est viser le PNJ (même [E]).
        static void ConstruireEtal(Materiaux m, Transform pnj)
        {
            var etal = Vide("Etal", pnj, Vector3.zero);
            Bloc(PrimitiveType.Cube, "Comptoir", etal, new Vector3(0f, 0.5f, 0.9f), new Vector3(2.4f, 1f, 0.6f), m.boisRatelier);
            foreach (var (x, z) in new[] { (-1.4f, 1.3f), (1.4f, 1.3f), (-1.4f, -0.7f), (1.4f, -0.7f) })
                Bloc(PrimitiveType.Cube, "Poteau", etal, new Vector3(x, 1.3f, z), new Vector3(0.1f, 2.6f, 0.1f), m.boisSombre);
            Bloc(PrimitiveType.Cube, "Auvent", etal, new Vector3(0f, 2.65f, 0.3f), new Vector3(3.1f, 0.1f, 2.4f), m.toile, false);
        }
    }
}
