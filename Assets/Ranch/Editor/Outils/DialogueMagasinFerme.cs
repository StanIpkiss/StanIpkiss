using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // LE COMMERÇANT EST FERMÉ (2026-12-21 ; HorairesOuverture) : créé SEULEMENT s'il n'existe pas, jamais retouché ensuite : Benjamin le réécrit dans
    // Ranch > Dialogues, onglet Systèmes, « Le commerçant est fermé ».
    public static partial class ConstructeurScene
    {
        const string CheminDialogueFerme = "Assets/_Sandbox/VieDesPnj/Dialogues/Graphes/" + HorairesOuverture.Noeud + ".asset";

        [InitializeOnLoadMethod]
        static void DialogueFermeSiAbsent()
        {
            EditorApplication.delayCall += CreerDialogueFermeSiAbsent;
            EditorApplication.playModeStateChanged += etat => { if (etat == PlayModeStateChange.EnteredEditMode) EditorApplication.delayCall += CreerDialogueFermeSiAbsent; };
        }

        static void CreerDialogueFermeSiAbsent()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || AssetDatabase.LoadAssetAtPath<GrapheDialogue>(CheminDialogueFerme)) return;
            var g = ScriptableObject.CreateInstance<GrapheDialogue>();
            g.titre = HorairesOuverture.Noeud;
            g.rubriqueListe = "Autres";
            g.nomListe = "Le commerçant est fermé";
            g.aideListe = "Le joueur vient lui parler après l'heure : il dit qu'il est fermé, et à quelle heure il ouvre.";
            var projet = AssetDatabase.LoadAssetAtPath<Yarn.Unity.YarnProject>(CheminProjetDialogues);
            if (projet) g.projet = projet;
            var c = g.Ajouter(GrapheDialogue.TypeCarte.Replique, new Vector2(300f, 300f));
            c.texte = "C'est fermé. Reviens à partir de @HeureOuverture.";
            c.suivante = g.Ajouter(GrapheDialogue.TypeCarte.Fin, new Vector2(600f, 300f)).id;
            g.Debut.suivante = c.id;
            AssetDatabase.CreateAsset(g, CheminDialogueFerme);
            RangerDialogue(g);
            AssetDatabase.SaveAssets();
            ExportYarn.Ecrire(g);
            Debug.Log($"Ranch : dialogue « Le commerçant est fermé » créé : {CheminDialogueFerme} (Ranch > Dialogues, Systèmes).");
        }

        // La pancarte « OUVERT / FERMÉ », à droite de la porte d'une boutique d'essai (la porte fait 2,2 m, la rue est au sud).
        static void PoserPancarteHoraires(Materiaux m, Transform boutique, GameObject commercant)
        {
            var horaires = commercant.GetComponentInChildren<HorairesOuverture>();
            if (!horaires) return;
            Bloc(PrimitiveType.Cube, "Pancarte des horaires", boutique, new Vector3(1.75f, 1.75f, -0.16f), new Vector3(0.95f, 0.38f, 0.05f), m.boisSombre, false);
            var texte = new GameObject("Horaires").AddComponent<TMPro.TextMeshPro>();
            texte.transform.SetParent(boutique, false);
            texte.transform.localPosition = new Vector3(1.75f, 1.75f, -0.2f);
            if (StyleRanch.Titre) texte.font = StyleRanch.Titre;
            texte.fontSize = 2f;
            texte.alignment = TMPro.TextAlignmentOptions.Center;
            texte.enableWordWrapping = false;
            texte.rectTransform.sizeDelta = new Vector2(0.9f, 0.36f);
            texte.text = "OUVERT";
            var pancarte = texte.gameObject.AddComponent<PancarteHoraires>();
            Lier(pancarte, "horaires", horaires);
            Lier(pancarte, "texte", texte);
        }
    }
}
