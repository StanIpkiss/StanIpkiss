#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Ranch.Tests
{
    // Les doublons du bruit des sabots en balade (Benjamin : « il y a encore des doublons d'audio ») : le joueur monte le cheval et le mène avec les vraies
    // touches comme en jeu (marche, virages, trot, galop, freinage, arrêt, demi-tour sur place, recul). Pour chaque coup joué : le sabot, l'instant, l'état
    // de l'animation. Doublons comptés : un même sabot qui sonne deux fois dans une foulée, deux coups (de sabots différents) à moins de 80 ms.
    public class ChevalSabotsBalade : Scenario
    {
        public override string Description => "en balade (virages, allures, arrêts, demi-tour, recul), pas de doublon dans le bruit des sabots";
        public override float DureeMax => 90f;

        public override IEnumerator Jouer(Banc banc)
        {
            yield return banc.ChargerScene("Assets/Ranch/Scenes/BacASable.unity");
            var o = Banc.Arene;
            banc.Sol(400f, o);
            var joueur = Joueur.Actuel;
            var cheval = Cheval.Tous.FirstOrDefault(c => !c.Sauvage);
            banc.Verifier(joueur && cheval, "la scène a un joueur et un cheval");
            if (!joueur || !cheval) yield break;
            Deplacer(joueur.gameObject, o + new Vector3(3f, 0.1f, -3f));
            Deplacer(cheval.gameObject, o + new Vector3(0f, 0.05f, 0f));
            yield return banc.Attendre(0.5f);
            // Un cheval sauvage (le cheval du rond) ne se monte pas : rendu ordinaire le temps de l'essai.
            var sauvage = cheval.GetComponent<BeteSauvage>();
            if (sauvage && sauvage.Sauvage)
            {
                var ss = new UnityEditor.SerializedObject(sauvage);
                ss.FindProperty("sauvage").boolValue = false;
                ss.ApplyModifiedPropertiesWithoutUndo();
            }
            var so = new UnityEditor.SerializedObject(cheval);
            so.ApplyModifiedPropertiesWithoutUndo();
            var sabots = cheval.GetComponent<SabotsCheval>();
            var animator = cheval.GetComponentInChildren<Animator>();
            banc.Verifier(sabots && sabots.Sons, "le cheval a SabotsCheval et ses sons");
            if (!sabots) yield break;

            cheval.Interagir(joueur.GetComponent<Mains>());
            yield return banc.AttendreJusqua(() => cheval.EnSelle, 3f, "le joueur est en selle");
            yield return banc.Attendre(0.5f);

            string phase = "";
            var coups = new List<(float t, int sabot, string phase, string etat, float foulee)>();
            sabots.Coup += (i, clip, h) => coups.Add((banc.Temps, i, phase, Etat(animator), sabots.DureeFoulee));
            // Les silences en mouvement (Benjamin : « quand il marche et qu'il va courir, entre les deux, il y a un silence ») : tout son joué (coup ou
            // foulée) et tout appui, pour mesurer le plus long silence pendant que le cheval avance.
            var sons = new List<float>();
            var appuis = new List<(float t, string etat)>();
            var detailAppuis = new List<(float t, string texte)>();
            sabots.Appui += (i, sol, allure) => detailAppuis.Add((banc.Temps, $"sabot {i} {sol} {allure} [{Etat(animator)}] {sabots.EtatFoulee}"));
            var hauteurs = new List<(float t, string texte)>();
            sabots.Foulee += (sol, allure, v, i) =>
            {
                var f = sabots.SourceMorceau(i);
                var ecoute = Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).FirstOrDefault(l => l.isActiveAndEnabled);
                if (f && f.clip)
                    detailAppuis.Add((banc.Temps, $"FOULÉE lancée par le sabot {i} : {f.clip.name}, volume {f.volume:F2}, hauteur {f.pitch:F2}, min {f.minDistance:F1} " +
                        $"max {f.maxDistance:F1}, à {(ecoute ? Vector3.Distance(ecoute.transform.position, f.transform.position) : -1f):F1} m de l'oreille"));
            };
            sabots.Coup += (i, clip, h) => sons.Add(banc.Temps);
            sabots.Foulee += (sol, allure, v, i) => sons.Add(banc.Temps);
            sabots.Appui += (i, sol, allure) => appuis.Add((banc.Temps, Etat(animator)));
            var silences = new List<(string phase, float debut, float duree, int appuis, string etats)>();
            float dernierSon = -1f, debutSilence = -1f;
            string phaseSilence = "";
            banc.StartCoroutine(SuivreSilences());
            // Le silence ENTENDU : ce qui sort de l'oreille du joueur (son AudioListener, en selle), image par image ; un trou = plus de 0,4 s sous
            // -45 dB pendant que le cheval avance (au pas, les coups sont à ~0,25 s ; au galop, la suspension dure ~0,25 s).
            var trous = new List<(string phase, float debut, float duree)>();
            banc.StartCoroutine(EcouterSortie());
            IEnumerator EcouterSortie()
            {
                var tampon = new float[512];
                float debutTrou = -1f;
                string phaseTrou = "";
                while (true)
                {
                    float crete = 0f;
                    for (int canal = 0; canal < 2; canal++)
                    {
                        AudioListener.GetOutputData(tampon, canal);
                        foreach (var x in tampon) crete = Mathf.Max(crete, Mathf.Abs(x));
                    }
                    bool avance = Mathf.Abs(cheval.Vitesse) > 1f && !Etat(animator).StartsWith("Repos");
                    bool muet = crete < 0.0056f;   // -45 dB
                    if (avance && muet && debutTrou < 0f) { debutTrou = banc.Temps; phaseTrou = phase; }
                    if (debutTrou >= 0f && (!muet || !avance))
                    {
                        if (banc.Temps - debutTrou > 0.4f) trous.Add((phaseTrou, debutTrou, banc.Temps - debutTrou));
                        debutTrou = -1f;
                    }
                    yield return null;
                }
            }
            IEnumerator SuivreSilences()
            {
                while (true)
                {
                    if (sons.Count > 0) dernierSon = Mathf.Max(dernierSon, sons[sons.Count - 1]);
                    bool avance = Mathf.Abs(cheval.Vitesse) > 1f;
                    if (debutSilence >= 0f && Time.frameCount % 6 == 0)
                        hauteurs.Add((banc.Temps, $"v {cheval.Vitesse:F1} [{Etat(animator)}] " + string.Join(" | ", Enumerable.Range(0, 4).Select(k =>
                        {
                            var e = sabots.EtatSabot(k);
                            return $"{k}: h {e.hauteur * 100f:F0} bas {e.bas * 100f:F0} {(e.pose ? "posé" : "levé")}";
                        }))));
                    float silence = dernierSon < 0f ? 0f : banc.Temps - dernierSon;
                    if (avance && silence > 0.6f && debutSilence < 0f) { debutSilence = dernierSon; phaseSilence = phase; }
                    if (debutSilence >= 0f && (silence < 0.05f || !avance))
                    {
                        float d = banc.Temps - debutSilence;
                        var dedans = appuis.Where(a => a.t > debutSilence && a.t < banc.Temps).ToList();
                        silences.Add((phaseSilence, debutSilence, d, dedans.Count, string.Join(" ", dedans.Select(a => a.etat).Distinct())));
                        debutSilence = -1f;
                    }
                    yield return null;
                }
            }

            var etapes = new (string nom, Key[] touches, float duree)[]
            {
                ("marche", new[] { Key.W }, 4f),
                ("marche + virage gauche", new[] { Key.W, Key.A }, 3f),
                ("marche + virage droite", new[] { Key.W, Key.D }, 3f),
                ("galop", new[] { Key.W, Key.LeftShift }, 4f),
                ("galop + virage", new[] { Key.W, Key.LeftShift, Key.A }, 3f),
                ("galop à 30 images/s", new[] { Key.W, Key.LeftShift }, 4f),
                ("ralentir (lâcher)", new Key[0], 4f),
                ("freiner", new[] { Key.S }, 1.5f),
                ("arrêt", new Key[0], 2f),
                ("demi-tour sur place", new[] { Key.A }, 4f),
                ("recul", new[] { Key.S }, 3f),
                ("arrêt 2", new Key[0], 2f),
            };
            foreach (var (nom, touches, duree) in etapes)
            {
                phase = nom;
                // Un jeu moins fluide (les écarts entre coups bougent d'une image) : là où le son se doublait par moments.
                // (le temps du jeu avance d'1/30 s par image, sans toucher aux réglages du projet)
                Time.captureFramerate = nom.Contains("30 images") ? 30 : 0;
                banc.LacherLesTouches();
                foreach (var k in touches) banc.Touche(k, true);
                yield return banc.Attendre(duree);
            }
            // Le trot : deux appuis sur [Z].
            phase = "trot";
            banc.LacherLesTouches();
            yield return banc.Appuyer(Key.W, 0.08f);
            yield return banc.Attendre(0.08f);
            banc.Touche(Key.W, true);
            yield return banc.Attendre(5f);
            banc.LacherLesTouches();
            phase = "fin";
            Time.captureFramerate = 0;
            yield return banc.Attendre(3f);

            // Les doublons.
            var parPhase = coups.GroupBy(c => c.phase).ToList();
            int total = 0;
            foreach (var g in parPhase)
            {
                var l = g.ToList();
                var proches = Enumerable.Range(1, Mathf.Max(0, l.Count - 1)).Where(k => l[k].t - l[k - 1].t < 0.11f)
                    .Select(k => $"{(l[k].t - l[k - 1].t) * 1000f:F0} ms ({l[k - 1].sabot}->{l[k].sabot}, {l[k].etat})").ToList();
                var memeSabot = new List<string>();
                foreach (var s in l.GroupBy(c => c.sabot))
                {
                    var t = s.ToList();
                    // Un même sabot qui resonne à moins de 0,25 s : un doublon (au plus vite, au galop, un sabot revient toutes les 0,48 s ; plus
                    // lent, c'est un vrai pas : un pas de plus en ralentissant ou en pivotant).
                    for (int k = 1; k < t.Count; k++)
                        if (t[k].t - t[k - 1].t < 0.25f)
                            memeSabot.Add($"sabot {s.Key} à {(t[k].t - t[k - 1].t) * 1000f:F0} ms ({t[k].etat})");
                }
                total += proches.Count + memeSabot.Count;
                var ecarts = Enumerable.Range(1, Mathf.Max(0, l.Count - 1)).Select(k => (l[k].t - l[k - 1].t) * 1000f).Where(e => e < 400f).OrderBy(e => e).ToArray();
                if (g.Key.StartsWith("galop")) banc.Note($"{g.Key} : écarts entre coups (ms) : {string.Join(" ", ecarts.Select(e => $"{e:F0}"))}");
                banc.Note($"{g.Key} : {l.Count} coups ; à moins de 110 ms :{proches.Count} {string.Join(", ", proches)} ; même sabot à moins de 0,25 s : " +
                          $"{memeSabot.Count} {string.Join(", ", memeSabot)}");
            }
            foreach (var s in silences)
            {
                banc.Note($"silence en avançant : {s.duree:F2} s pendant « {s.phase} » (à {s.debut:F1} s) ; appuis pendant ce silence : {s.appuis} ({s.etats})");
                foreach (var a in detailAppuis.Where(a => a.t > s.debut && a.t < s.debut + s.duree)) banc.Note($"    appui à {a.t:F2} s : {a.texte}");
                foreach (var h in hauteurs.Where(h => h.t > s.debut && h.t < s.debut + s.duree).Take(12)) banc.Note($"    {h.t:F2} s : {h.texte}");
            }
            banc.Mesurer("silence_max", silences.Count > 0 ? silences.Max(s => s.duree) : 0f);
            foreach (var t in trous)
            {
                banc.Note($"TROU ENTENDU : {t.duree:F2} s pendant « {t.phase} » (à {t.debut:F2} s)");
                foreach (var a in detailAppuis.Where(a => a.t > t.debut - 0.3f && a.t < t.debut + t.duree)) banc.Note($"    appui à {a.t:F2} s : {a.texte}");
            }
            banc.Verifier(trous.Count == 0, $"aucun trou dans le son en avançant, à l'oreille du joueur ({(trous.Count == 0 ? "aucun" : string.Join(", ", trous.Select(t => $"{t.duree:F2} s ({t.phase})")))})");
            banc.Mesurer("doublons", total);
            banc.Verifier(total == 0, $"aucun doublon en balade ({total})");
        }

        static string Etat(Animator a)
        {
            if (!a) return "?";
            foreach (var n in new[] { "Repos", "Marche", "Trot", "Canter", "Galop", "Manger", "Recul", "TourneGauche", "TourneDroite", "Cabrage", "Saut" })
                if (a.GetCurrentAnimatorStateInfo(0).IsName(n)) return n + (a.IsInTransition(0) ? "~" : "");
            return "?";
        }

        static void Deplacer(GameObject objet, Vector3 position)
        {
            var controleur = objet.GetComponent<CharacterController>();
            bool etait = controleur && controleur.enabled;
            if (etait) controleur.enabled = false;
            objet.transform.SetPositionAndRotation(position, Quaternion.identity);
            if (etait) controleur.enabled = true;
        }
    }
}
#endif
