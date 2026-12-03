using UnityEngine;

namespace Ranch
{
    // Un écriteau (texte posé dans le monde) toujours lisible : il se tourne vers la caméra, autour de la verticale seulement.
    // (2026-12-03 : l'écriteau du camion des Hill et de la voiture du shérif, BoucleClans)
    public class FaceCamera : MonoBehaviour
    {
        void LateUpdate()
        {
            var cam = Camera.main;
            if (!cam) return;
            Vector3 vers = transform.position - cam.transform.position;
            vers.y = 0f;
            if (vers.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(vers);
        }
    }
}
