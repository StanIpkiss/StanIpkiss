using UnityEngine;

namespace Ranch
{
    // Le pick-up (on le conduit comme tout véhicule, voir Vehicule). Chez le fournisseur, on charge sa benne
    // à la fourche ; garé à côté du stock de la grange, [E] fait basculer la benne et le foin coule dans le
    // stock. Une seule qualité à la fois ; le foin transporté s'abîme comme en stock.
    // Derrière, l'attelage où l'on accroche la remorque à bétail (voir Remorque).
    public class Camionnette : Vehicule, IReceptacleFoin, ITransportePoules
    {
        [Header("Benne")]
        [Tooltip("Pivot de la benne (charnière à l'arrière) : il bascule pour verser.")]
        [SerializeField] Transform benne;
        [Tooltip("Centre du plancher de la benne : sert à savoir si le foin tombe dedans.")]
        [SerializeField] Transform plancherBenne;
        [Tooltip("Pivot du foin visible dans la benne, étiré en hauteur selon la charge.")]
        [SerializeField] Transform niveauFoin;
        [SerializeField] ParticleSystem brins;
        [SerializeField] float angleBascule = 45f;

        [Header("Stockage (benne remplie à la fourche chez le fournisseur)")]
        [Tooltip("Foin que contient la benne (en unités de place).")]
        [SerializeField] float contenance = 300f;
        [Tooltip("Secondes pour vider la benne pleine dans le stock, une fois levée (sans compter ce que le stock accepte).")]
        [SerializeField] float tempsVidage = 5f;

        [Header("Stock de la grange")]
        [Tooltip("Place à côté du stock de la grange, où l'on verse.")]
        [SerializeField] Transform placeStock;
        [SerializeField] Grange stock;

        [Header("Poules")]
        [Tooltip("Où se tiennent les poules transportées dans la benne (une place par poule). Vide : elles se rangent sur le plancher de la benne.")]
        [SerializeField] Transform[] placesPoules;
        [Tooltip("Combien de poules la benne peut porter.")]
        [SerializeField, Min(0)] int poulesMax = 4;

        [Header("Remorque")]
        [Tooltip("Point d'attelage, à l'arrière : l'attache de la remorque vient s'y placer.")]
        [SerializeField] Transform attelage;

        Poule[] poules;
        Poule[] Poules => poules ??= new Poule[poulesMax];
        public Collider CorpsDuVehicule => Corps;

        int PlacePouleLibre() => System.Array.FindIndex(Poules, p => !p);

        public void RetirerPoule(Poule poule)
        {
            int place = System.Array.IndexOf(Poules, poule);
            if (place >= 0) Poules[place] = null;
        }

        // La poule n° « index » : sa place, sinon sur le plancher de la benne (deux de front, une rangée tous les 0,6 m).
        void PlaceDePoule(int index, out Transform parent, out Vector3 local)
        {
            if (placesPoules != null && index < placesPoules.Length && placesPoules[index])
            {
                parent = placesPoules[index];
                local = Vector3.zero;
                return;
            }
            parent = plancherBenne;
            local = new Vector3(index % 2 == 0 ? -0.45f : 0.45f, 0.05f, -0.6f + (index / 2) * 0.6f);
        }

        float bascule, accumulateurBrins;
        bool verse;

        // Une seule nourriture à la fois dans la benne.
        readonly Lot benneLot = new Lot();
        public Lot Contenu => benneLot;
        public float CapacitePlace => contenance;
        public Transform Attelage => attelage;
        // La remorque accrochée (null sinon) : réglée par la remorque elle-même.
        public Remorque RemorqueAccrochee { get; set; }
        public bool GareeAuStock => EstGareeA(placeStock);

        bool PresDe(Transform place)
        {
            Vector3 ecart = place.position - transform.position;
            ecart.y = 0f;
            return ecart.magnitude <= rayonGarage * 2f;
        }

        public Vector3 CentreOuverture => plancherBenne.position;

        public bool EstAuDessus(Vector3 point)
        {
            Vector3 p = plancherBenne.InverseTransformPoint(point);
            // Au-dessus de la benne ou déjà dedans (la fourche traverse les ridelles) : dès le plancher.
            return Mathf.Abs(p.x) <= 0.95f && Mathf.Abs(p.z) <= 1.25f && p.y >= 0.05f;
        }

        public float Recevoir(Nourriture nourriture, float quantite, float age) =>
            benneLot.Ajouter(nourriture, quantite, age, CapacitePlace);

