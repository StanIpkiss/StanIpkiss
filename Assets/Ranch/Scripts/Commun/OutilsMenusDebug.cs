using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ranch
{
    // Les noms de scènes que le code reconnaît.
    public static class ScenesRanch
    {
        public const string BacASable = "BacASable";
        public const string CartePrincipale = "CartePrincipale";
        // (2026-12-08, Benjamin : « un copier-coller de la carte principale ; dans l'autre carte, des parties de debug où je peux
        // sauvegarder ce que j'ai fait en debug ») : la CARTE DE DEBUG, copie de la carte principale (outil « Carte de debug : recopier la
        // carte principale ») ; tout s'y passe comme sur la carte principale, ses sauvegardes sont à part (un fichier par scène), et le
        // debug [F8] n'y bloque pas la sauvegarde (DebugJeu.BloqueLaSauvegarde).
        public const string CarteDebug = "CarteDebug";
        public const string CheminCarteDebug = "Assets/Ranch/Scenes/Essais/CarteDebug.unity";

        // La carte principale ou sa copie de debug (ce qui est posé tout seul sur la carte principale l'est aussi sur la copie).
        public static bool EstCartePrincipale(string scene) => scene == CartePrincipale || scene == CarteDebug;
        public static bool EstCarteDebug => SceneManager.GetActiveScene().name == CarteDebug;
    }

    // Pose un composant tout seul dans les scènes qui le demandent (sans cela, il faudrait l'ajouter à la main) : à appeler depuis une
    // méthode [RuntimeInitializeOnLoadMethod(BeforeSceneLoad)] du composant. Jamais en double : si la scène en a déjà un, rien n'est posé.
    public static class PoseAutomatique
    {
        public static void Abonner<T>(string nomObjet, Func<Scene, bool> quand) where T : MonoBehaviour => Pose<T>.Abonner(nomObjet, quand);

        static class Pose<T> where T : MonoBehaviour
        {
            static string nom;
            static Func<Scene, bool> condition;

            public static void Abonner(string nomObjet, Func<Scene, bool> quand)
            {
                nom = nomObjet;
                condition = quand;
                SceneManager.sceneLoaded -= Charger;
                SceneManager.sceneLoaded += Charger;
            }

            static void Charger(Scene scene, LoadSceneMode mode)
            {
                if (!condition(scene) || UnityEngine.Object.FindFirstObjectByType<T>() != null) return;
                new GameObject(nom).AddComponent<T>();
            }
        }
    }

    // Ce qu'un menu de test (IMGUI) fait en s'ouvrant : le jeu s'arrête, la souris est libre, et le joueur ne regarde plus autour de lui (sans
    // cela, le premier clic sur un bouton recapturerait le curseur). À la fermeture, tout est rendu comme avant.
    public sealed class JoueurFigePourMenu
    {
        Mains mains;
        bool miniJeuAvant, menuOuvertAvant, regardBloqueAvant, curseurVisibleAvant;
        CursorLockMode curseurAvant;

        public void Figer(UnityEngine.Object demandeur)
        {
            curseurAvant = Cursor.lockState;
            curseurVisibleAvant = Cursor.visible;
            mains = UnityEngine.Object.FindAnyObjectByType<Mains>();
            if (mains)
            {
                miniJeuAvant = mains.MiniJeuEnCours;
                menuOuvertAvant = mains.MenuOuvert;
                regardBloqueAvant = mains.Joueur && mains.Joueur.RegardBloque;
                mains.MiniJeuEnCours = true;
                mains.MenuOuvert = true;
                if (mains.Joueur) mains.Joueur.RegardBloque = true;
            }
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            // Le jeu s'arrête tant que le menu est ouvert : sans cela, la partie continuerait derrière.
            Pause.Demander(demandeur);
        }

        public void Rendre(UnityEngine.Object demandeur)
        {
            Pause.Liberer(demandeur);
            if (mains)
            {
                mains.MiniJeuEnCours = miniJeuAvant;
                mains.MenuOuvert = menuOuvertAvant;
                if (mains.Joueur) mains.Joueur.RegardBloque = regardBloqueAvant;
            }
            Cursor.lockState = curseurAvant;
            Cursor.visible = curseurVisibleAvant;
        }
    }

    // Le choix de la langue, dans les menus de test.
    public static class ChoixLangue
    {
        public static void Dessiner()
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(Langue.T("Langue"), GUILayout.Width(90f));
            if (GUILayout.Toggle(Langue.Actuelle == CodeLangue.Francais, "Français", GUI.skin.button, GUILayout.Height(28f))) Langue.Changer(CodeLangue.Francais);
            if (GUILayout.Toggle(Langue.Actuelle == CodeLangue.Anglais, "English", GUI.skin.button, GUILayout.Height(28f))) Langue.Changer(CodeLangue.Anglais);
            GUILayout.EndHorizontal();
        }
    }

    public static class Formats
    {
        // « 12 min 05 s ».
        public static string Duree(float secondes) => $"{Mathf.FloorToInt(secondes / 60f)} min {Mathf.FloorToInt(secondes % 60f):00} s";
    }
}
