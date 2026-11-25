#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ranch.Tests
{
    // Les jauges du cheval monté (Docs/Chevaux.md, « Jauges en selle ») : la colonne du cheval n'a plus « Monter » ; en selle, quatre jauges rondes en bas de l'écran,
    // chaque anneau rempli comme la valeur du cheval, dans l'écran et au-dessus des commandes du cheval (la consigne, affichée à l'arrêt) ; descendu, plus rien.
    // L'interface est en surimpression : l'image est une capture de l'écran (ecran.jpg).
    public class JaugesMontureCheval : Scenario
    {
        public override string Description => "en selle : 4 jauges rondes en bas à droite, justes, aucun texte d'aide ; colonne sans « Monter »";
        public override float DureeMax => 25f;

        public override IEnumerator Jouer(Banc banc)
        {
            yield return banc.ChargerScene("Assets/Ranch/Scenes/BacASable.unity");
            var o = Banc.Arene;
            banc.Sol(60f, o);
            var joueur = Joueur.Actuel;
            var cheval = Cheval.Tous.FirstOrDefault(c => !c.Sauvage);
            banc.Verifier(joueur && cheval, "la scène a un joueur et un cheval");
            if (!joueur || !cheval) yield break;
            var mains = joueur.GetComponent<Mains>();
            Deplacer(joueur.gameObject, o + new Vector3(2f, 0.1f, -2f));
            Deplacer(cheval.gameObject, o + new Vector3(0f, 0.05f, 0f));
            yield return banc.Attendre(0.5f);
            // La partie de Benjamin peut avoir un cheval non débourré ou sans selle : retiré pour l'essai.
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

            var noms = cheval.ActionsColonne(mains).Select(a => a.nom).ToList();
            banc.Verifier(!noms.Contains("Monter") && !noms.Contains("Seller"), $"la colonne n'a ni « Monter » ni « Seller » ({string.Join(", ", noms)})");

            cheval.Interagir(mains);
            yield return banc.AttendreJusqua(() => cheval.EnSelle, 4f, "le joueur est en selle");
            yield return banc.Attendre(0.5f);

            var jauges = Object.FindAnyObjectByType<JaugesMonture>();
            banc.Verifier(jauges && jauges.gameObject.activeInHierarchy, "les jauges sont affichées en selle");
            if (!jauges) yield break;
            var anneaux = jauges.GetComponentsInChildren<Image>().Where(i => i.name.StartsWith("Anneau ")).ToArray();
            banc.Verifier(anneaux.Length == 4, $"quatre anneaux ({anneaux.Length})");
            foreach (var jauge in cheval.Jauges())
            {
                var anneau = anneaux.FirstOrDefault(a => a.name == "Anneau " + jauge.nom);
                float attendu = Mathf.Clamp01(jauge.valeur() / 100f);
                banc.Mesurer("ecart_remplissage_" + jauge.nom, anneau ? Mathf.Abs(anneau.fillAmount - attendu) : 1f);
                banc.Verifier(anneau && Mathf.Abs(anneau.fillAmount - attendu) < 0.01f, $"{jauge.nom} : anneau à {(anneau ? anneau.fillAmount : -1f):0.00} pour {attendu:0.00}");
            }

            // Dans l'écran, et au-dessus des commandes du cheval (affichées à l'arrêt).
            var coins = new Vector3[4];
            ((RectTransform)jauges.transform).GetWorldCorners(coins);
            banc.Verifier(coins[0].x >= 0f && coins[2].x <= Screen.width && coins[0].y >= 0f, $"les jauges tiennent dans l'écran ({coins[0].x:0}-{coins[2].x:0} px sur {Screen.width})");
            // Aucun texte d'aide à l'écran (règle du 2026-10-28) : ni « [E] Descendre », ni les commandes du cheval, ni la ligne de l'objet tenu.
            var ecrits = Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None)
                .Where(t => t.isActiveAndEnabled && !string.IsNullOrWhiteSpace(t.text) && t.canvas && t.canvas.renderMode == RenderMode.ScreenSpaceOverlay).ToList();
            banc.Note("textes à l'écran en selle : " + string.Join(" | ", ecrits.Select(t => $"{t.name} « {t.text.Replace("\n", " ")} »")));
            var aides = ecrits.Where(t => t.text.Contains("[") || t.name == "Consigne" || t.name == "Invite" || t.name == "EnMain").ToList();
            banc.Verifier(aides.Count == 0, aides.Count == 0 ? "aucun texte d'aide à l'écran en selle" : "textes d'aide encore là : " + string.Join(", ", aides.Select(t => $"{t.name} « {t.text} »")));
            var cercle = GameObject.Find("CercleViseur");
            banc.Verifier(!cercle || !cercle.activeInHierarchy, "en selle, le viseur n'est pas entouré");
            // Rien d'autre de l'interface sous les jauges : textes (le rectangle de leurs lettres) et images (cases de l'inventaire…), sauf les grands fonds.
            var zone = new Rect(coins[0].x, coins[0].y, coins[2].x - coins[0].x, coins[2].y - coins[0].y);
            float plusBasAuDessus = float.MaxValue;
            var chevauchent = new System.Collections.Generic.List<string>();
            foreach (var texte in Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None))
            {
                if (!texte.isActiveAndEnabled || string.IsNullOrWhiteSpace(texte.text) || texte.transform.IsChildOf(jauges.transform) || !texte.canvas) continue;
                texte.ForceMeshUpdate();
                var b = texte.textBounds;
                Vector3 min = texte.rectTransform.TransformPoint(b.min), max = texte.rectTransform.TransformPoint(b.max);
                var r = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
                if (r.Overlaps(zone)) chevauchent.Add($"texte « {texte.name} » ({r.yMin:0}-{r.yMax:0} px)");
                else if (r.yMax <= zone.yMin && r.xMax > zone.xMin && r.xMin < zone.xMax) plusBasAuDessus = Mathf.Min(plusBasAuDessus, zone.yMin - r.yMax);
            }
            foreach (var image in Object.FindObjectsByType<Image>(FindObjectsSortMode.None))
            {
                if (!image.isActiveAndEnabled || image.color.a < 0.05f || image.transform.IsChildOf(jauges.transform) || !image.canvas || image.canvas.renderMode != RenderMode.ScreenSpaceOverlay) continue;
                var c = new Vector3[4];
                image.rectTransform.GetWorldCorners(c);
                var r = Rect.MinMaxRect(c[0].x, c[0].y, c[2].x, c[2].y);
                if (r.width > Screen.width * 0.5f || r.height > Screen.height * 0.5f) continue;
                if (r.Overlaps(zone)) chevauchent.Add($"image « {image.name} » ({r.yMin:0}-{r.yMax:0} px)");
                else if (r.yMax <= zone.yMin && r.xMax > zone.xMin && r.xMin < zone.xMax) plusBasAuDessus = Mathf.Min(plusBasAuDessus, zone.yMin - r.yMax);
            }
            banc.Mesurer("marge_sous_les_jauges_px", plusBasAuDessus == float.MaxValue ? -1f : plusBasAuDessus);
            banc.Verifier(chevauchent.Count == 0, chevauchent.Count == 0 ? "rien de l'interface ne passe sous les jauges" : "sous les jauges : " + string.Join(", ", chevauchent));

            yield return new WaitForEndOfFrame();
            var ecran = ScreenCapture.CaptureScreenshotAsTexture();
            var dossier = typeof(Banc).GetField("dossier", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(banc) as string;
            if (!string.IsNullOrEmpty(dossier)) File.WriteAllBytes(Path.Combine(dossier, "ecran.jpg"), ecran.EncodeToJPG(70));
            Object.Destroy(ecran);

            cheval.Descendre();
            yield return banc.AttendreJusqua(() => !mains.Monture, 4f, "le joueur est descendu");
            yield return null;
            banc.Verifier(!jauges.gameObject.activeInHierarchy, "descendu : les jauges disparaissent");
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
