using UnityEngine;

namespace Ranch
{
    // La VIE d'un combattant (Docs/Combat.md ; 2026-11-14, Benjamin : « le PNJ doit vraiment se battre, donc il faut un système de combat ;
    // le joueur peut attaquer aussi avec ses poings » ; validé : K.O. sans mort aux poings, garde au clic droit). Sur le joueur et sur chaque
    // PNJ qui se bat (posée toute seule : Vie.De).
    //  - Encaisser(dégâts, frappeur) : moins avec la GARDE levée (ReglagesRanch.reductionGarde) ; à 0 : K.O. (au sol `dureeKO`), puis il
    //    se relève avec une partie de sa vie ; on ne meurt pas aux poings.
    //  - Elle remonte toute seule quand on ne prend plus de coups (`regenVie` par seconde, après `delaiRegenVie`) ; plus lentement pour
    //    le joueur (`regenJoueur`) et pour ses hommes de main (`regenHommes`).
    public class Vie : MonoBehaviour
    {
        [Tooltip("Vie pleine.")]
        [SerializeField, Min(1f)] float maximum = 100f;

        [Header("Lecture (en Play)")]
        [SerializeField] float valeur = -1f;
        [SerializeField] bool ko;

        float dernierCoup = -100f, finKO;

        public float Maximum => maximum;
        public float Valeur => valeur < 0f ? maximum : valeur;
        public float Part => Valeur / maximum;
        public bool EstKO => ko;
        // Tombé, il ne se relève plus (les hommes des Hill : HommeDeMain ; 2026-11-25). Faux : K.O. `dureeKO`, comme tout le monde.
        public bool ResteAuSol { get; set; }
        // Jusqu'où elle remonte toute seule (part ; blessé gravement : moins).
        public float RemonteJusqua { get; set; } = 1f;
        // Garde levée (le joueur : clic droit tenu ; un PNJ : son combat).
        public bool Garde { get; set; }
        public float DernierCoup => dernierCoup;

        // Il a pris un coup (dégâts réels, frappeur) ; il tombe K.O. ; il se relève.
        public event System.Action<float, Transform> Touche;
        public event System.Action KoDebut, KoFin;

        static ReglagesRanch R => ReglagesRanch.Charges;

        public static Vie De(Component c)
        {
            if (!c) return null;
            var v = c.GetComponentInParent<Vie>();
            if (v) return v;
            var racine = c.GetComponentInParent<Joueur>() ? c.GetComponentInParent<Joueur>().transform : DialoguePnj.RacineDe(c.transform);
            v = racine.GetComponent<Vie>();
            if (!v) v = racine.gameObject.AddComponent<Vie>();   // (pas « ?? » : un composant absent est un faux null)
            return v;
        }

        void Awake()
        {
            if (valeur < 0f) valeur = maximum;
            joueur = GetComponentInParent<Joueur>();
        }
        bool joueur;

        // MORT (2026-11-30, l'arme de poing ; Benjamin : « ça tue ») : un coup MORTEL (une balle) qui met la vie à 0 tue ; il ne se relève
        // jamais (le corps reste au sol). Les poings ne tuent pas (K.O.). Une balle sur quelqu'un déjà K.O. le tue aussi.
        public bool Mort { get; private set; }
        public event System.Action Meurt;

        public void Encaisser(float degats, Transform frappeur, bool mortel = false)
        {
            if (Mort || degats <= 0f || (ko && !mortel)) return;
            if (Garde && !mortel) degats *= 1f - (R ? R.reductionGarde : 0.7f);
            valeur = Mathf.Max(0f, Valeur - degats);
            dernierCoup = Time.time;
            Touche?.Invoke(degats, frappeur);
            DialoguePnj.Combat(transform.position, $"{name} touché");   // un combat près du joueur coupe la conversation (2026-11-30)
            if (valeur <= 0f)
            {
                bool etaitKO = ko;
                ko = true;
                Garde = false;
                finKO = Time.time + (R ? R.dureeKO : 6f);
                if (mortel) { Mort = true; ResteAuSol = true; }
                if (!etaitKO) KoDebut?.Invoke();
                if (Mort) Meurt?.Invoke();
            }
        }

        void Update()
        {
            if (ko)
            {
                if (ResteAuSol || Time.time < finKO) return;
                ko = false;
                valeur = maximum * 0.35f;   // il se relève, sonné
                dernierCoup = Time.time;
                KoFin?.Invoke();
                return;
            }
            // elle remonte quand on ne prend plus de coups
            if (Valeur >= maximum * RemonteJusqua) return;
            float delai = R ? R.delaiRegenVie : 8f, vitesse = R ? R.regenVie : 5f;
            if (R && joueur) { delai = R.delaiRegenJoueur; vitesse = R.regenJoueur; }
            else if (R && HommeDeMain.Ami(transform)) { delai = R.delaiRegenHommes; vitesse = R.regenHommes; }
            if (Time.time - dernierCoup > delai) valeur = Mathf.Min(maximum * RemonteJusqua, Valeur + vitesse * Time.deltaTime);
        }

        // Essai : la vie pleine, debout.
        public void Remettre()
        {
            if (Mort) { Mort = false; ResteAuSol = false; }
            ko = false;
            valeur = maximum;
            RemonteJusqua = 1f;
            Garde = false;
        }
    }
}
