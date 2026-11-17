using UnityEditor;
using UnityEngine;

namespace Ranch
{
    // Ranch > Véhicules > Créer le prefab du pick-up 4x4 (2026-11-15) : fait UNE FOIS le prefab conduisible du modèle de
    // Benjamin (SM_DonttouchmyranchVehicules, exporté de DonttouchmyranchVehicules.blend). Le modèle est posé dans une racine,
    // tourné l'avant vers +Z et posé au sol ; la racine reçoit le corps (CharacterController), le siège et VehiculeAMoteur,
    // reliés aux roues, aux pivots de braquage et au volant. Si le prefab existe déjà, l'outil refuse : on ne recrée pas
    // un prefab qu'il a peut-être déjà réglé.
    static class CreationPickUp4x4
    {
        const string NomModele = "SM_DonttouchmyranchVehicules";   // cherché par son nom : il peut changer de dossier
        const string CheminPrefab = "Assets/Ranch/Prefabs/Vehicules/PickUp4x4.prefab";
        // Hauteur des yeux du joueur debout au-dessus de ses pieds (le siège est la place des pieds) ;
        // les yeux du conducteur sont mis 0,5 m au-dessus du volant.
        const float HauteurYeuxJoueur = 1.6f, YeuxAuDessusDuVolant = 0.5f, SiegeDerriereLeVolant = 0.55f;

        static string CheminModele()
        {
            foreach (var guid in AssetDatabase.FindAssets(NomModele + " t:Model"))
            {
                var chemin = AssetDatabase.GUIDToAssetPath(guid);
                if (System.IO.Path.GetFileNameWithoutExtension(chemin) == NomModele && chemin.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase))
                    return chemin;
            }
            return null;
        }

