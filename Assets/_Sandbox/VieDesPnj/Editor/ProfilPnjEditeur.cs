using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // L'inspecteur d'une fiche de personnage (ProfilPnj) : le créateur de Benjamin. Une liste par pièce (« Aucun » possible), des
    // pastilles pour la peau (ses teintes), les cheveux et chaque vêtement, des curseurs pour la morphologie, « Tirer au hasard ».
    // En Play, le personnage de la scène du créateur change en direct (ApparencePnj suit la fiche).
    [CustomEditor(typeof(ProfilPnj))]
    public class ProfilPnjEditeur : Editor
    {
        static readonly (CataloguePiecesPnj.Emplacement emplacement, string champ, string libelle, string couleur)[] Emplacements =
        {
            (CataloguePiecesPnj.Emplacement.Tete, "tete", "Tête", null),
            (CataloguePiecesPnj.Emplacement.Cheveux, "cheveux", "Cheveux", null),
            (CataloguePiecesPnj.Emplacement.Barbe, "barbe", "Barbe", null),
            (CataloguePiecesPnj.Emplacement.Lunettes, "lunettes", "Lunettes", null),
            (CataloguePiecesPnj.Emplacement.Chapeau, "chapeau", "Chapeau", "couleurChapeau"),
            (CataloguePiecesPnj.Emplacement.Haut, "haut", "Haut", "couleurHaut"),
            (CataloguePiecesPnj.Emplacement.Pantalon, "pantalon", "Pantalon", "couleurPantalon"),
            (CataloguePiecesPnj.Emplacement.Chaussures, "chaussures", "Chaussures", "couleurChaussures"),
        };

        public override void OnInspectorGUI()
        {
            var fiche = (ProfilPnj)target;
            if (!Application.isPlaying && GUILayout.Button("Ouvrir dans le créateur", GUILayout.Height(28)))
            {
                CreateurPersonnages.Ouvrir(fiche);
                GUIUtility.ExitGUI();   // la scène vient de changer : on arrête de dessiner cet inspecteur
            }
            serializedObject.Update();
            EditorGUILayout.PropertyField(serializedObject.FindProperty("nom"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("catalogue"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("clan"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("tenueDeClan"), new GUIContent("Tenue de clan", "Remplie : il porte cette tenue complète (Prefabs/NPC/TenuesClans) à la place des pièces."));
            var cat = fiche.catalogue;
            if (!cat)
            {
                EditorGUILayout.HelpBox("Choisis le catalogue des pièces (CataloguePiecesPnj).", MessageType.Warning);
                serializedObject.ApplyModifiedProperties();
                return;
            }

            if (GUILayout.Button("Tirer au hasard (nouvelle base)", GUILayout.Height(24)))
            {
                Undo.RecordObject(fiche, "Tirer au hasard");
                fiche.TirerAuHasard(Random.Range(1, int.MaxValue));
                EditorUtility.SetDirty(fiche);
                serializedObject.Update();
            }

            Titre("Pièces et couleurs des vêtements");
            foreach (var (emplacement, champ, libelle, couleur) in Emplacements)
            {
                var prop = serializedObject.FindProperty(champ);
                var pieces = cat.PiecesDe(emplacement) ?? new GameObject[0];
                var noms = new[] { "Aucun" }.Concat(pieces.Select(p => p ? p.name : "?")).ToArray();
                int actuel = System.Array.IndexOf(pieces, prop.objectReferenceValue as GameObject) + 1;
                int choisi = EditorGUILayout.Popup(libelle, actuel, noms);
                if (choisi != actuel) prop.objectReferenceValue = choisi == 0 ? null : pieces[choisi - 1];

                if (couleur != null && prop.objectReferenceValue)
                {
                    var piece = (GameObject)prop.objectReferenceValue;
                    if (emplacement == CataloguePiecesPnj.Emplacement.Chapeau && cat.EstCowboy(piece))
                        EditorGUILayout.LabelField(" ", "chapeau de cowboy : ses propres couleurs");
                    else Couleur(serializedObject.FindProperty(couleur), ListeDe(cat, emplacement), true);
                }
            }
            if (fiche.chapeau && fiche.cheveux)
                EditorGUILayout.HelpBox("Chapeau + cheveux : les cheveux du pack traversent les chapeaux (ceux du pack ont déjà leurs cheveux).", MessageType.Info);

            Titre("Peau (une seule teinte pour tout le corps)");
            var peau = serializedObject.FindProperty("peau");
            EditorGUILayout.BeginHorizontal();
            for (int i = 0; i < (cat.peaux?.Length ?? 0); i++)
                if (Pastille(cat.peaux[i], peau.intValue == i)) peau.intValue = i;
            if (GUILayout.Button(peau.intValue < 0 ? "[Libre]" : "Libre", GUILayout.Width(52))) peau.intValue = -1;
            EditorGUILayout.EndHorizontal();
            if (peau.intValue < 0) EditorGUILayout.PropertyField(serializedObject.FindProperty("peauLibre"), new GUIContent("Teinte libre"));

            Titre("Cheveux, barbe, sourcils");
            Couleur(serializedObject.FindProperty("couleurCheveux"), cat.couleursCheveux, false);

            Titre("Morphologie");
            Curseur("taille", "Taille (1 = 1,79 m)");
            Curseur("corpulence", "Corpulence (mince → fort)");
            Curseur("carrure", "Carrure (étroite → large)");
            Curseur("muscle", "Muscle");
            Curseur("tailleTete", "Taille de la tête");

            serializedObject.ApplyModifiedProperties();
            if (Application.isPlaying) Repaint();
        }

        static Color[] ListeDe(CataloguePiecesPnj cat, CataloguePiecesPnj.Emplacement e) => e switch
        {
            CataloguePiecesPnj.Emplacement.Haut => cat.couleursHauts,
            CataloguePiecesPnj.Emplacement.Pantalon => cat.couleursPantalons,
            CataloguePiecesPnj.Emplacement.Chaussures => cat.couleursChaussures,
            CataloguePiecesPnj.Emplacement.Chapeau => cat.couleursChapeaux,
            _ => null,
        };

        // Une ligne de pastilles (la liste du catalogue) + la couleur libre ; « Origine » = la couleur d'origine du vêtement (alpha 0).
        static void Couleur(SerializedProperty prop, Color[] liste, bool origine)
        {
            EditorGUILayout.BeginHorizontal();
            GUILayout.Space(EditorGUIUtility.labelWidth);
            if (liste != null)
                foreach (var c in liste)
                    if (Pastille(c, prop.colorValue.a > 0f && Proche(prop.colorValue, c))) prop.colorValue = new Color(c.r, c.g, c.b, 1f);
            if (origine && GUILayout.Button(prop.colorValue.a <= 0f ? "[Origine]" : "Origine", GUILayout.Width(62))) prop.colorValue = Color.clear;
            EditorGUILayout.EndHorizontal();
            if (prop.colorValue.a > 0f)
            {
                EditorGUI.BeginChangeCheck();
                var c = EditorGUILayout.ColorField(new GUIContent(" "), prop.colorValue, true, false, false);
                if (EditorGUI.EndChangeCheck()) prop.colorValue = new Color(c.r, c.g, c.b, 1f);
            }
        }

        static bool Pastille(Color c, bool choisie)
        {
            var r = GUILayoutUtility.GetRect(22, 22, GUILayout.Width(22), GUILayout.Height(22));
            if (choisie) EditorGUI.DrawRect(r, Color.white);
            EditorGUI.DrawRect(new Rect(r.x + 2, r.y + 2, r.width - 4, r.height - 4), new Color(c.r, c.g, c.b, 1f));
            return GUI.Button(r, GUIContent.none, GUIStyle.none);
        }

        static bool Proche(Color a, Color b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) < 0.01f;

        void Curseur(string champ, string libelle) => EditorGUILayout.PropertyField(serializedObject.FindProperty(champ), new GUIContent(libelle));

        static void Titre(string texte)
        {
            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField(texte, EditorStyles.boldLabel);
        }
    }
}
