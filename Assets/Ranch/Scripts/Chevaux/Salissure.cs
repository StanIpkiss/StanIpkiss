using UnityEngine;

namespace Ranch
{
    // La saleté d'un cheval, qui évolue avec ce sur quoi il marche. Chaque patte (AvG, AvD, ArG, ArD) et le corps ont une quantité de saleté (0 :
    // propre, 1 : couvert), une couleur et une humidité :
    //  - il marche sur de la poussière (le sable), de la terre ou de la boue (ZoneSalissante, couche de sol du terrain, sol poussiéreux) :
    //    ses pattes se salissent par mètre parcouru, jusqu'à un plafond qui dépend de la matière (la poussière ne le couvre jamais, la boue
    //    oui) ; le corps reçoit des éclaboussures, plus fortes quand il va vite ;
    //  - la couleur est celle de la dernière matière déposée (la boue recouvre la terre, la terre la poussière) ;
    //  - la boue est humide, sombre et luisante, puis sèche (plus claire, mate) en quelques minutes ;
    //  - il s'empoussière aussi doucement avec le temps, même au box ;
    //  - la brosse (BrosseBox) frotte patte par patte et le corps.
    // Rendu : une « coque » de boue (copie un peu plus grosse de chaque morceau du modèle, avec la texture de boue) dont le seuil de
    // découpe suit la quantité : la boue apparaît en taches, d'abord au bas des pattes, puis monte et couvre. Les coques sont créées au lancement.
    // La propreté du cheval (0-100) en découle : Cheval.Proprete.
    [RequireComponent(typeof(Cheval))]
    public class Salissure : MonoBehaviour
    {
        [System.Serializable]
        public struct Profil
        {
            public MatiereSale matiere;
            [Tooltip("Couleur de la saleté sur le cheval.")]
            public Color couleur;
            [Tooltip("Saleté déposée sur une patte par mètre parcouru sur cette matière (1 : couverte).")]
            public float depotParMetre;
            [Tooltip("Ce que cette matière peut couvrir au plus (0 à 1) : la poussière reste légère.")]
            [Range(0f, 1f)] public float plafond;
        }

        [System.Serializable]
        public struct Zone
        {
            [Range(0f, 1f)] public float quantite;
            public Color couleur;
            [Tooltip("1 : humide (boue fraîche), 0 : sec.")]
            [Range(0f, 1f)] public float humide;
        }

        [Header("Matières")]
        [SerializeField] Profil[] profils =
        {
            new Profil { matiere = MatiereSale.Poussiere, couleur = new Color(0.74f, 0.64f, 0.48f), depotParMetre = 0.004f, plafond = 0.45f },
            new Profil { matiere = MatiereSale.Terre, couleur = new Color(0.45f, 0.33f, 0.2f), depotParMetre = 0.012f, plafond = 0.85f },
            new Profil { matiere = MatiereSale.Boue, couleur = new Color(0.22f, 0.15f, 0.1f), depotParMetre = 0.03f, plafond = 1f },
        };
        [Tooltip("Part de ce que reçoit une patte que reçoit aussi le corps (éclaboussures), à 4 m/s ; plus vite, plus.")]
        [SerializeField, Range(0f, 1f)] float eclaboussureCorps = 0.22f;
        [Tooltip("Secondes pour que la boue sèche (elle s'éclaircit et devient mate).")]
        [SerializeField, Min(1f)] float dureeSechage = 240f;
        [Tooltip("Poussière gagnée par minute, partout, même au box (jusqu'au plafond de la poussière).")]
        [SerializeField, Min(0f)] float poussiereParMinute = 0.012f;
        [Tooltip("Ce que pèsent les pattes (ensemble) dans la propreté ; le reste, c'est le corps.")]
        [SerializeField, Range(0f, 1f)] float partDesPattes = 0.55f;

        [Header("Eau (le lavage mouille le poil)")]
        [Tooltip("Secondes pour que le poil mouillé sèche.")]
        [SerializeField, Min(1f)] float dureeSechageEau = 90f;
        [Tooltip("De combien le poil s'assombrit quand il est trempé (0 : pas du tout, 1 : noir).")]
        [SerializeField, Range(0f, 1f)] float assombrissementMouille = 0.4f;
        [Tooltip("Le lustre du poil trempé (0 à 1) : il luit.")]
        [SerializeField, Range(0f, 1f)] float lustreMouille = 0.75f;

