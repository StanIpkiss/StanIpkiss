using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // UN BÂTIMENT EN TRAIN DE MONTER (essai du ranch dans la forêt, 2026-12-29, Benjamin : « le cœur du gameplay, ça va être, je pense, la construction ») : posé au PC et
    // payé en troncs. Les hommes qu'on y envoie tapent autour ; il monte pièce par pièce, du bas vers le haut ; fini, le vrai bâtiment prend sa place.
    // Ses pièces sont des copies de celles du bâtiment (Fantome.Copier) : sans portes à ouvrir ni collisions tant qu'il n'est pas fini.
    public class Chantier : TravailRanch
    {
        // Coups qu'un homme donne au même endroit avant d'en changer.
        const int CoupsParPlace = 7;
        const float HauteurArrivee = 0.7f, DureeArrivee = 0.4f;

        ConstructionRanch construction;
        Deplacable place;
        Transform visuel;
        readonly List<Transform> pieces = new List<Transform>();
        readonly List<Vector3> reposPieces = new List<Vector3>();
        int coups, montrees;
        // les pièces en train d'arriver : leur rang, et depuis combien de temps
        readonly List<(int piece, float age)> arrivent = new List<(int, float)>();

        class Poste { public Vector3 pied, vise; public int coups; }
        readonly Dictionary<Employe, Poste> postes = new Dictionary<Employe, Poste>();

        public ConstructionRanch Construction => construction;
        public override string Nom => construction.nom;
        public override float Avancement => Mathf.Clamp01(coups / (float)construction.coups);
        public override bool Fini => coups >= construction.coups;
        public override string Detail => $"Monté à {Avancement * 100f:0} %";
        public override GenreOutil Outil => GenreOutil.Marteau;
        public override string CeQuIlFait => "construit";
        public override EmpriseOrientee Emprise => place.EmpriseActuelle;
        public override Vector3 PointVisages
        {
            get
            {
                var c = Emprise.centre;
                return new Vector3(c.x, transform.position.y + 3.2f, c.y);
            }
        }

        public static Chantier Creer(ConstructionRanch construction, Vector3 position, Quaternion rotation, Vector2 centre, Vector2 taille)
        {
            var o = new GameObject($"Chantier : {construction.titre}");
            o.SetActive(false);
            o.transform.SetPositionAndRotation(position, rotation);
            var c = o.AddComponent<Chantier>();
            c.construction = construction;
            c.place = o.AddComponent<Deplacable>();
            c.place.Configurer(construction.nom, centre, taille, construction.image, construction.description);
            var copies = new List<MeshRenderer>();
            c.visuel = Fantome.Copier(construction.modele, copies).transform;
            c.visuel.SetParent(o.transform, false);
            c.visuel.localPosition = Vector3.zero;
            c.visuel.localRotation = Quaternion.identity;
            // du bas vers le haut
            copies.Sort((a, b) => Haut(a, c.visuel).CompareTo(Haut(b, c.visuel)));
            foreach (var r in copies)
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                c.pieces.Add(r.transform);
                c.reposPieces.Add(r.transform.localPosition);
                r.gameObject.SetActive(false);
            }
            c.Piqueter(centre, taille);
            o.SetActive(true);
            return c;
        }

        static float Haut(MeshRenderer r, Transform racine)
        {
            var b = r.GetComponent<MeshFilter>().sharedMesh.bounds;
            return racine.InverseTransformPoint(r.transform.TransformPoint(b.center)).y;
        }

        // Quatre piquets aux coins : la place se voit avant la première planche.
        void Piqueter(Vector2 centre, Vector2 taille)
        {
            for (int i = 0; i < 4; i++)
            {
                var p = GameObject.CreatePrimitive(PrimitiveType.Cube);
                p.name = "Piquet";
                Destroy(p.GetComponent<Collider>());
                p.transform.SetParent(transform, false);
                p.transform.localPosition = new Vector3(centre.x + (i < 2 ? -1 : 1) * taille.x * 0.5f, 0.45f, centre.y + (i % 2 == 0 ? -1 : 1) * taille.y * 0.5f);
                p.transform.localScale = new Vector3(0.09f, 0.9f, 0.09f);
                p.GetComponent<Renderer>().sharedMaterial = MateriauxPartages.Lit(new Color(0.72f, 0.55f, 0.34f));
            }
        }

        // ───── Les hommes ─────

        public override bool Place(Employe homme, out Vector3 pied, out Vector3 vise)
        {
            pied = vise = homme.transform.position;
            postes.TryGetValue(homme, out var avant);
            Quitter(homme);
            if (Fini || postes.Count >= construction.hommesMax) return false;
            var r = Emprise;
            var ignores = new[] { homme.transform };
            Poste choisi = null;
            float meilleure = float.MaxValue;
            for (int cote = 0; cote < 4; cote++)
            {
                Vector2 a = r.Coin(cote), b = r.Coin((cote + 1) % 4), dedans = r.centre - (a + b) * 0.5f;
                dedans.Normalize();
                int n = Mathf.Max(1, Mathf.RoundToInt((b - a).magnitude / 1.8f));
                for (int i = 0; i < n; i++)
                {
                    Vector2 bord = Vector2.Lerp(a, b, (i + 0.5f) / n);
                    var ici = new Vector3(bord.x, transform.position.y, bord.y);
                    if (avant != null && (avant.pied - ici).sqrMagnitude < 1f) continue;   // (pas deux fois de suite le même endroit)
                    bool pris = false;
                    foreach (var autre in postes.Values) pris |= (autre.pied - ici).sqrMagnitude < 1.6f;
                    if (pris) continue;
                    float d = (homme.transform.position - ici).sqrMagnitude;
                    if (d >= meilleure || !Chemin.Libre(ici, 0.3f, ignores)) continue;
                    meilleure = d;
                    choisi = new Poste { pied = ici, vise = ici + new Vector3(dedans.x, 1.1f, dedans.y) };
                }
            }
            if (choisi == null) return false;
            postes[homme] = choisi;
            pied = choisi.pied;
            vise = choisi.vise;
            return true;
        }

        public override bool PlaceFinie(Employe homme) => Fini || !postes.TryGetValue(homme, out var p) || p.coups >= CoupsParPlace;

        public override void Coup(Employe homme)
        {
            if (Fini) return;
            if (postes.TryGetValue(homme, out var p)) p.coups++;
            Avancer(1);
        }

        public override void Quitter(Employe homme) => postes.Remove(homme);

        // ───── Il monte ─────

        public void Avancer(int nombre, bool toutDeSuite = false)
        {
            if (Fini) return;
            coups = Mathf.Min(construction.coups, coups + nombre);
            int voulues = Mathf.RoundToInt(Avancement * pieces.Count);
            for (; montrees < voulues; montrees++)
            {
                pieces[montrees].gameObject.SetActive(true);
                if (!toutDeSuite) arrivent.Add((montrees, 0f));
            }
            Placer();
            if (Fini && ForetRanch.Actuelle) ForetRanch.Actuelle.Terminer(this);
        }

        void Update()
        {
            if (arrivent.Count == 0) return;
            for (int i = arrivent.Count - 1; i >= 0; i--)
            {
                var (piece, age) = arrivent[i];
                age += Time.deltaTime;
                arrivent[i] = (piece, age);
            }
            Placer();
            arrivent.RemoveAll(a => a.age >= DureeArrivee);
        }

        // Une pièce qui arrive descend à sa place.
        void Placer()
        {
            foreach (var (piece, age) in arrivent)
            {
                float reste = 1f - Mathf.Clamp01(age / DureeArrivee);
                pieces[piece].localPosition = reposPieces[piece] + Vector3.up * (HauteurArrivee * reste * reste);
            }
        }
    }
}
