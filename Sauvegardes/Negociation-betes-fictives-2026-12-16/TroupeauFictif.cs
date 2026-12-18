using UnityEngine;

namespace Ranch
{
    // LES BÊTES FICTIVES DU JOUEUR et leur LIVRAISON (2026-12-16, Docs/NegociationBoucherie.md) : dans la scène d'essai seulement, à la place du
    // vrai troupeau et du van.
    //  - À chaque demande du commerçant, l'enclos se complète : de quoi livrer, mais pas toujours tout de suite (des jeunes pas encore prêtes).
    //    C'est ce qui donne un sens au délai et au nombre.
    //  - Le joueur emmène ses bêtes ([E] : elles le suivent) à l'ouverture de l'enclos du commerçant : celles qui sont dues entrent une à une,
    //    payées ; les autres restent avec lui.
    public class TroupeauFictif : MonoBehaviour, ITroupeauAVendre
    {
        public const string CleObjectif = "vente-negociee";

        [Header("La scène")]
        [SerializeField] NegociationCommercant commercant;
        [SerializeField] BeteFictive modele;
        [SerializeField] EnclosFictif enclos, enclosCommercant;
        [Tooltip("La porte par où les bêtes entrent chez le commerçant (dans son enclos).")]
        [SerializeField] Transform porteBetes;
        [SerializeField] Material robe, tache;

        public static TroupeauFictif Instance { get; private set; }
        public EnclosFictif Enclos => enclos;
        public NegociationCommercant Commercant => commercant;

        Mains mains;
        float prochaineEntree;
        int secondeAffichee = -1;

        void Awake()
        {
            Instance = this;
            NegociationCommercant.Troupeau = this;
            NegociationCommercant.DemandeFaite += Completer;
            NegociationCommercant.VenteLivree += Livree;
            NegociationCommercant.VenteEnRetard += EnRetard;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (ReferenceEquals(NegociationCommercant.Troupeau, this)) NegociationCommercant.Troupeau = null;
            NegociationCommercant.DemandeFaite -= Completer;
            NegociationCommercant.VenteLivree -= Livree;
            NegociationCommercant.VenteEnRetard -= EnRetard;
        }

        void Start()
        {
            mains = FindAnyObjectByType<Mains>();
            for (int i = 0; i < 4; i++) Creer(0f, enclos.PointInterieur());
            Creer(2f, enclos.PointInterieur());
        }

        void Creer(float jours, Vector3 ou)
        {
            var b = Instantiate(modele, ou, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), transform);
            b.name = jours > 0f ? "Jeune bête" : "Bête";
            b.gameObject.SetActive(true);
            b.Preparer(enclos, jours, robe, tache);
        }

        // ───── Le troupeau ─────

        public int PretesDans(float jours)
        {
            int n = 0;
            foreach (var b in BeteFictive.Toutes) if (b.AuJoueur && b.JoursAvantPrete <= jours) n++;
            return n;
        }

        // Une nouvelle demande : de quoi la livrer dans son délai, plus juste pour demain.
        void Completer(NegociationCommercant c)
        {
            int voulu = c.EnCours.Demande.nombre, ajoutees = 0;
            int demain = voulu + (c.EnCours.Compte == Negociation.Besoin.Delai && Random.value < 0.3f ? -1 : Random.Range(0, 2));
            int delaiDemande = voulu + Random.Range(1, 3), tard = delaiDemande + Random.Range(2, 4);
            void Jusqua(int combien, int delai, float jours)
            {
                for (int n = PretesDans(c.Jours(delai)); n < combien; n++, ajoutees++)
                    Creer(jours, enclos.abri ? enclos.abri.position : enclos.PointInterieur());
            }
            Jusqua(demain, 0, 0f);
            Jusqua(delaiDemande, 1, Mathf.Lerp(c.Jours(0), c.Jours(1), 0.5f));
            Jusqua(tard, 2, Mathf.Lerp(c.Jours(1), c.Jours(2), 0.5f));
            if (ajoutees > 0) NegociationCommercant.Noter($"troupeau : {ajoutees} bêtes de plus dans l'enclos ({PretesDans(0f)} prêtes tout de suite)");
        }

        public void EssaiAjouter(int n) { for (int i = 0; i < n; i++) Creer(0f, enclos.PointInterieur()); }

        // ───── La livraison ─────

        void Update()
        {
            float jours = Time.deltaTime / commercant.SecondesParJour;
            foreach (var b in BeteFictive.Toutes) if (b.AuJoueur && !b.Prete) b.Grandir(jours);
            LivrerSiArrive();
            AfficherObjectif();
        }

        void LivrerSiArrive()
        {
            var vente = commercant.ALivrer;
            if (vente == null || vente.Reste <= 0 || !mains || Time.time < prochaineEntree) return;
            var joueur = mains.Joueur.transform;
            if (!joueur.TryGetComponent<FileDeBetes>(out var file) || file.Betes.Count == 0) return;
            if ((joueur.position - enclosCommercant.PorteDehors).sqrMagnitude > 6f * 6f && !enclosCommercant.Contient(joueur.position)) return;
            prochaineEntree = Time.time + 0.6f;
            file.Betes[0].Livrer(enclosCommercant, porteBetes);
            commercant.LivrerUne();
        }

        void AfficherObjectif()
        {
            var vente = commercant.ALivrer;
            if (vente == null) { secondeAffichee = -1; return; }
            int s = Mathf.CeilToInt(commercant.SecondesRestantes) * 100 + vente.livrees;
            if (s == secondeAffichee) return;
            secondeAffichee = s;
            int reste = s / 100;
            Objectifs.Ajouter(CleObjectif, $"Livrer {vente.livrees}/{vente.offre.nombre} bêtes à la boucherie", $"encore {reste / 60}:{reste % 60:00} · {vente.offre.prix} $ la bête");
            Objectifs.Placer(CleObjectif, enclosCommercant.PorteDehors);
        }

        void Livree(NegociationCommercant c)
        {
            Objectifs.Ajouter(CleObjectif, $"Livrer {c.ALivrer.offre.nombre}/{c.ALivrer.offre.nombre} bêtes à la boucherie");
            Objectifs.Cocher(CleObjectif);
        }

        void EnRetard(NegociationCommercant c) => Objectifs.Echouer(CleObjectif, "Livraison en retard");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() => Instance = null;
    }
}