        [Header("Rendu")]
        [Tooltip("Matériau de la boue (texture de boue, découpe par seuil) : posé par la migration « Chevaux : saleté évolutive ».")]
        [SerializeField] Material materiauCoque;
        [Tooltip("Épaisseur (m) de la boue sur le modèle.")]
        [SerializeField, Min(0.001f)] float epaisseur = 0.03f;

        [Header("État (modifiable en Play pour tester)")]
        [Tooltip("AvG, AvD, ArG, ArD.")]
        [SerializeField] Zone[] pattes = new Zone[4];
        [SerializeField] Zone corps;

        public const int NombrePattes = 4;
        // L'affichage figé d'une zone qu'on lave (-1 : non figé) : la saleté qu'on voit ne rétrécit plus partout, elle s'efface là où le jet passe.
        readonly float[] niveauGele = { -1f, -1f, -1f, -1f, -1f };
        // Le poil mouillé de chaque zone (0 : sec, 1 : trempé), non sauvegardé : il sèche en quelques dizaines de secondes.
        readonly float[] mouille = new float[NombrePattes + 1];
        // Où se tient chaque patte, dans le repère du cheval (Z vers l'avant) : pour savoir où la brosse frotte.
        public static readonly float[] ZPattes = { 0.66f, 0.66f, -0.72f, -0.72f };

        class Coque
        {
            public Renderer rendu;
            // Zone : 0 à 3 (patte), 4 (corps). « facteur » : le haut de la patte est moins sale que le bas.
            public int zone;
            public float facteur;
            // Le morceau du modèle sous la coque : sa couleur et son lustre d'origine (il s'assombrit et luit quand il est mouillé).
            public Renderer source;
            public Color couleurSource;
            public float lustreSource;
            public bool teinte;
            // La peinture : une copie de la texture de boue (son alpha est le masque de couverture) où le jet perce des trous (voir Nettoyer).
            public Texture2D peinture;
            public Color32[] pixels;
        }

        Cheval cheval;
        readonly System.Collections.Generic.List<Coque> coques = new System.Collections.Generic.List<Coque>();
        MaterialPropertyBlock bloc;
        Texture2D textureBoue;
        float prochaineLecture, prochainRendu;
        MatiereSale matiereSol;
        float forceSol;
        bool aChange = true;

        static readonly int IdCouleur = Shader.PropertyToID("_BaseColor");
        static readonly int IdSeuil = Shader.PropertyToID("_Cutoff");
        static readonly int IdLustre = Shader.PropertyToID("_Smoothness");
        static readonly int IdTexture = Shader.PropertyToID("_BaseMap");

        // ───── Ce qu'on lit ─────

        // Quantité de saleté (0-1) d'une patte (0 à 3) ou du corps (4).
        public float Quantite(int zone) => zone >= NombrePattes ? corps.quantite : pattes[zone].quantite;

        // Moyenne pondérée : 0 (propre) à 1 (couvert).
        public float Salete
        {
            get
            {
                float p = 0f;
                for (int i = 0; i < NombrePattes; i++) p += pattes[i].quantite;
                return Mathf.Clamp01(partDesPattes * p / NombrePattes + (1f - partDesPattes) * corps.quantite);
            }
        }

        // 0 (couvert) à 100 (propre).
        public float Proprete => 100f * (1f - Salete);
        public bool Propre => Salete < 0.02f;

        // Le jet d'eau mouille une zone (0 à 3 : une patte, 4 : le corps) : le poil s'assombrit et luit, puis sèche.
        public void Mouiller(int zone, float quantite)
        {
            if (quantite <= 0f) return;
            mouille[zone] = Mathf.Clamp01(mouille[zone] + quantite);
            aChange = true;
        }

        public float Mouille(int zone) => mouille[zone];

        // La brosse enlève de la saleté à une zone.
        public void Frotter(int zone, float quantite)
        {
            if (quantite <= 0f) return;
            if (zone >= NombrePattes) corps.quantite = Mathf.Max(0f, corps.quantite - quantite);
            else pattes[zone].quantite = Mathf.Max(0f, pattes[zone].quantite - quantite);
            aChange = true;
        }

