#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using UnityEngine;

namespace Ranch.Tests
{
    // Le débourrage d'un cheval sauvage au lasso (BeteSauvage, « Cheval au lasso »), avec le cheval du rond de BacASable (rendu sauvage s'il ne l'est pas),
    // pris au lasso par le scénario (BeteSauvage.Attraper ; les clics : BeteSauvage.Tirer). Tout en un passage :
    //  1) Le joueur reste immobile, clique doucement (2 par s) : les coups du cheval (tirer, charger, tourner), combien de charges le renversent, le tour
    //     (de combien il tourne autour du joueur, à quel rayon), la maîtrise.
    //  2) Le joueur fait un pas de côté (à la vitesse de la marche, 1,8 m/s, 0,1 s après) quand il s'élance (après le cabrage, le signe) : combien de charges il évite.
    //  3) Il clique vite (7 par s) : maîtrisé en combien de temps ; ensuite le cheval n'est plus sauvage, il est débourré, [E] le monte (ou demande la selle).
    public class DebourrageLasso : Scenario
    {
        public override string Description => "débourrage au lasso : le cheval tire, charge (renverse le joueur, évitable d'un pas de côté), tourne autour ; maîtrisé, il est débourré";
        public override float DureeMax => 120f;

        public override IEnumerator Jouer(Banc banc)
        {
            yield return banc.ChargerScene("Assets/Ranch/BacASable.unity");
            yield return banc.Attendre(0.5f);
            var cheval = Object.FindObjectsByType<Cheval>(FindObjectsSortMode.None).FirstOrDefault(c => RondDebourrage.Contenant(c.transform.position));
            var joueur = Object.FindAnyObjectByType<Joueur>();
            var mains = joueur ? joueur.GetComponent<Mains>() : null;
            var sauvage = cheval ? cheval.GetComponent<BeteSauvage>() : null;
            banc.Verifier(cheval && sauvage && mains, "un cheval dans le rond, avec BeteSauvage, et un joueur");
            if (!cheval || !sauvage || !mains) yield break;
            if (!sauvage.Sauvage)
            {
                var so = new UnityEditor.SerializedObject(sauvage);
                so.FindProperty("sauvage").boolValue = true;
                so.ApplyModifiedPropertiesWithoutUndo();
                yield return null;
            }
            var lasso = mains.Inventaire.NouveauLasso();
            banc.Verifier(lasso && mains.Inventaire.Prendre(lasso), "un lasso en main");
            if (!lasso) yield break;
            var rond = RondDebourrage.Contenant(cheval.transform.position);
            var ctrl = joueur.GetComponent<CharacterController>();

            // Le joueur au milieu du rond, le cheval à 5 m.
            IEnumerator Prendre()
            {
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
                banc.Verifier(sauvage.Attraper(mains, lasso), "pris au lasso");
            }

            yield return Prendre();
            banc.CameraSuit("dessus", joueur.transform, new Vector3(0f, 9f, -6f), 0f, 60f, true);

            // 1) Immobile, 2 clics par seconde, 20 s (ou jusqu'à ce qu'il se libère). Il ne fait QUE charger (le hasard n'en donnait parfois aucune).
            var champDebat = typeof(BeteSauvage).GetField("debatCheval", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var debat = (BeteSauvage.DebatCheval)champDebat.GetValue(sauvage);
            var poidsAvant = debat.poidsTirerChargerTourner;
            debat.poidsTirerChargerTourner = new Vector3(0.001f, 1f, 0f);
            var stat = new Stat();
            yield return Suivre(banc, sauvage, joueur, cheval, 20f, 2f, false, stat);
            debat.poidsTirerChargerTourner = poidsAvant;
            banc.Note($"1) coups : {stat.suite}");
            var animC = cheval.GetComponentInChildren<ChevalAnimation>();
            var animator = cheval.GetComponentsInChildren<Animator>().FirstOrDefault(a => a.runtimeAnimatorController);
            var clips = animator ? animator.runtimeAnimatorController.animationClips.Select(c => $"{c.name} {c.length:F2}s").Distinct() : new string[0];
            banc.Note($"1) clips du cheval : {string.Join(", ", clips)} ; durée du cabrage lue : {(animC ? animC.DureeCabrage : -1f):F2} s");
            banc.Mesurer("1_vitesse_pendant_cabrage_ms", stat.vitesseEnCabrage);
            banc.Note($"1) le plus vite pendant le cabrage : {stat.quandCabrage}");
            banc.Verifier(stat.imagesCabrage > 0 && stat.vitesseEnCabrage < 0.3f,
                $"1) il se cabre ({stat.imagesCabrage} images) sans courir en même temps ({stat.vitesseEnCabrage:F2} m/s au plus)");
            banc.Note($"1) première charge, le joueur dans le repère du cheval (x côté ; z devant), toutes les 0,1 s : {stat.trajet}");
            banc.Note($"1) pendant les charges : au plus près du joueur {stat.chargeDistMin:F2} m (centre à centre), vitesse max {stat.chargeVitesseMax:F1} m/s ; " +
                      $"rayon du corps du cheval {cheval.GetComponent<CharacterController>().radius:F2} m (centre {cheval.GetComponent<CharacterController>().center:F2}), du joueur {ctrl.radius:F2} m ; " +
                      $"au plus près, le joueur est à {stat.chargeLocal:F2} dans le repère du cheval (x côté, z devant)");
            banc.Note($"1) charges {stat.charges}, renversé {stat.renverse} fois ; tours {stat.tours} (au plus {stat.tourMax:F0}° autour du joueur, rayon moyen {stat.RayonMoyen:F1} m) ; " +
                      $"maîtrise {stat.maitriseDebut:F2} → {sauvage.Maitrise:F2}, libéré {stat.libere}");
            banc.Verifier(stat.charges > 0, $"1) il charge ({stat.charges})");
            banc.Verifier(stat.charges == 0 || stat.renverse > 0, $"1) immobile, une charge le renverse ({stat.renverse} sur {stat.charges})");

            banc.Mesurer("1_tour_rayon_moyen_m", stat.RayonMoyen);

            // 2) Un pas de côté à chaque signe de charge, 20 s.
            yield return banc.AttendreJusqua(() => !(joueur.GetComponent<ChuteJoueur>() is ChuteJoueur c && c && c.AuSol), 8f, "2) le joueur est debout");
            if (!sauvage.SeDebat) yield return Prendre();
            var stat2 = new Stat();
            yield return Suivre(banc, sauvage, joueur, cheval, 30f, 4f, true, stat2);
            banc.Note($"2) coups : {stat2.suite}");
            banc.Note($"2) charges {stat2.charges}, renversé {stat2.renverse} fois en faisant un pas de côté");
            int tours = stat.tours + stat2.tours;
            float tourMax = Mathf.Max(stat.tourMax, stat2.tourMax);
            banc.Note($"1-2) tours : {tours}, au plus {tourMax:F0}° d'affilée autour du joueur, rayon moyen {(stat.RayonMoyen + stat2.RayonMoyen) / ((stat.rayonN > 0 ? 1 : 0) + (stat2.rayonN > 0 ? 1 : 0) + 0.0001f):F1} m");
            float depasse = Mathf.Max(stat.depasseClotureMax, stat2.depasseClotureMax);
            banc.Mesurer("1-2_depasse_cloture_max_m", depasse);
            banc.Note($"1-2) au-delà de la clôture : {depasse * 100f:F0} cm au plus ({(stat.depasseClotureMax >= stat2.depasseClotureMax ? stat.depasseQuand : stat2.depasseQuand)})");
            banc.Verifier(depasse < 0.2f, $"1-2) ni la tête ni la croupe ne passent à travers la clôture ({depasse * 100f:F0} cm au plus au-delà des lisses)");
            int apresTirer = stat2.apresTirer, apresTirerCharge = stat2.apresTirerCharge;
            banc.Note($"2) en 30 s : {stat2.charges} charges ; après s'être éloigné (tirer), il charge {apresTirerCharge} fois sur {apresTirer}");
            banc.Mesurer("2_charges_en_30s", stat2.charges);
            banc.Verifier(tours > 0 && tourMax >= 180f, $"1-2) il tourne autour du joueur ({tours} tour(s), {tourMax:F0}° au plus d'affilée)");
            banc.Verifier(stat2.charges == 0 || stat2.renverse < stat2.charges, $"2) un pas de côté évite des charges ({stat2.charges - stat2.renverse} évitée(s) sur {stat2.charges})");

            // 3) Clics rapides : maîtrisé.
            // 2b) Le joueur marche vers lui (1,8 m/s) pendant qu'il tire pour s'éloigner : il doit cesser de fuir et charger.
            yield return banc.AttendreJusqua(() => !(joueur.GetComponent<ChuteJoueur>() is ChuteJoueur c && c && c.AuSol), 8f, "2b) le joueur est debout");
            if (sauvage.SeDebat) sauvage.EnleverLeLasso(mains);
            yield return banc.Attendre(0.3f);
            yield return Prendre();
            int approches = 0, attaques = 0;
            for (float t = 0f; t < 25f && sauvage.SeDebat; t += Time.deltaTime)
            {
                if (sauvage.CoupEnCours == "Tirer" && ctrl.enabled)
                {
                    Vector3 vers = cheval.transform.position - joueur.transform.position;
                    vers.y = 0f;
                    if (vers.magnitude > 1.5f) ctrl.Move(vers.normalized * 1.8f * Time.deltaTime);
                }
                string avantCoup = sauvage.CoupEnCours;
                if (t % 3f < Time.deltaTime) sauvage.Tirer();
                yield return null;
                if (avantCoup == "Tirer" && sauvage.CoupEnCours != "Tirer" && sauvage.CoupEnCours != "")
                {
                    approches++;
                    if (sauvage.CoupEnCours == "AvantCharge") attaques++;
                }
            }
            banc.Note($"2b) le joueur s'approche quand il s'éloigne : {attaques} charge(s) sur {approches} fins d'éloignement");
            banc.Verifier(approches > 0 && attaques * 2 >= approches, $"2b) approché, il attaque ({attaques} sur {approches})");

            yield return banc.AttendreJusqua(() => !(joueur.GetComponent<ChuteJoueur>() is ChuteJoueur c && c && c.AuSol), 8f, "3) le joueur est debout");
            // Une prise neuve (sinon la maîtrise de la partie 2 compterait).
            if (sauvage.SeDebat) sauvage.EnleverLeLasso(mains);
            yield return banc.Attendre(0.3f);
            yield return Prendre();
            var stat3 = new Stat();
            float debut = banc.Temps;
            yield return Suivre(banc, sauvage, joueur, cheval, 60f, 7f, true, stat3);
            float duree = banc.Temps - debut;
            banc.Mesurer("3_duree_maitrise_s", duree);
            banc.Note($"3) coups : {stat3.suite}");
            banc.Verifier(!cheval.Sauvage, $"3) maîtrisé en {duree:F1} s (7 clics par s ; renversé {stat3.renverse} fois)");
            banc.Verifier(cheval.EstDebourre, "3) il est débourré");
            string e = cheval.Decrire(mains, out bool peut) ?? "";
            banc.Note($"3) [E] : « {e} » ({(peut ? "possible" : "non")})");
            banc.Verifier(peut || e.Contains("selle"), "3) [E] le monte (ou demande une selle)");
        }

        class Stat
        {
            public int charges, tours, renverse;
            public float tourMax, rayonSomme, maitriseDebut = -1f;
            public int rayonN;
            public bool libere;
            public float chargeDistMin = float.MaxValue, chargeVitesseMax, vitesseEnCabrage;
            public int imagesCabrage, apresTirer, apresTirerCharge;
            // De combien (m) la tête ou la croupe passe au-delà de la clôture du rond (l'intérieur de ses lisses).
            public float depasseClotureMax;
            public string depasseQuand = "";
            public Vector3 chevalAvant, chargeLocal, joueurDepart, chevalDepart;
            public string suite = "", trajet = "", quandCabrage = "";
            public float RayonMoyen => rayonN > 0 ? rayonSomme / rayonN : 0f;
        }

        // Suit le débat « duree » secondes (ou jusqu'à ce qu'il soit maîtrisé ou libéré) en cliquant « clics » par seconde ; « esquiver » : un pas de côté au
        // signe de chaque charge.
        static IEnumerator Suivre(Banc banc, BeteSauvage sauvage, Joueur joueur, Cheval cheval, float duree, float clics, bool esquiver, Stat s)
        {
            var ctrl = joueur.GetComponent<CharacterController>();
            var rond = RondDebourrage.Contenant(cheval.transform.position) ?? RondDebourrage.Tous.OrderBy(r => Vector3.Distance(r.Centre, cheval.transform.position)).FirstOrDefault();
            string avant = "";
            float debut = banc.Temps, prochainClic = 0f, tourAngle = 0f, angleAvant = 0f, finEsquive = -1f, debutEsquive = -1f;
            int renversAvant = sauvage.Renversements;
            Vector3 sensEsquive = Vector3.zero;
            s.maitriseDebut = sauvage.Maitrise;
            while (banc.Temps - debut < duree && sauvage.SeDebat)
            {
                string coup = sauvage.CoupEnCours;
                Vector3 rel = cheval.transform.position - joueur.transform.position;
                rel.y = 0f;
                float angle = Mathf.Atan2(rel.x, rel.z) * Mathf.Rad2Deg;
                // La tête (poitrail + 1,15 m) et la croupe (−1,1 m) : au-delà de l'intérieur des lisses du rond (l'apothème du polygone, moins 15 cm) ?
                if (rond)
                {
                    float limite = rond.Rayon * Mathf.Cos(Mathf.PI / 12f) - 0.15f;
                    foreach (float bout in new[] { 1.15f, -1.1f })
                    {
                        Vector3 pt = cheval.transform.position + cheval.transform.forward * bout - rond.Centre;
                        pt.y = 0f;
                        float depasse = pt.magnitude - limite;
                        if (depasse > s.depasseClotureMax)
                        {
                            s.depasseClotureMax = depasse;
                            s.depasseQuand = $"{(bout > 0 ? "tête" : "croupe")}, coup {coup}, à {banc.Temps - debut:F1} s";
                        }
                    }
                }
                if (coup != avant)
                {
                    if (avant == "Tirer") { s.apresTirer++; if (coup == "AvantCharge") s.apresTirerCharge++; }
                    if (s.suite.Length < 700) s.suite += $"{coup}@{banc.Temps - debut:F1} ";
                    if (coup == "AvantCharge") s.charges++;
                    if (coup == "Tourner") { s.tours++; tourAngle = 0f; }
                    // Le pas de côté quand il s'élance (pendant le cabrage, il est encore tourné vers le joueur et le retrouverait).
                    if (coup == "Charger" && esquiver)
                    {
                        // Un pas de côté, perpendiculaire à la ligne cheval-joueur.
                        sensEsquive = Vector3.Cross(Vector3.up, rel.normalized) * (Random.value < 0.5f ? -1f : 1f);
                        debutEsquive = banc.Temps + 0.1f;
                        finEsquive = banc.Temps + 0.9f;
                    }
                    avant = coup;
                }
                if (coup == "Tourner")
                {
                    tourAngle += Mathf.Abs(Mathf.DeltaAngle(angleAvant, angle));
                    s.tourMax = Mathf.Max(s.tourMax, tourAngle);
                    s.rayonSomme += rel.magnitude;
                    s.rayonN++;
                }
                angleAvant = angle;
                // Pendant le cabrage (l'animation), il ne doit pas se déplacer.
                var anim = cheval.GetComponentInChildren<ChevalAnimation>();
                if (anim && anim.SeCabre)
                {
                    Vector3 pasCabre = cheval.transform.position - s.chevalAvant;
                    pasCabre.y = 0f;
                    float v = pasCabre.magnitude / Mathf.Max(Time.deltaTime, 1e-4f);
                    if (v > s.vitesseEnCabrage && s.imagesCabrage > 0)
                    {
                        s.vitesseEnCabrage = v;
                        var sol = joueur.GetComponent<ChuteJoueur>();
                        s.quandCabrage = $"à {banc.Temps - debut:F2} s, coup {coup}, distance au joueur {rel.magnitude:F1} m, joueur à terre {(sol && sol.AuSol)}, cabrage demandé {cheval.Cabrage:F1}";
                    }
                    s.imagesCabrage++;
                }
                if (coup == "Charger")
                {
                    // La trajectoire de la première charge : le joueur dans le repère du cheval, toutes les 0,1 s.
                    if (s.charges == 1 && s.trajet.Length < 700 && Mathf.Repeat(banc.Temps, 0.1f) < Time.deltaTime)
                    {
                        if (s.trajet.Length == 0) { s.joueurDepart = joueur.transform.position; s.chevalDepart = cheval.transform.position; }
                        Vector3 dj = joueur.transform.position - s.joueurDepart, dc = cheval.transform.position - s.chevalDepart;
                        Vector3 visee = s.joueurDepart - s.chevalDepart;
                        visee.y = 0f;
                        // Le cheval : avancé le long de la visée de départ, et écarté d'elle ; le joueur : déplacé depuis le départ.
                        Vector3 v = visee.normalized, cote = Vector3.Cross(Vector3.up, v);
                        s.trajet += $"[cheval {Vector3.Dot(dc, v):F1}|{Vector3.Dot(dc, cote):F1} joueur {Vector3.Dot(dj, v):F1}|{Vector3.Dot(dj, cote):F1}] ";
                    }
                    if (rel.magnitude < s.chargeDistMin) s.chargeLocal = cheval.transform.InverseTransformPoint(joueur.transform.position);
                    s.chargeDistMin = Mathf.Min(s.chargeDistMin, rel.magnitude);
                    Vector3 pas = cheval.transform.position - s.chevalAvant;
                    pas.y = 0f;
                    s.chargeVitesseMax = Mathf.Max(s.chargeVitesseMax, pas.magnitude / Mathf.Max(Time.deltaTime, 1e-4f));
                }
                s.chevalAvant = cheval.transform.position;
                // Un pas de côté à la vitesse de la marche (1,8 m/s), 0,1 s après qu'il s'élance (le temps de réagir).
                if (banc.Temps >= debutEsquive && banc.Temps < finEsquive && ctrl.enabled) ctrl.Move(sensEsquive * 1.8f * Time.deltaTime);
                if (banc.Temps >= prochainClic)
                {
                    sauvage.Tirer();
                    prochainClic = banc.Temps + 1f / clics;
                }
                yield return null;
            }
            s.renverse = sauvage.Renversements - renversAvant;
            s.libere = sauvage.Sauvage && !sauvage.SeDebat;
        }
    }
}
#endif
