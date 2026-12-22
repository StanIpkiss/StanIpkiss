using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // L'ENCLOS DE VENTE à côté d'un acheteur (2026-11-10, Benjamin : « une zone où le joueur pourra déposer les bêtes qu'il veut vendre,
    // 5 au plus ; s'il ne les a pas mises dans l'enclos, le boucher le lui dit »). Le joueur y mène ses bêtes au licol et les lâche dedans :
    // une bête laissée hors d'un pâturage reste où elle est. Le boucher le plus proche (à moins de PorteeAcheteur m) ne regarde plus que les
    // bêtes de son enclos (Boucher.BetesApportees) : son menu les liste, son dialogue sait s'il y en a (condition « Des bêtes attendent
    // dans l'enclos du boucher »).
    // Zone : un rectangle `taille` (X, Z) centré sur l'objet, tourné avec lui ; au plus `capacite` bêtes comptées (les premières).
    // (2026-12-16, Benjamin : « que le joueur puisse cliquer dans l'enclos et dire à la bête d'aller dedans ») : la bête qui suit le joueur,
    // l'enclos visé (cerne jaune au sol, même de quelques mètres), [E] ouvre la colonne des actions (« Mettre Noiraude dans l'enclos »), [E] : elle y va SEULE, par l'entrée (Bovin.AllerDansEnclos), comme au van.
    // L'entrée : au milieu du côté -Z.
    // Prefab Prefabs/Commerces/EnclosVente (clôture provisoire : Benjamin fera les assets) ; à poser à côté de la boutique.
    public class EnclosVente : MonoBehaviour, IInteractif, IActionsColonne
    {
        [Tooltip("La taille de l'enclos (m) : X en largeur, Y = la profondeur (Z local).")]
        [SerializeField] Vector2 taille = new Vector2(8f, 6f);
        [Tooltip("Le nombre de bêtes que l'acheteur regarde au plus.")]
        [SerializeField, Min(1)] int capacite = 5;

        [Tooltip("D'aussi loin (m), le joueur peut viser l'enclos pour y envoyer la bête qui le suit.")]
        [SerializeField, Min(1f)] float porteeOrdre = 10f;

        public const float PorteeAcheteur = 50f;
        public int Capacite => capacite;

        static readonly List<EnclosVente> tous = new List<EnclosVente>();
        void OnEnable() => tous.Add(this);
        void OnDisable() => tous.Remove(this);

        // L'enclos le plus proche de cet acheteur (null s'il n'y en a pas à portée).
        public static EnclosVente Pres(Vector3 position)
        {
            EnclosVente meilleur = null;
            float plusPres = PorteeAcheteur;
            foreach (var e in tous)
            {
                if (!e) continue;
                float d = Vector3.Distance(e.transform.position, position);
                if (d < plusPres) { plusPres = d; meilleur = e; }
            }
            return meilleur;
        }

        public bool Contient(Vector3 position)
        {
            Vector3 local = transform.InverseTransformPoint(position);
            return Mathf.Abs(local.x) <= taille.x / 2f && Mathf.Abs(local.z) <= taille.y / 2f;
        }

        // De ce point à sa clôture (m ; 0 : dedans).
        public float Distance(Vector3 position)
        {
            Vector3 local = transform.InverseTransformPoint(position);
            return new Vector2(Mathf.Max(0f, Mathf.Abs(local.x) - taille.x / 2f), Mathf.Max(0f, Mathf.Abs(local.z) - taille.y / 2f)).magnitude;
        }

        // L'enclos de vente où se trouve ce point (null : aucun). Une bête lâchée dedans y reste : elle n'en sort pas d'elle-même et ne
        // fuit pas le joueur (Bovin) ; on l'en sort au licol ou au lasso.
        public static EnclosVente Contenant(Vector3 position)
        {
            foreach (var e in tous)
                if (e && e.Contient(position)) return e;
            return null;
        }

        [Tooltip("Une bête qui flâne dans l'enclos reste à cette distance (m) de la clôture.")]
        [SerializeField, Min(0f)] float margeBetes = 1.3f;

        // Un point au hasard dans l'enclos, loin de la clôture (où une bête qui attend flâne).
        public Vector3 PointInterieur()
        {
            float x = Mathf.Max(0f, taille.x / 2f - margeBetes), z = Mathf.Max(0f, taille.y / 2f - margeBetes);
            return transform.TransformPoint(new Vector3(Random.Range(-x, x), 0f, Random.Range(-z, z)));
        }

        // Des bêtes descendent encore de la remorque à quai, ou marchent vers cet enclos.
        QuaiLivraison quai;
        public bool BetesEnRoute
        {
            get
            {
                if (!quai) quai = GetComponentInChildren<QuaiLivraison>();
                if (quai && quai.Remorque && quai.Remorque.EnDescente) return true;
                foreach (var b in Bovin.Toutes) if (b && b.VaDansEnclos == this) return true;
                return false;
            }
        }

        // Où se met l'acheteur pour regarder les bêtes : dehors, devant la clôture, à côté de l'entrée.
        public float DemiLargeur => taille.x / 2f;
        public float DemiProfondeur => taille.y / 2f;   // l'entrée : à -DemiProfondeur (Z local)
        public Vector3 PlaceDevant => transform.TransformPoint(new Vector3(-taille.x / 4f, 0f, -taille.y / 2f - 1f));

        // Les bêtes dans l'enclos (pas celle qu'on tient encore au licol), au plus `capacite`, les plus proches du centre d'abord.
        public List<Bovin> Betes(Mains mains = null)
        {
            var liste = new List<Bovin>();
            foreach (var b in Bovin.Toutes)
                if (b && b.isActiveAndEnabled && Contient(b.transform.position) && (!mains || !mains.BetesMenees.Contains(b))) liste.Add(b);
            liste.Sort((a, b) => Vector3.SqrMagnitude(a.transform.position - transform.position).CompareTo(Vector3.SqrMagnitude(b.transform.position - transform.position)));
            if (liste.Count > capacite) liste.RemoveRange(capacite, liste.Count - capacite);
            return liste;
        }

        // ───── Y envoyer la bête qui suit le joueur ─────

        // Les bêtes dedans ou qui y vont (pas celle-ci).
        int Occupants(Bovin sauf)
        {
            int n = 0;
            foreach (var b in Bovin.Toutes)
                if (b && b != sauf && (b.VaDansEnclos == this || (!b.AvecLeJoueur && Contient(b.transform.position)))) n++;
            return n;
        }

        public bool APlacePour(Bovin bete) => Occupants(bete) < capacite;

        // Une place à elle : de quelques points au hasard, le plus loin des autres bêtes (et de la place où elles vont).
        public Vector3 PlaceLibre(Bovin bete)
        {
            Vector3 choix = PointInterieur();
            float meilleure = -1f;
            for (int essai = 0; essai < 16; essai++)
            {
                Vector3 p = PointInterieur();
                float libre = float.MaxValue;
                foreach (var b in Bovin.Toutes)
                {
                    if (!b || b == bete) continue;
                    bool y = b.VaDansEnclos == this;
                    if (y || Contient(b.transform.position)) libre = Mathf.Min(libre, ((y ? b.PlaceDansEnclos : b.transform.position) - p).sqrMagnitude);
                }
                if (libre > meilleure) { meilleure = libre; choix = p; }
            }
            return choix;
        }

        // Le chemin jusqu'à cette place : autour de la clôture s'il le faut, devant l'entrée, puis dedans. Rend le rang du premier point
        // APRÈS celui de devant l'entrée (à partir de là, la bête passe l'entrée).
        public int CheminVers(Vector3 depuis, Vector3 place, List<Vector3> points)
        {
            points.Clear();
            if (Contient(depuis)) { points.Add(place); return 1; }
            const float Autour = 2f, Devant = 2.4f;
            var l = transform.InverseTransformPoint(depuis);
            float x = taille.x / 2f, z = taille.y / 2f;
            if (l.z > -z - 0.5f)   // à côté ou derrière : par son côté
            {
                float cote = (l.x < 0f ? -1f : 1f) * (x + Autour);
                if (l.z > z && Mathf.Abs(l.x) < x + Autour) points.Add(transform.TransformPoint(new Vector3(cote, 0f, z + Autour)));
                points.Add(transform.TransformPoint(new Vector3(cote, 0f, -z - Devant)));
            }
            points.Add(transform.TransformPoint(new Vector3(0f, 0f, -z - Devant)));
            int entree = points.Count;
            points.Add(transform.TransformPoint(new Vector3(0f, 0f, -z + 1.5f)));
            points.Add(place);
            return entree;
        }

        static readonly RaycastHit[] devant = new RaycastHit[16];

        // L'enclos que ce regard traverse, sans rien devant (un mur, un véhicule) ; null : aucun.
        public static EnclosVente Vise(Ray regard)
        {
            EnclosVente vise = null;
            float plusPres = float.MaxValue;
            foreach (var e in tous)
            {
                if (!e) continue;
                var local = new Ray(e.transform.InverseTransformPoint(regard.origin), e.transform.InverseTransformDirection(regard.direction));
                var volume = new Bounds(new Vector3(0f, 1f, 0f), new Vector3(e.taille.x, 2f, e.taille.y));
                if (!volume.IntersectRay(local, out float d)) continue;
                d = Mathf.Max(0f, d);
                if (d > e.porteeOrdre || d >= plusPres) continue;
                int n = Physics.RaycastNonAlloc(regard, devant, d, ~0, QueryTriggerInteraction.Ignore);
                bool cache = false;
                for (int i = 0; i < n && !cache; i++)
                {
                    var c = devant[i].collider;
                    cache = !(c is CharacterController) && !c.transform.IsChildOf(e.transform) && !c.GetComponentInParent<Animal>();
                }
                if (cache) continue;
                plusPres = d;
                vise = e;
            }
            return vise;
        }

        public string Decrire(Mains mains, out bool peutAgir)
        {
            var bete = mains ? mains.BeteMenee : null;
            peutAgir = bete && Occupants(bete) < capacite;
            if (!bete) return null;
            if (peutAgir) Cerner();
            if (peutAgir && Choix(mains) != null) { peutAgir = false; return null; }   // (une ligne par commerçant : ActionsColonne)
            if (!peutAgir) return "L'enclos est plein";
            int n = Mathf.Min(mains.BetesMenees.Count, capacite - Occupants(null));
            return n > 1 ? $"Mettre {n} bêtes dans l'enclos" : $"Mettre {bete.NomEtPoids} dans l'enclos";
        }

        public void Interagir(Mains mains)
        {
            var bete = mains ? mains.BeteMenee : null;
            if (!bete) return;
            Envoyer(mains.BetesMenees.ToArray(), null);
        }

        // Au grand abattoir (2026-12-22) : n'entrent que celles qu'un commerçant prend ; les autres restent avec le joueur, et l'employé le dit.
        void Envoyer(Bovin[] betes, NegociationCommercant pour)
        {
            var abattoir = AbattoirCentral.De(this);
            foreach (var b in betes)
            {
                if (!b || !b.AvecLeJoueur || Occupants(b) >= capacite) continue;
                if (abattoir)
                {
                    var refus = abattoir.Attribuer(b, pour);
                    if (refus != NegociationCommercant.Refus.Aucun) { abattoir.Refuser(b, refus); continue; }
                }
                b.AllerDansEnclos(this);
            }
        }

        // Plusieurs commerçants attendent des bêtes ici : le joueur choisit pour qui (null : rien à choisir).
        List<NegociationCommercant> Choix(Mains mains)
        {
            var abattoir = mains && mains.BeteMenee ? AbattoirCentral.De(this) : null;
            var attendent = abattoir ? abattoir.QuiAttendent() : null;
            return attendent != null && attendent.Count > 1 ? attendent : null;
        }

        // La colonne des actions à côté de [E], comme sur la bête (Benjamin : « une roue, pour comprendre qu'on veut mettre la bête qui nous
        // suit dans l'enclos ») : même avec une seule action ; plein, elle est grisée.
        public bool ColonneMemeSeule => true;
        static readonly List<ActionColonne> riendeplus = new List<ActionColonne>();
        // (2026-12-17) plusieurs le suivent : toutes d'abord, ou seulement l'une d'elles.
        public List<ActionColonne> ActionsColonne(Mains mains)
        {
            var liste = new List<ActionColonne>();
            var choix = Choix(mains);
            if (choix != null)
            {
                foreach (var c in choix)
                    liste.Add(new ActionColonne { nom = string.Format("Mettre dans l'enclos pour {0}", c.Appele), possible = Occupants(null) < capacite, agir = () => Envoyer(mains.BetesMenees.ToArray(), c) });
                return liste;
            }
            if (!mains || mains.BetesMenees.Count < 2) return riendeplus;
            foreach (var b in mains.BetesMenees.ToArray())
                liste.Add(new ActionColonne
                {
                    nom = $"Mettre {b.NomEtPoids} dans l'enclos", possible = Occupants(b) < capacite,
                    agir = () => Envoyer(new[] { b }, null),
                });
            return liste;
        }

        // Le cerne jaune au sol tant qu'on le vise (comme la place du van).
        LineRenderer cerne;
        int imageCerne = -10;

        void Cerner()
        {
            imageCerne = Time.frameCount;
            if (!cerne)
            {
                var o = new GameObject("CerneEnclos");
                o.transform.SetParent(transform, false);
                cerne = o.AddComponent<LineRenderer>();
                cerne.sharedMaterial = MateriauxPartages.Trait();
                cerne.startColor = cerne.endColor = new Color(1f, 0.85f, 0.1f);
                cerne.useWorldSpace = false;
                cerne.loop = true;
                cerne.widthMultiplier = 0.1f;
                cerne.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                cerne.positionCount = 4;
                float x = taille.x / 2f - 0.25f, z = taille.y / 2f - 0.25f;
                cerne.SetPositions(new[] { new Vector3(-x, 0.08f, -z), new Vector3(x, 0.08f, -z), new Vector3(x, 0.08f, z), new Vector3(-x, 0.08f, z) });
            }
            cerne.enabled = true;
        }

        void LateUpdate()
        {
            if (cerne && cerne.enabled && imageCerne < Time.frameCount - 1) cerne.enabled = false;
        }

        void OnDrawGizmos()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(0.9f, 0.6f, 0.2f, 0.8f);
            Gizmos.DrawWireCube(new Vector3(0f, 0.5f, 0f), new Vector3(taille.x, 1f, taille.y));
        }
    }
}
