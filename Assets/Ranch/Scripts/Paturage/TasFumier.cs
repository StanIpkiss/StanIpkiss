using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Un tas de fumier dans un pâturage (FumierPaturage le crée, le fait grossir) : on le ramasse à la fourche (clic gauche, Fourche). Il se vise
    // sans collider (Vise) : un collider arrêterait les bêtes et le joueur. Vieux, il attire des mouches : on voit qu'il traîne.
    public class TasFumier : MonoBehaviour
    {
        [Tooltip("Rayon (m) d'un tas de 10 unités ; plus gros, il grandit.")]
        [SerializeField, Min(0.05f)] float rayon = 0.3f;
        [Tooltip("Les mouches : elles tournent au-dessus du tas quand il est vieux.")]
        [SerializeField] Transform[] mouches = new Transform[0];
        [Tooltip("Minutes avant que les mouches arrivent.")]
        [SerializeField, Min(0f)] float minutesAvantMouches = 2f;

        static readonly List<TasFumier> tous = new List<TasFumier>();
        public static IReadOnlyList<TasFumier> Tous => tous;
        public float Age => age;

        public FumierPaturage Lieu { get; private set; }
        public float Quantite { get; private set; }
        public Nourriture Fumier { get; private set; }
        float age, phase;
        bool mouchesVues;

        void OnEnable() => tous.Add(this);
        void OnDisable() => tous.Remove(this);

        void Awake()
        {
            GetComponent<MeshFilter>().sharedMesh = FormeFumier.Dome(Random.Range(0, 100));
            phase = Random.value * 10f;
            foreach (var m in mouches) if (m) m.gameObject.SetActive(false);
        }

        public void Poser(FumierPaturage lieu, Nourriture fumier, float quantite, float ageDepart)
        {
            Lieu = lieu;
            Fumier = fumier;
            Quantite = quantite;
            age = ageDepart;
            // (du compost jeté par terre : noir, et pas de mouches)
            var bloc = new MaterialPropertyBlock();
            bloc.SetColor("_BaseColor", fumier.CouleurDebug);
            GetComponent<Renderer>().SetPropertyBlock(bloc);
            Ajuster();
        }

        public void Grossir(float quantite)
        {
            Quantite += quantite;
            Ajuster();
        }

        public float Retirer(float quantite)
        {
            float pris = Mathf.Clamp(quantite, 0f, Quantite);
            Quantite -= pris;
            if (Quantite < 0.5f) Destroy(gameObject);
            else Ajuster();
            return pris;
        }

        void Ajuster() => transform.localScale = Vector3.one * (rayon * Mathf.Pow(Mathf.Max(0.5f, Quantite) / 10f, 1f / 3f));

        void Update()
        {
            age += Temps.MinutesEcoulees;
            bool dessus = age >= minutesAvantMouches && Fumier && Fumier.type == TypeNourriture.Fumier;
            if (dessus != mouchesVues)
            {
                mouchesVues = dessus;
                foreach (var m in mouches) if (m) m.gameObject.SetActive(dessus);
            }
            if (!dessus) return;
            for (int i = 0; i < mouches.Length; i++)
            {
                if (!mouches[i]) continue;
                float t = Time.time * (1.7f + i * 0.45f) + phase + i * 2.1f;
                mouches[i].localPosition = new Vector3(Mathf.Cos(t) * (0.7f + 0.3f * Mathf.Sin(t * 1.7f)), 1.5f + 0.5f * Mathf.Sin(t * 2.3f + i), Mathf.Sin(t * 1.3f) * 0.9f);
            }
        }

        // Le tas que regarde le joueur (null : aucun) : le plus près du centre de l'écran, à « portee » mètres de ses yeux au plus.
        public static TasFumier Vise(Ray regard, float portee)
        {
            TasFumier meilleur = null;
            float ecartMin = 0.5f;
            foreach (var tas in tous)
            {
                Vector3 vers = tas.transform.position + Vector3.up * 0.08f - regard.origin;
                float loin = Vector3.Dot(vers, regard.direction);
                if (loin < 0f || loin > portee) continue;
                float ecart = (vers - regard.direction * loin).magnitude;
                if (ecart >= ecartMin) continue;
                ecartMin = ecart;
                meilleur = tas;
            }
            return meilleur;
        }
    }
}
