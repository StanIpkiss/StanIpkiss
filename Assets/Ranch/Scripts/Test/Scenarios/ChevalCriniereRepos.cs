#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace Ranch.Tests
{
    // La crinière à l'arrêt (Benjamin : « les mèches bougent trop toutes seules à l'arrêt ») : agitation des pointes (cm/s, par rapport à la pose de
    // repos qui suit le cou) d'un cheval immobile. Mesures faites (2026-10-27) : cheval vraiment figé (Animator et ChevalAnimation coupés), < 1,5 cm/s
    // dans tous les cas : la physique ne tremble pas d'elle-même, c'est l'animation de repos (le cou bouge de 2 à 7 cm/s) que les mèches amplifiaient.
    // Ici, animation en marche, sur un cycle entier de repos (12 s, le cou ne bouge pas pareil d'un moment à l'autre), selon le freinage de l'air. (Essai écarté : faire suivre aux mèches le mouvement de leur racine doublait l'agitation.)
    public class ChevalCriniereRepos : Scenario
    {
        public override string Description => "crinière à l'arrêt : agitation des mèches sur un cycle de repos, selon le freinage de l'air (amortissement)";
        public override float DureeMax => 50f;

        public override IEnumerator Jouer(Banc banc)
        {
            banc.Sol(300f, Banc.Arene);
            var objet = banc.Poser("Cheval", Banc.Arene + new Vector3(0f, 0.05f, 0f));
            var crins = objet.GetComponentInChildren<RessortsCrins>();
            banc.Verifier(crins, "la crinière a sa physique");
            if (!crins) yield break;
            crins.ToujoursActive = true;   // pas de LOD de la physique : la caméra du banc n'est pas forcément près du cheval
            var suivi = typeof(RessortsCrins).GetField("amortissement", BindingFlags.Instance | BindingFlags.NonPublic);
            float suiviPrefab = (float)suivi.GetValue(crins);
            var cou = objet.GetComponentsInChildren<Transform>().First(t => t.name == "neck_2");

            IEnumerator Cas(string nom, float valeur)
            {
                suivi.SetValue(crins, valeur);
                yield return banc.Attendre(2f);          // elle se pose
                var valeurs = new List<float>();
                var couAvant = objet.transform.InverseTransformPoint(cou.position);
                float couVitesse = 0f;
                crins.Agitation();
                for (float fin = banc.Temps + 12f; banc.Temps < fin;)
                {
                    yield return null;
                    valeurs.Add(crins.Agitation() * 100f);
                    var c = objet.transform.InverseTransformPoint(cou.position);
                    couVitesse += (c - couAvant).magnitude / Mathf.Max(Time.deltaTime, 1e-4f) * 100f;
                    couAvant = c;
                }
                valeurs.Sort();
                float moyenne = valeurs.Average(), p90 = valeurs[(int)(valeurs.Count * 0.9f)], couMoyen = couVitesse / valeurs.Count;
                banc.Mesurer($"agitation_{nom}", moyenne);
                banc.Note($"{nom} : pointes {moyenne:F1} cm/s en moyenne (90 % sous {p90:F1}) ; le cou bouge à {couMoyen:F1} cm/s ; rapport {moyenne / Mathf.Max(couMoyen, 0.1f):F1}");
            }

            yield return banc.Attendre(1f);
            yield return Cas("amortissement_0", 0f);
            yield return Cas($"amortissement_prefab_{suiviPrefab:F2}", suiviPrefab);
            yield return Cas("amortissement_0.30", 0.3f);
            suivi.SetValue(crins, suiviPrefab);
        }
    }
}
#endif
