using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // LA SCÈNE D'ESSAI DU PROTOTYPE ÉCONOMIQUE (2026-12-11, Studio : DEC-002 et DEC-003 validées par Benjamin ; Docs/EconomieBoucherie.md).
    // Assets/Ranch/Scenes/Essais/EconomieBoucherie.unity (générée : rien de Benjamin dedans), sur le sol des essais (100 × 100 m) :
    //  - une rue ; au nord, LA BOUCHERIE INDÉPENDANTE (son boucher Sam Miller au comptoir, son rayon de viande = le stock) ;
    //    elle ne s'achète pas (2026-12-16, Benjamin : « garder sans l'achat ») ;
    //  - au sud-ouest, la MAISON DE L'HABITANT (Henry Cole) : sa faim le fait venir acheter ;
    //  - au sud-est, la FERME DE L'ÉLEVEUR (Frank Dunn), sa remise et ses caisses : le boucher l'appelle quand le rayon se vide ;
    //  - John dans la rue, face à la boucherie.
    // « TOUT LANCER : la boucherie (prototype économique) » : la scène (faite une fois, puis rouverte), la fenêtre d'état en direct, Play.
    public static partial class ConstructeurScene
    {
        const string CheminEssaiBoucherie = "Assets/Ranch/Scenes/Essais/EconomieBoucherie.unity";

        [OutilRanch("Ranch/Essais/TOUT LANCER : la boucherie (prototype économique)")]
        static void ToutLancerBoucherie()
        {
            if (ApresLePlay(ToutLancerBoucherie)) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (File.Exists(CheminEssaiBoucherie)) EditorSceneManager.OpenScene(CheminEssaiBoucherie);
            if ((!File.Exists(CheminEssaiBoucherie) || !Object.FindAnyObjectByType<BoucherieIndependante>()) && !ConstruireEssaiBoucherie()) return;
            FenetreEconomieBoucherie.Ouvrir();
            Debug.Log("Ranch : prototype économique : Play. L'habitant (au sud-ouest) a faim et va à la boucherie ; quand le rayon se vide, le boucher " +
                      "appelle l'éleveur (au sud-est), qui vient le remplir. État en direct : fenêtre " +
                      "« Économie : la boucherie » ; journal Logs/Tests/economie_boucherie.txt.");
            EditorApplication.EnterPlaymode();
        }

        [OutilRanch("Ranch/Essais/Refaire la scène de la boucherie (prototype économique)")]
        static void RefaireEssaiBoucherie()
        {
            if (ApresLePlay(RefaireEssaiBoucherie)) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            ConstruireEssaiBoucherie();
        }

        static bool ConstruireEssaiBoucherie()
        {
            var prefabBoucher = PnjEssai("SamMiller", "Sam Miller", new[]
            {
                ("Bonjour. Qu'est-ce que je vous sers ?", new[] { "Rien, merci.", "…" }),
                ("Encore vous ?", new[] { "Je regarde.", "…" }),
            });
            var prefabHabitant = PnjEssai("HenryCole", "Henry Cole", new[]
            {
                ("Bonjour. Je vais chercher de quoi manger.", new[] { "Bon appétit.", "…" }),
                ("Encore vous ?", new[] { "Je passais.", "…" }),
            });
            var prefabEleveur = PnjEssai("FrankDunn", "Frank Dunn", new[]
            {
                ("Bonjour. J'élève des bêtes, je fournis la boucherie.", new[] { "Bonne journée.", "…" }),
                ("Encore vous ?", new[] { "Je passais.", "…" }),
            });
            if (!prefabBoucher || !prefabHabitant || !prefabEleveur)
            {
                Debug.LogError("Boucherie (prototype économique) : un personnage n'a pas pu être créé (boucher, habitant ou éleveur).");
                return false;
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var reglages = ChargerOuCreerReglages();
            var m = CreerMateriaux();
            ConstruireEnvironnement(m, m.prairie);   // le sol des essais : 100 × 100 m, murs à 48 m

            var temps = new GameObject("Temps").AddComponent<Temps>();
            Lier(temps, "reglages", reglages);
            ConstruireJourNuit(reglages, temps);
            ConstruireJoueur(m, reglages, new Vector3(0f, 0.05f, -10f), out _, out var mains, out var interaction);
            var interfaceJeu = ConstruireInterface(reglages, out var canvas);
            ConstruireInventaireJoueur(m, reglages, canvas, mains, interfaceJeu);
            ConstruirePoseObjets(m, reglages, mains, interfaceJeu, interaction);
            Lier(interaction, "interfaceJeu", interfaceJeu);
            ConstruireAffichageHeure(temps);
            BrancherClicsInterface();

            var gris = MateriauExistant("RouteEssai", new Color(0.24f, 0.24f, 0.25f));
            var trottoir = MateriauExistant("TrottoirEssai", new Color(0.62f, 0.6f, 0.56f));
            Bloc(PrimitiveType.Cube, "Chaussée", null, new Vector3(0f, 0.01f, -6f), new Vector3(90f, 0.02f, 8f), gris, false);
            Bloc(PrimitiveType.Cube, "Trottoir", null, new Vector3(0f, 0.06f, 0.5f), new Vector3(90f, 0.12f, 5f), trottoir);

            // ───── la boucherie (au nord de la rue) : indépendante ─────
            var racine = ConstruireLocalBoucherie(m, new Vector3(0f, 0f, 3f), out var caisse, out var poste);
            // la porte : ceux qui entrent et sortent passent par elle
            var porteBoucherieDehors = Vide("Porte (dehors)", racine, new Vector3(0f, 0.12f, -1.2f));
            var porteBoucherieDedans = Vide("Porte (dedans)", racine, new Vector3(0f, 0.12f, 1.4f));
            // le boucher derrière son comptoir
            var boucher = (GameObject)PrefabUtility.InstantiatePrefab(prefabBoucher, scene);
            boucher.name = "Boucher (Sam Miller)";
            boucher.transform.SetPositionAndRotation(poste.position, poste.rotation);

            // le rayon, contre le mur de droite : 2 planches, 6 morceaux chacune (la basse se remplit d'abord)
            var rayon = Vide("Rayon", racine, Vector3.zero);
            Bloc(PrimitiveType.Cube, "Meuble", rayon, new Vector3(4.55f, 0.4f, 5f), new Vector3(0.6f, 0.8f, 4f), m.boisSombre);
            Bloc(PrimitiveType.Cube, "Planche basse", rayon, new Vector3(4.55f, 0.83f, 5f), new Vector3(0.62f, 0.06f, 4.04f), m.boisPeint ? m.boisPeint : m.boisSombre, false);
            Bloc(PrimitiveType.Cube, "Fond", rayon, new Vector3(4.8f, 1.2f, 5f), new Vector3(0.06f, 0.8f, 4f), m.boisSombre);
            Bloc(PrimitiveType.Cube, "Planche haute", rayon, new Vector3(4.6f, 1.38f, 5f), new Vector3(0.5f, 0.05f, 4f), m.boisPeint ? m.boisPeint : m.boisSombre);
            var viande = MateriauExistant("ViandeEtal", new Color(0.62f, 0.16f, 0.14f));
            for (int i = 0; i < 12; i++)
            {
                bool basse = i < 6;
                Bloc(PrimitiveType.Cube, $"Morceau {i + 1:00}", rayon, new Vector3(basse ? 4.5f : 4.55f, basse ? 0.93f : 1.47f, 3.3f + (i % 6) * 0.68f),
                    new Vector3(0.28f, 0.14f, 0.36f), viande, false);
            }
            var placeRayonClient = Vide("Place du client au rayon", racine, new Vector3(3.5f, 0.12f, 4f));
            placeRayonClient.localRotation = Quaternion.LookRotation(Vector3.right);
            var placeRayonLivreur = Vide("Place du livreur au rayon", racine, new Vector3(3.5f, 0.12f, 6.1f));
            placeRayonLivreur.localRotation = Quaternion.LookRotation(Vector3.right);
            var placeComptoirClient = Vide("Place du client au comptoir", racine, new Vector3(-2.6f, 0.12f, 4.3f));
            placeComptoirClient.localRotation = Quaternion.LookRotation(Vector3.forward);
            var placeComptoirLivreur = Vide("Place du livreur au comptoir", racine, new Vector3(-1.4f, 0.12f, 4.3f));
            placeComptoirLivreur.localRotation = Quaternion.LookRotation(Vector3.forward);

            // ───── la maison de l'habitant (au sud-ouest), sa porte côté rue ─────
            var maison = ConstruireMaisonHabitant(m, new Vector3(-26f, 0f, -24f), out var interieur, out var porteDedans, out var porteDehors);
            var habitant = (GameObject)PrefabUtility.InstantiatePrefab(prefabHabitant, scene);
            habitant.name = "Habitant (Henry Cole)";
            habitant.transform.SetPositionAndRotation(interieur.position, interieur.rotation);
            var faim = habitant.AddComponent<HabitantAffame>();
            Lier(faim, "interieurMaison", interieur);
            Lier(faim, "porteMaisonDedans", porteDedans);
            Lier(faim, "porteMaisonDehors", porteDehors);

            // ───── la ferme de l'éleveur (au sud-est) : son enclos, sa remise et ses caisses ─────
            ConstruireFermeEleveur(m, new Vector3(28f, 0f, -26f), out var placeFerme, out var remise);
            var eleveur = (GameObject)PrefabUtility.InstantiatePrefab(prefabEleveur, scene);
            eleveur.name = "Éleveur (Frank Dunn)";
            eleveur.transform.SetPositionAndRotation(placeFerme.position, placeFerme.rotation);
            var livreur = eleveur.AddComponent<EleveurLivreur>();
            Lier(livreur, "placeFerme", placeFerme);
            Lier(livreur, "remise", remise);

            // ───── la boucherie et ses gens ─────
            var boucherie = racine.gameObject.AddComponent<BoucherieIndependante>();
            Lier(boucherie, "caisse", caisse);
            Lier(boucherie, "porteDehors", porteBoucherieDehors);
            Lier(boucherie, "porteDedans", porteBoucherieDedans);
            Lier(boucherie, "boucher", boucher.transform);
            Lier(boucherie, "eleveur", livreur);
            Lier(boucherie, "rayon", rayon);
            Lier(boucherie, "placeRayonClient", placeRayonClient);
            Lier(boucherie, "placeRayonLivreur", placeRayonLivreur);
            Lier(boucherie, "placeComptoirClient", placeComptoirClient);
            Lier(boucherie, "placeComptoirLivreur", placeComptoirLivreur);
            Lier(faim, "boucherie", boucherie);
            new GameObject("Essai de la boucherie").AddComponent<EssaiBoucherie>();

            // le sol partout où l'on marche (scene-essai-sol-verifie)
            foreach (var p in new[] { new Vector3(0f, 0f, -10f), new Vector3(0f, 0f, 1.8f), new Vector3(3.5f, 0f, 7f), new Vector3(-2.6f, 0f, 7.3f),
                         porteDehors.position, interieur.position, placeFerme.position, remise.position })
                if (!Physics.Raycast(new Vector3(p.x, 5f, p.z), Vector3.down, 20f))
                    Debug.LogWarning($"Boucherie (prototype économique) : pas de sol en {p} !");

            Directory.CreateDirectory(Path.GetDirectoryName(CheminEssaiBoucherie));
            EditorSceneManager.SaveScene(scene, CheminEssaiBoucherie);
            Selection.activeGameObject = racine.gameObject;
            Debug.Log($"Scène de la boucherie (prototype économique) : {CheminEssaiBoucherie}.");
            return true;
        }

        // Le local de la boucherie : 10 × 9 m, la façade côté rue (vers -Z) avec sa porte, l'enseigne au-dessus ; dedans, le comptoir, la
        // caisse dessus et la place du boucher derrière. Blockout (les vrais bâtiments viendront avec les assets).
        static Transform ConstruireLocalBoucherie(Materiaux m, Vector3 position, out Transform caisse, out Transform poste, string nom = "Boucherie", float L = 10f, float P = 9f)
        {
            var racine = new GameObject(nom).transform;
            racine.position = position;
            var mur = m.murMaison ? m.murMaison : m.boisPeint;
            var toit = m.toitGrange ? m.toitGrange : m.boisSombre;
            const float H = 4.2f, E = 0.25f, porte = 2.2f, hautPorte = 2.6f;
            float cote = (L - porte) / 2f;
            Bloc(PrimitiveType.Cube, "Mur du fond", racine, new Vector3(0f, H / 2f, P), new Vector3(L, H, E), mur);
            Bloc(PrimitiveType.Cube, "Mur gauche", racine, new Vector3(-L / 2f, H / 2f, P / 2f), new Vector3(E, H, P), mur);
            Bloc(PrimitiveType.Cube, "Mur droit", racine, new Vector3(L / 2f, H / 2f, P / 2f), new Vector3(E, H, P), mur);
            Bloc(PrimitiveType.Cube, "Façade gauche", racine, new Vector3(-(porte + cote) / 2f, H / 2f, 0f), new Vector3(cote, H, E), mur);
            Bloc(PrimitiveType.Cube, "Façade droite", racine, new Vector3((porte + cote) / 2f, H / 2f, 0f), new Vector3(cote, H, E), mur);
            Bloc(PrimitiveType.Cube, "Au-dessus de la porte", racine, new Vector3(0f, (H + hautPorte) / 2f, 0f), new Vector3(porte, H - hautPorte, E), mur);
            Bloc(PrimitiveType.Cube, "Toit", racine, new Vector3(0f, H + 0.15f, P / 2f), new Vector3(L + 0.6f, 0.3f, P + 0.6f), toit);
            Bloc(PrimitiveType.Cube, "Sol", racine, new Vector3(0f, 0.06f, P / 2f), new Vector3(L, 0.12f, P), m.roche ? m.roche : mur);

            // l'enseigne : un bandeau sombre au-dessus de la porte, le nom en lettres claires (côté rue)
            Bloc(PrimitiveType.Cube, "Enseigne", racine, new Vector3(0f, H - 0.55f, -0.2f), new Vector3(5.6f, 0.8f, 0.12f), m.boisSombre);
            var texte = new GameObject("Nom").AddComponent<TextMeshPro>();
            texte.transform.SetParent(racine, false);
            texte.transform.localPosition = new Vector3(0f, H - 0.55f, -0.28f);
            texte.text = nom.ToUpperInvariant();
            texte.font = StyleRanch.Titre ? StyleRanch.Titre : texte.font;
            texte.fontSize = 5f;
            texte.alignment = TextAlignmentOptions.Center;
            texte.color = new Color(0.97f, 0.9f, 0.7f);
            texte.rectTransform.sizeDelta = new Vector2(5.4f, 0.8f);
            texte.enableWordWrapping = false;

            Bloc(PrimitiveType.Cube, "Comptoir", racine, new Vector3(-2.2f, 0.55f, P - 3.5f), new Vector3(3f, 1.1f, 0.8f), m.boisSombre);
            caisse = Bloc(PrimitiveType.Cube, "Caisse", racine, new Vector3(-2.6f, 1.25f, P - 3.5f), new Vector3(0.5f, 0.3f, 0.4f), m.metal ? m.metal : m.boisSombre).transform;
            poste = Vide("Place du boucher", racine, new Vector3(-2.2f, 0.12f, P - 2.6f));
            poste.localRotation = Quaternion.LookRotation(Vector3.back);
            return racine;
        }

        // La maison de l'habitant : 6 × 6 m, sa porte (1,6 m) au milieu du mur nord (côté rue) ; dedans, sa place, tournée vers la porte.
        static Transform ConstruireMaisonHabitant(Materiaux m, Vector3 position, out Transform interieur, out Transform porteDedans, out Transform porteDehors)
        {
            var racine = new GameObject("Maison de l'habitant").transform;
            racine.position = position;
            var mur = m.boisPeint ? m.boisPeint : m.murMaison;
            var toit = m.toitGrange ? m.toitGrange : m.boisSombre;
            const float L = 6f, H = 3f, E = 0.2f, porte = 1.6f, hautPorte = 2.3f;
            float cote = (L - porte) / 2f;
            Bloc(PrimitiveType.Cube, "Mur sud", racine, new Vector3(0f, H / 2f, -L / 2f), new Vector3(L, H, E), mur);
            Bloc(PrimitiveType.Cube, "Mur ouest", racine, new Vector3(-L / 2f, H / 2f, 0f), new Vector3(E, H, L), mur);
            Bloc(PrimitiveType.Cube, "Mur est", racine, new Vector3(L / 2f, H / 2f, 0f), new Vector3(E, H, L), mur);
            Bloc(PrimitiveType.Cube, "Mur nord gauche", racine, new Vector3(-(porte + cote) / 2f, H / 2f, L / 2f), new Vector3(cote, H, E), mur);
            Bloc(PrimitiveType.Cube, "Mur nord droit", racine, new Vector3((porte + cote) / 2f, H / 2f, L / 2f), new Vector3(cote, H, E), mur);
            Bloc(PrimitiveType.Cube, "Au-dessus de la porte", racine, new Vector3(0f, (H + hautPorte) / 2f, L / 2f), new Vector3(porte, H - hautPorte, E), mur);
            Bloc(PrimitiveType.Cube, "Toit", racine, new Vector3(0f, H + 0.12f, 0f), new Vector3(L + 0.5f, 0.24f, L + 0.5f), toit);
            Bloc(PrimitiveType.Cube, "Table", racine, new Vector3(1.6f, 0.4f, -1.6f), new Vector3(1.2f, 0.8f, 0.8f), m.boisSombre);
            interieur = Vide("Chez l'habitant", racine, new Vector3(0f, 0.05f, -0.8f));
            interieur.localRotation = Quaternion.LookRotation(Vector3.forward);
            porteDedans = Vide("Porte de la maison (dedans)", racine, new Vector3(0f, 0.05f, L / 2f - 1f));
            porteDehors = Vide("Porte de la maison (dehors)", racine, new Vector3(0f, 0.05f, L / 2f + 1.2f));
            return racine;
        }

        // La ferme de l'éleveur : un enclos (décor), une remise ouverte côté rue avec ses caisses ; sa place devant, tournée vers la rue.
        static Transform ConstruireFermeEleveur(Materiaux m, Vector3 position, out Transform placeFerme, out Transform remise)
        {
            var racine = new GameObject("Ferme de l'éleveur").transform;
            racine.position = position;
            var bois = m.cloture ? m.cloture : m.boisSombre;
            // l'enclos (à l'ouest de la remise) : piquets et deux lisses
            const float x0 = -12f, x1 = -3f, z0 = -6f, z1 = 2f;
            for (float x = x0; x <= x1 + 0.01f; x += 1.5f) { Piquet(racine, bois, new Vector3(x, 0f, z0)); Piquet(racine, bois, new Vector3(x, 0f, z1)); }
            for (float z = z0 + 2f; z < z1; z += 2f) { Piquet(racine, bois, new Vector3(x0, 0f, z)); Piquet(racine, bois, new Vector3(x1, 0f, z)); }
            foreach (float h in new[] { 0.45f, 0.85f })
            {
                Bloc(PrimitiveType.Cube, "Lisse", racine, new Vector3((x0 + x1) / 2f, h, z0), new Vector3(x1 - x0, 0.08f, 0.05f), bois);
                Bloc(PrimitiveType.Cube, "Lisse", racine, new Vector3((x0 + x1) / 2f, h, z1), new Vector3(x1 - x0, 0.08f, 0.05f), bois);
                Bloc(PrimitiveType.Cube, "Lisse", racine, new Vector3(x0, h, (z0 + z1) / 2f), new Vector3(0.05f, 0.08f, z1 - z0), bois);
                Bloc(PrimitiveType.Cube, "Lisse", racine, new Vector3(x1, h, (z0 + z1) / 2f), new Vector3(0.05f, 0.08f, z1 - z0), bois);
            }
            // la remise : trois murs, un toit, ouverte au nord ; les caisses de viande dedans
            var mur = m.murGrange ? m.murGrange : m.boisSombre;
            var toit = m.toitGrange ? m.toitGrange : m.boisSombre;
            Bloc(PrimitiveType.Cube, "Remise : fond", racine, new Vector3(2f, 1.3f, -2f), new Vector3(4f, 2.6f, 0.2f), mur);
            Bloc(PrimitiveType.Cube, "Remise : côté ouest", racine, new Vector3(0f, 1.3f, -0.5f), new Vector3(0.2f, 2.6f, 3f), mur);
            Bloc(PrimitiveType.Cube, "Remise : côté est", racine, new Vector3(4f, 1.3f, -0.5f), new Vector3(0.2f, 2.6f, 3f), mur);
            Bloc(PrimitiveType.Cube, "Remise : toit", racine, new Vector3(2f, 2.7f, -0.5f), new Vector3(4.4f, 0.2f, 3.4f), toit);
            var caisse = MateriauExistant("CaisseViande", new Color(0.5f, 0.36f, 0.22f));
            for (int i = 0; i < 4; i++)
                Bloc(PrimitiveType.Cube, "Caisse de viande", racine, new Vector3(1.2f + (i % 2) * 0.6f, 0.15f + (i / 2) * 0.3f, -1.4f), new Vector3(0.5f, 0.28f, 0.36f), caisse);
            remise = Vide("Remise (prendre la caisse)", racine, new Vector3(2f, 0.05f, 0.2f));
            remise.localRotation = Quaternion.LookRotation(Vector3.back);
            placeFerme = Vide("Place de l'éleveur", racine, new Vector3(-1.5f, 0.05f, 3.5f));
            placeFerme.localRotation = Quaternion.LookRotation(Vector3.forward);
            return racine;
        }

        static void Piquet(Transform racine, Material bois, Vector3 p) =>
            Bloc(PrimitiveType.Cube, "Piquet", racine, p + new Vector3(0f, 0.5f, 0f), new Vector3(0.1f, 1f, 0.1f), bois);
    }

    // L'ÉTAT EN DIRECT du prototype économique (méthode de debug : l'étape en mots, les chiffres, « Voir ») : pour Benjamin et Claude, jamais
    // pour le joueur (lui voit le rayon et les PNJ).
    public class FenetreEconomieBoucherie : EditorWindow
    {
        [OutilRanch("Ranch/Essais/Économie : la boucherie, en direct")]
        public static void Ouvrir() => GetWindow<FenetreEconomieBoucherie>("Économie : la boucherie");

        void OnInspectorUpdate() => Repaint();

        void OnGUI()
        {
            if (!Application.isPlaying) { EditorGUILayout.HelpBox("Lance « TOUT LANCER : la boucherie (prototype économique) » : l'état s'affiche ici pendant le Play.", MessageType.Info); return; }
            var b = BoucherieIndependante.Instance;
            if (!b) { EditorGUILayout.HelpBox("Pas de boucherie dans cette scène.", MessageType.Warning); return; }
            var habitant = Object.FindAnyObjectByType<HabitantAffame>();
            var eleveur = b.Eleveur;

            EditorGUILayout.LabelField("La boucherie", EditorStyles.boldLabel);
            var r = EditorGUILayout.GetControlRect(false, 18f);
            EditorGUI.ProgressBar(r, b.Capacite > 0 ? (float)b.Stock / b.Capacite : 0f, $"Stock : {b.Stock} / {b.Capacite} morceaux (commande à {b.seuilCommande} ou moins)");
            EditorGUILayout.LabelField($"Trésorerie : {b.Tresorerie:0} $   ·   vend {b.prixVente} $, achète {b.prixAchat} $ le morceau");
            if (b.Bloque) EditorGUILayout.HelpBox($"BLOQUÉ : rayon vide et trésorerie sous {b.prixAchat} $ (un morceau) : le boucher ne peut pas commander.", MessageType.Warning);
            Ligne("Boucher", b.EtatBoucher, b.Boucher);
            if (habitant) Ligne("Habitant", habitant.Etat, habitant.transform);
            if (eleveur) Ligne("Éleveur", eleveur.Etat, eleveur.transform);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Essai", EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            if (habitant && GUILayout.Button("L'habitant a faim maintenant")) habitant.AFaimMaintenant();
            if (GUILayout.Button("Vider le rayon")) b.EssaiViderRayon();
            EditorGUILayout.EndHorizontal();
            var essai = EssaiBoucherie.Instance;
            if (essai)
            {
                EditorGUILayout.BeginHorizontal();
                GUILayout.Label($"Vitesse : ×{essai.Vitesse:0.#}", GUILayout.Width(90f));
                foreach (float v in new[] { 1f, 3f, 6f }) if (GUILayout.Button($"×{v:0}")) essai.ChangerVitesse(v);
                EditorGUILayout.EndHorizontal();
            }
            EditorGUILayout.LabelField("Journal : Logs/Tests/economie_boucherie.txt", EditorStyles.miniLabel);
        }

        static void Ligne(string qui, string etat, Transform t)
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(qui, GUILayout.Width(70f));
            EditorGUILayout.LabelField(etat);
            if (t && GUILayout.Button("Voir", GUILayout.Width(50f)))
            {
                Selection.activeTransform = t;
                if (SceneView.lastActiveSceneView) SceneView.lastActiveSceneView.FrameSelected();
            }
            EditorGUILayout.EndHorizontal();
        }
    }
}
