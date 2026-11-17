using System.Collections;
using UnityEngine;

namespace Ranch
{
    // La maison livrée avec un terrain acheté (suite du tutoriel) : toute propriété achetée a OBLIGATOIREMENT une petite maison, avec un
    // lit et un PC (le prefab « MaisonDepart »). Elle est posée d'avance dans la scène, cachée, à l'emplacement de cet objet, et se
    // construit (elle sort du sol) quand le terrain est acheté (PanneauTerrain.Acheter → Livrer).
    // Plus tard il y aura plusieurs types de maisons : le type, c'est le prefab du champ « modele » (un seul pour l'instant). Pour en
    // changer : mettre un autre prefab dans « modele », supprimer l'instance cachée et relancer « Ton terrain : la maison de départ ».
    public class MaisonDuTerrain : MonoBehaviour
    {
        [Tooltip("Le type de maison livré avec le terrain (prefab : maison, lit, PC). Sert au générateur, qui en pose une instance cachée.")]
        [SerializeField] GameObject modele;
        [Tooltip("La maison de la scène (instance du modèle, cachée jusqu'à l'achat du terrain).")]
        [SerializeField] GameObject maison;
        [Tooltip("Secondes que met la maison à sortir du sol.")]
        [SerializeField, Min(0.1f)] float dureeConstruction = 1.5f;

        public bool Livree { get; private set; }
        public GameObject Modele => modele;

        // Déjà visible dans la carte (2026-11-17, Benjamin : « il manque la petite maison, mets-la sur la carte » ; Stanley donne le terrain
        // dès le début) : elle est là, sans sortir du sol ; l'herbe est dégagée dessous au lancement.
        void Start()
        {
            if (maison && maison.activeSelf) HerbeTerrain.DegagerSous(maison.transform);
        }

        // Le terrain est acheté : la maison se construit, avec son lit et son PC.
        // « immediat » (le chargement d'une sauvegarde) : la maison est là d'un coup, sans sortir du sol.
        public void Livrer(bool immediat = false)
        {
            if (Livree) return;
            Livree = true;
            if (!maison)
            {
                Debug.LogWarning("Ranch : le terrain n'a pas de maison à livrer : lance « Ranch > Migrations > Ton terrain : la maison de départ ».", this);
                return;
            }
            // déjà posée sur la carte : rien à construire
            if (maison.activeSelf) return;
            if (!immediat)
            {
                StartCoroutine(Construire());
                return;
            }
            maison.SetActive(true);
            HerbeTerrain.DegagerSous(maison.transform);
        }

        IEnumerator Construire()
        {
            var t = maison.transform;
            Vector3 echelle = t.localScale;
            maison.SetActive(true);
            // L'herbe ne doit pas traverser le plancher ni les murs : elle est dégagée sous les meshes de la maison (à sa taille entière, avant
            // qu'elle sorte du sol).
            HerbeTerrain.DegagerSous(t);
            t.localScale = new Vector3(echelle.x, echelle.y * 0.02f, echelle.z);
            for (float temps = 0f; temps < dureeConstruction; temps += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, temps / dureeConstruction);
                t.localScale = new Vector3(echelle.x, echelle.y * Mathf.Max(0.02f, k), echelle.z);
                yield return null;
            }
            t.localScale = echelle;
        }
    }
}
