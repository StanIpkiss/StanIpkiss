using UnityEngine;

namespace Ranch
{
    // Les prix d'un veau, sur son prefab (Prefabs/Animaux/Veau) : achat au marché aux bêtes, et vente à prix fixe à
    // l'abattoir (le boucher ne prend pas les veaux). Un veau est une Vache ou un Taureau qui vient de naître : les prefabs
    // Vache, Taureau et Bovin ont un lien vers celui-ci (champ « Veau »), pour que ces prix ne soient pas sur l'adulte.
    public class Veau : MonoBehaviour
    {
        [Header("Veau femelle")]
        [Tooltip("Prix d'un veau femelle au marché aux bêtes (€).")]
        [SerializeField, Min(0)] int prixAchatFemelle = 300;
        [Tooltip("Prix fixe payé par l'abattoir pour un veau femelle (€).")]
        [SerializeField, Min(0)] int prixVenteFemelle = 150;

        [Header("Veau mâle")]
        [Tooltip("Prix d'un veau mâle au marché aux bêtes (€).")]
        [SerializeField, Min(0)] int prixAchatMale = 500;
        [Tooltip("Prix fixe payé par l'abattoir pour un veau mâle (€).")]
        [SerializeField, Min(0)] int prixVenteMale = 250;

        public int PrixAchat(Bovin.Sexe sexe) => sexe == Bovin.Sexe.Taureau ? prixAchatMale : prixAchatFemelle;
        public int PrixVente(Bovin.Sexe sexe) => sexe == Bovin.Sexe.Taureau ? prixVenteMale : prixVenteFemelle;
    }
}
