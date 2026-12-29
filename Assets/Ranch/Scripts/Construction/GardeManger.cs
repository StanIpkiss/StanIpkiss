using UnityEngine;

namespace Ranch
{
    // LE GARDE-MANGER (essai du ranch dans la forêt, 2026-12-29, Benjamin : « il faut que les hommes de main ils mangent avec tes provisions ») : les œufs que mangent les
    // hommes, visibles sur ses étagères. Le joueur y vide son panier (clic gauche, le panier en main) ; chaque homme y vient une fois par jour, avant de travailler.
    public class GardeManger : MonoBehaviour, IInteractif
    {
        [Tooltip("Les œufs visibles sur les étagères (montrés dans l'ordre, selon le nombre d'œufs).")]
        [SerializeField] GameObject[] oeufsVisibles;
        [Tooltip("Où se tient un homme pour manger (m devant lui, sur +Z).")]
        [SerializeField, Min(0.3f)] float recul = 1f;
        [Tooltip("Où attendent les hommes qui n'ont rien à manger (m plus loin : la place du joueur avec son panier).")]
        [SerializeField, Min(0f)] float reculAttente = 1.8f;

        public int Oeufs { get; private set; }

        public bool PeutNourrirUnHomme => Oeufs >= (ForetRanch.Actuelle ? ForetRanch.Actuelle.Reglages.oeufsParRepas : 1);

        void Awake() => Montrer();

        public void Mettre(int nombre)
        {
            Oeufs = Mathf.Max(0, Oeufs + nombre);
            Montrer();
        }

        public bool Prendre(int nombre)
        {
            if (Oeufs < nombre) return false;
            Mettre(-nombre);
            return true;
        }

        // Côte à côte devant lui (rang : 0, 1, 2…).
        public Vector3 Devant(int rang)
        {
            float x = (rang % 3 - 1) * 0.9f;
            return transform.TransformPoint(new Vector3(x, 0f, recul + rang / 3 * 0.9f));
        }

        // Là où attendent ceux qui n'ont rien à manger : plus loin, le joueur passe devant eux avec son panier.
        public Vector3 Attente(int rang)
        {
            float x = (rang % 4 - 1.5f) * 1.1f;
            return transform.TransformPoint(new Vector3(x, 0f, recul + reculAttente + rang / 4 * 1f));
        }

        void Montrer()
        {
            for (int i = 0; i < oeufsVisibles.Length; i++)
                if (oeufsVisibles[i] && oeufsVisibles[i].activeSelf != i < Oeufs) oeufsVisibles[i].SetActive(i < Oeufs);
        }

        // ───── Avec le joueur ─────

        static Panier PanierPlein(Mains mains) => mains.Inventaire.EnMain is Panier p && p.Oeufs > 0 ? p : null;

        public string Decrire(Mains mains, out bool peutAgir)
        {
            peutAgir = PanierPlein(mains);
            return peutAgir ? "Ranger les œufs" : null;
        }

        public void Interagir(Mains mains)
        {
            var panier = PanierPlein(mains);
            if (!panier) return;
            int nombre = panier.Oeufs;
            while (panier.RetirerOeuf()) { }
            Mettre(nombre);
            if (ForetRanch.Actuelle) ForetRanch.Actuelle.Noter($"{nombre} œufs de plus au garde-manger : {Oeufs}");
        }

#if UNITY_EDITOR
        public void Configurer(GameObject[] oeufs) => oeufsVisibles = oeufs;
#endif
    }
}
