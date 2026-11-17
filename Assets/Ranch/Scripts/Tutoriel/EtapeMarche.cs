using System.Collections;
using UnityEngine;

namespace Ranch
{
    // Le tutoriel, après le panier plein : Stanley accompagne John chez le marchand (Reed Feed & Supply, en ville) pour
    // vendre les œufs, dans sa camionnette. John conduit, Stanley monte côté passager (la camionnette ne part pas sans
    // lui). La zone du tutoriel ne laisse aller que de la ferme au magasin, par la route. Arrivés, John va vendre les
    // œufs au marchand (débloqué à ce moment). Réussi quand le panier est vide. [F9] : les œufs sont vendus d'office.
    public class EtapeMarche : EtapeEnCamionnette
    {
        [Header("Le marché")]
        [Tooltip("Le marchand qui rachète les œufs (son VendeurMenu, qu'on débloque à l'arrivée).")]
        [SerializeField] VendeurMenu marchand;
        [Tooltip("La zone où John peut aller (la cour et la route jusqu'au magasin), activée pendant l'étape.")]
        [SerializeField] ZoneTutoriel zone;
        [Tooltip("Arrivés : la camionnette (ou John) est à moins de ces mètres du marchand.")]
        [SerializeField, Min(1f)] float distanceMarchand = 25f;

        [Header("Répliques du trajet")]
        [Tooltip("En route (elles passent seules).")]
        [SerializeField] Replique[] enRoute =
        {
            new Replique("Stanley", "Prends la route jusqu'en ville, puis Main Street. Le magasin des Reed est sur 2nd Street."),
            new Replique("Stanley", "Le vieux Reed tient le magasin d'aliments depuis toujours. Lui, au moins, il paie le juste prix."),
        };
        [Tooltip("Arrivés au magasin : John va vendre les œufs.")]
        [SerializeField] Replique[] arrivee =
        {
            new Replique("Stanley", "C'est ici. Va voir Reed et vends-lui les œufs. Je t'attends."),
        };
        [Tooltip("Arrivés, John ne va pas voir le marchand.")]
        [SerializeField] Replique[] rappelsVente =
        {
            new Replique("Stanley", "Reed est juste là, devant son magasin."),
            new Replique("Stanley", "Va lui vendre les œufs, John."),
        };

        bool arrives;

        [Header("En ville pour les ACHATS (2026-11-17)")]
        [Tooltip("Coché (Benjamin : « Stanley dit : prends le pick-up, on va en ville acheter les trucs ») : le trajet ne sert plus à vendre des " +
                 "œufs ; l'étape finit quand ils sont arrivés et descendus, les achats suivent (EtapeAchat). Décoché : l'ancien marché (vendre les œufs).")]
        [SerializeField] bool achats;
        [Tooltip("Achats : euros donnés à John au départ (110 : seau, panier, sac, poule) ; l'inventaire est vidé d'abord.")]
        [SerializeField, Min(0)] int argentRecu;

        void Reset()
        {
            explication = new[]
            {
                new Replique("Stanley", "Six œufs, un panier plein. On va les vendre en ville, chez Reed."),
                new Replique("Stanley", "Prends la camionnette, je monte avec toi."),
            };
            rappels = new[]
            {
                new Replique("Stanley", "Le magasin, c'est par la route, en ville."),
                new Replique("Stanley", "On va chez Reed, John. Suis la route."),
            };
            fin = new[] { new Replique("Stanley", "Trente euros. Pas de quoi rembourser les Hill, mais c'est un début.") };
        }

        protected override void Debloquer()
        {
            if (camionnette) ActionsJoueur.Permettre(camionnette);
            if (achats)
            {
                // tout est permis (les boutiques, les objets achetés) ; John part de zéro avec l'argent des achats
                ActionsJoueur.ToutPermettre();
                ViderLInventaire();
                if (argentRecu > 0)
                {
                    Argent.Preter(argentRecu);
                    mains.Inventaire.Annoncer($"Tu reçois {argentRecu} €");
                }
            }
            if (zone)
            {
                zone.SuivreLesRoutes = true;   // par les vraies routes (pas les points du plan d'avant la refonte)
                zone.enabled = true;
            }
        }

