using UnityEngine;

namespace Ranch
{
    // Cris des bêtes fabriqués par code (aucun fichier audio dans le projet), pour Detresse. Une « voix » est une
    // somme d'harmoniques de la note, dont celles proches du formant (la forme de la bouche) ressortent.
    public static class SonsBetes
    {
        const int Frequence = 44100;

        static AudioClip meuglement;
        static AudioClip caquetement;

        public static AudioClip Meuglement => meuglement ? meuglement : (meuglement = CreerMeuglement());
        public static AudioClip Caquetement => caquetement ? caquetement : (caquetement = CreerCaquetement());

        // Un meuglement plaintif : une voix grave qui monte un peu puis retombe en s'étirant ; la bouche s'ouvre
        // (« mmm-ôô ») puis se referme, avec un peu de souffle.
        static AudioClip CreerMeuglement()
        {
            const float duree = 1.5f;
            var hasard = new System.Random(3);
            var donnees = new float[(int)(Frequence * duree)];
            float phase = 0f, souffle = 0f;
            for (int i = 0; i < donnees.Length; i++)
            {
                float t = i / (float)Frequence, u = t / duree;
                float note = Mathf.Lerp(115f, 150f, Mathf.SmoothStep(0f, 1f, u / 0.3f))
                             - 55f * Mathf.SmoothStep(0f, 1f, (u - 0.4f) / 0.6f);
                note *= 1f + 0.015f * Mathf.Sin(t * 2f * Mathf.PI * 5.5f);
                phase += 2f * Mathf.PI * note / Frequence;
                float formant = 250f + 450f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(u * 1.3f));
                float bruit = (float)(hasard.NextDouble() * 2.0 - 1.0);
                souffle += 0.05f * (bruit - souffle);
                float enveloppe = Mathf.Clamp01(t / 0.12f) * Mathf.Clamp01((duree - t) / 0.35f);
                donnees[i] = (Voix(phase, note, formant, 180f, 16) + souffle * 0.6f) * enveloppe;
            }
            return SonsEau.Creer("Meuglement", donnees, 0.8f, 0f);
        }

        // Un caquètement plaintif : trois « bok » brefs puis un long « bôôk » qui retombe, un peu rauque.
        static AudioClip CreerCaquetement()
        {
            const float duree = 0.9f;
            var hasard = new System.Random(5);
            var donnees = new float[(int)(Frequence * duree)];
            var notes = new (float debut, float longueur, float de, float a)[]
            {
                (0f, 0.07f, 520f, 470f), (0.13f, 0.07f, 540f, 480f), (0.26f, 0.07f, 560f, 500f), (0.4f, 0.45f, 780f, 520f),
            };
            foreach (var (debutNote, longueur, de, a) in notes)
            {
                int depart = (int)(debutNote * Frequence), nombre = (int)(longueur * Frequence);
                float phase = 0f;
                for (int i = 0; i < nombre && depart + i < donnees.Length; i++)
                {
                    float t = i / (float)Frequence, u = t / longueur;
                    float note = Mathf.Lerp(de, a, u) * (1f + 0.03f * Mathf.Sin(t * 2f * Mathf.PI * 9f));
                    phase += 2f * Mathf.PI * note / Frequence;
                    float rauque = 1f + 0.25f * (float)(hasard.NextDouble() * 2.0 - 1.0);
                    float enveloppe = Mathf.Clamp01(t / 0.008f) * Mathf.Pow(1f - u, longueur > 0.2f ? 0.7f : 1.5f);
                    donnees[depart + i] += Voix(phase, note, Mathf.Lerp(1400f, 1000f, u), 400f, 10) * rauque * enveloppe;
                }
            }
            return SonsEau.Creer("Caquetement", donnees, 0.75f, 0f);
        }

        // Somme des harmoniques de la note (jusqu'à 8 kHz) ; celles à moins de « largeur » Hz du formant ressortent.
        static float Voix(float phase, float note, float formant, float largeur, int harmoniques)
        {
            float somme = 0f;
            for (int n = 1; n <= harmoniques; n++)
            {
                float f = note * n;
                if (f > 8000f) break;
                float ecart = (f - formant) / largeur;
                somme += Mathf.Sin(phase * n) * (1f / n) * (0.3f + 2.5f * Mathf.Exp(-ecart * ecart));
            }
            return somme;
        }
    }
}
