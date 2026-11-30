using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Le VENDEUR DE PÂTURAGES de la carte principale (2026-11-29, Benjamin : « fais les deux commerçants, pâturage et foin chez Reed
    // Feed »). Posé comme le matériel agricole (« je le place moi-même ») :
    //  - le prefab Prefabs/NPC/PnjVendeurPaturages (créé une fois, jamais écrasé) : une copie du quincaillier dont la boutique est
    //    VentePaturages (les 4 niveaux de ReglagesRanch, livrés au PC du terrain du joueur). L'ancien PnjVendeurTerrains (MenuTerrains)
    //    n'est pas repris : il lui faut une Propriete, que la carte principale n'a pas ;
    //  - sa fiche CreatorPersonnages/VendeurPaturages (apparence au hasard) et son dialogue de base VendeurPaturages ;
    //  - « Poser le vendeur de pâturages ici » : sur l'objet sélectionné, sinon au centre de la vue Scene. Copie de la scène avant.
    public static partial class ConstructeurScene
    {
        const string PrefabVendeurPaturages = "Assets/Ranch/Prefabs/NPC/PnjVendeurPaturages.prefab";
        const string FicheVendeurPaturages = "Assets/Ranch/CreatorPersonnages/VendeurPaturages.asset";
        const string GrapheVendeurPaturages = "Assets/_Sandbox/VieDesPnj/Dialogues/Graphes/VendeurPaturages.asset";
        const string SauvegardeAvantVendeurPaturages = "Sauvegardes/CartePrincipale-avant-vendeur-paturages.unity";

        [OutilRanch("Ranch/PNJ/Poser le vendeur de pâturages ici (objet sélectionné ou centre de la vue, carte principale)")]
        public static void PoserVendeurPaturagesCarte()
        {
            const string Quoi = "Vendeur de pâturages";
            if (!SceneCartePrincipale(Quoi, out var scene)) return;
            foreach (var v in Object.FindObjectsByType<VentePaturages>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (v.gameObject.scene == scene)
                {
                    MontrerDejaPose(Quoi, v.gameObject);
                    return;
                }
            var prefab = PrefabDuVendeurPaturages();
            if (!prefab) return;
            var marchand = PoserMarchandIci(scene, prefab, "Vendeur de pâturages", SauvegardeAvantVendeurPaturages, Quoi);
            if (marchand) Debug.Log($"{Quoi} : enregistrer la scène (Ctrl+S).", marchand);
        }

        internal static GameObject PrefabDuVendeurPaturages()
        {
            var deja = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabVendeurPaturages);
            if (deja) return deja;
            var fiche = FicheDeMarchand(FicheVendeurPaturages, "Vendeur de pâturages", GrapheVendeurPaturages, "VendeurPaturages", new[]
            {
                ("Bonjour @NomJoueur. Il vous faut de la place pour vos bêtes ? J'ai des pâturages clôturés, de toutes les tailles.", new[] { "Voir les pâturages", "Non, au revoir." }),
                ("Re-bonjour @NomJoueur. Encore un pâturage ?", new[] { "Voir les pâturages", "Pas aujourd'hui." }),
            });
            return PrefabDeMarchand(PrefabVendeurPaturages, "PnjVendeurPaturages", fiche, Quoi(), contenu =>
            {
                var vente = contenu.AddComponent<VentePaturages>();
                var so = new SerializedObject(vente);
                var champ = so.FindProperty("reglages");
                if (champ != null) champ.objectReferenceValue = ChargerOuCreerReglages();
                so.ApplyModifiedPropertiesWithoutUndo();
                return vente;
            });

            static string Quoi() => "Vendeur de pâturages";
        }
    }
}
