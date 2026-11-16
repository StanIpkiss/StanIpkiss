using System.IO;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // La musique du générique (Genere/Audio/Generique.wav, créée une fois ; « Ranch > Régénérer la musique du générique »
    // la refait ; on peut aussi la remplacer par une vraie musique en gardant le nom, ou en mettre une autre dans
    // l'AudioSource de l'étape). Lente et mélancolique, façon western : la mineur, sol, fa, mi, deux fois, puis un
    // dernier accord qui résonne. Une guitare nylon en arpèges (une corde pincée par note : Karplus-Strong), ronde et
    // douce, dans une petite salle. Tout est calculé ici, échantillon par échantillon : aucun son enregistré.
    public static partial class ConstructeurScene
    {
        const string CheminMusiqueGenerique = DossierGenere + "/Audio/Generique.wav";
        const int FrequenceAudio = 44100;

        static AudioClip MusiqueGenerique()
        {
            var existante = AssetDatabase.LoadAssetAtPath<AudioClip>(CheminMusiqueGenerique);
            return existante ? existante : GenererMusiqueGenerique();
        }

        // Refait la musique (écrase Genere/Audio/Generique.wav : si tu y as mis ta propre musique, elle est remplacée).
        [OutilRanch("Ranch/Régénérer la musique du générique")]
        public static void RegenererMusiqueGenerique()
        {
            if (AssetDatabase.LoadAssetAtPath<AudioClip>(CheminMusiqueGenerique) && !Application.isBatchMode &&
                !EditorUtility.DisplayDialog("Régénérer la musique ?", $"{CheminMusiqueGenerique} sera remplacée par la musique générée.",
                    "Régénérer", "Annuler"))
                return;
            var clip = GenererMusiqueGenerique();
            Selection.activeObject = clip;
            EditorGUIUtility.PingObject(clip);
            Debug.Log($"Ranch : musique du générique régénérée ({CheminMusiqueGenerique}).");
        }

        static float FrequenceMidi(int midi) => 440f * Mathf.Pow(2f, (midi - 69) / 12f);

        static AudioClip GenererMusiqueGenerique()
        {
            CreerDossier(DossierGenere, "Audio");
            const float noire = 0.5f, croche = noire / 2f;
            // Les accords (notes MIDI : basse, quinte, octave, tierce).
            int[][] accords =
            {
                new[] { 45, 52, 57, 60 }, // la mineur
                new[] { 43, 50, 55, 59 }, // sol
                new[] { 41, 48, 53, 57 }, // fa
                new[] { 40, 47, 52, 56 }, // mi
            };
            int[] motif = { 0, 1, 2, 3, 2, 1, 2, 3 };
            float mesure = motif.Length * croche;
            int longueur = Mathf.CeilToInt((0.5f + 2 * accords.Length * mesure + 7f) * FrequenceAudio);
            var guitare = new float[longueur];
            var hasard = new System.Random(1868);

            // ───── La guitare : chaque corde sonne jusqu'à ce qu'on la rejoue (comme sur une vraie guitare) ─────
            float temps = 0.5f;
            var notes = new System.Collections.Generic.List<(int midi, float debut, float volume, int corde)>();
            for (int tour = 0; tour < 2; tour++)
                foreach (var accord in accords)
                {
                    for (int i = 0; i < motif.Length; i++)
                    {
                        int corde = motif[i];
                        // La basse plus forte, et un peu d'irrégularité (on joue à la main).
                        float volume = (corde == 0 ? 0.6f : 0.32f) * (0.9f + 0.2f * (float)hasard.NextDouble());
                        notes.Add((accord[corde], temps + i * croche + (float)hasard.NextDouble() * 0.01f, volume, corde));
                    }
                    temps += mesure;
                }
            for (int i = 0; i < notes.Count; i++)
            {
                var note = notes[i];
                float suivante = temps + 0.05f;
                for (int j = i + 1; j < notes.Count; j++)
                    if (notes[j].corde == note.corde) { suivante = notes[j].debut; break; }
                Pincer(guitare, note.midi, note.debut, note.volume, suivante - note.debut + 0.04f, hasard);
            }
            // Le dernier accord de la mineur, égrené lentement, qui résonne.
            var dernier = accords[0];
            for (int i = 0; i < dernier.Length; i++) Pincer(guitare, dernier[i], temps + i * 0.08f, i == 0 ? 0.5f : 0.34f, 6f, hasard);

            // ───── La guitare dans une petite salle ─────
            var son = Reverberation(guitare, 0.18f, 0.8f);
            float crete = 0.0001f;
            foreach (float v in son) crete = Mathf.Max(crete, Mathf.Abs(v));
            int fondu = FrequenceAudio * 2;
            for (int i = 0; i < longueur; i++)
            {
                float k = i > longueur - fondu ? (longueur - i) / (float)fondu : 1f;
                son[i] = son[i] / crete * 0.8f * k;
            }

            EcrireWav(CheminMusiqueGenerique, son, FrequenceAudio);
            AssetDatabase.ImportAsset(CheminMusiqueGenerique, ImportAssetOptions.ForceUpdate);
            return AssetDatabase.LoadAssetAtPath<AudioClip>(CheminMusiqueGenerique);
        }

        // ───── Les instruments ─────

        // Une corde de guitare nylon pincée (Karplus-Strong) : une boucle de bruit qui s'adoucit à chaque tour et
        // s'éteint. Le pincement est très adouci (le gras du doigt sur du nylon : un son rond, sans grésillement), la
        // boucle est accordée juste (son filtre la retarde d'un demi-échantillon), l'attaque monte en 4 ms (pas de clic)
        // et la note s'éteint en douceur au bout de « duree ».
        static void Pincer(float[] son, int midi, float debut, float volume, float duree, System.Random hasard)
        {
            int n = Mathf.Max(2, Mathf.RoundToInt(FrequenceAudio / FrequenceMidi(midi) - 0.5f));
            var corde = new float[n];
            float lisse = 0f, plusLisse = 0f, moyenne = 0f;
            for (int i = 0; i < n; i++)
            {
                lisse += 0.2f * ((float)(hasard.NextDouble() * 2 - 1) - lisse);
                plusLisse += 0.35f * (lisse - plusLisse);
                corde[i] = plusLisse;
                moyenne += plusLisse / n;
            }
            for (int i = 0; i < n; i++) corde[i] -= moyenne;
            int depart = Mathf.RoundToInt(debut * FrequenceAudio), fin = Mathf.Min(son.Length, depart + Mathf.RoundToInt(duree * FrequenceAudio));
            int attaque = Mathf.RoundToInt(0.004f * FrequenceAudio), extinction = Mathf.RoundToInt(0.08f * FrequenceAudio);
            int k = 0;
            for (int i = depart; i < fin; i++)
            {
                int suivant = (k + 1) % n;
                float valeur = corde[k];
                corde[k] = 0.4982f * (corde[k] + corde[suivant]);
                float enveloppe = Mathf.Min(1f, (i - depart) / (float)attaque) * Mathf.Min(1f, (fin - i) / (float)extinction);
                son[i] += valeur * volume * enveloppe;
                k = suivant;
            }
        }

        // ───── La salle ─────

        // Une réverbération (Schroeder) : quatre échos qui se répètent en s'adoucissant (la salle), puis deux filtres qui
        // les diffusent. « mouille » : la part de la salle dans le son ; « taille » : la durée de la traîne (0 à 1).
        static float[] Reverberation(float[] sec, float mouille, float taille)
        {
            var sortie = new float[sec.Length];
            var salle = new float[sec.Length];
            foreach (int retard in new[] { 1557, 1617, 1491, 1422 })
            {
                var tampon = new float[retard];
                float douceur = 0f;
                int k = 0;
                for (int i = 0; i < sec.Length; i++)
                {
                    float sorti = tampon[k];
                    douceur += 0.6f * (sorti - douceur);
                    tampon[k] = sec[i] + douceur * taille;
                    salle[i] += sorti * 0.25f;
                    k = (k + 1) % retard;
                }
            }
            foreach (int retard in new[] { 225, 556 })
            {
                var tampon = new float[retard];
                int k = 0;
                for (int i = 0; i < salle.Length; i++)
                {
                    float retarde = tampon[k];
                    float entree = salle[i];
                    tampon[k] = entree + retarde * 0.5f;
                    salle[i] = retarde - entree * 0.5f;
                    k = (k + 1) % retard;
                }
            }
            for (int i = 0; i < sec.Length; i++) sortie[i] = sec[i] * (1f - mouille) + salle[i] * mouille;
            return sortie;
        }

        // Un fichier WAV mono, 16 bits.
        static void EcrireWav(string chemin, float[] son, int frequence)
        {
            using var fichier = new BinaryWriter(File.Create(chemin));
            int octets = son.Length * 2;
            fichier.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            fichier.Write(36 + octets);
            fichier.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
            fichier.Write(16);
            fichier.Write((short)1);
            fichier.Write((short)1);
            fichier.Write(frequence);
            fichier.Write(frequence * 2);
            fichier.Write((short)2);
            fichier.Write((short)16);
            fichier.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            fichier.Write(octets);
            foreach (float v in son) fichier.Write((short)Mathf.Clamp(Mathf.RoundToInt(v * 32767f), -32768, 32767));
        }
    }
}