        // Réimporte le modèle (ImportVehicules remet les roues avant et la palette), puis recale le modèle dans le prefab
        // existant : au sol et centré ; le corps, le siège, le rayon des roues, l'empattement et la boîte de la caisse
        // reprennent la taille du modèle. Le reste (moteur, pièces qui s'ouvrent) n'est pas touché, et les instances dans
        // les scènes restent liées.
        [OutilRanch("Ranch/Véhicules/Réparer le pick-up 4x4 (roues, texture)")]
        static void Reparer()
        {
            var chemin = CheminModele();
            if (chemin == null || !AssetDatabase.LoadAssetAtPath<GameObject>(CheminPrefab))
            {
                EditorUtility.DisplayDialog("Pick-up 4x4", "Il faut le modèle " + NomModele + ".fbx et le prefab " + CheminPrefab, "OK");
                return;
            }
            // Copie datée du prefab avant : la réparation écrase le rayon des roues, l'empattement, le siège et refait la caisse (2026-11-17).
            string copie = Ranch.Editeur.SauvegardeAvant.Faire("pickup-reparer", CheminPrefab);
            if (copie == null) { Debug.LogError($"[PickUp4x4] Copie de sécurité de {CheminPrefab} impossible : rien n'est touché."); return; }
            if (!ImportVehicules.AssurerPalette(chemin)) AssetDatabase.ImportAsset(chemin, ImportAssetOptions.ForceUpdate);
            var racine = PrefabUtility.LoadPrefabContents(CheminPrefab);
            try
            {
                var m = racine.transform.Find("Modele");
                if (!m) { Debug.LogError("[PickUp4x4] Pas d'enfant « Modele » dans le prefab : rien de recalé."); return; }
                var b = Bornes(m);
                var ecart = new Vector3(-b.center.x, -b.min.y, -b.center.z);
                m.position += ecart;
                b = Bornes(m);
                var corps = racine.GetComponent<CharacterController>();
                if (corps)
                {
                    corps.radius = Mathf.Min(b.size.x * 0.5f, 1.3f);
                    corps.height = Mathf.Max(b.size.y, corps.radius * 2f);
                    corps.center = new Vector3(0f, corps.height * 0.5f, 0f);
                }

                // Ce qui suit la taille du modèle (un nouvel export peut l'avoir changée) : le siège derrière le volant,
                // le rayon des roues, l'empattement, la boîte de la caisse. Les anciennes valeurs sont écrites dans la console.
                var volant = Chercher(m, "SteeringWheel");
                var siege = racine.transform.Find("Siege");
                if (siege && volant)
                {
                    var avant = siege.localPosition;
                    Vector3 v = racine.transform.InverseTransformPoint(volant.position);
                    siege.localPosition = new Vector3(v.x, v.y + YeuxAuDessusDuVolant - HauteurYeuxJoueur, v.z - SiegeDerriereLeVolant);
                    Debug.Log($"[PickUp4x4] Siège : {avant} → {siege.localPosition}");
                }
                var vehicule = racine.GetComponent<VehiculeAMoteur>();
                var roueArriere = Chercher(m, "Wheel_RL");
                var pivot = Chercher(m, "SteerPivot_FL");
                if (vehicule && roueArriere && pivot)
                {
                    var so = new SerializedObject(vehicule);
                    var rayon = so.FindProperty("rayonRoue");
                    var empattement = so.FindProperty("empattement");
                    float nouveauRayon = Bornes(roueArriere).size.y * 0.5f;
                    float nouvelEmpattement = Mathf.Abs(racine.transform.InverseTransformPoint(pivot.position).z
                                                      - racine.transform.InverseTransformPoint(roueArriere.position).z);
                    Debug.Log($"[PickUp4x4] Rayon des roues : {rayon.floatValue:0.00} → {nouveauRayon:0.00} m ; empattement : {empattement.floatValue:0.00} → {nouvelEmpattement:0.00} m");
                    if (nouveauRayon > 0.05f) rayon.floatValue = nouveauRayon;
                    if (nouvelEmpattement > 0.5f) empattement.floatValue = nouvelEmpattement;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
                var caisse = racine.transform.Find("Caisse");
                if (caisse) Object.DestroyImmediate(caisse.gameObject);   // refaite à la taille du modèle par AjouterPieces

                AjouterPieces(m);
                PrefabUtility.SaveAsPrefabAsset(racine, CheminPrefab);
                Debug.Log($"[PickUp4x4] Réparé : modèle décalé de {ecart} ; taille {b.size.x:0.00} × {b.size.y:0.00} × {b.size.z:0.00} m. Copie d'avant : {copie}.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(racine);
            }
        }

        [OutilRanch("Ranch/Véhicules/Créer le prefab du pick-up 4x4")]
        static void Creer()
        {
            var cheminModele = CheminModele();
            if (cheminModele != null) ImportVehicules.AssurerPalette(cheminModele);
            var modele = cheminModele != null ? AssetDatabase.LoadAssetAtPath<GameObject>(cheminModele) : null;
            if (!modele)
            {
                EditorUtility.DisplayDialog("Pick-up 4x4", "Le modèle n'est pas encore importé par Unity : " + NomModele + ".fbx", "OK");
                return;
            }
            if (AssetDatabase.LoadAssetAtPath<GameObject>(CheminPrefab))
            {
                EditorUtility.DisplayDialog("Pick-up 4x4", "Le prefab existe déjà, je n'y touche pas :\n" + CheminPrefab, "OK");
                Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(CheminPrefab);
                return;
            }

            var racine = new GameObject("PickUp4x4");
            try
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(modele);
                var m = instance.transform;
                m.SetParent(racine.transform, false);
                m.name = "Modele";

                var hayon = Chercher(m, "Tailgate");
                var pivotG = Chercher(m, "SteerPivot_FL");
                var pivotD = Chercher(m, "SteerPivot_FR");
                var volant = Chercher(m, "SteeringWheel");
                var roues = new[] { Chercher(m, "Wheel_FL"), Chercher(m, "Wheel_FR"), Chercher(m, "Wheel_RL"), Chercher(m, "Wheel_RR") };
                if (!hayon || !pivotG || !pivotD || !volant || System.Array.Exists(roues, r => !r))
                {
                    EditorUtility.DisplayDialog("Pick-up 4x4", "Il manque des pièces dans le modèle (Tailgate, SteerPivot_FL/FR, SteeringWheel, Wheel_*). Rien n'est créé.", "OK");
                    return;
                }

                // L'avant vers +Z : du hayon vers le milieu des roues avant.
                Vector3 avant = Vector3.ProjectOnPlane((pivotG.position + pivotD.position) * 0.5f - hayon.position, Vector3.up);
                m.rotation = Quaternion.FromToRotation(avant.normalized, Vector3.forward) * m.rotation;

                // Au sol, centré.
                var b = Bornes(m);
                m.position += new Vector3(-b.center.x, -b.min.y, -b.center.z);
                b = Bornes(m);
                if (b.size.z < 2f || b.size.z > 20f)
                    Debug.LogWarning($"[PickUp4x4] Longueur bizarre : {b.size.z:0.00} m (attendu ~5,2 m) : vérifier l'échelle d'import du FBX.");
                if (volant.position.x > 0f)
                    Debug.LogWarning("[PickUp4x4] Le volant est à droite : on monte quand même par la gauche (Vehicule).");

                foreach (var c in m.GetComponentsInChildren<Collider>()) c.enabled = false;

                var corps = racine.AddComponent<CharacterController>();
                corps.radius = Mathf.Min(b.size.x * 0.5f, 1.3f);
                corps.height = Mathf.Max(b.size.y, corps.radius * 2f);
                corps.center = new Vector3(0f, corps.height * 0.5f, 0f);
                corps.stepOffset = 0.45f;
                corps.slopeLimit = 45f;
                corps.minMoveDistance = 0f;

                var siege = new GameObject("Siege").transform;
                siege.SetParent(racine.transform, false);
                Vector3 v = racine.transform.InverseTransformPoint(volant.position);
                siege.localPosition = new Vector3(v.x, v.y + YeuxAuDessusDuVolant - HauteurYeuxJoueur, v.z - SiegeDerriereLeVolant);

                float rayon = Bornes(roues[2]).size.y * 0.5f;
                float empattement = Mathf.Abs(racine.transform.InverseTransformPoint(pivotG.position).z
                                            - racine.transform.InverseTransformPoint(roues[2].position).z);

                var vehicule = racine.AddComponent<VehiculeAMoteur>();
                var so = new SerializedObject(vehicule);
                var guids = AssetDatabase.FindAssets("t:ReglagesRanch");
                if (guids.Length > 0)
                    so.FindProperty("reglages").objectReferenceValue = AssetDatabase.LoadAssetAtPath<ReglagesRanch>(AssetDatabase.GUIDToAssetPath(guids[0]));
                so.FindProperty("siege").objectReferenceValue = siege;
                so.FindProperty("nom").stringValue = "le pick-up";
                Liste(so, "pivotsBraquage", pivotG, pivotD);
                Liste(so, "roues", roues);
                so.FindProperty("volant").objectReferenceValue = volant;
                so.FindProperty("rayonRoue").floatValue = rayon > 0.05f ? rayon : 0.6f;
                so.FindProperty("empattement").floatValue = empattement > 0.5f ? empattement : 3.2f;
                so.ApplyModifiedPropertiesWithoutUndo();
                AjouterPieces(m);

                var prefab = PrefabUtility.SaveAsPrefabAsset(racine, CheminPrefab);
                Selection.activeObject = prefab;
                EditorGUIUtility.PingObject(prefab);
                Debug.Log($"[PickUp4x4] Prefab créé : {CheminPrefab} (longueur {b.size.z:0.00} m, roues {rayon:0.00} m, empattement {empattement:0.00} m). Glisse-le dans ta scène.");
            }
            finally
            {
                Object.DestroyImmediate(racine);
            }
        }

        // Les pièces qui s'ouvrent (colonne des actions) : portières et hayon. Une pièce qui en a déjà une est laissée
        // telle quelle (ses réglages sont gardés).
        static void AjouterPieces(Transform m)
        {
            Piece(m, "Door_L", "la portière conducteur", PieceOuvrante.Axe.Vertical, 70f, true);
            Piece(m, "Door_R", "la portière passager", PieceOuvrante.Axe.Vertical, -70f, false);
            Piece(m, "Tailgate", "le hayon", PieceOuvrante.Axe.DeCote, -90f, false);
            AjouterCaisse(m);
        }

        // La caisse (enfant « Caisse » de la racine) : le regard tombe sur le véhicule et le joueur ne le traverse pas. Le véhicule
        // l'ignore pour ses propres collisions. PAR MORCEAUX (2026-11-17, Benjamin : « la collision du véhicule ne va pas du tout : je ne
        // peux pas mettre une poule, tu as fait une collision d'un seul bloc ») : châssis, cabine, capot, côtés et avant de la benne (la
        // benne reste OUVERTE au-dessus de son plancher), et le hayon a sa boîte à lui (elle suit son ouverture).
        static void AjouterCaisse(Transform m)
        {
            var racine = m.parent;
            if (!racine || racine.Find("Caisse")) return;
            var b = Bornes(m);
            var caisse = new GameObject("Caisse").transform;
            caisse.SetParent(racine, false);
            var hayon = Chercher(m, "Tailgate");
            var porteG = Chercher(m, "Door_L");
            var porteD = Chercher(m, "Door_R");
            if (!hayon || (!porteG && !porteD))
            {
                // sans les pièces pour repérer la benne : l'ancienne boîte unique
                var boite = caisse.gameObject.AddComponent<BoxCollider>();
                boite.center = racine.InverseTransformPoint(b.center);
                boite.size = b.size;
                Debug.LogWarning("[PickUp4x4] Pas de hayon ou de portières dans le modèle : une seule boîte de collision.");
                return;
            }
            // Repères (dans le repère de la racine : l'avant vers +Z, posé au sol) : le hayon donne le plancher (son bas) et le haut des
            // côtés de la benne (son haut) ; les portières donnent la cabine.
            Bounds L(Bounds monde) { var c = racine.InverseTransformPoint(monde.center); return new Bounds(c, monde.size); }
            var bb = L(b);
            var bh = L(Bornes(hayon));
            Bounds bp = porteG ? L(Bornes(porteG)) : L(Bornes(porteD));
            if (porteG && porteD) bp.Encapsulate(L(Bornes(porteD)));
            float plancher = bh.min.y + 0.05f, hautCotes = bh.max.y, dessous = 0.35f;
            float arriereCabine = bp.min.z - 0.15f, avantPortieres = bp.max.z;
            const float Epaisseur = 0.15f;
            void Boite(string nom, float x0, float x1, float y0, float y1, float z0, float z1)
            {
                if (x1 - x0 < 0.02f || y1 - y0 < 0.02f || z1 - z0 < 0.02f) return;
                var o = new GameObject(nom).transform;
                o.SetParent(caisse, false);
                var c = o.gameObject.AddComponent<BoxCollider>();
                c.center = new Vector3((x0 + x1) / 2f, (y0 + y1) / 2f, (z0 + z1) / 2f);
                c.size = new Vector3(x1 - x0, y1 - y0, z1 - z0);
            }
            float g = bb.min.x, d = bb.max.x;
            // sous la cabine et le capot ; sous la benne : « Benne », sa boîte à elle, avec les poules (BennePoules)
            Boite("Chassis", g, d, dessous, plancher, arriereCabine, bb.max.z);
            Boite("Benne", g, d, dessous, plancher, bb.min.z, arriereCabine);
            var benne = caisse.Find("Benne");
            if (benne) benne.gameObject.AddComponent<BennePoules>();
            Boite("Cabine", g, d, plancher, bb.max.y, arriereCabine, avantPortieres);
            Boite("Capot", g, d, plancher, Mathf.Max(hautCotes + 0.1f, plancher + 0.4f), avantPortieres, bb.max.z);
            Boite("BenneGauche", g, g + Epaisseur, plancher, hautCotes, bh.max.z, arriereCabine);
            Boite("BenneDroite", d - Epaisseur, d, plancher, hautCotes, bh.max.z, arriereCabine);
            Boite("BenneAvant", g, d, plancher, hautCotes, arriereCabine - Epaisseur, arriereCabine);
            // le hayon : sa boîte sur lui (elle tourne avec lui quand il s'ouvre)
            if (!hayon.GetComponent<BoxCollider>())
            {
                var filtre = hayon.GetComponent<MeshFilter>();
                if (filtre && filtre.sharedMesh)
                {
                    var c = hayon.gameObject.AddComponent<BoxCollider>();
                    c.center = filtre.sharedMesh.bounds.center;
                    c.size = filtre.sharedMesh.bounds.size;
                }
            }
            Debug.Log($"[PickUp4x4] Collisions par morceaux : plancher de la benne à {plancher:0.00} m, côtés jusqu'à {hautCotes:0.00} m, " +
                      $"benne de z {bh.max.z:0.00} à {arriereCabine:0.00}, cabine de z {arriereCabine:0.00} à {avantPortieres:0.00} " +
                      $"(véhicule {bb.size.x:0.00} × {bb.size.y:0.00} × {bb.size.z:0.00} m).");
        }

        // Refait les collisions du pick-up par morceaux dans le prefab (toutes ses copies dans les scènes suivent). Le reste du prefab n'est
        // pas touché.
        [OutilRanch("Ranch/Véhicules/Pick-up 4x4 : collisions par morceaux (benne ouverte)")]
        static void CollisionsParMorceaux()
        {
            if (!AssetDatabase.LoadAssetAtPath<GameObject>(CheminPrefab)) { Debug.LogError("[PickUp4x4] Pas de prefab " + CheminPrefab); return; }
            // copie datée (avant : une seule copie, écrasée à chaque passage)
            string copie = Ranch.Editeur.SauvegardeAvant.Faire("pickup-collisions", CheminPrefab);
            if (copie == null) { Debug.LogError($"[PickUp4x4] Copie de sécurité de {CheminPrefab} impossible : rien n'est touché."); return; }
            var racine = PrefabUtility.LoadPrefabContents(CheminPrefab);
            try
            {
                var m = racine.transform.Find("Modele");
                if (!m) { Debug.LogError("[PickUp4x4] Pas d'enfant « Modele » dans le prefab."); return; }
                var caisse = racine.transform.Find("Caisse");
                if (caisse) Object.DestroyImmediate(caisse.gameObject);
                AjouterCaisse(m);
                PrefabUtility.SaveAsPrefabAsset(racine, CheminPrefab);
                Debug.Log($"[PickUp4x4] Prefab enregistré (copie d'avant : {copie}).");
            }
            finally { PrefabUtility.UnloadPrefabContents(racine); }
        }

        // Une pièce qui en a déjà une garde ses réglages ; seule « entrée » (on monte par la portière conducteur) est posée.
        static void Piece(Transform m, string objet, string nom, PieceOuvrante.Axe axe, float angle, bool entree)
        {
            var t = Chercher(m, objet);
            if (!t) return;
            var piece = t.GetComponent<PieceOuvrante>();
            bool nouvelle = !piece;
            if (nouvelle) piece = t.gameObject.AddComponent<PieceOuvrante>();
            var so = new SerializedObject(piece);
            if (nouvelle)
            {
                so.FindProperty("nom").stringValue = nom;
                so.FindProperty("axe").enumValueIndex = (int)axe;
                so.FindProperty("angleOuvert").floatValue = angle;
            }
            so.FindProperty("entree").boolValue = entree;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static Transform Chercher(Transform parent, string nom)
        {
            foreach (var t in parent.GetComponentsInChildren<Transform>(true))
                if (t.name == nom) return t;
            return null;
        }

        static Bounds Bornes(Transform t)
        {
            var rendus = t.GetComponentsInChildren<Renderer>();
            if (rendus.Length == 0) return new Bounds(t.position, Vector3.zero);
            var b = rendus[0].bounds;
            foreach (var r in rendus) b.Encapsulate(r.bounds);
            return b;
        }

        static void Liste(SerializedObject so, string champ, params Transform[] valeurs)
        {
            var p = so.FindProperty(champ);
            p.arraySize = valeurs.Length;
            for (int i = 0; i < valeurs.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = valeurs[i];
        }
    }
}
