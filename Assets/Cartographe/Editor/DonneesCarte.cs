using System;
using System.IO;
using UnityEditor;

namespace Cartographe.Editeur
{
    // Les fichiers échangés avec Claude, dans Assets/Cartographe/Cartes/<nom>/ :
    // - demande.json : écrit par la fenêtre (ta description, tes images, tes retours, l'état réel de la scène) ;
    // - carte.json : écrit par Claude, appliqué par la fenêtre ;
    // - Assets/Cartographe/catalogue.json : les prefabs du projet et leur emprise, pour que Claude sache avec quoi bâtir.
    // Tout passe par JsonUtility : des classes plates, pas d'héritage, un champ « type » décide du reste.

    [Serializable]
    public class CarteJson
    {
        public int version = 1;
        public string nom;
        public string message;            // un mot de Claude, affiché dans la fenêtre
        public string[] retoursTraites;   // les retours pris en compte : cochés « fait » à l'application
        public PlanJson plan = new PlanJson();   // le calage du plan, décidé par Claude d'après l'image
        public SolJson sol = new SolJson();      // le terrain plat sous la carte
        public ElementJson[] elements;
    }

    [Serializable]
    public class ElementJson
    {
        public string id;                 // unique et stable : c'est lui qu'on cite dans les retours
        public string type;               // prefab | bloc | zone | route | repere
        public string groupe;             // sous-objet de rangement (facultatif)
        public string etiquette;          // nom lisible
        public string note;               // pourquoi c'est là
        public string prefab;             // prefab : nom (sans extension) ou chemin Assets/…
        public float x, y, z;             // position dans la scène (y : au-dessus du sol si auSol)
        public float angle;               // rotation autour de Y (degrés, 0 = façade vers +Z)
        public float echelle = 1f;
        public bool auSol = true;         // posé sur le terrain
        public string forme;              // bloc : cube | cylindre | sphere
        public float largeur, hauteur, profondeur; // bloc : dimensions (m) ; route : largeur
        public string couleur;            // #rrggbb (bloc, zone, route, masque)
        public PointJson[] points;        // zone : polygone (3 points ou plus) ; route : polyligne (2 ou plus)
        public bool ligne;                // route : une ligne jaune discontinue au milieu
        public LigneJson[] lignes;        // masque : les cases pleines, rangée par rangée (voir GenerateurBlockout)
        public float cellule;             // masque : côté d'une case (m)
        public float origineX, origineZ;  // masque : coin nord-ouest de la case (0, 0)
    }

    [Serializable]
    public class PointJson
    {
        public float x, z;
    }

    // Une suite de cases pleines d'un masque : la rangée j (0 au nord, vers le sud), de la case i0 à la case i1 incluse.
    [Serializable]
    public class LigneJson
    {
        public int j, i0, i1;
    }

    [Serializable]
    public class DemandeJson
    {
        public int version = 1;
        public string nom;
        public string scene;
        public string description;
        public string dateEnvoi;
        public ImageJson[] images = new ImageJson[0];
        public AffichagePlanJson affichagePlan = new AffichagePlanJson();
        public RetourJson[] retours = new RetourJson[0];
        public EtatElementJson[] elements = new EtatElementJson[0];
        public TerrainJson terrain = new TerrainJson();
        public string catalogue;
        public int prochainRetour = 1;
        // Le blockout automatique depuis le plan en couleurs plates (GenerateurBlockout).
        public bool echelleAuto = true;          // l'échelle se déduit de l'épaisseur des traits de route (noir = 8 m)
        public float largeurCarte = 800f;        // sinon : largeur du plan en mètres (la profondeur suit les proportions de l'image)
        public float cellule = 0.5f;             // côté d'une case d'analyse (m)
        public float toleranceCouleur = 80f;     // distance maximale à une couleur de la légende (0 à 441)
        public LegendeJson[] legende = new LegendeJson[0];
        public CroquisJson croquis;              // le croquis de la ville à générer (GenerateurVille)
    }

    // Un croquis de carte : une grille grossière de rôles (une lettre par case, voir GenerateurVille.Roles), une
    // graine pour les variantes, la largeur de la carte en mètres. Tout le détail (tracés, rues, lots) est généré.
    [Serializable]
    public class CroquisJson
    {
        public int colonnes = 10, lignes = 7;
        public string[] rangees = new string[0];  // « lignes » chaînes de « colonnes » lettres, la première au nord
        public int graine = 1;
        public int taille = 400;
    }

    [Serializable]
    public class LegendeJson
    {
        public string couleur;            // #rrggbb, tel que peint sur le plan
        public string classe;             // un nom de ClasseBlockout
    }

