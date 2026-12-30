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

        // UN GAIN SE VOIT (2026-12-16, Benjamin : « je vois pas du tout que je gagne de l'argent ») : « +3 150 $ » en vert sous le solde, qui
        // grossit puis s'efface ; le solde monte jusqu'à sa nouvelle valeur. Plusieurs gains d'affilée s'additionnent.
        const float DureeMontee = 0.9f, DureeGain = 3f;
        TMP_Text texteGain;
        int soldeConnu, remplacementsVus, gain;
        float montreDepuis, debutMontee = -100f;
        int departMontee;

        void SuivreArgent()
        {
            int solde = Argent.Solde;
            if (soldeAffiche == int.MinValue || Argent.Remplacements != remplacementsVus)
            {
                remplacementsVus = Argent.Remplacements;
                soldeConnu = solde;
                gain = 0;
                debutMontee = -100f;
            }
            // (une interface cachée, un menu, une négociation : le gain attend qu'on puisse le voir)
            if (canvas && !canvas.enabled) return;
            if (solde != soldeConnu)
            {
                if (solde > soldeConnu)
                {
                    bool encore = gain > 0 && Time.unscaledTime - montreDepuis < DureeGain;
                    gain = (encore ? gain : 0) + solde - soldeConnu;
                    montreDepuis = debutMontee = Time.unscaledTime;
                    departMontee = soldeAffiche;
                }
                else { gain = 0; debutMontee = -100f; }   // une dépense : le solde tout de suite
                soldeConnu = solde;
            }
            float t = Mathf.Clamp01((Time.unscaledTime - debutMontee) / DureeMontee);
            int montre = t >= 1f ? solde : Mathf.RoundToInt(Mathf.Lerp(departMontee, solde, 1f - (1f - t) * (1f - t)));
            // Le texte n'est réécrit que si le chiffre change (écrire chaque image reconstruit le canvas pour rien).
            if (montre != soldeAffiche)
            {
                soldeAffiche = montre;
                texteArgent.text = Negociation.Dollars(montre);
            }
            MontrerGain();
        }

        int gainEcrit;

        void MontrerGain()
        {
            float age = Time.unscaledTime - montreDepuis;
            bool visible = gain > 0 && age < DureeGain;
            if (!visible)
            {
                if (texteGain && texteGain.gameObject.activeSelf) texteGain.gameObject.SetActive(false);
                return;
            }
            if (!texteGain)
            {
                texteGain = FabriqueUI.Texte(texteArgent.transform.parent, "Gain", "", 30, TextAnchor.UpperRight, new Color(0.55f, 0.9f, 0.4f));
                var r = texteGain.rectTransform;
                var modele = texteArgent.rectTransform;
                r.anchorMin = modele.anchorMin;
                r.anchorMax = modele.anchorMax;
                r.pivot = modele.pivot;
                r.sizeDelta = modele.sizeDelta;
                r.anchoredPosition = modele.anchoredPosition + new Vector2(0f, -38f);
                FabriqueUI.Contourer(texteGain, new Color(0f, 0f, 0f, 0.8f));
            }
            if (!texteGain.gameObject.activeSelf) texteGain.gameObject.SetActive(true);
            if (gainEcrit != gain) texteGain.text = "+" + Negociation.Dollars(gainEcrit = gain);
            texteGain.transform.localScale = Vector3.one * (1f + 0.35f * Mathf.Exp(-age * 9f));
            texteGain.alpha = Mathf.Clamp01((DureeGain - age) / 0.6f);
        }

        public void AfficherMessage(string message)
        {
            texteMessage.text = Langue.T(message);
            texteMessage.gameObject.SetActive(true);
            // En temps réel : le message s'efface aussi pendant une pause.
            finMessage = Time.unscaledTime + 2f;
        }

        // Un message qu'il faut le temps de lire ; plusieurs lignes : chacune se traduit à part.
        public void AfficherMessage(string message, float secondes)
        {
            texteMessage.text = string.Join("\n", System.Array.ConvertAll(message.Split('\n'), Langue.T));
            texteMessage.gameObject.SetActive(true);
            finMessage = Time.unscaledTime + secondes;
        }

        void Update()
        {
            // Masquer l'interface : l'option de ReglagesRanch, inversée par sa touche.
            var clavier = Keyboard.current;
            if (reglages && clavier != null && clavier[reglages.toucheMasquerInterface].wasPressedThisFrame) basculee = !basculee;
            if (!canvas) canvas = GetComponentInParent<Canvas>();
            if (canvas) canvas.enabled = (!(reglages && reglages.masquerInterface) ^ basculee) && masquages == 0;

            SuivreArgent();
            if (texteMessage.gameObject.activeSelf && Time.unscaledTime > finMessage) texteMessage.gameObject.SetActive(false);
        }

        // Aucun texte d'aide à l'écran (Benjamin, 2026-10-28) : ce qu'on vise ne s'écrit plus. Le seul signe : le viseur s'entoure d'un petit cercle
        // quand on vise quelque chose d'utilisable ([E]) ; le point du viseur (l'objet « Viseur » de la scène) disparaît alors : seul le cercle reste.
        Image cercleViseur;
        GameObject pointViseur;

        // AU VOLANT (2026-12-27, Benjamin : « le point d'interaction dans la voiture, il faut pas qu'il apparaisse ») : aucun point, sauf quand il tire par sa
        // fenêtre (TirParLaVitre) : là où on vise. « force » : pâle, il ne peut pas tirer par là ; « eclat » : une balle vient de toucher quelqu'un.
        Image imagePoint;
        Color couleurPoint;
        bool pointDuVolant;

        public void PointAuVolant(float force, float eclat)
        {
            if (cercleViseur) cercleViseur.gameObject.SetActive(false);
            if (!imagePoint)
            {
                var point = (canvas ? canvas.rootCanvas : GetComponentInParent<Canvas>().rootCanvas).transform.Find("Viseur");
                imagePoint = point ? point.GetComponent<Image>() : null;
                if (!imagePoint) return;
                couleurPoint = imagePoint.color;
            }
            pointDuVolant = true;
            imagePoint.gameObject.SetActive(force > 0.01f);
            Color c = Color.Lerp(couleurPoint, new Color(1f, 0.25f, 0.15f, 1f), eclat);
            c.a *= force;
            imagePoint.color = c;
        }

        public void Viser(bool utilisable)
        {
            if (pointDuVolant)
            {
                pointDuVolant = false;
                imagePoint.color = couleurPoint;
                imagePoint.gameObject.SetActive(!utilisable);
            }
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
