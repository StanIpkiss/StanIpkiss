using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // L'ARME DE POING (2026-11-30, Docs/Armes.md) :
    //  - « Créer le prefab du pistolet » : Prefabs/Objets/Pistolet (créé une fois, jamais écrasé) à partir du M1911 du pack « Low Poly
    //    Weapons VOL.1 » : le modèle tourné canon vers +Z, la CROSSE à l'origine (là où est la main), le bout du canon (« Bouche »), la
    //    hauteur des organes de visée, une boîte pour le reprendre posé, son image d'inventaire ; relié dans ReglagesRanch.prefabPistolet
    //    s'il est vide ;
    //  - « TOUT LANCER : l'arme de poing » : la scène Essais/Arme (faite une fois, puis rouverte), Play ; le pistolet est donné en main
    //    (EssaiArme) ; des cibles à 10, 20 et 40 m, trois habitants qui se promènent (ça tue : « Relever tout le monde » dans l'onglet
    //    « Arme » de [F8]) ; le journal Logs/Tests/arme.txt.
    public static partial class ConstructeurScene
    {
        const string PrefabPistolet = "Pistolet";
        const string ModeleM1911 = "Assets/Low Poly Weapons VOL.1/Prefabs/M1911.prefab";
        const string CheminEssaiArme = "Assets/Ranch/Scenes/Essais/Arme.unity";
        // À la hanche, à droite, un peu bas (par rapport à la caméra).
        static readonly Vector3 PistoletEnMain = new Vector3(0.17f, -0.19f, 0.36f);

        [OutilRanch("Ranch/Objets/Créer le prefab du pistolet")]
        public static void CreerPrefabPistolet() => PrefabPistoletPret(true);

        // Le prefab (créé s'il manque), relié dans les réglages s'ils n'en ont pas. Null si le modèle du pack manque.
        static GameObject PrefabPistoletPret(bool montrer)
        {
            bool existait = TrouverPrefab(PrefabPistolet);
            if (!existait && !AssetDatabase.LoadAssetAtPath<GameObject>(ModeleM1911))
            {
                Debug.LogError($"Ranch : pas de modèle « {ModeleM1911} » (le pack Low Poly Weapons VOL.1) : pas de pistolet.");
                return null;
            }
            var prefab = PrefabModele(PrefabPistolet, ConstruireModelePistolet, DossierObjets);
            AssetDatabase.SaveAssets();
            var reglages = ChargerOuCreerReglages();
            if (reglages && !reglages.prefabPistolet && prefab)
            {
                reglages.prefabPistolet = prefab.GetComponent<Pistolet>();
                EditorUtility.SetDirty(reglages);
                AssetDatabase.SaveAssetIfDirty(reglages);
                Debug.Log("Ranch : le pistolet est relié dans les réglages (ReglagesRanch > Armes > Prefab Pistolet).");
            }
            if (montrer)
            {
                Selection.activeObject = prefab;
                EditorGUIUtility.PingObject(prefab);
                Debug.Log(existait ? "Ranch : le prefab Pistolet existe déjà, il n'est pas touché." : $"Ranch : prefab Pistolet créé dans {DossierPrefabs}/{DossierObjets}.");
            }
            return prefab;
        }

        static Transform ConstruireModelePistolet()
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(ModeleM1911);
            var racine = new GameObject(PrefabPistolet);
            var modele = Object.Instantiate(source);
            modele.name = "Modele";
            modele.transform.SetParent(racine.transform, false);
            // le canon du M1911 est vers −Z (le chien, « Hammer », est vers +Z) : demi-tour, le canon vers +Z
            modele.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            foreach (var c in modele.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            foreach (var r in modele.GetComponentsInChildren<Rigidbody>(true)) Object.DestroyImmediate(r);
            foreach (var c in modele.GetComponentsInChildren<Camera>(true)) Object.DestroyImmediate(c);
            foreach (var l in modele.GetComponentsInChildren<Light>(true)) Object.DestroyImmediate(l);

            var bornes = BornesLocales(racine.transform);
            // vérification : le chien doit être à l'arrière (z bas) ; sinon le modèle était dans l'autre sens
            var chien = TrouverEnfant(modele.transform, "Hammer");
            if (chien && racine.transform.InverseTransformPoint(chien.position).z > bornes.center.z)
            {
                modele.transform.localRotation = Quaternion.identity;
                bornes = BornesLocales(racine.transform);
                Debug.Log("Ranch : pistolet : le modèle était déjà canon vers +Z (pas de demi-tour).");
            }
            // une taille de vraie arme (environ 21 cm), si le pack n'est pas à l'échelle
            if (bornes.size.z < 0.12f || bornes.size.z > 0.4f)
            {
                float facteur = 0.21f / Mathf.Max(0.001f, bornes.size.z);
                modele.transform.localScale *= facteur;
                Debug.Log($"Ranch : pistolet : le modèle faisait {bornes.size.z * 100f:0} cm de long : mis à 21 cm (× {facteur:0.###}).");
                bornes = BornesLocales(racine.transform);
            }
            // la CROSSE à l'origine (là où la main la tient) : en bas et à l'arrière
            Vector3 crosse = new Vector3(bornes.center.x, bornes.min.y + 0.42f * bornes.size.y, bornes.min.z + 0.2f * bornes.size.z);
            modele.transform.localPosition -= crosse;
            bornes.center -= crosse;
            Debug.Log($"Ranch : pistolet : {bornes.size.x * 100f:0} × {bornes.size.y * 100f:0} × {bornes.size.z * 100f:0} cm (largeur, hauteur, longueur).");

            var bouche = Vide("Bouche", racine.transform, new Vector3(bornes.center.x, bornes.max.y - 0.22f * bornes.size.y, bornes.max.z));
            var prise = racine.AddComponent<BoxCollider>();
            prise.center = bornes.center;
            prise.size = bornes.size + Vector3.one * 0.02f;
            racine.AddComponent<PriseEnMain>();
            var pistolet = racine.AddComponent<Pistolet>();
            Lier(pistolet, "bouche", bouche);
            Lier(pistolet, "prise", prise);
            Regler(pistolet, "hauteurMire", p => p.floatValue = bornes.max.y);
            Regler(pistolet, "positionEnMain", p => p.vector3Value = PistoletEnMain);
            Lier(pistolet, "image", Photographier(racine, PrefabPistolet, copie => copie.transform.rotation = Quaternion.Euler(0f, 90f, 0f)));
            return racine.transform;
        }

        // La boîte de tous les maillages, dans le repère de « racine » (les coins de chaque maillage, tournés avec lui).
        static Bounds BornesLocales(Transform racine)
        {
            bool premier = true;
            var b = new Bounds();
            foreach (var mf in racine.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!mf.sharedMesh) continue;
                var m = mf.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var coin = m.center + Vector3.Scale(m.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var p = racine.InverseTransformPoint(mf.transform.TransformPoint(coin));
                    if (premier) { b = new Bounds(p, Vector3.zero); premier = false; }
                    else b.Encapsulate(p);
                }
            }
            return b;
        }

        static Transform TrouverEnfant(Transform t, string nom)
        {
            foreach (var e in t.GetComponentsInChildren<Transform>(true)) if (e.name == nom) return e;
            return null;
        }

        // ───── La scène d'essai ─────

        [OutilRanch("Ranch/Essais/TOUT LANCER : l'arme de poing")]
        static void ToutLancerArme()
        {
            if (ApresLePlay(ToutLancerArme)) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (!PrefabPistoletPret(false)) return;
            if (File.Exists(CheminEssaiArme)) EditorSceneManager.OpenScene(CheminEssaiArme);
            else if (!ConstruireEssaiArme()) return;
            var essai = Object.FindAnyObjectByType<EssaiArme>();
            if (essai) Selection.activeGameObject = essai.gameObject;
            Debug.Log("Ranch : essai de l'arme : Play. Le pistolet est en main (case 1) : clic droit viser, clic gauche tirer, [R] recharger. " +
                      "Onglet « Arme » de [F8], journal Logs/Tests/arme.txt.");
            EditorApplication.EnterPlaymode();
        }

        [OutilRanch("Ranch/Essais/Refaire la scène de l'arme de poing")]
        static void RefaireEssaiArme()
        {
            if (ApresLePlay(RefaireEssaiArme)) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (!PrefabPistoletPret(false)) return;
            ConstruireEssaiArme();
        }

        static bool ConstruireEssaiArme()
        {
            var promeneur = TrouverPrefab("PromeneurResidences");
            if (!promeneur)
            {
                Debug.LogError("Scène d'essai de l'arme : pas de prefab PromeneurResidences (Ranch > PNJ > Créer le prefab PromeneurResidences).");
                return false;
            }
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var reglages = ChargerOuCreerReglages();
            var m = CreerMateriaux();
            ConstruireEnvironnement(m, m.terre);

            var temps = new GameObject("Temps").AddComponent<Temps>();
            Lier(temps, "reglages", reglages);
            ConstruireJourNuit(reglages, temps);
            ConstruireAffichageHeure(temps);

            // le joueur (au sud, regard vers le nord : les cibles devant lui) et son interface
            ConstruireJoueur(m, reglages, new Vector3(0f, 0.05f, -20f), out _, out var mains, out var interaction);
            var interfaceJeu = ConstruireInterface(reglages, out var canvas);
            ConstruireInventaireJoueur(m, reglages, canvas, mains, interfaceJeu);
            ConstruirePoseObjets(m, reglages, mains, interfaceJeu, interaction);
            Lier(interaction, "interfaceJeu", interfaceJeu);

            // un pistolet posé à côté de lui (un modèle pour en créer d'autres ; [E] le reprend)
            var prefab = TrouverPrefab(PrefabPistolet);
            if (prefab)
            {
                var pose = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                pose.transform.SetPositionAndRotation(new Vector3(1.2f, 0.05f, -19f), Quaternion.Euler(0f, 90f, 90f));
            }

            // les cibles : à 10, 20 et 40 m du joueur, face à lui
            var cibles = new[]
            {
                Cible(m, "Cible 10 m", new Vector3(-2f, 0f, -10f)),
                Cible(m, "Cible 20 m", new Vector3(2f, 0f, 0f)),
                Cible(m, "Cible 40 m", new Vector3(0f, 0f, 20f)),
            };

            // trois habitants qui se promènent à côté des cibles (ça tue : « Relever tout le monde » dans [F8] > Arme)
            Temoin(scene, promeneur, "Habitant peureux", new Vector3(-14f, 0f, 4f), 50, 90, 20);
            Temoin(scene, promeneur, "Habitant dur", new Vector3(14f, 0f, 2f), 70, 10, 90);
            Temoin(scene, promeneur, "Habitant tranquille", new Vector3(10f, 0f, 22f), 40, 40, 40);

            var essai = new GameObject("Essai de l'arme").AddComponent<EssaiArme>();
            var so = new SerializedObject(essai);
            var liste = so.FindProperty("cibles");
            liste.arraySize = cibles.Length;
            for (int i = 0; i < cibles.Length; i++) liste.GetArrayElementAtIndex(i).objectReferenceValue = cibles[i];
            so.ApplyModifiedPropertiesWithoutUndo();

            Directory.CreateDirectory(Path.GetDirectoryName(CheminEssaiArme));
            EditorSceneManager.SaveScene(scene, CheminEssaiArme);
            Selection.activeGameObject = essai.gameObject;
            Debug.Log($"Scène d'essai de l'arme : {CheminEssaiArme}.");
            return true;
        }

        // Une cible : un panneau clair sur un poteau, un rond rouge au centre ; son repère est au centre du panneau, l'avant vers le joueur.
        static Transform Cible(Materiaux m, string nom, Vector3 pied)
        {
            var bois = m.boisPeint ? m.boisPeint : m.boisSombre;
            var poteau = Bloc(PrimitiveType.Cube, $"{nom} (poteau)", null, pied + new Vector3(0f, 0.7f, 0.06f), new Vector3(0.08f, 1.4f, 0.08f), m.boisSombre);
            var panneau = Bloc(PrimitiveType.Cube, nom, null, pied + new Vector3(0f, 1.45f, 0f), new Vector3(0.7f, 0.9f, 0.04f), MateriauExistant("CibleBlanche", new Color(0.92f, 0.9f, 0.84f)));
            panneau.transform.rotation = Quaternion.identity;   // face au sud (le joueur)
            // (un rond de 14 cm : son échelle compense celle du panneau, 0,7 × 0,9 × 0,04)
            var centre = Bloc(PrimitiveType.Cylinder, "Centre", panneau.transform, new Vector3(0f, 0f, -0.55f), new Vector3(0.14f / 0.7f, 0.05f, 0.14f / 0.9f), MateriauExistant("CibleRouge", new Color(0.75f, 0.12f, 0.1f)), false);
            centre.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            poteau.transform.SetParent(panneau.transform, true);
            return panneau.transform;
        }
    }
}
