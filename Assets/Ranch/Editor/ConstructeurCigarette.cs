using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ranch.Editeur
{
    // La cigarette (prefab Objets/Cigarette, créé une fois, jamais écrasé) : menu « Ranch > Créer le prefab de la
    // cigarette ». Aucune scène n'est touchée : on la pose où l'on veut, ou on la met dans une case de débogage de
    // l'inventaire. Pour un prefab d'avant les réglages actuels du geste et de la fumée : Migrations/AmeliorationCigarette.
    public static partial class ConstructeurScene
    {
        const string PrefabCigarette = "Cigarette";
        // Dimensions (m) : diamètre, filtre, tabac.
        const float DiametreCigarette = 0.0076f, LongueurFiltre = 0.022f, LongueurTabac = 0.062f;
        // En main, tout près du visage, à hauteur de la bouche, un peu à droite.
        static readonly Vector3 CigaretteEnMain = new Vector3(0.08f, -0.06f, 0.11f);

        [OutilRanch("Ranch/Créer le prefab de la cigarette")]
        public static void CreerPrefabCigarette()
        {
            bool existait = TrouverPrefab(PrefabCigarette);
            var prefab = PrefabModele(PrefabCigarette, ConstruireModeleCigarette, DossierObjets);
            AssetDatabase.SaveAssets();
            Selection.activeObject = prefab;
            EditorGUIUtility.PingObject(prefab);
            Debug.Log(existait
                ? "Ranch : le prefab Cigarette existe déjà, il n'est pas touché."
                : $"Ranch : prefab Cigarette créé dans {DossierPrefabs}/{DossierObjets} (pose-le dans la scène, ou mets « Cigarette » dans une case de débogage de l'inventaire).");
        }

        // Pivot au bout du filtre (aux lèvres), la cigarette le long de Z : filtre, tabac (raccourci quand elle se
        // consume), puis le bout (braise et cendre, avec sa lumière et sa fumée) qui suit la fin du tabac.
        static Transform ConstruireModeleCigarette()
        {
            var filtre = MateriauExistant("FiltreCigarette", new Color(0.85f, 0.55f, 0.25f));
            var papier = MateriauExistant("PapierCigarette", new Color(0.95f, 0.94f, 0.9f));
            var cendre = MateriauExistant("CendreCigarette", new Color(0.45f, 0.44f, 0.42f));
            var braise = MateriauBraise();
            var fumee = MateriauFumee();

            var racine = new GameObject(PrefabCigarette);
            var t = racine.transform;
            Cylindre("Filtre", t, LongueurFiltre / 2f, LongueurFiltre, DiametreCigarette * 1.02f, filtre);
            var tabac = Vide("Tabac", t, new Vector3(0f, 0f, LongueurFiltre));
            Cylindre("Papier", tabac, LongueurTabac / 2f, LongueurTabac, DiametreCigarette, papier);

            var bout = Vide("Bout", t, new Vector3(0f, 0f, LongueurFiltre + LongueurTabac));
            // La braise dépasse à peine du papier (un anneau rougeoyant), la cendre au bout.
            var rendBraise = Cylindre("Braise", bout, -0.0015f, 0.003f, DiametreCigarette * 1.04f, braise);
            Cylindre("Cendre", bout, 0.0022f, 0.0044f, DiametreCigarette * 0.92f, cendre);

            var lueur = Vide("Lueur", bout, new Vector3(0f, 0f, 0.006f)).gameObject.AddComponent<Light>();
            lueur.type = LightType.Point;
            lueur.range = 0.6f;
            lueur.color = new Color(1f, 0.45f, 0.15f);
            lueur.intensity = 0.1f;
            lueur.shadows = LightShadows.None;

            var fumeeBout = Vide("FumeeBout", bout, new Vector3(0f, 0f, 0.004f)).gameObject.AddComponent<ParticleSystem>();
            ReglerFumeeBout(fumeeBout, fumee);
            var fumeeCrachee = Vide("FumeeCrachee", t, Vector3.zero).gameObject.AddComponent<ParticleSystem>();
            ReglerFumeeCrachee(fumeeCrachee, fumee);

            // Plus grande que la cigarette : facile à viser posée au sol.
            var prise = racine.AddComponent<BoxCollider>();
            prise.center = new Vector3(0f, 0f, (LongueurFiltre + LongueurTabac) / 2f);
            prise.size = new Vector3(0.05f, 0.03f, 0.11f);

            var cigarette = racine.AddComponent<Cigarette>();
            Lier(cigarette, "tabac", tabac);
            Lier(cigarette, "bout", bout);
            Lier(cigarette, "braise", rendBraise);
            Lier(cigarette, "lueur", lueur);
            Lier(cigarette, "fumeeBout", fumeeBout);
            Lier(cigarette, "fumeeCrachee", fumeeCrachee);
            Regler(cigarette, "longueurTabac", p => p.floatValue = LongueurTabac);
            Regler(cigarette, "positionEnMain", p => p.vector3Value = CigaretteEnMain);
            Lier(cigarette, "prise", prise);
            // Photo de côté (la caméra des icônes regarde en diagonale), sans sa lumière.
            Lier(cigarette, "image", Photographier(racine, PrefabCigarette, copie =>
            {
                copie.transform.rotation = Quaternion.Euler(0f, 50f, 0f);
                foreach (var lumiere in copie.GetComponentsInChildren<Light>()) Object.DestroyImmediate(lumiere);
            }));
            return t;
        }

        // Un cylindre couché le long de Z (centré à « z »), sans collider.
        static Renderer Cylindre(string nom, Transform parent, float z, float longueur, float diametre, Material materiau)
        {
            var cylindre = Bloc(PrimitiveType.Cylinder, nom, parent, new Vector3(0f, 0f, z), new Vector3(diametre, longueur / 2f, diametre), materiau, false);
            cylindre.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            return cylindre.GetComponent<Renderer>();
        }

        // La braise : rouge sombre, émissive (son éclat est réglé en jeu par la cigarette). Une braise déjà réglée
        // n'est pas touchée.
        static Material MateriauBraise()
        {
            var braise = MateriauExistant("BraiseCigarette", new Color(0.3f, 0.05f, 0.02f));
            if (braise.IsKeywordEnabled("_EMISSION")) return braise;
            braise.EnableKeyword("_EMISSION");
            braise.SetColor("_EmissionColor", new Color(1.5f, 0.35f, 0.05f));
            braise.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            EditorUtility.SetDirty(braise);
            return braise;
        }

        // ───── Fumée ─────

        // Le matériau de la fumée (créé une fois) : une copie du matériau de particules d'URP avec une texture de volutes,
        // qui s'efface tout près de la caméra (la fumée qui sort de la bouche apparaît doucement au lieu de boucher la vue).
        static Material MateriauFumee()
        {
            string chemin = $"{DossierMateriaux}/FumeeCigarette.mat";
            var existant = AssetDatabase.LoadAssetAtPath<Material>(chemin);
            if (existant) return existant;
            CreerDossier(DossierRanch, "Genere");
            CreerDossier(DossierGenere, "Materiaux");
            var source = AssetDatabase.LoadAssetAtPath<Material>(CheminMateriauParticules);
            var fumee = source ? new Material(source) : new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            var texture = TextureFumee();
            if (fumee.HasProperty("_BaseMap")) fumee.SetTexture("_BaseMap", texture);
            if (fumee.HasProperty("_MainTex")) fumee.SetTexture("_MainTex", texture);
            if (fumee.HasProperty("_BaseColor")) fumee.SetColor("_BaseColor", Color.white);
            const float Pres = 0.06f, Loin = 0.35f;
            fumee.SetFloat("_CameraFadingEnabled", 1f);
            fumee.SetFloat("_CameraNearFadeDistance", Pres);
            fumee.SetFloat("_CameraFarFadeDistance", Loin);
            fumee.SetVector("_CameraFadeParams", new Vector4(Pres, 1f / (Loin - Pres), 0f, 0f));
            fumee.EnableKeyword("_FADING_ON");
            AssetDatabase.CreateAsset(fumee, chemin);
            return fumee;
        }

        // Une bouffée de fumée vue de face (créée une fois) : ronde, au bord très doux, effilochée par un bruit fractal.
        static Texture2D TextureFumee()
        {
            string chemin = $"{DossierGenere}/Textures/Fumee.png";
            var existante = AssetDatabase.LoadAssetAtPath<Texture2D>(chemin);
            if (existante) return existante;
            CreerDossier(DossierGenere, "Textures");
            const int Taille = 128;
            var image = new Texture2D(Taille, Taille, TextureFormat.RGBA32, false);
            var pixels = new Color32[Taille * Taille];
            for (int y = 0; y < Taille; y++)
                for (int x = 0; x < Taille; x++)
                {
                    float u = (x + 0.5f) / Taille * 2f - 1f, v = (y + 0.5f) / Taille * 2f - 1f;
                    float bord = Mathf.SmoothStep(0f, 1f, 1f - Mathf.Sqrt(u * u + v * v));
                    float bruit = 0f, amplitude = 0.5f, frequence = 3f;
                    for (int octave = 0; octave < 4; octave++)
                    {
                        bruit += amplitude * Mathf.PerlinNoise((float)x / Taille * frequence + 17.3f, (float)y / Taille * frequence + 5.1f);
                        amplitude *= 0.5f;
                        frequence *= 2f;
                    }
                    float densite = Mathf.Clamp01((bruit / 0.94f - 0.25f) * 1.6f);
                    pixels[y * Taille + x] = new Color(1f, 1f, 1f, bord * Mathf.Lerp(0.3f, 1f, densite));
                }
            image.SetPixels32(pixels);
            image.Apply();
            System.IO.File.WriteAllBytes(chemin, image.EncodeToPNG());
            Object.DestroyImmediate(image);
            AssetDatabase.ImportAsset(chemin, ImportAssetOptions.ForceUpdate);
            var importeur = (TextureImporter)AssetImporter.GetAtPath(chemin);
            importeur.alphaIsTransparency = true;
            importeur.wrapMode = TextureWrapMode.Clamp;
            importeur.mipmapEnabled = true;
            importeur.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(chemin);
        }

        // Le filet qui monte du bout : droit et fin en sortant, il ondule de plus en plus en montant, puis se dissipe.
        // Débit nul : la cigarette le règle (plus fort quand on tire).
        static void ReglerFumeeBout(ParticleSystem systeme, Material materiau)
        {
            ReglerFumee(systeme, materiau, new Color(0.82f, 0.82f, 0.85f, 0.13f), duree: new Vector2(2.5f, 3.5f),
                taille: new Vector2(0.006f, 0.01f), croissance: 9f, maximum: 300, bruit: 0.035f, frequenceBruit: 1.6f);
            var principal = systeme.main;
            principal.startSpeed = new ParticleSystem.MinMaxCurve(0.005f, 0.015f);
            principal.gravityModifier = 0f;
            var forme = systeme.shape;
            forme.enabled = true;
            forme.shapeType = ParticleSystemShapeType.Sphere;
            forme.radius = 0.001f;
            var vitesse = systeme.velocityOverLifetime;
            vitesse.enabled = true;
            vitesse.space = ParticleSystemSimulationSpace.World;
            vitesse.x = new ParticleSystem.MinMaxCurve(0f, 0f);
            vitesse.y = new ParticleSystem.MinMaxCurve(0.05f, 0.09f);
            vitesse.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            var frein = systeme.limitVelocityOverLifetime;
            frein.enabled = false;
        }

        // La bouffée recrachée (la cigarette émet chaque particule devant la bouche, avec sa vitesse) : freinée par
        // l'air, elle s'arrête à une soixantaine de centimètres, s'étale en volutes, monte doucement et se dissipe.
        static void ReglerFumeeCrachee(ParticleSystem systeme, Material materiau)
        {
            ReglerFumee(systeme, materiau, new Color(0.88f, 0.88f, 0.9f, 0.12f), duree: new Vector2(2.5f, 4f),
                taille: new Vector2(0.02f, 0.035f), croissance: 10f, maximum: 600, bruit: 0.06f, frequenceBruit: 1.2f);
            var principal = systeme.main;
            principal.startSpeed = 0f;
            principal.gravityModifier = -0.015f;
            var forme = systeme.shape;
            forme.enabled = false;
            var vitesse = systeme.velocityOverLifetime;
            vitesse.enabled = false;
            var frein = systeme.limitVelocityOverLifetime;
            frein.enabled = true;
            frein.limit = 100f;
            frein.dampen = 0f;
            frein.drag = 2.5f;
            frein.multiplyDragByParticleSize = false;
            frein.multiplyDragByParticleVelocity = false;
        }

        // Commun aux deux fumées : particules simulées dans le monde (elles restent en l'air quand on bouge), qui
        // grandissent vite puis de moins en moins, tournent lentement, ondulent de plus en plus et se dissipent en fondu.
        static void ReglerFumee(ParticleSystem systeme, Material materiau, Color couleur, Vector2 duree, Vector2 taille,
            float croissance, int maximum, float bruit, float frequenceBruit)
        {
            var principal = systeme.main;
            principal.loop = true;
            principal.playOnAwake = true;
            principal.startLifetime = new ParticleSystem.MinMaxCurve(duree.x, duree.y);
            principal.startSize = new ParticleSystem.MinMaxCurve(taille.x, taille.y);
            principal.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            principal.startColor = couleur;
            principal.simulationSpace = ParticleSystemSimulationSpace.World;
            principal.maxParticles = maximum;

            var emission = systeme.emission;
            emission.rateOverTime = 0f;

            var ondulation = systeme.noise;
            ondulation.enabled = true;
            ondulation.strength = new ParticleSystem.MinMaxCurve(bruit, AnimationCurve.Linear(0f, 0.15f, 1f, 1f));
            ondulation.frequency = frequenceBruit;
            ondulation.scrollSpeed = 0.4f;

            var rotation = systeme.rotationOverLifetime;
            rotation.enabled = true;
            rotation.z = new ParticleSystem.MinMaxCurve(-0.6f, 0.6f);

            var fondu = new Gradient();
            fondu.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.1f), new GradientAlphaKey(0.5f, 0.5f), new GradientAlphaKey(0f, 1f) });
            var couleurVie = systeme.colorOverLifetime;
            couleurVie.enabled = true;
            couleurVie.color = fondu;

            var tailleVie = systeme.sizeOverLifetime;
            tailleVie.enabled = true;
            tailleVie.size = new ParticleSystem.MinMaxCurve(croissance,
                new AnimationCurve(new Keyframe(0f, 1f / croissance), new Keyframe(0.3f, 0.6f), new Keyframe(1f, 1f)));

            var rendu = systeme.GetComponent<ParticleSystemRenderer>();
            rendu.sharedMaterial = materiau;
            rendu.shadowCastingMode = ShadowCastingMode.Off;
            rendu.receiveShadows = false;
        }
    }
}
