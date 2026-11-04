using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // L'entrée en Play rapide (Docs/Outils.md « Play rapide », accord de Benjamin le 2026-10-29) : Unity entre en Play SANS recharger les scripts (« Enter Play
    // Mode Options », Disable Domain Reload ; la scène, elle, est rechargée). Gain : le gros de l'attente à chaque Play et à chaque essai du banc.
    // Le risque d'un Play sans rechargement : les variables « static » des scripts gardent leur valeur d'un Play à l'autre (l'argent, la pause, le tutoriel,
    // les listes de bêtes…). Ce fichier les remet donc comme après un rechargement : il relève la valeur de départ de chaque champ static des scripts du jeu
    // (espace de noms Ranch) juste après le chargement des scripts, et la remet à chaque entrée en Play et à chaque retour dans l'éditeur ; les collections
    // en lecture seule (les listes « Tous ») sont vidées. Sauf ce qui vise un asset du projet (ReglagesRanch.Charges : posé par l'OnEnable de l'asset, qu'un
    // Play sans rechargement ne rappelle pas) : gardé. Les méthodes [RuntimeInitializeOnLoadMethod] du jeu tournent toujours, comme avant.
    // « Ranch > Outils > Play rapide (sans rechargement des scripts) » l'active ou le coupe ; activé une fois tout seul, ensuite c'est le menu qui décide.
    [InitializeOnLoad]
    public static class PlayRapide
    {
        const string Menu = "Ranch/Outils/Play rapide (sans rechargement des scripts)";
        const string ClePropose = "Ranch.PlayRapide.ActiveUneFois";

        struct Valeur
        {
            public FieldInfo champ;
            public object depart;
            public bool collectionAVider;
        }

        static readonly List<Valeur> valeurs = new List<Valeur>();

        static PlayRapide()
        {
            Relever();
            EditorApplication.playModeStateChanged += etat =>
            {
                if (!Actif) return;
                if (etat == PlayModeStateChange.ExitingEditMode || etat == PlayModeStateChange.EnteredEditMode) Remettre();
            };
            // Activé une fois (accord de Benjamin) ; ensuite, seulement par le menu.
            if (!EditorPrefs.GetBool(ClePropose, false))
            {
                EditorPrefs.SetBool(ClePropose, true);
                Regler(true);
            }
        }

        static bool Actif => EditorSettings.enterPlayModeOptionsEnabled && (EditorSettings.enterPlayModeOptions & EnterPlayModeOptions.DisableDomainReload) != 0;

        static void Regler(bool oui)
        {
            EditorSettings.enterPlayModeOptionsEnabled = oui;
            EditorSettings.enterPlayModeOptions = oui ? EnterPlayModeOptions.DisableDomainReload : EnterPlayModeOptions.None;
            Debug.Log(oui ? $"Ranch : Play rapide activé (sans rechargement des scripts ; {valeurs.Count} variables static remises à zéro à chaque Play). Menu « {Menu} » pour le couper."
                          : "Ranch : Play rapide coupé (Unity recharge les scripts à chaque Play, comme avant).");
        }

        [MenuItem(Menu)]
        static void Basculer() => Regler(!Actif);

        [MenuItem(Menu, true)]
        static bool Coche()
        {
            UnityEditor.Menu.SetChecked(Menu, Actif);
            return true;
        }

        // Les champs static des types du jeu (Ranch, Ranch.Tests ; pas les outils de l'éditeur ni les types génériques), et leur valeur juste après le chargement.
        static void Relever()
        {
            valeurs.Clear();
            var assembly = typeof(Ranch.Cheval).Assembly;
            foreach (var type in assembly.GetTypes())
            {
                if (type.Namespace == null || !type.Namespace.StartsWith("Ranch") || type.ContainsGenericParameters) continue;
                foreach (var champ in type.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                {
                    if (champ.IsLiteral) continue;
                    object depart;
                    try { depart = champ.GetValue(null); }
                    catch { continue; }
                    bool aVider = depart != null && !(depart is Object) && !(depart is System.Array) && (depart is ICollection || depart.GetType().GetMethod("Clear", System.Type.EmptyTypes) != null);
                    // Lecture seule et pas une collection (tables de couleurs, tampons, délégués constants) : rien à remettre.
                    if (champ.IsInitOnly && !aVider) continue;
                    valeurs.Add(new Valeur { champ = champ, depart = depart, collectionAVider = aVider });
                }
            }
        }

        static void Remettre()
        {
            int erreurs = 0;
            foreach (var v in valeurs)
            {
                try
                {
                    // Un asset du projet (ReglagesRanch.Charges, posé par son OnEnable au chargement de l'asset) : il vit hors du Play et un rechargement le
                    // reposerait aussitôt (OnEnable de l'asset) ; sans rechargement, personne ne le repose : on le garde.
                    if (v.champ.GetValue(null) is Object o && o && EditorUtility.IsPersistent(o)) continue;
                    if (!v.champ.IsInitOnly) v.champ.SetValue(null, v.depart);
                    if (v.collectionAVider) v.depart.GetType().GetMethod("Clear", System.Type.EmptyTypes)?.Invoke(v.depart, null);
                }
                catch { erreurs++; }
            }
            if (erreurs > 0) Debug.LogWarning($"Ranch : Play rapide : {erreurs} variable(s) static n'ont pas pu être remises à zéro.");
        }
    }
}
