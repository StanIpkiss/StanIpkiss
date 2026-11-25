using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Les rangements : un seul coffre (prefab Stockage/Coffre, créé une fois, jamais écrasé). Chaque poulailler et chaque
    // pâturage en a un, dont le nombre de cases est réglé sur leur prefab (sur le coffre, « Nombre Cases ») : selon la
    // taille du poulailler (4, 6, 8) et le niveau du pâturage (4 à 12). Le coffre d'un poulailler est accroché dehors
    // contre son grillage de gauche, au niveau de la cabane ; celui d'un pâturage, dehors à gauche de son entrée.
    // Pour les poulaillers et pâturages d'avant les coffres : Migrations/AjoutCoffresPoulaillers et AjoutCoffresPaturages.
    public static partial class ConstructeurScene
    {
        const string DossierStockage = "Stockage", PrefabCoffreUnique = "Coffre";
        const float HauteurCoffre = 0.34f, ProfondeurCoffre = 0.3f, EpaisseurCouvercle = 0.06f, LargeurCoffre = 0.6f;

        // Les cases de départ du coffre, dans l'ordre des poulaillers (petit, moyen, grand) et des niveaux de terrain (1 à 4).
        static readonly int[] CasesCoffresPoulaillers = { 4, 6, 8 };
        static readonly int[] CasesCoffresPaturages = { 4, 8, 10, 12 };

        static int CasesCoffrePaturage(int niveau) => CasesCoffresPaturages[Mathf.Clamp(niveau, 1, CasesCoffresPaturages.Length) - 1];

        // Le prefab du coffre (créé s'il n'existe pas ; « faits » reçoit son nom s'il est créé).
        static GameObject PrefabCoffre(List<string> faits = null)
        {
            if (faits != null && !TrouverPrefab(PrefabCoffreUnique)) faits.Add(PrefabCoffreUnique);
            return PrefabModele(PrefabCoffreUnique, ConstruireModeleCoffre, DossierStockage);
        }

        // Le coffre posé sur son emplacement, avec son nombre de cases (réglé sur cette instance).
        static void PoserCoffre(Transform emplacement, GameObject modele, int cases)
        {
            var coffre = (GameObject)PrefabUtility.InstantiatePrefab(modele, emplacement);
            coffre.name = modele.name;
            Regler(coffre.GetComponent<Coffre>(), "nombreCases", p => p.intValue = cases);
        }

        // Le coffre du pâturage : dehors, contre la clôture sud, à gauche de l'entrée (en face de la pancarte, à droite),
        // à hauteur de main entre les deux lisses, l'avant vers l'extérieur.
        static void AjouterCoffrePaturage(Transform paturage, Vector2 taille, GameObject modele, int cases)
        {
            var emplacement = Vide("EmplacementCoffre", paturage,
                new Vector3(-(LargeurPortail / 2f + 1.2f), 0.55f, -taille.y / 2f - 0.1f));
            emplacement.localRotation = Quaternion.Euler(0f, 180f, 0f);
            PoserCoffre(emplacement, modele, cases);
        }

        // Le coffre d'un box à cheval (2026-11-25, Benjamin : « j'ai oublié de mettre des coffres sur les box, 1 par box ») : sur la façade, côté
        // allée, à droite de la porte (la fiche du cheval est à gauche), à hauteur de main, l'avant vers l'allée ; assez en avant pour que le
        // vantail ouvert coulisse derrière lui. Rien si le box en a déjà un.
        const int CasesCoffreBox = 6;

        static bool AjouterCoffreDeBox(Transform box, GameObject modele)
        {
            if (box.Find("EmplacementCoffre")) return false;
            PoserCoffre(Vide("EmplacementCoffre", box, new Vector3(1.525f, 0.55f, ProfondeurBox / 2f + 0.1f)), modele, CasesCoffreBox);
            return true;
        }

        // Le prefab du box reçoit son coffre (toutes les écuries le montrent aussitôt).
        static bool AjouterCoffresAuxBox()
        {
            var prefab = TrouverPrefab(PrefabBoxEcurie);
            if (!prefab) { Debug.LogWarning("Ranch : pas de prefab BoxEcurie : aucun coffre ajouté."); return false; }
            var modele = PrefabCoffre();
            bool change = false;
            ModifierPrefab(AssetDatabase.GetAssetPath(prefab), contenu => change = AjouterCoffreDeBox(contenu.transform, modele));
            if (change) Debug.Log("Ranch : un coffre ajouté au prefab BoxEcurie (un par box, dans toutes les écuries).");
            return change;
        }

        // Une caisse en bois cerclée de fer, posée sur deux équerres (pivot : en bas, au milieu du dos, le côté accroché ;
        // l'avant vers +Z). Le couvercle tourne autour de sa charnière, en haut du dos.
        static Transform ConstruireModeleCoffre()
        {
            const string nom = PrefabCoffreUnique;
            const int cases = 6;
            const float largeur = LargeurCoffre;
            var bois = MateriauExistant("BoisCoffre", new Color(0.55f, 0.36f, 0.2f));
            var fer = MateriauExistant("Metal", new Color(0.55f, 0.57f, 0.6f));
            const float Epaisseur = 0.025f, P = ProfondeurCoffre;
            float caisse = HauteurCoffre - EpaisseurCouvercle;

            var racine = new GameObject(nom);
            var t = racine.transform;
            Bloc(PrimitiveType.Cube, "Fond", t, new Vector3(0f, Epaisseur / 2f, P / 2f), new Vector3(largeur, Epaisseur, P), bois, false);
            Bloc(PrimitiveType.Cube, "Dos", t, new Vector3(0f, caisse / 2f, Epaisseur / 2f), new Vector3(largeur, caisse, Epaisseur), bois, false);
            Bloc(PrimitiveType.Cube, "Devant", t, new Vector3(0f, caisse / 2f, P - Epaisseur / 2f), new Vector3(largeur, caisse, Epaisseur), bois, false);
            foreach (var x in new[] { -1f, 1f })
            {
                Bloc(PrimitiveType.Cube, "Cote", t, new Vector3(x * (largeur - Epaisseur) / 2f, caisse / 2f, P / 2f),
                    new Vector3(Epaisseur, caisse, P - 2f * Epaisseur), bois, false);
                // Les cerclages de fer sur l'avant, et les équerres qui le tiennent contre le grillage.
                Bloc(PrimitiveType.Cube, "Cerclage", t, new Vector3(x * largeur * 0.3f, caisse / 2f, P + 0.003f),
                    new Vector3(0.03f, caisse, 0.006f), fer, false);
                Bloc(PrimitiveType.Cube, "Equerre", t, new Vector3(x * (largeur / 2f - 0.06f), -0.05f, 0.06f),
                    new Vector3(0.03f, 0.1f, 0.12f), fer, false);
            }

            var couvercle = Vide("Couvercle", t, new Vector3(0f, caisse, 0f));
            Bloc(PrimitiveType.Cube, "Dessus", couvercle, new Vector3(0f, EpaisseurCouvercle / 2f, P / 2f),
                new Vector3(largeur + 0.02f, EpaisseurCouvercle, P + 0.02f), bois, false);
            Bloc(PrimitiveType.Cube, "Fermoir", couvercle, new Vector3(0f, 0f, P + 0.013f), new Vector3(0.06f, 0.07f, 0.008f), fer, false);

            var prise = racine.AddComponent<BoxCollider>();
            prise.center = new Vector3(0f, HauteurCoffre / 2f, P / 2f);
            prise.size = new Vector3(largeur, HauteurCoffre, P);

            var coffre = racine.AddComponent<Coffre>();
            Regler(coffre, "nom", p => p.stringValue = "Coffre");
            Regler(coffre, "nombreCases", p => p.intValue = cases);
            Lier(coffre, "couvercle", couvercle);
            return t;
        }

        // ───── L'armoire de la maison (où les salariés prennent leur matériel) ─────

        const string PrefabArmoire = "Armoire";
        // Dehors, contre la façade de la maison, à droite de la porte (la fenêtre est à gauche), dans le repère de la maison.
        static readonly Vector3 ArmoireDansMaison = new Vector3(1.8f, 0f, 2.575f);

        static GameObject PrefabDeLArmoire() => PrefabModele(PrefabArmoire, ConstruireModeleArmoire, DossierStockage);

        // Une armoire en bois sur un socle (pivot : en bas, au milieu du dos ; l'avant vers +Z), deux portes qui pivotent
        // sur leurs gonds (bords extérieurs), une étagère dedans.
        static Transform ConstruireModeleArmoire()
        {
            var bois = MateriauExistant("BoisArmoire", new Color(0.5f, 0.32f, 0.18f));
            var sombre = MateriauExistant("BoisSombre", new Color(0.33f, 0.21f, 0.12f));
            var fer = MateriauExistant("Metal", new Color(0.55f, 0.57f, 0.6f));
            const float L = 1f, H = 1.9f, P = 0.5f, E = 0.03f;
            var racine = new GameObject(PrefabArmoire);
            var t = racine.transform;
            Bloc(PrimitiveType.Cube, "Socle", t, new Vector3(0f, 0.04f, P / 2f), new Vector3(L, 0.08f, P), sombre, false);
            Bloc(PrimitiveType.Cube, "Dos", t, new Vector3(0f, H / 2f, E / 2f), new Vector3(L, H, E), bois, false);
            foreach (var x in new[] { -1f, 1f })
                Bloc(PrimitiveType.Cube, "Cote", t, new Vector3(x * (L - E) / 2f, H / 2f, P / 2f), new Vector3(E, H, P), bois, false);
            Bloc(PrimitiveType.Cube, "Dessus", t, new Vector3(0f, H - E / 2f, P / 2f), new Vector3(L, E, P), bois, false);
            Bloc(PrimitiveType.Cube, "Corniche", t, new Vector3(0f, H + 0.03f, P / 2f + 0.02f), new Vector3(L + 0.08f, 0.06f, P + 0.06f), sombre, false);
            Bloc(PrimitiveType.Cube, "Etagere", t, new Vector3(0f, H * 0.5f, P / 2f), new Vector3(L - 2f * E, E, P - E), bois, false);

            // Les portes : chacune sur un pivot aux gonds (bord extérieur, devant), le battant vers le milieu.
            Transform Porte(string nom, float cote)
            {
                var gonds = Vide(nom, t, new Vector3(cote * L / 2f, 0f, P));
                Bloc(PrimitiveType.Cube, "Battant", gonds, new Vector3(-cote * L / 4f, H / 2f + 0.03f, -E / 2f), new Vector3(L / 2f - 0.01f, H - 0.14f, E), bois, false);
                Bloc(PrimitiveType.Cube, "Poignee", gonds, new Vector3(-cote * (L / 2f - 0.07f), H * 0.52f, 0.015f), new Vector3(0.025f, 0.12f, 0.025f), fer, false);
                return gonds;
            }
            var gauche = Porte("PorteGauche", -1f);
            var droite = Porte("PorteDroite", 1f);

            var prise = racine.AddComponent<BoxCollider>();
            prise.center = new Vector3(0f, H / 2f, P / 2f);
            prise.size = new Vector3(L, H, P);

            var armoire = racine.AddComponent<Armoire>();
            Regler(armoire, "nom", p => p.stringValue = "Armoire");
            Regler(armoire, "nombreCases", p => p.intValue = 8);
            Lier(armoire, "porteGauche", gauche);
            Lier(armoire, "porteDroite", droite);
            return t;
        }

        // L'armoire contre la maison (« maison » : la racine du modèle de la maison), sur son emplacement.
        static void AjouterArmoire(Transform maison) => AjouterArmoire(maison, ArmoireDansMaison);

        static void AjouterArmoire(Transform maison, Vector3 position)
        {
            var emplacement = Vide("EmplacementArmoire", maison, position);
            var armoire = (GameObject)PrefabUtility.InstantiatePrefab(PrefabDeLArmoire(), emplacement);
            armoire.name = PrefabArmoire;
        }

        // Le coffre du poulailler : dehors, contre le grillage de gauche (ouest), au niveau de la cabane, à hauteur de
        // main, l'avant vers l'extérieur. Posé sur un emplacement du poulailler, à sa place exacte : le prefab imbriqué
        // n'a aucune position à retenir.
        static void AjouterCoffre(Transform poulailler, Vector2 taille, GameObject modele, int cases)
        {
            var emplacement = Vide("EmplacementCoffre", poulailler,
                new Vector3(-taille.x / 2f - 0.06f, 0.5f, FondCabane(taille) - ProfondeurCabane / 2f));
            emplacement.localRotation = Quaternion.Euler(0f, -90f, 0f);
            PoserCoffre(emplacement, modele, cases);
        }
    }
}
