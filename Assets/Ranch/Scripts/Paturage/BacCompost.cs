using UnityEngine;

namespace Ranch
{
    // Ce que la sauvegarde garde d'un bac (retrouvé par sa place).
    [System.Serializable]
    public class EtatBac
    {
        public Vector3 position;
        public int etape;
        public float fumier, foin, melange, chaleur, compost;
    }

    // LE BAC À COMPOST (prototype, 2026-12-16, Docs/Fumier.md ; Benjamin : « je veux pas juste le jeter, normalement on doit pas le mélanger ? »).
    //  1. Remplir : le fumier (à la brouette ou à la fourche, clic gauche) et un tiers de foin (à la brouette : elle ne laisse que ce qu'il faut).
    //  2. Mélanger : la fourche vide, clic gauche, quelques coups : le foin entre dans le tas, qui s'éclaircit.
    //  3. Ça chauffe : il fume, et noircit peu à peu ; on n'y touche plus.
    //  4. Prêt (noir, plus de fumée) : la fourche reprend le compost, une fourchée à la fois.
    // Une fournée à la fois. Aucun texte : la couleur et la fumée disent où il en est.
    public class BacCompost : MonoBehaviour, IInteractif
    {
        public enum Etape { Remplir, Chauffe, Pret }

        [SerializeField] Nourriture compost;

        [Header("La recette")]
        [Tooltip("Fumier qu'il contient (une brouette en fait 80).")]
        [SerializeField, Min(10f)] float fumierMax = 90f;
        [Tooltip("Il faut au moins ça de fumier pour lancer un mélange.")]
        [SerializeField, Min(1f)] float fumierMin = 20f;
        [Tooltip("Foin pour 1 de fumier.")]
        [SerializeField, Range(0.05f, 1f)] float partDeFoin = 0.33f;
        [Tooltip("Coups de fourche pour bien mélanger.")]
        [SerializeField, Min(1)] int coupsPourMelanger = 6;
        [Tooltip("Minutes pendant lesquelles il chauffe (un jour = 15 min).")]
        [SerializeField, Min(0.1f)] float minutesChauffe = 1f;

        [Header("Ce qu'on voit")]
        [SerializeField] Transform tas;
        [Tooltip("Les poignées de foin posées sur le tas.")]
        [SerializeField] Transform[] brins = new Transform[0];
        [SerializeField] ParticleSystem fumee;
        [SerializeField] Vector2 demiTaille = new Vector2(1.25f, 0.8f);
        [SerializeField] Color couleurFumier = new Color(0.27f, 0.17f, 0.09f);
        [SerializeField] Color couleurMelange = new Color(0.45f, 0.34f, 0.15f);
        [SerializeField] Color couleurCompost = new Color(0.08f, 0.055f, 0.04f);

        public Etape Etat { get; private set; }
        public float Fumier { get; private set; }
        public float Foin { get; private set; }
        public float Melange { get; private set; }     // 0 à 1
        public float Chaleur { get; private set; }     // 0 à 1 : où en est la chauffe
        public float Compost { get; private set; }
        public float FoinVoulu => Fumier * partDeFoin;

        Renderer rendu;
        MaterialPropertyBlock bloc;
        Vector3[] placeBrin;
        static readonly int IdCouleur = Shader.PropertyToID("_BaseColor");

        void Awake()
        {
            rendu = tas.GetComponent<Renderer>();
            tas.GetComponent<MeshFilter>().sharedMesh = FormeFumier.Dome(1);
            bloc = new MaterialPropertyBlock();
            placeBrin = new Vector3[brins.Length];
            for (int i = 0; i < brins.Length; i++) Remuer(i);
            Montrer();
        }

        void Update()
        {
            if (Etat != Etape.Chauffe) return;
            Chaleur = Mathf.Min(1f, Chaleur + Temps.MinutesEcoulees / minutesChauffe);
            if (Chaleur >= 1f)
            {
                Etat = Etape.Pret;
                Compost = Fumier + Foin;
                Fumier = Foin = Melange = 0f;
            }
            Montrer();
        }

