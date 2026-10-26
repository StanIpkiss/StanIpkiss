using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Ranch.Editeur
{
    // « Garder les réglages du jeu » (voir Docs/Outils.md). Unity jette tout ce qu'on change pendant le mode Play : ici, ce que Benjamin
    // change à la main pendant le jeu (inspecteur, objet déplacé dans la vue Scene, poignées de l'atelier de prise en main) est relevé ;
    // en quittant le mode Play, une fenêtre propose de le garder, case par case, dans le prefab de l'objet ou dans la scène.
    // Seulement ce qu'il a touché : pas l'état du jeu (vitesse du moment, faim…). Rien n'est gardé sans son clic ; la scène n'est pas
    // enregistrée à sa place (Ctrl+S).
    [InitializeOnLoad]
    public static class GarderReglages
    {
        // Un champ changé à la main pendant le jeu.
        public class Reglage
        {
            public string scene, chemin, type, champ, objet;
            public int rang;                  // rang parmi les composants du même type sur l'objet
            public string prefabCopie;        // objet créé pendant le jeu : le prefab copié ("chemin" part de la copie)
            public object valeur;
            public string apres, avant = "?";
            public string[] destinations = new string[0];   // "Scène", puis les prefabs de l'objet (du plus proche au prefab d'origine)
            public int destination;
            public bool garder = true, introuvable;
        }

        public const string Scene = "Scène";
        static readonly Dictionary<(int, string), Object> touches = new Dictionary<(int, string), Object>();
        public static readonly List<Reglage> Releves = new List<Reglage>();

        static GarderReglages()
        {
            Undo.postprocessModifications += Relever;
            EditorApplication.playModeStateChanged += Changement;
        }

        static UndoPropertyModification[] Relever(UndoPropertyModification[] modifs)
        {
            if (!EditorApplication.isPlaying) return modifs;
            foreach (var m in modifs)
            {
                var cible = m.currentValue?.target;
                if (cible is Component && !string.IsNullOrEmpty(m.currentValue.propertyPath))
                    touches[(cible.GetInstanceID(), m.currentValue.propertyPath)] = cible;
            }
            return modifs;
        }

        static void Changement(PlayModeStateChange etat)
        {
            if (etat == PlayModeStateChange.EnteredPlayMode) { touches.Clear(); Releves.Clear(); }
            else if (etat == PlayModeStateChange.ExitingPlayMode)
            {
                Releves.Clear();
                foreach (var t in touches)
                    if (t.Value is Component c && c) { var r = Lire(c, t.Key.Item2); if (r != null) Releves.Add(r); }
                touches.Clear();
            }
            else if (etat == PlayModeStateChange.EnteredEditMode && Releves.Count > 0)
            {
                foreach (var r in Releves) Preparer(r);
                FenetreGarderReglages.Ouvrir();
            }
        }

        // Pendant le jeu : la valeur finale du champ et où retrouver l'objet une fois le jeu fini.
        static Reglage Lire(Component c, string champ)
        {
            var p = new SerializedObject(c).FindProperty(champ);
            if (p == null || p.propertyType == SerializedPropertyType.ManagedReference) return null;
            object valeur;
            try { valeur = p.boxedValue; } catch { return null; }
            // Un lien vers un objet du jeu n'existe plus après : seuls les liens vers des assets (matériau, courbe, son…) se gardent.
            if (valeur is Object o && o && !EditorUtility.IsPersistent(o)) return null;

            var r = new Reglage
            {
                champ = champ, valeur = valeur, apres = Texte(valeur), type = c.GetType().AssemblyQualifiedName,
                rang = System.Array.IndexOf(c.GetComponents(c.GetType()), c), objet = c.name + " › " + c.GetType().Name + "." + p.displayName,
            };
            // La copie d'un prefab faite pendant le jeu (« Cheval(Clone) ») : le réglage ira dans ce prefab.
            Transform copie = null;
            for (var t = c.transform; t; t = t.parent) if (t.name.EndsWith("(Clone)")) copie = t;
            if (copie)
            {
                r.prefabCopie = copie.name.Substring(0, copie.name.Length - "(Clone)".Length).Trim();
                r.chemin = Chemin(c.transform, copie);
            }
            else
            {
                r.scene = c.gameObject.scene.path;
                r.chemin = Chemin(c.transform, null);
            }
            return r;
        }

        // « Racine#0/Enfant#2/… » : nom et rang parmi les frères (deux objets peuvent avoir le même nom). Sans la racine "jusqua".
        static string Chemin(Transform t, Transform jusqua)
        {
            var parts = new List<string>();
            for (; t && t != jusqua; t = t.parent) parts.Add(t.name + "#" + t.GetSiblingIndex());
            parts.Reverse();
            return string.Join("/", parts);
        }

        static Transform Trouver(IEnumerable<Transform> depart, string chemin)
        {
            if (chemin == "") return null;
            Transform courant = null;
            var candidats = depart;
            foreach (var part in chemin.Split('/'))
            {
                int diese = part.LastIndexOf('#');
                string nom = part.Substring(0, diese);
                int.TryParse(part.Substring(diese + 1), out int rang);
                var liste = candidats.Where(x => x.name == nom).ToList();
                courant = liste.FirstOrDefault(x => x.GetSiblingIndex() == rang) ?? liste.FirstOrDefault();
                if (!courant) return null;
                candidats = courant.Cast<Transform>();
            }
            return courant;
        }

        static string CheminPrefab(string nom)
        {
            foreach (var guid in AssetDatabase.FindAssets(nom + " t:Prefab", new[] { "Assets/Ranch/Prefabs" }))
            {
                string chemin = AssetDatabase.GUIDToAssetPath(guid);
                if (System.IO.Path.GetFileNameWithoutExtension(chemin) == nom) return chemin;
            }
            return null;
        }

        // Le composant dans la scène (hors jeu) ; null si la scène est fermée ou l'objet n'y est plus.
        static Component DansScene(Reglage r)
        {
            var scene = SceneManager.GetSceneByPath(r.scene ?? "");
            if (!scene.IsValid() || !scene.isLoaded) return null;
            var t = Trouver(scene.GetRootGameObjects().Select(g => g.transform), r.chemin);
            return t ? Composant(t.gameObject, r) : null;
        }

        static Component Composant(GameObject go, Reglage r)
        {
            var type = System.Type.GetType(r.type);
            if (type == null) return null;
            var liste = go.GetComponents(type);
            return r.rang >= 0 && r.rang < liste.Length ? liste[r.rang] : null;
        }

        // Hors jeu : la valeur d'avant et les endroits où le garder (par défaut : le prefab d'origine de l'objet, règle « réglé sur son
        // propre prefab » ; la scène si le champ y était déjà réglé à part).
        static void Preparer(Reglage r)
        {
            if (r.prefabCopie != null)
            {
                string chemin = CheminPrefab(r.prefabCopie);
                r.introuvable = chemin == null;
                r.destinations = chemin == null ? new string[0] : new[] { chemin };
                if (chemin != null) r.avant = "(prefab)";
                return;
            }
            var c = DansScene(r);
            if (!c) { r.introuvable = true; return; }
            var p = new SerializedObject(c).FindProperty(r.champ);
            r.avant = p != null ? Texte(p.boxedValue) : "?";
            var liste = new List<string> { Scene };
            Object x = c;
            while ((x = PrefabUtility.GetCorrespondingObjectFromSource(x)) != null) liste.Add(AssetDatabase.GetAssetPath(x));
            r.destinations = liste.ToArray();
            r.destination = p != null && p.prefabOverride ? 0 : liste.Count - 1;
            if (r.avant == r.apres) r.garder = false;
        }

        // Écrit le réglage là où Benjamin l'a choisi. Rend une phrase pour le bilan.
        public static string Appliquer(Reglage r)
        {
            if (r.introuvable || r.destinations.Length == 0) return $"{r.objet} : introuvable, pas gardé";
            string destination = r.destinations[r.destination];
            if (r.prefabCopie != null)
            {
                var racine = PrefabUtility.LoadPrefabContents(destination);
                try
                {
                    var t = r.chemin == "" ? racine.transform : Trouver(racine.transform.Cast<Transform>(), r.chemin);
                    var c = t ? Composant(t.gameObject, r) : null;
                    if (!c) return $"{r.objet} : pas trouvé dans {destination}";
                    var so = new SerializedObject(c);
                    so.FindProperty(r.champ).boxedValue = r.valeur;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    PrefabUtility.SaveAsPrefabAsset(racine, destination);
                }
                finally { PrefabUtility.UnloadPrefabContents(racine); }
                return $"{r.objet} = {r.apres} → {destination}";
            }

            var comp = DansScene(r);
            if (!comp) return $"{r.objet} : la scène ou l'objet n'est plus là";
            var objet = new SerializedObject(comp);
            var prop = objet.FindProperty(r.champ);
            if (prop == null) return $"{r.objet} : champ disparu";
            prop.boxedValue = r.valeur;
            objet.ApplyModifiedProperties();   // garde l'annulation (Ctrl+Z)
            if (destination == Scene)
            {
                EditorSceneManager.MarkSceneDirty(comp.gameObject.scene);
                return $"{r.objet} = {r.apres} → scène (à enregistrer)";
            }
            PrefabUtility.ApplyPropertyOverride(new SerializedObject(comp).FindProperty(r.champ), destination, InteractionMode.UserAction);
            return $"{r.objet} = {r.apres} → {destination}";
        }

        public static string Texte(object v)
        {
            switch (v)
            {
                case null: return "(vide)";
                case float f: return f.ToString("0.###", CultureInfo.InvariantCulture);
                case double d: return d.ToString("0.###", CultureInfo.InvariantCulture);
                case Vector2 v2: return v2.ToString("0.###");
                case Vector3 v3: return v3.ToString("0.###");
                case Vector4 v4: return v4.ToString("0.###");
                case Quaternion q: return q.eulerAngles.ToString("0.#") + "°";
                case Color c: return "#" + ColorUtility.ToHtmlStringRGBA(c);
                case AnimationCurve courbe: return $"courbe ({courbe.length} points)";
                case Object o: return o ? o.name : "(vide)";
                default: return v.ToString();
            }
        }
    }

    public class FenetreGarderReglages : EditorWindow
    {
        Vector2 defilement;
        readonly List<string> bilan = new List<string>();

        [MenuItem("Ranch/Outils/Réglages changés pendant le jeu")]
        public static void Ouvrir()
        {
            var f = GetWindow<FenetreGarderReglages>("Garder les réglages");
            f.bilan.Clear();
            f.minSize = new Vector2(520, 200);
            f.Show();
        }

        void OnGUI()
        {
            var releves = GarderReglages.Releves;
            if (EditorApplication.isPlaying)
            {
                EditorGUILayout.HelpBox("Pendant le jeu, tout ce que tu changes à la main dans l'inspecteur ou la vue Scene est relevé. " +
                                        "En quittant le mode Play, tu choisiras ce que tu gardes.", MessageType.Info);
                return;
            }
            if (releves.Count == 0)
            {
                EditorGUILayout.HelpBox(bilan.Count > 0 ? "C'est fait." : "Rien n'a été changé à la main pendant la dernière partie.", MessageType.Info);
                foreach (var ligne in bilan) EditorGUILayout.LabelField(ligne, EditorStyles.wordWrappedMiniLabel);
                return;
            }
            EditorGUILayout.LabelField("Changé pendant la partie : coche ce que tu gardes, et où.", EditorStyles.boldLabel);
            defilement = EditorGUILayout.BeginScrollView(defilement);
            foreach (var r in releves)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    using (new EditorGUI.DisabledScope(r.introuvable))
                        r.garder = EditorGUILayout.ToggleLeft($"{r.objet} : {r.avant} → {r.apres}", r.garder && !r.introuvable);
                    if (r.introuvable) GUILayout.Label("objet introuvable", EditorStyles.miniLabel, GUILayout.Width(110));
                    else r.destination = EditorGUILayout.Popup(r.destination,
                        r.destinations.Select(d => d == GarderReglages.Scene ? d : "Prefab " + System.IO.Path.GetFileNameWithoutExtension(d)).ToArray(),
                        GUILayout.Width(160));
                }
            }
            EditorGUILayout.EndScrollView();
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Garder ce qui est coché"))
                {
                    bilan.Clear();
                    foreach (var r in releves.Where(x => x.garder)) bilan.Add(GarderReglages.Appliquer(r));
                    foreach (var ligne in bilan) Debug.Log("Ranch, réglage gardé : " + ligne);
                    releves.Clear();
                }
                if (GUILayout.Button("Tout jeter")) releves.Clear();
            }
        }
    }
}
