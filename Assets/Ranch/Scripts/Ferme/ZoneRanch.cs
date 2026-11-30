using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Une propriété du joueur : un rectangle (centré sur cet objet) où il construit son ranch.
    // Sur le terrain, des piquets en marquent la limite ; en vue du ciel (PC), elle est tracée en jaune.
    // Les terrains achetés pour cette propriété l'attendent ici, jusqu'à ce qu'on les installe depuis son PC.
    public class ZoneRanch : MonoBehaviour
    {
        [Tooltip("Nom affiché quand on choisit où envoyer un terrain acheté.")]
        [SerializeField] string nom = "Ton ranch";
        [Tooltip("Dimensions de la propriété en mètres (X, Z).")]
        [SerializeField] Vector2 taille = new Vector2(56f, 54f);
        [Tooltip("Le tracé de la limite, affiché seulement en vue du ciel.")]
        [SerializeField] LineRenderer trace;

        static readonly List<ZoneRanch> toutes = new List<ZoneRanch>();
        public static IReadOnlyList<ZoneRanch> Toutes => toutes;

        // La VRAIE zone de ce nom (2026-11-18 : la carte principale avait 14 « Zone de ton terrain » en double ; un poulailler acheté chez
        // Reed allait dans la première, que le PC ne lit pas) : celle qu'un PC (PosteDeGestion) utilise, sinon la première. Null : aucune.
        public static ZoneRanch Principale(string nomObjet)
        {
            ZoneRanch premiere = null;
            foreach (var z in toutes)
            {
                if (!z || z.name != nomObjet) continue;
                if (!premiere) premiere = z;
                if (EstDunPC(z)) return z;
            }
            return premiere;
        }

        // La propriété du joueur où livrer un achat (poulailler…) : la zone du PC de Ton terrain, sinon celle d'un PC, sinon la première.
        public static ZoneRanch DuJoueur()
        {
            var tonTerrain = Principale("Zone de ton terrain");
            if (tonTerrain && EstDunPC(tonTerrain)) return tonTerrain;
            foreach (var poste in FindObjectsByType<PosteDeGestion>(FindObjectsSortMode.None))
                if (poste && poste.Zone) return poste.Zone;
            return tonTerrain ? tonTerrain : toutes.Count > 0 ? toutes[0] : null;
        }

        // Une propriété DU JOUEUR (2026-11-27, Benjamin : « le ranch, c'est à son père : rien à voir ») : son terrain (celui de son PC), ou une
        // zone sur un terrain qu'il a acheté aux Fox. Le ranch de Stanley n'en est pas une.
        public static bool EstAuJoueur(ZoneRanch z)
        {
            if (!z) return false;
            if (z == DuJoueur()) return true;
            foreach (var t in TerrainAVendre.Tous) if (t && t.Achete && z.Contient(t.Centre)) return true;
            return false;
        }

        // (les PC ACTIFS seulement : la carte a 13 copies cachées de la maison de Ton terrain, chacune avec son PC et sa zone)
        static bool EstDunPC(ZoneRanch z)
        {
            foreach (var poste in FindObjectsByType<PosteDeGestion>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                if (poste && poste.Zone == z) return true;
            return false;
        }

        // Niveaux des terrains achetés pour cette propriété, pas encore installés.
        readonly List<int> terrainsEnAttente = new List<int>();
        public IReadOnlyList<int> TerrainsEnAttente => terrainsEnAttente;
        public void RecevoirTerrain(int niveau) => terrainsEnAttente.Add(niveau);
        public void RetirerTerrain(int niveau) => terrainsEnAttente.Remove(niveau);
        public void RestaurerTerrains(IEnumerable<int> niveaux)
        {
            terrainsEnAttente.Clear();
            terrainsEnAttente.AddRange(niveaux);
        }

        // Rangs (1 petit, 2 moyen, 3 grand) des poulaillers achetés pour cette propriété, pas encore installés.
        readonly List<int> poulaillersEnAttente = new List<int>();
        public IReadOnlyList<int> PoulaillersEnAttente => poulaillersEnAttente;
        public void RecevoirPoulailler(int rang) => poulaillersEnAttente.Add(rang);
        public void RetirerPoulailler(int rang) => poulaillersEnAttente.Remove(rang);
        public void RestaurerPoulaillers(IEnumerable<int> rangs)
        {
            poulaillersEnAttente.Clear();
            poulaillersEnAttente.AddRange(rangs);
        }

        // Les granges achetées chez Reed pour cette propriété, pas encore posées (2026-11-29).
        int grangesEnAttente;
        public int GrangesEnAttente => grangesEnAttente;
        public void RecevoirGrange() => grangesEnAttente++;
        public void RetirerGrange() => grangesEnAttente = Mathf.Max(0, grangesEnAttente - 1);
        public void RestaurerGranges(int nombre) => grangesEnAttente = Mathf.Max(0, nombre);

        // Les bêtes achetées au marché, pas encore mises dans un pâturage (2026-11-29, Benjamin : « la bête va dans le stock, puis le PC ») :
        // le PC les crée dans le pâturage choisi.
        [System.Serializable]
        public struct BeteEnStock
        {
            public int sexe;   // (Bovin.Sexe)
            public bool veau;
            public string Nom => veau ? ((Bovin.Sexe)sexe == Bovin.Sexe.Vache ? "Veau femelle" : "Veau mâle")
                                      : ((Bovin.Sexe)sexe == Bovin.Sexe.Vache ? "Vache adulte" : "Taureau adulte");
        }
        readonly List<BeteEnStock> betesEnAttente = new List<BeteEnStock>();
        public IReadOnlyList<BeteEnStock> BetesEnAttente => betesEnAttente;
        public void RecevoirBete(Bovin.Sexe sexe, bool veau) => betesEnAttente.Add(new BeteEnStock { sexe = (int)sexe, veau = veau });
        public void RetirerBete(int index) { if (index >= 0 && index < betesEnAttente.Count) betesEnAttente.RemoveAt(index); }
        public void RestaurerBetes(IEnumerable<BeteEnStock> betes)
        {
            betesEnAttente.Clear();
            if (betes != null) betesEnAttente.AddRange(betes);
        }

        // Les propriétés du joueur, une fois chacune (la carte a des copies de « Zone de ton terrain » : la vraie, celle du PC), la sienne
        // d'abord. Pour « où envoyer » une bête achetée (2026-11-29).
        public static List<ZoneRanch> DuJoueurToutes()
        {
            var liste = new List<ZoneRanch>();
            var principale = DuJoueur();
            if (principale && EstAuJoueur(principale)) liste.Add(principale);
            var noms = new HashSet<string>();
            if (principale) noms.Add(principale.name);
            foreach (var z in toutes)
            {
                if (!z || noms.Contains(z.name) || !EstAuJoueur(z)) continue;
                var vraie = Principale(z.name);
                if (!vraie) continue;
                noms.Add(z.name);
                liste.Add(vraie);
            }
            return liste;
        }

        // Ce pâturage est-il au joueur ? Acheté (posé au PC), ou dans une de ses propriétés (son terrain, ceux achetés aux Fox).
        public static bool PaturageAuJoueur(Paturage p)
        {
            if (!p) return false;
            if (p.Achete) return true;
            foreach (var z in toutes)
                if (z && z.Contient(p.transform.position) && EstAuJoueur(z)) return true;
            return false;
        }

        public static int BetesDans(Paturage p)
        {
            int n = 0;
            foreach (var b in Bovin.Toutes) if (b && b.Paturage == p) n++;
            return n;
        }

        // Les éléments de départ rangés dans le stock : cachés, jusqu'à ce qu'on les réinstalle.
        readonly List<Deplacable> elementsEnStock = new List<Deplacable>();
        public IReadOnlyList<Deplacable> ElementsEnStock => elementsEnStock;

        // Raison pour laquelle un élément posé ne peut pas aller dans le stock (null : il peut).
        // Tout se range, sauf la maison (c'est là qu'est le PC) et un pâturage qui a des bêtes.
        public static string RefusStock(Deplacable element)
        {
            if (element.GetComponentInChildren<PosteDeGestion>(true)) return "la maison reste en place (c'est là qu'est le PC)";
            var paturage = element.GetComponent<Paturage>();
            if (paturage)
                foreach (var bete in Bovin.Toutes)
                    if (bete.Paturage == paturage) return "il y a des bêtes dedans";
            var rangement = element.GetComponent<Stockage>();
            if (rangement && rangement.Occupees > 0) return "il contient des objets : vide-le d'abord";
            var poulailler = element.GetComponent<Poulailler>();
            if (poulailler && poulailler.NombreDePoules + poulailler.NombreDeCouvaisons > 0) return "il y a des poules dedans";
            var grange = element.GetComponent<Grange>();
            if (grange && grange.Achetee && !grange.Contenu.Vide) return "il y a du foin dedans";
            return null;
        }

        // Range un élément posé : un terrain acheté redevient un terrain à installer ; un élément de départ est caché.
        public void Stocker(Deplacable element)
        {
            var poulailler = element.GetComponent<Poulailler>();
            if (poulailler && poulailler.Rang > 0)
            {
                RecevoirPoulailler(poulailler.Rang);
                Destroy(element.gameObject);
                return;
            }
            var grange = element.GetComponent<Grange>();
            if (grange && grange.Achetee)
            {
                RecevoirGrange();
                Destroy(element.gameObject);
                return;
            }
            var paturage = element.GetComponent<Paturage>();
            if (paturage && paturage.Achete)
            {
                RecevoirTerrain(paturage.Niveau);
                Destroy(element.gameObject);
                return;
            }
            if (!elementsEnStock.Contains(element)) elementsEnStock.Add(element);
            element.gameObject.SetActive(false);
        }

        // Réinstallé depuis le stock : il réapparaît (le PC le pose ensuite à sa nouvelle place).
        public void Sortir(Deplacable element)
        {
            elementsEnStock.Remove(element);
            element.gameObject.SetActive(true);
        }

        public string Nom => nom;
        public Vector2 Taille => taille;

        void OnEnable() => toutes.Add(this);
        void OnDisable() => toutes.Remove(this);

        void Awake()
        {
            float x = taille.x / 2f, z = taille.y / 2f;
            trace.positionCount = 4;
            trace.loop = true;
            trace.SetPositions(new[]
            {
                transform.TransformPoint(-x, 0.3f, -z), transform.TransformPoint(x, 0.3f, -z),
                transform.TransformPoint(x, 0.3f, z), transform.TransformPoint(-x, 0.3f, z),
            });
            Afficher(false);
        }

        public void Afficher(bool visible) => trace.enabled = visible;

        public bool Contient(Vector3 position)
        {
            Vector3 local = transform.InverseTransformPoint(position);
            return Mathf.Abs(local.x) <= taille.x / 2f && Mathf.Abs(local.z) <= taille.y / 2f;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(Vector3.zero, new Vector3(taille.x, 0.1f, taille.y));
        }
    }
}