        protected override bool Arrives => arrives;
        bool PresDuMarchand => marchand && DistanceAPlat(PositionDeJohn, marchand.transform.position) < distanceMarchand;

        int OeufsAuPanier
        {
            get
            {
                int total = 0;
                foreach (var objet in mains.Inventaire.Cases)
                    if (objet is Panier panier) total += panier.Oeufs;
                return total;
            }
        }

        // Achats : arrivés, John est descendu ; Stanley l'attend dans le pick-up (2026-11-17, Benjamin : « Stanley sort et reste là-bas, il
        // ne bouge plus » : il suit maintenant le pick-up d'un magasin à l'autre, et le retour le trouve à bord).
        protected override bool Reussie() => achats ? arrives && !AuVolant : OeufsAuPanier == 0 && !mains.Occupe;
        protected override bool StanleyDescendALArrivee => !achats;
        protected override string Mission =>
            !arrives && !EnRouteEnsemble ? "Prendre la camionnette avec Stanley"
            : !arrives ? (achats ? "Aller en ville avec Stanley" : "Aller chez Reed Feed & Supply, en ville")
            : achats ? "Descendre du pick-up"
            : $"Vendre les œufs à Reed ({OeufsAuPanier} œuf{(OeufsAuPanier > 1 ? "s" : "")})";

        // D'abord la camionnette (tant que John n'est pas au volant avec Stanley), puis le marchand.
        protected override Vector3 But =>
            camionnette && !arrives && !EnRouteEnsemble ? camionnette.transform.position
            : marchand ? marchand.transform.position : transform.position;

        protected override IEnumerator Deroulement()
        {
            // Stanley part tout de suite vers la portière passager ; John prend le volant (la camionnette l'attend).
            yield return PartirEnCamionnette(explication);

            // La route : Stanley guide ; s'il va ailleurs, il le rappelle.
            yield return Dire(enRoute, () => true, stopSi: () => PresDuMarchand);
            ui.Taire();
            yield return AttendreEnRappelant(() => PresDuMarchand, rappels, () => But, direction: false);
            arrives = true;
            ui.Taire();

            // Les achats : Stanley le dit, ils descendent (il descend avec John), les étapes d'achat suivent.
            if (achats)
            {
                yield return Dire(arrivee, () => true, stopSi: Reussie);
                ui.Taire();
                yield return new WaitUntil(Reussie);
                if (zone) zone.enabled = false;
                yield break;
            }

            // Au magasin : le marchand se débloque, John va lui vendre les œufs.
            if (marchand) ActionsJoueur.Permettre(marchand);
            yield return Dire(arrivee, () => true, stopSi: Reussie);
            ui.Taire();
            yield return AttendreEnRappelant(Reussie, rappelsVente, () => But);
            ui.Taire();
            yield return Dire(fin, () => true);
            if (zone) zone.enabled = false;
        }

        // Passer : tout est comme à la fin de l'étape. La camionnette est garée devant chez Reed, John à côté (côté
        // conducteur), Stanley descendu à sa portière, et les œufs sont vendus (au prix du marchand, comme au magasin).
        protected override void Passer()
        {
            GarerEtDescendre(parking, descendreStanley: !achats);
            arrives = true;
            if (achats)
            {
                if (zone) zone.enabled = false;
                return;
            }

            int vendus = 0;
            foreach (var objet in mains.Inventaire.Cases)
                if (objet is Panier panier)
                    while (panier.RetirerOeuf()) vendus++;
            if (vendus > 0) Argent.Ajouter(vendus * PrixOeuf);
            if (marchand) ActionsJoueur.Permettre(marchand);
            if (zone) zone.enabled = false;
        }

        [Tooltip("Où la camionnette est garée quand on passe l'étape avec [F9] (devant le magasin des Reed).")]
        [SerializeField] Transform parking;
        [Tooltip("Prix d'un œuf quand on passe l'étape avec [F9] (celui du magasin : ReglagesRanch.prixOeuf).")]
        [SerializeField] ReglagesRanch reglagesPrix;
        int PrixOeuf => reglagesPrix ? reglagesPrix.prixOeuf : 5;
    }
}
