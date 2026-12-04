using UnityEngine;

namespace Ranch
{
    // Le stock de la grange : un bac d'une seule nourriture à la fois. On le
    // remplit en y versant la benne de la camionnette, et on en prend à la fourche
    // pour remplir la brouette garée à côté. La place dépend de l'encombrement de
    // la nourriture ; passé sa conservation, le lot s'abîme et il est perdu.
    public class Grange : MiniJeuFourche
    {
        [Header("Stock")]
        [Tooltip("Nourriture en stock au début de la partie.")]
        [SerializeField] Nourriture nourritureDepart;
        [Tooltip("Pivot du foin visible dans le bac, étiré en hauteur selon la place occupée.")]
        [SerializeField] Transform niveauStock;
        [Tooltip("Foin que contient le stock (en unités de place).")]
        [SerializeField] float contenance = 300f;
        [Tooltip("Secondes pour remplir le stock vide en y versant la benne du pick-up.")]
        [SerializeField] float tempsRemplissage = 5f;

        [Header("Brouette")]
        [Tooltip("Emplacement de la brouette à côté du stock (n'importe quelle brouette garée là).")]
        [SerializeField] Transform emplacementBrouette;

        readonly Lot stock = new Lot();

        // (2026-12-04) Toutes les granges de la scène : une brouette se gare à la place de n'importe laquelle (une grange posée au PC
        // n'est dans la liste d'aucune brouette ; Brouette.EmplacementLePlusProche).
        static readonly System.Collections.Generic.List<Grange> toutes = new System.Collections.Generic.List<Grange>();
        public static System.Collections.Generic.IReadOnlyList<Grange> Toutes => toutes;
        void OnEnable() { if (!toutes.Contains(this)) toutes.Add(this); }
        void OnDisable() => toutes.Remove(this);

        public Lot Contenu => stock;
        // Où l'on gare la brouette pour la charger à la fourche (les employés aussi).
        public Transform EmplacementBrouette => emplacementBrouette;
        public float CapacitePlace => contenance;
        // Foin qu'on peut y verser par seconde : de vide à plein en « temps de remplissage ».
        public float DebitEntree => contenance / Mathf.Max(0.1f, tempsRemplissage);

        protected override Lot Source => stock;
        protected override float CapaciteSource => CapacitePlace;
        protected override IReceptacleFoin Receptacle => BrouetteGaree;

        Brouette BrouetteGaree
        {
            get
            {
                foreach (var brouette in Brouette.Toutes)
                    if (brouette.gameObject.activeInHierarchy && brouette.EstGareeA(emplacementBrouette)) return brouette;
                return null;
            }
        }

        protected override void Start()
        {
            base.Start();
            // une grange achetée arrive vide (et une grange rechargée garde le stock sauvé)
            if (!Achetee) stock.Ajouter(nourritureDepart, reglages.stockDepart, 0f, CapacitePlace);
        }

        // ───── Une grange ACHETÉE chez Reed (2026-11-29, Benjamin : « réponse B ») ─────
        // Livrée dans le stock de la propriété du joueur (ZoneRanch, en attente), posée depuis son PC comme un poulailler, vide. C'est un
        // bâtiment acheté (GrangeAchetee, posé à côté par BatimentAchete.Marquer : sa ligne dans la table, son emprise mesurée sur ses
        // maillages). Sauvée avec sa place et son stock (Sauvegarde : bâtiments achetés).
        public bool Achetee => GetComponentInParent<GrangeAchetee>(true);   // (posé sur la racine du prefab ; la Grange est sur son enfant « Stock »)

        // Le stock sauvé, remis tel quel.
        public void RestaurerStock(Nourriture nourriture, float quantite, float age)
        {
            stock.nourriture = nourriture;
            stock.quantite = nourriture ? quantite : 0f;
            stock.age = age;
        }

        public bool Accepte(Nourriture nourriture) => stock.Accepte(nourriture);

        // Retourne la quantité réellement entrée.
        public float AjouterAuStock(Nourriture nourriture, float quantite, float age) =>
            stock.Ajouter(nourriture, quantite, age, CapacitePlace);

        public override string Decrire(Mains mainsDuJoueur, out bool peutAgir)
        {
            peutAgir = false;
            if (Utilisateur) return $"{Utilisateur.Nom} s'en sert";
            if (mainsDuJoueur.Recipient.EnMain) return mainsDuJoueur.LibererRecipient;
            if (mainsDuJoueur.Brouette) return $"Lâche la brouette à côté du stock [{reglages.toucheLacherSeau}]";
            if (stock.Vide) return "Stock vide (va chercher à manger avec la camionnette)";
            if (Receptacle == null) return $"Stock de {stock.Nom} : il faut la brouette à côté";
            var garee = BrouetteGaree;
            if (!garee.Contenu.Accepte(stock.nourriture)) return $"La brouette contient du {garee.Contenu.Nom}";
            peutAgir = true;
            return $"Prendre du {stock.Nom} (stock : {stock.quantite:0}, s'abîme dans {stock.MinutesAvantAbime:0} min)";
        }

        protected override void MettreAJour()
        {
            stock.VieillirCetteFrame();
            base.MettreAJour();
            stock.Afficher(niveauStock, CapacitePlace);
        }
    }
}
