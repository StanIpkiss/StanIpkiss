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

        [Header("Couvaison")]
        [Tooltip("Le prefab de la poule (Prefabs/Animaux/Poule) : un œuf qui éclot en fait un poussin de ce modèle.")]
        [SerializeField] Poule modelePoule;
        [Tooltip("Minutes (de jeu) pour qu'un œuf laissé à couver éclose.")]
        [SerializeField, Min(0.1f)] float minutesEclosion = 2f;

        [Header("Test")]
        [Tooltip("Œufs déjà dans les nids au lancement (répartis nid par nid, au plus ce que les nids peuvent garder).")]
        [SerializeField, Min(0)] int oeufsAuDepart;

        // 0 : poulailler de départ ; 1, 2 ou 3 : acheté à l'agence (petit, moyen, grand) : il peut retourner au stock.
        [SerializeField, HideInInspector] int rang;
        public int Rang => rang;
        public void MarquerAchete(int rangAchete) => rang = rangAchete;

        static readonly List<Poulailler> tous = new List<Poulailler>();

        // Par nid : l'œuf qu'on y laisse couver (null : aucun) et le temps qu'il lui reste avant d'éclore (minutes).
        GameObject[] couves;
        float[] minutesAvantEclosion;

        // Par nid : ses places (un œuf ou rien), et la poule qui y va pour pondre.
        GameObject[][] oeufs;
        Poule[] reservations;

        // Ses mangeoires et ses abreuvoirs (dans l'enclos) : celui d'origine, plus ceux achetés et posés par le joueur.
        readonly List<Mangeoire> mangeoires = new List<Mangeoire>();
        readonly List<Abreuvoir> abreuvoirs = new List<Abreuvoir>();
        // La barrière de l'entrée (null : pas de barrière, l'entrée reste ouverte… mais les poules ne s'en vont pas).
        public Barriere Barriere { get; private set; }
        // (2026-12-04) ouverte par un salarié : fermée pour les poules
        public bool BarriereOuverte => Barriere && Barriere.OuvertePourLesBetes;
        // Juste devant la barrière, dans l'enclos, et juste derrière, dehors : le chemin d'une poule qui s'échappe.
        public Vector3 DevantLaBarriere => Barriere ? Barriere.Milieu - Barriere.VersLExterieur(transform.position) * 0.6f : transform.position;
        public Vector3 DerriereLaBarriere => Barriere ? Barriere.Milieu + Barriere.VersLExterieur(transform.position) * 0.9f : transform.position;

        public static IReadOnlyList<Poulailler> Tous => tous;
        public Vector2 Taille => taille;
        public IReadOnlyList<Abreuvoir> Abreuvoirs => abreuvoirs;
        public IReadOnlyList<Mangeoire> Mangeoires => mangeoires;
        // Son coffre (où le ramasseur prend et range ses paniers ; null : aucun).
        public Coffre Coffre => GetComponentInChildren<Coffre>();

        // Une mangeoire de plus (achetée au magasin de matériel), vide, posée par le joueur dans l'enclos.
        public Mangeoire AjouterMangeoire(Mangeoire modele, Vector3 position, Quaternion rotation)
        {
            var nouvelle = Instantiate(modele, position, rotation, transform);
            nouvelle.name = modele.name;
            mangeoires.Add(nouvelle);
            return nouvelle;
        }

        // Pareil pour un abreuvoir (vide).
        public Abreuvoir AjouterAbreuvoir(Abreuvoir modele, Vector3 position, Quaternion rotation)
        {
            var nouveau = Instantiate(modele, position, rotation, transform);
            nouveau.name = modele.name;
            nouveau.Restaurer(0f);
            abreuvoirs.Add(nouveau);
            return nouveau;
        }

        // La mangeoire la plus proche de cette position qui a des graines acceptées (null : aucune).
        public Mangeoire MangeoireUtile(Vector3 position, System.Func<Nourriture, bool> accepte)
        {
            Mangeoire choisie = null;
            float meilleur = float.MaxValue;
            foreach (var m in mangeoires)
            {
                if (!m || !m.AGraines || !accepte(m.Contenu.nourriture)) continue;
                float distance = (m.transform.position - position).sqrMagnitude;
                if (distance < meilleur) { meilleur = distance; choisie = m; }
            }
            return choisie;
        }

        // L'abreuvoir le plus proche qui a de l'eau (null : aucun).
        public Abreuvoir AbreuvoirUtile(Vector3 position)
        {
            Abreuvoir choisi = null;
            float meilleur = float.MaxValue;
            foreach (var a in abreuvoirs)
            {
                if (!a || a.EauABoire <= 0.01f) continue;
                float distance = (a.transform.position - position).sqrMagnitude;
                if (distance < meilleur) { meilleur = distance; choisi = a; }
            }
            return choisi;
        }

        // Les poules qui y vivent.
        readonly List<Poule> poules = new List<Poule>();
        public int MaxPoules => maxPoules > 0 ? maxPoules : nids.Length;
        public int NombreDePoules => poules.Count;
        public IReadOnlyList<Poule> Poules => poules;
        // Les œufs qui couvent comptent : chacun garde la place de son poussin (sinon une poule posée la lui prenait, et il était refusé à l'éclosion).
        public bool Plein => poules.Count + NombreDeCouvaisons >= MaxPoules;

        // Une poule s'y installe (faux s'il est plein : elle reste dehors). Le poussin qui éclot est déjà compté (Eclore lui donne la place de son œuf).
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

        // ───── Couvaison ─────

        // Un œuf couve dans ce nid.
        public bool Couve(int i) => couves[i];
        public int NombreDeCouvaisons
        {
            get
            {
                // (Poulailler désactivé, sans Awake : pas encore de tableau.)
                if (couves == null) return 0;
                int n = 0;
                for (int i = 0; i < couves.Length; i++) if (couves[i]) n++;
                return n;
            }
        }
        // Reste-t-il de la place pour une poule de plus (celles qui y vivent et les œufs en train d'éclore comptent) ?
        public bool PlacePourCouver => poules.Count + NombreDeCouvaisons < MaxPoules;
        public int SecondesAvantEclosion(int i) => Mathf.CeilToInt(minutesAvantEclosion[i] * 60f);

        // Le joueur laisse couver un œuf dans ce nid (vide, sans œuf ni couvaison) : faux si ce n'est pas possible.
        public bool LaisserCouver(int i)
        {
            if (!modeleOeuf || !modelePoule || couves[i] || reservations[i] || OeufsDans(i) > 0 || !PlacePourCouver) return false;
            var oeuf = Instantiate(modeleOeuf, nids[i]);
            oeuf.transform.localPosition = Vector3.zero;
            oeuf.transform.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            couves[i] = oeuf;
            minutesAvantEclosion[i] = minutesEclosion;
            return true;
        }

        void Update()
        {
            float minutes = Temps.MinutesEcoulees;
            for (int i = 0; i < couves.Length; i++)
            {
                if (!couves[i]) continue;
                minutesAvantEclosion[i] -= minutes;
                if (minutesAvantEclosion[i] <= 0f) Eclore(i);
            }
        }

        // L'œuf éclot : un poussin sort du nid et vit dans le poulailler.
        void Eclore(int i)
        {
            Vector3 position = nids[i].position + Vector3.up * 0.05f;
            Destroy(couves[i]);
            couves[i] = null;
            if (!ModelePouleRenseigne()) return;
            var poussin = Instantiate(modelePoule, position, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            poussin.PreparerNaissance();
            // Il prend tout de suite la place que son œuf gardait (avant son Start, où il demande à entrer : Accueillir le trouve déjà là),
            // pour qu'aucune autre poule ne la prenne entre-temps. Seulement si son nid est dans l'enclos (sinon son Start ne le chercherait pas ici).
            if (Contient(position) && !poules.Contains(poussin)) poules.Add(poussin);
        }

        // Le prefab de la poule manque : pas de poussin (un seul avertissement, au lieu d'un Instantiate(null) à chaque œuf).
        bool modelePouleSignale;

        bool ModelePouleRenseigne()
        {
            if (modelePoule) return true;
            if (!modelePouleSignale)
            {
                modelePouleSignale = true;
                Debug.LogWarning($"Ranch : {name} n'a pas de prefab de poule (champ « Modele Poule » vide) : les œufs qui couvent n'éclosent pas.", this);
            }
            return false;
        }

        bool NidPlein(int i) => !System.Array.Exists(oeufs[i], o => !o);
        public bool NidsPleins
        {
            get
            {
                // (2026-11-08 : un poulailler désactivé n'a jamais fait son Awake, donc pas de tableau d'œufs ; ses poules plantaient en le lui demandant)
                if (oeufs == null) return false;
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
            couves = new GameObject[nids.Length];
            minutesAvantEclosion = new float[nids.Length];
            mangeoires.AddRange(GetComponentsInChildren<Mangeoire>());
            abreuvoirs.AddRange(GetComponentsInChildren<Abreuvoir>());
            MangeoiresDOrigine = mangeoires.Count;
            AbreuvoirsDOrigine = abreuvoirs.Count;
            Barriere = GetComponentInChildren<Barriere>();
        }

        // ───── Pour la sauvegarde ─────

        // Les mangeoires et abreuvoirs du prefab (en tête des listes) ; les suivants ont été posés par le joueur.
        public int MangeoiresDOrigine { get; private set; }
        public int AbreuvoirsDOrigine { get; private set; }
        public Poule ModelePoule => modelePoule;
        public GameObject ModeleOeufAuSol => modeleOeufAuSol;
        // Minutes avant l'éclosion de l'œuf qui couve dans ce nid (-1 : aucun).
        public float MinutesAvantEclosion(int i) => couves[i] ? minutesAvantEclosion[i] : -1f;

        // Remet les nids comme sauvés : le nombre d'œufs de chaque nid, et l'œuf qui couve (minutes avant l'éclosion, -1 : aucun).
        public void RestaurerNids(int[] oeufsSauves, float[] eclosions)
        {
            ViderLesNids();
            for (int i = 0; i < nids.Length; i++)
            {
                if (couves[i]) Destroy(couves[i]);
                couves[i] = null;
                int n = oeufsSauves != null && i < oeufsSauves.Length ? oeufsSauves[i] : 0;
                for (int k = 0; k < n && !NidPlein(i); k++) PoserOeuf(i);
                float reste = eclosions != null && i < eclosions.Length ? eclosions[i] : -1f;
                if (reste < 0f || !modeleOeuf || OeufsDans(i) > 0 || !ModelePouleRenseigne()) continue;
                var oeuf = Instantiate(modeleOeuf, nids[i]);
                oeuf.transform.localPosition = Vector3.zero;
                oeuf.transform.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                couves[i] = oeuf;
                minutesAvantEclosion[i] = reste;
            }
        }

        void Start()
        {
            SuivreLeRelief();
            for (int n = 0; n < oeufsAuDepart && !NidsPleins; n++) PoserOeuf(n % nids.Length);
        }

        // ───── Le relief (2026-12-10, Benjamin : les pâturages « prennent pas la forme du terrain », « aussi les poulaillers ») ─────
        // Seulement un poulailler qu'on pose (Deplacable) : le grillage (poteaux, fils, murs invisibles) suit le sol ; la cabane se pose à
        // la hauteur du sol sous son milieu, ses murs descendent jusqu'au sol le plus bas (ils s'enfoncent du côté haut), ses nids sont
        // posés au sol ; la mangeoire, l'abreuvoir, la pancarte au sol ; la barrière à la hauteur moyenne de ses deux bouts. Voir SuiviRelief.
        SuiviRelief relief;

        public void SuivreLeRelief()
        {
            if (!Application.isPlaying || !GetComponent<Deplacable>()) return;
            relief ??= new SuiviRelief(transform);
            relief.Remettre();
            float base_ = transform.position.y;
            var enfants = new List<Transform>();
            foreach (Transform enfant in transform) enfants.Add(enfant);
            Transform cabane = enfants.Find(e => e.name == "Cabane");
            float montee = 0f;
            if (cabane)
            {
                // le milieu de la cabane : entre ses deux murs de côté (sinon son mur du fond)
                var murs = new List<Transform>();
                foreach (Transform morceau in cabane) if (morceau.name == "MurCote" || morceau.name == "MurFond") murs.Add(morceau);
                var cotes = murs.FindAll(m => m.name == "MurCote");
                Vector3 milieu = cotes.Count == 2 ? (cotes[0].position + cotes[1].position) / 2f : murs.Count > 0 ? murs[0].position : cabane.position;
                montee = relief.Sol(milieu) - base_;
                relief.Monter(cabane, montee);
                foreach (var mur in murs) relief.PiedAuSol(mur, 0.1f);
                float baseCabane = base_ + montee;
                foreach (Transform morceau in cabane)
                    if (morceau.name == "Paille" || morceau.name == "Nid") relief.AuSol(morceau, baseCabane);
            }
            foreach (var enfant in enfants)
            {
                if (enfant == cabane) continue;
                if (enfant.name == "Grillage")
                {
                    var morceaux = new List<Transform>();
                    foreach (Transform morceau in enfant) morceaux.Add(morceau);
                    foreach (var morceau in morceaux)
                    {
                        if (morceau.name == "Poteau") relief.Poteau(morceau, 0.15f);
                        else if (morceau.name == "Fil") relief.Lisse(morceau, Mathf.Max(1, Mathf.CeilToInt(morceau.localScale.z / 1.5f)));
                        else if (morceau.TryGetComponent<BoxCollider>(out var mur) && !morceau.GetComponent<Renderer>()) relief.Mur(mur, 0.75f);
                    }
                    continue;
                }
                if (enfant.name == "EmplacementBarriere") relief.BarriereAuSol(enfant, enfant.GetComponentInChildren<Ranch.Barriere>(true));
                // le coffre est accroché au mur de la cabane : il monte avec elle
                else if (enfant.name == "EmplacementCoffre") relief.Monter(enfant, montee);
                else relief.AuSol(enfant, base_);
            }
            Physics.SyncTransforms();
            relief.Journal("poulailler");
        }

        void OnEnable() => tous.Add(this);
        void OnDisable() => tous.Remove(this);

        // Des œufs de plus dans les nids (répartis nid par nid, tant qu'il y a de la place) : pour le tutoriel.
        public void AjouterOeufs(int nombre)
        {
            for (int n = 0; n < nombre && !NidsPleins; n++)
            {
                int nid = System.Array.FindIndex(oeufs, places => System.Array.Exists(places, o => !o));
                if (nid < 0) return;
                PoserOeuf(nid);
            }
        }

        // Tous les œufs des nids sont retirés (détruits) : rend leur nombre. Pour le tutoriel (passer le ramassage).
        public int ViderLesNids()
        {
            int retires = 0;
            for (int i = 0; i < nids.Length; i++)
                for (int place = 0; place < oeufs[i].Length; place++)
                {
                    if (!oeufs[i][place]) continue;
                    Destroy(oeufs[i][place]);
                    oeufs[i][place] = null;
                    retires++;
                }
            return retires;
        }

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

        // Le poulailler est déplacé (PC) : les poules, les poussins et les œufs au sol qui sont dans l'enclos suivent le mouvement.
        public void SuivreDeplacement(System.Func<Vector3, Vector3> suivre, Quaternion tour)
        {
            foreach (var poule in poules.ToArray()) if (poule) poule.Teleporter(suivre(poule.transform.position), tour * poule.transform.rotation);
        }

        // ───── Coffres contre le grillage (dehors) ─────

        // Deux coffres au plus par partie de grillage (entre deux poteaux), sauf sur le côté de la barrière (on y entre) : ils ne se
        // chevauchent pas. Le coffre se cale sur le côté visé, à la place la plus proche du regard.
        // Le dos du coffre est accroché au grillage (le pivot du modèle est au milieu de son dos) : juste derrière les poteaux.
        const float DistanceAuGrillage = 0.06f;
        readonly List<(GameObject coffre, int cote, Rect rectangle)> coffresContreLeGrillage = new List<(GameObject, int, Rect)>();

        // Les côtés (normale locale vers dehors) hors celui de la barrière.
        List<Vector2> CotesLibres()
        {
            var cotes = new List<Vector2> { Vector2.right, Vector2.left, Vector2.up, Vector2.down };
            if (Barriere)
            {
                Vector3 local = transform.InverseTransformPoint(Barriere.Milieu);
                Vector2 devant = Mathf.Abs(local.x) / Mathf.Max(0.01f, taille.x) > Mathf.Abs(local.z) / Mathf.Max(0.01f, taille.y)
                    ? new Vector2(Mathf.Sign(local.x), 0f) : new Vector2(0f, Mathf.Sign(local.z));
                cotes.Remove(devant);
            }
            return cotes;
        }

        // Où se cale un coffre (« tailleCoffre » : largeur X, profondeur Z) visé en « visee » : le côté le plus proche (à moins de
        // « portee »), la position le long de ce côté (entre les angles), son centre et la direction vers l'extérieur.
        // « refus » dit pourquoi on ne peut pas l'y mettre (null : possible).
        public bool Amarrer(Vector3 visee, Vector2 tailleCoffre, float portee, out Vector3 centre, out Vector3 versDehors, out int cote, out string refus)
        {
            centre = default;
            versDehors = Vector3.forward;
            cote = -1;
            refus = null;
            var cotes = CotesLibres();
            Vector3 local = transform.InverseTransformPoint(visee);
            float meilleure = portee;
            for (int i = 0; i < cotes.Count; i++)
            {
                bool lateral = Mathf.Abs(cotes[i].x) > 0.5f;
                float centreCote = lateral ? cotes[i].x * taille.x * 0.5f : cotes[i].y * taille.y * 0.5f;
                float demi = lateral ? taille.y * 0.5f : taille.x * 0.5f;
                float along = lateral ? local.z : local.x, perp = lateral ? local.x : local.z;
                // Distance à la ligne du grillage (le bout compte : au-delà d'un angle, on tombe sur le côté voisin).
                float horsBout = Mathf.Max(0f, Mathf.Abs(along) - demi);
                float d = Mathf.Sqrt(horsBout * horsBout + (perp - centreCote) * (perp - centreCote));
                if (d < meilleure) { meilleure = d; cote = i; }
            }
            if (cote < 0) return false;

            Vector2 n = cotes[cote];
            bool lat = Mathf.Abs(n.x) > 0.5f;
            float longueur = lat ? taille.y : taille.x;
            float largeur = tailleCoffre.x, profondeur = tailleCoffre.y;
            // Le grillage est fait de parties entre deux poteaux (tous les 1,5 m environ, comme à la construction) : chacune accueille
            // deux coffres, au quart et aux trois quarts de sa longueur (jamais à cheval sur un poteau). Le coffre se cale sur la
            // place la plus proche du regard.
            int parties = Mathf.Max(1, Mathf.CeilToInt(longueur / 1.5f));
            float partie = longueur / parties, regard = lat ? local.z : local.x, position = 0f, ecartMin = float.MaxValue;
            for (int k = 0; k < parties; k++)
                foreach (float fraction in new[] { 0.25f, 0.75f })
                {
                    float place = -longueur * 0.5f + (k + fraction) * partie;
                    if (Mathf.Abs(place - regard) < ecartMin) { ecartMin = Mathf.Abs(place - regard); position = place; }
                }
            Vector3 dehorsLocal = new Vector3(n.x, 0f, n.y);
            Vector3 alongLocal = lat ? Vector3.forward : Vector3.right;
            Vector3 centreLocal = new Vector3(n.x * taille.x * 0.5f, 0f, n.y * taille.y * 0.5f)
                                  + dehorsLocal * (DistanceAuGrillage + profondeur * 0.5f) + alongLocal * position;
            centre = transform.TransformPoint(centreLocal);
            versDehors = transform.TransformDirection(dehorsLocal);

            // Le rectangle du coffre au sol (tourné de 90° si le côté est latéral).
            float yaw = Quaternion.LookRotation(versDehors).eulerAngles.y;
            var rect = Deplacable.Rectangle(centre, yaw, Vector2.zero, tailleCoffre);
            foreach (var (coffre, coteDuCoffre, rectangleDuCoffre) in coffresContreLeGrillage)
            {
                if (!coffre) continue;
                var marge = new Rect(rect.x + 0.03f, rect.y + 0.03f, rect.width - 0.06f, rect.height - 0.06f);
                if (rectangleDuCoffre.Overlaps(marge)) refus = "la place est prise par un autre coffre : déplace-toi le long du grillage";
            }
            return true;
        }

        // Le coffre posé : retenu pour ce côté (il compte, et on ne pose rien dessus).
        public void RetenirCoffre(GameObject coffre, int cote, Vector3 centre, Vector3 versDehors, Vector2 tailleCoffre)
        {
            float yaw = Quaternion.LookRotation(versDehors).eulerAngles.y;
            coffresContreLeGrillage.Add((coffre, cote, Deplacable.Rectangle(centre, yaw, Vector2.zero, tailleCoffre)));
        }

        public void OublierCoffre(GameObject coffre) => coffresContreLeGrillage.RemoveAll(c => c.coffre == coffre || !c.coffre);

        // Le poulailler contre le grillage duquel ce coffre se caleraient (le plus proche), ou null.
        public static Poulailler Amarre(Vector3 visee, Vector2 tailleCoffre, float portee, out Vector3 centre, out Vector3 versDehors, out int cote, out string refus)
        {
            centre = default;
            versDehors = Vector3.forward;
            cote = -1;
            refus = null;
            Poulailler meilleur = null;
            float distance = portee;
            foreach (var p in tous)
            {
                if (!p.Amarrer(visee, tailleCoffre, portee, out var c, out var v, out int k, out var r)) continue;
                float d = (c - visee).magnitude;
                if (d < distance) { distance = d; meilleur = p; centre = c; versDehors = v; cote = k; refus = r; }
            }
            return meilleur;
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
                if (NidPlein(i) || reservations[i] || couves[i]) continue;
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
            // (2026-12-10) sur le sol sous lui : le poulailler suit le relief (SuiviRelief)
            position.y = TerrainJeu.Sol(position, transform.position.y);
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
