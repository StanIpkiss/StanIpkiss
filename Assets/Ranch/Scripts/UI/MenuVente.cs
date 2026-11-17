using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ranch
{
    // La fiche de l'acheteur, dans le style des magasins : l'image de la bête apportée, ses caractéristiques,
    // le détail du prix (calculé par l'acheteur : chacun a ses tarifs) et « Vendre ».
    public class MenuVente : MenuPnj
    {
        [SerializeField] Image grandeImage;
        [SerializeField] TMP_Text texteNom;
        [SerializeField] TMP_Text texteFiche;
        [SerializeField] TMP_Text textePrix;
        [SerializeField] Button boutonVendre;
        [Tooltip("Une image par type de bête : veau femelle, veau mâle, vache, taureau.")]
        [SerializeField] Sprite[] images;
        [Tooltip("Le titre de la fiche, changé selon l'acheteur (trouvé seul : l'enfant « Titre » du panneau).")]
        [SerializeField] TMP_Text texteTitre;

        Acheteur acheteur;

        protected override void Awake()
        {
            base.Awake();
            SonsInterface.Brancher(boutonVendre, clic: false);   // survol, refus s'il est grisé ; la vente joue son propre son
            boutonVendre.onClick.AddListener(Vendre);
            if (!texteTitre)
            {
                var titre = Panneau.transform.Find("Titre");
                if (titre) texteTitre = titre.GetComponent<TMP_Text>();
            }
        }

        // Une seule fiche pour tous les acheteurs : elle prend le titre de celui qui l'ouvre.
        public void Ouvrir(Acheteur source, Mains mainsDuJoueur)
        {
            acheteur = source;
            if (texteTitre) texteTitre.text = Langue.T(source.Titre);
            Ouvrir(mainsDuJoueur, source.GetComponentInParent<HorairesOuverture>());
        }

        void Vendre()
        {
            var bete = acheteur.BeteApportee(mains);
            if (!bete || acheteur.RefusPour(bete) != null) { SonsInterface.Sons.commun.refus.Jouer(); return; }
            MenuBoucher.JouerSonVente();   // le son de la transaction, comme le boucher et les commerces
            acheteur.Vendre(bete);
            Fermer();
        }

        protected override bool Rafraichir()
        {
            var bete = acheteur.BeteApportee(mains);
            if (!bete) return false;
            int type = (bete.EstAdulte ? 2 : 0) + (bete.SexeBete == Bovin.Sexe.Taureau ? 1 : 0);
            grandeImage.sprite = images != null && type < images.Length ? images[type] : null;
            grandeImage.enabled = grandeImage.sprite;
            // Le poids et la santé bougent : la fiche et le prix sont rafraîchis en continu.
            texteNom.text = Langue.T($"{bete.Nom}\n<size=70%><color={CouleursTexte.Libelle}>{bete.Description}</color></size>");
            string refus = acheteur.RefusPour(bete);
            string calcul = acheteur.PrixEstImpose(bete) ? "Prix proposé par l'acheteur" : refus ?? acheteur.DetailPrix(bete);
            texteFiche.text = Langue.T(acheteur.Tableau(bete) + $"\n<size=85%><color={(refus != null ? CouleursTexte.Manque : CouleursTexte.Libelle)}>{calcul}</color></size>");
            textePrix.text = Langue.T(refus == null ? $"{acheteur.Prix(bete)} €" : $"<color={CouleursTexte.Manque}>Refusée</color>");
            boutonVendre.interactable = refus == null;
            var libelle = boutonVendre.GetComponentInChildren<TMP_Text>();
            libelle.text = Langue.T(refus == null ? $"Vendre · {acheteur.Prix(bete)} €" : "Il n'en veut pas");
            libelle.color = refus == null ? Color.white : new Color(1f, 1f, 1f, 0.45f);
            return true;
        }
    }
}
