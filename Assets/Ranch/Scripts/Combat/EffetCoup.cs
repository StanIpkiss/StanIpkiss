using UnityEngine;

namespace Ranch
{
    // L'IMPACT d'un coup qui porte (2026-11-14, Benjamin : « quand on tape, il faut un feedback de hit : qu'il est touché ») : une petite
    // bouffée de poussière claire au point touché (quelques particules qui s'écartent et s'éteignent). Une image dans le monde, pas de texte.
    // Un seul système de particules, réutilisé (Emit).
    public static class EffetCoup
    {
        static ParticleSystem particules;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() => particules = null;

        public static void Jouer(Vector3 point)
        {
            if (!particules) Creer();
            particules.transform.position = point;
            particules.Emit(14);
        }

        static void Creer()
        {
            var o = new GameObject("Effet de coup");
            Object.DontDestroyOnLoad(o);
            particules = o.AddComponent<ParticleSystem>();
            particules.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = particules.main;
            main.playOnAwake = false;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.18f, 0.35f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 3.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.1f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.95f, 0.85f, 0.9f), new Color(0.85f, 0.8f, 0.7f, 0.7f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 0.3f;
            var emission = particules.emission;
            emission.enabled = false;
            var forme = particules.shape;
            forme.shapeType = ParticleSystemShapeType.Sphere;
            forme.radius = 0.05f;
            var taille = particules.sizeOverLifetime;
            taille.enabled = true;
            taille.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));
            var rendu = o.GetComponent<ParticleSystemRenderer>();
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (!shader) shader = Shader.Find("Sprites/Default");
            rendu.material = new Material(shader) { color = Color.white };
        }
    }
}
