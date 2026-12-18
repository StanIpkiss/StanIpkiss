using UnityEngine;

namespace Ranch.Editeur
{
    // LE CAMION À BÊTES, 12 places (2026-12-17, Benjamin : « pour les 12 places on va mettre un camion et non une remorque » ; « je veux un
    // véhicule entier et pas avec une remorque » : la cabine + caisse articulée, refusée). D'UN SEUL BLOC : la cabine au ras de la caisse
    // (3 couloirs de 4, des places de 3,7 m), 17 m. Blockout. Vendu nulle part, seulement dans l'essai de la négociation.
    // Sa caisse est une « Remorque » (porte, bouton, places des bêtes) dont « camion » est réglé : elle ne bouge jamais par rapport à lui.
    // Repère : l'origine au sol, entre les essieux arrière ; l'avant vers +Z.
    static partial class ConstructeurScene
    {
        static GameObject PrefabCamionBetes(Materiaux m, ReglagesRanch reglages) => PrefabModele("CamionBetail", () => ConstruireModeleCamionBetes(m, reglages), DossierVehicules);

        static Transform ConstruireModeleCamionBetes(Materiaux m, ReglagesRanch reglages)
        {
            const float Rayon = 0.5f, Avant = 8.8f, Arriere = -6f, Cab = 10.05f, EssieuAvant = 9.9f;   // (Cab : le milieu de la cabine)
            Material rouge = MateriauExistant("CamionRouge", new Color(0.55f, 0.12f, 0.1f)), noir = MateriauExistant("CamionNoir", new Color(0.12f, 0.12f, 0.13f)),
                     clair = MateriauExistant("CamionJante", new Color(0.62f, 0.63f, 0.65f));
            var racine = new GameObject("CamionBetail");
            var t = racine.transform;
            var modele = Vide("Modele", t, Vector3.zero);                 // les roues dedans : posé sur la route (RouesAuSol)
            var carrosserie = Vide("Carrosserie", modele, Vector3.zero);  // tout le reste : se balance d'un bloc (RemorqueConduite)

            void B(string nom, Vector3 p, Vector3 taille, Material mat, bool solide = false) => Bloc(PrimitiveType.Cube, nom, carrosserie, p, taille, mat, solide);
            B("Chassis", new Vector3(0f, 0.42f, 2.4f), new Vector3(1.2f, 0.24f, 16.6f), noir);
            // la cabine, au ras de la caisse : ouverte devant et sur les côtés (on voit la route)
            B("PlancherCabine", new Vector3(0f, 1.06f, Cab), new Vector3(3.2f, 0.08f, 2f), noir);
            B("FondCabine", new Vector3(0f, 2.1f, 9.06f), new Vector3(3.2f, 2.16f, 0.08f), rouge, true);
            B("ToitCabine", new Vector3(0f, 3.2f, Cab), new Vector3(3.24f, 0.08f, 2.06f), rouge, true);
            B("FaceAvant", new Vector3(0f, 1.2f, 11.06f), new Vector3(3.2f, 1.1f, 0.1f), rouge, true);
            B("Calandre", new Vector3(0f, 1.25f, 11.13f), new Vector3(1.7f, 0.5f, 0.05f), noir);
            B("PareChocs", new Vector3(0f, 0.55f, 11.15f), new Vector3(3.2f, 0.3f, 0.24f), clair, true);
            B("TableauDeBord", new Vector3(0f, 1.64f, 10.8f), new Vector3(3.1f, 0.26f, 0.4f), noir);
            foreach (float cote in new[] { -1f, 1f })
            {
                B("Portiere", new Vector3(cote * 1.6f, 1.4f, Cab), new Vector3(0.07f, 0.8f, 2f), rouge, true);
                B("MontantAvant", new Vector3(cote * 1.58f, 2.45f, 11.04f), new Vector3(0.08f, 1.5f, 0.08f), rouge);
                B("Retroviseur", new Vector3(cote * 1.85f, 2.2f, 11.05f), new Vector3(0.24f, 0.5f, 0.06f), noir);
                B("Phare", new Vector3(cote * 1.25f, 1.1f, 11.13f), new Vector3(0.4f, 0.24f, 0.06f), clair);
                B("Marchepied", new Vector3(cote * 1.5f, 0.6f, 9.2f), new Vector3(0.3f, 0.1f, 0.4f), noir);
            }

            // le volant : un pivot, qui tourne autour de sa colonne
            var volant = Vide("Volant", carrosserie, new Vector3(-0.8f, 1.86f, 10.5f));
            volant.localRotation = Quaternion.Euler(-35f, 0f, 0f);
            Bloc(PrimitiveType.Cylinder, "Cercle", volant, Vector3.zero, new Vector3(0.46f, 0.015f, 0.46f), noir, false);
            Bloc(PrimitiveType.Cube, "Branche", volant, new Vector3(0f, 0.02f, 0f), new Vector3(0.4f, 0.02f, 0.06f), clair, false);

            Transform Roue(string nom, Transform parent, Vector3 p)
            {
                var roue = Bloc(PrimitiveType.Cylinder, nom, parent, p, new Vector3(Rayon * 2f, 0.15f, Rayon * 2f), noir, false).transform;
                roue.localRotation = Quaternion.Euler(0f, 0f, 90f);
                Bloc(PrimitiveType.Cube, "Jante", roue, Vector3.zero, new Vector3(0.62f, 2.06f, 0.16f), clair, false);
                return roue;
            }
            Transform pivotG = Vide("PivotAvantG", modele, new Vector3(-1.5f, Rayon, EssieuAvant)), pivotD = Vide("PivotAvantD", modele, new Vector3(1.5f, Rayon, EssieuAvant));
            var roues = new[] { Roue("RoueAvantG", pivotG, Vector3.zero), Roue("RoueAvantD", pivotD, Vector3.zero),
                                Roue("RoueArriereG1", modele, new Vector3(-2.5f, Rayon, 0.6f)), Roue("RoueArriereD1", modele, new Vector3(2.5f, Rayon, 0.6f)),
                                Roue("RoueArriereG2", modele, new Vector3(-2.5f, Rayon, -0.6f)), Roue("RoueArriereD2", modele, new Vector3(2.5f, Rayon, -0.6f)) };

            var corps = racine.AddComponent<CharacterController>();
            corps.radius = 1.5f;
            corps.height = 3.2f;
            corps.center = new Vector3(0f, 1.6f, 9.7f);
            corps.stepOffset = 0.45f;
            corps.minMoveDistance = 0f;
            var siege = Vide("Siege", t, new Vector3(-0.8f, 0.85f, 9.95f));
            var camion = racine.AddComponent<VehiculeAMoteur>();
            Lier(camion, "reglages", reglages);
            Lier(camion, "siege", siege);
            Regler(camion, "nom", p => p.stringValue = "le camion");
            Regler(camion, "descente", p => p.vector3Value = new Vector3(-2.7f, 0f, 9.95f));
            LierListe(camion, "pivotsBraquage", new[] { pivotG, pivotD });
            LierListe(camion, "roues", roues);
            Lier(camion, "volant", volant);
            // (« empattement » plus court que le vrai, 9,9 m : il tourne plus serré, 8 m de rayon à l'essieu arrière)
            foreach (var (champ, valeur) in new[] { ("rayonRoue", Rayon), ("empattement", 8f), ("braquageMax", 45f), ("vitesseMaxKmh", 70f), ("vitesseMaxArriereKmh", 12f),
                                                    ("accelerationKmh", 11f), ("freinageKmh", 42f), ("lourdeurReprise", 0.04f), ("lourdeurFreinage", 0.015f) })
                Regler(camion, champ, p => p.floatValue = valeur);

            // ───── la caisse ─────
            var caisse = Vide("Caisse", carrosserie, Vector3.zero);
            var attache = Vide("Attache", caisse, new Vector3(0f, 0.55f, Avant));
            caisse.gameObject.AddComponent<BoxCollider>();
            var remorque = caisse.gameObject.AddComponent<Remorque>();
            Lier(remorque, "attache", attache);
            Lier(remorque, "camion", camion);
            Lier(remorque, "carrosserie", carrosserie);
            ConstruireCaisseVan(remorque, m.boisSombre, rouge, m.metal, noir, Avant, Arriere, 4, 3);
            // (ses petites roues de remorque : il a les siennes)
            for (int i = caisse.childCount - 1; i >= 0; i--)
                if (caisse.GetChild(i).name == "Roue") Object.DestroyImmediate(caisse.GetChild(i).gameObject);
            return t;
        }
    }
}
