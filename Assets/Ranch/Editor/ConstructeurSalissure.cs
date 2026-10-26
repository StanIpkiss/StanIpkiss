using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // La saleté évolutive du cheval (voir Salissure) : la texture de boue (couleur + relief, calculées une fois dans Genere/Textures, jamais
    // écrasées), le matériau des « coques » de boue, le composant sur le prefab du cheval, et, pour essayer, une flaque de boue et un champ
    // de terre dans le bac à sable (prefabs Decor/ZoneBoue et Decor/ZoneTerre : une surface plate et sa ZoneSalissante).
    // Pour un bac à sable déjà construit : Migrations « Chevaux : saleté évolutive (boue, terre, poussière) ».
    public static partial class ConstructeurScene
    {
        const string PrefabZoneBoue = "ZoneBoue", PrefabZoneTerre = "ZoneTerre";
        static readonly Vector3 PositionZoneBoue = new Vector3(22f, 0f, 28f), PositionZoneTerre = new Vector3(22f, 0f, 38f);

        // ───── La texture de boue ─────

        // Deux textures (couleur, normale) de 256 × 256. Le canal alpha de la couleur est le « masque de couverture » : plus il est haut, plus
        // la boue tient (le matériau découpe tout ce qui est sous le seuil, et le seuil descend quand le cheval se salit). Il augmente vers le
        // bas de la texture (sur les pattes et le ventre, le bas d'une face est le bas du morceau) : la boue apparaît d'abord en bas, par taches,
        // puis monte et couvre. La couleur est un gris chaud qui varie avec les bosses (que la couleur de la matière vient teinter).
        static Texture2D[] TexturesBoue()
        {
            const string dossier = DossierGenere + "/Textures";
            const string cheminCouleur = dossier + "/BoueChevalCouleur.png", cheminNormale = dossier + "/BoueChevalNormale.png";
            var couleurExistante = AssetDatabase.LoadAssetAtPath<Texture2D>(cheminCouleur);
            var normaleExistante = AssetDatabase.LoadAssetAtPath<Texture2D>(cheminNormale);
            if (couleurExistante && normaleExistante) return new[] { couleurExistante, normaleExistante };
            CreerDossier(DossierGenere, "Textures");

            const int T = 256;
            var hasard = new System.Random(4711);
            // Bruit de valeurs qui se raccorde sur lui-même, à plusieurs échelles.
            float[] Grille(int p)
            {
                var g = new float[p * p];
                for (int i = 0; i < g.Length; i++) g[i] = (float)hasard.NextDouble();
                return g;
            }
            float Lisse(float t) => t * t * (3f - 2f * t);
            float Valeur(float[] g, int p, float u, float v)
            {
                float x = u * p, y = v * p;
                int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
                float fx = Lisse(x - x0), fy = Lisse(y - y0);
                int a = ((x0 % p) + p) % p, b = (((x0 + 1) % p) + p) % p, c = ((y0 % p) + p) % p, d = (((y0 + 1) % p) + p) % p;
                return Mathf.Lerp(Mathf.Lerp(g[c * p + a], g[c * p + b], fx), Mathf.Lerp(g[d * p + a], g[d * p + b], fx), fy);
            }

            var echelles = new[] { 4, 8, 16, 32, 64 };
            var amplitudes = new[] { 0.45f, 0.28f, 0.16f, 0.07f, 0.04f };
            var grilles = new float[echelles.Length][];
            for (int i = 0; i < echelles.Length; i++) grilles[i] = Grille(echelles[i]);
            // Des éclaboussures : des taches rondes à bord doux, semées au hasard.
            var taches = new List<Vector3>();
            for (int i = 0; i < 46; i++) taches.Add(new Vector3((float)hasard.NextDouble(), (float)hasard.NextDouble(), Mathf.Lerp(0.015f, 0.07f, (float)hasard.NextDouble())));

            var bosse = new float[T * T];
            float min = float.MaxValue, max = float.MinValue;
            for (int y = 0; y < T; y++)
                for (int x = 0; x < T; x++)
                {
                    float u = x / (float)T, v = y / (float)T;
                    float h = 0f;
                    for (int i = 0; i < echelles.Length; i++) h += amplitudes[i] * Valeur(grilles[i], echelles[i], u, v);
                    float gouttes = 0f;
                    foreach (var t in taches)
                    {
                        float dx = Mathf.Abs(u - t.x), dy = Mathf.Abs(v - t.y);
                        dx = Mathf.Min(dx, 1f - dx);
                        dy = Mathf.Min(dy, 1f - dy);
                        gouttes = Mathf.Max(gouttes, Mathf.Exp(-(dx * dx + dy * dy) / (t.z * t.z)));
                    }
                    h = 0.7f * h + 0.3f * gouttes;
                    bosse[y * T + x] = h;
                    min = Mathf.Min(min, h);
                    max = Mathf.Max(max, h);
                }

            var couleur = new Color32[T * T];
            var normale = new Color32[T * T];
            var masque = new float[T * T];
            float mMin = float.MaxValue, mMax = float.MinValue;
            for (int y = 0; y < T; y++)
                for (int x = 0; x < T; x++)
                {
                    float h = (bosse[y * T + x] - min) / (max - min);
                    bosse[y * T + x] = h;
                    float bas = Mathf.Pow(1f - y / (float)(T - 1), 1.3f);
                    float m = 0.55f * h + 0.45f * bas;
                    masque[y * T + x] = m;
                    mMin = Mathf.Min(mMin, m);
                    mMax = Mathf.Max(mMax, m);
                }
            for (int y = 0; y < T; y++)
                for (int x = 0; x < T; x++)
                {
                    int i = y * T + x;
                    float h = bosse[i];
                    // Le masque étalé de 0 à 0,97 : à seuil 1 rien ne passe, à 0 tout passe.
                    float alpha = (masque[i] - mMin) / (mMax - mMin) * 0.97f;
                    float g = 0.55f + 0.45f * h;
                    couleur[i] = new Color32((byte)(g * 255f), (byte)(g * 0.96f * 255f), (byte)(g * 0.92f * 255f), (byte)(alpha * 255f));
                    // Le relief : la pente de la bosse (les bords se raccordent).
                    float dx = bosse[y * T + (x + 1) % T] - bosse[y * T + (x + T - 1) % T];
                    float dy = bosse[((y + 1) % T) * T + x] - bosse[((y + T - 1) % T) * T + x];
                    var n = new Vector3(-dx * 6f, -dy * 6f, 1f).normalized;
                    normale[i] = new Color32((byte)((n.x * 0.5f + 0.5f) * 255f), (byte)((n.y * 0.5f + 0.5f) * 255f), (byte)((n.z * 0.5f + 0.5f) * 255f), 255);
                }

            EcrireTexture(cheminCouleur, couleur, T, false);
            EcrireTexture(cheminNormale, normale, T, true);
            return new[] { AssetDatabase.LoadAssetAtPath<Texture2D>(cheminCouleur), AssetDatabase.LoadAssetAtPath<Texture2D>(cheminNormale) };
        }

        static void EcrireTexture(string chemin, Color32[] pixels, int taille, bool normale)
        {
            var texture = new Texture2D(taille, taille, TextureFormat.RGBA32, false);
            texture.SetPixels32(pixels);
            File.WriteAllBytes(chemin, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(chemin);
            var reglage = (TextureImporter)AssetImporter.GetAtPath(chemin);
            reglage.textureType = normale ? TextureImporterType.NormalMap : TextureImporterType.Default;
            reglage.alphaSource = TextureImporterAlphaSource.FromInput;
            // Le canal alpha est un masque, pas une transparence : pas de bords étalés.
            reglage.alphaIsTransparency = false;
            reglage.wrapMode = TextureWrapMode.Clamp;
            reglage.mipmapEnabled = true;
            // La couleur est lisible par le jeu : le lavage y perce des trous (voir Salissure.Nettoyer).
            reglage.isReadable = !normale;
            reglage.SaveAndReimport();
        }

        // La texture de boue d'avant le lavage local : on la rend lisible par le jeu (une copie est percée là où le jet frappe).
        static bool RendreBoueLisible()
        {
            var reglage = AssetImporter.GetAtPath(DossierGenere + "/Textures/BoueChevalCouleur.png") as TextureImporter;
            if (reglage == null || reglage.isReadable) return false;
            reglage.isReadable = true;
            reglage.SaveAndReimport();
            return true;
        }

        // Le matériau des coques : URP Lit, découpe par seuil (le seuil, la couleur et le lustre sont posés par cheval, voir Salissure).
        static Material MateriauCoqueSalete()
        {
            var textures = TexturesBoue();
            RendreBoueLisible();
            var materiau = Materiau("CoqueSaleteCheval", new Color(0.35f, 0.25f, 0.17f));
            materiau.SetTexture("_BaseMap", textures[0]);
            materiau.SetTexture("_BumpMap", textures[1]);
            materiau.EnableKeyword("_NORMALMAP");
            materiau.SetFloat("_BumpScale", 1.3f);
            materiau.SetFloat("_AlphaClip", 1f);
            materiau.SetFloat("_Cutoff", 0.5f);
            materiau.EnableKeyword("_ALPHATEST_ON");
            materiau.SetOverrideTag("RenderType", "TransparentCutout");
            materiau.renderQueue = 2450;
            materiau.SetFloat("_Smoothness", 0.15f);
            materiau.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(materiau);
            AssetDatabase.SaveAssets();
            return materiau;
        }

        // ───── Sur le cheval ─────

        // Le composant Salissure sur un cheval (prefab ou modèle en construction), avec le matériau des coques.
        static void AjouterSalissure(GameObject cheval)
        {
            var salissure = cheval.GetComponent<Salissure>();
            if (!salissure) salissure = cheval.AddComponent<Salissure>();
            Lier(salissure, "materiauCoque", MateriauCoqueSalete());
        }

        static bool AjouterSalissureAuCheval()
        {
            var prefab = TrouverPrefab(PrefabCheval);
            if (!prefab) return false;
            bool change = false;
            var materiau = MateriauCoqueSalete();
            ModifierPrefab(AssetDatabase.GetAssetPath(prefab), contenu =>
            {
                var existante = contenu.GetComponent<Salissure>();
                if (existante)
                {
                    var propriete = new SerializedObject(existante).FindProperty("materiauCoque");
                    if (propriete != null && propriete.objectReferenceValue) return false;
                }
                AjouterSalissure(contenu);
                change = true;
                return true;
            });
            return change;
        }

        // La brosse regarde maintenant jusqu'aux sabots : sa hauteur et son cadrage s'élargissent (seulement si Benjamin n'y a pas touché).
        static bool AjusterBrosseAuxPattes()
        {
            var prefab = TrouverPrefab(PrefabBrosseBox);
            if (!prefab) return false;
            bool change = false;
            ModifierPrefab(AssetDatabase.GetAssetPath(prefab), contenu =>
            {
                var brosse = contenu.GetComponent<BrosseBox>();
                if (!brosse) return false;
                var objet = new SerializedObject(brosse);
                change |= Remplacer(objet, "limitesHauteur", new Vector2(0.95f, 1.65f), new Vector2(0.15f, 1.65f));
                change |= Remplacer(objet, "hauteurDepart", 1.3f, 1f);
                change |= Remplacer(objet, "positionCadrage", new Vector3(-1.3f, 1.4f, 0f), new Vector3(-1.2f, 1f, 0f));
                change |= Remplacer(objet, "pointVise", new Vector3(0f, 1.2f, 0f), new Vector3(0f, 0.8f, 0f));
                if (change) objet.ApplyModifiedPropertiesWithoutUndo();
                return change;
            });
            return change;
        }

        static bool Remplacer(SerializedObject objet, string champ, Vector2 ancien, Vector2 nouveau)
        {
            var p = objet.FindProperty(champ);
            if (p == null || (p.vector2Value - ancien).sqrMagnitude > 0.0001f) return false;
            p.vector2Value = nouveau;
            return true;
        }

        static bool Remplacer(SerializedObject objet, string champ, Vector3 ancien, Vector3 nouveau)
        {
            var p = objet.FindProperty(champ);
            if (p == null || (p.vector3Value - ancien).sqrMagnitude > 0.0001f) return false;
            p.vector3Value = nouveau;
            return true;
        }

        static bool Remplacer(SerializedObject objet, string champ, float ancien, float nouveau)
        {
            var p = objet.FindProperty(champ);
            if (p == null || Mathf.Abs(p.floatValue - ancien) > 0.0001f) return false;
            p.floatValue = nouveau;
            return true;
        }

        // ───── Des sols qui salissent (pour essayer) ─────

        // Une surface plate (blockout) et sa zone qui salit : de la boue luisante ou de la terre battue.
        static Transform ConstruireModeleZoneSalissante(string nom, MatiereSale matiere, Color couleur, float lustre)
        {
            var r = new GameObject(nom).transform;
            var materiau = Materiau("Sol" + nom, couleur);
            materiau.SetFloat("_Smoothness", lustre);
            EditorUtility.SetDirty(materiau);
            Bloc(PrimitiveType.Cube, "Surface", r, new Vector3(0f, 0.01f, 0f), new Vector3(8f, 0.02f, 6f), materiau, false);
            var zone = r.gameObject.AddComponent<ZoneSalissante>();
            Regler(zone, "matiere", p => p.enumValueIndex = (int)matiere);
            Regler(zone, "taille", p => p.vector2Value = new Vector2(8f, 6f));
            return r;
        }

        static void PoserZonesSalissantes(List<string> faits)
        {
            if (!TrouverDansScene(t => t.name == PrefabZoneBoue))
            {
                var boue = InstancierPrefab(PrefabZoneBoue, () => ConstruireModeleZoneSalissante(PrefabZoneBoue, MatiereSale.Boue, new Color(0.2f, 0.13f, 0.09f), 0.6f),
                    PositionZoneBoue, Quaternion.identity, "Decor");
                boue.name = PrefabZoneBoue;
                faits.Add("flaque de boue");
            }
            if (!TrouverDansScene(t => t.name == PrefabZoneTerre))
            {
                var terre = InstancierPrefab(PrefabZoneTerre, () => ConstruireModeleZoneSalissante(PrefabZoneTerre, MatiereSale.Terre, new Color(0.45f, 0.34f, 0.22f), 0.05f),
                    PositionZoneTerre, Quaternion.identity, "Decor");
                terre.name = PrefabZoneTerre;
                faits.Add("champ de terre");
            }
        }

        [MenuItem("Ranch/Migrations/Chevaux : saleté évolutive (boue, terre, poussière)")]
        public static void AjouterSaleteEvolutive()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Ranch : quitte le mode Play avant cette migration.");
                return;
            }
            var faits = new List<string>();
            if (AjouterSalissureAuCheval()) faits.Add("saleté sur le prefab du cheval");
            if (AjusterBrosseAuxPattes()) faits.Add("brosse : cadrage jusqu'aux sabots");
            if (EditorSceneManager.GetActiveScene().path == CheminBacASable) PoserZonesSalissantes(faits);
            else Debug.Log($"Ranch : ouvre le bac à sable ({CheminBacASable}) pour y poser aussi une flaque de boue et un champ de terre.");
            if (faits.Count == 0)
            {
                Debug.Log("Ranch : la saleté évolutive est déjà en place, rien n'est ajouté.");
                return;
            }
            AssetDatabase.SaveAssets();
            if (EditorSceneManager.GetActiveScene().path == CheminBacASable) EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log($"Ranch : saleté : {string.Join(", ", faits)}. Enregistre la scène.");
        }
    }
}
