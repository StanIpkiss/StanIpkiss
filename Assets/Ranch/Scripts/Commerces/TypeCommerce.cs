using UnityEngine;

namespace Ranch
{
    // Ce qu'un LOCAL VIDE peut devenir (2026-11-29, validé avec Benjamin : choix B, « une courte liste : garage, bar, boutique… ») : son
    // coût d'installation, ce qu'il rapporte par semaine, et son avantage pour le joueur. La liste est dans ReglagesRanch (« Commerces
    // possédés ») ; chiffres et avantages FICTIFS (les avantages sont écrits, pas encore appliqués en jeu).
    [System.Serializable]
    public class TypeCommerce
    {
        [Tooltip("Son nom (enseigne : « GARAGE MORGAN » ; liste du choix).")]
        public string nom = "Garage";
        [Tooltip("Son PRIX ($), le local compris (2026-12-01 : un seul prix, payé à l'achat chez l'agent des Fox ; selon le respect chez les Fox).")]
        [Min(0)] public int coutInstallation = 3000;
        [Tooltip("Ce qu'il rapporte par semaine ($), dans sa caisse.")]
        [Min(0)] public int recetteParSemaine = 450;
        [Tooltip("Son avantage pour le joueur, en une phrase courte (écrit dans le choix).")]
        public string avantage = "Tes véhicules réparés gratuitement";

        public TypeCommerce() { }
        public TypeCommerce(string nom, int cout, int recette, string avantage)
        {
            this.nom = nom;
            coutInstallation = cout;
            recetteParSemaine = recette;
            this.avantage = avantage;
        }
    }
}
