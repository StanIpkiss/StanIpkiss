using UnityEngine;

namespace Ranch
{
    // Une voiture GARÉE (un modèle de décor) qu'on peut voler, sans mission (2026-11-14, Benjamin : « si tu veux prendre une voiture comme
    // ça, certains habitants peuvent appeler le shérif ») : au démarrage, elle devient une VoitureVolee (fermée : forcer la portière, un
    // délit que les témoins voient). Posée sur le modèle de la voiture (scène d'essai des témoins ; plus tard, les voitures de la ville).
    public class VoitureVolable : MonoBehaviour
    {
        [Tooltip("Ce que coûte le vol si un témoin le dénonce (le clan du propriétaire).")]
        [SerializeField] Delit delit = new Delit(GenreDelit.VolVoiture, Clan.Fox, 10f, 12f);

        public VoitureVolee Voiture { get; private set; }

        void Start()
        {
            if (GetComponentInParent<VoitureVolee>()) return;
            Voiture = VoitureVolee.Fabriquer(transform, delit);
            if (!Voiture) Debug.LogWarning($"Ranch : {name} ne peut pas devenir une voiture à voler (regroupée avec le décor par Unity : décocher Static).", this);
        }
    }
}