        // Verser seulement si le stock prend ce foin et a de la place ; sinon [E] fait remonter dans le pick-up
        // (on peut toujours repartir avec du foin dans la benne).
        bool PeutVerser => EstGareeA(placeStock) && !benneLot.Vide && stock.Accepte(benneLot.nourriture)
            && stock.Contenu.QuantiteMax(benneLot.nourriture, stock.CapacitePlace) >= 0.5f;

        protected override string Refus(Mains mains)
        {
            // l'état, pas le conseil (règle « aucun texte d'aide », audit 2026-11-17)
            if (mains.PouleTenue) return "Les mains sont prises par la poule";
            if (mains.BeteMenee) return $"Tu mènes déjà {mains.BeteMenee.Nom}";
            return base.Refus(mains);
        }

        public override string Decrire(Mains mains, out bool peutAgir)
        {
            // Une poule dans les bras : on la met dans la benne (de n'importe quel côté).
            if (mains.PouleTenue)
            {
                peutAgir = PlacePouleLibre() >= 0 && !verse;
                return peutAgir ? "Mettre la poule dans la benne" : verse ? "La benne se vide…" : "La benne est pleine de poules";
            }
            if (verse)
            {
                peutAgir = false;
                return "La benne se vide…";
            }
            string texte = base.Decrire(mains, out peutAgir);
            // Verser la benne se fait de n'importe quel côté ; monter, seulement côté conducteur.
            if (PeutVerser && Refus(mains) == null)
            {
                peutAgir = true;
                return $"Verser le {benneLot.Nom} dans le stock ({benneLot.quantite:0})";
            }
            if (!peutAgir) return texte;
            if (EstGareeA(placeStock) && !benneLot.Vide)
                return stock.Accepte(benneLot.nourriture)
                    ? $"Monter dans {nom} (le stock est plein, il reste {benneLot.quantite:0} de {benneLot.Nom})"
                    : $"Monter dans {nom} (le stock contient du {stock.Contenu.Nom}, impossible de verser)";
            if (RemorqueAccrochee && !benneLot.Vide && PresDe(placeStock))
                return $"Monter dans {nom} (remorque attachée)";
            return !benneLot.Vide ? $"Monter dans {nom} ({benneLot.Nom} : {benneLot.quantite:0})" : texte;
        }

        public override void Interagir(Mains mains)
        {
            if (mains.PouleTenue)
            {
                int rang = PlacePouleLibre();
                if (rang < 0 || verse) return;
                PlaceDePoule(rang, out var parent, out var local);
                Poules[rang] = mains.PouleTenue;
                Poules[rang].MonterDans(this, parent, local);
                return;
            }
            if (PeutVerser) verse = true;
            else Monter(mains);
        }

        // Remorque accrochée : elle serait entre la benne et le stock, on ne s'y gare pas.
        protected override bool PeutSeGarerA(Transform place) => !(place == placeStock && RemorqueAccrochee);

        protected override void Update()
        {
            // Le foin transporté s'abîme comme en stock.
            benneLot.VieillirCetteFrame();

            base.Update();
            Verser();

            benneLot.Teinter(niveauFoin);
            niveauFoin.gameObject.SetActive(!benneLot.Vide);
            if (!benneLot.Vide)
                niveauFoin.localScale = new Vector3(1f, Mathf.Max(0.05f, benneLot.quantite * benneLot.nourriture.encombrement / CapacitePlace), 1f);
        }

        // La benne se lève, le foin coule dans le stock, puis elle redescend.
        void Verser()
        {
            bascule = Mathf.MoveTowards(bascule, verse ? 1f : 0f, Time.deltaTime / 0.6f);
            benne.localRotation = Quaternion.Euler(-angleBascule * bascule, 0f, 0f);
            if (!verse || bascule < 1f) return;

            // Au plus lent des deux : la benne qui se vide, le stock qui se remplit.
            float debit = Mathf.Min(contenance / Mathf.Max(0.1f, tempsVidage), stock.DebitEntree);
            float coule = stock.AjouterAuStock(benneLot.nourriture, Mathf.Min(benneLot.quantite, debit * Time.deltaTime), benneLot.age);
            benneLot.Retirer(coule);
            Emettre(benne.position, 60f);
            if (benneLot.Vide || coule <= 0f) verse = false;
        }

        void Emettre(Vector3 position, float parSeconde)
        {
            accumulateurBrins += parSeconde * Time.deltaTime;
            int nombre = (int)accumulateurBrins;
            accumulateurBrins -= nombre;
            if (nombre <= 0) return;
            brins.transform.SetPositionAndRotation(position, Quaternion.LookRotation(Vector3.down, Vector3.forward));
            brins.Emit(nombre);
        }
    }
}
