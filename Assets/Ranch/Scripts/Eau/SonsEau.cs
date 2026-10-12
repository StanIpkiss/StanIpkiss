using UnityEngine;

namespace Ranch
{
    // Sons d'eau fabriqués par code (aucun fichier audio dans le projet).
    // Le « glouglou » de l'écoulement est fait de petites bulles dont la note
    // monte : c'est ce qui donne l'impression de liquide, et c'est ce qui permet
    // de faire monter la hauteur du son à mesure que le bac se remplit.
    public static class SonsEau
    {
        const int Frequence = 44100;

        static AudioClip plouf;
        static AudioClip ecoulement;

        public static AudioClip Plouf => plouf ? plouf : (plouf = CreerPlouf());
        public static AudioClip Ecoulement => ecoulement ? ecoulement : (ecoulement = CreerEcoulement());

        // Choc sourd + gerbe de bruit qui s'assombrit + quelques bulles.
        static AudioClip CreerPlouf()
        {
            var hasard = new System.Random(7);
            var donnees = new float[(int)(Frequence * 0.6f)];
            float filtre = 0f, phaseChoc = 0f;
            for (int i = 0; i < donnees.Length; i++)
            {
                float t = i / (float)Frequence;
                float bruit = (float)(hasard.NextDouble() * 2.0 - 1.0);
                filtre += Mathf.Lerp(0.6f, 0.04f, t / 0.6f) * (bruit - filtre);
                phaseChoc += 2f * Mathf.PI * (70f + 60f * Mathf.Exp(-t * 30f)) / Frequence;
                float choc = Mathf.Sin(phaseChoc) * Mathf.Exp(-t * 18f);
                donnees[i] = filtre * 1.6f * Mathf.Exp(-t * 7f) + choc * 0.7f;
            }
            for (int b = 0; b < 6; b++)
                AjouterBulle(donnees, 0.05f + (float)hasard.NextDouble() * 0.3f,
                    500f + (float)hasard.NextDouble() * 700f, 0.25f * (float)hasard.NextDouble() + 0.1f);
            return Creer("Plouf", donnees, 0.85f, 0f);
        }

        // Boucle de 2 s : souffle d'eau filtré + une quarantaine de bulles par seconde.
        static AudioClip CreerEcoulement()
        {
            const float duree = 2f, fondu = 0.2f;
            var hasard = new System.Random(11);
            var donnees = new float[(int)(Frequence * (duree + fondu))];
            float bas = 0f, tresBas = 0f;
            for (int i = 0; i < donnees.Length; i++)
            {
                float bruit = (float)(hasard.NextDouble() * 2.0 - 1.0);
                bas += 0.18f * (bruit - bas);
                tresBas += 0.01f * (bas - tresBas);
                float t = i / (float)Frequence;
                float houle = 0.75f + 0.25f * Mathf.Sin(t * 7.3f) * Mathf.Sin(t * 2.1f + 1f);
                donnees[i] = (bas - tresBas) * 0.9f * houle;
            }
            int nombreBulles = (int)(40 * (duree + fondu));
            for (int b = 0; b < nombreBulles; b++)
                AjouterBulle(donnees, (float)hasard.NextDouble() * (duree + fondu),
                    350f + (float)hasard.NextDouble() * 1100f, 0.08f + 0.22f * (float)hasard.NextDouble());
            return Creer("Ecoulement", donnees, 0.6f, fondu);
        }

        // Une bulle = une sinusoïde brève dont la note monte en s'éteignant.
        static void AjouterBulle(float[] donnees, float debut, float frequence, float amplitude)
        {
            int depart = (int)(debut * Frequence);
            int longueur = (int)(Frequence * 0.04f);
            float phase = 0f;
            for (int i = 0; i < longueur && depart + i < donnees.Length; i++)
            {
                float t = i / (float)Frequence;
                phase += 2f * Mathf.PI * frequence * (1f + t * 25f) / Frequence;
                float enveloppe = Mathf.Min(1f, t * 2000f) * Mathf.Exp(-t * 90f);
                donnees[depart + i] += Mathf.Sin(phase) * amplitude * enveloppe;
            }
        }

        // Normalise, puis replie la fin sur le début (fondu enchaîné) pour une boucle sans clic.
        internal static AudioClip Creer(string nom, float[] donnees, float crete, float fondu)
        {
            float max = 0.0001f;
            foreach (float v in donnees) max = Mathf.Max(max, Mathf.Abs(v));
            for (int i = 0; i < donnees.Length; i++) donnees[i] *= crete / max;

            int recouvrement = (int)(fondu * Frequence);
            int longueur = donnees.Length - recouvrement;
            for (int i = 0; i < recouvrement; i++)
            {
                float a = i / (float)recouvrement;
                donnees[i] = donnees[i] * a + donnees[longueur + i] * (1f - a);
            }

            var clip = AudioClip.Create(nom, longueur, 1, Frequence, false);
            var finales = new float[longueur];
            System.Array.Copy(donnees, finales, longueur);
            clip.SetData(finales, 0);
            return clip;
        }
    }
}
