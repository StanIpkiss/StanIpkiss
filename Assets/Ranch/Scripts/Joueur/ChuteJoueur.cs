using System.Collections;
using UnityEngine;

namespace Ranch
{
    // Le joueur renversé : projeté par la chute de son cheval (ChuteCheval) (et, avant le 2026-10-29, par la ruade du débourrage, retiré). Son CharacterController
    // est coupé, une capsule physique le lance (« vitesse »), la caméra se renverse puis se redresse ; immobile `auSol` secondes (au moins `auSolMin`, au plus
    // `auSolMax`), il se relève sur ce qu'il y a dessous et reprend la main. (La vie du joueur viendra plus tard : pour l'instant, il tombe, c'est tout.)
    // Posé tout seul sur le joueur au premier renversement.
    public class ChuteJoueur : MonoBehaviour
    {
        public bool AuSol { get; private set; }

        // Renverse ce joueur (sans effet s'il est déjà à terre). Rend la capsule physique ajoutée (créée tout de suite : ChuteCheval l'ignore pour son ragdoll).
        public static CapsuleCollider Renverser(Joueur joueur, Vector3 vitesse, float auSol, float auSolMin, float auSolMax)
        {
            if (!joueur) return null;
            var chute = joueur.GetComponent<ChuteJoueur>();
            if (!chute) chute = joueur.gameObject.AddComponent<ChuteJoueur>();
            if (chute.AuSol) return null;
            var controleur = joueur.GetComponent<CharacterController>();
            if (controleur) controleur.enabled = false;
            var rb = joueur.gameObject.AddComponent<Rigidbody>();
            rb.mass = 80f;
            rb.freezeRotation = true;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            var capsule = joueur.gameObject.AddComponent<CapsuleCollider>();
            if (controleur)
            {
                capsule.center = controleur.center;
                capsule.radius = controleur.radius;
                capsule.height = controleur.height;
            }
            rb.linearVelocity = vitesse;
            chute.AuSol = true;
            chute.StartCoroutine(chute.Tomber(joueur, rb, capsule, controleur, auSol, auSolMin, auSolMax));
            return capsule;
        }

        IEnumerator Tomber(Joueur joueur, Rigidbody rb, CapsuleCollider capsule, CharacterController controleur, float auSol, float auSolMin, float auSolMax)
        {
            float signe = Random.value < 0.5f ? -1f : 1f;
            float t = 0f, immobile = 0f;
            while (true)
            {
                t += Time.deltaTime;
                // La caméra se renverse (roulis) et plonge, puis se redresse : en roulant, il se relève.
                float decroit = Mathf.Exp(-t * 0.9f);
                joueur.SecousseCamera = new Vector2(-22f * decroit * Mathf.Sin(t * 5f), signe * 70f * decroit);
                bool calme = rb.linearVelocity.sqrMagnitude < 0.25f;
                immobile = calme && t > 0.6f ? immobile + Time.deltaTime : 0f;
                if (immobile > auSol && t > auSolMin) break;
                if (t > auSolMax + auSol) break;
                yield return null;
            }
            joueur.SecousseCamera = Vector2.zero;
            Destroy(capsule);
            Destroy(rb);
            yield return null;
            // Debout : le CharacterController reprend, les pieds sur ce qu'il y a dessous.
            if (Physics.Raycast(joueur.transform.position + Vector3.up * 1f, Vector3.down, out var sol, 3f, ~0, QueryTriggerInteraction.Ignore))
                joueur.transform.position = sol.point + Vector3.up * 0.02f;
            if (controleur) controleur.enabled = true;
            AuSol = false;
        }
    }
}
