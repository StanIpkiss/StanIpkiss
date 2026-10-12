using UnityEngine;

namespace Ranch
{
    // Froissement de foin fabriqué par code : un souffle aigu fait de petits
    // craquements aléatoires, en boucle. Joué tant qu'on ramasse ou qu'on lâche du foin.
    public static class SonsFoin
    {
        const int Frequence = 44100;

        static AudioClip froissement;

        public static AudioClip Froissement => froissement ? froissement : (froissement = CreerFroissement());

        static AudioClip CreerFroissement()
        {
            const float duree = 1.5f, fondu = 0.15f;
            var hasard = new System.Random(5);
            var donnees = new float[(int)(Frequence * (duree + fondu))];
            float bas = 0f, enveloppe = 0f;
            for (int i = 0; i < donnees.Length; i++)
            {
                float bruit = (float)(hasard.NextDouble() * 2.0 - 1.0);
                bas += 0.08f * (bruit - bas);
                // Des craquements : l'enveloppe remonte brusquement au hasard puis retombe vite.
                if (hasard.NextDouble() < 60.0 / Frequence) enveloppe = 0.4f + (float)hasard.NextDouble() * 0.6f;
                enveloppe *= 0.9985f;
                donnees[i] = (bruit - bas) * (0.15f + enveloppe);
            }
            return SonsEau.Creer("Froissement", donnees, 0.5f, fondu);
        }
    }
}
