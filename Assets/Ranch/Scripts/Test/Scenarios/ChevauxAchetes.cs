#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using UnityEngine;

namespace Ranch.Tests
{
    // La règle de Benjamin (2026-10-29) : un cheval acheté est déjà débourré et se comporte normalement ; seul un cheval sauvage ne se laisse pas approcher.
    // Chaque cheval de la scène de Benjamin (telle qu'elle est, rien de forcé), hors du rond : il n'est pas sauvage, il est débourré, [E] le monte (ou demande
    // une selle), sa colonne propose ses actions (caresser…), il ne fuit pas le joueur qui s'approche.
    // Puis le cheval d'un box : le joueur le caresse (colonne), lui met la selle du box et monte dessus.
    public class ChevauxAchetes : Scenario
    {
        public override string Description => "chevaux achetés : pas sauvages, débourrés, se caressent, ne fuient pas, se sellent et se montent";
        public override float DureeMax => 40f;

        public override IEnumerator Jouer(Banc banc)
        {
            yield return banc.ChargerScene("Assets/Ranch/Scenes/BacASable.unity");
            yield return banc.Attendre(1f);
            var joueur = Object.FindAnyObjectByType<Joueur>();
            var mains = joueur ? joueur.GetComponent<Mains>() : null;
            var chevaux = Object.FindObjectsByType<Cheval>(FindObjectsSortMode.None).Where(c => !RondDebourrage.Contenant(c.transform.position)).ToArray();
            banc.Verifier(mains && chevaux.Length > 0, $"{chevaux.Length} cheval(aux) hors du rond, un joueur");
            if (!mains || chevaux.Length == 0) yield break;

            foreach (var c in chevaux)
            {
                string texte = c.Decrire(mains, out bool peutAgir);
                var actions = c.ActionsColonne(mains);
                banc.Note($"{c.name} : sauvage {c.Sauvage}, débourré {c.EstDebourre}, [E] « {texte} » ({(peutAgir ? "possible" : "non")}), au box {(bool)BoxCheval.Contenant(c.transform.position)}, " +
                          "colonne : " + string.Join(", ", actions.Select(a => $"{a.nom} ({(a.possible ? "possible" : a.raison)})")));
                banc.Verifier(!c.Sauvage && c.EstDebourre, $"{c.name} : pas sauvage, débourré");
                banc.Verifier(actions.Any(a => a.nom == "Caresser" && a.possible), $"{c.name} : on peut le caresser");
            }

            // Le cheval d'un box : il ne fuit pas le joueur qui s'approche, on le caresse, on le selle et on monte.
            var cheval = chevaux.FirstOrDefault(c => BoxCheval.Contenant(c.transform.position)) ?? chevaux[0];
            var ctrl = joueur.GetComponent<CharacterController>();
            ctrl.enabled = false;
            Vector3 p = cheval.transform.TransformPoint(new Vector3(1.0f, 0f, 1.0f));
            p.y = joueur.transform.position.y;
            joueur.transform.position = p;
            ctrl.enabled = true;
            Vector3 avant = cheval.transform.position;
            yield return banc.Attendre(2f);
            float bouge = Vector3.ProjectOnPlane(cheval.transform.position - avant, Vector3.up).magnitude;
            banc.Mesurer("box_cheval_bouge_joueur_a_1m_m", bouge);
            banc.Verifier(bouge < 1.5f, $"{cheval.name} : le joueur à côté, il ne s'enfuit pas ({bouge:F2} m en 2 s)");

            var caresser = cheval.ActionsColonne(mains).FirstOrDefault(a => a.nom == "Caresser");
            caresser?.agir();
            yield return banc.Attendre(1f);
            banc.Verifier(caresser != null && caresser.possible, $"{cheval.name} : caressé");

            // La selle de son box (ou d'un autre), en main, puis [E] : sellé ; [E] encore : en selle.
            var selle = Object.FindObjectsByType<Selle>(FindObjectsSortMode.None).OrderBy(s => Vector3.Distance(s.transform.position, cheval.transform.position)).FirstOrDefault();
            if (!cheval.EstSelle && selle && !selle.Porteur)
            {
                mains.Inventaire.Prendre(selle);
                yield return null;
                cheval.Decrire(mains, out bool peutSeller);
                if (peutSeller) cheval.Interagir(mains);
                yield return banc.Attendre(0.5f);
            }
            banc.Note($"{cheval.name} : sellé {cheval.EstSelle}");
            string avantMonter = cheval.Decrire(mains, out bool peutMonter);
            if (peutMonter) cheval.Interagir(mains);
            yield return banc.Attendre(1.5f);
            banc.Verifier(cheval.EnSelle, $"{cheval.name} : on monte dessus (« {avantMonter} »)");
            if (cheval.EnSelle) cheval.Interagir(mains);
            yield return banc.Attendre(1f);
        }
    }
}
#endif
