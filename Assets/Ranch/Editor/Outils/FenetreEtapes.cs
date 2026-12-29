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
            public (string nom, System.Action faire)[][] boutons = new (string, System.Action)[0][];   // en jeu : de petits boutons, une ligne par groupe
        }

        static readonly Mecanique[] Mecaniques =
        {
            // (2026-12-29, Benjamin : « le joueur, il est tout seul. Et au fur et à mesure, il pourra grandir […] j'aimerais qu'on puisse tester tout ensemble »)
            new Mecanique
            {
                nom = ConstructeurScene.NomMecaniqueGrandir, journal = "Logs/Tests/ranch_qui_grandit.txt", variantes = new string[0],
                etapes = new[]
                {
                    new Etape("0", "1. Le début : John tout seul", "Une cabane, trois poules, un champ de foin mûr, 700 $. Tout le reste est en forêt. C'est la vraie partie : à jouer d'ici."),
                    new Etape("1", "2. Le milieu : deux hommes, un pâturage", "Trois morceaux de plus ouverts, un logement, deux champs, trois bêtes dont une à vendre."),
                    new Etape("2", "3. La fin : tout est ouvert", "Six hommes, le chalet, trois pâturages, neuf bêtes.", Genre.Reussi),
                },
                prete = () => EssaiRanchQuiGrandit.Instance,
                aller = (cle, _) => ConstructeurScene.LancerGrandir(int.Parse(cle)),
                lancer = (cle, _) => ConstructeurScene.LancerGrandir(int.Parse(cle)),
                etat = () => EssaiRanchQuiGrandit.Instance.Etat(),
                boutons = new (string, System.Action)[][]
                {
                    new (string, System.Action)[] { ("Au ranch", () => EssaiRanchQuiGrandit.Instance.AllerAuRanch()), ("Au PC", () => EssaiRanchQuiGrandit.Instance.AllerAuPC()), ("Chez le voisin", () => EssaiRanchQuiGrandit.Instance.AllerChezLeVoisin()), ("En ville", () => EssaiRanchQuiGrandit.Instance.AllerEnVille()) },
                    new (string, System.Action)[] { ("+ 300 $", () => EssaiRanchQuiGrandit.Instance.AjouterArgent(300)), ("+ 4 bottes", () => EssaiRanchQuiGrandit.Instance.AjouterBottes(4)), ("+ 10 troncs", () => EssaiRanchQuiGrandit.Instance.AjouterTroncs(10)), ("+ 12 œufs", () => EssaiRanchQuiGrandit.Instance.AjouterOeufs(12)) },
                    new (string, System.Action)[] { ("Mûrir les champs", () => EssaiRanchQuiGrandit.Instance.MurirLesChamps()), ("Finir le morceau", () => EssaiRanchQuiGrandit.Instance.FinirLeMorceau()), ("Jour suivant", () => EssaiRanchQuiGrandit.Instance.JourSuivant()) },
                    new (string, System.Action)[] { ("Vitesse ×1", () => EssaiRanchQuiGrandit.Instance.ChangerVitesse(1f)), ("×3", () => EssaiRanchQuiGrandit.Instance.ChangerVitesse(3f)), ("×6", () => EssaiRanchQuiGrandit.Instance.ChangerVitesse(6f)) },
                },
            },
            // (2026-12-29, Benjamin : « dans le debug une évolution, c'est-à-dire où on part du point 0 et on part à la fin où on a tout »)
            new Mecanique
            {
                nom = ConstructeurScene.NomMecaniqueForet, journal = "Logs/Tests/ranch_foret.txt", variantes = new string[0],
                etapes = new[]
                {
                    new Etape("100", "VOIR L'ÉVOLUTION, du début à la fin", "Un film de moins d'une minute, vu d'en haut : le ranch passe par toutes les étapes. À la fin, tu es dans le ranch fini.", Genre.Reussi),
                    new Etape("0", "0. Le départ", "La cabane et son PC, un petit poulailler, un cheval, deux hommes, 6 œufs. Le reste du ranch est en forêt."),
                    new Etape("1", "1. Ils coupent", "Tes deux hommes abattent la forêt du sud-ouest ; trois troncs à ramener au tas avec le lasso."),
                    new Etape("2", "2. Un morceau ouvert", "La place est libre et il y a du bois au tas : au PC, pose ta première construction."),
                    new Etape("3", "3. Le logement", "Deux lits de plus, donc deux hommes de plus, qui mangent aussi."),
                    new Etape("4", "4. Un deuxième poulailler", "Deux morceaux ouverts, de quoi nourrir quatre hommes."),
                    new Etape("5", "5. Le chalet monte", "Cinq morceaux ouverts ; tes quatre hommes sont sur le chantier du chalet."),
                    new Etape("6", "6. La fin", "Toute la forêt est ouverte, le chalet est fini, huit hommes.", Genre.Reussi),
                },
                prete = () => EssaiRanchForet.Instance,
                aller = (cle, _) => ConstructeurScene.LancerRanchForet(int.Parse(cle)),
                lancer = (cle, _) => ConstructeurScene.LancerRanchForet(int.Parse(cle)),
                etat = () => EssaiRanchForet.Instance.Etat(),
                boutons = new (string, System.Action)[][]
                {
                    new (string, System.Action)[] { ("M'amener au PC", () => EssaiRanchForet.Instance.AllerAuPC()), ("M'amener à l'entrée", () => EssaiRanchForet.Instance.AllerAuRanch()), ("Jour suivant", () => EssaiRanchForet.Instance.JourSuivant()) },
                    new (string, System.Action)[] { ("+ 10 troncs", () => EssaiRanchForet.Instance.AjouterTroncs(10)), ("Troncs au sol → au tas", () => EssaiRanchForet.Instance.ToutAuTas()), ("+ 12 œufs", () => EssaiRanchForet.Instance.AjouterOeufs(12)) },
                    new (string, System.Action)[] { ("Vitesse ×1", () => EssaiRanchForet.Instance.ChangerVitesse(1f)), ("×3", () => EssaiRanchForet.Instance.ChangerVitesse(3f)), ("×6", () => EssaiRanchForet.Instance.ChangerVitesse(6f)) },
                },
            },
        };

        // Ouverte sur cette mécanique (par son « TOUT LANCER »).
        internal static void OuvrirSur(string nom)
        {
            var f = GetWindow<FenetreEtapes>("Étape par étape");
            f.mecanique = Mathf.Max(0, System.Array.FindIndex(Mecaniques, m => m.nom == nom));
        }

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
            if (enJeu)
                foreach (var ligne in meca.boutons)
                {
                    EditorGUILayout.BeginHorizontal();
                    foreach (var (nom, faire) in ligne) if (GUILayout.Button(nom, GUILayout.Height(24f))) faire();
                    EditorGUILayout.EndHorizontal();
                }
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
