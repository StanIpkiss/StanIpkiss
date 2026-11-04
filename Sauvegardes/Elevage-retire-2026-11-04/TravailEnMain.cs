#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using UnityEngine;

namespace Ranch.Tests
{
    // La compétence Mener (MenerEnMain) et sa séance (SeanceMener), dans le rond de BacASable : le cheval du rond rendu ordinaire, le licol posé, la longe
    // clipsée (sans son mini-jeu). Le joueur tourne en rond (3,5 m du centre, 1,4 m/s), sans s'arrêter.
    // A) Mener 0, joueur ATTENTIF (quand le cheval tire, il marche vers lui pour garder du mou) : 40 s : il tire sur la longe, ça se voit (il recule, tête
    //    haute) et l'écran vibre corde tendue, mais la longe reste en main. B) Mener 0, joueur QUI NE FAIT PAS ATTENTION (il continue son tour) : 30 s : la longe
    //    tombe au moins une fois, la corde rouge et l'écran qui vibre fort avant. C) Mener 100 : la séance préparée depuis la fiche, joueur attentif : 3 manches
    //    de 10 s réussies, séance bonne, plus aucune traction. D) Mener 0, séance, joueur qui ne fait pas attention : la longe tombe, la séance est ratée.
    public class TravailEnMain : Scenario
    {
        public override string Description => "mener à la longe : sans compétence il tire sur la longe, elle tombe si le joueur ne se rapproche pas ; la séance de 3 manches de 10 s dans le rond";
        public override float DureeMax => 420f;

