#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using UnityEngine;

namespace Ranch.Tests
{
    // La crinière du modèle animé réagit aux mouvements (RessortsCrins) : le cheval (prefab Cheval, mode Pilote) part au pas, galope, puis
    // s'arrête. Mesures : écart des bouts de mèches à leur pose de repos (cm) à l'arrêt, au départ, au galop, au freinage, puis le retour au
    // calme ; marge au cou (1 = distance de repos ; jamais sous 1 - marge) ; aucun NaN. Images de profil.
    public class ChevalCriniere : Scenario
    {
        public override string Description => "la crinière balance au départ et au freinage, revient au calme, ne rentre pas dans le cou";
        public override float DureeMax => 60f;
        protected virtual bool AvecPhysique => true;

        public override IEnumerator Jouer(Banc banc)
        {
            // Dans l'arène d'essai, loin du décor de la scène ouverte : au milieu du bac à sable, le galop rencontrait une clôture ou un objet selon
            // les essais et ralentissait (5,2 m/s au lieu de 6,7 : deux régimes de crinière, des mesures qui changeaient d'un essai à l'autre).
            banc.Sol(300f, Banc.Arene);
            var objet = banc.Poser("Cheval", Banc.Arene + new Vector3(0f, 0.05f, 0f));
            var cheval = objet.GetComponent<Cheval>();
            var crins = objet.GetComponentInChildren<RessortsCrins>();
            if (!crins)
            {
                // Migration pas encore passée chez Benjamin : le composant est ajouté pour l'essai seulement.
                var modele = objet.transform.Find("ModeleAnime");
                banc.Note("RessortsCrins absent du prefab (migration « Cheval : physique de la crinière » pas lancée) : ajouté pour l'essai");
                if (modele) crins = modele.gameObject.AddComponent<RessortsCrins>();
            }
            // Prefab encore aux réglages d'avant 2026-10-27 (migration pas relancée) : les nouveaux sont posés sur l'instance de l'essai.
            if (crins)
            {
                crins.ToujoursActive = true;   // pas de LOD de la physique : la caméra du banc n'est pas forcément près du cheval
                var champs = typeof(RessortsCrins);
                var f = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
                float angle = (float)champs.GetField("angleMax", f).GetValue(crins);
                if (Mathf.Approximately(angle, 35f) || Mathf.Approximately(angle, 15f))
                {
                    banc.Note("prefab aux anciens réglages de la crinière (migration à relancer) : nouveaux réglages posés pour l'essai");
                    foreach (var (nom, v) in new[] { ("raideur", 0.05f), ("raideurToupet", 0.1f), ("amortissement", 0.15f), ("gravite", 0.5f),
                                                     ("traine", 0.04f), ("angleMax", 70f), ("angleMaxToupet", 20f), ("marge", 0f) })
                        champs.GetField(nom, f).SetValue(crins, v);
                }
            }
            banc.Verifier(crins && crins.NombreDeChaines >= 16, $"la crinière a ses chaînes d'os ({(crins ? crins.NombreDeChaines : 0)} trouvées, 18 attendues)");
            if (!crins || crins.NombreDeChaines == 0) yield break;
            if (!AvecPhysique)
            {
                crins.enabled = false;
                banc.Note("physique de la crinière COUPÉE (variante) : la crinière suit seulement l'animation");
            }
            cheval.Pilote = true;
            banc.CameraSuit("profil", objet.transform, new Vector3(4.5f, 2.2f, 0.5f), 2.0f, 30f);

            yield return banc.Attendre(0.5f);   // la crinière démarre à la première image animée
            float Ecart() => crins.Ecarts().Select(e => e.ecart).DefaultIfEmpty(0f).Max() * 100f;
            float Marge() => crins.Ecarts().Select(e => e.marge).DefaultIfEmpty(1f).Min();
            bool Sain() => crins.Ecarts().All(e => !float.IsNaN(e.ecart) && e.ecart < 2f);

            var pireDedans = new System.Collections.Generic.Dictionary<string, (float pire, Vector3 ou, int sommets)>();
            var pireMeche = new System.Collections.Generic.Dictionary<string, string>();
            var durees = new System.Collections.Generic.List<float>();
            Vector3 positionAvant = objet.transform.position;
            var pireMarge = new System.Collections.Generic.Dictionary<string, float>();
            var pireEcart = new System.Collections.Generic.Dictionary<string, float>();

            // La crinière dans le corps : chaque sommet du maillage de la crinière comparé à la vraie peau (PeauCorps). Au repos, les racines sont
            // déjà un peu dans l'encolure (c'est voulu) : on compte ce qui entre PLUS PROFOND qu'au repos (plus d'1 cm).
            var rendus = objet.GetComponentsInChildren<SkinnedMeshRenderer>(true).ToDictionary(r => r.name);
            var peau = rendus.TryGetValue("Corps", out var corpsR) ? PeauCorps.De(corpsR) : null;
            var maille = rendus.TryGetValue("Criniere", out var crinR) ? PeauCorps.De(crinR) : null;
            banc.Verifier(peau != null && maille != null, "le corps et la crinière sont lisibles (PeauCorps)");
            int[][] voisins = null;
            float[] auRepos = null;
            void MesurerDedans(string phase)
            {
                if (peau == null || maille == null) return;
                var sommets = maille.Sommets;
                if (voisins == null)
                {
                    voisins = sommets.Select(s => peau.Voisins(s, 0.3f)).ToArray();
                    auRepos = new float[sommets.Length];
                    for (int i = 0; i < sommets.Length; i++) auRepos[i] = peau.Distance(sommets[i], voisins[i], out var d, out _, out _) ? d : 1f;
                }
                int dedans = 0, pireSommet = 0;
                float pire = 0f;
                Vector3 ou = Vector3.zero;
                for (int i = 0; i < sommets.Length; i++)
                {
                    if (!peau.Distance(sommets[i], voisins[i], out var d, out _, out _)) continue;
                    float enPlus = Mathf.Min(auRepos[i], 0f) - d;   // de combien il est plus enfoncé qu'au repos
                    if (enPlus <= 0.01f) continue;
                    dedans++;
                    if (enPlus > pire) { pire = enPlus; ou = objet.transform.InverseTransformPoint(sommets[i]); pireSommet = i; }
                }
                banc.Mesurer($"dedans_sommets_{phase}", dedans);
                banc.Mesurer($"dedans_cm_{phase}", pire * 100f);
                var plis = crins.enabled ? crins.Plis().ToList() : new System.Collections.Generic.List<(string nom, float pli, Vector3 jointure)>();
                if (plis.Count > 0) banc.Mesurer($"pli_max_{phase}", plis.Max(x => x.pli));
                if (pire > 0f && (!pireDedans.TryGetValue(phase, out var p) || pire > p.pire))
                {
                    Vector3 ouMonde = objet.transform.TransformPoint(ou);
                    var proche = plis.OrderBy(x => (x.jointure - ouMonde).sqrMagnitude).FirstOrDefault();
                    pireDedans[phase] = (pire, ou, dedans);
                    pireMeche[phase] = plis.Count > 0 ? $"{proche.nom} pliée de {proche.pli:F0}° (jointure à {(proche.jointure - ouMonde).magnitude * 100f:F0} cm)" : "";
                    // Les os qui portent ce sommet (poids du maillage de la crinière) et où il est par rapport au pied de l'os le plus fort.
                    var w = crinR.sharedMesh.boneWeights[pireSommet];
                    var os = crinR.bones;
                    Transform fort = os[w.boneIndex0];
                    Vector3 dirOs = fort.childCount > 0 ? (fort.GetChild(0).position - fort.position).normalized : fort.up;
                    pireMeche[phase] += $" ; sommet porté par {os[w.boneIndex0].name} {w.weight0:F2}, {os[w.boneIndex1].name} {w.weight1:F2}, {os[w.boneIndex2].name} {w.weight2:F2} ; " +
                                        $"le long de {fort.name} : {Vector3.Dot(ouMonde - fort.position, dirOs) * 100f:F0} cm (négatif = derrière son pied)";
                }
            }

            IEnumerator Phase(string nom, float duree, System.Action action)
            {
                action?.Invoke();
                float fin = banc.Temps + duree;
                bool image = false;
                int compte = 0;
                while (banc.Temps < fin)
                {
                    // Le scénario mesure AVANT le LateUpdate de la crinière : sur une image longue (la capture), le cheval a avancé et la
                    // crinière pas encore (pic de toutes les mèches à la fois, invisible à l'écran : l'image est dessinée après). Ignorée.
                    if (Time.deltaTime > 0.04f) { yield return null; continue; }
                    if (compte++ % 4 == 0) MesurerDedans(nom);
                    banc.Mesurer($"dt_ms_{nom}", Time.deltaTime * 1000f);
                    banc.Mesurer($"vitesse_{nom}", (objet.transform.position - positionAvant).magnitude / Mathf.Max(Time.deltaTime, 1e-4f));
                    positionAvant = objet.transform.position;
                    banc.Mesurer("crins_ms", crins.DureeMs);
                    durees.Add(crins.DureeMs);
                    banc.Mesurer($"contacts_{nom}", crins.Contacts);
                    foreach (var e in crins.Ecarts())
                    {
                        pireMarge[e.nom] = Mathf.Min(pireMarge.TryGetValue(e.nom, out var m) ? m : 9f, e.marge);
                        pireEcart[e.nom] = Mathf.Max(pireEcart.TryGetValue(e.nom, out var x) ? x : 0f, e.ecart * 100f);
                    }
                    banc.Mesurer($"ecart_cm_{nom}", Ecart());
                    banc.Mesurer("marge_cou", Marge());
                    if (!image && banc.Temps > fin - duree * 0.5f) { banc.Capturer(nom); image = true; }
                    yield return null;
                }
            }

            var cavalier = banc.CameraSuit("cavalier", objet.transform, new Vector3(0f, 2.55f, -0.9f), 1.75f, 55f);
            yield return Phase("repos", 2f, null);
            // Les mèches pendent-elles (Benjamin : « on dirait qu'elles n'ont pas de gravité ») ? Après 2 s au repos.
            var pend = crins.Affaissement();
            banc.Mesurer("pend_descente_cm", pend.descente * 100f);
            banc.Mesurer("pend_angle", pend.angle);
            banc.Note($"au repos, les mèches de l'encolure : pointe descendue de {pend.descente * 100f:F1} cm sous la pose de Blender ; 2e os à {pend.angle:F0}° sous l'horizontale " +
                      $"(pose de Blender : {pend.angleBlender:F0}°, 90° = droit vers le bas)");
            yield return Phase("depart_pas", 1.5f, () => { cheval.PiloteAllure = 0; cheval.PiloteAvance = true; });
            yield return Phase("galop", 4f, () => { cheval.PiloteAllure = 2; });
            yield return Phase("freinage", 1.5f, () => { cheval.PiloteAvance = false; });
            yield return Phase("calme", 4f, null);

            float repos = banc.Maximum("ecart_cm_repos");
            float galop = banc.Maximum("ecart_cm_galop");
            float frein = banc.Maximum("ecart_cm_freinage");
            float calme = banc.Derniere("ecart_cm_calme");
            banc.Note($"écart max des bouts de mèches : repos {repos:F1} cm, départ {banc.Maximum("ecart_cm_depart_pas"):F1}, galop {galop:F1}, freinage {frein:F1}, fin du calme {calme:F1}");
            banc.Note("par chaîne (marge mini / écart max cm) : " + string.Join(" ; ", pireMarge.OrderBy(k => k.Value).Select(k => $"{k.Key} {k.Value:F2}/{pireEcart[k.Key]:F0}")));
            banc.Note("crinière dans le corps (plus d'1 cm plus profond qu'au repos), par phase : " + string.Join(" ; ", new[] { "repos", "depart_pas", "galop", "freinage", "calme" }
                .Select(ph => $"{ph} : {banc.Maximum($"dedans_sommets_{ph}"):F0} sommets au pire, jusqu'à {banc.Maximum($"dedans_cm_{ph}"):F1} cm" +
                              (pireDedans.TryGetValue(ph, out var x) ? $" (au plus profond : cheval local {x.ou:F2}, mèche la plus proche {pireMeche[ph]})" : "") +
                              $", pli max {banc.Maximum($"pli_max_{ph}"):F0}°")));
            float dedansPire = new[] { "depart_pas", "galop", "freinage", "calme" }.Select(ph => banc.Maximum($"dedans_cm_{ph}")).Where(v => !float.IsNaN(v)).DefaultIfEmpty(0f).Max();
            // Repère : l'animation seule (ChevalCriniereSansPhysique) enfonce déjà la crinière de 5 à 6 cm (poids du maillage) ; la physique ne doit pas faire pire.
            banc.Verifier(dedansPire < 6.5f, $"la crinière ne rentre pas dans le corps plus que l'animation seule (au plus {dedansPire:F1} cm plus profond qu'au repos ; sans physique : ~6 cm)");
            banc.Verifier(Sain(), "aucune mèche folle (NaN ou à plus de 2 m de sa place)");
            banc.Verifier(galop > repos + 1f || frein > repos + 1f, $"la crinière réagit au galop ou au freinage (galop {galop:F1} cm, freinage {frein:F1} cm, repos {repos:F1} cm)");
            // borne : chaque os ne sort pas de plus de angleMax (35°) de sa pose : ~25-30 cm au bout des plus longues mèches
            // comme des cheveux : souple, mais une mèche (~40 cm dans Unity) ne se retourne pas
            banc.Verifier(Mathf.Max(galop, frein) - repos < 45f, $"sans s'envoler (au plus fort {Mathf.Max(galop, frein):F1} cm de la forme de Blender, {Mathf.Max(galop, frein) - repos:F1} de plus qu'au repos)");
            banc.Verifier(calme < repos + (Mathf.Max(frein, galop) - repos) * 0.6f, $"elle se calme après l'arrêt ({calme:F1} cm de la forme de Blender, {repos:F1} au repos, {Mathf.Max(frein, galop):F1} au plus fort)");
            // marge = distance du bout de mèche à l'AXE du cou (neck_1 -> neck_2 -> head), rapportée à celle du repos ; l'axe est au centre du
            // cou, pas sur la peau : 0,65 laisse encore de la place. Le toupet (sur le front, au-delà de la nuque) n'est pas concerné.
            float margeCou = pireMarge.Where(k => k.Key.StartsWith("Crins_")).Select(k => k.Value).DefaultIfEmpty(1f).Min();
            if (crins.Portees != null) banc.Note($"portée des mèches (longueurs du 2e os) : {string.Join(" ", crins.Portees.Select(x => x.ToString("F2")))}");
            banc.Note($"collision avec la peau : {(crins.AvecPeau ? "oui" : "non (axe du cou)")} ; contacts par image au plus : galop {banc.Maximum("contacts_galop"):F0}, freinage {banc.Maximum("contacts_freinage"):F0} ; " +
                      $"temps de calcul de la crinière : {banc.Maximum("crins_ms"):F2} ms au pire ; marge à l'axe du cou (ancien critère) {margeCou:F2}");
            if (!crins.AvecPeau) banc.Verifier(margeCou > 0.95f, $"les mèches de l'encolure ne rentrent pas dans le cou (marge mini {margeCou:F2}, 1 = repos)");
            banc.Note("par phase : image (ms) min/max, vitesse du cheval (m/s) max : " + string.Join(" ; ", new[] { "repos", "depart_pas", "galop", "freinage", "calme" }
                .Select(ph => $"{ph} {banc.Minimum($"dt_ms_{ph}"):F1}-{banc.Maximum($"dt_ms_{ph}"):F1} ms, {banc.Maximum($"vitesse_{ph}"):F1} m/s")));
            float mediane = durees.Count > 0 ? durees.OrderBy(x => x).ElementAt(durees.Count / 2) : 0f;
            banc.Note($"temps de calcul de la crinière par image : médiane {mediane:F2} ms, pire {banc.Maximum("crins_ms"):F2} ms");
            if (crins.enabled) banc.Verifier(mediane < 2.5f, $"la crinière reste raisonnable à calculer dans l'éditeur (médiane {mediane:F2} ms par image ; à optimiser sous 1 ms)");
        }
    }

    // La même chose sans la physique de la crinière : ce qui rentre dans le corps vient-il de l'animation seule (poids des os du maillage) ?
    public class ChevalCriniereSansPhysique : ChevalCriniere
    {
        public override string Description => "crinière sans physique : ce qui rentre dans le corps avec l'animation seule";
        protected override bool AvecPhysique => false;
    }
}
#endif
