using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // LE RANCH DANS LA FORÊT (essai du 2026-12-29, Docs/RanchForet.md ; Benjamin : « au départ, notre ranch, il est avec plein d'arbres […] plus on enlève d'arbres, plus on a
    // d'espace »). Une seule propriété, découpée en morceaux (MorceauForet). Les hommes coupent, le joueur ramène les troncs au tas (TasDeBois), le bois paie les
    // constructions (Chantier), un lit libre fait venir un homme, et tous mangent les œufs du ranch (GardeManger) : sans repas, pas de travail.
    // Seulement dans la scène d'essai : partout ailleurs `Actuelle` est null et rien ne change (salariés payés, PC comme avant).
    // Pas sauvegardé tant que l'essai n'est pas validé.
    [DefaultExecutionOrder(-20)]
    public class ForetRanch : MonoBehaviour
    {
        public static ForetRanch Actuelle { get; private set; }

        [SerializeField] ReglagesForet reglages;
        [SerializeField] ZoneRanch zone;
        [SerializeField] TasDeBois tas;
        [SerializeField] GardeManger gardeManger;
        [Tooltip("D'où arrive un nouvel homme (provisoire : le bord de la scène).")]
        [SerializeField] Transform arrivee;
        [Tooltip("Où les hommes attendent quand ils n'ont pas de travail (côte à côte, tournés vers +Z).")]
        [SerializeField] Transform attente;
        [Tooltip("Le modèle des hommes, éteint dans la scène.")]
        [SerializeField] Employe modeleHomme;
        [SerializeField] string[] noms = { "Earl", "Dale", "Ray", "Hank", "Walt", "Cole", "Buck", "Jesse", "Travis", "Wade", "Clay", "Roy" };
        [SerializeField] TroncRanch modeleTronc;
        [SerializeField] GameObject modeleHache, modeleMarteau, modeleFaux;

        MorceauForet[] morceaux = Array.Empty<MorceauForet>();
        readonly List<Employe> hommes = new List<Employe>();
        float arriveeDans = -1f;

        public ReglagesForet Reglages => reglages;
        public ZoneRanch Zone => zone;
        public TasDeBois Tas => tas;
        public GardeManger GardeManger => gardeManger;
        public IReadOnlyList<MorceauForet> Morceaux => morceaux;
        public IReadOnlyList<Employe> Hommes => hommes;
        public GameObject ModeleOutil(GenreOutil g) => g == GenreOutil.Hache ? modeleHache : g == GenreOutil.Faux && modeleFaux ? modeleFaux : modeleMarteau;

        // Ce qui arrive (le journal de l'essai).
        public static event Action<string> Evenement;
        public void Noter(string quoi) => Evenement?.Invoke(quoi);

        void Awake()
        {
            Actuelle = this;
            morceaux = GetComponentsInChildren<MorceauForet>(true);
            if (modeleHomme) modeleHomme.gameObject.SetActive(false);
        }

        void OnDestroy() { if (Actuelle == this) Actuelle = null; }

        // ───── La place ─────

        public MorceauForet MorceauA(Vector2 point)
        {
            foreach (var m in morceaux) if (m.Contient(point)) return m;
            return null;
        }

        // Le morceau encore en forêt sous ce point (null : ouvert, ou hors du ranch).
        public MorceauForet MorceauFermeA(Vector3 sol)
        {
            var m = MorceauA(new Vector2(sol.x, sol.z));
            return m && !m.Ouvert ? m : null;
        }

        // Tout ce rectangle est-il là où la forêt est ouverte ?
        public bool Libre(EmpriseOrientee r)
        {
            foreach (var m in morceaux) if (!m.Ouvert && m.Emprise.Chevauche(r, 0.1f)) return false;
            return true;
        }

        public int MorceauxOuverts
        {
            get
            {
                int n = 0;
                foreach (var m in morceaux) if (m.Ouvert) n++;
                return n;
            }
        }

        public void MorceauOuvert(MorceauForet m) => Noter($"OUVERT : {m.Nom} ({MorceauxOuverts} morceaux sur {morceaux.Length})");

        // Un tronc au sol, là où l'arbre est tombé.
        public TroncRanch NouveauTronc(Vector3 pied, Vector3 sens)
        {
            var place = pied + sens * (modeleTronc.Longueur * 0.5f + 0.3f);
            place.y = TerrainJeu.Sol(place, zone.transform.position.y) + modeleTronc.Rayon;
            var t = Instantiate(modeleTronc, place, Quaternion.LookRotation(sens));
            t.name = "Tronc";
            return t;
        }

        // Pour les essais : la place voulue ; prise (il y a déjà construit), la plus proche qui est libre, la façade vers l'entrée.
        public bool PlaceLibre(ConstructionRanch c, Vector3 voulue, out Vector3 place, out Quaternion rotation)
        {
            float angle = c.demiTour ? 0f : 180f;
            rotation = Quaternion.Euler(0f, angle, 0f);
            Deplacable.EmpriseDe(c.modele, out var centre, out var taille);
            if (c.modele.TryGetComponent<Deplacable>(out var sienne)) { centre = sienne.CentreEmprise; taille = sienne.Emprise; }
            var enclos = c.modele.GetComponent<PaturageCloture>();
            place = voulue;
            float mieux = float.MaxValue;
            for (int x = -13; x <= 13; x++)
                for (int z = -13; z <= 13; z++)
                {
                    var p = new Vector3(voulue.x + x * 2f, voulue.y, voulue.z + z * 2f);
                    float d = (p - voulue).sqrMagnitude;
                    if (d >= mieux || !Tient(Deplacable.EmpriseDe(p, angle, centre, taille)) || (enclos && !Tient(enclos.PassageA(p, angle)))) continue;
                    mieux = d;
                    place = p;
                }
            return mieux < float.MaxValue;
        }

        bool Tient(EmpriseOrientee r)
        {
            if (!Libre(r)) return false;
            for (int i = 0; i < 4; i++) { var coin = r.Coin(i); if (!zone.Contient(new Vector3(coin.x, zone.transform.position.y, coin.y))) return false; }
            foreach (var autre in Deplacable.Tous)
                if (autre.EmpriseActuelle.Chevauche(r, 0.2f) || (autre.TryGetComponent<PaturageCloture>(out var voisin) && voisin.Passage.Chevauche(r, 0.2f))) return false;
            return true;
        }

        // ───── Construire ─────

        public int Troncs => tas.Troncs;
        public bool Assez(ConstructionRanch c) => tas.Troncs >= c.troncs && Argent.Solde >= c.prix;

        public Chantier Commencer(ConstructionRanch c, Vector3 position, Quaternion rotation, bool payer = true)
        {
            if (payer && (!Assez(c) || !tas.Retirer(c.troncs) || !Argent.Depenser(c.prix))) return null;
            Deplacable.EmpriseDe(c.modele, out var centre, out var taille);
            if (c.modele.TryGetComponent<Deplacable>(out var sienne)) { centre = sienne.CentreEmprise; taille = sienne.Emprise; }
            var chantier = Chantier.Creer(c, position, rotation, centre, taille);
            // les troncs restés là où on bâtit vont au tas
            foreach (var t in new List<TroncRanch>(TroncRanch.Tous))
                if (!t.Tenu && chantier.Emprise.Contient(new Vector2(t.transform.position.x, t.transform.position.z))) tas.Recevoir(t);
            Noter($"chantier posé : {c.titre} (−{(payer ? c.troncs : 0)} troncs, reste {tas.Troncs} ; −{(payer ? c.prix : 0)} $, reste {Argent.Solde} $)");
            if (c.coups <= 1) chantier.Avancer(1, true);   // (un champ : rien à monter)
            return chantier;
        }

        // Le dernier coup est donné : le vrai bâtiment prend la place du chantier.
        public void Terminer(Chantier chantier)
        {
            var c = chantier.Construction;
            var t = chantier.transform;
            chantier.gameObject.SetActive(false);
            var o = Instantiate(c.modele, t.position, t.rotation);
            o.name = NomLibre(c.titre);
            if (!o.GetComponent<Deplacable>())
            {
                Deplacable.EmpriseDe(c.modele, out var centre, out var taille);
                o.AddComponent<Deplacable>().Configurer(c.nom, centre, taille, c.image, c.description);
            }
            if (c.lits > 0) o.AddComponent<LogementRanch>().Lits = c.lits;
            var paturage = o.GetComponent<Paturage>();
            if (paturage)
            {
                o.name = PosteDeGestion.NomDeTerrainLibre();
                paturage.MarquerAchete();
                if (o.TryGetComponent<PaturageCloture>(out var cloture)) cloture.Garnir(true);
                if (EssaiNegociation.Instance) EssaiNegociation.Instance.PremierPaturage(paturage);
            }
            var poulailler = o.GetComponent<Poulailler>();
            if (poulailler)
            {
                poulailler.MarquerAchete(1);
                for (int i = 0; i < c.poules && !poulailler.Plein && poulailler.ModelePoule; i++)
                {
                    var poule = Instantiate(poulailler.ModelePoule, poulailler.PointAleatoire(), Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f));
                    poulailler.Accueillir(poule);
                }
            }
            Noter($"FINI : {c.titre} ({Lits} lits, {hommes.Count} hommes)");
            Destroy(chantier.gameObject);
        }

        static string NomLibre(string nom)
        {
            int n = 1;
            while (GameObject.Find($"{nom} {n}")) n++;
            return $"{nom} {n}";
        }

        // ───── Les hommes : un lit libre en fait venir un ─────

        public int Lits
        {
            get
            {
                int n = reglages.litsDeDepart;
                foreach (var l in LogementRanch.Tous) n += l.Lits;
                return n;
            }
        }

        public int OeufsParJour => hommes.Count * reglages.oeufsParRepas;
        // De la place pour un homme de plus (« Le ranch qui grandit » : sans lit, il n'est pas embauché).
        public bool LitLibre => !reglages.hommesRecrutes || hommes.Count < Mathf.Min(Lits, reglages.hommesMax);

        // Ses hommes, recrutés en ville : ceux qui travaillent pour lui, dans l'ordre où il les a pris.
        void SuivreLesRecrutes()
        {
            hommes.RemoveAll(e => !e || !e.Recrute);
            foreach (var e in Employe.Tous)
            {
                if (!e || !e.Recrute || e.DuVoisin || e.Mort || hommes.Contains(e)) continue;
                hommes.Add(e);
                if (!e.Terrain) e.Affecter(zone);
                Noter($"{e.Nom} travaille pour John ({hommes.Count} hommes, {Lits} lits)");
            }
        }

        void Update()
        {
            if (reglages.hommesRecrutes) { SuivreLesRecrutes(); return; }
            hommes.RemoveAll(e => !e || !e.Recrute);
            if (hommes.Count >= Mathf.Min(Lits, reglages.hommesMax)) { arriveeDans = -1f; return; }
            if (arriveeDans < 0f) { arriveeDans = reglages.delaiArrivee; return; }
            arriveeDans -= Time.deltaTime;
            if (arriveeDans > 0f) return;
            arriveeDans = -1f;
            var homme = FaireVenir(arrivee.position, arrivee.rotation);
            var mains = Joueur.Actuel ? Joueur.Actuel.GetComponentInChildren<Mains>() : null;
            if (homme && mains && mains.Inventaire) mains.Inventaire.Annoncer($"{homme.Nom} arrive au ranch");
        }

        // Un homme de plus, déjà à lui.
        public Employe FaireVenir(Vector3 ou, Quaternion regard)
        {
            if (!modeleHomme) return null;
            string nom = noms[hommes.Count % noms.Length];
            foreach (var n in noms) if (!hommes.Exists(e => e && e.Nom == n)) { nom = n; break; }
            var homme = Instantiate(modeleHomme, ou, regard);
            homme.name = nom;
            homme.Preparer(nom);
            homme.gameObject.SetActive(true);
            homme.DejaEmbauche(85f);
            homme.Affecter(zone);
            hommes.Add(homme);
            Noter($"{nom} arrive ({hommes.Count} hommes, {Lits} lits)");
            return homme;
        }

        public int Rang(Employe e) => Mathf.Max(0, hommes.IndexOf(e));

        public Vector3 PlaceDAttente(Employe e)
        {
            int rang = Rang(e);
            // rien à manger : il attend devant le garde-manger vide, pas devant la maison (2026-12-29, Benjamin : « j'ai aucun feedback […] quand ils ont faim »)
            if (e.RienAManger)
            {
                var devant = gardeManger.Attente(rang);
                devant.y = e.transform.position.y;
                return devant;
            }
            var p = attente ? attente.TransformPoint(new Vector3((rang % 4 - 1.5f) * 1.1f, 0f, -(rang / 4) * 1.1f)) : zone.transform.position;
            p.y = e.transform.position.y;
            return p;
        }

        // ───── La vue du PC : les morceaux tracés au sol, et la forêt aplatie le temps de poser (elle cache la place libre derrière elle) ─────

        LineRenderer[] traits;
        float aplatie;

        public void MontrerAuPC(bool vue, bool onPose)
        {
            if (vue && traits == null) Tracer();
            if (traits != null) foreach (var t in traits) if (t.enabled != vue) t.enabled = vue;
            float voulue = vue && onPose ? 1f : 0f;
            if (Mathf.Approximately(aplatie, voulue)) return;
            aplatie = vue ? Mathf.MoveTowards(aplatie, voulue, Time.unscaledDeltaTime * 3.5f) : voulue;
            float k = Mathf.SmoothStep(0f, 1f, aplatie);
            foreach (var m in morceaux) foreach (var a in m.Arbres) a.Aplatir(k);
        }

        void Tracer()
        {
            var matiere = new Material(Shader.Find("Sprites/Default")) { color = new Color(1f, 0.95f, 0.8f, 0.55f) };
            traits = new LineRenderer[morceaux.Length];
            for (int i = 0; i < traits.Length; i++)
            {
                var o = new GameObject("Trait du morceau");
                o.transform.SetParent(transform, false);
                var l = traits[i] = o.AddComponent<LineRenderer>();
                l.sharedMaterial = matiere;
                l.useWorldSpace = true;
                l.loop = true;
                l.widthMultiplier = 0.14f;
                l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                l.positionCount = 4;
                for (int c = 0; c < 4; c++)
                {
                    var p = morceaux[i].Emprise.Coin(c);
                    var monde = new Vector3(p.x, zone.transform.position.y, p.y);
                    monde.y = TerrainJeu.Sol(monde, monde.y) + 0.12f;
                    l.SetPosition(c, monde);
                }
            }
        }
    }
}
