using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Base de tout rangement (coffre, armoire…) : un nombre de cases, chacune peut garder un objet de l'inventaire
    // (rangé, caché, avec ce qu'il contient). [E] ouvre son menu (MenuStockage) : on y glisse les objets entre ses
    // cases et l'inventaire du joueur. Le nom et le nombre de cases se règlent sur le prefab de chaque rangement.
    public abstract class Stockage : MonoBehaviour, IInteractif
    {
        [Tooltip("Le nom affiché (titre du menu, invite).")]
        [SerializeField] string nom = "Coffre";
        [Tooltip("Nombre d'objets qu'il peut garder (une case par objet).")]
        [SerializeField, Min(1)] int nombreCases = 6;
        [Tooltip("Dans son menu, les cases passent à la ligne au-delà de ce nombre (chaque ligne reste centrée).")]
        [SerializeField, Min(1)] int casesParLigne = 8;

        [Header("Débogage")]
        [Tooltip("Coché : le contenu est remplacé par les cases ci-dessous, au lancement et à chaque modification en Play. " +
                 "À régler sur le rangement posé dans la scène (sur le prefab, tous les rangements de ce prefab le prendraient).")]
        [SerializeField] bool deboguerCases;
        [Tooltip("Une ligne par case, dans l'ordre (au plus « Nombre Cases ») ; les cases après la dernière ligne sont vidées.")]
        [SerializeField] InventaireJoueur.CaseDebogage[] casesDebogage = new InventaireJoueur.CaseDebogage[0];
        bool debogageAAppliquer;

        static readonly List<Stockage> tous = new List<Stockage>();
        public static IReadOnlyList<Stockage> Tous => tous;

        IObjetInventaire[] cases;

        public string Nom => nom;
        public int NombreCases => Cases.Length;
        public int CasesParLigne => casesParLigne;
        // Vrai pendant que son menu est ouvert (un coffre ouvre alors son couvercle).
        public bool Ouvert { get; set; }

        IObjetInventaire[] Cases => cases ??= new IObjetInventaire[nombreCases];

        // Un rangement posé par le code (le coffre d'un véhicule sans réglage sur son prefab) : son nom et ses cases, avant tout usage.
        protected void Configurer(string nouveauNom, int nombre, int parLigne)
        {
            nom = nouveauNom;
            nombreCases = Mathf.Max(1, nombre);
            casesParLigne = Mathf.Max(1, parLigne);
            cases = null;
        }

        public int Occupees
        {
            get
            {
                int n = 0;
                foreach (var objet in Cases) if (objet != null) n++;
                return n;
            }
        }

        public IObjetInventaire Case(int i) => Cases[i];

        // Met cet objet (ou rien) dans la case i, rangé, et rend celui qui y était.
        public IObjetInventaire Remplacer(int i, IObjetInventaire objet)
        {
            var ancien = Cases[i];
            Cases[i] = objet;
            if (objet != null) { LibererPour(objet); reservees.Remove(i); }   // (rangé : sa case gardée ne l'est plus)
            objet?.Ranger();
            return ancien;
        }

        // Devant lui (son avant est +Z) : là où se tient un salarié pour s'en servir (seuls X et Z comptent).
        public Vector3 Devant => transform.TransformPoint(0f, 0f, 1f);

        // La case de cet objet (-1 : il n'y est pas), et la première case libre (-1 : plein).
        public int CaseDe(IObjetInventaire objet) => System.Array.IndexOf(Cases, objet);
        // (2026-12-03) une case RÉSERVÉE (ci-dessous) n'est pas libre
        public int CaseLibre
        {
            get
            {
                for (int i = 0; i < Cases.Length; i++) if (Cases[i] == null && !Reservee(i)) return i;
                return -1;
            }
        }

        // ───── LA CASE D'UN OBJET PRIS PAR UN SALARIÉ (2026-12-03, Benjamin : « quand un employé prend quelque chose dans un stock,
        // l'emplacement, je ne peux rien ranger dessus : il est grisé ») : elle lui reste gardée jusqu'à ce que cet objet soit rangé quelque
        // part (ici ou ailleurs), qu'il n'existe plus (un sac vide), ou que le salarié ne travaille plus pour le joueur. Le menu la grise et
        // refuse d'y poser quoi que ce soit (MenuStockage). Pas sauvé (ce que porte un salarié est sauvé dans son rangement). ─────
        readonly Dictionary<int, (Object objet, Employe qui)> reservees = new Dictionary<int, (Object, Employe)>();

        public bool Reservee(int i)
        {
            if (!reservees.TryGetValue(i, out var r)) return false;
            if (!r.objet || !r.qui || !r.qui.Recrute || Cases[i] != null) { reservees.Remove(i); return false; }
            return true;
        }

        // Qui garde cette case (null : personne).
        public Employe ReserveePar(int i) => Reservee(i) ? reservees[i].qui : null;

        public void Reserver(int i, IObjetInventaire objet, Employe qui)
        {
            if (i >= 0 && i < Cases.Length && objet is Object o && o) reservees[i] = (o, qui);
        }

        // La case où ranger cet objet : celle qui lui est gardée d'abord, sinon une case libre (-1 : plein).
        public int CaseLibrePour(IObjetInventaire objet)
        {
            if (objet is Object o && o)
                foreach (var r in reservees)
                    if (r.Value.objet == o && Cases[r.Key] == null) return r.Key;
            return CaseLibre;
        }

        static void LibererPour(IObjetInventaire objet)
        {
            if (!(objet is Object o) || !o) return;
            foreach (var st in tous)
            {
                if (!st || st.reservees.Count == 0) continue;
                var aRetirer = new List<int>();
                foreach (var r in st.reservees) if (r.Value.objet == o) aRetirer.Add(r.Key);
                foreach (int k in aRetirer) st.reservees.Remove(k);
            }
        }

        public bool Contient(TypeObjet type)
        {
            foreach (var objet in Cases) if (objet != null && objet.Type == type) return true;
            return false;
        }

        protected virtual void OnEnable() => tous.Add(this);
        protected virtual void OnDisable() => tous.Remove(this);

        // ───── Débogage : remplir le rangement depuis l'inspecteur ─────

        // Modifié en Play : appliqué à l'image suivante (créer des objets est interdit ici).
        protected virtual void OnValidate()
        {
            if (Application.isPlaying && deboguerCases) debogageAAppliquer = true;
        }

        protected virtual void Start() => debogageAAppliquer = deboguerCases;

        protected virtual void Update()
        {
            if (debogageAAppliquer) AppliquerDebogage();
        }

        // Chaque case garde son objet s'il est déjà du bon type, sinon en reçoit un neuf (fabriqué par l'inventaire du
        // joueur, qui a les modèles) ; une case non cochée est vidée. Ce qui est retiré reste rangé (caché).
        void AppliquerDebogage()
        {
            debogageAAppliquer = false;
            var inventaire = FindAnyObjectByType<InventaireJoueur>();
            if (!inventaire)
            {
                Debug.LogWarning($"Ranch : {name} (débogage) : pas d'inventaire du joueur dans la scène pour fabriquer les objets.", this);
                return;
            }
            for (int i = 0; i < Cases.Length; i++)
            {
                if (i >= casesDebogage.Length)
                {
                    Cases[i] = null;
                    continue;
                }
                var voulu = casesDebogage[i];
                if (!voulu.occupee)
                {
                    Cases[i] = null;
                    continue;
                }
                if (voulu.objet == TypeObjet.Terrain)
                {
                    Debug.LogWarning($"Ranch : {name} (débogage) : un terrain ne va pas dans un rangement (il s'installe depuis le PC).", this);
                    Cases[i] = null;
                    continue;
                }
                var objet = Cases[i] != null && Cases[i].Type == voulu.objet ? Cases[i] : inventaire.Nouveau(voulu.objet);
                if (objet == null)
                {
                    Debug.LogWarning($"Ranch : {name} (débogage) : « {ObjetAPoser.Nom(voulu.objet)} » n'a pas pu être fabriqué (pas de modèle dans la scène).", this);
                    continue;
                }
                InventaireJoueur.Remplir(objet, voulu.remplissage);
                Remplacer(i, objet);
            }
        }

        public virtual string Decrire(Mains mains, out bool peutAgir)
        {
            peutAgir = false;
            if (mains.BeteMenee) return $"Les mains sont prises par le licol de {mains.BeteMenee.Nom}";
            if (mains.Brouette) return mains.LibererBrouette;
            peutAgir = true;
            var pose = GetComponent<CoffrePose>();
            return $"Ouvrir : {nom} ({Occupees}/{NombreCases})" + (pose && pose.Videe ? $"    [{CoffrePose.ToucheRamasser}] Ramasser (vide)" : "");
        }

        public virtual void Interagir(Mains mains) => MenuStockage.Ouvrir(this, mains);
    }
}
