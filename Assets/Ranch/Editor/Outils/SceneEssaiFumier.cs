using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // LE FUMIER (2026-12-16, Docs/Fumier.md), dans la scène de la négociation : UN pâturage au sud de la rue (niveau 2, 8 places), la fourche et
    // une brouette devant sa barrière, la grange et sa brouette, la source, le pick-up et le van pour livrer Sam. Les prefabs Fourche et
    // TasFumier et la fiche Fumier sont créés une fois, jamais écrasés.
    public static partial class ConstructeurScene
    {
        const string CleFumier = "Ranch.EssaiFumier";

        [OutilRanch("Ranch/Essais/TOUT LANCER : le fumier (santé des bêtes)")]
        static void ToutLancerFumier()
        {
            if (Application.isPlaying && EssaiFumier.Instance)
            {
                FenetreFumier.Ouvrir();
                EssaiFumier.Instance.AllerAuPaturage();
                return;
            }
            if (ApresLePlay(ToutLancerFumier)) return;
            SessionState.SetBool(CleFumier, true);
            ToutLancerNegociation();
            if (!EditorApplication.isPlayingOrWillChangePlaymode) { SessionState.EraseBool(CleFumier); return; }   // (annulé)
            FenetreFumier.Ouvrir();
        }

        [InitializeOnLoadMethod]
        static void SuivreFumier() => EditorApplication.playModeStateChanged += etat =>
        {
            if (etat != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(CleFumier, false)) return;
            SessionState.EraseBool(CleFumier);
            void Attendre()
            {
                if (Application.isPlaying && (!EssaiFumier.Instance || Time.timeSinceLevelLoad < 1.5f)) return;
                EditorApplication.update -= Attendre;
                if (Application.isPlaying) EssaiFumier.Instance.AllerAuPaturage();
            }
            EditorApplication.update += Attendre;
        };

        static Nourriture FicheFumier() =>
            FicheNourriture("Fumier", TypeNourriture.Fumier, QualiteNourriture.Moyenne, 0f, 0f, EffetSante.Neutre, 0f, 100000f, 1f);

        static Nourriture FicheCompost() =>
            FicheNourriture("Compost", TypeNourriture.Compost, QualiteNourriture.Elevee, 0f, 0f, EffetSante.Neutre, 0f, 100000f, 1f);

        // Le bac à compost : trois murs de planches (3 × 2 m), ouvert devant (+Z). Créé une fois, jamais écrasé.
        static GameObject PrefabBacCompost(Materiaux m) => PrefabModele("BacCompost", () =>
        {
            var racine = new GameObject("BacCompost");
            var t = racine.transform;
            Bloc(PrimitiveType.Cube, "Fond", t, new Vector3(0f, 0.015f, 0f), new Vector3(2.9f, 0.03f, 1.9f), MateriauExistant("TerreCompost", new Color(0.3f, 0.23f, 0.15f)), false);
            foreach (float y in new[] { 0.16f, 0.43f, 0.7f })
            {
                Bloc(PrimitiveType.Cube, "Planche", t, new Vector3(0f, y, -0.95f), new Vector3(3f, 0.22f, 0.05f), m.boisSombre, false);
                foreach (float x in new[] { -1.47f, 1.47f })
                    Bloc(PrimitiveType.Cube, "Planche", t, new Vector3(x, y, 0f), new Vector3(0.05f, 0.22f, 1.9f), m.boisSombre, false);
            }
            foreach (float x in new[] { -1.47f, 1.47f })
                foreach (float z in new[] { -0.95f, 0.95f })
                    Bloc(PrimitiveType.Cube, "Poteau", t, new Vector3(x, 0.45f, z), new Vector3(0.12f, 0.9f, 0.12f), m.boisSombre, false);
            void Mur(Vector3 centre, Vector3 taille)
            {
                var c = racine.AddComponent<BoxCollider>();
                c.center = centre;
                c.size = taille;
            }
            Mur(new Vector3(0f, 0.42f, -0.95f), new Vector3(3f, 0.84f, 0.1f));
            Mur(new Vector3(-1.47f, 0.42f, 0f), new Vector3(0.1f, 0.84f, 1.9f));
            Mur(new Vector3(1.47f, 0.42f, 0f), new Vector3(0.1f, 0.84f, 1.9f));
            Mur(new Vector3(0f, 0.2f, 0f), new Vector3(2.8f, 0.4f, 1.6f));      // le tas : on le vise, on ne marche pas dedans

            var tas = new GameObject("Tas").transform;
            tas.SetParent(t, false);
            tas.localPosition = new Vector3(0f, 0.02f, 0f);
            tas.gameObject.AddComponent<MeshFilter>();   // (la forme : FormeFumier, au lancement)
            tas.gameObject.AddComponent<MeshRenderer>().sharedMaterial = MatiereFumier();

            var hasard = new System.Random(7);
            float H(float demi) => ((float)hasard.NextDouble() * 2f - 1f) * demi;
            var brins = new Transform[26];
            for (int i = 0; i < brins.Length; i++)
            {
                brins[i] = new GameObject("Foin").transform;
                brins[i].SetParent(t, false);
                for (int k = 0; k < 4; k++)
                    Bloc(PrimitiveType.Cube, "Brin", brins[i], new Vector3(H(0.06f), 0.02f + k * 0.012f, H(0.06f)), new Vector3(0.34f, 0.018f, 0.03f), m.foin, false)
                        .transform.localRotation = Quaternion.Euler(0f, k * 47f + H(15f), 0f);
            }

            var fumee = new GameObject("Fumee").AddComponent<ParticleSystem>();
            fumee.transform.SetParent(t, false);
            fumee.transform.localPosition = new Vector3(0f, 0.6f, 0f);
            ReglerFumee(fumee, MateriauFumee(), new Color(0.93f, 0.93f, 0.95f, 0.2f), duree: new Vector2(2.8f, 4.2f), taille: new Vector2(0.25f, 0.45f),
                croissance: 3.5f, maximum: 80, bruit: 0.12f, frequenceBruit: 0.5f);
            var principal = fumee.main;
            principal.startSpeed = 0f;
            principal.gravityModifier = 0f;
            principal.playOnAwake = false;
            var forme = fumee.shape;
            forme.enabled = true;
            forme.shapeType = ParticleSystemShapeType.Box;
            forme.scale = new Vector3(1.6f, 0.05f, 0.9f);
            var vitesse = fumee.velocityOverLifetime;
            vitesse.enabled = true;
            vitesse.space = ParticleSystemSimulationSpace.World;
            vitesse.x = new ParticleSystem.MinMaxCurve(0.03f, 0.1f);
            vitesse.y = new ParticleSystem.MinMaxCurve(0.3f, 0.5f);
            vitesse.z = new ParticleSystem.MinMaxCurve(0f, 0.04f);
            var debit = fumee.emission;
            debit.enabled = true;
            debit.rateOverTime = 0f;

            var bac = racine.AddComponent<BacCompost>();
            Lier(bac, "compost", FicheCompost());
            Lier(bac, "tas", tas);
            Lier(bac, "fumee", fumee);
            Regler(bac, "brins", p =>
            {
                p.arraySize = brins.Length;
                for (int i = 0; i < brins.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = brins[i];
            });
            return t;
        }, DossierPaturages);

        // [F5] et [F10] dans la scène d'essai ; le Play repart à neuf (on ne recharge que ce qu'on demande).
        static void ConstruireSauvegardeEssai(ReglagesRanch reglages)
        {
            var s = new GameObject("Sauvegarde").AddComponent<Sauvegarde>();
            Lier(s, "reglages", reglages);
            Lier(s, "joueur", Object.FindAnyObjectByType<Joueur>());
            Lier(s, "grange", Object.FindAnyObjectByType<Grange>());
            Lier(s, "brouette", Object.FindAnyObjectByType<Brouette>());
            Lier(s, "propriete", Object.FindAnyObjectByType<Propriete>());
            Lier(s, "modele", TrouverPrefab("Bovin").GetComponent<Bovin>());
            Lier(s, "interfaceJeu", Object.FindAnyObjectByType<InterfaceJeu>(FindObjectsInactive.Include));
            var fiches = System.Array.ConvertAll(AssetDatabase.FindAssets("t:Nourriture"), g => AssetDatabase.LoadAssetAtPath<Nourriture>(AssetDatabase.GUIDToAssetPath(g)));
            Regler(s, "nourritures", p =>
            {
                p.arraySize = fiches.Length;
                for (int i = 0; i < fiches.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = fiches[i];
            });
            Regler(s, "chargerAuLancement", p => p.boolValue = false);
        }

        static Material MatiereFumier() => MateriauExistant("Fumier", new Color(0.27f, 0.17f, 0.09f));

        static GameObject PrefabTasFumier() => PrefabModele("TasFumier", () =>
        {
            var racine = new GameObject("TasFumier");
            racine.AddComponent<MeshFilter>();   // (la forme : FormeFumier, au lancement)
            racine.AddComponent<MeshRenderer>().sharedMaterial = MatiereFumier();
            var tas = racine.AddComponent<TasFumier>();
            var noir = MateriauExistant("Mouche", new Color(0.05f, 0.05f, 0.06f));
            var mouches = new Transform[4];
            for (int i = 0; i < mouches.Length; i++)
                mouches[i] = Bloc(PrimitiveType.Cube, "Mouche", racine.transform, new Vector3(0f, 1.5f, 0f), Vector3.one * 0.05f, noir, false).transform;
            Regler(tas, "mouches", p =>
            {
                p.arraySize = mouches.Length;
                for (int i = 0; i < mouches.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = mouches[i];
            });
            return racine.transform;
        }, DossierPaturages);

        // La même fourche qu'à la grange, au manche un peu plus long, tenue à deux mains.
        static GameObject PrefabFourche(Materiaux m) => PrefabModele("Fourche", () =>
        {
            var racine = new GameObject("Fourche");
            var t = racine.transform;
            Bloc(PrimitiveType.Cylinder, "Manche", t, new Vector3(0f, 0f, -0.75f), new Vector3(0.04f, 0.75f, 0.04f), m.boisSombre, false)
                .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Bloc(PrimitiveType.Cube, "Traverse", t, Vector3.zero, new Vector3(0.3f, 0.03f, 0.03f), m.metal, false);
            foreach (float x in new[] { -0.12f, -0.04f, 0.04f, 0.12f })
                Bloc(PrimitiveType.Cube, "Dent", t, new Vector3(x, 0f, 0.225f), new Vector3(0.015f, 0.015f, 0.45f), m.metal, false);
            var charge = new GameObject("Charge");
            charge.transform.SetParent(t, false);
            charge.transform.localPosition = new Vector3(0f, 0.01f, 0.24f);
            charge.transform.localScale = new Vector3(0.19f, 0.24f, 0.23f);
            charge.AddComponent<MeshFilter>();
            charge.AddComponent<MeshRenderer>().sharedMaterial = MatiereFumier();
            charge.SetActive(false);
            var prise = racine.AddComponent<BoxCollider>();
            prise.center = new Vector3(0f, 0.03f, -0.52f);
            prise.size = new Vector3(0.34f, 0.14f, 1.96f);
            var fourche = racine.AddComponent<Fourche>();
            Lier(fourche, "prise", prise);
            Lier(fourche, "charge", charge.transform);
            Regler(fourche, "positionEnMain", p => p.vector3Value = new Vector3(0.1f, -0.6f, 1.4f));
            Lier(fourche, "image", Photographier(racine, "Fourche", copie => copie.transform.rotation = Quaternion.Euler(-60f, 35f, 0f)));
            // la main droite au bout du manche, la gauche vers le milieu
            racine.AddComponent<PriseEnMain>().Regler(null, new Vector3(0.05f, -0.03f, -1.38f), new Vector3(-0.04f, 0f, -1.32f), true, new Vector3(-0.05f, -0.03f, -0.98f));
            return t;
        }, "Objets");

        const float DevantPaturageFumier = -8f;   // la ligne de la barrière

        static Transform ConstruirePaturageFumier(Materiaux m, ReglagesRanch reglages, UnityEngine.SceneManagement.Scene scene)
        {
            var foin = AssetDatabase.LoadAssetAtPath<Nourriture>($"{DossierNourritures}/FoinMoyen.asset");
            var fumier = FicheFumier();
            var modeleTas = PrefabTasFumier();
            var modeleFourche = PrefabFourche(m);
            var modeleBac = PrefabBacCompost(m);

            GameObject Poser(GameObject modele, string nom, Vector3 position, float angle)
            {
                if (!modele) { Debug.LogWarning($"Fumier : il manque le prefab pour « {nom} »."); return null; }
                var pose = (GameObject)PrefabUtility.InstantiatePrefab(modele, scene);
                pose.name = nom;
                pose.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, angle, 0f));
                pose.SetActive(true);
                return pose;
            }

            var objet = Poser(TrouverPrefab(NomPrefabTerrain(2)), "Ton pâturage", new Vector3(0f, 0f, DevantPaturageFumier - reglages.Niveau(2).taille.y / 2f), 180f);
            var lieu = objet.AddComponent<FumierPaturage>();
            Lier(lieu, "fumier", fumier);
            // les brins de la carte, dans le pâturage ; la saison et le vent de la carte, pour leurs couleurs et leur mouvement
            var herbe = PrefabHerbeDessinee();
            if (herbe) Lier(objet.GetComponent<HerbePaturage>(), "modele", herbe.GetComponent<HerbeDessinee>());
            Lier(new GameObject("Saison").AddComponent<Saison>(), "reglages", reglages);
            new GameObject("Vent").AddComponent<Vent>();
            Lier(lieu, "modeleTas", modeleTas.GetComponent<TasFumier>());

            // devant la barrière : la fourche et sa brouette (celle du foin reste à la grange)
            Poser(modeleFourche, "Fourche", new Vector3(5.2f, 0.03f, -5.6f), 90f);
            Poser(TrouverPrefab("Lasso"), "Lasso", new Vector3(4.4f, 0.03f, -5.6f), 0f);   // (2026-12-17 ; EssaiNegociation le met dans l'inventaire)
            Poser(TrouverPrefab("Brouette"), "Brouette (fumier)", new Vector3(7.2f, 0f, -4.6f), 180f);

            // le bac à compost, à côté de la barrière, ouvert vers la rue
            Poser(modeleBac, "Bac à compost", new Vector3(-6.2f, 0f, -4.9f), 0f);

            // les deux foins (2026-12-17, Benjamin : « mets les deux qualités de foin ») : une grange n'en garde qu'un, donc deux granges côte à
            // côte, chacune avec sa brouette ; le moyen est jaune, celui de qualité est vert
            void PoserGrange(string nom, Nourriture contenu, float x)
            {
                var objetGrange = Poser(TrouverPrefab("GrangeCompacte"), $"Grange ({nom})", new Vector3(x, 0f, -5f), 0f);
                var grange = objetGrange ? objetGrange.GetComponentInChildren<Grange>(true) : null;
                if (!grange) return;
                if (contenu) Lier(grange, "nourritureDepart", contenu);
                var brouette = grange.EmplacementBrouette ? Poser(TrouverPrefab("Brouette"), $"Brouette ({nom})", grange.EmplacementBrouette.position, 0f) : null;
                if (brouette) brouette.transform.rotation = grange.EmplacementBrouette.rotation;
            }
            PoserGrange("foin moyen", foin, 15f);
            PoserGrange("foin de qualité", AssetDatabase.LoadAssetAtPath<Nourriture>($"{DossierNourritures}/FoinEleve.asset"), 18.6f);
            Poser(TrouverPrefab("Source"), "Source", new Vector3(23f, 0f, -5f), 0f);
            Poser(TrouverPrefab("Seau"), "Seau", new Vector3(21f, 0.02f, -3f), 0f);

            // le pick-up et le van, pour livrer Sam (pas accrochés : [E] sur le van)
            var pickUp = Poser(TrouverPrefab("PickUp4x4"), "Pick-up", new Vector3(-12f, 0.05f, 2f), 90f);
            var van = Poser(TrouverPrefab("Remorque"), "Van à bêtes", new Vector3(-12f, 0.05f, 2f), 90f);
            van.transform.position += Vector3.right * (BoiteVitrine(pickUp).min.x - BoiteVitrine(van).max.x - 0.3f);

            var essai = new GameObject("Essai du fumier").AddComponent<EssaiFumier>();
            Lier(essai, "lieu", lieu);
            if (foin) Lier(essai, "foin", foin);
            Regler(essai, "depart", p => p.vector3Value = new Vector3(2.5f, 0.05f, -2.5f));
            return objet.transform;
        }
    }

    // LE FUMIER EN DIRECT (méthode de debug) : pour Benjamin et Claude, jamais pour le joueur.
    public class FenetreFumier : EditorWindow
    {
        [OutilRanch("Ranch/Essais/Le fumier, en direct")]
        public static void Ouvrir() => GetWindow<FenetreFumier>("Fumier : en direct");

        void OnInspectorUpdate() => Repaint();

        void OnGUI()
        {
            var essai = EssaiFumier.Instance;
            if (!Application.isPlaying || !essai) { EditorGUILayout.HelpBox("Lance « TOUT LANCER : le fumier » : l'état s'affiche ici pendant le Play.", MessageType.Info); return; }
            var lieu = essai.Lieu;
            int n = essai.Betes(out float sante);
            void Barre(float part, string texte) => EditorGUI.ProgressBar(EditorGUILayout.GetControlRect(false, 22f), Mathf.Clamp01(part), texte);

            EditorGUILayout.LabelField(lieu.Salete > 1f ? "TROP SALE : les bêtes perdent de la santé" : lieu.Salete < 0.5f ? "Propre : leur santé remonte" : "Ça se salit : leur santé ne bouge pas", EditorStyles.boldLabel);
            Barre(lieu.Salete / 2f, $"Fumier : {lieu.NombreTas} tas ({lieu.Quantite:0} ; limite {lieu.Limite:0}, au milieu de la barre)");
            Barre(sante / 100f, $"Santé moyenne des {n} bêtes : {sante:0}");
            Barre(lieu.Paturage.Herbe / 100f, $"Herbe : {lieu.Paturage.Herbe:0} / 100" + (lieu.Herbe.Reserve > 0f ? $", encore {lieu.Herbe.Reserve:0} à pousser (fumier)" : ""));
            lieu.Herbe.Comparer(out float ici, out float ailleurs);
            Barre(ici, $"Brins là où tu as épandu : {ici * 100f:0} %");
            Barre(ailleurs, $"Brins ailleurs : {ailleurs * 100f:0} %");
            if (essai.Bac) EditorGUILayout.LabelField($"Bac à compost : {essai.Bac.EnClair}", EditorStyles.boldLabel);
            foreach (var b in Brouette.Toutes)
                if (b) EditorGUILayout.LabelField($"{b.name} : {(b.Contenu.Vide ? "vide" : $"{b.Contenu.quantite:0} / {b.CapacitePlace:0} de {b.Contenu.Nom}")}");

            EditorGUILayout.Space();
            if (GUILayout.Button("M'amener devant le pâturage", GUILayout.Height(28f))) essai.AllerAuPaturage();
            if (GUILayout.Button("SAUVEGARDE : sauver, puis relancer la partie", GUILayout.Height(28f))) essai.SauverEtRecharger();
            // (pour ne pas attendre : le jour ne change qu'en dormant)
            if (Temps.Horloge && GUILayout.Button($"Dormir jusqu'à demain matin (jour {Temps.JourActuel}, {Temps.Horloge.HeureAffichee})", GUILayout.Height(28f))) Temps.Horloge.Dormir();
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("+ 5 tas")) lieu.EssaiSalir(5);
            if (GUILayout.Button("Tout nettoyer")) lieu.EssaiNettoyer();
            if (GUILayout.Button("User l'herbe")) lieu.Paturage.RestaurerHerbe(5f);
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.BeginHorizontal();
            GUILayout.Label("Les bêtes broutent :", GUILayout.Width(130f));
            foreach (var (nom, v) in new[] { ("normal", 1f), ("×5", 5f), ("×15", 15f) })
                if (GUILayout.Toggle(Mathf.Approximately(lieu.Herbe.vitesseEssai, v), nom, "Button")) lieu.Herbe.vitesseEssai = v;
            if (GUILayout.Button("Herbe pleine")) lieu.Paturage.RestaurerHerbe(100f);
            EditorGUILayout.EndHorizontal();
            if (GUILayout.Button("Remplir de fumier la brouette du fumier"))
                foreach (var b in Brouette.Toutes)
                    if (b && b.name.Contains("fumier")) b.Recevoir(lieu.Fumier, b.CapacitePlace, 0f);
            if (essai.Bac)
            {
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("Remplir le bac (fumier + foin)")) essai.Bac.EssaiRemplir();
                if (GUILayout.Button("Finir de chauffer")) essai.Bac.EssaiFinirDeChauffer();
                EditorGUILayout.EndHorizontal();
            }
            var nego = EssaiNegociation.Instance;
            if (nego)
            {
                EditorGUILayout.BeginHorizontal();
                GUILayout.Label($"Vitesse : ×{nego.Vitesse:0.#}", GUILayout.Width(90f));
                foreach (float v in new[] { 1f, 3f, 6f }) if (GUILayout.Button($"×{v:0}")) nego.ChangerVitesse(v);
                EditorGUILayout.EndHorizontal();
            }
            EditorGUILayout.HelpBox("Réglages : « Ton pâturage » : « Fumier Paturage » (heure des tas, ce que le pâturage supporte, herbe rendue) et « Herbe Paturage » (hauteur des brins, vitesse de repousse, ce que mangent les bêtes). Le geste : la Fourche.", MessageType.None);
            if (GUILayout.Button("Voir ces réglages")) Selection.activeGameObject = lieu.gameObject;
            EditorGUILayout.LabelField("Journal : Logs/Tests/fumier.txt", EditorStyles.miniLabel);
        }
    }
}
