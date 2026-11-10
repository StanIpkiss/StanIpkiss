using UnityEngine;

namespace Ranch
{
    // Sons des véhicules fabriqués par code, comme SonsBetes.
    public static class SonsVehicules
    {
        const int Frequence = 44100;
        // 0,6 s : les deux notes y font un nombre entier de périodes (252 et 315), la boucle ne claque pas.
        const int Echantillons = 26460;
        const float NoteBasse = 420f, NoteHaute = 525f;

        static AudioClip klaxon;

        public static AudioClip Klaxon => klaxon ? klaxon : (klaxon = CreerKlaxon());

        // Deux notes tenues, écrêtées : le son nasillard d'un avertisseur.
        static AudioClip CreerKlaxon()
        {
            var donnees = new float[Echantillons];
            for (int i = 0; i < donnees.Length; i++)
            {
                float t = i / (float)Frequence;
                float somme = Mathf.Sin(2f * Mathf.PI * NoteBasse * t) + 0.8f * Mathf.Sin(2f * Mathf.PI * NoteHaute * t);
                donnees[i] = Mathf.Clamp(somme * 1.6f, -1f, 1f);
            }
            return SonsEau.Creer("Klaxon", donnees, 0.8f, 0f);
        }
    }
}