        // ───── Remplir ─────

        public bool Prend(Nourriture n)
        {
            if (Etat != Etape.Remplir || !n) return false;
            return n.type == TypeNourriture.Fumier ? Fumier < fumierMax - 0.5f : n.type == TypeNourriture.Foin && Foin < fumierMax * partDeFoin - 0.5f;
        }

        // Rend ce qui est entré. Du fumier ajouté à un tas déjà remué : il faut le remuer un peu plus.
        public float Recevoir(Nourriture n, float quantite)
        {
            if (!Prend(n)) return 0f;
            float avant = Fumier + Foin, pris;
            if (n.type == TypeNourriture.Fumier) Fumier += pris = Mathf.Min(quantite, fumierMax - Fumier);
            else Foin += pris = Mathf.Min(quantite, fumierMax * partDeFoin - Foin);
            Melange *= avant / Mathf.Max(0.01f, avant + pris);
            AudioSource.PlayClipAtPoint(FormeFumier.Bruit, tas.position, 0.9f);
            Montrer();
            return pris;
        }

        // ───── Mélanger, reprendre (la fourche) ─────

        public bool PeutMelanger => Etat == Etape.Remplir && Fumier >= fumierMin && Foin >= FoinVoulu - 0.5f;

        public void Retourner()
        {
            if (!PeutMelanger) return;
            Melange = Mathf.Min(1f, Melange + 1f / coupsPourMelanger);
            for (int i = 0; i < brins.Length; i++) if (Random.value < 0.5f) Remuer(i);
            if (Melange > 0.995f)
            {
                Etat = Etape.Chauffe;
                Chaleur = 0f;
            }
            Montrer();
        }

        public bool PeutPrendre => Etat == Etape.Pret && Compost > 0.5f;
        public Nourriture FicheCompost => compost;

        public float Prendre(float quantite)
        {
            if (!PeutPrendre) return 0f;
            float pris = Mathf.Min(quantite, Compost);
            Compost -= pris;
            if (Compost <= 0.5f) { Compost = 0f; Chaleur = 0f; Etat = Etape.Remplir; }
            Montrer();
            return pris;
        }

        // Où piquer dans le tas, au plus près de ce qu'on regarde.
        public Vector3 PointDuTas(Vector3 regarde)
        {
            Vector3 l = transform.InverseTransformPoint(regarde);
            l.x = Mathf.Clamp(l.x, -demiTaille.x * 0.7f, demiTaille.x * 0.7f);
            l.z = Mathf.Clamp(l.z, -demiTaille.y * 0.3f, demiTaille.y * 0.6f);
            l.y = Mathf.Max(0.08f, Surface(l.x / demiTaille.x, l.z / demiTaille.y) * 0.8f);
            return transform.TransformPoint(l);
        }

        // ───── Clic gauche : la brouette s'y vide (Interaction) ; la fourche fait son geste (Fourche) ─────

        public string Decrire(Mains mains, out bool peutAgir)
        {
            peutAgir = mains.Brouette ? !mains.Brouette.Contenu.Vide && Prend(mains.Brouette.Contenu.nourriture)
                     : mains.Inventaire.EnMain is Fourche fourche && fourche.PeutAgirSur(this);
            return "Compost";
        }

        public void Interagir(Mains mains)
        {
            if (mains.Brouette)
            {
                var charge = mains.Brouette.Contenu;
                if (!charge.Vide) charge.Retirer(Recevoir(charge.nourriture, charge.quantite));
            }
        }

        // ───── Ce qu'on voit ─────

        float Hauteur => Mathf.Lerp(0.3f, 1.05f, (Fumier + Foin * 0.4f + Compost) / (fumierMax * (1f + partDeFoin)));

