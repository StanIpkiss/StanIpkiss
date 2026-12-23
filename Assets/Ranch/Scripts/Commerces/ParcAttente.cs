using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // LE PETIT PARC D'ATTENTE de l'abattoir (2026-12-23, Benjamin : « dans l'enclos, il faudrait créer un petit espace pour ajouter les bêtes qui vont pas ; et
    // après, elles reviennent dans la remorque » ; avant, elles attendaient dehors et couraient dans les barrières) : contre la clôture du fond, juste après la
    // barrière du quai. Les refusées qui barrent le passage y vont l'une derrière l'autre, les bonnes descendent, puis la dernière entrée ressort la première.
    // LA PLACE : une rangée par file de la remorque (toutes se vident en même temps : « il faut que ça soit plus rapide »), 3 par rangée ; au pire 9 (le camion : 3 files de 4).
    // Hors du rectangle de l'enclos : rien de ce qui y attend n'est compté. Créé au lancement par AbattoirCentral, après le portillon : la scène n'est pas refaite.
    public class ParcAttente : MonoBehaviour
    {
        const int Places = 3, Rangees = 3;
        const float EntreRangees = 1.35f, Profondeur = 0.85f * 2f + EntreRangees * (Rangees - 1), Ecart = 3.1f;   // entre deux bêtes, de centre à centre (m)

        EnclosVente enclos;
        QuaiLivraison quai;
        Transform battant;
        float cote, fond, milieu, angle;   // le côté du quai (±1 en X), la clôture du fond (Z), l'axe de son entrée (X, du côté du quai)

        public bool Ouvert { get; set; }

        public static ParcAttente Creer(EnclosVente e, QuaiLivraison quai)
        {
            if (!e || !quai) return null;
            float demi = e.DemiLargeur, z = e.DemiProfondeur, pas = demi * 2f / Mathf.Max(1, Mathf.RoundToInt(demi));   // (un poteau tous les 2 m environ)
            float c = e.transform.InverseTransformPoint(quai.transform.position).x < 0f ? -1f : 1f;
            float haut = demi - pas, bas = haut - pas, bout = haut - Places * Ecart - 2.6f;   // l'entrée entre deux poteaux ; le bout du parc
            if (bout < -demi + pas) return null;   // (le portillon est à l'autre bout)

            var coupees = new List<(float debut, float fin, float y, GameObject planche, Material bois)>();
            foreach (var r in e.GetComponentsInChildren<Renderer>())
            {
                if (r.name != "Planche") continue;
                Vector3 p = e.transform.InverseTransformPoint(r.transform.position);
                float longueur = Mathf.Max(r.transform.localScale.x, r.transform.localScale.z) / 2f, x = p.x * c;
                if (Mathf.Abs(p.z - z) < 0.15f && x - longueur < bas + 0.1f && x + longueur > haut - 0.1f) coupees.Add((x - longueur, x + longueur, p.y, r.gameObject, r.sharedMaterial));
            }
            if (coupees.Count == 0) return null;

            var o = new GameObject("Parc d'attente");
            o.transform.SetParent(e.transform, false);
            var parc = o.AddComponent<ParcAttente>();
            parc.enclos = e;
            parc.quai = quai;
            parc.cote = c;
            parc.fond = z;
            parc.milieu = (bas + haut) / 2f;
            parc.battant = new GameObject("Battant").transform;
            parc.battant.SetParent(o.transform, false);
            parc.battant.localPosition = new Vector3(c * haut, 0f, z);

            void Bloc(string nom, Transform parent, Vector3 place, Vector3 taille, Material m, bool solide = true)
            {
                var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
                b.name = nom;
                if (!solide) Destroy(b.GetComponent<Collider>());
                b.transform.SetParent(parent, false);
                b.transform.localPosition = place;
                b.transform.localScale = taille;
                b.GetComponent<Renderer>().sharedMaterial = m;
            }
            void EnX(float a, float b, float y, float zz, Material m) { if (b - a > 0.05f) Bloc("Planche", o.transform, new Vector3(c * (a + b) / 2f, y, zz), new Vector3(b - a, 0.12f, 0.06f), m); }
            float loin = z + Profondeur;
            foreach (var (debut, fin, y, planche, m) in coupees)
            {
                planche.SetActive(false);
                EnX(debut, bas, y, z, m);
                EnX(haut, fin, y, z, m);
                Bloc("Planche", parc.battant, new Vector3(-c * pas / 2f, y, 0f), new Vector3(pas - 0.2f, 0.12f, 0.06f), m);
                EnX(bout, haut, y, loin, m);
                foreach (float x in new[] { bout, haut }) Bloc("Planche", o.transform, new Vector3(c * x, y, (z + loin) / 2f), new Vector3(0.06f, 0.12f, Profondeur), m);
            }
            var bois = coupees[0].bois;
            int n = Mathf.Max(1, Mathf.RoundToInt((haut - bout) / pas));
            for (int i = 0; i <= n; i++) Bloc("Poteau", o.transform, new Vector3(c * Mathf.Lerp(bout, haut, i / (float)n), 0.6f, loin), new Vector3(0.14f, 1.2f, 0.14f), bois);
            Bloc("Poteau", o.transform, new Vector3(c * bout, 0.6f, z), new Vector3(0.14f, 1.2f, 0.14f), bois);
            var sol = e.transform.Find("Sol");
            if (sol) Bloc("Sol du parc", o.transform, new Vector3(c * (bout + haut) / 2f, 0.01f, (z + loin) / 2f), new Vector3(haut - bout, 0.02f, Profondeur), sol.GetComponent<Renderer>().sharedMaterial, false);
            return parc;
        }

        Vector3 Monde(float x, float z) => enclos.transform.TransformPoint(new Vector3(cote * x, 0f, z));

        // D'où elle quitte la rampe jusqu'à sa place (0 : juste après l'entrée) dans la rangée de sa file : la barrière, l'entrée du parc, sa place. Le retour : les mêmes points, à l'envers.
        public List<Vector3> Chemin(Vector3 depuis, int rangee, int place, float decale)
        {
            var points = new List<Vector3>();
            rangee = Mathf.Min(rangee, Rangees - 1);
            float axe = fond + 0.85f + EntreRangees * rangee, dans = milieu + 0.45f * (1 - rangee);
            Vector3 fin = Monde(milieu - 2.4f - Ecart * place, axe);
            quai.CheminVers(depuis, fin, points, decale);
            points.RemoveAt(points.Count - 1);
            points.Insert(0, depuis);
            points.Add(Monde(milieu - 0.8f, fond * 0.35f));   // (à côté du battant ouvert de la barrière)
            points.Add(Monde(dans, fond - 1.2f));
            points.Add(Monde(dans, axe));
            points.Add(fin);
            return points;
        }

        // Un point où faire quelques pas dans le parc, loin des autres (et d'où elles vont) ; faux : pas de place, elle reste là.
        public bool PlaceLibre(Bovin bete, out Vector3 point)
        {
            for (int essai = 0; essai < 8; essai++)
            {
                point = Monde(Random.Range(milieu - 2.8f - Ecart * (Places - 1), milieu - 1.4f), fond + Random.Range(1.3f, Profondeur - 1.3f));
                bool libre = (point - bete.transform.position).sqrMagnitude > 1f;
                foreach (var b in Bovin.Toutes)
                {
                    if (!libre) break;
                    if (!b || b == bete || !b.DansLeParc) continue;
                    libre = (b.transform.position - point).sqrMagnitude > 2.2f * 2.2f && (b.PasDansLeParc - point).sqrMagnitude > 2.2f * 2.2f;
                }
                if (libre) return true;
            }
            point = bete.transform.position;
            return false;
        }

        void Update()
        {
            float voulu = Ouvert ? 92f : 0f;
            if (angle == voulu) return;
            angle = Mathf.MoveTowards(angle, voulu, 120f * Time.deltaTime);
            battant.localRotation = Quaternion.Euler(0f, cote * angle, 0f);   // (vers l'intérieur du parc)
        }
    }
}