        // ───── Laver à l'endroit où le jet frappe ─────

        // Début du lavage d'une zone : sa saleté s'affiche telle qu'elle est maintenant et ne rétrécit plus partout ; elle s'effacera là où le
        // jet passe (Nettoyer). Repartir de la texture d'origine : les trous d'un lavage précédent sont rebouchés.
        public void Geler(int zone)
        {
            Degeler(zone);
            niveauGele[zone] = Quantite(zone);
            aChange = true;
        }

        // Fin du lavage de cette zone : la saleté s'affiche de nouveau selon sa quantité (les trous disparaissent).
        public void Degeler(int zone)
        {
            niveauGele[zone] = -1f;
            foreach (var coque in coques)
            {
                if (coque.zone != zone || !coque.peinture) continue;
                Destroy(coque.peinture);
                coque.peinture = null;
                coque.pixels = null;
            }
            aChange = true;
        }

        // Le jet (rayon « origine » → « direction », en monde) frappe cette zone : là où il touche la boue, un trou de rayon « rayon » (m) s'ouvre
        // dans sa texture (alpha à 0 : la boue n'y est plus). Retourne vrai si le jet touche la boue de la zone.
        public bool Nettoyer(int zone, Vector3 origine, Vector3 direction, float rayon)
        {
            if (!textureBoue || !textureBoue.isReadable || niveauGele[zone] < 0f) return false;
            // La coque de la zone que le jet touche en premier (un lancer de rayon sur les triangles de chaque morceau).
            tamponRendus.Clear();
            tamponCoques.Clear();
            foreach (var coque in coques)
            {
                if (coque.zone != zone || !coque.rendu.enabled) continue;
                tamponRendus.Add(coque.rendu);
                tamponCoques.Add(coque);
            }
            if (!OutilsCoque.Toucher(tamponRendus, origine, direction, out int indice, out int triangle, out Vector2 coordonnees, out float distance)) return false;
            var touchee = tamponCoques[indice];
            OutilsCoque.Percer(touchee.rendu, triangle, coordonnees, origine + direction * distance, rayon, textureBoue, ref touchee.peinture, ref touchee.pixels);
            aChange = true;
            return true;
        }

        readonly System.Collections.Generic.List<Renderer> tamponRendus = new System.Collections.Generic.List<Renderer>();
        readonly System.Collections.Generic.List<Coque> tamponCoques = new System.Collections.Generic.List<Coque>();

        // Tout nettoyer d'un coup (l'eau, plus tard).
        public void Laver()
        {
            for (int i = 0; i < NombrePattes; i++) pattes[i].quantite = 0f;
            corps.quantite = 0f;
            aChange = true;
        }

        // ───── Vie ─────

        void Awake()
        {
            cheval = GetComponent<Cheval>();
            if (pattes == null || pattes.Length != NombrePattes) pattes = new Zone[NombrePattes];
            for (int i = 0; i < NombrePattes; i++) InitialiserCouleur(ref pattes[i]);
            InitialiserCouleur(ref corps);
            CreerCoques();
        }

        void InitialiserCouleur(ref Zone zone)
        {
            if (zone.couleur.a <= 0f) zone.couleur = ProfilDe(MatiereSale.Terre).couleur;
        }

        Profil ProfilDe(MatiereSale matiere)
        {
            foreach (var p in profils) if (p.matiere == matiere) return p;
            return profils[0];
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            // Le sol sous ses sabots (quatre fois par seconde : la lecture du terrain n'est pas gratuite).
            if (Time.time >= prochaineLecture)
            {
                prochaineLecture = Time.time + 0.25f;
                LireSol();
            }
            float vitesse = Mathf.Abs(cheval.Vitesse);
            if (forceSol > 0f && vitesse > 0.05f && cheval.AuSol) Marcher(vitesse * dt, vitesse);

            // La poussière de l'air, doucement ; la boue qui sèche.
            Empoussierer(Temps.MinutesEcoulees);
            bool humide = false;
            for (int i = 0; i < NombrePattes; i++) humide |= Secher(ref pattes[i], dt);
            humide |= Secher(ref corps, dt);
            for (int i = 0; i < mouille.Length; i++)
                if (mouille[i] > 0f)
                {
                    mouille[i] = Mathf.Max(0f, mouille[i] - dt / dureeSechageEau);
                    humide = true;
                }

            if ((aChange || humide) && Time.time >= prochainRendu)
            {
                prochainRendu = Time.time + 0.1f;
                aChange = false;
                Appliquer();
            }
        }

