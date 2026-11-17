using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Ranch
{
    // Le HUD : le viseur (entouré quand on vise ce qui est utilisable), le texte de la séance d'éducation en bas, l'argent, les messages courts et les
    // jauges du cheval monté. Aucune phrase d'aide ni de commandes (2026-10-28). N'a aucune logique de jeu : il lit l'état et l'affiche.
    public class InterfaceJeu : MonoBehaviour
    {
        [SerializeField] ReglagesRanch reglages;

        [Header("Éléments d'UI")]
        [Tooltip("Le texte du bas : seulement la séance d'éducation en cours (aucune commande ni aide : règle du 2026-10-28).")]
        [SerializeField] TMP_Text texteConsigne;
        [SerializeField] TMP_Text texteArgent;
        [Tooltip("Court message de confirmation (sauvegarde), en haut au centre.")]
        [SerializeField] TMP_Text texteMessage;

        Canvas canvas;
        // La touche de ReglagesRanch a inversé l'option « Masquer l'interface » (le temps de la partie).
        bool basculee;
        // Le jeu cache toute l'interface un moment (la fiche d'un cheval en main) : un compteur, sans toucher aux réglages.
        static int masquages;

        public static void Masquer(bool masque) => masquages = Mathf.Max(0, masquages + (masque ? 1 : -1));
        public static bool EstMasquee => masquages > 0;
        float finMessage;
        int soldeAffiche = int.MinValue;

        public void AfficherMessage(string message)
        {
            texteMessage.text = Langue.T(message);
            texteMessage.gameObject.SetActive(true);
            // En temps réel : le message s'efface aussi pendant une pause.
            finMessage = Time.unscaledTime + 2f;
        }

        void Update()
        {
            // Masquer l'interface : l'option de ReglagesRanch, inversée par sa touche.
            var clavier = Keyboard.current;
            if (reglages && clavier != null && clavier[reglages.toucheMasquerInterface].wasPressedThisFrame) basculee = !basculee;
            if (!canvas) canvas = GetComponentInParent<Canvas>();
            if (canvas) canvas.enabled = (!(reglages && reglages.masquerInterface) ^ basculee) && masquages == 0;

            // Le texte n'est réécrit que si le solde change (écrire chaque image reconstruit le canvas pour rien).
            int solde = Argent.Solde;
            if (solde != soldeAffiche)
            {
                soldeAffiche = solde;
                texteArgent.text = $"{solde} €";
            }
            if (texteMessage.gameObject.activeSelf && Time.unscaledTime > finMessage) texteMessage.gameObject.SetActive(false);
        }

        // Aucun texte d'aide à l'écran (Benjamin, 2026-10-28) : ce qu'on vise ne s'écrit plus. Le seul signe : le viseur s'entoure d'un petit cercle
        // quand on vise quelque chose d'utilisable ([E]) ; le point du viseur (l'objet « Viseur » de la scène) disparaît alors : seul le cercle reste.
        Image cercleViseur;
        GameObject pointViseur;

        public void Viser(bool utilisable)
        {
            if (!cercleViseur)
            {
                if (!utilisable) return;
                var parent = canvas ? canvas.rootCanvas.transform : GetComponentInParent<Canvas>().rootCanvas.transform;
                cercleViseur = FabriqueUI.Panneau(parent, "CercleViseur", new Color(1f, 1f, 1f, 0.85f));
                cercleViseur.sprite = IconesDessinees.Anneau(0.72f);
                FabriqueUI.Placer(cercleViseur.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(22f, 22f));
                var point = parent.Find("Viseur");
                pointViseur = point ? point.gameObject : null;
            }
            cercleViseur.gameObject.SetActive(utilisable);
            if (pointViseur) pointViseur.SetActive(!utilisable);
        }

        // Ce que les scripts disent de ce qu'on vise (IInteractif.Decrire) : le texte n'est pas affiché, seul compte « on peut agir » (le viseur).
        public void AfficherInvite(string texte, bool peutAgir) => Viser(peutAgir && !string.IsNullOrEmpty(texte));

        public void AfficherConsigne(string texte)
        {
            bool visible = !string.IsNullOrEmpty(texte);
            texteConsigne.gameObject.SetActive(visible);
            if (visible) texteConsigne.text = Langue.T(texte);
        }

        JaugesMonture jaugesMonture;

        // Les jauges du cheval monté, en bas de l'écran (null : aucune). Créées à la première monte.
        public void AfficherMonture(Cheval cheval)
        {
            if (!jaugesMonture)
            {
                if (!cheval) return;
                var parent = canvas ? canvas.rootCanvas.transform : GetComponentInParent<Canvas>().rootCanvas.transform;
                jaugesMonture = JaugesMonture.Creer(parent);
            }
            jaugesMonture.Afficher(cheval);
        }

    }
}
