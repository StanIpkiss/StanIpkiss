#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using UnityEngine;

namespace Ranch.Tests
{
    // Le défaut signalé par Benjamin (2026-10-30) : « si le joueur ne fait que marcher sur le cheval, il gagne à tous les coups et ne fait jamais tomber la
    // longe ». Séance à Mener 0 ; le joueur marche tout le temps VERS le cheval (collé à lui). On mesure : la séance (réussie ou non, sa progression), les
    // chutes de longe, la distance main-anneau la plus courte et le temps passé trop près, et si le cheval recule.
    public class MenerCollant : Scenario
    {
        public override string Description => "Mener : le joueur qui marche collé au cheval ne doit pas gagner la séance à coup sûr";
        public override float DureeMax => 110f;
        // La partie « face au cheval » (2e retour) : sautée tant que Benjamin la juge réglée (tester seulement ce qui ne marche pas).
        const bool FaceAuCheval = false;

        public override IEnumerator Jouer(Banc banc)
        {
            yield return banc.ChargerScene("Assets/Ranch/BacASable.unity");
            yield return banc.Attendre(0.5f);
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
            so.FindProperty("niveauxDeBase").GetArrayElementAtIndex(2).floatValue = 0f;
            so.ApplyModifiedPropertiesWithoutUndo();

            var ctrl = joueur.GetComponent<CharacterController>();
            var corps = cheval.GetComponent<CharacterController>();
            Vector3 c0 = rond.Centre;
            corps.enabled = false;
            cheval.transform.SetPositionAndRotation(new Vector3(c0.x, cheval.transform.position.y, c0.z - 1.3f), Quaternion.LookRotation(Vector3.forward));
            corps.enabled = true;
            ctrl.enabled = false;
            joueur.transform.SetPositionAndRotation(new Vector3(c0.x, joueur.transform.position.y, c0.z), Quaternion.LookRotation(Vector3.back));
            ctrl.enabled = true;
            var objet = new GameObject("Longe (essai)");
            objet.SetActive(false);
            var longe = objet.AddComponent<Longe>();
            mains.Inventaire.Prendre(longe);
            yield return banc.Attendre(0.3f);
            longe.Attacher(cheval, anneau, mains);
            var mener = cheval.MenerEnMain;

            // 3e retour (2026-10-30) : « si je ne bouge pas et que le cheval essaie de se débattre, rien ne se passe ». Le joueur immobile 30 s, Mener 0 : ce que
            // fait chaque traction (corde tendue, jauge, chute) et s'il est entraîné.
            {
                int tr0 = mener.Tractions, ar0 = mener.Arrachages;
                float tirageMax = 0f, tendu = 0f, entraine = 0f, secousseMax = 0f;
                Vector3 depart = joueur.transform.position;
                for (float t = 0f; t < 30f; t += Time.deltaTime)
                {
                    yield return null;
                    if (!longe.Tenue) { cheval.ActionsRoue(mains).FirstOrDefault(a => a.nom == "Reprendre la longe")?.agir(); depart = joueur.transform.position; continue; }
                    tirageMax = Mathf.Max(tirageMax, mener.Tirage);
                    if (mener.EnTraction && mener.Tirage > 0f) tendu += Time.deltaTime;
                    entraine = Mathf.Max(entraine, Vector3.ProjectOnPlane(joueur.transform.position - depart, Vector3.up).magnitude);
                    secousseMax = Mathf.Max(secousseMax, joueur.SecousseCamera.magnitude);
                }
                banc.Note($"immobile 30 s : tiré {mener.Tractions - tr0} fois, corde tendue {tendu:F1} s, jauge jusqu'à {tirageMax:P0}, écran {secousseMax:F1}°, " +
                          $"longe tombée {mener.Arrachages - ar0} fois, joueur entraîné de {entraine:F2} m");
                banc.Mesurer("immobile_tombees", mener.Arrachages - ar0);
                banc.Mesurer("immobile_entraine_m", entraine);
                banc.Verifier(mener.Arrachages - ar0 >= 1, $"immobile, le cheval qui tire finit par faire tomber la longe ({mener.Arrachages - ar0})");
                banc.Verifier(entraine > 0.5f, $"immobile, le cheval tire vraiment : le joueur est entraîné ({entraine:F2} m)");
            }
            if (!FaceAuCheval)
            {
                if (longe.Tenue) longe.Detacher();
                mains.Inventaire.Retirer(longe);
                Object.Destroy(objet);
                equipement.Retirer("Licol_Simple");
                yield break;
            }

            var seance = SeanceMener.Lancer(cheval, mains);
            banc.Verifier(seance, "la séance démarre");
            if (!seance) yield break;
            int t0 = mener.Tractions, a0 = mener.Arrachages, e0 = mener.Ecarts;
            float dMin = 99f, dMax = 0f, tropPres = 0f, reculMin = 0f, temps = 0f;
            for (; temps < 60f && !seance.Terminee; temps += Time.deltaTime)
            {
                // Comme Benjamin (2026-10-30, 2e retour) : il avance FACE au cheval sans se coller (juste au-delà de « trop près », pour que le temps compte) :
                // à 1,4 m/s tant qu'il est à plus de 0,85 m de l'anneau, sinon à 0,8 m/s (le cheval recule à 1 m/s).
                Vector3 vers = longe.Anneau ? longe.Anneau.position - joueur.transform.position : Vector3.zero;
                vers.y = 0f;
                if (vers.sqrMagnitude > 0.04f)
                {
                    joueur.transform.rotation = Quaternion.LookRotation(vers);
                    ctrl.Move(vers.normalized * (vers.magnitude > 0.85f ? 1.4f : 0.8f) * Time.deltaTime);
                }
                yield return null;
                if (!longe.Tenue) { cheval.ActionsRoue(mains).FirstOrDefault(a => a.nom == "Reprendre la longe")?.agir(); continue; }
                float d = Vector3.ProjectOnPlane(joueur.transform.position - longe.Anneau.position, Vector3.up).magnitude;
                dMin = Mathf.Min(dMin, d);
                if (mener.TropPres) tropPres += Time.deltaTime;
                if (d > dMax) dMax = d;
                reculMin = Mathf.Min(reculMin, cheval.Vitesse);
            }
            banc.Note($"collé {temps:F0} s : séance {(seance.Terminee ? (seance.Bonne ? "RÉUSSIE" : "ratée") : "pas finie")} (manche {seance.Manche}, {seance.Progression:P0}, recommencée {seance.Relances}), " +
                      $"tiré {mener.Tractions - t0} fois, écarté {mener.Ecarts - e0} fois, longe tombée {mener.Arrachages - a0} fois ;joueur-anneau {dMin:F2} à {dMax:F2} m, {tropPres:F1} s « trop près » ; " +
                      $"recul du cheval {reculMin:F2} m/s");
            banc.Mesurer("seance_reussie", seance.Bonne ? 1 : 0);
            banc.Mesurer("temps_trop_pres_s", tropPres);
            banc.Mesurer("recul_min_ms", reculMin);
            // (La manche finit ratée au bout de dureeMaxManche, 60 s : « TropLong ».)
            banc.Verifier(!seance.Bonne && !seance.Resultats.Any(x => x) && seance.Progression < 0.2f,
                $"collé au cheval, aucune manche gagnée (faute {seance.DerniereFaute}, {seance.Progression:P0}) : on ne gagne pas la séance");
            banc.Mesurer("ecarts", mener.Ecarts - e0);
            banc.Mesurer("tombees", mener.Arrachages - a0);
            banc.Verifier(mener.Ecarts - e0 >= 1, $"face à lui, il s'écarte d'un côté ({mener.Ecarts - e0} fois)");
            banc.Verifier(mener.Arrachages - a0 >= 1, $"foncer sur lui fait perdre la longe ({mener.Arrachages - a0} fois)");
            if (!seance.Terminee) seance.Abandonner();
            if (longe.Tenue) longe.Detacher();
            mains.Inventaire.Retirer(longe);
            Object.Destroy(objet);
            equipement.Retirer("Licol_Simple");
        }
    }
}
#endif
