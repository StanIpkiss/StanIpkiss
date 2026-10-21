using UnityEngine;

namespace Ranch
{
    // Le tutoriel, 2e geste : remplir le seau à la source, puis le verser dans l'abreuvoir des poules. L'abreuvoir est
    // vidé au lancement ; se débloquent la source, la barrière du poulailler et le versement dans ses abreuvoirs. Réussi
    // quand ils ont assez d'eau (et que John a fini son geste). [F9] : l'abreuvoir est rempli d'office.
    public class EtapeEauPoules : EtapeAvecStanley
    {
        [Header("L'eau")]
        [SerializeField] Poulailler poulailler;
        [Tooltip("La source de la ferme, où remplir le seau.")]
        [SerializeField] Source source;
        [Tooltip("Part de la contenance des abreuvoirs à remplir pour réussir (0,3 = 30 %).")]
        [SerializeField, Range(0.01f, 1f)] float remplissageVoulu = 0.3f;
        [Tooltip("Coché : les abreuvoirs sont vides au lancement.")]
        [SerializeField] bool viderAuDepart = true;

        void Reset()
        {
            explication = new[]
            {
                new Replique("Stanley", "Maintenant, l'eau. Remplis le seau à la source, là-bas."),
                new Replique("Stanley", "Ensuite, à l'abreuvoir des poules : ouvre le bouchon et verse le seau dedans."),
            };
            rappels = new[]
            {
                new Replique("Stanley", "La source est par là, John. Prends le seau en main."),
                new Replique("Stanley", "Va verser l'eau dans l'abreuvoir des poules."),
            };
            fin = new[] { new Replique("Stanley", "Parfait. Elles ne manqueront pas d'eau.") };
        }

        protected override void Preparer()
        {
            if (!poulailler || !viderAuDepart) return;
            foreach (var abreuvoir in poulailler.Abreuvoirs)
                if (abreuvoir) abreuvoir.Restaurer(0f);
        }

        protected override void Debloquer()
        {
            if (source) ActionsJoueur.Permettre(source);
            if (!poulailler) return;
            ActionsJoueur.Permettre(poulailler.Barriere);
            foreach (var versement in poulailler.GetComponentsInChildren<Versement>(true)) ActionsJoueur.Permettre(versement);        }

        (float eau, float capacite) Abreuvoirs
        {
            get
            {
                float eau = 0f, capacite = 0f;
                if (poulailler)
                    foreach (var abreuvoir in poulailler.Abreuvoirs)
                        if (abreuvoir)
                        {
                            eau += abreuvoir.Eau;
                            capacite += abreuvoir.Capacite;
                        }
                return (eau, capacite);
            }
        }

        protected override bool Reussie()
        {
            var (eau, capacite) = Abreuvoirs;
            // Un seau versé doit suffire : pas plus que ce qu'il contient (70 %), même si l'abreuvoir est grand.
            var seau = DansLInventaire<Seau>();
            float voulu = capacite * remplissageVoulu;
            if (seau) voulu = Mathf.Min(voulu, seau.Capacite * 0.7f);
            return capacite > 0f && eau > 0f && eau >= voulu && !mains.Occupe;
        }

        bool SeauVide
        {
            get
            {
                var seau = DansLInventaire<Seau>();
                return !seau || seau.Eau <= 0.01f;
            }
        }

        protected override string Mission => SeauVide ? "Remplir le seau à la source" : "Verser l'eau dans l'abreuvoir des poules";

        // Le seau vide : la source ; plein : l'abreuvoir.
        protected override Vector3 But
        {
            get
            {
                var seau = DansLInventaire<Seau>();
                if ((!seau || seau.Eau <= 0.01f) && source) return source.transform.position;
                if (!poulailler) return joueur.transform.position;
                foreach (var abreuvoir in poulailler.Abreuvoirs)
                    if (abreuvoir) return abreuvoir.transform.position;
                return poulailler.transform.position;
            }
        }

        protected override void Passer()
        {
            if (!poulailler) return;
            foreach (var abreuvoir in poulailler.Abreuvoirs)
                if (abreuvoir) abreuvoir.Restaurer(Mathf.Max(abreuvoir.Eau, abreuvoir.Capacite * remplissageVoulu));
        }
    }
}
