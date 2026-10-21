using UnityEngine;
using UnityEngine.Rendering;

namespace Ranch.Editeur
{
    // La météo. Pour l'instant, la poussière du désert : le prefab Meteo/PoussiereSable (créé une fois, jamais écrasé),
    // posé dans la carte principale ; pour une scène déjà construite : Migrations/AjoutPoussiere.
    public static partial class ConstructeurScene
    {
        const string DossierMeteo = "Meteo", PrefabPoussiere = "PoussiereSable";

        // La poussière, dans la scène ouverte, branchée sur son terrain. Rien si elle y est déjà.
        static void AjouterPoussiere(Material particules, Terrain terrain)
        {
            if (Object.FindAnyObjectByType<PoussiereSable>(FindObjectsInactive.Include)) return;
            var poussiere = InstancierPrefab(PrefabPoussiere, () => ConstruireModelePoussiere(particules), Vector3.zero, Quaternion.identity, DossierMeteo);
            poussiere.name = PrefabPoussiere;
            if (terrain) Lier(poussiere.GetComponent<PoussiereSable>(), "terrain", terrain);
        }

        // Le prefab : deux systèmes de particules qui suivent le joueur (le script les déplace et règle leur débit).
        // - Grains : de fins grains clairs dans une boîte de 50 × 14 × 50 m autour de la caméra.
        // - Nappes : de grands voiles de poussière très transparents, au ras du sol, qui grandissent en filant.
        static Transform ConstruireModelePoussiere(Material particules)
        {
            var racine = new GameObject(PrefabPoussiere).transform;
            var grains = SystemePoussiere("Grains", racine, Vector3.zero, new Vector3(50f, 14f, 50f), particules,
                new Color(0.86f, 0.76f, 0.58f, 0.55f), new Vector2(5f, 9f), new Vector2(0.03f, 0.09f), 4000, false);
            var nappes = SystemePoussiere("Nappes", racine, new Vector3(0f, -1.2f, 0f), new Vector3(70f, 0.8f, 70f), particules,
                new Color(0.82f, 0.72f, 0.55f, 0.16f), new Vector2(4f, 8f), new Vector2(3f, 8f), 250, true);
            var poussiere = racine.gameObject.AddComponent<PoussiereSable>();
            Lier(poussiere, "grains", grains);
            Lier(poussiere, "nappes", nappes);
            return racine;
        }

        static ParticleSystem SystemePoussiere(string nom, Transform parent, Vector3 position, Vector3 boite, Material materiau, Color couleur,
            Vector2 duree, Vector2 taille, int maximum, bool grandit)
        {
            var objet = new GameObject(nom);
            objet.transform.SetParent(parent, false);
            objet.transform.localPosition = position;
            var systeme = objet.AddComponent<ParticleSystem>();

            var principal = systeme.main;
            principal.loop = true;
            principal.playOnAwake = true;
            principal.startLifetime = new ParticleSystem.MinMaxCurve(duree.x, duree.y);
            principal.startSpeed = 0f;
            principal.startSize = new ParticleSystem.MinMaxCurve(taille.x, taille.y);
            principal.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            principal.startColor = couleur;
            // Simulées dans le monde : la poussière reste en l'air quand le joueur avance, elle ne le suit pas.
            principal.simulationSpace = ParticleSystemSimulationSpace.World;
            principal.maxParticles = maximum;

            var emission = systeme.emission;
            emission.rateOverTime = 0f;

            var forme = systeme.shape;
            forme.shapeType = ParticleSystemShapeType.Box;
            forme.scale = boite;

            var vitesse = systeme.velocityOverLifetime;
            vitesse.enabled = true;
            vitesse.space = ParticleSystemSimulationSpace.World;
            vitesse.x = new ParticleSystem.MinMaxCurve(0f, 0f);
            vitesse.y = new ParticleSystem.MinMaxCurve(0f, 0f);
            vitesse.z = new ParticleSystem.MinMaxCurve(0f, 0f);

            // Des tourbillons : les grains ne filent pas en ligne droite.
            var bruit = systeme.noise;
            bruit.enabled = true;
            bruit.strength = grandit ? 0.3f : 0.6f;
            bruit.frequency = 0.3f;
            bruit.scrollSpeed = 0.4f;

            // Elles apparaissent et disparaissent en fondu.
            var fondu = new Gradient();
            fondu.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            var couleurVie = systeme.colorOverLifetime;
            couleurVie.enabled = true;
            couleurVie.color = fondu;

            if (grandit)
            {
                var tailleVie = systeme.sizeOverLifetime;
                tailleVie.enabled = true;
                tailleVie.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.4f));
            }

            var rendu = objet.GetComponent<ParticleSystemRenderer>();
            rendu.sharedMaterial = materiau;
            rendu.shadowCastingMode = ShadowCastingMode.Off;
            rendu.receiveShadows = false;
            return systeme;
        }
    }
}
