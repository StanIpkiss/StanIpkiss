using System;
using UnityEngine;

namespace Ranch
{
    public enum NiveauVent { Calme, Moyen, Fort }

    // Le vent du jeu : un seul réglage pour toute la carte. Il donne à tous les shaders _Vent (x : temps du vent, ACCUMULÉ pour que l'herbe ne saute pas quand
    // la vitesse change ; y : force ; z : appui, ce qui reste couché entre deux rafales) et _VentDirection (xz). Chaque asset décide seul comment il bouge :
    // personne ne vise un arbre depuis ici. Sans objet Vent dans la scène, _Vent vaut zéro : les arbres ne bougent pas, l'herbe garde son vent à elle.
    // À brancher plus tard : la météo (Vent.Choisir), PoussiereSable et Nuages (Vent.Direction).
    public class Vent : MonoBehaviour
    {
        [Serializable]
        public struct Reglage
        {
            [Min(0f)] public float force;
            [Min(0f)] public float vitesse;
            [Tooltip("L'herbe et les branches restent couchées d'autant entre deux rafales.")]
            [Min(0f)] public float appui;
        }

        static readonly int IdVent = Shader.PropertyToID("_Vent");
        static readonly int IdDirection = Shader.PropertyToID("_VentDirection");

        [SerializeField] NiveauVent niveau = NiveauVent.Moyen;
        [SerializeField] Reglage calme = new Reglage { force = 0.45f, vitesse = 0.85f, appui = 0.3f };
        [SerializeField] Reglage moyen = new Reglage { force = 1f, vitesse = 1.3f, appui = 0.3f };
        [SerializeField] Reglage fort = new Reglage { force = 3.6f, vitesse = 3f, appui = 1f };
        [Tooltip("Vers où souffle le vent (x, z).")]
        [SerializeField] Vector2 direction = new Vector2(1f, 0.35f);
        [Tooltip("Durée du passage d'un niveau à l'autre (secondes).")]
        [SerializeField, Min(0.01f)] float dureeTransition = 2f;

        static Vent instance;
        Reglage courant;
        float phase;

        public static NiveauVent Niveau => instance ? instance.niveau : NiveauVent.Calme;
        public static Vector2 Direction => instance ? instance.direction.normalized : Vector2.right;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reinitialiser() => instance = null;

        public static void Choisir(NiveauVent n)
        {
            if (!instance || instance.niveau == n) return;
            instance.niveau = n;
            Debug.Log($"Vent : {n}");
        }

        // Le niveau suivant (essais).
        public static void Suivant() => Choisir((NiveauVent)(((int)Niveau + 1) % 3));

        Reglage Cible => niveau == NiveauVent.Calme ? calme : niveau == NiveauVent.Fort ? fort : moyen;

        void OnEnable()
        {
            instance = this;
            // le vent de départ vient des réglages du ranch (section « Saisons et vent », 2026-11-08) ; le champ « niveau » ne sert que sans eux
            if (ReglagesRanch.Charges) niveau = ReglagesRanch.Charges.ventDeDepart;
            courant = Cible;
        }

        void OnDisable()
        {
            if (instance == this) instance = null;
            Shader.SetGlobalVector(IdVent, Vector4.zero);
        }

        void Update()
        {
            var cible = Cible;
            float pas = Time.deltaTime / dureeTransition;
            courant.force = Mathf.MoveTowards(courant.force, cible.force, Mathf.Max(0.01f, Mathf.Abs(fort.force - calme.force)) * pas);
            courant.vitesse = Mathf.MoveTowards(courant.vitesse, cible.vitesse, Mathf.Max(0.01f, Mathf.Abs(fort.vitesse - calme.vitesse)) * pas);
            courant.appui = Mathf.MoveTowards(courant.appui, cible.appui, Mathf.Max(0.01f, Mathf.Abs(fort.appui - calme.appui)) * pas);
            phase += courant.vitesse * Time.deltaTime;
            Vector2 d = direction.normalized;
            Shader.SetGlobalVector(IdVent, new Vector4(phase, courant.force, courant.appui, 0f));
            Shader.SetGlobalVector(IdDirection, new Vector4(d.x, 0f, d.y, 0f));
        }
    }
}
