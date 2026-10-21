using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // La ferme de Stanley, le père de John : là où commence le jeu, dans la carte principale (le tutoriel n'en
    // ouvrira qu'une partie). Une toute petite ferme, rien que des poules : sa maison (le PC, l'armoire, le lit), un
    // petit poulailler et ses poules, la source, et Stanley devant chez lui. Réutilise les prefabs du jeu.
    public static partial class ConstructeurScene
    {
        // Plan de la ferme (repère : le centre de la cour, nord = +Z) : la maison à l'ouest, le poulailler à l'est, la
        // source au sud-est ; John arrive au sud, par la route.
        static readonly Vector3 MaisonDansFerme = new Vector3(-7f, 0f, 3f);
        static readonly Vector3 PoulaillerDansFerme = new Vector3(6f, 0f, 4f);
        static readonly Vector3 SourceDansFerme = new Vector3(7f, 0f, -5f);
        static readonly Vector3 StanleyDansFerme = new Vector3(-4.5f, 0f, -5.5f);
        static readonly Vector3 JohnDansFerme = new Vector3(0f, 0.05f, -11f);
        static readonly Vector2 TailleFermeStanley = new Vector2(30f, 24f);
        // La maison (prefab MaisonStanley) : plus grande que celle du ranch, avec un porche ; le lit dans son repère,
        // contre le mur du fond, à gauche de la porte.
        const float LargeurMaisonStanley = 9f, ProfondeurMaisonStanley = 7f;
        static readonly Vector3 LitDansMaisonStanley = new Vector3(-3f, 0f, -2.35f);
        // La clôture blanche autour de la ferme (repère de la ferme) et sa barrière au sud, face à la route.
        static readonly Vector2 ClotureFermeStanley = new Vector2(34f, 28f);
        // Les poules, dans l'enclos du poulailler (repère du poulailler : la cabane est au fond, vers +Z).
        static readonly Vector3[] PoulesStanley =
        {
            new Vector3(-0.7f, 0f, -0.8f), new Vector3(0.7f, 0f, -0.8f), new Vector3(-0.6f, 0f, 0f), new Vector3(0.6f, 0f, 0f),
        };

        // Où John commence, pour une ferme centrée sur « centre ».
        static Vector3 DepartJohn(Vector3 centre) => centre + JohnDansFerme;

        // La ferme centrée sur « centre ». À construire après le joueur et son interface (le lit s'y branche).
        static void ConstruireFermeStanley(Materiaux m, ReglagesRanch reglages, Temps temps, Transform canvas, Vector3 centre)
        {
            // La maison de Stanley (prefab MaisonStanley : la maison du ranch en plus grand, avec un porche ; le PC,
            // l'armoire sur le porche, le lit), la porte vers la cour.
            var maison = InstancierPrefab("MaisonStanley", () => ConstruireModeleMaison(m, reglages, "MaisonStanley",
                    LargeurMaisonStanley, ProfondeurMaisonStanley, true), centre + MaisonDansFerme, Quaternion.LookRotation(Vector3.back), DossierFerme);
            maison.name = "MaisonStanley";
            var poste = maison.GetComponentInChildren<PosteDeGestion>();
            Lier(poste, "zone", ConstruireZoneRanch(m, centre, TailleFermeStanley));
            ConstruireInventairePC(new Carte { canvas = canvas, poste = poste });
            ConstruireLit(temps, maison, LitDansMaisonStanley, Quaternion.identity);
            ConstruireClotureFerme(centre);

            ConstruirePoulaillerStanley(reglages, centre + PoulaillerDansFerme);
            ConstruireSource(m, reglages, centre + SourceDansFerme);
            // Stanley, devant chez lui, tourné vers la cour où arrive John.
            ConstruirePnj(m, "Stanley", centre + StanleyDansFerme, DepartJohn(centre), m.toile);
        }

        // La clôture blanche autour de la ferme, et au milieu du côté sud (vers la route) une barrière de pâturage
        // (prefab Barriere, fermée au départ) entre deux grands poteaux.
        static void ConstruireClotureFerme(Vector3 centre)
        {
            var cloture = new GameObject("ClotureFerme").transform;
            cloture.position = centre;
            var blanc = MateriauExistant("ClotureBlanche", new Color(0.95f, 0.95f, 0.93f));
            float x = ClotureFermeStanley.x / 2f, z = ClotureFermeStanley.y / 2f;
            Troncon(cloture, new Vector3(-x, 0f, z), new Vector3(x, 0f, z), blanc);
            Troncon(cloture, new Vector3(-x, 0f, -z), new Vector3(-x, 0f, z), blanc);
            Troncon(cloture, new Vector3(x, 0f, -z), new Vector3(x, 0f, z), blanc);
            Vector3 a = new Vector3(-x, 0f, -z), b = new Vector3(x, 0f, -z), milieu = (a + b) / 2f;
            Vector3 demi = Vector3.right * (LargeurPortail / 2f);
            Troncon(cloture, a, milieu - demi, blanc);
            Troncon(cloture, milieu + demi, b, blanc);
            var bois = MateriauExistant("BoisSombre", new Color(0.33f, 0.21f, 0.12f));
            foreach (var poteau in new[] { milieu - demi, milieu + demi })
                Bloc(PrimitiveType.Cube, "PoteauBarriere", cloture, poteau + Vector3.up * 1.1f, new Vector3(0.25f, 2.2f, 0.25f), bois);
            AjouterBarriereOuverture(cloture, milieu + demi, b - a);
        }

        // Les champs de Stanley (ChampsStanleyCarte), juste au nord de sa cour, en décor (plan de Benjamin, 2026-10-16) : un
        // enclos de clôture blanche avec deux entrées au sud (les chemins de PistesCarte y arrivent), un champ labouré à
        // l'ouest (des sillons du nord au sud), une cour de terre à l'est avec la grange rouge, un silo et une remise.
        static void ConstruireChampsStanley(Transform parent)
        {
            var lieu = ChampsStanleyCarte;
            var champs = Vide(lieu.nom, parent, Vector3.zero);
            champs.position = lieu.Centre;
            float x = lieu.Taille.x / 2f - 1f, z = lieu.Taille.y / 2f - 1f;
            var blanc = MateriauExistant("ClotureBlanche", new Color(0.95f, 0.95f, 0.93f));
            // Les entrées (des trous de 5 m au sud), en face des chemins : plan x 366 et 414.
            float entreeOuest = 366f - lieu.CentrePlan.x, entreeEst = 414f - lieu.CentrePlan.x;
            Troncon(champs, new Vector3(-x, 0f, z), new Vector3(x, 0f, z), blanc);
            Troncon(champs, new Vector3(-x, 0f, -z), new Vector3(-x, 0f, z), blanc);
            Troncon(champs, new Vector3(x, 0f, -z), new Vector3(x, 0f, z), blanc);
            Troncon(champs, new Vector3(-x, 0f, -z), new Vector3(entreeOuest - 2.5f, 0f, -z), blanc);
            Troncon(champs, new Vector3(entreeOuest + 2.5f, 0f, -z), new Vector3(entreeEst - 2.5f, 0f, -z), blanc);
            Troncon(champs, new Vector3(entreeEst + 2.5f, 0f, -z), new Vector3(x, 0f, -z), blanc);

            // Le champ : de la terre labourée et ses sillons, à l'ouest.
            var terre = MateriauExistant("TerreLabouree", new Color(0.4f, 0.29f, 0.19f));
            var sillon = MateriauExistant("SillonChamp", new Color(0.3f, 0.21f, 0.13f));
            float champOuest = -x + 3f, champEst = 9f, champSud = -z + 4f, champNord = z - 3f;
            Bloc(PrimitiveType.Cube, "Champ", champs, new Vector3((champOuest + champEst) / 2f, 0.03f, (champSud + champNord) / 2f),
                new Vector3(champEst - champOuest, 0.06f, champNord - champSud), terre, false);
            for (float sx = champOuest + 1f; sx < champEst - 0.5f; sx += 2f)
                Bloc(PrimitiveType.Cube, "Sillon", champs, new Vector3(sx, 0.1f, (champSud + champNord) / 2f),
                    new Vector3(0.7f, 0.14f, champNord - champSud - 1f), sillon, false);

            // La cour de terre battue à l'est, la grange (porte vers le sud), le silo, la remise.
            var cour = MateriauExistant("TerreBattue", new Color(0.55f, 0.45f, 0.33f));
            Bloc(PrimitiveType.Cube, "Cour", champs, new Vector3((champEst + 2f + x) / 2f, 0.025f, 0f), new Vector3(x - champEst - 2f, 0.05f, 2f * z), cour, false);
            Vector3 Point(float lx, float lz) => champs.TransformPoint(new Vector3(lx, 0f, lz));
            var sud = Quaternion.Euler(0f, 180f, 0f);
            InstancierPrefab("GrangeRouge", ConstruireModeleGrangeRouge, Point(24f, 10f), sud, DossierFerme).SetParent(champs, true);
            InstancierPrefab("SiloFerme", ConstruireModeleSiloFerme, Point(13.5f, 18f), Quaternion.identity, DossierFerme).SetParent(champs, true);
            InstancierPrefab("Remise", ConstruireModeleRemise, Point(25f, -14f), sud, DossierFerme).SetParent(champs, true);
        }

        // Un silo à grain de ferme : une tour de tôle de 4 m de diamètre et 11 m de haut, son toit en dôme.
        static Transform ConstruireModeleSiloFerme()
        {
            var racine = new GameObject("SiloFerme").transform;
            var tole = MatGrisMetal;
            Bloc(PrimitiveType.Cylinder, "Tour", racine, new Vector3(0f, 5.5f, 0f), new Vector3(4f, 5.5f, 4f), tole);
            Bloc(PrimitiveType.Sphere, "Dome", racine, new Vector3(0f, 11f, 0f), new Vector3(4f, 2f, 4f), tole, false);
            return racine;
        }

        // Une remise en bois (8 × 6 m), la porte vers +Z.
        static Transform ConstruireModeleRemise() => ConstruireModeleMaisonSimple("Remise", new Vector3(8f, 3.2f, 6f),
            MateriauExistant("BoisDelave", new Color(0.55f, 0.52f, 0.47f)), MateriauExistant("ToitGrangeSombre", new Color(0.25f, 0.22f, 0.2f)), 25f);

        // Le petit poulailler (prefab PoulaillerPetit : enclos, cabane, nids, mangeoire, abreuvoir, coffre) et ses
        // poules. Les prefabs manquants sont d'abord créés (Ranch > Créer les prefabs des poules et poulaillers).
        static void ConstruirePoulaillerStanley(ReglagesRanch reglages, Vector3 position)
        {
            if (!TrouverPrefab(Poulaillers[0].nom) || !TrouverPrefab("Poule")) CreerPrefabsPoules();
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(TrouverPrefab(Poulaillers[0].nom));
            instance.transform.SetPositionAndRotation(position, Quaternion.identity);
            var poulailler = instance.GetComponent<Poulailler>();

            var modelePoule = ConstruirePrefabPoule(reglages);
            // Pas plus de poules que le poulailler n'en accueille (« Max Poules » sur son prefab) : une poule en trop
            // resterait dehors, sans manger ni boire.
            int nombre = poulailler ? Mathf.Min(PoulesStanley.Length, poulailler.MaxPoules) : PoulesStanley.Length;
            for (int i = 0; i < nombre; i++)
            {
                var place = PoulesStanley[i];
                var poule = (GameObject)PrefabUtility.InstantiatePrefab(modelePoule.gameObject);
                poule.transform.SetPositionAndRotation(instance.transform.TransformPoint(place), Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
                if (poulailler) Lier(poule.GetComponent<Poule>(), "poulailler", poulailler);
            }
        }
    }
}
