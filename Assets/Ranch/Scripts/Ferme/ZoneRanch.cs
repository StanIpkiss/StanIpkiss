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
            foreach (var poste in PosteDeGestion.Actifs)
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

        // Sur une propriété DU JOUEUR (son terrain, un terrain acheté aux Fox) ? (2026-12-03, Benjamin : « pourquoi mon employé va chez
        // Stanley remplir de l'eau ? Personne ne doit aller chez Stanley, son terrain, c'est son terrain » : les employés et le PC ne
        // prennent que ce qui est chez le joueur.)
        public static bool SurLesTerresDuJoueur(Vector3 position)
        {
            foreach (var z in toutes)
                if (z && z.Contient(position) && EstAuJoueur(z)) return true;
            return false;
        }

        // (les PC ACTIFS seulement : la carte a 13 copies cachées de la maison de Ton terrain, chacune avec son PC et sa zone ; registre
        // PosteDeGestion.Actifs, plus de recherche dans la scène à chaque appel)
        static bool EstDunPC(ZoneRanch z)
        {
            foreach (var poste in PosteDeGestion.Actifs)
                if (poste && poste.Zone == z) return true;
            return false;
        }

        // Niveaux des terrains achetés pour cette propriété, pas encore installés.
        readonly List<int> terrainsEnAttente = new List<int>();
        public IReadOnlyList<int> TerrainsEnAttente => terrainsEnAttente;
        // (2026-12-23) Neuf ou non, CHACUN LE SIEN (même rang que `terrainsEnAttente`) : neuf, il a sa botte et sa fourche une fois posé ; rangé puis reposé, il
        // revient vide (son foin est au stock). Avant, un seul compteur pour tous : un petit déjà utilisé prenait la botte d'un grand tout juste acheté.
        readonly List<bool> neufs = new List<bool>();
        public IReadOnlyList<bool> TerrainsNeufs => neufs;
        public void RecevoirTerrain(int niveau, bool neuf = true)
        {
            terrainsEnAttente.Add(niveau);
            neufs.Add(neuf);
        }
        // Un pâturage de ce niveau sort du stock ; vrai : il était neuf. Deux de la même taille : posé, le neuf d'abord ; vendu, l'utilisé d'abord.
        public bool RetirerTerrain(int niveau, bool neufDAbord = true)
        {
            int rang = -1;
            for (int i = 0; i < terrainsEnAttente.Count; i++)
                if (terrainsEnAttente[i] == niveau && (rang < 0 || (neufs[i] == neufDAbord && neufs[rang] != neufDAbord))) rang = i;
            if (rang < 0) return false;
            bool neuf = neufs[rang];
            terrainsEnAttente.RemoveAt(rang);
            neufs.RemoveAt(rang);
            return neuf;
        }
        public void RestaurerTerrains(IReadOnlyList<int> niveaux, IReadOnlyList<bool> sontNeufs)
        {
            terrainsEnAttente.Clear();
            neufs.Clear();
            for (int i = 0; i < niveaux.Count; i++) RecevoirTerrain(niveaux[i], sontNeufs[i]);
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

        // Les BÂTIMENTS achetés pour cette propriété, pas encore posés (la grange chez Reed, l'écurie et la carrière chez l'éleveur… : la
        // table de BatimentAchete) : combien par type (audit 2026-12-02 : un seul compteur pour tous les types).
        readonly Dictionary<TypeBatiment, int> batimentsEnAttente = new Dictionary<TypeBatiment, int>();
        public int BatimentsEnAttente(TypeBatiment type) => batimentsEnAttente.TryGetValue(type, out int n) ? n : 0;
        public void RecevoirBatiment(TypeBatiment type) => batimentsEnAttente[type] = BatimentsEnAttente(type) + 1;
        public void RetirerBatiment(TypeBatiment type) => batimentsEnAttente[type] = Mathf.Max(0, BatimentsEnAttente(type) - 1);
        // Rechargés (la sauvegarde) : un par bâtiment, son type ; null : aucun.
        public void RestaurerBatiments(IEnumerable<TypeBatiment> types)
        {
            batimentsEnAttente.Clear();
            if (types != null) foreach (var t in types) RecevoirBatiment(t);
        }
        // (raccourcis des boutiques qui livrent : MenuBoutiqueTutoriel, EleveurChevaux)
        public int GrangesEnAttente => BatimentsEnAttente(TypeBatiment.Grange);
        public int EcuriesEnAttente => BatimentsEnAttente(TypeBatiment.Ecurie);
        public int CarrieresEnAttente => BatimentsEnAttente(TypeBatiment.Carriere);
        public void RecevoirGrange() => RecevoirBatiment(TypeBatiment.Grange);
        public void RecevoirEcurie() => RecevoirBatiment(TypeBatiment.Ecurie);
        public void RecevoirCarriere() => RecevoirBatiment(TypeBatiment.Carriere);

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

        // Les CHEVAUX achetés chez l'éleveur, pas encore mis dans une écurie (2026-12-02, Benjamin : « on peut acheter un cheval, il est en
        // attente dans le PC ; une fois qu'on a l'écurie, on le place dans l'écurie qu'on choisit ») : le PC le crée dans un box libre de
        // l'écurie choisie.
        [System.Serializable]
        public struct ChevalEnStock
        {
            public int race;   // (RaceCheval)
            public string nom;
        }
        readonly List<ChevalEnStock> chevauxEnAttente = new List<ChevalEnStock>();
        public IReadOnlyList<ChevalEnStock> ChevauxEnAttente => chevauxEnAttente;
        public void RecevoirCheval(RaceCheval race, string nomCheval) => chevauxEnAttente.Add(new ChevalEnStock { race = (int)race, nom = nomCheval });
        public void RetirerCheval(int index) { if (index >= 0 && index < chevauxEnAttente.Count) chevauxEnAttente.RemoveAt(index); }
        public void RestaurerChevaux(IEnumerable<ChevalEnStock> chevaux)
        {
            chevauxEnAttente.Clear();
            if (chevaux != null) chevauxEnAttente.AddRange(chevaux);
        }

        // Le FOIN acheté chez Reed, pas encore mis dans une grange (2026-12-07, Benjamin : « quand on achète du foin, il va dans le PC du
        // terrain ; après on a juste à le mettre ») : une ligne par nourriture (les achats s'additionnent) ; depuis le PC, un clic sur une
        // grange l'y verse (ce qui ne rentre pas reste au stock). Il ne vieillit pas tant qu'il attend.
        [System.Serializable]
        public struct FoinEnStock
        {
            public string nourriture;   // (le nom de l'asset Nourriture : FoinMoyen…)
            public float quantite;
            public Nourriture Nourriture => NourritureNommee(nourriture);
            public string Nom
            {
                get
                {
                    var n = Nourriture;
                    return $"Stock de {(n ? n.Nom : nourriture)}";
                }
            }
        }
        readonly List<FoinEnStock> foinEnAttente = new List<FoinEnStock>();
        public IReadOnlyList<FoinEnStock> FoinEnAttente => foinEnAttente;
        public void RecevoirFoin(Nourriture nourriture, float quantite)
        {
            if (nourriture) AjouterFoin(nourriture.name, quantite);
        }
        void AjouterFoin(string nomAsset, float quantite)
        {
            if (string.IsNullOrEmpty(nomAsset) || quantite <= 0f) return;
            for (int i = 0; i < foinEnAttente.Count; i++)
                if (foinEnAttente[i].nourriture == nomAsset)
                {
                    var s = foinEnAttente[i];
                    s.quantite += quantite;
                    foinEnAttente[i] = s;
                    return;
                }
            foinEnAttente.Add(new FoinEnStock { nourriture = nomAsset, quantite = quantite });
        }
        public void RetirerFoin(int index) { if (index >= 0 && index < foinEnAttente.Count) foinEnAttente.RemoveAt(index); }
        // Une partie seulement est entrée dans la grange : le reste attend toujours.
        public void ReduireFoin(int index, float reste)
        {
            if (index < 0 || index >= foinEnAttente.Count) return;
            if (reste <= 0.5f) { foinEnAttente.RemoveAt(index); return; }
            var s = foinEnAttente[index];
            s.quantite = reste;
            foinEnAttente[index] = s;
        }
        public void RestaurerFoin(IEnumerable<FoinEnStock> stocks)
        {
            foinEnAttente.Clear();
            if (stocks != null) foreach (var s in stocks) AjouterFoin(s.nourriture, s.quantite);
        }
        // ───── LES OBJETS RENDUS AU STOCK (2026-12-08) : ce qu'on avait posé dans un pâturage ou un poulailler vendu au PC (Revente) :
        // abreuvoirs, grand râtelier, mangeoires ; on les reprend dans l'inventaire depuis le stock du PC (« Prendre »). ─────

        // Les OBJETS rendus au stock (ce qu'on avait posé dans un pâturage revendu) : on les reprend dans l'inventaire depuis le PC.
        [System.Serializable]
        public struct ObjetEnStock
        {
            public TypeObjet type;
            public int niveau;
        }
        readonly List<ObjetEnStock> objetsEnAttente = new List<ObjetEnStock>();
        public IReadOnlyList<ObjetEnStock> ObjetsEnAttente => objetsEnAttente;
        public void RecevoirObjet(TypeObjet type, int niveau) => objetsEnAttente.Add(new ObjetEnStock { type = type, niveau = niveau });
        public void RetirerObjet(int index) { if (index >= 0 && index < objetsEnAttente.Count) objetsEnAttente.RemoveAt(index); }
        public void RestaurerObjets(IEnumerable<ObjetEnStock> objets)
        {
            objetsEnAttente.Clear();
            if (objets != null) objetsEnAttente.AddRange(objets);
        }

        static readonly Dictionary<string, Nourriture> nourrituresParNom = new Dictionary<string, Nourriture>();
        static Nourriture NourritureNommee(string nomAsset)
        {
            if (string.IsNullOrEmpty(nomAsset)) return null;
            if (nourrituresParNom.TryGetValue(nomAsset, out var connue) && connue) return connue;
            foreach (var n in Resources.FindObjectsOfTypeAll<Nourriture>())
                if (n && n.name == nomAsset) { nourrituresParNom[nomAsset] = n; return n; }
            return null;
        }

        // Une grange où le PC peut verser le foin du stock : sur une propriété du joueur, ou achetée (posée depuis son PC).
        public static bool GrangeAuJoueur(Grange g) => g && (g.Achetee || SurLesTerresDuJoueur(g.transform.position));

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
        // Tout se range, sauf la maison (c'est là qu'est le PC), un pâturage qui a des bêtes, un rangement plein, un poulailler habité, et un
        // bâtiment acheté qui le refuse (BatimentAchete.RefusRanger : du foin dans la grange, des chevaux dans l'écurie, une séance dans la
        // carrière).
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
            var batiment = element.GetComponent<BatimentAchete>();
            if (batiment) return batiment.RefusRanger();
            return null;
        }

        // Range un élément posé : un terrain, un poulailler ou un bâtiment achetés redeviennent « en attente » ; un élément de départ est caché.
        public void Stocker(Deplacable element)
        {
            if (element.TryGetComponent<PaturageCloture>(out var enclos)) enclos.Rendre(this);   // (son foin au stock, la fourche par terre)
            var poulailler = element.GetComponent<Poulailler>();
            if (poulailler && poulailler.Rang > 0)
            {
                RecevoirPoulailler(poulailler.Rang);
                Destroy(element.gameObject);
                return;
            }
            var batiment = element.GetComponent<BatimentAchete>();
            if (batiment)
            {
                RecevoirBatiment(batiment.Type);
                Destroy(element.gameObject);
                return;
            }
            var paturage = element.GetComponent<Paturage>();
            if (paturage && paturage.Achete)
            {
                RecevoirTerrain(paturage.Niveau, false);
                Destroy(element.gameObject);
                return;
            }
            if (!elementsEnStock.Contains(element)) elementsEnStock.Add(element);
            element.gameObject.SetActive(false);
        }

        // UN SEUL STOCK pour toutes les propriétés du joueur (2026-12-02, Benjamin : « j'ai tout acheté, un autre terrain aussi, et sur
        // celui-là rien ne se trouve dans le stock du PC ») : les achats arrivent au stock de Ton terrain ; le PC qu'on ouvre reprend tout
        // ce qui attend dans les autres propriétés du joueur (PosteDeGestion.Interagir), pour le poser chez lui.
        public void ReprendreStock(ZoneRanch autre)
        {
            if (!autre || autre == this) return;
            terrainsEnAttente.AddRange(autre.terrainsEnAttente);
            autre.terrainsEnAttente.Clear();
            neufs.AddRange(autre.neufs);
            autre.neufs.Clear();
            poulaillersEnAttente.AddRange(autre.poulaillersEnAttente);
            autre.poulaillersEnAttente.Clear();
            foreach (var attente in autre.batimentsEnAttente) batimentsEnAttente[attente.Key] = BatimentsEnAttente(attente.Key) + attente.Value;
            autre.batimentsEnAttente.Clear();
            betesEnAttente.AddRange(autre.betesEnAttente);
            autre.betesEnAttente.Clear();
            chevauxEnAttente.AddRange(autre.chevauxEnAttente);
            autre.chevauxEnAttente.Clear();
            foreach (var s in autre.foinEnAttente) AjouterFoin(s.nourriture, s.quantite);
            autre.foinEnAttente.Clear();
            objetsEnAttente.AddRange(autre.objetsEnAttente);
            autre.objetsEnAttente.Clear();
            foreach (var e in autre.elementsEnStock) if (e && !elementsEnStock.Contains(e)) elementsEnStock.Add(e);
            autre.elementsEnStock.Clear();
        }

        public static void RassemblerStockDans(ZoneRanch ici)
        {
            if (!ici) return;
            foreach (var z in DuJoueurToutes()) if (z && z != ici) ici.ReprendreStock(z);
        }

        // Réinstallé depuis le stock : il réapparaît (le PC le pose ensuite à sa nouvelle place).
        public void Sortir(Deplacable element)
        {
            elementsEnStock.Remove(element);
            element.gameObject.SetActive(true);
        }

        public string Nom => nom;
        public Vector2 Taille => taille;

        // (2026-12-02) Une propriété créée EN JEU (un terrain acheté aux Fox, TerrainAVendre) : le rectangle du terrain (tourné comme ses
        // piquets), tracé jaune du même matériau que les autres zones de la scène.
        public static ZoneRanch Creer(string nomObjet, string nomAffiche, Vector3 centre, Vector2 tailleZone, Quaternion rotation)
        {
            var objet = new GameObject(nomObjet);
            objet.SetActive(false);   // (Awake trace la limite : les champs d'abord)
            objet.transform.SetPositionAndRotation(centre, rotation);
            var objetTrace = new GameObject("Limite");
            objetTrace.transform.SetParent(objet.transform, false);
            var ligne = objetTrace.AddComponent<LineRenderer>();
            Material materiau = null;
            foreach (var z in toutes) if (z && z.trace && z.trace.sharedMaterial) { materiau = z.trace.sharedMaterial; break; }
            if (!materiau)
            {
                materiau = new Material(Shader.Find("Sprites/Default"));
                materiau.color = new Color(1f, 0.85f, 0.1f);
            }
            ligne.sharedMaterial = materiau;
            ligne.useWorldSpace = true;
            ligne.widthMultiplier = 0.5f;
            ligne.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var zone = objet.AddComponent<ZoneRanch>();
            zone.nom = nomAffiche;
            zone.taille = tailleZone;
            zone.trace = ligne;
            objet.SetActive(true);
            return zone;
        }

        void OnEnable() => toutes.Add(this);
        void OnDisable() => toutes.Remove(this);

        void Awake()
        {
            float x = taille.x / 2f, z = taille.y / 2f;
            // (2026-12-02) le trait suit le relief, un point tous les 3 m (sur une pente, un trait droit passait sous le sol)
            var coins = new[]
            {
                transform.TransformPoint(-x, 0f, -z), transform.TransformPoint(x, 0f, -z),
                transform.TransformPoint(x, 0f, z), transform.TransformPoint(-x, 0f, z),
            };
            var points = new List<Vector3>();
            for (int c = 0; c < 4; c++)
            {
                Vector3 a = coins[c], b = coins[(c + 1) % 4];
                int n = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(a, b) / 3f));
                for (int i = 0; i < n; i++)
                {
                    Vector3 p = Vector3.Lerp(a, b, i / (float)n);
                    p.y = TerrainJeu.Sol(p, transform.position.y) + 0.3f;
                    points.Add(p);
                }
            }
            trace.positionCount = points.Count;
            trace.loop = true;
            trace.SetPositions(points.ToArray());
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