        bool Secher(ref Zone zone, float dt)
        {
            if (zone.humide <= 0f) return false;
            zone.humide = Mathf.Max(0f, zone.humide - dt / dureeSechage);
            return true;
        }

        void LireSol()
        {
            bool salit = ZoneSalissante.Lire(transform.position, out matiereSol, out forceSol);
            // Le sable de la carrière (sol poussiéreux, avec son collider), s'il n'y a rien de plus sale.
            if (!salit || matiereSol == MatiereSale.Poussiere)
            {
                var sol = cheval.Sol;
                if (sol && sol.GetComponentInParent<SolPoussiereux>() is SolPoussiereux sable && sable.Quantite > 0f)
                {
                    matiereSol = MatiereSale.Poussiere;
                    forceSol = Mathf.Max(forceSol, sable.Quantite);
                    salit = true;
                }
            }
            if (!salit) forceSol = 0f;
        }

        // Il a marché « distance » mètres sur la matière du sol : les pattes se salissent, le corps reçoit des éclaboussures.
        void Marcher(float distance, float vitesse)
        {
            var profil = ProfilDe(matiereSol);
            float ajout = profil.depotParMetre * distance * forceSol;
            if (ajout <= 0f) return;
            for (int i = 0; i < NombrePattes; i++) Ajouter(ref pattes[i], profil, ajout);
            Ajouter(ref corps, profil, ajout * eclaboussureCorps * Mathf.Clamp(vitesse / 4f, 0.4f, 2.5f));
        }

        // La poussière du temps, partout.
        void Empoussierer(float minutes)
        {
            var profil = ProfilDe(MatiereSale.Poussiere);
            float ajout = poussiereParMinute * minutes;
            if (ajout <= 0f) return;
            for (int i = 0; i < NombrePattes; i++) Ajouter(ref pattes[i], profil, ajout);
            Ajouter(ref corps, profil, ajout);
        }

        void Ajouter(ref Zone zone, Profil profil, float ajout)
        {
            if (ajout <= 0f) return;
            // Une boue fraîche remouille ce qui est déjà couvert, même au plafond.
            if (profil.matiere == MatiereSale.Boue && zone.quantite > 0.02f) zone.humide = 1f;
            float apres = zone.quantite < profil.plafond ? Mathf.Min(profil.plafond, zone.quantite + ajout) : zone.quantite;
            float gagne = apres - zone.quantite;
            if (gagne <= 0f) return;
            // La nouvelle saleté recouvre l'ancienne, d'autant plus qu'il y en a peu dessous.
            zone.couleur = Color.Lerp(zone.couleur, profil.couleur, Mathf.Clamp01(gagne / Mathf.Max(0.05f, apres) * 2.5f));
            zone.quantite = apres;
            if (profil.matiere == MatiereSale.Boue) zone.humide = 1f;
            aChange = true;
        }

        // ───── Rendu ─────

        void CreerCoques()
        {
            var modele = transform.Find("Modele");
            if (!modele || !materiauCoque) return;
            textureBoue = materiauCoque.GetTexture(IdTexture) as Texture2D;
            foreach (var nom in new[] { "Corps", "Croupe", "Poitrail" }) AjouterCoque(modele.Find(nom), NombrePattes, 1f);
            var noms = new[] { "AvG", "AvD", "ArG", "ArD" };
            for (int k = 0; k < NombrePattes; k++)
            {
                var jambe = modele.Find("Jambe" + noms[k]);
                if (!jambe) continue;
                // Le haut de la patte est moins sale que le bas ; le sabot, le plus.
                AjouterCoque(jambe.Find(k >= 2 ? "Cuisse" : "AvantBras"), k, 0.6f);
                var canon = jambe.Find("Canon" + noms[k]);
                if (!canon) continue;
                AjouterCoque(canon.Find("Canon"), k, 1.1f);
                AjouterCoque(canon.Find("Sabot"), k, 1.25f);
            }
            bloc = new MaterialPropertyBlock();
            Appliquer();
        }