    [Serializable]
    public class ImageJson
    {
        public string chemin;
        public string role = "ambiance";  // plan | ambiance | detail
        public string note;
    }

    // Le calage du plan vu du dessus, décidé par Claude d'après l'image (barre d'échelle, taille des bâtiments et des
    // voitures) : l'image est posée au sol, centrée en (centreX, centreZ), étirée à largeur × profondeur. Un point de
    // l'image (u, v entre 0 et 1 depuis le coin haut-gauche) est à x = centreX + (u - 0,5) × largeur,
    // z = centreZ + (0,5 - v) × profondeur.
    [Serializable]
    public class PlanJson
    {
        public string image;              // vide : l'image « plan » de la demande
        public float centreX, centreZ;
        public float largeur, profondeur; // 0 : pas de plan posé
    }

    // Le terrain plat créé sous la carte (une seule couleur) ; taille 0 : 1,5 fois le plan, au moins 400 m.
    [Serializable]
    public class SolJson
    {
        public float taille;
        public string couleur = "#8f9a5a";
    }

    // Comment le plan est affiché dans la scène : à toi (Claude ne décide que du calage). Le plan est posé juste
    // au-dessus du terrain, SOUS les routes (6 cm) et les zones (10 cm) : le blockout se dessine par-dessus.
    [Serializable]
    public class AffichagePlanJson
    {
        public float hauteur = 0.02f;     // au-dessus du sol
        public float opacite = 0.6f;
        public bool visible = true;
    }

    [Serializable]
    public class RetourJson
    {
        public string id;                 // r1, r2…
        public string element;            // l'élément visé (son id), ou vide
        public string objet;              // un objet de la scène hors carte (son nom), ou vide
        public float x, y, z;             // l'endroit concerné
        public string texte;
        public string date;
        public bool fait;
    }

    [Serializable]
    public class EtatElementJson
    {
        public string id, type, prefab, etiquette;
        public float x, y, z, angle, echelle;
        public bool verrouille;
        public bool deplace;              // ailleurs que dans carte.json : déplacé à la main
    }

    [Serializable]
    public class TerrainJson
    {
        public bool present;
        public float x, z, taille;        // coin minimum et côté (m)
        public float solAuCentre;         // hauteur du sol (m) au centre de la scène
    }

    [Serializable]
    public class CatalogueJson
    {
        public string date;
        public string[] dossiers;
        public PrefabJson[] prefabs;
    }

    [Serializable]
    public class PrefabJson
    {
        public string nom, chemin, dossier;
        public float largeur, hauteur, profondeur;  // emprise (m) selon x, y, z dans le repère du prefab
        public float centreX, centreY, centreZ;     // centre de l'emprise par rapport au pivot
    }

    public static class Dossiers
    {
        public const string Racine = "Assets/Cartographe";
        public const string Cartes = Racine + "/Cartes";
        public const string References = Racine + "/References";
        public const string Genere = Racine + "/Genere";
        public const string Materiaux = Genere + "/Materiaux";
        public const string Meshes = Genere + "/Meshes";
        public const string Terrains = Genere + "/Terrains";
        public const string Scenes = Racine + "/Scenes";
        public const string Catalogue = Racine + "/catalogue.json";

        public static string DossierCarte(string nom) => $"{Cartes}/{nom}";
        public static string CheminScene(string nom) => $"{Scenes}/{nom}.unity";
        public static string CheminDemande(string nom) => $"{Cartes}/{nom}/demande.json";
        public static string CheminCarte(string nom) => $"{Cartes}/{nom}/carte.json";
        // Le plan en couleurs plates du blockout automatique : écrit par Claude d'après les références (ou peint à la main).
        public static string CheminBlockout(string nom) => $"{Cartes}/{nom}/blockout.png";

        // Crée le dossier (et ses parents) s'il manque, en passant par l'AssetDatabase pour avoir les .meta tout de suite.
        public static void Creer(string chemin)
        {
            chemin = chemin.Replace('\\', '/').TrimEnd('/');
            if (AssetDatabase.IsValidFolder(chemin)) return;
            string parent = Path.GetDirectoryName(chemin)?.Replace('\\', '/');
            if (string.IsNullOrEmpty(parent)) return;
            Creer(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(chemin));
        }

        // Un nom de fichier sans caractère interdit, pour enregistrer les meshes d'un élément.
        public static string NomFichier(string nom)
        {
            var chars = (nom ?? "element").ToCharArray();
            for (int i = 0; i < chars.Length; i++)
                if (Array.IndexOf(Path.GetInvalidFileNameChars(), chars[i]) >= 0) chars[i] = '_';
            return new string(chars);
        }
    }
}
