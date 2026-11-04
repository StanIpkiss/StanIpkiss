#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using UnityEngine;

namespace Ranch.Tests
{
    // Seulement ce qui change le 2026-10-30 (le reste du mini-jeu Mener : TravailEnMain) : 1) la règle des paliers (sans erreur : 0 → 30 → 70 → 100, jamais
    // moins que le gain ordinaire ; avec erreurs : le gain ordinaire). 2) Une vraie séance sans erreur (manches raccourcies à 2 s le temps de l'essai), Mener à
    // 30 : il passe à 70, puis le temps d'attente empêche d'en préparer une autre. 3) La fiche d'un box : la ligne Mener montre le temps qui reste (m:ss).
    public class MenerPaliers : Scenario
    {
        public override string Description => "Mener : séance sans erreur → palier suivant (0/30/70/100), puis un temps d'attente affiché sur la fiche";
        public override float DureeMax => 90f;

        public override IEnumerator Jouer(Banc banc)
        {
            yield return banc.ChargerScene("Assets/Ranch/BacASable.unity");
            yield return banc.Attendre(0.5f);

            // 1) La règle.
            float[] p = { 30f, 70f, 100f };
            var cas = new (float niveau, float voulu)[] { (0f, 30f), (30f, 70f), (70f, 100f), (45f, 70f), (95f, 100f) };
            foreach (var c in cas)
            {
                float obtenu = SeanceMener.NiveauApres(c.niveau, p);
                banc.Verifier(Mathf.Abs(obtenu - c.voulu) < 0.01f, $"1) séance réussie à {c.niveau:F0} % → {obtenu:F0} % (voulu {c.voulu:F0})");
            }

            // 2) Une vraie séance sans erreur, Mener à 30.
            var rond = RondDebourrage.Tous.FirstOrDefault();
            var cheval = rond ? Object.FindObjectsByType<Cheval>(FindObjectsSortMode.None).Where(c => !c.EnSelle)
                .OrderBy(c => Vector3.Distance(c.transform.position, rond.Centre)).FirstOrDefault() : null;
            var joueur = Object.FindAnyObjectByType<Joueur>();
            var mains = joueur ? joueur.GetComponent<Mains>() : null;
            banc.Verifier(rond && cheval && mains, "un rond, un cheval, un joueur");
            if (!rond || !cheval || !mains) yield break;
            LicolCheval.RendreOrdinaire(cheval);
            var equipement = cheval.GetComponent<EquipementCheval>() ?? cheval.gameObject.AddComponent<EquipementCheval>();
            var piece = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Ranch/Prefabs/Chevaux/Equipements/Licol_Simple.prefab");
            if (piece) equipement.Equiper(piece);
            var anneau = equipement.Attache("Attache_Licol_G") ?? equipement.Attache("Attache_Licol_D");
            if (!anneau) { banc.Verifier(false, "le licol et son anneau"); yield break; }
            var edu = cheval.Education;
            edu.Niveau(CompetenceDeBase.Mener);
            var so = new UnityEditor.SerializedObject(edu);
            so.FindProperty("niveauxDeBase").GetArrayElementAtIndex(2).floatValue = 30f;
            so.ApplyModifiedPropertiesWithoutUndo();

            var ctrl = joueur.GetComponent<CharacterController>();
            var corps = cheval.GetComponent<CharacterController>();
            const float Rayon = 3.5f;
            Vector3 c0 = rond.Centre;
            corps.enabled = false;
            cheval.transform.SetPositionAndRotation(new Vector3(c0.x + 1f, cheval.transform.position.y, c0.z - 1.3f), Quaternion.LookRotation(Vector3.forward));
            corps.enabled = true;
            ctrl.enabled = false;
            joueur.transform.SetPositionAndRotation(new Vector3(c0.x + 1f, joueur.transform.position.y, c0.z), Quaternion.LookRotation(Vector3.forward));
            ctrl.enabled = true;
            var objet = new GameObject("Longe (essai)");
            objet.SetActive(false);
            var longe = objet.AddComponent<Longe>();
            mains.Inventaire.Prendre(longe);
            yield return banc.Attendre(0.3f);
            longe.Attacher(cheval, anneau, mains);

            // Les manches raccourcies (2 s, pause 0,5 s) le temps de l'essai, remises ensuite.
            var r = rond.TravailEnMain;
            float dureeAvant = r.dureeManche, pauseAvant = r.pause;
            r.dureeManche = 2f;
            r.pause = 0.5f;
            var seance = SeanceMener.Preparer(cheval, mains);
            yield return banc.Attendre(0.3f);
            banc.Verifier(seance && !seance.EnAttente, "2) la séance démarre dans le rond");
            var mener = cheval.MenerEnMain;
            for (float t = 0f; t < 30f && seance && !seance.Terminee; t += Time.deltaTime)
            {
                // Joueur attentif : il tourne, et se rapproche du cheval quand il tire.
                Vector3 rayon = joueur.transform.position - c0;
                rayon.y = 0f;
                Vector3 sens = (Vector3.Cross(Vector3.up, rayon.normalized) + rayon.normalized * (Rayon - rayon.magnitude) * 0.5f).normalized;
                Vector3 versCheval = cheval.transform.position - joueur.transform.position;
                versCheval.y = 0f;
                if (mener.EnTraction) sens = versCheval.sqrMagnitude > 1.2f ? versCheval.normalized : Vector3.zero;
                if (sens != Vector3.zero) { joueur.transform.rotation = Quaternion.LookRotation(sens); ctrl.Move(sens * 1.4f * Time.deltaTime); }
                yield return null;
            }
            r.dureeManche = dureeAvant;
            r.pause = pauseAvant;
            float apres = edu.Niveau(CompetenceDeBase.Mener), attente = edu.AttenteRestante(CompetenceDeBase.Mener);
            banc.Note($"2) séance {(seance.Terminee ? (seance.Bonne ? "réussie" : "ratée") : "pas finie")}, sans erreur {seance.SansErreur}, Mener 30 → {apres:F0} %, attente {attente:F2} min");
            banc.Verifier(seance.Bonne && seance.SansErreur && Mathf.Abs(apres - 70f) < 0.01f, $"2) sans erreur : Mener 30 → 70 ({apres:F0})");
            banc.Verifier(attente > 4.5f, $"2) puis un temps d'attente ({attente:F2} min, réglage {r.attenteMinutes:F1})");
            yield return banc.Attendre(3f);
            banc.Verifier(SeanceMener.Preparer(cheval, mains) == null && SeanceMener.Refus(cheval, mains) != null, "2) pendant l'attente, on ne peut pas en préparer une autre");
            longe.Detacher();
            mains.Inventaire.Retirer(longe);
            Object.Destroy(objet);
            equipement.Retirer("Licol_Simple");

            // 3) La fiche d'un box : la ligne Mener montre le temps qui reste.
            FicheCheval fiche = null;
            BoxCheval box = null;
            Cheval duBox = null;
            foreach (var f in Object.FindObjectsByType<FicheCheval>(FindObjectsSortMode.None))
            {
                var b = f.GetComponentInParent<BoxCheval>();
                duBox = b ? Cheval.Tous.FirstOrDefault(x => !x.Sauvage && !x.EnSelle && b.Contient(x.transform.position)) : null;
                if (duBox) { fiche = f; box = b; break; }
            }
            if (!fiche) { banc.Note("3) pas de box avec un cheval et sa fiche : non essayé"); yield break; }
            // Pas à 100 % (le banc élève les chevaux : à 100 %, la ligne dit « acquis »).
            duBox.Education.PoserNiveau(CompetenceDeBase.Mener, 30f);
            duBox.Education.Attendre(CompetenceDeBase.Mener, 2.5f);
            Vector3 dehors = fiche.transform.position - box.transform.position;
            dehors.y = 0f;
            ctrl.enabled = false;
            joueur.transform.SetPositionAndRotation(fiche.transform.position + dehors.normalized * 1.3f + Vector3.up * (joueur.transform.position.y - fiche.transform.position.y),
                Quaternion.LookRotation(-dehors.normalized));
            ctrl.enabled = true;
            yield return banc.Attendre(0.3f);
            fiche.Interagir(mains);
            yield return banc.Attendre(1.2f);
            var planche = Object.FindAnyObjectByType<PlancheCheval>();
            var ligne = planche ? planche.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Base0") : null;
            string texte = ligne ? ligne.GetComponentsInChildren<TMPro.TMP_Text>().FirstOrDefault(t => t.name == "Pourcent")?.text : null;
            banc.Note($"3) fiche de {duBox.name} : ligne Mener « {texte} » (attente {duBox.Education.AttenteRestante(CompetenceDeBase.Mener):F2} min)");
            banc.Verifier(texte != null && System.Text.RegularExpressions.Regex.IsMatch(texte, @"^[0-9]+ %\s+<color=#[0-9A-F]{6}>2:[0-5][0-9]</color>$"),
                $"3) la fiche affiche le % et, à côté, le temps qui reste sur la ligne Mener (« {texte} »)");
            if (fiche) fiche.Remettre();
        }
    }
}
#endif
