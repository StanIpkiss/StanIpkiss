using UnityEngine;

namespace Ranch
{
    // LA CROISSANCE PAR ÉTAPES (2026-12-20, Benjamin : « fais la A » ; Docs/Animaux.md). Quatre modèles, du veau à l'adulte. Entre deux étapes, la bête
    // grossit petit à petit jusqu'à la taille de l'âge suivant ; puis son corps change, hors de la vue du joueur si possible. Elle grandit avec son âge
    // (Bovin.PartCroissance), moins vite si sa santé est mauvaise ; bien ou mal nourrie, elle est plus ou moins ronde.
    // Rien à sauvegarder ici : tout se déduit de l'âge, du poids et du numéro de la bête, déjà sauvés.
    public class CroissanceBovin : MonoBehaviour
    {
        [Tooltip("Les corps, du plus jeune à l'adulte. Le dernier est atteint quand la bête devient adulte.")]
        [SerializeField] CorpsBovin[] ages;
        [Tooltip("Le corps adulte posé dans le prefab (visible dans l'éditeur) ; au lancement, il laisse la place à celui de son âge.")]
        [SerializeField] CorpsBovin corpsEnPlace;
        [Tooltip("Les robes possibles ; chaque bête garde la sienne toute sa vie.")]
        [SerializeField] Material[] robes;
        [Tooltip("Seulement pour un prefab qui sert aux deux sexes (Bovin) : les corps et la robe d'un mâle. Vide : ceux du dessus.")]
        [SerializeField] CorpsBovin[] agesMale;
        [SerializeField] Material[] robesMale;

        [Header("Comment elle marche, libre")]
        [Tooltip("Quand elle flâne, le rythme de ses pattes (1 = celui de l'animation). Plus bas : plus lente, plus lourde.")]
        [SerializeField, Range(0.3f, 1.5f)] float rythmeFlane = 0.72f;
        [Tooltip("Quand elle est plus pressée (aller boire) : 0 = pas plus vite, 1 = aussi vite que les vitesses des réglages le demandent.")]
        [SerializeField, Range(0f, 1f)] float presse = 0.55f;
        [Tooltip("Degrés par seconde, au plus, quand elle tourne en marchant.")]
        [SerializeField, Range(10f, 120f)] float virageDeMarche = 36f;

        [Header("Le passage d'un âge à l'autre")]
        [Tooltip("Le corps change quand le joueur ne regarde pas la bête.")]
        [SerializeField] bool horsDeVue = true;
        [Tooltip("S'il ne la quitte pas des yeux, le corps change quand même après ce temps (s).")]
        [SerializeField, Min(0f)] float attenteMax = 60f;

        [Header("La santé")]
        [Tooltip("Au-dessus de cette santé, elle grandit normalement.")]
        [SerializeField, Range(1f, 100f)] float santeNormale = 50f;
        [Tooltip("Sa vitesse de croissance quand sa santé est à zéro (1 = normale).")]
        [SerializeField, Range(0.05f, 1f)] float rythmeMalade = 0.25f;

        [Header("Maigre ou ronde")]
        [Tooltip("De combien une bête trop maigre est plus étroite, et une bête bien grasse plus large (part).")]
        [SerializeField, Range(0f, 0.3f)] float maigre = 0.12f, ronde = 0.14f;

        public CorpsBovin Corps { get; private set; }
        public int Age { get; private set; } = -1;
        public int NombreAges => ages.Length;
        public bool EnAttente { get; private set; }
        public bool HorsDeVue { get => horsDeVue; set => horsDeVue = value; }
        public CorpsBovin ModeleAdulte => ages != null && ages.Length > 0 ? ages[ages.Length - 1] : null;
        public CorpsBovin ModeleVeau => ages != null && ages.Length > 0 ? ages[0] : null;
        public CorpsBovin ModeleVeauPour(Bovin.Sexe sexe) => sexe == Bovin.Sexe.Taureau && agesMale != null && agesMale.Length > 1 ? agesMale[0] : ModeleVeau;
        // Le veau garde la matière qu'on lui a vue naître (son museau, ses sabots). Avant sa première image.
        public void GarderRobe(Material sienne) => robe = sienne;
        // La hauteur de son dos, en ce moment (m).
        public float HauteurActuelle { get; private set; }

