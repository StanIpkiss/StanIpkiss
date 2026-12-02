using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // L'ÉLEVEUR DE CHEVAUX de la carte principale (2026-12-02, Docs/BoucleJouable.md ; Benjamin : « je le place moi-même ») : comme le marché
    // aux bêtes (PoserMarcheBetesCarte : mêmes briques) :
    //  - le prefab Prefabs/NPC/PnjEleveurChevaux, créé la première fois (jamais écrasé) : copie d'un marchand (corps, VendeurMenu, horaires),
    //    sa boutique = EleveurChevaux (l'écurie, les chevaux par race) ;
    //  - sa fiche CreatorPersonnages/EleveurChevaux (apparence au hasard, à retoucher dans le créateur) et son dialogue de base ;
    //  - « Ranch > PNJ > Poser l'éleveur de chevaux ici » : sur l'objet sélectionné, sinon au centre de la vue Scene ; copie de la scène avant.
    public static partial class ConstructeurScene
    {
        const string PrefabEleveurChevaux = "Assets/Ranch/Prefabs/NPC/PnjEleveurChevaux.prefab";
        const string FicheEleveurChevaux = "Assets/Ranch/CreatorPersonnages/EleveurChevaux.asset";
        const string GrapheEleveurChevaux = "Assets/_Sandbox/VieDesPnj/Dialogues/Graphes/EleveurChevaux.asset";
        const string SauvegardeAvantEleveur = "Sauvegardes/CartePrincipale-avant-eleveur-chevaux.unity";

        [OutilRanch("Ranch/PNJ/Poser l'éleveur de chevaux ici (objet sélectionné ou centre de la vue, carte principale)")]
        public static void PoserEleveurChevauxCarte()
        {
            if (!SceneCartePrincipale("Éleveur de chevaux", out var scene)) return;
            foreach (var e in Object.FindObjectsByType<EleveurChevaux>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (e.gameObject.scene == scene)
                {
                    MontrerDejaPose("Éleveur de chevaux", e.gameObject);
                    return;
                }
            var prefab = PrefabDeLEleveurDeChevaux();
            if (!prefab) return;
            var eleveur = PoserMarchandIci(scene, prefab, "Éleveur de chevaux", SauvegardeAvantEleveur, "Éleveur de chevaux");
            if (!eleveur) return;
            Debug.Log("Éleveur de chevaux : posé. Il vend l'écurie (livrée au stock de ton terrain, posée depuis le PC) et les chevaux (livrés dans " +
                      "un box libre de ton écurie). Enregistrer la scène (Ctrl+S).", eleveur);
        }

        // ───── LA CARRIÈRE PUBLIQUE (2026-12-02, Benjamin : « on peut en acheter chez l'éleveur, et aussi utiliser une carrière publique ») :
        // le prefab Prefabs/Chevaux/Carriere posé sur l'objet sélectionné (sinon au centre de la vue Scene), sur le sol ; copie de la scène
        // avant ; à tourner et déplacer à la main. Les séances se font dans la carrière la plus proche du cheval. ─────
        [OutilRanch("Ranch/PNJ/Poser une carrière publique ici (objet sélectionné ou centre de la vue, carte principale)")]
        public static void PoserCarrierePublique()
        {
            const string quoi = "Carrière publique";
            if (!SceneCartePrincipale(quoi, out var scene)) return;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Ranch/Prefabs/Chevaux/Carriere.prefab");
            if (!prefab) { Debug.LogError($"{quoi} : prefab Prefabs/Chevaux/Carriere introuvable."); return; }
            var vueScene = SceneView.lastActiveSceneView;
            Vector3 ici;
            if (Selection.activeTransform && Selection.activeTransform.gameObject.scene == scene) ici = Selection.activeTransform.position;
            else if (vueScene) ici = vueScene.pivot;
            else { Debug.LogError($"{quoi} : sélectionner un objet dans la scène (ou ouvrir la vue Scene) pour dire où la poser."); return; }
            ici = Sol(ici);
            if (!string.IsNullOrEmpty(scene.path) && System.IO.File.Exists(scene.path))
            {
                System.IO.Directory.CreateDirectory("Sauvegardes");
                System.IO.File.Copy(scene.path, "Sauvegardes/CartePrincipale-avant-carriere-publique.unity", true);
            }
            var carriere = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            carriere.transform.position = ici;
            carriere.name = "Carrière publique";
            Undo.RegisterCreatedObjectUndo(carriere, quoi);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
            Selection.activeGameObject = carriere;
            if (vueScene) vueScene.Frame(new Bounds(ici, Vector3.one * 50f), false);
            Debug.Log($"{quoi} : posée à {ici} (copie de la scène avant : Sauvegardes/CartePrincipale-avant-carriere-publique.unity). Tourne-la et déplace-la à la main, puis Ctrl+S.", carriere);
        }

        // ───── TOUT AUTOUR DE LA CARRIÈRE PUBLIQUE (2026-12-02, Benjamin : « tu peux mettre l'éleveur etc. ici », sa carrière publique
        // posée à côté des terrains de sport) : l'éleveur et les deux acheteurs le long du grand côté de la carrière (celui tourné vers la
        // vue Scene), à 3 m de sa clôture, tournés vers elle ; ceux déjà posés sont déplacés là. Une copie de la scène avant. ─────
        [OutilRanch("Ranch/PNJ/Poser l'éleveur et les acheteurs autour de la carrière publique (carte principale)")]
        public static void PoserChevauxAutourDeLaCarriere()
        {
            const string quoi = "Éleveur et acheteurs autour de la carrière";
            if (!SceneCartePrincipale(quoi, out var scene)) return;
            GameObject carriere = GameObject.Find("Carrière publique");
            if (!carriere)
                foreach (var c in Object.FindObjectsByType<Carriere>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                    if (c.gameObject.scene == scene && !c.GetComponentInParent<CarriereAchetee>()) { carriere = c.gameObject; break; }
            if (!carriere) { Debug.LogError($"{quoi} : pas de carrière publique dans la scène (« Poser une carrière publique ici » d'abord)."); return; }

            // l'emprise de la carrière (ses maillages), dans son repère
            Deplacable.EmpriseDe(carriere, out var centre, out var taille);
            var t = carriere.transform;
            bool longX = taille.x >= taille.y;
            // le grand côté tourné vers la vue Scene (sinon le côté +Z / +X)
            var vue = SceneView.lastActiveSceneView;
            Vector3 versVue = vue ? vue.camera.transform.position - t.TransformPoint(new Vector3(centre.x, 0f, centre.y)) : t.forward;
            Vector3 axeCote = longX ? t.forward : t.right;   // perpendiculaire au grand côté
            float signe = Vector3.Dot(versVue, axeCote) >= 0f ? 1f : -1f;
            float demiCote = (longX ? taille.y : taille.x) / 2f + 3f, demiLong = (longX ? taille.x : taille.y) / 2f;
            Vector3 axeLong = longX ? t.right : t.forward;
            Vector3 milieu = t.TransformPoint(new Vector3(centre.x, 0f, centre.y)) + axeCote * signe * demiCote;

            var places = new (System.Func<GameObject> prefab, string nom, System.Func<GameObject> deja, float decalage)[]
            {
                (PrefabDeLEleveurDeChevaux, "Éleveur de chevaux", () => DejaPose<EleveurChevaux>(scene, null), -demiLong * 0.6f),
                (() => PrefabAcheteur(AcheteurChevaux.Profil.Competition), "Acheteur de chevaux de compétition", () => DejaPose<AcheteurChevaux>(scene, AcheteurChevaux.Profil.Competition), 0f),
                (() => PrefabAcheteur(AcheteurChevaux.Profil.Particulier), "Acheteur de chevaux de particulier", () => DejaPose<AcheteurChevaux>(scene, AcheteurChevaux.Profil.Particulier), demiLong * 0.6f),
            };
            var faits = new List<string>();
            foreach (var (prefab, nom, deja, decalage) in places)
            {
                Vector3 ici = Sol(milieu + axeLong * decalage);
                Vector3 regarde = -axeCote * signe;
                var existant = deja();
                if (existant)
                {
                    Undo.RecordObject(existant.transform, quoi);
                    existant.transform.SetPositionAndRotation(ici, Quaternion.LookRotation(regarde));
                    faits.Add($"{nom} déplacé");
                    continue;
                }
                var p = prefab();
                if (!p) continue;
                if (PoserMarchandA(scene, p, nom, "Sauvegardes/CartePrincipale-avant-chevaux-carriere.unity", quoi, ici, regarde, "au bord de la carrière publique")) faits.Add($"{nom} posé");
            }
            EditorSceneManager.MarkSceneDirty(scene);
            Selection.activeGameObject = carriere;
            Debug.Log($"{quoi} : {string.Join(", ", faits)}. Enregistrer la scène (Ctrl+S).", carriere);
        }

        // Un marchand de ce genre déjà dans la scène (sa racine), sinon null.
        static GameObject DejaPose<T>(UnityEngine.SceneManagement.Scene scene, AcheteurChevaux.Profil? profil) where T : MenuPnj
        {
            foreach (var m in Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (m.gameObject.scene != scene) continue;
                if (profil.HasValue && m is AcheteurChevaux a && a.ProfilRecherche != profil.Value) continue;
                var racine = PrefabUtility.GetOutermostPrefabInstanceRoot(m.gameObject);
                return racine ? racine : m.gameObject;
            }
            return null;
        }

        // ───── LES ACHETEURS DE CHEVAUX (2026-12-02 : « plusieurs acheteurs selon le profil ») : un pour la compétition, un pour le particulier ─────

        [OutilRanch("Ranch/PNJ/Poser l'acheteur de chevaux de compétition ici (objet sélectionné ou centre de la vue, carte principale)")]
        public static void PoserAcheteurCompetition() => PoserAcheteur(AcheteurChevaux.Profil.Competition);

        [OutilRanch("Ranch/PNJ/Poser l'acheteur de chevaux de particulier ici (objet sélectionné ou centre de la vue, carte principale)")]
        public static void PoserAcheteurParticulier() => PoserAcheteur(AcheteurChevaux.Profil.Particulier);

        static void PoserAcheteur(AcheteurChevaux.Profil profil)
        {
            bool compet = profil == AcheteurChevaux.Profil.Competition;
            string quoi = compet ? "Acheteur de chevaux de compétition" : "Acheteur de chevaux de particulier";
            if (!SceneCartePrincipale(quoi, out var scene)) return;
            foreach (var a in Object.FindObjectsByType<AcheteurChevaux>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (a.gameObject.scene == scene && a.ProfilRecherche == profil)
                {
                    MontrerDejaPose(quoi, a.gameObject);
                    return;
                }
            var prefab = PrefabAcheteur(profil);
            if (!prefab) return;
            string cle = compet ? "Competition" : "Particulier";
            var pose = PoserMarchandIci(scene, prefab, quoi, $"Sauvegardes/CartePrincipale-avant-acheteur-{cle.ToLowerInvariant()}.unity", quoi);
            if (pose) Debug.Log($"{quoi} : posé. Amène-lui un cheval (à moins de 30 m), descends, parle-lui. Enregistrer la scène (Ctrl+S).", pose);
        }

        // Le prefab d'un acheteur (fait une fois, jamais écrasé) : sa fiche, son dialogue, sa boutique réglée sur son profil.
        static GameObject PrefabAcheteur(AcheteurChevaux.Profil profil)
        {
            bool compet = profil == AcheteurChevaux.Profil.Competition;
            string quoi = compet ? "Acheteur de chevaux de compétition" : "Acheteur de chevaux de particulier";
            string cle = compet ? "Competition" : "Particulier";
            var deja = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Ranch/Prefabs/NPC/PnjAcheteurChevaux{cle}.prefab");
            if (deja) return deja;
            var fiche = FicheDeMarchand($"Assets/Ranch/CreatorPersonnages/AcheteurChevaux{cle}.asset", quoi,
                $"Assets/_Sandbox/VieDesPnj/Dialogues/Graphes/AcheteurChevaux{cle}.asset", $"AcheteurChevaux{cle}", compet
                    ? new[]
                    {
                        ("Bonjour @NomJoueur. Je cherche des chevaux de compétition : saut, arrêt glissé, sprint. Amenez-les-moi.", new[] { "Vendre un cheval", "Non, au revoir." }),
                        ("Vous m'amenez un cheval, @NomJoueur ?", new[] { "Vendre un cheval", "Pas aujourd'hui." }),
                    }
                    : new[]
                    {
                        ("Bonjour @NomJoueur. Je cherche des chevaux calmes et sûrs, qui aident au ranch. Amenez-les-moi.", new[] { "Vendre un cheval", "Non, au revoir." }),
                        ("Vous m'amenez un cheval, @NomJoueur ?", new[] { "Vendre un cheval", "Pas aujourd'hui." }),
                    });
            return PrefabDeMarchand($"Assets/Ranch/Prefabs/NPC/PnjAcheteurChevaux{cle}.prefab", $"PnjAcheteurChevaux{cle}", fiche, quoi, contenu =>
            {
                var a = contenu.AddComponent<AcheteurChevaux>();
                var so = new SerializedObject(a);
                so.FindProperty("profil").enumValueIndex = (int)profil;
                so.ApplyModifiedPropertiesWithoutUndo();
                return a;
            });
        }

        static GameObject PrefabDeLEleveurDeChevaux()
        {
            var deja = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabEleveurChevaux);
            if (deja) return deja;
            var fiche = FicheDeMarchand(FicheEleveurChevaux, "Éleveur de chevaux", GrapheEleveurChevaux, "EleveurChevaux", new[]
            {
                ("Bonjour @NomJoueur. Mes chevaux sont débourrés, prêts à monter. Et j'ai des écuries pour les loger.", new[] { "Voir les chevaux", "Non, au revoir." }),
                ("Ah, @NomJoueur. Un autre cheval ?", new[] { "Voir les chevaux", "Pas aujourd'hui." }),
            });
            return PrefabDeMarchand(PrefabEleveurChevaux, "PnjEleveurChevaux", fiche, "Éleveur de chevaux", contenu => contenu.AddComponent<EleveurChevaux>());
        }
    }
}
