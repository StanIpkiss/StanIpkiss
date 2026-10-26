using UnityEngine;

namespace Ranch
{
    // Latence audio courte (accord de Benjamin, 2026-10-26) : avec le tampon par défaut (« Best performance », 1024 × 4 à 48 kHz), un son part jusqu'à
    // 85 ms après qu'on l'a demandé : le bruit des sabots arrivait après le contact. Au lancement du jeu, le tampon passe à `ReglagesRanch.tamponAudio`
    // (256 par défaut, ~21 ms ; 0 : celui du projet). Le réglage du projet (Project Settings > Audio) ne suffisait pas : changé hors de son panneau,
    // Unity ne l'applique pas au son déjà lancé. Si le changement échoue, le tampon d'avant est remis ; le tampon obtenu est écrit dans la console.
    // (Les réglages ne sont pas encore chargés à ce moment dans un jeu exporté : 256 y est utilisé.)
    public static class LatenceAudio
    {
        const int ParDefaut = 256;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Regler()
        {
            int voulu = ReglagesRanch.Charges ? ReglagesRanch.Charges.tamponAudio : ParDefaut;
            var avant = AudioSettings.GetConfiguration();
            if (voulu <= 0 || avant.dspBufferSize == voulu) return;
            var config = avant;
            config.dspBufferSize = voulu;
            if (!AudioSettings.Reset(config))
            {
                AudioSettings.Reset(avant);
                Debug.LogWarning($"LatenceAudio : le tampon audio n'a pas pu passer de {avant.dspBufferSize} à {voulu} : gardé à {avant.dspBufferSize}.");
                return;
            }
            Debug.Log($"LatenceAudio : tampon audio {avant.dspBufferSize} -> {AudioSettings.GetConfiguration().dspBufferSize} échantillons.");
        }
    }
}
