using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // LE RANCH DANS LA FORÊT (2026-12-29, Docs/RanchForet.md ; Benjamin : « on va partir sur cet essai ») : Essais/RanchForet.unity, générée. Un seul ranch clôturé de
    // 60 × 60 m en 9 morceaux de 20 m : celui de l'entrée est ouvert (cabane et PC, petit poulailler, garde-manger, tas de bois, cheval), les 8 autres sont en forêt.
    // La carte principale n'est pas touchée.
    public static partial class ConstructeurScene
    {
        const string CheminRanchForet = "Assets/Ranch/Scenes/Essais/RanchForet.unity";
        const int VersionRanchForet = 1;   // à monter quand la scène générée change
        const string DossierConstructions = "Assets/Ranch/Constructions", DossierBois = "Exterieur/Bois";
        const float CoteMorceau = 20f;

        [OutilRanch("Ranch/Essais/TOUT LANCER : le ranch dans la forêt")]
        static void ToutLancerRanchForet() => LancerRanchForet(0);

        [OutilRanch("Ranch/Essais/Le ranch dans la forêt : voir l'évolution du début à la fin")]
        static void VoirEvolutionRanchForet() => LancerRanchForet(EssaiRanchForet.Film);

        [OutilRanch("Ranch/Essais/Refaire la scène du ranch dans la forêt")]
        static void RefaireRanchForet()
        {
            if (ApresLePlay(RefaireRanchForet)) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            ConstruireRanchForet();
        }

        // En jeu dans la scène : tout de suite. Sinon la scène s'ouvre (la première fois elle se fabrique) et le Play part à cette étape.
        internal static void LancerRanchForet(int etape)
        {
            FenetreEtapes.OuvrirSur(NomMecaniqueForet);
            var essai = EssaiRanchForet.Instance;
            if (Application.isPlaying && essai)
            {
                if (etape == EssaiRanchForet.Film) essai.VoirLEvolution();
                else essai.Aller(etape);
                return;
            }
            if (ApresLePlay(() => LancerRanchForet(etape))) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (File.Exists(CheminRanchForet)) EditorSceneManager.OpenScene(CheminRanchForet);
            var dedans = Object.FindAnyObjectByType<EssaiRanchForet>();
            if ((!dedans || dedans.version != VersionRanchForet) && !ConstruireRanchForet()) return;
            SessionState.SetInt(EssaiRanchForet.CleEtape, etape);
            EditorApplication.EnterPlaymode();
        }

        internal const string NomMecaniqueForet = "Le ranch dans la forêt";

        // ───── La scène ─────

        static bool ConstruireRanchForet()
        {
            foreach (var nom in new[] { NomMaisonDepart, "PoulaillerPetit", PrefabOuvrier, "Panier", "Seau", "SacGraines10kg", "Lasso", "Oeuf",
                         "Sapin_Dense_Grand", "Sapin_Ouvert_Grand", "Sapin_Dense_Petit", "Sapin_Ouvert_Petit" })
                if (!TrouverPrefab(nom)) { Debug.LogError($"Ranch dans la forêt : il manque le prefab {nom}."); return false; }
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var reglages = ChargerOuCreerReglages();
            var m = CreerMateriaux();
            CreerDossier($"{DossierPrefabs}/Exterieur", "Bois");   // (PrefabModele ne crée qu'un niveau de dossier)
            var foretReglages = ReglagesDeLaForet();
            if (!foretReglages) return false;

            ConstruireEnvironnement(m, m.prairie);   // 100 × 100 m
            // plus loin, la forêt continue (un sol sombre, sans collision)
            Bloc(PrimitiveType.Plane, "Au loin", null, new Vector3(0f, -0.06f, 0f), new Vector3(60f, 1f, 60f), MateriauExistant("SolForetLoin", new Color(0.2f, 0.27f, 0.15f)), false);
            var temps = new GameObject("Temps").AddComponent<Temps>();
            Lier(temps, "reglages", reglages);
            ConstruireJourNuit(reglages, temps);

            var depart = new Vector3(0f, 0.05f, -27.2f);
            ConstruireJoueur(m, reglages, depart, out _, out var mains, out var interaction);
            var interfaceJeu = ConstruireInterface(reglages, out var canvas);
            ConstruireInventaireJoueur(m, reglages, canvas, mains, interfaceJeu);
            ConstruirePoseObjets(m, reglages, mains, interfaceJeu, interaction);
            Lier(interaction, "interfaceJeu", interfaceJeu);
            ConstruireAffichageHeure(temps);

            var ranch = PoserLeRanchEnForet(m, scene, foretReglages);
            if (ranch == null) return false;
            BrancherLaCabane(ranch, canvas.transform, temps, reglages);
            BrancherClicsInterface();

            var essai = new GameObject("Essai du ranch dans la forêt").AddComponent<EssaiRanchForet>();
            essai.version = VersionRanchForet;
            Lier(essai, "foret", ranch.foret);
            Lier(essai, "poulailler", ranch.poulailler);
            Lier(essai, "modelePanier", TrouverPrefab("Panier").GetComponent<Panier>());
            Lier(essai, "modeleSeau", TrouverPrefab("Seau").GetComponent<Recipient>());
            Lier(essai, "modeleSac", TrouverPrefab("SacGraines10kg").GetComponent<SacGraines>());
            Lier(essai, "lasso", ranch.lasso);
            var placeCheval = Vide("Place du cheval", ranch.racine, new Vector3(-6.5f, 0.05f, -24.5f));
            placeCheval.localRotation = Quaternion.Euler(0f, 60f, 0f);
            Lier(essai, "placeCheval", placeCheval);
            Regler(essai, "depart", p => p.vector3Value = depart);
            Regler(essai, "ordre", p =>
            {
                p.arraySize = ranch.ordre.Count;
                for (int i = 0; i < ranch.ordre.Count; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = ranch.ordre[i];
            });
            Lier(essai, "logement", foretReglages.constructions[0]);
            Lier(essai, "poulaillerDePlus", foretReglages.constructions[1]);
            Lier(essai, "chalet", foretReglages.constructions[2]);
            Regler(essai, "placeLogement", p => p.vector3Value = new Vector3(-20f, 0f, -20f));
            Regler(essai, "placePoulailler", p => p.vector3Value = new Vector3(16f, 0f, -14f));
            Regler(essai, "placeChalet", p => p.vector3Value = new Vector3(0f, 0f, 2f));
            Regler(essai, "departPC", p => p.vector3Value = ranch.devantPC);
            Regler(essai, "regardPC", p => p.vector3Value = ranch.regardPC);

            Physics.SyncTransforms();
            foreach (var p in new[] { depart, ranch.devantPC, new Vector3(-30f, 0f, -30f), new Vector3(30f, 0f, 30f), new Vector3(0f, 0f, -45f), Vector3.zero })
                if (!Physics.Raycast(p + Vector3.up * 12f, Vector3.down, 40f)) Debug.LogWarning($"Ranch dans la forêt : pas de sol en {p} !");
            EditorSceneManager.SaveScene(scene, CheminRanchForet);
            AssetDatabase.SaveAssets();
            Debug.Log($"Scène du ranch dans la forêt : {CheminRanchForet}, {ranch.combien} sapins à abattre.");
            return true;
        }

        class RanchEnForet
        {
            public ZoneRanch zone;
            public GameObject maison;
            public PosteDeGestion pc;
            public Poulailler poulailler;
            public Lasso lasso;
            public Transform racine;
            public ForetRanch foret;
            public List<MorceauForet> ordre;
            public int combien;
            public Vector3 devantPC, regardPC;
        }

        // Le ranch, sa clôture, ce qui est déjà là et sa forêt, autour de zéro. « dejaOuvert » : un morceau sans arbre dès le départ ; « sansArbre » : là où la forêt d'autour ne
        // pousse pas. Reste à brancher le PC et le lit à l'interface (BrancherLaCabane).
        static RanchEnForet PoserLeRanchEnForet(Materiaux m, UnityEngine.SceneManagement.Scene scene, ReglagesForet foretReglages, string dejaOuvert = null, System.Func<Vector2, bool> sansArbre = null)
        {
            // le ranch et sa clôture : l'entrée au sud
            const float demi = CoteMorceau * 1.5f;
            var r = new RanchEnForet();
            var zone = ConstruireZoneRanch(m, Vector3.zero, new Vector2(2f * demi, 2f * demi), false, "Zone du ranch");
            Regler(zone, "nom", p => p.stringValue = "Ton ranch");
            var cloture = Vide("Clôture du ranch", null, Vector3.zero);
            Vector3 so = new Vector3(-demi, 0f, -demi), se = new Vector3(demi, 0f, -demi), ne = new Vector3(demi, 0f, demi), no = new Vector3(-demi, 0f, demi);
            Cote(cloture, so, se, true, m);
            Troncon(cloture, se, ne, m.cloture);
            Troncon(cloture, ne, no, m.cloture);
            Troncon(cloture, no, so, m.cloture);

            // ce qui est déjà là : la cabane et son PC, le poulailler, le garde-manger, le tas de bois
            GameObject Poser(GameObject prefab, string nom, Vector3 place, float angle)
            {
                var o = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                o.name = nom;
                o.transform.SetPositionAndRotation(place, Quaternion.Euler(0f, angle, 0f));
                return o;
            }
            var maison = Poser(TrouverPrefab(NomMaisonDepart), "Ta cabane", new Vector3(-6.2f, 0f, -14.4f), 90f);
            RendreDeplacableSiBesoin(maison, "la cabane", "Deux lits, et le PC pour organiser le ranch.");
            var pc = maison.GetComponentInChildren<PosteDeGestion>(true);
            if (!pc) { Debug.LogError("Ranch dans la forêt : la maison n'a pas de PC."); return null; }
            Lier(pc, "zone", zone);
            Regler(pc, "limitesHauteur", p => p.vector2Value = new Vector2(18f, 120f));

            var poulailler = Poser(TrouverPrefab("PoulaillerPetit"), "Le poulailler", new Vector3(6.6f, 0f, -13.2f), 180f).GetComponent<Poulailler>();
            var garde = Poser(PrefabGardeManger(m), "Le garde-manger", new Vector3(0.6f, 0f, -11.4f), 180f).GetComponent<GardeManger>();
            var tas = Poser(PrefabTasDeBois(m), "Le tas de bois", new Vector3(6.6f, 0f, -24.4f), 0f).GetComponent<TasDeBois>();
            var lasso = Poser(TrouverPrefab("Lasso"), "Lasso", new Vector3(-7.5f, 0.05f, -24f), 0f).GetComponent<Lasso>();

            // les hommes : leur modèle, éteint, habillé en vrai PNJ
            var modeleHomme = Poser(TrouverPrefab(PrefabOuvrier), "Modèle d'un homme", new Vector3(0f, 0f, -44f), 0f).GetComponent<Employe>();
            Regler(modeleHomme, "visage", p => p.objectReferenceValue = null);   // (son initiale au PC, pas la photo de l'ancienne capsule)
            HabillerCandidats();
            modeleHomme.gameObject.SetActive(false);

            // la forêt
            var racine = new GameObject("La forêt du ranch").transform;
            var foret = racine.gameObject.AddComponent<ForetRanch>();
            var arrivee = Vide("Arrivée d'un homme", racine, new Vector3(0f, 0.05f, -45f));
            var attente = Vide("Attente des hommes", racine, new Vector3(0.4f, 0f, -17.6f));
            attente.localRotation = Quaternion.Euler(0f, 180f, 0f);
            r.ordre = PlanterLeRanch(racine, m, dejaOuvert, out r.combien);
            PlanterAutour(racine.parent, demi, sansArbre);
            Lier(foret, "reglages", foretReglages);
            Lier(foret, "zone", zone);
            Lier(foret, "tas", tas);
            Lier(foret, "gardeManger", garde);
            Lier(foret, "arrivee", arrivee);
            Lier(foret, "attente", attente);
            Lier(foret, "modeleHomme", modeleHomme);
            Lier(foret, "modeleTronc", PrefabTronc(m).GetComponent<TroncRanch>());
            Lier(foret, "modeleHache", PrefabHache(m));
            Lier(foret, "modeleMarteau", PrefabMarteau(m));
            r.zone = zone;
            r.maison = maison;
            r.pc = pc;
            r.poulailler = poulailler;
            r.lasso = lasso;
            r.racine = racine;
            r.foret = foret;
            // debout à gauche de la chaise, l'écran devant lui (dans le repère de la cabane)
            r.devantPC = pc.transform.position + maison.transform.rotation * new Vector3(-0.65f, 0f, 1.15f);
            r.regardPC = pc.transform.position - r.devantPC;
            r.devantPC.y = 0.05f;
            r.regardPC.y = -0.35f;
            return r;
        }

        static void BrancherLaCabane(RanchEnForet r, Transform canvas, Temps temps, ReglagesRanch reglages)
        {
            ConstruireInventairePC(new Carte { canvas = canvas.root, poste = r.pc });
            var lit = r.maison.GetComponentInChildren<Lit>(true);
            if (lit) BrancherLit(lit, temps, ConstruireMenuBilan(reglages));
        }

        // Les 8 morceaux fermés, dans l'ordre où l'essai les ouvre ; et celui de l'entrée, déjà ouvert (sans arbre).
        static List<MorceauForet> PlanterLeRanch(Transform racine, Materiaux m, string dejaOuvert, out int combien)
        {
            var places = new (string nom, float x, float z)[]
            {
                ("la forêt du sud-ouest", -1f, -1f), ("la forêt du sud-est", 1f, -1f), ("la forêt du milieu", 0f, 0f), ("la forêt de l'ouest", -1f, 0f),
                ("la forêt de l'est", 1f, 0f), ("la forêt du nord-ouest", -1f, 1f), ("la forêt du nord", 0f, 1f), ("la forêt du nord-est", 1f, 1f),
                ("l'entrée", 0f, -1f),
            };
            var solForet = MateriauExistant("SolForet", new Color(0.29f, 0.3f, 0.17f));
            Color couleurOuverte = m.prairie.HasProperty("_BaseColor") ? m.prairie.GetColor("_BaseColor") : m.prairie.color;
            var modeles = new[] { "Sapin_Dense_Grand", "Sapin_Ouvert_Grand", "Sapin_Dense_Petit", "Sapin_Ouvert_Petit" };
            var sapins = System.Array.ConvertAll(modeles, TrouverPrefab);
            var hasard = new System.Random(20261229);
            var ordre = new List<MorceauForet>();
            combien = 0;
            foreach (var (nom, x, z) in places)
            {
                var t = Vide(char.ToUpper(nom[0]) + nom.Substring(1), racine, new Vector3(x * CoteMorceau, 0f, z * CoteMorceau));
                var morceau = t.gameObject.AddComponent<MorceauForet>();
                if (nom == "l'entrée" || nom == dejaOuvert) { morceau.Configurer(nom, Vector2.one * CoteMorceau, null, Color.white, Color.white); continue; }
                var sol = Bloc(PrimitiveType.Quad, "Sol de la forêt", t, new Vector3(0f, 0.02f, 0f), new Vector3(CoteMorceau, CoteMorceau, 1f), solForet, false);
                sol.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                sol.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                morceau.Configurer(nom, Vector2.one * CoteMorceau, sol.GetComponent<Renderer>(), new Color(0.29f, 0.3f, 0.17f), couleurOuverte);
                ordre.Add(morceau);
                // 8 grands (un tronc chacun) et 13 petits, espacés
                var pris = new List<Vector2>();
                for (int i = 0; i < 21; i++)
                {
                    bool grand = i < 8;
                    if (!PlaceAuHasard(hasard, pris, CoteMorceau / 2f - 1.3f, grand ? 4.4f : 2.5f, out var p)) continue;
                    pris.Add(p);
                    var o = (GameObject)PrefabUtility.InstantiatePrefab(sapins[(grand ? 0 : 2) + hasard.Next(2)], t);
                    o.transform.localPosition = new Vector3(p.x, 0f, p.y);
                    o.transform.localRotation = Quaternion.Euler(0f, (float)hasard.NextDouble() * 360f, 0f);
                    o.transform.localScale = Vector3.one * (0.9f + 0.25f * (float)hasard.NextDouble());
                    o.AddComponent<ArbreRanch>().Configurer(grand, Bornes(o).size.y);
                    combien++;
                }
            }
            return ordre;
        }

        static bool PlaceAuHasard(System.Random hasard, List<Vector2> pris, float demi, float ecart, out Vector2 place)
        {
            for (int essai = 0; essai < 90; essai++)
            {
                place = new Vector2((float)(hasard.NextDouble() * 2 - 1) * demi, (float)(hasard.NextDouble() * 2 - 1) * demi);
                bool libre = true;
                // (un peu moins exigeant à mesure qu'on cherche)
                float voulu = ecart * Mathf.Lerp(1f, 0.6f, essai / 90f);
                foreach (var autre in pris) libre &= (autre - place).sqrMagnitude > voulu * voulu;
                if (libre) return true;
            }
            place = default;
            return false;
        }

        // Dehors, la forêt qu'on ne coupe pas : du bord du ranch au bord du sol, sauf le chemin de l'entrée.
        static void PlanterAutour(Transform parent, float demiRanch, System.Func<Vector2, bool> sansArbre = null)
        {
            var racine = Vide("La forêt autour (décor)", parent, Vector3.zero);
            var hasard = new System.Random(77);
            var pris = new List<Vector2>();
            var sapins = System.Array.ConvertAll(new[] { "Sapin_Dense_Grand", "Sapin_Ouvert_Grand", "Sapin_Dense_Petit" }, TrouverPrefab);
            for (int i = 0; i < 230; i++)
            {
                if (!PlaceAuHasard(hasard, pris, 46f, 3f, out var p)) break;
                pris.Add(p);
                if (Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.y)) < demiRanch + 2.2f || (Mathf.Abs(p.x) < 4f && p.y < 0f) || (sansArbre != null && sansArbre(p))) continue;
                var o = (GameObject)PrefabUtility.InstantiatePrefab(sapins[hasard.Next(3)], racine);
                o.transform.localPosition = new Vector3(p.x, 0f, p.y);
                o.transform.localRotation = Quaternion.Euler(0f, (float)hasard.NextDouble() * 360f, 0f);
                o.transform.localScale = Vector3.one * (0.95f + 0.4f * (float)hasard.NextDouble());
            }
        }

        // ───── Les fiches : ce qu'on peut construire, et les réglages. Créées UNE fois, jamais écrasées (Benjamin les règle) ─────

        static ReglagesForet ReglagesDeLaForet()
        {
            CreerDossier(DossierRanch, "Constructions");
            string chemin = $"{DossierConstructions}/ReglagesForet.asset";
            var deja = AssetDatabase.LoadAssetAtPath<ReglagesForet>(chemin);
            if (deja && deja.constructions != null && deja.constructions.Length >= 3) return deja;
            var logement = Fiche("Logement", $"{DossierPrefabs}/Maisons/Montees/PetiteMaison.prefab", "Logement", "le logement", "2 lits : deux hommes de plus", 6, 60, 3, 2, 0);
            var poulailler = Fiche("Poulailler", $"{DossierPrefabs}/Poulailler/PoulaillerPetit.prefab", "Poulailler", "le poulailler", "2 poules : des œufs pour nourrir tes hommes", 4, 40, 2, 0, 2);
            var chalet = Fiche("Chalet", $"{DossierPrefabs}/Maisons/Montees/GrandeMaison.prefab", "Chalet", "le chalet", "4 lits : une grande maison pour tes hommes", 20, 180, 6, 4, 0);
            if (!logement || !poulailler || !chalet) return null;
            var r = deja ? deja : ScriptableObject.CreateInstance<ReglagesForet>();
            r.constructions = new[] { logement, poulailler, chalet };
            if (!deja) AssetDatabase.CreateAsset(r, chemin);
            EditorUtility.SetDirty(r);
            AssetDatabase.SaveAssets();
            return r;
        }

        static ConstructionRanch Fiche(string fichier, string cheminModele, string titre, string nom, string description, int troncs, int coups, int hommes, int lits, int poules)
        {
            string chemin = $"{DossierConstructions}/{fichier}.asset";
            var deja = AssetDatabase.LoadAssetAtPath<ConstructionRanch>(chemin);
            if (deja) return deja;
            var modele = AssetDatabase.LoadAssetAtPath<GameObject>(cheminModele);
            if (!modele) { Debug.LogError($"Ranch dans la forêt : modèle introuvable ({cheminModele})."); return null; }
            var c = ScriptableObject.CreateInstance<ConstructionRanch>();
            c.titre = titre;
            c.nom = nom;
            c.description = description;
            c.modele = modele;
            c.image = Photographier(modele, $"Construction {titre}");
            c.troncs = troncs;
            c.coups = coups;
            c.hommesMax = hommes;
            c.lits = lits;
            c.poules = poules;
            AssetDatabase.CreateAsset(c, chemin);
            return c;
        }

        // ───── Les objets : tronc, tas de bois, garde-manger, hache, marteau (prefabs créés une fois) ─────

        static Material MatEcorce => MateriauExistant("Ecorce", new Color(0.36f, 0.25f, 0.17f));
        static Material MatBoisCoupe => MateriauExistant("BoisCoupe", new Color(0.8f, 0.63f, 0.41f));
        const float LongueurTronc = 4.2f, RayonTronc = 0.24f;

        // Un rondin à grandes facettes, un peu plus fin au bout, ses deux coupes claires, et des moignons de branches.
        static Mesh MaillageTronc()
        {
            var f = new Facettes("TroncSapin");
            const float l = LongueurTronc / 2f;
            f.Tube(new Vector3(0f, 0f, -l), new Vector3(0f, 0f, l), RayonTronc, RayonTronc * 0.78f, 9, 0, 1);
            var hasard = new System.Random(5);
            for (int i = 0; i < 7; i++)
            {
                float z = Mathf.Lerp(-l * 0.8f, l * 0.85f, i / 6f), a = i * 2.4f + (float)hasard.NextDouble();
                var sens = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0.5f).normalized;
                f.Tube(new Vector3(0f, 0f, z), new Vector3(0f, 0f, z) + sens * (RayonTronc + 0.06f), 0.045f, 0.03f, 5, 0, 1);
            }
            return f.Enregistrer();
        }

        static GameObject ObjetMaillage(string nom, Transform parent, Mesh maillage, params Material[] matieres)
        {
            var o = Vide(nom, parent, Vector3.zero).gameObject;
            o.AddComponent<MeshFilter>().sharedMesh = maillage;
            o.AddComponent<MeshRenderer>().sharedMaterials = matieres;
            return o;
        }

        static GameObject PrefabTronc(Materiaux m) => PrefabModele("TroncSapin", () =>
        {
            var t = new GameObject("TroncSapin").transform;
            ObjetMaillage("Rondin", t, MaillageTronc(), MatEcorce, MatBoisCoupe);
            // bas : on l'enjambe (John, le cheval, les hommes), le lasso le vise
            var c = t.gameObject.AddComponent<CapsuleCollider>();
            c.direction = 2;
            c.height = LongueurTronc;
            c.radius = 0.15f;
            c.center = new Vector3(0f, -0.09f, 0f);
            var tronc = t.gameObject.AddComponent<TroncRanch>();
            Regler(tronc, "longueur", p => p.floatValue = LongueurTronc);
            Regler(tronc, "rayon", p => p.floatValue = RayonTronc);
            return t;
        }, DossierBois);

        // Le même, pour le tas : seulement ce qu'on voit.
        static GameObject PrefabTroncDuTas() => PrefabModele("TroncDuTas", () =>
        {
            var t = new GameObject("TroncDuTas").transform;
            ObjetMaillage("Rondin", t, MaillageTronc(), MatEcorce, MatBoisCoupe);
            return t;
        }, DossierBois);

        // Deux traverses et quatre montants : sa place se voit même vide.
        static GameObject PrefabTasDeBois(Materiaux m) => PrefabModele("TasDeBois", () =>
        {
            var t = new GameObject("TasDeBois").transform;
            foreach (float z in new[] { -1.25f, 1.25f })
            {
                Bloc(PrimitiveType.Cube, "Traverse", t, new Vector3(0f, 0.05f, z), new Vector3(3.9f, 0.1f, 0.18f), m.boisSombre, false);
                foreach (float x in new[] { -1.88f, 1.88f }) Bloc(PrimitiveType.Cube, "Montant", t, new Vector3(x, 0.65f, z), new Vector3(0.14f, 1.3f, 0.14f), m.boisSombre);
            }
            var corps = t.gameObject.AddComponent<BoxCollider>();
            corps.enabled = false;
            t.gameObject.AddComponent<TasDeBois>().Configurer(PrefabTroncDuTas(), corps);
            var d = t.gameObject.AddComponent<Deplacable>();
            Regler(d, "nom", p => p.stringValue = "le tas de bois");
            Regler(d, "centreEmprise", p => p.vector2Value = Vector2.zero);
            Regler(d, "emprise", p => p.vector2Value = new Vector2(4.2f, 4.5f));
            Regler(d, "description", p => p.stringValue = "Ramène les troncs à côté : ils paient tes constructions.");
            Lier(d, "image", Photographier(t.gameObject, "Element le tas de bois"));
            return t;
        }, DossierBois);

        // Une armoire ouverte devant (+Z), un petit toit, trois étagères : les œufs s'y voient un par un.
        static GameObject PrefabGardeManger(Materiaux m) => PrefabModele("GardeManger", () =>
        {
            var t = new GameObject("GardeManger").transform;
            const float l = 1.7f, p0 = 0.55f, h = 1.75f;
            foreach (float x in new[] { -l / 2f, l / 2f }) Bloc(PrimitiveType.Cube, "Côté", t, new Vector3(x, h / 2f, 0f), new Vector3(0.07f, h, p0), m.boisRatelier);
            Bloc(PrimitiveType.Cube, "Dos", t, new Vector3(0f, h / 2f + 0.1f, -p0 / 2f), new Vector3(l, h - 0.2f, 0.05f), m.boisSombre);
            var etageres = new[] { 0.45f, 0.9f, 1.35f };
            foreach (float y in etageres) Bloc(PrimitiveType.Cube, "Étagère", t, new Vector3(0f, y, 0f), new Vector3(l, 0.05f, p0), m.boisRatelier);
            Bloc(PrimitiveType.Cube, "Toit", t, new Vector3(0f, h + 0.06f, 0.04f), new Vector3(l + 0.35f, 0.07f, p0 + 0.4f), m.toitGrange).transform.localRotation = Quaternion.Euler(9f, 0f, 0f);
            // 36 œufs, du milieu vers le haut : l'étagère à hauteur des yeux se remplit d'abord
            var coquille = TrouverPrefab("Oeuf").GetComponentInChildren<MeshRenderer>(true);
            var oeufs = new List<GameObject>();
            foreach (int e in new[] { 2, 1, 0 })
            {
                Bloc(PrimitiveType.Cube, "Paille", t, new Vector3(0f, etageres[e] + 0.035f, 0.02f), new Vector3(l - 0.12f, 0.025f, p0 - 0.1f), m.foin, false);
                for (int i = 0; i < 12; i++)
                {
                    var o = Bloc(PrimitiveType.Sphere, "Œuf", t, new Vector3((i % 6 - 2.5f) * 0.24f, etageres[e] + 0.095f, i < 6 ? 0.14f : -0.06f), new Vector3(0.075f, 0.1f, 0.075f), coquille ? coquille.sharedMaterial : m.murMaison, false);
                    oeufs.Add(o);
                }
            }
            t.gameObject.AddComponent<GardeManger>().Configurer(oeufs.ToArray());
            RendreDeplacable(t.gameObject, "le garde-manger", "Vide ton panier d'œufs dedans : tes hommes y mangent chaque jour.");
            return t;
        }, DossierBois);

        // Pivot au bas du manche (la main), manche sur +Y, le fer vers +Z.
        static GameObject PrefabHache(Materiaux m) => PrefabModele("Hache", () =>
        {
            var t = new GameObject("Hache").transform;
            var f = new Facettes("Hache");
            f.Tube(new Vector3(0f, -0.08f, 0f), new Vector3(0f, 0.78f, 0f), 0.021f, 0.018f, 6, 0, 0);
            f.Bloc8(1, new Vector3(-0.024f, 0.64f, -0.05f), new Vector3(0.024f, 0.64f, -0.05f), new Vector3(0.024f, 0.75f, -0.05f), new Vector3(-0.024f, 0.75f, -0.05f),
                       new Vector3(-0.003f, 0.59f, 0.17f), new Vector3(0.003f, 0.59f, 0.17f), new Vector3(0.003f, 0.8f, 0.17f), new Vector3(-0.003f, 0.8f, 0.17f));
            ObjetMaillage("Forme", t, f.Enregistrer(), m.boisRatelier, m.metal);
            return t;
        }, "Objets");

        static GameObject PrefabMarteau(Materiaux m) => PrefabModele("Marteau", () =>
        {
            var t = new GameObject("Marteau").transform;
            var f = new Facettes("Marteau");
            f.Tube(new Vector3(0f, -0.06f, 0f), new Vector3(0f, 0.27f, 0f), 0.017f, 0.014f, 6, 0, 0);
            f.Tube(new Vector3(0f, 0.27f, -0.02f), new Vector3(0f, 0.27f, 0.075f), 0.021f, 0.024f, 6, 1, 1);
            f.Bloc8(1, new Vector3(-0.013f, 0.257f, -0.1f), new Vector3(0.013f, 0.257f, -0.1f), new Vector3(0.013f, 0.265f, -0.1f), new Vector3(-0.013f, 0.265f, -0.1f),
                       new Vector3(-0.015f, 0.25f, -0.015f), new Vector3(0.015f, 0.25f, -0.015f), new Vector3(0.015f, 0.29f, -0.015f), new Vector3(-0.015f, 0.29f, -0.015f));
            ObjetMaillage("Forme", t, f.Enregistrer(), m.boisRatelier, m.metal);
            return t;
        }, "Objets");

        // Un petit maillage à facettes plates, écrit par code : une liste de triangles par matière, enregistré dans Genere/Maillages.
        class Facettes
        {
            readonly string nom;
            readonly List<Vector3> points = new List<Vector3>();
            readonly List<int>[] triangles = { new List<int>(), new List<int>() };
            public Facettes(string nom) => this.nom = nom;

            void Triangle(int matiere, Vector3 a, Vector3 b, Vector3 c)
            {
                foreach (var p in new[] { a, b, c }) { triangles[matiere].Add(points.Count); points.Add(p); }
            }

            // (dans le sens des aiguilles d'une montre, vu de dehors)
            void Quatre(int matiere, Vector3 a, Vector3 b, Vector3 c, Vector3 d) { Triangle(matiere, a, b, c); Triangle(matiere, a, c, d); }

            public void Tube(Vector3 de, Vector3 a, float rayonDe, float rayonA, int cotes, int matiere, int matiereBouts)
            {
                var tour = Quaternion.LookRotation(a - de);
                Vector3 P(Vector3 centre, float rayon, int i) =>
                    centre + tour * new Vector3(Mathf.Cos(i * 2f * Mathf.PI / cotes), Mathf.Sin(i * 2f * Mathf.PI / cotes), 0f) * rayon;
                for (int i = 0; i < cotes; i++)
                {
                    Vector3 b0 = P(de, rayonDe, i), b1 = P(de, rayonDe, i + 1), h0 = P(a, rayonA, i), h1 = P(a, rayonA, i + 1);
                    Quatre(matiere, b0, b1, h1, h0);
                    Triangle(matiereBouts, de, b1, b0);
                    Triangle(matiereBouts, a, h0, h1);
                }
            }

            // Huit coins : la face arrière (bas gauche, bas droite, haut droite, haut gauche), puis la face avant dans le même ordre.
            public void Bloc8(int matiere, params Vector3[] p)
            {
                Quatre(matiere, p[0], p[3], p[2], p[1]);
                Quatre(matiere, p[4], p[5], p[6], p[7]);
                Quatre(matiere, p[0], p[1], p[5], p[4]);
                Quatre(matiere, p[3], p[7], p[6], p[2]);
                Quatre(matiere, p[0], p[4], p[7], p[3]);
                Quatre(matiere, p[1], p[2], p[6], p[5]);
            }

            public Mesh Enregistrer()
            {
                CreerDossier(DossierGenere, "Maillages");
                string chemin = $"{DossierGenere}/Maillages/{nom}.asset";
                var deja = AssetDatabase.LoadAssetAtPath<Mesh>(chemin);
                if (deja) return deja;
                var maillage = new Mesh { name = nom, subMeshCount = 2 };
                maillage.SetVertices(points);
                for (int i = 0; i < 2; i++) maillage.SetTriangles(triangles[i], i);
                maillage.RecalculateNormals();
                maillage.RecalculateBounds();
                AssetDatabase.CreateAsset(maillage, chemin);
                return maillage;
            }
        }
    }
}
