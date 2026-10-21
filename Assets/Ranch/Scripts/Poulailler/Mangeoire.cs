using UnityEngine;

namespace Ranch
{
    // La mangeoire d'un poulailler (le support où l'on met les graines) : un bac qui garde les graines.
    // On la remplit avec un sac par le mini-jeu RemplissageMangeoire (sur le même objet) ; les poules qui ont
    // faim viennent y picorer tout autour. Contenance et taille du bac se règlent sur son prefab.
    public class Mangeoire : MonoBehaviour
    {
        [Header("Stockage")]
        [Tooltip("Graines qu'elle contient au plus (kg).")]
        [SerializeField, Min(0.1f)] float contenance = 10f;

        [Tooltip("Les graines visibles, étirées en hauteur selon ce qui reste (cachées quand elle est vide).")]
        [SerializeField] Transform niveauGraines;
        [Tooltip("Distance (m) entre le centre de la mangeoire et les poules qui y mangent.")]
        [SerializeField] float rayonPlaces = 0.45f;
        [Tooltip("Intérieur du bac (m, longueur × largeur, centré sur la mangeoire) : les graines qui tombent au-dessus y entrent.")]
        [SerializeField] Vector2 tailleBac = new Vector2(0.66f, 0.22f);

        // Hauteur des graines visibles quand la mangeoire est pleine (m) : la taille du bloc de graines du prefab.
        const float EpaisseurPleine = 0.056f;

        readonly Lot contenu = new Lot();
        // Le niveau affiché (0 → 1), qui suit le vrai niveau en douceur.
        float niveauAffiche;

        // La surface des graines (hauteur dans le monde) : là où arrivent celles qu'on verse.
        public float HauteurSurface => niveauGraines ? niveauGraines.position.y + EpaisseurPleine * niveauAffiche : transform.position.y;

        public Lot Contenu => contenu;
        public float Contenance => contenance;
        public bool AGraines => !contenu.Vide;
        public string Etat => contenu.Vide ? "Mangeoire vide" : $"Mangeoire : {contenu.quantite:0.#} / {contenance:0.#} kg de {contenu.Nom}";

        // Une place pour manger tout autour (au hasard), au sol.
        public Vector3 PlaceAuHasard()
        {
            var cercle = Random.insideUnitCircle.normalized * rayonPlaces;
            return transform.position + new Vector3(cercle.x, 0f, cercle.y);
        }

        // Une poule picore : retire jusqu'à « quantite » kg (ce qui reste, au plus).
        public float Retirer(float quantite) => contenu.Retirer(quantite);

        // Peut-elle recevoir ces graines (vide, ou les mêmes) ?
        public bool Accepte(Nourriture graines) => contenu.Accepte(graines);
        public bool Pleine(Nourriture graines) => contenu.QuantiteMax(graines, contenance) < 0.001f;

        // Ce qui peut encore y entrer (kg) de ces graines : 0 si elle est pleine ou contient autre chose.
        public float Place(Nourriture graines) => Accepte(graines) ? Mathf.Max(0f, contenu.QuantiteMax(graines, contenance)) : 0f;

        // Des graines tombent dedans : retourne ce qui est entré (le reste déborde).
        public float Ajouter(Nourriture graines, float quantite) => contenu.Ajouter(graines, quantite, 0f, contenance);

        // Ce point (une graine qui tombe) est-il au-dessus du bac ?
        public bool AuDessusDuBac(Vector3 point)
        {
            Vector3 local = transform.InverseTransformPoint(point);
            return Mathf.Abs(local.x) <= tailleBac.x / 2f && Mathf.Abs(local.z) <= tailleBac.y / 2f;
        }

        void Update()
        {
            contenu.VieillirCetteFrame();
            if (!niveauGraines) return;
            // Le niveau monte (ou baisse) en douceur, sans couche minimale : quelques grammes, une fine pellicule.
            float vrai = contenu.Vide ? 0f : contenu.quantite * contenu.nourriture.encombrement / contenance;
            niveauAffiche = Mathf.MoveTowards(niveauAffiche, vrai, Time.deltaTime * 0.5f);
            niveauGraines.gameObject.SetActive(niveauAffiche > 0.002f);
            if (niveauAffiche > 0.002f)
            {
                contenu.Teinter(niveauGraines);
                niveauGraines.localScale = new Vector3(1f, niveauAffiche, 1f);
            }
        }
    }
}
