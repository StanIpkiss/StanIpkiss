#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using UnityEngine;

namespace Ranch.Tests
{
    // Le cheval (prefab Chevaux/Cheval, mené par son mode Pilote) tient le pas, le trot, puis le galop : le contrôleur d'animation prend-il le bon état, les
    // sabots posés glissent-ils ? Images de profil et en trois-quarts à chaque allure.
    public class ChevalAllures : Scenario
    {
        public override string Description => "le pas, le trot et le galop jouent la bonne animation, les sabots posés ne glissent pas trop";
        public override float DureeMax => 60f;

        public override IEnumerator Jouer(Banc banc)
        {
            banc.Sol(300f);
            var objet = banc.Poser("Cheval", new Vector3(0f, 0.05f, 0f));
            var cheval = objet.GetComponent<Cheval>();
            var animator = objet.GetComponentInChildren<Animator>();
            banc.Verifier(animator, "le prefab Cheval a son modèle animé (Animator)");
            if (!animator) yield break;
            cheval.Pilote = true;
            banc.CameraSuit("profil", objet.transform, new Vector3(7f, 1.8f, 0f), 1.3f, 35f);
            banc.CameraSuit("trois_quarts", objet.transform, new Vector3(-4f, 2.4f, -6f), 1.2f, 40f);
            var sabots = new[] { "f_leg_5_L", "f_leg_5_R", "b_leg_5_L", "b_leg_5_R" }
                .Select(n => objet.GetComponentsInChildren<Transform>().First(t => t.name == n)).ToArray();

            yield return banc.Attendre(1.0f);
            banc.Capturer("repos");
            var allures = new[] { ("pas", 0, "Marche"), ("trot", 1, "Trot"), ("galop", 2, "Galop") };
            foreach (var (nom, indice, etat) in allures)
            {
                cheval.PiloteAllure = indice;
                cheval.PiloteAvance = true;
                float cible = cheval.VitesseAllure(indice);
                yield return banc.AttendreJusqua(() => cheval.Vitesse >= cible - 0.2f, 8f, $"{nom} : vitesse {cible:F1} m/s atteinte");
                yield return banc.Attendre(1.2f);   // l'animation se pose

                banc.ArreterDeSuivre();
                for (int i = 0; i < sabots.Length; i++) banc.Suivre($"sabot{i}_{nom}", sabots[i]);
                float fin = banc.Temps + 3f;
                bool image1 = false, image2 = false;
                while (banc.Temps < fin)
                {
                    banc.Mesurer($"vitesse_{nom}", cheval.Vitesse);
                    banc.Mesurer($"lecture_{nom}", animator.speed);
                    if (!image1 && banc.Temps > fin - 2.5f) { banc.Capturer(nom + "_a"); image1 = true; }
                    if (!image2 && banc.Temps > fin - 2.3f) { banc.Capturer(nom + "_b"); image2 = true; }
                    yield return null;
                }
                bool bonEtat = animator.GetCurrentAnimatorStateInfo(0).IsName(etat) && !animator.IsInTransition(0);
                banc.Verifier(bonEtat, $"{nom} : l'état du contrôleur est « {etat} » (trouvé : {NomEtat(animator)})");
                float pire = 0f;
                for (int i = 0; i < sabots.Length; i++)
                {
                    var (mediane, p90) = banc.GlissementDesAppuis($"sabot{i}_{nom}");
                    banc.Note($"{nom} : sabot {i} posé : vitesse médiane {mediane:F2} m/s, p90 {p90:F2} m/s (le cheval avance à {cheval.Vitesse:F1})");
                    if (!float.IsNaN(mediane)) pire = Mathf.Max(pire, mediane);
                }
                banc.Mesurer($"glissement_median_{nom}", pire);
                // Au pas, la mesure est fiable (sabots posés longtemps). Au trot et au galop les sabots touchent le sol trop brièvement : elle sert de repère
                // (à comparer d'une version à l'autre), pas de verdict.
                if (indice == 0) banc.Verifier(pire < 1.0f, $"{nom} : les sabots posés glissent peu (pire médiane {pire:F2} m/s, limite 1,0)");
            }
            cheval.PiloteAvance = false;
        }

        static string NomEtat(Animator a)
        {
            foreach (var n in new[] { "Repos", "Marche", "Trot", "Canter", "Galop", "Manger", "Recul", "TourneGauche", "TourneDroite", "Cabrage", "Saut" })
                if (a.GetCurrentAnimatorStateInfo(0).IsName(n)) return n + (a.IsInTransition(0) ? " (en fondu)" : "");
            return "?";
        }
    }
}
#endif
