using UnityEngine;

namespace Ranch
{
    // CE QUI SAUTE QUAND DEUX PICK-UP SE TAPENT (2026-12-27) : des étincelles et des petits morceaux, là où ils se touchent. On voit d'où vient le coup.
    // Et la fumée : du capot d'un Hill qui a calé, des pneus de celui qui se met en travers.
    public static class EclatsDeChoc
    {
        static ParticleSystem particules, fumee;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() => particules = fumee = null;

        // « force » : la vitesse du choc (m/s).
        public static void Jaillir(Vector3 point, float force)
        {
            if (!particules) Creer();
            int n = Mathf.RoundToInt(Mathf.Lerp(8f, 34f, Mathf.InverseLerp(1f, 10f, force)));
            for (int i = 0; i < n; i++)
            {
                bool etincelle = i % 3 != 0;
                Vector3 sens = Random.insideUnitSphere;
                sens.y = Mathf.Abs(sens.y) * 0.9f + 0.15f;
                var p = new ParticleSystem.EmitParams
                {
                    position = point + Random.insideUnitSphere * 0.25f,
                    velocity = sens * Random.Range(2f, 4f + force * 0.45f),
                    startSize = etincelle ? Random.Range(0.035f, 0.07f) : Random.Range(0.06f, 0.13f),
                    startLifetime = etincelle ? Random.Range(0.18f, 0.45f) : Random.Range(0.5f, 0.9f),
                    startColor = etincelle ? Color.Lerp(new Color(1f, 0.55f, 0.15f), new Color(1f, 0.93f, 0.6f), Random.value) : Color.Lerp(new Color(0.2f, 0.2f, 0.21f), new Color(0.75f, 0.77f, 0.8f), Random.value),
                    rotation = Random.value * 360f
                };
                particules.Emit(p, 1);
            }
        }

        // Une bouffée qui monte et gonfle.
        public static void Fumer(Vector3 point, Color teinte, float taille, Vector3 vitesse)
        {
            if (!fumee)
            {
                fumee = Systeme("Fumée des Hill", 220, -0.04f, PoussiereTroupeau.Rond());
                var gonfle = fumee.sizeOverLifetime;
                gonfle.enabled = true;
                gonfle.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.4f, 1f, 1.6f));
                var couleur = fumee.colorOverLifetime;
                couleur.enabled = true;
                var fondu = new Gradient();
                fondu.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                    new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
                couleur.color = fondu;
            }
            fumee.Emit(new ParticleSystem.EmitParams
            {
                position = point + Random.insideUnitSphere * 0.2f,
                velocity = vitesse + Random.insideUnitSphere * 0.4f,
                startSize = taille * Random.Range(0.75f, 1.25f),
                startLifetime = Random.Range(0.8f, 1.5f),
                startColor = teinte,
                rotation = Random.value * 360f
            }, 1);
        }

        static void Creer() => particules = Systeme("Éclats des chocs", 300, 1.1f, null);

        static ParticleSystem Systeme(string nom, int maximum, float poids, Texture2D image)
        {
            var o = new GameObject(nom);
            var particules = o.AddComponent<ParticleSystem>();
            particules.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = particules.main;
            main.playOnAwake = false;
            main.loop = false;
            main.maxParticles = maximum;
            main.gravityModifier = poids;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = particules.emission;
            emission.enabled = false;
            var rendu = o.GetComponent<ParticleSystemRenderer>();
            rendu.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rendu.receiveShadows = false;
            rendu.material = new Material(Shader.Find("Sprites/Default"));
            if (image) rendu.material.mainTexture = image;
            particules.Play();   // (rien n'est émis tout seul)
            return particules;
        }
    }
}
