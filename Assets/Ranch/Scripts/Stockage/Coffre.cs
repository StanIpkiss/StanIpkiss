using UnityEngine;

namespace Ranch
{
    // Un coffre (prefabs Prefabs/Stockage/CoffrePetit, CoffreMoyen, CoffreGrand) : un rangement dont le couvercle
    // s'ouvre doucement pendant qu'on regarde dedans.
    public class Coffre : Stockage
    {
        [Tooltip("Le couvercle, pivot sur la charnière (au fond, en haut).")]
        [SerializeField] Transform couvercle;
        [Tooltip("Angle du couvercle grand ouvert (degrés).")]
        [SerializeField, Range(0f, 120f)] float angleOuvert = 75f;
        [Tooltip("Secondes pour l'ouvrir ou le refermer.")]
        [SerializeField, Min(0.01f)] float dureeOuverture = 0.35f;

        [Header("Boutique")]
        [Tooltip("Prix du coffre au magasin de matériel (€). Sans effet pour les coffres déjà posés dans les poulaillers et les pâturages.")]
        [SerializeField, Min(0)] int prix = 100;
        public int Prix => prix;

        float ouverture;

        protected override void Update()
        {
            base.Update();
            if (!couvercle) return;
            ouverture = Mathf.MoveTowards(ouverture, Ouvert ? 1f : 0f, Time.unscaledDeltaTime / dureeOuverture);
            couvercle.localRotation = Quaternion.Euler(-angleOuvert * Mathf.SmoothStep(0f, 1f, ouverture), 0f, 0f);
        }
    }
}
