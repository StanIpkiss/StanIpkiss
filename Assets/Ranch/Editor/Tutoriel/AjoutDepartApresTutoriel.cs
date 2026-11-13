using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // Migration pour la carte principale ouverte (on peut la relancer : un repère déjà posé n'est jamais déplacé) : pose le
    // repère « DepartApresTutoriel » devant « Ton terrain », du côté de la route la plus proche, tourné vers la propriété.
    // C'est là que John commence quand la carte s'ouvre à la fin du tutoriel (ArriveeApresTutoriel). On peut le déplacer
    // dans la vue Scene. Rien d'autre n'est touché.
    public static partial class ConstructeurScene
    {
        public static void AjouterDepartApresTutoriel()
        {
            if (GameObject.Find(ArriveeApresTutoriel.NomRepere))
            {
                Debug.Log("Ranch : le repère de départ après le tutoriel existe déjà, rien n'est touché.");
                return;
            }
            var piquets = GameObject.Find("Piquets " + TonTerrainCarte.nom);
            if (!piquets)
            {
                Debug.LogWarning("Ranch : ouvre la carte principale (il faut « Ton terrain » avec ses piquets) avant cette migration.");
                return;
            }
            // Le bord de la propriété qui fait face à la route, quelques mètres en dehors.
            Vector3 centre = piquets.transform.position;
            Vector3 route = PointDeVoieLePlusProche(centre);
            Vector3 devant = PointDuBord(TonTerrainCarte, route, -3f);
            devant.y = TrajetVoiture.HauteurSol(devant, centre.y);
            Vector3 versPropriete = centre - devant;
            versPropriete.y = 0f;

            var repere = new GameObject(ArriveeApresTutoriel.NomRepere).transform;
            repere.SetPositionAndRotation(devant, Quaternion.LookRotation(versPropriete.sqrMagnitude > 0.01f ? versPropriete : Vector3.forward));
            Undo.RegisterCreatedObjectUndo(repere.gameObject, "Départ après le tutoriel");
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log($"Ranch : repère « {ArriveeApresTutoriel.NomRepere} » posé devant « {TonTerrainCarte.nom} » (enregistre la scène ; déplace-le si besoin).", repere);
        }
    }
}
