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
        [Tooltip("Secondes pour remplir le bac vide (ce qu'on y verse ne va pas plus vite ; pour celui relié à la source, sa citerne le remplit à ce rythme).")]
        [SerializeField] float tempsRemplissage = 4.3f;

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
        public GenreAbreuvoir Genre => genre;
        public bool RelieALaSource => genre == GenreAbreuvoir.Source;
        public float Capacite => contenance;
        public float Niveau => Capacite > 0f ? Eau / Capacite : 0f;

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
        static Bounds BoiteDesMeshes(Transform racine)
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
            Eau = Mathf.Clamp(reglages.eauDepartAbreuvoir, 0f, Capacite);
            hauteurAffichee = Mathf.Lerp(hauteurSurfaceVide, hauteurSurfacePleine, Niveau);
        }

        void Update()
        {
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
            float cible = Mathf.Lerp(hauteurSurfaceVide, hauteurSurfacePleine, Niveau);
            hauteurAffichee = Mathf.SmoothDamp(hauteurAffichee, cible, ref vitesseNiveau, 0.2f);
            agitation = Mathf.MoveTowards(agitation, 0f, Time.deltaTime * 0.7f);

            if (surfaceEau)
            {
                surfaceEau.gameObject.SetActive(Eau > 0.01f || hauteurAffichee > hauteurSurfaceVide + 0.005f);
                float vague = agitation * Mathf.Sin(Time.time * 17f);
                surfaceEau.localPosition = new Vector3(0f, hauteurAffichee + vague * 0.01f, 0f);
                surfaceEau.localRotation = Quaternion.Euler(vague * 1.5f, 0f, agitation * Mathf.Cos(Time.time * 13f) * 1.5f);
            }
        }

        // Rechargement d'une sauvegarde (sans faire accourir les bêtes).
        public void Restaurer(float eau) => Eau = Mathf.Clamp(eau, 0f, Capacite);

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

        public float Retirer(float quantite)
        {
            float retiree = Mathf.Min(quantite, Eau);
            Eau -= retiree;
            return retiree;
        }

        public void Agiter(float force)
        {
            agitation = Mathf.Min(1f, agitation + force);
        }

        // On boit des deux longs côtés du bac. Chaque bête prend le côté accessible (dans son pâturage,
        // sans obstacle : clôture, autre bac…) le plus proche d'elle. De chaque côté, une place par bête,
        // côte à côte le long du bord ; quand il est complet, les suivantes attendent sur une deuxième
        // rangée, juste derrière, et avancent dès qu'une place se libère.
        readonly List<Boeuf> placesAvant = new List<Boeuf>();
        readonly List<Boeuf> placesArriere = new List<Boeuf>();
        const float EcartBetes = 1.05f;

        int PlacesParRangee => Mathf.Max(1, Mathf.FloorToInt((longueurAuge + 0.3f) / EcartBetes));

        public Vector3 PlacePour(Boeuf bete)
        {
            placesAvant.RemoveAll(b => !b);
            placesArriere.RemoveAll(b => !b);
            var cote = placesAvant.Contains(bete) ? placesAvant : placesArriere.Contains(bete) ? placesArriere : ChoisirCote(bete);
            if (!cote.Contains(bete)) cote.Add(bete);
            float sens = cote == placesAvant ? 1f : -1f;
            int i = cote.IndexOf(bete);
            int colonne = i % PlacesParRangee, rangee = i / PlacesParRangee;
            float x = (colonne - (PlacesParRangee - 1) / 2f) * EcartBetes;
            return transform.position + transform.right * x + transform.forward * (sens * (distanceBete + rangee * 2f));
        }

        // Le côté où elle se met : celui qui est accessible ; si les deux le sont (ou aucun), le plus proche d'elle.
        List<Boeuf> ChoisirCote(Boeuf bete)
        {
            Vector3 avant = transform.position + transform.forward * distanceBete;
            Vector3 arriere = transform.position - transform.forward * distanceBete;
            bool avantOk = Accessible(avant, bete.Paturage), arriereOk = Accessible(arriere, bete.Paturage);
            if (avantOk != arriereOk) return avantOk ? placesAvant : placesArriere;
            Vector3 position = bete.transform.position;
            return (position - avant).sqrMagnitude <= (position - arriere).sqrMagnitude ? placesAvant : placesArriere;
        }

        // Une bête peut-elle se tenir là : dans son pâturage, et rien de solide (les bêtes et le joueur bougent).
        bool Accessible(Vector3 point, Paturage paturage)
        {
            if (paturage && !paturage.Contient(point, 0.6f)) return false;
            foreach (var collider in Physics.OverlapSphere(point + Vector3.up * 0.8f, 0.45f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (collider.GetComponentInParent<Boeuf>() || collider.CompareTag("Player")) continue;
                return false;
            }
            return true;
        }

        // Au bord (première rangée de son côté) : elle peut boire ; sinon elle attend derrière.
        public bool AuBord(Boeuf bete) =>
            (placesAvant.IndexOf(bete) is int i && i >= 0 && i < PlacesParRangee) ||
            (placesArriere.IndexOf(bete) is int j && j >= 0 && j < PlacesParRangee);

        // Elle n'arrive pas à rejoindre sa place (obstacle) : elle passe de l'autre côté du bac.
        public Vector3 ChangerDeCote(Boeuf bete)
        {
            bool avant = placesAvant.Remove(bete);
            placesArriere.Remove(bete);
            (avant ? placesArriere : placesAvant).Add(bete);
            return PlacePour(bete);
        }

        // La direction où elle regarde pour boire : vers le bac, depuis son côté.
        public Vector3 FacePour(Boeuf bete) => placesArriere.Contains(bete) ? transform.forward : -transform.forward;

        public void Liberer(Boeuf bete)
        {
            placesAvant.Remove(bete);
            placesArriere.Remove(bete);
        }
    }
}
