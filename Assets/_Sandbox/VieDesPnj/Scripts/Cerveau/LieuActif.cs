using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Les besoins d'un PNJ (étape 2 de Docs/Pnj.md). 0 = urgent, 100 = comblé. La liste grandira (argent, nicotine…) : un besoin de plus =
    // une valeur de plus ici, une colonne de plus dans OffreAction.Gain et CerveauPnj.
    public enum Besoin { Faim, Repos, Compagnie }

    // UNE action qu'un lieu propose (« Manger », « Dormir », « Se reposer ») : ce qu'elle rend à chaque besoin, combien de temps elle dure,
    // et à quelle heure elle tente le plus. L'horaire est un BIAIS, pas une règle (Docs/Pnj.md 3.3) : hors de ses créneaux, elle reste
    // possible, son score est seulement multiplié par `horsCreneau`.
    [Serializable]
    public class OffreAction
    {
        public string nom = "Manger";

        [Tooltip("Ce que l'action rend à chaque besoin, par heure du jeu (points sur 100).")]
        public float faim, repos, compagnie;

        [Tooltip("Durée de l'action, en minutes du jeu, tirée entre les deux.")]
        public Vector2 duree = new Vector2(30f, 45f);

        [Tooltip("Heures (début, fin) où elle tente le plus. Une fin plus petite que le début passe minuit (22 → 6).")]
        public Vector2[] creneaux = new Vector2[0];
        [Tooltip("Dans un créneau, son score est multiplié par 1 + ce bonus.")]
        public float bonusCreneau = 1f;
        [Tooltip("Hors de ses créneaux, son score est multiplié par ça (1 = rien ne change ; 0,2 = on dort rarement l'après-midi).")]
        [Range(0f, 1f)] public float horsCreneau = 1f;

        [Tooltip("Où la faire dans ce lieu (le lit pour dormir, la table pour manger…). Vide : une des places du lieu.")]
        public Transform place;

        [Tooltip("Il n'est plus là pendant l'action (caché). À éviter (Benjamin, 2026-11-16 : « je ne t'ai jamais dit qu'ils doivent disparaître ») : gardé pour un cas sans intérieur.")]
        public bool dedans;

        public float Gain(Besoin b) => b == Besoin.Faim ? faim : b == Besoin.Repos ? repos : compagnie;
        public float DureeMoyenne => (duree.x + duree.y) / 2f;

        public bool DansCreneau(float heure)
        {
            if (creneaux == null) return false;
            foreach (var c in creneaux)
            {
                bool dedansCreneau = c.x <= c.y ? heure >= c.x && heure < c.y : heure >= c.x || heure < c.y;
                if (dedansCreneau) return true;
            }
            return false;
        }

        public float FacteurHoraire(float heure)
        {
            if (creneaux == null || creneaux.Length == 0) return 1f;
            return DansCreneau(heure) ? 1f + bonusCreneau : horsCreneau;
        }
    }

    // Un LIEU qui propose des actions aux PNJ (`SmartLocation` de Docs/Pnj.md 3.4) : le diner, un banc du parc, la maison d'un habitant.
    // Les PNJ ne savent rien des lieux à l'avance : leur cerveau (CerveauPnj) regarde tous les lieux de la scène (`Tous`) et note ce
    // qu'ils proposent. Un nouveau lieu = ce composant posé quelque part, avec ses actions réglées dans l'inspecteur ; pas de code.
    // Chaque place ne prend qu'un PNJ à la fois (réservée dès qu'il choisit d'y aller).
    public class LieuActif : MonoBehaviour
    {
        public static readonly List<LieuActif> Tous = new List<LieuActif>();

        [Tooltip("Son nom dans le panneau du cerveau des PNJ.")]
        [SerializeField] string nomLieu = "Lieu";
        [Tooltip("Ce qu'on peut y faire.")]
        [SerializeField] List<OffreAction> actions = new List<OffreAction>();
        [Tooltip("Où se tenir (position et sens). Vide : sur ce lieu lui-même.")]
        [SerializeField] List<Transform> places = new List<Transform>();
        [Tooltip("Seul celui qui y habite peut s'en servir (une maison : CerveauPnj.Maison).")]
        [SerializeField] bool prive;
        [Tooltip("Le passage pour entrer, du dehors vers le dedans (pied du porche, seuil, dedans) : suivi tel quel à l'entrée, à "
                 + "l'envers à la sortie. Vide : on y va tout droit (le chemin A* suffit).")]
        [SerializeField] List<Transform> entree = new List<Transform>();

        readonly Dictionary<Transform, CerveauPnj> occupants = new Dictionary<Transform, CerveauPnj>();

        public string Nom => nomLieu;
        public IReadOnlyList<OffreAction> Actions => actions;
        public bool Prive => prive;
        public bool AUneEntree => entree != null && entree.Count > 0 && entree.TrueForAll(t => t);
        public IReadOnlyList<Transform> Entree => entree;

        // Réglage du passage d'entrée par les menus de pose (éditeur).
        public void DefinirEntree(List<Transform> points) => entree = points ?? new List<Transform>();

        void OnEnable() { if (!Tous.Contains(this)) Tous.Add(this); }
        void OnDisable() { Tous.Remove(this); occupants.Clear(); }

        // Réglage par les menus de pose (éditeur).
        public void Configurer(string nom, bool estPrive, List<Transform> lesPlaces, params OffreAction[] lesActions)
        {
            nomLieu = nom;
            prive = estPrive;
            places = lesPlaces ?? new List<Transform>();
            actions = new List<OffreAction>(lesActions);
        }

        // Ce PNJ peut-il s'en servir ? (une maison : seulement la sienne)
        public bool Permis(CerveauPnj qui) => !prive || (qui && qui.Maison == this);

        // Une place libre pour lui et cette action (sa place à elle si elle en a une ; sinon celle qu'il a déjà réservée d'abord, puis la
        // plus proche de `depuis`).
        public bool PlaceLibre(CerveauPnj qui, Vector3 depuis, OffreAction offre, out Transform place)
        {
            place = null;
            if (offre != null && offre.place)
            {
                if (occupants.TryGetValue(offre.place, out var o) && o && o != qui) return false;
                place = offre.place;
                return true;
            }
            float meilleur = float.MaxValue;
            foreach (var p in PlacesOuMoi())
            {
                if (occupants.TryGetValue(p, out var o) && o && o != qui) continue;
                if (occupants.TryGetValue(p, out o) && o == qui) { place = p; return true; }
                float d = (p.position - depuis).sqrMagnitude;
                if (d < meilleur) { meilleur = d; place = p; }
            }
            return place;
        }

        public void Reserver(CerveauPnj qui, Transform place)
        {
            Liberer(qui);
            if (place) occupants[place] = qui;
        }

        public void Liberer(CerveauPnj qui)
        {
            Transform aRetirer = null;
            foreach (var kv in occupants) if (kv.Value == qui) { aRetirer = kv.Key; break; }
            if (aRetirer) occupants.Remove(aRetirer);
        }

        // Le point qui sert à mesurer la distance (la première place, sinon le lieu).
        public Vector3 Position => places.Count > 0 && places[0] ? places[0].position : transform.position;

        // La place de l'action de ce nom (« Dormir » : le lit), sinon null.
        public Transform PlaceDe(string nomAction)
        {
            foreach (var a in actions) if (a.nom == nomAction && a.place) return a.place;
            return null;
        }

        IEnumerable<Transform> PlacesOuMoi()
        {
            bool une = false;
            foreach (var p in places) if (p) { une = true; yield return p; }
            if (!une) yield return transform;
        }
    }
}
