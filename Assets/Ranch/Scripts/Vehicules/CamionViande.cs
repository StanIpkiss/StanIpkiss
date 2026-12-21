using System.Collections;
using UnityEngine;

namespace Ranch
{
    // LE CAMION DE L'ABATTOIR (2026-12-21, Docs/Abattoir.md) : une cabine à deux places, une caisse blanche fermée à l'arrière par deux battants, la
    // viande dedans (PileCaisses). La conduite : VehiculeAMoteur + PiloteTrajet ; qui le conduit et où il va : AbattoirCentral.
    // Repère : l'origine au sol, sous l'essieu arrière ; l'avant vers +Z.
    [RequireComponent(typeof(VehiculeAMoteur))]
    public class CamionViande : MonoBehaviour
    {
        [Tooltip("Les deux battants de l'arrière (pivots aux coins de la caisse).")]
        [SerializeField] Transform battantGauche, battantDroit;
        [SerializeField] PileCaisses pile;
        [Tooltip("Où s'assoient le chauffeur et l'aide, et les mains du chauffeur sur le volant.")]
        [SerializeField] Transform assiseChauffeur, assiseAide, mainGauche, mainDroite;
        [Tooltip("Où ils se tiennent (repère du camion) : à leur portière, et à l'arrière pour prendre ou poser une caisse (X : l'écart entre eux).")]
        [SerializeField] Vector3 portiere = new Vector3(1.9f, 0f, 3.9f), arriere = new Vector3(0.45f, 0f, -2.5f);

        [Header("Le hayon : le plateau qui monte le transpalette (2026-12-21)")]
        [Tooltip("Son pivot, sous l'arrière de la caisse : il sort en longueur (Z), puis monte et descend.")]
        [SerializeField] Transform hayon;
        [Tooltip("Hauteur du plancher, longueur du plateau (m), secondes pour monter ou descendre.")]
        [SerializeField] float hautPlancher = 0.95f, longueurHayon = 2.4f, secondesHayon = 2f;

        public PileCaisses Pile => pile;
        public bool Ouvert { get; set; }
        float ouverture;

        VehiculeAMoteur moteur;
        public VehiculeAMoteur Moteur => moteur ? moteur : moteur = GetComponent<VehiculeAMoteur>();

        // « i » : 0 le chauffeur (à gauche), 1 l'aide.
        static float Signe(int i) => i == 0 ? -1f : 1f;
        public Vector3 Portiere(int i) => AuSol(new Vector3(Signe(i) * portiere.x, 0f, portiere.z));
        public Vector3 Arriere(int i) => AuSol(new Vector3(Signe(i) * arriere.x, 0f, arriere.z));
        public Vector3 Cote(int i) => AuSol(new Vector3(Signe(i) * 1.9f, 0f, -0.8f));   // à côté de la caisse, il laisse la place au hayon

        Vector3 AuSol(Vector3 local)
        {
            Vector3 p = transform.TransformPoint(local);
            p.y = TerrainJeu.SolOuRoute(p, p.y, transform);
            return p;
        }

        public void Asseoir(CorpsPnj corps, int i) => AssisePnj.Asseoir(corps, transform, i == 0 ? assiseChauffeur : assiseAide, i == 0 ? mainGauche : null, i == 0 ? mainDroite : null);
        public void SeLever(CorpsPnj corps, int i) => AssisePnj.SeLever(corps, Portiere(i), transform.right * Signe(i));

        // ───── LE HAYON : celui qui pousse le transpalette monte dessus avec lui, le pousse dans la caisse, redescend ; et l'inverse. ─────
        const float ZPlateau = -3.85f, ZDedans = -1.55f, ZRecul = -6.2f, ZFond = -1.72f;   // où il se tient (Z du camion)
        public bool HayonSorti { get; set; }
        public Transform Interieur => pile.transform.parent;
        // Le transpalette dans la caisse, là où celui qui le pousse le laisse (l'essai : déjà chargé).
        public void PoserDedans(Transpalette transpalette)
        {
            transpalette.Lacher(Interieur);
            transpalette.transform.SetPositionAndRotation(transform.TransformPoint(new Vector3(0f, hautPlancher, ZDedans + Transpalette.Recul)), transform.rotation);
        }
        // Des palettes vides, debout contre la paroi, au fond.
        public void RangerVides(GameObject paquet)
        {
            paquet.transform.SetParent(Interieur, false);
            paquet.transform.localPosition = new Vector3(0.95f, hautPlancher + Palette.Longueur / 2f, 1.9f);
            paquet.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
        }
        float sortie, monte, monteVoulue;
        public bool HayonPret => sortie >= 1f;
        public Vector3 DerriereHayon => AuSol(new Vector3(0f, 0f, ZRecul));   // au sol, avec la place du transpalette devant lui
        public Vector3 SurHayon => AuSol(new Vector3(0f, 0f, ZPlateau));

