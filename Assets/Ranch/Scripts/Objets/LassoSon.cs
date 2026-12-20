using UnityEngine;

namespace Ranch
{
    // ON ENTEND LA CORDE TIRER (2026-12-20, Benjamin : « il faut qu'on entende le bruit du lasso tiré » ; « il faut faire attention que le son soit avec ce qu'on voit,
    // à bien couper »). Le son part AVEC le geste et s'éteint AVEC lui ; la corde qui pend ou la bête qui suit tranquillement : rien.
    //  - la bête donne un coup : un tirage long, plus fort si le coup est fort ;
    //  - John tire d'un clic : un tirage court ;
    //  - la corde arrive au bout (il s'éloigne trop) : un tirage long, tant qu'il force.
    // IL VIENT DE LA CORDE (même jour : « il faudrait vraiment que le son part de là où il est, de la main, de la corde ») : entièrement en 3D, et il la suit. John tire :
    // à sa main ; la bête tire : sur la corde, entre la main et elle (il tourne la tête : le son reste du côté de la bête).
    // Les morceaux sont tous du même enregistrement (Resources/Sons/Lasso : Bete_… et John_…), jamais deux fois le même de suite. Réglage : `volumeCorde`.
    public partial class Lasso
    {
        [Header("Le son de la corde")]
        [Tooltip("Le bruit de la corde tirée (0 : muet). Repère : 0,7 était un peu fort pour Benjamin ; 0,35 = entre sa brosse (discrète) et les sabots de son cheval.")]
        [SerializeField, Range(0f, 1f)] float volumeCorde = 0.35f;

        const float TenueBete = 0.5f, FinBete = 0.35f;      // (le coup de la bête : CordeTendue.DureeCoup)
        const float TenueJohn = DureeGesteClic, FinJohn = 0.2f;
        const float AvantDeRamener = 0.05f;                 // au clic, les mains vont d'abord chercher la corde
        const float VersLaBete = 0.35f, VersLaBeteMax = 2.5f;   // où la corde grince quand la bête tire : part du chemin, et au plus (m) devant la main
        const float FinCoupee = 0.08f;                      // un autre tirage commence, ou la corde n'est plus tenue

        // Deux voix : le tirage précédent s'éteint pendant que le suivant commence.
        class Voix
        {
            public AudioSource source;
            public float volume, niveau, jusqua, fin;
            public bool bete;
        }

        Voix[] voix;
        AudioClip[] tiragesBete, tiragesJohn;
        int voixEnCours, dernierBete = -1, dernierJohn = -1;
        float tirageEntendu = -10f, chocAvant;

        // Une image, après AnimerTraction. « coup » : la bête vient de tirer.
        void FaireEntendreLaCorde(bool tient, bool coup, float dt)
        {
            if (tient)
            {
                var c = mains.Joueur.Corde;
                bool auBout = c.Choc > 0.5f && c.Choc > chocAvant;
                chocAvant = c.Choc;
                if (dernierTirage > tirageEntendu) { tirageEntendu = dernierTirage; Jouer(false, 1f); }
                else if (coup) Jouer(true, c.ForceDuCoup);
                else if (auBout) Jouer(true, 0.6f);
                // il force toujours sur la corde tendue : le tirage continue
                if (voix != null && c.Effort > 0.5f) voix[voixEnCours].jusqua = Mathf.Max(voix[voixEnCours].jusqua, Time.time + 0.05f);
            }
            else
            {
                chocAvant = 0f;
                tirageEntendu = dernierTirage;
            }
            if (voix == null) return;
            for (int i = 0; i < voix.Length; i++)
            {
                var v = voix[i];
                if (!v.source.isPlaying) continue;
                bool coupee = !tient || i != voixEnCours;
                if (coupee || Time.time > v.jusqua) v.niveau = Mathf.MoveTowards(v.niveau, 0f, dt / (coupee ? FinCoupee : v.fin));
                if (tient) v.source.transform.position = OuElleGrince(v.bete);
                v.source.volume = v.volume * v.niveau * volumeCorde;
                if (v.niveau <= 0f) v.source.Stop();
            }
        }

        void Jouer(bool bete, float force)
        {
            if (volumeCorde <= 0f) return;
            PreparerVoix();
            var sons = bete ? tiragesBete : tiragesJohn;
            if (sons.Length == 0) return;
            int n = bete ? Autre(sons.Length, ref dernierBete) : Autre(sons.Length, ref dernierJohn);
            voixEnCours = 1 - voixEnCours;
            var v = voix[voixEnCours];
            float attente = bete ? 0f : AvantDeRamener;
            v.volume = Mathf.Lerp(0.5f, 1f, force) * Random.Range(0.9f, 1f);
            v.niveau = 1f;
            v.bete = bete;
            v.source.transform.position = OuElleGrince(bete);
            v.jusqua = Time.time + attente + (bete ? TenueBete : TenueJohn);
            v.fin = bete ? FinBete : FinJohn;
            v.source.Stop();
            v.source.clip = sons[n];
            v.source.pitch = Random.Range(0.97f, 1.03f);
            v.source.volume = v.volume * volumeCorde;
            if (attente > 0f) v.source.PlayDelayed(attente); else v.source.Play();
            TroupeauChoisi.Noter($"   son de corde : {sons[n].name} ({(bete ? "la bête tire" : "John tire")}, force {force:0.0})");
        }

        // La main qui tient la corde (la gauche quand elle l'empoigne, sinon le rouleau) ; la bête tire : un peu plus loin, sur la corde.
        Vector3 OuElleGrince(bool bete)
        {
            Vector3 main = poidsPoignee > 0.5f ? poignee : PointMain();
            if (!bete) return main;
            Vector3 cou = PointCou();
            return Vector3.MoveTowards(main, cou, Mathf.Min(VersLaBeteMax, VersLaBete * Vector3.Distance(main, cou)));
        }

        // Au hasard, jamais le même que la fois d'avant.
        static int Autre(int nombre, ref int dernier)
        {
            int n = Random.Range(0, nombre);
            if (n == dernier) n = (n + Random.Range(1, Mathf.Max(2, nombre))) % nombre;
            return dernier = n;
        }

        void PreparerVoix()
        {
            if (voix != null) return;
            var tous = Resources.LoadAll<AudioClip>("Sons/Lasso");
            tiragesBete = System.Array.FindAll(tous, s => s.name.StartsWith("Bete"));
            tiragesJohn = System.Array.FindAll(tous, s => s.name.StartsWith("John"));
            voix = new Voix[2];
            for (int i = 0; i < voix.Length; i++)
            {
                // (chacune à sa place : le tirage de la bête peut finir pendant que celui de John commence)
                var porteur = new GameObject("SonCorde");
                porteur.transform.SetParent(transform, false);
                var s = porteur.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.spatialBlend = 1f;
                s.spread = 20f;          // (la main est à 60 cm de l'oreille : un point parfait sauterait d'un côté à l'autre)
                s.minDistance = 2.5f;    // (à portée de main : toujours le même volume ; plus loin, il baisse)
                s.maxDistance = 25f;
                s.dopplerLevel = 0f;
                voix[i] = new Voix { source = s };
            }
        }
    }
}
