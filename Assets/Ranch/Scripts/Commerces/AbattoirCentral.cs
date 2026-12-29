using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Ranch
{
    // LE GRAND ABATTOIR, seul point de livraison des bêtes (2026-12-21, Benjamin : « pour négocier on va voir les commerçants, et le point de
    // livraison se fait à l'abattoir, ensuite l'abattoir livre aux commerçants » ; Docs/Abattoir.md ; à l'essai, Sam d'abord) :
    //  1. les bêtes promises à un de ses clients sont dans SON enclos (NegociationCommercant.Enclos) ; le compte y est, plus rien n'arrive : son
    //     employé referme la barrière et les fait entrer dans l'abattoir (ArriereBoutique) ; la vente est « reçue » : le joueur va se faire payer par
    //     le commerçant (l'abattoir ne paye jamais). Pareil pour la bête du problème de Sam et pour celles des Hill ;
    //  2. ses deux livreurs prennent les caisses dans la chambre froide, les chargent dans le camion, traversent la ville, les posent devant chez le
    //     commerçant et reviennent ; une livraison à la fois, les autres attendent leur tour ;
    //     (2026-12-21) À partir de `caissesTranspalette` caisses : la palette sur le transpalette, le hayon du camion ; ils la posent devant sa porte et
    //     repartent aussitôt ; il la rentre avec SON transpalette. À la livraison d'après, l'aide reprend les palettes vides ;
    //  3. le commerçant ramasse ses caisses, les range dans sa réserve, puis remplit sa vitrine (VitrineBoucherie.Recevoir).
    // Un commerçant qui n'est pas dans `clients` garde son propre enclos. PAS SAUVÉ (prototype, comme la négociation).
    // (2026-12-29) Dans la carte principale, aucun client : l'abattoir paye lui-même (AbattoirDirect.cs).
    public partial class AbattoirCentral : MonoBehaviour
    {
        [System.Serializable]
        public class Client
        {
            public NegociationCommercant commercant;
            [Tooltip("Le chemin du camion jusque chez lui (le dernier point : où il se gare), et pour revenir se garer à l'abattoir.")]
            public Transform[] aller = new Transform[0], retour = new Transform[0];
            [Tooltip("Où les livreurs posent ses caisses, devant sa porte (l'avant : le côté des livreurs).")]
            public PileCaisses depose;
            [Tooltip("Où ils posent la palette, devant sa porte (son milieu ; l'avant : vers la boutique), et où il sort ses palettes vides (l'avant : le côté des gens).")]
            public Transform placePalette, placeVides;
            [System.NonSerialized] public Palette dehors;   // la dernière posée
            // Il ne l'a pas encore rentrée : pas de place pour une autre.
            public bool PaletteDehors => dehors && placePalette && (dehors.transform.position - placePalette.position).sqrMagnitude < 0.5f;
        }

        [SerializeField] EnclosVente enclos;
        [Tooltip("Le bâtiment (ses murs) : les bêtes entrent par l'arrière.")]
        [SerializeField] Transform batiment;
        [Tooltip("L'employé de la barrière.")]
        [SerializeField] Transform receptionniste;
        [Tooltip("Le chauffeur, puis l'aide.")]
        [SerializeField] Transform[] livreurs = new Transform[0];
        [SerializeField] CamionViande camion;
        [Tooltip("Les caisses prêtes à partir, dans la chambre froide (l'avant : le côté des livreurs).")]
        [SerializeField] PileCaisses chambreFroide;
        [SerializeField] Client[] clients = new Client[0];

        [Header("Le transpalette")]
        [SerializeField] Transpalette transpalette;
        [Tooltip("Le prefab de la palette : une neuve à chaque tournée.")]
        [SerializeField] Palette modelePalette;
        [Tooltip("Ses points, au sol : [0] où se tient celui qui le prend (rangé), puis la sortie jusqu'à la cour.")]
        [SerializeField] Transform[] sortieTranspalette = new Transform[0];
        [Tooltip("Le retour, de la cour jusque dans la chambre froide (il finit à reculons, à sa place).")]
        [SerializeField] Transform[] retourTranspalette = new Transform[0];
        [Tooltip("À partir de tant de caisses, le transpalette ; en dessous, à la main.")]
        [SerializeField, Min(1)] int caissesTranspalette = 3;

        [Header("Réglages")]
        [Tooltip("Une caisse de viande pour tant de bêtes livrées (une au moins).")]
        [SerializeField, Min(1)] int betesParCaisse = VitrineBoucherie.BetesParCaisse;
        [SerializeField, Range(1, 18)] int caissesMax = 12;
        [Tooltip("Les secondes entre la dernière bête rentrée et les caisses prêtes.")]
        [SerializeField, Min(0f)] float secondesDecoupe = 4f;
        [Tooltip("L'allure du camion en ville (m/s).")]
        [SerializeField, Min(2f)] float vitesseCamion = 8f;

        class Lot
        {
            public Client client;
            public VitrineBoucherie.Origine qui;
            public int betes;
            public bool echantillon;   // la première bête de Sam : il la goûte
            public bool direct;        // l'essai : le camion est déjà garé chez lui, chargé
        }

        static readonly List<AbattoirCentral> tous = new List<AbattoirCentral>();
        void OnEnable() => tous.Add(this);
        void OnDisable() => tous.Remove(this);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() => tous.Clear();

        // L'abattoir qui reçoit les bêtes pour ce commerçant (null : il les reçoit chez lui).
        public static AbattoirCentral Pour(NegociationCommercant c)
        {
            foreach (var a in tous) if (a && a.ClientDe(c) != null) return a;
            return null;
        }

        Client ClientDe(NegociationCommercant c)
        {
            foreach (var k in clients) if (k.commercant && k.commercant == c) return k;
            return null;
        }

        public EnclosVente Enclos => enclos;
        public Transform Suivi => livre && camion ? camion.transform : null;   // ce que la caméra de l'essai regarde
        public string EtapeReception => arriere && arriere.Etape.Length > 0 ? "l'employé " + arriere.Etape : recoit ? "l'employé reçoit les bêtes" : "l'employé attend à la barrière";
        public string EtapeCamion { get; private set; } = "garé à l'abattoir";
        public int LotsEnAttente => lots.Count;

        readonly List<Lot> lots = new List<Lot>();
        readonly List<(List<Bovin> betes, Client client)> desHill = new List<(List<Bovin>, Client)>();
        ArriereBoutique arriere;
        QuaiLivraison quai;
        // Où attendent les refusées qui barrent le passage (null : pas la place).
        public ParcAttente Parc { get; private set; }
        bool recoit, livre;
        float prochainRegard;
        Vector3 posteReception, faceReception;
        Pose[] postes;

        void Dire(string quoi) => NegociationCommercant.Noter($"ABATTOIR : {quoi}");
        void DireCamion(string quoi) { EtapeCamion = quoi; Dire("camion : " + quoi); }

        void Start()
        {
            quai = enclos ? enclos.GetComponentInChildren<QuaiLivraison>() : null;
            arriere = ArriereBoutique.Creer(batiment, enclos);
            if (!arriere) Debug.LogWarning("Ranch : l'abattoir n'a pas pu créer son entrée des bêtes (murs ou clôture manquants).", this);
            Parc = ParcAttente.Creer(enclos, quai);   // (après le portillon, qui refait la clôture du fond)
            if (!Parc) Debug.LogWarning("Ranch : l'abattoir n'a pas pu créer son parc d'attente.", this);
            if (camion) camion.Moteur.HorsService = "Le camion de l'abattoir";
            if (receptionniste)
            {
                posteReception = receptionniste.position;
                faceReception = CorpsPnj.De(receptionniste).Avant;
                planchette = PlanchettePnj.Donner(receptionniste);
                sonDialogue = Agacement.DialogueDe(receptionniste);
            }
            postes = new Pose[livreurs.Length];
            for (int i = 0; i < livreurs.Length; i++) postes[i] = new Pose(livreurs[i].position, Quaternion.LookRotation(CorpsPnj.De(livreurs[i]).Avant));
        }

        void Update()
        {
            if (Time.time < prochainRegard) return;
            prochainRegard = Time.time + 0.25f;
            if (enclos) TenirLesLots();
            if (sonDialogue) sonDialogue.Occupe = !vaParler && Compte;
            if (enclos && receptionniste) ValiderLesComptes();
            if (!recoit && receptionniste && !FaireLeBilan() && !DialoguePnj.Parle(receptionniste) && !PrendreLesBetes()) RegarderPasser();
            if (!livre && lots.Count > 0)
            {
                var lot = lots[0];
                lots.RemoveAt(0);
                StartCoroutine(Livrer(lot));
            }
        }

        // ───── 1. Les bêtes ─────

        // Un lot est validé (et plus rien n'arrive) : l'employé les fait entrer. Vrai : il y va.
        bool PrendreLesBetes()
        {
            if (!enclos || !receptionniste || enclos.BetesEnRoute) return false;
            if (payees.Count > 0)
            {
                var prochaines = payees[0];
                payees.RemoveAt(0);
                StartCoroutine(RentrerDirect(prochaines));
                return true;
            }
            if (desHill.Count > 0)
            {
                var (betes, client) = desHill[0];
                desHill.RemoveAt(0);
                StartCoroutine(Recevoir(betes, new Lot { client = client, qui = VitrineBoucherie.Origine.Hill, betes = betes.Count }));
                return true;
            }
            if (aRentrer.Count == 0) return false;
            var (prises, lot) = aRentrer[0];
            aRentrer.RemoveAt(0);
            StartCoroutine(Recevoir(prises, lot));
            return true;
        }

        // LE COMPTE Y EST : VALIDÉ TOUT DE SUITE (2026-12-23, Benjamin : « j'ai mis toutes les bêtes et il me dit toujours 2 bêtes pour le gérant du supermarché » : le
        // deuxième commerçant attendait que l'employé ait fini de rentrer les bêtes du premier, 45 s). L'employé les fait entrer ensuite, un lot après l'autre.
        // (deux commerçants ont leur compte : le plus pressé d'abord ; chaque bête est déjà à l'un des deux, Bovin.Pour)
        readonly List<(List<Bovin> betes, Lot lot)> aRentrer = new List<(List<Bovin>, Lot)>();
        void ValiderLesComptes()
        {
            foreach (var k in clients.OrderBy(k => k.commercant && k.commercant.ALivrer != null ? k.commercant.ALivrer.echeance : float.MaxValue))
            {
                if (!k.commercant) continue;
                if (k.commercant.Probleme is ProblemeBetesMaigres p && p.PourLAbattoir)
                {
                    Valider(new List<Bovin> { p.RemettreALAbattoir() }, new Lot { client = k, qui = VitrineBoucherie.Origine.Joueur, betes = 1, echantillon = true });
                    continue;
                }
                if (!k.commercant.PourLAbattoir) continue;
                var vendues = k.commercant.RemettreALAbattoir();
                if (vendues != null) Valider(vendues, new Lot { client = k, qui = VitrineBoucherie.Origine.Joueur, betes = vendues.Count });
            }
        }

        void Valider(List<Bovin> betes, Lot lot)
        {
            Dire($"compte validé pour {lot.client.commercant.Nom} : {betes.Count} bête(s)");
            // Vendues tout de suite, pour ne pas compter chez un deuxième commerçant : elles attendent leur tour dans l'enclos ; sans arrière-boutique, elles partent.
            foreach (var b in betes)
            {
                if (!b) continue;
                if (arriere) b.VendreA(arriere);
                else Destroy(b.gameObject);
            }
            aRentrer.Add((betes, lot));
        }

        // Les bêtes que les Hill viennent de livrer pour ce commerçant (LivraisonHill) ; faux : il n'est pas client.
        public bool RecevoirDesHill(List<Bovin> betes, NegociationCommercant pour)
        {
            var client = ClientDe(pour);
            if (client == null) return false;
            desHill.Add((betes, client));
            return true;
        }

        IEnumerator Recevoir(List<Bovin> betes, Lot lot)
        {
            recoit = true;
            Dire($"{betes.Count} bête(s) {(lot.qui == VitrineBoucherie.Origine.Hill ? "des Hill" : "du joueur")} pour {lot.client.commercant.Nom} : l'employé referme et les fait entrer");
            if (quai) quai.Refermer();
            if (arriere)
            {
                foreach (var b in betes) if (b) b.VendreA(arriere);
                StartCoroutine(Decouper(lot, true));
                yield return arriere.Emmener(receptionniste, "l'employé de l'abattoir", betes);
            }
            else
            {
                foreach (var b in betes) if (b) Destroy(b.gameObject);
                StartCoroutine(Decouper(lot, false));
            }
            yield return MainPnj.Aller(receptionniste, faceReception, posteReception);
            recoit = false;
        }

        // Dès que la dernière bête est dedans, sans attendre que l'employé ait refermé (2026-12-21 : trop d'attente avant le camion).
        IEnumerator Decouper(Lot lot, bool parLArriere)
        {
            yield return null;   // (Emmener a commencé)
            while (parLArriere && !arriere.ToutesRentrees) yield return new WaitForSeconds(0.2f);
            yield return new WaitForSeconds(secondesDecoupe);
            lots.Add(lot);
        }

        // Il se tourne vers la prochaine bête à compter, sinon vers celle qui passe, sinon vers la remorque qui arrive ; ses yeux la suivent, pas le joueur.
        RegardConversation regard;
        void RegarderPasser()
        {
            var corps = receptionniste ? CorpsPnj.De(receptionniste) : null;
            if (!corps || DialoguePnj.Parle(receptionniste)) return;
            Transform bete = null;
            Vector3? quoi = null;
            float pres = float.MaxValue;
            foreach (var b in Bovin.Toutes)
            {
                if (!b || !(b.VaDansEnclos == enclos || (b.DansLeCheminDuVan && quai && quai.Remorque && b.transform.IsChildOf(quai.Remorque.transform)))) continue;
                float d = (b.transform.position - receptionniste.position).sqrMagnitude;
                if (comptees.Contains(b)) d += 10000f;   // (déjà rayée : la suivante d'abord)
                if (d < pres) { pres = d; quoi = b.transform.position; bete = b.transform; }
            }
            if (!regard) regard = receptionniste.GetComponentInChildren<RegardConversation>();
            // (entre deux bêtes, tant que la remorque se vide : il garde les yeux sur elle)
            if (!bete && quai && quai.Remorque && quai.Remorque.EnDescente) bete = quai.Remorque.transform;
            if (regard && bete) regard.Fixer(bete, Vector3.up, 0.6f);
            if (!corps.Arrive) return;
            if (!quoi.HasValue && quai && quai.EnApproche) quoi = quai.EnApproche.PointArriere;
            Vector3 vers = quoi.HasValue ? Vector3.ProjectOnPlane(quoi.Value - receptionniste.position, Vector3.up) : faceReception;
            if (vers.sqrMagnitude > 0.25f && Vector3.Angle(corps.Avant, vers) > 25f) corps.FaireFace(vers);
        }

        // ───── 2. Le camion ─────

        IEnumerator Livrer(Lot lot)
        {
            livre = true;
            string chez = lot.client.commercant.Nom;
            int caisses = lot.echantillon ? 1 : CaissesEssai > 0 ? Mathf.Min(CaissesEssai, caissesMax) : Mathf.Clamp(Mathf.CeilToInt(lot.betes / (float)betesParCaisse), 1, caissesMax);
            float debut = Time.time;
            bool palette = transpalette && modelePalette && lot.client.placePalette && lot.client.commercant.Vitrine && lot.client.commercant.Vitrine.AUnTranspalette && sortieTranspalette.Length > 0 && caisses >= caissesTranspalette;
            if (palette && lot.client.PaletteDehors) DireCamion($"attend que {chez} rentre sa dernière palette");
            while (palette && lot.client.PaletteDehors) yield return new WaitForSeconds(0.5f);
            if (palette) transpalette.Equiper(Instantiate(modelePalette));   // (dans la chambre froide, porte de service : on ne la voit pas apparaître)
            var pile = palette ? transpalette.Palette.Pile : lot.direct ? camion.Pile : chambreFroide;
            pile.Vider();
            for (int i = 0; i < caisses; i++) pile.Poser(lot.qui);
            if (lot.direct)
            {
                DejaSurPlace(lot.client, palette);
                yield return new WaitForSeconds(1f);
            }
            else
            {
                DireCamion($"on charge {caisses} caisse(s) pour {chez}{(palette ? ", au transpalette" : "")}");
                camion.Ouvert = true;
                aPorter = caisses;
                if (palette) yield return ATous(i => i == 0 ? ChargerPalette() : Attendre(i));
                else yield return ATous(Charger);
                camion.Ouvert = false;
                yield return ATous(Monter);
                DireCamion($"en route vers {chez}");
                yield return Rouler(lot.client.aller);
            }
            Descendre();
            DireCamion($"garé devant chez {chez}, on décharge");
            camion.Ouvert = true;
            var arrivage = new VitrineBoucherie.Arrivage { pile = lot.client.depose, qui = lot.qui, echantillon = lot.echantillon, placePalette = lot.client.placePalette, placeVides = lot.client.placeVides };
            var vitrine = lot.client.commercant.Vitrine;
            if (vitrine) vitrine.Recevoir(arrivage);
            aPorter = camion.Pile.Nombre;
            if (palette) yield return ATous(i => i == 0 ? PoserPalette(arrivage, lot.client) : ReprendreVides(i, vitrine, lot.client.placeVides));
            else yield return ATous(i => Decharger(i, lot.client.depose));
            arrivage.complet = true;
            camion.Ouvert = false;
            yield return ATous(Monter);
            DireCamion("il rentre à l'abattoir");
            yield return Rouler(lot.client.retour);
            Descendre();
            if (palette)
            {
                DireCamion("on range le transpalette");
                camion.Ouvert = true;
                yield return ATous(i => i == 0 ? RangerTranspalette() : MainPnj.Aller(livreurs[i], postes[i].forward, postes[i].position));
                camion.Ouvert = false;
                if (vides) Destroy(vides);
            }
            yield return ATous(i => MainPnj.Aller(livreurs[i], postes[i].forward, postes[i].position));
            DireCamion("garé à l'abattoir");
            Dire($"tournée finie en {Time.time - debut:0} s");
            livre = false;
        }

        int aPorter;   // les caisses que personne n'est encore allé chercher

        IEnumerator Charger(int i)
        {
            yield return new WaitForSeconds(2f * i);   // (l'un derrière l'autre)
            var froid = chambreFroide.transform;
            while (aPorter > 0)
            {
                aPorter--;
                yield return MainPnj.Aller(livreurs[i], -froid.forward, froid.TransformPoint(new Vector3(i == 0 ? -0.5f : 0.5f, 0f, 0.95f)));
                if (!chambreFroide.Prendre(out var qui)) break;
                var tenue = chambreFroide.Tenir(livreurs[i], qui);
                yield return new WaitForSeconds(0.4f);
                yield return MainPnj.Aller(livreurs[i], camion.transform.forward, camion.Arriere(i));
                yield return new WaitForSeconds(0.3f);
                MainPnj.Lacher(ref tenue);
                camion.Pile.Poser(qui);
            }
        }

        IEnumerator Decharger(int i, PileCaisses depose)
        {
            var sol = depose.transform;
            while (aPorter > 0)
            {
                aPorter--;
                yield return MainPnj.Aller(livreurs[i], camion.transform.forward, camion.Arriere(i));
                if (!camion.Pile.Prendre(out var qui)) break;
                var tenue = camion.Pile.Tenir(livreurs[i], qui);
                yield return new WaitForSeconds(0.4f);
                yield return MainPnj.Aller(livreurs[i], -sol.forward, sol.TransformPoint(new Vector3(i == 0 ? 0.3f : -0.5f, 0f, 0.8f)));
                yield return new WaitForSeconds(0.3f);
                MainPnj.Lacher(ref tenue);
                depose.Poser(qui);
            }
        }

        // ───── Le transpalette (le chauffeur ; l'aide attend à côté du camion) ─────

        IEnumerator Attendre(int i) => MainPnj.Aller(livreurs[i], -camion.transform.right, camion.Cote(i));

        IEnumerator Hayon(bool sorti)
        {
            camion.HayonSorti = sorti;
            while (sorti && !camion.HayonPret) yield return null;
        }

        IEnumerator RentrerHayon()
        {
            yield return new WaitForSeconds(1.5f);
            camion.HayonSorti = false;
        }

        static Vector3[] Points(Transform[] liste, int depuis, params Vector3[] ensuite)
        {
            var points = new List<Vector3>();
            for (int i = depuis; i < liste.Length; i++) if (liste[i]) points.Add(liste[i].position);
            points.AddRange(ensuite);
            return points.ToArray();
        }

        IEnumerator PrendreTranspalette(Transform pnj)
        {
            // (par le côté : il ne marche pas à travers)
            yield return MainPnj.Aller(pnj, transpalette.transform.forward, transpalette.ACote(pnj.position, -Transpalette.Recul), transpalette.Derriere);
            transpalette.Prendre(pnj);
            yield return new WaitForSeconds(0.3f);
        }

        IEnumerator Embarquer(Transform pnj)
        {
            yield return Hayon(true);
            yield return MainPnj.Aller(pnj, camion.transform.forward, camion.SurHayon);
            yield return camion.Embarquer(CorpsPnj.De(pnj), transpalette);
            StartCoroutine(RentrerHayon());   // (il va tout de suite à sa portière)
        }

        IEnumerator Debarquer(Transform pnj)
        {
            yield return Hayon(true);
            yield return MainPnj.Aller(pnj, camion.transform.forward, camion.SurHayon);
            yield return camion.Debarquer(CorpsPnj.De(pnj), transpalette);
            yield return MainPnj.Reculer(pnj, camion.DerriereHayon, camion.transform.forward);
            yield return Hayon(false);
        }

        IEnumerator ChargerPalette()
        {
            var lui = livreurs[0];
            yield return PrendreTranspalette(lui);
            yield return MainPnj.Aller(lui, camion.transform.forward, Points(sortieTranspalette, 1, camion.DerriereHayon));
            yield return Embarquer(lui);
        }

        // Devant chez le commerçant (2026-12-21, Benjamin : « une fois qu'ils ont déposé, ils le récupèrent et ils partent ») : il pose la palette dans
        // l'axe de sa porte, sort ses fourches à reculons et remonte son transpalette vide. Il n'attend personne.
        bool chauffeurFini;

        IEnumerator PoserPalette(VitrineBoucherie.Arrivage a, Client client)
        {
            chauffeurFini = false;
            var lui = livreurs[0];
            Vector3 sens = a.placePalette.forward, place = a.placePalette.position - sens * Transpalette.Bras;
            Vector3 virage = place - camion.transform.forward * 6f;   // (il passe derrière le camion)
            yield return Debarquer(lui);
            yield return MainPnj.Aller(lui, sens, virage, place);
            yield return new WaitForSeconds(0.2f);
            var palette = transpalette.Palette;
            yield return transpalette.Deposer();
            yield return MainPnj.Reculer(lui, place - sens * 1.35f, sens);
            a.palette = client.dehors = palette;
            Dire("palette posée devant chez le commerçant, ils repartent");
            yield return MainPnj.Aller(lui, camion.transform.forward, virage, camion.DerriereHayon);
            yield return Embarquer(lui);
            chauffeurFini = true;
        }

        // L'aide : les palettes vides de la dernière fois, à ranger dans le camion une fois le hayon libre.
        GameObject vides;

        IEnumerator ReprendreVides(int i, VitrineBoucherie vitrine, Transform place)
        {
            if (place && vitrine && vitrine.PalettesVides > 0)
            {
                Vector3 devant = place.position + place.forward * 1f;
                yield return MainPnj.Aller(livreurs[i], -place.forward, devant);
                vides = vitrine.PrendreVides();
                DeuxMainsPnj.Porter(livreurs[i], vides, new Vector3(Palette.Largeur, Palette.Longueur, Palette.Epaisseur));
                yield return new WaitForSeconds(0.3f);
            }
            yield return Attendre(i);
            while (!chauffeurFini) yield return new WaitForSeconds(0.1f);
            if (!vides) yield break;
            yield return MainPnj.Aller(livreurs[i], camion.transform.forward, camion.Arriere(i));
            camion.RangerVides(vides);
            DeuxMainsPnj.Poignee(livreurs[i], null, null);
            yield return new WaitForSeconds(0.3f);
        }

        IEnumerator RangerTranspalette()
        {
            var lui = livreurs[0];
            yield return Debarquer(lui);
            if (retourTranspalette.Length > 0) yield return MainPnj.Aller(lui, sortieTranspalette[0].forward, Points(retourTranspalette, 0));
            yield return MainPnj.Reculer(lui, sortieTranspalette[0].position, sortieTranspalette[0].forward);
            yield return null;
            transpalette.Lacher(null);
        }

        IEnumerator Monter(int i)
        {
            yield return MainPnj.Aller(livreurs[i], camion.transform.forward, camion.Portiere(i));
            camion.Asseoir(CorpsPnj.De(livreurs[i]), i);
            yield return new WaitForSeconds(0.5f);
        }

        void Descendre()
        {
            for (int i = 0; i < livreurs.Length; i++) camion.SeLever(CorpsPnj.De(livreurs[i]), i);
        }

        IEnumerator Rouler(Transform[] chemin)
        {
            var moteur = camion.Moteur;
            var pilote = PiloteTrajet.De(moteur);
            pilote.Noter = Dire;
            var points = new List<Vector3>();
            foreach (var t in chemin) if (t) points.Add(t.position);
            if (points.Count == 0) yield break;
            Vector3 fin = points[points.Count - 1];
            pilote.Manoeuvre = pilote.Habile = true;   // (il contourne ce qui le gêne, le joueur garé compris)
            // (2026-12-21) le joueur bloque leur camion : l'aide descend le lui dire (Agacement), puis remonte
            var blocage = EquipageBloque.Sur(moteur);
            int aide = livreurs.Length - 1;
            blocage.Noter = Dire;
            blocage.Arrete = () => pilote.Coince;
            blocage.Descendre = () => { camion.SeLever(CorpsPnj.De(livreurs[aide]), aide); return livreurs[aide]; };
            blocage.Remonter = lui => Vie.De(lui).Mort ? null : Monter(aide);
            pilote.Aller(points, vitesseCamion);
            float debut = Time.time, note = Time.time + 10f, etat = 0f;
            // (dernier recours, au bout de 2 min : remis à sa place, seulement quand le joueur ne voit ni le camion ni la place)
            while (!pilote.Arrive && (Time.time - debut < 120f || HommeDeMain.Vu(moteur.transform.position, 150f) || HommeDeMain.Vu(fin, 150f)))
            {
                if (blocage.EnCours) debut += Time.deltaTime;
                if (Time.time > etat) { etat = Time.time + 2f; Dire($"camion {pilote.Etat}"); }
                if (pilote.Bloque && Time.time > note)
                {
                    note = Time.time + 10f;
                    Dire($"camion arrêté : « {pilote.Obstacle} » à {pilote.DistanceObstacle:0.0} m devant");
                }
                yield return null;
            }
            float reste = Vector3.ProjectOnPlane(moteur.transform.position - fin, Vector3.up).magnitude;
            bool perdu = !pilote.Arrive;
            if (perdu) Dire($"LE CAMION N'EST PAS ARRIVÉ (encore {reste:0} m) : remis à sa place, hors de vue");
            for (float limite = Time.time + 5f; Mathf.Abs(moteur.Vitesse) > 0.1f && Time.time < limite;) yield return null;
            blocage.Arrete = null;
            while (blocage.EnCours) yield return null;
            moteur.Pilote = null;
            moteur.Arreter();
            if (perdu && points.Count > 1) PlacerCamion(points[points.Count - 2], fin);
            Dire($"trajet en {Time.time - debut:0} s, garé à {reste:0.0} m de sa place");
        }

        // Tous les livreurs à la fois ; fini quand le dernier a fini.
        IEnumerator ATous(System.Func<int, IEnumerator> quoi)
        {
            int reste = livreurs.Length;
            IEnumerator Un(int i)
            {
                yield return quoi(i);
                reste--;
            }
            for (int i = 0; i < livreurs.Length; i++) StartCoroutine(Un(i));
            while (reste > 0) yield return null;
        }

        // L'essai (fenêtre « Livrer à l'abattoir ») : tant de caisses à chaque tournée ; 0 : le vrai compte.
        public static int CaissesEssai { get; set; }

        // ───── L'essai : des caisses prêtes tout de suite, sans les bêtes ─────
        public void EssaiCamion(NegociationCommercant pour, int betes, bool hill, bool direct = false)
        {
            var client = ClientDe(pour);
            if (client != null) lots.Add(new Lot { client = client, qui = hill ? VitrineBoucherie.Origine.Hill : VitrineBoucherie.Origine.Joueur, betes = betes, direct = direct });
        }

        public bool EnTournee => livre;

        // Le camion garé devant chez lui, les deux hommes assis dedans, le transpalette (ou les caisses) à l'arrière.
        void DejaSurPlace(Client client, bool palette)
        {
            PlacerCamion(client.aller[client.aller.Length - 2].position, client.aller[client.aller.Length - 1].position);
            camion.Moteur.Arreter();
            for (int i = 0; i < livreurs.Length; i++) camion.Asseoir(CorpsPnj.De(livreurs[i]), i);
            if (palette) camion.PoserDedans(transpalette);
            Physics.SyncTransforms();
        }

        void PlacerCamion(Vector3 avant, Vector3 fin)
        {
            var t = camion.transform;
            fin.y = t.position.y;
            var corps = camion.GetComponent<CharacterController>();
            if (corps) corps.enabled = false;
            t.SetPositionAndRotation(fin, Quaternion.LookRotation(Vector3.ProjectOnPlane(fin - avant, Vector3.up)));
            if (corps) corps.enabled = true;
        }

        // Le trajet du camion dans la vue Scene : vert à l'aller, bleu au retour.
        void OnDrawGizmosSelected()
        {
            foreach (var k in clients)
            {
                Tracer(k.aller, Color.green);
                Tracer(k.retour, Color.cyan);
            }
        }

        static void Tracer(Transform[] points, Color couleur)
        {
            Gizmos.color = couleur;
            for (int i = 1; i < points.Length; i++)
                if (points[i - 1] && points[i]) Gizmos.DrawLine(points[i - 1].position + Vector3.up * 0.3f, points[i].position + Vector3.up * 0.3f);
        }
    }
}
