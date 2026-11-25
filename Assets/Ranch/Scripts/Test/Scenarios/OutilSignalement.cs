#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Ranch.Tests
{
    // L'outil [F11] « Signaler » (Docs/Outils.md) : F11 fige le jeu, une image et l'état du moment sont écrits dans Logs/Retours/<date>/,
    // et le jeu repart. La saisie de la phrase (IMGUI) ne passe pas par les touches simulées : l'enregistrement est déclenché directement.
    public class OutilSignalement : Scenario
    {
        public override string Description => "F11 : le jeu se fige, l'image et l'état sont écrits, le jeu repart";
        public override float DureeMax => 20f;

        public override IEnumerator Jouer(Banc banc)
        {
            yield return banc.ChargerScene("Assets/Ranch/Scenes/BacASable.unity");
            yield return banc.Attendre(0.5f);
            var outil = Object.FindAnyObjectByType<Signalement>();
            banc.Verifier(outil, "l'outil Signalement s'est posé tout seul");
            if (!outil) yield break;

            string racine = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Logs", "Retours");
            int avant = Directory.Exists(racine) ? Directory.GetDirectories(racine).Length : 0;

            // En temps réel : F11 met le jeu en pause, une attente en temps de jeu ne finirait jamais.
            banc.Touche(Key.F11, true);
            yield return new WaitForSecondsRealtime(0.1f);
            banc.Touche(Key.F11, false);
            yield return new WaitForSecondsRealtime(0.3f);
            banc.Verifier(Pause.Active, "F11 fige le jeu");
            banc.Verifier(Cursor.lockState == CursorLockMode.None, "la souris est libre pour écrire");

            typeof(Signalement).GetField("phrase", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(outil, "essai du banc");
            typeof(Signalement).GetMethod("Fermer", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(outil, new object[] { true });
            yield return null;
            banc.Verifier(!Pause.Active, "le jeu repart après l'enregistrement");

            var dossiers = Directory.Exists(racine) ? Directory.GetDirectories(racine).OrderBy(d => d).ToArray() : new string[0];
            banc.Verifier(dossiers.Length == avant + 1, "un dossier de signalement de plus");
            if (dossiers.Length == 0) yield break;
            string dernier = dossiers.Last();
            string texte = File.Exists(Path.Combine(dernier, "retour.txt")) ? File.ReadAllText(Path.Combine(dernier, "retour.txt")) : "";
            var image = new FileInfo(Path.Combine(dernier, "vue.jpg"));
            banc.Verifier(texte.Contains("essai du banc") && texte.Contains("== Joueur =="), "retour.txt a la phrase et l'état du joueur");
            banc.Verifier(image.Exists && image.Length > 5000, $"vue.jpg écrite ({(image.Exists ? image.Length / 1024 : 0)} Ko)");
            banc.Note($"taille de retour.txt : {texte.Length} caractères");
            // Le signalement de l'essai n'est pas un vrai retour de Benjamin : retiré.
            Directory.Delete(dernier, true);
        }
    }
}
#endif
