using UnityEngine;

namespace Ranch
{
    // La bonbonne : un récipient (voir Recipient) fermé, en plastique bleuté translucide où l'on voit l'eau.
    // L'eau entre et sort par son goulot étroit ; le jet qui passe à côté tape sur le corps, plus large.
    // Son bouchon s'ouvre sur sa charnière pendant qu'on la remplit ou la vide, et se referme ensuite.
    public class Bonbonne : Recipient
    {
        [Header("Bonbonne")]
        [Tooltip("Rayon du corps : le jet qui passe à côté du goulot tape dessus.")]
        [SerializeField] float rayonCorps = 0.125f;
        [Tooltip("Quand on verse, le jet part de cette hauteur au-dessus du goulot (au niveau du bouchon).")]
        [SerializeField] float rehausseVersement = 0.02f;

        [Header("Bouchon")]
        [Tooltip("Le bouchon tourne autour de ce point.")]
        [SerializeField] Transform charniereBouchon;
        [SerializeField] float angleBouchonOuvert = 110f;
        [SerializeField] float dureeBouchon = 0.2f;

        float ouvertureBouchon;        // 0 = fermé, 1 = ouvert

        public override TypeObjet Type => TypeObjet.Bonbonne;
        public override string Nom => "la bonbonne";
        public override float RayonExterieur => rayonCorps;
        public override float RehausseVersement => rehausseVersement;

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (!charniereBouchon) return;
            ouvertureBouchon = Mathf.MoveTowards(ouvertureBouchon, TenuParMiniJeu ? 1f : 0f, Time.deltaTime / Mathf.Max(dureeBouchon, 0.0001f));
            charniereBouchon.localRotation = Quaternion.Euler(Mathf.SmoothStep(0f, angleBouchonOuvert, ouvertureBouchon), 0f, 0f);
        }
    }
}
