using UnityEngine;

namespace Ranch
{
    // LA BÊTE QUI SUIT NE RESTE PAS COINCÉE DERRIÈRE JOHN (2026-12-19). Journal : Capucine 3 à 9,7 m de lui, Hercule 4 arrêté 9,5 s, butant contre un coin
    // qu'il avait rasé (elle est bien plus large que lui). Elle passe alors sur SA trace, là où il est passé.
    // (Aller à la remorque à pied : « Choisir cette bête », puis on la pousse, TroupeauChoisi. Pas choisie, elle n'y monte jamais.)
    public partial class Bovin
    {
        const float DureeControleSuivi = 0.6f, LongueurPassage = 1.8f;
        static readonly RaycastHit[] surLaTrace = new RaycastHit[16];
        Vector3 placeControle;
        float debutControle = -10f, dernierSuivi = -10f, passageRestant;

        // Elle veut aller à « vise » ; vrai : elle vient de faire ce pas sans buter (elle était coincée).
        bool PasserSurSaTrace(Vector3 vise, float vitesse)
        {
            Vector3 ici = transform.position, vers = Vector3.ProjectOnPlane(vise - ici, Vector3.up);
            float distance = vers.magnitude;
            bool repart = Time.time - dernierSuivi > 0.25f;
            dernierSuivi = Time.time;
            if (repart) passageRestant = 0f;
            if (distance < 0.05f) return false;
            vers /= distance;
            if (passageRestant > 0f)
            {
                if (!TraceLibre(ici, vers, distance)) { passageRestant = 0f; return false; }
                float pas = Mathf.Min(distance, vitesse * Time.deltaTime);
                passageRestant -= pas;
                Regarder(vise);
                Vector3 p = ici + vers * pas;
                p.y = TerrainJeu.SolOuRoute(p, ici.y, transform);
                corps.enabled = false;   // (il ne laisse pas déplacer la bête autrement)
                transform.position = p;
                corps.enabled = true;
                debutControle = Time.time;
                placeControle = p;
                return true;
            }
            // (elle se tourne d'abord : elle n'est pas coincée)
            if (repart || Vector3.Dot(transform.forward, vers) < 0.7f)
            {
                debutControle = Time.time;
                placeControle = ici;
                return false;
            }
            if (Time.time - debutControle < DureeControleSuivi) return false;
            float fait = Vector3.ProjectOnPlane(ici - placeControle, Vector3.up).magnitude;
            debutControle = Time.time;
            placeControle = ici;
            if (fait < vitesse * DureeControleSuivi * 0.3f && TraceLibre(ici, vers, distance))
            {
                passageRestant = LongueurPassage;
                TroupeauChoisi.Noter($"COINCÉE derrière John : {Nom} en {ici:0.0}, elle passe sur sa trace");
            }
            return false;
        }

        // Le chemin de John est-il vraiment ouvert (à sa largeur à lui) ? Une barrière refermée, une clôture sautée, la rampe : non, elle attend.
        bool TraceLibre(Vector3 ici, Vector3 vers, float distance)
        {
            foreach (var r in Remorque.Toutes) if (r && r.SurLaRampe(ici + vers * distance, 0.5f)) return false;
            int n = Physics.SphereCastNonAlloc(ici + Vector3.up * 0.9f, 0.15f, vers, surLaTrace, distance + 0.3f, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var c = surLaTrace[i].collider;
                if (c is CharacterController || c.GetComponentInParent<Animal>() || c.GetComponentInParent<Joueur>()) continue;
                return false;
            }
            return true;
        }
    }
}
