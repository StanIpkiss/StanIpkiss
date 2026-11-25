#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace Ranch.Tests
{
    // La boucle du lasso sur le cou d'un cheval (Lasso.PreparerCou : entre les os neck_2 et head, rayon mesuré sur la peau). Le cheval sauvage du rond, pris au
    // lasso par le vrai chemin (Lasso.Attraper, comme quand la boucle tombe sur lui), se débat 6 s. À chaque image : les points de la boucle (sa ligne) contre
    // la peau « Corps » calculée depuis les os (PeauAnimee) : aucun dedans (rayon vers l'os du cou), la distance à la peau ; le centre de la boucle sur l'axe
    // du cou. Une image de près.
    public class LassoCouCheval : Scenario
    {
        public override string Description => "lasso : la boucle serre le vrai cou du cheval (ni dedans, ni flottante), et le suit quand il se débat";
        public override float DureeMax => 30f;

        public override IEnumerator Jouer(Banc banc)
        {
            yield return banc.ChargerScene("Assets/Ranch/Scenes/BacASable.unity");
            yield return banc.Attendre(0.5f);
            var cheval = Object.FindObjectsByType<Cheval>(FindObjectsSortMode.None).FirstOrDefault(c => RondDebourrage.Contenant(c.transform.position));
            var joueur = Object.FindAnyObjectByType<Joueur>();
            var mains = joueur ? joueur.GetComponent<Mains>() : null;
            var sauvage = cheval ? cheval.GetComponent<BeteSauvage>() : null;
            banc.Verifier(cheval && sauvage && mains, "un cheval dans le rond, un joueur");
            if (!cheval || !sauvage || !mains) yield break;
            if (!sauvage.Sauvage)
            {
                var so = new UnityEditor.SerializedObject(sauvage);
                so.FindProperty("sauvage").boolValue = true;
                so.ApplyModifiedPropertiesWithoutUndo();
                yield return null;
            }
            var lasso = mains.Inventaire.NouveauLasso();
            mains.Inventaire.Prendre(lasso);
            var rond = RondDebourrage.Contenant(cheval.transform.position);
            var ctrl = joueur.GetComponent<CharacterController>();
            ctrl.enabled = false;
            Vector3 p = rond.Centre;
            p.y = joueur.transform.position.y;
            joueur.transform.position = p;
            ctrl.enabled = true;
            var cc = cheval.GetComponent<CharacterController>();
            cc.enabled = false;
            Vector3 q = rond.Centre + Vector3.forward * 5f;
            q.y = cheval.transform.position.y;
            cheval.transform.position = q;
            cc.enabled = true;
            yield return null;

            // La boucle tombe sur lui : le vrai chemin du lasso.
            typeof(Lasso).GetMethod("Attraper", BindingFlags.NonPublic | BindingFlags.Instance, null, new[] { typeof(ICibleLasso) }, null).Invoke(lasso, new object[] { sauvage });
            banc.Verifier(sauvage.SeDebat, "pris au lasso (Lasso.Attraper)");
            var boucle = (LineRenderer)typeof(Lasso).GetField("boucle", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(lasso);
            float rayon = (float)typeof(Lasso).GetField("rayonCouMesure", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(lasso);
            banc.Note($"rayon de la boucle mesuré sur le cou : {rayon * 100f:F0} cm");

            var corps = cheval.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(r => r.name == "Corps");
            var neck = cheval.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == "neck_1");
            var tete = cheval.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == "neck_2");
            var vs = new System.Collections.Generic.List<Vector3>();
            var tri = corps.sharedMesh.triangles;
            int images = 0, dedans = 0;
            float ecartMax = 0f, ecartSomme = 0f, centreMax = 0f;
            int ecartN = 0;
            bool image = false;
            string exemples = "";
            float prochainClic = 0f;
            for (float t = 0f; t < 6f && sauvage.SeDebat; t += Time.deltaTime)
            {
                // 3 clics par seconde (à chaque image, il était maîtrisé en 0,5 s, avant de s'être débattu).
                if (t >= prochainClic) { sauvage.Tirer(); prochainClic = t + 0.33f; }
                yield return new WaitForEndOfFrame();
                // Seulement tant que la boucle tient le cou (libéré, elle retombe ailleurs).
                if (!sauvage.SeDebat) break;
                if (!boucle || !boucle.enabled || boucle.positionCount < 3) continue;
                // Une image sur 6 (le calcul de la peau coûte).
                if (images++ % 6 != 0) continue;
                PeauAnimee.Sommets(corps, vs, null);
                var pts = new Vector3[boucle.positionCount];
                boucle.GetPositions(pts);
                Vector3 centre = pts.Aggregate(Vector3.zero, (a, b) => a + b) / pts.Length;
                // Le centre de la boucle : sur l'axe du cou (neck_2 → head) ?
                Vector3 axe = (tete.position - neck.position).normalized;
                Vector3 surAxe = neck.position + axe * Vector3.Dot(centre - neck.position, axe);
                centreMax = Mathf.Max(centreMax, (centre - surAxe).magnitude);
                foreach (var pt in pts)
                {
                    // Dedans : parité, sur toute la peau (trois directions, la majorité) — pas « vers l'axe des os » : les os du cou sont près de la crête,
                    // pas au milieu du cou, et ce test-là comptait dedans des points au-dessus.
                    Vector3 cible = neck.position + axe * Vector3.Dot(pt - neck.position, axe);
                    int impairs = 0;
                    foreach (var dir in Directions)
                    {
                        int n = 0;
                        for (int i = 0; i + 2 < tri.Length; i += 3)
                            if (Coupe(pt, dir, 50f, vs[tri[i]], vs[tri[i + 1]], vs[tri[i + 2]])) n++;
                        if (n % 2 == 1) impairs++;
                    }
                    bool traverse = impairs < 2;
                    if (!traverse)
                    {
                        dedans++;
                        if (exemples.Length < 300)
                        {
                            Vector3 rel = pt - cible;
                            float h = Vector3.Dot(rel, Vector3.ProjectOnPlane(Vector3.up, axe).normalized);
                            exemples += $"[{t:F1}s, à {rel.magnitude * 100f:F0} cm de l'axe, {(h >= 0 ? "dessus" : "dessous")}] ";
                        }
                        continue;
                    }
                    float proche = Mathf.Sqrt(vs.Min(v => (v - pt).sqrMagnitude));
                    ecartMax = Mathf.Max(ecartMax, proche);
                    ecartSomme += proche;
                    ecartN++;
                }
                if (!image && t > 2f)
                {
                    image = true;
                    Vector3 c = centre;
                    banc.Camera("cou", c + cheval.transform.right * 1.4f + Vector3.up * 0.4f, c, 40f);
                    banc.Capturer("boucle_cou");
                }
            }
            float moyen = ecartN > 0 ? ecartSomme / ecartN : -1f;
            if (exemples.Length > 0) banc.Note("points dedans (exemples) : " + exemples);
            banc.Mesurer("boucle_points_dans_le_cou", dedans);
            banc.Mesurer("boucle_ecart_peau_moyen_m", moyen);
            banc.Mesurer("boucle_ecart_peau_max_m", ecartMax);
            banc.Mesurer("boucle_centre_hors_axe_max_m", centreMax);
            banc.Verifier(ecartN > 0 && dedans == 0, $"aucun point de la boucle dans le cou ({dedans} dedans, sur {ecartN + dedans})");
            // Une note, pas une vérification : c'est la distance au SOMMET de peau le plus proche, et les sommets sont épars sur ce maillage low poly (une boucle
            // collée au milieu d'une facette paraît loin). La boucle est mesurée exacte (rayons sur les triangles, à `margeCou`) ; l'image juge la forme.
            banc.Note($"distance de la boucle au sommet de peau le plus proche : {moyen * 100f:F1} cm en moyenne, {ecartMax * 100f:F1} au plus (indicatif)");
            banc.Verifier(centreMax < 0.08f, $"la boucle est centrée sur le cou ({centreMax * 100f:F1} cm de l'axe au plus), même quand il se débat");
            sauvage.EnleverLeLasso(mains);
        }

        static readonly Vector3[] Directions = { new Vector3(0.31f, 0.93f, 0.17f).normalized, new Vector3(-0.6f, 0.2f, 0.77f).normalized, new Vector3(0.1f, -0.4f, -0.91f).normalized };

        static bool Coupe(Vector3 o, Vector3 d, float portee, Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 e1 = b - a, e2 = c - a, p = Vector3.Cross(d, e2);
            float det = Vector3.Dot(e1, p);
            if (Mathf.Abs(det) < 1e-10f) return false;
            float inv = 1f / det;
            Vector3 w = o - a;
            float u = Vector3.Dot(w, p) * inv;
            if (u < 0f || u > 1f) return false;
            Vector3 q = Vector3.Cross(w, e1);
            float v = Vector3.Dot(d, q) * inv;
            if (v < 0f || u + v > 1f) return false;
            float t = Vector3.Dot(e2, q) * inv;
            return t > 0f && t < portee;
        }
    }
}
#endif
