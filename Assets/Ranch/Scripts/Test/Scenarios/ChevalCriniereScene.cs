#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace Ranch.Tests
{
    // La crinière des chevaux de la scène ouverte (ceux que Benjamin monte, pas un cheval neuf du banc) : la physique tourne-t-elle, avec quelles valeurs,
    // la peau est-elle trouvée, combien les mèches pendent ; une image vue du cavalier pour chacun.
    public class ChevalCriniereScene : Scenario
    {
        public override string Description => "la crinière des chevaux de la scène ouverte : composant, réglages, mèches qui pendent, vue du cavalier";
        public override float DureeMax => 30f;

        public override IEnumerator Jouer(Banc banc)
        {
            yield return banc.ChargerScene("Assets/Ranch/Scenes/BacASable.unity");
            yield return banc.Attendre(2.5f);
            var chevaux = Object.FindObjectsByType<Cheval>(FindObjectsSortMode.None);
            banc.Note($"{chevaux.Length} cheval(aux) dans la scène");
            const BindingFlags Prive = BindingFlags.Instance | BindingFlags.NonPublic;
            int n = 0;
            foreach (var cheval in chevaux)
            {
                var crins = cheval.GetComponentInChildren<RessortsCrins>(true);
                var anime = cheval.transform.Find("ModeleAnime");
                string valeurs = crins ? string.Join(", ", new[] { "raideur", "raideurPointe", "amortissement", "gravite", "traine", "angleMax", "angleMaxToupet", "epaisseur", "pliMax" }
                    .Select(c => $"{c} {typeof(RessortsCrins).GetField(c, Prive)?.GetValue(crins)}")) : "-";
                banc.Note($"{cheval.name} à {cheval.transform.position:F1} : modèle animé {(anime ? "oui" : "NON")}, RessortsCrins {(crins ? (crins.enabled && crins.gameObject.activeInHierarchy ? "actif" : "PRÉSENT MAIS INACTIF") : "ABSENT")}" +
                          (crins ? $", {crins.NombreDeChaines} chaînes, peau {(crins.AvecPeau ? "oui" : "NON")} ; {valeurs}" : ""));
                if (crins)
                {
                    var pend = crins.Affaissement();
                    banc.Note($"{cheval.name} : pointe {pend.descente * 100f:F1} cm sous la forme de Blender, 2e os à {pend.angle:F0}° sous l'horizontale (Blender {pend.angleBlender:F0}°)");
                }
                var c = banc.Camera($"cavalier_{n++}", cheval.transform.TransformPoint(0f, 2.55f, -0.9f), cheval.transform.TransformPoint(0f, 1.75f, 0.6f), 55f);
            }
            banc.Capturer("cavaliers", 480, 270);

            // Essai (rien n'est enregistré) : le premier cheval, ressort presque à zéro, à l'arrêt : seuls le poids et la peau décident.
            var premier = chevaux.Select(ch => ch.GetComponentInChildren<RessortsCrins>(true)).FirstOrDefault(r => r);
            if (!premier) yield break;
            foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).Where(cm => cm.name.StartsWith("Caméra cavalier_") && cm.name != "Caméra cavalier_0")) Object.Destroy(cam.gameObject);
            foreach (var (champ, v) in new[] { ("raideur", 0.002f), ("raideurPointe", 0f) }) typeof(RessortsCrins).GetField(champ, Prive).SetValue(premier, v);
            yield return banc.Attendre(3f);
            var apres = premier.Affaissement();
            banc.Note($"ESSAI ressort presque nul (raideur 0,002, pointe 0) : pointe {apres.descente * 100f:F1} cm sous la forme de Blender, 2e os à {apres.angle:F0}° sous l'horizontale");
            banc.Capturer("essai_ressort_nul", 480, 270);
        }
    }
}
#endif
