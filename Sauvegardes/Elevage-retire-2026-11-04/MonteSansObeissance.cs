#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using UnityEngine;

namespace Ranch.Tests
{
    // La règle de Benjamin (2026-10-30) : un cheval pas élevé (Obéissance sous 30 %) ne se monte pas. 1) Obéissance 0, la selle en main, [E] sur lui : il la
    // refuse, elle tombe par terre à côté, il n'est pas sellé. 2) Sellé quand même (débogage), on monte : il se déchaîne (il
    // trotte, rue) puis éjecte le cavalier en quelques secondes. 3) Obéissance 30 : la selle se pose, on monte, il garde son cavalier 6 s.
    public class MonteSansObeissance : Scenario
    {
        public override string Description => "pas monté avant l'élevage : sous 30 % d'Obéissance il refuse la selle et éjecte le cavalier ; à 30 %, on le monte";
        public override float DureeMax => 60f;

        public override IEnumerator Jouer(Banc banc)
        {
            yield return banc.ChargerScene("Assets/Ranch/BacASable.unity");
            yield return banc.Attendre(0.5f);
            var joueur = Object.FindAnyObjectByType<Joueur>();
            var mains = joueur ? joueur.GetComponent<Mains>() : null;
            var cheval = Cheval.Tous.Where(c => !c.Sauvage && !c.EnSelle).OrderBy(c => joueur ? Vector3.Distance(c.transform.position, joueur.transform.position) : 0f).FirstOrDefault();
            if (!cheval || !mains) { banc.Verifier(false, "un cheval, un joueur"); yield break; }
            if (cheval.EstSelle) cheval.EnleverSelle();
            // Au large (le milieu du rond) : dans un box, ses murs l'empêchaient de courir en se déchaînant.
            var rond = RondDebourrage.Tous.FirstOrDefault();
            if (rond)
            {
                var corps = cheval.GetComponent<CharacterController>();
                corps.enabled = false;
                cheval.transform.SetPositionAndRotation(new Vector3(rond.Centre.x, cheval.transform.position.y, rond.Centre.z), Quaternion.LookRotation(Vector3.forward));
                corps.enabled = true;
            }
            var ctrl = joueur.GetComponent<CharacterController>();
            void Approcher()
            {
                ctrl.enabled = false;
                Vector3 p = cheval.transform.position + cheval.transform.right * 1.4f;
                p.y = joueur.transform.position.y;
                joueur.transform.SetPositionAndRotation(p, Quaternion.LookRotation(-cheval.transform.right));
                ctrl.enabled = true;
            }

            // 1) Obéissance 0 : il refuse la selle.
            cheval.Education.PoserNiveau(CompetenceDeBase.Obeissance, 0f);
            Approcher();
            yield return banc.Attendre(0.3f);
            var selle = mains.Inventaire.Nouveau(TypeObjet.Selle) as Selle;
            banc.Verifier(selle && mains.Inventaire.Prendre(selle), "une selle en main");
            if (!selle) yield break;
            yield return banc.Attendre(0.3f);
            cheval.Interagir(mains);
            yield return banc.Attendre(0.5f);
            bool parTerre = selle.EstPose && !selle.Porteur;
            banc.Note($"1) Obéissance 0 : sellé {cheval.EstSelle}, selle par terre {parTerre} à {Vector3.Distance(selle.transform.position, cheval.transform.position):F1} m");
            banc.Verifier(!cheval.EstSelle && parTerre && !mains.Inventaire.Contient(selle), "1) il refuse la selle : elle tombe par terre à côté, il n'est pas sellé");

            // 2) Sellé quand même (débogage), on monte : il se déchaîne, puis éjecte.
            selle.Interagir(mains);
            yield return null;
            mains.Inventaire.Retirer(selle);
            cheval.PoserSelle(selle);
            Approcher();
            yield return banc.Attendre(0.3f);
            cheval.Interagir(mains);
            float monte = -1f, dechaine = -1f, ejecte = -1f, vitesseMax = 0f, debut = Time.time;
            for (float t = 0f; t < 10f && ejecte < 0f; t += Time.deltaTime)
            {
                yield return null;
                if (monte < 0f && cheval.EnSelle) monte = t;
                if (dechaine < 0f && cheval.Dechaine) dechaine = t;
                if (cheval.Dechaine) vitesseMax = Mathf.Max(vitesseMax, cheval.Vitesse);
                if (monte >= 0f && !cheval.EnSelle) ejecte = t;
            }
            var chute = joueur.GetComponent<ChuteJoueur>();
            banc.Note($"2) Obéissance 0, sellé : en selle à {monte:F1} s, se déchaîne à {dechaine:F1} s (jusqu'à {vitesseMax:F1} m/s), éjecté à {ejecte:F1} s, au sol {chute && chute.AuSol}");
            banc.Verifier(monte >= 0f && dechaine >= 0f && vitesseMax > 1.5f, "2) monté, il se déchaîne (il court)");
            banc.Verifier(ejecte > 0f && chute && chute.AuSol, "2) puis il éjecte le cavalier (au sol)");
            for (float t = 0f; t < 6f && chute && chute.AuSol; t += Time.deltaTime) yield return null;

            // 3) Obéissance 30 : on le monte, il garde son cavalier.
            cheval.Education.PoserNiveau(CompetenceDeBase.Obeissance, 30f);
            yield return banc.Attendre(0.5f);
            Approcher();
            yield return banc.Attendre(0.3f);
            cheval.Interagir(mains);
            yield return banc.Attendre(2f);
            bool enSelle = cheval.EnSelle;
            yield return banc.Attendre(6f);
            banc.Verifier(enSelle && cheval.EnSelle && !cheval.Dechaine, $"3) Obéissance 30 : on le monte et il garde son cavalier (en selle {cheval.EnSelle})");
            if (cheval.EnSelle) cheval.Descendre();
            yield return banc.Attendre(2f);
            cheval.EnleverSelle();
        }
    }
}
#endif
