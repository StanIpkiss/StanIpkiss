using UnityEngine;

namespace Ranch
{
    // Base de tous les acheteurs de bêtes (abattoir, boucher…) : un PNJ immobile qui n'achète que la bête
    // qu'on lui apporte (au licol ou dans la benne de la camionnette, à portée de lui).
    // [E] ouvre sa fiche : caractéristiques, calcul du prix, bouton « Vendre ». Chaque acheteur fixe son prix.
    public abstract class Acheteur : MonoBehaviour, IInteractif
    {
        [SerializeField] protected ReglagesRanch reglages;
        [SerializeField] Argent argent;
        [SerializeField] Remorque remorque;
        [SerializeField] MenuVente menu;
        [Tooltip("Prix payé par kilo pour une vache ou un veau femelle.")]
        [SerializeField] protected float prixParKgVache = 2f;
        [Tooltip("Prix payé par kilo pour un taureau ou un veau mâle.")]
        [SerializeField] protected float prixParKgTaureau = 2.5f;

        Boeuf beteAuPrixImpose;
        int prixImpose;

        // Son nom dans les phrases (« Montrer Gaston à l'abattoir »).
        public abstract string NomAffiche { get; }
        // Le titre de sa fiche de vente.
        public abstract string Titre { get; }
        // Pourquoi il ne prend pas cette bête (null : il la prend).
        public virtual string Refus(Boeuf bete) => null;
        // Ce qu'il paie pour cette bête.
        protected abstract int PrixPropose(Boeuf bete);
        // Le calcul du prix, montré sur sa fiche.
        public abstract string DetailPrix(Boeuf bete);

        // Le tableau de la fiche de vente : une ligne par caractéristique de la bête. Un acheteur exigeant
        // y ajoute une colonne par palier (voir Boucher).
        public virtual string Tableau(Boeuf bete) =>
            Ligne("Santé", $"{bete.Sante:0}") +
            Ligne("Poids", $"{bete.Poids:0} kg") +
            Ligne("Âge", $"{bete.AgeMois:0} mois") +
            Ligne("Qualité", $"{bete.Qualite:0} · {reglages.QualiteElevage(bete)}");

        protected float PrixAuKg(Boeuf bete) => bete.SexeBete == Boeuf.Sexe.Taureau ? prixParKgTaureau : prixParKgVache;
        protected static string Genre(Boeuf bete) => bete.SexeBete == Boeuf.Sexe.Taureau ? "taureau" : "vache";

        protected const string CouleurOk = CouleursTexte.Ok, CouleurManque = CouleursTexte.Manque,
            CouleurLibelle = CouleursTexte.Libelle, CouleurOr = CouleursTexte.Or;

        // Une ligne du tableau, en colonnes alignées : libellé, valeur de la bête, puis une colonne par palier.
        protected static string Ligne(string libelle, string valeur, params string[] colonnes)
        {
            var ligne = new System.Text.StringBuilder($"<color={CouleurLibelle}>{libelle}</color><pos=25%>{valeur}");
            for (int i = 0; i < colonnes.Length; i++) ligne.Append($"<pos={52 + i * 25}%>{colonnes[i]}");
            return ligne.Append('\n').ToString();
        }

        protected static string Exigence(bool remplie, string texte) =>
            $"<color={(remplie ? CouleurOk : CouleurManque)}>{texte}</color>";

        // Les liens vers la scène ne peuvent pas être sur le prefab : s'ils ne sont pas faits sur l'instance
        // (prefab glissé à la main, liens annulés…), il trouve lui-même l'argent, la remorque et la fiche de vente.
        protected virtual void Awake()
        {
            if (!argent) argent = FindAnyObjectByType<Argent>(FindObjectsInactive.Include);
            if (!remorque) remorque = FindAnyObjectByType<Remorque>(FindObjectsInactive.Include);
            if (!menu) menu = FindAnyObjectByType<MenuVente>(FindObjectsInactive.Include);
            if (!argent || !remorque || !menu)
                Debug.LogWarning($"Ranch : {name} n'a pas trouvé {(!argent ? "l'argent " : "")}{(!remorque ? "la remorque " : "")}" +
                                 $"{(!menu ? "la fiche de vente" : "")} dans la scène.", this);
        }

        // La bête menée en priorité, sinon une de la remorque.
        public Boeuf BeteApportee(Mains mains)
        {
            if (mains.BeteMenee && APortee(mains.BeteMenee)) return mains.BeteMenee;
            if (!remorque) return null;
            foreach (var bete in remorque.Betes)
                if (bete && APortee(bete)) return bete;
            return null;
        }

        // Le tutoriel fixe le prix d'une bête (le veau : 450 € ou 650 €).
        public void ImposerPrix(Boeuf bete, int prix)
        {
            beteAuPrixImpose = bete;
            prixImpose = prix;
        }

        public bool PrixEstImpose(Boeuf bete) => bete && bete == beteAuPrixImpose;
        public int Prix(Boeuf bete) => PrixEstImpose(bete) ? prixImpose : PrixPropose(bete);
        // Un prix imposé par le tutoriel passe outre ses exigences.
        public string RefusPour(Boeuf bete) => PrixEstImpose(bete) ? null : Refus(bete);

        bool APortee(Boeuf boeuf) =>
            Vector3.Distance(transform.position, boeuf.transform.position) <= reglages.rayonVente;

        public string Decrire(Mains mains, out bool peutAgir)
        {
            var bete = BeteApportee(mains);
            peutAgir = bete;
            if (!bete) return "Apporte-moi une bête à vendre";
            return $"Montrer {bete.Nom} à {NomAffiche}";
        }

        public void Interagir(Mains mains)
        {
            if (menu && BeteApportee(mains)) menu.Ouvrir(this, mains);
        }

        public void Vendre(Boeuf bete)
        {
            if (!bete || RefusPour(bete) != null) return;
            argent.Ajouter(Prix(bete));
            Destroy(bete.gameObject);
        }
    }
}
