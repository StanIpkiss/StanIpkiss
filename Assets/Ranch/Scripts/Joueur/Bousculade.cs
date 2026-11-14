using UnityEngine;

namespace Ranch
{
    // Le joueur PREND UN COUP (2026-11-14, Benjamin : « un PNJ agressif, dur, peut venir battre le joueur ») : il est repoussé en arrière
    // en un quart de seconde (son CharacterController, donc pas à travers les murs). Pas encore de santé ni de vraie bagarre (le combat
    // sera conçu avec les armes). Posé tout seul sur le joueur au premier coup.
    public class Bousculade : MonoBehaviour
    {
        const float Duree = 0.25f;

        CharacterController corps;
        Vector3 vitesse;
        float fin = -1f;

        public static void Pousser(Mains mains, Vector3 depuis, float distance)
        {
            if (!mains || !mains.Joueur || mains.Vehicule) return;
            var joueur = mains.Joueur.gameObject;
            var b = joueur.GetComponent<Bousculade>();
            if (!b) b = joueur.AddComponent<Bousculade>();
            var dir = Vector3.ProjectOnPlane(joueur.transform.position - depuis, Vector3.up);
            if (dir.sqrMagnitude < 0.0001f) dir = -joueur.transform.forward;
            b.vitesse = dir.normalized * distance / Duree;
            b.fin = Time.time + Duree;
        }

        void Awake() => corps = GetComponent<CharacterController>();

        void Update()
        {
            if (Time.time < fin && corps && corps.enabled) corps.Move(vitesse * Time.deltaTime);
        }
    }
}
