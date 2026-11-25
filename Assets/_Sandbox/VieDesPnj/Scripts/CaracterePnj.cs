using UnityEngine;

namespace Ranch
{
    // Ce que fait un témoin (Docs/Loi.md ; 2026-11-14, Benjamin : « chaque PNJ peut réagir différemment selon ses caractéristiques : appeler,
    // fuir, vouloir confronter, s'en ficher »). Toujours ajouter à la fin.
    public enum ReactionTemoin { Appeler, Fuir, Confronter, SenFicher }

    // Le CARACTÈRE d'un PNJ (Docs/Pnj.md § 3.1 « Traits », étape 5 de la feuille de route ; commencé le 2026-11-14 avec les témoins).
    // Des axes de 0 à 100, sur sa FICHE (ProfilPnj.caractere) ; un PNJ sans fiche, ou pour un essai : CaractereIci sur lui. La liste
    // grandira avec ce qui s'en sert (Avidité, Sociabilité, Paresse, Loyauté, Bavard… : pas avant d'avoir un usage).
    [System.Serializable]
    public class CaracterePnj
    {
        [Tooltip("Respect de la loi : haut, il signale ce qu'il voit ; bas, ce n'est pas son affaire.")]
        [Range(0, 100)] public int civisme = 50;
        [Tooltip("Peur : haut, il fuit ou appelle plutôt que d'intervenir.")]
        [Range(0, 100)] public int peur = 50;
        [Tooltip("Tempérament : haut, il s'emporte et vient régler ça lui-même.")]
        [Range(0, 100)] public int temperament = 50;
        [Tooltip("Loyauté (2026-11-18, Benjamin : « on garde le trait loyauté ») : à quel point il est fidèle de nature. Embauché, il commence avec un bonus selon ce trait " +
                 "(ReglagesRanch > Employés), et accepte plus facilement une offre basse ; ensuite sa loyauté envers le joueur bouge avec la paie et les primes (Employe).")]
        [Range(0, 100)] public int loyaute = 50;

        // ───── un témoin : les CHANCES de chaque réaction viennent du caractère, un TIRAGE décide (validé le 2026-11-14) ─────
        //   appeler    = civisme × (0,5 + peur/200)                      un honnête appelle, un peureux encore plus
        //   fuir       = peur × (1 − tempérament/100)                    un peureux calme fuit
        //   confronter = tempérament × (1 − peur/100) × (0,3 + 0,7 × civisme/100)   un sanguin sans peur qui tient à la loi vient le voir
        //   s'en ficher = 100 − civisme                                   ce n'est pas son affaire
        public float[] ChancesTemoin()
        {
            float c = civisme, p = peur, t = temperament;
            var poids = new[]
            {
                c * (0.5f + p / 200f),
                p * (1f - t / 100f),
                t * (1f - p / 100f) * (0.3f + 0.7f * c / 100f),
                100f - c,
            };
            float somme = 0f;
            foreach (float w in poids) somme += Mathf.Max(0f, w);
            for (int i = 0; i < poids.Length; i++) poids[i] = somme > 0f ? Mathf.Max(0f, poids[i]) / somme : (i == 3 ? 1f : 0f);
            return poids;
        }

        // Le joueur veut lui prendre son téléphone pendant qu'il appelle (2026-11-14, Benjamin : « selon le tempérament du PNJ, il peut se faire
        // enlever son téléphone, ou alors il se bat ») : chance qu'il se batte = tempérament × (1 − peur/200) (un sanguin sans peur se bat,
        // un peureux le lâche).
        public float ChanceSeBattre => Mathf.Clamp01(temperament / 100f * (1f - peur / 200f));

        public ReactionTemoin TirerReaction()
        {
            var chances = ChancesTemoin();
            float r = Random.value, cumul = 0f;
            for (int i = 0; i < chances.Length; i++)
            {
                cumul += chances[i];
                if (r <= cumul) return (ReactionTemoin)i;
            }
            return ReactionTemoin.SenFicher;
        }

        // « appeler 53 % · fuir 28 % · confronter 11 % · s'en ficher 8 % » (lecture, pour les essais)
        public string TexteChances()
        {
            var c = ChancesTemoin();
            return $"appeler {c[0]:P0} · fuir {c[1]:P0} · confronter {c[2]:P0} · s'en ficher {c[3]:P0} ; se bat pour son téléphone {ChanceSeBattre:P0}";
        }

        // Le caractère de ce PNJ : CaractereIci sur lui, sinon celui de sa fiche, sinon moyen (50 partout).
        public static CaracterePnj De(Transform pnj)
        {
            if (!pnj) return new CaracterePnj();
            var racine = DialoguePnj.RacineDe(pnj);
            var ici = racine.GetComponentInChildren<CaractereIci>(true);
            if (ici) return ici.Caractere;
            var apparence = racine.GetComponentInChildren<ApparencePnj>(true);
            if (apparence && apparence.Profil && apparence.Profil.caractere != null) return apparence.Profil.caractere;
            return new CaracterePnj();
        }
    }
}
