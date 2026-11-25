#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using UnityEngine;

namespace Ranch.Tests
{
    // Le défaut signalé par Benjamin (2026-10-30) : la longe lâchée, reprise par la colonne, le cheval « se téléporte » vers le joueur. Longe lâchée près du
    // cheval ; le joueur recule à 2,3 m de l'anneau et la reprend : on mesure le plus grand pas du cheval d'une image à l'autre (un saut = plus de 15 cm) et
    // qu'il vient vers le joueur en marchant (anneau à moins de 1,6 m de la main au bout de 4 s). À 4 m, la colonne refuse (« Trop loin »).
    public class LongeReprise : Scenario
    {
        public override string Description => "longe reprise par la colonne : le cheval vient en marchant, pas de saut ; de trop loin, refusé";
        public override float DureeMax => 40f;

        public override IEnumerator Jouer(Banc banc)
        {
            yield return banc.ChargerScene("Assets/Ranch/Scenes/BacASable.unity");
            yield return banc.Attendre(0.5f);
            var rond = RondDebourrage.Tous.FirstOrDefault();
            var cheval = rond ? Object.FindObjectsByType<Cheval>(FindObjectsSortMode.None).Where(c => !c.EnSelle)
                .OrderBy(c => Vector3.Distance(c.transform.position, rond.Centre)).FirstOrDefault() : null;
            var joueur = Object.FindAnyObjectByType<Joueur>();
            var mains = joueur ? joueur.GetComponent<Mains>() : null;
            if (!rond || !cheval || !mains) { banc.Verifier(false, "un rond, un cheval, un joueur"); yield break; }
            LicolCheval.RendreOrdinaire(cheval);
            var equipement = cheval.GetComponent<EquipementCheval>() ?? cheval.gameObject.AddComponent<EquipementCheval>();
            var piece = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Ranch/Prefabs/Chevaux/Equipements/Licol_Simple.prefab");
            if (piece) equipement.Equiper(piece);
            var anneau = equipement.Attache("Attache_Licol_G") ?? equipement.Attache("Attache_Licol_D");
            if (!anneau) { banc.Verifier(false, "le licol et son anneau"); yield break; }

            var ctrl = joueur.GetComponent<CharacterController>();
            var corps = cheval.GetComponent<CharacterController>();
            Vector3 c0 = rond.Centre;
            corps.enabled = false;
            cheval.transform.SetPositionAndRotation(new Vector3(c0.x, cheval.transform.position.y, c0.z - 1.3f), Quaternion.LookRotation(Vector3.forward));
            corps.enabled = true;
            void PlacerJoueur(float distance)
            {
                Vector3 p = anneau.position + Vector3.forward * distance;
                p.y = joueur.transform.position.y;
                ctrl.enabled = false;
                joueur.transform.SetPositionAndRotation(p, Quaternion.LookRotation(Vector3.back));
                ctrl.enabled = true;
            }
            PlacerJoueur(1.0f);
            var objet = new GameObject("Longe (essai)");
            objet.SetActive(false);
            var longe = objet.AddComponent<Longe>();
            mains.Inventaire.Prendre(longe);
            yield return banc.Attendre(0.3f);
            longe.Attacher(cheval, anneau, mains);
            yield return banc.Attendre(0.5f);
            longe.Arracher();
            yield return banc.Attendre(0.5f);
            banc.Verifier(longe.Lachee, "la longe est lâchée (elle traîne)");

            // De trop loin : refusé.
            PlacerJoueur(4f);
            yield return banc.Attendre(0.2f);
            var action = cheval.ActionsColonne(mains).FirstOrDefault(a => a.nom == "Reprendre la longe");
            banc.Verifier(action != null && !action.possible && action.raison == "Trop loin", $"à 4 m : « Reprendre la longe » refusé ({action?.raison ?? "absente"})");

            // À 2,3 m : reprise ; le cheval vient sans saut.
            PlacerJoueur(2.3f);
            yield return banc.Attendre(0.2f);
            action = cheval.ActionsColonne(mains).FirstOrDefault(a => a.nom == "Reprendre la longe");
            banc.Verifier(action != null && action.possible, $"à 2,3 m : « Reprendre la longe » possible ({action?.raison ?? "oui"})");
            Vector3 avant = cheval.transform.position;
            action?.agir();
            float sautMax = 0f;
            for (float t = 0f; t < 4f; t += Time.deltaTime)
            {
                yield return null;
                sautMax = Mathf.Max(sautMax, Vector3.ProjectOnPlane(cheval.transform.position - avant, Vector3.up).magnitude);
                avant = cheval.transform.position;
            }
            float fin = Vector3.ProjectOnPlane(longe.Main - longe.Anneau.position, Vector3.up).magnitude;
            banc.Note($"reprise à 2,3 m : plus grand pas du cheval {sautMax * 100f:F1} cm par image ; main-anneau au bout de 4 s {fin:F2} m");
            banc.Mesurer("saut_max_m", sautMax);
            banc.Verifier(sautMax < 0.15f, $"pas de téléportation : {sautMax * 100f:F1} cm par image au plus");
            banc.Verifier(longe.Tenue && fin < 1.6f, $"il est venu en marchant ({fin:F2} m de la main)");

            if (longe.Tenue) longe.Detacher();
            mains.Inventaire.Retirer(longe);
            Object.Destroy(objet);
            equipement.Retirer("Licol_Simple");
        }
    }
}
#endif
