using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Un PNJ qui FAIT SA VIE dehors (2026-11-14, Benjamin : « ajoute un PNJ qui fait sa vie, et s'il voit le joueur il passe un coup de
    // fil ») : il se promène autour de chez lui, s'arrête un moment, repart. Dans le quartier résidentiel, il va d'un trottoir de maison à
    // un autre ; ailleurs, vers un point libre au hasard autour de son départ. Il ne fait que donner des ordres à son corps (CorpsPnj : la
    // marche, les virages, le sol) ; le chemin passe par Chemin (A*, comme les employés et les commerçants). Témoin (TemoinPnj) : posé avec
    // lui ; pendant un appel ou une conversation, sa promenade attend.
    // LE SOIR (2026-11-14, Benjamin : « les habitants sont chez eux le soir, pas tous ») : à `heureRentree`, il rentre chez lui (la maison
    // la plus proche de son départ), passe la porte et n'est plus là (ni vu, ni témoin) jusqu'à `heureSortie` ; chaque soir, il a
    // `chanceDehorsLeSoir` de rester dehors.
    public class FlanerPnj : MonoBehaviour
    {
        [Tooltip("Il se promène jusqu'à cette distance (m) de son point de départ.")]
        [SerializeField] float rayonPromenade = 45f;
        [Tooltip("Il ne va pas plus près que ça (m) : une vraie promenade, pas trois pas.")]
        [SerializeField] float distanceMin = 8f;
        [Tooltip("Arrivé, il reste là ce temps (s), tiré entre les deux.")]
        [SerializeField] Vector2 pause = new Vector2(4f, 12f);
        [Tooltip("Rayon de son corps pour le calcul du chemin (A*).")]
        [SerializeField] float rayon = 0.3f;

        [Header("Le soir, chez lui")]
        [Tooltip("Heure du jeu où il rentre chez lui.")]
        [SerializeField] float heureRentree = 20.5f;
        [Tooltip("Heure du jeu où il ressort.")]
        [SerializeField] float heureSortie = 7f;
        [Tooltip("Chance (0 à 1), chaque soir, qu'il reste dehors quand même.")]
        [SerializeField, Range(0f, 1f)] float chanceDehorsLeSoir = 0.3f;

        [Header("Lecture (en Play)")]
        [SerializeField] string activite;

        Vector3 depart, porte;
        float finPause;
        bool enRoute, rentre, cache, dehorsCeSoir;
        int soirTire = -1;
        Transform[] ignores;
        Temps temps;
        readonly List<Vector3> chemin = new List<Vector3>();
        CorpsPnj corps;
        CorpsPnj Corps => corps ? corps : corps = CorpsPnj.De(transform);

        void Start()
        {
            depart = transform.position;
            ignores = new[] { transform };
            temps = FindAnyObjectByType<Temps>();
            if (!GetComponentInChildren<TemoinPnj>()) gameObject.AddComponent<TemoinPnj>();
            finPause = Time.time + Random.Range(0.5f, 3f);
            // chez lui : la maison du quartier la plus proche de son départ (sinon : son départ)
            porte = depart;
            float meilleur = float.MaxValue;
            foreach (var lot in QuartierResidentiel.Lots())
            {
                float d = (lot.position - depart).sqrMagnitude;
                if (d < meilleur) { meilleur = d; porte = QuartierResidentiel.DevantPorte(lot); }
            }
        }

        // Le soir (de heureRentree à heureSortie) ; le soir tiré (dedans ou dehors) change chaque jour.
        bool Soir(out bool dedans)
        {
            dedans = false;
            if (!temps) return false;
            float h = temps.Heure % 24f;
            bool soir = h >= heureRentree || h < heureSortie;
            if (!soir) return false;
            int numero = h >= heureRentree ? temps.Jour : temps.Jour - 1;   // après minuit : toujours le soir d'avant
            if (numero != soirTire)
            {
                soirTire = numero;
                dehorsCeSoir = Random.value < chanceDehorsLeSoir;
            }
            dedans = !dehorsCeSoir;
            return true;
        }

        void Update()
        {
            if (Corps.Suspendu || TemoinPnj.OccupeDe(transform) || DialoguePnj.Parle(transform)) return;

            Soir(out bool dedans);
            if (dedans) { Rentrer(); return; }
            if (cache) Sortir();

            if (enRoute)
            {
                if (!Corps.Arrive) return;
                enRoute = false;
                finPause = Time.time + Random.Range(pause.x, pause.y);
                activite = "s'arrête un moment";
                return;
            }
            if (Time.time < finPause) return;
            if (ChoisirBut(out var but))
            {
                Corps.SuivreChemin(chemin);
                enRoute = true;
                activite = "se promène";
            }
            else finPause = Time.time + 2f;   // rien de libre : il réessaie un peu plus tard
        }

        // Il marche jusqu'à sa porte, puis n'est plus là.
        void Rentrer()
        {
            if (cache) return;
            if (!rentre)
            {
                rentre = true;
                enRoute = false;
                chemin.Clear();
                if (!Chemin.Trouver(transform.position, porte, rayon, ignores, chemin)) { chemin.Clear(); chemin.Add(porte); }
                Corps.SuivreChemin(chemin);
                activite = "rentre chez lui";
                return;
            }
            if (!Corps.Arrive) return;
            Cacher(true);
            activite = "chez lui";
        }

        // Le matin (ou un soir où il ressort) : il sort de chez lui, devant sa porte.
        void Sortir()
        {
            Cacher(false);
            rentre = false;
            finPause = Time.time + Random.Range(1f, 4f);
            activite = "sort de chez lui";
        }

        // Dedans : ni vu (rendus), ni touché (colliders), ni témoin.
        void Cacher(bool oui)
        {
            cache = oui;
            foreach (var r in GetComponentsInChildren<Renderer>(true)) r.enabled = !oui;
            foreach (var c in GetComponentsInChildren<Collider>(true)) c.enabled = !oui;
            foreach (var t in GetComponentsInChildren<TemoinPnj>(true)) t.enabled = !oui;
        }

        // Un but : le trottoir d'une maison du quartier (s'il y en a autour), sinon un point libre au hasard ; et un chemin pour y aller.
        bool ChoisirBut(out Vector3 but)
        {
            var trottoirs = new List<Vector3>();
            foreach (var lot in QuartierResidentiel.Lots())
            {
                var p = QuartierResidentiel.Trottoir(lot);
                if (Plat(p - depart) <= rayonPromenade && Plat(p - transform.position) >= distanceMin) trottoirs.Add(p);
            }
            for (int essai = 0; essai < 6; essai++)
            {
                if (trottoirs.Count > 0) but = trottoirs[Random.Range(0, trottoirs.Count)];
                else
                {
                    var c = Random.insideUnitCircle * rayonPromenade;
                    but = QuartierResidentiel.AuSol(depart + new Vector3(c.x, 0f, c.y), depart.y);
                    if (Plat(but - transform.position) < distanceMin) continue;
                }
                if (!Chemin.Libre(but, rayon, ignores)) continue;
                chemin.Clear();
                if (Chemin.Trouver(transform.position, but, rayon, ignores, chemin) && chemin.Count > 0) return true;
            }
            but = transform.position;
            return false;
        }

        static float Plat(Vector3 v) => Vector3.ProjectOnPlane(v, Vector3.up).magnitude;
    }
}
