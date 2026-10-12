using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Le jour et la nuit : le soleil suit l'heure (CycleJourNuit), une lune éclaire la nuit, le ciel est un
    // skybox procédural (on y voit le soleil), un lit (prefab Lit) pour passer au jour suivant, l'écran du bilan
    // de la journée et l'heure (provisoire). Pour les scènes déjà générées : Migrations/AjoutJourNuit.
    public static partial class ConstructeurScene
    {
        const string CheminCiel = DossierMateriaux + "/Ciel.mat";
        // Dans la maison du ranch (repère de la maison) : contre le mur du fond, à gauche de la porte, la tête au mur.
        static readonly Vector3 LitDansMaison = new Vector3(-1.9f, 0f, -1.35f);

        // Le soleil de la scène (celui de ConstruireEnvironnement) suit l'heure ; la lune et le ciel visible.
        // Faux (rien n'est ajouté) s'il n'y a pas de soleil.
        static bool ConstruireJourNuit(ReglagesRanch reglages, Temps temps)
        {
            var soleil = RenderSettings.sun;
            if (!soleil)
            {
                Debug.LogError("Ranch : pas de soleil dans la scène (RenderSettings.sun), jour/nuit non ajouté.");
                return false;
            }

            var lune = new GameObject("Lune").AddComponent<Light>();
            lune.type = LightType.Directional;
            lune.color = new Color(0.6f, 0.7f, 1f);
            lune.intensity = 0f;
            lune.shadows = LightShadows.None;
            lune.transform.rotation = Quaternion.Euler(55f, 150f, 0f);

            var cycle = soleil.gameObject.AddComponent<CycleJourNuit>();
            Lier(cycle, "reglages", reglages);
            Lier(cycle, "temps", temps);
            Lier(cycle, "lune", lune);

            RenderSettings.skybox = ChargerOuCreerCiel();
            return true;
        }

        // Le ciel procédural : il dessine le disque du soleil et s'assombrit quand il descend.
        // Créé une seule fois : ses réglages (taille du soleil, couleurs) restent les tiens.
        static Material ChargerOuCreerCiel()
        {
            var ciel = AssetDatabase.LoadAssetAtPath<Material>(CheminCiel);
            if (ciel) return ciel;
            CreerDossier(DossierRanch, "Genere");
            CreerDossier(DossierGenere, "Materiaux");
            ciel = new Material(Shader.Find("Skybox/Procedural"));
            ciel.SetFloat("_SunSize", 0.06f);
            ciel.SetFloat("_Exposure", 1.2f);
            AssetDatabase.CreateAsset(ciel, CheminCiel);
            return ciel;
        }

        // La caméra du joueur dessine le ciel (avant : une couleur unie).
        static void VoirLeCiel(Camera camera)
        {
            if (!camera) return;
            Undo.RecordObject(camera, "Ciel");
            camera.clearFlags = CameraClearFlags.Skybox;
        }

        // L'interface du joueur (son canvas), null avec une erreur s'il n'y en a pas.
        static Transform CanvasInterface()
        {
            var interfaceJeu = Object.FindAnyObjectByType<InterfaceJeu>(FindObjectsInactive.Include);
            if (!interfaceJeu) Debug.LogError("Ranch : pas d'interface du joueur (InterfaceJeu) dans la scène.");
            return interfaceJeu ? interfaceJeu.transform : null;
        }

        // Le lit, branché sur l'horloge, l'argent et l'écran du bilan (créé s'il n'existe pas) de la scène ouverte.
        // À construire après le joueur et son interface.
        static Lit ConstruireLit(Temps temps, Transform parent, Vector3 position, Quaternion rotation)
        {
            var t = InstancierPrefab("Lit", () => ConstruireModeleLit(CreerMateriaux()), Vector3.zero, Quaternion.identity, DossierFerme);
            t.SetParent(parent, false);
            t.localPosition = position;
            t.localRotation = rotation;
            var lit = t.GetComponent<Lit>();
            var bilan = Object.FindAnyObjectByType<MenuBilanJournee>(FindObjectsInactive.Include);
            BrancherLit(lit, temps, bilan ? bilan : ConstruireMenuBilan(ChargerOuCreerReglages()));
            return lit;
        }

        static void BrancherLit(Lit lit, Temps temps, MenuBilanJournee bilan)
        {
            Lier(lit, "temps", temps);
            Lier(lit, "argent", Object.FindAnyObjectByType<Argent>(FindObjectsInactive.Include));
            Lier(lit, "bilan", bilan);
        }

        // PROVISOIRE : l'heure en bas à gauche, sur l'interface du joueur (à construire après elle).
        static bool ConstruireAffichageHeure(Temps temps)
        {
            var canvas = CanvasInterface();
            if (!canvas) return false;
            var texte = FabriqueUI.Texte(canvas, "Heure", "", 28, TextAnchor.LowerLeft, Color.white);
            FabriqueUI.Placer(texte.rectTransform, Vector2.zero, new Vector2(24f, 18f), new Vector2(200f, 40f));
            FabriqueUI.Contourer(texte, new Color(0f, 0f, 0f, 0.8f));
            var affichage = texte.gameObject.AddComponent<AffichageHeure>();
            Lier(affichage, "temps", temps);
            Lier(affichage, "texte", texte);
            return true;
        }

        // Null (avec une erreur) s'il n'y a pas d'interface où le mettre.
        static MenuBilanJournee ConstruireMenuBilan(ReglagesRanch reglages)
        {
            var canvas = CanvasInterface();
            if (!canvas) return null;
            var menu = new GameObject("MenuBilanJournee").AddComponent<MenuBilanJournee>();
            Lier(menu, "reglages", reglages);
            ConstruireEcranBilan(canvas, menu);
            return menu;
        }

        // L'écran de la nuit, sur l'interface du joueur : un fond noir opaque sur tout l'écran (on ne voit plus le jeu)
        // et au centre un panneau vertical, dans le style des magasins : l'argent de la journée, puis « Continuer ».
        static void ConstruireEcranBilan(Transform canvas, MenuBilanJournee menu)
        {
            var fond = FabriqueUI.Panneau(canvas, "BilanJournee", Color.black);
            fond.raycastTarget = true;
            FabriqueUI.Etirer(fond.rectTransform);
            Vector2 centre = new Vector2(0.5f, 0.5f), haut = new Vector2(0.5f, 1f);

            var panneau = FabriqueUI.Panneau(fond.transform, "Panneau", FondPanneau);
            FabriqueUI.Placer(panneau.rectTransform, centre, Vector2.zero, new Vector2(420f, 600f));
            var p = panneau.transform;
            var titre = FabriqueUI.Texte(p, "Titre", "Fin de la journée", 30, TextAnchor.MiddleCenter, Color.white);
            titre.fontStyle = TMPro.FontStyles.Bold;
            FabriqueUI.Placer(titre.rectTransform, haut, new Vector2(0f, -26f), new Vector2(380f, 44f));
            var texteJours = FabriqueUI.Texte(p, "Jours", "", 22, TextAnchor.MiddleCenter, OrUI);
            FabriqueUI.Placer(texteJours.rectTransform, haut, new Vector2(0f, -72f), new Vector2(380f, 34f));

            var zone = FabriqueUI.Panneau(p, "Zone", FondZone);
            FabriqueUI.Placer(zone.rectTransform, haut, new Vector2(0f, -124f), new Vector2(360f, 320f));
            var libelle = FabriqueUI.Texte(zone.transform, "Libelle", "Argent gagné aujourd'hui", 22, TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.8f));
            FabriqueUI.Placer(libelle.rectTransform, centre, new Vector2(0f, 50f), new Vector2(340f, 34f));
            var texteBilan = FabriqueUI.Texte(zone.transform, "Bilan", "", 60, TextAnchor.MiddleCenter, Color.white);
            texteBilan.fontStyle = TMPro.FontStyles.Bold;
            FabriqueUI.Placer(texteBilan.rectTransform, centre, new Vector2(0f, -20f), new Vector2(340f, 80f));

            var continuer = FabriqueUI.Bouton(p, "Continuer", "Continuer", 24, new Color(0.6f, 0.35f, 0.15f));
            FabriqueUI.Placer((RectTransform)continuer.transform, new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(340f, 64f));

            Lier(menu, "panneau", fond.gameObject);
            Lier(menu, "texteJours", texteJours);
            Lier(menu, "texteBilan", texteBilan);
            Lier(menu, "boutonContinuer", continuer);
        }

        // Un lit simple (prefab Lit) : cadre en bois, matelas, oreiller et couverture. La tête vers -Z.
        static Transform ConstruireModeleLit(Materiaux m)
        {
            const float largeur = 1f, longueur = 2f;
            var lit = new GameObject("Lit").transform;
            lit.gameObject.AddComponent<Lit>();
            Bloc(PrimitiveType.Cube, "Cadre", lit, new Vector3(0f, 0.2f, 0f), new Vector3(largeur, 0.25f, longueur), m.boisSombre);
            Bloc(PrimitiveType.Cube, "TeteDeLit", lit, new Vector3(0f, 0.5f, -longueur / 2f + 0.04f), new Vector3(largeur, 0.8f, 0.08f), m.boisSombre);
            Bloc(PrimitiveType.Cube, "Matelas", lit, new Vector3(0f, 0.4f, 0.02f), new Vector3(largeur - 0.08f, 0.15f, longueur - 0.12f), m.cloture);
            Bloc(PrimitiveType.Cube, "Oreiller", lit, new Vector3(0f, 0.52f, -longueur / 2f + 0.3f), new Vector3(0.6f, 0.1f, 0.35f), m.cloture, false);
            Bloc(PrimitiveType.Cube, "Couverture", lit, new Vector3(0f, 0.49f, 0.3f), new Vector3(largeur - 0.04f, 0.04f, 1.3f), m.toile, false);
            return lit;
        }
    }
}
