using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // LE PÂTURAGE À LA CLÔTURE (2026-12-22, Benjamin : « c'est top, fais-le dans une scène, avec quelques bêtes, que je puisse voir ») : Essais/Cloture.unity,
    // générée. Un pâturage 20 × 16 m, 8 vaches ; dans la clôture du devant, le râtelier et l'abreuvoir ; dehors contre elle, la grosse botte
    // sur son support et la fourche. Puis (« avoir l'ordinateur à côté pour ajouter un pâturage ») ta maison, son PC et ton terrain. Les prefabs TerrainNiveau1…4 ne
    // sont pas touchés : l'essai a les siens, TerrainCloture1…4.
    public static partial class ConstructeurScene
    {
        const string CheminEssaiCloture = "Assets/Ranch/Scenes/Essais/Cloture.unity";
        const int VersionCloture = 14;   // à monter quand la scène générée change

        [OutilRanch("Ranch/Essais/TOUT LANCER : le pâturage à la clôture (bottes de foin)")]
        static void ToutLancerCloture()
        {
            if (Application.isPlaying && EssaiCloture.Instance) { FenetreCloture.Ouvrir(); EssaiCloture.Instance.AllerAuPC(); return; }
            if (ApresLePlay(ToutLancerCloture)) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (File.Exists(CheminEssaiCloture)) EditorSceneManager.OpenScene(CheminEssaiCloture);
            var dedans = Object.FindAnyObjectByType<EssaiCloture>();
            if ((!dedans || dedans.version != VersionCloture) && !ConstruireEssaiCloture()) return;
            FenetreCloture.Ouvrir();
            EditorApplication.EnterPlaymode();
        }

        // LA PANCARTE DU PÂTURAGE (2026-12-23) : la même scène ; au Play, le plus grand pâturage plein de 18 bêtes, John devant sa pancarte.
        [OutilRanch("Ranch/Essais/TOUT LANCER : la pancarte du pâturage (18 bêtes)")]
        static void ToutLancerPancarte()
        {
            if (Application.isPlaying && EssaiCloture.Instance) { EssaiCloture.Instance.StartCoroutine(EssaiCloture.Instance.EssayerPancarte()); return; }
            SessionState.SetBool(EssaiCloture.ClePancarte, true);
            ToutLancerCloture();
        }

        // Le support : un cadre en bois sous un petit toit, ouvert devant (−Z) ; la grosse botte dedans (son maillage : SupportFoin, en jeu, d'après le modèle Blender). Créé une fois,
        // jamais écrasé. 1,8 × 1,35 m au sol, le dos (+Z) contre la clôture.
        static GameObject PrefabSupportFoin(Materiaux m)
        {
            var prefab = PrefabSupportFoinSeul(m);
            bool accroche = prefab.GetComponentInChildren<AccrocheFourche>(true), ficelle = prefab.transform.Find("Nœud unique"), modele = prefab.transform.Find("Botte/De loin 1");
            if (accroche && ficelle && modele) return prefab;
            // (2026-12-22) la place de la fourche, la ficelle à détacher : ajoutées au prefab, le reste n'est pas touché
            string chemin = AssetDatabase.GetAssetPath(prefab);
            using (var edition = new PrefabUtility.EditPrefabContentsScope(chemin))
            {
                if (!accroche) AjouterAccrocheFourche(edition.prefabContentsRoot.transform, m);
                if (!ficelle) AjouterFicelle(edition.prefabContentsRoot.transform, m);
                if (!modele) AjouterModeleBotte(edition.prefabContentsRoot.transform);
            }
            return AssetDatabase.LoadAssetAtPath<GameObject>(chemin);
        }

        // ───── Les pâturages à la clôture : TerrainCloture1…4, faits d'après TerrainNiveau1…4 (qui ne changent pas) ─────
        // (2026-12-22 : ce sont ceux du VRAI JEU, ReglagesRanch.modelesTerrain : monter la version les refait et perd les retouches à la main)

        // à monter quand ils changent : ils sont refaits (2026-12-23 : le 12 × 10 m seul, son support contre la clôture)
        static int VersionPaturageCloture(int niveau) => niveau == 1 ? 3 : 2;
        static string NomPaturageCloture(int niveau) => $"TerrainCloture{niveau}";

        static Paturage[] ModelesPaturageCloture(ReglagesRanch reglages, Materiaux m)
        {
            var modeles = new Paturage[reglages.niveauxTerrain.Length];
            for (int i = 0; i < modeles.Length; i++)
            {
                var prefab = TrouverPrefab(NomPaturageCloture(i + 1));
                var fait = prefab ? prefab.GetComponent<PaturageCloture>() : null;
                if (!fait || fait.version != VersionPaturageCloture(i + 1)) prefab = ConstruirePaturageCloture(i + 1, m);
                modeles[i] = prefab.GetComponent<Paturage>();
            }
            return modeles;
        }

        static GameObject ConstruirePaturageCloture(int niveau, Materiaux m)
        {
            var terrain = (GameObject)PrefabUtility.InstantiatePrefab(TrouverPrefab(NomPrefabTerrain(niveau)));
            PrefabUtility.UnpackPrefabInstance(terrain, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
            terrain.name = NomPaturageCloture(niveau);
            terrain.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var paturage = terrain.GetComponent<Paturage>();
            var cloture = terrain.transform.Find("Cloture");
            Vector2 taille = paturage.Taille;
            float ligne = -taille.y / 2f;

            // le râtelier à gauche de la barrière, l'abreuvoir à droite : à cheval sur la clôture (5 cm vers l'intérieur : ils restent dans sa zone)
            const float demiRatelier = 1.15f, demiAbreuvoir = 1.65f;
            bool petit = taille.x < 16f;   // (12 m : 4 m de clôture de chaque côté de la barrière)
            float xRatelier = petit ? -3.15f : -6f, xAbreuvoir = petit ? 4.25f : 6f;
            void Prendre(Transform bac, string nom, float x, float demi)
            {
                OuvrirClotureDevant(cloture, ligne, x, demi);
                bac.SetParent(Vide(nom, terrain.transform, new Vector3(x, 0f, ligne + 0.05f)), false);
                bac.localPosition = Vector3.zero;
                bac.localRotation = Quaternion.identity;
            }
            Prendre(paturage.Ratelier.transform, "EmplacementRatelier", xRatelier, demiRatelier);
            Prendre(paturage.Abreuvoir.transform, "EmplacementAbreuvoir", xAbreuvoir, demiAbreuvoir);
            var pancarte = terrain.GetComponentInChildren<Pancarte>(true);
            if (petit)
            {
                // sur les 4 m de gauche : le support (1,8 m) puis le râtelier (2,05 m), tout juste ; le coffre passe à droite de la barrière, avant l'abreuvoir (sa place d'avant : PaturageCloture.AncienCoffre)
                var coffre = terrain.transform.Find("EmplacementCoffre");
                if (coffre) coffre.localPosition = new Vector3(2.435f, coffre.localPosition.y, coffre.localPosition.z);
                // la pancarte sur le poteau de la barrière, à hauteur des yeux, au-dessus du battant
                if (pancarte)
                {
                    pancarte.transform.localPosition = new Vector3(2f, 0f, ligne - 0.145f);
                    var panneau = pancarte.transform.Find("Panneau");
                    if (panneau) panneau.localPosition = new Vector3(0f, 1.6f, 0f);
                }
            }
            // ouverte, la barrière glisse devant l'abreuvoir, pas à travers
            foreach (var b in terrain.GetComponentsInChildren<Barriere>(true)) Regler(b, "decalageLateral", p => p.floatValue = 0.6f);

            // le support de la grosse botte, dehors, le dos à la clôture, à gauche du râtelier
            var support = ((GameObject)PrefabUtility.InstantiatePrefab(PrefabSupportFoin(m), terrain.transform)).transform;
            support.name = "Support à foin";
            support.localPosition = new Vector3(petit ? -5.08f : -8.6f, 0f, ligne - 0.87f);
            support.localRotation = Quaternion.identity;

            var enclos = terrain.AddComponent<PaturageCloture>();
            enclos.version = VersionPaturageCloture(niveau);
            // au PC : son rectangle est exactement sa clôture (deux pâturages peuvent la partager) ; le passage devant est gardé par PaturageCloture
            var d = terrain.GetComponent<Deplacable>();
            Regler(d, "centreEmprise", p => p.vector2Value = Vector2.zero);
            Regler(d, "emprise", p => p.vector2Value = taille);
            Lier(d, "image", Photographier(terrain, $"Element pâturage à la clôture {niveau}", cadreAuSol: true));

            var prefab = PrefabUtility.SaveAsPrefabAsset(terrain, $"{DossierPrefabs}/{DossierPaturages}/{terrain.name}.prefab");
            Object.DestroyImmediate(terrain);
            return prefab;
        }

        static Material MatierePaille()
        {
            var paille = MateriauExistant("Paille", Color.white);
            var shader = Shader.Find("Ranch/CouleurSommets");
            if (paille.shader == shader) return paille;
            paille.shader = shader;
            paille.SetColor("_Teinte", Color.white);
            paille.SetFloat("_Lissage", 0.04f);
            paille.SetFloat("_Cull", 0f);   // (un bout relevé se voit aussi par-dessous)
            EditorUtility.SetDirty(paille);
            return paille;
        }

        // Un tas de foin en paille (FormePaille) ; avec plusieurs seuils, une version allégée de loin.
        static FormePaille AjouterPaille(Transform parent, string nom, Vector3 position, string fichier, params float[] seuils)
        {
            string chemin = $"Assets/Ranch/Modeles/Foin/{fichier}.bytes";
            AssetDatabase.ImportAsset(chemin);
            var modele = AssetDatabase.LoadAssetAtPath<TextAsset>(chemin);
            if (!modele) { Debug.LogError($"Foin : modèle introuvable ({chemin})."); return null; }
            var t = Vide(nom, parent, position);
            var filtres = new Object[seuils.Length];
            var niveaux = new LOD[seuils.Length];
            for (int i = 0; i < seuils.Length; i++)
            {
                var o = Vide(i == 0 ? "De près" : "De loin", t, Vector3.zero).gameObject;
                filtres[i] = o.AddComponent<MeshFilter>();
                var rendu = o.AddComponent<MeshRenderer>();
                rendu.sharedMaterial = MatierePaille();
                niveaux[i] = new LOD(seuils[i], new Renderer[] { rendu });
            }
            if (seuils.Length > 1)
            {
                var groupe = t.gameObject.AddComponent<LODGroup>();
                groupe.SetLODs(niveaux);
                groupe.localReferencePoint = new Vector3(0f, 0.2f, 0f);
                groupe.size = 2f;
            }
            var paille = t.gameObject.AddComponent<FormePaille>();
            Lier(paille, "modele", modele);
            Regler(paille, "niveaux", p =>
            {
                p.arraySize = filtres.Length;
                for (int i = 0; i < filtres.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = filtres[i];
            });
            t.gameObject.SetActive(false);
            return paille;
        }

        // Le foin sur les dents : ajouté au prefab de la fourche ; sa motte de fumier n'est pas touchée.
        static GameObject PrefabFourcheAvecFoin(Materiaux m)
        {
            var prefab = PrefabFourche(m);
            if (prefab.transform.Find("Charge de foin")) return prefab;
            string chemin = AssetDatabase.GetAssetPath(prefab);
            using (var edition = new PrefabUtility.EditPrefabContentsScope(chemin))
            {
                var racine = edition.prefabContentsRoot.transform;
                var paille = AjouterPaille(racine, "Charge de foin", new Vector3(0f, 0.01f, 0.26f), "Fourchee", 0f);
                if (paille) Lier(racine.GetComponent<Fourche>(), "chargeFoin", paille);
            }
            return AssetDatabase.LoadAssetAtPath<GameObject>(chemin);
        }

        // Le modèle de la botte (Blender, Paturage.blend, foin.py : exporter()) à la place des blocs : son fichier, sa matière (couleurs dans les sommets), ses versions de loin.
        static void AjouterModeleBotte(Transform support)
        {
            const string chemin = "Assets/Ranch/Modeles/Foin/BotteFoin.bytes";
            AssetDatabase.ImportAsset(chemin);
            var modele = AssetDatabase.LoadAssetAtPath<TextAsset>(chemin);
            if (!modele) { Debug.LogError($"Grosse botte : modèle introuvable ({chemin})."); return; }
            var paille = MatierePaille();
            var botte = support.Find("Botte");
            var pres = botte.GetComponent<MeshRenderer>();
            pres.sharedMaterials = new[] { paille };
            var filtres = new Object[2];
            var niveaux = new LOD[3];
            niveaux[0] = new LOD(0.065f, new Renderer[] { pres });
            for (int i = 0; i < 2; i++)
            {
                var t = Vide($"De loin {i + 1}", botte, Vector3.zero);
                filtres[i] = t.gameObject.AddComponent<MeshFilter>();
                var rendu = t.gameObject.AddComponent<MeshRenderer>();
                rendu.sharedMaterial = paille;
                niveaux[i + 1] = new LOD(i == 0 ? 0.029f : 0.004f, new Renderer[] { rendu });
            }
            var groupe = botte.gameObject.AddComponent<LODGroup>();
            groupe.SetLODs(niveaux);
            groupe.localReferencePoint = new Vector3(0f, 0.55f, 0f);
            groupe.size = 1.5f;
            var foin = support.GetComponent<SupportFoin>();
            Lier(foin, "modele", modele);
            Regler(foin, "deLoin", p =>
            {
                p.arraySize = filtres.Length;
                for (int i = 0; i < filtres.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = filtres[i];
            });
        }

        // La ficelle d'une botte neuve (FicelleBotte), dans le repère de la botte, et le mini-jeu qui la dénoue ; les versions d'avant s'en vont.
        static void AjouterFicelle(Transform support, Materiaux m)
        {
            foreach (var ancienne in support.GetComponentsInChildren<FicelleBotte>(true)) Object.DestroyImmediate(ancienne.gameObject);
            foreach (var nom in new[] { "Ficelles", "Brins", "Nœuds", "Nœuds du dessus", "Nœud unique" })
                if (support.Find(nom) is Transform ancien && ancien) Object.DestroyImmediate(ancien.gameObject);
            var foin = support.GetComponent<SupportFoin>();
            var botte = support.Find("Botte");
            var corde = MateriauExistant("Ficelle", new Color(0.55f, 0.36f, 0.16f));
            LineRenderer Trait(GameObject o)
            {
                var l = o.AddComponent<LineRenderer>();
                l.sharedMaterial = corde;
                l.useWorldSpace = false;
                l.widthMultiplier = 0.032f;
                l.numCornerVertices = 2;
                l.numCapVertices = 2;
                l.generateLightingData = true;
                return l;
            }
            var f = Vide("Ficelle", botte, Vector3.zero);
            var ligne = Trait(f.gameObject);
            var noeud = Trait(Vide("Nœud", f, Vector3.zero).gameObject);
            var coeur = Bloc(PrimitiveType.Cube, "Cœur du nœud", f, Vector3.zero, new Vector3(0.07f, 0.06f, 0.055f), corde, false).transform;
            coeur.localRotation = Quaternion.Euler(0f, 45f, 0f);
            // ce qu'on regarde : une bande large autour d'elle, un peu plus que la botte
            var zone = f.gameObject.AddComponent<BoxCollider>();
            zone.center = new Vector3(0f, 0.55f, 0f);
            zone.size = new Vector3(0.6f, 1.16f, 1.16f);
            var ficelle = f.gameObject.AddComponent<FicelleBotte>();
            Lier(ficelle, "support", foin);
            Lier(ficelle, "ligne", ligne);
            Lier(ficelle, "noeud", noeud);
            Lier(ficelle, "coeur", coeur);
            Lier(ficelle, "zone", zone);
            var jeu = Vide("Nœud unique", support, Vector3.zero).gameObject.AddComponent<MiniJeuFicelle>();
            Lier(jeu, "reglages", ChargerOuCreerReglages());
            Lier(jeu, "ficelle", ficelle);
            Lier(foin, "ficelle", ficelle);
            Lier(foin, "noeud", jeu);
        }

        // Deux chevilles sur le poteau de droite, sous la traverse de la fourche ; la zone à regarder pour l'y remettre.
        static void AjouterAccrocheFourche(Transform support, Materiaux m)
        {
            var t = Vide("Accroche de la fourche", support, new Vector3(0.84f, 0f, -0.62f));
            foreach (float x in new[] { -0.08f, 0.08f })
                Bloc(PrimitiveType.Cube, "Cheville", t, new Vector3(x, 1.515f, -0.11f), new Vector3(0.03f, 0.03f, 0.16f), m.metal, false);
            Bloc(PrimitiveType.Cube, "Planchette", t, new Vector3(0f, 1.515f, -0.045f), new Vector3(0.28f, 0.1f, 0.05f), m.boisRatelier, false);
            var place = Vide("Place", t, new Vector3(0f, 1.55f, -0.13f));
            place.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var zone = t.gameObject.AddComponent<BoxCollider>();
            zone.center = new Vector3(0.02f, 1.3f, -0.08f);
            zone.size = new Vector3(0.34f, 1.5f, 0.2f);
            var accroche = t.gameObject.AddComponent<AccrocheFourche>();
            Lier(accroche, "place", place);
            Lier(accroche, "zone", zone);
        }

        static GameObject PrefabSupportFoinSeul(Materiaux m) => PrefabModele("SupportFoin", () =>
        {
            var t = new GameObject("SupportFoin").transform;
            const float x0 = 0.84f, z0 = 0.62f;
            foreach (float x in new[] { -x0, x0 })
            {
                Bloc(PrimitiveType.Cube, "Poteau", t, new Vector3(x, 1.15f, -z0), new Vector3(0.12f, 2.3f, 0.12f), m.boisSombre);
                Bloc(PrimitiveType.Cube, "Poteau", t, new Vector3(x, 1f, z0), new Vector3(0.12f, 2f, 0.12f), m.boisSombre);
                foreach (float y in new[] { 0.4f, 0.75f }) Bloc(PrimitiveType.Cube, "Côté", t, new Vector3(x, y, 0f), new Vector3(0.05f, 0.14f, 2f * z0), m.boisRatelier);
            }
            foreach (float y in new[] { 0.4f, 0.75f }) Bloc(PrimitiveType.Cube, "Dos", t, new Vector3(0f, y, z0), new Vector3(2f * x0, 0.14f, 0.05f), m.boisRatelier);
            // le plancher à claire-voie : vide, on voit qu'il attend une botte
            for (int i = 0; i < 6; i++) Bloc(PrimitiveType.Cube, "Plancher", t, new Vector3(0f, 0.14f, -0.5f + i * 0.2f), new Vector3(2f * x0, 0.05f, 0.13f), m.boisRatelier);
            foreach (float x in new[] { -0.6f, 0.6f }) Bloc(PrimitiveType.Cube, "Chevron", t, new Vector3(x, 0.06f, 0f), new Vector3(0.12f, 0.12f, 2f * z0), m.boisSombre);
            Bloc(PrimitiveType.Cube, "Toit", t, new Vector3(0f, 2.2f, 0f), new Vector3(2.05f, 0.06f, 1.7f), m.toitGrange).transform.localRotation = Quaternion.Euler(13.6f, 0f, 0f)   /* plus haut devant */;

            var botte = Vide("Botte", t, new Vector3(0f, 0.165f, 0f));
            var filtre = botte.gameObject.AddComponent<MeshFilter>();
            botte.gameObject.AddComponent<MeshRenderer>().sharedMaterials = new[] { m.foin, m.foin, m.foin };
            botte.gameObject.AddComponent<MeshCollider>();
            var support = t.gameObject.AddComponent<SupportFoin>();
            Lier(support, "foin", AssetDatabase.LoadAssetAtPath<Nourriture>($"{DossierNourritures}/FoinMoyen.asset"));
            Lier(support, "botte", filtre);
            return t;
        }, DossierPaturages);

        // Ouvre la clôture du devant (z = ligne) entre x − demi et x + demi : ses lisses s'arrêtent là, un poteau de chaque côté.
        static void OuvrirClotureDevant(Transform cloture, float ligne, float x, float demi)
        {
            var pieces = new System.Collections.Generic.List<Transform>();
            foreach (Transform p in cloture) if (Mathf.Abs(p.localPosition.z - ligne) < 0.05f) pieces.Add(p);
            Transform modele = null;
            foreach (var p in pieces)
            {
                Vector3 l = p.localPosition;
                if (p.name == "Lisse")
                {
                    float longueur = p.localScale.z, a = l.x - longueur / 2f, b = l.x + longueur / 2f;
                    if (b <= x - demi || a >= x + demi) continue;
                    foreach (var (debut, fin) in new[] { (a, x - demi), (x + demi, b) })
                    {
                        if (fin - debut < 0.05f) continue;
                        var morceau = Object.Instantiate(p.gameObject, cloture).transform;
                        morceau.name = "Lisse";
                        morceau.localPosition = new Vector3((debut + fin) / 2f, l.y, l.z);
                        var e = p.localScale;
                        e.z = fin - debut;
                        morceau.localScale = e;
                    }
                    Object.DestroyImmediate(p.gameObject);
                }
                else if (p.name == "Poteau")
                {
                    if (!modele) modele = Object.Instantiate(p.gameObject, cloture).transform;
                    if (Mathf.Abs(l.x - x) < demi + 0.2f) Object.DestroyImmediate(p.gameObject);
                }
            }
            if (!modele) { Debug.LogWarning("Clôture : aucun poteau trouvé sur le devant."); return; }
            foreach (float cote in new[] { -1f, 1f })
            {
                var poteau = Object.Instantiate(modele.gameObject, cloture).transform;
                poteau.name = "Poteau";
                poteau.localPosition = new Vector3(x + cote * demi, modele.localPosition.y, ligne);
            }
            Object.DestroyImmediate(modele.gameObject);
        }

        static bool ConstruireEssaiCloture()
        {
            foreach (var nom in new[] { "Vache", NomPrefabTerrain(1), NomPrefabTerrain(2), NomPrefabTerrain(3), NomPrefabTerrain(4), "Source", "Seau", NomMaisonDepart })
                if (!TrouverPrefab(nom)) { Debug.LogError($"Clôture : il manque le prefab {nom}."); return false; }
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var reglages = ChargerOuCreerReglages();
            var m = CreerMateriaux();
            ConstruireEnvironnement(m, m.prairie);   // 100 × 100 m
            var temps = new GameObject("Temps").AddComponent<Temps>();
            Lier(temps, "reglages", reglages);
            ConstruireJourNuit(reglages, temps);
            // John dehors, face à la clôture du devant (z = 0)
            var depart = new Vector3(-6.8f, 0.05f, -5f);
            ConstruireJoueur(m, reglages, depart, out _, out var mains, out var interaction);
            var interfaceJeu = ConstruireInterface(reglages, out var canvas);
            ConstruireInventaireJoueur(m, reglages, canvas, mains, interfaceJeu);
            ConstruirePoseObjets(m, reglages, mains, interfaceJeu, interaction);
            Lier(interaction, "interfaceJeu", interfaceJeu);
            ConstruireAffichageHeure(temps);

            // le pâturage, son devant sur z = 0 (la barrière au milieu)
            float ligne = -reglages.Niveau(2).taille.y / 2f;
            var modeles = ModelesPaturageCloture(reglages, m);
            var terrain = (GameObject)PrefabUtility.InstantiatePrefab(modeles[1].gameObject, scene);
            terrain.name = "Le pâturage";
            terrain.transform.position = new Vector3(0f, 0f, -ligne);
            var paturage = terrain.GetComponent<Paturage>();
            var abreuvoir = paturage.Abreuvoir;
            Regler(abreuvoir, "remplirAuDepart", p => p.boolValue = true);
            Regler(abreuvoir, "remplissageDepart", p => p.floatValue = 0.5f);

            var support = terrain.GetComponent<PaturageCloture>().Support;
            var fourche = (GameObject)PrefabUtility.InstantiatePrefab(PrefabFourcheAvecFoin(m), scene);
            fourche.name = "Fourche";
            fourche.transform.SetPositionAndRotation(support.transform.TransformPoint(new Vector3(0.84f, 1.55f, -0.75f)), Quaternion.Euler(-90f, 0f, 0f));

            // l'eau : la source et le seau, à droite, hors du passage devant les clôtures
            var placeSource = new Vector3(9f, 0f, -8.5f);
            foreach (var (nom, p) in new[] { ("Source", placeSource), ("Seau", new Vector3(6.5f, 0.02f, -7.5f)) })
            {
                var o = (GameObject)PrefabUtility.InstantiatePrefab(TrouverPrefab(nom), scene);
                o.transform.position = p;
                o.SetActive(true);
                if (nom == "Source") RendreDeplacableSiBesoin(o, "la source", "L'eau du ranch : remplis-y tes seaux et tes bonbonnes.");
            }

            // ton terrain (86 × 59,5 m), les modèles à poser, et ta maison avec son PC, la porte vers le pâturage
            var zone = ConstruireZoneRanch(m, new Vector3(0f, 0f, 15.25f), new Vector2(86f, 59.5f), false, "Zone de ton terrain");
            Regler(zone, "nom", p => p.stringValue = "Ton terrain");
            var propriete = new GameObject("Propriete").AddComponent<Propriete>();
            Lier(propriete, "reglages", reglages);
            Regler(propriete, "modelesTerrain", p =>
            {
                p.arraySize = modeles.Length;
                for (int i = 0; i < modeles.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = modeles[i];
            });
            var maison = (GameObject)PrefabUtility.InstantiatePrefab(TrouverPrefab(NomMaisonDepart), scene);
            maison.name = "Ta maison";
            maison.transform.position = new Vector3(-16f, 0f, -9.5f);
            RendreDeplacableSiBesoin(maison, "la maison", "Ta maison, avec le PC pour organiser le ranch.");
            var pc = maison.GetComponentInChildren<PosteDeGestion>(true);
            if (!pc) { Debug.LogError("Clôture : la maison n'a pas de PC."); return false; }
            Lier(pc, "zone", zone);
            Lier(pc, "propriete", propriete);
            Regler(pc, "limitesHauteur", p => p.vector2Value = new Vector2(20f, 170f));
            ConstruireInventairePC(new Carte { canvas = canvas.transform.root, poste = pc });
            var lit = maison.GetComponentInChildren<Lit>(true);
            if (lit) BrancherLit(lit, temps, ConstruireMenuBilan(reglages));
            BrancherClicsInterface();
            var essai = new GameObject("Essai de la clôture").AddComponent<EssaiCloture>();
            essai.version = VersionCloture;
            Lier(essai, "paturage", paturage);
            Lier(essai, "abreuvoir", abreuvoir);
            Lier(essai, "modeleVache", TrouverPrefab("Vache").GetComponent<Bovin>());
            Lier(essai, "support", support);
            Regler(essai, "depart", p => p.vector3Value = depart);
            Lier(essai, "zone", zone);
            // debout à gauche de la chaise, l'écran devant lui
            Vector3 devantPC = pc.transform.position + new Vector3(-0.65f, 0f, 1.15f), versEcran = pc.transform.position - devantPC;
            devantPC.y = 0.05f;
            Regler(essai, "departPC", p => p.vector3Value = devantPC);
            Regler(essai, "regardPC", p => p.vector3Value = new Vector3(versEcran.x, -0.35f, versEcran.z));

            Physics.SyncTransforms();
            foreach (var p in new[] { depart, devantPC, placeSource, new Vector3(-42f, 0f, -14f), new Vector3(42f, 0f, 44f), terrain.transform.position })
                if (!Physics.Raycast(p + Vector3.up * 5f, Vector3.down, 20f)) Debug.LogWarning($"Clôture : pas de sol en {p} !");
            EditorSceneManager.SaveScene(scene, CheminEssaiCloture);
            Debug.Log($"Scène de la clôture : {CheminEssaiCloture}.");
            return true;
        }
    }

    // LA CLÔTURE EN DIRECT (méthode de debug) : pour Benjamin et Claude, jamais pour le joueur.
    public class FenetreCloture : EditorWindow
    {
        public static void Ouvrir() => GetWindow<FenetreCloture>("Clôture : en direct");

        void OnInspectorUpdate() => Repaint();

        void OnGUI()
        {
            var e = EssaiCloture.Instance;
            if (!Application.isPlaying || !e) { EditorGUILayout.HelpBox("Lance « TOUT LANCER : le pâturage à la clôture » : l'état s'affiche ici pendant le Play.", MessageType.Info); return; }
            void Barre(float part, string texte) => EditorGUI.ProgressBar(EditorGUILayout.GetControlRect(false, 22f), Mathf.Clamp01(part), texte);
            EditorGUILayout.LabelField(!e.Fourche ? "John n'a pas la fourche en main" : e.Fourche.Vide ? "Fourche vide" : $"Fourche chargée : {e.Fourche.Quantite:0} kg", EditorStyles.boldLabel);
            Barre(e.Support.Quantite / e.Support.PoidsBotte, $"Grosse botte : {e.Support.Quantite:0} / {e.Support.PoidsBotte:0} kg{(e.Support.Ficelee ? ", ficelée" : "")}");
            var r = e.Ratelier;
            Barre(r.Contenu.quantite / r.CapacitePlace, $"Râtelier : {r.Contenu.quantite:0.0} / {r.CapacitePlace:0} kg, {e.AuFoin} vaches mangent, {e.VersLeFoin} y vont");
            Barre(e.Abreuvoir.Niveau, $"Abreuvoir : {e.Abreuvoir.Eau:0} / {e.Abreuvoir.Capacite:0} L, {e.ALEau} vaches boivent");
            if (e.Dehors > 0) EditorGUILayout.HelpBox($"{e.Dehors} vache(s) hors du pâturage !", MessageType.Warning);
            EditorGUILayout.Space();
            var vue = VuePaturage.Ouverte;
            if (vue) EditorGUILayout.HelpBox($"PANCARTE OUVERTE : {vue.Etiquettes} étiquettes, {vue.Chevauchements} qui se touchent, la plus écartée à {vue.PlusLoin:0} de sa place", vue.Chevauchements > 0 ? MessageType.Warning : MessageType.Info);
            if (GUILayout.Button("La pancarte : le grand pâturage avec 18 bêtes", GUILayout.Height(28f))) e.StartCoroutine(e.EssayerPancarte());
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("M'amener au PC", GUILayout.Height(28f))) e.AllerAuPC();
            if (GUILayout.Button("M'amener devant la clôture", GUILayout.Height(28f))) e.Aller();
            EditorGUILayout.EndHorizontal();
            if (GUILayout.Button($"Remettre les 4 pâturages au stock du PC ({e.AuStock} y attendent)")) e.RemplirLeStock();
            EditorGUILayout.HelpBox(PaturageCloture.Resume().Replace(" ; ", "\n"), MessageType.None);
            if (GUILayout.Button("Elles ont faim maintenant", GUILayout.Height(28f))) e.DonnerFaim();
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Nouvelle grosse botte")) e.NouvelleBotte();
            if (GUILayout.Button("Vider le râtelier")) e.ViderRatelier();
            if (GUILayout.Button("Vider l'abreuvoir")) e.ViderAbreuvoir();
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.BeginHorizontal();
            GUILayout.Label($"Vitesse : ×{e.Vitesse:0}", GUILayout.Width(90f));
            foreach (float v in new[] { 1f, 3f, 6f }) if (GUILayout.Button($"×{v:0}")) e.ChangerVitesse(v);
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.LabelField("Journal : Logs/Tests/cloture.txt", EditorStyles.miniLabel);
        }
    }
}
