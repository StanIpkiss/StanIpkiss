#if UNITY_EDITOR
using System.Collections;
using UnityEngine;

namespace Ranch.Tests
{
    // Les stats Endurance et Vitesse (StatsCheval) des trois profils : un cheval Athlétique (Compétition), Équilibré (Particulier) et Robuste
    // (Centre équestre), chacun avec sa MorphologieCheval, galopent en grands cercles dans l'arène (mode Pilote), galop toujours demandé.
    // Mesures : temps de galop tenu (vitesse au-dessus du milieu trot-galop), vitesse de galop, ce qu'il fait une fois vidé (trot, pas), et le
    // retour au galop quand la réserve est remontée. Attendu (barème réglé par Benjamin le 2026-11-02) : 45 / 35 / 60 s ; galop ×1,3 / ×1 / ×0,8.
    public class ChevalEndurance : Scenario
    {
        public override string Description => "endurance et vitesse des trois profils : galop tenu, vitesse, ralentit seul une fois vidé";
        public override float DureeMax => 120f;

        // Dans l'ordre : Compétition, Particulier, Centre équestre (les vérifications de vitesse comparent 0, 1, 2), puis sans spécialisation.
        static readonly (string nom, float athletique, float robuste, float particulier, float attendu)[] Profils =
        {
            ("athletique", 1f, 0f, 0f, 45f), ("equilibre", 0f, 0f, 1f, 35f), ("robuste", 0f, 1f, 0f, 60f), ("sans_specialisation", 0f, 0f, 0f, 20f),
        };

        public override IEnumerator Jouer(Banc banc)
        {
            banc.Sol(600f, Banc.Arene);
            int n = Profils.Length;
            var chevaux = new Cheval[n];
            var stats = new StatsCheval[n];
            for (int i = 0; i < n; i++)
            {
                var objet = banc.Poser("Cheval", Banc.Arene + new Vector3((i - 1.5f) * 140f, 0.05f, 0f));
                objet.name = "Cheval " + Profils[i].nom;
                objet.AddComponent<MorphologieCheval>().Regler(Profils[i].athletique, Profils[i].robuste);
                chevaux[i] = objet.GetComponent<Cheval>();
                stats[i] = chevaux[i].Stats;
                banc.Verifier(stats[i], $"{Profils[i].nom} : StatsCheval présent");
                if (!stats[i]) yield break;
                stats[i].VersParticulier = Profils[i].particulier;
                stats[i].Remplir();
                banc.Note($"{Profils[i].nom} : réserve {stats[i].EnduranceMax:F0} s, vitesse ×{stats[i].FacteurVitesse:F2}, vie max {stats[i].VieMax:F0}");
                chevaux[i].Pilote = true;
                chevaux[i].PiloteAllure = chevaux[i].NombreAllures - 1;
                chevaux[i].PiloteAvance = true;
            }
            banc.CameraSuit("profil", chevaux[1].transform, new Vector3(12f, 4f, 0f), 2.0f, 40f);

            float galopBase = chevaux[0].VitesseAllure(chevaux[0].NombreAllures - 1), trotBase = chevaux[0].VitesseAllure(1);
            var tenu = new float[n];        // secondes au galop avant d'être vidé
            var vMax = new float[n];
            var vide = new bool[n];
            var momentVide = new float[n];
            var vApresVide = new float[n];   // vitesse 6 s après avoir été vidé
            var regalop = new float[n];      // secondes entre « vidé » et le retour au galop
            float t = 0f;
            while (t < 110f)
            {
                yield return null;
                float dt = Time.deltaTime;
                t += dt;
                for (int i = 0; i < n; i++)
                {
                    var c = chevaux[i];
                    c.PiloteDirection = 0.3f;   // de grands cercles (rayon ~35 m au galop)
                    float v = c.Vitesse;
                    float milieu = (trotBase + galopBase) * 0.5f * stats[i].FacteurVitesse;
                    if (!vide[i])
                    {
                        vMax[i] = Mathf.Max(vMax[i], v);
                        if (v > milieu) tenu[i] += dt;
                        if (stats[i].EpuiseGalop) { vide[i] = true; momentVide[i] = t; }
                    }
                    else
                    {
                        if (vApresVide[i] == 0f && t - momentVide[i] >= 6f) vApresVide[i] = v;
                        if (regalop[i] == 0f && t - momentVide[i] > 6f && v > milieu) regalop[i] = t - momentVide[i];
                    }
                }
                if (Mathf.Repeat(t, 1f) < dt)
                    for (int i = 0; i < n; i++) banc.Mesurer($"endurance_{Profils[i].nom}", stats[i].EndurancePourcent);
            }
            for (int i = 0; i < n; i++)
            {
                var p = Profils[i];
                banc.Mesurer($"galop_tenu_{p.nom}", tenu[i]);
                banc.Mesurer($"vitesse_max_{p.nom}", vMax[i]);
                banc.Note($"{p.nom} : galop tenu {tenu[i]:F1} s (attendu ~{p.attendu:F0}), vitesse max {vMax[i]:F2} m/s, 6 s après vidé {vApresVide[i]:F2} m/s, " +
                          $"regalope après {regalop[i]:F1} s");
                banc.Verifier(vide[i], $"{p.nom} : finit par être vidé");
                banc.Verifier(Mathf.Abs(tenu[i] - p.attendu) < p.attendu * 0.15f, $"{p.nom} : galop tenu proche de {p.attendu:F0} s ({tenu[i]:F1} s)");
                float trot = trotBase * stats[i].FacteurVitesse;
                banc.Verifier(vide[i] && vApresVide[i] < trot * 1.1f, $"{p.nom} : vidé, il ralentit seul au trot ({vApresVide[i]:F2} m/s 6 s après, son trot {trot:F2})");
            }
            banc.Verifier(vMax[0] > vMax[1] * 1.08f && vMax[2] < vMax[1] * 0.92f && vMax[3] < vMax[1],
                $"vitesses de galop : athlétique {vMax[0]:F2} > équilibré {vMax[1]:F2} > robuste {vMax[2]:F2} ; sans spécialisation {vMax[3]:F2} sous l'équilibré");
        }
    }
}
#endif
