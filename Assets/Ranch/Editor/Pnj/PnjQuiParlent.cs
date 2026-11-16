using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Les PNJ qui ne font que PARLER (tout passe par leur dialogue, Benjamin 2026-11-13 : « quand il y a un dialogue, tout se fait dans le
    // système dialogue ») : un prefab dans Prefabs/NPC, créé la première fois, jamais écrasé ensuite (c'est le sien) : une capsule à son
    // collider (couleur de sa tenue) et VendeurMenu (« Parler ») ; habillé avec le créateur (« Pour : <nom> ») et sa fiche à dialogue,
    // [E] lance SON dialogue.
    //  - Banquier (la dette des Hill, Docs/Dette.md) : à poser dans la HILL NATIONAL BANK.
    //  - PatronFox (le patron des Fox, Docs/ContratFox.md) : dans son bureau ; on le rencontre par la secrétaire.
    public static partial class ConstructeurScene
    {
        [OutilRanch("Ranch/PNJ/Créer le prefab Banquier")]
        public static void CreerBanquier() => CreerPnjQuiParle("Banquier", "CostumeBanquier", new Color(0.32f, 0.33f, 0.36f), "la HILL NATIONAL BANK");

        [OutilRanch("Ranch/PNJ/Créer le prefab PatronFox")]
        public static void CreerPatronFox() => CreerPnjQuiParle("PatronFox", "CostumePatronFox", new Color(0.55f, 0.3f, 0.12f), "son bureau");

        // Un habitant des résidences qui doit de l'argent aux Fox (DebiteurFox ; Docs/ContratFox.md) : un prefab, une fiche par habitant.
        // Le chef des Reed (Docs/VolReed.md) : on lui demande de l'aide pour la dette ; à poser à leur ranch du désert.
        [OutilRanch("Ranch/PNJ/Créer le prefab ChefReed")]
        public static void CreerChefReed() => CreerPnjQuiParle("ChefReed", "TenueChefReed", new Color(0.45f, 0.32f, 0.2f), "le ranch des Reed, dans le désert");

        // Un habitant qui fait sa vie dans les résidences (FlanerPnj) : témoin (TemoinPnj) ; à poser sur un trottoir du quartier.
        // Il va aussi dans ReglagesRanch > temoinsVolReed (le vol des Reed en pose un près de la voiture), même s'il existe déjà.
        [OutilRanch("Ranch/PNJ/Créer le prefab PromeneurResidences")]
        public static void CreerPromeneurResidences()
        {
            CreerPnjQuiParle("PromeneurResidences", "TenuePromeneur", new Color(0.42f, 0.5f, 0.38f),
                "un trottoir du quartier résidentiel (il s'y promène tout seul)", t => { t.gameObject.AddComponent<FlanerPnj>(); t.gameObject.AddComponent<TemoinPnj>(); });
            AjouterAuxReglages("PromeneurResidences", "temoinsVolReed");
        }

        // Ajoute ce prefab à une liste de ReglagesRanch s'il n'y est pas (rien d'autre n'est touché).
        static void AjouterAuxReglages(string nomPrefab, string champ)
        {
            var prefab = TrouverPrefab(nomPrefab);
            var reglages = ReglagesRanch.Charges;
            if (!prefab || !reglages) return;
            var so = new SerializedObject(reglages);
            var liste = so.FindProperty(champ);
            for (int i = 0; i < liste.arraySize; i++) if (liste.GetArrayElementAtIndex(i).objectReferenceValue == prefab) return;
            liste.arraySize++;
            liste.GetArrayElementAtIndex(liste.arraySize - 1).objectReferenceValue = prefab;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(reglages);
            AssetDatabase.SaveAssets();
            Debug.Log($"Ranch : {nomPrefab} ajouté à ReglagesRanch > {champ}.");
        }

        // Le contrat le pose lui-même devant une maison tirée au hasard : le prefab va dans ReglagesRanch > habitantsDebiteursFox (ajouté
        // ici s'il n'y est pas ; rien d'autre n'est touché). Un 2e habitant : dupliquer le prefab, l'habiller avec une autre fiche, l'ajouter.
        [OutilRanch("Ranch/PNJ/Créer le prefab HabitantDebiteurFox")]
        public static void CreerHabitantDebiteurFox()
        {
            CreerPnjQuiParle("HabitantDebiteurFox", "TenueHabitant", new Color(0.35f, 0.42f, 0.5f),
                "rien : le contrat des Fox le pose lui-même devant une maison au hasard", t => t.gameObject.AddComponent<DebiteurFox>());
            var prefab = TrouverPrefab("HabitantDebiteurFox");
            var reglages = ReglagesRanch.Charges;
            if (!prefab || !reglages) return;
            if (System.Array.IndexOf(reglages.habitantsDebiteursFox ?? new GameObject[0], prefab) >= 0) return;
            var so = new SerializedObject(reglages);
            var liste = so.FindProperty("habitantsDebiteursFox");
            liste.arraySize++;
            liste.GetArrayElementAtIndex(liste.arraySize - 1).objectReferenceValue = prefab;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(reglages);
            AssetDatabase.SaveAssets();
            Debug.Log("Ranch : HabitantDebiteurFox ajouté à ReglagesRanch > Contrat des Fox > Habitants Debiteurs Fox.");
        }

        static void CreerPnjQuiParle(string nom, string materiau, Color couleur, string ou, System.Action<Transform> enPlus = null)
        {
            if (TrouverPrefab(nom))
            {
                Debug.Log($"Ranch : le prefab {nom} existe déjà (jamais écrasé) : rien n'est touché.");
                Selection.activeObject = TrouverPrefab(nom);
                return;
            }
            var prefab = PrefabModele(nom, () =>
            {
                var t = new GameObject(nom).transform;
                Bloc(PrimitiveType.Capsule, "Corps", t, new Vector3(0f, 1f, 0f), new Vector3(0.9f, 1f, 0.9f), MateriauExistant(materiau, couleur));
                var vendeur = t.gameObject.AddComponent<VendeurMenu>();
                var so = new SerializedObject(vendeur);
                so.FindProperty("invite").stringValue = "Parler";
                so.ApplyModifiedPropertiesWithoutUndo();
                enPlus?.Invoke(t);
                return t;
            }, DossierPnj);
            Selection.activeObject = prefab;
            EditorGUIUtility.PingObject(prefab);
            Debug.Log($"Ranch : prefab {nom} créé dans Prefabs/{DossierPnj}. Habille-le avec le créateur (« Pour : {nom} »), crée son dialogue (Ranch > Dialogues), puis pose-le dans {ou}.");
        }
    }
}
