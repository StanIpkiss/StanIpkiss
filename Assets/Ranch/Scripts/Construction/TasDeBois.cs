using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // LE TAS DE BOIS (essai du ranch dans la forêt, 2026-12-29) : la réserve de troncs du ranch, celle qui paie les constructions. On la lit d'un coup d'œil : un tronc de
    // plus, un tronc de plus sur le tas. Un tronc traîné tout près y va tout seul.
    public class TasDeBois : MonoBehaviour
    {
        [Tooltip("Le tronc montré sur le tas (sans collision).")]
        [SerializeField] GameObject modele;
        [Tooltip("Troncs dans la rangée du bas (chaque rangée au-dessus en a un de moins).")]
        [SerializeField, Range(3, 12)] int rangeeDuBas = 7;
        [SerializeField, Min(0.05f)] float rayonTronc = 0.24f;
        [Tooltip("La place du tas au sol (m).")]
        [SerializeField] Vector2 taille = new Vector2(3.6f, 4.4f);
        [Tooltip("Durée du roulé d'un tronc jusqu'à sa place (s).")]
        [SerializeField, Min(0.1f)] float dureeArrivee = 0.7f;
        [Tooltip("Hauteur des traverses qui portent la première rangée (m).")]
        [SerializeField, Min(0f)] float hauteurTraverses = 0.1f;
        [Tooltip("Ce qui empêche de traverser le tas : il monte avec lui (éteint quand il est vide).")]
        [SerializeField] BoxCollider corps;

        readonly List<GameObject> visibles = new List<GameObject>();
        int enRoute;
        public int Troncs { get; private set; }

        public bool Proche(Vector3 p)
        {
            var l = transform.InverseTransformPoint(p);
            float dx = Mathf.Max(0f, Mathf.Abs(l.x) - taille.x / 2f), dz = Mathf.Max(0f, Mathf.Abs(l.z) - taille.y / 2f);
            return dx * dx + dz * dz < ForetRanch.Actuelle.Reglages.distanceDuTas * ForetRanch.Actuelle.Reglages.distanceDuTas;
        }

        // Où se met un homme qui amène un tronc : juste devant le tas, du côté d'où il vient.
        public Vector3 DevantPour(Vector3 depuis)
        {
            Vector3 vers = depuis - transform.position;
            vers.y = 0f;
            vers = vers.sqrMagnitude > 0.01f ? vers.normalized : transform.forward;
            var l = transform.InverseTransformDirection(vers);
            // (au bord du rectangle du tas, puis 70 cm)
            float bord = Mathf.Min(taille.x * 0.5f / Mathf.Max(0.001f, Mathf.Abs(l.x)), taille.y * 0.5f / Mathf.Max(0.001f, Mathf.Abs(l.z)));
            return transform.position + vers * (bord + 0.7f);
        }

        public void Recevoir(TroncRanch tronc)
        {
            tronc.Ranger();
            StartCoroutine(Arriver(tronc));
        }

        IEnumerator Arriver(TroncRanch tronc)
        {
            var t = tronc.transform;
            Vector3 depart = t.position;
            Quaternion tourne = t.rotation;
            // le plus court des deux sens
            Quaternion fin = Quaternion.Angle(tourne, transform.rotation) <= 90f ? transform.rotation : transform.rotation * Quaternion.Euler(0f, 180f, 0f);
            int place = Troncs + enRoute++;
            for (float k = 0f; k < 1f; k += Time.deltaTime / dureeArrivee)
            {
                float s = Mathf.SmoothStep(0f, 1f, k);
                t.SetPositionAndRotation(Vector3.Lerp(depart, transform.TransformPoint(Place(place)), s) + Vector3.up * (Mathf.Sin(s * Mathf.PI) * 0.9f), Quaternion.Slerp(tourne, fin, s));
                yield return null;
            }
            enRoute--;
            Ajouter(1);
            if (ForetRanch.Actuelle) ForetRanch.Actuelle.Noter($"un tronc de plus au tas : {Troncs}");
            Destroy(tronc.gameObject);
        }

        public void Ajouter(int nombre)
        {
            Troncs += nombre;
            Montrer();
        }

        public bool Retirer(int nombre)
        {
            if (nombre > Troncs) return false;
            Troncs -= nombre;
            Montrer();
            return true;
        }

        // La place du énième tronc, en pyramide ; au-delà, tout en haut.
        Vector3 Place(int i)
        {
            int rangee = 0, nombre = rangeeDuBas;
            while (i >= nombre && nombre > 1) { i -= nombre; nombre--; rangee++; }
            i = Mathf.Min(i, nombre - 1);
            float ecart = rayonTronc * 2.05f;
            return new Vector3((i - (nombre - 1) * 0.5f) * ecart, hauteurTraverses + rayonTronc + rangee * ecart * 0.87f, Mathf.Sin((rangee * 7 + i) * 2.4f) * 0.12f);
        }

        int Maximum => rangeeDuBas * (rangeeDuBas + 1) / 2;

        void Montrer()
        {
            int n = Mathf.Min(Troncs, Maximum);
            while (visibles.Count < n && modele)
            {
                var o = Instantiate(modele, transform);
                o.transform.localPosition = Place(visibles.Count);
                o.transform.localRotation = Quaternion.Euler(0f, 0f, visibles.Count * 47f % 360f);
                visibles.Add(o);
            }
            for (int i = 0; i < visibles.Count; i++) if (visibles[i].activeSelf != i < n) visibles[i].SetActive(i < n);
            if (!corps) return;
            corps.enabled = n > 0;
            if (n == 0) return;
            float haut = Place(n - 1).y + rayonTronc;
            corps.center = new Vector3(0f, haut * 0.5f, 0f);
            corps.size = new Vector3(rangeeDuBas * rayonTronc * 2.05f, haut, 4f);
        }

#if UNITY_EDITOR
        public void Configurer(GameObject tronc, BoxCollider sonCorps) { modele = tronc; corps = sonCorps; }
#endif
    }
}
