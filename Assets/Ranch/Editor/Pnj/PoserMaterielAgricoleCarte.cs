using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // Le MATÉRIEL AGRICOLE de la carte principale (2026-11-14, Benjamin : « go le matériel agricole » ; posé comme le marché aux bêtes :
    // « je le place moi-même »).
    //  - le prefab du marchand, Prefabs/NPC/PnjMaterielAgricole (créé une fois, jamais écrasé) : une copie du quincaillier dont la boutique
    //    est une Boutique réglable « Matériel agricole » : Pâturages (abreuvoirs simple, double, relié à la source, grand râtelier),
    //    Poulaillers (abreuvoirs et mangeoires, 3 tailles). PAS de véhicules (Benjamin : un PNJ à part vendra les véhicules de travail).
    //    Prix dans ReglagesRanch. Le seau, la bonbonne, les brouettes restent à la quincaillerie, le lasso à la sellerie ;
    //  - sa fiche CreatorPersonnages/MarchandMaterielAgricole (apparence au hasard) et son dialogue de base MarchandMaterielAgricole ;
    //  - « Ranch > PNJ > Poser le matériel agricole ici » : sur l'objet sélectionné, sinon au centre de la vue Scene. Copie de la scène avant.
    public static partial class ConstructeurScene
    {
        const string PrefabMaterielAgricole = "Assets/Ranch/Prefabs/NPC/PnjMaterielAgricole.prefab";
        const string FicheMaterielAgricole = "Assets/Ranch/CreatorPersonnages/MarchandMaterielAgricole.asset";
        const string GrapheMaterielAgricole = "Assets/_Sandbox/VieDesPnj/Dialogues/Graphes/MarchandMaterielAgricole.asset";
        const string SauvegardeAvantMaterielAgricole = "Sauvegardes/CartePrincipale-avant-materiel-agricole.unity";
        const string PhraseMaterielAgricole = "Bonjour @NomJoueur. Abreuvoirs, râteliers, mangeoires : tout pour vos bêtes.";
        const string AnciennePhraseMaterielAgricole = "Bonjour @NomJoueur. Abreuvoirs, râteliers, mangeoires, véhicules : tout pour le ranch.";

        [OutilRanch("Ranch/PNJ/Poser le matériel agricole ici (objet sélectionné ou centre de la vue, carte principale)")]
        public static void PoserMaterielAgricoleCarte()
        {
            const string Quoi = "Matériel agricole";
            if (!SceneCartePrincipale(Quoi, out var scene)) return;
            foreach (var v in Object.FindObjectsByType<VendeurMenu>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (v.gameObject.scene == scene && PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(v.gameObject) == PrefabMaterielAgricole)
                {
                    MontrerDejaPose(Quoi, v.gameObject);
                    return;
                }
            var prefab = PrefabDuMaterielAgricole();
            if (!prefab) return;
            var marchand = PoserMarchandIci(scene, prefab, "Marchand de matériel agricole", SauvegardeAvantMaterielAgricole, Quoi);
            if (marchand) Debug.Log($"{Quoi} : enregistrer la scène (Ctrl+S).", marchand);
        }

        // Benjamin, 2026-11-14 : « pour le matériel agricole il ne vend pas de véhicule : ça sera un PNJ qui vend des véhicules de travail ».
        // Le prefab fait avant (avec la voiture citerne et le quad) les perd une fois, tout seul ; un marchand déjà posé dans la scène
        // ouverte aussi (et les véhicules cachés garés pour lui, s'il y en a).
        // UNE SEULE FOIS (audit du 2026-11-17) : le drapeau « fait » (EditorPrefs) est posé après le premier passage ; ensuite, des véhicules
        // que Benjamin remettrait dans cette boutique (ou un objet « Véhicules à vendre (matériel agricole) ») ne sont plus retirés.
        const string CleSansVehiculesMaterielAgricoleFait = "Ranch.MaterielAgricoleSansVehicules.Fait";

        [InitializeOnLoadMethod]
        static void SansVehiculesAuMaterielAgricole() => EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling
                || EditorPrefs.GetBool(CleSansVehiculesMaterielAgricoleFait, false)) return;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabMaterielAgricole);
            var boutique = prefab ? prefab.GetComponent<Boutique>() : null;
            if (boutique && boutique.Vehicules.Count > 0)
            {
                var contenu = PrefabUtility.LoadPrefabContents(PrefabMaterielAgricole);
                try
                {
                    var b = contenu.GetComponent<Boutique>();
                    if (b) b.Vehicules.Clear();
                    PrefabUtility.SaveAsPrefabAsset(contenu, PrefabMaterielAgricole);
                }
                finally { PrefabUtility.UnloadPrefabContents(contenu); }
                Debug.Log("Matériel agricole : la voiture citerne et le quad retirés de sa boutique (un vendeur de véhicules de travail à part, plus tard).");
            }
            // sa phrase d'accueil parlait des véhicules : changée seulement si elle n'a pas été retouchée
            var graphe = AssetDatabase.LoadAssetAtPath<GrapheDialogue>(GrapheMaterielAgricole);
            var carte = graphe ? graphe.cartes.Find(c => c.texte == AnciennePhraseMaterielAgricole) : null;
            if (carte != null)
            {
                carte.texte = PhraseMaterielAgricole;
                EditorUtility.SetDirty(graphe);
                AssetDatabase.SaveAssetIfDirty(graphe);
                ExportYarn.Ecrire(graphe);
            }
            var scene = EditorSceneManager.GetActiveScene();
            bool instanceTraitee = false;
            foreach (var b in Object.FindObjectsByType<Boutique>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (b.gameObject.scene != scene || PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(b.gameObject) != PrefabMaterielAgricole) continue;
                instanceTraitee = true;
                if (b.Vehicules.Count == 0) continue;
                Undo.RecordObject(b, "Matériel agricole sans véhicules");
                b.Vehicules.Clear();
                PrefabUtility.RecordPrefabInstancePropertyModifications(b);
                EditorSceneManager.MarkSceneDirty(scene);
            }
            var garees = GameObject.Find("Véhicules à vendre (matériel agricole)");
            if (!garees)
                foreach (var racine in scene.GetRootGameObjects())
                    if (racine.name == "Véhicules à vendre (matériel agricole)") { garees = racine; break; }
            if (garees && garees.scene == scene)
            {
                Undo.DestroyObjectImmediate(garees);
                EditorSceneManager.MarkSceneDirty(scene);
                Debug.Log("Matériel agricole : les véhicules cachés garés pour lui retirés de la scène (Ctrl+Z pour les remettre). Enregistrer la scène.");
            }
            // 2026-11-17 (relecture) : « fait » seulement si le prefab a été traité ET que la carte principale (là où sont ses marchands et
            // ses véhicules garés) était ouverte, ou qu'un marchand posé a été traité. Sinon (prefab pas encore créé, autre scène ouverte),
            // le passage se refait à la prochaine compilation.
            bool carteOuverte = scene.path == CheminCartePrincipale;
            if (prefab && (carteOuverte || instanceTraitee))
                EditorPrefs.SetBool(CleSansVehiculesMaterielAgricoleFait, true);
        };

        internal static GameObject PrefabDuMaterielAgricole()
        {
            var deja = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabMaterielAgricole);
            if (deja) return deja;
            var fiche = FicheDeMarchand(FicheMaterielAgricole, "Marchand de matériel agricole", GrapheMaterielAgricole, "MarchandMaterielAgricole", new[]
            {
                (PhraseMaterielAgricole, new[] { "Voir le matériel", "Non, au revoir." }),
                ("Re-bonjour @NomJoueur. Il vous manque quelque chose ?", new[] { "Voir le matériel", "Pas aujourd'hui." }),
            });
            return PrefabDeMarchand(PrefabMaterielAgricole, "PnjMaterielAgricole", fiche, "Matériel agricole", contenu =>
            {
                var boutique = contenu.AddComponent<Boutique>();
                Boutique.Article A(TypeObjet objet, string categorie, string image) => new Boutique.Article
                {
                    objet = objet,
                    categorie = categorie,
                    image = AssetDatabase.LoadAssetAtPath<Sprite>($"{DossierGenere}/Icones/{image}.png"),
                };
                const string Paturages = "Pâturages", Poulaillers = "Poulaillers";
                boutique.Regler("Matériel agricole", ChargerOuCreerReglages(), new List<Boutique.Article>
                {
                    A(TypeObjet.AbreuvoirSimple, Paturages, "AbreuvoirSimple"),
                    A(TypeObjet.AbreuvoirDouble, Paturages, "AbreuvoirDouble"),
                    A(TypeObjet.AbreuvoirSource, Paturages, "AbreuvoirSource"),
                    A(TypeObjet.GrandRatelier, Paturages, "Ratelier"),
                    A(TypeObjet.AbreuvoirPouleSimple, Poulaillers, "AbreuvoirPoule"),
                    A(TypeObjet.AbreuvoirPouleMoyen, Poulaillers, "AbreuvoirPouleMoyen"),
                    A(TypeObjet.AbreuvoirPouleGrand, Poulaillers, "AbreuvoirPouleGrand"),
                    A(TypeObjet.MangeoireSimple, Poulaillers, "Mangeoire"),
                    A(TypeObjet.MangeoireMoyenne, Poulaillers, "MangeoireMoyenne"),
                    A(TypeObjet.MangeoireGrande, Poulaillers, "MangeoireGrande"),
                });
                return boutique;
            });
        }
    }
}
