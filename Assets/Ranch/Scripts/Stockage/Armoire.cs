using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // L'armoire du ranch (prefab Prefabs/Stockage/Armoire, contre la maison) : un rangement comme le coffre, dont les
    // deux portes s'ouvrent pendant qu'on s'en sert. C'est là que les salariés prennent leur matériel : on y range un
    // objet, puis on décide au PC à qui le donner (le salarié vient le chercher, et l'y rapporte).
    public class Armoire : Stockage
    {
        [Tooltip("Les portes, chacune avec son pivot sur ses gonds (sur le bord extérieur, devant).")]
        [SerializeField] Transform porteGauche;
        [SerializeField] Transform porteDroite;
        [Tooltip("Angle des portes grandes ouvertes (degrés).")]
        [SerializeField, Range(0f, 150f)] float angleOuvert = 100f;
        [Tooltip("Secondes pour les ouvrir ou les refermer.")]
        [SerializeField, Min(0.01f)] float dureeOuverture = 0.4f;

        float ouverture;

        // Les armoires de la scène (parmi tous les rangements).
        public static IEnumerable<Armoire> Toutes
        {
            get
            {
                foreach (var stockage in Tous) if (stockage is Armoire armoire) yield return armoire;
            }
        }

        protected override void Update()
        {
            base.Update();
            ouverture =Mathf.MoveTowards(ouverture, Ouvert ? 1f : 0f, Time.unscaledDeltaTime / dureeOuverture);
            float angle = angleOuvert * Mathf.SmoothStep(0f, 1f, ouverture);
            if (porteGauche) porteGauche.localRotation = Quaternion.Euler(0f, -angle, 0f);
            if (porteDroite) porteDroite.localRotation = Quaternion.Euler(0f, angle, 0f);
        }
    }
}
