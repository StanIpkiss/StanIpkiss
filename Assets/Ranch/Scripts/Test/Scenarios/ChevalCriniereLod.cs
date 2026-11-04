#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Ranch.Tests
{
    // LOD de la physique de la crinière (2026-10-28, Benjamin : « ça rame trop » avec une chaîne d'os par mèche, 264 os) : près de la caméra elle
    // calcule, loin (au-delà de `distancePhysique`) elle dort et ne coûte rien, et elle repart quand on revient. Mesure le temps de calcul dans les deux cas.
    public class ChevalCriniereLod : Scenario
    {
        public override string Description => "crinière : physique près de la caméra, endormie loin (coût nul), repart au retour";
        public override float DureeMax => 20f;

        public override IEnumerator Jouer(Banc banc)
        {
            banc.Sol(300f, Banc.Arene);
            var objet = banc.Poser("Cheval", Banc.Arene + new Vector3(0f, 0.05f, 0f));
            var crins = objet.GetComponentInChildren<RessortsCrins>();
            banc.Verifier(crins, "la crinière a sa physique");
            if (!crins) yield break;
            Vector3 vise = objet.transform.position + Vector3.up * 1.5f;
            var cam = banc.Camera("CriniereLod", vise + new Vector3(3f, 0.3f, 0f), vise);
            crins.CameraReference = cam;
            cam.enabled = true;   // les caméras du banc ne rendent que sur capture : allumée, la crinière est « à l'écran » comme en jeu

            IEnumerator Mesure(string nom, List<float> ms, float duree)
            {
                Vector4 parties = Vector4.zero;
                for (float fin = banc.Temps + duree; banc.Temps < fin;)
                {
                    yield return null;
                    ms.Add(crins.DureeMs);
                    parties += crins.Parties;
                }
                parties /= ms.Count;
                ms.Sort();
                banc.Mesurer($"crins_ms_{nom}", ms[ms.Count / 2]);
                banc.Note($"{nom} : en moyenne peau du corps {parties.x:F2} ms, préparation {parties.y:F2}, simulation {parties.z:F2}, écriture des os {parties.w:F2}");
            }

            banc.Note($"mode du code de l'éditeur : {UnityEditor.Compilation.CompilationPipeline.codeOptimization} (Debug : C# 2 à 5 fois plus lent)");
            yield return banc.Attendre(1f);
            var pres = new List<float>();
            yield return Mesure("pres", pres, 2f);
            banc.Verifier(!crins.Endormie && pres[pres.Count / 2] > 0f, $"à 3 m de la caméra, la crinière calcule (médiane {pres[pres.Count / 2]:F2} ms)");

            cam.transform.position = vise + new Vector3(40f, 2f, 0f);
            cam.transform.LookAt(vise);
            yield return banc.Attendre(0.5f);
            var loin = new List<float>();
            yield return Mesure("loin", loin, 2f);
            banc.Verifier(crins.Endormie && loin.Max() == 0f, $"à 40 m, la physique dort et ne coûte rien (max {loin.Max():F2} ms)");

            cam.transform.position = vise + new Vector3(3f, 0.3f, 0f);
            cam.transform.LookAt(vise);
            yield return banc.Attendre(0.5f);
            var retour = new List<float>();
            yield return Mesure("retour", retour, 1f);
            banc.Verifier(!crins.Endormie && retour[retour.Count / 2] > 0f, "revenu à 3 m, la physique repart");
            cam.enabled = false;
        }
    }
}
#endif
