using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Cartographe.Editeur
{
    // Applique carte.json dans la scène ouverte, sous la racine « Carte "nom" » : crée ce qui manque, enlève ce que
    // Claude a retiré, et ne déplace un élément que si Claude l'a changé depuis la dernière application — ce que tu as
    // déplacé à la main reste, et un élément verrouillé n'est jamais touché. Tout s'annule d'un Ctrl+Z.
    public static class ApplicateurCarte
    {
        public const string NomPlan = "Plan (Cartographe)";
        // Hauteurs au-dessus du sol, pour que tout se voie : masques (surfaces du blockout) sous les routes, sous les
        // zones ; le champ « y » d'un élément s'y ajoute.
        const float LeveeZone = 0.1f, LeveeRoute = 0.06f, LeveeMasque = 0.03f, PasRoute = 2f;
        static readonly Color CouleurBloc = new Color(0.72f, 0.66f, 0.58f), CouleurZone = new Color(0.45f, 0.6f, 0.3f),
            CouleurRoute = new Color(0.22f, 0.22f, 0.23f), CouleurIntrouvable = new Color(0.85f, 0.2f, 0.2f);

        // Les terrains de la scène, relus à chaque commande (la scène a pu changer entre deux).
        static Terrain[] terrains;

        // ───────────────────────── La racine et ses éléments ─────────────────────────

        public static CarteCartographe TrouverRacine(string nom)
        {
            foreach (var racine in Object.FindObjectsByType<CarteCartographe>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (racine.nom == nom) return racine;
            return null;
        }

        static CarteCartographe RacineOuCreer(string nom)
        {
            var racine = TrouverRacine(nom);
            if (racine) return racine;
            var objet = new GameObject($"Carte « {nom} » (Cartographe)");
            Undo.RegisterCreatedObjectUndo(objet, "Cartographe : racine");
            racine = objet.AddComponent<CarteCartographe>();
            racine.nom = nom;
            return racine;
        }

        public static ElementCarte TrouverElement(string nom, string id)
        {
            var racine = TrouverRacine(nom);
            if (!racine) return null;
            foreach (var element in racine.GetComponentsInChildren<ElementCarte>(true))
                if (element.id == id) return element;
            return null;
        }

        // ───────────────────────── Appliquer carte.json ─────────────────────────

        // Rend un bilan lisible ; lève une exception si le JSON est illisible. « dossiersPrefabs » : où chercher d'abord
        // un prefab cité par son nom. « demande » : pour cocher les retours que Claude dit avoir traités et afficher le
        // plan comme tu le veux. « imagePlan » : l'image « plan » de la demande, si Claude n'en cite pas une autre.
        public static string Appliquer(string nom, string json, string[] dossiersPrefabs, DemandeJson demande, string imagePlan)
        {
            var carte = Lire(json);
            if (carte == null) throw new Exception("carte.json est vide ou illisible.");

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Cartographe : appliquer la carte");
            int groupeAnnulation = Undo.GetCurrentGroup();

            var racine = RacineOuCreer(nom);
            var ancienne = LireSansErreur(racine.derniereCarteAppliquee);
            var avant = ElementsParId(ancienne);
            // Le sol d'abord : tout le reste se pose dessus.
            AssurerSol(nom, racine, carte, ancienne);
            terrains = null;
            var enScene = new Dictionary<string, ElementCarte>();
            foreach (var e in racine.GetComponentsInChildren<ElementCarte>(true))
                if (!string.IsNullOrEmpty(e.id) && !enScene.ContainsKey(e.id)) enScene[e.id] = e;
            var prefabs = ListerPrefabs(dossiersPrefabs);

            int crees = 0, deplaces = 0, refaits = 0, enleves = 0, gardes = 0, verrouilles = 0;
            var problemes = new List<string>();
            var vus = new HashSet<string>();
            for (int i = 0; i < carte.elements.Length; i++)
            {
                var e = carte.elements[i];
                if (string.IsNullOrEmpty(e.id)) { problemes.Add($"élément n°{i + 1} sans id, ignoré"); continue; }
                if (!vus.Add(e.id)) { problemes.Add($"id « {e.id} » en double, le second est ignoré"); continue; }
                var parent = Groupe(racine.transform, e.groupe);
                enScene.TryGetValue(e.id, out var existant);
                avant.TryGetValue(e.id, out var reference);

                if (!existant)
                {
                    Creer(e, parent, i, nom, prefabs, problemes);
                    crees++;
                }
                else if (existant.verrouille)
                {
                    // Validé par toi : rien ne bouge, seul le texte suit.
                    MettreAJourTexte(existant, e);
                    verrouilles++;
                }
                else if (reference != null && FormeChangee(reference, e))
                {
                    // Sa nature a changé (autre prefab, autres dimensions, autres points…) : refait, là où Claude le met
                    // s'il l'a aussi déplacé, sinon là où il est (peut-être déplacé à la main).
                    bool bouge = TransformChangee(reference, e);
                    var t = existant.transform;
                    Vector3 position = t.position;
                    float angle = t.eulerAngles.y, echelle = t.localScale.x / EchelleBase(existant.gameObject).x;
                    Undo.DestroyObjectImmediate(existant.gameObject);
                    var objet = Creer(e, parent, i, nom, prefabs, problemes);
                    if (!bouge && EstPosable(e))
                    {
                        objet.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, angle, 0f));
                        objet.transform.localScale = EchelleBase(objet) * echelle;
                    }
                    refaits++;
                }
                else
                {
                    if (existant.transform.parent != parent) Undo.SetTransformParent(existant.transform, parent, "Cartographe : groupe");
                    MettreAJourTexte(existant, e);
                    if (EstPosable(e) && (reference == null || TransformChangee(reference, e)))
                    {
                        Undo.RecordObject(existant.transform, "Cartographe : déplacer");
                        Placer(existant.transform, e);
                        deplaces++;
                    }
                    else gardes++;
                }
            }

            // Ce qui n'est plus dans carte.json : enlevé si c'est Claude qui l'avait posé, gardé sinon (fait à la main).
            foreach (var paire in enScene)
            {
                if (vus.Contains(paire.Key) || !paire.Value) continue;
                if (avant.ContainsKey(paire.Key))
                {
                    Undo.DestroyObjectImmediate(paire.Value.gameObject);
                    enleves++;
                }
                else problemes.Add($"« {paire.Key} » n'est pas dans carte.json mais n'a pas été posé par Claude : gardé");
            }
            SupprimerGroupesVides(racine.transform);

            int traites = 0;
            if (carte.retoursTraites != null && demande?.retours != null)
                foreach (var retour in demande.retours)
                    if (!retour.fait && Array.IndexOf(carte.retoursTraites, retour.id) >= 0) { retour.fait = true; traites++; }

            AfficherPlan(nom, carte.plan, demande?.affichagePlan ?? new AffichagePlanJson(), imagePlan);

            Undo.RecordObject(racine, "Cartographe : carte appliquée");
            racine.derniereCarteAppliquee = json;
            EditorUtility.SetDirty(racine);
            EditorSceneManager.MarkSceneDirty(racine.gameObject.scene);
            AssetDatabase.SaveAssets();
            Undo.CollapseUndoOperations(groupeAnnulation);

            string bilan = $"Carte appliquée : {crees} créé(s), {deplaces} déplacé(s), {refaits} refait(s), {enleves} enlevé(s), {gardes} gardé(s) tel(s) quel(s)";
            if (verrouilles > 0) bilan += $", {verrouilles} verrouillé(s)";
            if (traites > 0) bilan += $", {traites} retour(s) traité(s)";
            if (problemes.Count > 0) bilan += ".\nÀ voir : " + string.Join(" ; ", problemes);
            return bilan;
        }

        // Lit un carte.json et le normalise (échelle 0 → 1, type en minuscules, tableaux absents → vides) : la
        // comparaison avec la dernière carte appliquée se fait ainsi sur des valeurs comparables.
        static CarteJson Lire(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            CarteJson carte;
            try { carte = JsonUtility.FromJson<CarteJson>(json); }
            catch (Exception e) { throw new Exception("carte.json illisible : " + e.Message); }
            if (carte == null) return null;
            carte.elements = Array.FindAll(carte.elements ?? new ElementJson[0], e => e != null);
            carte.plan ??= new PlanJson();
            carte.sol ??= new SolJson();
            foreach (var e in carte.elements)
            {
                if (e.echelle <= 0f) e.echelle = 1f;
                e.type = (e.type ?? "").Trim().ToLowerInvariant();
                e.points ??= new PointJson[0];
                e.lignes ??= new LigneJson[0];
            }
            return carte;
        }

        static CarteJson LireSansErreur(string json)
        {
            try { return Lire(json); }
            catch { return null; }
        }

        static Dictionary<string, ElementJson> ElementsParId(CarteJson carte)
        {
            var parId = new Dictionary<string, ElementJson>();
            if (carte?.elements == null) return parId;
            foreach (var e in carte.elements)
                if (!string.IsNullOrEmpty(e.id) && !parId.ContainsKey(e.id)) parId[e.id] = e;
            return parId;
        }

        // Zones, routes et masques sont placés par leurs points ou leurs cases, pas par x, z, angle.
        static bool EstPosable(ElementJson e) => e.type != "zone" && e.type != "route" && e.type != "masque";

        static bool FormeChangee(ElementJson a, ElementJson b) =>
            a.type != b.type || (a.prefab ?? "") != (b.prefab ?? "") || (a.forme ?? "") != (b.forme ?? "") || a.ligne != b.ligne
            || (a.couleur ?? "") != (b.couleur ?? "") || Differe(a.largeur, b.largeur) || Differe(a.hauteur, b.hauteur)
            || Differe(a.profondeur, b.profondeur) || PointsChanges(a.points, b.points)
            || (!EstPosable(b) && (Differe(a.y, b.y) || Differe(a.cellule, b.cellule) || Differe(a.origineX, b.origineX)
                                   || Differe(a.origineZ, b.origineZ) || LignesChangees(a.lignes, b.lignes)));

        static bool LignesChangees(LigneJson[] a, LigneJson[] b)
        {
            int na = a?.Length ?? 0, nb = b?.Length ?? 0;
            if (na != nb) return true;
            for (int i = 0; i < na; i++)
                if (a[i].j != b[i].j || a[i].i0 != b[i].i0 || a[i].i1 != b[i].i1) return true;
            return false;
        }

        static bool TransformChangee(ElementJson a, ElementJson b) =>
            Differe(a.x, b.x) || Differe(a.y, b.y) || Differe(a.z, b.z) || Differe(a.angle, b.angle)
            || Differe(a.echelle, b.echelle) || a.auSol != b.auSol;

        static bool Differe(float a, float b) => Mathf.Abs(a - b) > 1e-3f;

        static bool PointsChanges(PointJson[] a, PointJson[] b)
        {
            int na = a?.Length ?? 0, nb = b?.Length ?? 0;
            if (na != nb) return true;
            for (int i = 0; i < na; i++)
                if (Differe(a[i].x, b[i].x) || Differe(a[i].z, b[i].z)) return true;
            return false;
        }

        static Transform Groupe(Transform racine, string nom)
        {
            if (string.IsNullOrEmpty(nom)) return racine;
            var existant = racine.Find(nom);
            if (existant) return existant;
            var groupe = new GameObject(nom);
            Undo.RegisterCreatedObjectUndo(groupe, "Cartographe : groupe");
            groupe.transform.SetParent(racine, false);
            return groupe.transform;
        }

        static void SupprimerGroupesVides(Transform racine)
        {
            var enfants = new List<Transform>();
            foreach (Transform enfant in racine) enfants.Add(enfant);
            foreach (var enfant in enfants)
                if (enfant.childCount == 0 && !enfant.GetComponent<ElementCarte>() && enfant.name != NomPlan && enfant.name != NomSol)
                    Undo.DestroyObjectImmediate(enfant.gameObject);
        }

        static string NomObjet(ElementJson e) => string.IsNullOrEmpty(e.etiquette) ? e.id : $"{e.id} · {e.etiquette}";

        static void MettreAJourTexte(ElementCarte element, ElementJson e)
        {
            string nomObjet = NomObjet(e);
            if (element.etiquette == e.etiquette && element.note == e.note && element.type == e.type && element.gameObject.name == nomObjet) return;
            Undo.RecordObject(element, "Cartographe : texte");
            Undo.RecordObject(element.gameObject, "Cartographe : nom");
            element.etiquette = e.etiquette;
            element.note = e.note;
            element.type = e.type;
            element.gameObject.name = nomObjet;
            EditorUtility.SetDirty(element);
        }

        // ───────────────────────── Créer un élément ─────────────────────────

        static GameObject Creer(ElementJson e, Transform parent, int ordre, string nomCarte, Dictionary<string, string> prefabs, List<string> problemes)
        {
            GameObject objet;
            switch (e.type)
            {
                case "prefab": objet = CreerPrefab(e, parent, prefabs, problemes); break;
                case "bloc": objet = CreerBloc(e, parent, Materiau(e.couleur, CouleurBloc)); break;
                case "zone": objet = CreerZone(e, parent, nomCarte, problemes); break;
                case "route": objet = CreerRoute(e, parent, nomCarte, ordre, problemes); break;
                case "masque": objet = CreerMasque(e, parent, nomCarte, problemes); break;
                case "repere": objet = new GameObject("Repère"); objet.transform.SetParent(parent, false); break;
                default:
                    problemes.Add($"« {e.id} » : type inconnu « {e.type} », posé comme un bloc");
                    objet = CreerBloc(e, parent, Materiau(e.couleur, CouleurBloc));
                    break;
            }
            var element = objet.GetComponent<ElementCarte>();
            if (!element) element = objet.AddComponent<ElementCarte>();
            element.id = e.id;
            element.type = e.type;
            element.etiquette = e.etiquette;
            element.note = e.note;
            objet.name = NomObjet(e);
            if (EstPosable(e)) Placer(objet.transform, e);
            Undo.RegisterCreatedObjectUndo(objet, "Cartographe : " + e.id);
            return objet;
        }

        static GameObject CreerPrefab(ElementJson e, Transform parent, Dictionary<string, string> prefabs, List<string> problemes)
        {
            var prefab = ChargerPrefab(e.prefab, prefabs);
            if (prefab) return (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            // Un bloc rouge à la place : on voit tout de suite ce qui manque, et la carte s'applique quand même.
            problemes.Add($"« {e.id} » : prefab « {e.prefab} » introuvable, remplacé par un bloc rouge");
            return CreerBloc(new ElementJson { largeur = 4f, hauteur = 4f, profondeur = 4f }, parent, Materiau(null, CouleurIntrouvable));
        }

        static GameObject ChargerPrefab(string nom, Dictionary<string, string> prefabs)
        {
            if (string.IsNullOrEmpty(nom)) return null;
            if (nom.StartsWith("Assets/")) return AssetDatabase.LoadAssetAtPath<GameObject>(nom);
            string cle = Path.GetFileNameWithoutExtension(nom).ToLowerInvariant();
            return prefabs.TryGetValue(cle, out var chemin) ? AssetDatabase.LoadAssetAtPath<GameObject>(chemin) : null;
        }

        // Tous les prefabs du projet par nom (en minuscules) ; ceux des dossiers donnés passent devant en cas de doublon.
        static Dictionary<string, string> ListerPrefabs(string[] dossiersPrefabs)
        {
            var liste = new Dictionary<string, string>();
            void Ajouter(string[] guids)
            {
                foreach (var guid in guids)
                {
                    string chemin = AssetDatabase.GUIDToAssetPath(guid);
                    if (!chemin.StartsWith("Assets/") || chemin.StartsWith(Dossiers.Racine + "/")) continue;
                    string cle = Path.GetFileNameWithoutExtension(chemin).ToLowerInvariant();
                    if (!liste.ContainsKey(cle)) liste[cle] = chemin;
                }
            }
            var valides = new List<string>();
            foreach (var d in dossiersPrefabs ?? new string[0]) if (AssetDatabase.IsValidFolder(d)) valides.Add(d);
            if (valides.Count > 0) Ajouter(AssetDatabase.FindAssets("t:Prefab", valides.ToArray()));
            Ajouter(AssetDatabase.FindAssets("t:Prefab"));
            return liste;
        }

        // Une maquette : un objet vide dont le pivot est au sol, au milieu, et la forme remontée de la moitié de sa hauteur.
        static GameObject CreerBloc(ElementJson e, Transform parent, Material materiau)
        {
            var objet = new GameObject("Bloc");
            objet.transform.SetParent(parent, false);
            var type = (e.forme ?? "").Trim().ToLowerInvariant() switch
            {
                "cylindre" => PrimitiveType.Cylinder,
                "sphere" or "sphère" => PrimitiveType.Sphere,
                _ => PrimitiveType.Cube,
            };
            float largeur = e.largeur > 0f ? e.largeur : 4f;
            float hauteur = e.hauteur > 0f ? e.hauteur : 3f;
            float profondeur = e.profondeur > 0f ? e.profondeur : largeur;
            var forme = GameObject.CreatePrimitive(type);
            forme.name = "Forme";
            forme.transform.SetParent(objet.transform, false);
            forme.transform.localPosition = new Vector3(0f, hauteur / 2f, 0f);
            // Le cylindre de Unity fait 2 m de haut à l'échelle 1.
            forme.transform.localScale = type == PrimitiveType.Cylinder ? new Vector3(largeur, hauteur / 2f, profondeur) : new Vector3(largeur, hauteur, profondeur);
            forme.GetComponent<MeshRenderer>().sharedMaterial = materiau;
            return objet;
        }

        // Un polygone plat posé sur le terrain (ses sommets lisent la hauteur du sol), dont le pivot est son centre.
        static GameObject CreerZone(ElementJson e, Transform parent, string nomCarte, List<string> problemes)
        {
            var objet = new GameObject("Zone");
            objet.transform.SetParent(parent, false);
            var points = Points2D(e.points);
            if (points.Count < 3)
            {
                problemes.Add($"« {e.id} » : une zone demande au moins 3 points");
                return objet;
            }
            Vector2 pivot = Centre(points);
            float solPivot = Sol(pivot.x, pivot.y);
            objet.transform.position = new Vector3(pivot.x, solPivot, pivot.y);
            var sommets = new List<Vector3>();
            var uvs = new List<Vector2>();
            foreach (var p in points)
            {
                sommets.Add(new Vector3(p.x - pivot.x, Sol(p.x, p.y) + LeveeZone + e.y - solPivot, p.y - pivot.y));
                uvs.Add(p * 0.1f);
            }
            var mesh = new Mesh { name = "Zone " + e.id };
            mesh.SetVertices(sommets);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(Trianguler(points), 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            Poser(objet, EnregistrerMesh(mesh, nomCarte, e.id), Materiau(e.couleur, CouleurZone));
            return objet;
        }

        // Une bande qui suit la polyligne et épouse le relief (la hauteur est lue sur le terrain à chaque bord).
        static GameObject CreerRoute(ElementJson e, Transform parent, string nomCarte, int ordre, List<string> problemes)
        {
            var objet = new GameObject("Route");
            objet.transform.SetParent(parent, false);
            var points = Points2D(e.points);
            if (points.Count < 2)
            {
                problemes.Add($"« {e.id} » : une route demande au moins 2 points");
                return objet;
            }
            float demiLargeur = (e.largeur > 0f ? e.largeur : 6f) / 2f;
            // La bande déborde un peu à chaque bout : aux carrefours, les routes se rejoignent sans trou.
            var debut = points[0] - points[1];
            var fin = points[points.Count - 1] - points[points.Count - 2];
            if (debut.sqrMagnitude > 1e-6f) points[0] += debut.normalized * demiLargeur * 0.7f;
            if (fin.sqrMagnitude > 1e-6f) points[points.Count - 1] += fin.normalized * demiLargeur * 0.7f;
            Vector2 pivot = Centre(points);
            float solPivot = Sol(pivot.x, pivot.y);
            objet.transform.position = new Vector3(pivot.x, solPivot, pivot.y);
            // Chaque route un peu plus haute que la précédente : aux croisements, elles ne se disputent pas l'affichage.
            float dessus = LeveeRoute + 0.002f * ordre + e.y;
            var axe = Axe(points);
            Poser(objet, EnregistrerMesh(Bande(axe, demiLargeur, dessus, null, pivot, solPivot, "Route " + e.id), nomCarte, e.id), Materiau(e.couleur, CouleurRoute));
            if (e.ligne)
            {
                // La ligne jaune discontinue au milieu (3 m de trait tous les 7 m), juste au-dessus de l'asphalte.
                var ligne = new GameObject("Ligne");
                ligne.transform.SetParent(objet.transform, false);
                Poser(ligne, EnregistrerMesh(Bande(axe, 0.07f, dessus + 0.02f, (3f, 7f), pivot, solPivot, "Ligne " + e.id), nomCarte, e.id + "-ligne"),
                    Materiau("#f2bf1e", CouleurRoute));
            }
            return objet;
        }

        // L'axe d'une route, un point tous les 2 m.
        static List<Vector2> Axe(List<Vector2> points)
        {
            var axe = new List<Vector2>();
            for (int k = 0; k + 1 < points.Count; k++)
            {
                int morceaux = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(points[k], points[k + 1]) / PasRoute));
                for (int s = 0; s < morceaux; s++) axe.Add(Vector2.Lerp(points[k], points[k + 1], s / (float)morceaux));
            }
            axe.Add(points[points.Count - 1]);
            return axe;
        }

        // Une bande de « demiLargeur » de chaque côté de l'axe, à « dessus » m au-dessus du sol (lu sur le terrain à
        // chaque bord), dans le repère du pivot. « tirets » (longueur, pas) : seulement des morceaux, pour une ligne discontinue.
        static Mesh Bande(List<Vector2> axe, float demiLargeur, float dessus, (float longueur, float pas)? tirets, Vector2 pivot, float solPivot, string nom)
        {
            Vector3 Local(Vector2 p) => new Vector3(p.x - pivot.x, Sol(p.x, p.y) + dessus - solPivot, p.y - pivot.y);
            var sommets = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            float parcouru = 0f;
            for (int k = 0; k < axe.Count; k++)
            {
                Vector2 avant = axe[Mathf.Max(0, k - 1)], apres = axe[Mathf.Min(axe.Count - 1, k + 1)];
                Vector2 direction = apres - avant;
                direction = direction.sqrMagnitude > 1e-6f ? direction.normalized : Vector2.up;
                Vector2 cote = new Vector2(-direction.y, direction.x) * demiLargeur;
                if (k > 0) parcouru += Vector2.Distance(axe[k - 1], axe[k]);
                sommets.Add(Local(axe[k] - cote));
                sommets.Add(Local(axe[k] + cote));
                uvs.Add(new Vector2(0f, parcouru / 4f));
                uvs.Add(new Vector2(1f, parcouru / 4f));
                if (k == 0) continue;
                if (tirets.HasValue && Mathf.Repeat(parcouru, tirets.Value.pas) > tirets.Value.longueur) continue;
                int i = sommets.Count - 4;
                triangles.AddRange(new[] { i, i + 1, i + 2, i + 1, i + 3, i + 2 });
            }
            var mesh = new Mesh { name = nom };
            mesh.SetVertices(sommets);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        // Une surface du blockout : un quad par suite de cases pleines, dans un seul mesh, posé sur le terrain.
        static GameObject CreerMasque(ElementJson e, Transform parent, string nomCarte, List<string> problemes)
        {
            var objet = new GameObject("Masque");
            objet.transform.SetParent(parent, false);
            if (e.lignes == null || e.lignes.Length == 0 || e.cellule <= 0f)
            {
                problemes.Add($"« {e.id} » : un masque demande des cases (lignes) et une cellule > 0");
                return objet;
            }
            float c = e.cellule, solPivot = Sol(e.origineX, e.origineZ), dessus = LeveeMasque + e.y;
            objet.transform.position = new Vector3(e.origineX, solPivot, e.origineZ);
            var sommets = new List<Vector3>(e.lignes.Length * 4);
            var uvs = new List<Vector2>(e.lignes.Length * 4);
            var triangles = new List<int>(e.lignes.Length * 6);
            foreach (var l in e.lignes)
            {
                float x0 = l.i0 * c, x1 = (l.i1 + 1) * c, z1 = -l.j * c, z0 = -(l.j + 1) * c;
                int b = sommets.Count;
                foreach (var (x, z) in new[] { (x0, z0), (x0, z1), (x1, z1), (x1, z0) })
                {
                    sommets.Add(new Vector3(x, Sol(e.origineX + x, e.origineZ + z) + dessus - solPivot, z));
                    uvs.Add(new Vector2(x, z) * 0.1f);
                }
                triangles.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 });
            }
            var mesh = new Mesh { name = "Masque " + e.id };
            if (sommets.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(sommets);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            Poser(objet, EnregistrerMesh(mesh, nomCarte, e.id), Materiau(e.couleur, CouleurZone));
            return objet;
        }

        static void Poser(GameObject objet, Mesh mesh, Material materiau)
        {
            objet.AddComponent<MeshFilter>().sharedMesh = mesh;
            var rendu = objet.AddComponent<MeshRenderer>();
            rendu.sharedMaterial = materiau;
            rendu.shadowCastingMode = ShadowCastingMode.Off;
        }

        // Les meshes sont des assets (Genere/Meshes/<carte>/<id>.asset), réécrits sur place : la scène reste légère.
        static Mesh EnregistrerMesh(Mesh mesh, string nomCarte, string id)
        {
            string dossier = $"{Dossiers.Meshes}/{Dossiers.NomFichier(nomCarte)}";
            Dossiers.Creer(dossier);
            string chemin = $"{dossier}/{Dossiers.NomFichier(id)}.asset";
            var existant = AssetDatabase.LoadAssetAtPath<Mesh>(chemin);
            if (!existant)
            {
                AssetDatabase.CreateAsset(mesh, chemin);
                return mesh;
            }
            existant.Clear();
            existant.indexFormat = mesh.indexFormat;
            existant.SetVertices(mesh.vertices);
            existant.SetUVs(0, mesh.uv);
            existant.SetTriangles(mesh.triangles, 0);
            existant.RecalculateNormals();
            existant.RecalculateBounds();
            EditorUtility.SetDirty(existant);
            Object.DestroyImmediate(mesh);
            return existant;
        }

        static void Placer(Transform t, ElementJson e)
        {
            float y = e.y + (e.auSol ? Sol(e.x, e.z) : 0f);
            t.SetPositionAndRotation(new Vector3(e.x, y, e.z), Quaternion.Euler(0f, e.angle, 0f));
            t.localScale = EchelleBase(t.gameObject) * e.echelle;
        }

        // L'échelle propre du prefab (en général 1) : « echelle » la multiplie au lieu de l'écraser.
        static Vector3 EchelleBase(GameObject objet)
        {
            var source = PrefabUtility.GetCorrespondingObjectFromSource(objet);
            if (!source) return Vector3.one;
            var echelle = source.transform.localScale;
            return echelle.x > 0f && echelle.y > 0f && echelle.z > 0f ? echelle : Vector3.one;
        }

        // La hauteur du sol (m, dans la scène) sous ce point : lue sur le terrain qui le contient, sinon 0.
        static float Sol(float x, float z)
        {
            terrains ??= Terrain.activeTerrains;
            foreach (var terrain in terrains)
            {
                if (!terrain || !terrain.terrainData) continue;
                Vector3 coin = terrain.transform.position, taille = terrain.terrainData.size;
                if (x < coin.x || x > coin.x + taille.x || z < coin.z || z > coin.z + taille.z) continue;
                return terrain.SampleHeight(new Vector3(x, 0f, z)) + coin.y;
            }
            return 0f;
        }

        static List<Vector2> Points2D(PointJson[] points)
        {
            var liste = new List<Vector2>();
            if (points == null) return liste;
            foreach (var p in points)
                if (p != null && (liste.Count == 0 || Vector2.Distance(liste[liste.Count - 1], new Vector2(p.x, p.z)) > 0.01f))
                    liste.Add(new Vector2(p.x, p.z));
            return liste;
        }

        static Vector2 Centre(List<Vector2> points)
        {
            var somme = Vector2.zero;
            foreach (var p in points) somme += p;
            return points.Count > 0 ? somme / points.Count : Vector2.zero;
        }

        // Découpe un polygone simple (sans croisement) en triangles, par « oreilles », vus du dessus.
        static int[] Trianguler(List<Vector2> p)
        {
            var triangles = new List<int>();
            int n = p.Count;
            if (n < 3) return triangles.ToArray();
            var reste = new List<int>();
            for (int i = 0; i < n; i++) reste.Add(i);
            float aire = 0f;
            for (int i = 0; i < n; i++) aire += p[i].x * p[(i + 1) % n].y - p[(i + 1) % n].x * p[i].y;
            if (aire < 0f) reste.Reverse();   // sens trigonométrique dans le plan (x, z)
            int garde = 0;
            while (reste.Count > 3 && garde++ < 100000)
            {
                bool trouve = false;
                for (int k = 0; k < reste.Count; k++)
                {
                    int ia = reste[(k + reste.Count - 1) % reste.Count], ib = reste[k], ic = reste[(k + 1) % reste.Count];
                    Vector2 a = p[ia], b = p[ib], c = p[ic];
                    if (Croix(a, b, c) <= 0f) continue;   // sommet rentrant
                    bool vide = true;
                    foreach (int m in reste)
                    {
                        if (m == ia || m == ib || m == ic) continue;
                        if (Croix(a, b, p[m]) > 0f && Croix(b, c, p[m]) > 0f && Croix(c, a, p[m]) > 0f) { vide = false; break; }
                    }
                    if (!vide) continue;
                    triangles.Add(ia); triangles.Add(ib); triangles.Add(ic);
                    reste.RemoveAt(k);
                    trouve = true;
                    break;
                }
                if (trouve) continue;
                // Polygone tordu (croisement, points alignés) : on finit en éventail, ça vaut mieux que rien.
                for (int k = 1; k + 1 < reste.Count; k++) { triangles.Add(reste[0]); triangles.Add(reste[k]); triangles.Add(reste[k + 1]); }
                reste.Clear();
            }
            if (reste.Count == 3) { triangles.Add(reste[0]); triangles.Add(reste[1]); triangles.Add(reste[2]); }
            // Unity veut les sommets dans le sens horaire pour une face vue du dessus : on inverse chaque triangle.
            for (int i = 0; i + 2 < triangles.Count; i += 3) (triangles[i + 1], triangles[i + 2]) = (triangles[i + 2], triangles[i + 1]);
            return triangles.ToArray();
        }

        static float Croix(Vector2 a, Vector2 b, Vector2 c) => (b.x - a.x) * (c.y - b.y) - (b.y - a.y) * (c.x - b.x);

        // ───────────────────────── La scène et le sol de la carte ─────────────────────────

        public const string NomSol = "Sol (Cartographe)";

        public static bool SceneDeLaCarteOuverte(string nom) => SceneManager.GetActiveScene().path == Dossiers.CheminScene(nom);

        // Ouvre la scène de la carte (Assets/Cartographe/Scenes/<nom>.unity), en la créant s'il le faut (une caméra, une
        // lumière ; le sol vient à la première application). Rend faux si on a renoncé à quitter la scène en cours.
        public static bool OuvrirOuCreerScene(string nom)
        {
            string chemin = Dossiers.CheminScene(nom);
            if (SceneManager.GetActiveScene().path == chemin) return true;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return false;
            if (File.Exists(chemin))
            {
                EditorSceneManager.OpenScene(chemin, OpenSceneMode.Single);
                return true;
            }
            Dossiers.Creer(Dossiers.Scenes);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            EditorSceneManager.SaveScene(scene, chemin);
            return true;
        }

        // Enlève la carte de la scène ouverte : sa racine et tout ce qu'il y a dessous (annulable). Vrai s'il y en avait une.
        public static bool Retirer(string nom)
        {
            var racine = TrouverRacine(nom);
            if (!racine) return false;
            Undo.DestroyObjectImmediate(racine.gameObject);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            return true;
        }

        // Le sol : un terrain plat d'une seule couleur sous la racine, créé à la première application, redimensionné ou
        // recoloré ensuite si Claude change « sol ». C'est sur lui que tout se pose (Sol).
        static void AssurerSol(string nomCarte, CarteCartographe racine, CarteJson carte, CarteJson ancienne)
        {
            var sol = carte.sol;
            float taille = sol.taille > 0f ? sol.taille
                : Mathf.Max(400f, Mathf.Ceil(Mathf.Max(carte.plan.largeur, carte.plan.profondeur) * 1.5f / 100f) * 100f);
            Color couleur = CouleurOu(sol.couleur, new Color(0.56f, 0.6f, 0.35f));
            Dossiers.Creer(Dossiers.Terrains);
            string fichier = Dossiers.NomFichier(nomCarte);

            // La texture et la couche avant le terrain : une importation pendant qu'il est modifié peut le faire relire du disque.
            string cheminTexture = $"{Dossiers.Terrains}/{fichier}_sol.png";
            bool couleurChangee = ancienne == null || (ancienne.sol?.couleur ?? "") != (sol.couleur ?? "");
            if (!File.Exists(cheminTexture) || couleurChangee)
            {
                var texture = new Texture2D(4, 4, TextureFormat.RGBA32, false);
                var pixels = new Color[16];
                for (int i = 0; i < pixels.Length; i++) pixels[i] = couleur;
                texture.SetPixels(pixels);
                texture.Apply();
                File.WriteAllBytes(cheminTexture, texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(cheminTexture, ImportAssetOptions.ForceUpdate);
            }
            string cheminCouche = $"{Dossiers.Terrains}/{fichier}_couche.terrainlayer";
            var couche = AssetDatabase.LoadAssetAtPath<TerrainLayer>(cheminCouche);
            if (!couche)
            {
                couche = new TerrainLayer();
                AssetDatabase.CreateAsset(couche, cheminCouche);
            }
            couche.diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(cheminTexture);
            couche.tileSize = new Vector2(taille, taille);
            EditorUtility.SetDirty(couche);

            string cheminDonnees = $"{Dossiers.Terrains}/{fichier}.asset";
            var donnees = AssetDatabase.LoadAssetAtPath<TerrainData>(cheminDonnees);
            if (!donnees)
            {
                donnees = new TerrainData { heightmapResolution = 513 };
                AssetDatabase.CreateAsset(donnees, cheminDonnees);
            }
            donnees.size = new Vector3(taille, 100f, taille);
            donnees.terrainLayers = new[] { couche };
            EditorUtility.SetDirty(donnees);

            var existant = racine.transform.Find(NomSol);
            GameObject objet;
            if (existant) objet = existant.gameObject;
            else
            {
                objet = Terrain.CreateTerrainGameObject(donnees);
                objet.name = NomSol;
                objet.transform.SetParent(racine.transform, false);
                Undo.RegisterCreatedObjectUndo(objet, "Cartographe : sol");
            }
            var terrain = objet.GetComponent<Terrain>();
            terrain.terrainData = donnees;
            var collision = objet.GetComponent<TerrainCollider>();
            if (collision) collision.terrainData = donnees;
            var pipeline = GraphicsSettings.currentRenderPipeline;
            if (pipeline && pipeline.defaultTerrainMaterial) terrain.materialTemplate = pipeline.defaultTerrainMaterial;
            // Une seule couleur : la texture de base suffit, même de près.
            terrain.basemapDistance = 5000f;
            objet.transform.position = new Vector3(carte.plan.centreX - taille / 2f, 0f, carte.plan.centreZ - taille / 2f);
        }

        // ───────────────────────── Matériaux ─────────────────────────

        static Color CouleurOu(string hex, Color parDefaut)
        {
            if (string.IsNullOrEmpty(hex)) return parDefaut;
            string html = hex.Trim();
            if (!html.StartsWith("#")) html = "#" + html;
            return ColorUtility.TryParseHtmlString(html, out var couleur) ? couleur : parDefaut;
        }

        // Un matériau par couleur (Genere/Materiaux/Couleur_rrggbb.mat), créé une fois et partagé.
        static Material Materiau(string hex, Color parDefaut)
        {
            Color couleur = CouleurOu(hex, parDefaut);
            string nom = "Couleur_" + ColorUtility.ToHtmlStringRGB(couleur);
            string chemin = $"{Dossiers.Materiaux}/{nom}.mat";
            var materiau = AssetDatabase.LoadAssetAtPath<Material>(chemin);
            if (materiau) return materiau;
            Dossiers.Creer(Dossiers.Materiaux);
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) shader = Shader.Find("Standard");
            materiau = new Material(shader) { name = nom };
            if (materiau.HasProperty("_BaseColor")) materiau.SetColor("_BaseColor", couleur);
            if (materiau.HasProperty("_Color")) materiau.SetColor("_Color", couleur);
            AssetDatabase.CreateAsset(materiau, chemin);
            return materiau;
        }

        // ───────────────────────── Le plan au sol ─────────────────────────

        // Pose (ou met à jour, ou cache) l'image du plan sur un quad à plat sous la racine, au calage décidé par Claude
        // (carte.json) et avec l'affichage choisi dans la fenêtre (demande.json).
        public static void AfficherPlan(string nomCarte, PlanJson plan, AffichagePlanJson affichage, string imageParDefaut)
        {
            terrains = null;
            var racine = TrouverRacine(nomCarte);
            if (!racine) return;
            var existant = racine.transform.Find(NomPlan);
            string chemin = string.IsNullOrEmpty(plan?.image) ? imageParDefaut : plan.image;
            var texture = string.IsNullOrEmpty(chemin) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(chemin);
            if (!texture || plan == null || plan.largeur <= 0f || plan.profondeur <= 0f || !affichage.visible)
            {
                if (existant) existant.gameObject.SetActive(false);
                return;
            }
            GameObject objet;
            if (existant)
            {
                objet = existant.gameObject;
                Undo.RecordObject(objet.transform, "Cartographe : plan");
                objet.SetActive(true);
            }
            else
            {
                objet = GameObject.CreatePrimitive(PrimitiveType.Quad);
                objet.name = NomPlan;
                Object.DestroyImmediate(objet.GetComponent<Collider>());
                objet.transform.SetParent(racine.transform, false);
                var rendu = objet.GetComponent<MeshRenderer>();
                rendu.shadowCastingMode = ShadowCastingMode.Off;
                rendu.receiveShadows = false;
                Undo.RegisterCreatedObjectUndo(objet, "Cartographe : plan");
            }
            // Le quad regarde -Z ; tourné de 90° autour de X, il regarde le ciel et le haut de l'image est au nord.
            objet.transform.SetPositionAndRotation(new Vector3(plan.centreX, Sol(plan.centreX, plan.centreZ) + affichage.hauteur, plan.centreZ), Quaternion.Euler(90f, 0f, 0f));
            objet.transform.localScale = new Vector3(plan.largeur, plan.profondeur, 1f);
            objet.GetComponent<MeshRenderer>().sharedMaterial = MateriauPlan(nomCarte, texture, affichage.opacite);
            EditorSceneManager.MarkSceneDirty(racine.gameObject.scene);
        }

        static Material MateriauPlan(string nomCarte, Texture2D texture, float opacite)
        {
            Dossiers.Creer(Dossiers.Materiaux);
            string chemin = $"{Dossiers.Materiaux}/Plan_{Dossiers.NomFichier(nomCarte)}.mat";
            var materiau = AssetDatabase.LoadAssetAtPath<Material>(chemin);
            if (!materiau)
            {
                var shader = Shader.Find("Universal Render Pipeline/Unlit");
                if (!shader) shader = Shader.Find("Unlit/Transparent");
                materiau = new Material(shader) { name = "Plan_" + nomCarte };
                if (materiau.HasProperty("_Surface"))
                {
                    // Le réglage « Transparent » du shader URP, comme le fait l'inspecteur.
                    materiau.SetFloat("_Surface", 1f);
                    materiau.SetFloat("_Blend", 0f);
                    materiau.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                    materiau.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                    materiau.SetFloat("_ZWrite", 0f);
                    materiau.SetOverrideTag("RenderType", "Transparent");
                    materiau.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    materiau.renderQueue = (int)RenderQueue.Transparent;
                }
                AssetDatabase.CreateAsset(materiau, chemin);
            }
            var teinte = new Color(1f, 1f, 1f, Mathf.Clamp01(opacite));
            if (materiau.HasProperty("_BaseMap")) materiau.SetTexture("_BaseMap", texture);
            if (materiau.HasProperty("_MainTex")) materiau.SetTexture("_MainTex", texture);
            if (materiau.HasProperty("_BaseColor")) materiau.SetColor("_BaseColor", teinte);
            if (materiau.HasProperty("_Color")) materiau.SetColor("_Color", teinte);
            EditorUtility.SetDirty(materiau);
            return materiau;
        }

        // ───────────────────────── L'état de la scène, pour la demande ─────────────────────────

        // Chaque élément tel qu'il est vraiment dans la scène, et s'il a été déplacé par rapport à carte.json.
        public static EtatElementJson[] Etat(string nom)
        {
            var racine = TrouverRacine(nom);
            if (!racine) return new EtatElementJson[0];
            terrains = null;
            var avant = ElementsParId(LireSansErreur(racine.derniereCarteAppliquee));
            var liste = new List<EtatElementJson>();
            foreach (var element in racine.GetComponentsInChildren<ElementCarte>(true))
            {
                var t = element.transform;
                var source = PrefabUtility.GetCorrespondingObjectFromSource(element.gameObject);
                var etat = new EtatElementJson
                {
                    id = element.id, type = element.type, etiquette = element.etiquette, prefab = source ? source.name : "",
                    x = Arrondi(t.position.x), y = Arrondi(t.position.y), z = Arrondi(t.position.z),
                    angle = Arrondi(Mathf.Repeat(t.eulerAngles.y, 360f)), echelle = Arrondi(t.localScale.x / EchelleBase(element.gameObject).x),
                    verrouille = element.verrouille,
                };
                if (avant.TryGetValue(element.id ?? "", out var reference))
                    etat.deplace = Vector3.Distance(PositionAttendue(reference), t.position) > 0.05f
                                   || (EstPosable(reference) && Mathf.Abs(Mathf.DeltaAngle(reference.angle, t.eulerAngles.y)) > 0.5f);
                liste.Add(etat);
            }
            return liste.ToArray();
        }

        static Vector3 PositionAttendue(ElementJson e)
        {
            if (EstPosable(e)) return new Vector3(e.x, e.y + (e.auSol ? Sol(e.x, e.z) : 0f), e.z);
            if (e.type == "masque") return new Vector3(e.origineX, Sol(e.origineX, e.origineZ), e.origineZ);
            var points = Points2D(e.points);
            if (points.Count == 0) return Vector3.zero;
            var centre = Centre(points);
            return new Vector3(centre.x, Sol(centre.x, centre.y), centre.y);
        }

        public static TerrainJson InfosTerrain()
        {
            terrains = null;
            var terrain = Terrain.activeTerrain;
            if (!terrain && Terrain.activeTerrains.Length > 0) terrain = Terrain.activeTerrains[0];
            if (!terrain || !terrain.terrainData) return new TerrainJson();
            return new TerrainJson
            {
                present = true, x = terrain.transform.position.x, z = terrain.transform.position.z,
                taille = terrain.terrainData.size.x, solAuCentre = Arrondi(Sol(0f, 0f)),
            };
        }

        static float Arrondi(float v) => Mathf.Round(v * 100f) / 100f;
    }
}
