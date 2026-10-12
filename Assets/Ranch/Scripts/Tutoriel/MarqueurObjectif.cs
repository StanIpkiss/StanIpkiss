using UnityEngine;

namespace Ranch
{
    // Le marqueur de l'objectif : un losange jaune qui flotte et tourne au-dessus de la cible.
    // Il grandit avec la distance pour rester visible de loin.
    public class MarqueurObjectif : MonoBehaviour
    {
        [SerializeField] Transform visuel;
        [SerializeField] float hauteur = 3f;

        Transform cible;
        Transform cameraJoueur;

        public void Suivre(Transform nouvelleCible) => cible = nouvelleCible;

        void Start() => cameraJoueur = Camera.main ? Camera.main.transform : null;

        void LateUpdate()
        {
            bool visible = cible && cible.gameObject.activeInHierarchy;
            visuel.gameObject.SetActive(visible);
            if (!visible) return;
            transform.position = cible.position + Vector3.up * (hauteur + Mathf.Sin(Time.time * 3f) * 0.2f);
            visuel.Rotate(0f, 90f * Time.deltaTime, 0f, Space.World);
            float distance = cameraJoueur ? Vector3.Distance(cameraJoueur.position, transform.position) : 10f;
            transform.localScale = Vector3.one * Mathf.Clamp(distance / 15f, 0.6f, 4f);
        }
    }
}
