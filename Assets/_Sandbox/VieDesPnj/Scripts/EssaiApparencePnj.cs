using UnityEngine;
using UnityEngine.InputSystem;

namespace Ranch
{
    // Scène d'essai des apparences (VieDesPnj_Essai) : une caméra libre pour tourner autour des PNJ.
    //  Z Q S D : avancer, gauche, reculer, droite ; E / A : monter, descendre ; Maj : plus vite ; clic droit maintenu : regarder.
    //  R : chaque PNJ tire une nouvelle tenue et une nouvelle morphologie.
    // Le rang du fond marche sur place (pour voir les habits suivre l'animation).
    public class EssaiApparencePnj : MonoBehaviour
    {
        [SerializeField] float vitesse = 3f;
        [SerializeField] float vitesseRapide = 8f;
        [SerializeField] float sensibilite = 0.12f;
        [Tooltip("Vitesse donnée à l'Animator des PNJ du rang du fond (1,53 = la marche du clip).")]
        [SerializeField] float vitesseMarche = 1.53f;
        [Tooltip("Les PNJ au-delà de cette profondeur (z) marchent sur place.")]
        [SerializeField] float zRangDuFond = 1f;

        float lacet, tangage;

        void Start()
        {
            var angles = transform.eulerAngles;
            lacet = angles.y;
            tangage = angles.x > 180f ? angles.x - 360f : angles.x;
            foreach (var pnj in FindObjectsByType<ApparencePnj>(FindObjectsSortMode.None))
            {
                if (pnj.transform.position.z <= zRangDuFond) continue;
                var animator = pnj.GetComponentInChildren<Animator>();
                if (animator) animator.SetFloat("Avant", vitesseMarche);
            }
            if (teintesAuRangDeDevant) ImposerTeintes();
        }

        [Tooltip("Le rang de devant montre les teintes de peau du catalogue dans l'ordre (de gauche à droite) ; le fond reste au hasard.")]
        [SerializeField] bool teintesAuRangDeDevant = true;

        // De gauche à droite vu depuis la caméra : teinte 0, 1, 2… sur le rang de devant ; s'il y a plus de teintes que de PNJ devant,
        // la suite continue sur le rang du fond (depuis la gauche) ; les autres PNJ restent au hasard.
        void ImposerTeintes()
        {
            var devant = new System.Collections.Generic.List<ApparencePnj>();
            var fond = new System.Collections.Generic.List<ApparencePnj>();
            foreach (var pnj in FindObjectsByType<ApparencePnj>(FindObjectsSortMode.None))
                (pnj.transform.position.z <= zRangDuFond ? devant : fond).Add(pnj);
            System.Comparison<ApparencePnj> gaucheDroite = (a, b) =>
                Vector3.Dot(a.transform.position, transform.right).CompareTo(Vector3.Dot(b.transform.position, transform.right));
            devant.Sort(gaucheDroite);
            fond.Sort(gaucheDroite);
            devant.AddRange(fond);
            int teintes = devant.Count > 0 ? devant[0].NombreDeTeintes : 0;
            for (int i = 0; i < devant.Count && i < teintes; i++)
            {
                devant[i].PeauImposee = i;
                devant[i].Habiller(devant[i].GraineTiree);
            }
        }

        void Update()
        {
            var clavier = Keyboard.current;
            var souris = Mouse.current;
            if (clavier == null) return;

            if (clavier.rKey.wasPressedThisFrame)
                foreach (var pnj in FindObjectsByType<ApparencePnj>(FindObjectsSortMode.None)) pnj.Habiller(0);

            if (souris != null && souris.rightButton.isPressed)
            {
                var d = souris.delta.ReadValue();
                lacet += d.x * sensibilite;
                tangage = Mathf.Clamp(tangage - d.y * sensibilite, -80f, 80f);
                transform.rotation = Quaternion.Euler(tangage, lacet, 0f);
            }

            // touches physiques : wKey = Z, aKey = Q, qKey = A en AZERTY
            var dir = Vector3.zero;
            if (clavier.wKey.isPressed) dir += Vector3.forward;
            if (clavier.sKey.isPressed) dir += Vector3.back;
            if (clavier.aKey.isPressed) dir += Vector3.left;
            if (clavier.dKey.isPressed) dir += Vector3.right;
            if (clavier.eKey.isPressed) dir += Vector3.up;
            if (clavier.qKey.isPressed) dir += Vector3.down;
            float v = clavier.leftShiftKey.isPressed ? vitesseRapide : vitesse;
            transform.position += transform.rotation * dir.normalized * v * Time.deltaTime;
        }
    }
}
