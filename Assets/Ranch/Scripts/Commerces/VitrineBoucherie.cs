using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // LA VITRINE D'UN COMMERÇANT (2026-12-18, Benjamin : « sentir qu'on prend possession de la boutique », « un avant et un après », « des clients
    // qui viennent », « qu'on voit que c'est nos aliments à nous » ; Docs/NegociationBoucherie.md « La vitrine »). Dans sa boutique :
    //  - Des BARQUETTES visibles (le stock), dans l'emballage de qui l'a fourni (2026-12-18, Benjamin : « des boîtes qui appartiennent aux
    //    Hill… on voit la marque ») : TOI (carton bleu, une tête de vache sur l'étiquette) ou les HILL (carton rouge, leur LOGO sur l'étiquette : deux collines, provisoire
    //    du prototype, Benjamin : « pas le nom du clan, le logo… on reprendra quand je travaillerai les designs »).
    //    Plus de pancarte ni de bannière sur la façade (« le H devant la boutique, ça n'a pas de sens ») : la marque est sur la marchandise.
    //  - Des CLIENTS viennent du bout de la rue, prennent un morceau, passent au comptoir et repartent ; pour ta viande, ils viennent deux fois
    //    plus souvent. La vitrine se vide : c'est le BESOIN du commerçant (Urgence), qui fait monter son prix (NegociationCommercant).
    //  - LE COMPTE EST VRAI (2026-12-21, Benjamin : « tant de caisses, tant de barquettes… cohérent avec ce qui est en vitrine ») : UNE CAISSE = QUATRE
    //    BARQUETTES. Rien n'apparaît ni ne disparaît : il les sort de la caisse à la main, les porte sur son plateau, les pose en rayon ; le reste
    //    attend en réserve, et il regarnit quand les clients ont vidé des places.
    //  - LA FIDÉLITÉ DONNE LES PLACES : il s'en fiche 2 sur 12, il te teste 4, client 6, fidèle ou sous contrat TOUT ; les autres sont aux HILL, et
    //    « il faut qu'on voie vraiment que les Hill sont plus en avant quand on n'est pas fidèle » : ils ont le premier rang et la porte, toi le fond ;
    //    leurs places restent garnies (leurs caisses rouges en réserve ; plus de caisse : ils reviennent livrer, LivraisonHill).
    //  - La nuit, tes places presque vides, rien de toi en réserve et aucune livraison promise : les Hill peuvent les prendre aussi ; il
    //    n'a alors besoin de rien tant qu'aucune ne s'est vidée.
    public class VitrineBoucherie : MonoBehaviour
    {
        public enum Origine { Vide, Joueur, Hill }

        [SerializeField] NegociationCommercant commercant;
        [Tooltip("Les places des morceaux (un repère = un morceau).")]
        [SerializeField] Transform[] places = new Transform[0];
        [Tooltip("Où se tient un client devant la vitrine, et le commerçant quand il la remplit (tournés vers elle).")]
        [SerializeField] Transform placeClient, placeRemplir;
        [Tooltip("Où un client paye, devant le comptoir.")]
        [SerializeField] Transform placeComptoir;
        [SerializeField] Transform porteDehors, porteDedans;
        [Tooltip("Le bout de la rue : les clients en viennent et y repartent.")]
        [SerializeField] Transform departClients;
        [Tooltip("La table derrière le comptoir où il emballe la viande (le dessus, son avant vers lui), et où il se tient pour emballer.")]
        [SerializeField] Transform tableEmballage, placeEmballer;
        [Tooltip("Sa réserve : où il range les caisses que l'abattoir lui livre (l'avant : son côté).")]
        [SerializeField] PileCaisses reserve;
        [SerializeField] GameObject[] modelesClients = new GameObject[0];
        [Tooltip("viande : ce qu'on voit par la fenêtre de la barquette ; etiquetteJoueur / etiquetteHill : le carton de chaque marque.")]
        [SerializeField] Material viande, etiquetteJoueur, etiquetteHill, caisse;

        [Header("Ta part de la vitrine")]
        [Tooltip("Ta part de la vitrine quand tu livres, selon sa fidélité : il s'en fiche, il te teste, client, fidèle. Le reste vient des Hill. Sous contrat : tout.")]
        [SerializeField] float[] partParNiveau = { 1f / 6f, 1f / 3f, 0.5f, 1f };

        [Header("Au début")]
        [Tooltip("Les places des Hill sont garnies, et il a tant de leurs caisses en réserve.")]
        [Min(0)] [SerializeField] int caissesHillDepart = 2;

        public const int BarquettesParCaisse = 4, BetesParCaisse = 2;
        public static int CaissesPour(int betes) => Mathf.Max(1, Mathf.CeilToInt(betes / (float)BetesParCaisse));

        [Header("Les clients (FICTIF)")]
        [Tooltip("Un client toutes les X secondes réelles quand c'est ta viande...")]
        [Min(2f)] [SerializeField] float secondesEntreClientsJoueur = 40f;
        [Tooltip("... et quand c'est celle des Hill.")]
        [Min(2f)] [SerializeField] float secondesEntreClientsHill = 80f;
        [Tooltip("La boutique est ouverte de X à Y heures (horloge du jeu).")]
        [SerializeField] Vector2 ouverture = new Vector2(7f, 20f);
        [Min(1)] [SerializeField] int clientsALaFois = 2;

        [Header("Les Hill (FICTIF)")]
        [Tooltip("Ils livrent à une heure au hasard entre ces deux heures.")]
        [SerializeField] Vector2 heuresHill = new Vector2(10f, 17f);
        [Tooltip("Une livraison tous les X jours (1 : chaque jour).")]
        [Min(1)] [SerializeField] int joursEntreLivraisonsHill = 2;

        static readonly List<VitrineBoucherie> toutes = new List<VitrineBoucherie>();
        static readonly Color Bleu = new Color(0.16f, 0.36f, 0.72f), Rouge = new Color(0.5f, 0.12f, 0.1f);

        public static VitrineBoucherie De(NegociationCommercant c)
        {
            foreach (var v in toutes) if (v && v.commercant == c) return v;
            return null;
        }

        Origine[] contenu = new Origine[0];
        int[] ordre = new int[0];   // les places, du fond vers la porte, le rang de derrière d'abord : les tiennes au début, celles des Hill à la fin (devant)
        int Compter(Origine o) { int n = 0; foreach (var c in contenu) if (c == o) n++; return n; }
        public int Stock => contenu.Length - Compter(Origine.Vide);
        public int DuJoueur => Compter(Origine.Joueur);
        public int DesHill => Compter(Origine.Hill);
        public int Capacite => contenu.Length;
        // Son besoin : 0 (pleine), 1 (à moitié), 2 (presque vide).
        public int Urgence => Stock <= Capacite / 3 ? 2 : Stock <= 2 * Capacite / 3 ? 1 : 0;
        // Les barquettes des Hill sont aussi sur tes places, et aucune ne s'est vidée : il n'achète rien.
        bool hillPartout;
        public bool PleineDesHill
        {
            get
            {
                if (!hillPartout) return false;
                for (int k = 0; k < TaPart; k++) if (contenu[ordre[k]] != Origine.Hill) return hillPartout = false;
                return true;
            }
        }
        // Ce qu'il a derrière : les caisses fermées, et les barquettes déjà sorties sur sa table.
        public int Caisses(Origine q) => (reserve ? reserve.Compter(q) : 0) + (stock ? stock.Pile.Compter(q) : 0);
        public int EnReserve(Origine q) => Caisses(q) * BarquettesParCaisse + Vrac(q).Count;
        // Combien de barquettes sont à toi quand tu livres : selon sa fidélité (sous contrat : toutes).
        public int TaPart
        {
            get
            {
                float part = 1f;
                if (commercant && commercant.Contrat == null && partParNiveau.Length > 0)
                    part = partParNiveau[Mathf.Clamp(commercant.Niveau, 0, partParNiveau.Length - 1)];
                return Mathf.Clamp(Mathf.RoundToInt(part * Capacite), 1, Capacite);
            }
        }
        public int ClientsServis { get; private set; }
        string etatSam = "";
        public string EtatSam { get => arriere && arriere.Etape.Length > 0 ? arriere.Etape : etatSam; private set => etatSam = value; }

        readonly List<(GameObject barquette, Renderer carton, SpriteRenderer vache, SpriteRenderer logo)> morceaux = new List<(GameObject, Renderer, SpriteRenderer, SpriteRenderer)>();
        readonly List<GameObject> clients = new List<GameObject>();
        float prochainClient, prochainHill;
        bool range;

        void OnEnable()
        {
            toutes.Add(this);
            NegociationCommercant.VenteLivree += Livree;
        }

        void OnDisable()
        {
            toutes.Remove(this);
            NegociationCommercant.VenteLivree -= Livree;
        }

        void Awake()
        {
            var valides = new List<int>();
            for (int i = 0; i < places.Length; i++) if (places[i]) { valides.Add(i); morceaux.Add(Barquette(places[i])); }
            contenu = new Origine[morceaux.Count];
            // l'ordre : le rang contre le mur d'abord (x), du fond de la boutique vers la porte (z)
            var idx = new List<int>();
            for (int i = 0; i < contenu.Length; i++) idx.Add(i);
            idx.Sort((a, b) =>
            {
                Vector3 pa = places[valides[a]].localPosition, pb = places[valides[b]].localPosition;
                int rang = Mathf.Abs(pa.x - pb.x) < 0.1f ? 0 : pb.x.CompareTo(pa.x);
                return rang != 0 ? rang : pb.z.CompareTo(pa.z);
            });
            ordre = idx.ToArray();
            for (int k = TaPart; k < Capacite; k++) contenu[ordre[k]] = Origine.Hill;
            Afficher();
        }

        Vector3 posteSam, faceSam;

        void Start()
        {
            if (commercant)
            {
                posteSam = commercant.transform.position;
                var c = CorpsPnj.De(commercant.transform);
                faceSam = c ? c.Avant : commercant.transform.forward;
            }
            if (commercant && !commercant.Abattoir && commercant.Enclos) arriere = ArriereBoutique.Creer(transform.parent, commercant.Enclos);
            if (reserve) for (int i = 0; i < caissesHillDepart; i++) reserve.Poser(Origine.Hill);
            if (tableEmballage)
            {
                plateau = new GameObject("Plateau").transform;
                plateau.SetParent(tableEmballage, false);
                plateau.localPosition = PlacePlateau;
                Bloc(plateau, "Fond", new Vector3(TaillePlateau.x, 0.02f, TaillePlateau.z), Vector3.zero, caisse, new Color(0.5f, 0.36f, 0.22f));
                foreach (float s in new[] { -1f, 1f }) Bloc(plateau, "Bord", new Vector3(0.015f, 0.05f, TaillePlateau.z), new Vector3(s * TaillePlateau.x / 2f, 0.015f, 0f), caisse, new Color(0.5f, 0.36f, 0.22f));
            }
            prochainClient = Time.time + 8f;
        }

        void Update()
        {
            if (tenue) tenue.SetActive(!(commercant.TryGetComponent(out RemiseArgent r) && r.EnCours));   // (il te paye : les mains libres)
            if (commercant && Time.time >= prochainHill) { prochainHill = Time.time + 1f; VenirDesHill(); }
            ArriverClients();
            if (range || ramasse || Time.time < prochainRegard) return;
            prochainRegard = Time.time + 1f;
            if (AFaire(false) != Origine.Vide) StartCoroutine(Ranger());
        }

        float prochainRegard;

        // ───── Ce qu'on voit ─────

        static GameObject Bloc(Transform parent, string nom, Vector3 taille, Vector3 position, Material materiau, Color couleur)
        {
            var o = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(o.GetComponent<Collider>());
            o.name = nom;
            o.transform.SetParent(parent, false);
            o.transform.localPosition = position;
            o.transform.localScale = taille;
            var r = o.GetComponent<Renderer>();
            if (materiau) r.sharedMaterial = materiau;
            else r.material.color = couleur;
            return o;
        }

        static readonly Color Creme = new Color(0.95f, 0.91f, 0.82f);

        // Une barquette, vue d'en haut : un carton à la couleur de la marque, une fenêtre sur la viande, une étiquette crème avec la marque
        // (la tête de vache pour toi, le logo des Hill pour eux).
        (GameObject, Renderer, SpriteRenderer, SpriteRenderer) Barquette(Transform place)
        {
            var b = new GameObject("Barquette").transform;
            b.SetParent(place, false);
            var carton = Bloc(b, "Carton", new Vector3(0.34f, 0.11f, 0.24f), Vector3.zero, etiquetteJoueur, Bleu).GetComponent<Renderer>();
            Bloc(b, "Fenêtre (la viande)", new Vector3(0.15f, 0.01f, 0.19f), new Vector3(-0.08f, 0.056f, 0f), viande, new Color(0.62f, 0.16f, 0.14f));
            Bloc(b, "Étiquette", new Vector3(0.14f, 0.01f, 0.19f), new Vector3(0.085f, 0.056f, 0f), null, Creme);
            var dessus = new Vector3(0.085f, 0.0625f, 0f);
            var vache = new GameObject("Marque : tête de vache").AddComponent<SpriteRenderer>();
            vache.transform.SetParent(b, false);
            vache.transform.SetLocalPositionAndRotation(dessus, Quaternion.Euler(90f, 90f, 0f));
            vache.sprite = IconesBoucher.Bovin();
            vache.color = Bleu;
            if (vache.sprite) vache.transform.localScale = Vector3.one * (0.11f / Mathf.Max(0.01f, vache.sprite.bounds.size.y));
            var logo = new GameObject("Marque : logo des Hill").AddComponent<SpriteRenderer>();
            logo.transform.SetParent(b, false);
            logo.transform.SetLocalPositionAndRotation(dessus, Quaternion.Euler(90f, 90f, 0f));
            logo.sprite = LogoHill();
            logo.color = Rouge;
            logo.transform.localScale = Vector3.one * (0.15f / Mathf.Max(0.01f, logo.sprite.bounds.size.x));
            return (b.gameObject, carton, vache, logo);
        }

        // LE LOGO DES HILL (provisoire du prototype) : deux collines pleines, la grande derrière, sous un trait d'horizon. Dessiné une fois.
        static Sprite logoHill;
        public static Sprite LogoHill()
        {
            if (logoHill) return logoHill;
            const int L = 128, H = 80;
            var tex = new Texture2D(L, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "Logo des Hill" };
            var px = new Color32[L * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < L; x++)
                {
                    // la grande colline (centre 52, rayon 46), la petite devant (centre 92, rayon 30), coupées en bas ; un liseré clair les sépare
                    float g = Mathf.Sqrt((x - 52f) * (x - 52f) + (y - 4f) * (y - 4f)), p = Mathf.Sqrt((x - 92f) * (x - 92f) + (y - 4f) * (y - 4f));
                    bool petite = p < 30f, liseré = !petite && p < 34f && g < 46f, grande = g < 46f && !liseré;
                    bool plein = y >= 6 && (petite || grande);
                    bool sol = y < 4;   // le trait du bas
                    px[y * L + x] = plein || sol ? new Color32(255, 255, 255, 255) : new Color32(255, 255, 255, 0);
                }
            tex.SetPixels32(px);
            tex.Apply();
            logoHill = Sprite.Create(tex, new Rect(0, 0, L, H), new Vector2(0.5f, 0.5f), 100f);
            return logoHill;
        }

        void Afficher()
        {
            for (int i = 0; i < morceaux.Count; i++)
            {
                var (barquette, carton, vache, logo) = morceaux[i];
                barquette.SetActive(contenu[i] != Origine.Vide);
                Colorer(carton, vache, logo, contenu[i]);
            }
        }

        void Colorer(Renderer carton, SpriteRenderer vache, SpriteRenderer logo, Origine qui)
        {
            bool hill = qui == Origine.Hill;
            if (hill) { if (etiquetteHill) carton.sharedMaterial = etiquetteHill; else carton.material.color = Rouge; }
            else if (etiquetteJoueur) carton.sharedMaterial = etiquetteJoueur; else carton.material.color = Bleu;
            vache.enabled = !hill;
            logo.enabled = hill;
        }


        // ───── LES HILL LIVRENT (2026-12-21, Benjamin : « une tranche entre 10 h et 17 h, et à chaque fois au hasard » ; « que le joueur puisse voir que
        // les livraisons se font ») : un jour sur `joursEntreLivraisonsHill`, à une heure tirée au sort. Plus rien n'arrive en cachette la nuit : chaque
        // barquette rouge est venue par leur pick-up, l'abattoir et son camion. ─────

        LivraisonHill livraisonHill;
        float prochaineHill = -1f;   // l'heure absolue de leur prochain départ (Temps.Maintenant)
        public bool HillAttendus { get; set; }   // leurs bêtes sont à l'abattoir, les caisses arrivent
        public float ProchaineHill => prochaineHill;

        void PrevoirLesHill(int jour)
        {
            float debut = heuresHill.x;
            if (Temps.Horloge && jour == Temps.JourActuel) debut = Mathf.Max(debut, Temps.Horloge.Heure + 0.5f);
            if (debut > heuresHill.y) { jour++; debut = heuresHill.x; }
            prochaineHill = jour * 24f + Random.Range(debut, heuresHill.y);
            NegociationCommercant.Noter($"les Hill livreront {commercant.Nom} {Temps.NomDuJour(jour)} (jour {jour}) à {Temps.FormatHeure(prochaineHill % 24f)}");
        }

        // Combien de bêtes : selon les places qu'ils tiennent (fidèle ou sous contrat : ils ne viennent plus).
        int BetesHill => Capacite - TaPart >= 2 * Capacite / 3 ? 4 : 2;

        void VenirDesHill()
        {
            if (!Temps.Horloge || TaPart >= Capacite) return;
            if (prochaineHill < 0f) PrevoirLesHill(Temps.JourActuel);
            if (Temps.Maintenant < prochaineHill || HillAttendus) return;
            if (!livraisonHill) livraisonHill = LivraisonHill.De(this);
            if (!livraisonHill) return;
            float h = Temps.Horloge.Heure;
            // (le joueur a dormi pendant leur heure : ils passent dans la journée ; trop tard ce soir : demain)
            if (h < heuresHill.x) { PrevoirLesHill(Temps.JourActuel); return; }
            if (h > heuresHill.y + 2f) { PrevoirLesHill(Temps.JourActuel + 1); return; }
            // (jamais pendant que le joueur est au quai, ou que ses bêtes y attendent)
            if (livraisonHill.EnCours || (livraisonHill.Quai && livraisonHill.Quai.EnApproche) || LivraisonHill.EnRouteVers(commercant.Enclos) || BetesQuiAttendent) return;
            if (Caisses(Origine.Hill) >= 4) NegociationCommercant.Noter($"{commercant.Nom} a encore {Caisses(Origine.Hill)} caisses des Hill : ils sautent leur tour");
            else if (!livraisonHill.Lancer(BetesHill)) return;
            PrevoirLesHill(Temps.JourActuel + joursEntreLivraisonsHill);
        }

        // Des bêtes du joueur attendent dans l'enclos que le compte y soit (pour lui, ou pour un autre client du même abattoir).
        bool BetesQuiAttendent
        {
            get
            {
                foreach (var c in NegociationCommercant.Tous) if (c && c.ALivrer != null && !c.ALivrer.recue && c.Comptees > 0 && c.Enclos == commercant.Enclos) return true;
                return false;
            }
        }

        // Leurs caisses arrivent et tes places sont vides : rien de toi derrière, aucune vente promise, pas de contrat. Sam y met les barquettes qu'ils ont en trop.
        bool hillDebordent;
        bool HillDebordent => hillDebordent && EnReserve(Origine.Joueur) == 0 && commercant.ALivrer == null && commercant.Contrat == null;

        void CaissesHillRecues()
        {
            HillAttendus = false;
            hillDebordent = DuJoueur <= TaPart / 3;
            if (HillDebordent) NegociationCommercant.Noter($"tes places sont vides chez {commercant.Nom} : il y mettra ce que les Hill ont en trop");
        }

        // ───── Ta livraison : il remplit sa vitrine ─────

        void Livree(NegociationCommercant c)
        {
            if (c != commercant || c.Abattoir) return;   // (client de l'abattoir : il attend les caisses, Recevoir)
            StartCoroutine(EmmenerPuisRanger());
        }

        // ───── (2026-12-20) les bêtes vendues : il va les chercher et les emmène derrière, puis il emballe et remplit sa vitrine ─────
        ArriereBoutique arriere;
        readonly List<Bovin> vendues = new List<Bovin>();

        public bool Emmenera(Bovin b)
        {
            if (!arriere) return false;
            b.VendreA(arriere);
            vendues.Add(b);
            return true;
        }

        IEnumerator EmmenerPuisRanger()
        {
            while (range) yield return new WaitForSeconds(0.5f);   // (il remplit déjà sa vitrine)
            range = true;
            int nombre = vendues.Count > 0 ? vendues.Count : 4;
            if (vendues.Count > 0)
            {
                EtatSam = "finit avec toi";
                var sam = commercant.transform;
                var reception = commercant.Reception;
                if (reception) reception.EnConvoi = true;
                // payé, la conversation finie : il y va
                yield return null;
                for (float limite = Time.time + 40f; Time.time < limite && (DialoguePnj.Parle(sam) || (sam.GetComponent<RemiseArgent>() is RemiseArgent r && r.EnCours));) yield return new WaitForSeconds(0.2f);
                yield return new WaitForSeconds(0.5f);
                var betes = new List<Bovin>(vendues);
                vendues.Clear();
                yield return arriere.Emmener(sam, commercant.Nom, betes);
                if (reception) reception.EnConvoi = false;
            }
            Stocker(Origine.Joueur, CaissesPour(nombre));
            yield return Ranger();
        }

        void Stocker(Origine q, int caisses) { if (reserve) for (int i = 0; i < caisses; i++) reserve.Poser(q); }

        public NegociationCommercant Commercant => commercant;

        // ───── LES CAISSES DE L'ABATTOIR (2026-12-21, Benjamin : « le commerçant doit récupérer les caisses pour les stocker et les mettre en
        // vitrine ») : il sort les prendre une par une devant sa porte, les range dans sa réserve, puis emballe et remplit sa vitrine. ─────
        public class Arrivage
        {
            public PileCaisses pile;
            public Origine qui;
            public bool echantillon;   // la viande de la première bête : il la goûte, rien en vitrine
            public bool complet;       // les livreurs ont tout posé
            public Palette palette;    // posée devant sa porte (les livreurs sont repartis) : il la rentre avec son transpalette
            public Transform placePalette, placeVides;
        }

        bool ramasse;
        GameObject tenue;   // ce qu'il porte

        public void Recevoir(Arrivage a) => StartCoroutine(Ramasser(a));

        IEnumerator Ramasser(Arrivage a)
        {
            while (ramasse || range) yield return new WaitForSeconds(0.5f);
            ramasse = true;
            var sam = commercant.transform;
            EtatSam = "va chercher les caisses devant sa porte";
            yield return AttendreLibre();
            int rangees = 0;
            while (true)
            {
                while (a.pile.Nombre == 0 && !a.complet && !a.palette) yield return new WaitForSeconds(0.2f);
                if (a.palette)
                {
                    rangees = a.palette.Pile.Nombre;
                    yield return LibererLaPlace(a);
                    yield return RentrerPalette(a);
                    break;
                }
                if (a.pile.Nombre == 0) break;
                // sur le côté de la pile, vers sa porte
                Vector3 place = a.pile.transform.TransformPoint(new Vector3(1.1f, 0f, 0.15f));
                yield return MainPnj.Aller(sam, a.pile.transform.position - place, place);
                if (!a.pile.Prendre(out var qui)) continue;
                tenue = a.pile.Tenir(sam, qui);
                yield return new WaitForSeconds(0.4f);
                if (reserve)
                {
                    yield return MainPnj.Aller(sam, -reserve.transform.forward, DevantReserve);
                    yield return new WaitForSeconds(0.3f);
                    reserve.Poser(qui);
                }
                MainPnj.Lacher(ref tenue);
                rangees++;
            }
            NegociationCommercant.Noter($"{commercant.Nom} a rangé {rangees} caisse(s) dans sa réserve");
            if (a.echantillon)
            {
                EtatSam = "goûte la viande";
                yield return new WaitForSeconds(2f);
                if (reserve) reserve.Prendre(Origine.Joueur);
                yield return MainPnj.Aller(sam, faceSam, posteSam);
                EtatSam = "";
                if (commercant.Probleme is ProblemeBetesMaigres p) p.Gouter();
                ramasse = false;
                yield break;
            }
            if (a.qui == Origine.Hill) CaissesHillRecues();
            range = true;
            ramasse = false;
            yield return Ranger();
        }

        // ───── SON transpalette (2026-12-21, Benjamin : « que chaque commerçant ait son transpalette… il va récupérer sa palette et la mettre dans son
        // commerce ») : il la rentre d'un coup, la pose dans sa réserve, y prend ses caisses ; vide, il la sort devant sa boutique. ─────
        [Header("Son transpalette")]
        [SerializeField] Transpalette transpalette;
        [Tooltip("Où il se tient quand le transpalette est rangé (l'avant : les fourches), et où il fait demi-tour en revenant (l'avant : vers les fourches).")]
        [SerializeField] Transform rangementTranspalette, demiTour;
        [Tooltip("Où va la palette pleine (son milieu ; l'avant : le sens où il la pousse).")]
        [SerializeField] Transform placeStock;

        public bool AUnTranspalette => transpalette && rangementTranspalette && demiTour && placeStock;
        Palette stock;   // la palette rentrée, dont il prend les caisses
        Transform sortieVides;
        readonly List<Palette> palettesVides = new List<Palette>();
        public int PalettesVides => palettesVides.Count;
        public GameObject PrendreVides()
        {
            var paquet = Palette.Paquet(palettesVides);
            palettesVides.Clear();
            return paquet;
        }

        Vector3 ACoteDuStock => stock.transform.position - placeStock.right * 1.05f;   // (du côté de sa table d'emballage)

        // Il reste des caisses sur la palette d'avant : il les met dans sa petite réserve, deux par deux, et sort la vide.
        IEnumerator LibererLaPlace(Arrivage a)
        {
            if (!stock) yield break;
            var sam = commercant.transform;
            EtatSam = "fait de la place dans sa réserve";
            while (reserve && stock.Pile.Nombre > 0)
            {
                yield return MainPnj.Aller(sam, stock.transform.position - ACoteDuStock, ACoteDuStock);
                int prises = 0;
                Origine qui = Origine.Joueur;
                while (prises < 2 && stock.Pile.Prendre(out var m)) { qui = m; prises++; }
                if (prises == 0) break;
                tenue = stock.Pile.Tenir(sam, qui, prises);
                yield return new WaitForSeconds(0.4f);
                yield return MainPnj.Aller(sam, -reserve.transform.forward, DevantReserve);
                yield return new WaitForSeconds(0.2f);
                Stocker(qui, prises);
                MainPnj.Lacher(ref tenue);
            }
            sortieVides = a.placeVides;
            yield return SortirPaletteVide();
        }

        IEnumerator RentrerPalette(Arrivage a)
        {
            var sam = commercant.transform;
            var t = transpalette;
            Vector3 vers = a.placePalette.forward, chezLui = placeStock.forward;
            Vector3 devant = a.palette.transform.position + vers * Transpalette.Bras;   // face à la palette, le dos à sa boutique
            Vector3 dansLAxe = porteDedans ? porteDedans.position + porteDedans.forward * 1.2f : devant + vers * 3.5f;
            EtatSam = "va chercher son transpalette";
            yield return MainPnj.Aller(sam, t.transform.forward, t.ACote(sam.position, -Transpalette.Recul), t.Derriere);
            t.Prendre(sam);
            yield return new WaitForSeconds(0.3f);
            EtatSam = "va chercher la palette devant sa porte";
            yield return MainPnj.Aller(sam, -vers, dansLAxe, devant);
            yield return t.Lever(a.palette);
            EtatSam = "rentre la palette dans sa boutique";
            Vector3 dedans = devant + vers * 4.15f, pose = placeStock.position - chezLui * Transpalette.Bras;
            Vector3 aligne = pose - chezLui * 1.8f;
            yield return MainPnj.Reculer(sam, dedans, aligne - dedans);
            yield return MainPnj.Aller(sam, chezLui, aligne, pose);
            yield return new WaitForSeconds(0.2f);
            stock = a.palette;
            sortieVides = a.placeVides;
            yield return t.Deposer();
            EtatSam = "range son transpalette";
            yield return MainPnj.Reculer(sam, aligne, chezLui);
            yield return MainPnj.Reculer(sam, demiTour.position, demiTour.forward);
            yield return MainPnj.Reculer(sam, rangementTranspalette.position, rangementTranspalette.forward);
            yield return null;
            t.Lacher(null);
        }

        // Vide : il la porte dehors ; les livreurs la reprendront à la prochaine palette.
        IEnumerator SortirPaletteVide()
        {
            if (!stock || stock.Pile.Nombre > 0) yield break;
            var sam = commercant.transform;
            EtatSam = "sort la palette vide";
            yield return MainPnj.Aller(sam, placeStock.forward, placeStock.position - placeStock.forward * 1.1f);
            var palette = stock;
            stock = null;
            tenue = Palette.Paquet(new List<Palette> { palette });
            DeuxMainsPnj.Porter(sam, tenue, new Vector3(Palette.Largeur, Palette.Longueur, Palette.Epaisseur));
            yield return new WaitForSeconds(0.3f);
            if (sortieVides)
            {
                yield return MainPnj.Aller(sam, -sortieVides.forward, sortieVides.position + sortieVides.forward * 1f);
                palette.transform.SetParent(null, true);
                palette.transform.SetPositionAndRotation(sortieVides.position + Vector3.up * (palettesVides.Count * Palette.Epaisseur), sortieVides.rotation);
                palettesVides.Add(palette);
            }
            MainPnj.Lacher(ref tenue);
        }

        Vector3 DevantReserve => reserve.transform.TransformPoint(new Vector3(0f, 0f, 0.9f));

        // Il attend d'avoir fini avec le joueur (dialogue, négociation, paiement, retour au comptoir), au plus 40 s.
        IEnumerator AttendreLibre()
        {
            var sam = commercant.transform;
            var reception = commercant.Reception;
            float limite = Time.time + 40f;
            while (Time.time < limite && (DialoguePnj.Parle(sam) || MenuNegociation.Avec(sam) || (reception && reception.Occupe)
                || (sam.GetComponent<RemiseArgent>() is RemiseArgent r && r.EnCours))) yield return new WaitForSeconds(0.3f);
            var corps = CorpsPnj.De(sam);
            while (corps && corps.Marche && Time.time < limite) yield return new WaitForSeconds(0.3f);
        }

        // ───── La livraison des Hill, en vrai (LivraisonHill), chez un commerçant qui n'est pas client de l'abattoir ─────
        public void RangerHill(int betes)
        {
            CaissesHillRecues();
            Stocker(Origine.Hill, CaissesPour(betes));   // (il regarnit tout seul : Update)
        }

        // ───── IL REGARNIT SA VITRINE (2026-12-21, Benjamin : « que ça soit plus satisfaisant à voir… là, ça se transforme juste ») : une caisse sur sa
        // table, il l'ouvre, sort les barquettes une à une sur son plateau, plie le carton, porte le plateau à l'étal et pose chacune à sa place. Il
        // n'ouvre que ce qu'il lui faut. Tes places prises par les Hill : il en retire d'abord leurs barquettes. ─────
        static readonly Vector3 TaillePlateau = new Vector3(0.76f, 0.05f, 0.3f), PlacePlateau = new Vector3(0.42f, 0.012f, -0.17f);
        static readonly Vector3 PlaceCaisse = new Vector3(-0.27f, PileCaisses.Taille.y / 2f, -0.17f), PlaceCartons = new Vector3(-0.82f, 0.01f, 0f);
        const int CartonsMax = 8;
        Transform plateau;
        readonly List<Transform> surPlateau = new List<Transform>(), vracJoueur = new List<Transform>(), vracHill = new List<Transform>();
        readonly List<GameObject> cartons = new List<GameObject>();
        List<Transform> Vrac(Origine q) => q == Origine.Hill ? vracHill : vracJoueur;
        bool aLEtal;          // il est devant l'étal : les clients attendent
        int clientsALEtal;    // et l'inverse

        // Les rangs (dans « ordre ») à garnir pour cette marque : tes places qui ne sont pas à toi ; celles des Hill qui sont vides.
        List<int> AGarnir(Origine q)
        {
            var liste = new List<int>();
            for (int k = 0; k < Capacite; k++)
                if (k < TaPart ? q == Origine.Joueur && contenu[ordre[k]] != Origine.Joueur : q == Origine.Hill && contenu[ordre[k]] == Origine.Vide) liste.Add(k);
            // (leurs places d'abord ; ce qu'ils ont en trop, sur les tiennes si elles sont vides)
            if (q == Origine.Hill && HillDebordent) for (int k = 0; k < TaPart; k++) if (contenu[ordre[k]] == Origine.Vide) liste.Add(k);
            return liste;
        }

        // Quelle marque regarnir ; « tout » : la moindre place, sinon il attend qu'il en manque assez pour y aller.
        Origine AFaire(bool tout)
        {
            foreach (var q in new[] { Origine.Joueur, Origine.Hill })
            {
                int places = q == Origine.Joueur ? TaPart : Capacite - TaPart;
                if (EnReserve(q) > 0 && AGarnir(q).Count >= (tout ? 1 : Mathf.Clamp(places / 2, 1, BarquettesParCaisse))) return q;
            }
            return Origine.Vide;
        }

        IEnumerator Ranger()
        {
            range = true;
            var sam = commercant.transform;
            if (!plateau || !placeEmballer || !placeRemplir || !reserve) { Debug.LogWarning("Ranch : la vitrine n'a pas sa table, sa réserve ou ses places : il ne peut pas la remplir.", this); range = false; prochainRegard = float.MaxValue; yield break; }
            yield return AttendreLibre();
            for (int garde = 0; garde < 12; garde++)
            {
                var q = AFaire(true);
                if (q == Origine.Vide) break;
                yield return Tournee(q);
            }
            NegociationCommercant.Noter($"VITRINE de {commercant.Nom} ({NegociationCommercant.NomsNiveaux[Mathf.Clamp(commercant.Niveau, 0, 3)]}{(commercant.Contrat != null ? ", contrat" : "")}, {TaPart} places à toi) : {DuJoueur} à toi, {DesHill} des Hill ; en réserve : {EnReserve(Origine.Joueur)} à toi, {EnReserve(Origine.Hill)} des Hill");
            yield return SortirPaletteVide();
            EtatSam = "retourne à son comptoir";
            yield return Aller(CorpsPnj.De(sam), posteSam, faceSam);
            EtatSam = "";
            range = false;
        }

        // Un plateau : quatre barquettes au plus.
        IEnumerator Tournee(Origine q)
        {
            var sam = commercant.transform;
            var rangs = AGarnir(q);
            int n = Mathf.Min(BarquettesParCaisse, rangs.Count, EnReserve(q));
            if (n <= 0) yield break;
            var prises = rangs.GetRange(0, n).FindAll(k => contenu[ordre[k]] == Origine.Hill);
            if (prises.Count > 0) yield return RetirerLesHill(prises);

            yield return ALaTable(q == Origine.Joueur ? "sort tes barquettes" : "sort les barquettes des Hill");
            while (surPlateau.Count < n)
            {
                var vrac = Vrac(q);
                if (vrac.Count > 0)
                {
                    var b = vrac[vrac.Count - 1];
                    vrac.RemoveAt(vrac.Count - 1);
                    yield return DeuxMainsPnj.Saisir(sam, b);
                    yield return SurLePlateau(b);
                }
                else if (Caisses(q) > 0) yield return OuvrirUneCaisse(q, n);
                else break;
            }
            DeuxMainsPnj.FinirGeste(sam);
            yield return new WaitForSeconds(0.2f);

            yield return PorterLePlateau(q == Origine.Joueur ? "met tes barquettes en rayon" : "met les barquettes des Hill en rayon");
            var corps = CorpsPnj.De(sam);
            while (surPlateau.Count > 0)
            {
                var libres = AGarnir(q).FindAll(k => contenu[ordre[k]] == Origine.Vide);
                if (libres.Count == 0) break;
                if (libres.Count > surPlateau.Count) libres.RemoveRange(surPlateau.Count, libres.Count - surPlateau.Count);
                libres.Sort((a, b) => LeLong(a).CompareTo(LeLong(b)));
                int k0 = libres[0], i = ordre[k0];
                yield return SePlacer(k0, libres.Count > 1 ? libres[1] : -1);
                var b0 = surPlateau[surPlateau.Count - 1];
                surPlateau.RemoveAt(surPlateau.Count - 1);
                yield return DeuxMainsPnj.Saisir(sam, b0);
                yield return DeuxMainsPnj.Deposer(sam, b0, morceaux[i].barquette.transform.parent, Vector3.zero, Quaternion.identity);
                contenu[i] = q;
                if (k0 < TaPart && q == Origine.Joueur) hillPartout = hillDebordent = false;
                if (k0 < TaPart && q == Origine.Hill) hillPartout = true;
                Afficher();
                if (b0) Destroy(b0.gameObject);
            }
            yield return RapporterLePlateau();
        }

        // Ta fidélité a monté, ou ils avaient pris tes places : il retire leurs barquettes.
        IEnumerator RetirerLesHill(List<int> rangs)
        {
            var sam = commercant.transform;
            yield return ALaTable("prend son plateau");
            yield return PorterLePlateau("retire des barquettes des Hill pour mettre les tiennes");
            rangs.Sort((a, b) => LeLong(a).CompareTo(LeLong(b)));
            for (int r = 0; r < rangs.Count; r++)
            {
                int i = ordre[rangs[r]];
                yield return SePlacer(rangs[r], r + 1 < rangs.Count ? rangs[r + 1] : -1);
                if (contenu[i] != Origine.Hill) continue;
                var b = Piece(Origine.Hill, morceaux[i].barquette.transform.parent);
                contenu[i] = Origine.Vide;
                Afficher();
                yield return DeuxMainsPnj.Saisir(sam, b);
                yield return SurLePlateau(b);
            }
            yield return RapporterLePlateau();
        }

        // Une vraie barquette, qu'on déplace.
        Transform Piece(Origine q, Transform parent)
        {
            var t = new GameObject("Barquette (déplacée)").transform;
            t.SetParent(parent, false);
            var (_, carton, vache, logo) = Barquette(t);
            Colorer(carton, vache, logo, q);
            return t;
        }

        IEnumerator SurLePlateau(Transform b)
        {
            int k = surPlateau.Count;
            surPlateau.Add(b);
            yield return DeuxMainsPnj.Deposer(commercant.transform, b, plateau, new Vector3((k % 2 - 0.5f) * 0.36f, 0.068f + k / 2 * 0.112f, 0f), Quaternion.identity);
        }

        // Ce qu'il n'emporte pas reste au fond de sa table : les tiennes, puis celles des Hill.
        IEnumerator SurLaTable(Transform b, Origine q)
        {
            var vrac = Vrac(q);
            int k = vrac.Count;
            vrac.Add(b);
            float x = q == Origine.Joueur ? -0.3f : 0.22f + 0.36f * (k / 4 % 3);
            yield return DeuxMainsPnj.Deposer(commercant.transform, b, tableEmballage, new Vector3(x, 0.058f + k % 4 * 0.112f, 0.24f), Quaternion.identity);
        }

        IEnumerator ALaTable(string etat)
        {
            EtatSam = etat;
            yield return MainPnj.Aller(commercant.transform, placeEmballer.forward, placeEmballer.position + placeEmballer.forward * 0.12f);
        }

        // Il va chercher une caisse, la pose, l'ouvre, sort ses quatre barquettes (« n » sur le plateau, le reste sur la table) et plie le carton.
        IEnumerator OuvrirUneCaisse(Origine q, int n)
        {
            var sam = commercant.transform;
            DeuxMainsPnj.FinirGeste(sam);
            bool surLaPalette = stock && stock.Pile.Compter(q) > 0;
            var source = surLaPalette ? stock.Pile : reserve;
            EtatSam = "va chercher une caisse";
            if (surLaPalette) yield return MainPnj.Aller(sam, stock.transform.position - ACoteDuStock, ACoteDuStock);
            else yield return MainPnj.Aller(sam, -reserve.transform.forward, DevantReserve);
            if (!source.Prendre(q)) yield break;
            tenue = source.Tenir(sam, q);
            yield return new WaitForSeconds(0.4f);
            yield return ALaTable("ouvre une caisse");
            var fermee = tenue;
            tenue = null;
            yield return DeuxMainsPnj.Reposer(sam, fermee, tableEmballage, PlaceCaisse, Quaternion.identity);
            var c = reserve.CaisseCreuse(tableEmballage, q);
            c.racine.localPosition = PlaceCaisse;
            Destroy(fermee);
            var dedans = new List<Transform>();
            for (int i = 0; i < BarquettesParCaisse; i++)
            {
                var b = Piece(q, c.racine);
                b.localPosition = new Vector3((i % 2 - 0.5f) * 0.235f, -PileCaisses.Taille.y / 2f + 0.07f + i / 2 * 0.112f, 0f);
                b.localRotation = Quaternion.Euler(0f, 90f, 0f);
                b.localScale = Vector3.one * 0.94f;
                dedans.Add(b);
            }
            yield return DeuxMainsPnj.Toucher(sam, c.racine.position + Vector3.up * (PileCaisses.Taille.y / 2f + 0.08f));
            for (float k = 0f; k < 1f;)
            {
                k = Mathf.Min(1f, k + Time.deltaTime / 0.55f);
                c.Ouvrir(Mathf.SmoothStep(0f, 1f, k));
                yield return null;
            }
            for (int i = dedans.Count - 1; i >= 0; i--)
            {
                yield return DeuxMainsPnj.Saisir(sam, dedans[i]);
                if (surPlateau.Count < n) yield return SurLePlateau(dedans[i]);
                else yield return SurLaTable(dedans[i], q);
            }
            // vide : il la referme, l'aplatit, la met de côté
            yield return DeuxMainsPnj.Toucher(sam, c.racine.position + Vector3.up * (PileCaisses.Taille.y / 2f + 0.08f));
            for (float k = 0f; k < 1f;)
            {
                k = Mathf.Min(1f, k + Time.deltaTime / 0.3f);
                c.Ouvrir(1f - Mathf.SmoothStep(0f, 1f, k));
                yield return null;
            }
            for (float k = 0f; k < 1f;)
            {
                k = Mathf.Min(1f, k + Time.deltaTime / 0.35f);
                c.Plier(Mathf.SmoothStep(0f, 1f, k), 0f);
                yield return null;
            }
            var plat = new GameObject("Carton plié").transform;
            plat.SetParent(tableEmballage, false);
            plat.position = c.racine.position;
            c.racine.SetParent(plat, true);
            cartons.RemoveAll(o => !o);
            if (cartons.Count >= CartonsMax) { foreach (var o in cartons) Destroy(o); cartons.Clear(); }
            yield return DeuxMainsPnj.Saisir(sam, plat);
            yield return DeuxMainsPnj.Deposer(sam, plat, tableEmballage, PlaceCartons + Vector3.up * (cartons.Count * 0.02f), Quaternion.identity);
            cartons.Add(plat.gameObject);
        }

        // Le plateau à deux mains jusqu'à l'étal ; un client y choisit : il attend son tour.
        IEnumerator PorterLePlateau(string etat)
        {
            var sam = commercant.transform;
            tenue = plateau.gameObject;
            DeuxMainsPnj.Porter(sam, tenue, TaillePlateau, true);
            yield return new WaitForSeconds(0.4f);
            aLEtal = true;
            for (float limite = Time.time + 12f; clientsALEtal > 0 && Time.time < limite;) yield return new WaitForSeconds(0.2f);
            EtatSam = etat;
            devant = float.NaN;
        }

        IEnumerator RapporterLePlateau()
        {
            var sam = commercant.transform;
            DeuxMainsPnj.FinirGeste(sam);
            yield return new WaitForSeconds(0.2f);
            yield return ALaTable("repose son plateau");
            aLEtal = false;
            tenue = null;
            yield return DeuxMainsPnj.Reposer(sam, plateau.gameObject, tableEmballage, PlacePlateau, Quaternion.identity);
            while (surPlateau.Count > 0)
            {
                var b = surPlateau[surPlateau.Count - 1];
                surPlateau.RemoveAt(surPlateau.Count - 1);
                bool hill = b.GetComponentsInChildren<SpriteRenderer>()[1].enabled;
                yield return DeuxMainsPnj.Saisir(sam, b);
                yield return SurLaTable(b, hill ? Origine.Hill : Origine.Joueur);
            }
            DeuxMainsPnj.FinirGeste(sam);
        }

        // Où est cette place le long de l'étal (m, depuis placeRemplir, vers sa droite).
        float LeLong(int rang) => Vector3.Dot(places[PlaceDe(rang)].position - placeRemplir.position, placeRemplir.right);
        int PlaceDe(int rang) { var parent = morceaux[ordre[rang]].barquette.transform.parent; return System.Array.IndexOf(places, parent); }

        float devant;   // où il se tient le long de l'étal
        IEnumerator SePlacer(int rang, int suivant)
        {
            float x = LeLong(rang);
            if (float.IsNaN(devant) || Mathf.Abs(x - devant) > 0.45f)
            {
                DeuxMainsPnj.FinirGeste(commercant.transform);
                float apres = suivant >= 0 ? LeLong(suivant) : x;
                devant = Mathf.Abs(apres - x) < 0.85f ? (x + apres) / 2f : x;   // (deux places côte à côte : entre les deux)
                yield return MainPnj.Aller(commercant.transform, placeRemplir.forward, placeRemplir.position + placeRemplir.right * devant + placeRemplir.forward * 0.3f);
            }
        }

        // Il marche jusqu'au but, par le chemin des PNJ (sinon tout droit).
        static readonly List<Vector3> chemin = new List<Vector3>();

        IEnumerator Aller(CorpsPnj corps, Vector3 but, Vector3 face)
        {
            if (!corps) yield break;
            var points = new List<Vector3>();
            if (Chemin.Trouver(corps.transform.position, but, 0.3f, new[] { corps.transform }, chemin)) points.AddRange(chemin);
            else points.Add(but);
            face.y = 0f;
            yield return MainPnj.Marcher(corps, points, face, 40f);
        }

        IEnumerator AllerPar(CorpsPnj corps, Vector3 face, params Vector3[] etapes)
        {
            for (int i = 0; i < etapes.Length; i++)
                yield return Aller(corps, etapes[i], i == etapes.Length - 1 ? face : etapes[i] - (i > 0 ? etapes[i - 1] : corps.transform.position));
        }

        // ───── Les clients ─────

        bool Ouverte { get { float h = Temps.Maintenant % 24f; return h >= ouverture.x && h < ouverture.y; } }

        void ArriverClients()
        {
            clients.RemoveAll(c => !c);
            if (Time.time < prochainClient || Stock <= 0 || !Ouverte || clients.Count >= clientsALaFois || modelesClients.Length == 0 || !departClients) return;
            prochainClient = Time.time + (DuJoueur > 0 ? secondesEntreClientsJoueur : secondesEntreClientsHill) * Random.Range(0.8f, 1.2f);
            UnClient();
        }

        void UnClient()
        {
            var modele = modelesClients[Random.Range(0, modelesClients.Length)];
            if (!modele) return;
            var client = Instantiate(modele, departClients.position, departClients.rotation);
            client.name = "Client de la boutique";
            clients.Add(client);
            StartCoroutine(Client(client));
        }

        IEnumerator Client(GameObject client)
        {
            yield return null;
            var corps = CorpsPnj.De(client.transform);
            if (!corps) { Destroy(client); yield break; }
            yield return AllerPar(corps, porteDedans.forward, porteDehors.position, porteDedans.position);
            for (float limite = Time.time + 40f; aLEtal && Time.time < limite;) yield return new WaitForSeconds(0.3f);   // (il garnit l'étal)
            bool choisit = !aLEtal;
            GameObject tenu = null;
            if (choisit)
            {
                clientsALEtal++;
                yield return Aller(corps, placeClient.position, placeClient.forward);
                yield return new WaitForSeconds(1.2f);
                clientsALEtal--;
            }
            if (choisit && Stock > 0)
            {
                // il préfère ta viande (deux fois plus souvent), et prend la barquette au bout de sa marque
                int nj = DuJoueur, nh = DesHill;
                var qui = nh == 0 || (nj > 0 && Random.value < 2f * nj / (2f * nj + nh)) ? Origine.Joueur : Origine.Hill;
                int prise = -1;
                for (int k = ordre.Length - 1; k >= 0; k--) if (contenu[ordre[k]] == qui && (prise < 0 || (qui == Origine.Hill && k < TaPart))) prise = k;   // (celles des Hill sur tes places d'abord)
                if (prise >= 0) contenu[ordre[prise]] = Origine.Vide;
                var couleur = qui == Origine.Hill ? Rouge : Bleu;
                Afficher();
                ClientsServis++;
                // il repart avec une barquette de la marque (le carton de sa couleur)
                tenu = MainPnj.Tenir(client.transform, "Barquette achetée", new Vector3(0.26f, 0.1f, 0.18f), qui == Origine.Hill ? etiquetteHill : etiquetteJoueur, couleur);
                NegociationCommercant.Noter($"un client achète un morceau ({(qui == Origine.Joueur ? "TA viande" : "viande des Hill")}) ; vitrine {Stock}/{Capacite}");
                yield return new WaitForSeconds(0.6f);
                yield return Aller(corps, placeComptoir.position, placeComptoir.forward);
                if (commercant && !range) SigneDeTete.De(commercant.transform)?.Oui();
                yield return new WaitForSeconds(1.5f);
            }
            yield return AllerPar(corps, departClients.forward, porteDedans.position, porteDehors.position, departClients.position);
            MainPnj.Lacher(ref tenu);
            Destroy(client);
        }

        // ───── L'essai ─────

        public void EssaiVider(int combien)
        {
            for (int k = ordre.Length - 1; k >= 0 && combien > 0; k--) if (contenu[ordre[k]] != Origine.Vide) { contenu[ordre[k]] = Origine.Vide; combien--; }
            Afficher();
            NegociationCommercant.Noter($"essai : vitrine {Stock}/{Capacite}");
        }
        // L'horloge avance jusqu'à un peu avant leur prochaine livraison (10 minutes de jeu).
        public void EssaiHeureDesHill()
        {
            if (!Temps.Horloge || prochaineHill < 0f || TaPart >= Capacite) return;
            float h = Mathf.Max(Temps.Maintenant, prochaineHill - 10f / 60f);
            Temps.Horloge.Restaurer(Mathf.FloorToInt(h / 24f), h % 24f);
            NegociationCommercant.Noter($"essai : il est {Temps.Horloge.HeureAffichee}, les Hill livrent à {Temps.FormatHeure(prochaineHill % 24f)}");
        }
        public void EssaiJoueur() { Stocker(Origine.Joueur, 2); NegociationCommercant.Noter("essai : 2 caisses de ta viande dans sa réserve"); }
        public void EssaiClient() { if (Stock > 0) UnClient(); }
    }
}
