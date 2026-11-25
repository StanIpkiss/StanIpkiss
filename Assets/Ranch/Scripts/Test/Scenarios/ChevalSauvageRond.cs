#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using UnityEngine;

namespace Ranch.Tests
{
    // Le cheval du rond, depuis l'abandon du débourrage (2026-10-29) : un cheval SAUVAGE (BeteSauvage), qui ne se laisse pas approcher. Le joueur marche vers lui
    // depuis le bord du rond : il s'éloigne (la distance ne descend pas sous ~2 m) ; sa colonne : tout est grisé (« Il est sauvage ») ; [E] ne le monte pas.
    // Dans la scène de Benjamin, il devient sauvage par la migration « Chevaux : retirer le débourrage » ; s'il ne l'est pas encore, l'essai le rend sauvage.
    public class ChevalSauvageRond : Scenario
    {
        public override string Description => "cheval sauvage du rond : il s'éloigne quand on l'approche, rien ne se fait sur lui";
        public override float DureeMax => 25f;

        public override IEnumerator Jouer(Banc banc)
        {
            yield return banc.ChargerScene("Assets/Ranch/Scenes/BacASable.unity");
            yield return banc.Attendre(0.5f);
            var cheval = Object.FindObjectsByType<Cheval>(FindObjectsSortMode.None).FirstOrDefault(c => RondDebourrage.Contenant(c.transform.position));
            var joueur = Object.FindAnyObjectByType<Joueur>();
            var mains = joueur ? joueur.GetComponent<Mains>() : null;
            banc.Verifier(cheval && mains, $"un cheval dans le rond ({(cheval ? cheval.name : "aucun")}), un joueur");
            if (!cheval || !mains) yield break;
            int manquants = UnityEditor.GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(cheval.gameObject);
            var sauvage = cheval.GetComponent<BeteSauvage>();
            banc.Note($"dans la scène : sauvage {(sauvage && sauvage.Sauvage)}, scripts manquants {manquants} (la migration les retire)");
            if (sauvage && !sauvage.Sauvage)
            {
                var so = new UnityEditor.SerializedObject(sauvage);
                so.FindProperty("sauvage").boolValue = true;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            banc.Verifier(cheval.Sauvage && !cheval.EstDebourre, "il est sauvage, pas débourré");

            var rond = RondDebourrage.Contenant(cheval.transform.position);
            var ctrl = joueur.GetComponent<CharacterController>();
            ctrl.enabled = false;
            Vector3 dir = Plat(rond.Centre - cheval.transform.position);
            dir = dir.sqrMagnitude < 0.01f ? Vector3.forward : dir.normalized;
            Vector3 p = rond.Centre + dir * (rond.Rayon - 1.2f);
            p.y = joueur.transform.position.y;
            joueur.transform.position = p;
            ctrl.enabled = true;
            yield return banc.Attendre(0.5f);

            // Il marche vers lui (1,8 m/s) pendant 8 s.
            float plusPres = float.MaxValue, depart = Plat(cheval.transform.position - joueur.transform.position).magnitude;
            Vector3 chevalDepart = cheval.transform.position;
            string suite = "";
            for (float t = 0f; t < 8f; t += Time.deltaTime)
            {
                Vector3 vers = Plat(cheval.transform.position - joueur.transform.position);
                if (vers.magnitude > 0.8f) ctrl.Move(vers.normalized * 1.8f * Time.deltaTime);
                yield return null;
                float d = Plat(cheval.transform.position - joueur.transform.position).magnitude;
                plusPres = Mathf.Min(plusPres, d);
                if (Mathf.Repeat(t, 0.5f) < Time.deltaTime)
                    suite += $"{t:F1}s:{d:F1}m/{Plat(cheval.transform.position - rond.Centre).magnitude:F1}c/{typeof(BeteSauvage).GetField("etat", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.GetValue(sauvage)} ";
            }
            banc.Note("distance joueur / distance au centre du rond / état : " + suite);
            float bouge = Plat(cheval.transform.position - chevalDepart).magnitude;
            banc.Mesurer("distance_depart_m", depart);
            banc.Mesurer("distance_plus_pres_m", plusPres);
            banc.Mesurer("cheval_a_bouge_m", bouge);
            banc.Verifier(bouge > 2f, $"il s'éloigne quand on l'approche (il a bougé de {bouge:F1} m)");
            banc.Verifier(plusPres > 1.5f, $"il ne se laisse pas approcher (au plus près : {plusPres:F1} m)");

            var actions = cheval.ActionsColonne(mains);
            var possibles = actions.Where(a => a.possible && a.nom != "État" && !a.nom.StartsWith("État")).Select(a => a.nom).ToArray();
            banc.Note("colonne : " + string.Join(", ", actions.Select(a => $"{a.nom} ({(a.possible ? "possible" : a.raison)})")));
            banc.Verifier(possibles.Length == 0, $"colonne : rien de possible sur lui ({string.Join(", ", possibles)})");
            cheval.Decrire(mains, out bool peutMonter);
            banc.Verifier(!peutMonter, "[E] ne le monte pas");
        }

        static Vector3 Plat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
#endif
