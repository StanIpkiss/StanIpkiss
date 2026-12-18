using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Ranch
{
    // UNE BOUCHERIE INDÉPENDANTE (2026-12-11, prototype économique du Studio : DEC-002 et DEC-003 validées par Benjamin ;
    // Docs/EconomieBoucherie.md). Ni aux clans, ni au joueur : son boucher la tient. Ce que le prototype montre, sans menu :
    //  - SON STOCK SE VOIT : les morceaux de viande posés sur son rayon (un morceau = une unité du stock) ;
    //  - l'HABITANT (HabitantAffame) a faim : il vient, prend des morceaux sur le rayon (le stock baisse sous les yeux), paie au comptoir
    //    (un billet passe de sa main à celle du boucher : la trésorerie monte) ;
    //  - le stock bas (≤ `seuilCommande`) : le boucher regarde son rayon et TÉLÉPHONE à l'éleveur (s'il a de quoi payer : autant de morceaux
    //    que sa trésorerie peut payer, jusqu'à remplir le rayon) ; l'ÉLEVEUR (EleveurLivreur) vient avec sa caisse, remplit le rayon morceau
    //    par morceau (le stock monte), le boucher le paie au comptoir (la trésorerie baisse) ;
    //  - le JOUEUR peut acheter la boucherie (CommerceAVendre : la pancarte « À VENDRE », l'agent des Fox, la signature) ; à lui, la trésorerie
    //    est dans la CAISSE ([E] la vide) : c'est avec elle que le boucher paie l'éleveur (caisse vidée : plus de commande, le rayon se vide).
    // Pas sauvé (prototype ; dit à Benjamin). Journal : Logs/Tests/economie_boucherie.txt, et chaque étape dans la console.
    public class BoucherieIndependante : MonoBehaviour
    {
        [Header("Le commerce et ses gens")]
        [Tooltip("Le commerce (sa pancarte « À VENDRE », son agent, sa caisse) : ce que le joueur peut acheter.")]
        [SerializeField] CommerceAVendre commerce;
        [Tooltip("Le boucher, derrière son comptoir.")]
        [SerializeField] Transform boucher;
        [Tooltip("L'éleveur qui le fournit en viande.")]
        [SerializeField] EleveurLivreur eleveur;

        [Header("Sur place")]
        [Tooltip("Le rayon : ses enfants « Morceau … » sont le stock (un morceau visible = une unité).")]
        [SerializeField] Transform rayon;
        [Tooltip("Où se tient un client pour prendre au rayon (tourné vers lui).")]
        [SerializeField] Transform placeRayonClient;
        [Tooltip("Où se tient l'éleveur pour remplir le rayon (tourné vers lui).")]
        [SerializeField] Transform placeRayonLivreur;
        [Tooltip("Où se tient un client pour payer, devant le comptoir (tourné vers le boucher).")]
        [SerializeField] Transform placeComptoirClient;
        [Tooltip("Où se tient l'éleveur pour être payé, devant le comptoir (tourné vers le boucher).")]
        [SerializeField] Transform placeComptoirLivreur;

        [Header("Chiffres (FICTIFS, à régler)")]
        [Tooltip("Morceaux sur le rayon au début.")]
        [Min(0)] [SerializeField] int stockDepart = 6;
        [Tooltip("Sa trésorerie au début ($).")]
        [Min(0f)] [SerializeField] float tresorerieDepart = 120f;
        [Tooltip("Ce que paie un client pour un morceau ($).")]
        [Min(1)] public int prixVente = 15;
        [Tooltip("Ce qu'il paie à l'éleveur pour un morceau ($).")]
        [Min(1)] public int prixAchat = 8;
        [Tooltip("Il appelle l'éleveur quand il reste ce nombre de morceaux ou moins.")]
        [Min(0)] public int seuilCommande = 3;
        [Tooltip("Durée du coup de fil (s).")]
        [Min(0.5f)] [SerializeField] float dureeAppel = 3f;
        [Tooltip("Le billet reste ce temps (s) dans la main de celui qui paie, puis autant dans celle de celui qui reçoit.")]
        [Min(0.2f)] [SerializeField] float dureeBillet = 0.8f;

        // DEC-004 (Studio, 2026-12-11, validée par Benjamin : « Réapprovisionner la caisse ») : à lui, le joueur dépose de son argent dans
        // la caisse ([E] sur la caisse : la colonne) ; rayon vide et caisse qui ne paie pas un morceau : le boucher est BLOQUÉ, et ça se voit.
        [Header("Réapprovisionner la caisse (DEC-004)")]
        [Tooltip("Les montants que le joueur peut déposer dans la caisse, une fois la boucherie à lui ($ ; une ligne « Déposer … $ » chacun).")]
        [SerializeField] int[] depotsCaisse = { 10, 50 };
        [Tooltip("Bloqué (rayon vide, pas de quoi payer un morceau) : il regarde son rayon vide, puis sa caisse, toutes les … s.")]
        [Min(2f)] [SerializeField] float intervalleBlocage = 8f;
        [Tooltip("La couleur du rond de l'icône au-dessus de sa tête tant qu'il est bloqué (des pièces).")]
        [SerializeField] Color couleurBlocage = new Color(0.75f, 0.12f, 0.1f, 0.95f);

        readonly List<Renderer> morceaux = new List<Renderer>();
        float tresorerie;
        bool occupe, etaitAuJoueur, manqueSignale, etaitBloque;
        Vector3 faceComptoir = Vector3.back;
        float prochainControle, prochainGesteBlocage;
        IconeAppel iconeBlocage;

        public static BoucherieIndependante Instance { get; private set; }
        public CommerceAVendre Commerce => commerce;
        public Transform Boucher => boucher;
        public EleveurLivreur Eleveur => eleveur;
        public Transform PlaceRayonClient => placeRayonClient;
        public Transform PlaceRayonLivreur => placeRayonLivreur;
        public Transform PlaceComptoirClient => placeComptoirClient;
        public Transform PlaceComptoirLivreur => placeComptoirLivreur;
        public int Stock { get; private set; }
        public int Capacite => morceaux.Count;
        // Acheté : sa trésorerie, c'est la caisse du joueur.
        public bool AuJoueur => commerce && commerce.Achete && commerce.Caisse && commerce.Caisse.Ouverte;
        public float Tresorerie => AuJoueur ? commerce.Caisse.Argent : tresorerie;
        public bool CommandeEnCours { get; private set; }
        public string EtatBoucher { get; private set; } = "à son comptoir";
        public Material MateriauViande => morceaux.Count > 0 && morceaux[0] ? morceaux[0].sharedMaterial : null;
        // BLOQUÉ (DEC-004) : le rayon est vide et la trésorerie (la caisse, à lui) ne paie pas un morceau : il ne peut pas commander.
        public bool Bloque => eleveur && Capacite > 0 && Stock == 0 && !CommandeEnCours && Tresorerie < prixAchat;

        void Awake() => Instance = this;
        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (iconeBlocage) Destroy(iconeBlocage.gameObject);
        }

        void Start()
        {
            if (rayon)
                foreach (var r in rayon.GetComponentsInChildren<Renderer>(true))
                    if (r.name.StartsWith("Morceau")) morceaux.Add(r);
            Stock = Mathf.Min(stockDepart, Capacite);
            tresorerie = tresorerieDepart;
            if (boucher) faceComptoir = Vector3.ProjectOnPlane(boucher.forward, Vector3.up);
            // la caisse accepte les dépôts du joueur (seulement une fois la boucherie à lui : avant, la caisse est fermée)
            if (commerce && commerce.Caisse)
                commerce.Caisse.AccepterDepots(depotsCaisse, m => Noter($"le joueur dépose {m} $ dans la caisse : trésorerie {Tresorerie:0} $" +
                    (Bloque ? $" (toujours bloqué : un morceau coûte {prixAchat} $)" : "")));
            Afficher();
            Noter($"début : stock {Stock}/{Capacite} morceaux, trésorerie {tresorerie:0} $ ; vend {prixVente} $, achète {prixAchat} $ le morceau ; commande à {seuilCommande} ou moins");
        }

        void Update()
        {
            if (AuJoueur && !etaitAuJoueur)
            {
                etaitAuJoueur = true;
                commerce.Caisse.Restaurer(tresorerie);   // (la trésorerie vient avec le commerce)
                Noter($"le joueur a acheté la boucherie : sa trésorerie ({tresorerie:0} $) est dans la caisse ; le boucher paie l'éleveur avec la caisse");
            }
            if (Time.time < prochainControle) return;
            prochainControle = Time.time + 0.5f;
            SuivreBlocage();
            if (CommandeEnCours || occupe || !eleveur || !eleveur.Libre || Stock > seuilCommande) return;
            int quantite = Mathf.Min(Capacite - Stock, Mathf.FloorToInt(Tresorerie / prixAchat));
            if (quantite <= 0)
            {
                if (!manqueSignale) Noter($"stock bas ({Stock}) mais trésorerie {Tresorerie:0} $ : pas de quoi payer un morceau, le boucher ne commande pas");
                manqueSignale = true;
                EtatBoucher = "n'a plus de quoi commander";
                return;
            }
            StartCoroutine(Commander(quantite));
        }

        // Le boucher regarde son rayon, puis téléphone à l'éleveur (l'éleveur décroche chez lui) ; fini : l'éleveur part livrer.
        IEnumerator Commander(int quantite)
        {
            CommandeEnCours = true;
            occupe = true;
            manqueSignale = false;
            var corps = CorpsPnj.De(boucher);
            EtatBoucher = "regarde son rayon";
            if (corps && rayon) corps.FaireFace(rayon.position - boucher.position);
            yield return new WaitForSeconds(1f);
            EtatBoucher = $"téléphone à l'éleveur ({quantite} morceaux)";
            Noter($"stock {Stock} : le boucher appelle l'éleveur pour {quantite} morceau(x) ({quantite * prixAchat} $ ; trésorerie {Tresorerie:0} $)");
            eleveur.Decrocher(dureeAppel);
            bool fini = false;
            var geste = GestePnj.De(boucher);
            if (!geste || !geste.Telephoner(boucher, rayon, dureeAppel, () => fini = true))
            {
                yield return new WaitForSeconds(dureeAppel);
                fini = true;
            }
            for (float limite = Time.time + dureeAppel + 5f; !fini && Time.time < limite; ) yield return null;
            if (corps) corps.FaireFace(faceComptoir);
            eleveur.Commander(this, quantite);
            EtatBoucher = $"attend la livraison ({quantite} morceaux)";
            occupe = false;
        }

        // ───── Bloqué faute d'argent (DEC-004) : ça se voit ─────

        // Tant qu'il est bloqué : des pièces sur un rond rouge au-dessus de sa tête, et de temps en temps il regarde son rayon vide, puis sa
        // caisse. Débloqué (un dépôt qui paie au moins un morceau) : l'icône s'en va et il commande à l'éleveur (Update).
        void SuivreBlocage()
        {
            bool bloque = Bloque;
            if (bloque != etaitBloque)
            {
                etaitBloque = bloque;
                Noter(bloque
                    ? $"BLOQUÉ : rayon vide et trésorerie {Tresorerie:0} $ (un morceau coûte {prixAchat} $) : le boucher ne peut pas commander"
                    : $"débloqué : trésorerie {Tresorerie:0} $, le boucher peut commander");
                if (!bloque) EtatBoucher = "à son comptoir";
                prochainGesteBlocage = Time.time + 1f;
            }
            if (bloque && !iconeBlocage && boucher) iconeBlocage = IconeAppel.Montrer(boucher, IconesBoucher.Pieces(), couleurBlocage);
            else if (!bloque && iconeBlocage) { Destroy(iconeBlocage.gameObject); iconeBlocage = null; }
            if (bloque && !occupe && Time.time >= prochainGesteBlocage)
            {
                prochainGesteBlocage = Time.time + intervalleBlocage;
                StartCoroutine(GesteBlocage());
            }
        }

        IEnumerator GesteBlocage()
        {
            occupe = true;
            var corps = CorpsPnj.De(boucher);
            EtatBoucher = "bloqué : regarde son rayon vide";
            if (corps && rayon) corps.FaireFace(rayon.position - boucher.position);
            for (float fin = Time.time + 1.6f; Time.time < fin && Bloque; ) yield return null;
            var caisse = commerce && commerce.Caisse ? commerce.Caisse.transform : null;
            if (Bloque && caisse)
            {
                EtatBoucher = "bloqué : regarde sa caisse (pas de quoi commander)";
                if (corps) corps.FaireFace(caisse.position - boucher.position);
                for (float fin = Time.time + 2f; Time.time < fin && Bloque; ) yield return null;
            }
            if (corps) corps.FaireFace(faceComptoir);
            EtatBoucher = Bloque ? "bloqué : rayon vide, pas de quoi commander" : "à son comptoir";
            occupe = false;
        }

        // ───── Le rayon ─────

        // Un client prend un morceau (faux : le rayon est vide).
        public bool PrendreUnMorceau()
        {
            if (Stock <= 0) return false;
            Stock--;
            Afficher();
            Noter($"un client prend un morceau au rayon : stock {Stock}/{Capacite}");
            return true;
        }

        // L'éleveur pose un morceau (faux : le rayon est plein).
        public bool PoserUnMorceau()
        {
            if (Stock >= Capacite) return false;
            Stock++;
            Afficher();
            Noter($"l'éleveur pose un morceau : stock {Stock}/{Capacite}");
            return true;
        }

        void Afficher()
        {
            for (int i = 0; i < morceaux.Count; i++) if (morceaux[i]) morceaux[i].enabled = i < Stock;
        }

        // ───── L'argent : un billet passe de main en main ─────

        // Le client paie au comptoir : le billet dans sa main, puis dans celle du boucher ; la trésorerie monte.
        public IEnumerator Encaisser(Transform client, int montant, int pieces)
        {
            while (occupe) yield return new WaitForSeconds(0.2f);
            occupe = true;
            string avant = EtatBoucher;
            EtatBoucher = "encaisse un client";
            yield return Billet(client, boucher);
            if (AuJoueur) commerce.Caisse.Encaisser(montant); else tresorerie += montant;
            Noter($"un client paie {montant} $ pour {pieces} morceau(x) : trésorerie {Tresorerie:0} $");
            var cam = Camera.main;
            if (cam && (cam.transform.position - boucher.position).sqrMagnitude < 12f * 12f) MenuBoucher.JouerSonVente();
            EtatBoucher = avant;
            occupe = false;
        }

        // Le boucher paie l'éleveur au comptoir : le billet dans sa main, puis dans celle de l'éleveur ; la trésorerie baisse. (Ce qu'il
        // n'a plus : il paie ce qu'il a ; le journal le dit.)
        public IEnumerator PayerLivraison(Transform livreur, int pieces)
        {
            while (occupe) yield return new WaitForSeconds(0.2f);
            occupe = true;
            EtatBoucher = "paie l'éleveur";
            float du = pieces * prixAchat;
            float paye = Mathf.Min(du, Tresorerie);
            yield return Billet(boucher, livreur);
            if (AuJoueur) commerce.Caisse.Retirer(paye); else tresorerie -= paye;
            Noter($"le boucher paie l'éleveur {paye:0} $ pour {pieces} morceau(x){(paye < du ? $" (il devait {du:0} $ : pas assez dans la caisse)" : "")} : trésorerie {Tresorerie:0} $");
            CommandeEnCours = false;
            EtatBoucher = "à son comptoir";
            occupe = false;
        }

        IEnumerator Billet(Transform de, Transform a)
        {
            var corpsBoucher = CorpsPnj.De(boucher);
            var autre = de == boucher ? a : de;
            if (corpsBoucher && autre) corpsBoucher.FaireFace(autre.position - boucher.position);
            var billet = MainPnj.Tenir(de, "Billet", new Vector3(0.15f, 0.015f, 0.07f), null, new Color(0.35f, 0.55f, 0.3f));
            yield return new WaitForSeconds(dureeBillet);
            MainPnj.Lacher(ref billet);
            billet = MainPnj.Tenir(a, "Billet", new Vector3(0.15f, 0.015f, 0.07f), null, new Color(0.35f, 0.55f, 0.3f));
            yield return new WaitForSeconds(dureeBillet);
            MainPnj.Lacher(ref billet);
            if (corpsBoucher) corpsBoucher.FaireFace(faceComptoir);
        }

        // ───── L'essai ─────

        public void EssaiViderRayon() { Stock = 0; Afficher(); Noter("essai : rayon vidé"); }

        // ───── Journal (Logs/Tests/economie_boucherie.txt) et console ─────

        static StreamWriter journal;

        public static void Noter(string quoi)
        {
            Debug.Log($"Ranch : boucherie : {quoi}");
#if UNITY_EDITOR
            try
            {
                if (journal == null)
                {
                    Directory.CreateDirectory("Logs/Tests");
                    journal = new StreamWriter("Logs/Tests/economie_boucherie.txt", false) { AutoFlush = true };
                    journal.WriteLine($"Prototype économique : la boucherie — {System.DateTime.Now:yyyy-MM-dd HH:mm:ss}");
                }
                journal.WriteLine($"[{Time.time:0.0} s] {quoi}");
            }
            catch (System.Exception ex) { Debug.LogWarning($"Ranch : boucherie : journal impossible ({ex.Message})."); }
#endif
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() { journal?.Dispose(); journal = null; Instance = null; }
    }
}