        void AjouterCoque(Transform source, int zone, float facteur)
        {
            if (!source) return;
            var filtre = source.GetComponent<MeshFilter>();
            if (!filtre) return;
            // Un morceau caché (le cheval en cubes remplacé par le modèle animé, voir Docs/Chevaux.md) n'a pas de coque : elle flotterait dans le vide.
            var visible = source.GetComponent<Renderer>();
            if (visible && !visible.enabled) return;
            var objet = new GameObject("Salissure");
            objet.transform.SetParent(source.parent, false);
            objet.transform.SetLocalPositionAndRotation(source.localPosition, source.localRotation);
            objet.transform.localScale = source.localScale + Vector3.one * epaisseur;
            objet.AddComponent<MeshFilter>().sharedMesh = filtre.sharedMesh;
            var rendu = objet.AddComponent<MeshRenderer>();
            rendu.sharedMaterial = materiauCoque;
            rendu.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rendu.enabled = false;
            var sourceRendu = source.GetComponent<Renderer>();
            var materiauSource = sourceRendu ? sourceRendu.sharedMaterial : null;
            coques.Add(new Coque
            {
                rendu = rendu, zone = zone, facteur = facteur, source = sourceRendu,
                couleurSource = materiauSource && materiauSource.HasProperty("_BaseColor") ? materiauSource.GetColor(IdCouleur) : Color.white,
                lustreSource = materiauSource && materiauSource.HasProperty("_Smoothness") ? materiauSource.GetFloat(IdLustre) : 0.1f,
            });
        }

        // Chaque coque : montrée si sa zone est assez sale, avec son seuil de découpe (moins il est haut, plus la boue couvre), sa couleur
        // (plus sombre et plus luisante quand elle est humide).
        void Appliquer()
        {
            if (coques.Count == 0) return;
            if (bloc == null) bloc = new MaterialPropertyBlock();
            foreach (var coque in coques)
            {
                // Le poil mouillé : plus sombre et luisant (sans toucher au matériau partagé : un bloc de propriétés).
                if (coque.source)
                {
                    float eau = mouille[coque.zone];
                    if (eau > 0.01f)
                    {
                        coque.source.GetPropertyBlock(bloc);
                        bloc.SetColor(IdCouleur, Color.Lerp(coque.couleurSource, coque.couleurSource * (1f - assombrissementMouille), eau));
                        bloc.SetFloat(IdLustre, Mathf.Lerp(coque.lustreSource, lustreMouille, eau));
                        coque.source.SetPropertyBlock(bloc);
                        coque.teinte = true;
                    }
                    else if (coque.teinte)
                    {
                        coque.source.SetPropertyBlock(null);
                        coque.teinte = false;
                    }
                }
                var zone = coque.zone >= NombrePattes ? corps : pattes[coque.zone];
                float affichee = niveauGele[coque.zone] >= 0f ? niveauGele[coque.zone] : zone.quantite;
                float niveau = Mathf.Clamp01(affichee * coque.facteur);
                bool visible = niveau > 0.03f;
                if (coque.rendu.enabled != visible) coque.rendu.enabled = visible;
                if (!visible) continue;
                Color couleur = Color.Lerp(zone.couleur, zone.couleur * 0.7f, zone.humide);
                couleur.a = 1f;
                coque.rendu.GetPropertyBlock(bloc);
                bloc.SetFloat(IdSeuil, 1f - niveau);
                bloc.SetColor(IdCouleur, couleur);
                bloc.SetFloat(IdLustre, Mathf.Lerp(0.05f, 0.55f, zone.humide));
                // La texture de boue, ou sa copie percée là où on a lavé.
                if (coque.peinture) bloc.SetTexture(IdTexture, coque.peinture);
                else if (textureBoue) bloc.SetTexture(IdTexture, textureBoue);
                coque.rendu.SetPropertyBlock(bloc);
            }
        }

        // Une valeur changée dans l'inspecteur en Play se voit tout de suite.
        void OnValidate() => aChange = true;
    }
}
