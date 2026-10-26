using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Ranch
{
    // Le texte d'interaction au centre et la fiche de la bête regardée.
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
        [SerializeField] TMP_Text texteArgent;
        [Tooltip("Court message de confirmation (sauvegarde), en haut au centre.")]
        [SerializeField] TMP_Text texteMessage;

        Canvas canvas;
        // La touche de ReglagesRanch a inversé l'option « Masquer l'interface » (le temps de la partie).
        bool basculee;
        // Le jeu cache toute l'interface un moment (la fiche d'un cheval en main) : un compteur, sans toucher aux réglages.
        static int masquages;

        public static void Masquer(bool masque) => masquages = Mathf.Max(0, masquages + (masque ? 1 : -1));
        float finMessage;

        public void AfficherMessage(string message)
        {
            texteMessage.text = message;
            texteMessage.gameObject.SetActive(true);
            // En temps réel : le message s'efface aussi pendant une pause.
            finMessage = Time.unscaledTime + 2f;
        }

        Animal animalInspecte;

        void Update()
        {
            // Masquer l'interface : l'option de ReglagesRanch, inversée par sa touche.
            var clavier = Keyboard.current;
            if (reglages && clavier != null && clavier[reglages.toucheMasquerInterface].wasPressedThisFrame) basculee = !basculee;
            if (!canvas) canvas = GetComponentInParent<Canvas>();
            if (canvas) canvas.enabled = (!(reglages && reglages.masquerInterface) ^ basculee) && masquages == 0;

            texteArgent.text = $"{Argent.Solde} €";
            if (texteMessage.gameObject.activeSelf && Time.unscaledTime > finMessage) texteMessage.gameObject.SetActive(false);
            if (animalInspecte) texteInspection.text = Decrire(animalInspecte);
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

        // La fiche de la bête regardée (null : aucune).
        public void AfficherInspection(Animal animal)
        {
            animalInspecte = animal;
            panneauInspection.SetActive(animal);
        }

        // Chaque espèce a sa fiche : on n'y montre que ce qu'elle a.
        string Decrire(Animal animal) => animal switch
        {
            Bovin b => DecrireBovin(b),
            Poule p => DecrirePoule(p),
            Cheval c => DecrireCheval(c),
            _ => "",
        };

        string DecrireBovin(Bovin b)
        {
            return $"<b>{b.Nom}</b>\n" +
                   $"<i>{b.Description}</i>\n" +
                   $"Soif : {Colorer(b.Soif, reglages.seuilBienNourri)}\n" +
                   $"Faim : {Colorer(b.Faim, reglages.seuilBienNourri)}\n" +
                   $"Santé : {Colorer(b.Sante, reglages.seuilBienNourri)}\n" +
                   $"Poids : {b.Poids:0} kg · {b.AgeMois:0} mois\n" +
                   $"Qualité : {b.Qualite:0} ({reglages.QualiteElevage(b)})";
        }

        string DecrireCheval(Cheval c)
        {
            return "<b>Cheval</b>\n" +
                   $"Soif : {Colorer(c.Soif, c.SeuilBienNourri)}\n" +
                   $"Faim : {Colorer(c.Faim, c.SeuilBienNourri)}\n" +
                   $"Santé : {Colorer(c.Sante, c.SeuilBienNourri)}\n" +
                   $"Propreté : {Colorer(c.Proprete, c.SeuilBienNourri)}\n" +
                   $"Qualité : {c.Qualite:0}" + Education(c);
        }

        // Ce qu'on a appris au cheval (voir EducationCheval) : rien tant qu'on ne l'a pas éduqué.
        static string Education(Cheval c)
        {
            var education = c.GetComponent<EducationCheval>();
            string resume = education ? education.Resume : "";
            return resume.Length > 0 ? "\n" + resume : "";
        }

        string DecrirePoule(Poule p)
        {
            return $"<b>{p.Nom}</b>\n" +
                   (p.Ponte != "" ? $"<i>{p.Ponte}</i>\n" : "") +
                   $"Soif : {Colorer(p.Soif, p.SeuilBienNourri)}\n" +
                   $"Faim : {Colorer(p.Faim, p.SeuilBienNourri)}\n" +
                   $"Santé : {Colorer(p.Sante, p.SeuilBienNourri)}\n" +
                   $"Poids : {p.Poids:0.00} kg / {p.PoidsMaxAdulte:0.00} kg · {p.AgeMois:0} mois\n" +
                   $"Qualité : {p.Qualite:0} ({reglages.QualiteElevage(p)})";
        }

        // Rouge = danger, orange = sous le seuil (ne grossit plus, ou a faim), vert = profite.
        string Colorer(float valeur, float seuilAttention)
        {
            string couleur = valeur <= 20f ? CouleursTexte.Danger
                : valeur <= seuilAttention ? CouleursTexte.Attention
                : CouleursTexte.Ok;
            return $"<color={couleur}>{valeur:0}</color>";
        }
    }
}
