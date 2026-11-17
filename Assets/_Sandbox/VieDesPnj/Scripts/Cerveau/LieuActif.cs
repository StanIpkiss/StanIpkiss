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

        // (2026-11-17 : l'ancienne case « dedans », qui cachait le PNJ pendant l'action, est retirée : personne ne disparaît.)

        // UN HORAIRE À TENIR (2026-11-17, le travail du commerçant : mêmes heures que sa routine d'avant). Ici l'horaire n'est plus un
        // biais : dans ses créneaux, l'action passe avant tout le reste ; il part à temps pour y être au début (le temps de marche) ; elle
        // dure jusqu'à la fin du créneau (« duree » ne sert pas) ; hors créneau, elle est impossible. Il ne la commence jamais s'il
        // arriverait après la fin du créneau (2026-11-17, relecture : avant, arrivé trop tard, il prenait le créneau du lendemain et
        // « travaillait » toute la nuit). Sans aucun créneau, la case ne compte pas (une action comme les autres : `Horaire`).
        [Tooltip("Un horaire à tenir (le travail) : dans ses créneaux, elle passe avant tout le reste, il part à temps pour y être au début, "
                 + "et elle dure jusqu'à la fin du créneau (la durée ne sert pas) ; hors créneau, impossible ; il n'y va pas s'il arriverait "
                 + "après la fin. Sans créneau, cette case ne compte pas.")]
        public bool obligatoire;

        // Un vrai horaire à tenir : obligatoire ET au moins un créneau.
        public bool Horaire => obligatoire && creneaux != null && creneaux.Length > 0;

        public float Gain(Besoin b) => b == Besoin.Faim ? faim : b == Besoin.Repos ? repos : compagnie;
        public float DureeMoyenne => (duree.x + duree.y) / 2f;

        // Minutes du jeu avant le début du prochain créneau (0 : on est dedans ; pas de créneau : 0).
        public float MinutesAvantDebut(float heure)
        {
            if (creneaux == null || creneaux.Length == 0) return 0f;
            float attente = float.MaxValue;
            foreach (var c in creneaux)
            {
                if (DansUn(c, heure)) return 0f;
                attente = Mathf.Min(attente, Mathf.Repeat(c.x - heure, 24f));
            }
            return attente * 60f;
        }

        // L'heure (peut passer 24) où finit le créneau en cours, sinon le prochain ; pas de créneau : maintenant + la durée moyenne.
        public float FinCreneau(float heure)
        {
            if (creneaux == null || creneaux.Length == 0) return heure + DureeMoyenne / 60f;
            float fin = float.MaxValue;
            foreach (var c in creneaux)
            {
                float longueur = Mathf.Repeat(c.y - c.x, 24f);
                if (longueur <= 0f) longueur = 24f;
                if (DansUn(c, heure)) return heure + longueur - Mathf.Repeat(heure - c.x, 24f);
                fin = Mathf.Min(fin, heure + Mathf.Repeat(c.x - heure, 24f) + longueur);
            }
            return fin;
        }

        // La fin du créneau visé depuis « heure » (celui en cours, sinon le prochain), au plus 24 : l'horloge s'arrête à minuit jusqu'à ce
        // que le joueur dorme, un créneau qui passe minuit finit donc à 24 (avant : 43,5 h, jamais atteint).
        public float FinVisee(float heure) => Mathf.Min(FinCreneau(heure), 24f);

        // Un horaire à tenir : est-il temps de partir ? (dans le créneau, ou il commence avant la fin de sa marche à pied + la marge)
        public bool HeureDePartir(float heure, float minutesAPied, float marge) =>
            Horaire && (DansCreneau(heure) || MinutesAvantDebut(heure) <= minutesAPied + marge);

        // Parti à « heure » pour « minutesTrajet » minutes : arrive-t-il avant la fin du créneau visé ? (une arrivée en avance est bornée
        // par HeureDePartir : au plus la marge avant le début, à l'estimation près.)
        public bool ArriveAvantLaFin(float heure, float minutesTrajet) => Horaire && heure + minutesTrajet / 60f < FinVisee(heure);

        static bool DansUn(Vector2 c, float heure) => c.x <= c.y ? heure >= c.x && heure < c.y : heure >= c.x || heure < c.y;

        public bool DansCreneau(float heure)
        {
            if (creneaux == null) return false;
            foreach (var c in creneaux)
                if (DansUn(c, heure)) return true;
            return false;
        }

        public float FacteurHoraire(float heure)
        {
            if (creneaux == null || creneaux.Length == 0) return 1f;
            return DansCreneau(heure) ? 1f + bonusCreneau : horsCreneau;
        }
    }

    // Un LIEU qui propose des actions aux PNJ (`SmartLocation` de Docs/Pnj.md 3.4) : le diner, un banc du parc, la maison d'un habitant,
    // la boutique où travaille un commerçant (privé : seulement à lui, CerveauPnj.Travail).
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
        [Tooltip("Seul celui qui y habite ou y travaille peut s'en servir (sa maison : CerveauPnj.Maison ; sa boutique : CerveauPnj.Travail).")]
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

        // Ce PNJ peut-il s'en servir ? (une maison : seulement la sienne ; une boutique : seulement celui qui y travaille)
        public bool Permis(CerveauPnj qui) => !prive || (qui && (qui.Maison == this || qui.Travail == this));

        // Est-il DEDANS (seulement un lieu à passage d'entrée) ? (2026-11-17, relecture : avant, 10 m autour du point « dedans » ou d'une
        // place : les habitants posés sur le trottoir, à 7,5 m du point « dedans » de leur maison, démarraient « dedans ».) Dedans =
        //  - à moins de « rayon » m (à plat) du point « dedans » (le dernier point du passage : Entree3_Dedans, PorteDedans), OU
        //  - dans la pièce : au-dessus de son sol (« Plancher » d'une maison ouverte, « Sol » de la pièce d'une boutique, à côté du point
        //    « dedans »), quand il existe ; le comptoir du commerçant, à 11 m de sa porte, est dans sa pièce ;
        //  - près (« rayon ») d'une place (lit, table, comptoir…) seulement si cette place est elle-même dedans (même critère).
        public bool Dedans(Vector3 p, float rayon)
        {
            if (!AUneEntree) return false;
            if (PresDuPointDedans(p, rayon) || DansLaPiece(p)) return true;
            if (ConnaitLaPiece) return false;   // la pièce connue suffit : une place n'agrandit pas les murs
            foreach (var t in places) if (t && PlatDe(t.position - p) <= rayon && PresDuPointDedans(t.position, rayon)) return true;
            foreach (var a in actions) if (a.place && PlatDe(a.place.position - p) <= rayon && PresDuPointDedans(a.place.position, rayon)) return true;
            return false;
        }

        bool PresDuPointDedans(Vector3 p, float rayon) => PlatDe(entree[entree.Count - 1].position - p) <= rayon;

        // Le sol de la pièce, trouvé une fois : un frère du point « dedans » nommé « Sol » ou « Plancher », avec son maillage (un bloc).
        bool solCherche;
        MeshFilter solPiece;
        bool ConnaitLaPiece => SolPiece;

        MeshFilter SolPiece
        {
            get
            {
                if (solCherche) return solPiece;
                solCherche = true;
                var piece = AUneEntree ? entree[entree.Count - 1].parent : null;
                var sol = piece ? (piece.Find("Sol") ? piece.Find("Sol") : piece.Find("Plancher")) : null;
                solPiece = sol ? sol.GetComponent<MeshFilter>() : null;
                if (solPiece && !solPiece.sharedMesh) solPiece = null;
                return solPiece;
            }
        }

        // Au-dessus du sol de la pièce (dans son contour, dans son repère : une maison tournée reste juste), entre 50 cm sous son dessus
        // et 3 m au-dessus.
        bool DansLaPiece(Vector3 p)
        {
            var sol = SolPiece;
            if (!sol) return false;
            var t = sol.transform;
            var b = sol.sharedMesh.bounds;
            var local = t.InverseTransformPoint(p);
            if (local.x < b.min.x || local.x > b.max.x || local.z < b.min.z || local.z > b.max.z) return false;
            float dessus = t.TransformPoint(new Vector3(b.center.x, b.max.y, b.center.z)).y;
            return p.y >= dessus - 0.5f && p.y <= dessus + 3f;
        }

        static float PlatDe(Vector3 v) => Vector3.ProjectOnPlane(v, Vector3.up).magnitude;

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
