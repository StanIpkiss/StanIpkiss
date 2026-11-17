using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Un PNJ qui FAIT SA VIE dehors (2026-11-14, Benjamin : « ajoute un PNJ qui fait sa vie, et s'il voit le joueur il passe un coup de
    // fil ») : il se promène autour de son point de départ, s'arrête un moment, repart. Dans le quartier résidentiel, il va d'un trottoir
    // de maison à un autre ; ailleurs, vers un point libre au hasard autour de son départ. Il ne fait que donner des ordres à son corps
    // (CorpsPnj : la marche, les virages, le sol) ; le chemin passe par Chemin (A*, comme les employés et les commerçants). Témoin
    // (TemoinPnj) : posé avec lui ; pendant un appel ou une conversation, sa promenade attend.
    // C'est un FIGURANT sans maison : celui posé par le vol des Reed près de la voiture, ceux de la scène d'essai des témoins.
    // (2026-11-17, Benjamin : « le promeneur ne doit plus disparaître ») : il ne rentre plus « chez lui » le soir pour y devenir
    // invisible. Un promeneur qui doit avoir une maison devient un habitant (CerveauPnj : « Commerçant et promeneur : en faire des
    // habitants ») : s'il a un cerveau, cette promenade se coupe (le cerveau décide, flâner compris).
    public class FlanerPnj : MonoBehaviour
    {
        [Tooltip("Il se promène jusqu'à cette distance (m) de son point de départ. (Devenu habitant : recopié dans « Rayon Flaner » de son cerveau.)")]
        [SerializeField] float rayonPromenade = 45f;
        [Tooltip("Il ne va pas plus près que ça (m) : une vraie promenade, pas trois pas.")]
        [SerializeField] float distanceMin = 8f;
        [Tooltip("Arrivé, il reste là ce temps (s), tiré entre les deux.")]
        [SerializeField] Vector2 pause = new Vector2(4f, 12f);
        [Tooltip("Rayon de son corps pour le calcul du chemin (A*).")]
        [SerializeField] float rayon = 0.3f;

        // (Ses heures du soir ne servent plus au figurant, qui ne rentre plus se cacher : elles sont gardées pour l'outil qui en fait
        // un habitant, qui les recopie dans le créneau « Dormir » de sa maison : ce sont les réglages de Benjamin.)
        [Header("Le soir (seulement quand il devient habitant)")]
        [Tooltip("Heure du jeu où il rentre chez lui : recopiée par « Commerçant et promeneur : en faire des habitants » comme début du créneau « Dormir » de sa maison.")]
        [SerializeField] float heureRentree = 20.5f;
        [Tooltip("Heure du jeu où il ressort : fin du créneau « Dormir » de sa maison (même outil).")]
        [SerializeField] float heureSortie = 7f;

        [Header("Lecture (en Play)")]
        [SerializeField] string activite;

        Vector3 depart;
        float finPause;
        bool enRoute;
        Transform[] ignores;
        readonly List<Vector3> chemin = new List<Vector3>();
        CorpsPnj corps;
        CorpsPnj Corps => corps ? corps : corps = CorpsPnj.De(transform);

        public float RayonPromenade => rayonPromenade;
        public float HeureRentree => heureRentree;
        public float HeureSortie => heureSortie;

        void Start()
        {
            // un habitant (cerveau) : c'est lui qui décide, la promenade est l'une de ses actions (flâner)
            if (GetComponent<CerveauPnj>()) { enabled = false; return; }
            depart = transform.position;
            ignores = new[] { transform };
            if (!GetComponentInChildren<TemoinPnj>()) gameObject.AddComponent<TemoinPnj>();
            finPause = Time.time + Random.Range(0.5f, 3f);
        }

        void Update()
        {
            if (Corps.Suspendu || TemoinPnj.OccupeDe(transform) || DialoguePnj.Parle(transform)) return;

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
