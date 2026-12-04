using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Une barrière (pâturage, poulailler) : [E] l'ouvre ou la ferme. Coulissante (par défaut) : le battant se décale un peu vers
    // l'extérieur, puis glisse le long de la clôture vers les gonds, sans balayer le passage (il ne pousse pas le joueur) ; sinon il pivote
    // sur ses gonds. Fermée, le battant bloque le passage ; ouverte, les bêtes de l'enclos peuvent s'échapper par là.
    // Repère : l'objet est sur les gonds, le battant s'étend vers son -Z local sur « largeur ».
    public class Barriere : MonoBehaviour, IInteractif, IPassage
    {
        [Tooltip("Le battant, qui pivote autour de cet objet (les gonds).")]
        [SerializeField] Transform battant;
        [Tooltip("180 : ouvert, le battant se plaque contre la clôture (il ne gêne pas le passage des bêtes).")]
        [SerializeField] float angleOuverture = 180f;
        [Tooltip("Largeur du passage (m), des gonds au bout du battant.")]
        [SerializeField, Min(0.1f)] float largeur = 4f;

        [Header("Ouverture coulissante")]
        [Tooltip("Coché : le battant coulisse le long de la clôture au lieu de pivoter (rien ne balaye le passage).")]
        [SerializeField] bool coulissante = true;
        [Tooltip("De combien (m) le battant se décale vers l'extérieur avant de glisser, pour passer à côté de la clôture et du poteau.")]
        [SerializeField, Min(0f)] float decalageLateral = 0.35f;
        [Tooltip("Secondes pour ouvrir ou fermer (décalage puis glissement).")]
        [SerializeField, Min(0.1f)] float dureeOuverture = 1.4f;

        [Tooltip("Coché : la barrière est ouverte au lancement.")]
        [SerializeField] bool ouverteAuDepart;

        static readonly List<Barriere> toutes = new List<Barriere>();
        public static IReadOnlyList<Barriere> Toutes => toutes;

        public bool Ouverte { get; private set; }
        // Le milieu du passage, au sol.
        public Vector3 Milieu => transform.TransformPoint(0f, 0f, -largeur / 2f);

        // Le côté « dehors » du passage, vu depuis un point de l'enclos : perpendiculaire à la barrière.
        public Vector3 VersLExterieur(Vector3 dansLEnclos)
        {
            Vector3 normale = transform.right;
            normale.y = 0f;
            return Vector3.Dot(normale, Milieu - dansLEnclos) >= 0f ? normale.normalized : -normale.normalized;
        }

        // Le battant fermé (position et rotation de départ), et de combien il est ouvert (0 à 1) quand il coulisse.
        Vector3 positionFermee;
        Quaternion rotationFermee;
        float ouverture;
        // Le côté « dehors » en X local (+1 ou -1) : le battant s'y décale pour coulisser.
        float coteDehors = 1f;

        void Awake()
        {
            Ouverte = ouverteAuDepart;
            positionFermee = battant.localPosition;
            rotationFermee = battant.localRotation;
            var enclos = GetComponentInParent<Paturage>() ? GetComponentInParent<Paturage>().transform
                : GetComponentInParent<Poulailler>() ? GetComponentInParent<Poulailler>().transform : transform.parent;
            if (enclos) coteDehors = Mathf.Sign(Vector3.Dot(transform.right, VersLExterieur(enclos.position)));
            if (coteDehors == 0f) coteDehors = 1f;
            ouverture = Ouverte ? 1f : 0f;
            if (Ouverte) Placer();
        }

        void OnEnable() => toutes.Add(this);
        void OnDisable() => toutes.Remove(this);

        public string Decrire(Mains mains, out bool peutAgir)
        {
            peutAgir = true;
            return Ouverte ? "Fermer la barrière" : "Ouvrir la barrière";
        }

        public void Interagir(Mains mains)
        {
            Ouverte = !Ouverte;
            parUnEmploye = false;
        }

        public void Ouvrir()
        {
            Ouverte = true;
            parUnEmploye = false;
        }

        public void Fermer()
        {
            Ouverte = false;
            parUnEmploye = false;
        }

        // ───── OUVERTE PAR UN SALARIÉ (2026-12-04, Benjamin : « l'employé laisse le portail et les poules s'en vont ; quand c'est un employé
        // qui ouvre, les animaux ne partent pas ») : les bêtes ne sortent pas par elle (OuvertePourLesBetes), et elle se REFERME toute
        // seule dès qu'il en est à plus de `distanceRefermeEmploye` (son passage coupé en route la laissait ouverte). Ouverte par le joueur
        // (ou déjà ouverte) : comme avant. ─────
        bool parUnEmploye;
        Employe ouvreur;
        float loinDepuis = -1f;
        const float distanceRefermeEmploye = 4f;

        public bool OuverteParUnEmploye => Ouverte && parUnEmploye;
        // Ce que voient les bêtes : fermée tant que c'est un salarié qui l'a ouverte.
        public bool OuvertePourLesBetes => Ouverte && !parUnEmploye;

        // Un salarié l'ouvre pour passer (déjà ouverte : rien ne change, elle reste au joueur).
        public void OuvrirPar(Employe qui)
        {
            if (Ouverte) return;
            Ouverte = true;
            parUnEmploye = true;
            ouvreur = qui;
            loinDepuis = -1f;
        }

        void RefermerDerriereLEmploye()
        {
            if (!parUnEmploye || !Ouverte) return;
            Vector3 ecart = ouvreur ? ouvreur.transform.position - Milieu : Vector3.positiveInfinity;
            ecart.y = 0f;
            if (ouvreur && ouvreur.isActiveAndEnabled && ecart.sqrMagnitude < distanceRefermeEmploye * distanceRefermeEmploye) { loinDepuis = -1f; return; }
            if (loinDepuis < 0f) loinDepuis = Time.time;
            else if (Time.time - loinDepuis > 1f) Fermer();
        }

        void Update()
        {
            RefermerDerriereLEmploye();
            if (!coulissante)
            {
                var cible = Quaternion.Euler(0f, Ouverte ? angleOuverture : 0f, 0f);
                battant.localRotation = Quaternion.RotateTowards(battant.localRotation, cible, 120f * Time.deltaTime);
                return;
            }
            ouverture = Mathf.MoveTowards(ouverture, Ouverte ? 1f : 0f, Time.deltaTime / dureeOuverture);
            Placer();
        }

        // Le décalage vers l'extérieur d'abord (en fermant : en dernier), puis le glissement vers les gonds sur toute la largeur.
        void Placer()
        {
            if (!coulissante)
            {
                battant.localRotation = Quaternion.Euler(0f, ouverture >= 1f ? angleOuverture : 0f, 0f);
                return;
            }
            const float partDuDecalage = 0.25f;
            float decale = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(ouverture / partDuDecalage));
            float glisse = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((ouverture - partDuDecalage) / (1f - partDuDecalage)));
            battant.localRotation = rotationFermee;
            battant.localPosition = positionFermee + new Vector3(coteDehors * decalageLateral * decale, 0f, largeur * glisse);
        }
    }
}
