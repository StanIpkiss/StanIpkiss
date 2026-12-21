using System.Collections;
using UnityEngine;

namespace Ranch
{
    // LE TRANSPALETTE (2026-12-21, Benjamin : « quand il a beaucoup trop de caisses, un transpalette pour prendre plusieurs caisses et les donner aux
    // commerçants », puis « que chaque commerçant ait son transpalette » ; Docs/Abattoir.md) : deux fourches qui lèvent une Palette, poussées par celui
    // qui tient la poignée. Repère : l'origine au sol sous la poignée, les fourches vers +Z ; celui qui pousse est derrière. Sans collider.
    [DefaultExecutionOrder(800)]   // (après la marche, avant les bras : DeuxMainsPnj)
    public class Transpalette : MonoBehaviour
    {
        public const float Recul = 0.5f;   // de celui qui pousse à la poignée (m)

        // Du milieu de la palette à la poignée, et à celui qui pousse (m).
        public const float Milieu = 0.95f, Bras = Milieu + Recul;

        [Tooltip("Les fourches : elles montent avec la palette.")]
        [SerializeField] Transform fourches;
        [SerializeField] Transform poigneeGauche, poigneeDroite;
        [Tooltip("L'allure de celui qui pousse (m/s).")]
        [SerializeField, Min(0.3f)] float allure = 1.6f;

        public Palette Palette { get; private set; }
        public Vector3 Derriere => transform.position - transform.forward * Recul;   // où se met celui qui pousse
        // À côté des caisses, du côté de « depuis » ; « long » : 0 la poignée, 0,9 le milieu de la palette.
        public Vector3 ACote(Vector3 depuis, float long_) =>
            transform.TransformPoint(new Vector3(transform.InverseTransformPoint(depuis).x < 0f ? -1.05f : 1.05f, 0f, long_));

        const float Levee = 0.05f;

        // La palette est déjà dessus (préparée dans la chambre froide).
        public void Equiper(Palette p)
        {
            Palette = p;
            p.Solide = false;
            p.transform.SetParent(transform, false);
            p.transform.localPosition = new Vector3(0f, Levee, Milieu);
            p.transform.localRotation = Quaternion.identity;
            Fourches(1f);
        }

        void Fourches(float leve) { if (fourches) fourches.localPosition = Vector3.up * (Levee * leve); }

        // Les fourches sont dessous (d'un côté ou de l'autre) : il la lève.
        public IEnumerator Lever(Palette p)
        {
            Palette = p;
            p.Solide = false;
            var t = p.transform;
            t.SetParent(transform, true);
            Vector3 de = t.localPosition, a = new Vector3(0f, Levee, Milieu);
            Quaternion rde = t.localRotation, ra = Quaternion.Euler(0f, Mathf.Abs(Mathf.DeltaAngle(0f, t.localEulerAngles.y)) > 90f ? 180f : 0f, 0f);
            for (float k = 0f; k < 1f;)
            {
                k = Mathf.Min(1f, k + Time.deltaTime / 0.6f);
                t.localPosition = Vector3.Lerp(de, a, k);
                t.localRotation = Quaternion.Slerp(rde, ra, k);
                Fourches(k);
                yield return null;
            }
        }

        // Il la repose au sol, là où elle est ; les fourches restent dessous (il recule pour les sortir).
        public IEnumerator Deposer()
        {
            var p = Palette;
            if (!p) yield break;
            for (float k = 1f; k > 0f;)
            {
                k = Mathf.Max(0f, k - Time.deltaTime / 0.5f);
                p.transform.localPosition = new Vector3(0f, Levee * k, Milieu);
                Fourches(k);
                yield return null;
            }
            p.transform.SetParent(null, true);
            p.Solide = true;
            Palette = null;
        }

        CorpsPnj porteur;
        Animator animator;
        bool precisAvant;

        public void Prendre(Transform pnj)
        {
            Lacher(null);
            porteur = CorpsPnj.De(pnj);
            animator = pnj.GetComponentInChildren<Animator>();
            precisAvant = porteur.Precis;
            porteur.Precis = true;
            porteur.AllureMarche = allure;
            DeuxMainsPnj.Poignee(pnj, poigneeGauche, poigneeDroite);
        }

        public void Lacher(Transform parent)
        {
            if (porteur)
            {
                porteur.Precis = precisAvant;
                porteur.AllureMarche = 0f;
                DeuxMainsPnj.Poignee(porteur.transform, null, null);
            }
            porteur = null;
            transform.SetParent(parent, true);
        }

        void LateUpdate()
        {
            if (!porteur || MainPnj.Pris(porteur.transform)) return;   // (il parle ou il paye : il l'a laissé là)
            float dt = Time.deltaTime;
            Vector3 lui = porteur.transform.position, avant = DeuxMainsPnj.Avant(porteur.transform, animator), but = lui + avant * Recul;
            // porté par le hayon (corps mené par le camion) : sa hauteur ; sinon le sol sous la palette
            float y = porteur.enabled ? Mathf.MoveTowards(transform.position.y, MainPnj.Sol(but + avant * 0.9f, lui.y), 1.2f * dt) : lui.y;
            Vector3 p = Vector3.Lerp(transform.position, but, 1f - Mathf.Exp(-25f * dt));
            transform.SetPositionAndRotation(new Vector3(p.x, y, p.z), Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(avant), 360f * dt));
        }
    }
}
