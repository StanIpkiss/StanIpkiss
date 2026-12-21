using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // LE CAMION DE L'ABATTOIR (2026-12-21, Benjamin : « on doit voir les employés de l'abattoir livrer en ville ») : 6,8 m, une cabine à deux places
    // et une caisse blanche à deux battants à l'arrière. Blockout, comme le camion à bêtes. Script : CamionViande ; Docs/Abattoir.md.
    // Repère : l'origine au sol, sous l'essieu arrière ; l'avant vers +Z.
    static partial class ConstructeurScene
    {
        static GameObject PrefabCamionViande(ReglagesRanch reglages)
        {
            var prefab = PrefabModele("CamionAbattoir", () => ConstruireModeleCamionViande(reglages), DossierVehicules);
            // (créé avant le hayon, 2026-12-21 : on le lui ajoute, sans toucher au reste)
            if (prefab && !new SerializedObject(prefab.GetComponent<CamionViande>()).FindProperty("hayon").objectReferenceValue)
            {
                string chemin = AssetDatabase.GetAssetPath(prefab);
                var ouvert = PrefabUtility.LoadPrefabContents(chemin);
                try
                {
                    AjouterHayon(ouvert.GetComponent<CamionViande>(), ouvert.transform.Find("Modele"));
                    PrefabUtility.SaveAsPrefabAsset(ouvert, chemin);
                }
                finally { PrefabUtility.UnloadPrefabContents(ouvert); }
                prefab = AssetDatabase.LoadAssetAtPath<GameObject>(chemin);
            }
            return prefab;
        }

        // Le plateau qui sort sous l'arrière de la caisse, monte et descend : 1 m de long, étiré par CamionViande.
        static void AjouterHayon(CamionViande camion, Transform modele)
        {
            var pivot = Vide("Hayon", modele, new Vector3(0f, 0.5f, -1.72f));
            Bloc(PrimitiveType.Cube, "Plateau", pivot, new Vector3(0f, -0.025f, -0.5f), new Vector3(1.9f, 0.05f, 1f), MateriauExistant("CamionJante", new Color(0.62f, 0.63f, 0.65f)), false);
            Lier(camion, "hayon", pivot);
        }

        // Le transpalette : l'origine au sol sous la poignée, les fourches vers +Z.
        static GameObject PrefabTranspalette() => PrefabModele("Transpalette", () =>
        {
            Material jaune = MateriauExistant("TranspaletteJaune", new Color(0.86f, 0.62f, 0.12f)), noir = MateriauExistant("CamionNoir", new Color(0.12f, 0.12f, 0.13f));
            var racine = new GameObject("Transpalette");
            var t = racine.transform;
            void B(string nom, Transform parent, Vector3 p, Vector3 taille, Material mat) => Bloc(PrimitiveType.Cube, nom, parent, p, taille, mat, false);
            var fourches = Vide("Fourches", t, Vector3.zero);
            foreach (float cote in new[] { -0.28f, 0.28f })
            {
                B("Fourche", fourches, new Vector3(cote, 0.055f, 0.95f), new Vector3(0.16f, 0.04f, 1.2f), jaune);
                B("Galet", t, new Vector3(cote, 0.03f, 1.42f), new Vector3(0.1f, 0.06f, 0.08f), noir);
            }
            B("Tête", fourches, new Vector3(0f, 0.22f, 0.24f), new Vector3(0.6f, 0.34f, 0.1f), jaune);
            B("Pompe", t, new Vector3(0f, 0.32f, 0.14f), new Vector3(0.14f, 0.44f, 0.12f), noir);
            B("Roue", t, new Vector3(0f, 0.09f, 0.14f), new Vector3(0.2f, 0.18f, 0.18f), noir);
            // le timon penché vers celui qui pousse, et sa poignée
            Vector3 bas = new Vector3(0f, 0.45f, 0.15f), haut = new Vector3(0f, 1.02f, 0f);
            var timon = Bloc(PrimitiveType.Cube, "Timon", t, (bas + haut) / 2f, new Vector3(0.05f, (haut - bas).magnitude, 0.05f), noir, false).transform;
            timon.localRotation = Quaternion.FromToRotation(Vector3.up, haut - bas);
            B("Poignée", t, haut, new Vector3(0.44f, 0.045f, 0.045f), jaune);
            var transpalette = racine.AddComponent<Transpalette>();
            Lier(transpalette, "fourches", fourches);
            // (les poignets, un peu en arrière de la barre)
            Lier(transpalette, "poigneeGauche", Vide("Main gauche", t, new Vector3(-0.16f, 1.04f, -0.07f)));
            Lier(transpalette, "poigneeDroite", Vide("Main droite", t, new Vector3(0.16f, 1.04f, -0.07f)));
            return t;
        }, DossierVehicules);

        // La palette (1,2 × 1,3 m) : trois patins entre lesquels passent les fourches, des planches, et ses caisses (2 × 3 par couche).
        static GameObject PrefabPalette() => PrefabModele("PaletteCaisses", () =>
        {
            Material bois = MateriauExistant("PaletteBois", new Color(0.58f, 0.43f, 0.27f));
            var racine = new GameObject("PaletteCaisses");
            var t = racine.transform;
            foreach (float x in new[] { -0.55f, 0f, 0.55f }) Bloc(PrimitiveType.Cube, "Patin", t, new Vector3(x, 0.045f, 0f), new Vector3(0.1f, 0.09f, Palette.Longueur), bois, false);
            for (int i = 0; i < 6; i++) Bloc(PrimitiveType.Cube, "Planche", t, new Vector3(0f, 0.105f, -0.56f + i * 0.224f), new Vector3(Palette.Largeur, 0.03f, 0.17f), bois, false);
            var pile = PileDeCaisses("Caisses", t, new Vector3(0f, 0.12f, 0f), Quaternion.identity, 2);
            Regler(pile, "profondeur", p => p.intValue = 3);
            var solide = racine.AddComponent<BoxCollider>();
            solide.center = new Vector3(0f, 0.35f, 0f);
            solide.size = new Vector3(Palette.Largeur, 0.7f, Palette.Longueur);
            var palette = racine.AddComponent<Palette>();
            Lier(palette, "pile", pile);
            Lier(palette, "solide", solide);
            return t;
        }, DossierVehicules);

        static Transform ConstruireModeleCamionViande(ReglagesRanch reglages)
        {
            const float Rayon = 0.42f, EssieuAvant = 3.9f, Fond = -1.7f, Devant = 2.9f, Plancher = 0.95f, Haut = 3.2f;   // (Fond, Devant : la caisse)
            Material blanc = MateriauExistant("CamionBlanc", new Color(0.88f, 0.89f, 0.88f)), noir = MateriauExistant("CamionNoir", new Color(0.12f, 0.12f, 0.13f)),
                     clair = MateriauExistant("CamionJante", new Color(0.62f, 0.63f, 0.65f));
            var racine = new GameObject("CamionAbattoir");
            var t = racine.transform;
            var modele = Vide("Modele", t, Vector3.zero);   // (posé sur la route : RouesAuSol)

            void B(string nom, Vector3 p, Vector3 taille, Material mat, bool solide = false) => Bloc(PrimitiveType.Cube, nom, modele, p, taille, mat, solide);
            B("Chassis", new Vector3(0f, 0.62f, 1.6f), new Vector3(1f, 0.2f, 6.4f), noir);
            // la caisse : ouverte à l'arrière, les battants la ferment
            float longueur = Devant - Fond, milieu = (Devant + Fond) / 2f, hauteur = Haut - Plancher;
            B("Plancher", new Vector3(0f, Plancher - 0.05f, milieu), new Vector3(2.2f, 0.1f, longueur), clair, true);
            B("Toit", new Vector3(0f, Haut, milieu), new Vector3(2.26f, 0.08f, longueur + 0.04f), blanc, true);
            B("Fond de la caisse", new Vector3(0f, Plancher + hauteur / 2f, Devant), new Vector3(2.2f, hauteur, 0.08f), blanc, true);
            foreach (float cote in new[] { -1f, 1f })
            {
                B("Côté", new Vector3(cote * 1.1f, Plancher + hauteur / 2f, milieu), new Vector3(0.07f, hauteur, longueur), blanc, true);
                B("Feu arrière", new Vector3(cote * 0.95f, 0.78f, Fond - 0.02f), new Vector3(0.2f, 0.12f, 0.05f), MateriauExistant("CamionRouge", new Color(0.55f, 0.12f, 0.1f)));
            }
            B("Pare-chocs arrière", new Vector3(0f, 0.55f, Fond - 0.02f), new Vector3(2f, 0.12f, 0.1f), noir);

            Transform Battant(string nom, float cote)
            {
                var pivot = Vide(nom, modele, new Vector3(cote * 1.1f, Plancher, Fond));
                Bloc(PrimitiveType.Cube, "Panneau", pivot, new Vector3(-cote * 0.545f, hauteur / 2f, 0f), new Vector3(1.08f, hauteur - 0.06f, 0.06f), blanc, false);
                Bloc(PrimitiveType.Cube, "Barre", pivot, new Vector3(-cote * 0.95f, hauteur / 2f, -0.05f), new Vector3(0.04f, hauteur - 0.3f, 0.04f), clair, false);
                return pivot;
            }
            Transform gauche = Battant("Battant gauche", -1f), droit = Battant("Battant droit", 1f);

            // la cabine : ouverte devant et sur les côtés, comme le camion à bêtes (on voit les deux hommes)
            const float Cab = 4.05f;
            B("Plancher de la cabine", new Vector3(0f, 0.86f, Cab), new Vector3(2f, 0.08f, 2f), noir);
            B("Dos de la cabine", new Vector3(0f, 1.75f, 3.07f), new Vector3(2f, 1.7f, 0.08f), blanc, true);
            B("Toit de la cabine", new Vector3(0f, 2.62f, Cab), new Vector3(2.04f, 0.08f, 2.02f), blanc, true);
            B("Face avant", new Vector3(0f, 1.05f, 5.03f), new Vector3(2f, 0.9f, 0.08f), blanc, true);
            B("Calandre", new Vector3(0f, 1.05f, 5.08f), new Vector3(1.1f, 0.36f, 0.04f), noir);
            B("Pare-chocs avant", new Vector3(0f, 0.55f, 5.08f), new Vector3(2.06f, 0.26f, 0.18f), clair, true);
            B("Tableau de bord", new Vector3(0f, 1.42f, 4.8f), new Vector3(1.94f, 0.2f, 0.36f), noir);
            B("Banquette", new Vector3(0f, 1.05f, 3.55f), new Vector3(1.8f, 0.3f, 0.6f), noir);
            foreach (float cote in new[] { -1f, 1f })
            {
                B("Portière", new Vector3(cote * 1f, 1.2f, Cab), new Vector3(0.06f, 0.66f, 1.9f), blanc, true);
                B("Montant", new Vector3(cote * 0.98f, 2.05f, 5f), new Vector3(0.07f, 1.1f, 0.07f), blanc);
                B("Phare", new Vector3(cote * 0.78f, 1.02f, 5.08f), new Vector3(0.3f, 0.2f, 0.05f), clair);
                B("Rétroviseur", new Vector3(cote * 1.16f, 1.95f, 4.95f), new Vector3(0.18f, 0.34f, 0.05f), noir);
            }
            var volant = Vide("Volant", modele, new Vector3(-0.48f, 1.7f, 4.4f));
            volant.localRotation = Quaternion.Euler(-35f, 0f, 0f);
            Bloc(PrimitiveType.Cylinder, "Cercle", volant, Vector3.zero, new Vector3(0.42f, 0.015f, 0.42f), noir, false);
            Bloc(PrimitiveType.Cube, "Branche", volant, new Vector3(0f, 0.02f, 0f), new Vector3(0.36f, 0.02f, 0.05f), clair, false);

            Transform Roue(string nom, Transform parent, Vector3 p)
            {
                var roue = Bloc(PrimitiveType.Cylinder, nom, parent, p, new Vector3(Rayon * 2f, 0.13f, Rayon * 2f), noir, false).transform;
                roue.localRotation = Quaternion.Euler(0f, 0f, 90f);
                Bloc(PrimitiveType.Cube, "Jante", roue, Vector3.zero, new Vector3(0.6f, 2.06f, 0.16f), clair, false);
                return roue;
            }
            Transform pivotG = Vide("PivotAvantG", modele, new Vector3(-0.9f, Rayon, EssieuAvant)), pivotD = Vide("PivotAvantD", modele, new Vector3(0.9f, Rayon, EssieuAvant));
            var roues = new[] { Roue("RoueAvantG", pivotG, Vector3.zero), Roue("RoueAvantD", pivotD, Vector3.zero),
                                Roue("RoueArriereG", modele, new Vector3(-0.92f, Rayon, 0f)), Roue("RoueArriereD", modele, new Vector3(0.92f, Rayon, 0f)) };

            var corps = racine.AddComponent<CharacterController>();
            corps.radius = 1f;
            corps.height = 2.5f;
            corps.center = new Vector3(0f, 1.3f, 3.9f);
            corps.stepOffset = 0.4f;
            corps.minMoveDistance = 0f;
            var camion = racine.AddComponent<VehiculeAMoteur>();
            Lier(camion, "reglages", reglages);
            Lier(camion, "siege", Vide("Siege", t, new Vector3(-0.48f, 0.75f, 3.85f)));
            Regler(camion, "nom", p => p.stringValue = "le camion de l'abattoir");
            Regler(camion, "descente", p => p.vector3Value = new Vector3(-1.9f, 0f, 3.9f));
            LierListe(camion, "pivotsBraquage", new[] { pivotG, pivotD });
            LierListe(camion, "roues", roues);
            Lier(camion, "volant", volant);
            foreach (var (champ, valeur) in new[] { ("rayonRoue", Rayon), ("empattement", EssieuAvant), ("braquageMax", 42f), ("vitesseMaxKmh", 60f), ("vitesseMaxArriereKmh", 12f),
                                                    ("accelerationKmh", 10f), ("freinageKmh", 40f) })
                Regler(camion, champ, p => p.floatValue = valeur);
            // il regarde devant lui à sa taille
            var pilote = racine.AddComponent<PiloteTrajet>();
            Regler(pilote, "demiLargeur", p => p.floatValue = 1.2f);
            Regler(pilote, "avant", p => p.floatValue = 5.2f);

            var viande = racine.AddComponent<CamionViande>();
            Lier(viande, "battantGauche", gauche);
            AjouterHayon(viande, modele);
            Lier(viande, "battantDroit", droit);
            Lier(viande, "pile", PileDeCaisses("Caisses", modele, new Vector3(0f, Plancher, -1.3f), Quaternion.Euler(0f, 180f, 0f), 3));
            Lier(viande, "assiseChauffeur", Vide("Assise du chauffeur", modele, new Vector3(-0.48f, 1.32f, 3.7f)));
            Lier(viande, "assiseAide", Vide("Assise de l'aide", modele, new Vector3(0.48f, 1.32f, 3.7f)));
            Lier(viande, "mainGauche", Vide("Main gauche", modele, new Vector3(-0.66f, 1.7f, 4.38f)));
            Lier(viande, "mainDroite", Vide("Main droite", modele, new Vector3(-0.3f, 1.7f, 4.38f)));
            return t;
        }

        // Une pile vide, aux couleurs des deux marques (les cartons des barquettes de la vitrine).
        static PileCaisses PileDeCaisses(string nom, Transform parent, Vector3 position, Quaternion rotation, int largeur)
        {
            var pile = Vide(nom, parent, position).gameObject.AddComponent<PileCaisses>();
            pile.transform.localRotation = rotation;
            Regler(pile, "largeur", p => p.intValue = largeur);
            Lier(pile, "caisseJoueur", MateriauExistant("EtiquetteJoueur", new Color(0.16f, 0.36f, 0.72f)));
            Lier(pile, "caisseHill", MateriauExistant("EtiquetteHill", new Color(0.5f, 0.12f, 0.1f)));
            return pile;
        }
    }
}
