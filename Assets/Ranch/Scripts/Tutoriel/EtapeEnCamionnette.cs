using System.Collections;
using UnityEngine;

namespace Ranch
{
    // Base des étapes où John conduit la camionnette de Stanley avec son père à côté (aller au marché, rentrer à la
    // ferme). Stanley marche jusqu'à sa portière (côté passager) et monte ; la camionnette ne part pas sans lui. Une fois
    // arrivés (selon l'étape), quand John descend, Stanley descend aussi, à sa portière.
    public abstract class EtapeEnCamionnette : EtapeAvecStanley
    {
        [Header("La camionnette")]
        [SerializeField] protected Camionnette camionnette;
        [Tooltip("John au volant : Stanley monte dès qu'il est à moins de ces mètres de sa portière.")]
        [SerializeField, Min(0.2f)] float distanceMontee = 4f;
        [Tooltip("John au volant : au plus tard après ces secondes d'attente, Stanley est monté.")]
        [SerializeField, Min(0f)] float attenteMax = 5f;
        [Tooltip("Vitesse de Stanley jusqu'à la camionnette (× sa vitesse de marche).")]
        [SerializeField, Min(0.1f)] float presse = 1.4f;

        [Header("Répliques de la camionnette")]
        [Tooltip("Vers la camionnette : John va ailleurs ou traîne.")]
        [SerializeField] protected Replique[] rappelsCamionnette =
        {
            new Replique("Stanley", "La camionnette, John. Elle est dans la cour."),
            new Replique("Stanley", "Allez, prends le volant."),
        };
        [Tooltip("John est au volant mais Stanley n'est pas encore monté (la camionnette attend).")]
        [SerializeField] Replique[] attendsMoi = { new Replique("Stanley", "Attends-moi, fiston ! Mes jambes ne vont plus aussi vite.") };

        protected bool stanleyDansLaCamionnette;
        bool attendsMoiDit;

        protected bool AuVolant => camionnette && mains.Vehicule == camionnette;
        protected Vector3 PositionDeJohn => AuVolant ? camionnette.transform.position : joueur.transform.position;
        protected bool EnRouteEnsemble => AuVolant && stanleyDansLaCamionnette;

        // Arrivés : quand John descend, Stanley descend aussi.
        protected abstract bool Arrives { get; }

        // La portière passager (à droite : le conducteur monte à gauche).
        protected Vector3 Portiere => camionnette.transform.TransformPoint(new Vector3(1.8f, 0f, 0.6f));

        // Stanley part vers sa portière en disant « avant » ; puis l'étape attend que John soit au volant avec lui
        // (rappels s'il va ailleurs). La camionnette peut alors rouler.
        protected IEnumerator PartirEnCamionnette(Replique[] avant)
        {
            attendsMoiDit = false;
            StartCoroutine(MonterDansLaCamionnette());
            yield return Dire(avant, () => true);
            ui.Taire();
            yield return AttendreEnRappelant(() => EnRouteEnsemble, rappelsCamionnette, () => camionnette.transform.position);
            ui.Taire();
            camionnette.Immobilise = false;
        }

        // Il marche jusqu'à sa portière et monte. John déjà au volant : il monte dès qu'il est assez près, ou au plus
        // tard après « attenteMax » secondes ; coincé en route (il n'avance plus), il monte aussi.
        IEnumerator MonterDansLaCamionnette()
        {
            if (!camionnette) yield break;
            stanleyMarche = true;
            float attente = 0f, immobile = 0f;
            string raison = "arrivé à la portière";
            while (true)
            {
                Vector3 cible = Portiere;
                Vector3 sens = cible - stanley.position;
                sens.y = 0f;
                if (sens.magnitude < 0.1f) break;
                if (AuVolant)
                {
                    attente += Time.deltaTime;
                    if (sens.magnitude < distanceMontee) { raison = "près de la portière, John au volant"; break; }
                    if (attente >= attenteMax) { raison = $"John attend au volant depuis {attenteMax:0} s"; break; }
                }
                Vector3 avant = stanley.position;
                stanley.rotation = Quaternion.RotateTowards(stanley.rotation, Quaternion.LookRotation(sens), 240f * Time.deltaTime);
                stanley.position = Vector3.MoveTowards(stanley.position, cible, vitesseStanley * presse * Time.deltaTime);
                immobile = (stanley.position - avant).sqrMagnitude < 0.000001f ? immobile + Time.deltaTime : 0f;
                if (immobile > 1f) { raison = "coincé en route"; break; }
                yield return null;
            }
            stanleyMarche = false;
            stanley.gameObject.SetActive(false);
            stanleyDansLaCamionnette = true;
            Debug.Log($"Ranch : tutoriel : Stanley est monté dans la camionnette ({raison}).", this);
        }

        protected override void Update()
        {
            base.Update();
            if (!Commencee || Terminee || !camionnette) return;
            // Au volant avant que Stanley soit monté : la camionnette l'attend.
            if (AuVolant && !stanleyDansLaCamionnette)
            {
                camionnette.Immobilise = true;
                if (!attendsMoiDit && attendsMoi.Length > 0)
                {
                    attendsMoiDit = true;
                    var replique = attendsMoi[0];
                    ui.Dire(replique.qui, replique.texte, attendre: false);
                }
            }
            // Arrivés et John descendu : Stanley descend aussi, à sa portière.
            if (Arrives && stanleyDansLaCamionnette && !AuVolant) DescendreStanley();
        }

        protected void DescendreStanley()
        {
            stanleyDansLaCamionnette = false;
            stanley.SetPositionAndRotation(Portiere, Quaternion.LookRotation(camionnette.transform.right));
            stanley.gameObject.SetActive(true);
        }

        // Pour [F9] : la camionnette garée à « place », arrêtée, John descendu à côté (côté conducteur), Stanley
        // descendu à sa portière.
        protected void GarerEtDescendre(Transform place)
        {
            stanleyMarche = false;
            if (!camionnette) return;
            if (AuVolant) camionnette.Descendre();
            camionnette.Immobilise = false;
            if (place)
            {
                camionnette.Restaurer(place.position, place.rotation, -1);
                camionnette.Arreter();
                var corps = joueur.transform;
                var controleur = corps.GetComponent<CharacterController>();
                if (controleur) controleur.enabled = false;
                corps.position = camionnette.transform.position - camionnette.transform.right * 2.2f + Vector3.up * 0.05f;
                if (controleur) controleur.enabled = true;
            }
            DescendreStanley();
        }
    }
}
