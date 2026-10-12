using UnityEngine;

namespace Ranch
{
    // La remorque du quad : garée près du stock de la grange, [E] la charge en foin ; garée près d'un
    // râtelier, [E] la vide dedans. Sans mini-jeu, le foin passe à débit fixe. On conduit le quad
    // en visant le quad lui-même (son composant Quad).
    public class QuadFoin : MonoBehaviour, IInteractif
    {
        [SerializeField] ReglagesRanch reglages;
        [SerializeField] Vehicule quad;
        [Tooltip("Pivot du foin visible dans la remorque, étiré en hauteur selon la charge.")]
        [SerializeField] Transform niveauFoin;
        [Tooltip("Distance max entre la remorque et le stock, ou le râtelier (m).")]
        [SerializeField] float portee = 9f;

        [Header("Stockage")]
        [Tooltip("Foin que contient la remorque (en unités de place).")]
        [SerializeField] float contenance = 400f;
        [Tooltip("Secondes pour charger la remorque vide au stock de la grange.")]
        [SerializeField] float tempsRemplissage = 6.7f;
        [Tooltip("Secondes pour vider la remorque pleine dans un râtelier (sans compter ce que le râtelier accepte).")]
        [SerializeField] float tempsVidage = 6.7f;

        readonly Lot chargement = new Lot();
        bool charge;
        Ratelier videVers;

        public Lot Chargement => chargement;
        public float Capacite => contenance;

        void Start()
        {
            // Le quad roule à travers sa propre remorque sans s'y bloquer.
            foreach (var c in GetComponentsInChildren<Collider>()) Physics.IgnoreCollision(c, quad.Corps, true);
        }

        T Proche<T>() where T : Component
        {
            foreach (var objet in FindObjectsByType<T>(FindObjectsSortMode.None))
                if (Vector3.Distance(objet.transform.position, transform.position) <= portee) return objet;
            return null;
        }

        public string Decrire(Mains mains, out bool peutAgir)
        {
            peutAgir = false;
            if (charge) return $"Chargement… ({chargement.quantite:0} / {Capacite:0})";
            if (videVers) return $"Le foin tombe dans le râtelier… ({chargement.quantite:0})";
            var ratelier = Proche<Ratelier>();
            if (ratelier && !chargement.Vide)
            {
                if (!ratelier.Contenu.Accepte(chargement.nourriture)) return $"Le râtelier contient du {ratelier.Contenu.Nom}";
                if (ratelier.Contenu.QuantiteMax(chargement.nourriture, ratelier.CapacitePlace) < 0.5f) return "Râtelier plein";
                peutAgir = true;
                return $"Vider la remorque dans le râtelier ({chargement.Nom} : {chargement.quantite:0})";
            }
            var grange = Proche<Grange>();
            if (grange && !grange.Contenu.Vide)
            {
                if (!chargement.Accepte(grange.Contenu.nourriture)) return $"La remorque contient du {chargement.Nom}";
                if (chargement.QuantiteMax(grange.Contenu.nourriture, Capacite) < 0.5f) return "Remorque pleine";
                peutAgir = true;
                return $"Charger du {grange.Contenu.Nom} du stock ({chargement.quantite:0} / {Capacite:0})";
            }
            return $"Remorque : {chargement.quantite:0} / {Capacite:0} (gare-la près du stock ou d'un râtelier)";
        }

        public void Interagir(Mains mains)
        {
            var ratelier = Proche<Ratelier>();
            if (ratelier && !chargement.Vide) videVers = ratelier;
            else if (Proche<Grange>()) charge = true;
        }

        void Update()
        {
            chargement.VieillirCetteFrame();
            // On repart avec le quad : le foin arrête de passer.
            if (quad.EstConduite) { charge = false; videVers = null; }
            if (charge)
            {
                var grange = Proche<Grange>();
                var stock = grange ? grange.Contenu : null;
                float debit = contenance / Mathf.Max(0.1f, tempsRemplissage) * Time.deltaTime;
                float pris = stock == null || stock.Vide ? 0f : chargement.Ajouter(stock.nourriture, Mathf.Min(debit, stock.quantite), stock.age, Capacite);
                if (pris > 0f) stock.Retirer(pris);
                else charge = false;
            }
            if (videVers)
            {
                // Au plus lent des deux : la remorque qui se vide, le râtelier qui se remplit.
                float debit = Mathf.Min(contenance / Mathf.Max(0.1f, tempsVidage), videVers.DebitEntree) * Time.deltaTime;
                float depose = videVers.Deposer(chargement.nourriture, Mathf.Min(debit, chargement.quantite), chargement.age);
                chargement.Retirer(depose);
                if (depose <= 0f || chargement.Vide) videVers = null;
            }

            chargement.Teinter(niveauFoin);
            niveauFoin.gameObject.SetActive(!chargement.Vide);
            if (!chargement.Vide)
                niveauFoin.localScale = new Vector3(1f, Mathf.Max(0.05f, chargement.quantite * chargement.nourriture.encombrement / Capacite), 1f);
        }
    }
}
