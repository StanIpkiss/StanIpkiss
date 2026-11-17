using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // CE QUE FAIT UN COMMERÇANT DANS SA BOUTIQUE pendant ses heures de travail (étape 1 de Docs/Pnj.md, 2026-11-09 ; pas de pause de
    // midi, il s'occupe dans sa boutique) :
    //   arrivé au comptoir       : sa journée commence (au comptoir, boutique fermée)
    //   heureOuverture           : il va à la porte (il ouvre), revient au comptoir
    //   ouvert                   : au comptoir ; toutes les « intervalleTaches » il va s'occuper dans un coin de la boutique, puis revient
    //   heureFermeture           : il va à la porte (il ferme), revient au comptoir
    //   fin de sa journée        : il part (c'est son cerveau qui le mène : manger, rentrer dormir chez lui…)
    // DEPUIS LE 2026-11-17 (Benjamin : « le commerçant ne doit plus disparaître ») : il ne monte plus « à l'étage » en devenant invisible
    // et n'apparaît plus au comptoir le matin. Il vit comme les habitants (CerveauPnj) : sa boutique est son lieu de travail, l'action
    // « Travailler » est un horaire à tenir (de heureDescente à heureCoucher, copiées par l'outil « Commerçant et promeneur : en faire
    // des habitants ») ; il y va et en repart À PIED, visible. Cette routine ne fait que ce qu'il fait DANS la boutique, seulement quand
    // son cerveau dit qu'il est au travail (CerveauPnj.AuTravail).
    // Sans cerveau (l'outil pas encore lancé) : il reste dans sa boutique, au comptoir hors de ses heures (jamais caché).
    // Les repères viennent de la pièce du commerce (Carte/CommercesOuverts.cs) : PlaceCommercant, PorteDedans, et le sol de la pièce pour
    // les coins où s'occuper. Il ne fait que donner des ordres à son corps (CorpsPnj), par Chemin (A*).
    // Lu aussi par DialoguePnj (c'est un commerçant ; sa boutique pour la cabine d'essayage ; Parler).
    public class RoutineCommercant : MonoBehaviour
    {
        [Tooltip("Le bâtiment de sa boutique (un commerce de Beckwood avec sa pièce « PieceRdc »).")]
        [SerializeField] Transform commerce;

        [Header("Horaires (heures du jeu)")]
        [Tooltip("Début de sa journée de travail. Avec un cerveau : recopié par l'outil « Commerçant et promeneur : en faire des habitants » "
                 + "dans le créneau de l'action « Travailler » de son lieu de travail ; c'est ce créneau qui compte ensuite.")]
        [SerializeField] float heureDescente = 6.5f;
        [Tooltip("Il va ouvrir la porte de la boutique.")]
        [SerializeField] float heureOuverture = 7f;
        [Tooltip("Il va fermer la porte de la boutique.")]
        [SerializeField] float heureFermeture = 19f;
        [Tooltip("Fin de sa journée de travail (même remarque que le début : avec un cerveau, c'est le créneau de « Travailler » qui compte).")]
        [SerializeField] float heureCoucher = 19.5f;

        [Header("S'occuper dans la boutique (minutes du jeu)")]
        [Tooltip("Temps passé au comptoir entre deux occupations.")]
        [SerializeField] Vector2 intervalleTaches = new Vector2(30f, 50f);
        [Tooltip("Durée d'une occupation (ranger un rayon, regarder la vitrine…).")]
        [SerializeField] Vector2 dureeTache = new Vector2(10f, 20f);

        [Header("Marche (la marche elle-même : CorpsPnj, la base des déplacements)")]
        [Tooltip("Rayon de son corps pour le calcul du chemin (A*).")]
        [SerializeField] float rayon = 0.3f;

        [Header("Lecture (pour l'essai)")]
        [SerializeField] string activite;

        enum Etat { Comptoir, Porte, Tache }

        Temps temps;
        Transform place, porte;
        CerveauPnj cerveau;
        readonly List<Vector3> coins = new List<Vector3>();
        readonly List<Vector3> chemin = new List<Vector3>();
        Etat etat = Etat.Comptoir;
        bool enService;            // sa journée dans la boutique est en cours
        bool recalerAuDebut = true; // le prochain début de journée suit l'heure (début du Play, heure réglée SANS nuit) : ouverture/fermeture passées = faites ;
                                    // après une nuit dormie, faux : le matin, tout est à faire (il ouvre, même en retard)
        float heurePrecedente = -1f;
        float finAttente;          // heure du jeu où l'occupation ou la station en cours finit
        float prochaineTache;      // heure du jeu de la prochaine occupation
        bool ouvert;               // l'ouverture du jour est faite
        bool ferme;                // la fermeture du jour est faite
        System.Random hasard;

        Transform[] ignores;   // son propre collider (pour être visé) ne lui barre pas le chemin

        public Transform Commerce => commerce;
        public string Activite => activite;
        public bool EnService => enService;
        public float HeureOuverture => heureOuverture;
        public float HeureFermeture => heureFermeture;
        public float HeureDebut => heureDescente;
        public float HeureFin => heureCoucher;
        public Transform PlaceComptoir => place;

        void Start()
        {
            ignores = new[] { transform };
            temps = FindAnyObjectByType<Temps>();
            cerveau = GetComponent<CerveauPnj>();
            hasard = new System.Random(GetInstanceID());
            if (!commerce || !temps)
            {
                Debug.LogWarning($"PNJ {name} : pas de commerce ou pas d'horloge (Temps) : pas de routine.", this);
                enabled = false;
                return;
            }
            var piece = commerce.Find("PieceRdc");
            place = piece ? piece.Find("PlaceCommercant") : null;
            porte = piece ? piece.Find("PorteDedans") : null;
            if (!place || !porte)
            {
                Debug.LogWarning($"PNJ {name} : {commerce.name} n'a pas de pièce aménagée (lancer « Commerces : porte et pièce au rez-de-chaussée »).", this);
                enabled = false;
                return;
            }
            TrouverCoins(piece);
            if (!cerveau)
                Debug.LogWarning($"PNJ {name} : pas de cerveau (CerveauPnj) : il reste dans sa boutique et ne rentre pas chez lui. Lancer "
                                 + "« Commerçant et promeneur : en faire des habitants » (fenêtre des outils, PNJ).", this);
            heurePrecedente = temps.Heure;
        }

        // Les coins où s'occuper : le long des murs de côté et devant les vitrines, là où un corps tient debout.
        void TrouverCoins(Transform piece)
        {
            var sol = piece.Find("Sol");
            if (!sol) return;
            Vector3 taille = sol.localScale;
            float demiX = taille.x / 2f - 0.9f, demiZ = taille.z / 2f;
            var candidats = new[]
            {
                new Vector3(-demiX, 0f, 0f), new Vector3(demiX, 0f, 0f),                       // les rayons, sur les côtés
                new Vector3(-demiX, 0f, demiZ - 1.5f), new Vector3(demiX, 0f, demiZ - 1.5f),   // devant les vitrines
                new Vector3(-demiX, 0f, -demiZ + 1.2f), new Vector3(demiX, 0f, -demiZ + 1.2f), // l'arrière-boutique
            };
            foreach (var c in candidats)
            {
                var monde = piece.TransformPoint(new Vector3(c.x + sol.localPosition.x, 0f, c.z + sol.localPosition.z));
                monde.y = place.position.y;
                if (Chemin.Libre(monde, rayon, ignores)) coins.Add(monde);
            }
        }

        // LA NUIT DORMIE (Temps.NuitSautee, seulement Temps.Dormir) : un nouveau jour. Sa journée d'hier est finie, et celle de demain
        // commencera « à faire » (il ouvre la boutique en arrivant). (2026-11-17, relecture : avant, ce saut d'horloge était pris pour une
        // heure réglée, recalerAuDebut passait à vrai, et arrivé le matin après 7 h il n'ouvrait jamais.) L'heure de référence est prise
        // tout de suite : l'Update qui suit ne voit pas de saut (l'heure est déjà changée quand l'événement part).
        void OnEnable() => Temps.NuitSautee += QuandNuitSautee;
        void OnDisable() => Temps.NuitSautee -= QuandNuitSautee;

        void QuandNuitSautee()
        {
            if (enService) FinDeJournee();
            recalerAuDebut = false;
            if (temps) heurePrecedente = temps.Heure;
        }

        void Update()
        {
            float h = temps.Heure;
            // un autre saut d'horloge (partie chargée, dette, essai : Temps.Restaurer) : sa journée suit l'heure, sans le déplacer
            bool saut = heurePrecedente >= 0f && (h < heurePrecedente - 0.01f || h - heurePrecedente > 0.5f);
            heurePrecedente = h;
            if (saut)
            {
                if (enService) Resynchroniser(h);
                else recalerAuDebut = true;
            }
            if (Corps.Suspendu) return;   // un geste ou un appel de témoin a la main sur son corps : la routine attend

            bool auTravail = cerveau ? cerveau.AuTravail : h >= heureDescente && h < heureCoucher;
            if (!auTravail)
            {
                if (enService) FinDeJournee();
                if (!cerveau) SansCerveauHorsService();
                return;
            }
            if (!enService) DebutDeJournee(h);
            if (!Corps.CheminFini) return;

            if (!ouvert && h >= heureOuverture && h < heureFermeture) { ouvert = true; Aller(porte.position, porte.rotation, Etat.Porte, "ouvre la boutique"); FinAttente(h, 2f); }
            else if (!ferme && h >= heureFermeture) { ferme = true; Aller(porte.position, porte.rotation, Etat.Porte, "ferme la boutique"); FinAttente(h, 2f); }
            else if ((etat == Etat.Porte || etat == Etat.Tache) && h >= finAttente)
            {
                Aller(place.position, place.rotation, Etat.Comptoir, "retourne au comptoir");
                prochaineTache = h + Tirer(intervalleTaches) / 60f;
            }
            else if (etat == Etat.Comptoir && ouvert && !ferme && h >= prochaineTache && coins.Count > 0)
            {
                var coin = coins[hasard.Next(coins.Count)];
                var regard = Quaternion.LookRotation(Vector3.ProjectOnPlane(coin - place.position, Vector3.up).normalized + Vector3.up * 0.001f);
                Aller(coin, regard, Etat.Tache, "s'occupe dans la boutique");
                FinAttente(h, Tirer(dureeTache));
            }
            else if (etat == Etat.Comptoir) activite = ouvert && !ferme ? "au comptoir (ouvert)" : "au comptoir (fermé)";
        }

        // Il arrive au comptoir (son cerveau l'y a mené) : sa journée commence. Au début du Play ou après une heure réglée, l'ouverture
        // et la fermeture déjà passées sont faites ; sinon (il arrive le matin) tout est à faire, même en retard.
        void DebutDeJournee(float h)
        {
            enService = true;
            etat = Etat.Comptoir;
            if (recalerAuDebut)
            {
                ouvert = h >= heureOuverture;
                ferme = h >= heureFermeture;
            }
            else
            {
                ouvert = false;
                ferme = false;
            }
            recalerAuDebut = false;
            prochaineTache = h + Tirer(intervalleTaches) / 60f;
            activite = "commence sa journée au comptoir";
        }

        // Sa journée est finie (son cerveau le mène ailleurs) : la routine ne donne plus d'ordre.
        void FinDeJournee()
        {
            enService = false;
            activite = "a fini sa journée";
        }

        // Sans cerveau, hors de ses heures : il retourne au comptoir et y reste (boutique fermée), toujours visible.
        void SansCerveauHorsService()
        {
            if (!Corps.CheminFini) return;
            if (!Proche(place.position)) Aller(place.position, place.rotation, Etat.Comptoir, "va au comptoir (boutique fermée)");
            else activite = "au comptoir, boutique fermée (sans cerveau : ne rentre pas chez lui)";
        }

        // L'heure réglée pendant sa journée : l'ouverture et la fermeture déjà passées sont faites, sans le déplacer.
        void Resynchroniser(float h)
        {
            ouvert = h >= heureOuverture;
            ferme = h >= heureFermeture;
            prochaineTache = h + Tirer(intervalleTaches) / 60f;
            finAttente = Mathf.Min(finAttente, h);
        }

        void Aller(Vector3 but, Quaternion regard, Etat apres, string quoi)
        {
            chemin.Clear();
            if (!Chemin.Trouver(transform.position, but, rayon, ignores, chemin)) { chemin.Clear(); chemin.Add(but); }
            Corps.SuivreChemin(chemin, regard * Vector3.forward);   // le corps y va, puis fait face à là où il doit regarder
            etat = apres;
            activite = quoi;
        }

        void FinAttente(float h, float minutes) => finAttente = h + minutes / 60f;

        [Tooltip("Après une conversation, minutes du jeu avant qu'il reparte s'occuper dans la boutique.")]
        [SerializeField] float pauseConversation = 15f;

        // Le joueur lui parle : il remet à plus tard sa prochaine occupation (son corps s'arrête et se tourne vers lui : CorpsPnj).
        public void Parler(Vector3 joueur)
        {
            if (!enService || !enabled) return;
            prochaineTache = Mathf.Max(prochaineTache, temps.Heure + pauseConversation / 60f);
            activite = "parle avec le joueur";
        }

        float Tirer(Vector2 plage) => Mathf.Lerp(plage.x, plage.y, (float)hasard.NextDouble());

        bool Proche(Vector3 p) => Vector3.ProjectOnPlane(transform.position - p, Vector3.up).sqrMagnitude < 0.05f;

        // Son corps : la base de ses déplacements (marche, virages, portes, conversation), qui exécute les ordres de la routine.
        CorpsPnj corps;
        CorpsPnj Corps => corps ? corps : corps = CorpsPnj.De(transform);
    }
}
