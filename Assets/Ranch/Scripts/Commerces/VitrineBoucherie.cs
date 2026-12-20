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
    //  - Ta livraison payée : il va remplir sa vitrine, une caisse à la main, barquette par barquette. TA PART DE LA VITRINE DÉPEND DE SA
    //    FIDÉLITÉ (2026-12-18, Benjamin : « plus on est fidèle et plus on livre ») : il s'en fiche ⅙, il te teste ⅓, client la moitié, fidèle ou
    //    sous contrat TOUT ; le reste, ce sont les Hill. Tes barquettes à gauche, les leurs à droite : on voit la part de chacun.
    //  - La nuit, si sa vitrine est presque vide et que personne ne lui doit de bêtes, les HILL peuvent passer : au matin, elle est pleine de
    //    leur viande, et il n'a besoin de rien tant qu'elle n'est pas redescendue.
    // PAS ENCORE SAUVÉ (prototype, comme la négociation). Les clients au bout de la rue : provisoire (pas encore la ville vivante).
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
        [SerializeField] GameObject[] modelesClients = new GameObject[0];
        [Tooltip("viande : ce qu'on voit par la fenêtre de la barquette ; etiquetteJoueur / etiquetteHill : le carton de chaque marque.")]
        [SerializeField] Material viande, etiquetteJoueur, etiquetteHill, caisse;

        [Header("Ta part de la vitrine")]
        [Tooltip("Ta part de la vitrine quand tu livres, selon sa fidélité : il s'en fiche, il te teste, client, fidèle. Le reste vient des Hill. Sous contrat : tout.")]
        [SerializeField] float[] partParNiveau = { 1f / 6f, 1f / 3f, 0.5f, 1f };

        [Header("Au début")]
        [Min(0)] [SerializeField] int stockDepart = 5;
        [SerializeField] Origine origineDepart = Origine.Hill;

        [Header("Les clients (FICTIF)")]
        [Tooltip("Un client toutes les X secondes réelles quand c'est ta viande...")]
        [Min(2f)] [SerializeField] float secondesEntreClientsJoueur = 40f;
        [Tooltip("... et quand c'est celle des Hill.")]
        [Min(2f)] [SerializeField] float secondesEntreClientsHill = 80f;
        [Tooltip("La boutique est ouverte de X à Y heures (horloge du jeu).")]
        [SerializeField] Vector2 ouverture = new Vector2(7f, 20f);
        [Min(1)] [SerializeField] int clientsALaFois = 2;

        [Header("Les Hill (FICTIF)")]
        [Tooltip("Chaque nuit, si la vitrine a au plus ce stock et que personne ne lui doit de bêtes, les Hill peuvent le livrer...")]
        [Min(0)] [SerializeField] int stockPourLesHill = 4;
        [Tooltip("... avec cette chance.")]
        [Range(0f, 1f)] [SerializeField] float chanceHillParNuit = 0.35f;

        static readonly List<VitrineBoucherie> toutes = new List<VitrineBoucherie>();
        static readonly Color Bleu = new Color(0.16f, 0.36f, 0.72f), Rouge = new Color(0.5f, 0.12f, 0.1f);

        public static VitrineBoucherie De(NegociationCommercant c)
        {
            foreach (var v in toutes) if (v && v.commercant == c) return v;
            return null;
        }

        Origine[] contenu = new Origine[0];
        int[] ordre = new int[0];   // les places de gauche à droite (deux par deux) : tes barquettes d'abord, puis celles des Hill
        int Compter(Origine o) { int n = 0; foreach (var c in contenu) if (c == o) n++; return n; }
        public int Stock => contenu.Length - Compter(Origine.Vide);
        public int DuJoueur => Compter(Origine.Joueur);
        public int DesHill => Compter(Origine.Hill);
        public int Capacite => contenu.Length;
        // Son besoin : 0 (pleine), 1 (à moitié), 2 (presque vide).
        public int Urgence => Stock <= Capacite / 3 ? 2 : Stock <= 2 * Capacite / 3 ? 1 : 0;
        // Les Hill l'ont livré et il en a encore : il n'achète rien.
        public bool PleineDesHill => DesHill > Capacite / 2;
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
        int jourVu;
        float prochainClient;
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
            // l'ordre : de gauche à droite le long de l'étal (z), puis de l'avant vers l'arrière (x)
            var idx = new List<int>();
            for (int i = 0; i < contenu.Length; i++) idx.Add(i);
            idx.Sort((a, b) =>
            {
                Vector3 pa = places[valides[a]].localPosition, pb = places[valides[b]].localPosition;
                int z = pa.z.CompareTo(pb.z);
                return z != 0 ? z : pa.x.CompareTo(pb.x);
            });
            ordre = idx.ToArray();
            for (int k = 0; k < Mathf.Min(stockDepart, Capacite); k++) contenu[ordre[k]] = origineDepart;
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
            if (commercant && commercant.Enclos) arriere = ArriereBoutique.Creer(transform.parent, commercant.Enclos);
            jourVu = Temps.JourActuel;
            prochainClient = Time.time + 8f;
        }

        void Update()
        {
            if (Temps.JourActuel != jourVu) { jourVu = Temps.JourActuel; Nuit(); }
            ArriverClients();
        }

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


        // ───── La nuit : les Hill ─────

        void Nuit()
        {
            if (Stock > stockPourLesHill || !commercant || commercant.ALivrer != null || commercant.Contrat != null) return;
            if (Random.value >= chanceHillParNuit) { NegociationCommercant.Noter($"nuit : les Hill ne sont pas passés chez {commercant.Nom} (vitrine {Stock}/{Capacite})"); return; }
            CompleterHill();
            NegociationCommercant.Noter($"NUIT : LES HILL ONT LIVRÉ {commercant.Nom} (vitrine : {DuJoueur} à toi, {DesHill} des Hill)");
        }

        // Les Hill remplissent les places vides (tes barquettes restent).
        void CompleterHill()
        {
            for (int i = 0; i < contenu.Length; i++) if (contenu[i] == Origine.Vide) contenu[i] = Origine.Hill;
            Afficher();
        }

        // ───── Ta livraison : il remplit sa vitrine ─────

        void Livree(NegociationCommercant c)
        {
            if (c != commercant || (range && vendues.Count == 0)) return;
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
            if (vendues.Count > 0)
            {
                range = true;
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
                yield return arriere.Emmener(commercant, betes);
                if (reception) reception.EnConvoi = false;
            }
            yield return Ranger(Origine.Joueur);
        }

        public NegociationCommercant Commercant => commercant;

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

        // ───── La livraison des Hill, en vrai (LivraisonHill) : il emballe leur viande, puis remplit sa vitrine ─────
        public void RangerHill()
        {
            StartCoroutine(Ranger(Origine.Hill));
        }

        // Il remplit sa vitrine : TA viande (ta part selon sa fidélité, le reste des Hill), ou celle des Hill (les places vides seulement).
        // D'abord il EMBALLE, sur la table derrière son comptoir (2026-12-18, Benjamin : « derrière son rayon, ils viennent emballer… et les
        // mettre en rayon ») : les barquettes de la marque s'y posent une à une ; puis il les prend dans sa caisse et va les mettre en rayon.
        IEnumerator Ranger(Origine qui)
        {
            range = true;
            var sam = commercant.transform;
            EtatSam = "va emballer";
            yield return AttendreLibre();
            var corps = CorpsPnj.De(sam);
            int aEmballer = qui == Origine.Joueur ? TaPart : Compter(Origine.Vide);
            if (tableEmballage && placeEmballer && aEmballer > 0)
            {
                NegociationCommercant.Noter($"{commercant.Nom} emballe {aEmballer} barquette(s) {(qui == Origine.Joueur ? "de ta viande" : "des Hill")} derrière son comptoir");
                yield return Aller(corps, placeEmballer.position, placeEmballer.forward);
                EtatSam = "emballe";
                var posees = new List<GameObject>();
                for (int i = 0; i < aEmballer; i++)
                {
                    // 4 de large, 2 de profondeur, puis une 2e couche
                    var p = new GameObject("Emballée").transform;
                    p.SetParent(tableEmballage, false);
                    p.localPosition = new Vector3((i % 4 - 1.5f) * 0.38f, 0.055f + (i / 8) * 0.115f, (i / 4 % 2 - 0.5f) * 0.3f);
                    var (b, carton, vache, logo) = Barquette(p);
                    Colorer(carton, vache, logo, qui);
                    posees.Add(p.gameObject);
                    yield return new WaitForSeconds(0.45f);
                }
                yield return new WaitForSeconds(0.4f);
                foreach (var o in posees) Destroy(o);   // dans sa caisse
            }
            GameObject tenue = MainPnj.Tenir(sam, "Caisse de viande", new Vector3(0.5f, 0.25f, 0.35f), caisse, new Color(0.5f, 0.36f, 0.22f));
            EtatSam = "va mettre en rayon";
            yield return Aller(corps, placeRemplir.position, placeRemplir.forward);
            EtatSam = "met en rayon";
            if (qui == Origine.Hill)
            {
                for (int k = 0; k < ordre.Length; k++)
                {
                    if (contenu[ordre[k]] != Origine.Vide) continue;
                    contenu[ordre[k]] = Origine.Hill;
                    Afficher();
                    yield return new WaitForSeconds(0.25f);
                }
                MainPnj.Lacher(ref tenue);
                NegociationCommercant.Noter($"VITRINE de {commercant.Nom} : les Hill l'ont livré ({DuJoueur} à toi, {DesHill} des Hill)");
                EtatSam = "retourne à son comptoir";
                yield return Aller(corps, posteSam, faceSam);
                EtatSam = "";
                range = false;
                yield break;
            }
            // ta part (selon sa fidélité) à gauche, barquette par barquette ; le reste de l'étal, ce sont les Hill
            int tienne = TaPart;
            for (int i = 0; i < contenu.Length; i++) contenu[i] = Origine.Vide;
            Afficher();
            for (int k = 0; k < Capacite; k++)
            {
                contenu[ordre[k]] = k < tienne ? Origine.Joueur : Origine.Hill;
                Afficher();
                yield return new WaitForSeconds(k < tienne ? 0.3f : 0.15f);
            }
            MainPnj.Lacher(ref tenue);
            NegociationCommercant.Noter($"VITRINE de {commercant.Nom} ({NegociationCommercant.NomsNiveaux[Mathf.Clamp(commercant.Niveau, 0, 3)]}{(commercant.Contrat != null ? ", contrat" : "")}) : {DuJoueur} à toi, {DesHill} des Hill");
            EtatSam = "retourne à son comptoir";
            yield return Aller(corps, posteSam, faceSam);
            EtatSam = "";
            range = false;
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
            if (Time.time < prochainClient || Stock <= 0 || range || !Ouverte || clients.Count >= clientsALaFois || modelesClients.Length == 0 || !departClients) return;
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
            yield return AllerPar(corps, placeClient.forward, porteDehors.position, porteDedans.position, placeClient.position);
            yield return new WaitForSeconds(1.2f);
            GameObject tenu = null;
            if (Stock > 0 && !range)
            {
                // il préfère ta viande (deux fois plus souvent), et prend la barquette au bout de sa marque
                int nj = DuJoueur, nh = DesHill;
                var qui = nh == 0 || (nj > 0 && Random.value < 2f * nj / (2f * nj + nh)) ? Origine.Joueur : Origine.Hill;
                for (int k = ordre.Length - 1; k >= 0; k--) if (contenu[ordre[k]] == qui) { contenu[ordre[k]] = Origine.Vide; break; }
                var couleur = qui == Origine.Hill ? Rouge : Bleu;
                Afficher();
                ClientsServis++;
                // il repart avec une barquette de la marque (le carton de sa couleur)
                tenu = MainPnj.Tenir(client.transform, "Barquette achetée", new Vector3(0.26f, 0.1f, 0.18f), qui == Origine.Hill ? etiquetteHill : etiquetteJoueur, couleur);
                NegociationCommercant.Noter($"un client achète un morceau ({(qui == Origine.Joueur ? "TA viande" : "viande des Hill")}) ; vitrine {Stock}/{Capacite}");
                yield return new WaitForSeconds(0.6f);
                yield return Aller(corps, placeComptoir.position, placeComptoir.forward);
                if (commercant) SigneDeTete.De(commercant.transform)?.Oui();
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
        public void EssaiHill() { CompleterHill(); NegociationCommercant.Noter("essai : les Hill ont livré (comme une nuit)"); }
        public void EssaiJoueur() { if (!range) StartCoroutine(Ranger(Origine.Joueur)); }
        public void EssaiClient() { if (Stock > 0) UnClient(); }
    }
}
