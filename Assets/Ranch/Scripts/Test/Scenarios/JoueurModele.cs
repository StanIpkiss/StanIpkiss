#if UNITY_EDITOR
using System.Collections;
using UnityEngine;

namespace Ranch.Tests
{
    // Le modèle animé du joueur (prefab Joueur/JoueurModele, pas encore branché sur le Joueur) : Avatar Humanoid valide, taille, sens (+Z),
    // et les clips faits sous Blender : pieds jamais sous le sol, quart de tour de 90° dans le bon sens (mouvement de racine).
    public class JoueurModele : Scenario
    {
        public override string Description => "le modèle du joueur s'importe en Humanoid ; marche arrière, pas de côté, chute et quarts de tour se jouent sans pied sous le sol";
        public override float DureeMax => 60f;

        static readonly string[] Clips = { "Walk_Back", "Strafe_L", "Strafe_R", "Fall", "Turn_L", "Turn_R" };

        public override IEnumerator Jouer(Banc banc)
        {
            banc.Sol();
            var objet = banc.Poser("JoueurModele", Vector3.zero);
            var animator = objet.GetComponentInChildren<Animator>();
            bool humain = animator && animator.avatar && animator.avatar.isValid && animator.avatar.isHuman;
            banc.Verifier(humain, "le modèle a un Animator et un Avatar Humanoid valide");
            if (!humain) yield break;
            var modele = animator.transform;
            banc.Camera("face", new Vector3(0f, 1.1f, 3.6f), new Vector3(0f, 0.9f, 0f), 35f);
            banc.Camera("trois_quarts", new Vector3(2.6f, 1.7f, 2.6f), new Vector3(0f, 0.85f, 0f), 40f);

            Transform Os(HumanBodyBones os) => animator.GetBoneTransform(os);
            var tete = Os(HumanBodyBones.Head);
            var pieds = new[] { Os(HumanBodyBones.LeftFoot), Os(HumanBodyBones.RightFoot), Os(HumanBodyBones.LeftToes), Os(HumanBodyBones.RightToes) };

            yield return banc.Attendre(0.5f);
            banc.Mesurer("hauteur_tete", tete.position.y);
            banc.Verifier(tete.position.y > 1.4f && tete.position.y < 1.8f, $"taille d'un homme (tête à {tete.position.y:F2} m)");
            banc.Verifier(pieds[2].position.z > pieds[0].position.z, "il regarde vers +Z (orteils devant la cheville)");
            banc.Capturer("idle");

            foreach (var clip in Clips)
            {
                bool tour = clip.StartsWith("Turn");
                modele.localPosition = Vector3.zero;
                modele.localRotation = Quaternion.identity;
                animator.applyRootMotion = tour;   // la rotation du quart de tour sort en mouvement de racine
                animator.Play(clip, 0, 0f);
                yield return null;
                float depart = modele.eulerAngles.y;
                float duree = animator.GetCurrentAnimatorStateInfo(0).length;
                float fin = banc.Temps + duree, image = banc.Temps + duree * 0.45f;
                bool capture = false;
                float plusBas = float.MaxValue;
                while (banc.Temps < fin)
                {
                    foreach (var p in pieds) plusBas = Mathf.Min(plusBas, p.position.y);
                    if (!capture && banc.Temps > image) { banc.Capturer(clip); capture = true; }
                    yield return null;
                }
                banc.Mesurer($"pied_plus_bas_{clip}", plusBas);
                banc.Verifier(plusBas > -0.03f, $"{clip} : aucun pied sous le sol (plus bas {plusBas * 100f:F1} cm)");
                if (tour)
                {
                    yield return banc.Attendre(0.2f);
                    float tourne = Mathf.DeltaAngle(depart, modele.eulerAngles.y);
                    banc.Mesurer($"rotation_{clip}", tourne);
                    // Vu du dessus, Unity compte les degrés dans le sens des aiguilles d'une montre : à gauche = négatif.
                    float voulu = clip == "Turn_L" ? -90f : 90f;
                    banc.Verifier(Mathf.Abs(tourne - voulu) < 12f, $"{clip} : quart de tour de {tourne:F0}° (attendu {voulu:F0}°)");
                }
            }
        }
    }
}
#endif
