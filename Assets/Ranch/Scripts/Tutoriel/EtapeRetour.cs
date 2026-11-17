using System.Collections;
using UnityEngine;

namespace Ranch
{
    // Le tutoriel, après la vente des œufs : John et Stanley rentrent à la ferme dans la camionnette (John conduit,
    // Stanley à côté ; la zone ne laisse aller que par la route). Arrivés dans la cour, ils descendent et Stanley monte
    // sous le porche ; l'étape est finie quand John l'y rejoint. [F9] : la camionnette est garée dans la cour, Stanley
    // devant sa porte.
    public class EtapeRetour : EtapeEnCamionnette
    {
        [Header("Le retour")]
        [Tooltip("La zone où John peut aller (la route du magasin à la ferme), activée pendant le trajet.")]
        [SerializeField] ZoneTutoriel zone;
        [Tooltip("La cour de la ferme : arrivés quand la camionnette est à moins de « distanceCour » mètres de ce point.")]
        [SerializeField] Transform cour;
        [SerializeField, Min(1f)] float distanceCour = 18f;
        [Tooltip("Le bas des marches du porche, puis la place de Stanley devant sa porte.")]
        [SerializeField] Transform piedDesMarches;
        [SerializeField] Transform devantLaPorte;
        [Tooltip("Où la camionnette est garée quand on passe l'étape avec [F9].")]
        [SerializeField] Transform parking;

        [Header("Répliques du retour")]
        [Tooltip("En route (elles passent seules).")]
        [SerializeField] Replique[] enRoute =
        {
            new Replique("Stanley", "Tu t'es bien débrouillé, fiston. Ta mère aurait été fière de toi."),
            new Replique("Stanley", "C'est la fin du mois… Les Hill ne vont pas tarder à passer."),
        };
        [Tooltip("Arrivés dans la cour.")]
        [SerializeField] Replique[] arrivee = { new Replique("Stanley", "Gare-toi là. Viens, on va se poser un peu sous le porche.") };
        [Tooltip("Arrivés, John reste au volant.")]
        [SerializeField] Replique[] rappelsDescendre = { new Replique("Stanley", "On est arrivés, John. Descends.") };
        [Tooltip("Stanley est sous le porche et John ne vient pas.")]
        [SerializeField] Replique[] rappelsPorche =
        {
            new Replique("Stanley", "Viens sous le porche, John."),
            new Replique("Stanley", "Allez, viens t'asseoir un peu."),
        };

        bool arrives, auPorche;

        void Reset()
        {
            explication = new[] { new Replique("Stanley", "Allez, on rentre. Reprends le volant.") };
            rappels = new[]
            {
                new Replique("Stanley", "La ferme, c'est par la route, John."),
                new Replique("Stanley", "On rentre à la maison, fiston."),
            };
        }

        protected override void Debloquer()
        {
            if (camionnette) ActionsJoueur.Permettre(camionnette);
            if (zone)
            {
                zone.SuivreLesRoutes = true;   // par les vraies routes (pas les points du plan d'avant la refonte)
                zone.enabled = true;
            }
        }

        protected override bool Arrives => arrives;
        bool DansLaCour => cour && DistanceAPlat(PositionDeJohn, cour.position) < distanceCour;
        protected override bool Reussie() => auPorche && PresDeStanley(DistanceBut);

        protected override string Mission =>
            // la poule achetée dans les bras AVANT de partir : on ne peut pas conduire avec, elle va dans la benne (une fois arrivés,
            // John peut la reprendre : 2026-11-17, Benjamin bloqué au terrain par ce rappel)
            mains.PouleTenue && !arrives && !EnRouteEnsemble ? "Mettre la poule dans la benne du pick-up"
            : !arrives && !EnRouteEnsemble ? "Reprendre le pick-up avec Stanley"
            : !arrives ? (string.IsNullOrWhiteSpace(destination) ? "Rentrer à la ferme" : destination)
            : AuVolant ? "Descendre du pick-up"
            : devantLaPorte ? "Rejoindre Stanley sous le porche" : "Rejoindre Stanley";

        [Tooltip("La mission pendant le trajet (vide : « Rentrer à la ferme »).")]
        [SerializeField] string destination;

        protected override Vector3 But =>
            !arrives && !EnRouteEnsemble && camionnette ? camionnette.transform.position
            : !arrives && cour ? cour.position
            : stanley.gameObject.activeSelf ? stanley.position : PositionDeJohn;

        protected override IEnumerator Deroulement()
        {
            yield return PartirEnCamionnette(explication);

            // La route : Stanley parle ; s'il va ailleurs, il le rappelle.
            yield return Dire(enRoute, () => true, stopSi: () => DansLaCour);
            ui.Taire();
            yield return AttendreEnRappelant(() => DansLaCour, rappels, () => But, direction: false);
            arrives = true;
            ui.Taire();

            // Dans la cour : ils descendent (Stanley descend quand John descend).
            yield return Dire(arrivee, () => true, stopSi: () => !AuVolant && !stanleyDansLaCamionnette);
            ui.Taire();
            yield return AttendreEnRappelant(() => !AuVolant && !stanleyDansLaCamionnette, rappelsDescendre, () => PositionDeJohn);
            if (zone) zone.enabled = false;

            // Stanley monte sous le porche ; John l'y rejoint.
            StartCoroutine(AllerAuPorche());
            yield return AttendreEnRappelant(Reussie, rappelsPorche, () => stanley.position);
            ui.Taire();
            yield return Dire(fin, () => true);
        }

        IEnumerator AllerAuPorche()
        {
            if (piedDesMarches) yield return Aller(() => piedDesMarches.position);
            if (devantLaPorte) yield return Aller(() => devantLaPorte.position);
            auPorche = true;
        }

        protected override void Passer()
        {
            GarerEtDescendre(parking);
            arrives = auPorche = true;
            if (devantLaPorte) stanley.SetPositionAndRotation(devantLaPorte.position, devantLaPorte.rotation);
            if (zone) zone.enabled = false;
        }
    }
}
