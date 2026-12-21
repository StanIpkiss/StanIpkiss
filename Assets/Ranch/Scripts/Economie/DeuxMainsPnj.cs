using System.Collections;
using UnityEngine;

namespace Ranch
{
    // UN PNJ TIENT À DEUX MAINS (2026-12-21, Benjamin : « qu'il prenne la caisse dans ses deux mains ») : une caisse devant son ventre, une main de
    // chaque côté ; ou la poignée d'un transpalette. Les bras sont calculés après l'animation (GestePnj.PoserBras), comme au volant. La caisse
    // (2026-12-21, Benjamin : « plus satisfaisant à voir… là, ça se transforme juste ») Sa main droite prend un petit objet (Saisir), le tient et le pose
    // (Deposer) ; une caisse ou un plateau se pose sans saut (Reposer).
    // détruite ou cachée (il paye le joueur) : les bras retombent. Posé tout seul par MainPnj.TenirADeuxMains et Transpalette.
    [DefaultExecutionOrder(900)]
    public class DeuxMainsPnj : MonoBehaviour
    {
        [Tooltip("Où est la caisse : devant lui, et au-dessus de son bassin (m).")]
        [SerializeField] float devant = 0.42f, hauteur = 0.16f;
        [Tooltip("Le temps de lever ou de baisser les bras (s).")]
        [SerializeField, Min(0.01f)] float secondes = 0.2f;

        GameObject caisse;
        Vector3 taille;
        Transform poigneeG, poigneeD;
        Animator animator;
        Transform bassin, epauleG, coudeG, mainG, epauleD, coudeD, mainD;
        Vector3 cibleG, cibleD;   // (dans son repère : gardées pendant que les bras retombent)
        float poids;

        static DeuxMainsPnj De(Transform pnj)
        {
            var racine = CorpsPnj.De(pnj).transform;
            var d = racine.GetComponent<DeuxMainsPnj>();
            return d ? d : racine.gameObject.AddComponent<DeuxMainsPnj>();
        }

        // « doux » : l'objet vient de là où il est jusque devant lui, au lieu d'y sauter.
        public static void Porter(Transform pnj, GameObject objet, Vector3 taille, bool doux = false)
        {
            var d = De(pnj);
            d.repose = false;
            d.prise = doux ? 0f : 1f;
            d.departP = objet.transform.position;
            d.departR = objet.transform.rotation;
            d.caisse = objet;
            d.taille = taille;
            d.poigneeG = d.poigneeD = null;
            objet.transform.SetParent(d.transform, true);
            d.Placer();
        }

        public static void Poignee(Transform pnj, Transform gauche, Transform droite)
        {
            var d = De(pnj);
            d.caisse = null;
            d.poigneeG = gauche;
            d.poigneeD = droite;
        }

        // Où regarde son corps, sans le balancement de la marche.
        public static Vector3 Avant(Transform racine, Animator animator) =>
            Vector3.ProjectOnPlane(racine.rotation * Quaternion.Euler(0f, OrientationPnj.BiaisGarde(racine, animator), 0f) * Vector3.forward, Vector3.up).normalized;

        bool Os()
        {
            if (animator && mainG) return true;
            animator = GetComponentInChildren<Animator>();
            if (!animator || !animator.isHuman) return false;
            bassin = animator.GetBoneTransform(HumanBodyBones.Hips);
            epauleG = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            coudeG = animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            mainG = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            epauleD = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            coudeD = animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
            mainD = animator.GetBoneTransform(HumanBodyBones.RightHand);
            return mainG && mainD;
        }

        bool repose;                  // il est en train de la poser
        float prise = 1f;             // elle vient jusqu'à ses mains
        Vector3 departP;
        Quaternion departR;

        // Il pose ce qu'il porte à deux mains, à cet endroit de « parent ».
        public static IEnumerator Reposer(Transform pnj, GameObject objet, Transform parent, Vector3 local, Quaternion rotation)
        {
            var d = De(pnj);
            d.repose = true;
            var t = objet.transform;
            t.SetParent(parent, true);
            Vector3 p = t.localPosition;
            Quaternion r = t.localRotation;
            for (float k = 0f; k < 1f && t;)
            {
                k = Mathf.Min(1f, k + Time.deltaTime / 0.4f);
                float s = Mathf.SmoothStep(0f, 1f, k);
                t.localPosition = Vector3.Lerp(p, local, s) + Vector3.up * (0.06f * Mathf.Sin(s * Mathf.PI));
                t.localRotation = Quaternion.Slerp(r, rotation, s);
                yield return null;
            }
            d.caisse = null;
            d.repose = false;
        }

        // ───── La main droite, seule ─────
        const float Portee = 0.6f;    // de l'épaule à la main, au plus (m)
        bool geste;
        float poidsGeste, saisi;
        Vector3 mainVoulue, ecart;    // (dans son repère)
        Transform enMain;

        // Il tend la main jusqu'à l'objet et le prend.
        public static IEnumerator Saisir(Transform pnj, Transform objet)
        {
            var d = De(pnj);
            if (!d.Os()) yield break;
            yield return d.Tendre(() => objet ? objet.position + Vector3.up * 0.05f : d.mainD.position);
            if (!objet) yield break;
            objet.SetParent(d.transform, true);
            d.enMain = objet;
            d.ecart = d.transform.InverseTransformVector(objet.position - d.mainD.position);
            d.saisi = 0f;
            Vector3 leve = d.transform.TransformPoint(d.mainVoulue) + Vector3.up * 0.15f;
            yield return d.Tendre(() => leve);
        }

