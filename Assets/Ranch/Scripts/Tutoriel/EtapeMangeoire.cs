using UnityEngine;

namespace Ranch
{
    // Le tutoriel, 1er geste : remplir la mangeoire du poulailler avec le sac de graines. La mangeoire est vidée au
    // lancement ; se débloquent la barrière du poulailler et le remplissage de ses mangeoires. Réussi quand elles ont
    // reçu assez de graines (et que John a fini son geste). [F9] : la mangeoire est remplie d'office.
    public class EtapeMangeoire : EtapeAvecStanley
    {
        [Header("La mangeoire")]
        [SerializeField] Poulailler poulailler;
        [Tooltip("Kilos de graines à mettre dans les mangeoires pour réussir.")]
        [SerializeField, Min(0.01f)] float grainesVoulues = 0.5f;
        [Tooltip("Coché : les mangeoires sont vides au lancement (il faut vraiment les remplir).")]
        [SerializeField] bool viderAuDepart = true;

        void Reset()
        {
            explication = new[]
            {
                new Replique("Stanley", "Les poules ont faim. Entre dans le poulailler et remplis la mangeoire avec le sac de graines."),
                new Replique("Stanley", "Prends le sac en main, et vas-y doucement : il faut couper le haut du sac avant de verser."),
            };
            rappels = new[]
            {
                new Replique("Stanley", "La mangeoire est dans le poulailler, John."),
                new Replique("Stanley", "Prends le sac de graines en main et remplis la mangeoire."),
            };
            fin = new[] { new Replique("Stanley", "Voilà. Regarde-les, elles se jettent dessus.") };
        }

        protected override void Preparer()
        {
            if (!poulailler || !viderAuDepart) return;
            foreach (var mangeoire in poulailler.Mangeoires)
                if (mangeoire) mangeoire.Retirer(mangeoire.Contenance);
        }

        protected override void Debloquer()
        {
            if (!poulailler) return;
            ActionsJoueur.Permettre(poulailler.Barriere);
            foreach (var remplissage in poulailler.GetComponentsInChildren<RemplissageMangeoire>(true)) ActionsJoueur.Permettre(remplissage);
        }

        float Graines
        {
            get
            {
                float total = 0f;
                if (poulailler)
                    foreach (var mangeoire in poulailler.Mangeoires)
                        if (mangeoire) total += mangeoire.Contenu.quantite;
                return total;
            }
        }

        // Assez de graines (au plus 90 % de ce que les mangeoires peuvent tenir, si elles sont petites).
        protected override bool Reussie()
        {
            if (!poulailler) return false;
            float contenance = 0f;
            foreach (var mangeoire in poulailler.Mangeoires)
                if (mangeoire) contenance += mangeoire.Contenance;
            return Graines >= Mathf.Min(grainesVoulues, contenance * 0.9f) && Graines > 0f && !mains.Occupe;
        }

        protected override string Mission => "Remplir la mangeoire des poules";

        protected override Vector3 But
        {
            get
            {
                if (!poulailler) return joueur.transform.position;
                foreach (var mangeoire in poulailler.Mangeoires)
                    if (mangeoire) return mangeoire.transform.position;
                return poulailler.transform.position;
            }
        }

        // La mangeoire reçoit les graines du sac (ou d'office, sans sac).
        protected override void Passer()
        {
            if (!poulailler) return;
            var sac = DansLInventaire<SacGraines>();
            foreach (var mangeoire in poulailler.Mangeoires)
            {
                if (!mangeoire || !sac || !sac.Graines) continue;
                float verse = mangeoire.Ajouter(sac.Graines, Mathf.Min(sac.Quantite, grainesVoulues));
                sac.RestaurerQuantite(sac.Quantite - verse);
                break;
            }
        }
    }
}
