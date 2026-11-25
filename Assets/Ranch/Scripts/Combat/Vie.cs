using UnityEngine;

namespace Ranch
{
    // La VIE d'un combattant (Docs/Combat.md ; 2026-11-14, Benjamin : « le PNJ doit vraiment se battre, donc il faut un système de combat ;
    // le joueur peut attaquer aussi avec ses poings » ; validé : K.O. sans mort aux poings, garde au clic droit). Sur le joueur et sur chaque
    // PNJ qui se bat (posée toute seule : Vie.De).
    //  - Encaisser(dégâts, frappeur) : moins avec la GARDE levée (ReglagesRanch.reductionGarde) ; à 0 : K.O. (au sol `dureeKO`), puis il
    //    se relève avec une partie de sa vie ; on ne meurt pas aux poings.
    //  - Elle remonte toute seule quand on ne prend plus de coups (`regenVie` par seconde, après `delaiRegenVie`).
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
        }

        public void Encaisser(float degats, Transform frappeur)
        {
            if (ko || degats <= 0f) return;
            if (Garde) degats *= 1f - (R ? R.reductionGarde : 0.7f);
            valeur = Mathf.Max(0f, Valeur - degats);
            dernierCoup = Time.time;
            Touche?.Invoke(degats, frappeur);
            if (valeur <= 0f)
            {
                ko = true;
                Garde = false;
                finKO = Time.time + (R ? R.dureeKO : 6f);
                KoDebut?.Invoke();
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
            float delai = R ? R.delaiRegenVie : 8f;
            if (Valeur < maximum && Time.time - dernierCoup > delai)
                valeur = Mathf.Min(maximum, Valeur + (R ? R.regenVie : 5f) * Time.deltaTime);
        }

        // Essai : la vie pleine, debout.
        public void Remettre()
        {
            ko = false;
            valeur = maximum;
            Garde = false;
        }
    }
}
