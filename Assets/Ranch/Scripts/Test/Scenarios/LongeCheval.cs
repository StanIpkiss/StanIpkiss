#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Ranch.Tests
{
    // La longe (Longe, MiniJeuLonge) sur le cheval à débourrer du rond de BacASable. Le scénario lui met le licol (la pièce Licol_Simple) et fabrique la longe.
    // 1) Mini-jeu : le mousqueton pend à l'écran ; amené sur l'anneau du bas du licol, il se clipse : la longe est attachée, le cheval mené.
    // 2) Le joueur marche (1,4 m/s, 3 s) : le cheval le suit, jamais plus de 1,5 m entre la main et l'anneau. 3) Il court (4,5 m/s, 1,2 s) : le cheval trotte,
    // la corde le retient (toujours 1,5 m au plus). 4) Il s'arrête : le cheval s'arrête près de lui. 5) Détachée : le cheval est libre.
    public class LongeCheval : Scenario
    {
        public override string Description => "longe : l'attacher au licol (mini-jeu), le cheval suit le joueur à 1,5 m au plus, au pas et au trot";
        public override float DureeMax => 50f;

        public override IEnumerator Jouer(Banc banc)
        {
            yield return banc.ChargerScene("Assets/Ranch/Scenes/BacASable.unity");
            yield return banc.Attendre(0.5f);
            // Le rond et le cheval le plus proche (celui du rond s'il y en a un ; sinon un autre, amené dedans plus bas : la partie ne garantit rien).
            var rond = RondDebourrage.Tous.FirstOrDefault();
            var cheval = rond ? Object.FindObjectsByType<Cheval>(FindObjectsSortMode.None).Where(c => !c.EnSelle)
                .OrderBy(c => Vector3.Distance(c.transform.position, rond.Centre)).FirstOrDefault() : null;
            var joueur = Object.FindAnyObjectByType<Joueur>();
            var mains = joueur ? joueur.GetComponent<Mains>() : null;
            banc.Verifier(rond && cheval && mains, "un rond, un cheval, un joueur");
            if (!rond || !cheval || !mains) yield break;
            // Le cheval du rond est sauvage (il ne se laisse pas approcher) : rendu ordinaire le temps de l'essai.
            LicolCheval.RendreOrdinaire(cheval);

            // Le licol sur le cheval (sans son mini-jeu).
            var equipement = cheval.GetComponent<EquipementCheval>() ?? cheval.gameObject.AddComponent<EquipementCheval>();
            var piece = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Ranch/Prefabs/Chevaux/Equipements/Licol_Simple.prefab");
            banc.Verifier(piece, "la pièce du licol");
            if (!piece) yield break;
            equipement.Equiper(piece);
            banc.Verifier(equipement.Attache("Attache_Licol_G") || equipement.Attache("Attache_Licol_D"), "le licol a ses anneaux du bas");

            // Le cheval au milieu du rond, le joueur à côté de sa tête.
            var corpsCheval = cheval.GetComponent<CharacterController>();
            corpsCheval.enabled = false;
            cheval.transform.SetPositionAndRotation(rond.Centre + new Vector3(0f, cheval.transform.position.y - rond.Centre.y, -3f), Quaternion.LookRotation(Vector3.forward));
            corpsCheval.enabled = true;
            var ctrl = joueur.GetComponent<CharacterController>();
            void PlacerJoueur(Vector3 p)
            {
                ctrl.enabled = false;
                p.y = joueur.transform.position.y;
                joueur.transform.position = p;
                ctrl.enabled = true;
            }
            PlacerJoueur(cheval.transform.TransformPoint(new Vector3(1.2f, 0f, 1.2f)));
            yield return banc.Attendre(0.3f);

            var objet = new GameObject("Longe (essai)");
            objet.SetActive(false);
            var longe = objet.AddComponent<Longe>();
            banc.Verifier(mains.Inventaire.Prendre(longe), "la longe prise en main");
            yield return banc.Attendre(0.3f);

            // 1) Le mini-jeu.
            longe.MettreSur(cheval, mains);
            var jeu = longe.MiniJeu;
            banc.Verifier(jeu && jeu.EnCoursDeJeu, "1) le mini-jeu est lancé");
            if (!jeu || !jeu.EnCoursDeJeu) yield break;
            yield return banc.Attendre(1.2f);
            var vue = mains.CameraJoueur.GetComponent<Camera>();
            Vector3 ecranBout = vue.WorldToViewportPoint(jeu.Bout(0)), ecranAnneau = vue.WorldToViewportPoint(jeu.Anneau(0));
            banc.Note($"1) à l'écran (0-1) : mousqueton {ecranBout:F2}, anneau {ecranAnneau:F2} ; anneau choisi {jeu.AnneauChoisi.name}");
            banc.Verifier(Dedans(ecranBout) && Dedans(ecranAnneau), "1) le mousqueton et l'anneau sont à l'écran");
            banc.Mesurer("1_mousqueton_anneau_m", Vector3.Distance(jeu.Bout(0), jeu.Anneau(0)));
            yield return new WaitForEndOfFrame();
            Capturer(banc, "vue_minijeu.jpg");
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
            banc.Verifier(jeu.Fini && !mains.MiniJeuEnCours, "1) clipsé : le mini-jeu est fini");
            banc.Verifier(longe.Cheval == cheval && cheval.Longe == longe, "1) la longe est attachée, le cheval est mené");
            if (longe.Cheval != cheval) yield break;

            float Distance() => Plat(longe.Main - longe.Anneau.position).magnitude;

            // Tenue : une seule main (la droite), le rouleau caché, la corde qui part de la main.
            yield return banc.Attendre(0.5f);
            var corps = joueur.GetComponent<CorpsJoueur>();
            var anim = corps ? corps.Animateur : null;
            var mainDroite = anim ? anim.GetBoneTransform(HumanBodyBones.RightHand) : null;
            banc.Verifier(corps && corps.PriseTenue && corps.PriseTenue.transform == longe.transform && !corps.PriseTenue.DeuxMains,
                $"tenue : la prise est celle de la longe, à une main ({(corps && corps.PriseTenue ? corps.PriseTenue.name + (corps.PriseTenue.DeuxMains ? ", deux mains" : ", une main") : "aucune prise")})");
            var rendusVisibles = longe.GetComponentsInChildren<Renderer>().Where(r => r.enabled && !(r is LineRenderer)).Select(r => r.name).ToArray();
            banc.Verifier(rendusVisibles.Length == 0, $"tenue : le rouleau ne se voit pas ({(rendusVisibles.Length == 0 ? "rien" : string.Join(", ", rendusVisibles))})");
            var corde = longe.GetComponentsInChildren<LineRenderer>().FirstOrDefault(l => l.name == "Corde");
            if (corde && mainDroite)
            {
                // Mesuré en fin d'image (après le placement du bras).
                yield return new WaitForEndOfFrame();
                float ecart = Vector3.Distance(corde.GetPosition(0), mainDroite.position);
                banc.Mesurer("tenue_corde_main_m", ecart);
                banc.Verifier(ecart < 0.02f, $"tenue : la corde part de la main droite ({ecart * 100f:F1} cm)");
                float poignet = Vector3.Distance(mainDroite.position, corps.PriseTenue.PoignetDroit);
                banc.Mesurer("tenue_poignet_prise_m", poignet);
                banc.Note($"tenue : poignet droit à {poignet * 100f:F1} cm de son point de prise");
                var gauche = anim.GetBoneTransform(HumanBodyBones.LeftHand);
                banc.Note($"tenue : main droite à {joueur.transform.InverseTransformPoint(mainDroite.position):F2}, main gauche à {joueur.transform.InverseTransformPoint(gauche.position):F2} (repère du joueur) ; poids de la main gauche sur une prise {typeof(CorpsJoueur).GetField("poidsGauche", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(corps)}");
            }

            // 2) Il marche, 3) il court, 4) il s'arrête : vers le nord du rond (le cheval est au sud, tourné vers le nord).
            Vector3 sens = Vector3.forward;
            joueur.transform.rotation = Quaternion.LookRotation(sens);
            float vitesseCheval = 0f, maxMarche = 0f, maxCourse = 0f;
            bool trot = false;
            Vector3 chevalAvant = cheval.transform.position, departCheval = cheval.transform.position, departJoueur = joueur.transform.position;
            banc.CameraSuit("cote", joueur.transform, new Vector3(5f, 2.2f, -1f), 1.0f, 50f);
            bool image = false;
            for (float t = 0f; t < 7.5f; t += Time.deltaTime)
            {
                float v = t < 3f ? 1.4f : t < 4.2f ? 4.5f : 0f;
                if (v > 0f) ctrl.Move(sens * v * Time.deltaTime);
                yield return null;
                float dt = Mathf.Max(Time.deltaTime, 1e-4f);
                vitesseCheval = Plat(cheval.transform.position - chevalAvant).magnitude / dt;
                chevalAvant = cheval.transform.position;
                float d = Distance();
                if (t < 3f) maxMarche = Mathf.Max(maxMarche, d);
                else if (t < 4.2f) { maxCourse = Mathf.Max(maxCourse, d); trot |= cheval.PiloteAllure == 1; }
                if (t > 2.4f && t < 2.5f) banc.Mesurer("2_vitesse_cheval_en_marchant_ms", vitesseCheval);
                if (!image && t > 2.6f)
                {
                    image = true;
                    banc.Capturer("menee");
                    if (mainDroite)
                        banc.Note($"2) à l'image : main droite à {joueur.transform.InverseTransformPoint(mainDroite.position):F2}, main gauche à " +
                                  $"{joueur.transform.InverseTransformPoint(anim.GetBoneTransform(HumanBodyBones.LeftHand).position):F2} (repère du joueur : x à droite, y en haut, z devant)");
                    // La corde ne traîne pas : son point le plus bas, au-dessus du sol (le sable sous la main).
                    var c = longe.GetComponentsInChildren<LineRenderer>().FirstOrDefault(l => l.name == "Corde");
                    if (c)
                    {
                        var pts = new Vector3[c.positionCount];
                        c.GetPositions(pts);
                        float bas = pts.Min(q => q.y) - joueur.transform.position.y;
                        banc.Mesurer("2_corde_point_bas_au_dessus_du_sol_m", bas);
                        banc.Verifier(bas > 0.2f, $"2) en marchant, la corde ne traîne pas par terre (point le plus bas à {bas * 100f:F0} cm du sol)");
                    }
                }
            }
            float avanceJoueur = Plat(joueur.transform.position - departJoueur).magnitude, avanceCheval = Plat(cheval.transform.position - departCheval).magnitude;
            banc.Mesurer("2_distance_main_anneau_max_marche_m", maxMarche);
            banc.Mesurer("3_distance_main_anneau_max_course_m", maxCourse);
            banc.Note($"le joueur a avancé de {avanceJoueur:F2} m, le cheval de {avanceCheval:F2} m");
            banc.Verifier(maxMarche <= longe.Longueur + 0.05f, $"2) en marchant, jamais plus de {longe.Longueur} m entre la main et l'anneau ({maxMarche:F2})");
            banc.Verifier(maxCourse <= longe.Longueur + 0.05f, $"3) en courant, la corde le retient ({maxCourse:F2} m au plus)");
            banc.Verifier(trot, "3) le joueur court : le cheval trotte");
            // Il part à 1,2 m de côté et 1,2 m devant le joueur ; il suit s'il a avancé au moins de ce qu'a fait le joueur, moins cet écart de départ et la corde.
            float ecartDepart = Plat(departCheval - departJoueur).magnitude;
            banc.Verifier(avanceCheval > avanceJoueur - ecartDepart - longe.Longueur * 0.5f,
                $"2-3) le cheval a suivi ({avanceCheval:F1} m pour {avanceJoueur:F1} m, parti à {ecartDepart:F1} m du joueur)");
            banc.Mesurer("4_vitesse_cheval_arret_ms", vitesseCheval);
            banc.Mesurer("4_distance_main_anneau_arret_m", Distance());
            banc.Verifier(vitesseCheval < 0.2f, $"4) le joueur arrêté : le cheval s'arrête ({vitesseCheval:F2} m/s)");
            banc.Verifier(Distance() <= 1.25f, $"4) il s'arrête près de lui ({Distance():F2} m de la main)");

            // 4b) Sprinter avec la longe en main : interdit (le joueur marche). Demi-tour (vers le sud du rond), [Z] et [Maj] tenus 1,2 s, vraies touches.
            joueur.transform.rotation = Quaternion.LookRotation(-sens);
            yield return banc.Attendre(0.3f);
            banc.Touche(Key.W, true);
            banc.Touche(Key.LeftShift, true);
            Vector3 avantSprint = joueur.transform.position;
            float vitesseMax = 0f;
            Vector3 precedente = avantSprint;
            for (float t = 0f; t < 1.2f; t += Time.deltaTime)
            {
                yield return null;
                vitesseMax = Mathf.Max(vitesseMax, Plat(joueur.transform.position - precedente).magnitude / Mathf.Max(Time.deltaTime, 1e-4f));
                precedente = joueur.transform.position;
            }
            banc.LacherLesTouches();
            var champMarche = typeof(Joueur).GetField("vitesseMarche", BindingFlags.NonPublic | BindingFlags.Instance);
            float marche = champMarche != null ? (float)champMarche.GetValue(joueur) : 4f;
            banc.Mesurer("4b_vitesse_max_avec_maj_ms", vitesseMax);
            banc.Verifier(vitesseMax <= marche + 0.3f, $"4b) [Maj] avec la longe en main : il ne court pas ({vitesseMax:F1} m/s au plus, marche {marche:F1})");
            banc.Verifier(Distance() <= longe.Longueur + 0.05f, $"4b) la corde le retient toujours ({Distance():F2} m)");
            yield return banc.Attendre(1f);

            // 6) [G] : lâchée. Elle reste clipsée au licol et traîne par terre ; le cheval est libre ; elle a quitté l'inventaire.
            var touchePoser = ReglagesRanch.Charges ? ReglagesRanch.Charges.toucheLacherSeau : Key.G;
            yield return banc.Appuyer(touchePoser);
            yield return banc.Attendre(1.5f);
            banc.Verifier(longe.Lachee && cheval.Longe == longe, "6) [G] : la longe est lâchée, toujours clipsée au licol");
            banc.Verifier(!mains.Inventaire.Contient(longe), "6) elle a quitté l'inventaire");
            banc.Verifier(!(cheval.Pilote && cheval.PiloteAvance), "6) le cheval n'est plus mené (il ne suit plus le joueur)");
            {
                var c = longe.GetComponentsInChildren<LineRenderer>().FirstOrDefault(l => l.name == "Corde");
                var pts = new Vector3[c ? c.positionCount : 0];
                if (c) c.GetPositions(pts);
                float sol = cheval.transform.position.y;
                float bas = pts.Length > 0 ? pts.Min(q => q.y) - sol : 9f;
                banc.Mesurer("6_corde_lachee_point_bas_m", bas);
                banc.Verifier(c && c.enabled && bas < 0.12f, $"6) elle traîne par terre (point le plus bas à {bas * 100f:F0} cm du sol)");
                float ecartAnneau = pts.Length > 0 ? Vector3.Distance(pts[0], longe.Anneau.position) : -1f;
                banc.Verifier(pts.Length > 0 && ecartAnneau < 0.02f, $"6) elle pend de l'anneau du licol (premier point à {ecartAnneau * 100f:F1} cm de l'anneau, {pts.Length} points)");
                var prise = longe.GetComponent<Collider>();
                banc.Verifier(!prise || !prise.enabled, "6) on ne la ramasse pas par terre (pas de prise à viser)");
            }
            banc.Capturer("lachee");

            // 7) Reprise par la colonne des actions du cheval.
            var reprendre = cheval.ActionsColonne(mains).FirstOrDefault(a => a.nom == "Reprendre la longe");
            banc.Verifier(reprendre != null && reprendre.possible, "7) la colonne du cheval propose « Reprendre la longe »");
            reprendre?.agir();
            yield return banc.Attendre(0.5f);
            banc.Verifier(longe.Tenue && mains.Inventaire.EnMain == (IObjetInventaire)longe, "7) reprise : en main, le cheval de nouveau mené");

            // 5) Détachée.
            longe.Detacher();
            yield return null;
            banc.Verifier(!cheval.Longe && !longe.Cheval, "5) détachée : le cheval est libre");

            mains.Inventaire.Retirer(longe);
            Object.Destroy(objet);
            equipement.Retirer("Licol_Simple");
        }

        static Vector3 Plat(Vector3 v) => new Vector3(v.x, 0f, v.z);
        static bool Dedans(Vector3 v) => v.z > 0f && v.x > 0f && v.x < 1f && v.y > 0f && v.y < 1f;

        static void Capturer(Banc banc, string nom)
        {
            var ecran = ScreenCapture.CaptureScreenshotAsTexture();
            var dossier = typeof(Banc).GetField("dossier", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(banc) as string;
            if (!string.IsNullOrEmpty(dossier)) File.WriteAllBytes(Path.Combine(dossier, nom), ecran.EncodeToJPG(70));
            Object.Destroy(ecran);
        }
    }
}
#endif
