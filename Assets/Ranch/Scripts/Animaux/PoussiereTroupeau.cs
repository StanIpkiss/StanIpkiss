using UnityEngine;

namespace Ranch
{
    // La poussière que lèvent les bêtes choisies (2026-12-19, Benjamin : « améliorer un peu plus le feedback, encore plus satisfaisant ») : à chaque
    // pas, d'autant plus qu'elles vont vite ; quand on en choisit une ; sous la remorque quand une bête y pose son poids. Selon le sol : moins
    // dans l'herbe, rien sur la neige, la boue, l'eau ou le bitume. Un seul système de particules, réutilisé (Emit).
    // Réglage : ReglagesRanch > poussiereTroupeau.
    public static class PoussiereTroupeau
    {
        static ParticleSystem particules;
        static readonly RaycastHit[] touches = new RaycastHit[12];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() => particules = null;

        // « nombre » bouffées autour de ce point du sol, dans ce rayon ; « force » : leur taille et leur vitesse (1 : un pas).
        public static void Lever(Vector3 point, int nombre, float rayon, float force)
        {
            var reglages = ReglagesRanch.Charges;
            float quantite = (reglages ? reglages.poussiereTroupeau : 1f) * Sol(ref point);
            float voulu = nombre * quantite;
            int n = Mathf.FloorToInt(voulu) + (Random.value < voulu - Mathf.Floor(voulu) ? 1 : 0);
            if (n <= 0) return;
            if (!particules) Creer();
            for (int i = 0; i < n; i++)
            {
                Vector2 c = Random.insideUnitCircle;
                var p = new ParticleSystem.EmitParams
                {
                    position = point + new Vector3(c.x * rayon, Random.Range(0.02f, 0.12f), c.y * rayon),
                    velocity = new Vector3(c.x * 0.7f, Random.Range(0.25f, 0.7f), c.y * 0.7f) * force,
                    startSize = Random.Range(0.3f, 0.6f) * Mathf.Lerp(0.8f, 1.3f, Mathf.Clamp01(force - 0.5f)),
                    startLifetime = Random.Range(0.7f, 1.3f),
                    rotation = Random.value * 360f
                };
                particules.Emit(p, 1);
            }
        }

        // Le sol sous ce point (qui s'y pose) : combien de poussière il donne.
        static float Sol(ref Vector3 point)
        {
            int nombre = Physics.RaycastNonAlloc(point + Vector3.up * 1.2f, Vector3.down, touches, 3f, ~0, QueryTriggerInteraction.Ignore);
            Collider sol = null;
            float mieux = float.MaxValue;
            for (int i = 0; i < nombre; i++)
            {
                var c = touches[i].collider;
                if (touches[i].distance >= mieux || c is CharacterController || c.CompareTag("Player")
                    || c.GetComponentInParent<Animal>() || c.GetComponentInParent<Remorque>()) continue;
                mieux = touches[i].distance;
                sol = c;
                point = touches[i].point;
            }
            switch (SolSonore.Lire(sol, point))
            {
                case TypeSol.Terre: case TypeSol.Sable: return 1f;
                case TypeSol.Cailloux: return 0.6f;
                case TypeSol.Herbe: return 0.45f;
                default: return 0f;
            }
        }

        static void Creer()
        {
            var o = new GameObject("Poussière du troupeau");
            particules = o.AddComponent<ParticleSystem>();
            particules.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = particules.main;
            main.playOnAwake = false;
            main.loop = false;
            main.maxParticles = 400;
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.74f, 0.63f, 0.47f, 0.34f), new Color(0.62f, 0.52f, 0.39f, 0.24f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = particules.emission;
            emission.enabled = false;
            var frein = particules.limitVelocityOverLifetime;
            frein.enabled = true;
            frein.dampen = 0.12f;
            frein.limit = 0.15f;
            // elle gonfle en s'effaçant
            var taille = particules.sizeOverLifetime;
            taille.enabled = true;
            taille.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.45f, 1f, 1.5f));
            var couleur = particules.colorOverLifetime;
            couleur.enabled = true;
            var fondu = new Gradient();
            fondu.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.12f), new GradientAlphaKey(0f, 1f) });
            couleur.color = fondu;
            var rendu = o.GetComponent<ParticleSystemRenderer>();
            rendu.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rendu.receiveShadows = false;
            rendu.material = new Material(Shader.Find("Sprites/Default")) { mainTexture = Rond() };
            // (le rendu ne marche qu'une fois le système lancé ; rien n'est émis tout seul)
            particules.Play();
        }

        // Un rond au bord fondu.
        public static Texture2D Rond()
        {
            const int Cote = 32;
            var image = new Texture2D(Cote, Cote, TextureFormat.RGBA32, false) { name = "Poussière", wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < Cote; y++)
                for (int x = 0; x < Cote; x++)
                {
                    float d = new Vector2((x + 0.5f) / Cote * 2f - 1f, (y + 0.5f) / Cote * 2f - 1f).magnitude;
                    image.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.SmoothStep(1f, 0f, d)));
                }
            image.Apply();
            return image;
        }
    }
}
