using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Menu « Ranch > Migrations > Chevaux : prefabs des objets des séances » (relançable ; aussi dans « Mettre à jour les prefabs et les scènes ») : les formes provisoires
    // des séances d'éducation, faites jusqu'ici par code au lancement d'une séance, deviennent des prefabs (Benjamin garde les exercices, 2026-11-08) :
    //  - `ObjetEffrayantBache`, `ObjetEffrayantDrapeau`, `ObjetEffrayantBidon` (désensibilisation), `FauxTaureau` (tenir la corde), `BallonTroupeau` (diriger le troupeau),
    //    dans Prefabs/Chevaux/Resources/SeancesCheval : le jeu les charge par leur nom (Resources), sans lien à poser sur le cheval, la carrière ou une scène ;
    //  - leur forme est celle du code (les mêmes méthodes `Construire` : mêmes pièces, tailles, places, couleurs, colliders), leurs matériaux des assets, un par couleur
    //    (Genere/Materiaux/SeancesCheval, URP Lit et la couleur, comme MateriauxPartages au jeu).
    // Un prefab ou un matériau qui existe déjà n'est jamais touché (Benjamin les règle) : la console le dit. Aucune scène, aucun autre prefab n'est modifié.
    // Les traits au sol (cernes, zone de lancer, enclos) restent tracés par code : leur taille vient des réglages de la séance, sur le cheval.
    public static partial class ConstructeurScene
    {
        const string DossierPrefabsSeances = "Assets/Ranch/Prefabs/Chevaux/Resources/SeancesCheval";
        const string DossierMateriauxSeances = "Assets/Ranch/Genere/Materiaux/SeancesCheval";

        // Le nom du matériau de chaque couleur des formes (les couleurs écrites dans ObjetEffrayant, FauxTaureau, BallonTroupeau) ; une couleur absente d'ici : son code hexadécimal.
        static readonly Dictionary<Color, string> NomsMateriauxSeances = new Dictionary<Color, string>
        {
            { new Color(0.1f, 0.3f, 0.75f), "SeanceBache" },
            { new Color(0.6f, 0.6f, 0.6f), "SeanceMatDrapeau" },
            { new Color(0.85f, 0.12f, 0.1f), "SeanceToileDrapeau" },
            { new Color(0.9f, 0.55f, 0.1f), "SeanceBidon" },
            { new Color(0.55f, 0.38f, 0.2f), "FauxTaureauSocle" },
            { new Color(0.3f, 0.2f, 0.14f), "FauxTaureauCarton" },
            { new Color(0.9f, 0.86f, 0.72f), "FauxTaureauCornes" },
            { new Color(0.9f, 0.82f, 0.68f), "BallonTroupeau" },
            { new Color(0.25f, 0.17f, 0.1f), "BallonTroupeauBandes" },
            { new Color(0.35f, 0.85f, 0.4f), "BallonTroupeauRentre" },
        };

        [MenuItem("Ranch/Migrations/Chevaux : prefabs des objets des séances")]
        public static void AjouterPrefabsSeancesCheval()
        {
            CreerDossiersSeances(DossierPrefabsSeances);
            CreerDossiersSeances(DossierMateriauxSeances);
            int crees = 0, total = 0;
            foreach (ObjetEffrayant.Genre genre in System.Enum.GetValues(typeof(ObjetEffrayant.Genre)))
            {
                var g = genre;
                crees += CreerPrefabSeance(ObjetEffrayant.NomModele(g), m => ObjetEffrayant.Construire(g, m).gameObject);
                total++;
            }
            crees += CreerPrefabSeance(FauxTaureau.NomModele, m => FauxTaureau.Construire(m).gameObject);
            crees += CreerPrefabSeance(BallonTroupeau.NomModele, m => BallonTroupeau.Construire(m).gameObject);
            total += 2;
            AssetDatabase.SaveAssets();
            Debug.Log($"Ranch : prefabs des objets des séances : {crees} créé(s) sur {total}, dans {DossierPrefabsSeances} (ceux qui existaient sont laissés tels quels).");
        }

        // Crée le prefab « nom » avec la forme du code, s'il n'existe pas. 1 s'il est créé.
        static int CreerPrefabSeance(string nom, System.Func<System.Func<Color, Material>, GameObject> construire)
        {
            string chemin = $"{DossierPrefabsSeances}/{nom}.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(chemin))
            {
                Debug.Log($"Ranch : {chemin} existe déjà : rien n'est touché.");
                return 0;
            }
            var ailleurs = TrouverPrefab(nom);
            if (ailleurs)
            {
                Debug.LogWarning($"Ranch : un prefab « {nom} » existe déjà ({AssetDatabase.GetAssetPath(ailleurs)}) : rien n'est créé. Le jeu ne le charge que depuis {DossierPrefabsSeances} ; " +
                                 "sans lui, la séance garde la forme faite par code.", ailleurs);
                return 0;
            }
            var objet = construire(MateriauSeance);
            try
            {
                PrefabUtility.SaveAsPrefabAsset(objet, chemin, out bool reussi);
                if (!reussi)
                {
                    Debug.LogError($"Ranch : le prefab {chemin} n'a pas pu être enregistré.");
                    return 0;
                }
            }
            finally
            {
                Object.DestroyImmediate(objet);
            }
            Debug.Log($"Ranch : prefab {chemin} créé (la forme qu'avait le code).");
            return 1;
        }

        // Le matériau de cette couleur (Genere/Materiaux/SeancesCheval), créé une fois comme MateriauxPartages.Lit le fait au jeu (URP Lit, la couleur), jamais modifié ensuite.
        static Material MateriauSeance(Color couleur)
        {
            if (!NomsMateriauxSeances.TryGetValue(couleur, out var nom)) nom = "Seance_" + ColorUtility.ToHtmlStringRGB(couleur);
            string chemin = $"{DossierMateriauxSeances}/{nom}.mat";
            var materiau = AssetDatabase.LoadAssetAtPath<Material>(chemin);
            if (materiau) return materiau;
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Sprites/Default");
            materiau = new Material(shader) { name = nom };
            materiau.color = couleur;
            if (materiau.HasProperty("_BaseColor")) materiau.SetColor("_BaseColor", couleur);
            AssetDatabase.CreateAsset(materiau, chemin);
            return materiau;
        }

        static void CreerDossiersSeances(string dossier)
        {
            if (AssetDatabase.IsValidFolder(dossier)) return;
            string parent = System.IO.Path.GetDirectoryName(dossier).Replace('\\', '/');
            CreerDossiersSeances(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(dossier));
        }
    }
}
