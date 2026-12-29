using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Ranch.Editeur
{
    // LA FERME DU PÈRE AU RANCH, L'ABATTOIR À SA PLACE (2026-12-29 ; Docs/Abattoir.md, Docs/Generateurs.md). Benjamin : « on peut pas rentrer dans le truc, il
    // faudrait que tu fasses un peu comme le prototype » ; puis « il n'y a qu'une seule route […] ils pourront jamais venir » : « mets le père à sa ferme, au
    // joueur », « et l'abattoir là-bas, à l'ancienne place du père ». « Ranch > Carte > La ferme du père au ranch, l'abattoir à sa place », copie d'avant :
    //  1. la ferme du père vient au ranch du joueur : sa maison, lui, son pick-up, la grange, le silo, la remise ; le reste (clôture, champ, poulailler, source)
    //     est éteint, pas supprimé ; UNE seule fois ;
    //  2. l'abattoir du sud de la ville s'en va ; la boucherie et l'ancien bureau y restent éteints ;
    //  3. le nouveau, au bout de la route du père : le bâtiment OUVERT du prototype, le grand enclos (26 × 12 m) et son quai, l'employé, qui paye
    //     (AbattoirDirect) ; il est construit dans le sens du plan du parc (ConstructeurParcVente : façade au nord), puis tourné d'un demi-tour (façade au sud,
    //     vers la route) : on entre, on tourne à droite, on avance, on recule tout droit.
    // Relançable : l'abattoir est refait au même endroit, la ferme ne bouge plus.
    public static partial class ConstructeurScene
    {
        const string NomAncienParc = "Parc de vente (ancien : boucherie et bureau)", NomAbattoirCarte = "Abattoir de la carte", NomEnclosCarte = "Enclos de l'abattoir";
        const string NomFermePere = "Ferme du père", NomMaisonPere = "MaisonStanley";
        static readonly Vector3 AncienneFermePere = new Vector3(-10f, 0f, 190f);

        // Le plan de l'abattoir : l'entrée en haut (z -6), la façade à z -27 ; un point du plan « p » est, dans la carte, à « origine - p ».
        static readonly Vector3 OrigineAbattoir = new Vector3(2f, 0f, 169f);
        const float XEntreeAbattoir = 12f, DebutQuai = 0.5f, LongueurLigneQuai = 26f, FondCourAbattoir = -40f, XBatimentAbattoir = 36f;
        const float GaucheCourAbattoir = -41f, DroiteCourAbattoir = 45f;
        static readonly Vector2 CentreEnclosCarte = new Vector2(DebutQuai + 13f, -33f);
        static readonly Rect TourAbattoir = Rect.MinMaxRect(-42.5f, -52f, 46.5f, -5f);

        // La ferme du père au ranch (scène : x, z), autour de la cour plate ; la cabane de John est en (334 ; -674).
        static readonly Vector2 PlaceMaisonPere = new Vector2(317.5f, -673.5f), PlacePere = new Vector2(321f, -665.5f), PlacePickUpPere = new Vector2(311f, -660f);
        static readonly Vector2 PlaceGrangePere = new Vector2(348f, -640f), PlaceSiloPere = new Vector2(359.5f, -650f), PlaceRemisePere = new Vector2(353f, -673f);

        [OutilRanch("Ranch/Carte/La ferme du père au ranch, l'abattoir à sa place (carte principale)")]
        public static void PoserGrandAbattoirCarte()
        {
            if (ArreterLePlayPuis(PoserGrandAbattoirCarte)) return;
            const string Titre = "La ferme du père et l'abattoir";
            var scene = EditorSceneManager.GetActiveScene();
            var terrain = TerrainJeu.Principal;
            string cheminRelief = DossierCarte + "/Relief.asset";
            if (scene.name != "CartePrincipale" || !terrain || AssetDatabase.GetAssetPath(terrain.terrainData) != cheminRelief)
            {
                EditorUtility.DisplayDialog(Titre, "Ouvre la carte principale d'abord.", "OK");
                return;
            }
            // Tout ce qu'il faut, vérifié AVANT de toucher à quoi que ce soit.
            var racines = scene.GetRootGameObjects();
            var ancienParc = racines.FirstOrDefault(o => o.name == NomParcVente && o.activeSelf);
            var dejaLa = racines.FirstOrDefault(o => o.name == NomAbattoirCarte);
            var ranch = GameObject.Find("Lieux")?.transform.Find(NomRanchJoueur);
            var maison = racines.FirstOrDefault(o => o.name == NomMaisonPere && o.activeSelf)?.transform;
            bool demenage = maison && Plat(maison.position - AncienneFermePere) < 60f;
            var pere = racines.Where(o => o.name == "Stanley" && o.activeSelf).OrderBy(o => maison ? Plat(o.transform.position - maison.position) : 0f).FirstOrDefault()?.transform;
            // (les prix : le vendeur de l'ancien parc, pas celui d'un abattoir posé par cet outil)
            var vendeur = Object.FindObjectsByType<Abattoir>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(a => !a.transform.root.GetComponentInChildren<AbattoirCentral>(true))
                .OrderBy(a => Plat(a.transform.position - new Vector3(166f, 0f, -230f))).FirstOrDefault();
            var employe = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Ranch/Prefabs/NPC/PnjEssai_AbattoirReception.prefab");
            var manque = new List<string>();
            void Verifier(bool la, string quoi) { if (!la) manque.Add(quoi); }
            Verifier(ranch, "le ranch du joueur (« Le ranch du joueur : tout poser »)");
            Verifier(maison, "la maison du père");
            Verifier(pere, "le père (Stanley)");
            Verifier(vendeur && vendeur.Reglages, "le vendeur de l'abattoir (ses prix)");
            Verifier(employe, "l'employé de l'abattoir (prefab PnjEssai_AbattoirReception)");
            if (manque.Count > 0)
            {
                Debug.LogError($"{Titre} : il manque {string.Join(", ", manque)} : rien n'est touché.");
                EditorUtility.DisplayDialog(Titre, "Rien n'est touché. Il manque dans la carte :\n\n" + string.Join("\n", manque), "OK");
                return;
            }
            if (!EditorUtility.DisplayDialog(Titre,
                    (demenage
                        ? "La ferme du père vient au ranch : sa maison à côté de ta cabane, lui devant, la grange, le silo, la remise et son pick-up.\n\n" +
                          "L'abattoir quitte le sud de la ville et va à l'ancienne place du père. On peut entrer dans le bâtiment, comme dans le prototype.\n\n" +
                          "Ce qui ne déménage pas (clôture, champ, poulailler et source du père) est éteint, pas supprimé."
                        : "La ferme du père est déjà au ranch, elle ne bouge pas. L'abattoir est refait à neuf, au même endroit.") +
                    "\n\nLa scène est enregistrée. Une copie de la scène et du terrain est faite avant, dans Sauvegardes/.", "C'est parti", "Annuler")) return;
            if (scene.isDirty) EditorSceneManager.SaveScene(scene);
            string copie = SauvegardeAvant.Faire("ferme-pere-abattoir", scene.path, cheminRelief, CheminDonneesArbresZone);
            if (copie == null) { Debug.LogError($"{Titre} : la copie de sécurité a échoué : rien n'est touché."); return; }

            var bilan = new List<string>();
            Vector3 quaiPose;
            try
            {
                if (demenage)
                {
                    EditorUtility.DisplayProgressBar(Titre, "La ferme du père déménage", 0.1f);
                    bilan.Add(DemenagerFermePere(racines, ranch, maison, pere, terrain));
                }
                EditorUtility.DisplayProgressBar(Titre, "L'ancien abattoir s'en va", 0.3f);
                if (ancienParc) bilan.Add(RetirerAncienAbattoir(ancienParc, terrain));
                if (dejaLa) Object.DestroyImmediate(dejaLa);
                EditorUtility.DisplayProgressBar(Titre, "Le sol", 0.45f);
                bilan.Add(AplanirAbattoir(terrain));
                bilan.Add(DegagerAbattoir(terrain));
                Physics.SyncTransforms();
                EditorUtility.DisplayProgressBar(Titre, "La cour, le bâtiment, l'enclos et le quai", 0.65f);
                quaiPose = ConstruireAbattoirCarte(scene, vendeur, employe);
                Physics.SyncTransforms();
                bilan.Add(VerifierRecul());
                foreach (var dessin in Object.FindObjectsByType<HerbeDessinee>(FindObjectsInactive.Include, FindObjectsSortMode.None)) dessin.Rafraichir();
                EditorUtility.SetDirty(terrain.terrainData);
                AssetDatabase.SaveAssets();
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            finally
            {
                solFixeParc = null;
                EditorUtility.ClearProgressBar();
            }
            string texte = $"{Titre} ({DateTime.Now:yyyy-MM-dd HH:mm}) : quai en ({quaiPose.x:0.0} ; {quaiPose.z:0.0}).\n  " +
                           string.Join("\n  ", bilan) + $"\n  Copie d'avant : {copie}/";
            Debug.Log(texte);
            Directory.CreateDirectory("Logs/Tests");
            File.WriteAllText("Logs/Tests/abattoir_carte.txt", texte + "\n", System.Text.Encoding.UTF8);
            var vue = SceneView.lastActiveSceneView;
            if (vue) vue.LookAt(quaiPose, Quaternion.Euler(38f, -35f, 0f), 42f);
            // La partie sauvée remettrait les véhicules à leur ancienne place (il choisit, elle est mise de côté).
            if (demenage) NouvellePartieCarte();
        }

        static float Plat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

        // ───── 1. La ferme du père ─────

        static string DemenagerFermePere(GameObject[] racines, Transform ranch, Transform maison, Transform pere, Terrain terrain)
        {
            Vector3 Pose(Vector2 p) => new Vector3(p.x, terrain.SampleHeight(new Vector3(p.x, 0f, p.y)) + terrain.transform.position.y, p.y);
            var venus = new List<string>();
            var restes = new List<string>();
            var rates = new List<string>();
            GameObject PresDeLa(string nom) => racines.Where(o => o && o.activeSelf && o.name == nom && Plat(o.transform.position - AncienneFermePere) < 40f)
                .OrderBy(o => Plat(o.transform.position - AncienneFermePere)).FirstOrDefault();
            void Eteindre(GameObject o, string quoi) { if (o) { o.SetActive(false); restes.Add(quoi); } }

            // ce qui vient : la porte de la maison vers la route, comme la cabane
            var pickUp = PresDeLa("PickUp4x4");
            var repere = PresDeLa("Repère Ferme de Stanley");
            maison.SetPositionAndRotation(Pose(PlaceMaisonPere), Quaternion.identity);
            venus.Add("sa maison");
            var versJohn = Quaternion.LookRotation(new Vector3(PlaceJohn.x - PlacePere.x, 0f, PlaceJohn.y - PlacePere.y));
            pere.SetPositionAndRotation(Pose(PlacePere), versJohn);
            venus.Add("lui");
            var devantLui = PresDeLa(NomDepartChezStanley);
            if (devantLui) devantLui.transform.SetPositionAndRotation(Pose(PlacePere) + versJohn * Vector3.forward * 4f, versJohn * Quaternion.Euler(0f, 180f, 0f));
            if (pickUp) { pickUp.transform.SetPositionAndRotation(Pose(PlacePickUpPere) + Vector3.up * 0.05f, Quaternion.identity); venus.Add("son pick-up"); } else rates.Add("son pick-up");
            if (repere) repere.transform.position = Pose(PlaceMaisonPere);   // (sa maison sur le téléphone)

            var groupe = ranch.Find(NomFermePere);
            if (!groupe) { groupe = new GameObject(NomFermePere).transform; groupe.SetParent(ranch, true); }
            var champs = ranch.parent.Find(ChampsStanleyCarte.nom);
            foreach (var (nom, quoi, place, cap) in new[]
                     { ("GrangeRouge", "la grange", PlaceGrangePere, 270f), ("SiloFerme", "le silo", PlaceSiloPere, 0f), ("Remise", "la remise", PlaceRemisePere, 0f) })
            {
                var t = champs ? champs.Find(nom) : null;
                if (!t) { rates.Add(quoi); continue; }
                t.SetParent(groupe, true);
                t.SetPositionAndRotation(Pose(place), Quaternion.Euler(0f, cap, 0f));
                venus.Add(quoi);
            }

            // ce qui reste là-bas : éteint (un seul poulailler au ranch, 2026-12-29)
            Eteindre(champs ? champs.gameObject : null, "le champ");
            Eteindre(PresDeLa("ClotureFerme"), "la clôture");
            Eteindre(PresDeLa("PoulaillerPetit"), "le poulailler");
            for (var poule = PresDeLa("Poule"); poule; poule = PresDeLa("Poule")) Eteindre(poule, "une poule");
            Eteindre(PresDeLa("Source"), "la source");
            Eteindre(PresDeLa("ZoneRanch"), "la zone");

            // l'herbe : pas sous les bâtiments, et elle repousse à l'ancienne ferme
            Rect Sous(Vector2 centre, float l, float p) => new Rect(centre.x - l / 2f, centre.y - p / 2f, l, p);
            var dessous = new[]
            {
                Sous(PlaceMaisonPere + new Vector2(0f, 1.2f), 10.5f, 11f), Sous(PlaceGrangePere, 17f, 13f), Sous(PlaceSiloPere, 5f, 5f), Sous(PlaceRemisePere, 9f, 7f), Sous(PlacePickUpPere, 3f, 6f),
            };
            RevoirHerbe(terrain, Rect.MinMaxRect(300f, -685f, 366f, -628f), (p, vide) => !vide && dessous.Any(r => r.Contains(p)) ? -1 : 0);
            RevoirHerbe(terrain, Rect.MinMaxRect(-48f, 174f, 23f, 272f), (_, vide) => vide ? 1 : 0);
            return $"la ferme du père au ranch : {string.Join(", ", venus)}. Éteints à l'ancienne ferme : {string.Join(", ", restes)}." +
                   (rates.Count > 0 ? $" PAS TROUVÉ : {string.Join(", ", rates)}." : "");
        }

        // ───── 2. L'ancien abattoir, au sud de la ville ─────

        // Celui que cet outil avait posé s'en va ; le parc d'avant (boucherie et bureau) est éteint, pas supprimé. L'herbe repousse.
        static string RetirerAncienAbattoir(GameObject parc, Terrain terrain)
        {
            Vector3 origine = parc.transform.position;
            RevoirHerbe(terrain, Rect.MinMaxRect(origine.x - DemiCourParc - 1f, origine.z - 53f, origine.x + DemiCourParc + 1f, origine.z - 6.5f), (_, vide) => vide ? 1 : 0);
            if (parc.GetComponentInChildren<AbattoirCentral>(true))
            {
                Object.DestroyImmediate(parc);
                return "l'abattoir du sud de la ville est retiré, l'herbe y repousse.";
            }
            var noms = new List<string>();
            void Eteindre(GameObject o) { if (o && o.activeSelf) { o.SetActive(false); noms.Add(o.name); } }
            parc.name = NomAncienParc;
            Eteindre(parc);
            var place = Rect.MinMaxRect(origine.x - DemiClotureParc, origine.z - 52f, origine.x + DemiClotureParc, origine.z + ZClotureAvantParc);
            bool Dessus(Vector3 p) => place.Contains(new Vector2(p.x, p.z));
            foreach (var e in Object.FindObjectsByType<EnclosVente>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) if (Dessus(e.transform.position)) Eteindre(e.gameObject);
            foreach (var a in Object.FindObjectsByType<Acheteur>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) if (Dessus(a.transform.position)) Eteindre(a.gameObject);
            return $"au sud de la ville, éteints, pas supprimés : {string.Join(", ", noms)}.";
        }

        // ───── 3. Le nouvel abattoir ─────

        // Un rectangle du plan, dans la carte (x, z) : le demi-tour l'inverse.
        static Rect DansLaCarte(Rect plan) => new Rect(OrigineAbattoir.x - plan.xMax, OrigineAbattoir.z - plan.yMax, plan.width, plan.height);

        // La place à plat, à la hauteur du bout de la route ; en douceur sur les bords, et la route ne bouge pas.
        static string AplanirAbattoir(Terrain terrain)
        {
            var donnees = terrain.terrainData;
            Vector3 o = terrain.transform.position;
            float pas = donnees.size.x / (donnees.heightmapResolution - 1), hMax = donnees.size.y, ecart = 0f;
            const float Raccord = 8f;
            var plat = DansLaCarte(RectPlan(TourAbattoir.xMin - 1f, TourAbattoir.xMax + 1f, ZPelouseParc, TourAbattoir.yMin - 1f));
            float xRoute = OrigineAbattoir.x - XEntreeAbattoir;
            float sol = terrain.SampleHeight(new Vector3(xRoute, 0f, plat.yMin)) + o.y;
            int i0 = Mathf.FloorToInt((plat.xMin - Raccord - o.x) / pas), i1 = Mathf.CeilToInt((plat.xMax + Raccord - o.x) / pas);
            int j0 = Mathf.FloorToInt((plat.yMin - Raccord - o.z) / pas), j1 = Mathf.CeilToInt((plat.yMax + Raccord - o.z) / pas);
            var h = donnees.GetHeights(i0, j0, i1 - i0 + 1, j1 - j0 + 1);
            for (int j = 0; j <= j1 - j0; j++)
                for (int i = 0; i <= i1 - i0; i++)
                {
                    var p = new Vector2(o.x + (i0 + i) * pas, o.z + (j0 + j) * pas);
                    if (p.y < plat.yMin && Mathf.Abs(p.x - xRoute) < 9f) continue;   // (sous la route)
                    float avant = h[j, i] * hMax + o.y, apres = Mathf.Lerp(sol, avant, Lisse(HorsDuCarre(p, plat.center, plat.size / 2f) / Raccord));
                    ecart = Mathf.Max(ecart, Mathf.Abs(apres - avant));
                    h[j, i] = Mathf.Clamp01((apres - o.y) / hMax);
                }
            donnees.SetHeights(i0, j0, h);
            terrain.Flush();
            if (terrain.TryGetComponent(out TerrainCollider collision)) { collision.enabled = false; collision.enabled = true; }   // (TerrainJeu.Sol le lit tout de suite)
            return $"sol à plat ({ecart:0.0} m au plus, au pied de la colline).";
        }

        // Les sapins (dessinés en série), leurs troncs, le paysage et l'herbe : retirés de la place.
        static string DegagerAbattoir(Terrain terrain)
        {
            var place = DansLaCarte(TourAbattoir);
            bool Dessus(Vector3 p) => place.Contains(new Vector2(p.x, p.z));
            int arbres = RetirerArbresParc(terrain, new[] { place }), troncs = 0, objets = 0;
            var donnees = AssetDatabase.LoadAssetAtPath<ForetDesCollinesDonnees>(CheminDonneesArbresZone);
            if (donnees && donnees.sapins != null)
            {
                int avant = donnees.sapins.Length;
                donnees.sapins = donnees.sapins.Where(a => !Dessus(a.pied)).ToArray();
                if (donnees.sapins.Length != avant)
                {
                    arbres += avant - donnees.sapins.Length;
                    EditorUtility.SetDirty(donnees);
                    foreach (var dessin in Object.FindObjectsByType<ForetDesCollines>(FindObjectsInactive.Include, FindObjectsSortMode.None)) dessin.Refaire();
                }
            }
            var collisions = GameObject.Find(RacineCollisionsArbres);
            if (collisions)
                foreach (var c in collisions.GetComponentsInChildren<CapsuleCollider>(true))
                    if (Dessus(c.transform.TransformPoint(c.center))) { Object.DestroyImmediate(c); troncs++; }
            var paysage = GameObject.Find("Paysage");
            if (paysage)
                foreach (Transform t in paysage.transform)
                    if (t.gameObject.activeSelf && Dessus(t.position)) { t.gameObject.SetActive(false); objets++; }
            int herbe = RetirerHerbeParc(terrain, new[]
            {
                DansLaCarte(RectPlan(GaucheCourAbattoir - 0.5f, DroiteCourAbattoir + 0.5f, ZPelouseParc + 0.5f, FondCourAbattoir - 0.5f)),
                DansLaCarte(RectPlan(DebutQuai, DroiteCourAbattoir + 0.5f, FondCourAbattoir, FondCourAbattoir - 6f)),   // (derrière : le parc d'attente, l'entrée des bêtes)
            });
            return $"place dégagée : {arbres} sapin(s), {troncs} tronc(s), {objets} objet(s) du paysage éteints, {herbe} case(s) d'herbe.";
        }

        // Rend la place du quai.
        static Vector3 ConstruireAbattoirCarte(UnityEngine.SceneManagement.Scene scene, Abattoir vendeur, GameObject employe)
        {
            var origine = OrigineAbattoir;
            float sol = TerrainJeu.Sol(origine - new Vector3(XEntreeAbattoir, 0f, -20f), 0f);
            var racine = new GameObject(NomAbattoirCarte).transform;
            racine.position = new Vector3(origine.x, sol, origine.z);
            racine.SetSiblingIndex(0);
            Transform Groupe(string nom)
            {
                var t = new GameObject(nom).transform;
                t.SetParent(racine, false);
                return t;
            }
            solFixeParc = sol;   // (tout se construit à plat dans le sens du plan, puis l'ensemble fait demi-tour)

            // 1. la cour : le goudron du pack jusque devant le quai et l'entrée à pied de l'enclos
            var cour = Groupe(NomCourParc);
            float bordEnclos = DebutQuai + EnclosAbattoir.x, demiBatiment = LocalAbattoir.x / 2f, bordPerron = XBatimentAbattoir - demiBatiment - 0.5f;
            var bornes = RectPlan(GaucheCourAbattoir, DroiteCourAbattoir, ZPelouseParc, FondCourAbattoir);
            var masque = MasqueParc(bornes, new List<Rect>
            {
                RectPlan(GaucheCourAbattoir, DroiteCourAbattoir, ZPelouseParc, ZCourParc),
                RectPlan(GaucheCourAbattoir, DebutQuai, ZCourParc, FondCourAbattoir),
                RectPlan(DebutQuai, bordPerron, ZCourParc, ZFacadesParc),
            });
            DalleMasqueParc(cour, "Goudron", origine, bornes, masque, MateriauKit("M_Road_Plain") ?? MatAsphalte);
            var beton = MateriauKit("M_Road_Concrete") ?? MatBeton;
            var perron = RectPlan(bordPerron, XBatimentAbattoir + demiBatiment + 0.5f, ZCourParc, ZFacadesParc);
            BorduresParc(cour, "Bordures", origine, bornes, masque, new List<Rect>
            {
                RectPlan(XEntreeAbattoir - DemiEntreeParc, XEntreeAbattoir + DemiEntreeParc, ZPelouseParc + 0.3f, ZPelouseParc - 0.3f),   // la route
                RectPlan(perron.xMin + 0.01f, perron.xMax - 0.01f, ZCourParc + 0.3f, ZCourParc - 0.3f),                  // le perron
                RectPlan(bordPerron - 0.3f, bordPerron + 0.3f, ZCourParc, ZFacadesParc),
                RectPlan(DebutQuai, bordEnclos, ZFacadesParc + 0.3f, ZFacadesParc - 0.3f),                               // le devant de l'enclos
                RectPlan(DebutQuai - 0.3f, DebutQuai + 0.3f, ZFacadesParc, ZFacadesParc - EnclosAbattoir.y),             // le quai
            }, beton);
            // les places des clients, à la peinture du pack ; et deux lignes jaunes pour reculer droit jusqu'à la barrière
            var blancs = new AssembleurParc();
            foreach (float sens in new[] { -1f, 1f })
                for (float x = XEntreeAbattoir + sens * (DemiEntreeParc + 1f); x > DebutQuai && x < DroiteCourAbattoir - 1.5f; x += sens * LargeurPlaceParc)
                    blancs.Trait(origine, cour, new Vector2(x, ZPelouseParc - 0.3f), new Vector2(x, ZPlacesParc), 0.12f);
            blancs.Creer(cour, "Places", MateriauKit("M_Road_Solid_White") ?? MateriauExistant("LigneParking", new Color(0.92f, 0.92f, 0.9f)));
            var jaunes = new AssembleurParc();
            foreach (float cote in new[] { -1f, 1f })
                jaunes.Trait(origine, cour, new Vector2(DebutQuai - 0.4f, CentreEnclosCarte.y + cote * 3.1f), new Vector2(DebutQuai - LongueurLigneQuai, CentreEnclosCarte.y + cote * 3.1f), 0.18f);
            jaunes.Creer(cour, "Lignes du quai", MateriauKit("M_Road_Solid_Yellow") ?? MateriauExistant("LigneJaune", new Color(0.95f, 0.75f, 0.1f)));

            // 2. le bâtiment du prototype : on y entre à pied ; sa porte de service, sa chambre froide. Derrière, l'entrée des bêtes se construit au
            //    lancement (ArriereBoutique), aux mêmes matières
            var batiments = Groupe("Batiments");
            var batiment = ConstruireLocalBoucherie(new Materiaux
            {
                murMaison = MatGrisMetal, toitGrange = MateriauExistant("ToitGrangeSombre", new Color(0.25f, 0.22f, 0.2f)), roche = beton,
                boisSombre = MateriauExistant("BoisSombre", new Color(0.33f, 0.21f, 0.12f)), metal = MatNoir,
            }, PointPlanParc(origine, new Vector2(XBatimentAbattoir, ZFacadesParc)), out _, out _, "Slaughterhouse", LocalAbattoir.x, LocalAbattoir.y);
            batiment.rotation = Quaternion.Euler(0f, 180f, 0f);   // (la façade vers l'entrée)
            batiment.SetParent(batiments, true);
            PorteDeServiceAbattoir(batiment, LocalAbattoir.x, LocalAbattoir.y);
            var perrons = new AssembleurParc(2.13f, 1.2f);
            PerronParc(batiments, origine, perron, sol + 0.12f, perrons);   // (le dessus de son plancher)
            perrons.Creer(batiments, "Perrons", MateriauKit("M_Road_Slab") ?? MatBeton, true);

            // 3. la clôture autour, et la place du camion des Hill devant le bâtiment
            var mobilier = Groupe("Mobilier");
            ClotureParc(mobilier, origine, XEntreeAbattoir, MateriauExistant("BoisSombre", new Color(0.3f, 0.22f, 0.16f)), TourAbattoir);
            var camion = new GameObject(NomPlaceCamionHill).transform;
            camion.SetParent(mobilier, false);
            camion.SetPositionAndRotation(PointPlanParc(origine, new Vector2(XBatimentAbattoir, ZCourParc + 6f)), Quaternion.LookRotation(Vector3.left));

            // LE DEMI-TOUR : à partir d'ici, tout est à sa vraie place
            solFixeParc = null;
            racine.rotation = Quaternion.Euler(0f, 180f, 0f);
            Physics.SyncTransforms();
            Vector3 DansLaCour(Vector2 p) { var w = racine.TransformPoint(new Vector3(p.x, 0f, p.y)); w.y = TerrainJeu.Sol(w, sol); return w; }

            // 4. l'enclos des essais et son quai, tourné vers l'est ; sur le goudron, les lignes peintes remplacent son allée de gravier et ses rondins
            var enclos = PoserEnclosVente(NomEnclosCarte, DansLaCour(CentreEnclosCarte), EnclosAbattoir, 36);
            enclos.SetParent(racine, true);
            var quai = enclos.GetComponentInChildren<QuaiLivraison>();
            foreach (var t in quai.GetComponentsInChildren<Transform>().Where(t => t.name == "Allée" || t.name == "Rondin").ToList()) Object.DestroyImmediate(t.gameObject);

            // 5. l'employé, à la barrière, du côté du bouton de la remorque
            var lui = (GameObject)PrefabUtility.InstantiatePrefab(employe, scene);
            lui.name = "Employé de l'abattoir";
            lui.transform.SetParent(racine, true);
            Vector3 poste = enclos.TransformPoint(new Vector3(EnclosAbattoir.x / 2f + 0.9f, 0f, EnclosAbattoir.y / 2f - 0.5f));
            lui.transform.SetPositionAndRotation(new Vector3(poste.x, TerrainJeu.Sol(poste, poste.y), poste.z), Quaternion.LookRotation(quai.transform.forward));

            // 6. ses prix et ses missions : ceux de l'ancien vendeur ; sa place est aussi celle de l'abattoir sur le téléphone
            var prix = Groupe("Abattoir (prix, missions, téléphone)");
            prix.position = quai.transform.position + quai.transform.forward * 3f;
            var acheteur = prix.gameObject.AddComponent<Abattoir>();
            var source = new SerializedObject(vendeur);
            foreach (string champ in new[] { "reglages", "remorque", "menu" })
                if (source.FindProperty(champ)?.objectReferenceValue is Object valeur && valeur) Lier(acheteur, champ, valeur);
            Regler(acheteur, "poidsMin", p => p.floatValue = source.FindProperty("poidsMin").floatValue);
            Regler(acheteur, "nomBoutique", p => p.stringValue = source.FindProperty("nomBoutique").stringValue);

            var central = Groupe("Grand abattoir").gameObject.AddComponent<AbattoirCentral>();
            Lier(central, "enclos", enclos.GetComponent<EnclosVente>());
            Lier(central, "batiment", batiment);
            Lier(central, "receptionniste", lui.transform);
            Lier(central, "acheteur", acheteur);
            return quai.transform.position;
        }

        // Rien de solide sur le chemin du pick-up et de la remorque (l'entrée, le virage, et tout droit jusqu'à la barrière), ni dans la porte du bâtiment.
        static string VerifierRecul()
        {
            var genes = new HashSet<string>();
            foreach (var plan in new[]
                     {
                         RectPlan(GaucheCourAbattoir + 1f, DebutQuai - 0.8f, CentreEnclosCarte.y - 2.6f, CentreEnclosCarte.y + 2.6f),
                         RectPlan(GaucheCourAbattoir + 1f, XEntreeAbattoir + 5f, ZPelouseParc + 2f, ZCourParc + 1f),
                         RectPlan(XBatimentAbattoir - 0.8f, XBatimentAbattoir + 0.8f, ZCourParc, ZFacadesParc - 4f),
                     })
            {
                var zone = DansLaCarte(plan);
                float y = TerrainJeu.Sol(new Vector3(zone.center.x, 0f, zone.center.y), 0f);
                foreach (var c in Physics.OverlapBox(new Vector3(zone.center.x, y + 1.4f, zone.center.y), new Vector3(zone.width / 2f, 1f, zone.height / 2f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
                    if (!(c is TerrainCollider)) genes.Add(c.name);
            }
            if (genes.Count == 0) return "la cour et la porte du bâtiment sont libres : rien ne gêne pour entrer, tourner et reculer.";
            Debug.LogWarning("L'abattoir de la carte : sur le chemin, il y a " + string.Join(", ", genes));
            return "ATTENTION, sur le chemin : " + string.Join(", ", genes);
        }
    }
}
