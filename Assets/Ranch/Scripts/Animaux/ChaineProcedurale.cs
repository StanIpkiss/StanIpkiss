using System;
using UnityEngine;

namespace Ranch
{
    // L'animation procédurale des bêtes (2026-10-28, Benjamin : « cette logique de procédural est ancrée dans le jeu ») : une chaîne d'os (un cou, une
    // patte...) que le jeu plie par-dessus le clip pour amener son bout (une bouche, un sabot) vers un point. Chaque os ne s'écarte de sa pose animée que
    // dans sa limite naturelle (`angleMax`) : la forme reste celle d'une vraie bête ; ce qui manque pour atteindre le point (`Reste`) est à rattraper
    // par la bête elle-même (avancer, reculer), jamais en tordant la chaîne. À lancer après l'Animator (LateUpdate), une fois par image.
    // Plusieurs passes du pied vers le bout ; à chaque passe, chaque os prend `part` de la rotation qui amène le bout vers le point.
    [Serializable]
    public class ChaineProcedurale
    {
        [Tooltip("Pour chaque os, du pied vers le bout : de combien de degrés il peut s'écarter de sa pose animée (sa souplesse naturelle).")]
        public float[] angleMax = { 20f, 30f, 35f };
        [Tooltip("Pour chaque os : part de la rotation voulue qu'il prend à chaque passe (plus grand : il travaille plus que les autres).")]
        public float[] part = { 0.6f, 0.8f, 0.6f };
        [Tooltip("Passes du calcul par image.")]
        [Min(1)] public int passes = 10;

        Transform[] os;
        Vector3 boutLocal;
        Quaternion[] animees;

        public bool Liee => os != null;
        public Transform[] Os => os;
        // Le bout de la chaîne (dans le repère du dernier os), là où il est maintenant.
        public Vector3 Bout => os[os.Length - 1].TransformPoint(boutLocal);
        // Après Resoudre : ce qui manque (m) pour atteindre le point, et la déformation (0 : pose animée ; 1 : un os est à sa limite).
        public Vector3 Reste { get; private set; }
        // Où était le bout avec la base seule (pose animée mélangée à la pose haute, avant le calcul) : là où le geste tombe naturellement.
        public Vector3 BoutBase { get; private set; }
        public float Deformation { get; private set; }

        public void Lier(Transform[] lesOs, Vector3 bout)
        {
            os = lesOs;
            boutLocal = bout;
            animees = new Quaternion[os.Length];
        }

        // Plie la chaîne pour amener son bout vers `voulu`, sans qu'un os s'écarte de sa pose animée de plus que sa limite. Rend ce qui manque.
        // (Une base plus proche du geste voulu, c'est l'Animator qui la donne : un mélange de vrais clips, pas un mélange d'os ici : mélanger quelques
        // os seulement casse la pose, ex. le dos plié qui levait les pattes avant.)
        public Vector3 Resoudre(Vector3 voulu)
        {
            for (int i = 0; i < os.Length; i++) animees[i] = os[i].localRotation;   // la base : les limites se comptent depuis elle
            BoutBase = Bout;
            for (int passe = 0; passe < passes; passe++)
                for (int i = 0; i < os.Length; i++)
                {
                    var o = os[i];
                    Vector3 versBout = Bout - o.position, versVoulu = voulu - o.position;
                    if (versBout.sqrMagnitude < 1e-6f || versVoulu.sqrMagnitude < 1e-6f) continue;
                    float p = i < part.Length ? part[i] : 1f;
                    o.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(versBout, versVoulu), p) * o.rotation;
                    float limite = i < angleMax.Length ? angleMax[i] : 30f;
                    float ecart = Quaternion.Angle(animees[i], o.localRotation);
                    if (ecart > limite) o.localRotation = Quaternion.Slerp(animees[i], o.localRotation, limite / ecart);
                }
            float deformation = 0f;
            for (int i = 0; i < os.Length; i++)
                deformation = Mathf.Max(deformation, Quaternion.Angle(animees[i], os[i].localRotation) / Mathf.Max(1f, i < angleMax.Length ? angleMax[i] : 30f));
            Deformation = deformation;
            Reste = voulu - Bout;
            return Reste;
        }
    }
}