        public float VirageDeMarche => virageDeMarche;
        // Sa vitesse (m/s) ; « envie » : 1 pour flâner, 2 pour aller deux fois plus vite.
        public float Allure(float envie) => Corps.PasNaturel * rythmeFlane * Mathf.Pow(Mathf.Max(0.1f, envie), presse);

        Material robe;
        bool choisi;
        float attente;

        public float Rythme(float sante) => Mathf.Lerp(rythmeMalade, 1f, Mathf.Clamp01(sante / santeNormale));

        int AgeA(float part) => part >= 1f ? ages.Length - 1 : Mathf.Min((int)(part * (ages.Length - 1)), ages.Length - 2);

        // La taille grandit sans à-coup : à chaque étape, pile celle du modèle qui arrive.
        float HauteurA(float part)
        {
            float x = Mathf.Clamp01(part) * (ages.Length - 1);
            int i = Mathf.Min((int)x, ages.Length - 2);
            return Mathf.Lerp(ages[i].Hauteur, ages[i + 1].Hauteur, x - i);
        }

        // Appelé par la bête à chaque image (à la place de sa taille d'après son poids).
        public void Suivre(Bovin bete)
        {
            if (ages == null || ages.Length < 2) return;
            if (!choisi)
            {
                choisi = true;
                if (bete.SexeBete == Bovin.Sexe.Taureau && agesMale != null && agesMale.Length > 1) { ages = agesMale; robes = robesMale; }
            }
            float part = bete.PartCroissance;
            int voulu = AgeA(part);
            if (voulu != Age)
            {
                bool plusTard = Corps && horsDeVue && voulu > Age && attente < attenteMax && Visible();
                EnAttente = plusTard;
                if (plusTard) attente += Time.deltaTime;
                else Changer(bete, voulu);
            }
            else EnAttente = false;

            HauteurActuelle = HauteurA(part) * (bete.Race ? bete.Race.taille : 1f);
            float adulte = ages[ages.Length - 1].Hauteur;
            Vector3 taille = Vector3.one * (HauteurActuelle / adulte);
            if (transform.localScale != taille) transform.localScale = taille;

            // le poids : surtout la largeur, un peu le reste (la moitié du poids normal = bien maigre ; le double = bien ronde)
            float gras = Mathf.Log(Mathf.Max(0.05f, bete.PoidsPourSonAge), 2f);
            gras = gras < 0f ? Mathf.Max(gras, -1f) * maigre : Mathf.Min(gras, 1f) * ronde;
            float propre = adulte / ages[Age].Hauteur;
            var corps = new Vector3(1f + gras, 1f + gras * 0.25f, 1f + gras * 0.25f) * propre;
            if (bete.Race)
            {
                // une bête de race : mince ou ronde selon sa race, par son ventre et ses flancs (CorpsBovinRace)
                corps = Vector3.one * propre;
                Corps.Corpulence(bete.EstAdulte ? bete.Race.corpulence : 0f);
            }
            if ((Corps.transform.localScale - corps).sqrMagnitude > 1e-6f) Corps.transform.localScale = corps;
        }

        void Changer(Bovin bete, int voulu)
        {
            var ancien = Corps ? Corps : corpsEnPlace;
            bool premier = !Corps;
            if (premier && corpsEnPlace && voulu == ages.Length - 1 && corpsEnPlace.NomAge == ages[voulu].NomAge) Corps = corpsEnPlace;
            else
            {
                Corps = Instantiate(ages[voulu], transform, false);
                Corps.transform.localPosition = Vector3.zero;
                Corps.transform.localRotation = Quaternion.identity;
                if (!premier) Corps.Reprendre(ancien);
                if (ancien)
                {
                    ancien.gameObject.SetActive(false);
                    Destroy(ancien.gameObject);
                }
            }
            Age = voulu;
            attente = 0f;
            EnAttente = false;
            if (!robe && robes != null && robes.Length > 0) robe = robes[bete.Numero % robes.Length];
            Corps.Habiller(robe);
            Corps.PorterRace(bete.Race);   // (sa robe et ses formes ; sans race : rien)
            bete.ModeleChange();
        }

        static readonly Plane[] cadre = new Plane[6];

        bool Visible()
        {
            var camera = Camera.main;
            if (!camera || !Corps.Peau) return false;
            GeometryUtility.CalculateFrustumPlanes(camera, cadre);
            return GeometryUtility.TestPlanesAABB(cadre, Corps.Peau.bounds);
        }
    }
}
