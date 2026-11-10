using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Les couches de neige des sapins (objets « Neige_… ») ne servent qu'en hiver : le reste de l'année, on les éteint pour ne pas les dessiner pour rien.
    // Elles se rallument peu à peu quand l'hiver arrive (le shader les fait pousser avec la saison). À côté de l'objet Saison ; personne ne l'appelle.
    public class NeigeSapins : MonoBehaviour
    {
        [Tooltip("Couches allumées ou éteintes par image quand la saison change (toutes d'un coup, l'image saccaderait).")]
        [SerializeField, Min(1)] int parImage = 500;

        readonly List<GameObject> couches = new List<GameObject>();
        bool visibles;
        int curseur;

        static bool Voulues => Saison.Poids.w > 0.001f;

        void Start()
        {
            foreach (var groupe in FindObjectsByType<LODGroup>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (groupe.name.StartsWith("Neige_")) couches.Add(groupe.gameObject);
            visibles = Voulues;
            foreach (var c in couches) c.SetActive(visibles);
            curseur = couches.Count;
        }

        void Update()
        {
            if (curseur >= couches.Count)
            {
                if (Voulues == visibles) return;
                visibles = Voulues;
                curseur = 0;
            }
            int fin = Mathf.Min(curseur + parImage, couches.Count);
            for (; curseur < fin; curseur++)
                if (couches[curseur]) couches[curseur].SetActive(visibles);
        }
    }
}
