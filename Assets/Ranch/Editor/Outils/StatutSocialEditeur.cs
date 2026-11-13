using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Pour ESSAYER la barre du statut social (2026-11-12, Benjamin : « comment je pourrais tester ? ») : en Play, sur le composant
    // StatutSocial du joueur, une ligne par clan avec des boutons -10 / -5 / +5 / +10 (le vrai chemin du jeu : la barre apparaît),
    // et « Gain Reed, perte Hill » pour voir deux clans d'un coup. Hors Play : les curseurs seulement.
    [CustomEditor(typeof(StatutSocial))]
    public class StatutSocialEditeur : Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            if (!Application.isPlaying) return;
            var s = (StatutSocial)target;
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Essayer la barre (Play)", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Territoire ici", Clans.Nom(StatutSocial.ClanIci(s)) is { Length: > 0 } nom ? nom : "terre neutre");
            foreach (var clan in Clans.Tous)
            {
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField(clan.ToString(), GUILayout.Width(50f));
                foreach (float ecart in new[] { -10f, -5f, 5f, 10f })
                    if (GUILayout.Button(ecart > 0f ? $"+{ecart}" : ecart.ToString())) s.Changer(clan, ecart);
                EditorGUILayout.EndHorizontal();
            }
            if (GUILayout.Button("Gain Reed +8, perte Hill -4 (deux clans d'un coup)"))
            {
                s.Changer(Clan.Reed, 8f);
                s.Changer(Clan.Hill, -4f);
            }
            Repaint();
        }
    }
}
