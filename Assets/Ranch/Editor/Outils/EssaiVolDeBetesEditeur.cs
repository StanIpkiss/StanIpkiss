using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // L'inspecteur de l'essai du vol de bêtes : l'état en direct et les boutons.
    [CustomEditor(typeof(EssaiVolDeBetes))]
    public class EssaiVolDeBetesEditeur : Editor
    {
        public override bool RequiresConstantRepaint() => Application.isPlaying;

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var essai = (EssaiVolDeBetes)target;
            EditorGUILayout.Space();
            if (!Application.isPlaying || !essai.Vol)
            {
                EditorGUILayout.HelpBox("Lance le Play : le vol part tout seul. L'état et les boutons sont ici.", MessageType.Info);
                return;
            }
            var vol = essai.Vol;
            EditorGUILayout.LabelField("Étape", vol.EtapeEnCours.ToString(), EditorStyles.boldLabel);
            EditorGUILayout.LabelField(vol.Detail, EditorStyles.wordWrappedLabel);
            EditorGUILayout.LabelField($"Bêtes chargées : {vol.Chargees} sur {vol.Quota} voulues · ils ont vu le joueur : {(vol.Alerte ? "oui" : "non")}");
            foreach (var h in new[] { vol.Chargeur, vol.Guetteur })
                EditorGUILayout.LabelField(h == vol.Chargeur ? "Chargeur" : "Guetteur", $"{(h.Assis ? "assis" : "à pied")}{(h.EnBagarre ? ", en bagarre" : h.Pris ? ", parle" : "")}{(h.Battu ? ", battu" : "")} · vie {Vie.De(h).Valeur:0}");
            EditorGUILayout.Space();
            using (new EditorGUI.DisabledScope(vol.EtapeEnCours != VolDeBetes.Etape.Attend))
                if (GUILayout.Button("Lancer le vol maintenant", GUILayout.Height(28))) essai.Lancer();
            if (GUILayout.Button("Recommencer l'essai")) 
                UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path,
                    new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Suivre le chargeur")) CameraSuiviPnj.Suivre(vol.Chargeur.transform);
                if (GUILayout.Button("Voir d'en haut")) CameraSuiviPnj.Regarder(vol.Cible.transform.position + Vector3.back * 10f, vol.Cible.transform.position + new Vector3(0f, 32f, -34f));
                if (GUILayout.Button("Ma vue")) CameraSuiviPnj.Arreter();
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Nuit (22 h)")) essai.Heure(22f);
                if (GUILayout.Button("Jour (10 h)")) essai.Heure(10f);
                if (GUILayout.Button("Passer au lendemain")) essai.Lendemain();
            }
        }
    }
}
