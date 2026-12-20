using UnityEngine;

namespace Ranch
{
    // UN CHEVAL NE MONTE PAS SUR LA RAMPE D'UNE REMORQUE (2026-12-19, Benjamin : « j'ai eu le cheval qui a essayé de monter dans la remorque, j'ai
    // pas trop compris »). La rampe est une pente douce : il la prenait pour du sol (DistanceLibre ne compte pas les pentes), en selle comme
    // en balade tout seul. Il s'arrête maintenant devant, comme devant un mur. Il y monte toujours quand on l'y mène à la longe (Remorque.Interagir).
    public partial class Cheval
    {
        const float MargeRampe = 0.2f, PasRampe = 0.2f;
        bool rampeDevant;   // la rampe est sur son chemin : au galop aussi il freine (il ne la percute pas)

        // De son nez (ou de sa croupe, sens -1) à la rampe ouverte la plus proche, tout droit ; « portee » : rien devant.
        float DistanceRampe(float sens, float portee)
        {
            Vector3 ici = transform.position, vers = transform.forward * sens, cote = transform.right * demiSection.x;
            float mieux = portee;
            foreach (var r in Remorque.Toutes)
            {
                if (!r || (r.PiedDeRampe - ici).sqrMagnitude > (portee + 8f) * (portee + 8f)) continue;
                if (r.SurLaRampe(ici, MargeRampe)) continue;   // (il est déjà dessus : il peut en sortir)
                for (float d = 0f; d < mieux; d += PasRampe)
                {
                    Vector3 nez = ici + vers * (demiLongueur + d);
                    if (!r.SurLaRampe(nez, MargeRampe) && !r.SurLaRampe(nez + cote, MargeRampe) && !r.SurLaRampe(nez - cote, MargeRampe)) continue;
                    mieux = d;
                    break;
                }
            }
            return mieux;
        }

        // En balade, seul : pas de but sur une rampe, ni de l'autre côté.
        bool RampeEntre(Vector3 a, Vector3 b)
        {
            int pas = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(a, b) / 0.5f));
            foreach (var r in Remorque.Toutes)
            {
                if (!r) continue;
                for (int i = 1; i <= pas; i++) if (r.SurLaRampe(Vector3.Lerp(a, b, i / (float)pas), 1.2f)) return true;
            }
            return false;
        }
    }
}
