using UnityEngine;

namespace Ranch
{
    // Un CANDIDAT pour tenir un commerce (2026-11-29, validé : choix A, on recrute au PC de la boutique dans une liste) : un vrai personnage
    // (son prefab : fiche, corps, dialogue), le salaire qu'il demande et sa qualité (la recette du commerce est multipliée par elle).
    // La liste est dans ReglagesRanch (« Commerces possédés ») ; chiffres FICTIFS.
    [System.Serializable]
    public class CandidatCommerce
    {
        public string nom = "Candidat";
        [Tooltip("Son personnage (Prefabs/NPC/PnjCandidatCommerce…), créé par la scène d'essai de l'achat d'un commerce.")]
        public GameObject prefab;
        [Tooltip("(Plus utilisé depuis le 2026-12-01 : son salaire est calculé, CommerceAVendre.SalaireDe : base × vente × courage × loyal ; seulement sans ReglagesRanch.)")]
        [Min(0)] public int salaire = 150;
        [Tooltip("Sa qualité : la recette du commerce est multipliée par elle (1 = normale).")]
        [Range(0.5f, 1.5f)] public float qualite = 1f;
        [Tooltip("Sa loyauté en arrivant (0 à 100) : il faut ReglagesRanch.loyautePourArmer pour pouvoir l'armer.")]
        [Range(0f, 100f)] public float loyaute = 40f;

        public CandidatCommerce() { }
        public CandidatCommerce(string nom, int salaire, float qualite, float loyaute = 40f) { this.nom = nom; this.salaire = salaire; this.qualite = qualite; this.loyaute = loyaute; }
    }
}
