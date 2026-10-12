using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Un poulailler : un enclos grillagé où vivent les poules, et une cabane avec ses nids où elles pondent.
    // Un nid garde jusqu'à « oeufsParNid » œufs, chacun recouvert de foin et de plumes. Quand tous les nids
    // sont pleins, les poules pondent par terre, là où elles sont (œufs à ramasser au sol).
    // Trois tailles = trois prefabs (Prefabs/Poulailler/PoulaillerPetit, Moyen, Grand), même script.
    public class Poulailler : MonoBehaviour
    {
        // Les poules restent à cette distance du grillage.
        const float Marge = 0.4f;
        const string NomCouverture = "Couverture";
        // Où se posent les œufs dans un nid (repère du nid) : en triangle autour du centre.
        const float RayonPlaces = 0.065f;

        [Tooltip("Dimensions de l'enclos en mètres (X, Z), centré sur le poulailler.")]
        [SerializeField] Vector2 taille = new Vector2(4f, 3f);
        [Tooltip("Les nids de la cabane, où les poules pondent.")]
        [SerializeField] Transform[] nids;
        [Tooltip("Œufs qu'un nid peut garder. Tous les nids pleins : les poules pondent par terre.")]
        [SerializeField, Min(1)] int oeufsParNid = 3;
        [Tooltip("Nombre de poules au plus (0 : autant que de nids, soit 2 pour le petit, 4 pour le moyen, 6 pour le grand). " +
                 "Une poule de plus n'y entre pas : elle reste dehors et ne pond pas.")]
        [SerializeField, Min(0)] int maxPoules = 0;
        [Tooltip("Le prefab de l'œuf dans un nid (Prefabs/Poulailler/Oeuf).")]
        [SerializeField] GameObject modeleOeuf;
        [Tooltip("Le foin et les plumes qui recouvrent un œuf pondu (Prefabs/Poulailler/CouvertureNid) : à dégager pour le ramasser.")]
        [SerializeField] GameObject modeleCouverture;
        [Tooltip("Le prefab de l'œuf pondu par terre (Prefabs/Poulailler/OeufAuSol) : on le ramasse en le visant, panier en main.")]
        [SerializeField] GameObject modeleOeufAuSol;

        [Header("Test")]
        [Tooltip("Œufs déjà dans les nids au lancement (répartis nid par nid, au plus ce que les nids peuvent garder).")]
        [SerializeField, Min(0)] int oeufsAuDepart;

        static readonly List<Poulailler> tous = new List<Poulailler>();

        // Par nid : ses places (un œuf ou rien), et la poule qui y va pour pondre.
        GameObject[][] oeufs;
        Poule[] reservations;

        // Sa mangeoire (dans l'enclos), où les poules mangent les graines (null : aucune).
        public Mangeoire Mangeoire { get; private set; }
        // Son abreuvoir (dans l'enclos), où les poules boivent (null : aucun).
        public Abreuvoir Abreuvoir { get; private set; }
        // La barrière de l'entrée (null : pas de barrière, l'entrée reste ouverte… mais les poules ne s'en vont pas).
        public Barriere Barriere { get; private set; }
        public bool BarriereOuverte => Barriere && Barriere.Ouverte;
        // Juste devant la barrière, dans l'enclos, et juste derrière, dehors : le chemin d'une poule qui s'échappe.
        public Vector3 DevantLaBarriere => Barriere ? Barriere.Milieu - Barriere.VersLExterieur(transform.position) * 0.6f : transform.position;
        public Vector3 DerriereLaBarriere => Barriere ? Barriere.Milieu + Barriere.VersLExterieur(transform.position) * 0.9f : transform.position;

        // Les poules qui y vivent.
        readonly List<Poule> poules = new List<Poule>();
        public int MaxPoules => maxPoules > 0 ? maxPoules : nids.Length;
        public int NombreDePoules => poules.Count;
        public bool Plein => poules.Count >= MaxPoules;

        // Une poule s'y installe (faux s'il est plein : elle reste dehors).
        public bool Accueillir(Poule poule)
        {
            if (poules.Contains(poule)) return true;
            if (Plein) return false;
            poules.Add(poule);
            return true;
        }

        public void Quitter(Poule poule)
        {
            poules.Remove(poule);
            LibererNid(poule);
        }

        public int NombreDeNids => nids.Length;
        public Transform Nid(int i) => nids[i];
        public int IndexDuNid(Transform nid) => System.Array.IndexOf(nids, nid);

        // Le nombre d'œufs qui attendent dans les nids (ceux pondus par terre ne comptent pas).
        public int Oeufs
        {
            get
            {
                int n = 0;
                for (int i = 0; i < nids.Length; i++) n += OeufsDans(i);
                return n;
            }
        }

        public int OeufsDans(int i)
        {
            int n = 0;
            foreach (var oeuf in oeufs[i]) if (oeuf) n++;
            return n;
        }

        // Les œufs du nid.
        public IEnumerable<GameObject> OeufsDuNid(int i)
        {
            foreach (var oeuf in oeufs[i]) if (oeuf) yield return oeuf;
        }

        bool NidPlein(int i) => !System.Array.Exists(oeufs[i], o => !o);
        public bool NidsPleins
        {
            get
            {
                for (int i = 0; i < nids.Length; i++) if (!NidPlein(i)) return false;
                return true;
            }
        }

        // Le foin et les plumes qui restent sur cet œuf (null : plus rien).
        public static Transform CouvertureDe(GameObject oeuf) => oeuf ? oeuf.transform.Find(NomCouverture) : null;
        public static bool Degage(GameObject oeuf) => oeuf && (!CouvertureDe(oeuf) || CouvertureDe(oeuf).childCount == 0);

        void Awake()
        {
            oeufs = new GameObject[nids.Length][];
            for (int i = 0; i < nids.Length; i++) oeufs[i] = new GameObject[oeufsParNid];
            reservations = new Poule[nids.Length];
            Mangeoire = GetComponentInChildren<Mangeoire>();
            Abreuvoir = GetComponentInChildren<Abreuvoir>();
            Barriere = GetComponentInChildren<Barriere>();
        }

        void Start()
        {
            for (int n = 0; n < oeufsAuDepart && !NidsPleins; n++) PoserOeuf(n % nids.Length);
        }

        void OnEnable() => tous.Add(this);
        void OnDisable() => tous.Remove(this);

        // Test (en Play, menu ⋮ du composant) : remplit tous les nids.
        [ContextMenu("Remplir les nids d'œufs")]
        void RemplirLesNids()
        {
            if (!Application.isPlaying) return;
            for (int i = 0; i < nids.Length; i++)
                while (!NidPlein(i)) PoserOeuf(i);
        }

        // Un œuf recouvert de foin et de plumes, à la première place libre du nid.
        void PoserOeuf(int i)
        {
            int place = System.Array.FindIndex(oeufs[i], o => !o);
            if (place < 0) return;
            if (!modeleOeuf)
            {
                Debug.LogError("Ranch : le poulailler n'a pas de prefab d'œuf (champ « Modele Oeuf » vide).", this);
                return;
            }
            var oeuf = Instantiate(modeleOeuf, nids[i]);
            Placer(oeuf, i, place);
            if (modeleCouverture) Instantiate(modeleCouverture, oeuf.transform).name = NomCouverture;
        }

        void Placer(GameObject oeuf, int nid, int place)
        {
            oeufs[nid][place] = oeuf;
            oeuf.transform.SetParent(nids[nid], false);
            Vector3 position = oeufsParNid == 1 ? Vector3.zero : Quaternion.Euler(0f, place * 360f / oeufsParNid, 0f) * Vector3.forward * RayonPlaces;
            oeuf.transform.localPosition = position;
            oeuf.transform.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
        }

        // Les nids ont un collider (pour les viser) : les poules ne doivent pas buter dessus pour aller pondre.
        public void LaisserPasser(Collider corps)
        {
            foreach (var nid in nids)
                foreach (var collider in nid.GetComponents<Collider>())
                    Physics.IgnoreCollision(corps, collider);
        }

        // Le poulailler dont l'enclos contient cette position (null : aucun).
        public static Poulailler Contenant(Vector3 position)
        {
            foreach (var poulailler in tous)
                if (poulailler.Contient(position)) return poulailler;
            return null;
        }

        public bool Contient(Vector3 position, float marge = 0f)
        {
            Vector3 local = transform.InverseTransformPoint(position);
            return Mathf.Abs(local.x) <= taille.x * 0.5f - marge && Mathf.Abs(local.z) <= taille.y * 0.5f - marge;
        }

        public Vector3 PointAleatoire()
        {
            float x = Random.Range(-taille.x * 0.5f + Marge, taille.x * 0.5f - Marge);
            float z = Random.Range(-taille.y * 0.5f + Marge, taille.y * 0.5f - Marge);
            return transform.TransformPoint(new Vector3(x, 0f, z));
        }

        // ───── Ponte ─────

        // Un nid qui a encore de la place et où aucune autre poule ne va, gardé pour elle (null : aucun).
        // Le plus proche d'elle.
        public Transform ReserverNid(Poule poule)
        {
            int choisi = -1;
            float meilleur = float.MaxValue;
            for (int i = 0; i < nids.Length; i++)
            {
                if (NidPlein(i) || reservations[i]) continue;
                float distance = (nids[i].position - poule.transform.position).sqrMagnitude;
                if (distance < meilleur) { meilleur = distance; choisi = i; }
            }
            if (choisi < 0) return null;
            reservations[choisi] = poule;
            return nids[choisi];
        }

        // Elle n'y va plus (partie, retirée…) : le nid est libre pour une autre.
        public void LibererNid(Poule poule)
        {
            for (int i = 0; i < reservations.Length; i++)
                if (reservations[i] == poule) reservations[i] = null;
        }

        // Elle a pondu dans le nid qu'elle avait réservé (plein entre-temps : l'œuf tombe par terre, devant le nid).
        public void Pondre(Poule poule, Transform nid)
        {
            int i = IndexDuNid(nid);
            if (i < 0) return;
            reservations[i] = null;
            if (NidPlein(i)) PondreAuSol(nid.position);
            else PoserOeuf(i);
        }

        // Tous les nids pleins : elle pond par terre, là où elle est.
        public void PondreAuSol(Vector3 position)
        {
            if (!modeleOeufAuSol)
            {
                Debug.LogError("Ranch : le poulailler n'a pas de prefab d'œuf au sol (champ « Modele Oeuf Au Sol » vide).", this);
                return;
            }
            position.y = transform.position.y;
            Instantiate(modeleOeufAuSol, position, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
        }

        // ───── Ramassage ─────

        // L'œuf sort de son nid (faux s'il n'y est pas ou s'il est encore recouvert).
        public bool PrendreOeuf(int i, GameObject oeuf)
        {
            int place = System.Array.IndexOf(oeufs[i], oeuf);
            if (place < 0 || !Degage(oeuf)) return false;
            oeufs[i][place] = null;
            oeuf.transform.SetParent(null, true);
            return true;
        }

        // L'œuf retourne dans son nid (le ramassage s'arrête alors qu'on le tenait) ; si une poule l'a rempli
        // entre-temps, il est posé par terre devant.
        public void RemettreOeuf(GameObject oeuf, int i)
        {
            int place = System.Array.FindIndex(oeufs[i], o => !o);
            if (place >= 0)
            {
                Placer(oeuf, i, place);
                return;
            }
            Destroy(oeuf);
            PondreAuSol(nids[i].position);
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(Vector3.zero, new Vector3(taille.x, 0.1f, taille.y));
        }
    }
}
