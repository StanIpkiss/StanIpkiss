#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Ranch.Tests
{
    // La règle de Benjamin (2026-10-29) : un cheval sans compétences est au plus bas ; il fait tout, mais mal ; monté, il râle et casse son allure. Un cheval à
    // soi, sellé, monté (vraies touches). 1) Obéissance 0 : 40 s au trot en rond : combien il râle, casse son allure ; l'obéissance monte ; quand il râle, les
    // oreilles se couchent vers l'arrière. 2) Obéissance acquise : 25 s, plus de désobéissance. 3) Saut 0 puis acquis : au trot vers le vertical, saut à 2 m de
    // la barre : hauteur, barre tombée ou franchie, le niveau de saut qui monte.
    public class ChevalSansCompetences : Scenario
    {
        public override string Description => "sans compétences : il râle et casse son allure, il saute bas et fait tomber la barre ; acquis, plus rien de tout ça";
        public override float DureeMax => 260f;

        public override IEnumerator Jouer(Banc banc)
        {
            yield return banc.ChargerScene("Assets/Ranch/BacASable.unity");
            yield return banc.Attendre(0.5f);
            var joueur = Object.FindAnyObjectByType<Joueur>();
            var mains = joueur.GetComponent<Mains>();
            var obstacles = ObstacleSaut.Tous.ToArray();
            var cheval = Object.FindObjectsByType<Cheval>(FindObjectsSortMode.None).Where(c => !c.Sauvage && !RondDebourrage.Contenant(c.transform.position))
                .OrderBy(c => obstacles.Length > 0 ? Vector3.Distance(c.transform.position, obstacles[0].transform.position) : 0f).FirstOrDefault();
            banc.Verifier(cheval, $"un cheval à soi ({(cheval ? cheval.name : "aucun")}), {obstacles.Length} obstacle(s)");
            if (!cheval) yield break;
            var edu = cheval.Education;
            var so = new UnityEditor.SerializedObject(edu);
            void Niveaux(float obeissance, float saut, float mener = 0f)
            {
                so.Update();
                var p = so.FindProperty("niveauxDeBase");
                p.GetArrayElementAtIndex(0).floatValue = obeissance;
                p.GetArrayElementAtIndex(1).floatValue = saut;
                p.GetArrayElementAtIndex(2).floatValue = mener;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            // Obéissance 30, Mener 0 : le plus bas où on peut le monter (règle du 2026-10-30 : en dessous, il refuse la selle et éjecte le cavalier ; banc MonteSansObeissance).
            Niveaux(30f, 0f);

            // Sellé et monté.
            if (!cheval.EstSelle)
            {
                var selle = Object.FindObjectsByType<Selle>(FindObjectsSortMode.None).Where(s => !s.Porteur).OrderBy(s => Vector3.Distance(s.transform.position, cheval.transform.position)).FirstOrDefault();
                if (selle) { mains.Inventaire.Prendre(selle); yield return null; cheval.Interagir(mains); yield return banc.Attendre(0.3f); }
            }
            // Le cheval dans un endroit libre (le milieu de la carrière, s'il y en a une : là où sont les obstacles), puis on monte.
            var cc = cheval.GetComponent<CharacterController>();
            Vector3 centre = obstacles.Length > 0 ? obstacles.Aggregate(Vector3.zero, (a, o) => a + o.transform.position) / obstacles.Length : cheval.transform.position;
            void Poser(Vector3 p, Vector3 face)
            {
                cc.enabled = false;
                p.y = cheval.transform.position.y;
                cheval.transform.SetPositionAndRotation(p, Quaternion.LookRotation(face, Vector3.up));
                cc.enabled = true;
            }
            Poser(centre + Vector3.right * 4f, Vector3.forward);
            var ctrl = joueur.GetComponent<CharacterController>();
            ctrl.enabled = false;
            joueur.transform.position = cheval.transform.position + cheval.transform.right * 1.2f;
            ctrl.enabled = true;
            yield return null;
            cheval.Interagir(mains);
            yield return banc.Attendre(2f);
            banc.Verifier(cheval.EnSelle, $"monté (sellé {cheval.EstSelle})");
            if (!cheval.EnSelle) yield break;

            var rale = cheval.GetComponentInChildren<RaleCheval>();
            var oreille = cheval.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == "ear_1_L");
            var bout = oreille && oreille.childCount > 0 ? oreille.GetChild(0) : null;
            var tete = cheval.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == "head");

            // 1) et 2) : au trot en rond (Z tenu après un double appui, D une demi-seconde sur deux).
            IEnumerator Trotter(float duree, System.Action<float> chaqueImage)
            {
                banc.Touche(Key.W, true); yield return null; banc.Touche(Key.W, false); yield return null; banc.Touche(Key.W, true);
                for (float t = 0f; t < duree; t += Time.deltaTime)
                {
                    banc.Touche(Key.D, Mathf.Repeat(t, 1f) < 0.5f);
                    yield return null;
                    chaqueImage(t);
                }
                banc.LacherLesTouches();
                yield return banc.Attendre(1.5f);
            }

            int des0 = cheval.Desobeissances, rales0 = cheval.Rales;
            float obeissanceAvant = edu.Niveau(CompetenceDeBase.Obeissance), oreilleMax = 0f, tempsTrot = 0f, tempsCasse = 0f, leveeMax = 0f, secousseMin = 0f, secousseMax = 0f;
            yield return Trotter(40f, t =>
            {
                if (cheval.Vitesse > 2f) tempsTrot += Time.deltaTime;
                if (cheval.Desobeit) tempsCasse += Time.deltaTime;
                if (rale)
                {
                    leveeMax = Mathf.Max(leveeMax, rale.Levee);
                    secousseMin = Mathf.Min(secousseMin, rale.Secousse);
                    secousseMax = Mathf.Max(secousseMax, rale.Secousse);
                }
                // L'oreille quand il râle : le bout vers l'arrière de la tête, par rapport à son repos (mesuré au même instant sans râle ne se peut pas : on prend
                // le déplacement du bout dans le repère de la tête entre le début et le plus fort du râle).
                if (bout && tete)
                {
                    Vector3 local = tete.InverseTransformPoint(bout.position);
                    if (cheval.Rale < 0.05f) repos = local;
                    else if (cheval.Rale > 0.8f && repos.HasValue)
                    {
                        Vector3 dep = tete.TransformVector(local - repos.Value);
                        oreilleMax = Mathf.Max(oreilleMax, Vector3.Dot(dep, -cheval.transform.forward));
                    }
                }
            });
            int des = cheval.Desobeissances - des0, rales = cheval.Rales - rales0;
            float obeissanceApres = edu.Niveau(CompetenceDeBase.Obeissance);
            banc.Mesurer("1_desobeissances_40s", des);
            banc.Mesurer("1_rales_40s", rales);
            banc.Mesurer("1_oreille_vers_arriere_m", oreilleMax);
            banc.Note($"1) obéissance 0 : {des} fois cassé l'allure ({tempsCasse:F1} s en tout), {rales} râles, en {tempsTrot:F0} s de trot ; obéissance {obeissanceAvant:F1} → {obeissanceApres:F1}");
            banc.Verifier(des >= 1, $"1) avec peu d'obéissance (30), il casse son allure ({des} fois en 40 s)");
            // Mener 0 : il râle à chaque ordre refusé (2026-10-30), plus seulement toutes les 10 à 20 s.
            banc.Verifier(rales >= 2, $"1) il râle ({rales} râles en 40 s)");
            banc.Verifier(Mathf.Abs(obeissanceApres - obeissanceAvant) < 0.01f, $"1) monté, son obéissance ne monte pas (seulement par les séances : {obeissanceAvant:F1} → {obeissanceApres:F1})");
            banc.Verifier(oreilleMax > 0.03f, $"1) quand il râle, l'oreille se couche vers l'arrière ({oreilleMax * 100f:F1} cm)");
            banc.Mesurer("1_tete_levee_deg", leveeMax);
            banc.Mesurer("1_tete_secousse_deg", secousseMax - secousseMin);
            banc.Verifier(leveeMax > 10f && secousseMin < -5f && secousseMax > 5f,
                $"1) quand il râle, la tête se lève ({leveeMax:F0}°) et secoue des deux côtés ({secousseMin:F0}° à {secousseMax:F0}°)");

            // 1 bis) Obéissance 0, au galop (Maj tenue) : l'animation du galop ne joue que s'il va vraiment vite (pas quand il casse son allure ou ralentit).
            var anim = cheval.GetComponentInChildren<Animator>();
            float seuil = Mathf.Lerp(cheval.VitesseAllure(1), cheval.VitesseAllure(cheval.NombreAllures - 1), 0.35f);
            float galopLent = 0f, galopDesobeit = 0f, galopVrai = 0f, lentSansGalop = 0f, vLenteMin = 99f, vMax = 0f;
            int imagesLentes = 0, passagesLents = 0;
            bool lentAvant = false;
            banc.Touche(Key.LeftShift, true);
            yield return Trotter(25f, t =>
            {
                bool g = anim && anim.GetBool("Galop");
                float v = Mathf.Abs(cheval.Vitesse);
                vMax = Mathf.Max(vMax, v);
                bool lent = g && v < seuil - 0.3f;
                if (lent) { galopLent += Time.deltaTime; imagesLentes++; vLenteMin = Mathf.Min(vLenteMin, v); if (!lentAvant) passagesLents++; }
                lentAvant = lent;
                if (g && cheval.Desobeit) galopDesobeit += Time.deltaTime;
                if (g) galopVrai += Time.deltaTime;
                if (!g && t > 3f) lentSansGalop += Time.deltaTime;
            });
            banc.Mesurer("1b_galop_anim_lent_s", galopLent);
            banc.Mesurer("1b_galop_anim_desobeit_s", galopDesobeit);
            banc.Note($"1b) Maj tenue 25 s : galop animé {galopVrai:F1} s, pas galopé {lentSansGalop:F1} s (seuil {seuil:F1} m/s) ; galop animé trop lent {galopLent:F2} s " +
                      $"({imagesLentes} images en {passagesLents} fois, jusqu'à {vLenteMin:F1} m/s), en désobéissant {galopDesobeit:F2} s ; vitesse max {vMax:F1} m/s");
            banc.Verifier(galopVrai > 3f, $"1b) il galope bien quand il va vite ({galopVrai:F1} s)");
            banc.Verifier(galopLent < 0.2f && galopDesobeit < 0.2f, $"1b) pas d'animation de galop quand il ralentit ({galopLent:F2} s) ni quand il casse son allure ({galopDesobeit:F2} s)");

            // 2) Benjamin, 2026-10-30 : Obéissance seule acquise, il se laisse monter mais se dirige mal et râle parfois ; Obéissance ET Mener acquises, il est normal.
            // Le virage : le lacet parcouru en 25 s de trot avec D une demi-seconde sur deux.
            float Lacet() => cheval.transform.eulerAngles.y;
            // Chaque fois reposé au même endroit libre, et le cavalier remis en selle (après le galop, il n'y était plus : le cheval restait à 0 m/s).
            IEnumerator Remonter()
            {
                if (cheval.EnSelle) cheval.Descendre();
                yield return banc.Attendre(1.5f);
                Poser(centre + Vector3.right * 4f, Vector3.forward);
                ctrl.enabled = false;
                joueur.transform.position = cheval.transform.position + cheval.transform.right * 1.2f;
                ctrl.enabled = true;
                yield return null;
                cheval.Interagir(mains);
                yield return banc.Attendre(2f);
            }
            float trotA = 0f, trotB = 0f;
            Niveaux(100f, 0f, 0f);
            yield return Remonter();
            banc.Verifier(cheval.EnSelle, "2) remonté en selle");
            des0 = cheval.Desobeissances; rales0 = cheval.Rales;
            int res0 = cheval.Resistances;
            float tourne = 0f, avant = Lacet();
            yield return Trotter(40f, t => { tourne += Mathf.Abs(Mathf.DeltaAngle(avant, Lacet())); avant = Lacet(); if (cheval.Vitesse > 2f) trotA += Time.deltaTime; });
            int desA = cheval.Desobeissances - des0, ralesA = cheval.Rales - rales0, resA = cheval.Resistances - res0;
            float tourneA = tourne;
            Niveaux(100f, 0f, 100f);
            yield return Remonter();
            des0 = cheval.Desobeissances; rales0 = cheval.Rales; res0 = cheval.Resistances;
            tourne = 0f; avant = Lacet();
            yield return Trotter(40f, t => { tourne += Mathf.Abs(Mathf.DeltaAngle(avant, Lacet())); avant = Lacet(); if (cheval.Vitesse > 2f) trotB += Time.deltaTime; });
            int desB = cheval.Desobeissances - des0, ralesB = cheval.Rales - rales0, resB = cheval.Resistances - res0;
            banc.Note($"2) 40 s en tournant (D une demi-seconde sur deux : ~40 virages demandés) : Obéissance seule (Mener 0) : {resA} ordres refusés, {ralesA} râles, " +
                      $"{desA} allures cassées, {tourneA:F0}° tournés, {trotA:F0} s au trot ; Obéissance + Mener : {resB}, {ralesB}, {desB}, {tourne:F0}°, {trotB:F0} s au trot");
            banc.Verifier(trotA > 10f && trotB > 10f, $"2) il trotte vraiment ({trotA:F0} s, {trotB:F0} s)");
            banc.Verifier(resA >= 10 && ralesA >= 10, $"2) Obéissance seule : il refuse les ordres et râle à chaque fois ({resA} refus, {ralesA} râles)");
            banc.Verifier(tourneA < tourne * 0.8f, $"2) Obéissance seule : il se dirige mal ({tourneA:F0}° contre {tourne:F0}°)");
            banc.Verifier(resB == 0 && desB == 0 && ralesB == 0, $"2) Obéissance et Mener acquises : il est normal ({resB} refus, {desB} allures cassées, {ralesB} râles)");

            // 3) Le saut, vers le vertical (le plus haut des obstacles).
            var vertical = obstacles.OrderByDescending(o => o.GetComponentsInChildren<Collider>().Max(c => c.bounds.max.y)).FirstOrDefault();
            if (!vertical) { banc.Note("3) pas d'obstacle : saut non essayé"); yield break; }
            var barre = vertical.GetComponentsInChildren<Collider>().FirstOrDefault(c => vertical.EstBarre(c));
            Vector3 cBarre = barre.bounds.center;
            var tb = barre.transform;
            Vector3 s = tb.lossyScale;
            Vector3 axe = Vector3.ProjectOnPlane(s.x >= s.y && s.x >= s.z ? tb.right : s.y >= s.z ? tb.up : tb.forward, Vector3.up).normalized;
            Vector3 n = Vector3.Cross(Vector3.up, axe);
            banc.Note($"3) obstacle {vertical.name}, barre à {cBarre.y - cheval.transform.position.y:F2} m du sol");
            IEnumerator Essai(float niveauSaut, string nom)
            {
                Niveaux(100f, niveauSaut);
                yield return banc.AttendreJusqua(() => !vertical.Tombee, 8f, $"3) la barre est en place ({nom})");
                Poser(cBarre - n * 9f, n);
                yield return banc.Attendre(0.5f);
                int franchis = cheval.ObstaclesFranchis, tombees = cheval.BarresTombees;
                float sautAvant = edu.Niveau(CompetenceDeBase.Saut);
                banc.Touche(Key.W, true); yield return null; banc.Touche(Key.W, false); yield return null; banc.Touche(Key.W, true);
                bool saute = false;
                float vAppui = -1f, vMaxEssai = 0f, avantDebut = Vector3.Dot(cBarre - cheval.transform.position, n), avantFin = 0f;
                for (float t = 0f; t < 8f; t += Time.deltaTime)
                {
                    float avantBarre = Vector3.Dot(cBarre - cheval.transform.position, n);
                    avantFin = avantBarre;
                    vMaxEssai = Mathf.Max(vMaxEssai, cheval.Vitesse);
                    if (!saute && avantBarre < 2.6f) { banc.Touche(Key.Space, true); saute = true; vAppui = cheval.Vitesse; }
                    else if (saute) banc.Touche(Key.Space, false);
                    yield return null;
                    if (saute && avantBarre < -4f) break;
                }
                banc.Note($"3) {nom} : monté {cheval.EnSelle}, distance à la barre {avantDebut:F1} → {avantFin:F1} m, vitesse max {vMaxEssai:F1} m/s, " +
                          $"Espace {(saute ? $"à {vAppui:F1} m/s" : "jamais")}, désobéit {cheval.Desobeit}");
                banc.LacherLesTouches();
                yield return banc.Attendre(1f);
                banc.Note($"3) saut {nom} (niveau {niveauSaut:F0}) : hauteur {cheval.HauteurDernierSaut:F2} m, franchi {cheval.ObstaclesFranchis - franchis}, barre tombée {cheval.BarresTombees - tombees}, " +
                          $"niveau de saut {sautAvant:F0} → {edu.Niveau(CompetenceDeBase.Saut):F0}");
                banc.Mesurer($"3_hauteur_saut_{nom}_m", cheval.HauteurDernierSaut);
                resultats[nom] = (cheval.HauteurDernierSaut, cheval.ObstaclesFranchis - franchis, cheval.BarresTombees - tombees, edu.Niveau(CompetenceDeBase.Saut) - sautAvant);
            }
            // (2026-10-30 : sans le Saut acquis, il ne saute plus ; le saut se travaille en séance dans la carrière : scénario SeanceSautCarriere.)
            yield return Essai(100f, "acquis");
            var a = resultats["acquis"];
            banc.Verifier(a.franchis > 0 && a.tombees == 0, $"3) acquis, il franchit sans toucher ({a.franchis} franchi, {a.tombees} tombée)");
        }

        Vector3? repos;
        readonly System.Collections.Generic.Dictionary<string, (float hauteur, int franchis, int tombees, float gain)> resultats =
            new System.Collections.Generic.Dictionary<string, (float, int, int, float)>();
    }
}
#endif
