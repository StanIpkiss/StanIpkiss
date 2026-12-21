using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // UNE PILE DE CAISSES DE VIANDE (2026-12-21, Docs/Abattoir.md) : dans la chambre froide de l'abattoir, dans son camion, posées devant chez le
    // commerçant, puis dans sa réserve. Bleues : la viande du joueur (tête de vache) ; rouges : celle des Hill (leur logo).
    // Repère : X le long de la pile, Z la profondeur, posée sur son origine ; on empile du bas vers le haut, on prend par le haut.
    public class PileCaisses : MonoBehaviour
    {
        public static readonly Vector3 Taille = new Vector3(0.5f, 0.28f, 0.36f);

        [Tooltip("Combien de caisses côte à côte, et en profondeur.")]
        [SerializeField, Min(1)] int largeur = 2, profondeur = 1;
        [Tooltip("Le carton de chaque marque (les mêmes que les barquettes de la vitrine).")]
        [SerializeField] Material caisseJoueur, caisseHill;
        [Tooltip("Une colonne par marque (la réserve d'un commerçant) : les bleues d'un côté, les rouges de l'autre.")]
        [SerializeField] bool parMarque;
        const int HautParMarque = 6;   // au-delà, il commence une pile devant

        const float EcartX = 0.56f, EcartZ = 0.42f;
        static readonly Color Bleu = new Color(0.16f, 0.36f, 0.72f), Rouge = new Color(0.5f, 0.12f, 0.1f), Creme = new Color(0.95f, 0.91f, 0.82f);

        readonly List<(GameObject objet, VitrineBoucherie.Origine qui)> caisses = new List<(GameObject, VitrineBoucherie.Origine)>();

        public int Nombre => caisses.Count;
        public int Compter(VitrineBoucherie.Origine qui) { int n = 0; foreach (var c in caisses) if (c.qui == qui) n++; return n; }
        Pose dernierePlace;   // d'où vient la dernière prise (elle va de là jusqu'à ses mains)
        int prisePlace = -1;

        public void Poser(VitrineBoucherie.Origine qui)
        {
            int i = caisses.Count, couche = i / (largeur * profondeur), reste = i % (largeur * profondeur);
            var o = Caisse(transform, qui);
            if (parMarque)
            {
                int n = Compter(qui);
                o.transform.localPosition = new Vector3(qui == VitrineBoucherie.Origine.Hill ? -EcartX / 2f : EcartX / 2f, n % HautParMarque * (Taille.y + 0.01f) + Taille.y / 2f, n / HautParMarque * EcartZ);
            }
            else o.transform.localPosition = new Vector3((reste % largeur - (largeur - 1) / 2f) * EcartX, couche * (Taille.y + 0.01f) + Taille.y / 2f, (reste / largeur - (profondeur - 1) / 2f) * EcartZ);
            caisses.Add((o, qui));
        }

        // La dernière posée ; faux : la pile est vide.
        public bool Prendre(out VitrineBoucherie.Origine qui)
        {
            qui = VitrineBoucherie.Origine.Vide;
            if (caisses.Count == 0) return false;
            qui = caisses[caisses.Count - 1].qui;
            Retirer(caisses.Count - 1);
            return true;
        }

        // La dernière posée de cette marque.
        public bool Prendre(VitrineBoucherie.Origine qui)
        {
            for (int i = caisses.Count - 1; i >= 0; i--)
                if (caisses[i].qui == qui) { Retirer(i); return true; }
            return false;
        }

        void Retirer(int i)
        {
            var o = caisses[i].objet;
            dernierePlace = new Pose(o.transform.position, o.transform.rotation);
            prisePlace = Time.frameCount;
            caisses.RemoveAt(i);
            Destroy(o);
        }

        public void Vider()
        {
            while (Prendre(out _)) { }
        }

        // La même caisse dans les deux mains d'un PNJ (deux : l'une sur l'autre).
        public GameObject Tenir(Transform pnj, VitrineBoucherie.Origine qui, int nombre = 1)
        {
            var tenues = new GameObject("Caisse de viande (portée)");
            for (int i = 0; i < nombre; i++) Caisse(tenues.transform, qui).transform.localPosition = Vector3.up * (i * (Taille.y + 0.01f));
            bool vientDeLa = prisePlace == Time.frameCount;
            if (vientDeLa) tenues.transform.SetPositionAndRotation(dernierePlace.position, dernierePlace.rotation);
            DeuxMainsPnj.Porter(pnj, tenues, Taille, vientDeLa);
            return tenues;
        }

        Material Carton(VitrineBoucherie.Origine qui) => qui == VitrineBoucherie.Origine.Hill ? caisseHill : caisseJoueur;

        GameObject Caisse(Transform parent, VitrineBoucherie.Origine qui)
        {
            bool hill = qui == VitrineBoucherie.Origine.Hill;
            var racine = new GameObject("Caisse de viande");
            racine.transform.SetParent(parent, false);
            Bloc(racine.transform, "Carton", Vector3.zero, Taille, Carton(qui), hill ? Rouge : Bleu);
            Etiqueter(racine.transform, hill);
            return racine;
        }

        // LA CAISSE POSÉE SUR SA TABLE (2026-12-21) : creuse, quatre côtés et deux rabats ; ouverte, vidée, puis pliée. L'origine : son milieu.
        public class Creuse
        {
            public Transform racine;
            public readonly Transform[] rabats = new Transform[2];
            // 0 : fermée ; 1 : les rabats retombent dehors.
            public void Ouvrir(float k)
            {
                rabats[0].localRotation = Quaternion.Euler(215f * k, 0f, 0f);
                rabats[1].localRotation = Quaternion.Euler(-215f * k, 0f, 0f);
            }
            // 1 : à plat (son fond ne bouge pas).
            public void Plier(float k, float fond)
            {
                float e = Mathf.Lerp(1f, 0.06f, k);
                racine.localScale = new Vector3(1f, e, 1f);
                var p = racine.localPosition;
                racine.localPosition = new Vector3(p.x, fond + Taille.y / 2f * e, p.z);
            }
        }

        public Creuse CaisseCreuse(Transform parent, VitrineBoucherie.Origine qui)
        {
            bool hill = qui == VitrineBoucherie.Origine.Hill;
            var c = new Creuse { racine = new GameObject("Caisse de viande (ouverte)").transform };
            c.racine.SetParent(parent, false);
            const float E = 0.012f;
            var carton = Carton(qui);
            var couleur = hill ? Rouge : Bleu;
            Bloc(c.racine, "Fond", new Vector3(0f, -Taille.y / 2f + E / 2f, 0f), new Vector3(Taille.x, E, Taille.z), carton, couleur);
            foreach (float s in new[] { -1f, 1f })
            {
                Bloc(c.racine, "Côté", new Vector3(s * (Taille.x - E) / 2f, 0f, 0f), new Vector3(E, Taille.y, Taille.z), carton, couleur);
                Bloc(c.racine, "Face", new Vector3(0f, 0f, s * (Taille.z - E) / 2f), new Vector3(Taille.x, Taille.y, E), carton, couleur);
                var pivot = new GameObject("Rabat").transform;
                pivot.SetParent(c.racine, false);
                pivot.localPosition = new Vector3(0f, Taille.y / 2f, s * Taille.z / 2f);
                Bloc(pivot, "Carton", new Vector3(0f, 0f, -s * Taille.z / 4f), new Vector3(Taille.x, 0.01f, Taille.z / 2f - 0.004f), carton, couleur);
                c.rabats[s > 0f ? 0 : 1] = pivot;
            }
            Etiqueter(c.racine, hill);
            return c;
        }

        // L'étiquette sur les deux grandes faces : la marque.
        static void Etiqueter(Transform racine, bool hill)
        {
            foreach (float face in new[] { -1f, 1f })
            {
                Bloc(racine, "Étiquette", new Vector3(0f, 0f, face * (Taille.z / 2f)), new Vector3(0.24f, 0.19f, 0.012f), null, Creme);
                var marque = new GameObject("Marque").AddComponent<SpriteRenderer>();
                marque.transform.SetParent(racine, false);
                marque.transform.localPosition = new Vector3(0f, 0f, face * (Taille.z / 2f + 0.009f));
                marque.transform.localRotation = Quaternion.LookRotation(Vector3.back * face);
                marque.sprite = hill ? VitrineBoucherie.LogoHill() : IconesBoucher.Bovin();
                marque.color = hill ? Rouge : Bleu;
                if (marque.sprite) marque.transform.localScale = Vector3.one * (0.15f / Mathf.Max(0.01f, Mathf.Max(marque.sprite.bounds.size.x, marque.sprite.bounds.size.y)));
            }
        }

        static void Bloc(Transform parent, string nom, Vector3 position, Vector3 taille, Material materiau, Color couleur)
        {
            var o = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(o.GetComponent<Collider>());
            o.name = nom;
            o.transform.SetParent(parent, false);
            o.transform.localPosition = position;
            o.transform.localScale = taille;
            var r = o.GetComponent<Renderer>();
            if (materiau) r.sharedMaterial = materiau;
            else r.material.color = couleur;
        }
    }
}