        // La hauteur du tas (FormeFumier.Dome) à cet endroit (-1 à 1).
        float Surface(float x, float z) => Fumier + Compost < 0.5f ? 0.04f : 0.04f + Hauteur * 0.72f * Mathf.Max(0f, 1f - (x * x + z * z));

        void Remuer(int i)
        {
            Vector2 p = Random.insideUnitCircle * 0.85f;
            placeBrin[i] = new Vector3(p.x, Random.Range(0f, 360f), p.y);
        }

        void Montrer()
        {
            bool plein = Fumier + Compost > 0.5f;
            tas.gameObject.SetActive(plein);
            if (plein)
            {
                tas.localScale = new Vector3(demiTaille.x, Hauteur, demiTaille.y);
                Color c = Etat == Etape.Pret ? couleurCompost
                        : Etat == Etape.Chauffe ? Color.Lerp(couleurMelange, couleurCompost, Chaleur)
                        : Color.Lerp(couleurFumier, couleurMelange, Melange);
                bloc.SetColor(IdCouleur, c);
                rendu.SetPropertyBlock(bloc);
            }
            // le foin : assez pour couvrir le tas quand il y en a assez ; remué, il entre dedans ; en chauffant, il disparaît
            int vus = Mathf.RoundToInt(brins.Length * Mathf.Clamp01(Foin / Mathf.Max(1f, fumierMax * partDeFoin)));
            float sorti = 1f - 0.6f * Melange;
            for (int i = 0; i < brins.Length; i++)
            {
                bool vu = i < vus && Chaleur < 0.9f;
                brins[i].gameObject.SetActive(vu);
                if (!vu) continue;
                var p = placeBrin[i];
                brins[i].localPosition = new Vector3(p.x * demiTaille.x, Surface(p.x, p.z) - 0.035f * (1f - sorti), p.z * demiTaille.y);
                brins[i].localRotation = Quaternion.Euler(p.z * 35f, p.y, -p.x * 35f);
                brins[i].localScale = Vector3.one * (sorti * (1f - Chaleur));
            }
            if (!fumee) return;
            var emission = fumee.emission;
            emission.rateOverTime = Etat == Etape.Chauffe ? Mathf.Lerp(10f, 2.5f, Chaleur) : 0f;
            if (Etat == Etape.Chauffe && !fumee.isPlaying) fumee.Play();
        }

        // ───── La sauvegarde ─────

        public EtatBac Sauver() => new EtatBac
        {
            position = transform.position, etape = (int)Etat, fumier = Fumier, foin = Foin, melange = Melange, chaleur = Chaleur, compost = Compost,
        };

        public void Restaurer(EtatBac e)
        {
            Etat = (Etape)Mathf.Clamp(e.etape, 0, 2);
            Fumier = e.fumier;
            Foin = e.foin;
            Melange = e.melange;
            Chaleur = e.chaleur;
            Compost = e.compost;
            Montrer();
        }

        // ───── L'essai (fenêtre « Fumier : en direct ») ─────

        public void EssaiRemplir()
        {
            if (Etat != Etape.Remplir) return;
            Fumier = 80f;
            Foin = FoinVoulu;
            Montrer();
        }

        public void EssaiFinirDeChauffer() { if (Etat == Etape.Chauffe) Chaleur = 0.999f; }

        public string EnClair => Etat == Etape.Chauffe ? $"il chauffe : {Chaleur * 100f:0} % (encore {(1f - Chaleur) * minutesChauffe:0.0} min)"
            : Etat == Etape.Pret ? $"PRÊT : {Compost:0} de compost à reprendre à la fourche"
            : Fumier < fumierMin ? $"à remplir : {Fumier:0} de fumier (il en faut au moins {fumierMin:0}), {Foin:0} de foin"
            : Foin < FoinVoulu - 0.5f ? $"{Fumier:0} de fumier : il manque du foin ({Foin:0} sur {FoinVoulu:0})"
            : $"à mélanger à la fourche : {Melange * 100f:0} %";
    }
}
