using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Un POLICIER (Docs/Police.md, 2026-11-14) : un PNJ de la police (prefab Policier : Ranch > PNJ > Créer le prefab Policier). Ses
    // déplacements passent par son corps (CorpsPnj) ; c'est aussi un témoin (TemoinPnj : un délit qu'il voit, il ne téléphone pas, il
    // poursuit : Police.Constate) et un combattant (CombattantPnj : frappé, il se bat ; pendant un combat, la poursuite attend).
    //  - POURSUIVRE : il court vers le joueur (vers le dernier endroit où il l'a vu s'il ne le voit plus) ; un badge bleu au-dessus de sa
    //    tête ; ne plus le voir pendant `tempsPourSemer` : il est semé, il abandonne ;
    //  - au CONTACT (ou le joueur K.O.) et pas en voiture : l'ARRESTATION (Police.Arreter : les menottes, le poste) ;
    //  - RENTRER : il s'éloigne ; un policier venu pour l'appel disparaît ensuite, un autre reprend sa vie (sa routine).
    public class Policier : MonoBehaviour
    {
        public static readonly List<Policier> Tous = new List<Policier>();

        [Tooltip("Il voit le joueur jusqu'à cette distance (m), de jour (la nuit : la moitié).")]
        [SerializeField] float distanceVue = 45f;

        [Header("Lecture (en Play)")]
        [SerializeField] string etat = "libre";

        enum Etat { Libre, Poursuite, Arrestation, Rentre }

        Etat etatActuel;
        Transform cible;
        Vector3 vuEn, dernierBut;
        float derniereVue, prochainOrdre, debutRetour;
        bool corpsPris;
        IconeAppel badge;
        readonly RaycastHit[] impacts = new RaycastHit[16];

        public bool Libre => etatActuel == Etat.Libre;
        // Venu à pied pour un appel : il disparaît une fois reparti.
        public bool VenuPourLAppel { get; set; }

        static ReglagesRanch R => ReglagesRanch.Charges;
        CorpsPnj Corps => CorpsPnj.De(transform);

        void OnEnable() => Tous.Add(this);
        void OnDisable() => Tous.Remove(this);

        public void Poursuivre(Transform joueur)
        {
            if (!joueur || etatActuel == Etat.Arrestation) return;
            cible = joueur;
            etatActuel = Etat.Poursuite;
            etat = "poursuit le joueur";
            derniereVue = Time.time;
            vuEn = joueur.position;
            prochainOrdre = 0f;
            Police.Commence(this);
            if (!corpsPris) { Corps.Suspendre(); corpsPris = true; }
            if (badge) Destroy(badge.gameObject);
            badge = IconeAppel.Badge(DialoguePnj.RacineDe(transform));
        }

        // Il abandonne (semé, ou l'arrestation est faite) : il s'éloigne.
        public void Rentrer()
        {
            Police.Finit(this);
            if (badge) Destroy(badge.gameObject);
            badge = null;
            etatActuel = Etat.Rentre;
            etat = "rentre";
            debutRetour = Time.time;
            if (!corpsPris) { Corps.Suspendre(); corpsPris = true; }
            Corps.Courir(false);
            var loin = transform.position + Vector3.ProjectOnPlane(transform.position - (cible ? cible.position : transform.position - transform.forward), Vector3.up).normalized * 25f;
            Corps.AllerA(QuartierResidentiel.AuSol(loin, transform.position.y));
        }

        void Update()
        {
            if (CombattantPnj.OccupeDe(transform)) return;   // il se bat : la poursuite attend
            switch (etatActuel)
            {
                case Etat.Poursuite: Poursuite(); break;
                case Etat.Rentre:
                    if (!Corps.Arrive && Time.time - debutRetour < 15f) break;
                    if (VenuPourLAppel) { Destroy(DialoguePnj.RacineDe(transform).gameObject); return; }
                    etatActuel = Etat.Libre;
                    etat = "libre";
                    if (corpsPris) { corpsPris = false; Corps.Reprendre(); }
                    break;
                case Etat.Arrestation:
                    if (!Police.Arrete) Rentrer();   // fini (le joueur est au poste)
                    break;
            }
        }

        void Poursuite()
        {
            if (!cible || Police.Arrete) return;
            var mains = cible.GetComponentInChildren<Mains>();
            if (!mains) mains = FindAnyObjectByType<Mains>();
            bool voit = Voit(cible);
            if (voit) { derniereVue = Time.time; vuEn = cible.position; }
            // semé : il ne le voit plus depuis trop longtemps
            if (Time.time - derniereVue > (R ? R.tempsPourSemer : 15f))
            {
                Debug.Log($"Ranch : {DialoguePnj.RacineDe(transform).name} a perdu le joueur de vue : semé.");
                Rentrer();
                return;
            }
            float distance = Vector3.ProjectOnPlane(cible.position - transform.position, Vector3.up).magnitude;
            var vie = cible.GetComponent<Vie>();
            bool ko = vie && vie.EstKO;
            if (voit && distance <= 1.6f && mains && !mains.Vehicule)
            {
                // ARRESTATION : face à lui, les menottes
                etatActuel = Etat.Arrestation;
                etat = "l'arrête";
                Corps.Arreter();
                Corps.Courir(false);
                Corps.FaireFace(cible.position - transform.position, true);
                var anim = GetComponentInChildren<Animator>();
                if (anim && anim.HasState(0, Animator.StringToHash("Give_away_R"))) anim.CrossFadeInFixedTime("Give_away_R", 0.15f, 0, 0f);
                Police.Arreter(this, mains);
                return;
            }
            // il court vers lui (ou vers le dernier endroit où il l'a vu) ; K.O. : il marche
            var but = voit || ko ? cible.position : vuEn;
            var vers = Vector3.ProjectOnPlane(transform.position - but, Vector3.up);
            if (vers.sqrMagnitude > 0.01f) but += vers.normalized * 1.2f;
            if (Time.time >= prochainOrdre || (but - dernierBut).sqrMagnitude > 1f)
            {
                prochainOrdre = Time.time + 0.3f;
                dernierBut = but;
                but.y = transform.position.y;
                Corps.Courir(distance > 3f);
                Corps.AllerA(but, -vers);
            }
        }

        // Il le voit : assez près (la nuit : moitié moins), rien entre eux. (Pas d'angle : il le cherche des yeux.)
        bool Voit(Transform joueur)
        {
            var temps = FindAnyObjectByType<Temps>();
            float h = temps ? temps.Heure % 24f : 12f;
            float portee = (h >= 20.5f || h < 6f) ? distanceVue * 0.5f : distanceVue;
            var yeux = transform.position + Vector3.up * 1.6f;
            var cibleP = joueur.position + Vector3.up * 1.2f;
            var vers = cibleP - yeux;
            float d = vers.magnitude;
            if (d > portee) return false;
            var racine = DialoguePnj.RacineDe(transform);
            int n = Physics.RaycastNonAlloc(yeux, vers / d, impacts, d, ~0, QueryTriggerInteraction.Ignore);
            float plusPres = d;
            Transform obstacle = null;
            for (int i = 0; i < n; i++)
            {
                var t = impacts[i].transform;
                if (t == racine || t.IsChildOf(racine)) continue;
                if (impacts[i].distance < plusPres) { plusPres = impacts[i].distance; obstacle = t; }
            }
            if (!obstacle) return true;
            // le joueur lui-même, ou la voiture qu'il conduit
            if (obstacle == joueur || obstacle.IsChildOf(joueur) || joueur.IsChildOf(obstacle)) return true;
            var mains = joueur.GetComponentInChildren<Mains>();
            return mains && mains.Vehicule && (obstacle == mains.Vehicule.transform || obstacle.IsChildOf(mains.Vehicule.transform));
        }

        void OnDestroy()
        {
            Police.Finit(this);
            if (badge) Destroy(badge.gameObject);
        }
    }
}
