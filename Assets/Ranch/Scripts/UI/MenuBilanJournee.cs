using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ranch
{
    // L'écran de la nuit, quand on se couche : tout l'écran est noir (on ne voit plus le jeu), au centre
    // un panneau avec le temps passé au ranch et l'argent gagné (ou perdu) dans la journée. Le jeu est en pause jusqu'à « Continuer »,
    // qui lance la nouvelle journée. Ouvert par le lit.
    public class MenuBilanJournee : MenuPnj
    {
        [Tooltip("Le temps passé au ranch (jours, semaines, années), sous le titre.")]
        [SerializeField] TMP_Text texteJours;
        [SerializeField] TMP_Text texteBilan;
        [SerializeField] Button boutonContinuer;
        [SerializeField] Color couleurGain = new Color(0.55f, 0.88f, 0.48f);
        [SerializeField] Color couleurPerte = new Color(1f, 0.4f, 0.32f);

        protected override bool FermeAuClavier => false;

        protected override void Awake()
        {
            base.Awake();
            SonsInterface.Brancher(boutonContinuer);   // survol et clic (avant Continuer : le clic sonne même si le menu se ferme) ; ouverture et fermeture : MenuPnj
            boutonContinuer.onClick.AddListener(Continuer);
        }

        public void Ouvrir(int bilan, int joursEcoules, Mains mainsDuJoueur)
        {
            texteJours.text = Langue.T($"{Temps.Duree(joursEcoules)} au ranch");
            texteBilan.text = $"{(bilan > 0 ? "+" : "")}{bilan} €";
            texteBilan.color = bilan < 0 ? couleurPerte : couleurGain;
            // Par-dessus tout le reste de l'interface (barre d'inventaire…).
            Panneau.transform.SetAsLastSibling();
            Ouvrir(mainsDuJoueur);
            Pause.Demander(this);
        }

        void Continuer()
        {
            Pause.Liberer(this);
            Fermer();
        }

        // Quitter le Play pendant la nuit ne doit pas laisser le jeu en pause.
        void OnDestroy() => Pause.Liberer(this);

        protected override bool Rafraichir() => true;
    }
}
