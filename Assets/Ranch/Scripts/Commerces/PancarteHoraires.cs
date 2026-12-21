using TMPro;
using UnityEngine;

namespace Ranch
{
    // LA PANCARTE À CÔTÉ DE LA PORTE : « OUVERT » en vert, « FERMÉ » en rouge, selon ses horaires (2026-12-21, Benjamin : « il met c'est fermé… que le joueur
    // puisse comprendre qu'il ne peut plus »). On le voit de la rue, sans parler au commerçant.
    public class PancarteHoraires : MonoBehaviour
    {
        [SerializeField] HorairesOuverture horaires;
        [SerializeField] TextMeshPro texte;
        [SerializeField] Color ouvert = new Color(0.62f, 0.86f, 0.42f), ferme = new Color(0.95f, 0.42f, 0.34f);
        int montre = -1;

        void Update()
        {
            if (!horaires || !texte) return;
            int etat = horaires.Ouvert ? 1 : 0;
            if (etat == montre) return;
            montre = etat;
            texte.text = Langue.T(etat == 1 ? "OUVERT" : "FERMÉ");
            texte.color = etat == 1 ? ouvert : ferme;
        }
    }
}
