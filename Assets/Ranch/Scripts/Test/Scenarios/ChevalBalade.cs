#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace Ranch.Tests
{
    // Un cheval à soi, hors du box, laissé seul (Cheval, « Dehors : il se balade ») : rassasié (sinon il broute), il se balade dans son cercle (rayonBalade)
    // au lieu de rester planté. Observé 45 s : combien de balades, la distance marchée, la part du temps en marche, et jamais loin hors de son cercle.
    public class ChevalBalade : Scenario
    {
        public override string Description => "cheval laissé dehors : il se balade dans son cercle (marche, s'arrête, repart), sans en sortir";
        public override float DureeMax => 60f;

        public override IEnumerator Jouer(Banc banc)
        {
            yield return banc.ChargerScene("Assets/Ranch/Scenes/BacASable.unity");
            yield return banc.Attendre(0.5f);
            var cheval = Object.FindObjectsByType<Cheval>(FindObjectsSortMode.None)
                .FirstOrDefault(c => !c.Sauvage && !BoxCheval.Contenant(c.transform.position) && !RondDebourrage.Contenant(c.transform.position) && !c.EnSelle);
            banc.Verifier(cheval, $"un cheval à soi, hors du box ({(cheval ? cheval.name : "aucun")})");
            if (!cheval) yield break;
            // Rassasié et désaltéré : il ne broute pas (c'est la balade qu'on regarde).
            typeof(Cheval).GetField("faim", BindingFlags.NonPublic | BindingFlags.Instance)?.SetValue(cheval, 100f);
            typeof(Cheval).GetField("soif", BindingFlags.NonPublic | BindingFlags.Instance)?.SetValue(cheval, 100f);
            // Le joueur loin (il ne le dérange pas).
            var joueur = Object.FindAnyObjectByType<Joueur>();
            var ctrl = joueur.GetComponent<CharacterController>();
            ctrl.enabled = false;
            joueur.transform.position = cheval.transform.position + new Vector3(30f, 0f, 30f);
            ctrl.enabled = true;
            yield return banc.Attendre(1f);
            banc.CameraSuit("dessus", cheval.transform, new Vector3(0f, 14f, -8f), 0f, 60f, true);

            int balades = 0;
            bool avant = false;
            float marche = 0f, horsCercle = 0f, enMarche = 0f, total = 0f;
            Vector3 precedente = cheval.transform.position;
            bool image = false;
            for (float t = 0f; t < 45f; t += Time.deltaTime)
            {
                yield return null;
                bool b = cheval.SeBalade;
                if (b && !avant) balades++;
                avant = b;
                Vector3 pas = cheval.transform.position - precedente;
                pas.y = 0f;
                precedente = cheval.transform.position;
                marche += pas.magnitude;
                total += Time.deltaTime;
                if (pas.magnitude / Mathf.Max(Time.deltaTime, 1e-4f) > 0.3f) enMarche += Time.deltaTime;
                Vector3 ecart = cheval.transform.position - cheval.CentreBalade;
                ecart.y = 0f;
                horsCercle = Mathf.Max(horsCercle, ecart.magnitude - cheval.RayonBalade);
                if (!image && t > 20f) { image = true; banc.Capturer("balade"); }
            }
            banc.Mesurer("balades_en_45s", balades);
            banc.Mesurer("distance_marchee_m", marche);
            banc.Mesurer("part_du_temps_en_marche", enMarche / Mathf.Max(total, 1e-4f));
            banc.Mesurer("hors_du_cercle_max_m", Mathf.Max(0f, horsCercle));
            banc.Note($"{cheval.name} : {balades} balades en 45 s, {marche:F1} m marchés, {enMarche / total * 100f:F0} % du temps en marche, cercle de {cheval.RayonBalade} m");
            banc.Verifier(balades >= 2 && marche > 5f, $"il se balade ({balades} fois, {marche:F1} m)");
            banc.Verifier(horsCercle < 1.5f, $"il reste dans son cercle (au plus {Mathf.Max(0f, horsCercle):F1} m dehors)");
        }
    }
}
#endif
