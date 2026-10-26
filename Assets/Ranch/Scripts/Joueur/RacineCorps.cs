using UnityEngine;

namespace Ranch
{
    // Posé (par CorpsJoueur, au lancement) sur l'objet de l'Animator du corps : passe la rotation de racine des animations (le quart de
    // tour de Turn_L / Turn_R) à CorpsJoueur au lieu de la laisser tourner l'objet. Les autres clips sont sur place : rien ne bouge.
    public class RacineCorps : MonoBehaviour
    {
        public System.Action<Quaternion> Tourne;
        Animator animator;

        void Awake() => animator = GetComponent<Animator>();

        void OnAnimatorMove()
        {
            if (animator) Tourne?.Invoke(animator.deltaRotation);
        }
    }
}
