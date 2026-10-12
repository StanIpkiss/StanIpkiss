using UnityEngine;

namespace Ranch
{
    // Un tas chez le fournisseur, d'une nourriture donnée. On gare la camionnette
    // sur la planche à côté et on charge la benne à la fourche. Toujours frais.
    // Gratuit : il se renouvelle peu à peu jusqu'à sa disponibilité.
    // Payant : il est vide tant qu'on n'a pas acheté un stock au marchand (MarchandFoin).
    public class Fournisseur : MiniJeuFourche
    {
        [Header("Fournisseur")]
        [SerializeField] Nourriture nourriture;
        [Tooltip("Coché : le tas ne se remplit pas tout seul, on achète le foin au marchand.")]
        [SerializeField] bool payant;
        [Tooltip("Quantité max que le fournisseur a sur ce tas (gratuit seulement).")]
        [SerializeField] float disponibilite = 100f;
        [Tooltip("Minutes pour que le tas se remplisse entièrement (gratuit seulement).")]
        [SerializeField] float minutesReapprovisionnement = 10f;
        [SerializeField] Camionnette camionnette;
        [Tooltip("Place de la camionnette à côté du tas.")]
        [SerializeField] Transform placeCamionnette;
        [Tooltip("Foin visible du tas, caché quand il est vide (facultatif). Son collider reste : on vise toujours le tas.")]
        [SerializeField] Renderer tasVisible;

        readonly Lot tas = new Lot();

        public Nourriture Nourriture => nourriture;
        protected override Lot Source => tas;
        protected override float CapaciteSource => float.MaxValue;
        protected override IReceptacleFoin Receptacle =>
            camionnette && camionnette.EstGareeA(placeCamionnette) ? camionnette : null;

        protected override void Start()
        {
            base.Start();
            if (!payant) tas.Ajouter(nourriture, disponibilite, 0f, float.MaxValue);
        }

        // Le stock acheté au marchand arrive sur le tas.
        public void Livrer(float quantite) => tas.Ajouter(nourriture, quantite, 0f, float.MaxValue);

        // Sauvegarde : ce qui reste sur le tas.
        public float Quantite => tas.quantite;

        public void Restaurer(float quantite)
        {
            tas.quantite = 0f;
            Livrer(quantite);
        }

        public override string Decrire(Mains mainsDuJoueur, out bool peutAgir)
        {
            peutAgir = false;
            string nom = nourriture.Nom;
            if (mainsDuJoueur.Brouette) return mainsDuJoueur.LibererBrouette;
            if (tas.Vide) return payant ? $"Plus de {nom} : achètes-en un stock au marchand" : $"Plus de {nom} pour le moment";
            if (Receptacle == null) return $"{nom} : gare la camionnette sur la planche à côté";
            if (!camionnette.Contenu.Accepte(nourriture)) return $"La camionnette contient du {camionnette.Contenu.Nom}";
            peutAgir = true;
            return $"Charger du {nom} (disponible : {tas.quantite:0})";
        }

        protected override void MettreAJour()
        {
            // Gratuit : réapprovisionné peu à peu jusqu'à sa disponibilité.
            float manque = disponibilite - tas.quantite;
            if (!payant && manque > 0f) tas.Ajouter(nourriture, Mathf.Min(manque, disponibilite * Temps.MinutesEcoulees / Mathf.Max(0.01f, minutesReapprovisionnement)), 0f, float.MaxValue);
            tas.age = 0f;
            if (tasVisible) tasVisible.enabled = !tas.Vide;
            base.MettreAJour();
        }
    }
}
