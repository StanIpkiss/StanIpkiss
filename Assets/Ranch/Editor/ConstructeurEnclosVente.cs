using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Le prefab de l'ENCLOS DE VENTE (2026-11-10, Benjamin : « pour l'instant, juste un prefab ; je ferai les assets pour que ce soit joli ») :
    // Prefabs/Commerces/EnclosVente, créé tout seul la première fois (puis plus jamais écrasé : c'est le sien), ou par
    // « Ranch > Commerces > Créer le prefab de l'enclos de vente ». Une clôture PROVISOIRE (poteaux et deux planches, l'entrée de 2,4 m au
    // milieu du côté -Z), un sol de terre, et le script EnclosVente (8 × 6 m, 5 bêtes). À poser à la main à côté de la boucherie.
    [InitializeOnLoad]
    static class CreationEnclosVente
    {
        static CreationEnclosVente() => EditorApplication.delayCall += ConstructeurScene.CreerEnclosVenteSiAbsent;
    }

    public static partial class ConstructeurScene
    {
        const string PrefabEnclosVente = "EnclosVente", DossierCommerces = "Commerces";

        internal static void CreerEnclosVenteSiAbsent()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || TrouverPrefab(PrefabEnclosVente)) return;
            var prefab = PrefabModele(PrefabEnclosVente, ConstruireModeleEnclosVente, DossierCommerces);
            if (prefab) Debug.Log($"Ranch : prefab de l'enclos de vente créé : {AssetDatabase.GetAssetPath(prefab)} (à poser à côté de la boucherie).", prefab);
        }

        [OutilRanch("Ranch/Commerces/Créer le prefab de l'enclos de vente")]
        static void CreerPrefabEnclosVente()
        {
            var existant = TrouverPrefab(PrefabEnclosVente);
            if (existant)
            {
                Debug.Log($"Ranch : le prefab de l'enclos de vente existe déjà ({AssetDatabase.GetAssetPath(existant)}) : il n'est pas écrasé.", existant);
                EditorGUIUtility.PingObject(existant);
                return;
            }
            var prefab = PrefabModele(PrefabEnclosVente, ConstruireModeleEnclosVente, DossierCommerces);
            EditorGUIUtility.PingObject(prefab);
        }

        // Les matériaux déjà générés (Cloture, Terre) pris tels quels — surtout pas CreerMateriaux(), qui remet la couleur de TOUS les
        // matériaux générés (les retouches de Benjamin seraient perdues) ; créés seulement s'ils manquent.
        static Material MateriauEnclos(string nom, Color couleur)
        {
            string chemin = $"{DossierMateriaux}/{nom}.mat";
            var materiau = AssetDatabase.LoadAssetAtPath<Material>(chemin);
            if (materiau) return materiau;
            materiau = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = couleur };
            CreerDossier(DossierGenere, "Materiaux");
            AssetDatabase.CreateAsset(materiau, chemin);
            return materiau;
        }

        static Transform ConstruireModeleEnclosVente() => ConstruireModeleEnclosVente(8f, 6f, 2.4f);

        static Transform ConstruireModeleEnclosVente(float largeur, float profondeur, float entree, float quai = 0f)
        {
            const float ecartPoteaux = 2f;
            Material bois = MateriauEnclos("Cloture", new Color(0.93f, 0.91f, 0.86f)), terre = MateriauEnclos("Terre", new Color(0.42f, 0.35f, 0.25f));
            var racine = new GameObject(PrefabEnclosVente).transform;
            racine.gameObject.AddComponent<EnclosVente>();
            var cloture = new GameObject("Cloture (provisoire)").transform;
            cloture.SetParent(racine, false);

            Bloc(PrimitiveType.Cube, "Sol", racine, new Vector3(0f, 0.01f, 0f), new Vector3(largeur, 0.02f, profondeur), terre, false);

            // un côté : des poteaux tous les ~2 m, deux planches ; l'entrée (si demandée) laisse un trou au milieu
            void Cote(Vector3 a, Vector3 b, float trou)
            {
                bool avecEntree = trou > 0f;
                float longueur = Vector3.Distance(a, b);
                Vector3 dir = (b - a).normalized;
                int n = Mathf.Max(1, Mathf.RoundToInt(longueur / ecartPoteaux));
                for (int i = 0; i <= n; i++)
                {
                    Vector3 p = Vector3.Lerp(a, b, i / (float)n);
                    if (avecEntree && Mathf.Abs(Vector3.Dot(p - (a + b) / 2f, dir)) < trou / 2f - 0.01f) continue;
                    Bloc(PrimitiveType.Cube, "Poteau", cloture, p + Vector3.up * 0.6f, new Vector3(0.14f, 1.2f, 0.14f), bois);
                }
                var morceaux = avecEntree
                    ? new[] { (a, (a + b) / 2f - dir * trou / 2f), ((a + b) / 2f + dir * trou / 2f, b) }
                    : new[] { (a, b) };
                if (avecEntree)
                {
                    // les deux poteaux de l'entrée
                    Bloc(PrimitiveType.Cube, "Poteau", cloture, (a + b) / 2f - dir * trou / 2f + Vector3.up * 0.65f, new Vector3(0.16f, 1.3f, 0.16f), bois);
                    Bloc(PrimitiveType.Cube, "Poteau", cloture, (a + b) / 2f + dir * trou / 2f + Vector3.up * 0.65f, new Vector3(0.16f, 1.3f, 0.16f), bois);
                }
                foreach (var (debut, fin) in morceaux)
                    foreach (float y in new[] { 0.45f, 0.95f })
                    {
                        var planche = Bloc(PrimitiveType.Cube, "Planche", cloture, (debut + fin) / 2f + Vector3.up * y,
                            new Vector3(0.06f, 0.12f, Vector3.Distance(debut, fin)), bois);
                        planche.transform.localRotation = Quaternion.LookRotation(dir);
                    }
            }

            float x = largeur / 2f, z = profondeur / 2f;
            Cote(new Vector3(-x, 0f, -z), new Vector3(x, 0f, -z), entree);    // le devant, avec l'entrée
            Cote(new Vector3(x, 0f, -z), new Vector3(x, 0f, z), quai);    // (le quai de déchargement, à droite)
            Cote(new Vector3(x, 0f, z), new Vector3(-x, 0f, z), 0f);
            Cote(new Vector3(-x, 0f, z), new Vector3(-x, 0f, -z), 0f);
            if (quai > 0f) ConstruireQuai(racine, new Vector3(x, 0f, 0f), quai, bois);
            return racine;
        }

        // LE QUAI DE DÉCHARGEMENT (2026-12-17, QuaiLivraison ; à l'essai) : une barrière à deux battants dans le côté droit, un poteau avec la lampe et le
        // bouton, des pneus contre lesquels on recule, et devant une allée de gravier bordée de rondins (sans collider) pour s'aligner.
        static void ConstruireQuai(Transform enclos, Vector3 position, float ouverture, Material bois)
        {
            Material gravier = MateriauEnclos("Gravier", new Color(0.55f, 0.52f, 0.47f)), sombre = MateriauEnclos("Pneu", new Color(0.12f, 0.12f, 0.13f));
            var t = new GameObject("Quai").transform;
            t.SetParent(enclos, false);
            t.localPosition = position;
            t.localRotation = Quaternion.Euler(0f, 90f, 0f);   // (son avant sort de l'enclos)
            float demi = ouverture / 2f;
            Bloc(PrimitiveType.Cube, "Allée", t, new Vector3(0f, 0.008f, 14f), new Vector3(ouverture + 0.6f, 0.016f, 28f), gravier, false);
            foreach (float cote in new[] { -1f, 1f })
            {
                Bloc(PrimitiveType.Cube, "Rondin", t, new Vector3(cote * (demi + 0.4f), 0.12f, 14f), new Vector3(0.22f, 0.24f, 28f), bois, false);
                Bloc(PrimitiveType.Cylinder, "Pneu", t, new Vector3(cote * (demi + 0.1f), 0.5f, 0.2f), new Vector3(0.7f, 0.12f, 0.7f), sombre, false).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            }
            Transform Battant(string nom, float cote)
            {
                var pivot = new GameObject(nom).transform;
                pivot.SetParent(t, false);
                pivot.localPosition = new Vector3(cote * demi, 0f, 0f);
                foreach (float y in new[] { 0.45f, 0.95f })
                    Bloc(PrimitiveType.Cube, "Planche", pivot, new Vector3(-cote * (demi - 0.05f) / 2f, y, 0f), new Vector3(demi - 0.1f, 0.12f, 0.06f), bois, false);
                return pivot;
            }
            Transform gauche = Battant("BattantGauche", -1f), droit = Battant("BattantDroit", 1f);
            Bloc(PrimitiveType.Cube, "PoteauBouton", t, new Vector3(demi + 0.6f, 1.1f, 0f), new Vector3(0.18f, 2.2f, 0.18f), bois);
            var lampe = Bloc(PrimitiveType.Sphere, "Lampe", t, new Vector3(demi + 0.6f, 2.35f, 0f), Vector3.one * 0.32f, MateriauEnclos("Lampe", new Color(0.35f, 0.1f, 0.08f)), false);
            var q = t.gameObject.AddComponent<QuaiLivraison>();
            Lier(q, "battantGauche", gauche);
            Lier(q, "battantDroit", droit);
            Lier(q, "lampe", lampe.GetComponent<Renderer>());
            Regler(q, "placeBouton", p => p.vector3Value = new Vector3(demi + 0.6f, 1.35f, 0.14f));
        }
    }
}
