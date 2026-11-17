using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // Étape 2 des PNJ (Docs/Pnj.md, 2026-11-16 ; choix de Benjamin : 3-4 habitants, la maison, le diner, les bancs du parc, flâner).
    // « Ranch > PNJ > Poser les habitants et leurs lieux de vie (carte principale) » :
    //  - seulement sur CartePrincipale ouverte, hors Play ; copie du fichier de la scène avant (Sauvegardes/CartePrincipale-avant-habitants.unity) ;
    //  - ajoute UN groupe « Vie des PNJ » (rien d'autre n'est touché) :
    //      Lieux : le Stockman Diner (3 places dans la salle, face au comptoir), les 4 bancs du parc (debout devant), et la maison de chaque
    //              habitant (maison ouverte et meublée : MaisonsHabitants ; personne ne disparaît) — chacun avec ses actions, réglables
    //              ensuite dans l'inspecteur ;
    //      Habitants : 4 PnjModulaire (graines fixes) avec leur CerveauPnj, sur le trottoir de chez eux ; les maisons choisies sont les plus
    //              proches du diner et du parc (la marche est longue : 1 h du jeu = 37 s).
    //  - déjà posé : rien (supprimer le groupe pour le refaire). La scène est marquée modifiée : Benjamin l'enregistre (Ctrl+S).
    public static class PoserHabitants
    {
        const string NomGroupe = "Vie des PNJ";
        const string Diner = "STOCKMAN DINER";
        const string CheminPrefab = "Assets/_Sandbox/VieDesPnj/Prefabs/PnjModulaire.prefab";
        const string Sauvegarde = "Sauvegardes/CartePrincipale-avant-habitants.unity";
        const int NombreHabitants = 4;
        const int PremiereGraine = 2101;

        [OutilRanch("Ranch/PNJ/Poser les habitants et leurs lieux de vie (carte principale)")]
        public static void Poser()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError("PNJ : sortir du mode Play d'abord."); return; }
            if (scene.name != "CartePrincipale") { Debug.LogError("PNJ : ouvrir la scène CartePrincipale d'abord."); return; }
            var deja = GameObject.Find(NomGroupe);
            if (deja)
            {
                Selection.activeGameObject = deja;
                Debug.Log($"PNJ : « {NomGroupe} » est déjà dans la scène : rien n'est touché (le supprimer pour le refaire).");
                return;
            }
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CheminPrefab);
            if (!prefab) { Debug.LogError($"PNJ : {CheminPrefab} introuvable (« Ranch > PNJ > Préparer l'essai des apparences »)."); return; }
            var lots = QuartierResidentiel.Lots();
            if (lots.Count == 0) { Debug.LogError("PNJ : pas de quartier résidentiel dans la scène."); return; }

            if (!string.IsNullOrEmpty(scene.path) && File.Exists(scene.path) && !File.Exists(Sauvegarde))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Sauvegarde));
                File.Copy(scene.path, Sauvegarde);
            }

            var groupe = new GameObject(NomGroupe).transform;
            Undo.RegisterCreatedObjectUndo(groupe.gameObject, NomGroupe);
            var lieux = Enfant(groupe, "Lieux");
            var habitants = Enfant(groupe, "Habitants");
            var faits = new List<string>();

            // ── le diner ──
            Vector3? repereDiner = null;
            var diner = TrouverDiner();
            if (diner)
            {
                var lieu = PoserDiner(diner, lieux, out int places);
                repereDiner = lieu.transform.position;
                faits.Add($"diner ({places} places)");
            }
            else Debug.LogWarning($"PNJ : « {Diner} » sans pièce aménagée : pas de diner (lancer « Commerces : porte et pièce au rez-de-chaussée »).");

            // ── les bancs du parc ──
            Vector3? repereParc = null;
            var parc = Trouver(t => t.name == "Parc" && ABancs(t));
            if (parc)
            {
                int n = 0;
                foreach (Transform banc in parc)
                {
                    if (!banc.name.StartsWith("Banc")) continue;
                    var place = QuartierResidentiel.AuSol(banc.position + banc.forward * 0.65f, banc.position.y);
                    var lieu = NouveauLieu(lieux, $"Banc du parc {++n}", place, banc.forward);
                    lieu.Configurer("Banc du parc", false, null,
                        new OffreAction { nom = "Se reposer sur un banc", repos = 10f, compagnie = 6f, duree = new Vector2(20f, 40f) });
                }
                repereParc = parc.position;
                faits.Add($"{n} bancs");
            }
            else Debug.LogWarning("PNJ : pas de parc avec des bancs dans la scène : pas de banc.");

            // ── les maisons : les plus proches du diner et du parc ──
            Vector3 cible = repereDiner ?? repereParc ?? lots[0].position;
            float Cout(Transform lot)
            {
                var p = QuartierResidentiel.Trottoir(lot);
                float c = 0f;
                if (repereDiner.HasValue) c += Plat(p - repereDiner.Value);
                if (repereParc.HasValue) c += Plat(p - repereParc.Value);
                return repereDiner.HasValue || repereParc.HasValue ? c : Plat(p - cible);
            }
            var choisis = new List<Transform>(lots);
            choisis.Sort((a, b) => Cout(a).CompareTo(Cout(b)));
            if (choisis.Count > NombreHabitants) choisis.RemoveRange(NombreHabitants, choisis.Count - NombreHabitants);

            for (int i = 0; i < choisis.Count; i++)
            {
                var lot = choisis[i];
                var maison = NouveauLieu(lieux, $"Maison de l'habitant {i + 1} ({lot.name})", QuartierResidentiel.DevantPorte(lot), -lot.forward);
                // sa maison ouverte et meublée : il y dort, mange, se repose, à la vue de tous (MaisonsHabitants)
                ConstructeurScene.OuvrirMaison(lot, maison, out _);

                var pnj = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                Undo.RegisterCreatedObjectUndo(pnj, "Habitant");
                pnj.name = $"Habitant {i + 1}";
                pnj.transform.SetParent(habitants, false);
                pnj.transform.SetPositionAndRotation(QuartierResidentiel.Trottoir(lot), Quaternion.LookRotation(lot.right));
                var apparence = pnj.GetComponent<ApparencePnj>();
                if (apparence)
                {
                    var sa = new SerializedObject(apparence);
                    sa.FindProperty("graine").intValue = PremiereGraine + i;   // toujours le même homme
                    sa.ApplyModifiedPropertiesWithoutUndo();
                }
                var cerveau = pnj.AddComponent<CerveauPnj>();
                var sc = new SerializedObject(cerveau);
                sc.FindProperty("maison").objectReferenceValue = maison;
                sc.ApplyModifiedPropertiesWithoutUndo();
                Capsule(pnj);
                DonnerUnPersonnage(apparence, pnj.name);
            }
            faits.Add($"{choisis.Count} habitants et leurs maisons");

            EditorSceneManager.MarkSceneDirty(scene);
            Selection.activeGameObject = groupe.gameObject;
            Debug.Log($"PNJ : « {NomGroupe} » posé : {string.Join(", ", faits)}. Copie de la scène d'avant : {Sauvegarde}. Enregistrer la scène (Ctrl+S).");
        }

        // 2026-11-16, Benjamin : « ils n'ont pas de corps, crée un personnage au hasard pour chaque PNJ ». Sans fiche, un PnjModulaire ne
        // s'habille qu'en Play (le squelette nu ne se voit pas dans la scène). Chaque habitant sans fiche reçoit SA fiche (ProfilPnj, dans
        // le dossier des personnages, tirée au hasard comme « Nouveau personnage ») : visible dans la scène, le même à chaque partie, à
        // retoucher dans le créateur. Une fiche déjà donnée n'est jamais remplacée.
        [OutilRanch("Ranch/PNJ/Donner un personnage au hasard aux habitants sans fiche")]
        public static void DonnerDesPersonnages()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError("PNJ : sortir du mode Play d'abord."); return; }
            int n = 0;
            foreach (var cerveau in Object.FindObjectsByType<CerveauPnj>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID))
                if (DonnerUnPersonnage(cerveau.GetComponent<ApparencePnj>(), cerveau.name)) n++;
            if (n > 0) EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log(n > 0 ? $"PNJ : {n} personnage(s) créé(s) dans {ProfilPnj.Dossier}. Enregistrer la scène (Ctrl+S)."
                            : "PNJ : tous les habitants ont déjà leur fiche.");
        }

        const string CheminCatalogue = "Assets/_Sandbox/VieDesPnj/CataloguePiecesPnj.asset";

        static bool DonnerUnPersonnage(ApparencePnj apparence, string nom)
        {
            if (!apparence || apparence.Profil) return false;
            var catalogue = AssetDatabase.LoadAssetAtPath<CataloguePiecesPnj>(CheminCatalogue);
            if (!catalogue) { Debug.LogError($"PNJ : {CheminCatalogue} introuvable (« Ranch > PNJ > Préparer l'essai des apparences »)."); return false; }
            Directory.CreateDirectory(ProfilPnj.Dossier);
            string chemin = AssetDatabase.GenerateUniqueAssetPath($"{ProfilPnj.Dossier}/{nom}.asset");
            var fiche = ScriptableObject.CreateInstance<ProfilPnj>();
            fiche.catalogue = catalogue;
            fiche.nom = Path.GetFileNameWithoutExtension(chemin);
            fiche.TirerAuHasard(Random.Range(1, int.MaxValue));
            _ = fiche.Identifiant;
            AssetDatabase.CreateAsset(fiche, chemin);
            AssetDatabase.SaveAssets();
            Undo.RecordObject(apparence, "Personnage de l'habitant");
            var so = new SerializedObject(apparence);
            so.FindProperty("profil").objectReferenceValue = fiche;
            so.ApplyModifiedProperties();
            apparence.Profil = fiche;   // habillé tout de suite dans la scène
            return true;
        }

        // ÉTAPE 4 DE LA CIRCULATION (2026-11-16, Benjamin : « le cerveau prend sa voiture ») : chaque habitant a SA voiture, un vrai
        // pick-up 4x4 garé dans l'allée de sa maison, le nez vers le garage (la place « Allée » du réseau routier) ; son cerveau
        // (CerveauPnj.voiture) la prend quand c'est loin. Posée dans la scène (« Vie des PNJ/Voitures ») : Benjamin l'enregistre. Un
        // habitant qui a déjà sa voiture n'est pas touché. Il faut le réseau routier (ses allées).
        [OutilRanch("Ranch/PNJ/Donner une voiture à chaque habitant (dans son allée)")]
        public static void DonnerDesVoitures()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError("PNJ : sortir du mode Play d'abord."); return; }
            var reseau = ReseauRoutier.Charge;
            if (!reseau || reseau.places.Count == 0) { Debug.LogError("PNJ : pas de réseau routier (« Générer le réseau routier » d'abord)."); return; }
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Ranch/Prefabs/Vehicules/PickUp4x4.prefab");
            if (!prefab) { Debug.LogError("PNJ : Prefabs/Vehicules/PickUp4x4 introuvable."); return; }
            var groupe = GameObject.Find(NomGroupe);
            if (!groupe) { Debug.LogError($"PNJ : pas de « {NomGroupe} » (poser les habitants d'abord)."); return; }
            var voitures = groupe.transform.Find("Voitures");
            if (!voitures) { voitures = new GameObject("Voitures").transform; voitures.SetParent(groupe.transform, false); Undo.RegisterCreatedObjectUndo(voitures.gameObject, "Voitures"); }
            int n = 0;
            foreach (var cerveau in Object.FindObjectsByType<CerveauPnj>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID))
            {
                if (cerveau.Voiture || !cerveau.Maison) continue;
                var allee = reseau.AlleeLaPlusProche(cerveau.Maison.transform.position);
                if (allee == null) continue;
                var v = (GameObject)PrefabUtility.InstantiatePrefab(prefab, voitures);
                Undo.RegisterCreatedObjectUndo(v, "Voiture d'un habitant");
                v.name = $"Voiture de {cerveau.name}";
                v.transform.SetPositionAndRotation(allee.position + Vector3.up * 0.05f, allee.Rotation);
                var so = new SerializedObject(cerveau);
                so.FindProperty("voiture").objectReferenceValue = v.GetComponent<VehiculeAMoteur>();
                so.ApplyModifiedProperties();
                n++;
            }
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log(n > 0 ? $"PNJ : {n} voiture(s) posée(s) dans les allées des habitants (« {NomGroupe}/Voitures »). Enregistrer la scène (Ctrl+S)."
                            : "PNJ : tous les habitants ont déjà leur voiture.");
        }

        static readonly Vector2[] Repas = { new Vector2(7f, 9f), new Vector2(12f, 14f), new Vector2(19f, 21f) };

        // Le diner : le lieu devant sa porte, ses places dans la salle (entre la porte et le comptoir, face au comptoir), là où un corps tient.
        // 2026-11-16 : les places du diner étaient au milieu de la rue (trois habitants « mangeaient » debout sur la chaussée) : la pose
        // avait pris un autre « STOCKMAN DINER » que celui de Main Street. Maintenant : seulement un bâtiment ACTIF dont la salle est
        // visible ; chaque candidat est écrit dans la console ; une place n'est gardée que si elle est sur le sol de la salle.
        static Transform TrouverDiner()
        {
            Transform choisi = null;
            var lignes = new List<string>();
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (t.name != Diner) continue;
                var sol = t.Find("PieceRdc/Sol");
                bool ok = t.gameObject.activeInHierarchy && t.Find("PieceRdc/PorteDedans") && sol && sol.GetComponent<Renderer>() && sol.GetComponent<Renderer>().enabled;
                lignes.Add($"{CheminDans(t)} à {t.position} : {(ok ? "PRIS" : t.gameObject.activeInHierarchy ? "sans salle" : "désactivé")}");
                if (ok && !choisi) choisi = t;
            }
            Debug.Log($"PNJ : bâtiments « {Diner} » trouvés ({lignes.Count}) :\n" + string.Join("\n", lignes));
            return choisi;
        }

        static string CheminDans(Transform t) => t.parent ? CheminDans(t.parent) + "/" + t.name : t.name;

        [OutilRanch("Ranch/PNJ/Refaire le lieu du diner")]
        public static void RefaireDiner()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError("PNJ : sortir du mode Play d'abord."); return; }
            var lieux = GameObject.Find($"{NomGroupe}/Lieux");
            if (!lieux) { Debug.LogError($"PNJ : pas de « {NomGroupe}/Lieux » dans la scène (poser d'abord les habitants)."); return; }
            var ancien = lieux.transform.Find("Stockman Diner");
            if (ancien) Undo.DestroyObjectImmediate(ancien.gameObject);
            var diner = TrouverDiner();
            if (!diner) { Debug.LogError($"PNJ : aucun « {Diner} » actif avec sa salle."); return; }
            PoserDiner(diner, lieux.transform, out int n);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log($"PNJ : lieu du diner refait ({n} places dans la salle). Enregistrer la scène (Ctrl+S).");
        }

        static LieuActif PoserDiner(Transform diner, Transform lieux, out int nombre)
        {
            var piece = diner.Find("PieceRdc");
            var dedans = piece.Find("PorteDedans");
            var dehors = piece.Find("PorteDehors");
            var bornesSol = piece.Find("Sol").GetComponent<Renderer>().bounds;
            float xPorte = dedans.localPosition.x, avant = dedans.localPosition.z + 1.2f;   // (repères de CommercesOuverts)
            var lieu = NouveauLieu(lieux, "Stockman Diner", dehors ? dehors.position : dedans.position, -piece.forward);
            var places = new List<Transform>();
            Vector3 versComptoir = piece.TransformDirection(Vector3.back);
            foreach (float z in new[] { -avant + 4.8f, -avant + 6.1f })
                foreach (float dx in new[] { -1.2f, 0f, 1.2f })
                {
                    if (places.Count >= 3) break;
                    if (z > avant - 2.3f) continue;
                    var monde = piece.TransformPoint(new Vector3(xPorte + dx, 0.1f, z));
                    // sur le sol de la salle (à 30 cm des murs), sinon ce n'est pas une place du diner
                    if (monde.x < bornesSol.min.x + 0.3f || monde.x > bornesSol.max.x - 0.3f
                        || monde.z < bornesSol.min.z + 0.3f || monde.z > bornesSol.max.z - 0.3f)
                    {
                        Debug.LogWarning($"PNJ : place du diner hors de la salle ({monde}, sol {bornesSol.min} → {bornesSol.max}) : écartée.");
                        continue;
                    }
                    monde.y = bornesSol.max.y;
                    if (!Chemin.Libre(monde, 0.3f, null)) continue;
                    bool serre = false;
                    foreach (var p in places) if (Plat(p.position - monde) < 1.1f) serre = true;
                    if (serre) continue;
                    var place = new GameObject($"Place {places.Count + 1}").transform;
                    place.SetParent(lieu.transform, false);
                    place.SetPositionAndRotation(monde, Quaternion.LookRotation(versComptoir));
                    places.Add(place);
                }
            lieu.Configurer("Stockman Diner", false, places,
                new OffreAction
                {
                    nom = "Manger au diner", faim = 80f, compagnie = 20f, duree = new Vector2(30f, 50f),
                    creneaux = Repas, bonusCreneau = 1f,
                });
            nombre = places.Count;
            Debug.Log($"PNJ : places du diner ({CheminDans(diner)}, salle {bornesSol.center}) : "
                      + string.Join(" ; ", places.ConvertAll(p => p.position.ToString("F1"))));
            return lieu;
        }

        static LieuActif NouveauLieu(Transform parent, string nom, Vector3 position, Vector3 face)
        {
            var go = new GameObject(nom);
            go.transform.SetParent(parent, false);
            face = Vector3.ProjectOnPlane(face, Vector3.up);
            go.transform.SetPositionAndRotation(position, face.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(face) : Quaternion.identity);
            return go.AddComponent<LieuActif>();
        }

        // Une capsule sur le modèle pour être visé (comme le commerçant).
        static void Capsule(GameObject pnj)
        {
            var animator = pnj.GetComponentInChildren<Animator>(true);
            var modele = animator ? animator.gameObject : pnj;
            if (modele.GetComponent<Collider>()) return;
            var capsule = modele.AddComponent<CapsuleCollider>();
            float sy = Mathf.Max(0.01f, modele.transform.lossyScale.y), sx = Mathf.Max(0.01f, modele.transform.lossyScale.x);
            capsule.center = new Vector3(0f, 0.9f / sy * pnj.transform.lossyScale.y, 0f);
            capsule.height = 1.8f / sy * pnj.transform.lossyScale.y;
            capsule.radius = 0.3f / sx * pnj.transform.lossyScale.x;
        }

        static Transform Enfant(Transform parent, string nom)
        {
            var t = new GameObject(nom).transform;
            t.SetParent(parent, false);
            return t;
        }

        static Transform Trouver(System.Func<Transform, bool> condition)
        {
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (condition(t)) return t;
            return null;
        }

        static bool ABancs(Transform t)
        {
            foreach (Transform e in t) if (e.name.StartsWith("Banc")) return true;
            return false;
        }

        static float Plat(Vector3 v) => Vector3.ProjectOnPlane(v, Vector3.up).magnitude;
    }
}
