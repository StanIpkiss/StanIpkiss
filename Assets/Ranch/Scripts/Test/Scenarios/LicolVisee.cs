#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using UnityEngine;

namespace Ranch.Tests
{
    // Le licol posé dans le rond (scène de Benjamin, telle qu'elle est) se vise-t-il et se prend-il ? Le joueur à 1,5 m le regarde : ce que touche le rayon de
    // visée (comme Interaction), sa prise (collider), ses rendus ; puis [E] simulé par Interagir : il doit être en main.
    public class LicolVisee : Scenario
    {
        public override string Description => "licol posé : visé et pris en main";
        public override float DureeMax => 15f;

        public override IEnumerator Jouer(Banc banc)
        {
            yield return banc.ChargerScene("Assets/Ranch/Scenes/BacASable.unity");
            yield return banc.Attendre(0.5f);
            var licol = Object.FindObjectsByType<Licol>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault();
            var joueur = Object.FindAnyObjectByType<Joueur>();
            var mains = joueur ? joueur.GetComponent<Mains>() : null;
            banc.Verifier(licol && mains, $"un licol dans la scène ({(licol ? licol.name : "aucun")}), un joueur");
            if (!licol || !mains) yield break;
            var fbx = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Ranch/Modeles/Equipements/Licol_Simple.fbx");
            if (fbx) banc.Note("FBX : " + string.Join(", ", fbx.GetComponentsInChildren<Renderer>(true).Select(r => $"{r.name} ({r.GetType().Name})")) +
                               $" ; Animator {(bool)fbx.GetComponent<Animator>()} ; rig {((UnityEditor.ModelImporter)UnityEditor.AssetImporter.GetAtPath("Assets/Ranch/Modeles/Equipements/Licol_Simple.fbx")).animationType}");
            var prise = licol.GetComponent<Collider>();
            banc.Note($"licol à {licol.transform.position:F2}, actif {licol.gameObject.activeInHierarchy}, en main {licol.EnMain}, posé {licol.EstPose}, échelle {licol.transform.lossyScale:F2}");
            banc.Note($"prise : {(prise ? $"{prise.GetType().Name} activée {prise.enabled}, trigger {prise.isTrigger}, boîte {prise.bounds.center:F2} taille {prise.bounds.size:F3}" : "aucune")}, calque {LayerMask.LayerToName(licol.gameObject.layer)}");
            foreach (var r in licol.GetComponentsInChildren<Renderer>(true))
                banc.Note($"rendu {r.name} : boîte {r.bounds.center:F2} taille {r.bounds.size:F3}, visible {r.enabled && r.gameObject.activeInHierarchy}");
            if (Physics.Raycast(licol.transform.position + Vector3.up * 2f, Vector3.down, out var sol, 5f, ~0, QueryTriggerInteraction.Ignore))
                banc.Note($"vers le bas depuis 2 m au-dessus : touche {sol.collider.name} à {sol.point.y:F2} (licol à {licol.transform.position.y:F2})");

            // Le joueur à 1,5 m, qui le regarde.
            var ctrl = joueur.GetComponent<CharacterController>();
            if (ctrl) ctrl.enabled = false;
            Vector3 cible = prise ? prise.bounds.center : licol.transform.position;
            Vector3 p = cible + new Vector3(1.5f, 0f, 0f);
            p.y = joueur.transform.position.y;
            joueur.transform.position = p;
            if (ctrl) ctrl.enabled = true;
            yield return null;
            var cam = mains.CameraJoueur;
            cam.rotation = Quaternion.LookRotation(cible - cam.position);
            joueur.ReprendreRegard();
            yield return banc.Attendre(0.3f);
            cam.rotation = Quaternion.LookRotation(cible - cam.position);
            var rayon = new Ray(cam.position, cam.forward);
            var impacts = Physics.RaycastAll(rayon, 3f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance).ToArray();
            banc.Note($"caméra à {Vector3.Distance(cam.position, cible):F2} m ; le rayon touche : " + (impacts.Length == 0 ? "rien" :
                string.Join(", ", impacts.Select(h => $"{h.collider.name} ({h.distance:F2} m, {h.collider.GetComponentInParent<IInteractif>()?.GetType().Name ?? "-"})"))));
            var regarde = Cheval.Regarde(rayon, 3f, out float dCheval);
            banc.Note($"cheval regardé : {(regarde ? $"{regarde.name} à {dCheval:F2} m" : "non")}");
            string texte = licol.Decrire(mains, out bool peutAgir);
            banc.Note($"Decrire : « {texte} », peut agir {peutAgir}, mains occupées {mains.Occupe}, tutoriel : interagir permis {ActionsJoueur.PeutUtiliser(licol)}");
            banc.Verifier(impacts.Length > 0 && impacts[0].collider.GetComponentInParent<Licol>() == licol, "le rayon de visée touche d'abord le licol");
        }
    }
}
#endif