        void BougerHayon()
        {
            sortie = Mathf.MoveTowards(sortie, HayonSorti ? 1f : 0f, Time.deltaTime / 1.2f);
            monte = Mathf.MoveTowards(monte, monteVoulue, Time.deltaTime / Mathf.Max(0.1f, secondesHayon));
            if (!hayon) return;
            hayon.gameObject.SetActive(sortie > 0f);
            hayon.localPosition = new Vector3(0f, Mathf.Lerp(0.5f, Plateau, sortie), ZFond);
            hayon.localScale = new Vector3(1f, 1f, Mathf.Max(0.02f, sortie) * longueurHayon);
        }

        float Plateau => Mathf.Lerp(0.05f, hautPlancher, Mathf.SmoothStep(0f, 1f, monte));

        // Il est sur le plateau, au sol, le transpalette devant lui : il le monte et le range dans la caisse. Il finit au sol, sur le plateau.
        public IEnumerator Embarquer(CorpsPnj corps, Transpalette transpalette)
        {
            var a = Tenir(corps);
            yield return Lever(corps, 1f);
            yield return Glisser(corps, a, ZPlateau, ZDedans, false);
            transpalette.Lacher(pile.transform.parent);
            yield return MainPnj.Tourner(corps.transform, a, -transform.forward);
            yield return Glisser(corps, a, ZDedans, ZPlateau, false);
            yield return Lever(corps, 0f);
            Rendre(corps);
        }

        // Il est sur le plateau, au sol, les mains vides : il va chercher le transpalette et le descend, à reculons.
        public IEnumerator Debarquer(CorpsPnj corps, Transpalette transpalette)
        {
            var a = Tenir(corps);
            yield return Lever(corps, 1f);
            yield return Glisser(corps, a, ZPlateau, ZDedans, false);
            transpalette.Prendre(corps.transform);
            yield return new WaitForSeconds(0.3f);
            yield return Glisser(corps, a, ZDedans, ZPlateau, true);
            yield return Lever(corps, 0f);
            Rendre(corps);
        }

        // Le camion mène son corps (pas de sol à chercher sur le plateau), puis le lui rend.
        Animator Tenir(CorpsPnj corps)
        {
            corps.Teleporter(SurHayon, transform.forward);
            corps.enabled = false;
            AssisePnj.Colliders(corps.transform, false);
            return corps.GetComponentInChildren<Animator>();
        }

        static void Rendre(CorpsPnj corps)
        {
            corps.enabled = true;
            AssisePnj.Colliders(corps.transform, true);
        }

        IEnumerator Lever(CorpsPnj corps, float vers)
        {
            monteVoulue = vers;
            while (monte != vers) { Placer(corps, ZPlateau); yield return null; }
            Placer(corps, ZPlateau);
        }

        IEnumerator Glisser(CorpsPnj corps, Animator a, float de, float vers, bool aReculons)
        {
            const float Allure = 1.1f;
            for (float z = de; z != vers;)
            {
                z = Mathf.MoveTowards(z, vers, Allure * Time.deltaTime);
                Placer(corps, z);
                if (aReculons) MarchePnj.Reculer(a, Allure);
                else MarchePnj.Regler(a, Allure);
                yield return null;
            }
            MarchePnj.Regler(a, 0f);
        }

        void Placer(CorpsPnj corps, float z) => corps.transform.position = transform.TransformPoint(new Vector3(0f, Plateau, z));

        void Update()
        {
            BougerHayon();
            float voulue = Ouvert ? 1f : 0f;
            if (ouverture == voulue) return;
            ouverture = Mathf.MoveTowards(ouverture, voulue, Time.deltaTime / 0.9f);
            float angle = 105f * Mathf.SmoothStep(0f, 1f, ouverture);
            if (battantGauche) battantGauche.localRotation = Quaternion.Euler(0f, angle, 0f);
            if (battantDroit) battantDroit.localRotation = Quaternion.Euler(0f, -angle, 0f);
        }
    }
}
