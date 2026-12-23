using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // TESTER ÉTAPE PAR ÉTAPE (2026-12-22, Benjamin : « quand on fait une mécanique, j'aimerais pouvoir tester chaque étape : les étapes où ça échoue, les étapes
    // où ça réussit ») : un bouton par étape, qui met le jeu exactement à ce moment-là. Pas en jeu : il lance le Play d'abord. En jeu : tout de suite, autant de
    // fois qu'on veut. Une mécanique de plus = une entrée dans « Mecaniques » (ses étapes, son état en clair, comment les lancer).
    public class FenetreEtapes : EditorWindow
    {
        public enum Genre { Normal, Reussi, Echoue }

        public class Etape
        {
            public string cle, nom, attendu;
            public Genre genre;
            public Etape(string cle, string nom, string attendu, Genre genre = Genre.Normal) { this.cle = cle; this.nom = nom; this.attendu = attendu; this.genre = genre; }
        }

        class Mecanique
        {
            public string nom, choix, journal;
            public string[] variantes;                    // un choix à faire avant (vide : aucun)
            public Etape[] etapes;
            public System.Func<bool> prete;               // en jeu, dans sa scène
            public System.Action<string, int> aller;      // en jeu : se mettre à cette étape
            public System.Action<string, int> lancer;     // pas en jeu : lancer le Play, puis l'étape
            public System.Func<string> etat;
        }

        static readonly Mecanique[] Mecaniques =
        {
        };

        [OutilRanch("Ranch/Essais/Tester étape par étape")]
        public static void Ouvrir() => GetWindow<FenetreEtapes>("Étape par étape");

        [SerializeField] int mecanique, variante;
        [SerializeField] string derniere = "";
        Vector2 defil;

        void OnInspectorUpdate() => Repaint();

        void OnGUI()
        {
            if (Mecaniques.Length == 0) { EditorGUILayout.HelpBox("Aucune mécanique à tester étape par étape en ce moment.", MessageType.None); return; }
            var noms = System.Array.ConvertAll(Mecaniques, m => m.nom);
            mecanique = Mathf.Clamp(mecanique, 0, noms.Length - 1);
            if (noms.Length > 1) mecanique = EditorGUILayout.Popup("Mécanique", mecanique, noms);
            else EditorGUILayout.LabelField(noms[0].ToUpperInvariant(), EditorStyles.boldLabel);
            var meca = Mecaniques[mecanique];
            bool enJeu = Application.isPlaying && meca.prete();

            EditorGUILayout.HelpBox(enJeu ? meca.etat() : "Clique une étape : le jeu se lance et t'y met directement.", MessageType.None);
            if (meca.variantes.Length > 0)
            {
                EditorGUILayout.LabelField(meca.choix, EditorStyles.boldLabel);
                variante = GUILayout.Toolbar(Mathf.Clamp(variante, 0, meca.variantes.Length - 1), meca.variantes, GUILayout.Height(26f));
            }
            EditorGUILayout.Space(4f);
            defil = EditorGUILayout.BeginScrollView(defil);
            foreach (var e in meca.etapes)
            {
                var avant = GUI.backgroundColor;
                if (e.genre != Genre.Normal) GUI.backgroundColor = e.genre == Genre.Reussi ? new Color(0.6f, 1f, 0.6f) : new Color(1f, 0.62f, 0.58f);
                bool clic = GUILayout.Button((e.cle == derniere ? "▶ " : "") + e.nom, GUILayout.Height(32f));
                GUI.backgroundColor = avant;
                EditorGUILayout.LabelField(e.attendu, EditorStyles.wordWrappedMiniLabel);
                if (!clic) continue;
                derniere = e.cle;
                string cle = e.cle;
                int v = variante;
                if (enJeu) meca.aller(cle, v);
                else EditorApplication.delayCall += () => meca.lancer(cle, v);
            }
            EditorGUILayout.EndScrollView();
            EditorGUILayout.LabelField("Journal : " + meca.journal, EditorStyles.miniLabel);
        }
    }
}
