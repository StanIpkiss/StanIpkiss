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

        // (2026-12-18) Un coup de sabot sur la rampe et le plancher du van : un choc sourd et creux (le plancher résonne un peu), trois
        // variantes pour que les pas ne se répètent pas.
        static readonly AudioClip[] sabotsBois = new AudioClip[3];
        public static AudioClip SabotSurBois(int variante)
        {
            variante = Mathf.Clamp(variante, 0, sabotsBois.Length - 1);
            return sabotsBois[variante] ? sabotsBois[variante] : (sabotsBois[variante] = CreerSabotSurBois(variante));
        }

        static AudioClip CreerSabotSurBois(int variante)
        {
            const float duree = 0.28f;
            var hasard = new System.Random(11 + variante);
            var donnees = new float[(int)(Frequence * duree)];
            float grave = 95f + 12f * variante, creux = 310f + 45f * variante, claque = 1150f + 160f * variante;
            float bruit = 0f;
            for (int i = 0; i < donnees.Length; i++)
            {
                float t = i / (float)Frequence;
                // le choc : un peu de bruit très bref (le sabot qui frappe), filtré pour rester sourd
                float b = (float)(hasard.NextDouble() * 2.0 - 1.0);
                bruit += 0.35f * (b - bruit);
                float choc = bruit * Mathf.Exp(-t / 0.006f) * 1.6f;
                // le plancher qui résonne : un grave qui tombe vite, un creux un peu plus long, une petite claque de bois
                float corpsGrave = Mathf.Sin(2f * Mathf.PI * grave * t * (1f - 0.6f * t)) * Mathf.Exp(-t / 0.05f);
                float corpsCreux = Mathf.Sin(2f * Mathf.PI * creux * t) * Mathf.Exp(-t / 0.035f) * 0.55f;
                float corpsClaque = Mathf.Sin(2f * Mathf.PI * claque * t) * Mathf.Exp(-t / 0.012f) * 0.3f;
                float attaque = Mathf.Clamp01(t / 0.0015f);
                donnees[i] = (choc + corpsGrave + corpsCreux + corpsClaque) * attaque;
            }
            return SonsEau.Creer("SabotSurBois" + variante, donnees, 0.85f, 0f);
        }

        // (2026-12-19) Un coup de sabot sur la terre : plus sourd et plus court que sur le bois, trois variantes (le troupeau qu'on conduit).
        static readonly AudioClip[] sabotsTerre = new AudioClip[3];
        public static AudioClip SabotSurTerre(int variante)
        {
            variante = Mathf.Clamp(variante, 0, sabotsTerre.Length - 1);
            if (sabotsTerre[variante]) return sabotsTerre[variante];
            const float duree = 0.16f;
            var hasard = new System.Random(31 + variante);
            var donnees = new float[(int)(Frequence * duree)];
            float grave = 68f + 9f * variante, bruit = 0f;
            for (int i = 0; i < donnees.Length; i++)
            {
                float t = i / (float)Frequence;
                float b = (float)(hasard.NextDouble() * 2.0 - 1.0);
                bruit += 0.12f * (b - bruit);
                donnees[i] = (Mathf.Sin(2f * Mathf.PI * grave * t * (1f - 1.2f * t)) * Mathf.Exp(-t / 0.035f) + bruit * Mathf.Exp(-t / 0.02f) * 1.8f)
                             * Mathf.Clamp01(t / 0.002f) * Mathf.Clamp01((duree - t) / 0.03f);
            }
            return sabotsTerre[variante] = SonsEau.Creer("SabotSurTerre" + variante, donnees, 0.8f, 0f);
        }

        // (2026-12-19) Une bête a pris sa place dans la remorque : une barre de bois qui tombe dans son crochet de fer. Le choc sourd, puis le fer qui
        // sonne un instant. Sa hauteur monte avec les places remplies (Remorque.BeteInstallee).
        static AudioClip placePrise;
        public static AudioClip PlacePrise
        {
            get
            {
                if (placePrise) return placePrise;
                const float duree = 0.55f;
                var hasard = new System.Random(47);
                var donnees = new float[(int)(Frequence * duree)];
                float bruit = 0f;
                for (int i = 0; i < donnees.Length; i++)
                {
                    float t = i / (float)Frequence, fer = Mathf.Max(0f, t - 0.045f);
                    float b = (float)(hasard.NextDouble() * 2.0 - 1.0);
                    bruit += 0.3f * (b - bruit);
                    float bois = (bruit * Mathf.Exp(-t / 0.008f) * 1.5f + Mathf.Sin(2f * Mathf.PI * 105f * t) * Mathf.Exp(-t / 0.07f)
                                  + Mathf.Sin(2f * Mathf.PI * 262f * t) * Mathf.Exp(-t / 0.05f) * 0.6f) * Mathf.Clamp01(t / 0.0015f);
                    float sonne = t < 0.045f ? 0f : (Mathf.Sin(2f * Mathf.PI * 524f * fer) * Mathf.Exp(-fer / 0.13f) * 0.42f
                                  + Mathf.Sin(2f * Mathf.PI * 1180f * fer) * Mathf.Exp(-fer / 0.07f) * 0.2f
                                  + Mathf.Sin(2f * Mathf.PI * 1930f * fer) * Mathf.Exp(-fer / 0.035f) * 0.1f) * Mathf.Clamp01(fer / 0.001f);
                    donnees[i] = (bois + sonne) * Mathf.Clamp01((duree - t) / 0.05f);
                }
                return placePrise = SonsEau.Creer("PlacePrise", donnees, 0.85f, 0f);
            }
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
