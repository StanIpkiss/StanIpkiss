using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Un homme d'un clan venu sur les terres du joueur (VolDeBetes). Ce qu'il sait faire : être assis dans un véhicule, en descendre, marcher
    // jusqu'à un point en contournant ce qui gêne, attendre. Une bagarre (CombattantPnj) le prend entièrement ; après, il reprend.
    public class HommeDeMain : MonoBehaviour
    {
        CorpsPnj corps;
        Vie vie;
        readonly List<Vector3> chemin = new List<Vector3>();

        // (la livraison à protéger) Un homme à John : ni les balles de John ni celles de ses hommes ne le touchent.
        public bool AvecJohn { get; set; }
        public static bool Ami(Transform t) { var h = t ? t.GetComponentInParent<HommeDeMain>() : null; return h && h.AvecJohn; }

        public CorpsPnj Corps => corps ? corps : corps = CorpsPnj.De(transform);
        public bool Assis { get; private set; }
        // Tous ceux qui sont assis dans un véhicule (Pistolet : une balle les touche à travers la vitre).
        static readonly List<HommeDeMain> dansUneVoiture = new List<HommeDeMain>();
        public static IReadOnlyList<HommeDeMain> DansUneVoiture => dansUneVoiture;
        void OnDestroy() => dansUneVoiture.Remove(this);
        // Pris par une bagarre (il se bat, fuit, ou est au sol).
        public bool EnBagarre => CombattantPnj.OccupeDe(transform) || (vie && vie.EstKO);
        // Pris : il se bat, ou il parle au joueur.
        public bool Pris => EnBagarre || DialoguePnj.Parle(transform);
        // Il a perdu une bagarre (K.O.) depuis le début du vol.
        public bool Battu { get; private set; }
        public bool AuSol => vie && vie.EstKO;
        // Ses coups ont mis le joueur K.O. : il a repris le dessus.
        public void ReprendreLeDessus() { if (!AuSol) Battu = false; }

        void Start()
        {
            vie = Vie.De(this);
            // tombé, il ne se relève plus ; le lendemain matin, son corps n'est plus là (2026-11-25, Benjamin)
            vie.ResteAuSol = true;
            vie.KoDebut += () =>
            {
                Battu = true;
                temps = FindAnyObjectByType<Temps>();
                jourTombe = temps ? temps.Jour : 0;
                AssisePnj.Colliders(transform, false);   // on marche à côté de lui, on ne bute pas dans une capsule debout
            };
            // il se bat jusqu'au K.O. (2026-11-25, Benjamin : « l'autre s'est juste enfui, il doit se battre aussi »)
            CombattantPnj.De(transform).NeFuitPas = true;
        }

        Temps temps;
        int jourTombe = -1;
        public const float HeureDisparition = 6f;

        // Son corps s'en va le lendemain à partir de 6 h, dès que le joueur ne le regarde pas.
        void Update()
        {
            if (rechercheEnAttente) ChercherLeCheminEnAttente();
            if (jourTombe < 0|| !AuSol || !temps || temps.Jour <= jourTombe || temps.Heure < HeureDisparition) return;
            if (!Vu(transform.position, 60f)) gameObject.SetActive(false);
        }

        // Le joueur regarde par là, à moins de « portee » m.
        public static bool Vu(Vector3 point, float portee)
        {
            var camera = Camera.main;
            if (!camera) return false;
            var vers = point - camera.transform.position;
            return vers.magnitude < portee && Vector3.Angle(camera.transform.forward, vers) < 65f;
        }

        // Il se bat contre le joueur (s'il le peut).
        public void SeBattre(Joueur joueur)
        {
            var c = CombattantPnj.De(transform);
            if (!joueur || Assis || AuSol || c.Occupe) return;
            c.Engager(joueur.transform, joueur.GetComponent<Mains>());
        }

        // ───── Dans le véhicule ─────

        public void Asseoir(Transform vehicule, Transform assise, Transform mainGauche, Transform mainDroite)
        {
            AssisePnj.Asseoir(Corps, vehicule, assise, mainGauche, mainDroite);
            Assis = true;
            if (!dansUneVoiture.Contains(this)) dansUneVoiture.Add(this);
        }

        public void SeLever(Vector3 dehors, Vector3 face)
        {
            if (!Assis) return;
            Assis = false;
            dansUneVoiture.Remove(this);
            AssisePnj.SeLever(Corps, dehors, face);
        }

        // ───── À pied ─────

        // Jusqu'à ce point (autour des objets). Une bagarre l'interrompt : il reprend sa marche après. « arreter » : il laisse tomber.
        public IEnumerator Aller(Vector3 but, Func<bool> arreter, bool courir = false, bool toutDroit = false)
        {
            float limite = Time.time + 60f;
            while (!arreter() && Time.time < limite)
            {
                if (Pris) { yield return null; continue; }
                Ordonner(but, courir, toutDroit);
                yield return null;
                while (!arreter() && !Pris && !Corps.CheminFini && Time.time < limite) yield return null;
                if (Pris) continue;
                break;
            }
            if (!Pris)
            {
                if (!Corps.CheminFini) Corps.Arreter();
                Corps.Courir(false);
            }
        }

        // UNE RECHERCHE DE CHEMIN PAR IMAGE, tous les hommes ensemble (quatre ordres dans la même image, ou six groupes qui repartent à
        // la fois, faisaient quatre à dix A* d'un coup). Si le budget de l'image est pris, l'ordre est mémorisé : l'homme part tout droit
        // vers le but (le corps a un chemin, il n'est pas « arrivé ») et la recherche se fait dans son Update, dès qu'une image est libre.
        static int imageDeRecherche = -1;
        bool rechercheEnAttente, rechercheEnVille;
        Vector3 butEnAttente;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void OublierLaRecherche() { imageDeRecherche = -1; dansUneVoiture.Clear(); }

        void ChercherLeCheminEnAttente()
        {
            // assis, tombé ou arrêté depuis (Arreter) ou arrivé : l'ordre n'est plus à chercher
            if (Assis || AuSol || Corps.CheminFini) { rechercheEnAttente = false; return; }
            if (Pris || imageDeRecherche == Time.frameCount) return;   // (une bagarre, ou une autre recherche dans cette image : plus tard)
            rechercheEnAttente = false;
            Chercher(butEnAttente, rechercheEnVille);
        }

        // Le chemin jusqu'à « but » (par les trottoirs en ville), ou tout droit s'il n'y en a pas ; prend le budget de l'image.
        bool Chercher(Vector3 but, bool enVille)
        {
            imageDeRecherche = Time.frameCount;
            bool trouve;
            if (enVille)
            {
                var reseau = ReseauRoutier.Charge;
                trouve = Chemin.Trouver(transform.position, but, 0.35f, new[] { transform }, chemin, reseau ? reseau.CoutPieton : null);
            }
            else trouve = Chemin.Trouver(transform.position, but, 0.35f, new[] { transform }, chemin);
            if (!trouve) { chemin.Clear(); chemin.Add(but); }
            Corps.SuivreChemin(chemin);
            return trouve;
        }

        // Le budget de l'image est pris : tout droit vers le but en attendant (chemin d'un point), la recherche viendra.
        void MemoriserLaRecherche(Vector3 but, bool enVille)
        {
            rechercheEnAttente = true;
            rechercheEnVille = enVille;
            butEnAttente = but;
            chemin.Clear();
            chemin.Add(but);
            Corps.SuivreChemin(chemin);
        }

        public void Ordonner(Vector3 but, bool courir = false, bool toutDroit = false)
        {
            but.y = transform.position.y;
            Corps.Precis = true;
            Corps.Courir(courir);
            rechercheEnAttente = false;   // (un nouvel ordre remplace celui qui attendait)
            if (toutDroit) { chemin.Clear(); chemin.Add(but); Corps.SuivreChemin(chemin); }
            else if (imageDeRecherche == Time.frameCount) MemoriserLaRecherche(but, false);
            else Chercher(but, false);
        }

        // Par ces points, tout droit de l'un à l'autre (HommesEtVoitures.Autour : il contourne une voiture).
        public void Suivre(IReadOnlyList<Vector3> points, bool courir = false)
        {
            Corps.Precis = true;
            Corps.Courir(courir);
            rechercheEnAttente = false;
            chemin.Clear();
            foreach (var p in points) chemin.Add(new Vector3(p.x, transform.position.y, p.z));
            Corps.SuivreChemin(chemin);
        }

        // En ville : par les trottoirs d'abord (le coût du sol des passants, ReseauRoutier.CoutPieton ; 2026-12-03, les Hill à pied). Faux : pas
        // de chemin (il y va tout droit). (Le retour n'est plus connu quand la recherche attend une image libre : vrai alors ; personne ne s'en sert.)
        public bool MarcherEnVille(Vector3 but, bool courir = false)
        {
            but.y = transform.position.y;
            Corps.Precis = false;
            Corps.Courir(courir);
            rechercheEnAttente = false;
            if (imageDeRecherche == Time.frameCount) { MemoriserLaRecherche(but, true); return true; }
            return Chercher(but, true);
        }

        public void Regarder(Vector3 point)
        {
            if (!Pris) Corps.FaireFace(point - transform.position);
        }

        // Attendre, sans compter le temps où une bagarre le prend.
        public IEnumerator Attendre(float secondes, Func<bool> arreter)
        {
            for (float t = 0f; t < secondes && !arreter();)
            {
                if (!Pris) t += Time.deltaTime;
                yield return null;
            }
        }
    }
}
