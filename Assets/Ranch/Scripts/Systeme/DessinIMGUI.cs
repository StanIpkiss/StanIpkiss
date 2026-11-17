using UnityEngine;

namespace Ranch
{
    // Un OnGUI porté à part (Sauvegarde, SauvegardeTutoriel, MenuPartie) : le composant n'est activé que quand il y a quelque chose à dessiner
    // (écran noir, menu ouvert) ; un OnGUI permanent, lui, est appelé plusieurs fois par image même quand il ne dessine rien.
    public class DessinIMGUI : MonoBehaviour
    {
        System.Action dessiner;

        // Pose le composant sur l'objet, éteint : l'appelant l'allume (enabled = true) quand il a quelque chose à dessiner.
        public static DessinIMGUI Poser(GameObject objet, System.Action dessiner)
        {
            var d = objet.AddComponent<DessinIMGUI>();
            d.dessiner = dessiner;
            d.enabled = false;
            return d;
        }

        void OnGUI() => dessiner?.Invoke();
    }
}
