#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Ranch
{
    // Le personnage d'une fiche mis sur le prefab de son PNJ (2026-11-10, Benjamin : « pourquoi ça ne se fait pas automatiquement quand
    // je fais Terminer ? »). Le créateur a une liste « Pour : » (les prefabs de Prefabs/NPC) ; « Terminer » appelle Appliquer :
    //  - dans le prefab (ProfilPnj.porteur) : un corps « Apparence » (PnjModulaire imbriqué) avec la fiche, posé aux pieds ; les rendus de
    //    l'ancienne capsule cachés (son collider et son rôle restent : il se vise, achète, vend comme avant) ; s'il y est déjà, seule la
    //    fiche change ;
    //  - une seule fiche par prefab : une autre fiche qui visait ce prefab ne le vise plus ;
    //  - copie du prefab avant la première fois (Sauvegardes/<prefab>-avant-apparence.prefab).
    // Ensuite le PNJ lit sa fiche en direct : retoucher la fiche le change partout. Éditeur seulement (aussi en Play, dans le créateur).
    public static class HabillagePrefab
    {
        public const string DossierPnj = "Assets/Ranch/Prefabs/NPC";
        const string CheminCorps = "Assets/_Sandbox/VieDesPnj/Prefabs/PnjModulaire.prefab";
        const string NomApparence = "Apparence";

        // Les PNJ qui peuvent porter un personnage : les prefabs de Prefabs/NPC.
        public static List<GameObject> Porteurs()
        {
            var liste = new List<GameObject>();
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { DossierPnj }))
            {
                var p = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                if (p) liste.Add(p);
            }
            liste.Sort((a, b) => string.Compare(a.name, b.name, System.StringComparison.CurrentCultureIgnoreCase));
            return liste;
        }

        public static void Appliquer(ProfilPnj fiche)
        {
            if (!fiche || !fiche.porteur) return;
            var corps = AssetDatabase.LoadAssetAtPath<GameObject>(CheminCorps);
            string chemin = AssetDatabase.GetAssetPath(fiche.porteur);
            if (!corps || string.IsNullOrEmpty(chemin)) { Debug.LogError($"Créateur : {CheminCorps} ou le prefab de « {fiche.nom} » introuvable."); return; }

            // une seule fiche par prefab
            foreach (var guid in AssetDatabase.FindAssets("t:ProfilPnj", new[] { ProfilPnj.Dossier }))
            {
                var autre = AssetDatabase.LoadAssetAtPath<ProfilPnj>(AssetDatabase.GUIDToAssetPath(guid));
                if (!autre || autre == fiche || autre.porteur != fiche.porteur) continue;
                autre.porteur = null;
                EditorUtility.SetDirty(autre);
                AssetDatabase.SaveAssetIfDirty(autre);
            }

            var contenu = PrefabUtility.LoadPrefabContents(chemin);
            try
            {
                var apparence = contenu.transform.Find(NomApparence);
                if (!apparence)
                {
                    Directory.CreateDirectory("Sauvegardes");
                    File.Copy(chemin, $"Sauvegardes/{Path.GetFileNameWithoutExtension(chemin)}-avant-apparence.prefab", true);
                    var nouveau = (GameObject)PrefabUtility.InstantiatePrefab(corps, contenu.transform);
                    nouveau.name = NomApparence;
                    nouveau.transform.localPosition = Vector3.zero;
                    nouveau.transform.localRotation = Quaternion.identity;
                    nouveau.transform.localScale = Vector3.one;
                    apparence = nouveau.transform;
                    foreach (var r in contenu.GetComponentsInChildren<Renderer>(true))
                        if (!r.transform.IsChildOf(apparence)) r.enabled = false;
                }
                var ap = apparence.GetComponent<ApparencePnj>();
                if (!ap) { Debug.LogError($"Créateur : « {NomApparence} » de {fiche.porteur.name} n'a pas d'ApparencePnj."); return; }
                var so = new SerializedObject(ap);
                so.FindProperty("profil").objectReferenceValue = fiche;
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(contenu, chemin);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contenu);
            }
            Debug.Log($"Créateur : « {fiche.nom} » est l'apparence du prefab {fiche.porteur.name} (tous les PNJ qui en viennent).", fiche.porteur);
        }
    }
}
#endif
