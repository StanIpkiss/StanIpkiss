#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace Ranch.Tests
{
    // Le mini-jeu du licol (Licol, MiniJeuLicol) sur le cheval à débourrer du rond de BacASable. Le licol est fabriqué par le scénario (sa pièce : le prefab
    // Chevaux/Equipements/Licol_Simple, ou le FBX s'il n'est pas encore là) et mis en main. 1) Lancé : la base est sur le cheval, les deux bouts pendent, la caméra
    // est du côté de l'anneau à brancher. 2) Un bout lâché loin de l'anneau retombe. 3) Amené sur l'anneau : il se clipse et suit l'anneau, la caméra passe de
    // l'autre côté. 4) Le second : fini, la vraie têtière est visible, la têtière dessinée a disparu, le licol n'est plus dans l'inventaire. Le gestes passent par
    // Saisir / Tenir / Lacher (ce que fait la souris). Une image de la vue du joueur au début.
    public class LicolCheval : Scenario
    {
        public override string Description => "licol : brancher les deux mousquetons sur les anneaux des joues, à la souris";
        public override float DureeMax => 30f;

        public override IEnumerator Jouer(Banc banc)
        {
            yield return banc.ChargerScene("Assets/Ranch/Scenes/BacASable.unity");
            yield return banc.Attendre(0.5f);
            var cheval = Object.FindObjectsByType<Cheval>(FindObjectsSortMode.None).FirstOrDefault(c => RondDebourrage.Contenant(c.transform.position));
            var joueur = Object.FindAnyObjectByType<Joueur>();
            var mains = joueur ? joueur.GetComponent<Mains>() : null;
            banc.Verifier(cheval && mains, "un cheval dans le rond, un joueur");
            if (!cheval || !mains) yield break;
            // Le cheval du rond est sauvage (il ne se laisse pas approcher) : rendu ordinaire le temps de l'essai.
            RendreOrdinaire(cheval);
            // Un licol déjà porté (une partie précédente) : retiré.
            var deja = cheval.GetComponent<EquipementCheval>();
            if (deja) deja.Retirer("Licol_Simple");

            var piece = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Ranch/Prefabs/Chevaux/Equipements/Licol_Simple.prefab")
                        ?? UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Ranch/Modeles/Equipements/Licol_Simple.fbx");
            banc.Verifier(piece, $"la pièce du licol ({(piece ? UnityEditor.AssetDatabase.GetAssetPath(piece) : "introuvable")})");
            if (!piece) yield break;
            var objet = new GameObject("Licol (essai)");
            objet.SetActive(false);
            var licol = objet.AddComponent<Licol>();
            var sl = new UnityEditor.SerializedObject(licol);
            sl.FindProperty("pieceSurLeCheval").objectReferenceValue = piece;
            sl.ApplyModifiedPropertiesWithoutUndo();
            banc.Verifier(mains.Inventaire.Prendre(licol), "le licol pris en main");

            // Le joueur à 1,5 m du flanc, au niveau de la tête.
            var ctrl = joueur.GetComponent<CharacterController>();
            if (ctrl) ctrl.enabled = false;
            var p = cheval.transform.TransformPoint(new Vector3(1.5f, 0f, 1.1f));
            p.y = joueur.transform.position.y;
            joueur.transform.position = p;
            if (ctrl) ctrl.enabled = true;

            licol.MettreSur(cheval, mains);
            var jeu = licol.MiniJeu;
            banc.Verifier(jeu && mains.MiniJeuEnCours, "1) le mini-jeu est lancé");
            if (!jeu) yield break;
            var equipement = cheval.GetComponent<EquipementCheval>();
            banc.Verifier(equipement && equipement.Porte("Licol_Simple"), "1) la base du licol est sur le cheval");
            banc.Note("1) attaches : " + string.Join(", ", equipement.NomsDesAttaches));
            var tetiere = equipement.Piece("Licol_Simple").GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(r => r.name == "Licol_Tetiere");
            banc.Verifier(tetiere && !tetiere.enabled, "1) la vraie têtière est cachée pendant le mini-jeu");
            yield return banc.Attendre(1.2f);
            var cam = mains.CameraJoueur;
            int cote = jeu.Cote;
            Vector3 tete = equipement.Os("head").position;
            float CoteCamera(int i) => Vector3.Dot(cam.position - tete, jeu.Anneau(i) - jeu.Anneau(1 - i));
            for (int i = 0; i < 2; i++)
            {
                banc.Mesurer($"1_bout{i}_anneau_m", Vector3.Distance(jeu.Bout(i), jeu.Anneau(i)));
                banc.Mesurer($"1_bout{i}_sous_anneau_m", jeu.Anneau(i).y - jeu.Bout(i).y);
            }
            banc.Mesurer("1_camera_tete_m", Vector3.Distance(cam.position, tete));
            Vector3 nuque = (Vector3)typeof(MiniJeuLicol).GetProperty("Nuque", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(jeu);
            banc.Note($"1) nuque {cheval.transform.InverseTransformPoint(nuque):F2}, tête {cheval.transform.InverseTransformPoint(tete):F2}, anneaux " +
                      $"{cheval.transform.InverseTransformPoint(jeu.Anneau(0)):F2} / {cheval.transform.InverseTransformPoint(jeu.Anneau(1)):F2} (repère du cheval)");
            banc.Verifier(CoteCamera(cote) > 0f, $"1) la caméra est du côté de l'anneau à brancher ({(cote == 0 ? "G" : "D")})");
            var vue = cam.GetComponent<Camera>();
            Vector3 ecranAnneau = vue.WorldToViewportPoint(jeu.Anneau(cote)), ecranBout = vue.WorldToViewportPoint(jeu.Bout(cote));
            banc.Note($"1) à l'écran (0-1) : anneau {ecranAnneau:F2}, bout {ecranBout:F2}");
            banc.Verifier(Dedans(ecranAnneau) && Dedans(ecranBout), "1) l'anneau et le bout sont à l'écran");
            // La têtière ouverte de ce côté : la part de ses points cachés par la tête (vus de la caméra, la peau visible passe devant).
            {
                var pts = jeu.PointsSangle(cote);
                int caches = 0;
                var corps = cheval.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(r => r.name == "Corps");
                var vs = new System.Collections.Generic.List<Vector3>();
                PeauAnimee.Sommets(corps, vs, null);
                var tri = corps.sharedMesh.triangles;
                foreach (var pt in pts)
                {
                    // Caché : la peau passe entre la caméra et le point (un triangle traversé plus près que lui).
                    Vector3 vers = pt - cam.position, d = vers.normalized;
                    bool cache = false;
                    for (int i = 0; i + 2 < tri.Length && !cache; i += 3)
                        if (Traverse(cam.position, d, vs[tri[i]], vs[tri[i + 1]], vs[tri[i + 2]]) &&
                            Vector3.Dot(Vector3.Cross(vs[tri[i + 1]] - vs[tri[i]], vs[tri[i + 2]] - vs[tri[i]]), d) != 0f &&
                            DistancePlan(cam.position, d, vs[tri[i]], vs[tri[i + 1]], vs[tri[i + 2]]) < vers.magnitude - 0.01f) cache = true;
                    if (cache) caches++;
                }
                banc.Mesurer("1_sangle_part_cachee", caches / (float)pts.Length);
                banc.Verifier(caches <= pts.Length / 5, $"1) la têtière ouverte se voit ({caches}/{pts.Length} points cachés par la tête)");
            }
            // Les deux moitiés ouvertes et les deux bouts : à quelle hauteur au-dessus de la peau (négatif : dans la tête).
            for (int i = 0; i < 2; i++)
            {
                float min = HauteurMin(cheval, jeu.PointsSangle(i), out int dedans);
                banc.Mesurer($"1_sangle{i}_hauteur_peau_min_m", min);
                if (dedans > 0 || i == cote)
                    banc.Note($"1) moitié {(i == 0 ? "G" : "D")}, point par point (de la nuque au bout) : " + string.Join(" ", jeu.PointsSangle(i).Select(pt =>
                    {
                        float h = HauteurMin(cheval, new[] { pt }, out _);
                        return $"{h * 100f:F0}@{cheval.transform.InverseTransformPoint(pt):F2}";
                    })));
                banc.Verifier(dedans == 0, $"1) moitié {(i == 0 ? "G" : "D")} : aucun point dans la tête ({dedans} dedans, au plus près {min * 100f:F1} cm de la peau)");
            }
            {
                var mesh = jeu.GetComponentsInChildren<MeshFilter>().FirstOrDefault(f => f.name == (cote == 0 ? "TetiereOuverte_G" : "TetiereOuverte_D"));
                banc.Note($"1) ruban : {(mesh && mesh.sharedMesh ? mesh.sharedMesh.vertexCount : 0)} sommets ; cernes jaunes : {jeu.GetComponentsInChildren<LineRenderer>().Count(l => l.enabled)} visibles");
            }
            yield return new WaitForEndOfFrame();
            var ecran = ScreenCapture.CaptureScreenshotAsTexture();
            var dossier = typeof(Banc).GetField("dossier", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(banc) as string;
            if (!string.IsNullOrEmpty(dossier)) File.WriteAllBytes(Path.Combine(dossier, "vue_joueur.jpg"), ecran.EncodeToJPG(70));
            Object.Destroy(ecran);

            // 2a) Le bout tenu poussé dans la tête (10 cm sous la peau, vers le milieu de la tête) : il reste dehors.
            jeu.Saisir(cote);
            Vector3 dansLaTete = Vector3.Lerp(jeu.Anneau(cote), tete, 0.7f);
            jeu.Tenir(dansLaTete);
            yield return null;
            float hBout = HauteurMin(cheval, new[] { jeu.Bout(cote) }, out int boutDedans);
            banc.Mesurer("2_bout_pousse_dans_tete_hauteur_m", hBout);
            banc.Verifier(boutDedans == 0, $"2) le bout tenu poussé dans la tête reste dehors ({hBout * 100f:F1} cm de la peau)");
            float hSangle = HauteurMin(cheval, jeu.PointsSangle(cote), out int sangleDedans);
            banc.Verifier(sangleDedans == 0, $"2) sa moitié de têtière aussi ({sangleDedans} points dedans, au plus près {hSangle * 100f:F1} cm)");
            jeu.Lacher();
            yield return banc.Attendre(0.4f);

            // 2) Lâché à 20 cm de l'anneau : il ne se clipse pas, il retombe.
            jeu.Saisir(cote);
            yield return Amener(jeu, cote, () => jeu.Anneau(cote) + Vector3.up * 0.2f);
            jeu.Lacher();
            yield return banc.Attendre(0.6f);
            banc.Verifier(!jeu.Branche(cote), "2) lâché loin de l'anneau : pas branché");
            banc.Mesurer("2_bout_retombe_anneau_m", Vector3.Distance(jeu.Bout(cote), jeu.Anneau(cote)));

            // 3) Amené sur l'anneau : clipsé, il suit l'anneau ; la caméra passe de l'autre côté.
            jeu.Saisir(cote);
            yield return Amener(jeu, cote, () => jeu.Anneau(cote));
            jeu.Lacher();
            banc.Verifier(jeu.Branche(cote), "3) lâché sur l'anneau : branché");
            yield return banc.Attendre(1.5f);
            banc.Mesurer("3_bout_branche_anneau_m", Vector3.Distance(jeu.Bout(cote), jeu.Anneau(cote)));
            banc.Verifier(jeu.Cote == 1 - cote, "3) on passe à l'autre côté");
            banc.Verifier(CoteCamera(1 - cote) > 0f, "3) la caméra est passée de l'autre côté");

            // 4) Le second : fini.
            int autre = 1 - cote;
            jeu.Saisir(autre);
            yield return Amener(jeu, autre, () => jeu.Anneau(autre));
            float ecartAvant = Vector3.Distance(jeu.Bout(autre), jeu.Anneau(autre));
            jeu.Lacher();
            banc.Note($"4) lâché à {ecartAvant * 100f:F1} cm de l'anneau ; branchés : G {jeu.Branche(0)}, D {jeu.Branche(1)}");
            yield return banc.Attendre(1f);
            banc.Verifier(jeu.Fini && !mains.MiniJeuEnCours, "4) les deux branchés : le mini-jeu est fini");
            banc.Verifier(equipement.Porte("Licol_Simple") && tetiere && tetiere.enabled, "4) le licol est porté, la vraie têtière visible");
            banc.Verifier(!jeu.GetComponentsInChildren<MeshFilter>().Any() && !jeu.GetComponentsInChildren<LineRenderer>().Any(), "4) la têtière dessinée et les cernes ont disparu");
            banc.Verifier(!mains.Inventaire.Contient(licol), "4) le licol a quitté l'inventaire");
            banc.Verifier(equipement.Attache("Attache_Licol_G") && equipement.Attache("Attache_Licol_D"), "4) les anneaux de longe sont là (pour la longe)");

            Object.Destroy(objet);
        }

        // La plus petite hauteur de ces points au-dessus de la peau du cheval (« Corps » seule) ; « dedans » : combien sont sous la peau.
        // La peau entière (« Corps »), calculée depuis les os, indépendamment du mini-jeu. Dedans : un rayon qui part du point traverse la peau un nombre impair
        // de fois (essayé dans trois directions, la majorité l'emporte : une arête touchée pile peut tromper un rayon). La hauteur : la distance au sommet de peau
        // le plus proche (approchée : les facettes font quelques cm).
        static float HauteurMin(Cheval cheval, Vector3[] pts, out int dedans)
        {
            dedans = 0;
            var corps = cheval.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(r => r.name == "Corps");
            if (!corps) return 1f;
            var vs = new System.Collections.Generic.List<Vector3>();
            PeauAnimee.Sommets(corps, vs, null);
            var tri = corps.sharedMesh.triangles;
            float min = float.MaxValue;
            var directions = new[] { new Vector3(0.31f, 0.93f, 0.17f).normalized, new Vector3(-0.6f, 0.2f, 0.77f).normalized, new Vector3(0.1f, -0.4f, -0.91f).normalized };
            foreach (var p in pts)
            {
                int impairs = 0;
                foreach (var d in directions)
                {
                    int traverse = 0;
                    for (int i = 0; i + 2 < tri.Length; i += 3)
                        if (Traverse(p, d, vs[tri[i]], vs[tri[i + 1]], vs[tri[i + 2]])) traverse++;
                    if (traverse % 2 == 1) impairs++;
                }
                float proche = vs.Min(v => (v - p).sqrMagnitude);
                proche = Mathf.Sqrt(proche);
                if (impairs >= 2) { dedans++; proche = -proche; }
                min = Mathf.Min(min, proche);
            }
            return min == float.MaxValue ? 1f : min;
        }

        // La distance le long du rayon jusqu'au plan du triangle.
        static float DistancePlan(Vector3 o, Vector3 d, Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            return Vector3.Dot(a - o, n) / Vector3.Dot(d, n);
        }

        // Möller-Trumbore : le rayon (o, d) traverse-t-il ce triangle, devant lui ?
        static bool Traverse(Vector3 o, Vector3 d, Vector3 a, Vector3 b, Vector3 c)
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
            return Vector3.Dot(e2, q) * inv > 0f;
        }

        // Un cheval sauvage (case « Sauvage » de BeteSauvage) rendu ordinaire, en mode Jeu seulement (rien n'est gardé).
        public static void RendreOrdinaire(Cheval cheval)
        {
            var sauvage = cheval.GetComponent<BeteSauvage>();
            if (!sauvage || !sauvage.Sauvage) return;
            var so = new UnityEditor.SerializedObject(sauvage);
            so.FindProperty("sauvage").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static bool Dedans(Vector3 v) => v.z > 0f && v.x > 0f && v.x < 1f && v.y > 0f && v.y < 1f;

        // Le bout tenu, mené en 0,5 s de là où il est jusqu'au point voulu, qui bouge avec la tête (comme la main qui tient la souris, l'œil sur l'anneau).
        static IEnumerator Amener(MiniJeuLicol jeu, int i, System.Func<Vector3> vers)
        {
            Vector3 depart = jeu.Bout(i);
            for (float t = 0f; t < 0.5f; t += Time.deltaTime)
            {
                jeu.Tenir(Vector3.Lerp(depart, vers(), t / 0.5f));
                yield return null;
            }
            jeu.Tenir(vers());
            yield return null;
            jeu.Tenir(vers());
        }
    }
}
#endif
