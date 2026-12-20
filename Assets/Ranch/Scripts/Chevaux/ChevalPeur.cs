using UnityEngine;

namespace Ranch
{
    // Le cheval et les bruits (Bruits) : il entend, et PeurCheval décide de sa réaction. Même composant que Cheval.cs, mêmes valeurs.
    public partial class Cheval : IEntendBruits
    {
        [Tooltip("Ce qu'il fait d'un bruit : sa sensibilité, ses réactions, l'essai dans l'éditeur.")]
        [SerializeField] PeurCheval peur = new PeurCheval();
        public PeurCheval Peur => peur;

        [Tooltip("La séance de désensibilisation (cheval de particulier) : les objets, la tension, la voix.")]
        [SerializeField] SeanceDesensibilisation desensibilisation = new SeanceDesensibilisation();
        public SeanceDesensibilisation Desensibilisation => desensibilisation;

        [Tooltip("La séance « Tenir la corde » (cheval de particulier) : le faux taureau, le temps qu'il tient.")]
        [SerializeField] SeanceCorde seanceCorde = new SeanceCorde();
        public SeanceCorde SeanceCorde => seanceCorde;
        [Tooltip("La séance « Diriger le troupeau » (cheval de particulier) : les ballons, l'enclos, le temps.")]
        [SerializeField] SeanceTroupeau seanceTroupeau = new SeanceTroupeau();
        public SeanceTroupeau SeanceTroupeau => seanceTroupeau;
        // La distance d'où il pousse les bêtes choisies (TroupeauChoisi) est multipliée par ce chiffre.
        public float BonusRabattage => Education.TroupeauAcquis ? seanceTroupeau.bonusRabattage : 1f;

        // La corde qu'il tient, le cavalier descendu (CordeDeSelle).
        public CordeDeSelle Corde { get; } = new CordeDeSelle();
        // Il sait tenir la corde : la compétence acquise, ou pendant sa séance.
        bool SaitTenirLaCorde => seanceCorde.EnCours || Education.CordeAcquise;

        // Portée du regard sur la selle (m), et sa tolérance autour d'elle (m).
        const float PorteeVueSelle = 4f, RayonVueSelle = 0.7f;

        // Le joueur vise la selle, en selle (regard vers le bas) comme à pied. La selle n'existe pas encore comme objet à viser : on regarde sa place sur le dos.
        public bool RegardeLaSelle(Mains mains)
        {
            var camera = mains.CameraJoueur;
            Vector3 versSelle = PlaceSelle - camera.position;
            float devant = Vector3.Dot(versSelle, camera.forward);
            return devant > 0f && versSelle.magnitude <= PorteeVueSelle && (versSelle - camera.forward * devant).magnitude <= RayonVueSelle;
        }

        // La selle visée, il y a une corde à y poser (ou à y reprendre).
        public bool PeutManierCorde(Mains mains) => RegardeLaSelle(mains) && (Corde.Tient || (SaitTenirLaCorde && Corde.PeutPrendre(mains)));

        // Vrai : la corde a été posée sur la selle, ou reprise. C'est le joueur qui décide : descendre ne la pose pas.
        public bool ManierCorde(Mains mains)
        {
            if (!PeutManierCorde(mains)) return false;
            if (Corde.Tient) Corde.Rendre(this, mains);
            else Corde.Prendre(this, mains);
            return true;
        }
        // Le joueur en selle (null : personne).
        public Joueur Cavalier => cavalier ? cavalier.Joueur : null;

        public Vector3 PositionOreilles => transform.position;

        public void Entendre(in BruitEntendu bruit) => peur.Entendre(this, bruit);

        // Pas pendant une séance (sauf celle de désensibilisation : la peur en est le sujet), un soin, un mini-jeu, le rodéo, une chute, une glisse, ni quand on monte ou descend.
        // Sauvage, c'est BeteSauvage qui le mène : à brancher.
        public bool PeutAvoirPeur
        {
            get
            {
                if (EnChute || Sauvage || EnSoin || Remorque || Glisse || transition < 1f || rodeo.EnCours || sprint.Actif) return false;
                var enEducation = GetComponent<EducationCheval>();
                return !enEducation || !enEducation.EnSeance || enEducation.EnDesensibilisation;
            }
        }

        // Le clip du cabrage joue encore.
        public bool SeCabreAuClip => animationModele && animationModele.SeCabre;

        // Du plus près au plus loin de la direction voulue.
        static readonly float[] AnglesFuite = { 0f, 30f, -30f, 60f, -60f, 90f, -90f, 120f, -120f, 150f, -150f };

        // La direction la plus proche de `voulue` où il a `place` mètres libres ; sinon, celle où il en a le plus. `gene` : ce qui barre la direction voulue (son nom), et `distanceGene` à quelle distance ; le texte du journal se compose à l'appel (PeurCheval), pas ici.
        public Vector3 DirectionLibre(Vector3 voulue, float place, out float libre, out string gene, out float distanceGene)
        {
            Vector3 meilleure = voulue;
            libre = -1f;
            gene = null;
            distanceGene = 0f;
            foreach (float angle in AnglesFuite)
            {
                var direction = Quaternion.Euler(0f, angle, 0f) * voulue;
                float distance = PlaceVers(direction, place, out string nom);
                if (angle == 0f && nom != null)
                {
                    gene = nom;
                    distanceGene = distance;
                }
                if (distance >= place)
                {
                    libre = distance;
                    return direction;
                }
                if (distance > libre)
                {
                    libre = distance;
                    meilleure = direction;
                }
            }
            return meilleure;
        }

        // La place libre (m) dans une direction, jusqu'à `portee` : un mur, une clôture, une bête ; pas le sol, ni la barre d'un obstacle.
        float PlaceVers(Vector3 direction, float portee, out string nom)
        {
            nom = null;
            Vector3 depart = transform.position + Vector3.up * hauteurCorps + direction * (demiLongueur - 0.05f);
            var demi = new Vector3(demiSection.x, demiSection.y, 0.05f);
            int nombre = Physics.BoxCastNonAlloc(depart, demi, direction, impacts, Quaternion.LookRotation(direction), portee, ~0, QueryTriggerInteraction.Ignore);
            float libre = portee;
            for (int i = 0; i < nombre; i++)
            {
                var impact = impacts[i];
                if (impact.collider.transform.IsChildOf(transform) || impact.normal.y > 0.5f) continue;
                if (cavalier && impact.collider.transform.IsChildOf(cavalier.Joueur.transform)) continue;
                var obstacle = impact.collider.GetComponentInParent<ObstacleSaut>();
                if (obstacle && obstacle.EstBarre(impact.collider)) continue;
                if (impact.distance >= libre) continue;
                libre = impact.distance;
                nom = impact.collider.name;
            }
            return libre;
        }
    }
}