        public override IEnumerator Jouer(Banc banc)
        {
            yield return banc.ChargerScene("Assets/Ranch/BacASable.unity");
            yield return banc.Attendre(0.5f);
            yield return LaFiche(banc);

            // Le rond, et le cheval le plus proche de lui (celui du rond s'il y en a un ; sinon un autre, amené dedans par Placer).
            var rond = RondDebourrage.Tous.FirstOrDefault();
            var cheval = rond ? Object.FindObjectsByType<Cheval>(FindObjectsSortMode.None).Where(c => !c.EnSelle)
                .OrderBy(c => Vector3.Distance(c.transform.position, rond.Centre)).FirstOrDefault() : null;
            var joueur = Object.FindAnyObjectByType<Joueur>();
            var mains = joueur ? joueur.GetComponent<Mains>() : null;
            banc.Verifier(rond && cheval && mains, $"un rond ({(rond ? rond.name : "aucun")}), un cheval ({(cheval ? cheval.name : "aucun")}), un joueur");
            if (!rond || !cheval || !mains) yield break;
            LicolCheval.RendreOrdinaire(cheval);
            var equipement = cheval.GetComponent<EquipementCheval>() ?? cheval.gameObject.AddComponent<EquipementCheval>();
            var piece = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Ranch/Prefabs/Chevaux/Equipements/Licol_Simple.prefab");
            if (piece) equipement.Equiper(piece);
            var anneau = equipement.Attache("Attache_Licol_G") ?? equipement.Attache("Attache_Licol_D");
            banc.Verifier(anneau, "le licol et son anneau");
            if (!anneau) yield break;

            var edu = cheval.Education;
            edu.Niveau(CompetenceDeBase.Mener);
            var so = new UnityEditor.SerializedObject(edu);
            void Mener(float niveau)
            {
                so.Update();
                var p = so.FindProperty("niveauxDeBase");
                if (p.arraySize < 3) p.arraySize = 3;
                p.GetArrayElementAtIndex(2).floatValue = niveau;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            var ctrl = joueur.GetComponent<CharacterController>();
            var corpsCheval = cheval.GetComponent<CharacterController>();
            const float Rayon = 3.5f;
            void Placer()
            {
                Vector3 c = rond.Centre;
                corpsCheval.enabled = false;
                cheval.transform.SetPositionAndRotation(new Vector3(c.x + Rayon, cheval.transform.position.y, c.z - 1.3f), Quaternion.LookRotation(Vector3.forward));
                corpsCheval.enabled = true;
                ctrl.enabled = false;
                joueur.transform.SetPositionAndRotation(new Vector3(c.x + Rayon, joueur.transform.position.y, c.z), Quaternion.LookRotation(Vector3.forward));
                ctrl.enabled = true;
            }
            Placer();
            yield return banc.Attendre(0.3f);
            var objet = new GameObject("Longe (essai)");
            objet.SetActive(false);
            var longe = objet.AddComponent<Longe>();
            banc.Verifier(mains.Inventaire.Prendre(longe), "la longe en main");
            yield return banc.Attendre(0.3f);
            longe.Attacher(cheval, anneau, mains);
            yield return banc.Attendre(0.5f);
            banc.Verifier(longe.Tenue && cheval.Longe == longe, "la longe clipsée, tenue");
            var mener = cheval.MenerEnMain;

            // Le joueur tourne en rond (sens inverse des aiguilles), sans s'arrêter. Attentif : quand le cheval tire, il marche vers lui (la corde redevient
            // molle). Si la longe lui tombe, il la reprend par la roue (compté).
            int reprises = 0, sansAvertissement = 0;
            float reculMin = 0f, leveeMax = 0f, tirageMax = 0f, secousseMax = 0f, dernierAvertissement = -10f;
            Color couleurMax = Color.clear;
            var rale = cheval.GetComponentInChildren<RaleCheval>();
            IEnumerator Tourner(float duree, bool attentif, System.Func<bool> fin = null)
            {
                for (float t = 0f; t < duree; t += Time.deltaTime)
                {
                    if (fin != null && fin()) yield break;
                    if (!longe.Tenue)
                    {
                        // Elle est tombée : il fallait un avertissement juste avant (la corde presque pleine, l'écran qui vibre fort).
                        if (Time.time - dernierAvertissement > 0.5f) sansAvertissement++;
                        yield return banc.Attendre(0.5f);
                        var reprendre = cheval.ActionsRoue(mains).FirstOrDefault(a => a.nom == "Reprendre la longe");
                        if (reprendre != null && reprendre.possible) { reprendre.agir(); reprises++; }
                        yield return banc.Attendre(0.5f);
                        continue;
                    }
                    Vector3 rayon = joueur.transform.position - rond.Centre;
                    rayon.y = 0f;
                    Vector3 tangente = Vector3.Cross(Vector3.up, rayon.normalized);
                    Vector3 sens = (tangente + rayon.normalized * (Rayon - rayon.magnitude) * 0.5f).normalized;
                    Vector3 versCheval = cheval.transform.position - joueur.transform.position;
                    versCheval.y = 0f;
                    // Attentif : il tire → le joueur se rapproche de lui (sans lui rentrer dedans).
                    if (attentif && mener.EnTraction && versCheval.sqrMagnitude > 1.2f) sens = versCheval.normalized;
                    joueur.transform.rotation = Quaternion.RotateTowards(joueur.transform.rotation, Quaternion.LookRotation(sens), 360f * Time.deltaTime);
                    if (!(attentif && mener.EnTraction && versCheval.sqrMagnitude <= 1.2f)) ctrl.Move(sens * 1.4f * Time.deltaTime);
                    yield return null;
                    // Ce qui se voit : il tire, il recule et lève la tête ; l'écran vibre (la corde ne change plus de couleur).
                    if (mener.EnTraction) { reculMin = Mathf.Min(reculMin, cheval.Vitesse); if (rale) leveeMax = Mathf.Max(leveeMax, rale.Levee); }
                    secousseMax = Mathf.Max(secousseMax, joueur.SecousseCamera.magnitude);
                    if (mener.Tirage > 0.8f && joueur.SecousseCamera.magnitude > 0.5f) dernierAvertissement = Time.time;
                    if (mener.Tirage > tirageMax)
                    {
                        tirageMax = mener.Tirage;
                        var l = longe.GetComponentsInChildren<LineRenderer>().FirstOrDefault(x => x.name == "Corde");
                        if (l && l.sharedMaterial) couleurMax = l.sharedMaterial.color;
                    }
                }
            }

            // A) Mener 0, attentif.
            Mener(0f);
            int t0 = mener.Tractions, a0 = mener.Arrachages, r0 = cheval.Rales;
            yield return Tourner(40f, true);
            int tractions = mener.Tractions - t0, arrA = mener.Arrachages - a0;
            banc.Note($"A) Mener 0, attentif, 40 s : il a tiré {tractions} fois, {cheval.Rales - r0} râles, longe tombée {arrA} fois ; recul {reculMin:F2} m/s, tête levée {leveeMax:F0}°, " +
                      $"corde tendue jusqu'à {tirageMax:P0}, écran secoué jusqu'à {secousseMax:F1}°");
            banc.Mesurer("A_tractions", tractions);
            banc.Mesurer("A_tombees", arrA);
            banc.Mesurer("A_recul_ms", reculMin);
            banc.Verifier(tractions >= 1, $"A) sans compétence, il tire sur la longe ({tractions} fois en 40 s)");
            banc.Verifier(arrA == 0, $"A) le joueur qui se rapproche garde la longe en main ({arrA} tombée)");
            banc.Verifier(reculMin < -0.1f && leveeMax > 10f, $"A) il tire, ça se voit : il recule ({reculMin:F2} m/s) et lève la tête ({leveeMax:F0}°)");

            // B) Mener 0, il ne fait pas attention.
            a0 = mener.Arrachages; reprises = 0; tirageMax = 0f; secousseMax = 0f;
            yield return Tourner(30f, false);
            int arrB = mener.Arrachages - a0;
            banc.Note($"B) Mener 0, sans faire attention, 30 s : longe tombée {arrB} fois (reprise {reprises} fois par la roue) ; corde tendue jusqu'à {tirageMax:P0}, " +
                      $"couleur {couleurMax}, écran secoué jusqu'à {secousseMax:F1}°");
            banc.Mesurer("B_tombees", arrB);
            banc.Mesurer("B_secousse_max_deg", secousseMax);
            banc.Verifier(arrB >= 1, $"B) qui ne se rapproche pas perd la longe ({arrB})");
            banc.Verifier(arrB == 0 || secousseMax > 1.5f, $"B) avant qu'elle tombe, l'écran vibre fort ({secousseMax:F1}°)");
            banc.Verifier(couleurMax.a == 0f || (Mathf.Abs(couleurMax.r - couleurMax.g) < 0.3f), $"B) la corde ne rougit plus (couleur {couleurMax})");
            yield return banc.Attendre(0.2f);
            banc.Verifier(joueur.SecousseCamera == Vector2.zero || longe.Tenue, "B) la longe tombée, l'écran ne vibre plus");
            if (!longe.Tenue) { cheval.ActionsRoue(mains).FirstOrDefault(a => a.nom == "Reprendre la longe")?.agir(); yield return banc.Attendre(0.5f); }

            // E) La fréquence voulue par Benjamin : 50 % → 2 tractions et 2 râles en 35 s ; 60 % → 2 et 2 en 45 s (joueur attentif).
            foreach (var (niveau, duree) in new[] { (50f, 35f), (60f, 45f) })
            {
                Mener(niveau);
                yield return banc.Attendre(0.2f);
                int tr0 = mener.Tractions, ra0 = mener.Rales;
                yield return Tourner(duree, true);
                int tr = mener.Tractions - tr0, ra = mener.Rales - ra0;
                banc.Note($"E) Mener {niveau:F0} %, {duree:F0} s : tiré {tr} fois, râlé {ra} fois (voulu : 2 et 2 ; {mener.ParMinute(niveau):F2} par minute, " +
                          $"un toutes les {60f / mener.ParMinute(niveau):F1} s)");
                banc.Mesurer($"E_{niveau:F0}_tractions", tr);
                banc.Mesurer($"E_{niveau:F0}_rales", ra);
                banc.Verifier(Mathf.Abs(duree * mener.ParMinute(niveau) / 60f - 2f) < 0.1f, $"E) {niveau:F0} % : la règle donne 2 fois en {duree:F0} s ({duree * mener.ParMinute(niveau) / 60f:F2})");
                banc.Verifier(tr >= 1 && tr <= 3 && ra >= 1 && ra <= 3, $"E) {niveau:F0} % : environ 2 tractions et 2 râles en {duree:F0} s ({tr} et {ra})");
            }

            // C) Mener 100 : la séance, attentif.
            Mener(100f);
            yield return banc.Attendre(1f);
            // Elle se prépare depuis la fiche du cheval (clic sur Mener : SeanceMener.Preparer), plus par la roue ; menée dans le rond, elle démarre seule.
            banc.Verifier(!cheval.ActionsRoue(mains).Any(a => a.nom.Contains("Travail en main")), "C) la roue ne propose plus le travail en main (c'est la fiche)");
            var seance = SeanceMener.Preparer(cheval, mains);
            banc.Verifier(seance && seance.EnAttente, "C) préparée depuis la fiche : en attente");
            yield return banc.Attendre(0.3f);
            banc.Verifier(seance && !seance.EnAttente, "C) le cheval mené dans le rond : la séance démarre seule");
            if (!seance || seance.EnAttente) yield break;
            t0 = mener.Tractions;
            float niveauAvant = edu.Niveau(CompetenceDeBase.Mener), debutC = Time.time;
            yield return Tourner(90f, true, () => seance.Terminee);
            banc.Note($"C) Mener 100 : séance {(seance.Terminee ? (seance.Bonne ? "bonne" : "ratée") : "pas finie")} en {Time.time - debutC:F0} s, manches {string.Join(" ", seance.Resultats.Select(x => x ? "✓" : "✗"))} " +
                      $"(manche {seance.Manche}, {seance.Progression:P0}, faute {seance.DerniereFaute}), gain {seance.Gain:F0} ; tiré {mener.Tractions - t0} fois");
            banc.Verifier(seance.Terminee && seance.Bonne && seance.Resultats.All(x => x), "C) acquise : 3 manches de 10 s réussies, séance bonne");
            banc.Verifier(mener.Tractions == t0, "C) acquise : il ne tire plus");
            banc.Verifier(edu.Niveau(CompetenceDeBase.Mener) >= Mathf.Min(100f, niveauAvant + 1f), $"C) Mener monte ({niveauAvant:F0} → {edu.Niveau(CompetenceDeBase.Mener):F0})");
            yield return banc.Attendre(3f);

            // D) Mener 0, séance, sans faire attention.
            Mener(0f);
            Placer();
            yield return banc.Attendre(1f);
            if (!longe.Tenue) { cheval.ActionsRoue(mains).FirstOrDefault(a => a.nom == "Reprendre la longe")?.agir(); yield return banc.Attendre(0.5f); }
            seance = SeanceMener.Lancer(cheval, mains);
            banc.Verifier(seance, "D) la séance est relancée");
            if (!seance) yield break;
            // Le joueur reste dans le rond et reprend la longe (Tourner le fait par la roue) : le mini-jeu recommence à la première manche.
            yield return Tourner(90f, false, () => seance.Terminee || seance.Relances >= 1);
            banc.Note($"D) Mener 0, sans attention : faute {seance.DerniereFaute}, recommencé {seance.Relances} fois, manche {seance.Manche}, terminée {seance.Terminee}, " +
                      $"gagné {seance.GainTotal:F0}, Mener {edu.Niveau(CompetenceDeBase.Mener):F0}");
            banc.Verifier(seance.DerniereFaute == SeanceMener.Faute.LongeTombee, $"D) la longe tombée, la manche est ratée ({seance.DerniereFaute})");
            banc.Verifier(!seance.Terminee && seance.Relances >= 1 && seance.Manche == 0 && !seance.EnRelance,
                $"D) resté dans le rond, longe reprise : le mini-jeu recommence à la première manche (recommencé {seance.Relances}, manche {seance.Manche})");
            // Sorti du rond (la longe lâchée d'abord : tenue, la corde le ramenait près du cheval, à travers la clôture) : c'est fini.
            longe.Arracher();
            ctrl.enabled = false;
            joueur.transform.position = rond.Centre + Vector3.right * (rond.Rayon + 3f) + Vector3.up * (joueur.transform.position.y - rond.Centre.y);
            ctrl.enabled = true;
            yield return banc.Attendre(0.5f);
            banc.Verifier(seance.Terminee, "D) le joueur sorti du rond : le mini-jeu est fini");
            if (!seance.Terminee) seance.Abandonner();
            banc.Mesurer("chutes_sans_avertissement", sansAvertissement);
            banc.Verifier(sansAvertissement == 0, $"la longe n'est jamais tombée sans avertissement juste avant ({sansAvertissement} fois)");

            if (longe.Tenue) longe.Detacher();
            mains.Inventaire.Retirer(longe);
            Object.Destroy(objet);
            equipement.Retirer("Licol_Simple");
        }

        // 0) La fiche d'un box qui a un cheval : elle s'ouvre, ses deux sections (ÉLEVAGE : Mener, Obéissance, Saut ; ÉDUCATION) tiennent sur la planche, une
        // image de la vue ; le clic sur Mener prépare la séance (en attente) et raccroche la fiche.
        IEnumerator LaFiche(Banc banc)
        {
            var mains = Object.FindAnyObjectByType<Mains>();
            FicheCheval fiche = null;
            BoxCheval box = null;
            foreach (var f in Object.FindObjectsByType<FicheCheval>(FindObjectsSortMode.None))
            {
                var b = f.GetComponentInParent<BoxCheval>();
                if (b && Cheval.Tous.Any(c => !c.Sauvage && !c.EnSelle && b.Contient(c.transform.position))) { fiche = f; box = b; break; }
            }
            if (!fiche || !mains) { banc.Note("0) pas de box avec un cheval et sa fiche : fiche non essayée"); yield break; }
            var joueur = mains.Joueur;
            var ctrl = joueur.GetComponent<CharacterController>();
            Vector3 dehors = fiche.transform.position - box.transform.position;
            dehors.y = 0f;
            Vector3 place = fiche.transform.position + dehors.normalized * 1.3f;
            place.y = joueur.transform.position.y;
            ctrl.enabled = false;
            joueur.transform.SetPositionAndRotation(place, Quaternion.LookRotation(-dehors.normalized));
            ctrl.enabled = true;
            yield return banc.Attendre(0.3f);
            fiche.Interagir(mains);
            yield return banc.Attendre(1.2f);
            var planche = Object.FindAnyObjectByType<PlancheCheval>();
            banc.Verifier(planche && planche.EstOuverte, "0) la fiche du cheval est ouverte");
            if (!planche || !planche.EstOuverte) yield break;
            var racine = typeof(PlancheCheval).GetField("racine", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(planche) as RectTransform;
            // Tout tient sur la planche : chaque élément dans le cadre de la racine (repère de la racine, à 1 unité près).
            Rect cadre = racine.rect;
            var dehorsCadre = racine.GetComponentsInChildren<RectTransform>().Where(rt => rt != racine).Where(rt =>
            {
                var coins = new Vector3[4];
                rt.GetWorldCorners(coins);
                return coins.Any(c => { Vector3 l = racine.InverseTransformPoint(c); return l.y < cadre.yMin - 1f || l.y > cadre.yMax + 1f; });
            }).Select(rt => rt.name).Distinct().ToArray();
            banc.Verifier(dehorsCadre.Length == 0, $"0) tout tient sur la planche ({(dehorsCadre.Length == 0 ? "rien ne dépasse" : string.Join(", ", dehorsCadre))})");
            var textes = racine.GetComponentsInChildren<TMPro.TMP_Text>().Select(t => t.text).ToArray();
            banc.Verifier(textes.Contains("ÉLEVAGE") && textes.Contains("ÉDUCATION") && textes.Contains("Mener") && textes.Contains("Obéissance") && textes.Contains("Saut"),
                "0) les sections ÉLEVAGE (Mener, Obéissance, Saut) et ÉDUCATION sont écrites");
            // La vue du joueur, telle qu'à l'écran (comme LongeCheval).
            yield return new WaitForEndOfFrame();
            var ecran = ScreenCapture.CaptureScreenshotAsTexture();
            var dossier = typeof(Banc).GetField("dossier", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.GetValue(banc) as string;
            if (!string.IsNullOrEmpty(dossier)) System.IO.File.WriteAllBytes(System.IO.Path.Combine(dossier, "fiche.jpg"), ecran.EncodeToJPG(70));
            Object.Destroy(ecran);
            typeof(PlancheCheval).GetMethod("ChoisirSeance", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(planche, new object[] { CompetenceDeBase.Mener });
            yield return banc.Attendre(0.8f);
            var s = SeanceMener.Courante;
            banc.Verifier(s && s.EnAttente && !planche.EstOuverte, $"0) clic sur Mener : séance préparée (en attente : {(s ? s.EnAttente.ToString() : "aucune")}), fiche raccrochée");
            if (s) s.Abandonner();
            yield return banc.Attendre(1f);
        }
    }
}
#endif
