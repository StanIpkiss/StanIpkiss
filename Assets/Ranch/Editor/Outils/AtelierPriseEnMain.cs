using System.Linq;
using Ranch.Tests;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // L'atelier de prise en main (voir Docs/Outils.md) : l'inspecteur de PriseEnMain avec des poignées dans la vue Scene pour placer le
    // poignet droit, la direction des doigts et le poignet gauche (objet à deux mains). Le mieux : en jeu, l'objet en main, vue Scene à
    // côté de la vue Game : la main suit la poignée en direct ; en quittant le mode Play, « Garder les réglages » propose de l'écrire dans
    // le prefab de l'objet. Un bouton lance l'essai du banc de cet objet (distance main–prise en marchant, sprintant, accroupi).
    [CustomEditor(typeof(PriseEnMain))]
    public class AtelierPriseEnMain : Editor
    {
        SerializedProperty repere, poignetDroit, orienterDoigts, doigtsDroits, deuxMains, poignetGauche;

        void OnEnable()
        {
            repere = serializedObject.FindProperty("repere");
            poignetDroit = serializedObject.FindProperty("poignetDroit");
            orienterDoigts = serializedObject.FindProperty("orienterDoigts");
            doigtsDroits = serializedObject.FindProperty("doigtsDroits");
            deuxMains = serializedObject.FindProperty("deuxMains");
            poignetGauche = serializedObject.FindProperty("poignetGauche");
        }

        Transform Repere => repere.objectReferenceValue is Transform t && t ? t : ((PriseEnMain)target).transform;

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            EditorGUILayout.Space();
            EditorGUILayout.HelpBox("Poignées dans la vue Scene : vert = poignet droit, jaune = où pointent les doigts, cyan = poignet gauche. " +
                                    "En jeu, l'objet en main, la main suit en direct ; tes réglages te sont proposés en quittant le mode Play.",
                                    MessageType.None);

            var prise = (PriseEnMain)target;
            var corps = EditorApplication.isPlaying ? Object.FindAnyObjectByType<CorpsJoueur>() : null;
            if (corps && corps.PriseTenue == prise && corps.Animateur)
            {
                var poignet = corps.Animateur.GetBoneTransform(HumanBodyBones.RightHand);
                if (poignet) EditorGUILayout.LabelField("Écart poignet droit – prise", $"{Vector3.Distance(poignet.position, prise.PoignetDroit) * 100f:0.0} cm");
                Repaint();
            }

            string scenario = Scenario(prise);
            using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
                if (GUILayout.Button(scenario != null ? $"Essai au banc ({scenario})" : "Essai au banc (tous les objets : JoueurObjets)"))
                    EssaisDansEditeur.Lancer(scenario ?? "JoueurObjets");
            if (scenario == null)
                EditorGUILayout.HelpBox("Cet objet n'a pas encore son scénario ciblé (Joueur + nom du script) : demande-le à Claude.", MessageType.Info);
        }

        // Le scénario ciblé de l'objet : « Joueur » + le nom de son script (JoueurLasso, JoueurSeau…), s'il existe.
        static string Scenario(PriseEnMain prise)
        {
            var noms = TypeCache.GetTypesDerivedFrom<Scenario>().Select(t => t.Name).ToHashSet();
            foreach (var c in prise.GetComponentsInParent<MonoBehaviour>(true))
            {
                if (!c || c is PriseEnMain) continue;
                for (var type = c.GetType(); type != null && type != typeof(MonoBehaviour); type = type.BaseType)
                    if (noms.Contains("Joueur" + type.Name)) return "Joueur" + type.Name;
            }
            return null;
        }

        void OnSceneGUI()
        {
            serializedObject.Update();
            var r = Repere;
            Poignee(poignetDroit, r, Color.green, "poignet droit");
            if (orienterDoigts.boolValue)
            {
                Poignee(doigtsDroits, r, Color.yellow, "doigts");
                Handles.color = Color.yellow;
                Handles.DrawDottedLine(r.TransformPoint(poignetDroit.vector3Value), r.TransformPoint(doigtsDroits.vector3Value), 3f);
            }
            if (deuxMains.boolValue) Poignee(poignetGauche, r, Color.cyan, "poignet gauche");

            var prise = (PriseEnMain)target;
            var corps = EditorApplication.isPlaying ? Object.FindAnyObjectByType<CorpsJoueur>() : null;
            if (corps && corps.PriseTenue == prise && corps.Animateur)
            {
                var poignet = corps.Animateur.GetBoneTransform(HumanBodyBones.RightHand);
                if (poignet)
                {
                    Handles.color = Color.red;
                    Handles.DrawLine(poignet.position, prise.PoignetDroit, 2f);
                }
            }
            serializedObject.ApplyModifiedProperties();
        }

        // Une poignée de déplacement sur un point du repère (petite : les objets tenus font quelques centimètres).
        static void Poignee(SerializedProperty point, Transform repere, Color couleur, string nom)
        {
            Vector3 monde = repere.TransformPoint(point.vector3Value);
            Handles.color = couleur;
            float taille = HandleUtility.GetHandleSize(monde) * 0.08f;
            Handles.SphereHandleCap(0, monde, Quaternion.identity, taille, EventType.Repaint);
            Handles.Label(monde + Vector3.up * taille, nom);
            EditorGUI.BeginChangeCheck();
            Vector3 nouveau = Handles.PositionHandle(monde, Tools.pivotRotation == PivotRotation.Local ? repere.rotation : Quaternion.identity);
            if (EditorGUI.EndChangeCheck()) point.vector3Value = repere.InverseTransformPoint(nouveau);
        }
    }
}
