#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace Ranch.Tests
{
    // Le mini-jeu de la longe dans un box de l'écurie (là où Benjamin l'a joué le 2026-10-29 : le mousqueton était hors de l'image, deux cordes, aucun signe de
    // l'endroit où le mettre). Un cheval dans son box, le licol posé par le scénario, la longe fabriquée et mise en main, le joueur à côté de la tête. Le mini-jeu :
    // le mousqueton, son cerne et l'anneau visé (avec son cerne jaune) sont dans l'image ; une seule corde se voit ; clipsé, la longe est attachée.
    public class LongeBox : Scenario
    {
        public override string Description => "longe dans un box : mousqueton et anneau visé (cerne jaune) dans l'image, une seule corde, clipsé";
        public override float DureeMax => 25f;

        public override IEnumerator Jouer(Banc banc)
        {
            yield return banc.ChargerScene("Assets/Ranch/Scenes/BacASable.unity");
            yield return banc.Attendre(0.5f);
            var joueur = Object.FindAnyObjectByType<Joueur>();
            var mains = joueur ? joueur.GetComponent<Mains>() : null;
            // Un cheval dans un box : le plus proche du milieu d'un box.
            // Les box : le parent de chaque support de selle (chaque box a le sien).
            var boxes = Object.FindObjectsByType<SupportSelle>(FindObjectsSortMode.None).Select(s => s.transform.parent).Where(t => t).Distinct().ToArray();
            Cheval cheval = null;
            Transform box = null;
            float mieux = 3f;
            foreach (var c in Object.FindObjectsByType<Cheval>(FindObjectsSortMode.None))
                foreach (var b in boxes)
                {
                    float d = Vector3.Distance(Plat(c.transform.position), Plat(b.position));
                    if (d < mieux) { mieux = d; cheval = c; box = b; }
                }
            banc.Verifier(mains && cheval, $"un cheval dans un box ({(cheval ? cheval.name : "aucun")}, {boxes.Length} box), un joueur");
            if (!mains || !cheval) yield break;
            banc.Note($"box {box.name} ; le licol et la longe y sont accrochés : licol {(bool)box.Find("Licol")}, longe {(bool)box.Find("Longe")}");

            var equipement = cheval.GetComponent<EquipementCheval>() ?? cheval.gameObject.AddComponent<EquipementCheval>();
            var piece = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Ranch/Prefabs/Chevaux/Equipements/Licol_Simple.prefab");
            bool avaitLeLicol = equipement.Porte("Licol_Simple");
            if (!avaitLeLicol && piece) equipement.Equiper(piece);
            banc.Verifier(equipement.Attache("Attache_Licol_G") || equipement.Attache("Attache_Licol_D"), "le licol a ses anneaux du bas");

            // Le joueur à côté de la tête, dans le box.
            var ctrl = joueur.GetComponent<CharacterController>();
            ctrl.enabled = false;
            Vector3 p = cheval.transform.TransformPoint(new Vector3(0.9f, 0f, 1.0f));
            p.y = joueur.transform.position.y;
            joueur.transform.position = p;
            ctrl.enabled = true;
            yield return banc.Attendre(0.3f);

            var objet = new GameObject("Longe (essai)");
            objet.SetActive(false);
            var longe = objet.AddComponent<Longe>();
            banc.Verifier(mains.Inventaire.Prendre(longe), "la longe prise en main");
            yield return banc.Attendre(0.3f);
            longe.MettreSur(cheval, mains);
            var jeu = longe.MiniJeu;
            banc.Verifier(jeu && jeu.EnCoursDeJeu, "le mini-jeu est lancé");
            if (!jeu || !jeu.EnCoursDeJeu) yield break;
            yield return banc.Attendre(1.2f);

            var vue = mains.CameraJoueur.GetComponent<Camera>();
            Vector3 eb = vue.WorldToViewportPoint(jeu.Bout(0)), ea = vue.WorldToViewportPoint(jeu.Anneau(0));
            banc.Note($"à l'écran (0-1) : mousqueton {eb:F2}, anneau {ea:F2} ; caméra à {Vector3.Distance(vue.transform.position, jeu.Anneau(0)):F2} m de l'anneau");
            banc.Verifier(Dedans(eb), "le mousqueton est dans l'image");
            banc.Verifier(Dedans(ea), "l'anneau visé est dans l'image");
            var cible = jeu.GetComponentsInChildren<LineRenderer>().FirstOrDefault(l => l.name == "Cible_0");
            banc.Verifier(cible && cible.enabled, "l'anneau visé a son cerne jaune");
            int cordes = Object.FindObjectsByType<LineRenderer>(FindObjectsSortMode.None).Count(l => l.enabled && (l.name == "Corde" || l.name == "CordeLonge"));
            banc.Verifier(cordes == 1, $"une seule corde se voit ({cordes})");
            var ligneJeu = jeu.GetComponentsInChildren<LineRenderer>().FirstOrDefault(l => l.name == "CordeLonge");
            if (ligneJeu)
            {
                var pts = new Vector3[ligneJeu.positionCount];
                ligneJeu.GetPositions(pts);
                float plusGrand = 0f;
                for (int k = 1; k < pts.Length; k++) plusGrand = Mathf.Max(plusGrand, Vector3.Distance(pts[k - 1], pts[k]));
                banc.Mesurer("corde_plus_long_morceau_m", plusGrand);
                banc.Verifier(plusGrand < 0.12f && Vector3.Distance(pts[pts.Length - 1], jeu.Bout(0)) < 0.01f,
                    $"la corde va d'une traite jusqu'au mousqueton (plus long morceau {plusGrand * 100f:F0} cm)");
            }
            banc.Note("lignes visibles : " + string.Join(", ", Object.FindObjectsByType<LineRenderer>(FindObjectsSortMode.None).Where(l => l.enabled && l.gameObject.activeInHierarchy).Select(l => $"{l.name} ({l.positionCount})")));
            // Ce qui se trouve entre la caméra et l'anneau (un mur ?).
            var rayon = new Ray(vue.transform.position, (jeu.Anneau(0) - vue.transform.position).normalized);
            if (Physics.Raycast(rayon, out var choc, Vector3.Distance(vue.transform.position, jeu.Anneau(0)) - 0.05f, ~0, QueryTriggerInteraction.Ignore))
                banc.Note($"entre la caméra et l'anneau : {choc.collider.name} à {choc.distance:F2} m");
            yield return new WaitForEndOfFrame();
            var ecran = ScreenCapture.CaptureScreenshotAsTexture();
            var dossier = typeof(Banc).GetField("dossier", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(banc) as string;
            if (!string.IsNullOrEmpty(dossier)) File.WriteAllBytes(Path.Combine(dossier, "vue_box.jpg"), ecran.EncodeToJPG(70));
            Object.Destroy(ecran);

            jeu.Saisir(0);
            Vector3 depart = jeu.Bout(0);
            for (float t = 0f; t < 0.5f; t += Time.deltaTime)
            {
                jeu.Tenir(Vector3.Lerp(depart, jeu.Anneau(0), t / 0.5f));
                yield return null;
            }
            jeu.Tenir(jeu.Anneau(0));
            yield return null;
            jeu.Tenir(jeu.Anneau(0));
            jeu.Lacher();
            yield return banc.Attendre(1.5f);
            banc.Verifier(longe.Cheval == cheval, "clipsé : la longe est attachée");

            longe.Detacher();
            mains.Inventaire.Retirer(longe);
            Object.Destroy(objet);
            if (!avaitLeLicol) equipement.Retirer("Licol_Simple");
        }

        static Vector3 Plat(Vector3 v) => new Vector3(v.x, 0f, v.z);
        static bool Dedans(Vector3 v) => v.z > 0f && v.x > 0f && v.x < 1f && v.y > 0f && v.y < 1f;
    }
}
#endif
