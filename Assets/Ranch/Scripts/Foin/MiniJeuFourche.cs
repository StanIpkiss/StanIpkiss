using UnityEngine;
using UnityEngine.InputSystem;

namespace Ranch
{
    // Base du mini-jeu de la fourche : la souris déplace la fourche comme une
    // main ; on la PIQUE dans le tas pour la charger, puis on la porte au-dessus
    // du réceptacle (brouette, benne) et un CLIC GAUCHE la retourne : le foin
    // tombe dedans (à côté, il est perdu). [E] fait repartir.
    // Chaque lieu décide seulement d'où vient le foin et où il va.
    // Repère : le tas est vers -Z, le réceptacle vers +Z, la caméra regarde depuis -X.
    [DefaultExecutionOrder(50)]
    public abstract class MiniJeuFourche : MiniJeu
    {
        [Header("Fourche")]
        [SerializeField] Transform fourche;
        [Tooltip("Foin visible sur les dents, à la taille de la charge.")]
        [SerializeField] Transform fourchee;
        [SerializeField] protected ParticleSystem brins;
        [Tooltip("Longueur des dents, de la tête de la fourche à leur bout.")]
        [SerializeField] float longueurDents = 0.45f;
        [Tooltip("Rapidité avec laquelle la fourche suit la souris (plus bas = plus lourde).")]
        [SerializeField] float lissage = 14f;
        [SerializeField] float dureeOutil = 0.3f;
        [Tooltip("Durée du retournement de la fourche quand on lâche le foin (aller-retour).")]
        [SerializeField] float dureeRetournement = 0.45f;

        [Header("Tas (repère local)")]
        [SerializeField] float hauteurTas = 0.9f;
        [Tooltip("Bord du tas côté fourche (Z local).")]
        [SerializeField] float bordTas = 0.8f;

        [Header("Ramassage")]
        [Tooltip("Unités de foin par seconde quand les dents sont piquées dans le tas.")]
        [SerializeField] float vitesseRamassage = 40f;

        [Header("Son")]
        [SerializeField] AudioSource sonFoin;

        Vector3 positionRepos, cibleOutil, positionLissee;
        Quaternion rotationRepos, rotationTravail;
        Vector3 echelleFourchee;
        readonly Lot fourcheeLot = new Lot();
        float poidsOutil, accumulateurBrins, finBruit;
        float retournement = -1f;   // < 0 : pas de retournement en cours ; sinon progression 0 → 1

        protected override bool DeplacementHorizontal => true;
        protected override bool InclinaisonActive => false;

        float CapacitePlace => reglages.capaciteFourche;

        // ── Ce que chaque lieu fournit ──
        // Le lot où l'on pique, et sa place (pour y rendre ce qui reste sur la fourche).
        protected abstract Lot Source { get; }
        protected abstract float CapaciteSource { get; }
        // Réceptacle utilisable maintenant (null s'il n'est pas garé ici).
        protected abstract IReceptacleFoin Receptacle { get; }

        protected virtual void Awake()
        {
            // Gardées dans le repère du lieu : la fourche se range au bon endroit même si on le déplace.
            positionRepos = Repere.InverseTransformPoint(fourche.position);
            rotationRepos = Quaternion.Inverse(Repere.rotation) * fourche.rotation;
            cibleOutil = positionLissee = fourche.position;
            // Dents à l'horizontale, pointées vers le tas.
            rotationTravail = Quaternion.LookRotation(Vector3.back, Vector3.up);
            echelleFourchee = fourchee.localScale;
        }

        protected virtual void Start()
        {
            sonFoin.clip = SonsFoin.Froissement;
            sonFoin.loop = true;
            sonFoin.volume = 0f;
            sonFoin.Play();
        }

        protected override string TexteConsigne() =>
            "Souris : déplacer la fourche    Piquer le tas : charger    Clic gauche : lâcher    [E] Repartir";

        protected override void Commencer()
        {
            fourcheeLot.quantite = 0f;
            positionLissee = fourche.position;
        }

        protected override void PlacerOutil()
        {
            cibleOutil = Repere.TransformPoint(0f, hauteur, distance);
        }

        // Ce qui reste sur la fourche retourne au tas.
        protected override void Terminer()
        {
            Source.Ajouter(fourcheeLot.nourriture, fourcheeLot.quantite, fourcheeLot.age, CapaciteSource);
            fourcheeLot.quantite = 0f;
            retournement = -1f;
        }

