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
            new Mecanique
            {
                nom = "Mon argent sur la table (Sam)", choix = "LA PROMESSE", variantes = new[] { "2 bêtes, 500 $", "4 bêtes, 1 000 $", "6 bêtes, 1 500 $" },
                journal = "Logs/Tests/negociation_boucherie.txt",
                etapes = new[]
                {
                    new Etape("debut", "1. La première rencontre", "Tu es au comptoir, 1 500 $ en poche. Parle à Sam : il ne te connaît pas."),
                    new Etape("montrer", "2. Je montre mon argent", "L'écran des trois sommes est ouvert. Pose l'argent : Sam le prend et l'empoche."),
                    new Etape("debout", "2 bis. Pareil, Sam n'est pas à son comptoir", "Face à face, debout : il prend l'argent dans ta main."),
                    new Etape("pauvre", "2 ter. Je n'ai pas assez d'argent", "Tu n'as que 700 $ : seule la première somme se choisit."),
                    new Etape("attend", "3. Il attend ses bêtes", "Il a ton argent. Parle-lui : il te dit combien il en manque."),
                    new Etape("livrer", "4. Je livre", "Les bêtes promises sont dans le camion, devant l'abattoir. Recule, ouvre, décharge, puis retourne voir Sam."),
                    new Etape("reussi", "RÉUSSI : tout est livré", "Parle à Sam : il te paye les bêtes, puis repose ta mise sur le comptoir. Reprends-la.", Genre.Reussi),
                    new Etape("negocie", "RÉUSSI, ensuite : il négocie", "Ta mise est déjà reprise. Parle-lui : il accepte de négocier.", Genre.Reussi),
                    new Etape("echoue", "ÉCHOUÉ : les trois jours sont passés", "Rien n'est livré. La livraison ratée s'affiche ; parle à Sam : il garde ta mise.", Genre.Echoue),
                    new Etape("demain", "ÉCHOUÉ, le même jour", "Il a gardé ta mise. Parle-lui : il te dit de revenir demain.", Genre.Echoue),
                    new Etape("refaire", "ÉCHOUÉ, le lendemain : je recommence", "Il te reste 1 500 $ moins la mise perdue. Parle-lui : tu peux miser de nouveau, si tu as assez.", Genre.Echoue),
                },
                prete = () => EssaiNegociation.Instance && EssaiNegociation.Instance.MiseDeSam,
                aller = (cle, i) => EssaiNegociation.Instance.EssaiMise(cle, i),
                lancer = (cle, i) => ConstructeurScene.LancerEssaiRemorque($"mise:{cle}:{i}"),
                etat = () => EssaiNegociation.Instance.EtatMise,
            },
        };

        [OutilRanch("Ranch/Essais/Tester étape par étape")]
        public static void Ouvrir() => GetWindow<FenetreEtapes>("Étape par étape");

        [SerializeField] int mecanique, variante;
        [SerializeField] string derniere = "";
        Vector2 defil;

        void OnInspectorUpdate() => Repaint();

        void OnGUI()
        {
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
