using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Ranch.Editeur
{
    // Migration (relançable : si « CorpsAnime » est déjà dans le prefab, rien n'est touché) : le prefab Joueur reçoit son corps animé
    // (prefab Joueur/JoueurModele, mis en place par « Joueur : importer le modèle animé », lancé ici au besoin). Voir Docs/Joueur.md « Corps du joueur ».
    //  - « CorpsAnime » : une instance de JoueurModele, pieds au sol, face à +Z comme le joueur, à l'échelle qui met ses yeux à la hauteur de
    //    la caméra (bornée à 0,85-1,2), un peu reculé pour que la caméra soit devant le visage (la tête est cachée pour soi).
    //  - `CorpsJoueur` sur la racine : pilote l'Animator d'après le déplacement ; la tête (tête, chapeau, barbe, lunettes) ne projette que
    //    son ombre ; caché à cheval, au volant, assis.
    //  - Le contrôleur reçoit sa partie « déplacement » s'il ne l'a pas (AjoutModeleJoueur.ReglerDeplacement).
    // Rien d'autre du prefab n'est modifié (caméra, CharacterController, réglages). Pour revenir en arrière : supprimer « CorpsAnime » et le
    // composant CorpsJoueur, ou restaurer la copie faite dans Sauvegardes/. Lancée seule une fois (voir plus bas), et depuis le menu.
    public static partial class ConstructeurScene
    {
        const string CheminJoueurModele = "Assets/Ranch/Prefabs/Joueur/JoueurModele.prefab";
        const string CheminControleurJoueur = "Assets/Ranch/Modeles/Joueur/JoueurCorps.controller";
        // Les yeux sont à ~9 cm au-dessus et ~10 cm devant l'os « head » (squelette Unreal : l'os est à la base du crâne).
        const float YeuxAuDessusDeLaTete = 0.09f, YeuxDevantLaTete = 0.10f;
        // La caméra aux yeux (pas devant) : plus en avant, on ne voit que le bout de ses chaussures en baissant la tête (mesuré au banc).
        const float CameraDevantLesYeux = 0f;
        static readonly string[] PiecesDeTete = { "M_Head", "M_Hat", "M_Beard", "Glass" };

        // Demandé par Benjamin (2026-10-26) : lancée seule une fois par machine (si on retire le corps à la main ensuite, elle ne le remet pas ;
        // la relancer depuis le menu le remet).
        static string CleCorpsJoueurFait => "Ranch.CorpsJoueurFait." + Application.dataPath.GetHashCode();

        [InitializeOnLoadMethod]
        static void LancerCorpsJoueurSiPret()
        {
            EditorApplication.delayCall += CorpsJoueurQuandPret;
        }

        // Comme les migrations voisines : pas pendant une compilation ni en Play ; marquée faite seulement quand le corps est bien dans le prefab
        // (avant : marquée avant d'essayer, et jamais retentée si elle échouait).
        static void CorpsJoueurQuandPret()
        {
            if (Application.isBatchMode || EditorPrefs.GetBool(CleCorpsJoueurFait, false)) return;
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += CorpsJoueurQuandPret;
                return;
            }
            var prefab = TrouverPrefab("Joueur");
            if (!AssetDatabase.LoadAssetAtPath<GameObject>(CheminJoueurModele) || !prefab) return;
            MettreCorpsDansLeJoueur();
            prefab = TrouverPrefab("Joueur");
            if (prefab && prefab.transform.Find("CorpsAnime")) EditorPrefs.SetBool(CleCorpsJoueurFait, true);
        }

        // Réglages de CorpsJoueur changés après la pose du corps : la valeur du prefab n'est remplacée que si elle est encore celle d'origine
        // (une valeur choisie par Benjamin est gardée). 2026-10-26 : avanceRegardBas 0,20 -> 0,30 (on voyait le col en regardant ses pieds).
        static string CleReglagesCorps => "Ranch.ReglagesCorps1." + Application.dataPath.GetHashCode();

        [InitializeOnLoadMethod]
        static void MettreAJourReglagesCorpsSiPret()
        {
            EditorApplication.delayCall += ReglagesCorpsQuandPret;
        }

        static void ReglagesCorpsQuandPret()
        {
            if (Application.isBatchMode || EditorPrefs.GetBool(CleReglagesCorps, false)) return;
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += ReglagesCorpsQuandPret;
                return;
            }
            var prefab = TrouverPrefab("Joueur");
            if (!prefab || !prefab.GetComponent<CorpsJoueur>()) return;
            EditorPrefs.SetBool(CleReglagesCorps, true);
            string resultat = "rien à changer";
            ModifierPrefab(AssetDatabase.GetAssetPath(prefab), contenu =>
            {
                var corps = new SerializedObject(contenu.GetComponent<CorpsJoueur>());
                var avance = corps.FindProperty("avanceRegardBas");
                if (avance == null || !Mathf.Approximately(avance.floatValue, 0.2f)) return false;
                avance.floatValue = 0.3f;
                corps.ApplyModifiedPropertiesWithoutUndo();
                resultat = "avanceRegardBas 0,20 -> 0,30";
                return true;
            });
            Debug.Log($"Ranch : réglages du corps du joueur : {resultat}.");
        }

        // Choix de Benjamin (2026-10-26) : « on a l'impression qu'il court » -> une vraie marche. Walk_1 va à 1,53 m/s ; à 3 m/s (sa valeur),
        // c'était la course ralentie qui jouait. Vitesse de marche du Joueur 3 -> 1,8 m/s (seulement si elle vaut encore 3).
        static string CleVitesseMarche => "Ranch.VitesseMarche1." + Application.dataPath.GetHashCode();

        [InitializeOnLoadMethod]
        static void VitesseMarcheSiPret()
        {
            EditorApplication.delayCall += VitesseMarcheQuandPret;
        }

        static void VitesseMarcheQuandPret()
        {
            if (Application.isBatchMode || EditorPrefs.GetBool(CleVitesseMarche, false)) return;
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += VitesseMarcheQuandPret;
                return;
            }
            var prefab = TrouverPrefab("Joueur");
            if (!prefab || !prefab.GetComponent<Joueur>()) return;
            EditorPrefs.SetBool(CleVitesseMarche, true);
            string resultat = "rien à changer (elle ne valait plus 3)";
            ModifierPrefab(AssetDatabase.GetAssetPath(prefab), contenu =>
            {
                var joueur = new SerializedObject(contenu.GetComponent<Joueur>());
                var vitesse = joueur.FindProperty("vitesseMarche");
                if (vitesse == null || !Mathf.Approximately(vitesse.floatValue, 3f)) return false;
                vitesse.floatValue = 1.8f;
                joueur.ApplyModifiedPropertiesWithoutUndo();
                resultat = "vitesseMarche 3 -> 1,8 m/s";
                return true;
            });
            Debug.Log($"Ranch : marche du joueur : {resultat}.");
        }

        // Avec la marche à 1,8 m/s, la course pure passe à 4 m/s : le seuilCourse de CorpsJoueur suit le contrôleur (seulement s'il vaut encore 2,5).
        static string CleSeuilCourse => "Ranch.SeuilCourse1." + Application.dataPath.GetHashCode();

        [InitializeOnLoadMethod]
        static void SeuilCourseSiPret()
        {
            EditorApplication.delayCall += SeuilCourseQuandPret;
        }

        static void SeuilCourseQuandPret()
        {
            if (Application.isBatchMode || EditorPrefs.GetBool(CleSeuilCourse, false)) return;
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += SeuilCourseQuandPret;
                return;
            }
            var prefab = TrouverPrefab("Joueur");
            if (!prefab || !prefab.GetComponent<CorpsJoueur>()) return;
            EditorPrefs.SetBool(CleSeuilCourse, true);
            AjoutModeleJoueur.PreparerSiBesoin();   // les positions des courses dans le contrôleur
            ModifierPrefab(AssetDatabase.GetAssetPath(prefab), contenu =>
            {
                var corps = new SerializedObject(contenu.GetComponent<CorpsJoueur>());
                var seuil = corps.FindProperty("seuilCourse");
                if (seuil == null || !Mathf.Approximately(seuil.floatValue, 2.5f)) return false;
                seuil.floatValue = 4f;
                corps.ApplyModifiedPropertiesWithoutUndo();
                Debug.Log("Ranch : seuilCourse du corps 2,5 -> 4 m/s.");
                return true;
            });
        }

        [MenuItem("Ranch/Migrations/Joueur : mettre le corps animé dans le prefab Joueur")]
        public static void MettreCorpsDansLeJoueur()
        {
            AjoutModeleJoueur.PreparerSiBesoin();
            var prefab = TrouverPrefab("Joueur");
            var modele = AssetDatabase.LoadAssetAtPath<GameObject>(CheminJoueurModele);
            var controleur = AssetDatabase.LoadAssetAtPath<AnimatorController>(CheminControleurJoueur);
            if (!prefab || !modele || !controleur)
            {
                Debug.LogError("Ranch : corps du joueur impossible : il manque le prefab Joueur, Joueur/JoueurModele ou Modeles/Joueur/JoueurCorps.controller " +
                               "(lance d'abord « Ranch > Migrations > Joueur : importer le modèle animé (Modular Man) »).");
                return;
            }
            AjoutModeleJoueur.ReglerDeplacement(controleur);
            AjoutModeleJoueur.CompleterAnimations(controleur);

            string chemin = AssetDatabase.GetAssetPath(prefab);
            string resultat = "rien";
            string copie = null;
            ModifierPrefab(chemin, contenu =>
            {
                if (contenu.transform.Find("CorpsAnime"))
                {
                    resultat = "le corps est déjà dans le prefab, rien n'est touché";
                    return false;
                }
                var joueur = contenu.GetComponent<Joueur>();
                var camProp = joueur ? new SerializedObject(joueur).FindProperty("cameraJoueur") : null;
                var camera = camProp != null ? camProp.objectReferenceValue as Transform : null;
                if (!joueur || !camera)
                {
                    resultat = "le prefab n'a pas son script Joueur ou sa caméra : rien n'est touché";
                    return false;
                }

                // Copie de sécurité (hors de Assets : Unity ne la voit pas).
                string dossier = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Sauvegardes");
                Directory.CreateDirectory(dossier);
                copie = Path.Combine(dossier, "Joueur-avant-corps.prefab");
                if (!File.Exists(copie)) File.Copy(Path.Combine(Path.GetDirectoryName(Application.dataPath), chemin), copie);

                // 1. Le corps, pieds au sol.
                var corps = (GameObject)PrefabUtility.InstantiatePrefab(modele, contenu.transform);
                corps.name = "CorpsAnime";
                corps.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                corps.transform.localScale = Vector3.one;
                var animator = corps.GetComponentInChildren<Animator>(true);

                // 2. Les yeux du modèle à la hauteur de la caméra, la caméra juste devant le visage.
                var tete = animator.GetBoneTransform(HumanBodyBones.Head);
                Vector3 teteLocale = contenu.transform.InverseTransformPoint(tete.position);
                float yeux = teteLocale.y + YeuxAuDessusDeLaTete;
                Vector3 cam = camera.localPosition;
                float echelle = cam.y / yeux;
                string taille = $"yeux du modèle à {yeux:F2} m, caméra à {cam.y:F2} m : échelle {echelle:F2}";
                if (echelle < 0.85f || echelle > 1.2f)
                {
                    taille += " hors des bornes 0,85-1,2 : gardée à 1 (régler la hauteur de la caméra ou l'échelle de « CorpsAnime » à la main)";
                    echelle = 1f;
                }
                corps.transform.localScale = Vector3.one * echelle;
                float recul = cam.z - (teteLocale.z + YeuxDevantLaTete) * echelle - CameraDevantLesYeux;
                corps.transform.localPosition = new Vector3(cam.x, 0f, recul);

                // 3. Le pilote, la tête cachée pour soi.
                var pilote = contenu.GetComponent<CorpsJoueur>();
                if (!pilote) pilote = contenu.AddComponent<CorpsJoueur>();
                Lier(pilote, "animator", animator);
                var pieces = corps.GetComponentsInChildren<Renderer>(true).Where(r => PiecesDeTete.Any(p => r.name.StartsWith(p))).ToArray();
                Regler(pilote, "tete", p =>
                {
                    p.arraySize = pieces.Length;
                    for (int i = 0; i < pieces.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = pieces[i];
                });

                // Ce qui se voyait déjà du joueur (un ancien corps ?) : signalé, pas touché.
                var autres = contenu.GetComponentsInChildren<MeshRenderer>(true)
                    .Where(r => !r.transform.IsChildOf(corps.transform) && !r.transform.IsChildOf(camera))
                    .Select(r => r.name).ToArray();
                resultat = $"corps posé ({taille} ; reculé de {-recul:F2} m) ; tête cachée pour soi : {string.Join(", ", pieces.Select(r => r.name))}" +
                           (autres.Length > 0 ? $" ; autres rendus visibles du prefab, NON touchés : {string.Join(", ", autres)}" : "");
                return true;
            });
            AssetDatabase.SaveAssets();
            Debug.Log($"Ranch : joueur : {resultat}." + (copie != null ? $" Copie du prefab d'avant : {copie}." : ""));
        }
    }
}
