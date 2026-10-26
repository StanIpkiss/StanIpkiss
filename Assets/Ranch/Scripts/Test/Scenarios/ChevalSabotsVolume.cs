#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Ranch.Tests
{
    // Ce qu'on ENTEND vraiment des sabots (Benjamin : « avec ces réglages-là, je n'arrive pas à entendre le son ») : le niveau qui sort de l'oreille
    // (AudioListener.GetOutputData, crête en dB sous le maximum), le cheval au pas puis au galop, l'oreille à la place du cavalier puis à pied à 2, 5,
    // 10 et 15 m. Les sons et les réglages des sources sont ceux du prefab et de SonsSabots de Benjamin. Relève aussi ce qui couperait tout le son
    // (sourdine de l'éditeur, volume de l'oreille).
    public class ChevalSabotsVolume : Scenario
    {
        public override string Description => "le son des sabots s'entend : niveau réel à l'oreille, en selle et à pied de 2 à 15 m";
        public override float DureeMax => 90f;

        public override IEnumerator Jouer(Banc banc)
        {
            var o = Banc.Arene + new Vector3(-400f, 0f, 0f);   // à l'écart : la balade et la chute laissent le cheval de la scène dans l'arène commune
            banc.Sol(400f, o);
            var objet = banc.Poser("Cheval", o + new Vector3(0f, 0.05f, 0f));
            var cheval = objet.GetComponent<Cheval>();
            var sabots = objet.GetComponent<SabotsCheval>();
            banc.Verifier(sabots && sabots.Sons, "le cheval a SabotsCheval et ses sons");
            if (!sabots) yield break;
            var source = sabots.SourceSabot(0);
            banc.Note($"sourdine de l'éditeur (Mute Audio) : {EditorUtility.audioMasterMute} ; volume de l'oreille : {AudioListener.volume:F2} ; pause : {AudioListener.pause}");
            if (source) banc.Note($"source « {source.name} » : volume {source.volume:F2}, 3D {source.spatialBlend:F1}, courbe {source.rolloffMode}, " +
                                  $"min {source.minDistance:F1} m, max {source.maxDistance:F1} m, coupée {source.mute}");
            AudioSettings.GetDSPBufferSize(out int tampon, out _);
            banc.Note($"tampon audio {tampon}");

            var coupees = Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Where(l => l.enabled).ToList();
            foreach (var l in coupees) l.enabled = false;
            var oreille = new GameObject("Oreille de test").transform;
            oreille.SetParent(objet.transform, false);
            oreille.gameObject.AddComponent<AudioListener>();
            var sortie = new float[1024];

            cheval.Pilote = true;
            var ecoutes = new (string nom, Vector3 position)[]
            {
                ("en selle", new Vector3(0f, 2.4f, 0.3f)), ("à pied, 2 m", new Vector3(-2f, 1.6f, 0f)), ("à pied, 5 m", new Vector3(-5f, 1.6f, 0f)),
                ("à pied, 10 m", new Vector3(-10f, 1.6f, 0f)), ("à pied, 15 m", new Vector3(-15f, 1.6f, 0f)),
            };
            foreach (var (allure, indice) in new[] { ("pas", 0), ("galop", 2) })
            {
                cheval.PiloteAllure = indice;
                cheval.PiloteAvance = true;
                yield return banc.AttendreJusqua(() => Mathf.Abs(cheval.Vitesse - cheval.VitesseAllure(indice)) < 0.3f, 8f, $"{allure} atteint");
                yield return banc.Attendre(1f);
                foreach (var (nom, position) in ecoutes)
                {
                    oreille.localPosition = position;
                    oreille.localRotation = Quaternion.identity;
                    yield return banc.Attendre(0.3f);
                    float crete = 0f;
                    float fin = banc.Temps + 2.5f;
                    int appuis0 = sabots.NombreAppuis, fusions0 = sabots.CoupsFusionnes;
                    while (banc.Temps < fin)
                    {
                        for (int canal = 0; canal < 2; canal++)
                        {
                            AudioListener.GetOutputData(sortie, canal);
                            foreach (var x in sortie) crete = Mathf.Max(crete, Mathf.Abs(x));
                        }
                        yield return null;
                    }
                    float db = crete > 0f ? 20f * Mathf.Log10(crete) : -120f;
                    banc.Mesurer($"crete_{allure}_{nom}", db);
                    banc.Note($"{allure}, {nom} : crête à l'oreille {db:F1} dB ({sabots.NombreAppuis - appuis0} appuis, {sabots.CoupsFusionnes - fusions0} fusionnés ; " +
                              $"{sabots.EtatFoulee} ; oreille active : {Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Count(l => l.isActiveAndEnabled)})");
                }
            }
            cheval.PiloteAvance = false;
            Object.Destroy(oreille.gameObject);
            foreach (var l in coupees) if (l) l.enabled = true;   // les oreilles du jeu remises (sinon coupées pour les scénarios suivants)
            float max = source ? source.maxDistance : 40f;
            float pres = banc.Derniere("crete_pas_à pied, 2 m"), selle = banc.Derniere("crete_pas_en selle");
            // (avec les volumes choisis par Benjamin dans SonsSabots : le niveau monte ou baisse avec eux)
            banc.Verifier(pres > -20f && selle > -20f, $"au pas, en selle et à 2 m, le son s'entend clairement (crêtes {selle:F1} et {pres:F1} dB ; au-dessus de -20 dB)");
            // Le son baisse avec la distance, sans trou : chaque pas plus loin est moins fort, et rien ne se coupe avant la Max Distance.
            var parDistance = new[] { "en selle", "à pied, 2 m", "à pied, 5 m", "à pied, 10 m", "à pied, 15 m" }.Select(n => banc.Derniere($"crete_galop_{n}")).ToArray();
            bool decroit = Enumerable.Range(2, parDistance.Length - 2).All(k => parDistance[k] <= parDistance[k - 1] + 1f);
            banc.Verifier(decroit, $"au galop, le son baisse avec la distance ({string.Join(" / ", parDistance.Select(d => $"{d:F0}"))} dB de la selle à 15 m)");
            if (max > 10.5f) banc.Verifier(banc.Derniere("crete_pas_à pied, 10 m") > -60f, $"à 10 m (Max Distance {max:F0} m), on l'entend encore ({banc.Derniere("crete_pas_à pied, 10 m"):F1} dB)");
        }
    }
}
#endif
