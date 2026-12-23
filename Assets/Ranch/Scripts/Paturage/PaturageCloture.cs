using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Ranch
{
    // UN PÂTURAGE À LA CLÔTURE (2026-12-22 ; validé en essai et passé dans le vrai jeu : ReglagesRanch.modelesTerrain ; Docs/Paturage.md « À la clôture ») : son râtelier et son abreuvoir sont pris dans la clôture du
    // devant (−Z), remplis du dehors ; le SUPPORT de la grosse botte est devant, avec (2026-12-22, Benjamin : « c'est chiant d'acheter que des trucs séparés… il faut que ça
    // fasse partie du pâturage, comme le râtelier et l'abreuvoir »). Acheté, il arrive avec une botte neuve et la fourche sur ses chevilles.
    // Au PC, il se colle à ses voisins (PoseCloture) et garde un passage libre devant lui.
    // CLÔTURE COMMUNE (Benjamin : « clôture commune ») : entre deux pâturages collés, une seule clôture. Le côté le plus court s'efface là où ils se
    // touchent ; le voisin déplacé, rangé ou vendu, elle revient. Refait en jeu, d'après les places : rien à sauver.
    [RequireComponent(typeof(Paturage))]
    public class PaturageCloture : MonoBehaviour
    {
        [HideInInspector] public int version;
        [Tooltip("Mètres gardés libres devant la clôture (la fourche, le seau, son support à foin) : au PC, rien ne s'y pose.")]
        [SerializeField, Min(0f)] float passage = 3f;

        static readonly List<PaturageCloture> tous = new List<PaturageCloture>();
        public static IReadOnlyList<PaturageCloture> Tous => tous;

        Paturage paturage;
        public Paturage Paturage => paturage ? paturage : paturage = GetComponent<Paturage>();
        public Vector2 Taille => Paturage.Taille;
        public float Profondeur => passage;

        // Le passage devant lui, et sa place entière au sol (avec ce passage), s'il était posé là.
        public EmpriseOrientee PassageA(Vector3 position, float angle) =>
            Deplacable.EmpriseDe(position, angle, new Vector2(0f, -(Taille.y + passage) / 2f), new Vector2(Taille.x, passage));
        public EmpriseOrientee PlaceA(Vector3 position, float angle) =>
            Deplacable.EmpriseDe(position, angle, new Vector2(0f, -passage / 2f), new Vector2(Taille.x, Taille.y + passage));
        public EmpriseOrientee Passage => PassageA(transform.position, transform.eulerAngles.y);

        void OnEnable() { tous.Add(this); Demander(); }
        void OnDisable() { tous.Remove(this); Demander(); }

        // Une partie d'avant le 2026-12-23 : le coffre du 12 × 10 m était à gauche de la barrière ; ce qu'il contenait va dans celui d'aujourd'hui.
        public static Stockage AncienCoffre(Vector3 position)
        {
            foreach (var p in tous)
            {
                if (p.Taille.x >= 16f) continue;
                Vector3 ecart = p.transform.TransformPoint(new Vector3(-3.2f, 0f, -p.Taille.y / 2f - 0.1f)) - position;
                ecart.y = 0f;
                if (ecart.sqrMagnitude > 0.25f) continue;
                var place = p.transform.Find("EmplacementCoffre");
                return place ? place.GetComponentInChildren<Stockage>() : null;
            }
            return null;
        }

        // ───── Son foin ─────

        SupportFoin support;
        public SupportFoin Support => support ? support : support = GetComponentInChildren<SupportFoin>(true);
        AccrocheFourche Chevilles => GetComponentInChildren<AccrocheFourche>(true);

        // Tout juste acheté : la botte neuve du prefab, et une fourche ; reposé depuis le stock du PC : vide (son foin y est retourné).
        public void Garnir(bool neuf)
        {
            if (!Support) return;
            if (neuf) StartCoroutine(DonnerFourche());
            else Support.ArriverVide();
        }

        System.Collections.IEnumerator DonnerFourche()
        {
            yield return null;   // (il a pris le relief : les chevilles sont à leur hauteur)
            var inventaire = FindAnyObjectByType<InventaireJoueur>();
            if (inventaire && Chevilles && !Chevilles.Rangee && inventaire.Nouveau(TypeObjet.Fourche) is Fourche fourche) Chevilles.Remettre(fourche);
        }

        // Déplacé au PC : la fourche rangée le suit, l'herbe ne traverse pas le plancher.
        public Fourche FourcheRangee => Chevilles ? Chevilles.Rangee : null;
        public void Installer(Fourche fourche)
        {
            if (fourche && Chevilles) Chevilles.Remettre(fourche);
            if (Support) HerbeTerrain.DegagerSous(Support.transform);
        }

        // Rangé ou vendu : son foin retourne au stock du PC, la fourche reste, posée par terre.
        public void Rendre(ZoneRanch zone)
        {
            var fourche = FourcheRangee;
            if (fourche)
            {
                Vector3 p = Support.transform.position;
                p.y = TerrainJeu.Sol(p, p.y);
                fourche.PoserA(p, transform.eulerAngles.y);
            }
            if (!zone || !Support || Support.Quantite < 0.5f) return;
            zone.RecevoirFoin(Support.Foin, Support.Quantite);
            Support.ArriverVide();
        }

        void Start() { if (Support) HerbeTerrain.DegagerSous(Support.transform); }

        // ───── La clôture commune ─────

        // Quelque chose a bougé : tout est refait deux images plus tard (les morceaux du relief d'avant ont alors disparu, SuiviRelief).
        static int refaireA = -1;
        public static void Demander() => refaireA = Time.frameCount + 2;
        // Combien de fois les clôtures ont été refaites (pour le journal).
        public static int Refaites { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() { refaireA = -1; Refaites = 0; }

        void LateUpdate()
        {
            if (refaireA < 0 || Time.frameCount < refaireA) return;
            refaireA = -1;
            foreach (var p in tous) p.Couper();
            Physics.SyncTransforms();
            Refaites++;
        }

        readonly List<GameObject> caches = new List<GameObject>(), crees = new List<GameObject>();
        public int MorceauxCaches => caches.Count;

        // Sa clôture entière (l'aperçu quand on le déplace) ; la clôture commune revient ensuite toute seule.
        public void MontrerEntiere() { Defaire(); Demander(); }

        void Defaire()
        {
            foreach (var o in crees) if (o) { o.SetActive(false); Destroy(o); }
            foreach (var o in caches) if (o) o.SetActive(true);
            crees.Clear();
            caches.Clear();
        }

        void Couper()
        {
            Defaire();
            var cloture = transform.Find("Cloture");
            if (!cloture) return;
            for (int cote = 0; cote < 3; cote++)
            {
                var communs = new List<Vector2>();
                foreach (var autre in tous)
                    if (autre != this && Commun(cote, autre, out var bout, out bool jeCede) && jeCede) communs.Add(bout);
                if (communs.Count > 0) Effacer(cloture, cote, communs);
            }
        }

        // Ses côtés qui peuvent être communs, dans son repère (X, Z) : le fond, la gauche, la droite (jamais le devant). « sens » : le long du côté.
        void Cote(int cote, out Vector2 milieu, out Vector2 sens, out float demi)
        {
            Vector2 d = Taille / 2f;
            milieu = cote == 0 ? new Vector2(0f, d.y) : new Vector2(cote == 1 ? -d.x : d.x, 0f);
            sens = cote == 0 ? Vector2.right : Vector2.up;
            demi = cote == 0 ? d.x : d.y;
        }

        const float MemeLigne = 0.15f;

        // Ce côté touche-t-il un côté de l'autre ? « bout » : la partie commune, le long du mien ; « jeCede » : c'est ma clôture qui s'efface.
        bool Commun(int cote, PaturageCloture autre, out Vector2 bout, out bool jeCede)
        {
            bout = default;
            jeCede = false;
            Cote(cote, out var milieu, out var sens, out float demi);
            Vector2 a = Chez(autre, milieu - sens * demi), b = Chez(autre, milieu + sens * demi);
            for (int c = 0; c < 3; c++)
            {
                autre.Cote(c, out var m, out var s, out float d);
                var travers = new Vector2(s.y, s.x);
                if (Mathf.Abs(Vector2.Dot(a - m, travers)) > MemeLigne || Mathf.Abs(Vector2.Dot(b - m, travers)) > MemeLigne) continue;
                float ta = Vector2.Dot(a - m, s), tb = Vector2.Dot(b - m, s);
                float debut = Mathf.Max(Mathf.Min(ta, tb), -d), fin = Mathf.Min(Mathf.Max(ta, tb), d);
                if (fin - debut < 0.3f) continue;
                // (le long du mien : même sens, ou l'inverse)
                float v0 = tb > ta ? debut - ta - demi : ta - debut - demi, v1 = tb > ta ? fin - ta - demi : ta - fin - demi;
                bout = new Vector2(Mathf.Min(v0, v1), Mathf.Max(v0, v1));
                jeCede = Mathf.Abs(demi - d) > 0.05f ? demi < d : tous.IndexOf(this) > tous.IndexOf(autre);
                return true;
            }
            return false;
        }

        Vector2 Chez(PaturageCloture autre, Vector2 local)
        {
            Vector3 l = autre.transform.InverseTransformPoint(transform.TransformPoint(new Vector3(local.x, 0f, local.y)));
            return new Vector2(l.x, l.z);
        }

        // Les poteaux de la partie commune se cachent (pas ceux de ses deux bouts), les lisses s'arrêtent à ses bords.
        void Effacer(Transform cloture, int cote, List<Vector2> communs)
        {
            Cote(cote, out var milieu, out var sens, out _);
            var travers = new Vector2(sens.y, sens.x);
            var pieces = new List<Transform>();
            foreach (Transform t in cloture) if (t.gameObject.activeSelf) pieces.Add(t);
            foreach (var t in pieces)
            {
                Vector3 l = transform.InverseTransformPoint(t.position);
                var p = new Vector2(l.x, l.z) - milieu;
                if (Mathf.Abs(Vector2.Dot(p, travers)) > 0.06f) continue;
                float ou = Vector2.Dot(p, sens);
                if (t.name == "Poteau")
                {
                    foreach (var c in communs)
                        if (ou > c.x + 0.1f && ou < c.y - 0.1f) { Cacher(t); break; }
                    continue;
                }
                if (!t.name.StartsWith("Lisse")) continue;
                Vector3 f = transform.InverseTransformDirection(t.forward);
                float pente = Vector2.Dot(new Vector2(f.x, f.z), sens);
                if (Mathf.Abs(pente) < 0.5f) continue;   // (une lisse du devant ou du fond, au coin)
                float demi = t.localScale.z * Mathf.Abs(pente) / 2f;
                var restes = new List<Vector2> { new Vector2(ou - demi, ou + demi) };
                foreach (var c in communs) Oter(restes, c);
                if (restes.Count == 1 && restes[0].y - restes[0].x > 2f * demi - 0.01f) continue;   // (rien de commun)
                foreach (var r in restes)
                {
                    if (r.y - r.x < 0.12f) continue;
                    var morceau = Instantiate(t.gameObject, cloture).transform;
                    morceau.name = "Lisse (commune)";
                    morceau.position = t.position + t.forward * (((r.x + r.y) / 2f - ou) / pente);
                    var e = t.localScale;
                    e.z = (r.y - r.x) / Mathf.Abs(pente);
                    morceau.localScale = e;
                    crees.Add(morceau.gameObject);
                }
                Cacher(t);
            }
        }

        void Cacher(Transform t)
        {
            t.gameObject.SetActive(false);
            caches.Add(t.gameObject);
        }

        public static void Oter(List<Vector2> restes, Vector2 trou)
        {
            for (int i = restes.Count - 1; i >= 0; i--)
            {
                var r = restes[i];
                if (trou.y <= r.x || trou.x >= r.y) continue;
                restes.RemoveAt(i);
                if (r.x < trou.x) restes.Add(new Vector2(r.x, trou.x));
                if (trou.y < r.y) restes.Add(new Vector2(trou.y, r.y));
            }
        }

        // ───── Pour le journal : qui touche qui, et l'écart entre les clôtures ─────

        public static string Resume()
        {
            var texte = new StringBuilder();
            for (int i = 0; i < tous.Count; i++)
                for (int j = i + 1; j < tous.Count; j++)
                {
                    var a = tous[i];
                    var b = tous[j];
                    bool colles = false;
                    for (int c = 0; c < 3 && !colles; c++)
                        if (a.Commun(c, b, out var bout, out bool cede))
                        {
                            colles = true;
                            texte.Append($"{a.name} + {b.name} : COLLÉS, clôture commune {bout.y - bout.x:0.0} m, {(cede ? a.name : b.name)} a effacé la sienne ; ");
                        }
                    if (!colles && Ecart(a, b) is float e && e < 6f) texte.Append($"{a.name} / {b.name} : {e:0.00} m entre les clôtures ; ");
                }
            foreach (var p in tous) texte.Append($"{p.name} ({p.Taille.x:0} × {p.Taille.y:0}) en ({p.transform.position.x:0.0}, {p.transform.position.z:0.0}), {p.caches.Count} morceaux cachés ; ");
            return texte.Length > 0 ? texte.ToString() : "aucun pâturage à la clôture";
        }

        // Le plus petit écart entre deux pâturages (m) : des coins de l'un au rectangle de l'autre.
        static float Ecart(PaturageCloture a, PaturageCloture b)
        {
            float mieux = float.MaxValue;
            foreach (var (p, q) in new[] { (a, b), (b, a) })
                for (int i = 0; i < 4; i++)
                {
                    var l = p.Chez(q, Vector2.Scale(p.Taille / 2f, new Vector2(i % 2 == 0 ? -1f : 1f, i < 2 ? -1f : 1f)));
                    var hors = new Vector2(Mathf.Max(0f, Mathf.Abs(l.x) - q.Taille.x / 2f), Mathf.Max(0f, Mathf.Abs(l.y) - q.Taille.y / 2f));
                    mieux = Mathf.Min(mieux, hors.magnitude);
                }
            return mieux;
        }

        void OnDrawGizmosSelected()
        {
            // jaune : le passage gardé libre devant la clôture
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = Color.yellow;
            float devant = -Taille.y / 2f;
            Gizmos.DrawWireCube(new Vector3(0f, 0.05f, devant - passage / 2f), new Vector3(Taille.x, 0.1f, passage));
        }
    }
}
