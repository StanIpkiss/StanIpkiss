using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Le brasero du fer à marquer (2026-12-18, Benjamin : « est-ce qu'il apparaît et disparaît ? » → non : un vrai objet du ranch, comme la
    // fourche ; « le fer offert au départ »). Le fer y est planté, la tête dans les braises ; [E] sur le brasero : « Prendre le fer », et le
    // fer en main : « Reposer le fer » (il retourne dans les braises). Les braises rougeoient et vacillent, une petite lumière les suit.
    public class Brasero : MonoBehaviour, IInteractif
    {
        [Tooltip("Le fer de ce brasero (offert au départ).")]
        [SerializeField] FerAMarquer fer;
        [Tooltip("Où et comment le fer est planté (sa tête dans les braises).")]
        [SerializeField] Transform placeFer;
        [Tooltip("Les braises (leur couleur vacille).")]
        [SerializeField] Renderer braises;
        [Tooltip("La lumière des braises (vide : aucune).")]
        [SerializeField] Light lueur;
        [SerializeField] Color couleurBraises = new Color(1f, 0.35f, 0.08f);

        public Transform PlaceFer => placeFer;

        static readonly List<Brasero> tous = new List<Brasero>();
        void OnEnable() => tous.Add(this);
        void OnDisable() => tous.Remove(this);

        // Le brasero dont la place du fer est tout près de ce point (un fer posé là y est planté).
        public static Brasero Pres(Vector3 point)
        {
            foreach (var b in tous)
                if (b && b.placeFer && (b.placeFer.position - point).sqrMagnitude < 0.6f * 0.6f) return b;
            return null;
        }

        void Start()
        {
            if (fer && !fer.EnMain && fer.EstPose) fer.PoserA(placeFer.position, placeFer.eulerAngles.y);
        }

        bool FerDessus => fer && fer.EstPose && placeFer && (fer.transform.position - placeFer.position).sqrMagnitude < 0.05f;

        public string Decrire(Mains mains, out bool peutAgir)
        {
            peutAgir = false;
            if (!mains) return null;
            if (mains.Inventaire.EnMain is FerAMarquer tenu)
            {
                peutAgir = !tenu.Occupe;
                return "Reposer le fer";
            }
            return FerDessus ? fer.Decrire(mains, out peutAgir) : null;
        }

        public void Interagir(Mains mains)
        {
            if (!mains) return;
            if (mains.Inventaire.EnMain is FerAMarquer tenu)
            {
                if (tenu.Occupe || !placeFer) return;
                mains.Inventaire.Retirer(tenu);
                tenu.PoserA(placeFer.position, placeFer.eulerAngles.y);
                MarqueFer.Noter("fer reposé sur le brasero");
                return;
            }
            if (FerDessus) fer.Interagir(mains);
        }

        static readonly int IdCouleur = Shader.PropertyToID("_BaseColor");
        static readonly int IdEmission = Shader.PropertyToID("_EmissionColor");
        MaterialPropertyBlock bloc;

        void Update()
        {
            float vacille = 0.75f + 0.25f * Mathf.PerlinNoise(Time.time * 2.3f, 0.37f);
            if (braises)
            {
                bloc ??= new MaterialPropertyBlock();
                bloc.SetColor(IdCouleur, couleurBraises * (0.7f + 0.3f * vacille));
                bloc.SetColor(IdEmission, couleurBraises * (1.5f * vacille));
                braises.SetPropertyBlock(bloc);
            }
            if (lueur) lueur.intensity = 1.6f * vacille;
        }
    }
}