        // Il pose ce que sa main tient ; trop loin pour son bras, il le pousse jusqu'à sa place.
        public static IEnumerator Deposer(Transform pnj, Transform objet, Transform parent, Vector3 local, Quaternion rotation)
        {
            var d = De(pnj);
            if (d.Os()) yield return d.Tendre(() => parent.TransformPoint(local) + Vector3.up * 0.12f);
            d.enMain = null;
            if (!objet) yield break;
            objet.SetParent(parent, true);
            Vector3 p = objet.localPosition, e = objet.localScale;
            Quaternion r = objet.localRotation;
            for (float k = 0f; k < 1f && objet;)
            {
                k = Mathf.Min(1f, k + Time.deltaTime / 0.22f);
                float s = Mathf.SmoothStep(0f, 1f, k);
                objet.localPosition = Vector3.Lerp(p, local, s);
                objet.localRotation = Quaternion.Slerp(r, rotation, s);
                objet.localScale = Vector3.Lerp(e, Vector3.one, s);
                yield return null;
            }
        }

        // La main au-dessus d'un point (ouvrir une caisse, la plier) ; puis FinirGeste : le bras retombe.
        public static IEnumerator Toucher(Transform pnj, Vector3 point)
        {
            var d = De(pnj);
            if (d.Os()) yield return d.Tendre(() => point);
        }

        public static void FinirGeste(Transform pnj) => De(pnj).geste = false;

        IEnumerator Tendre(System.Func<Vector3> ou)
        {
            if (!geste) { geste = true; if (poidsGeste <= 0f) mainVoulue = transform.InverseTransformPoint(mainD.position); }
            for (float t = 0f; t < 1.2f;)
            {
                if (MainPnj.Pris(transform)) { yield return null; continue; }   // (le joueur lui parle : il reprend après)
                t += Time.deltaTime;
                Vector3 epaule = transform.InverseTransformPoint(epauleD.position);
                Vector3 but = epaule + Vector3.ClampMagnitude(transform.InverseTransformPoint(ou()) - epaule, Portee);
                mainVoulue = Vector3.MoveTowards(mainVoulue, but, (0.35f + 7f * (but - mainVoulue).magnitude) * Time.deltaTime);
                yield return null;
                if ((mainVoulue - but).sqrMagnitude < 0.0006f && poidsGeste >= 0.95f) yield break;
            }
        }

        void Placer()
        {
            Os();
            Vector3 avant = Avant(transform, animator);
            Vector3 centre = transform.position + avant * Mathf.Max(devant, taille.z / 2f + 0.24f);
            centre.y = (bassin ? bassin.position.y : transform.position.y + 0.95f) + hauteur;
            var face = Quaternion.LookRotation(avant);
            if (prise < 1f)
            {
                prise = Mathf.Min(1f, prise + Time.deltaTime / 0.35f);
                float s = Mathf.SmoothStep(0f, 1f, prise);
                centre = Vector3.Lerp(departP, centre, s);
                face = Quaternion.Slerp(departR, face, s);
            }
            caisse.transform.SetPositionAndRotation(centre, face);
        }

        void LateUpdate()
        {
            bool porte = caisse && caisse.activeInHierarchy, pousse = poigneeG && poigneeD && !MainPnj.Pris(transform);
            if (caisse && !repose) Placer();
            poids = Mathf.MoveTowards(poids, porte || pousse ? 1f : 0f, Time.deltaTime / secondes);
            poidsGeste = Mathf.MoveTowards(poidsGeste, geste && !MainPnj.Pris(transform) ? 1f : 0f, Time.deltaTime / secondes);
            if ((poids <= 0f && poidsGeste <= 0f && !enMain) || !Os()) return;
            Vector3 avant = Avant(transform, animator), droite = Vector3.Cross(Vector3.up, avant);
            if (porte)
            {
                // les paumes sur les côtés, un peu sous le milieu (l'os est au poignet : un peu en arrière)
                Vector3 milieu = caisse.transform.position - avant * 0.07f - Vector3.up * 0.05f;
                cibleG = transform.InverseTransformPoint(milieu - droite * (taille.x / 2f + 0.02f));
                cibleD = transform.InverseTransformPoint(milieu + droite * (taille.x / 2f + 0.02f));
            }
            else if (pousse)
            {
                cibleG = transform.InverseTransformPoint(poigneeG.position);
                cibleD = transform.InverseTransformPoint(poigneeD.position);
            }
            float p = Mathf.SmoothStep(0f, 1f, poids);
            if (poids > 0f)
            {
                GestePnj.PoserBras(epauleG, coudeG, mainG, transform.TransformPoint(cibleG), Vector3.down - droite * 0.6f, p);
                GestePnj.PoserBras(epauleD, coudeD, mainD, transform.TransformPoint(cibleD), Vector3.down + droite * 0.6f, p);
            }
            if (poidsGeste > 0f) GestePnj.PoserBras(epauleD, coudeD, mainD, transform.TransformPoint(mainVoulue), Vector3.down + droite * 0.6f, Mathf.SmoothStep(0f, 1f, poidsGeste));
            if (!enMain) return;
            saisi = Mathf.Min(1f, saisi + Time.deltaTime / 0.2f);
            enMain.position = mainD.position + Vector3.Lerp(transform.TransformVector(ecart), avant * 0.1f - Vector3.up * 0.04f, saisi);
            enMain.rotation = Quaternion.Slerp(enMain.rotation, Quaternion.LookRotation(avant), 10f * Time.deltaTime);
        }
    }
}
