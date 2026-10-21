using System;
using UnityEngine;

namespace Ranch
{
    // Là où John peut aller pendant une partie du tutoriel : des tronçons (de A à B, sur une largeur), par exemple la
    // cour de la ferme et la route jusqu'au marchand. S'il en sort (à pied ou en camionnette), il est ramené au bord,
    // là où il était encore dedans, et Stanley lui dit une réplique de « remarques » (de temps en temps, à tour de
    // rôle). Désactivée, elle ne retient rien : chaque étape l'active quand il le faut. Les tronçons sont des points
    // dans la scène (on les déplace dans la vue Scene).
    [DefaultExecutionOrder(-50)]
    public class ZoneTutoriel : MonoBehaviour
    {
        [Serializable]
        public struct Troncon
        {
            public Transform a, b;
            [Tooltip("Demi-largeur (m) : la distance au segment de A à B jusqu'où on peut aller.")]
            [Min(0.5f)] public float rayon;
        }

        [SerializeField] Mains mains;
        [SerializeField] InterfaceCinematique ui;
        [SerializeField] Troncon[] troncons;
        [Tooltip("Secondes au moins entre deux remarques de Stanley.")]
        [SerializeField, Min(1f)] float delaiRemarque = 6f;
        [Tooltip("Secondes que reste affichée une remarque.")]
        [SerializeField, Min(0.5f)] float dureeRemarque = 3f;
        [SerializeField] Replique[] remarques =
        {
            new Replique("Stanley", "Pas par là, John. Le magasin, c'est par la route."),
            new Replique("Stanley", "On n'a pas le temps de se promener, fiston."),
        };

        Vector3 dernierePlace;
        bool placeConnue;
        float derniereRemarque = float.NegativeInfinity, finRemarque = -1f;
        int prochaine;

        void OnEnable() => placeConnue = false;

        // Ce que John déplace : la camionnette qu'il conduit, sinon lui-même.
        Transform Corps => mains.Vehicule ? mains.Vehicule.transform : mains.Joueur.transform;

        public bool Contient(Vector3 point)
        {
            if (troncons == null || troncons.Length == 0) return true;
            foreach (var t in troncons)
                if (t.a && t.b && DistanceAuSegment(point, t.a.position, t.b.position) <= t.rayon) return true;
            return false;
        }

        static float DistanceAuSegment(Vector3 p, Vector3 a, Vector3 b)
        {
            Vector2 p2 = new Vector2(p.x, p.z), a2 = new Vector2(a.x, a.z), b2 = new Vector2(b.x, b.z);
            Vector2 ab = b2 - a2;
            float t = ab.sqrMagnitude > 0.0001f ? Mathf.Clamp01(Vector2.Dot(p2 - a2, ab) / ab.sqrMagnitude) : 0f;
            return Vector2.Distance(p2, a2 + ab * t);
        }

        void LateUpdate()
        {
            if (!mains) return;
            if (finRemarque >= 0f && Time.time >= finRemarque)
            {
                finRemarque = -1f;
                ui.Taire();
            }
            var corps = Corps;
            if (Contient(corps.position))
            {
                dernierePlace = corps.position;
                placeConnue = true;
                return;
            }
            if (!placeConnue) return;

            // Sorti : ramené là où il était encore dedans.
            if (mains.Vehicule)
            {
                mains.Vehicule.Restaurer(dernierePlace, corps.rotation, -1);
                mains.Vehicule.Arreter();
            }
            else
            {
                var controleur = corps.GetComponent<CharacterController>();
                bool actif = controleur && controleur.enabled;
                if (actif) controleur.enabled = false;
                corps.position = dernierePlace;
                if (actif) controleur.enabled = true;
            }
            Remarquer();
        }

        void Remarquer()
        {
            if (!ui || remarques == null || remarques.Length == 0 || Time.time - derniereRemarque < delaiRemarque) return;
            derniereRemarque = Time.time;
            var replique = remarques[prochaine++ % remarques.Length];
            ui.Dire(replique.qui, replique.texte, attendre: false);
            finRemarque = Time.time + dureeRemarque;
        }

        void OnDrawGizmosSelected()
        {
            if (troncons == null) return;
            Gizmos.color = new Color(0.3f, 1f, 0.4f, 0.8f);
            foreach (var t in troncons)
            {
                if (!t.a || !t.b) continue;
                Gizmos.DrawLine(t.a.position, t.b.position);
                Gizmos.DrawWireSphere(t.a.position, t.rayon);
                Gizmos.DrawWireSphere(t.b.position, t.rayon);
            }
        }
    }
}
