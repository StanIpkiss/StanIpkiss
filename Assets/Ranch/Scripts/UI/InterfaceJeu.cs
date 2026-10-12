using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ranch
{
    // Le texte d'interaction au centre et la fiche du bœuf regardé.
    // N'a aucune logique de jeu : il lit l'état et l'affiche.
    public class InterfaceJeu : MonoBehaviour
    {
        [SerializeField] ReglagesRanch reglages;

        [Header("Éléments d'UI")]
        [SerializeField] TMP_Text texteInvite;
        [Tooltip("Commandes d'un mini-jeu, en bas de l'écran pour ne pas masquer le geste.")]
        [SerializeField] TMP_Text texteConsigne;
        [SerializeField] GameObject panneauInspection;
        [SerializeField] TMP_Text texteInspection;
        [SerializeField] Argent argent;
        [SerializeField] TMP_Text texteArgent;
        [Tooltip("Court message de confirmation (sauvegarde), en haut au centre.")]
        [SerializeField] TMP_Text texteMessage;

        float finMessage;

        public void AfficherMessage(string message)
        {
            texteMessage.text = message;
            texteMessage.gameObject.SetActive(true);
            // En temps réel : le message s'efface aussi pendant une pause.
            finMessage = Time.unscaledTime + 2f;
        }

        Boeuf boeufInspecte;

        void Update()
        {
            texteArgent.text = $"{argent.Solde} €";
            if (texteMessage.gameObject.activeSelf && Time.unscaledTime > finMessage) texteMessage.gameObject.SetActive(false);
            if (boeufInspecte) texteInspection.text = DecrireBoeuf(boeufInspecte);
            else if (panneauInspection.activeSelf) panneauInspection.SetActive(false);
        }

        public void AfficherInvite(string texte, bool peutAgir)
        {
            bool visible = !string.IsNullOrEmpty(texte);
            texteInvite.gameObject.SetActive(visible);
            if (!visible) return;
            texteInvite.text = texte;
            texteInvite.color = peutAgir ? Color.white : new Color(1f, 1f, 1f, 0.6f);
        }

        public void AfficherConsigne(string texte)
        {
            bool visible = !string.IsNullOrEmpty(texte);
            texteConsigne.gameObject.SetActive(visible);
            if (visible) texteConsigne.text = texte;
        }

        public void AfficherInspection(Boeuf boeuf)
        {
            boeufInspecte = boeuf;
            panneauInspection.SetActive(boeuf);
        }

        string DecrireBoeuf(Boeuf b)
        {
            return $"<b>{b.Nom}</b>\n" +
                   $"<i>{b.Description}</i>\n" +
                   $"Soif : {Colorer(b.Soif)}\n" +
                   $"Faim : {Colorer(b.Faim)}\n" +
                   $"Santé : {Colorer(b.Sante)}\n" +
                   $"Poids : {b.Poids:0} kg · {b.AgeMois:0} mois\n" +
                   $"Qualité : {b.Qualite:0} ({reglages.QualiteElevage(b)})";
        }

        // Rouge = danger (santé qui baisse bientôt), orange = ne grossit plus, vert = profite.
        string Colorer(float valeur)
        {
            string couleur = valeur <= 20f ? CouleursTexte.Danger
                : valeur <= reglages.seuilBienNourri ? CouleursTexte.Attention
                : CouleursTexte.Ok;
            return $"<color={couleur}>{valeur:0}</color>";
        }
    }
}
