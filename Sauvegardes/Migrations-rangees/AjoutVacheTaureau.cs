using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Les prefabs Vache et Taureau (Prefabs/Animaux), séparés du prefab Bovin : deux copies indépendantes, chacune avec son
    // sexe et ses propres réglages (poids, croissance, faim, soif, foin par minute, gestation) sur son prefab. Les trois
    // prefabs (Bovin, Vache, Taureau) reçoivent le lien vers les deux autres : les naissances, le marché, la sauvegarde et
    // le tutoriel instancient le prefab du bon sexe.
    // On peut la relancer : un prefab Vache ou Taureau qui existe déjà est laissé tel quel (ses valeurs ne sont jamais
    // écrasées), seuls les liens manquants sont posés. Le prefab Bovin (et les bêtes déjà posées dans les scènes) ne garde
    // que des valeurs de vache : ses champs encore à 0 reçoivent celles du prefab Vache.
    public static partial class ConstructeurScene
    {
        // Valeurs de départ d'un prefab créé (celles des anciens réglages globaux, le 2026-10-19). Le taureau a 750 kg
        // de poids max, une faim ×1,2 (225 s ÷ 1,2 = 187,5 s) et donc 26,7 × 1,2 kg de foin par minute.
        static readonly (string champ, float vache, float taureau)[] ValeursBovins =
        {
            ("poidsNaissance", 60f, 60f),
            ("poidsAdulteDepart", 250f, 250f),
            ("poidsMax", 600f, 750f),
            ("minutesCroissance", 3.3f, 3.3f),
            ("secondesFaimPleineAVide", 225f, 187.5f),
            ("secondesSoifPleineAVide", 300f, 300f),
            ("kgFoinParMinute", 26.7f, 32.04f),
            ("minutesGestation", 1.1f, 1.1f),
            ("minutesRepos", 5f, 5f),
            ("prixAchatAdulte", 2000f, 3100f),
            ("prixKgAbattoir", 1f, 1.2f),
            ("prixKgBoucher", 2f, 2.5f),
        };

        public static void AjouterVacheEtTaureau()
        {
            var bovin = TrouverPrefab("Bovin");
            if (!bovin || !bovin.GetComponent<Bovin>())
            {
                Debug.LogWarning("Ranch : le prefab Bovin est introuvable (Prefabs/Animaux/Bovin) : vache et taureau non créés.");
                return;
            }
            string cheminBovin = AssetDatabase.GetAssetPath(bovin);
            string dossier = Path.GetDirectoryName(cheminBovin).Replace('\\', '/');
            var faits = new List<string>();
            foreach (var (nom, taureau) in new[] { ("Vache", false), ("Taureau", true) })
            {
                if (TrouverPrefab(nom)) continue;
                string chemin = $"{dossier}/{nom}.prefab";
                if (!AssetDatabase.CopyAsset(cheminBovin, chemin))
                {
                    Debug.LogError($"Ranch : la copie du prefab Bovin vers {chemin} a échoué.");
                    continue;
                }
                AssetDatabase.ImportAsset(chemin);
                DonnerSesReglages(AssetDatabase.LoadAssetAtPath<GameObject>(chemin).GetComponent<Bovin>(), taureau);
                faits.Add($"{nom} créé");
            }

            var vache = TrouverPrefab("Vache")?.GetComponent<Bovin>();
            var leTaureau = TrouverPrefab("Taureau")?.GetComponent<Bovin>();
            if (vache && leTaureau)
            {
                foreach (var bete in new[] { bovin.GetComponent<Bovin>(), vache, leTaureau })
                    if (LierLesDeuxSexes(bete, vache, leTaureau)) faits.Add($"liens posés sur {bete.name}");
                if (CompleterBovin(bovin.GetComponent<Bovin>(), vache)) faits.Add("valeurs manquantes du prefab Bovin (celles de la vache)");

                // Le prefab Veau (les prix d'un veau), créé s'il manque, puis lié aux trois prefabs.
                var prefabVeau = TrouverPrefab("Veau");
                if (!prefabVeau)
                {
                    var racine = new GameObject("Veau");
                    racine.AddComponent<Veau>();
                    prefabVeau = PrefabUtility.SaveAsPrefabAsset(racine, $"{dossier}/Veau.prefab");
                    Object.DestroyImmediate(racine);
                    faits.Add("Veau créé (prix du veau : 300 / 150 € femelle, 500 / 250 € mâle)");
                }
                var veau = prefabVeau ? prefabVeau.GetComponent<Veau>() : null;
                if (veau)
                    foreach (var bete in new[] { bovin.GetComponent<Bovin>(), vache, leTaureau })
                    {
                        var objet = new SerializedObject(bete);
                        var champ = objet.FindProperty("veau");
                        if (champ.objectReferenceValue) continue;
                        champ.objectReferenceValue = veau;
                        objet.ApplyModifiedPropertiesWithoutUndo();
                        EditorUtility.SetDirty(bete.gameObject);
                        faits.Add($"prix du veau liés sur {bete.name}");
                    }
            }

            AssetDatabase.SaveAssets();
            Debug.Log(faits.Count == 0
                ? "Ranch : les prefabs Vache et Taureau existent déjà et sont liés, rien n'est touché."
                : $"Ranch : {string.Join(", ", faits)}.");
        }

        // Pose le sexe et les réglages de départ de cette bête.
        static void DonnerSesReglages(Bovin copie, bool taureau)
        {
            var objet = new SerializedObject(copie);
            objet.FindProperty("sexe").intValue = (int)(taureau ? Bovin.Sexe.Taureau : Bovin.Sexe.Vache);
            foreach (var (champ, vache, valeurTaureau) in ValeursBovins)
            {
                var propriete = objet.FindProperty(champ);
                float valeur = taureau ? valeurTaureau : vache;
                if (propriete.propertyType == SerializedPropertyType.Integer) propriete.intValue = Mathf.RoundToInt(valeur);
                else propriete.floatValue = valeur;
            }
            objet.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(copie.gameObject);
        }

        // Le prefab Bovin d'origine avait ses champs à 0 (« réglage global ») : il prend les valeurs du prefab Vache.
        static bool CompleterBovin(Bovin bovin, Bovin vache)
        {
            var objet = new SerializedObject(bovin);
            var source = new SerializedObject(vache);
            bool change = false;
            foreach (var (champ, _, _) in ValeursBovins)
            {
                var propriete = objet.FindProperty(champ);
                var depart = source.FindProperty(champ);
                if (propriete.propertyType == SerializedPropertyType.Integer)
                {
                    if (propriete.intValue > 0) continue;
                    propriete.intValue = depart.intValue;
                }
                else
                {
                    if (propriete.floatValue > 0f) continue;
                    propriete.floatValue = depart.floatValue;
                }
                change = true;
            }
            if (!change) return false;
            objet.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(bovin.gameObject);
            return true;
        }

        // Les liens « Modele Vache » et « Modele Taureau » de cette bête (seulement ceux qui sont vides).
        static bool LierLesDeuxSexes(Bovin bete, Bovin vache, Bovin taureau)
        {
            var objet = new SerializedObject(bete);
            var champVache = objet.FindProperty("modeleVache");
            var champTaureau = objet.FindProperty("modeleTaureau");
            if (champVache.objectReferenceValue && champTaureau.objectReferenceValue) return false;
            if (!champVache.objectReferenceValue) champVache.objectReferenceValue = vache;
            if (!champTaureau.objectReferenceValue) champTaureau.objectReferenceValue = taureau;
            objet.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(bete.gameObject);
            return true;
        }
    }
}
