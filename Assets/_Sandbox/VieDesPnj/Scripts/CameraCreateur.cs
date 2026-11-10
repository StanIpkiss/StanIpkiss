using UnityEngine;
using UnityEngine.InputSystem;

namespace Ranch
{
    // La caméra du créateur de personnages : elle tourne autour du personnage (clic droit maintenu), zoome (molette) ; M : il marche ou
    // s'arrête (pour voir les habits et la morphologie en mouvement). Rien n'est écrit à l'écran.
    public class CameraCreateur : MonoBehaviour
    {
        [SerializeField] Transform cible;
        [SerializeField] float hauteurVisee = 1.1f;
        [SerializeField] float distance = 3.2f;
        [SerializeField] Vector2 distanceMinMax = new Vector2(0.8f, 8f);
        [SerializeField] float sensibilite = 0.25f;
        [Tooltip("Vitesse donnée à l'Animator quand il marche (1,53 = la marche du clip).")]
        [SerializeField] float vitesseMarche = 1.53f;
        [Tooltip("Visée décalée vers la droite (m) : le personnage passe à gauche de l'écran, à côté du menu de création.")]
        [SerializeField] float decalageEcran;

        float lacet = 180f, tangage = 8f;
        bool marche;

        // Viser ce personnage (cabine d'essayage) : de face, le personnage un peu à gauche (décalage), à cette distance.
        public void Viser(Transform personnage, float decalage, float distanceDepart)
        {
            cible = personnage;
            decalageEcran = decalage;
            distance = distanceDepart;
            lacet = personnage.eulerAngles.y + 180f;
            tangage = 8f;
        }

        void LateUpdate()
        {
            if (!cible) return;
            var souris = Mouse.current;
            var clavier = Keyboard.current;
            if (souris != null)
            {
                if (souris.rightButton.isPressed)
                {
                    var d = souris.delta.ReadValue();
                    lacet += d.x * sensibilite;
                    tangage = Mathf.Clamp(tangage - d.y * sensibilite, -20f, 70f);
                }
                float molette = souris.scroll.ReadValue().y;
                var evenements = UnityEngine.EventSystems.EventSystem.current;
                bool surLeMenu = evenements && evenements.IsPointerOverGameObject();   // la molette fait défiler le menu
                if (!surLeMenu && Mathf.Abs(molette) > 0.01f) distance = Mathf.Clamp(distance * (molette > 0 ? 0.9f : 1.1f), distanceMinMax.x, distanceMinMax.y);
            }
            if (clavier != null && clavier.mKey.wasPressedThisFrame)
            {
                marche = !marche;
                var animator = cible.GetComponentInChildren<Animator>();
                if (animator) animator.SetFloat("Avant", marche ? vitesseMarche : 0f);
            }
            var rotation = Quaternion.Euler(tangage, lacet, 0f);
            var centre = cible.position + Vector3.up * hauteurVisee + rotation * Vector3.right * decalageEcran * distance / 3.2f;
            transform.SetPositionAndRotation(centre - rotation * Vector3.forward * distance, rotation);
        }
    }
}
