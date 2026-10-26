using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Migration (relançable : si « ModeleAnime » est déjà dans le prefab, rien n'est touché) : le prefab Chevaux/Cheval, fait de cubes, reçoit
    // le modèle animé du cheval (prefab Chevaux/ChevalModele, voir « Cheval : importer le modèle animé », à lancer avant).
    //  - Les cubes ne sont pas détruits : leurs rendus sont désactivés (le nœud « Modele » reste, actif : AnimationCheval continue de le faire
    //    bouger, ce qui donne au cavalier son tangage et son roulis). Pour revenir en arrière : supprimer « ModeleAnime » et réactiver les
    //    MeshRenderer des cubes (ou restaurer la copie du prefab faite dans Sauvegardes/).
    //  - « ModeleAnime » : une instance du prefab ChevalModele, pivot au sol, face à +Z comme les cubes.
    //  - Le dos et le cavalier suivent l'os du dos (« spine_2 ») : un nœud « DosSelle » posé sur le dos du modèle (champ `dosSelle` de Cheval ;
    //    `positionSelle` passe à zéro : la selle est posée à même le nœud), et les yeux du cavalier (`yeuxCavalier`) sont déplacés dessus,
    //    à 0,88 m au-dessus de la selle comme avant. La selle et le cavalier suivent donc le vrai mouvement du cheval.
    //  - `ChevalAnimation` sur la racine : envoie à l'Animator ce que fait le script Cheval (vitesse, virage, repas, saut, cabrage).
    //  - Les coques de saleté et les plaques de poils ne se créent plus sur des cubes cachés (Salissure, Pelage) : la saleté et le pelage du
    //    cheval ne se voient donc plus pour l'instant (à refaire sur le maillage ; le lavage se joue sans rien voir de la boue).
    // Une copie du prefab d'avant est faite dans Sauvegardes/. Pas lancée seule : à lancer depuis le menu.
    public static partial class ConstructeurScene
    {
        const string CheminChevalModele = "Assets/Ranch/Prefabs/Chevaux/ChevalModele.prefab";
        const float HauteurYeuxAuDessusDeLaSelle = 0.88f;

        [MenuItem("Ranch/Migrations/Cheval : mettre le modèle animé dans le prefab")]
        public static void MettreModeleAnimeDansLeCheval()
        {
            var prefab = TrouverPrefab("Cheval");
            var modele = AssetDatabase.LoadAssetAtPath<GameObject>(CheminChevalModele);
            if (!prefab || !modele)
            {
                Debug.LogError("Ranch : modèle animé du cheval impossible : il manque le prefab Chevaux/Cheval ou Chevaux/ChevalModele " +
                               "(lance d'abord « Ranch > Migrations > Cheval : importer le modèle animé (Quarter Horse) »).");
                return;
            }
            string chemin = AssetDatabase.GetAssetPath(prefab);
            string resultat = "rien";
            string copie = null;
            ModifierPrefab(chemin, contenu =>
            {
                if (contenu.transform.Find("ModeleAnime"))
                {
                    resultat = "le modèle animé est déjà dans le prefab, rien n'est touché";
                    return false;
                }
                var cubes = contenu.transform.Find("Modele");
                var cheval = contenu.GetComponent<Cheval>();
                if (!cubes || !cheval)
                {
                    resultat = "le prefab n'a pas son nœud « Modele » (cubes) ou son script Cheval : rien n'est touché";
                    return false;
                }

                // Copie de sécurité (hors de Assets : Unity ne la voit pas).
                string dossier = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Sauvegardes");
                Directory.CreateDirectory(dossier);
                copie = Path.Combine(dossier, "Cheval-avant-modele-anime.prefab");
                if (!File.Exists(copie)) File.Copy(Path.Combine(Path.GetDirectoryName(Application.dataPath), chemin), copie);

                // 1. Le modèle animé.
                var anime = (GameObject)PrefabUtility.InstantiatePrefab(modele, contenu.transform);
                anime.name = "ModeleAnime";
                anime.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);

                // 2. Les cubes : cachés (rendus coupés), pas détruits.
                int caches = 0;
                foreach (var rendu in cubes.GetComponentsInChildren<MeshRenderer>(true))
                {
                    rendu.enabled = false;
                    caches++;
                }

                // 3. Le dos : la selle et le cavalier suivent l'os « spine_2 ».
                var os = anime.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "spine_2");
                var corps = anime.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(r => r.name == "Corps");
                string dos = "os spine_2 ou maillage « Corps » introuvable : selle et cavalier non déplacés";
                if (os && corps)
                {
                    // Le dessus du dos au-dessus de l'os (pose du FBX = pose de repos) : le plus haut sommet du corps près de lui.
                    float haut = os.position.y;
                    var sommets = corps.sharedMesh.vertices;
                    foreach (var v in sommets)
                    {
                        var m = corps.transform.TransformPoint(v);
                        if (Mathf.Abs(m.x - os.position.x) < 0.1f && Mathf.Abs(m.z - os.position.z) < 0.15f && m.y > haut) haut = m.y;
                    }
                    var pointSelle = new Vector3(os.position.x, haut, os.position.z);

                    var dosSelle = new GameObject("DosSelle").transform;
                    dosSelle.SetParent(os, true);
                    dosSelle.SetPositionAndRotation(pointSelle, contenu.transform.rotation);
                    Lier(cheval, "dosSelle", dosSelle);
                    Regler(cheval, "positionSelle", p => p.vector3Value = Vector3.zero);

                    var yeuxProp = new SerializedObject(cheval).FindProperty("yeuxCavalier");
                    var yeux = yeuxProp != null ? yeuxProp.objectReferenceValue as Transform : null;
                    if (yeux)
                    {
                        yeux.SetParent(os, true);
                        yeux.position = pointSelle + Vector3.up * HauteurYeuxAuDessusDeLaSelle;
                    }
                    dos = $"selle posée sur le dos à {haut:F2} m (os spine_2), yeux du cavalier à {HauteurYeuxAuDessusDeLaSelle} m au-dessus";
                }

                // 4. Ce qui pilote l'Animator d'après le script Cheval.
                var pilote = contenu.GetComponent<ChevalAnimation>();
                if (!pilote) pilote = contenu.AddComponent<ChevalAnimation>();
                Lier(pilote, "animator", anime.GetComponentInChildren<Animator>(true));
                Lier(pilote, "regard", anime.GetComponent<RegardCheval>());

                resultat = $"modèle animé posé ; {caches} cubes cachés ; {dos}";
                return true;
            });
            AssetDatabase.SaveAssets();
            Debug.Log($"Ranch : cheval : {resultat}." + (copie != null ? $" Copie du prefab d'avant : {copie}." : ""));
        }
    }
}
