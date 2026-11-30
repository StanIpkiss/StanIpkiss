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
            if (!achetee) stock.Ajouter(nourritureDepart, reglages.stockDepart, 0f, CapacitePlace);
        }

        // ───── Une grange ACHETÉE chez Reed (2026-11-29, Benjamin : « réponse B ») ─────
        // Livrée dans le stock de la propriété du joueur (ZoneRanch.RecevoirGrange), posée depuis son PC comme un poulailler, vide.
        // Le prefab n'a pas d'emprise au PC (les granges des anciennes scènes la recevaient du générateur) : elle est calculée sur ses
        // maillages. Sauvée avec sa place et son stock (Sauvegarde : granges).
        bool achetee;
        public bool Achetee => achetee;

        public void MarquerAchetee()
        {
            achetee = true;
            RendreDeplacable(gameObject);
        }

        // Le stock sauvé, remis tel quel.
        public void RestaurerStock(Nourriture nourriture, float quantite, float age)
        {
            stock.nourriture = nourriture;
            stock.quantite = nourriture ? quantite : 0f;
            stock.age = age;
        }

        public const string NomAuPC = "la grange";
        public const string DescriptionAuPC = "Le stock de foin, avec la place de la brouette et celle du pick-up.";

        public static Deplacable RendreDeplacable(GameObject grange)
        {
            var d = grange.GetComponent<Deplacable>();
            if (d) return d;
            EmpriseDe(grange, out var centre, out var taille);
            d = grange.AddComponent<Deplacable>();
            var r = ReglagesRanch.Charges;
            d.Configurer(NomAuPC, centre, taille, r ? r.imageGrange : null, DescriptionAuPC);
            return d;
        }

        // L'emprise au sol d'un modèle de grange (dans son repère, en X et Z) : la boîte de ses maillages, plus 0,5 m tout autour.
        public static void EmpriseDe(GameObject modele, out Vector2 centre, out Vector2 taille)
        {
            var racine = modele.transform.worldToLocalMatrix;
            bool vide = true;
            var boite = new Bounds();
            foreach (var filtre in modele.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!filtre.sharedMesh) continue;
                var b = filtre.sharedMesh.bounds;
                var m = racine * filtre.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    var coin = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var p = m.MultiplyPoint3x4(coin);
                    if (vide) { boite = new Bounds(p, Vector3.zero); vide = false; }
                    else boite.Encapsulate(p);
                }
            }
            if (vide) { centre = Vector2.zero; taille = new Vector2(6f, 6f); return; }
            centre = new Vector2(boite.center.x, boite.center.z);
            taille = new Vector2(boite.size.x + 1f, boite.size.z + 1f);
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
