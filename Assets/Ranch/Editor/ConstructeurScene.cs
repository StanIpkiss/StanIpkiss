using System.IO;
using UnityEditor;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Ranch.Editeur
{
    // Génère toute la scène de test avec des primitives : rien n'est placé à la
    // main, donc on peut tout reconstruire en un clic après une modification.
    // L'asset de réglages n'est créé qu'une seule fois : reconstruire la scène
    // ne fait jamais perdre l'équilibrage en cours.
    [InitializeOnLoad]
    public static partial class ConstructeurScene
    {
        // À incrémenter quand ce générateur change. Rien n'est reconstruit tout seul (les réglages faits
        // dans une scène seraient perdus) : une scène pas à jour est seulement signalée dans la console,
        // on la reconstruit quand on veut avec le menu « Ranch > Construire… » (qui demande confirmation).
        // Les commandes qui modifient les scènes existantes sans les reconstruire sont dans Editor/Migrations.
        const int VersionGenerateur = 101;

        const string DossierRanch = "Assets/Ranch";
        const string DossierGenere = "Assets/Ranch/Genere";
        const string DossierMateriaux = "Assets/Ranch/Genere/Materiaux";
        const string CheminScene = "Assets/Ranch/Scenes/RanchTest.unity";
        const string CheminReglages = "Assets/Ranch/ReglagesRanch.asset";
        const string DossierNourritures = "Assets/Ranch/Nourritures";
        // Prefabs créés une seule fois (comme les réglages) : on peut les modifier, ils ne sont jamais écrasés.
        const string DossierPrefabs = "Assets/Ranch/Prefabs";
        // Sous-dossiers de Prefabs où ranger les nouveaux prefabs (comme Benjamin les a organisés).
        const string DossierVehicules = "Vehicules", DossierPnj = "NPC", DossierAnimaux = "Animaux", DossierPoulailler = "Poulailler",
            DossierFerme = "Ferme", DossierObjets = "Objets";
        const string CheminMateriauParticules = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/ParticlesUnlit.mat";

        // Plan du ranch, en mètres (nord = +Z). Le joueur part du sud,
        // la source est sur le chemin du pâturage.
        static readonly Vector3 CentrePaturage = new Vector3(0f, 0f, 12f);
        // Le pâturage frais, à l'ouest : un couloir de 2 m et deux barrières face à face le relient au premier.
        static readonly Vector3 CentrePaturageFrais = new Vector3(-32f, 0f, 12f);
        static readonly Vector2 TaillePaturage = new Vector2(30f, 24f);
        const float LargeurPortail = 4f;
        // Abreuvoir et râtelier, au sud de chaque pâturage (repère du pâturage).
        // (z compté depuis le bord sud, à l'intérieur)
        static readonly Vector3 AbreuvoirDansPaturage = new Vector3(5f, 0f, 3f);
        static readonly Vector3 RatelierDansPaturage = new Vector3(-6f, 0f, 3f);
        static readonly Vector3 PositionGrange = new Vector3(-12f, 0f, -12f);
        // Sur le chemin devant la cour : la remorque (derrière, vers l'ouest) reste hors de la grange.
        static readonly Vector3 PositionCamionnette = new Vector3(3f, 0f, -21f);
        // Le fournisseur, au coin opposé de la carte : il faut y aller en camionnette.
        static readonly Vector3 PositionFournisseur = new Vector3(36f, 0f, -38f);
        static readonly Vector3 PositionSource = new Vector3(9f, 0f, -7f);
        // Le filet coule vers l'ouest : on arrive du sud et la caméra du mini-jeu le voit de profil.
        static readonly Quaternion RotationSource = Quaternion.Euler(0f, -90f, 0f);
        static readonly Vector3 PositionJoueur = new Vector3(0f, 0.05f, -13f);
        static readonly Vector3 PositionAcheteur = new Vector3(4f, 0f, -18f);
        // Pas de maison dans la scène de test : le lit est dans la cour, près du départ du joueur.
        static readonly Vector3 PositionLit = new Vector3(-4f, 0f, -15f);
        // Le troupeau de départ : un taureau et une vache (position par rapport au centre du pâturage).
        static readonly (Vector3 position, Bovin.Sexe sexe)[] Troupeau =
        {
            (new Vector3(-4f, 0f, 2f), Bovin.Sexe.Taureau), (new Vector3(3f, 0f, 4f), Bovin.Sexe.Vache)
        };
        static readonly Color CouleurCiel = new Color(0.55f, 0.74f, 0.93f);

        static string CleVersion => "Ranch.VersionScene." + Application.dataPath;

        // Une couleur franche par élément pour tout reconnaître d'un coup d'œil.
        class Materiaux
        {
            public Material terre, herbe, cloture, boisSombre, roche, rocheSombre;
            public Material auge, eau;
            public Material robe, pattes, cornes, museau;
            public Material douelleClaire, douelleFoncee, corde, plastiqueBonbonne, eauRecipient;
            public Material particules, filetEau;
            public Material foin, murGrange, toitGrange, metal, boisRatelier, chapeauChien;
            public Material foinFaible, foinEleve, carrosserie;
            public Material prairie, feuillage, murMaison, toile;
            public Material boisGris, boisPeint, vitre;
        }

        static ConstructeurScene()
        {
            if (Application.isBatchMode) return;
            EditorApplication.delayCall += SignalerScenesPerimees;
        }

        // Une scène générée plus ancienne que le générateur : on le dit, sans rien toucher.
        static void SignalerScenesPerimees()
        {
            foreach (var scene in ScenesGenerees)
                if (File.Exists(scene.chemin) && EditorPrefs.GetInt(scene.cle, 0) < VersionGenerateur)
                    Debug.Log($"Ranch : {scene.chemin} n'a pas les dernières modifications du générateur. " +
                              "Reconstruis-la avec le menu « Ranch > Construire… » quand tu veux (les réglages faits dans la scène seront perdus).");
        }

        // Les scènes générées : chemin et clé de version.
        static (string chemin, string cle)[] ScenesGenerees => new[]
        {
            (CheminScene, CleVersion),
            (CheminNiveau1, CleVersionNiveau1),
            (CheminCartePrincipale, CleVersionCartePrincipale),
            (CheminBacASable, CleVersionBacASable),
        };

        [OutilRanch("Ranch/Construire la scène de test")]
        public static void Construire()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Ranch : quitte le mode Play avant de construire la scène.");
                return;
            }
            if (!ConfirmerReconstruction(CheminScene)) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            CreerDossier("Assets", "Ranch");
            CreerDossier(DossierRanch, "Genere");
            CreerDossier(DossierGenere, "Materiaux");

            // Nouvelle scène AVANT de régénérer le prefab : l'ancienne scène qui
            // l'utilisait est ainsi déjà fermée.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Chargés APRÈS NewScene : elle décharge les assets non modifiés, et une
            // référence obtenue avant deviendrait nulle une fois branchée dans la scène.
            var reglages = ChargerOuCreerReglages();
            var n = ChargerOuCreerNourritures();
            var m = CreerMateriaux();

            ConstruireEnvironnement(m, m.terre);

            var temps = new GameObject("Temps").AddComponent<Temps>();
            Lier(temps, "reglages", reglages);
            ConstruireJourNuit(reglages, temps);

            // Deux pâturages côte à côte, chacun avec son abreuvoir et son râtelier.
            // Chacun a une barrière face à l'autre : c'est par là que le joueur fait passer le troupeau.
            var paturage = ConstruirePaturage(m, reglages, temps, n.herbe, "Paturage", CentrePaturage, TaillePaturage, sud: true, ouest: true, est: false,
                porteTroupeau: new Vector3(-TaillePaturage.x / 2f, 0f, 0f), versInterieur: Vector3.right, nomAffiche: "le pâturage de l'est");
            ConstruirePaturage(m, reglages, temps, n.herbe, "PaturageFrais", CentrePaturageFrais, TaillePaturage, sud: false, ouest: false, est: true,
                porteTroupeau: new Vector3(TaillePaturage.x / 2f, 0f, 0f), versInterieur: Vector3.left, nomAffiche: "le pâturage de l'ouest");
            var modeleBovin = ConstruirePrefabBovin(m, reglages);
            PlacerBovins(modeleBovin, paturage);
            var stock = ConstruireGrange(m, reglages, n.foinFaible, PositionGrange, out var placeStock);
            var camionnette = ConstruireCamionnette(m, reglages, stock, placeStock, PositionCamionnette);
            var placesFournisseur = ConstruireFournisseur(m, reglages, n, camionnette);
            Regler(camionnette, "places", p =>
            {
                p.arraySize = 1 + placesFournisseur.Length;
                p.GetArrayElementAtIndex(0).objectReferenceValue = placeStock;
                for (int i = 0; i < placesFournisseur.Length; i++) p.GetArrayElementAtIndex(1 + i).objectReferenceValue = placesFournisseur[i];
            });
            ConstruireSource(m, reglages, PositionSource);

            ConstruireJoueurEtVente(m, reglages, ConstruireRemorque(m, camionnette), PositionJoueur, PositionAcheteur, PositionJoueur, out _, out _);
            ConstruireBoucher(m, reglages, PositionAcheteur + new Vector3(3f, 0f, 0f), PositionJoueur);
            ConstruireLit(temps, null, PositionLit, Quaternion.identity);
            ConstruireAffichageHeure(temps);

            LierPancartes();
            DonnerHorairesAuxCommercants();
            ConstruireSauvegarde(reglages, n, modeleBovin, camionnette, stock);
            EditorSceneManager.SaveScene(scene, CheminScene);
            AssetDatabase.SaveAssets();
            EditorPrefs.SetInt(CleVersion, VersionGenerateur);
            Debug.Log($"Ranch : scène générée ({CheminScene}). Appuie sur Play. " +
                      $"Les réglages sont dans {CheminReglages}.");
        }

        // ───────────────────────────── Assets ─────────────────────────────

        static void CreerDossier(string parent, string nom)
        {
            if (!AssetDatabase.IsValidFolder($"{parent}/{nom}")) AssetDatabase.CreateFolder(parent, nom);
        }

        static ReglagesRanch ChargerOuCreerReglages()
        {
            var reglages = AssetDatabase.LoadAssetAtPath<ReglagesRanch>(CheminReglages);
            if (reglages) return reglages;
            reglages = ScriptableObject.CreateInstance<ReglagesRanch>();
            AssetDatabase.CreateAsset(reglages, CheminReglages);
            return reglages;
        }

        class Nourritures
        {
            public Nourriture herbe, foinFaible, foinMoyen, foinEleve;
        }

        // Une fiche par nourriture, créée seulement si elle n'existe pas : les réglages faits
        // dans l'Inspector ne sont jamais écrasés. Valeurs de départ : aucune qualité n'est
        // toujours la meilleure.
        static Nourritures ChargerOuCreerNourritures()
        {
            CreerDossier(DossierRanch, "Nourritures");
            return new Nourritures
            {
                herbe = FicheNourriture("Herbe", TypeNourriture.Herbe, QualiteNourriture.Moyenne,
                    valeur: 2f, gain: 0.8f, EffetSante.Neutre, sante: 0f, conservation: 99999f, encombrement: 1f),
                // Faible : se garde longtemps ; rassasie peu ; seule plusieurs jours, la santé baisse un peu.
                foinFaible = FicheNourriture("FoinFaible", TypeNourriture.Foin, QualiteNourriture.Faible,
                    valeur: 1f, gain: 0.3f, EffetSante.NegatifALaLongue, sante: 0.3f, conservation: 400f, encombrement: 1f),
                // Moyenne : équilibrée, aucun effet négatif, aucun bonus.
                foinMoyen = FicheNourriture("FoinMoyen", TypeNourriture.Foin, QualiteNourriture.Moyenne,
                    valeur: 2f, gain: 0.8f, EffetSante.Neutre, sante: 0f, conservation: 150f, encombrement: 1f),
                // Élevée : rassasie beaucoup, prise de poids rapide ; s'abîme vite.
                foinEleve = FicheNourriture("FoinEleve", TypeNourriture.Foin, QualiteNourriture.Elevee,
                    valeur: 3f, gain: 1.8f, EffetSante.Neutre, sante: 0f, conservation: 50f, encombrement: 1f),
            };
        }

        static Nourriture FicheNourriture(string nom, TypeNourriture type, QualiteNourriture qualite, float valeur, float gain,
            EffetSante effet, float sante, float conservation, float encombrement)
        {
            string chemin = $"{DossierNourritures}/{nom}.asset";
            var fiche = AssetDatabase.LoadAssetAtPath<Nourriture>(chemin);
            if (fiche) return fiche;
            fiche = ScriptableObject.CreateInstance<Nourriture>();
            fiche.type = type;
            fiche.qualite = qualite;
            fiche.valeurNutritive = valeur;
            fiche.gainPoids = gain;
            fiche.effetSante = effet;
            fiche.santeParMinute = sante;
            fiche.conservationMinutes = conservation;
            fiche.encombrement = encombrement;
            AssetDatabase.CreateAsset(fiche, chemin);
            return fiche;
        }

        // Les textes sont en TextMeshPro : sa police et ses réglages de base (« TMP Essential Resources »)
        // sont importés une fois dans le projet, sinon les textes n'auraient pas de police.
        static void PreparerTextMeshPro()
        {
            if (TMP_Settings.instance != null && TMP_Settings.defaultFontAsset != null) return;
            const string paquet = "Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage";
            Debug.Log("Ranch : import des ressources de base de TextMeshPro.");
            AssetDatabase.ImportPackage(paquet, false);
            AssetDatabase.Refresh();
            if (TMP_Settings.instance == null)
                Debug.LogError("Ranch : TextMeshPro n'est pas prêt. Menu Window > TextMeshPro > Import TMP Essential Resources, puis reconstruis la scène.");
        }

        static Materiaux CreerMateriaux()
        {
            PreparerTextMeshPro();
            var particules = AssetDatabase.LoadAssetAtPath<Material>(CheminMateriauParticules);
            if (!particules) Debug.LogError($"Ranch : matériau de particules URP introuvable ({CheminMateriauParticules}).");

            return new Materiaux
            {
                terre = Materiau("Terre", new Color(0.42f, 0.35f, 0.25f)),
                herbe = Materiau("Herbe", new Color(0.25f, 0.6f, 0.2f)),
                cloture = Materiau("Cloture", new Color(0.93f, 0.91f, 0.86f)),
                boisSombre = Materiau("BoisSombre", new Color(0.33f, 0.21f, 0.12f)),
                roche = Materiau("Roche", new Color(0.52f, 0.5f, 0.47f)),
                rocheSombre = Materiau("RocheSombre", new Color(0.38f, 0.37f, 0.35f)),
                auge = Materiau("Auge", new Color(0.36f, 0.43f, 0.52f)),
                eau = Materiau("Eau", new Color(0.2f, 0.55f, 0.95f)),
                robe = Materiau("BoeufRobe", new Color(0.45f, 0.28f, 0.16f)),
                pattes = Materiau("BoeufPattes", new Color(0.22f, 0.15f, 0.1f)),
                cornes = Materiau("BoeufCornes", new Color(0.95f, 0.93f, 0.85f)),
                museau = Materiau("BoeufMuseau", new Color(0.88f, 0.6f, 0.6f)),
                douelleClaire = Materiau("SeauDouelleClaire", new Color(0.72f, 0.52f, 0.3f)),
                douelleFoncee = Materiau("SeauDouelleFoncee", new Color(0.58f, 0.4f, 0.22f)),
                corde = Materiau("SeauCorde", new Color(0.8f, 0.72f, 0.5f)),
                plastiqueBonbonne = MateriauTransparent("BonbonnePlastique", new Color(0.35f, 0.6f, 0.95f, 0.5f)),
                eauRecipient = MateriauEauRecipient("EauRecipient"),
                particules = particules,
                filetEau = MateriauFilet(particules),
                foin = Materiau("Foin", new Color(0.9f, 0.78f, 0.25f)),
                murGrange = Materiau("MurGrange", new Color(0.62f, 0.2f, 0.14f)),
                toitGrange = Materiau("ToitGrange", new Color(0.25f, 0.22f, 0.22f)),
                metal = Materiau("Metal", new Color(0.55f, 0.57f, 0.6f)),
                boisRatelier = Materiau("BoisRatelier", new Color(0.6f, 0.45f, 0.28f)),
                chapeauChien = Materiau("Chien", new Color(0.12f, 0.1f, 0.1f)),
                foinFaible = Materiau("FoinFaible", new Color(0.55f, 0.55f, 0.55f)),
                foinEleve = Materiau("FoinEleve", new Color(0.35f, 0.75f, 0.2f)),
                carrosserie = Materiau("Carrosserie", new Color(0.2f, 0.35f, 0.6f)),
                prairie = Materiau("Prairie", new Color(0.42f, 0.5f, 0.28f)),
                feuillage = Materiau("Feuillage", new Color(0.18f, 0.4f, 0.16f)),
                murMaison = Materiau("MurMaison", new Color(0.86f, 0.78f, 0.62f)),
                toile = Materiau("Toile", new Color(0.75f, 0.2f, 0.18f)),
                boisGris = Materiau("BoisGris", new Color(0.56f, 0.52f, 0.47f)),
                boisPeint = Materiau("BoisPeint", new Color(0.28f, 0.45f, 0.5f)),
                vitre = Materiau("Vitre", new Color(0.22f, 0.3f, 0.38f)),
            };
        }

        // Le filet de la source est une ligne : même matériau transparent que les particules,
        // mais sans la texture ronde (étirée sur une ligne, elle effacerait les extrémités).
        static Material MateriauFilet(Material particules)
        {
            const string chemin = DossierMateriaux + "/FiletEau.mat";
            var materiau = AssetDatabase.LoadAssetAtPath<Material>(chemin);
            if (materiau == null)
            {
                materiau = new Material(particules);
                AssetDatabase.CreateAsset(materiau, chemin);
            }
            else materiau.CopyPropertiesFromMaterial(particules);
            materiau.mainTexture = null;
            EditorUtility.SetDirty(materiau);
            return materiau;
        }

        // Matériaux enregistrés comme assets (et non créés en mémoire) pour
        // qu'ils survivent à la sauvegarde de la scène et au prefab.
        static Material Materiau(string nom, Color couleur, bool nonEclaire = false)
        {
            Shader shader = Shader.Find(nonEclaire ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find(nonEclaire ? "Unlit/Color" : "Standard");

            string chemin = $"{DossierMateriaux}/{nom}.mat";
            var materiau = AssetDatabase.LoadAssetAtPath<Material>(chemin);
            if (materiau == null)
            {
                materiau = new Material(shader);
                AssetDatabase.CreateAsset(materiau, chemin);
            }
            else materiau.shader = shader;

            materiau.color = couleur;
            if (materiau.HasProperty("_Smoothness")) materiau.SetFloat("_Smoothness", 0.1f);
            if (materiau.HasProperty("_Glossiness")) materiau.SetFloat("_Glossiness", 0.1f);
            EditorUtility.SetDirty(materiau);
            return materiau;
        }

        // L'eau d'un récipient fermé : coupée à plat par le shader EauDansRecipient (plan donné par Seau.cs).
        static Material MateriauEauRecipient(string nom)
        {
            string chemin = $"{DossierMateriaux}/{nom}.mat";
            var shader = Shader.Find("Ranch/EauDansRecipient");
            if (!shader) Debug.LogError("Ranch : shader « Ranch/EauDansRecipient » introuvable.");
            var materiau = AssetDatabase.LoadAssetAtPath<Material>(chemin);
            if (materiau == null)
            {
                materiau = new Material(shader);
                AssetDatabase.CreateAsset(materiau, chemin);
            }
            else materiau.shader = shader;
            EditorUtility.SetDirty(materiau);
            return materiau;
        }

        // Matériau translucide (URP Lit en surface transparente) : on voit ce qu'il y a derrière.
        static Material MateriauTransparent(string nom, Color couleur)
        {
            var materiau = Materiau(nom, couleur);
            materiau.SetFloat("_Surface", 1f);
            materiau.SetFloat("_Blend", 0f);
            materiau.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            materiau.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            materiau.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            materiau.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            materiau.SetFloat("_ZWrite", 0f);
            materiau.SetFloat("_Smoothness", 0.6f);
            materiau.SetOverrideTag("RenderType", "Transparent");
            materiau.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            materiau.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(materiau);
            return materiau;
        }

        // ───────────────────────────── Monde ─────────────────────────────

        // Le soleil, la lumière ambiante, et (sauf « solEtLimites » faux : la carte principale a son propre relief)
        // un sol plat de 100 m bordé de murs invisibles.
        static void ConstruireEnvironnement(Materiaux m, Material sol, bool solEtLimites = true)
        {
            var soleil = new GameObject("Soleil");
            var lumiere = soleil.AddComponent<Light>();
            lumiere.type = LightType.Directional;
            lumiere.color = new Color(1f, 0.96f, 0.88f);
            lumiere.intensity = 1.2f;
            lumiere.shadows = LightShadows.Soft;
            soleil.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            RenderSettings.sun = lumiere;

            // Lumière ambiante fixe : pas besoin de « baker » l'éclairage pour y voir clair.
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.7f, 0.82f);
            RenderSettings.ambientEquatorColor = new Color(0.52f, 0.52f, 0.47f);
            RenderSettings.ambientGroundColor = new Color(0.3f, 0.27f, 0.22f);
            if (!solEtLimites) return;

            Bloc(PrimitiveType.Plane, "Sol", null, Vector3.zero, new Vector3(10f, 1f, 10f), sol);

            // Murs invisibles au bord du sol pour ne pas tomber dans le vide.
            var limites = new GameObject("Limites").transform;
            const float demi = 48f;
            MurInvisible(limites, new Vector3(0f, 2f, demi), new Vector3(2f * demi, 4f, 1f));
            MurInvisible(limites, new Vector3(0f, 2f, -demi), new Vector3(2f * demi, 4f, 1f));
            MurInvisible(limites, new Vector3(demi, 2f, 0f), new Vector3(1f, 4f, 2f * demi));
            MurInvisible(limites, new Vector3(-demi, 2f, 0f), new Vector3(1f, 4f, 2f * demi));
        }

        static void MurInvisible(Transform parent, Vector3 position, Vector3 taille)
        {
            var mur = new GameObject("Mur");
            mur.transform.SetParent(parent, false);
            mur.transform.localPosition = position;
            mur.AddComponent<BoxCollider>().size = taille;
        }

        // Un pâturage de départ de la scène : instance d'un prefab de Prefabs/Paturage, un par forme (taille,
        // côtés ouverts, côté de la porte du troupeau). Le nom affiché et l'horloge sont réglés sur l'instance.
        static Paturage ConstruirePaturage(Materiaux m, ReglagesRanch reglages, Temps temps, Nourriture herbe, string nom, Vector3 centre, Vector2 taille,
            bool sud, bool ouest, bool est, Vector3 porteTroupeau, Vector3 versInterieur, string nomAffiche)
        {
            string ouvertures = (sud ? "S" : "") + (ouest ? "O" : "") + (est ? "E" : "");
            string porte = versInterieur == Vector3.right ? "O" : versInterieur == Vector3.left ? "E" : versInterieur == Vector3.back ? "N" : "S";
            string nomPrefab = $"Paturage{taille.x:0}x{taille.y:0}_Ouvert{ouvertures}_Porte{porte}";
            var t = InstancierPrefab(nomPrefab, () => ConstruireModelePaturage(m, reglages, herbe, nom, taille, sud, ouest, est,
                porteTroupeau, versInterieur, nomAffiche).transform, centre, Quaternion.identity, DossierPaturages);
            t.name = nom;
            var paturage = t.GetComponent<Paturage>();
            if (temps) Lier(paturage, "temps", temps);
            Regler(paturage, "nomAffiche", p => p.stringValue = nomAffiche);
            Regler(t.GetComponent<Deplacable>(), "nom", p => p.stringValue = nomAffiche);
            return paturage;
        }

        // Le modèle d'un pâturage, à l'origine : herbe, clôture, abreuvoir et râtelier, pancarte. Sans horloge
        // (le pâturage la trouve dans la scène).
        static Paturage ConstruireModelePaturage(Materiaux m, ReglagesRanch reglages, Nourriture herbe, string nom, Vector2 taille,
            bool sud, bool ouest, bool est, Vector3 porteTroupeau, Vector3 versInterieur, string nomAffiche)
        {
            var racine = new GameObject(nom);
            var t = racine.transform;

            // Un plan Unity fait 10 m : on divise la taille voulue par 10.
            var sol = Bloc(PrimitiveType.Plane, "Herbe", t, new Vector3(0f, 0.02f, 0f),
                new Vector3(taille.x / 10f, 1f, taille.y / 10f), m.herbe, false);

            ConstruireCloture(t, m, taille, sud, ouest, est);

            var abreuvoir = ConstruireAbreuvoir(m, reglages, t.TransformPoint(AbreuvoirDansPaturage + Vector3.back * taille.y / 2f));
            abreuvoir.transform.SetParent(t, true);
            var ratelier = ConstruireRatelier(m, reglages, t.TransformPoint(RatelierDansPaturage + Vector3.back * taille.y / 2f));
            ratelier.transform.SetParent(t, true);

            var paturage = racine.AddComponent<Paturage>();
            Lier(paturage, "reglages", reglages);
            Lier(paturage, "abreuvoir", abreuvoir);
            Lier(paturage, "ratelier", ratelier);
            Lier(paturage, "herbe", herbe);
            var porte = Vide("PorteTroupeau", t, porteTroupeau);
            porte.localRotation = Quaternion.LookRotation(versInterieur);
            Lier(paturage, "porte", porte);
            Regler(paturage, "nomAffiche", p => p.stringValue = nomAffiche);
            Lier(paturage, "sol", sol.GetComponent<Renderer>());
            Regler(paturage, "taille", p => p.vector2Value = taille);
            Regler(paturage, "niveau", p => p.intValue = reglages.NiveauPourTaille(taille));

            // La pancarte, accrochée dehors sur la clôture, à droite de l'entrée sud, qu'on prend en main.
            var pancarte = Vide("Pancarte", t, PositionPancartePaturage(LargeurPortail / 2f + 1.2f, taille));
            var panneau = AccrocherPanneau(pancarte, HauteurPancartePaturage, m.boisSombre, m.cloture);
            var composant = pancarte.gameObject.AddComponent<Pancarte>();
            Lier(composant, "paturage", paturage);
            Lier(composant, "panneau", panneau);
            AjouterCoffrePaturage(t, taille, PrefabCoffre(), CasesCoffrePaturage(reglages.NiveauPourTaille(taille)));

            // Déplaçable depuis le PC : la clôture, plus la pancarte au sud.
            var deplacable = racine.AddComponent<Deplacable>();
            Regler(deplacable, "nom", p => p.stringValue = nomAffiche);
            Regler(deplacable, "centreEmprise", p => p.vector2Value = new Vector2(0f, -0.6f));
            Regler(deplacable, "emprise", p => p.vector2Value = new Vector2(taille.x + 0.6f, taille.y + 1.8f));
            Lier(deplacable, "image", Photographier(racine, "Element " + nomAffiche, cadreAuSol: true));
            return paturage;
        }

        // La pancarte d'un pâturage, contre la lisse du haut de la clôture sud (lisses de 8 cm d'épaisseur, voir Troncon).
        const float HauteurPancartePaturage = 0.85f;
        static Vector3 PositionPancartePaturage(float x, Vector2 taille) => new Vector3(x, 0f, -taille.y / 2f - 0.06f);

        // Le panneau accroché d'une pancarte (pâturage ou poulailler), le même que celui qu'on tient en main (voir
        // ConstruirePancarteEnMain) : une planche de 0,3 × 0,42 m dans son cadre sombre, le cadre côté clôture (+Z).
        static Transform AccrocherPanneau(Transform pancarte, float hauteur, Material bois, Material planche)
        {
            const float largeur = 0.3f, haut = 0.42f;
            var panneau = Vide("Panneau", pancarte, new Vector3(0f, hauteur, 0f));
            Bloc(PrimitiveType.Cube, "Cadre", panneau, new Vector3(0f, 0f, 0.012f), new Vector3(largeur + 0.03f, haut + 0.03f, 0.012f), bois, false);
            Bloc(PrimitiveType.Cube, "Planche", panneau, Vector3.zero, new Vector3(largeur, haut, 0.01f), planche);
            return panneau;
        }

        // Une ouverture (barrière) au milieu de chaque côté demandé.
        static void ConstruireCloture(Transform paturage, Materiaux m, Vector2 taille, bool sud, bool ouest, bool est)
        {
            var cloture = Vide("Cloture", paturage, Vector3.zero);
            float x = taille.x / 2f, z = taille.y / 2f;

            Cote(cloture, new Vector3(-x, 0f, z), new Vector3(x, 0f, z), false, m);    // nord
            Cote(cloture, new Vector3(-x, 0f, -z), new Vector3(x, 0f, -z), sud, m);   // sud
            Cote(cloture, new Vector3(-x, 0f, -z), new Vector3(-x, 0f, z), ouest, m); // ouest
            Cote(cloture, new Vector3(x, 0f, -z), new Vector3(x, 0f, z), est, m);     // est
        }

        static void Cote(Transform cloture, Vector3 a, Vector3 b, bool ouverture, Materiaux m)
        {
            if (!ouverture)
            {
                Troncon(cloture, a, b, m.cloture);
                return;
            }
            Vector3 milieu = (a + b) / 2f;
            Vector3 demi = (b - a).normalized * (LargeurPortail / 2f);
            Troncon(cloture, a, milieu - demi, m.cloture);
            Troncon(cloture, milieu + demi, b, m.cloture);
            // Grands poteaux sombres pour repérer la barrière de loin.
            Bloc(PrimitiveType.Cube, "Barriere", cloture, milieu - demi + Vector3.up * 1.1f, new Vector3(0.25f, 2.2f, 0.25f), m.boisSombre);
            Bloc(PrimitiveType.Cube, "Barriere", cloture, milieu + demi + Vector3.up * 1.1f, new Vector3(0.25f, 2.2f, 0.25f), m.boisSombre);
            // La barrière qui ferme l'ouverture (fermée au départ) : gonds sur le poteau côté b, battant vers a.
            AjouterBarriereOuverture(cloture, milieu + demi, b - a);
        }

        // Une barrière de pâturage (prefab Barriere) sur un emplacement de la clôture, à sa place exacte : le prefab
        // imbriqué n'a aucune position à retenir. « direction » : de l'autre poteau vers les gonds.
        static void AjouterBarriereOuverture(Transform cloture, Vector3 gonds, Vector3 direction)
        {
            direction.y = 0f;
            var emplacement = Vide("EmplacementBarriere", cloture, new Vector3(gonds.x, 0f, gonds.z));
            emplacement.localRotation = Quaternion.LookRotation(direction.normalized);
            var barriere = (GameObject)PrefabUtility.InstantiatePrefab(PrefabModele("Barriere", ConstruireModeleBarriere, DossierPaturages), emplacement);
            barriere.name = "BarrierePaturage";
        }

        static void Troncon(Transform parent, Vector3 a, Vector3 b, Material materiau)
        {
            Vector3 ab = b - a;
            float longueur = ab.magnitude;
            Quaternion rotation = Quaternion.LookRotation(ab / longueur);

            // Deux lisses avec collider : elles empêchent le joueur d'enjamber la clôture.
            foreach (float hauteur in new[] { 0.45f, 1.0f })
            {
                var lisse = Bloc(PrimitiveType.Cube, "Lisse", parent, (a + b) / 2f + Vector3.up * hauteur,
                    new Vector3(0.08f, 0.12f, longueur), materiau);
                lisse.transform.localRotation = rotation;
            }

            int intervalles = Mathf.Max(1, Mathf.RoundToInt(longueur / 3f));
            for (int i = 0; i <= intervalles; i++)
            {
                Vector3 position = Vector3.Lerp(a, b, i / (float)intervalles) + Vector3.up * 0.65f;
                Bloc(PrimitiveType.Cube, "Poteau", parent, position, new Vector3(0.15f, 1.3f, 0.15f), materiau);
            }
        }

        // L'abreuvoir offert avec chaque pâturage : le simple.
        static Abreuvoir ConstruireAbreuvoir(Materiaux m, ReglagesRanch reglages, Vector3 position) =>
            InstancierPrefab(NomPrefabAbreuvoir(GenreAbreuvoir.Simple), () => ConstruireModeleAbreuvoir(m, reglages, GenreAbreuvoir.Simple),
                position, Quaternion.identity, DossierPaturages).GetComponent<Abreuvoir>();

        static string NomPrefabAbreuvoir(GenreAbreuvoir genre) => "Abreuvoir" + genre;

        // Le prefab d'une sorte d'abreuvoir (créé s'il n'existe pas), pour que la pose en main le copie.
        static Abreuvoir ModeleAbreuvoir(Materiaux m, ReglagesRanch reglages, GenreAbreuvoir genre) =>
            PrefabModele(NomPrefabAbreuvoir(genre), () => ConstruireModeleAbreuvoir(m, reglages, genre), DossierPaturages).GetComponent<Abreuvoir>();

        // Simple : bac de 3 × 1 m. Double : bac plus grand (4,5 × 1,3 m), plus d'eau et plus de places.
        // Relié à la source : le bac simple, avec un tuyau qui sort du sol au bout ouest, monte et verse
        // au-dessus du bac, et un robinet rouge (loin du bout est, où l'on verse au seau).
        static Transform ConstruireModeleAbreuvoir(Materiaux m, ReglagesRanch reglages, GenreAbreuvoir genre)
        {
            bool double_ = genre == GenreAbreuvoir.Double;
            float longueur = double_ ? 4.5f : 3f, largeur = double_ ? 1.3f : 1f;
            const float hauteur = 0.6f, epaisseur = 0.1f;

            // Orienté vers +Z : les bêtes boivent côté nord (intérieur du pâturage).
            var racine = new GameObject(NomPrefabAbreuvoir(genre));
            var t = racine.transform;

            // Auge ouverte (fond + 4 bords) pour voir le niveau de l'eau.
            Bloc(PrimitiveType.Cube, "Fond", t, new Vector3(0f, epaisseur / 2f, 0f), new Vector3(longueur, epaisseur, largeur), m.auge);
            Bloc(PrimitiveType.Cube, "BordNord", t, new Vector3(0f, hauteur / 2f, (largeur - epaisseur) / 2f), new Vector3(longueur, hauteur, epaisseur), m.auge);
            Bloc(PrimitiveType.Cube, "BordSud", t, new Vector3(0f, hauteur / 2f, -(largeur - epaisseur) / 2f), new Vector3(longueur, hauteur, epaisseur), m.auge);
            Bloc(PrimitiveType.Cube, "BordOuest", t, new Vector3(-(longueur - epaisseur) / 2f, hauteur / 2f, 0f), new Vector3(epaisseur, hauteur, largeur - 2f * epaisseur), m.auge);
            Bloc(PrimitiveType.Cube, "BordEst", t, new Vector3((longueur - epaisseur) / 2f, hauteur / 2f, 0f), new Vector3(epaisseur, hauteur, largeur - 2f * epaisseur), m.auge);

            var surface = Bloc(PrimitiveType.Cube, "SurfaceEau", t, new Vector3(0f, hauteur / 2f, 0f),
                new Vector3(longueur - 2f * epaisseur - 0.02f, 0.04f, largeur - 2f * epaisseur - 0.02f), m.eau, false);

            if (genre == GenreAbreuvoir.Source)
            {
                var tuyau = Vide("TuyauSource", t, new Vector3(-longueur / 2f - 0.08f, 0f, 0f));
                Bloc(PrimitiveType.Cube, "Conduite", tuyau, new Vector3(-0.3f, 0.04f, 0f), new Vector3(0.6f, 0.08f, 0.08f), m.metal, false);
                Bloc(PrimitiveType.Cylinder, "Colonne", tuyau, new Vector3(0f, 0.5f, 0f), new Vector3(0.09f, 0.5f, 0.09f), m.metal, false);
                Bloc(PrimitiveType.Cube, "Bec", tuyau, new Vector3(0.22f, 0.97f, 0f), new Vector3(0.44f, 0.08f, 0.08f), m.metal, false);
                Bloc(PrimitiveType.Cube, "Sortie", tuyau, new Vector3(0.42f, 0.9f, 0f), new Vector3(0.08f, 0.1f, 0.08f), m.metal, false);
                Bloc(PrimitiveType.Cube, "Robinet", tuyau, new Vector3(0f, 1.06f, 0f), new Vector3(0.2f, 0.04f, 0.05f), m.toile, false);
            }

            var abreuvoir = racine.AddComponent<Abreuvoir>();
            Regler(abreuvoir, "genre", p => p.enumValueIndex = (int)genre);
            // Le double : un bac plus grand, qui se remplit au même rythme (30 par seconde).
            if (double_)
            {
                Regler(abreuvoir, "contenance", p => p.floatValue = 160f);
                Regler(abreuvoir, "tempsRemplissage", p => p.floatValue = 5.3f);
            }

            // Sa citerne : une cuve sur pieds, au bout de la conduite, avec une jauge (face sud, côté joueur)
            // dont l'eau bleue monte et descend avec le stock.
            if (genre == GenreAbreuvoir.Source)
            {
                var citerne = Vide("Citerne", t, new Vector3(-longueur / 2f - 1.35f, 0f, 0f));
                foreach (var (x, z) in new[] { (-0.5f, -0.5f), (0.5f, -0.5f), (-0.5f, 0.5f), (0.5f, 0.5f) })
                    Bloc(PrimitiveType.Cube, "Pied", citerne, new Vector3(x, 0.15f, z), new Vector3(0.1f, 0.3f, 0.1f), m.metal, false);
                Bloc(PrimitiveType.Cylinder, "Cuve", citerne, new Vector3(0f, 1.15f, 0f), new Vector3(1.6f, 0.85f, 1.6f), m.cloture);
                Bloc(PrimitiveType.Cylinder, "Couvercle", citerne, new Vector3(0f, 2.03f, 0f), new Vector3(1.2f, 0.04f, 1.2f), m.metal, false);
                Bloc(PrimitiveType.Cube, "FenteJauge", citerne, new Vector3(0f, 1.15f, -0.8f), new Vector3(0.2f, 1.55f, 0.04f), m.chapeauChien, false);
                var jauge = Vide("JaugeCiterne", citerne, new Vector3(0f, 0.4f, -0.83f));
                Bloc(PrimitiveType.Cube, "EauJauge", jauge, new Vector3(0f, 0.75f, 0f), new Vector3(0.13f, 1.5f, 0.02f), m.eau, false);
                Lier(abreuvoir, "jaugeCiterne", jauge);
                // Le raccord du tuyau de la voiture citerne : sur le flanc, à hauteur de main, côté opposé au bac.
                var entree = Vide("EntreeTuyau", citerne, new Vector3(-0.82f, 1f, 0f));
                entree.localRotation = Quaternion.LookRotation(Vector3.right);
                Bloc(PrimitiveType.Cylinder, "Raccord", entree, new Vector3(0f, 0f, -0.04f), new Vector3(0.14f, 0.05f, 0.14f), m.metal, false)
                    .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                Lier(abreuvoir, "entreeTuyau", entree);
            }
            Lier(abreuvoir, "reglages", reglages);
            Lier(abreuvoir, "surfaceEau", surface.transform);
            Regler(abreuvoir, "hauteurSurfaceVide", p => p.floatValue = epaisseur + 0.03f);
            Regler(abreuvoir, "hauteurSurfacePleine", p => p.floatValue = hauteur - 0.05f);
            Regler(abreuvoir, "longueurAuge", p => p.floatValue = longueur);

            // Mini-jeu du versement. Son repère est tourné vers le sud (+Z = côté
            // d'où arrive le joueur) et placé vers le bout est du bac : le seau est
            // tenu au bord sud, la caméra regarde le jet de profil depuis l'est, de près.
            var repere = Vide("RepereVersement", t, new Vector3(longueur / 2f - 0.5f, 0f, 0f));
            repere.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var objetJet = new GameObject("Jet");
            objetJet.transform.SetParent(t, false);
            var ligne = objetJet.AddComponent<LineRenderer>();
            ligne.sharedMaterial = m.filetEau;
            ligne.useWorldSpace = true;
            ligne.numCapVertices = 3;
            ligne.startColor = ligne.endColor = new Color(0.6f, 0.82f, 1f, 0.9f);
            ligne.shadowCastingMode = ShadowCastingMode.Off;
            ligne.positionCount = 0;
            var eclaboussures = Particules("Eclaboussures", t, new Vector3(0f, hauteur, 0f), m.particules,
                new Color(0.72f, 0.87f, 1f, 0.9f), duree: new Vector2(0.3f, 0.6f), vitesse: new Vector2(0.8f, 2f),
                taille: new Vector2(0.025f, 0.06f), gravite: 1.2f, angleCone: 35f, rayonCone: 0.06f, debit: 0f);
            var son = objetJet.AddComponent<AudioSource>();
            son.playOnAwake = false;
            son.spatialBlend = 0f;

            var versement = racine.AddComponent<Versement>();
            Lier(versement, "reglages", reglages);
            Lier(versement, "repere", repere);
            Lier(versement, "abreuvoir", abreuvoir);
            Lier(versement, "jet", ligne);
            Lier(versement, "eclaboussures", eclaboussures);
            Lier(versement, "sonEau", son);
            Regler(versement, "demiLargeurInterieure", p => p.floatValue = largeur / 2f - epaisseur);
            Regler(versement, "demiLargeurExterieure", p => p.floatValue = largeur / 2f);
            Regler(versement, "hauteurBords", p => p.floatValue = hauteur);
            Regler(versement, "distanceOutil", p => p.floatValue = 0.65f);
            Regler(versement, "limitesHauteur", p => p.vector2Value = new Vector2(0.75f, 1.6f));
            Regler(versement, "hauteurDepart", p => p.floatValue = 1f);
            Regler(versement, "limitesInclinaison", p => p.vector2Value = new Vector2(-30f, 150f));
            Regler(versement, "positionCadrage", p => p.vector3Value = new Vector3(-1.6f, 1.15f, 0.3f));
            Regler(versement, "pointVise", p => p.vector3Value = new Vector3(0f, 0.7f, 0.3f));
            return t;
        }

        // Source naturelle : un rocher, un bec de pierre à 1,5 m d'où sort le filet,
        // et un bassin au pied. Repère local : le filet part vers +Z, la caméra
        // du mini-jeu regarde depuis -X (de profil).
        static Transform ConstruireSource(Materiaux m, ReglagesRanch reglages, Vector3 position) =>
            InstancierPrefab("Source", () => ConstruireModeleSource(m, reglages), position, RotationSource, DossierFerme);

        static Transform ConstruireModeleSource(Materiaux m, ReglagesRanch reglages)
        {
            var racine = new GameObject("Source");
            var t = racine.transform;

            Bloc(PrimitiveType.Cube, "Rocher", t, new Vector3(0f, 0.9f, -0.75f), new Vector3(1.8f, 1.8f, 1.2f), m.roche)
                .transform.localRotation = Quaternion.Euler(0f, 6f, 0f);
            Bloc(PrimitiveType.Cube, "RocherHaut", t, new Vector3(0.2f, 1.95f, -0.7f), new Vector3(1.1f, 0.6f, 0.9f), m.rocheSombre)
                .transform.localRotation = Quaternion.Euler(8f, 25f, 5f);
            Bloc(PrimitiveType.Cube, "RocherCote", t, new Vector3(0.85f, 0.55f, -0.2f), new Vector3(0.8f, 1.1f, 0.8f), m.rocheSombre)
                .transform.localRotation = Quaternion.Euler(0f, 20f, -5f);
            Bloc(PrimitiveType.Cube, "Bec", t, new Vector3(0f, 1.46f, 0f), new Vector3(0.35f, 0.08f, 0.3f), m.roche);

            // Le bassin : un disque d'eau (praticable) bordé de pierres.
            Bloc(PrimitiveType.Cylinder, "Bassin", t, new Vector3(0f, 0.03f, 1.2f), new Vector3(2f, 0.03f, 2f), m.eau);
            for (int i = 0; i < 12; i++)
            {
                float angle = i * Mathf.PI * 2f / 12f;
                var pierre = Bloc(PrimitiveType.Cube, "Pierre", t,
                    new Vector3(Mathf.Cos(angle) * 1.05f, 0.08f, 1.2f + Mathf.Sin(angle) * 1.05f),
                    new Vector3(0.28f, 0.16f, 0.22f), i % 2 == 0 ? m.roche : m.rocheSombre, false);
                pierre.transform.localRotation = Quaternion.Euler(0f, -angle * Mathf.Rad2Deg + i * 13f, 0f);
            }

            // Le filet est une ligne recalculée chaque frame par Source (trajectoire + obstacles).
            var objetFilet = new GameObject("Filet");
            objetFilet.transform.SetParent(t, false);
            objetFilet.transform.localPosition = new Vector3(0f, 1.5f, 0f);
            var ligne = objetFilet.AddComponent<LineRenderer>();
            ligne.sharedMaterial = m.filetEau;
            ligne.useWorldSpace = true;
            ligne.widthMultiplier = 0.05f;
            ligne.numCapVertices = 3;
            ligne.startColor = ligne.endColor = new Color(0.6f, 0.82f, 1f, 0.9f);
            ligne.shadowCastingMode = ShadowCastingMode.Off;
            ligne.positionCount = 0;

            var eclaboussures = Particules("Eclaboussures", t, new Vector3(0f, 0.06f, 1.2f), m.particules,
                new Color(0.72f, 0.87f, 1f, 0.9f), duree: new Vector2(0.3f, 0.6f), vitesse: new Vector2(0.8f, 2f),
                taille: new Vector2(0.025f, 0.06f), gravite: 1.2f, angleCone: 35f, rayonCone: 0.05f, debit: 0f);

            // Bruit d'eau qui coule, spatialisé : on entend la source en s'approchant.
            var son = objetFilet.AddComponent<AudioSource>();
            son.playOnAwake = false;
            son.spatialBlend = 1f;
            son.rolloffMode = AudioRolloffMode.Linear;
            son.minDistance = 2f;
            son.maxDistance = 25f;
            son.volume = 0.6f;

            var source = racine.AddComponent<Source>();
            Lier(source, "reglages", reglages);
            Lier(source, "filet", ligne);
            Lier(source, "eclaboussures", eclaboussures);
            Lier(source, "sonEau", son);
            return t;
        }

        // Râtelier : une caisse à claire-voie sur pieds ; le foin visible monte avec la quantité.
        // Orienté vers +Z comme l'abreuvoir : les bêtes mangent côté nord.
        static Ratelier ConstruireRatelier(Materiaux m, ReglagesRanch reglages, Vector3 position) =>
            InstancierPrefab("Ratelier", () => ConstruireModeleRatelier(m, reglages), position, Quaternion.identity, DossierPaturages).GetComponent<Ratelier>();

        static Transform ConstruireModeleRatelier(Materiaux m, ReglagesRanch reglages)
        {
            const float longueur = 2f, largeur = 0.6f, bas = 0.55f, haut = 0.95f;
            var racine = new GameObject("Ratelier");
            var t = racine.transform;

            foreach (var (x, z) in new[] { (-0.9f, -0.25f), (0.9f, -0.25f), (-0.9f, 0.25f), (0.9f, 0.25f) })
                Bloc(PrimitiveType.Cube, "Pied", t, new Vector3(x, bas / 2f, z), new Vector3(0.08f, bas, 0.08f), m.boisSombre);
            Bloc(PrimitiveType.Cube, "Fond", t, new Vector3(0f, bas, 0f), new Vector3(longueur, 0.05f, largeur), m.boisRatelier);
            foreach (float z in new[] { -largeur / 2f, largeur / 2f })
            {
                Bloc(PrimitiveType.Cube, "Lisse", t, new Vector3(0f, haut, z), new Vector3(longueur, 0.05f, 0.05f), m.boisRatelier);
                for (int i = 0; i < 8; i++)
                {
                    float x = -longueur / 2f + 0.1f + i * (longueur - 0.2f) / 7f;
                    Bloc(PrimitiveType.Cube, "Barreau", t, new Vector3(x, (bas + haut) / 2f, z), new Vector3(0.04f, haut - bas, 0.04f), m.boisRatelier);
                }
            }
            foreach (float x in new[] { -longueur / 2f, longueur / 2f })
                Bloc(PrimitiveType.Cube, "Cote", t, new Vector3(x, (bas + haut) / 2f, 0f), new Vector3(0.05f, haut - bas, largeur), m.boisRatelier);

            var niveau = Vide("NiveauFoin", t, new Vector3(0f, bas + 0.025f, 0f));
            Bloc(PrimitiveType.Cube, "Foin", niveau, new Vector3(0f, 0.2f, 0f), new Vector3(longueur - 0.1f, 0.4f, largeur - 0.08f), m.foin, false);
            niveau.gameObject.SetActive(false);

            var brins = Particules("Brins", t, new Vector3(0f, haut, 0f), m.particules, new Color(0.9f, 0.8f, 0.4f, 1f),
                duree: new Vector2(0.4f, 0.8f), vitesse: new Vector2(0.5f, 1.5f), taille: new Vector2(0.03f, 0.06f),
                gravite: 0.6f, angleCone: 40f, rayonCone: 0.3f, debit: 0f);

            var ratelier = racine.AddComponent<Ratelier>();
            Lier(ratelier, "reglages", reglages);
            Lier(ratelier, "niveauFoin", niveau);
            Lier(ratelier, "brins", brins);
            Regler(ratelier, "longueur", p => p.floatValue = longueur);
            return t;
        }

        // Grange ouverte à l'est, avec un seul stock de foin (un bac en bois) contre le
        // mur ouest. La brouette se gare à l'est du stock ; la camionnette se gare au
        // sud du stock, l'arrière vers lui, pour y verser sa benne.
        // La grange (prefab Grange). Le foin de départ (sa nourriture et sa couleur) et la brouette garée
        // sont propres à la scène : réglés sur l'instance.
        static Grange ConstruireGrange(Materiaux m, ReglagesRanch reglages, Nourriture nourritureDepart, Vector3 position, out Transform placeStock)
        {
            var grange = InstancierPrefab("Grange", () => ConstruireModeleGrange(m, reglages), position, Quaternion.identity, DossierFerme);
            var grangeMiniJeu = grange.GetComponentInChildren<Grange>();
            Lier(grangeMiniJeu, "nourritureDepart", nourritureDepart);
            // Matériau du foin de départ : la scène hors Play montre déjà la bonne couleur.
            var materiauStock = nourritureDepart.qualite == QualiteNourriture.Faible ? m.foinFaible
                : nourritureDepart.qualite == QualiteNourriture.Elevee ? m.foinEleve : m.foin;
            Regler(grange.Find("Stock/NiveauStock/Foin").GetComponent<Renderer>(), "m_Materials.Array.data[0]", p => p.objectReferenceValue = materiauStock);
            placeStock = grange.Find("Stock/PlaceCamionnette");
            ConstruireBrouette(m, reglages, new[] { grange.Find("Stock/EmplacementBrouette") });
            return grangeMiniJeu;
        }

        static Transform ConstruireModeleGrange(Materiaux m, ReglagesRanch reglages)
        {
            var grange = new GameObject("Grange").transform;
            Bloc(PrimitiveType.Cube, "MurNord", grange, new Vector3(0f, 1.5f, 6.5f), new Vector3(8f, 3f, 0.2f), m.murGrange);
            Bloc(PrimitiveType.Cube, "MurSud", grange, new Vector3(0f, 1.5f, -6.5f), new Vector3(8f, 3f, 0.2f), m.murGrange);
            Bloc(PrimitiveType.Cube, "MurOuest", grange, new Vector3(-4f, 1.5f, 0f), new Vector3(0.2f, 3f, 13f), m.murGrange);
            Bloc(PrimitiveType.Cube, "Toit", grange, new Vector3(0f, 3.1f, 0f), new Vector3(8.6f, 0.2f, 13.6f), m.toitGrange);
            // Une lampe sous le toit : sans elle, l'ombre du toit rend le mini-jeu illisible.
            var lampe = new GameObject("Lampe").AddComponent<Light>();
            lampe.transform.SetParent(grange, false);
            lampe.transform.localPosition = new Vector3(0f, 2.6f, 0f);
            lampe.type = LightType.Point;
            lampe.color = new Color(1f, 0.9f, 0.75f);
            lampe.intensity = 3f;
            lampe.range = 12f;

            // Repère du stock : le bac vers -Z local (ouest), la brouette vers +Z (est), caméra depuis le nord.
            var repere = Vide("Stock", grange, new Vector3(-2f, 0f, 0f));
            repere.localRotation = Quaternion.Euler(0f, 90f, 0f);
            const float hauteurTas = 0.9f, bordTas = 0.8f;
            // Bac : quatre bords en bois ; le foin visible monte avec le stock.
            Bloc(PrimitiveType.Cube, "BordOuest", repere, new Vector3(0f, 0.5f, bordTas - 2.45f), new Vector3(1.8f, 1f, 0.1f), m.boisRatelier);
            Bloc(PrimitiveType.Cube, "BordNord", repere, new Vector3(-0.85f, 0.5f, bordTas - 1.2f), new Vector3(0.1f, 1f, 2.4f), m.boisRatelier);
            Bloc(PrimitiveType.Cube, "BordSud", repere, new Vector3(0.85f, 0.5f, bordTas - 1.2f), new Vector3(0.1f, 1f, 2.4f), m.boisRatelier);
            Bloc(PrimitiveType.Cube, "BordEst", repere, new Vector3(0f, 0.25f, bordTas + 0.05f), new Vector3(1.8f, 0.5f, 0.1f), m.boisRatelier);
            var niveau = Vide("NiveauStock", repere, new Vector3(0f, 0.02f, bordTas - 1.2f));
            Bloc(PrimitiveType.Cube, "Foin", niveau, new Vector3(0f, hauteurTas / 2f, 0f), new Vector3(1.6f, hauteurTas, 2.3f), m.foin);

            var emplacementBrouette = Vide("EmplacementBrouette", repere, new Vector3(0f, 0f, 2.3f));
            emplacementBrouette.localRotation = Quaternion.Euler(0f, 180f, 0f);
            Bloc(PrimitiveType.Cube, "Planche", emplacementBrouette, new Vector3(0f, 0.005f, 0f), new Vector3(1.1f, 0.01f, 1.6f), m.boisSombre, false);

            // Place de la camionnette au sud du stock, l'arrière vers lui.
            var placeStock = Vide("PlaceCamionnette", repere, new Vector3(3.4f, 0f, bordTas - 1.2f));
            placeStock.localRotation = Quaternion.Euler(0f, 90f, 0f);
            Bloc(PrimitiveType.Cube, "Planche", placeStock, new Vector3(0f, 0.005f, 0f), new Vector3(2.4f, 0.01f, 4.6f), m.boisSombre, false);

            var grangeMiniJeu = ConstruireFourche<Grange>(m, reglages, repere, hauteurTas, bordTas, m.foin,
                limitesHauteur: new Vector2(0.2f, 1.6f), limitesDistance: new Vector2(1f, 3f),
                cadrage: new Vector3(-2.6f, 1.6f, 1f), vise: new Vector3(0f, 0.7f, 1f));
            Lier(grangeMiniJeu, "niveauStock", niveau);
            Lier(grangeMiniJeu, "emplacementBrouette", emplacementBrouette);
            return grange;
        }

        // Mini-jeu de la fourche (grange ou fournisseur) : fourche posée contre le tas, brins de foin, son.
        static T ConstruireFourche<T>(Materiaux m, ReglagesRanch reglages, Transform repere, float hauteurTas, float bordTas,
            Material materiauFoin, Vector2 limitesHauteur, Vector2 limitesDistance, Vector3 cadrage, Vector3 vise) where T : MiniJeuFourche
        {
            // Fourche : pivot à la tête, dents vers +Z, manche vers -Z.
            var fourche = Vide("Fourche", repere, new Vector3(-0.6f, 1.35f, bordTas + 0.15f));
            fourche.localRotation = Quaternion.LookRotation(new Vector3(0f, 1f, -0.25f));
            Bloc(PrimitiveType.Cylinder, "Manche", fourche, new Vector3(0f, 0f, -0.65f), new Vector3(0.04f, 0.65f, 0.04f), m.boisSombre, false)
                .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Bloc(PrimitiveType.Cube, "Traverse", fourche, Vector3.zero, new Vector3(0.3f, 0.03f, 0.03f), m.metal, false);
            foreach (float x in new[] { -0.12f, -0.04f, 0.04f, 0.12f })
                Bloc(PrimitiveType.Cube, "Dent", fourche, new Vector3(x, 0f, 0.225f), new Vector3(0.015f, 0.015f, 0.45f), m.metal, false);
            var fourchee = Bloc(PrimitiveType.Cube, "Fourchee", fourche, new Vector3(0f, 0.06f, 0.22f), new Vector3(0.32f, 0.14f, 0.42f), materiauFoin, false);
            fourchee.SetActive(false);

            var brins = Particules("Brins", repere, new Vector3(0f, hauteurTas, bordTas), m.particules, new Color(0.9f, 0.8f, 0.4f, 1f),
                duree: new Vector2(0.4f, 0.8f), vitesse: new Vector2(0.3f, 1.2f), taille: new Vector2(0.03f, 0.06f),
                gravite: 0.6f, angleCone: 40f, rayonCone: 0.1f, debit: 0f);
            var son = repere.gameObject.AddComponent<AudioSource>();
            son.playOnAwake = false;
            son.spatialBlend = 0f;

            var minijeu = repere.gameObject.AddComponent<T>();
            Lier(minijeu, "reglages", reglages);
            Lier(minijeu, "fourche", fourche);
            Lier(minijeu, "fourchee", fourchee.transform);
            Lier(minijeu, "brins", brins);
            Lier(minijeu, "sonFoin", son);
            Regler(minijeu, "hauteurTas", p => p.floatValue = hauteurTas);
            Regler(minijeu, "bordTas", p => p.floatValue = bordTas);
            Regler(minijeu, "distanceOutil", p => p.floatValue = 1.15f);
            Regler(minijeu, "limitesHauteur", p => p.vector2Value = limitesHauteur);
            Regler(minijeu, "limitesDistance", p => p.vector2Value = limitesDistance);
            Regler(minijeu, "hauteurDepart", p => p.floatValue = 1.2f);
            Regler(minijeu, "positionCadrage", p => p.vector3Value = cadrage);
            Regler(minijeu, "pointVise", p => p.vector3Value = vise);
            return minijeu;
        }

        // Le pick-up (prefab Vehicules/Camionnette) garé devant la grange : sa place et le stock de la grange
        // sont ceux de la scène.
        static Camionnette ConstruireCamionnette(Materiaux m, ReglagesRanch reglages, Grange stock, Transform placeStock, Vector3 position)
        {
            var camionnette = InstancierPrefab("Camionnette", () => ConstruireModeleCamionnette(m, reglages), position,
                Quaternion.Euler(0f, 90f, 0f), DossierVehicules).GetComponent<Camionnette>();
            Lier(camionnette, "placeStock", placeStock);
            Lier(camionnette, "stock", stock);
            return camionnette;
        }

        // Le pick-up : châssis, cabine, roues, et sa benne de foin montée sur une charnière arrière pour
        // pouvoir basculer. À l'arrière du châssis, l'attelage de la remorque à bétail.
        static Transform ConstruireModeleCamionnette(Materiaux m, ReglagesRanch reglages)
        {
            var t = new GameObject("Camionnette").transform;
            ConstruireCarrosserie(m, t, m.carrosserie);

            var benne = Vide("Benne", t, new Vector3(0f, 1.1f, -2.1f));
            Bloc(PrimitiveType.Cube, "Plancher", benne, new Vector3(0f, 0.03f, 1.3f), new Vector3(2f, 0.06f, 2.6f), m.metal, false);
            Bloc(PrimitiveType.Cube, "RidelleGauche", benne, new Vector3(-0.97f, 0.28f, 1.3f), new Vector3(0.06f, 0.5f, 2.6f), m.metal, false);
            Bloc(PrimitiveType.Cube, "RidelleDroite", benne, new Vector3(0.97f, 0.28f, 1.3f), new Vector3(0.06f, 0.5f, 2.6f), m.metal, false);
            Bloc(PrimitiveType.Cube, "RidelleAvant", benne, new Vector3(0f, 0.28f, 2.57f), new Vector3(2f, 0.5f, 0.06f), m.metal, false);
            var plancher = Vide("CentrePlancher", benne, new Vector3(0f, 0.06f, 1.3f));
            var niveau = Vide("NiveauFoin", benne, new Vector3(0f, 0.06f, 1.3f));
            Bloc(PrimitiveType.Cube, "Foin", niveau, new Vector3(0f, 0.25f, 0f), new Vector3(1.85f, 0.5f, 2.45f), m.foin, false);
            niveau.gameObject.SetActive(false);
            var brins = Particules("Brins", t, new Vector3(0f, 1.2f, -2.2f), m.particules, new Color(0.9f, 0.8f, 0.4f, 1f),
                duree: new Vector2(0.5f, 0.9f), vitesse: new Vector2(0.3f, 1f), taille: new Vector2(0.04f, 0.08f),
                gravite: 0.6f, angleCone: 30f, rayonCone: 0.6f, debit: 0f);
            var attelage = Vide("Attelage", t, new Vector3(0f, 0.55f, -2.3f));

            var camionnette = AjouterConduite<Camionnette>(t, reglages, "la camionnette");
            Lier(camionnette, "benne", benne);
            Lier(camionnette, "plancherBenne", plancher);
            Lier(camionnette, "niveauFoin", niveau);
            Lier(camionnette, "brins", brins);
            Lier(camionnette, "attelage", attelage);
            return t;
        }

        // Ce qui fait d'un modèle un véhicule (voir Vehicule) : un corps (CharacterController), le siège
        // du conducteur, et son script (Camionnette, VoitureCiterne, Quad…) avec son nom dans l'invite.
        static T AjouterConduite<T>(Transform t, ReglagesRanch reglages, string nom) where T : Vehicule
        {
            var corps = t.gameObject.AddComponent<CharacterController>();
            corps.radius = 1.1f;
            corps.height = 2.4f;
            corps.center = new Vector3(0f, 1.2f, 0f);
            corps.stepOffset = 0.3f;
            corps.minMoveDistance = 0f;
            var siege = Vide("Siege", t, new Vector3(-0.45f, 0.35f, 1.2f));
            var vehicule = t.gameObject.AddComponent<T>();
            Lier(vehicule, "reglages", reglages);
            Lier(vehicule, "siege", siege);
            Regler(vehicule, "nom", p => p.stringValue = nom);
            return vehicule;
        }
        // La remorque à bétail, décrochée, posée derrière le pick-up (il faut reculer pour l'accrocher) :
        // un plateau à claire-voie et deux places. Un collider bas pour la viser ([E]) et ne pas la traverser.
        static Remorque ConstruireRemorque(Materiaux m, Camionnette pickUp)
        {
            var remorque = InstancierPrefab("Remorque", () => ConstruireModeleRemorque(m),
                pickUp.transform.position - pickUp.transform.forward * 11f, pickUp.transform.rotation, DossierVehicules).GetComponent<Remorque>();
            Lier(remorque, "pickUp", pickUp);
            return remorque;
        }

        static Transform ConstruireModeleRemorque(Materiaux m)
        {
            var racine = new GameObject("Remorque");
            var t = racine.transform;
            Bloc(PrimitiveType.Cube, "Timon", t, new Vector3(0f, 0.55f, 2.25f), new Vector3(0.12f, 0.1f, 1.3f), m.metal, false);
            var attache = Vide("Attache", t, new Vector3(0f, 0.55f, 2.9f));
            racine.AddComponent<BoxCollider>();
            var remorque = racine.AddComponent<Remorque>();
            Lier(remorque, "attache", attache);
            ConstruireCaisseVan(remorque, m.boisSombre, m.boisRatelier, m.metal, m.toitGrange);
            return t;
        }

        // LE GRAND VAN (2026-12-16, Benjamin : « tous les transports possibles » ; annoncé le 2026-12-07 : « plus tard, un van plus grand pour
        // emmener plus de bêtes ») : le même, deux fois plus long, 4 places (2 × 2), deux essieux. Blockout. Pas vendu dans le jeu.
        const float GrandVanAvant = 4.2f, GrandVanArriere = -4.6f;

        static GameObject PrefabGrandVan(Materiaux m) => PrefabRemorqueLongue(m, "GrandVan", GrandVanAvant, GrandVanArriere, 2, 2, 1.3f);

        // (2026-12-17 : les 12 places sont un CAMION, ConstructeurCamionBetes)
        // LA REMORQUE DE 8 PLACES (2026-12-17) : deux couloirs de quatre (17,6 m, 3,1 m de large). Blockout, vendue nulle part, seulement dans
        // l'essai de la négociation.
        static GameObject PrefabRemorque8(Materiaux m) => PrefabRemorqueLongue(m, "Remorque8", 11f, -6.6f, 4, 2, 2.1f);

        // « timon » : de l'avant de la caisse à l'attache.
        static GameObject PrefabRemorqueLongue(Materiaux m, string nom, float avant, float arriere, int rangs, int couloirs, float timon) => PrefabModele(nom, () =>
        {
            var racine = new GameObject(nom);
            var t = racine.transform;
            Bloc(PrimitiveType.Cube, "Timon", t, new Vector3(0f, 0.55f, avant + (timon - 0.25f) / 2f), new Vector3(0.12f, 0.1f, timon + 0.25f), m.metal, false);
            var attache = Vide("Attache", t, new Vector3(0f, 0.55f, avant + timon));
            racine.AddComponent<BoxCollider>();
            var remorque = racine.AddComponent<Remorque>();
            Lier(remorque, "attache", attache);
            ConstruireCaisseVan(remorque, m.boisSombre, m.boisRatelier, m.metal, m.toitGrange, avant, arriere, rangs, couloirs);
            Regler(remorque, "articulee", p => p.boolValue = true);
            return t;
        }, DossierVehicules);

        // ───── Le van à bêtes (2026-12-07, Benjamin : « tu peux transformer la remorque à bétail en van ») ─────
        // Blockout en attendant son modèle : plancher à 60 cm, 2 places côte à côte, parois pleines sur 1,6 m, une bande ouverte (on voit
        // les têtes), un toit à 2,4 m du plancher ; la porte arrière pivote en bas et descend en rampe jusqu'au sol (angle calculé). Repère :
        // +Z vers le timon, l'origine au sol sous l'essieu. Sert au générateur (ConstruireModeleRemorque) et à la migration du prefab.
        // Mesures : les bêtes grandissent avec leur poids (Bovin.AjusterTaille : un taureau de 590 kg est à l'échelle 1,54, soit ~1,4 m de
        // large, ~2,2 m de haut et 2,27 m du centre au museau, journal de la vente des bêtes) : couloirs de 1,55 m, 4,4 m de long.
        const float VanPlancher = 0.6f, VanArriere = -2.3f, VanAvant = 2.1f, VanDemiLargeur = 1.55f, VanPleine = 1.6f, VanToit = 3f,
                    VanLongueurPorte = VanToit - VanPlancher;
        static readonly string[] PiecesVan = { "Plancher", "Paroi", "Montant", "Toit", "Separation", "PorteArriere", "PlaceBete", "Roue", "Ridelle", "Plateau", "CernePlace" };

        static void ConstruireCaisseVan(Remorque remorque, Material plancher, Material paroi, Material metal, Material roues,
            float avant = VanAvant, float arriere = VanArriere, int rangs = 1, int couloirs = 2)
        {
            float demiLargeur = VanDemiLargeur * couloirs / 2f;   // (des couloirs de 1,55 m)
            var t = remorque.transform;
            float longueur = avant + 0.1f - arriere, milieu = (avant + 0.1f + arriere) / 2f;
            Bloc(PrimitiveType.Cube, "Plancher", t, new Vector3(0f, VanPlancher - 0.05f, milieu), new Vector3(2f * demiLargeur + 0.1f, 0.1f, longueur), plancher, false);
            foreach (float cote in new[] { -1f, 1f })
            {
                // la paroi pleine, puis la bande ouverte entre deux montants, puis le toit
                Bloc(PrimitiveType.Cube, "Paroi", t, new Vector3(cote * demiLargeur, VanPlancher + VanPleine / 2f, milieu),
                    new Vector3(0.08f, VanPleine, longueur), paroi);
                int travees = Mathf.Max(2, rangs);
                for (int k = 0; k <= travees; k++)
                    Bloc(PrimitiveType.Cube, "Montant", t, new Vector3(cote * demiLargeur, (VanPlancher + VanPleine + VanToit) / 2f, Mathf.Lerp(arriere + 0.04f, avant + 0.06f, k / (float)travees)),
                        new Vector3(0.1f, VanToit - (VanPlancher + VanPleine), 0.1f), metal, false);
                // (un essieu par rang de places, autour de l'origine)
                for (int e = 0; e < rangs; e++)
                    Bloc(PrimitiveType.Cylinder, "Roue", t, new Vector3(cote * (demiLargeur + 0.14f), 0.35f, (e - (rangs - 1) / 2f) * 0.85f), new Vector3(0.7f, 0.1f, 0.7f), roues, false)
                        .transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            }
            Bloc(PrimitiveType.Cube, "Paroi", t, new Vector3(0f, (VanPlancher + VanToit) / 2f, avant + 0.05f), new Vector3(2f * demiLargeur + 0.08f, VanToit - VanPlancher, 0.1f), paroi);
            Bloc(PrimitiveType.Cube, "Toit", t, new Vector3(0f, VanToit + 0.04f, milieu), new Vector3(2f * demiLargeur + 0.2f, 0.08f, longueur + 0.1f), metal);
            // la barre entre deux couloirs (sans collider : la bête la traverse en marchant à sa place)
            for (int k = 1; k < couloirs; k++)
                Bloc(PrimitiveType.Cube, "Separation", t, new Vector3((k - couloirs / 2f) * VanDemiLargeur, VanPlancher + 1f, (arriere + 0.6f + avant) / 2f), new Vector3(0.06f, 0.08f, avant - arriere - 0.6f), metal, false);

            // la porte : pivot au bas de l'arrière ; fermée, le panneau monte (face intérieure sur la ligne du pivot) ; ouverte, c'est la rampe
            var porte = Vide("PorteArriere", t, new Vector3(0f, VanPlancher, arriere));
            Bloc(PrimitiveType.Cube, "Panneau", porte, new Vector3(0f, VanLongueurPorte / 2f, -0.04f), new Vector3(2f * demiLargeur + 0.08f, VanLongueurPorte, 0.08f), paroi);
            float angle = 90f + Mathf.Asin(Mathf.Clamp01(VanPlancher / VanLongueurPorte)) * Mathf.Rad2Deg;

            // le plancher et le bas : le collider de la racine (le timon, les roues n'en ont pas)
            var corps = remorque.GetComponent<BoxCollider>();
            if (corps)
            {
                corps.center = new Vector3(0f, (VanPlancher + 0.25f) / 2f, milieu);
                corps.size = new Vector3(2f * demiLargeur, VanPlancher - 0.25f, longueur);
            }

            // les places : couloir par couloir, le rang de l'avant d'abord
            var places = new Transform[couloirs * rangs];
            float longueurPlace = (avant - arriere) / rangs;
            for (int i = 0; i < places.Length; i++)
                places[i] = Vide("PlaceBete", t, new Vector3((i % couloirs - (couloirs - 1) / 2f) * VanDemiLargeur, VanPlancher, avant - longueurPlace * (i / couloirs + 0.5f)));
            Regler(remorque, "placesBetes", p =>
            {
                p.arraySize = places.Length;
                for (int i = 0; i < places.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = places[i];
            });
            Lier(remorque, "porte", porte);
            Regler(remorque, "angleOuverture", p => p.floatValue = angle);
            Regler(remorque, "longueurPorte", p => p.floatValue = VanLongueurPorte);
            Regler(remorque, "avantInterieur", p => p.floatValue = avant);
        }

        // Châssis, roues et (sauf le quad) cabine : le pick-up, celui de Beck, la voiture citerne.
        static void ConstruireCarrosserie(Materiaux m, Transform t, Material peinture, bool avecCabine = true)
        {
            Bloc(PrimitiveType.Cube, "Chassis", t, new Vector3(0f, 0.75f, 0f), new Vector3(2f, 0.7f, 4.4f), peinture, false);
            if (avecCabine) Bloc(PrimitiveType.Cube, "Cabine", t, new Vector3(0f, 1.6f, 1.3f), new Vector3(2f, 1f, 1.6f), peinture, false);
            foreach (var (x, z) in new[] { (-1f, 1.4f), (1f, 1.4f), (-1f, -1.4f), (1f, -1.4f) })
                Bloc(PrimitiveType.Cylinder, "Roue", t, new Vector3(x, 0.38f, z), new Vector3(0.76f, 0.12f, 0.76f), m.toitGrange, false)
                    .transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        }

        // Le fournisseur : trois tas (faible, moyen, de qualité), chacun avec une planche
        // où garer la camionnette et un mini-jeu de fourche pour charger la benne.
        static Transform[] ConstruireFournisseur(Materiaux m, ReglagesRanch reglages, Nourritures n, Camionnette camionnette)
        {
            var racine = new GameObject("Fournisseur").transform;
            racine.position = PositionFournisseur;
            var nourritures = new[] { n.foinFaible, n.foinMoyen, n.foinEleve };
            // Disponibilité : beaucoup de faible, peu de foin de qualité.
            var disponibilites = new[] { 300f, 120f, 40f };
            var materiaux = new[] { m.foinFaible, m.foin, m.foinEleve };
            var places = new Transform[3];
            for (int i = 0; i < 3; i++)
            {
                var fournisseur = ConstruireTas(m, reglages, racine, new Vector3(-4f + 4f * i, 0f, 0f), nourritures[i], materiaux[i], camionnette, out places[i]);
                Regler(fournisseur, "disponibilite", p => p.floatValue = disponibilites[i]);
            }
            return places;
        }

        // Un tas de foin avec sa planche pour la camionnette et le mini-jeu de fourche.
        // Repère : le tas vers -Z (sud), la benne vers +Z (nord), caméra depuis l'ouest.
        static Fournisseur ConstruireTas(Materiaux m, ReglagesRanch reglages, Transform parent, Vector3 positionLocale,
            Nourriture nourriture, Material materiau, Camionnette camionnette, out Transform place)
        {
            const float hauteurTas = 1.2f, bordTas = 0.8f;
            var repere = Vide("Tas" + nourriture.name, parent, positionLocale);
            var foin = Bloc(PrimitiveType.Cube, "Foin", repere, new Vector3(0f, hauteurTas / 2f, bordTas - 1.2f), new Vector3(1.6f, hauteurTas, 2.4f), materiau);

            // Place de la camionnette : benne centrée dans le plan du mini-jeu.
            place = Vide("PlaceCamionnette", repere, new Vector3(0.8f, 0f, 3f));
            place.localRotation = Quaternion.Euler(0f, 90f, 0f);
            Bloc(PrimitiveType.Cube, "Planche", place, new Vector3(0f, 0.005f, 0f), new Vector3(2.4f, 0.01f, 4.6f), m.boisSombre, false);

            var fournisseur = ConstruireFourche<Fournisseur>(m, reglages, repere, hauteurTas, bordTas, materiau,
                limitesHauteur: new Vector2(0.3f, 2.4f), limitesDistance: new Vector2(1f, 4.3f),
                cadrage: new Vector3(-2.6f, 2.2f, 1.6f), vise: new Vector3(0f, 1.1f, 1.8f));
            Lier(fournisseur, "nourriture", nourriture);
            Lier(fournisseur, "camionnette", camionnette);
            Lier(fournisseur, "placeCamionnette", place);
            Lier(fournisseur, "tasVisible", foin.GetComponent<Renderer>());
            return fournisseur;
        }

        // Brouette devant la grange : caisse, roue à l'avant (+Z), deux brancards à l'arrière.
        // La brouette (prefab Brouette), garée sur son premier emplacement.
        static Brouette ConstruireBrouette(Materiaux m, ReglagesRanch reglages, Transform[] emplacements)
        {
            var brouette = InstancierPrefab("Brouette", () => ConstruireModeleBrouette(m, reglages),
                emplacements[0].position, emplacements[0].rotation, DossierObjets).GetComponent<Brouette>();
            Regler(brouette, "emplacements", p =>
            {
                p.arraySize = emplacements.Length;
                for (int i = 0; i < emplacements.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = emplacements[i];
            });
            return brouette;
        }

        static Transform ConstruireModeleBrouette(Materiaux m, ReglagesRanch reglages)
        {
            const float rayonRoue = 0.18f;
            var racine = new GameObject("Brouette");
            var t = racine.transform;

            Bloc(PrimitiveType.Cube, "Fond", t, new Vector3(0f, 0.42f, 0.05f), new Vector3(0.7f, 0.05f, 0.9f), m.metal);
            Bloc(PrimitiveType.Cube, "BordGauche", t, new Vector3(-0.35f, 0.57f, 0.05f), new Vector3(0.04f, 0.3f, 0.9f), m.metal);
            Bloc(PrimitiveType.Cube, "BordDroit", t, new Vector3(0.35f, 0.57f, 0.05f), new Vector3(0.04f, 0.3f, 0.9f), m.metal);
            Bloc(PrimitiveType.Cube, "BordAvant", t, new Vector3(0f, 0.57f, 0.5f), new Vector3(0.7f, 0.3f, 0.04f), m.metal);
            Bloc(PrimitiveType.Cube, "BordArriere", t, new Vector3(0f, 0.57f, -0.4f), new Vector3(0.7f, 0.3f, 0.04f), m.metal);
            foreach (float x in new[] { -0.25f, 0.25f })
            {
                Bloc(PrimitiveType.Cube, "Brancard", t, new Vector3(x, 0.45f, -0.35f), new Vector3(0.04f, 0.04f, 1.2f), m.boisSombre, false);
                Bloc(PrimitiveType.Cube, "Pied", t, new Vector3(x, 0.2f, -0.3f), new Vector3(0.04f, 0.4f, 0.04f), m.boisSombre, false);
            }
            var roue = Vide("Roue", t, new Vector3(0f, rayonRoue, 0.62f));
            Bloc(PrimitiveType.Cylinder, "Pneu", roue, Vector3.zero, new Vector3(2f * rayonRoue, 0.04f, 2f * rayonRoue), m.toitGrange, false)
                .transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

            var niveau = Vide("NiveauFoin", t, new Vector3(0f, 0.45f, 0.05f));
            Bloc(PrimitiveType.Cube, "Foin", niveau, new Vector3(0f, 0.15f, 0f), new Vector3(0.62f, 0.3f, 0.82f), m.foin, false);
            niveau.gameObject.SetActive(false);

            var centreCaisse = Vide("CentreCaisse", t, new Vector3(0f, 0.6f, 0.05f));

            var brouette = racine.AddComponent<Brouette>();
            Lier(brouette, "reglages", reglages);
            Lier(brouette, "niveauFoin", niveau);
            Lier(brouette, "roue", roue);
            Lier(brouette, "centreCaisse", centreCaisse);
            Regler(brouette, "rayonRoue", p => p.floatValue = rayonRoue);
            return t;
        }

        // ───────────────────────────── Bœufs ─────────────────────────────

        // Le bœuf (prefab Animaux/Bovin, créé une fois, jamais écrasé) et ses photos pour le marché,
        // prises sur le prefab (avec tes réglages).
        static Bovin ConstruirePrefabBovin(Materiaux m, ReglagesRanch reglages)
        {
            var prefab = PrefabModele("Bovin", () => ConstruireModeleBovin(m, reglages), DossierAnimaux);
            PhotographierBetes(prefab, reglages);
            return prefab.GetComponent<Bovin>();
        }

        static Transform ConstruireModeleBovin(Materiaux m, ReglagesRanch reglages)
        {
            // Pivot au sol (entre les pattes) : l'échelle liée au poids ne fait
            // pas s'enfoncer la bête dans le sol.
            var racine = new GameObject("Bovin");
            var t = racine.transform;

            var corps = Bloc(PrimitiveType.Cube, "Corps", t, new Vector3(0f, 1f, 0f), new Vector3(0.9f, 0.8f, 1.7f), m.robe, false);
            foreach (var (x, z) in new[] { (-0.3f, 0.6f), (0.3f, 0.6f), (-0.3f, -0.6f), (0.3f, -0.6f) })
                Bloc(PrimitiveType.Cube, "Patte", t, new Vector3(x, 0.3f, z), new Vector3(0.2f, 0.6f, 0.2f), m.pattes, false);

            // La queue pend d'un pivot en haut de la croupe, pour pouvoir remuer.
            var queue = Vide("Queue", t, new Vector3(0f, 1.3f, -0.86f));
            Bloc(PrimitiveType.Cube, "Tige", queue, new Vector3(0f, -0.3f, 0f), new Vector3(0.06f, 0.6f, 0.06f), m.pattes, false);
            Bloc(PrimitiveType.Cube, "Touffe", queue, new Vector3(0f, -0.62f, 0f), new Vector3(0.11f, 0.14f, 0.11f), m.pattes, false);

            // La tête est un pivot vide : on la fait pivoter pour « boire » et « brouter ».
            var tete = Vide("Tete", t, new Vector3(0f, 1.2f, 0.8f));
            var crane = Bloc(PrimitiveType.Cube, "Crane", tete, new Vector3(0f, 0.05f, 0.3f), new Vector3(0.5f, 0.5f, 0.6f), m.robe, false);
            Bloc(PrimitiveType.Cube, "Museau", tete, new Vector3(0f, -0.08f, 0.62f), new Vector3(0.42f, 0.3f, 0.12f), m.museau, false);
            var corneG = Bloc(PrimitiveType.Cube, "CorneGauche", tete, new Vector3(-0.35f, 0.25f, 0.2f), new Vector3(0.3f, 0.08f, 0.08f), m.cornes, false);
            var corneD = Bloc(PrimitiveType.Cube, "CorneDroite", tete, new Vector3(0.35f, 0.25f, 0.2f), new Vector3(0.3f, 0.08f, 0.08f), m.cornes, false);
            // Pis rose sous le ventre : distingue la vache du taureau (qui, lui, a des cornes).
            var pis = Bloc(PrimitiveType.Cube, "Pis", t, new Vector3(0f, 0.55f, -0.45f), new Vector3(0.3f, 0.15f, 0.3f), m.museau, false);

            // Un corps qui bute sur les clôtures (comme le joueur) ; il sert aussi à viser la bête.
            var corpsPhysique = racine.AddComponent<CharacterController>();
            corpsPhysique.radius = 0.5f;
            corpsPhysique.height = 1.4f;
            corpsPhysique.center = new Vector3(0f, 0.75f, 0.1f);
            // Pas de marche à gravir ni de pente : une bête ne peut pas monter sur une autre.
            corpsPhysique.stepOffset = 0f;
            corpsPhysique.slopeLimit = 5f;
            corpsPhysique.skinWidth = 0.05f;
            // Les bêtes marchent lentement : à haute fréquence d'images, leurs pas passeraient sous le seuil par défaut et seraient ignorés.
            corpsPhysique.minMoveDistance = 0f;

            var bovin = racine.AddComponent<Bovin>();
            // Peut être sauvage (case « Sauvage », décochée : une bête du ranch).
            racine.AddComponent<BeteSauvage>();
            Lier(bovin, "reglages", reglages);
            Lier(bovin, "tete", tete);
            Lier(bovin, "queue", queue);
            Lier(bovin, "pis", pis);
            Regler(bovin, "cornes", p =>
            {
                p.arraySize = 2;
                p.GetArrayElementAtIndex(0).objectReferenceValue = corneG;
                p.GetArrayElementAtIndex(1).objectReferenceValue = corneD;
            });
            Regler(bovin, "rendusRobe", p =>
            {
                p.arraySize = 2;
                p.GetArrayElementAtIndex(0).objectReferenceValue = corps.GetComponent<Renderer>();
                p.GetArrayElementAtIndex(1).objectReferenceValue = crane.GetComponent<Renderer>();
            });

            return t;
        }

        static Bovin[] PlacerBovins(Bovin modele, Paturage paturage)
        {
            var betes = new System.Collections.Generic.List<Bovin>();
            foreach (var (position, sexe) in Troupeau)
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(modele.gameObject);
                instance.transform.SetPositionAndRotation(paturage.transform.position + position, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
                var bovin = instance.GetComponent<Bovin>();
                Lier(bovin, "paturage", paturage);
                Regler(bovin, "sexe", p => p.enumValueIndex = (int)sexe);
                betes.Add(bovin);
            }
            return betes.ToArray();
        }

        // ───────────────────────────── Joueur ─────────────────────────────

        // Le joueur (prefab Joueur/Joueur, créé une fois, jamais écrasé) : son corps, sa caméra, ce qu'il tient
        // (seau, bonbonne rangée, pancarte). Seuls les liens vers la scène (interface, inventaire…) sont
        // faits sur l'instance. Les scènes d'avant le prefab se mettent à jour avec « Ranch > Mettre à jour les prefabs et les scènes ».
        static Joueur ConstruireJoueur(Materiaux m, ReglagesRanch reglages, Vector3 position,
            out Camera cameraJoueur, out Mains mains, out Interaction interaction)
        {
            var t = InstancierPrefab(PrefabJoueur, () => ConstruireModeleJoueur(m, reglages), position, Quaternion.identity, DossierJoueur);
            t.name = PrefabJoueur;
            var joueur = t.GetComponent<Joueur>();
            interaction = t.GetComponent<Interaction>();
            mains = t.GetComponent<Mains>();
            cameraJoueur = t.GetComponentInChildren<Camera>(true);
            return joueur;
        }

        const string PrefabJoueur = "Joueur", DossierJoueur = "Joueur";

        static Transform ConstruireModeleJoueur(Materiaux m, ReglagesRanch reglages)
        {
            var racine = new GameObject(PrefabJoueur);
            racine.tag = "Player";

            var controleur = racine.AddComponent<CharacterController>();
            controleur.height = 1.8f;
            controleur.radius = 0.35f;
            controleur.center = new Vector3(0f, 0.9f, 0f);
            controleur.stepOffset = 0.3f;

            var joueur = racine.AddComponent<Joueur>();
            var interaction = racine.AddComponent<Interaction>();

            var objetCamera = new GameObject("Camera");
            objetCamera.tag = "MainCamera";
            objetCamera.transform.SetParent(racine.transform, false);
            objetCamera.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            var cameraJoueur = objetCamera.AddComponent<Camera>();
            cameraJoueur.nearClipPlane = 0.05f;
            cameraJoueur.fieldOfView = 70f;
            // Le ciel (skybox du jour et de la nuit) ; la couleur unie seulement si la scène n'en a pas.
            cameraJoueur.clearFlags = CameraClearFlags.Skybox;
            cameraJoueur.backgroundColor = CouleurCiel;
            objetCamera.AddComponent<AudioListener>();

            // Le seau de départ en main, et une bonbonne rangée (cachée) : le modèle des bonbonnes achetées.
            var seau = ConstruireRecipient<Seau>("Seau", () => ConstruireModeleSeau(m, reglages), objetCamera.transform, controleur);
            ConstruireRecipient<Bonbonne>("Bonbonne", () => ConstruireModeleBonbonne(m, reglages), objetCamera.transform, controleur, rangeAuDepart: true);
            Lier(joueur, "cameraJoueur", objetCamera.transform);

            var mains = racine.AddComponent<Mains>();
            Lier(mains, "reglages", reglages);
            Lier(mains, "joueur", joueur);
            Lier(mains, "cameraJoueur", objetCamera.transform);
            Lier(mains, "seauDeDepart", seau);

            ConstruirePancarteEnMain(m, objetCamera.transform, reglages);
            Lier(interaction, "joueur", joueur);
            Lier(interaction, "cameraJoueur", cameraJoueur);
            Lier(interaction, "mains", mains);
            Lier(interaction, "reglages", reglages);
            return racine.transform;
        }

        // Un récipient du joueur (prefab Seau ou Bonbonne), tenu en bas à droite de l'écran.
        // Rangé au départ : caché, il sert de modèle aux exemplaires achetés.
        static T ConstruireRecipient<T>(string nom, System.Func<Transform> construire, Transform cameraJoueur,
            CharacterController porteur, bool rangeAuDepart = false) where T : Recipient
        {
            var t = InstancierPrefab(nom, construire, Vector3.zero, Quaternion.identity, DossierObjets);
            t.SetParent(cameraJoueur, false);
            t.localPosition = new Vector3(0.3f, -0.42f, 0.62f);
            t.localRotation = Quaternion.identity;
            var recipient = t.GetComponent<T>();
            Lier(recipient, "porteur", porteur);
            if (rangeAuDepart) Regler(recipient, "rangeAuDepart", p => p.boolValue = true);
            return recipient;
        }

        // Ce qu'ont tous les récipients : leur contenance, leur ouverture, leur eau visible, et le collider
        // pour les viser une fois posés au sol (désactivé en main).
        static void RegleRecipient(Recipient recipient, ReglagesRanch reglages, float contenance, float tempsRemplissage,
            float hauteurOuverture, float rayonOuverture, Transform volumeEau, float fondEau, float hautEau, BoxCollider prise)
        {
            prise.enabled = false;
            Lier(recipient, "reglages", reglages);
            Lier(recipient, "prise", prise);
            Lier(recipient, "volumeEau", volumeEau);
            Regler(recipient, "contenance", p => p.floatValue = contenance);
            Regler(recipient, "tempsRemplissage", p => p.floatValue = tempsRemplissage);
            Regler(recipient, "hauteurOuverture", p => p.floatValue = hauteurOuverture);
            Regler(recipient, "rayonOuverture", p => p.floatValue = rayonOuverture);
            Regler(recipient, "fondEau", p => p.floatValue = fondEau);
            Regler(recipient, "hautEau", p => p.floatValue = hautEau);
            foreach (var rendu in recipient.GetComponentsInChildren<Renderer>(true))
                rendu.shadowCastingMode = ShadowCastingMode.Off;
        }

        // Le seau en bois ouvert (douelles alternées) : on voit l'eau dedans par le haut.
        static Transform ConstruireModeleSeau(Materiaux m, ReglagesRanch reglages)
        {
            const int douelles = 12;
            const float rayon = 0.11f, hauteur = 0.22f;

            var t = new GameObject("Seau").transform;
            for (int i = 0; i < douelles; i++)
            {
                float angle = i * Mathf.PI * 2f / douelles;
                Vector3 radial = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                var douelle = Bloc(PrimitiveType.Cube, "Douelle", t, radial * rayon + Vector3.up * hauteur / 2f,
                    new Vector3(0.062f, hauteur, 0.016f), i % 2 == 0 ? m.douelleClaire : m.douelleFoncee, false);
                douelle.transform.localRotation = Quaternion.LookRotation(radial);
            }
            Bloc(PrimitiveType.Cylinder, "Fond", t, new Vector3(0f, 0.006f, 0f), new Vector3(2f * rayon, 0.006f, 2f * rayon), m.douelleFoncee, false);
            Bloc(PrimitiveType.Cube, "AnseGauche", t, new Vector3(-rayon - 0.006f, hauteur + 0.05f, 0f), new Vector3(0.012f, 0.1f, 0.012f), m.corde, false);
            Bloc(PrimitiveType.Cube, "AnseDroite", t, new Vector3(rayon + 0.006f, hauteur + 0.05f, 0f), new Vector3(0.012f, 0.1f, 0.012f), m.corde, false);
            Bloc(PrimitiveType.Cube, "AnseHaut", t, new Vector3(0f, hauteur + 0.1f, 0f), new Vector3(2f * rayon + 0.024f, 0.012f, 0.012f), m.corde, false);
            // L'eau : tout l'intérieur, coupé à plat par le shader (Recipient place la surface).
            var eau = Bloc(PrimitiveType.Cylinder, "Eau", t, new Vector3(0f, hauteur / 2f, 0f),
                new Vector3(2f * rayon - 0.02f, (hauteur - 0.04f) / 2f, 2f * rayon - 0.02f), m.eauRecipient, false);

            var prise = t.gameObject.AddComponent<BoxCollider>();
            prise.center = new Vector3(0f, hauteur / 2f, 0f);
            prise.size = new Vector3(2f * rayon + 0.02f, hauteur, 2f * rayon + 0.02f);

            var seau = t.gameObject.AddComponent<Seau>();
            RegleRecipient(seau, reglages, contenance: 40f, tempsRemplissage: 3.3f, hauteurOuverture: hauteur, rayonOuverture: rayon - 0.01f,
                eau.transform, fondEau: 0.02f, hautEau: hauteur - 0.02f, prise);
            return t;
        }

        // La bonbonne : un bidon en plastique bleuté translucide (on voit l'eau monter dedans), un goulot
        // bouché et une poignée, à peine plus grande que le seau. Le bouchon s'ouvre sur une charnière.
        static Transform ConstruireModeleBonbonne(Materiaux m, ReglagesRanch reglages)
        {
            var t = new GameObject("Bonbonne").transform;
            var eau = Bloc(PrimitiveType.Cylinder, "EauBonbonne", t, new Vector3(0f, 0.12f, 0f), new Vector3(0.23f, 0.11f, 0.23f), m.eauRecipient, false);
            Bloc(PrimitiveType.Cylinder, "Corps", t, new Vector3(0f, 0.12f, 0f), new Vector3(0.25f, 0.12f, 0.25f), m.plastiqueBonbonne, false);
            Bloc(PrimitiveType.Cylinder, "Epaule", t, new Vector3(0f, 0.25f, 0f), new Vector3(0.16f, 0.025f, 0.16f), m.plastiqueBonbonne, false);
            Bloc(PrimitiveType.Cylinder, "Goulot", t, new Vector3(0f, 0.29f, 0f), new Vector3(0.1f, 0.025f, 0.1f), m.plastiqueBonbonne, false);
            var charniere = Vide("CharniereBouchon", t, new Vector3(0f, 0.332f, 0.0575f));
            Bloc(PrimitiveType.Cylinder, "Bouchon", charniere, new Vector3(0f, -0.012f, -0.0575f), new Vector3(0.115f, 0.012f, 0.115f), m.metal, false);
            Bloc(PrimitiveType.Cube, "Poignee", t, new Vector3(0f, 0.28f, -0.075f), new Vector3(0.03f, 0.03f, 0.09f), m.metal, false);

            var prise = t.gameObject.AddComponent<BoxCollider>();
            prise.center = new Vector3(0f, 0.17f, 0f);
            prise.size = new Vector3(0.27f, 0.34f, 0.27f);

            var bonbonne = t.gameObject.AddComponent<Bonbonne>();
            RegleRecipient(bonbonne, reglages, contenance: 65f, tempsRemplissage: 5.4f, hauteurOuverture: 0.315f, rayonOuverture: 0.05f,
                eau.transform, fondEau: 0.008f, hautEau: 0.232f, prise);
            Lier(bonbonne, "charniereBouchon", charniere);
            return t;
        }
        static ParticleSystem Particules(string nom, Transform parent, Vector3 positionLocale, Material materiau, Color couleur,
            Vector2 duree, Vector2 vitesse, Vector2 taille, float gravite, float angleCone, float rayonCone, float debit)
        {
            var objet = new GameObject(nom);
            objet.transform.SetParent(parent, false);
            objet.transform.localPosition = positionLocale;
            var systeme = objet.AddComponent<ParticleSystem>();

            var principal = systeme.main;
            // Un système sans débit ne sert qu'à Emit() : il doit tourner pour animer ces particules.
            // Le jet, lui, est démarré/arrêté par le seau.
            principal.playOnAwake = debit <= 0f;
            principal.loop = true;
            principal.startLifetime = new ParticleSystem.MinMaxCurve(duree.x, duree.y);
            principal.startSpeed = new ParticleSystem.MinMaxCurve(vitesse.x, vitesse.y);
            principal.startSize = new ParticleSystem.MinMaxCurve(taille.x, taille.y);
            principal.startColor = couleur;
            principal.gravityModifier = gravite;
            // Simulées dans le monde : les gouttes ne suivent pas le seau une fois lâchées.
            principal.simulationSpace = ParticleSystemSimulationSpace.World;
            principal.maxParticles = 600;

            var emission = systeme.emission;
            emission.rateOverTime = debit;

            var forme = systeme.shape;
            forme.shapeType = ParticleSystemShapeType.Cone;
            forme.angle = angleCone;
            forme.radius = rayonCone;

            // Les gouttes s'estompent en fin de vie au lieu de disparaître d'un coup.
            var fondu = new Gradient();
            fondu.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
            var couleurVie = systeme.colorOverLifetime;
            couleurVie.enabled = true;
            couleurVie.color = fondu;

            var rendu = objet.GetComponent<ParticleSystemRenderer>();
            rendu.sharedMaterial = materiau;
            rendu.shadowCastingMode = ShadowCastingMode.Off;
            return systeme;
        }

        // ───────────────────────────── Interface ─────────────────────────────

        // Le strict nécessaire : un point de visée, le texte d'interaction et la fiche du bœuf regardé.
        static InterfaceJeu ConstruireInterface(ReglagesRanch reglages, out Transform canvasInterface)
        {
            var objetCanvas = new GameObject("Interface", typeof(RectTransform));
            objetCanvas.layer = LayerMask.NameToLayer("UI");
            var canvas = objetCanvas.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var echelle = objetCanvas.AddComponent<CanvasScaler>();
            echelle.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            // 1600 × 900 (et non 1920 × 1080) : toute l'interface est 20 % plus grande, lisible même en petite fenêtre.
            echelle.referenceResolution = new Vector2(1600f, 900f);
            echelle.matchWidthOrHeight = 0.5f;
            var c = canvas.transform;
            canvasInterface = c;
            Vector2 centre = new Vector2(0.5f, 0.5f);

            var viseur = FabriqueUI.Panneau(c, "Viseur", new Color(1f, 1f, 1f, 0.85f));
            FabriqueUI.Placer(viseur.rectTransform, centre, Vector2.zero, new Vector2(6f, 6f));

            // Le texte du bas : la séance d'éducation en cours (aucune commande ni aide à l'écran).
            var consigne = FabriqueUI.Texte(c, "Consigne", "", 24, TextAnchor.LowerCenter, Color.white);
            FabriqueUI.Placer(consigne.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(1400f, 40f));
            FabriqueUI.Contourer(consigne, new Color(0f, 0f, 0f, 0.8f));
            consigne.gameObject.SetActive(false);

            // L'argent du joueur, en haut à droite.
            var texteArgent = FabriqueUI.Texte(c, "Argent", "", 28, TextAnchor.UpperRight, new Color(1f, 0.85f, 0.3f));
            FabriqueUI.Placer(texteArgent.rectTransform, new Vector2(1f, 1f), new Vector2(-24f, -18f), new Vector2(300f, 40f));

            // La boussole, tout en haut au centre.
            ConstruireBoussole(c);

            // Message de confirmation (sauvegarde), en haut au centre sous la boussole, caché au départ.
            var texteMessage = FabriqueUI.Texte(c, "Message", "", 26, TextAnchor.UpperCenter, Color.white);
            FabriqueUI.Placer(texteMessage.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -124f), new Vector2(600f, 40f));
            FabriqueUI.Contourer(texteMessage, new Color(0f, 0f, 0f, 0.8f));
            texteMessage.gameObject.SetActive(false);

            var interfaceJeu = objetCanvas.AddComponent<InterfaceJeu>();
            Lier(interfaceJeu, "reglages", reglages);
            Lier(interfaceJeu, "texteConsigne", consigne);
            Lier(interfaceJeu, "texteArgent", texteArgent);
            Lier(interfaceJeu, "texteMessage", texteMessage);
            return interfaceJeu;
        }

        // Le joueur, l'interface et l'acheteur de bêtes : communs à toutes les scènes.
        static void ConstruireJoueurEtVente(Materiaux m, ReglagesRanch reglages, Remorque remorque,
            Vector3 positionJoueur, Vector3 positionAcheteur, Vector3 regardeAcheteur, out Transform acheteur, out Transform canvasInterface)
        {
            ConstruireJoueur(m, reglages, positionJoueur, out _, out var mains, out var interaction);
            var interfaceJeu = ConstruireInterface(reglages, out var canvas);
            canvasInterface = canvas;
            var menuVente = ConstruireMenuVente(canvas, reglages);
            ConstruireInventaireJoueur(m, reglages, canvas, mains, interfaceJeu);
            ConstruirePoseObjets(m, reglages, mains, interfaceJeu, interaction);
            acheteur = ConstruireAcheteur(m, reglages, remorque, menuVente, positionAcheteur, regardeAcheteur);

            Lier(interaction, "interfaceJeu", interfaceJeu);
        }

        // Un PNJ immobile (prefab Pnj + son nom, un par PNJ : chacun son habit), tourné vers « regarde ».
        // Un PNJ qui tient un commerce reçoit son rôle et ses horaires sur son prefab (RoleDuPnj) ;
        // seuls ses liens vers la scène sont faits sur l'instance.
        static GameObject ConstruirePnj(Materiaux m, string nom, Vector3 position, Vector3 regarde, Material habit)
        {
            Vector3 direction = regarde - position;
            direction.y = 0f;
            var pnj = InstancierPrefab("Pnj" + nom, () => ConstruireModelePnj(m, nom, habit), position, Quaternion.LookRotation(direction), DossierPnj);
            pnj.name = nom;
            return pnj.gameObject;
        }

        // Une capsule avec un chapeau.
        static Transform ConstruireModelePnj(Materiaux m, string nom, Material habit)
        {
            var t = new GameObject(nom).transform;
            Bloc(PrimitiveType.Capsule, "Corps", t, new Vector3(0f, 1f, 0f), Vector3.one, habit);
            Bloc(PrimitiveType.Cylinder, "BordChapeau", t, new Vector3(0f, 2.02f, 0f), new Vector3(0.85f, 0.02f, 0.85f), m.chapeauChien, false);
            Bloc(PrimitiveType.Cylinder, "Chapeau", t, new Vector3(0f, 2.15f, 0f), new Vector3(0.5f, 0.13f, 0.5f), m.chapeauChien, false);
            return t;
        }

        // L'abattoir (prefab PnjAbattoir, son script et ses prix dessus), tourné vers l'endroit d'où l'on arrive.
        // Seuls les liens vers la scène (remorque, menu) sont faits sur l'instance.
        static Transform ConstruireAcheteur(Materiaux m, ReglagesRanch reglages, Remorque remorque, MenuVente menu,
            Vector3 position, Vector3 regarde)
        {
            Vector3 direction = regarde - position;
            direction.y = 0f;
            var racine = InstancierPrefab(PrefabAbattoir, () => ConstruireModeleAbattoir(m, reglages), position,
                Quaternion.LookRotation(direction), DossierPnj).gameObject;
            racine.name = "Abattoir";
            var acheteur = racine.GetComponent<Abattoir>();
            Lier(acheteur, "remorque", remorque);
            Lier(acheteur, "menu", menu);
            return racine.transform;
        }

        const string PrefabAbattoir = "PnjAbattoir";
        const string PrefabBoucher = "PnjBoucher";

        // Le boucher (prefab PnjBoucher, son script, ses prix et ses paliers dessus), tourné vers « regarde ».
        // Branché sur la remorque et la fiche de vente de la scène ouverte (celle de l'abattoir).
        // « m » ne sert qu'à créer le prefab s'il n'existe pas encore.
        static Boucher ConstruireBoucher(Materiaux m, ReglagesRanch reglages, Vector3 position, Vector3 regarde)
        {
            Vector3 direction = regarde - position;
            direction.y = 0f;
            var racine = InstancierPrefab(PrefabBoucher, () => ConstruireModeleBoucher(m ?? CreerMateriaux(), reglages), position,
                Quaternion.LookRotation(direction), DossierPnj).gameObject;
            racine.name = "Boucher";
            var boucher = racine.GetComponent<Boucher>();
            Lier(boucher, "remorque", Object.FindAnyObjectByType<Remorque>());
            Lier(boucher, "menu", Object.FindAnyObjectByType<MenuVente>(FindObjectsInactive.Include));
            return boucher;
        }

        static Transform ConstruireModeleBoucher(Materiaux m, ReglagesRanch reglages)
        {
            var t = ConstruireModelePnj(m, "Boucher", m.cloture);
            Lier(t.gameObject.AddComponent<Boucher>(), "reglages", reglages);
            t.gameObject.AddComponent<HorairesOuverture>();
            return t;
        }

        static Transform ConstruireModeleAbattoir(Materiaux m, ReglagesRanch reglages)
        {
            var t = ConstruireModelePnj(m, "Abattoir", m.carrosserie);
            Lier(t.gameObject.AddComponent<Abattoir>(), "reglages", reglages);
            t.gameObject.AddComponent<HorairesOuverture>();
            return t;
        }

        // La fiche de l'acheteur (voir ConstruireFicheVente), et l'EventSystem pour cliquer dans les menus.
        static MenuVente ConstruireMenuVente(Transform canvas, ReglagesRanch reglages)
        {
            new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
            canvas.gameObject.AddComponent<GraphicRaycaster>();

            var menu = new GameObject("MenuVente").AddComponent<MenuVente>();
            Lier(menu, "reglages", reglages);
            ConstruireFicheVente(canvas, menu);
            return menu;
        }

        // La pancarte tenue en main : une planche verticale devant la caméra, un peu basse et
        // inclinée comme tenue à deux mains, avec un canvas posé sur sa face pour écrire dessus.
        static void ConstruirePancarteEnMain(Materiaux m, Transform cameraJoueur, ReglagesRanch reglages)
        {
            const float largeur = 0.3f, hauteur = 0.42f;
            var racine = Vide("PancarteEnMain", cameraJoueur, new Vector3(0f, -0.1f, 0.42f));
            racine.localRotation = Quaternion.Euler(12f, 0f, 0f);
            Bloc(PrimitiveType.Cube, "Cadre", racine, new Vector3(0f, 0f, 0.012f), new Vector3(largeur + 0.03f, hauteur + 0.03f, 0.012f), m.boisSombre, false);
            Bloc(PrimitiveType.Cube, "Planche", racine, Vector3.zero, new Vector3(largeur, hauteur, 0.01f), m.cloture, false);
            foreach (var rendu in racine.GetComponentsInChildren<Renderer>())
                rendu.shadowCastingMode = ShadowCastingMode.Off;

            // Canvas dans le monde, juste devant la planche : 1 unité d'UI = 1 mm.
            var objetCanvas = new GameObject("Ecriture", typeof(RectTransform));
            objetCanvas.transform.SetParent(racine, false);
            var canvas = objetCanvas.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            objetCanvas.AddComponent<CanvasScaler>().dynamicPixelsPerUnit = 4f;
            var rect = (RectTransform)objetCanvas.transform;
            rect.sizeDelta = new Vector2(largeur * 1000f, hauteur * 1000f);
            rect.localPosition = new Vector3(0f, 0f, -0.006f);
            rect.localScale = Vector3.one * 0.001f;
            var texte = FabriqueUI.Texte(objetCanvas.transform, "Texte", "", 17, TextAnchor.UpperCenter, new Color(0.25f, 0.16f, 0.08f));
            FabriqueUI.Etirer(texte.rectTransform, 16f);
            texte.lineSpacing = 5f;

            var fiche = racine.gameObject.AddComponent<FichePancarte>();
            Lier(fiche, "reglages", reglages);
            Lier(fiche, "pancarteEnMain", racine.gameObject);
            Lier(fiche, "texte", texte);
        }

        // À la fin de la construction : chaque pancarte (même celles des terrains cachés) affiche la même fiche.
        static void LierPancartes()
        {
            var fiche = Object.FindAnyObjectByType<FichePancarte>(FindObjectsInactive.Include);
            foreach (var pancarte in Object.FindObjectsByType<Pancarte>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                Lier(pancarte, "fiche", fiche);
        }

        // La sauvegarde automatique de la scène (voir Sauvegarde) : à construire en dernier.
        static Sauvegarde ConstruireSauvegarde(ReglagesRanch reglages, Nourritures n, Bovin modele, Camionnette camionnette, Grange grange)
        {
            var sauvegarde = new GameObject("Sauvegarde").AddComponent<Sauvegarde>();
            Lier(sauvegarde, "reglages", reglages);
            Lier(sauvegarde, "joueur", Object.FindAnyObjectByType<Joueur>());
            Lier(sauvegarde, "camionnette", camionnette);
            Lier(sauvegarde, "grange", grange);
            Lier(sauvegarde, "brouette", Object.FindAnyObjectByType<Brouette>());
            Regler(sauvegarde, "propriete", p => p.objectReferenceValue = Object.FindAnyObjectByType<Propriete>());
            Lier(sauvegarde, "modele", modele);
            Regler(sauvegarde, "citerne", p => p.objectReferenceValue = Object.FindAnyObjectByType<Citerne>(FindObjectsInactive.Include));
            Regler(sauvegarde, "quad", p => p.objectReferenceValue = Object.FindAnyObjectByType<QuadFoin>(FindObjectsInactive.Include));
            Lier(sauvegarde, "interfaceJeu", Object.FindAnyObjectByType<InterfaceJeu>());
            var toutes = new[] { n.herbe, n.foinFaible, n.foinMoyen, n.foinEleve };
            Regler(sauvegarde, "nourritures", p =>
            {
                p.arraySize = toutes.Length;
                for (int i = 0; i < toutes.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = toutes[i];
            });
            return sauvegarde;
        }

        // La sauvegarde de la CARTE PRINCIPALE (2026-11-16, Benjamin : « on s'occupe de la save dans la carte principale » ; choix : le
        // Play reprend la dernière sauvegarde, [F5] sauvegarde, [F10] sauvegarde et recharge des parties nommées) : pose le composant
        // Sauvegarde (relu au lancement) avec ses liens ; relancé, il refait seulement les liens. La carte n'a ni camionnette ni grange :
        // la sauvegarde s'en passe.
        [OutilRanch("Ranch/Carte/Brancher la sauvegarde (carte principale)")]
        public static void BrancherSauvegardeCarte()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError("Sauvegarde : sortir du mode Play d'abord."); return; }
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.name != "CartePrincipale") { Debug.LogError("Sauvegarde : ouvrir la scène CartePrincipale d'abord."); return; }
            var reglages = ReglagesRanch.Charges;
            if (!reglages)
                foreach (var guid in AssetDatabase.FindAssets("t:ReglagesRanch")) { reglages = AssetDatabase.LoadAssetAtPath<ReglagesRanch>(AssetDatabase.GUIDToAssetPath(guid)); break; }
            var sauvegarde = Object.FindAnyObjectByType<Sauvegarde>(FindObjectsInactive.Include);
            bool nouvelle = !sauvegarde;
            if (nouvelle)
            {
                sauvegarde = new GameObject("Sauvegarde").AddComponent<Sauvegarde>();
                Undo.RegisterCreatedObjectUndo(sauvegarde.gameObject, "Sauvegarde de la carte");
            }
            Lier(sauvegarde, "reglages", reglages);
            Lier(sauvegarde, "joueur", Object.FindAnyObjectByType<Joueur>());
            Lier(sauvegarde, "camionnette", Object.FindAnyObjectByType<Camionnette>(FindObjectsInactive.Include));
            Lier(sauvegarde, "grange", Object.FindAnyObjectByType<Grange>(FindObjectsInactive.Include));
            Lier(sauvegarde, "brouette", Object.FindAnyObjectByType<Brouette>(FindObjectsInactive.Include));
            Lier(sauvegarde, "propriete", Object.FindAnyObjectByType<Propriete>(FindObjectsInactive.Include));
            var bovin = TrouverPrefab("Bovin");
            Lier(sauvegarde, "modele", bovin ? bovin.GetComponent<Bovin>() : null);
            Lier(sauvegarde, "citerne", Object.FindAnyObjectByType<Citerne>(FindObjectsInactive.Include));
            Lier(sauvegarde, "quad", Object.FindAnyObjectByType<QuadFoin>(FindObjectsInactive.Include));
            Lier(sauvegarde, "interfaceJeu", Object.FindAnyObjectByType<InterfaceJeu>(FindObjectsInactive.Include));
            var pickUp = GameObject.Find(NomPickUpJoueur);
            Lier(sauvegarde, "vehiculeJoueur", pickUp ? pickUp.GetComponent<Vehicule>() : null);
            var nourritures = new System.Collections.Generic.List<Nourriture>();
            foreach (var guid in AssetDatabase.FindAssets("t:Nourriture"))
            {
                var n = AssetDatabase.LoadAssetAtPath<Nourriture>(AssetDatabase.GUIDToAssetPath(guid));
                if (n) nourritures.Add(n);
            }
            Regler(sauvegarde, "nourritures", p =>
            {
                p.arraySize = nourritures.Count;
                for (int i = 0; i < nourritures.Count; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = nourritures[i];
            });
            Regler(sauvegarde, "chargerAuLancement", p => p.boolValue = true);
            EditorSceneManager.MarkSceneDirty(scene);
            Selection.activeGameObject = sauvegarde.gameObject;
            Debug.Log($"Sauvegarde : {(nouvelle ? "posée" : "liens refaits")} dans la carte principale ({nourritures.Count} nourritures, " +
                      $"modèle de bovin {(bovin ? "trouvé" : "ABSENT")}). Le Play reprend la dernière sauvegarde ; [F5] sauvegarde ; [F10] parties nommées. Enregistrer la scène (Ctrl+S).");
        }

        // LE PICK-UP DU JOUEUR dans la carte principale (2026-11-16, Benjamin : « si au départ le joueur a un véhicule, tu peux mettre le
        // pick-up ») : le pick-up 4x4 (prefab du jeu) posé à l'objet sélectionné, sinon au centre de la vue Scene, au sol ; Benjamin le
        // place où il veut (devant son terrain), puis Ctrl+S. Un seul : déjà posé, il est sélectionné. Relié à la sauvegarde.
        const string NomPickUpJoueur = "Pick-up du joueur";

        [OutilRanch("Ranch/Carte/Poser le pick-up du joueur ici (objet sélectionné ou centre de la vue)")]
        public static void PoserPickUpJoueur()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError("Pick-up : sortir du mode Play d'abord."); return; }
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.name != "CartePrincipale") { Debug.LogError("Pick-up : ouvrir la scène CartePrincipale d'abord."); return; }
            // OÙ : l'objet sélectionné (pas le pick-up lui-même), sinon À CÔTÉ DE JOHN (2026-11-16 : avec le centre de la vue Scene, il était
            // tombé en (0, 0, 0), loin de tout) ; déjà posé : il est DÉPLACÉ là
            var deja = GameObject.Find(NomPickUpJoueur);
            var choisi = Selection.activeTransform;
            if (choisi && deja && choisi.IsChildOf(deja.transform)) choisi = null;
            var john = Object.FindAnyObjectByType<Joueur>();
            Vector3 ou = choisi ? choisi.position : john ? john.transform.position + john.transform.right * 4f + john.transform.forward * 2f : Vector3.zero;
            Quaternion orientation = john ? Quaternion.Euler(0f, john.transform.eulerAngles.y, 0f) : Quaternion.identity;
            PoserPickUpJoueurA(ou, orientation, choisi ? "à l'objet sélectionné" : "à côté de John");
        }

        // LE PICK-UP GARÉ DEVANT TON TERRAIN (2026-11-18, Benjamin : « le joueur doit avoir un véhicule ») : à côté du repère où John arrive à
        // la fin du tutoriel (DepartApresTutoriel, devant le terrain, côté route), sur le côté, garé le long de la clôture. Déjà posé : il y
        // est déplacé. Puis Ctrl+S (le tutoriel, copie de la carte, le cache : rien à reconstruire).
        [OutilRanch("Ranch/Carte/Ton terrain : garer le pick-up du joueur devant (carte ouverte)")]
        public static void GarerPickUpDevantTonTerrain()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError("Pick-up : sortir du mode Play d'abord."); return; }
            if (EditorSceneManager.GetActiveScene().name != "CartePrincipale") { Debug.LogError("Pick-up : ouvrir la scène CartePrincipale d'abord."); return; }
            var repere = GameObject.Find(ArriveeApresTutoriel.NomRepere);
            if (!repere)
            {
                Debug.LogError($"Pick-up : pas de repère « {ArriveeApresTutoriel.NomRepere} » (devant Ton terrain) dans la carte : « Mettre à jour la carte ouverte » d'abord.");
                return;
            }
            var r = repere.transform;
            // Le repère regarde le terrain : le pick-up 6 m sur sa droite, 1 m vers le terrain, garé de travers (le long de la clôture).
            Vector3 avant = Vector3.ProjectOnPlane(r.forward, Vector3.up).normalized;
            Vector3 droite = Vector3.Cross(Vector3.up, avant);
            Vector3 ou = r.position + droite * 6f + avant * 1f;
            PoserPickUpJoueurA(ou, Quaternion.LookRotation(droite, Vector3.up), "devant Ton terrain");
        }

        static void PoserPickUpJoueurA(Vector3 ou, Quaternion orientation, string ouDit)
        {
            var scene = EditorSceneManager.GetActiveScene();
            var deja = GameObject.Find(NomPickUpJoueur);
            var john = Object.FindAnyObjectByType<Joueur>();
            // le sol : le premier impact sous le point (triés par distance ; ni le pick-up lui-même, ni John, ni un arbre au-dessus de lui)
            var impacts = Physics.RaycastAll(ou + Vector3.up * 3f, Vector3.down, 60f, ~0, QueryTriggerInteraction.Ignore);
            System.Array.Sort(impacts, (x, y) => x.distance.CompareTo(y.distance));
            foreach (var impact in impacts)
            {
                var t = impact.collider.transform;
                if ((deja && t.IsChildOf(deja.transform)) || (john && t.IsChildOf(john.transform))) continue;
                ou.y = impact.point.y;
                break;
            }
            GameObject pickUp = deja;
            if (!pickUp)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Ranch/Prefabs/Vehicules/PickUp4x4.prefab");
                if (!prefab) { Debug.LogError("Pick-up : Prefabs/Vehicules/PickUp4x4 introuvable."); return; }
                pickUp = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                Undo.RegisterCreatedObjectUndo(pickUp, NomPickUpJoueur);
                pickUp.name = NomPickUpJoueur;
            }
            else Undo.RecordObject(pickUp.transform, "Déplacer le pick-up du joueur");
            pickUp.transform.SetPositionAndRotation(ou + Vector3.up * 0.05f, orientation);
            var sauvegarde = Object.FindAnyObjectByType<Sauvegarde>(FindObjectsInactive.Include);
            if (sauvegarde) Lier(sauvegarde, "vehiculeJoueur", pickUp.GetComponent<Vehicule>());
            EditorSceneManager.MarkSceneDirty(scene);
            Selection.activeGameObject = pickUp;
            Debug.Log($"Pick-up : {(deja ? "déplacé" : "posé")} à {ou:F0} ({ouDit}){(sauvegarde ? ", relié à la sauvegarde" : " (« Brancher la sauvegarde » le reliera)")}. Ajuster à la main si besoin, puis Ctrl+S.");
        }

        // Repartir à zéro dans la carte principale : sa sauvegarde automatique est mise de côté (les parties nommées du menu [F10] restent).
        // Depuis le 2026-11-17 : confirmation d'abord, et les fichiers sont DÉPLACÉS dans Sauvegardes/Avant-nouvelle-partie_<date>/
        // (récupérables : les recopier à leur place), plus détruits.
        [OutilRanch("Ranch/Carte/Nouvelle partie (effacer la sauvegarde de la carte principale)")]
        public static void NouvellePartieCarte()
        {
            string chemin = Sauvegarde.Chemin("CartePrincipale");
            var fichiers = new System.Collections.Generic.List<string>();
            foreach (var f in new[] { chemin, chemin + ".bak", chemin + ".tmp" })
                if (File.Exists(f)) fichiers.Add(f);
            if (fichiers.Count == 0)
            {
                Debug.Log("Sauvegarde : pas de sauvegarde de la carte principale : le prochain Play part déjà de zéro.");
                return;
            }
            if (!Application.isBatchMode && !EditorUtility.DisplayDialog("Nouvelle partie ?",
                    "La partie en cours de la carte principale (sauvegarde automatique) est mise de côté : le prochain Play repart de zéro.\n\n" +
                    "Elle est gardée dans Sauvegardes/Avant-nouvelle-partie_<date>/ (les 5 dernières). Les parties nommées du menu [F10] ne bougent pas.",
                    "Nouvelle partie", "Annuler"))
                return;
            string copie = SauvegardeAvant.Faire("nouvelle-partie", fichiers.ToArray());
            if (copie == null)
            {
                Debug.LogError("Sauvegarde : copie de la partie en cours impossible : rien n'a été effacé.");
                return;
            }
            foreach (var f in fichiers) File.Delete(f);
            Debug.Log($"Sauvegarde : la carte principale repartira de zéro au prochain Play (les parties nommées du menu [F10] sont gardées). " +
                      $"L'ancienne partie est dans {copie} (la recopier à sa place pour la reprendre : {Path.GetDirectoryName(chemin)}).");
        }

        [OutilRanch("Ranch/Effacer les sauvegardes")]
        static void EffacerSauvegardes()
        {
            // les copies mises de côté avant un tutoriel (« sauvegarde_<scène>.avant-tutoriel_<date>.json ») ne s'effacent jamais ici :
            // elles sont le filet de sécurité de la partie de la carte (2026-11-17)
            var fichiers = System.Array.FindAll(Directory.GetFiles(Application.persistentDataPath, "sauvegarde_*"),
                f => !Path.GetFileName(f).Contains(".avant-tutoriel_"));
            if (fichiers.Length == 0)
            {
                Debug.Log("Ranch : aucune sauvegarde à effacer.");
                return;
            }
            // En batch (pas de dialogue possible) : rien n'est effacé, c'est irréversible (2026-11-17, relecture).
            if (Application.isBatchMode)
            {
                Debug.LogWarning("Ranch : « Effacer les sauvegardes » demande une confirmation : en batch, rien n'est effacé.");
                return;
            }
            if (!EditorUtility.DisplayDialog("Effacer les sauvegardes ?",
                    $"{fichiers.Length} fichier(s) de sauvegarde dans {Application.persistentDataPath} seront supprimés " +
                    "(ceux des parties lancées depuis l'éditeur ET depuis un build : c'est le même dossier). Impossible d'annuler.",
                    "Effacer", "Annuler"))
                return;
            foreach (var fichier in fichiers) File.Delete(fichier);
            Debug.Log("Ranch : sauvegardes effacées, la prochaine partie repart à zéro.");
        }

        // Une instance du prefab « nom » de Assets/Ranch/Prefabs, posée à sa place. Le prefab est construit
        // (par « construire ») seulement s'il n'existe pas encore : ensuite c'est le tien, il n'est plus écrasé.
        static Transform InstancierPrefab(string nom, System.Func<Transform> construire, Vector3 position, Quaternion rotation,
            string dossier = null)
        {
            var prefab = PrefabModele(nom, construire, dossier);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.transform.SetPositionAndRotation(position, rotation);
            return instance.transform;
        }

        // Le prefab « nom » de Assets/Ranch/Prefabs, construit seulement s'il n'existe pas encore.
        // Cherché aussi dans les sous-dossiers : on peut les ranger comme on veut (Vehicules, NPC…).
        // Un nouveau prefab est créé dans « dossier » (sous Prefabs) s'il est donné : Vehicules, NPC…
        static GameObject PrefabModele(string nom, System.Func<Transform> construire, string dossier = null)
        {
            CreerDossier(DossierRanch, "Prefabs");
            var existant = TrouverPrefab(nom);
            if (existant) return existant;
            string rangement = DossierPrefabs;
            if (!string.IsNullOrEmpty(dossier))
            {
                CreerDossier(DossierPrefabs, dossier);
                rangement = $"{DossierPrefabs}/{dossier}";
            }
            var modele = construire();
            var prefab = PrefabUtility.SaveAsPrefabAsset(modele.gameObject, $"{rangement}/{nom}.prefab");
            Object.DestroyImmediate(modele.gameObject);
            return prefab;
        }

        // Le prefab « nom » où qu'il soit rangé dans Assets/Ranch/Prefabs (null s'il n'existe pas).
        static GameObject TrouverPrefab(string nom)
        {
            foreach (var guid in AssetDatabase.FindAssets($"{nom} t:Prefab", new[] { DossierPrefabs }))
            {
                string chemin = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileNameWithoutExtension(chemin) == nom) return AssetDatabase.LoadAssetAtPath<GameObject>(chemin);
            }
            return null;
        }

        // Rend un élément déplaçable depuis le PC : son emprise au sol est celle de ses formes visibles.
        // L'emprise au sol d'un objet dans son propre repère : la boîte de chacun de ses meshes (la boîte du MESH, tournée avec lui : mesurer la
        // boîte du monde d'un objet tourné d'un angle quelconque le ferait paraître trop grand).
        static void MesurerEmprise(GameObject racine, out Vector2 centre, out Vector2 taille)
        {
            var t = racine.transform;
            Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = -min;
            foreach (var rendu in racine.GetComponentsInChildren<MeshRenderer>())
            {
                var filtre = rendu.GetComponent<MeshFilter>();
                if (!filtre || !filtre.sharedMesh) continue;
                var b = filtre.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var coinLocal = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
                    var coin = t.InverseTransformPoint(rendu.transform.TransformPoint(coinLocal));
                    min = Vector2.Min(min, new Vector2(coin.x, coin.z));
                    max = Vector2.Max(max, new Vector2(coin.x, coin.z));
                }
            }
            centre = (min + max) / 2f;
            taille = max - min;
        }

        static void RendreDeplacable(GameObject racine, string nom, string description)
        {
            MesurerEmprise(racine, out var centreEmprise, out var tailleEmprise);
            var deplacable = racine.AddComponent<Deplacable>();
            Regler(deplacable, "nom", p => p.stringValue = nom);
            Regler(deplacable, "centreEmprise", p => p.vector2Value = centreEmprise);
            Regler(deplacable, "emprise", p => p.vector2Value = tailleEmprise);
            // Au PC, dans la liste des éléments du joueur : sa photo et ce qu'il fait.
            Regler(deplacable, "description", p => p.stringValue = description);
            Lier(deplacable, "image", Photographier(racine, "Element " + nom));
        }

        // ───────────────────────────── Outils ─────────────────────────────

        static GameObject Bloc(PrimitiveType type, string nom, Transform parent, Vector3 positionLocale,
            Vector3 echelle, Material materiau, bool avecCollider = true)
        {
            var objet = GameObject.CreatePrimitive(type);
            objet.name = nom;
            objet.transform.SetParent(parent, false);
            objet.transform.localPosition = positionLocale;
            objet.transform.localScale = echelle;
            objet.GetComponent<Renderer>().sharedMaterial = materiau;

            var collider = objet.GetComponent<Collider>();
            if (!avecCollider) Object.DestroyImmediate(collider);
            else if (type == PrimitiveType.Cylinder)
            {
                // Le collider capsule d'un cylindre aplati devient une sphère : on le remplace par la vraie forme.
                Object.DestroyImmediate(collider);
                objet.AddComponent<MeshCollider>().sharedMesh = objet.GetComponent<MeshFilter>().sharedMesh;
            }
            return objet;
        }

        // Un piquet : un objet « Piquet » posé en ce point du monde (sur le sol si « surLeSol »), son bois et sa tête CENTRÉS dessus
        // (positions locales (0, 0.4, 0) et (0, 0.85, 0)). Un seul endroit pour les trois générateurs de piquets : l'objet et ce qu'on voit
        // ne doivent jamais être décalés (la clôture du terrain se pose sur le bois).
        static Transform PoserPiquet(Transform racine, Vector3 monde, Material bois, Material tete, bool surLeSol)
        {
            var piquet = Vide("Piquet", racine, Vector3.zero);
            if (surLeSol) monde.y = TrajetVoiture.HauteurSol(monde, monde.y);
            piquet.position = monde;
            Bloc(PrimitiveType.Cube, "Bois", piquet, new Vector3(0f, 0.4f, 0f), new Vector3(0.08f, 0.8f, 0.08f), bois, false);
            Bloc(PrimitiveType.Cube, "Tete", piquet, new Vector3(0f, 0.85f, 0f), new Vector3(0.12f, 0.1f, 0.12f), tete, false);
            return piquet;
        }

        static Transform Vide(string nom, Transform parent, Vector3 positionLocale)
        {
            var objet = new GameObject(nom).transform;
            objet.SetParent(parent, false);
            objet.localPosition = positionLocale;
            return objet;
        }

        // Les champs des scripts sont privés ([SerializeField]) : on les remplit
        // via SerializedObject, comme le ferait l'inspecteur. Une faute de frappe
        // dans un nom de champ est signalée tout de suite dans la console.
        static void Regler(Object cible, string champ, System.Action<SerializedProperty> appliquer)
        {
            var objet = new SerializedObject(cible);
            var propriete = objet.FindProperty(champ);
            if (propriete == null)
            {
                Debug.LogError($"Ranch : champ « {champ} » introuvable sur {cible.GetType().Name}.", cible);
                return;
            }
            appliquer(propriete);
            objet.ApplyModifiedPropertiesWithoutUndo();
        }

        // Branche « valeur » sur le champ. Une valeur introuvable (null, ou un asset déchargé entre-temps) est
        // signalée et le champ n'est PAS touché : une référence déjà posée n'est jamais effacée.
        static void Lier(Object cible, string champ, Object valeur)
        {
            if (!valeur)
            {
                Debug.LogError($"Ranch : référence nulle pour « {champ} » sur {cible.GetType().Name}, champ laissé tel quel.", cible);
                return;
            }
            Regler(cible, champ, p => p.objectReferenceValue = valeur);
        }
    }
}
