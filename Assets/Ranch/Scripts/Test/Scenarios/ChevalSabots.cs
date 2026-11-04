#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Ranch.Tests
{
    // Le bruit des sabots (SabotsCheval) : le cheval, mené par son mode Pilote, passe au pas sur des bandes de sol différentes (bois marqué SolSonore,
    // gravier deviné par le nom du matériau, terre peinte sur le terrain, flaque de boue ZoneSalissante), puis tient le pas, le trot et le galop sur
    // l'herbe du terrain. Mesures : le sol reconnu sous chaque appui, le nombre d'appuis par seconde comparé au rythme de l'animation (4 par foulée),
    // l'allure annoncée, la hauteur à laquelle chaque sabot se lève, et un son qui part bien (un « toc » fabriqué ici, rangé sous la terre : les autres
    // sols le reprennent faute de son à eux).
    public class ChevalSabots : Scenario
    {
        public override string Description => "chaque sabot sonne en touchant le sol, avec le bon sol et la bonne allure";
        public override float DureeMax => 90f;
        // false : des coups (un fichier = un sabot : ceux de Benjamin) ; true : des foulées entières (ChevalSabotsFoulees).
        protected virtual bool Foulees => false;

        // Les bandes : (sol attendu, début et fin en z, depuis le départ du cheval).
        static readonly (TypeSol sol, float debut, float fin)[] Bandes =
        {
            (TypeSol.Bois, 6f, 13f), (TypeSol.Cailloux, 13f, 20f), (TypeSol.Terre, 20f, 27f), (TypeSol.Boue, 27f, 34f),
        };
        const float FinDesBandes = 34f;

        public override IEnumerator Jouer(Banc banc)
        {
            // À l'écart de l'arène commune : les scénarios qui montent le cheval de la scène (balade, chute) y laissent ce cheval et le joueur, sur
            // lesquels un cheval posé ensuite butait (il n'atteignait plus le trot).
            Vector3 o = Banc.Arene + new Vector3(400f, 0f, 0f);
            PoserTerrain(banc, o);
            var soleil = new GameObject("Soleil de test").AddComponent<Light>();
            soleil.type = LightType.Directional;
            soleil.transform.SetParent(banc.Monde, false);
            soleil.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            // Bois : une bande marquée SolSonore. Gravier : rien que le nom de son matériau. Terre : peinte sur le terrain. Boue : une ZoneSalissante.
            var bois = Bande(banc, "Bande A", o, Bandes[0].debut, Bandes[0].fin, new Color(0.55f, 0.4f, 0.25f));
            bois.AddComponent<SolSonore>().Type = TypeSol.Bois;
            var gravier = Bande(banc, "Bande B", o, Bandes[1].debut, Bandes[1].fin, new Color(0.6f, 0.6f, 0.6f));
            gravier.GetComponent<Renderer>().sharedMaterial.name = "Gravier";
            var boue = new GameObject("Flaque de test");
            boue.transform.SetParent(banc.Monde, false);
            boue.transform.position = o + new Vector3(0f, 0f, (Bandes[3].debut + Bandes[3].fin) / 2f);
            var zone = boue.AddComponent<ZoneSalissante>();
            zone.Matiere = MatiereSale.Boue;
            var reglages = new SerializedObject(zone);
            reglages.FindProperty("taille").vector2Value = new Vector2(10f, Bandes[3].fin - Bandes[3].debut);
            reglages.ApplyModifiedPropertiesWithoutUndo();

            var objet = banc.Poser("Cheval", o + new Vector3(0f, 0.05f, 0f));
            var cheval = objet.GetComponent<Cheval>();
            var animator = objet.GetComponentInChildren<Animator>();
            var sabots = objet.GetComponent<SabotsCheval>();
            if (!sabots)
            {
                banc.Note("SabotsCheval pas encore sur le prefab Cheval (migration pas jouée) : ajouté pour l'essai");
                sabots = objet.AddComponent<SabotsCheval>();
            }
            banc.Verifier(animator, "le prefab Cheval a son modèle animé (Animator)");
            if (!animator) yield break;
            // Les coups : les sons de Benjamin (son SonsSabots) s'il y a mis des coups ; les foulées : des foulées fabriquées ici.
            if (Foulees || !sabots.Sons || !sabots.Sons.CoupsPour(TypeSol.Terre, AllureSabots.Pas)) sabots.Sons = SonsDEssai(Foulees);
            else banc.Note($"sons de Benjamin : {sabots.Sons.name}");
            var stereo = new List<string>();
            sabots.Coup += (i, clip, hauteur) => { if (clip.channels > 1 && !stereo.Contains(clip.name)) stereo.Add(clip.name); };

            // On écoute près du cheval (l'oreille du joueur est loin de l'arène : les sabots ne seraient pas calculés).
            var oreillesCoupees = Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Where(l => l.enabled).ToList();
            foreach (var l in oreillesCoupees) l.enabled = false;
            var oreille = new GameObject("Oreille de test");
            oreille.transform.SetParent(objet.transform, false);
            oreille.transform.localPosition = new Vector3(4f, 1.6f, 0f);
            oreille.AddComponent<AudioListener>();
            banc.CameraSuit("profil", objet.transform, new Vector3(7f, 1.8f, 0f), 1.3f, 35f);

            var osSabots = new[] { "f_leg_5_L", "f_leg_5_R", "b_leg_5_L", "b_leg_5_R" }
                .Select(n => objet.GetComponentsInChildren<Transform>().First(t => t.name == n)).ToArray();
            var appuis = new List<(float t, int sabot, TypeSol sol, AllureSabots allure, float z)>();
            sabots.Appui += (i, sol, allure) =>
            {
                appuis.Add((banc.Temps, i, sol, allure, osSabots[i].position.z - o.z));
                banc.Mesurer($"appui_sabot{i}", sabots.HauteurSabot(i));   // l'instant de chaque appui, pour le comparer au contact (hauteur_sabot…)
            };
            var foulees = new List<(float t, TypeSol sol, AllureSabots allure, float vitesse, int tete, float duree)>();
            sabots.Foulee += (sol, allure, vitesse, tete) => foulees.Add((banc.Temps, sol, allure, vitesse, tete, sabots.DureeFoulee));
            var coups = new List<(float t, int sabot, string clip, float hauteur)>();
            sabots.Coup += (i, clip, hauteur) => coups.Add((banc.Temps, i, clip.name, hauteur));
            // Ce qu'entend le cavalier : une oreille à la place de ses yeux (au-dessus du garrot), et pour chaque coup, d'où il part, sa place
            // gauche-droite (-1 à gauche, +1 à droite, comme le panoramique d'Unity) et son volume selon la distance (atténuation de la source).
            // Et un piéton à 2 m sur la gauche du cheval, à hauteur d'oreille.
            var cavalier = new GameObject("Oreille du cavalier").transform;
            cavalier.SetParent(objet.transform, false);
            cavalier.localPosition = new Vector3(0f, 2.4f, 0.3f);
            var pieton = new GameObject("Oreille du piéton").transform;
            pieton.SetParent(objet.transform, false);
            pieton.localPosition = new Vector3(-2f, 1.6f, 0f);
            pieton.localRotation = Quaternion.Euler(0f, 90f, 0f);   // il regarde le cheval : la tête du cheval à sa gauche, la croupe à sa droite
            var ecoute = new List<(int sabot, float ecart, float pan, float volume)>();
            var ecoutePieton = new List<(int sabot, float ecart, float pan, float volume)>();
            var sourcesJouees = new List<string>();
            sabots.Coup += (i, clip, hauteur) =>
            {
                var source = sabots.SourceSabot(i);
                if (!source) return;
                if (!sourcesJouees.Contains(source.name)) sourcesJouees.Add(source.name);
                ecoute.Add(Entendu(i, source, osSabots[i], cavalier));
                ecoutePieton.Add(Entendu(i, source, osSabots[i], pieton));
            };

            AudioSettings.GetDSPBufferSize(out int tampon, out int nombreTampons);
            banc.Note($"audio : {AudioSettings.outputSampleRate} Hz, tampon {tampon} × {nombreTampons} " +
                      $"(latence {tampon * nombreTampons * 1000f / AudioSettings.outputSampleRate:F0} ms au plus) ; image {Time.smoothDeltaTime * 1000f:F0} ms");
            banc.Verifier(tampon <= 256, $"latence audio courte : tampon de {tampon} (Best latency : 256 ; avec 1024, le son arrivait ~70 ms après le contact)");
            yield return banc.Attendre(1f);
            int auRepos = appuis.Count;
            banc.Verifier(auRepos <= 1, $"au repos, les sabots ne sonnent pas ({auRepos} appui(s) en 1 s)");

            // 1. Les bandes, au pas.
            cheval.Pilote = true;
            cheval.PiloteAllure = 0;
            cheval.PiloteAvance = true;
            yield return banc.AttendreJusqua(() => objet.transform.position.z - o.z > FinDesBandes + 3f, 40f, "le cheval a passé les bandes au pas");
            foreach (var (sol, debut, fin) in Bandes)
            {
                var dessus = appuis.Where(a => a.z > debut + 0.6f && a.z < fin - 0.6f).ToList();
                int bons = dessus.Count(a => a.sol == sol);
                string trouves = string.Join(", ", dessus.GroupBy(a => a.sol).Select(g => $"{g.Key} ×{g.Count()}"));
                banc.Verifier(dessus.Count >= 3 && bons == dessus.Count, $"bande {sol} : {bons}/{dessus.Count} appuis reconnus ({trouves})");
            }
            var surHerbe = appuis.Where(a => a.z > 1f && a.z < Bandes[0].debut - 0.6f).ToList();
            banc.Verifier(surHerbe.Count > 0 && surHerbe.All(a => a.sol == TypeSol.Herbe),
                $"terrain peint « HerbeSeche » + « Herbe » : {surHerbe.Count(a => a.sol == TypeSol.Herbe)}/{surHerbe.Count} appuis en herbe");
            if (Foulees)
                banc.Verifier(foulees.Count > 0 && foulees.All(f => f.allure == AllureSabots.Pas),
                    $"des foulées de pas sont parties sur les bandes ({foulees.Count} ; les sols sans foulée à eux prennent celle de la terre)");
            else
                banc.Verifier(coups.Count == appuis.Count - auRepos && foulees.Count == 0,
                    $"un coup à chaque sabot posé sur les bandes ({coups.Count} coups pour {appuis.Count - auRepos} appuis ; fichiers : " +
                    $"{string.Join(", ", coups.GroupBy(c => c.clip).Select(g => $"{g.Key} ×{g.Count()}"))})");

            // 2. Le rythme : pas, trot, galop sur l'herbe.
            var allures = new[] { ("pas", 0, AllureSabots.Pas), ("trot", 1, AllureSabots.Trot), ("galop", 2, AllureSabots.Galop) };
            foreach (var (nom, indice, attendue) in allures)
            {
                cheval.PiloteAllure = indice;
                float cible = cheval.VitesseAllure(indice);
                yield return banc.AttendreJusqua(() => Mathf.Abs(cheval.Vitesse - cible) < 0.3f, 8f, $"{nom} : vitesse {cible:F1} m/s atteinte");
                yield return banc.Attendre(1.2f);   // l'animation se pose
                int avant = appuis.Count, fouleesAvant = foulees.Count, coupsAvant = coups.Count, fusionsAvant = sabots.CoupsFusionnes,
                    morceauxAvant = sabots.FouleesEnMorceaux;
                float debut = banc.Temps;
                // Les foulées réellement jouées : le temps normalisé de l'état en cours avance de 1 par foulée.
                float jouees = 0f, tempsAvant = animator.GetCurrentAnimatorStateInfo(0).normalizedTime;
                int etatAvant = animator.GetCurrentAnimatorStateInfo(0).shortNameHash;
                var hautMax = new float[4];
                while (banc.Temps < debut + 4f)
                {
                    var etat = animator.GetCurrentAnimatorStateInfo(0);
                    if (etat.shortNameHash == etatAvant) jouees += etat.normalizedTime - tempsAvant;
                    etatAvant = etat.shortNameHash;
                    tempsAvant = etat.normalizedTime;
                    for (int i = 0; i < 4; i++)
                    {
                        hautMax[i] = Mathf.Max(hautMax[i], sabots.HauteurSabot(i));
                        banc.Mesurer($"hauteur_sabot{i}_{nom}", sabots.HauteurSabot(i));
                    }
                    yield return null;
                }
                var phase = appuis.Skip(avant).ToList();
                var parSabot = Enumerable.Range(0, 4).Select(i => phase.Count(a => a.sabot == i)).ToArray();
                banc.Mesurer($"appuis_par_foulee_{nom}", phase.Count / Mathf.Max(0.01f, jouees));
                banc.Note($"{nom} : {jouees:F1} foulées jouées en {banc.Temps - debut:F1} s ; appuis par sabot {string.Join(" / ", parSabot)} ; " +
                          $"sabots levés au plus de {string.Join(" / ", hautMax.Select(h => $"{h * 100f:F0}"))} cm (seuil de levée 9 cm)");
                var ecarts = Enumerable.Range(0, 4).Select(i =>
                {
                    var t = phase.Where(a => a.sabot == i).Select(a => a.t).ToArray();
                    return t.Length < 2 ? float.NaN : Enumerable.Range(1, t.Length - 1).Min(k => t[k] - t[k - 1]);
                });
                banc.Note($"{nom} : plus petit écart entre deux appuis du même sabot (s) : {string.Join(" / ", ecarts.Select(e => $"{e:F2}"))}");
                // Chaque sabot touche le sol une fois par foulée (à une près : la fenêtre coupe une foulée en cours).
                int pire = parSabot.Max(n => Mathf.CeilToInt(Mathf.Abs(n - jouees) - 0.001f));
                banc.Verifier(pire <= 1, $"{nom} : chaque sabot touche le sol une fois par foulée ({string.Join(" / ", parSabot)} appuis pour {jouees:F1} foulées)");
                int bonneAllure = phase.Count(a => a.allure == attendue);
                banc.Verifier(phase.Count > 0 && bonneAllure == phase.Count, $"{nom} : allure annoncée {attendue} pour {bonneAllure}/{phase.Count} appuis");

                // Les sons de Benjamin peuvent mélanger : des coups au pas, une foulée entière au galop (sur l'herbe, où se joue cette partie).
                if (!Foulees && sabots.Sons.CoupsPour(TypeSol.Herbe, attendue))
                {
                    // Des coups : un par sabot posé, les antérieurs plus aigus que les postérieurs.
                    var c = coups.Skip(coupsAvant).ToList();
                    float avantH = c.Where(x => x.sabot < 2).Select(x => x.hauteur).DefaultIfEmpty(float.NaN).Average();
                    float arriereH = c.Where(x => x.sabot >= 2).Select(x => x.hauteur).DefaultIfEmpty(float.NaN).Average();
                    int fusions = sabots.CoupsFusionnes - fusionsAvant;
                    banc.Verifier(c.Count + fusions == phase.Count,
                        $"{nom} : un coup par temps ({c.Count} coups + {fusions} fusionnés avec le coup d'un autre sabot trop proche = {phase.Count} appuis)");
                    // La hauteur voulue : celle des pattes avant / arrière fois la hauteur générale (0,92 avec le pack : plus grave) ; le hasard se moyenne.
                    float voulueAvant = sabots.Sons.Hauteur(true) * sabots.Sons.HauteurGenerale, voulueArriere = sabots.Sons.Hauteur(false) * sabots.Sons.HauteurGenerale;
                    banc.Verifier((float.IsNaN(avantH) || Mathf.Abs(avantH - voulueAvant) < 0.03f) && (float.IsNaN(arriereH) || Mathf.Abs(arriereH - voulueArriere) < 0.03f),
                        $"{nom} : hauteur des coups comme réglée (moyenne antérieurs {avantH:F2} pour {voulueAvant:F2}, postérieurs {arriereH:F2} pour {voulueArriere:F2})");
                    banc.Mesurer($"couches_poids_{nom}", sabots.CouchesPoids);
                    // Les écarts entre deux coups successifs (tous sabots) : sous ~80 ms, l'oreille entend un doublon (« tl-tac »), pas deux temps.
                    var ecartsCoups = Enumerable.Range(1, Mathf.Max(0, c.Count - 1)).Select(k => (c[k].t - c[k - 1].t) * 1000f).OrderBy(x => x).ToArray();
                    int doublons = ecartsCoups.Count(e => e < 40f);
                    banc.Mesurer($"doublons_{nom}", doublons);
                    banc.Note($"{nom} : écarts entre coups successifs (ms) : {string.Join(" ", ecartsCoups.Select(e => $"{e:F0}"))}");
                    banc.Verifier(doublons == 0, $"{nom} : aucun doublon (deux coups à moins de 40 ms) : {doublons}");
                    int deSuite = Enumerable.Range(1, Mathf.Max(0, c.Count - 1)).Count(k => c[k].clip == c[k - 1].clip);
                    int nbFichiers = c.Select(x => x.clip).Distinct().Count();
                    banc.Verifier(nbFichiers < 2 || deSuite == 0,
                        $"{nom} : les sons s'enchaînent dans l'ordre ({string.Join(" ", c.Take(8).Select(x => x.clip))}… ; le même deux fois de suite : {deSuite})");
                    banc.Note($"{nom} : fichiers {string.Join(", ", c.GroupBy(x => x.clip).Select(g => $"{g.Key} ×{g.Count()}"))} ; le même deux fois de suite : {deSuite}");
                    continue;
                }

                // Les foulées sonores : une par foulée de l'animation, lancées par le même sabot de tête, à intervalles d'une foulée, à la bonne vitesse.
                var sonores = foulees.Skip(fouleesAvant).ToList();
                // Découpée sur les sabots (chaque coup du fichier depuis sa patte), pas jouée d'un seul point au milieu du cheval.
                int morceaux = sabots.FouleesEnMorceaux - morceauxAvant;
                var surSabots = Enumerable.Range(0, 4).Select(i => sabots.SourceMorceau(i)).Where(s => s && s.clip).Select(s => s.name).ToArray();
                // (la toute première foulée d'une allure part entière du sabot qui l'a lancée, le temps d'apprendre l'ordre des pattes)
                banc.Verifier(sonores.Count > 0 && morceaux >= sonores.Count - 1 && surSabots.Length == 4,
                    $"{nom} : chaque foulée est découpée sur les 4 sabots ({morceaux}/{sonores.Count} foulées ; sources : {string.Join(", ", surSabots)})");
                // (la première foulée d'une allure part du premier sabot qui se pose, avant que l'ordre des pattes soit connu : pas comptée)
                var tetes = sonores.Skip(1).Select(f => f.tete).Distinct().ToArray();
                var intervalles = Enumerable.Range(1, Mathf.Max(0, sonores.Count - 1)).Select(k => sonores[k].t - sonores[k - 1].t).OrderBy(x => x).ToArray();
                float intervalle = intervalles.Length > 0 ? intervalles[intervalles.Length / 2] : float.NaN;
                float duree = sonores.Count > 0 ? sonores.Average(f => f.duree) : float.NaN;
                banc.Mesurer($"vitesse_lecture_{nom}", sonores.Count > 0 ? sonores.Average(f => f.vitesse) : float.NaN);
                banc.Note($"{nom} : {sonores.Count} foulées sonores ; sabot(s) de tête {string.Join(", ", tetes)} ; intervalle médian {intervalle:F3} s, " +
                          $"foulée de l'animation {duree:F3} s ; vitesse de lecture {string.Join(" ", sonores.Select(f => $"{f.vitesse:F2}"))}");
                banc.Verifier(Mathf.Abs(sonores.Count - jouees) <= 1.01f && sonores.All(f => f.allure == attendue),
                    $"{nom} : une foulée sonore ({attendue}) par foulée de l'animation ({sonores.Count} pour {jouees:F1})");
                banc.Verifier(tetes.Length == 1, $"{nom} : toujours le même sabot de tête ({string.Join(", ", tetes)})");
                banc.Verifier(Mathf.Abs(intervalle - duree) < 0.05f * duree,
                    $"{nom} : la foulée sonore est calée sur l'animation (lancée toutes les {intervalle:F3} s, foulée de {duree:F3} s)");
            }

            if (!Foulees && ecoute.Count > 0)
            {
                var parSabot = Enumerable.Range(0, 4).Select(i => ecoute.Where(e => e.sabot == i).ToList()).ToArray();
                string[] noms = { "avant gauche", "avant droit", "arrière gauche", "arrière droit" };
                banc.Note("en selle, chaque sabot : " + string.Join(" ; ", Enumerable.Range(0, 4).Where(i => parSabot[i].Count > 0)
                    .Select(i => $"{noms[i]} pan {parSabot[i].Average(e => e.pan):+0.00;-0.00} volume {parSabot[i].Average(e => e.volume):F2}")));
                banc.Verifier(ecoute.All(e => e.ecart < 0.001f), $"chaque coup part de l'os de son sabot (écart au plus {ecoute.Max(e => e.ecart) * 100f:F1} cm)");
                banc.Verifier(sourcesJouees.Count == 4 && sourcesJouees.All(n => n.StartsWith("Son sabot")),
                    $"les coups sortent des Audio Source du prefab ({string.Join(", ", sourcesJouees)})");
                banc.Verifier(stereo.Count == 0, $"les sons joués sont en mono (en stéréo, le coup semble venir de partout) : {(stereo.Count == 0 ? "tous" : "stéréo : " + string.Join(", ", stereo))}");
                float gauche = ecoute.Where(e => e.sabot % 2 == 0).Average(e => e.pan), droite = ecoute.Where(e => e.sabot % 2 == 1).Average(e => e.pan);
                banc.Verifier(gauche < 0f && droite > 0f, $"en selle, les sabots gauches à gauche, les droits à droite (pan {gauche:+0.00;-0.00} / {droite:+0.00;-0.00})");
                float ecartVolume = ecoute.GroupBy(e => e.sabot).Select(g => g.Average(e => e.volume)).DefaultIfEmpty(0f).Max()
                                    - ecoute.GroupBy(e => e.sabot).Select(g => g.Average(e => e.volume)).DefaultIfEmpty(0f).Min();
                banc.Mesurer("ecart_volume_sabots_en_selle", ecartVolume);
                var pp = Enumerable.Range(0, 4).Select(i => ecoutePieton.Where(e => e.sabot == i).ToList()).ToArray();
                banc.Note("à pied à 2 m sur sa gauche, chaque sabot : " + string.Join(" ; ", Enumerable.Range(0, 4).Where(i => pp[i].Count > 0)
                    .Select(i => $"{noms[i]} pan {pp[i].Average(e => e.pan):+0.00;-0.00} volume {pp[i].Average(e => e.volume):F2}")));
                float proches = ecoutePieton.Where(e => e.sabot % 2 == 0).Average(e => e.volume), loin = ecoutePieton.Where(e => e.sabot % 2 == 1).Average(e => e.volume);
                banc.Mesurer("rapport_volume_proche_loin_a_pied", proches / Mathf.Max(0.001f, loin));
                banc.Verifier(proches > loin, $"à pied, les sabots du côté du joueur sonnent plus fort que ceux d'en face ({proches:F2} / {loin:F2})");
                float avant = ecoutePieton.Where(e => e.sabot < 2).Average(e => e.pan), arriere = ecoutePieton.Where(e => e.sabot >= 2).Average(e => e.pan);
                banc.Verifier(avant < -0.2f && arriere > 0.2f,
                    $"à pied face au cheval, les antérieurs à gauche, les postérieurs à droite (pan {avant:+0.00;-0.00} / {arriere:+0.00;-0.00})");
            }

            // 3. Le cheval s'arrête : la foulée en cours s'éteint (pas de sabots qui tapent à l'arrêt).
            cheval.PiloteAvance = false;
            yield return banc.AttendreJusqua(() => Mathf.Abs(cheval.Vitesse) < 0.05f, 10f, "le cheval s'est arrêté");
            yield return banc.Attendre(1.2f);
            var sources = objet.GetComponentsInChildren<AudioSource>().Where(s => s.isPlaying).Select(s => s.name).ToArray();
            banc.Verifier(sources.Length == 0, $"à l'arrêt, plus aucun son de sabot ({(sources.Length == 0 ? "aucun" : string.Join(", ", sources))})");
            Object.Destroy(oreille);
            foreach (var l in oreillesCoupees) if (l) l.enabled = true;   // les oreilles du jeu remises pour les scénarios suivants
        }

        // Ce qu'une oreille posée en `oreille` entend d'un coup : écart source–os du sabot, place gauche-droite (-1 à +1, comme le panoramique d'Unity),
        // volume selon la distance (la courbe d'atténuation de la source).
        static (int, float, float, float) Entendu(int i, AudioSource source, Transform os, Transform oreille)
        {
            Vector3 vers = source.transform.position - oreille.position;
            float d = Mathf.Max(vers.magnitude, 0.01f);
            float volume = d <= source.minDistance ? 1f
                : source.rolloffMode == AudioRolloffMode.Logarithmic ? source.minDistance / d
                : Mathf.Clamp01(1f - (d - source.minDistance) / (source.maxDistance - source.minDistance));
            return (i, (source.transform.position - os.position).magnitude, Vector3.Dot(vers / d, oreille.right), volume);
        }

        // Le terrain de l'arène : 40 × 300 m, plat, peint d'herbe (« HerbeSeche » à 60 % + « Herbe » à 40 % : les deux comptent comme de l'herbe), et de
        // « Terre » sur la bande de terre.
        static void PoserTerrain(Banc banc, Vector3 o)
        {
            const int r = 256;
            var donnees = new TerrainData { heightmapResolution = 33, alphamapResolution = r };
            donnees.size = new Vector3(40f, 10f, 300f);
            donnees.terrainLayers = new[] { new TerrainLayer { name = "HerbeSeche" }, new TerrainLayer { name = "Herbe" }, new TerrainLayer { name = "Terre" } };
            var poids = new float[r, r, 3];
            var terre = Bandes.First(b => b.sol == TypeSol.Terre);
            for (int y = 0; y < r; y++)
            {
                float z = y / (float)(r - 1) * 300f - 10f;   // le terrain commence 10 m derrière le cheval
                bool enTerre = z > terre.debut && z < terre.fin;
                for (int x = 0; x < r; x++)
                {
                    poids[y, x, 0] = enTerre ? 0f : 0.6f;
                    poids[y, x, 1] = enTerre ? 0f : 0.4f;
                    poids[y, x, 2] = enTerre ? 1f : 0f;
                }
            }
            donnees.SetAlphamaps(0, 0, poids);
            var objet = UnityEngine.Terrain.CreateTerrainGameObject(donnees);
            objet.name = "Terrain de test";
            objet.transform.SetParent(banc.Monde, false);
            objet.transform.position = o + new Vector3(-20f, 0f, -10f);
        }

        // Une bande de sol à fleur du terrain (dessus à 1 cm), sur toute la largeur du passage.
        static GameObject Bande(Banc banc, string nom, Vector3 o, float debut, float fin, Color couleur) =>
            banc.Boite(nom, o + new Vector3(0f, -0.005f, (debut + fin) / 2f), new Vector3(6f, 0.03f, fin - debut), couleur);

        // Un fichier de sons d'essai, fabriqué ici et rangé sous la terre (les autres sols la reprennent) : une foulée par allure, de la durée à peu près
        // mesurée (pas 1 s, 4 coups ; trot 0,6 s, 2 coups ; galop 0,5 s, 3 coups puis la suspension), et un coup isolé.
        static SonsSabots SonsDEssai(bool foulees)
        {
            if (!foulees)
            {
                // Deux coups dans Terre > Pas, comme Benjamin.
                var essai = ScriptableObject.CreateInstance<SonsSabots>();
                var s = new SerializedObject(essai);
                var l = s.FindProperty("sols");
                l.arraySize = 1;
                var t = l.GetArrayElementAtIndex(0);
                t.FindPropertyRelative("sol").enumValueIndex = (int)TypeSol.Terre;
                t.FindPropertyRelative("volume").floatValue = 1f;
                var pas = t.FindPropertyRelative("pas");
                pas.arraySize = 2;
                pas.GetArrayElementAtIndex(0).objectReferenceValue = Coups("Coup d'essai 1", 0.1f, 0f);
                pas.GetArrayElementAtIndex(1).objectReferenceValue = Coups("Coup d'essai 2", 0.1f, 0f);
                s.ApplyModifiedPropertiesWithoutUndo();
                return essai;
            }
            var sons = ScriptableObject.CreateInstance<SonsSabots>();
            var so = new SerializedObject(sons);
            var sols = so.FindProperty("sols");
            sols.arraySize = 1;
            var ligne = sols.GetArrayElementAtIndex(0);
            ligne.FindPropertyRelative("sol").enumValueIndex = (int)TypeSol.Terre;
            ligne.FindPropertyRelative("volume").floatValue = 1f;
            Ranger(ligne, "pas", Coups("Foulée de pas d'essai", 1f, 0f, 0.25f, 0.5f, 0.75f));
            Ranger(ligne, "trot", Coups("Foulée de trot d'essai", 0.6f, 0f, 0.3f));
            Ranger(ligne, "galop", Coups("Foulée de galop d'essai", 0.5f, 0f, 0.1f, 0.2f));
            Ranger(ligne, "impacts", Coups("Coup d'essai", 0.15f, 0f));
            so.ApplyModifiedPropertiesWithoutUndo();
            return sons;
        }

        static void Ranger(SerializedProperty ligne, string liste, AudioClip clip)
        {
            var p = ligne.FindPropertyRelative(liste);
            p.arraySize = 1;
            p.GetArrayElementAtIndex(0).objectReferenceValue = clip;
        }

        // Un clip de `duree` s avec un « toc » bref (bruit qui s'éteint en 12 ms) à chacun des instants donnés.
        static AudioClip Coups(string nom, float duree, params float[] instants)
        {
            const int f = 44100;
            var donnees = new float[(int)(f * duree)];
            var hasard = new System.Random(7);
            foreach (float instant in instants)
                for (int i = 0; i < f / 10; i++)
                {
                    int k = (int)(instant * f) + i;
                    if (k >= donnees.Length) break;
                    donnees[k] += (float)(hasard.NextDouble() * 2.0 - 1.0) * Mathf.Exp(-i / (f * 0.012f)) * 0.5f;
                }
            var clip = AudioClip.Create(nom, donnees.Length, 1, f, false);
            clip.SetData(donnees, 0);
            return clip;
        }
    }

    // La même chose avec des foulées entières (un fichier = une foulée, calée sur celle de l'animation).
    public class ChevalSabotsFoulees : ChevalSabots
    {
        public override string Description => "une foulée sonore par foulée, lancée par le sabot de tête et calée sur l'animation";
        protected override bool Foulees => true;
    }
}
#endif
