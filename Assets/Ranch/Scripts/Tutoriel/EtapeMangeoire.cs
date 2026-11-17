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

        // La mangeoire reçoit les graines du sac ; sans sac (ou pas assez dedans), le reste d'office (2026-11-17, audit : le commentaire
        // le promettait, rien n'était versé sans sac et l'étape suivante partait mangeoire vide). Les graines d'office : celles d'un sac de
        // la scène, sinon une fiche « Graines » déjà chargée.
        protected override void Passer()
        {
            if (!poulailler) return;
            var sac = DansLInventaire<SacGraines>();
            var graines = sac && sac.Graines ? sac.Graines : GrainesDOffice();
            if (!graines)
            {
                Debug.LogWarning("Ranch : tutoriel : [F9] mangeoire : aucune fiche de graines trouvée (ni sac en main, ni sac dans la scène) : mangeoire laissée vide.", this);
                return;
            }
            foreach (var mangeoire in poulailler.Mangeoires)
            {
                if (!mangeoire || !mangeoire.Accepte(graines)) continue;
                float verse = 0f;
                if (sac && sac.Graines == graines)
                {
                    verse = mangeoire.Ajouter(graines, Mathf.Min(sac.Quantite, grainesVoulues));
                    sac.RestaurerQuantite(sac.Quantite - verse);
                }
                if (verse < grainesVoulues) mangeoire.Ajouter(graines, grainesVoulues - verse);   // le reste, d'office
                break;
            }
        }

        static Nourriture GrainesDOffice()
        {
            var sac = FindAnyObjectByType<SacGraines>(FindObjectsInactive.Include);
            if (sac && sac.Graines) return sac.Graines;
            foreach (var n in Resources.FindObjectsOfTypeAll<Nourriture>())
                if (n && n.type == TypeNourriture.Graines) return n;
            return null;
        }
    }
}
