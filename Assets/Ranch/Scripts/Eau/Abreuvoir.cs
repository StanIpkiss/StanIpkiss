using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Les sortes d'abreuvoir, chacune avec son prefab (AbreuvoirSimple, AbreuvoirDouble, AbreuvoirSource).
    // L'ordre compte : il est sauvegardé (0, 1, 2).
    public enum GenreAbreuvoir { Simple, Double, Source }

    // Réservoir d'eau partagé par tout le troupeau : le joueur le remplit,
    // les bêtes le vident. Son niveau monte en douceur et la surface ondule
    // quand on verse ou quand une bête boit, pour qu'on voie l'eau « vivre ».
    public class Abreuvoir : MonoBehaviour
    {
        [SerializeField] ReglagesRanch reglages;

        [Header("Visuels")]
        [Tooltip("Surface de l'eau dans l'auge, monte et descend avec le niveau.")]
        [SerializeField] Transform surfaceEau;
        [SerializeField] float hauteurSurfaceVide = 0.12f;
        [SerializeField] float hauteurSurfacePleine = 0.55f;

        [Header("Places")]
        [Tooltip("Longueur utile de l'auge, pour répartir les bêtes.")]
        [SerializeField] float longueurAuge = 3f;
        [Tooltip("Distance entre l'auge et le centre d'une bête qui boit (côté +Z local).")]
        [SerializeField] float distanceBete = 1.5f;

        [Tooltip("Simple et double : leur bac (ReglagesRanch). Relié à la source : un bac simple, alimenté par sa citerne.")]
        [SerializeField] GenreAbreuvoir genre;

        [Header("Stockage")]
        [Tooltip("Eau que contient le bac.")]
        [SerializeField] float contenance = 130f;
        [Tooltip("Coché : le bac a de l'eau au lancement. Décoché : il est vide.")]
        [SerializeField] bool remplirAuDepart;
        [Tooltip("Rempli au départ : part du bac remplie (1 = plein, 0,5 = à moitié).")]
        [SerializeField, Range(0f, 1f)] float remplissageDepart = 1f;
        [Tooltip("Secondes pour remplir le bac vide (ce qu'on y verse ne va pas plus vite ; pour celui relié à la source, sa citerne le remplit à ce rythme).")]
        [SerializeField] float tempsRemplissage = 4.3f;

        [Header("Abreuvoir siphoïde (poulailler)")]
        [Tooltip("Coché : on verse dans une cuve fermée, qui remplit la coupelle par son tube (on boit dans la coupelle) ; " +
                 "la coupelle reste pleine tant que la cuve a de l'eau. Décoché : un bac ouvert, on voit le niveau baisser.")]
        [SerializeField] bool siphoide;
        [Tooltip("Siphoïde : la part du stock que tient la coupelle (0,1 = 10 %) ; la cuve garde le reste.")]
        [SerializeField, Range(0.01f, 1f)] float partCoupelle = 0.1f;
        [Tooltip("Siphoïde : secondes pour remplir la coupelle vide au débit le plus fort. Le flotteur remonte avec l'eau et " +
                 "laisse passer de moins en moins : en vrai, elle met environ une fois et demie ce temps.")]
        [SerializeField, Min(0.1f)] float secondesRemplissageCoupelle = 10f;
        [Tooltip("Siphoïde : le filet d'eau qui coule du flotteur dans la coupelle (caché quand rien ne coule). Il va " +
                 "jusqu'à la surface de l'eau et s'affine quand le débit baisse.")]
        [SerializeField] Transform filetCoupelle;
        [Tooltip("Siphoïde : les gouttes qui éclaboussent là où le filet touche l'eau (facultatif).")]
        [SerializeField] ParticleSystem gouttesCoupelle;
        [Tooltip("Siphoïde : le glouglou de l'eau qui coule dans la coupelle (facultatif).")]
        [SerializeField] AudioSource sonCoupelle;
        [Tooltip("Volume du glouglou quand l'eau coule.")]
        [SerializeField, Range(0f, 1f)] float volumeCoupelle = 0.25f;

        [Header("Citerne (abreuvoir relié à la source)")]
        [Tooltip("Eau que stocke la citerne.")]
        [SerializeField] float contenanceCiterne = 800f;
        [Tooltip("Secondes pour remplir la citerne vide (voiture citerne, seau).")]
        [SerializeField] float tempsRemplissageCiterne = 26.7f;
        [Tooltip("La jauge de la citerne : étirée en hauteur selon son stock.")]
        [SerializeField] Transform jaugeCiterne;
        [Tooltip("Le raccord où brancher le tuyau de la voiture citerne, son axe Z vers l'intérieur de la cuve " +
            "(vide : sur le flanc de la cuve, à hauteur de main, côté opposé au bac).")]
        [SerializeField] Transform entreeTuyau;

        float hauteurAffichee, vitesseNiveau, agitation;

        // L'eau du bac (celle que boivent les bêtes).
        public float Eau { get; private set; }

        // Là où une bête boit : la boîte de la surface de l'eau (dans l'auge), pas celle de tout le meuble.
        public Bounds ZoneRepas
        {
            get
            {
                var b = new Bounds(surfaceEau ? surfaceEau.position : transform.position, Vector3.zero);
                bool premier = true;
                if (surfaceEau)
                    foreach (var r in surfaceEau.GetComponentsInChildren<Renderer>())
                    {
                        if (premier) { b = r.bounds; premier = false; }
                        else b.Encapsulate(r.bounds);
                    }
                return b;
            }
        }
        public GenreAbreuvoir Genre => genre;
        public bool RelieALaSource => genre == GenreAbreuvoir.Source;
        public float Capacite => contenance;
        public float Niveau => Capacite > 0f ? Eau / Capacite : 0f;
        public bool Siphoide => siphoide;
        // Ce qui reste dedans, montré au survol (siphoïde : cuve et coupelle ensemble).
        public string Etat => Eau < 0.05f ? "Abreuvoir vide" : $"Abreuvoir : {Eau:0.#} / {Capacite:0} L";

        // Siphoïde : l'eau de la coupelle (comprise dans Eau ; la cuve a le reste), et ce qu'elle peut tenir.
        float eauCoupelle;
        float CapaciteCoupelle => Mathf.Max(0.01f, Capacite * partCoupelle);
        // L'eau qu'une bête peut boire maintenant : celle de la coupelle (siphoïde), sinon tout le bac.
        public float EauABoire => siphoide ? eauCoupelle : Eau;
        // Le niveau qu'on voit dans le bac (siphoïde : celui de la coupelle).
        float NiveauVisible => siphoide ? Mathf.Clamp01(eauCoupelle / CapaciteCoupelle) : Niveau;

        // Relié à la source : sa citerne stocke l'eau et remplit le bac au fur et à mesure.
        // C'est elle que remplissent la voiture citerne et le seau.
        public float StockCiterne { get; private set; }
        public float CapaciteCiterne => RelieALaSource ? contenanceCiterne : 0f;

        // L'eau qu'on peut y verser par seconde (seau, voiture citerne) : dans le bac, ou dans la citerne
        // pour celui relié à la source. De vide à plein en « temps de remplissage ».
        public float DebitEntree => RelieALaSource
            ? contenanceCiterne / Mathf.Max(0.1f, tempsRemplissageCiterne)
            : contenance / Mathf.Max(0.1f, tempsRemplissage);
        public void RestaurerCiterne(float stock) => StockCiterne = Mathf.Clamp(stock, 0f, CapaciteCiterne);
        public bool CiternePleine => StockCiterne >= CapaciteCiterne - 0.01f;

        // Le raccord du tuyau de la voiture citerne, à hauteur de main pour qu'on puisse le reprendre, et la
        // direction où entre le tuyau. Sans raccord réglé (prefab fait avant), le flanc de la cuve qui porte la jauge.
        public Vector3 EntreeTuyau => entreeTuyau ? entreeTuyau.position
            : jaugeCiterne ? jaugeCiterne.parent.TransformPoint(-0.82f, 1f, 0f) : transform.position;
        public Vector3 DirectionEntreeTuyau => entreeTuyau ? entreeTuyau.forward
            : jaugeCiterne ? jaugeCiterne.parent.right : transform.forward;

        // Plein : le bac, et pour celui relié à la source, sa citerne aussi.
        public bool EstPlein => Eau >= Capacite - 0.01f && (!RelieALaSource || CiternePleine);
        public float HauteurSurface => transform.TransformPoint(0f, hauteurAffichee, 0f).y;

        // Sa forme réelle (repère local) : la boîte qui englobe ses meshes visibles (bac, tuyau…).
        // Sert à la pose : le contour et la place vérifiée suivent l'objet lui-même.
        public Bounds FormeLocale
        {
            get
            {
                if (!formeCalculee)
                {
                    forme = BoiteDesMeshes(transform);
                    formeCalculee = true;
                }
                return forme;
            }
        }
        Bounds forme;
        bool formeCalculee;

        // Calculée sur les meshes (et non les renderers) : marche aussi sur un prefab qui n'est pas dans la scène.
        // (Sert aussi à la pose des mangeoires de poulailler.)
        public static Bounds BoiteDesMeshes(Transform racine)
        {
            bool premier = true;
            var boite = new Bounds();
            foreach (var filtre in racine.GetComponentsInChildren<MeshFilter>())
            {
                if (!filtre.sharedMesh) continue;
                var b = filtre.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var coin = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
                    var local = racine.InverseTransformPoint(filtre.transform.TransformPoint(coin));
                    if (premier) boite = new Bounds(local, Vector3.zero);
                    else boite.Encapsulate(local);
                    premier = false;
                }
            }
            return boite;
        }

        // Prévient les bêtes qu'on vient de verser : celles qui ont un peu soif accourent.
        public event Action EauVersee;

        // Tous les abreuvoirs de la scène : un pâturage a pour siens ceux qui sont dans sa zone.
        static readonly List<Abreuvoir> tous = new List<Abreuvoir>();
        public static IReadOnlyList<Abreuvoir> Tous => tous;
        void OnEnable() => tous.Add(this);
        void OnDisable() => tous.Remove(this);

        void Awake()
        {
            Eau = remplirAuDepart ? Capacite * remplissageDepart : 0f;
            eauCoupelle = Mathf.Min(Eau, CapaciteCoupelle);
            hauteurAffichee = Mathf.Lerp(hauteurSurfaceVide, hauteurSurfacePleine, NiveauVisible);
            if (surfaceEau) echelleSurface = surfaceEau.localScale;
            if (filetCoupelle)
            {
                // Le haut du filet (sous le flotteur) et son épaisseur la plus forte, tels qu'ils sont dans le prefab.
                hautFilet = filetCoupelle.localPosition.y + filetCoupelle.localScale.y;
                largeurFilet = filetCoupelle.localScale.x;
                filetCoupelle.gameObject.SetActive(false);
            }
        }

        float hautFilet, largeurFilet, gouttes;
        // La taille de la surface d'eau dans le prefab (celle de la coupelle pleine).
        Vector3 echelleSurface = Vector3.one;
        // Siphoïde : la coupelle est plate, une surface de toute sa largeur ferait croire qu'elle est pleine dès la
        // première goutte. L'eau arrive en flaque sous le filet, s'étale jusqu'aux bords pendant le premier tiers, puis
        // monte. Rend la part de la largeur couverte (1 : tout le fond).
        float EtendueSurface()
        {
            float niveau = Mathf.InverseLerp(hauteurSurfaceVide, hauteurSurfacePleine, hauteurAffichee);
            return Mathf.Lerp(0.12f, 1f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(niveau / 0.35f)));
        }

        void Start()
        {
            if (!sonCoupelle) return;
            sonCoupelle.clip = SonsEau.Ecoulement;
            sonCoupelle.loop = true;
            sonCoupelle.volume = 0f;
            sonCoupelle.Play();
        }

        // Siphoïde : la cuve remplit la coupelle par le tube, petit à petit : le flotteur remonte avec l'eau et laisse
        // passer de moins en moins. On voit le filet couler jusqu'à la surface, les gouttes, et on l'entend.
        void RemplirCoupelle()
        {
            float ouverture = Mathf.Max(0.15f, 1f - eauCoupelle / CapaciteCoupelle);
            float coule = Mathf.Min(Eau - eauCoupelle, CapaciteCoupelle - eauCoupelle,
                CapaciteCoupelle / secondesRemplissageCoupelle * ouverture * Time.deltaTime);
            bool enCours = coule > 0.00001f;
            if (enCours)
            {
                eauCoupelle += coule;
                Agiter(0.6f * ouverture * Time.deltaTime);
            }
            if (filetCoupelle)
            {
                if (filetCoupelle.gameObject.activeSelf != enCours) filetCoupelle.gameObject.SetActive(enCours);
                if (enCours)
                {
                    // Du flotteur à la surface de l'eau (qui monte), plus fin quand le débit baisse.
                    float surface = Mathf.Min(hauteurAffichee, hautFilet - 0.002f), largeur = largeurFilet * Mathf.Sqrt(ouverture);
                    filetCoupelle.localPosition = new Vector3(0f, (hautFilet + surface) / 2f, 0f);
                    filetCoupelle.localScale = new Vector3(largeur, (hautFilet - surface) / 2f, largeur);
                }
            }
            if (gouttesCoupelle && enCours)
            {
                gouttes += 30f * ouverture * Time.deltaTime;
                int nombre = (int)gouttes;
                gouttes -= nombre;
                if (nombre > 0)
                {
                    gouttesCoupelle.transform.SetPositionAndRotation(transform.TransformPoint(0f, hauteurAffichee, 0f),
                        Quaternion.LookRotation(Vector3.up, Vector3.forward));
                    gouttesCoupelle.Emit(nombre);
                }
            }
            if (!sonCoupelle) return;
            sonCoupelle.volume = Mathf.MoveTowards(sonCoupelle.volume, enCours ? volumeCoupelle : 0f, Time.deltaTime * 2f);
            // Comme une bouteille qu'on remplit : la note monte avec la coupelle.
            sonCoupelle.pitch = Mathf.Lerp(0.9f, 1.5f, NiveauVisible);
        }

        void Update()
        {
            if (siphoide) RemplirCoupelle();
            // Relié à la source : la citerne remplit le bac dès qu'il descend, au rythme du bac.
            if (RelieALaSource)
            {
                float pris = Mathf.Min(Capacite - Eau, StockCiterne, contenance / Mathf.Max(0.1f, tempsRemplissage) * Time.deltaTime);
                Eau += pris;
                StockCiterne -= pris;
                if (jaugeCiterne)
                    jaugeCiterne.localScale = new Vector3(1f, Mathf.Max(0.001f, StockCiterne / Mathf.Max(CapaciteCiterne, 0.01f)), 1f);
            }
            // Lissé : même versé par à-coups, le niveau monte comme un liquide.
            float cible = Mathf.Lerp(hauteurSurfaceVide, hauteurSurfacePleine, NiveauVisible);
            hauteurAffichee = Mathf.SmoothDamp(hauteurAffichee, cible, ref vitesseNiveau, 0.2f);
            agitation = Mathf.MoveTowards(agitation, 0f, Time.deltaTime * 0.7f);

            if (surfaceEau)
            {
                // Siphoïde : seulement l'eau arrivée dans la coupelle (pas celle de la cuve).
                surfaceEau.gameObject.SetActive(EauABoire > 0.0005f || hauteurAffichee > hauteurSurfaceVide + 0.005f);
                if (siphoide)
                {
                    float etendue = EtendueSurface();
                    surfaceEau.localScale = new Vector3(echelleSurface.x * etendue, echelleSurface.y, echelleSurface.z * etendue);
                }
                float vague = agitation * Mathf.Sin(Time.time * 17f);
                surfaceEau.localPosition = new Vector3(0f, hauteurAffichee + vague * 0.01f, 0f);
                surfaceEau.localRotation = Quaternion.Euler(vague * 1.5f, 0f, agitation * Mathf.Cos(Time.time * 13f) * 1.5f);
            }
        }

        // Rechargement d'une sauvegarde (sans faire accourir les bêtes).
        public void Restaurer(float eau)
        {
            Eau = Mathf.Clamp(eau, 0f, Capacite);
            eauCoupelle = Mathf.Min(Eau, CapaciteCoupelle);
        }

        // De l'eau versée (seau, voiture citerne ; à au plus DebitEntree par seconde) : dans le bac,
        // ou pour celui relié à la source dans sa citerne (c'est elle qui remplit le bac).
        public float Ajouter(float quantite)
        {
            float ajoutee;
            if (RelieALaSource)
            {
                ajoutee = Mathf.Min(quantite, CapaciteCiterne - StockCiterne);
                StockCiterne += ajoutee;
            }
            else
            {
                ajoutee = Mathf.Min(quantite, Capacite - Eau);
                Eau += ajoutee;
            }
            if (ajoutee > 0f)
            {
                EauVersee?.Invoke();
                // Les bêtes du pâturage où il se trouve accourent.
                Paturage.Contenant(transform.position)?.SignalerEau();
            }
            return ajoutee;
        }

        // On boit : dans la coupelle (siphoïde), sinon dans le bac.
        public float Retirer(float quantite)
        {
            float retiree = Mathf.Min(quantite, EauABoire);
            Eau -= retiree;
            if (siphoide) eauCoupelle -= retiree;
            return retiree;
        }

        public void Agiter(float force)
        {
            agitation = Mathf.Min(1f, agitation + force);
        }

        // On boit des deux longs côtés du bac. Chaque bête prend le côté accessible (dans son pâturage,
        // sans obstacle : clôture, autre bac…) le plus proche d'elle. De chaque côté, une place par bête,
        // côte à côte le long du bord ; quand il est complet, les suivantes attendent à l'écart
        // (Paturage.AbreuvoirLibrePour) et viennent quand une place se libère.
        readonly List<Bovin> placesAvant = new List<Bovin>();
        readonly List<Bovin> placesArriere = new List<Bovin>();
        const float EcartBetes = 1.05f;

        int PlacesParRangee => Mathf.Max(1, Mathf.FloorToInt((longueurAuge + 0.3f) / EcartBetes));

        public Vector3 PlacePour(Bovin bete)
        {
            placesAvant.RemoveAll(b => !b);
            placesArriere.RemoveAll(b => !b);
            var cote = placesAvant.Contains(bete) ? placesAvant : placesArriere.Contains(bete) ? placesArriere : ChoisirCote(bete);
            if (!cote.Contains(bete)) cote.Add(bete);
            float sens = cote == placesAvant ? 1f : -1f;
            int i = cote.IndexOf(bete);
            int colonne = i % PlacesParRangee, rangee = i / PlacesParRangee;
            float x = (colonne - (PlacesParRangee - 1) / 2f) * EcartBetes;
            return transform.position + transform.right * x + transform.forward * (sens * (bete.DistanceAuBac(distanceBete) + rangee * 2f));
        }

        // Le côté où elle se met : celui qui est accessible ; si les deux le sont (ou aucun), le plus proche d'elle.
        List<Bovin> ChoisirCote(Bovin bete)
        {
            Vector3 avant = transform.position + transform.forward * distanceBete;
            Vector3 arriere = transform.position - transform.forward * distanceBete;
            bool avantOk = Accessible(avant, bete.Paturage), arriereOk = Accessible(arriere, bete.Paturage);
            if (avantOk != arriereOk) return avantOk ? placesAvant : placesArriere;
            // un côté complet, l'autre non : elle va là où il reste une place
            bool avantPlein = placesAvant.Count >= PlacesParRangee, arrierePlein = placesArriere.Count >= PlacesParRangee;
            if (avantPlein != arrierePlein) return avantPlein ? placesArriere : placesAvant;
            Vector3 position = bete.transform.position;
            return (position - avant).sqrMagnitude <= (position - arriere).sqrMagnitude ? placesAvant : placesArriere;
        }

        // Une bête peut-elle se tenir là : dans son pâturage, et rien de solide (les bêtes et le joueur bougent).
        bool Accessible(Vector3 point, Paturage paturage)
        {
            if (paturage && !paturage.Contient(point, 0.6f)) return false;
            foreach (var collider in Physics.OverlapSphere(point + Vector3.up * 0.8f, 0.45f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (collider.GetComponentInParent<Bovin>() || collider.CompareTag("Player")) continue;
                return false;
            }
            return true;
        }

        // Reste-t-il une place au bord, du côté où elle peut aller ?
        public bool PlaceLibrePour(Bovin bete)
        {
            placesAvant.RemoveAll(b => !b);
            placesArriere.RemoveAll(b => !b);
            return AuBord(bete) || ChoisirCote(bete).Count < PlacesParRangee;
        }

        // Au bord (première rangée de son côté) : elle peut boire ; sinon elle repart (Bovin.RenoncerAuBac).
        public bool AuBord(Bovin bete) =>
            (placesAvant.IndexOf(bete) is int i && i >= 0 && i < PlacesParRangee) ||
            (placesArriere.IndexOf(bete) is int j && j >= 0 && j < PlacesParRangee);

        // Elle n'arrive pas à rejoindre sa place (obstacle) : elle passe de l'autre côté du bac.
        public Vector3 ChangerDeCote(Bovin bete)
        {
            // (2026-12-22) pris dans la clôture : l'autre côté est dehors, elle garde le sien et réessaie
            bool devant = placesAvant.Contains(bete);
            if (bete.Paturage && !bete.Paturage.Contient(transform.position + transform.forward * (devant ? -distanceBete : distanceBete), 0.6f)) return PlacePour(bete);
            bool avant = placesAvant.Remove(bete);
            placesArriere.Remove(bete);
            (avant ? placesArriere : placesAvant).Add(bete);
            return PlacePour(bete);
        }

        // La direction où elle regarde pour boire : vers le bac, depuis son côté.
        public Vector3 FacePour(Bovin bete) => placesArriere.Contains(bete) ? transform.forward : -transform.forward;

        public void Liberer(Bovin bete)
        {
            placesAvant.Remove(bete);
            placesArriere.Remove(bete);
        }
    }
}
