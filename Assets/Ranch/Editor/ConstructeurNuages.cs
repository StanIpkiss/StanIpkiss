using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ranch.Editeur
{
    // Les nuages de la carte principale : le prefab Meteo/Nuages (créé une fois, jamais écrasé), un dôme de 1,7 km de
    // rayon au-dessus du joueur, avec sa texture de nuages qui se répète (Genere/Meteo). Pour une carte déjà
    // construite : Migrations/AmeliorationNuages.
    public static partial class ConstructeurScene
    {
        const string PrefabNuages = "Nuages", DossierGenereMeteo = DossierGenere + "/Meteo";
        // Le dôme : rayon (m), hauteur au-dessus du joueur au centre et au bord (m).
        const float RayonDome = 1650f, HauteurDome = 480f, HauteurBordDome = 220f;

        // Les nuages dans la scène ouverte. Rien s'ils y sont déjà ; faux dans ce cas.
        static bool AjouterNuages()
        {
            if (Object.FindAnyObjectByType<Nuages>(FindObjectsInactive.Include)) return false;
            var nuages = InstancierPrefab(PrefabNuages, ConstruireModeleNuages, Vector3.zero, Quaternion.identity, DossierMeteo);
            nuages.name = PrefabNuages;
            return true;
        }

        static Transform ConstruireModeleNuages()
        {
            var racine = new GameObject(PrefabNuages);
            racine.AddComponent<MeshFilter>().sharedMesh = MeshDomeNuages();
            var rendu = racine.AddComponent<MeshRenderer>();
            rendu.sharedMaterial = MateriauNuages();
            rendu.shadowCastingMode = ShadowCastingMode.Off;
            rendu.receiveShadows = false;
            var nuages = racine.AddComponent<Nuages>();
            Lier(nuages, "rendu", rendu);
            return racine.transform;
        }

        // Le dôme (Genere/Meteo/DomeNuages.asset) : des anneaux de plus en plus bas vers le bord (comme la voûte du
        // ciel), opaques au milieu et transparents au bord (couleur des sommets), UV en kilomètres.
        static Mesh MeshDomeNuages()
        {
            const string chemin = DossierGenereMeteo + "/DomeNuages.asset";
            var existant = AssetDatabase.LoadAssetAtPath<Mesh>(chemin);
            if (existant) return existant;
            CreerDossier(DossierGenere, "Meteo");
            const int anneaux = 32, secteurs = 72;
            var sommets = new System.Collections.Generic.List<Vector3>();
            var uv = new System.Collections.Generic.List<Vector2>();
            var couleurs = new System.Collections.Generic.List<Color>();
            var triangles = new System.Collections.Generic.List<int>();
            void Sommet(float r, float angle)
            {
                float t = r / RayonDome;
                var p = new Vector3(Mathf.Cos(angle) * r, HauteurDome - (HauteurDome - HauteurBordDome) * t * t, Mathf.Sin(angle) * r);
                sommets.Add(p);
                uv.Add(new Vector2(p.x, p.z) / 1000f);
                couleurs.Add(new Color(1f, 1f, 1f, 1f - Lisse((t - 0.45f) / 0.55f)));
            }
            Sommet(0f, 0f);
            for (int a = 1; a <= anneaux; a++)
                for (int s = 0; s < secteurs; s++)
                    Sommet(RayonDome * a / anneaux, s * Mathf.PI * 2f / secteurs);
            // Les faces regardent vers le bas (on les voit d'en dessous) ; le matériau les dessine des deux côtés.
            for (int s = 0; s < secteurs; s++) triangles.AddRange(new[] { 0, 1 + s, 1 + (s + 1) % secteurs });
            for (int a = 1; a < anneaux; a++)
                for (int s = 0; s < secteurs; s++)
                {
                    int i0 = 1 + (a - 1) * secteurs + s, i1 = 1 + (a - 1) * secteurs + (s + 1) % secteurs;
                    int j0 = i0 + secteurs, j1 = i1 + secteurs;
                    triangles.AddRange(new[] { i0, j0, j1, i0, j1, i1 });
                }
            var mesh = new Mesh { name = "DomeNuages" };
            mesh.SetVertices(sommets);
            mesh.SetUVs(0, uv);
            mesh.SetColors(couleurs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, chemin);
            return mesh;
        }

        // Le matériau (créé une fois) : une copie du matériau de particules d'URP (transparent, sans éclairage, avec la
        // brume, et la couleur des sommets qui efface le bord du dôme), dessiné des deux côtés, avec la texture des nuages.
        static Material MateriauNuages()
        {
            string chemin = $"{DossierMateriaux}/Nuages.mat";
            var existant = AssetDatabase.LoadAssetAtPath<Material>(chemin);
            if (existant) return existant;
            CreerDossier(DossierRanch, "Genere");
            CreerDossier(DossierGenere, "Materiaux");
            var source = AssetDatabase.LoadAssetAtPath<Material>(CheminMateriauParticules);
            var materiau = source ? new Material(source) : new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            var texture = TextureNuages();
            if (materiau.HasProperty("_BaseMap")) materiau.SetTexture("_BaseMap", texture);
            if (materiau.HasProperty("_MainTex")) materiau.SetTexture("_MainTex", texture);
            if (materiau.HasProperty("_BaseColor")) materiau.SetColor("_BaseColor", Color.white);
            if (materiau.HasProperty("_Cull")) materiau.SetFloat("_Cull", (float)CullMode.Off);
            AssetDatabase.CreateAsset(materiau, chemin);
            return materiau;
        }

        // Des cumulus vus d'en dessous (Genere/Meteo/Nuages.png, créée une fois) : un bruit doux à cinq échelles qui se
        // répète d'un bord à l'autre ; au-dessus d'un seuil, du nuage, aux bords effilochés ; le cœur des gros nuages est
        // un peu gris (leur épaisseur), le ciel entre eux transparent.
        static Texture2D TextureNuages()
        {
            const string chemin = DossierGenereMeteo + "/Nuages.png";
            var existante = AssetDatabase.LoadAssetAtPath<Texture2D>(chemin);
            if (existante) return existante;
            CreerDossier(DossierGenere, "Meteo");
            const int cote = 512;
            var pixels = new Color32[cote * cote];
            for (int y = 0; y < cote; y++)
                for (int x = 0; x < cote; x++)
                {
                    float densite = 0.5f * BruitDoux(x, y, cote, 128) + 0.25f * BruitDoux(x + 31, y + 7, cote, 64)
                                    + 0.13f * BruitDoux(x + 3, y + 59, cote, 32) + 0.07f * BruitDoux(x + 71, y + 13, cote, 16)
                                    + 0.05f * BruitDoux(x + 17, y + 43, cote, 8);
                    float alpha = Lisse((densite - 0.5f) / 0.18f);
                    float gris = Mathf.Lerp(1f, 0.74f, Lisse((densite - 0.62f) / 0.2f));
                    pixels[y * cote + x] = new Color(gris, gris, gris * 1.02f, alpha);
                }
            var texture = new Texture2D(cote, cote, TextureFormat.RGBA32, false);
            texture.SetPixels32(pixels);
            System.IO.File.WriteAllBytes(chemin, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(chemin, ImportAssetOptions.ForceUpdate);
            var importeur = (TextureImporter)AssetImporter.GetAtPath(chemin);
            importeur.alphaIsTransparency = true;
            importeur.wrapMode = TextureWrapMode.Repeat;
            importeur.mipmapEnabled = true;
            importeur.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(chemin);
        }
    }
}