        protected override void MettreAJour()
        {
            // La fourche suit la souris en douceur (elle a du poids), quitte sa place
            // contre le tas pendant le mini-jeu, puis y revient.
            positionLissee = Vector3.Lerp(positionLissee, cibleOutil, 1f - Mathf.Exp(-lissage * Time.deltaTime));
            poidsOutil = Mathf.MoveTowards(poidsOutil, actif ? 1f : 0f, Time.deltaTime / Mathf.Max(dureeOutil, 0.0001f));
            float s = Mathf.SmoothStep(0f, 1f, poidsOutil);
            // Retournement : la fourche fait un demi-tour sur elle-même et revient ; le foin tombe à mi-course.
            Quaternion rotation = Repere.rotation * rotationTravail;
            if (retournement >= 0f)
            {
                retournement += Time.deltaTime / Mathf.Max(dureeRetournement, 0.0001f);
                if (retournement >= 0.5f && !fourcheeLot.Vide) LacherLeFoin();
                if (retournement >= 1f) retournement = -1f;
                else rotation *= Quaternion.Euler(0f, 0f, Mathf.Sin(retournement * Mathf.PI) * 180f);
            }
            fourche.SetPositionAndRotation(Vector3.Lerp(Repere.TransformPoint(positionRepos), positionLissee, s),
                Quaternion.Slerp(Repere.rotation * rotationRepos, rotation, s));

            if (actif && poidsOutil >= 1f)
            {
                // Piquer : le bout des dents enfoncé dans le tas charge la fourche.
                Vector3 boutMonde = fourche.position + fourche.forward * longueurDents;
                Vector3 bout = Repere.InverseTransformPoint(boutMonde);
                bool dansLeTas = bout.z < bordTas && bout.y < hauteurTas && bout.y > 0.05f;
                var source = Source;
                float place = source.Vide ? 0f : fourcheeLot.QuantiteMax(source.nourriture, CapacitePlace);
                // On ne charge pas plus que ce qui tient encore dans le réceptacle : aucun foin perdu.
                var receptacle = Receptacle;
                bool receptaclePlein = false;
                if (receptacle != null && !source.Vide)
                {
                    float resteReceptacle = receptacle.Contenu.QuantiteMax(source.nourriture, receptacle.CapacitePlace) - fourcheeLot.quantite;
                    place = Mathf.Min(place, Mathf.Max(0f, resteReceptacle));
                    receptaclePlein = resteReceptacle <= 0.01f;
                }
                mains.Consigne = receptaclePlein && fourcheeLot.Vide
                    ? $"{(receptacle is Brouette ? "Brouette pleine" : "Benne pleine")}    [E] Repartir"
                    : TexteConsigne();
                if (dansLeTas && place > 0.01f && !source.Vide && fourcheeLot.Accepte(source.nourriture) && retournement < 0f)
                {
                    float pris = source.Retirer(Mathf.Min(place, vitesseRamassage * Time.deltaTime));
                    fourcheeLot.Ajouter(source.nourriture, pris, source.age, CapacitePlace);
                    Emettre(brins, boutMonde, 25f, ref accumulateurBrins);
                    finBruit = Time.time + 0.1f;
                }

                // Clic gauche : la fourche se retourne et le foin tombe (voir LacherLeFoin).
                var souris = Mouse.current;
                if (!fourcheeLot.Vide && !dansLeTas && retournement < 0f && souris != null && souris.leftButton.wasPressedThisFrame)
                    retournement = 0f;
            }
            sonFoin.volume = Mathf.MoveTowards(sonFoin.volume, Time.time < finBruit ? 0.6f : 0f, Time.deltaTime * 4f);

            fourcheeLot.Teinter(fourchee);
            fourchee.gameObject.SetActive(!fourcheeLot.Vide);
            if (!fourcheeLot.Vide)
                fourchee.localScale = echelleFourchee * Mathf.Lerp(0.3f, 1f, fourcheeLot.quantite * fourcheeLot.nourriture.encombrement / CapacitePlace);
        }

        // Le foin tombe, dans le réceptacle si on est au-dessus ; sinon il est perdu.
        void LacherLeFoin()
        {
            var receptacle = Receptacle;
            if (receptacle != null && receptacle.EstAuDessus(fourchee.position))
                receptacle.Recevoir(fourcheeLot.nourriture, fourcheeLot.quantite, fourcheeLot.age);
            brins.transform.SetPositionAndRotation(fourchee.position, Quaternion.LookRotation(Vector3.up, Vector3.forward));
            brins.Emit(30);
            fourcheeLot.quantite = 0f;
            finBruit = Time.time + 0.3f;
        }
    }
}
