#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace Ranch.Tests
{
    // La séance d'Obéissance « accepter la selle » (SeanceSelle, MiniJeuSelle ; 2e version, Benjamin, 2026-10-30), dans le rond de BacASable : cheval amené au
    // milieu, licol, longe tenue. Une manche : seller (couverture, selle, sangle accrochée ; il bouge), le faire marcher dans le rond, puis il se débat EN
    // BOUGEANT dans le rond : cliquer vite pour le maîtriser (jauge au milieu de l'écran). Les gestes passent par le mini-jeu (Saisir, Tenir, Lacher) et la
    // séance (Cliquer). Clarté : chaque pièce et sa place dans l'image ; deux vues. A) Obéissance 30, joueur qui clique vite (8 clics/s) : 3 manches, 30 → 70 %,
    // il bouge en se débattant, la jauge est là. B) Obéissance 0, sans cliquer : manche ratée (NonMaitrise), à refaire, objectif en rouge avec la raison.
    public class AccepterLaSelle : Scenario
    {
        public override string Description => "Obéissance : seller (il bouge), le faire marcher, il se débat : cliquer vite pour le maîtriser ; sinon il faut refaire";
        public override float DureeMax => 240f;

        public override IEnumerator Jouer(Banc banc)
        {
            yield return banc.ChargerScene("Assets/Ranch/BacASable.unity");
            yield return banc.Attendre(0.5f);
            var rond = RondDebourrage.Tous.FirstOrDefault();
            var cheval = rond ? Object.FindObjectsByType<Cheval>(FindObjectsSortMode.None).Where(c => !c.EnSelle)
                .OrderBy(c => Vector3.Distance(c.transform.position, rond.Centre)).FirstOrDefault() : null;
            var joueur = Object.FindAnyObjectByType<Joueur>();
            var mains = joueur ? joueur.GetComponent<Mains>() : null;
            if (!rond || !cheval || !mains) { banc.Verifier(false, "un rond, un cheval, un joueur"); yield break; }
            LicolCheval.RendreOrdinaire(cheval);
            if (cheval.EstSelle) cheval.EnleverSelle();
            var equipement = cheval.GetComponent<EquipementCheval>() ?? cheval.gameObject.AddComponent<EquipementCheval>();
            var piece = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Ranch/Prefabs/Chevaux/Equipements/Licol_Simple.prefab");
            if (piece) equipement.Equiper(piece);
            var anneau = equipement.Attache("Attache_Licol_G") ?? equipement.Attache("Attache_Licol_D");
            if (!anneau) { banc.Verifier(false, "le licol et son anneau"); yield break; }
            var edu = cheval.Education;
            edu.PoserNiveau(CompetenceDeBase.Mener, 100f);   // il ne tire pas sur la longe : on mesure la selle

            var ctrl = joueur.GetComponent<CharacterController>();
            var corps = cheval.GetComponent<CharacterController>();
            Vector3 c0 = rond.Centre;
            void Placer()
            {
                corps.enabled = false;
                cheval.transform.SetPositionAndRotation(new Vector3(c0.x, cheval.transform.position.y, c0.z - 1.3f), Quaternion.LookRotation(Vector3.forward));
                corps.enabled = true;
                ctrl.enabled = false;
                joueur.transform.SetPositionAndRotation(cheval.transform.position + cheval.transform.right * 1.3f + Vector3.up * (joueur.transform.position.y - cheval.transform.position.y),
                    Quaternion.LookRotation(-cheval.transform.right));
                ctrl.enabled = true;
            }
            Placer();
            var objet = new GameObject("Longe (essai)");
            objet.SetActive(false);
            var longe = objet.AddComponent<Longe>();
            mains.Inventaire.Prendre(longe);
            yield return banc.Attendre(0.3f);
            longe.Attacher(cheval, anneau, mains);
            yield return banc.Attendre(0.3f);

            // Les fréquences de la scène (la première version) : celles du script le temps de l'essai, remises ensuite.
            var reglages = rond.AccepterLaSelle;
            var neufs = new SeanceSelle.Reglages();
            var avant = (reglages.agitationsParMinuteA0, reglages.agitationsParMinuteA30);
            (reglages.agitationsParMinuteA0, reglages.agitationsParMinuteA30) = (neufs.agitationsParMinuteA0, neufs.agitationsParMinuteA30);

            // Une manche jouée : seller (pièce suivante, une pièce tombée d'un coup de dos se repose), le faire
            // marcher (en rond autour du centre), puis cliquer à `clicsParSeconde` quand il se débat. Rend vrai si la manche est réussie.
            bool clarteVue = false;
            int decalages = 0, coups = 0, clics = 0, sellages = 0;
            float debatParcouru = 0f;
            bool jaugeVue = false;
            IEnumerator Manche(SeanceSelle s, float clicsParSeconde, System.Action<bool> fini)
            {
                MiniJeuSelle jeu = null;
                int manche = s.Manche;
                // Sellé une fois par séance : à partir de la 2e manche (ou après un raté), pas de mini-jeu, il commence à la marche.
                for (float t = 0f; t < 5f && (jeu == null || !jeu.EnCoursDeJeu) && s.EtapeDeLaManche == SeanceSelle.Etape.Seller; t += Time.deltaTime) { jeu = s.MiniJeu; yield return null; }
                bool seller = jeu && jeu.EnCoursDeJeu;
                if (seller) sellages++;
                if (!seller && s.EtapeDeLaManche == SeanceSelle.Etape.Seller) { fini(false); yield break; }
                if (seller) yield return banc.Attendre(0.8f);
                var vue = mains.CameraJoueur.GetComponent<Camera>();
                int d0 = seller ? jeu.Decalages : 0, k0 = seller ? jeu.CoupsDeDos : 0;
                float limite = Time.time + 60f;
                while (seller && jeu.EnCoursDeJeu && Time.time < limite)
                {
                    int i = !jeu.Branche(0) ? 0 : !jeu.Branche(1) ? 1 : !jeu.Branche(2) ? 2 : -1;
                    if (i < 0) { yield return null; continue; }
                    if (!clarteVue)
                    {
                        Vector3 b = vue.WorldToViewportPoint(jeu.Bout(i)), a = vue.WorldToViewportPoint(jeu.Anneau(i));
                        banc.Verifier(Dedans(b) && Dedans(a), $"clarté : pièce {i} ({b.x:F2} ; {b.y:F2}) et sa place ({a.x:F2} ; {a.y:F2}) dans l'image");
                    }
                    jeu.Saisir(i);
                    Vector3 depart = jeu.Bout(i);
                    for (float avance = 0f; avance < 1f && jeu.EnCoursDeJeu; avance += Time.deltaTime / 0.6f)
                    {
                        jeu.Tenir(Vector3.Lerp(depart, jeu.Anneau(i), avance));
                        yield return null;
                    }
                    if (!jeu.EnCoursDeJeu) break;
                    jeu.Tenir(jeu.Anneau(i));
                    jeu.Lacher();
                    yield return null;
                    if (!clarteVue && i == 2) { yield return banc.Attendre(0.3f); yield return new WaitForEndOfFrame(); Capturer(banc, "sangle_bouclee.jpg"); }
                }
                if (seller) { clarteVue = true; decalages += jeu.Decalages - d0; coups += jeu.CoupsDeDos - k0; }
                // Le faire marcher (en rond), puis cliquer quand il se débat.
                float prochainClic = 0f, fin = Time.time + 30f;
                bool vueDebat = false;
                Vector3 departDebat = cheval.transform.position;
                while (s.Manche == manche && !s.Terminee && !s.EnRelance && Time.time < fin)
                {
                    if (s.EtapeDeLaManche == SeanceSelle.Etape.Marcher)
                    {
                        Vector3 rayon = joueur.transform.position - c0;
                        rayon.y = 0f;
                        Vector3 sens = (Vector3.Cross(Vector3.up, rayon.normalized) + rayon.normalized * (2.5f - rayon.magnitude) * 0.5f).normalized;
                        joueur.transform.rotation = Quaternion.LookRotation(sens);
                        ctrl.Move(sens * 1.4f * Time.deltaTime);
                    }
                    else if (s.EtapeDeLaManche == SeanceSelle.Etape.Debat)
                    {
                        if (!vueDebat) { vueDebat = true; departDebat = cheval.transform.position; yield return banc.Attendre(0.6f); yield return new WaitForEndOfFrame(); Capturer(banc, "debat.jpg"); }
                        jaugeVue |= s.JaugeVisible;
                        debatParcouru = Mathf.Max(debatParcouru, Vector3.ProjectOnPlane(cheval.transform.position - departDebat, Vector3.up).magnitude);
                        if (clicsParSeconde > 0f && Time.time >= prochainClic) { s.Cliquer(); clics++; prochainClic = Time.time + 1f / clicsParSeconde; }
                    }
                    yield return null;
                }
                fini(s.Manche > manche && s.Resultats[manche]);
            }

            // A) Obéissance 30, il clique vite.
            edu.PoserNiveau(CompetenceDeBase.Obeissance, 30f);
            var seance = SeanceSelle.Lancer(cheval, mains);
            banc.Verifier(seance, "A) la séance démarre (cheval mené au milieu du rond)");
            if (!seance) yield break;
            for (int m = 0; m < 3 && !seance.Terminee; m++)
            {
                bool ok = false;
                yield return Manche(seance, 8f, x => ok = x);
                banc.Note($"A) manche {m + 1} : {(ok ? "réussie" : "ratée")} (faute {seance.DerniereFaute})");
                if (!ok) break;
                for (float t = 0f; t < 4f && !seance.Terminee && !(seance.MiniJeu && seance.MiniJeu.EnCoursDeJeu); t += Time.deltaTime) yield return null;
            }
            for (float t = 0f; t < 2f && !seance.Terminee; t += Time.deltaTime) yield return null;
            float apres = edu.Niveau(CompetenceDeBase.Obeissance);
            banc.Note($"A) séance {(seance.Terminee ? (seance.Bonne ? "réussie" : "ratée") : "pas finie")}, Obéissance 30 → {apres:F0} % ; {decalages} pas de côté, {coups} coups de dos, " +
                      $"{clics} clics ; en se débattant, il s'est éloigné jusqu'à {debatParcouru:F1} m de son départ");
            banc.Verifier(seance.Bonne && seance.SansErreur && Mathf.Abs(apres - 70f) < 0.01f, $"A) en cliquant vite : 3 manches réussies, Obéissance 30 → 70 ({apres:F0})");
            banc.Verifier(sellages == 1, $"A) sellé une seule fois pour les 3 manches ({sellages} fois)");
            banc.Verifier(decalages + coups >= 1, $"A) il bouge pendant qu'on le selle ({decalages} pas de côté, {coups} coups de dos)");
            banc.Verifier(debatParcouru > 1.5f && jaugeVue, $"A) en se débattant il bouge dans le rond ({debatParcouru:F1} m), la jauge de maîtrise est à l'écran ({jaugeVue})");
            if (!seance.Terminee) seance.Abandonner();
            yield return banc.Attendre(3f);

            // B) Obéissance 0, il ne clique pas quand il se débat : la manche est ratée, le mini-jeu recommence (on reste dans le rond).
            edu.PoserNiveau(CompetenceDeBase.Obeissance, 0f);
            edu.AnnulerAttente(CompetenceDeBase.Obeissance);
            Placer();
            yield return banc.Attendre(0.3f);
            var s2 = SeanceSelle.Lancer(cheval, mains);
            banc.Verifier(s2, "B) la séance redémarre");
            if (!s2) yield break;
            bool okB = true;
            yield return Manche(s2, 0f, x => okB = x);
            yield return banc.Attendre(0.3f);
            banc.Note($"B) sans cliquer : manche {(okB ? "réussie" : "ratée")}, faute {s2.DerniereFaute}, à recommencer {s2.EnRelance}, maîtrise {s2.Maitrise:F2}");
            banc.Verifier(!okB && s2.DerniereFaute == SeanceElevage.Faute.NonMaitrise && s2.EnRelance && !s2.Terminee,
                $"B) sans cliquer, il n'est pas maîtrisé : manche ratée ({s2.DerniereFaute}), il faut refaire");
            banc.Verifier(joueur.SecousseCamera == Vector2.zero && !cheval.MenerEnMain.EnDebat && cheval.Ruade == 0f && !s2.JaugeVisible, "B) après le débat, le cheval et l'écran se calment, la jauge s'en va");
            s2.Abandonner();

            (reglages.agitationsParMinuteA0, reglages.agitationsParMinuteA30) = avant;
            if (longe.Tenue) longe.Detacher();
            mains.Inventaire.Retirer(longe);
            Object.Destroy(objet);
            equipement.Retirer("Licol_Simple");
        }

        static bool Dedans(Vector3 v) => v.z > 0f && v.x > 0.02f && v.x < 0.98f && v.y > 0.02f && v.y < 0.98f;

        static void Capturer(Banc banc, string nom)
        {
            var ecran = ScreenCapture.CaptureScreenshotAsTexture();
            var dossier = typeof(Banc).GetField("dossier", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(banc) as string;
            if (!string.IsNullOrEmpty(dossier)) File.WriteAllBytes(Path.Combine(dossier, nom), ecran.EncodeToJPG(60));
            Object.Destroy(ecran);
        }
    }
}
#endif
