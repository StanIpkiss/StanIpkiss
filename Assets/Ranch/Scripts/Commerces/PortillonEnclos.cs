using UnityEngine;

namespace Ranch
{
    // LE PORTILLON à l'arrière d'un enclos de vente (2026-12-20, Benjamin : « la navigation, il faut qu'elle soit plus intelligente, là il fait un
    // grand détour ») : entre les deux derniers poteaux, du côté de la boutique ; le commerçant y fait sortir les bêtes vendues, droit vers son
    // arrière-boutique. Créé au lancement par ArriereBoutique : les planches de ce côté sont remplacées, la scène n'est pas refaite.
    public class PortillonEnclos : MonoBehaviour, IOuvrablePnj
    {
        Transform battant;
        Transform enclos;
        float bord, large, arriere, angle;   // le côté (±1 en X), la largeur, l'arrière de l'enclos (Z), l'angle du battant
        bool voulu;

        // « vers » : ce qu'il dessert (le côté le plus proche). null : pas de clôture à ouvrir à l'arrière.
        public static PortillonEnclos Creer(EnclosVente e, Vector3 vers)
        {
            float demi = e.DemiLargeur, z = e.DemiProfondeur;
            int vues = 0;
            float bord = e.transform.InverseTransformPoint(vers).x < 0f ? -1f : 1f;
            float large = demi * 2f / Mathf.Max(1, Mathf.RoundToInt(demi));   // (un poteau tous les 2 m environ)
            if (large > demi) return null;
            var p = new GameObject("Portillon arrière").transform;
            p.SetParent(e.transform, false);
            var pivot = new GameObject("Battant").transform;
            pivot.SetParent(p, false);
            pivot.localPosition = new Vector3(bord * (demi - large), 0f, z);
            foreach (var r in e.GetComponentsInChildren<Renderer>())
            {
                if (r.name != "Planche" || r.transform.IsChildOf(p)) continue;
                Vector3 c = e.transform.InverseTransformPoint(r.transform.position);
                if (Mathf.Abs(c.z - z) > 0.15f || Mathf.Abs(c.x) > 0.5f) continue;   // (celles de l'arrière, d'un seul morceau)
                vues++;
                Planche(p, new Vector3(-bord * large / 2f, c.y, z), demi * 2f - large, r.sharedMaterial);
                Planche(pivot, new Vector3(bord * large / 2f, c.y, 0f), large - 0.2f, r.sharedMaterial);
                r.gameObject.SetActive(false);
            }
            if (vues == 0) { Destroy(p.gameObject); return null; }
            var portillon = p.gameObject.AddComponent<PortillonEnclos>();
            portillon.battant = pivot;
            portillon.enclos = e.transform;
            portillon.bord = bord;
            portillon.large = large;
            portillon.arriere = z;
            portillon.Milieu = bord * (demi - large / 2f);
            return portillon;
        }

        static void Planche(Transform parent, Vector3 place, float longueur, Material bois)
        {
            var o = GameObject.CreatePrimitive(PrimitiveType.Cube);
            o.name = "Planche";
            o.transform.SetParent(parent, false);
            o.transform.localPosition = place;
            o.transform.localScale = new Vector3(longueur, 0.12f, 0.06f);
            o.GetComponent<Renderer>().sharedMaterial = bois;
        }

        float Milieu { get; set; }
        // Dans l'axe du portillon, à « z » m de lui : positif dehors, négatif dans l'enclos.
        public Vector3 Devant(float z) => enclos.TransformPoint(new Vector3(Milieu, 0f, arriere + z));

        public Vector3 Position => Devant(0f) + Vector3.up;
        public bool Ouvert => voulu;
        public void OuvrirPar(Vector3 depuis) => voulu = true;
        public void Fermer() => voulu = false;
        public bool Bouge => angle != (voulu ? 95f : 0f);
        public Vector3 PointDeMain(Vector3 depuis) => battant.TransformPoint(new Vector3(bord * (large - 0.35f), 1f, 0.05f));

        void Update()
        {
            if (!Bouge) return;
            angle = Mathf.MoveTowards(angle, voulu ? 95f : 0f, 110f * Time.deltaTime);
            battant.localRotation = Quaternion.Euler(0f, bord * angle, 0f);   // (vers l'intérieur : il pousse)
        }
    }
}
