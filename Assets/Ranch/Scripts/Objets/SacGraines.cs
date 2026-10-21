using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Un sac de graines pour les poules (5, 10 ou 20 kg : un prefab par taille, même script), acheté au magasin
    // d'alimentation. Il va dans l'inventaire ; sac en main, [E] sur la mangeoire d'un poulailler lance le
    // remplissage (RemplissageMangeoire : couper le haut, puis verser) ; vide, le sac disparaît.
    // Sa contenance se règle sur son prefab, son prix dans ReglagesRanch (section Poules).
    public class SacGraines : ObjetTenu
    {
        [Header("Sac")]
        [Tooltip("Le type d'objet de ce sac (une valeur par taille : sert à l'inventaire et à la sauvegarde).")]
        [SerializeField] TypeObjet type = TypeObjet.SacGraines5;
        [Tooltip("Ce qu'il contient (fiche Nourritures/Graines).")]
        [SerializeField] Nourriture graines;
        [Tooltip("Graines dans un sac neuf (kg).")]
        [SerializeField, Min(0.1f)] float contenance = 5f;
        // Ancien prix (avant ReglagesRanch) : copié une fois dans les réglages par la migration « Mettre tous les prix
        // dans les réglages », qui le passe alors à -1. À supprimer avec elle.
#pragma warning disable 0414
        [SerializeField, HideInInspector] int prix = -1;
#pragma warning restore 0414

        // Tous les sacs (en main, rangés ou posés).
        static readonly List<SacGraines> tous = new List<SacGraines>();
        public static IReadOnlyList<SacGraines> Tous => tous;

        public override TypeObjet Type => type;
        public override string Nom => $"le sac de graines de {contenance:0} kg";
        public string NomProduit => $"Sac de graines {contenance:0} kg";
        public Nourriture Graines => graines;
        public float Contenance => contenance;
        // Graines qui restent dans le sac (kg).
        public float Quantite { get; private set; }
        public bool Vide => Quantite <= 0.001f;

        // Ses dimensions (celles de sa prise : largeur, hauteur, épaisseur ; pivot sous le sac).
        public Vector3 Taille => prise is BoxCollider boite ? boite.size : new Vector3(0.25f, 0.35f, 0.12f);
        // Le haut du sac a été coupé (mini-jeu de la mangeoire) : on peut verser, il reste ouvert.
        public bool Ouvert { get; private set; }
        // Le centre de l'ouverture, en haut du sac.
        public Vector3 Ouverture => transform.TransformPoint(0f, Taille.y * 0.85f, 0f);

        // Le haut coupé tombe (le repli du sac disparaît) : le sac est ouvert pour de bon.
        public Transform Ouvrir()
        {
            Ouvert = true;
            var repli = transform.Find("Repli");
            if (repli) repli.SetParent(null, true);
            return repli;
        }

        protected override void Awake()
        {
            base.Awake();
            tous.Add(this);
            Quantite = contenance;
        }

        void OnDestroy() => tous.Remove(this);

        // Un sac neuf, plein et rangé : une copie de celui-ci (un prefab ou un sac de la scène).
        public SacGraines Nouveau()
        {
            var sac = Instantiate(this);
            sac.name = name.Replace("(Clone)", "");
            sac.Quantite = contenance;
            sac.Ranger();
            return sac;
        }

        public override string Decrire(Mains mains, out bool peutAgir)
        {
            string texte = base.Decrire(mains, out peutAgir);
            return peutAgir ? $"{texte} ({Quantite:0.#} kg)" : texte;
        }

        // Retire jusqu'à « quantite » kg (ce qui reste, au plus).
        public float Retirer(float quantite)
        {
            float retire = Mathf.Clamp(quantite, 0f, Quantite);
            Quantite -= retire;
            return retire;
        }

        // Sauvegarde : les graines qu'il contenait.
        public void RestaurerQuantite(float quantite) => Quantite = Mathf.Clamp(quantite, 0f, contenance);
    }
}
