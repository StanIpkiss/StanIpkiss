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
    // Sur le vrai modèle animé (Benjamin, 2026-11-04 : les coques n'existent que sur le cheval en cubes, caché) : la PEAU SALE, une copie du maillage « Corps » dessinée
    // par-dessus (shader Ranch/BoueSommets), un voile de poussière calculé au pixel ; chaque sommet porte sa quantité, et le jet
    // l'enlève là où il frappe la peau (Nettoyer).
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
        // Tout le cheval d'un coup (le lavage : un flanc entier, puis l'autre).
        public const int ZoneEntiere = NombrePattes + 1;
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
        float prochaineLecture, prochainRendu, prochainRenduPoussiere;
        MatiereSale matiereSol;
        float forceSol;
        bool aChange = true;
        // (2026-12-09, mesure des saccades sur la carte de debug : 4,8 ms à chaque image pour 5 chevaux) La poussière de l'air s'ajoute à
        // chaque image (0,012 par minute, ~37 min jusqu'au plafond) : elle redessinait toute la peau 10 fois par seconde pour un changement
        // invisible. Elle seule : un rendu toutes les `RenduPoussiere` s ; ce qui se voit (marcher dans la boue, laver, sécher) : 10 par seconde.
        bool poussiereChange;
        const float RenduPoussiere = 2f;
        readonly Color[] couleurZones = new Color[NombrePattes + 1];

        static readonly int IdCouleur = Shader.PropertyToID("_BaseColor");
        static readonly int IdSeuil = Shader.PropertyToID("_Cutoff");
        static readonly int IdLustre = Shader.PropertyToID("_Smoothness");
        static readonly int IdTexture = Shader.PropertyToID("_BaseMap");

        // ───── Ce qu'on lit ─────

        // Quantité de saleté (0-1) d'une patte (0 à 3) ou du corps (4).
        // La sauvegarde (ChevalSauvegarde) : les quatre pattes, puis le corps.
        public void Sauver(ChevalSauve s)
        {
            s.salete = new float[NombrePattes + 1];
            s.humide = new float[NombrePattes + 1];
            s.couleurs = new Color[NombrePattes + 1];
            for (int i = 0; i <= NombrePattes; i++)
            {
                var z = i < NombrePattes ? pattes[i] : corps;
                s.salete[i] = z.quantite;
                s.humide[i] = z.humide;
                s.couleurs[i] = z.couleur;
            }
        }

        public void Restaurer(ChevalSauve s)
        {
            if (s.salete == null || s.salete.Length < NombrePattes + 1) return;
            for (int i = 0; i <= NombrePattes; i++)
            {
                var z = new Zone
                {
                    quantite = Mathf.Clamp01(s.salete[i]),
                    humide = s.humide != null && i < s.humide.Length ? Mathf.Clamp01(s.humide[i]) : 0f,
                    couleur = s.couleurs != null && i < s.couleurs.Length ? s.couleurs[i] : profils[0].couleur,
                };
                if (i < NombrePattes) pattes[i] = z;
                else corps = z;
            }
            aChange = true;
        }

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
            if (zone == ZoneEntiere)
            {
                for (int z = 0; z < ZoneEntiere; z++) Mouiller(z, quantite);
                return;
            }
            mouille[zone] = Mathf.Clamp01(mouille[zone] + quantite);
            aChange = true;
        }

        public float Mouille(int zone) => mouille[zone];

        // La brosse enlève de la saleté à une zone.
        public void Frotter(int zone, float quantite)
        {
            if (quantite <= 0f) return;
            if (zone == ZoneEntiere)
            {
                for (int z = 0; z < ZoneEntiere; z++) Frotter(z, Quantite(z));
                return;
            }
            if (zone >= NombrePattes) corps.quantite = Mathf.Max(0f, corps.quantite - quantite);
            else pattes[zone].quantite = Mathf.Max(0f, pattes[zone].quantite - quantite);
            aChange = true;
        }

        // ───── Laver à l'endroit où le jet frappe ─────

        // Début du lavage d'une zone : sa saleté s'affiche telle qu'elle est maintenant et ne rétrécit plus partout ; elle s'effacera là où le
        // jet passe (Nettoyer). Repartir de la texture d'origine : les trous d'un lavage précédent sont rebouchés.
        public void Geler(int zone)
        {
            if (zone == ZoneEntiere)
            {
                for (int z = 0; z < ZoneEntiere; z++) Geler(z);
                return;
            }
            Degeler(zone);
            niveauGele[zone] = Quantite(zone);
            aChange = true;
        }

        // Fin du lavage de cette zone : la saleté s'affiche de nouveau selon sa quantité (les trous disparaissent).
        public void Degeler(int zone)
        {
            if (zone == ZoneEntiere)
            {
                for (int z = 0; z < ZoneEntiere; z++) Degeler(z);
                return;
            }
            niveauGele[zone] = -1f;
            if (peau != null)
                for (int i = 0; i < peau.laves.Length; i++)
                    if (peau.zones[i] == zone) peau.laves[i] = 0f;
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
            if (niveauGele[Mathf.Min(zone, NombrePattes)] < 0f) return false;
            if (peau != null) return NettoyerPeau(zone, origine, direction, rayon);
            if (!textureBoue || !textureBoue.isReadable) return false;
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

        // Le débogage : poser son niveau de saleté (terre), pour essayer le lavage sans le promener.
        public void Salir(float quantite)
        {
            var terre = ProfilDe(MatiereSale.Terre);
            for (int i = 0; i < NombrePattes; i++)
            {
                pattes[i].quantite = quantite;
                pattes[i].couleur = terre.couleur;
            }
            corps.quantite = quantite;
            corps.couleur = terre.couleur;
            aChange = true;
        }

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
            CreerPeauSale();
            Appliquer();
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

            // La poussière de l'air, doucement (elle seule : rendu lent) ; la boue qui sèche.
            bool avantPoussiere = aChange;
            Empoussierer(Temps.MinutesEcoulees);
            if (aChange && !avantPoussiere) { aChange = false; poussiereChange = true; }
            bool humide = false;
            for (int i = 0; i < NombrePattes; i++) humide |= Secher(ref pattes[i], dt);
            humide |= Secher(ref corps, dt);
            for (int i = 0; i < mouille.Length; i++)
                if (mouille[i] > 0f)
                {
                    mouille[i] = Mathf.Max(0f, mouille[i] - dt / dureeSechageEau);
                    humide = true;
                }

            SuivreMorpho();
            bool vite = (aChange || humide) && Time.time >= prochainRendu;
            bool lent = poussiereChange && Time.time >= prochainRenduPoussiere;
            if (vite || lent)
            {
                prochainRendu = Time.time + 0.1f;
                prochainRenduPoussiere = Time.time + RenduPoussiere;
                aChange = false;
                poussiereChange = false;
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
            AppliquerPeau();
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

        // ───── La peau sale (le vrai modèle) ─────

        class PeauSale
        {
            public SkinnedMeshRenderer source, rendu;
            public Mesh mesh;
            public byte[] zones;
            // Ce que le jet a enlevé du sommet (0 à 1), son côté (X de repos), et ses triangles ; `salis` : la saleté s'y voit (ailleurs, pas besoin de l'arroser).
            public float[] laves, cotes;
            public bool[] salis, aLaver;
            public int[] triangles;
            public Color[] couleurs;
            public Bounds[] etendues;
            public readonly System.Collections.Generic.List<Vector3> sommets = new System.Collections.Generic.List<Vector3>();
            public int imageSommets = -1;
            // Le matériau de la boue, créé pour ce cheval (détruit avec lui, OnDestroy).
            public Material materiau;
        }
        PeauSale peau;
        float prochaineMorpho;

        // Ce que la salissure a créé pour ce cheval meurt avec lui : la copie du maillage de la peau, son matériau, les peintures des coques (motif de Pelage).
        void OnDestroy()
        {
            if (peau != null)
            {
                if (peau.mesh) Destroy(peau.mesh);
                if (peau.materiau) Destroy(peau.materiau);
            }
            foreach (var coque in coques)
                if (coque.peinture) Destroy(coque.peinture);
        }

        [Header("La boue sur la peau")]
        [Tooltip("Sous cette part de sa hauteur (tête comprise), un sommet est sur une patte ; au-dessus, sur le corps : sous le ventre.")]
        [SerializeField, Range(0.2f, 0.8f)] float hauteurPattes = 0.34f;
        [Tooltip("Jusqu'où la boue monte sur la patte (0 : au sabot, 1 : en haut de la patte).")]
        [SerializeField, Range(0f, 1f)] float hautBoue = 0.5f;

        // Le lavage se cale sur le vrai corps.
        public bool AvecPeau => peau != null;

        // Où est cette zone, dans le repère du cheval (la pose de repos) : la tête et l'encolure font partie du corps.
        public bool Etendue(int zone, out Bounds etendue)
        {
            etendue = default;
            if (peau == null) return false;
            etendue = peau.etendues[zone];
            return etendue.size.sqrMagnitude > 0f;
        }

        // Avant de laver un flanc : ce que le joueur doit nettoyer, c'est ce qui est sali et tourné vers ses yeux (le ventre, l'intérieur d'une patte, il ne les voit pas :
        // ils partent avec le reste). `cote` -1 ou 1 : ce flanc (ce qui est au milieu compte pour les deux).
        public void PreparerLavage(int zone, int cote, Vector3 oeil)
        {
            if (peau == null) return;
            normalesPeau.Clear();
            PeauAnimee.Sommets(peau.source, peau.sommets, normalesPeau);
            if (peau.aLaver == null) peau.aLaver = new bool[peau.zones.Length];
            for (int i = 0; i < peau.aLaver.Length; i++)
                peau.aLaver[i] = i < peau.sommets.Count && DansLaZone(i, zone) && peau.cotes[i] * cote >= -MilieuDuDos && peau.salis[i]
                                 && Vector3.Dot(normalesPeau[i], (oeil - peau.sommets[i]).normalized) > ToutJusteVisible;
        }

        readonly System.Collections.Generic.List<Vector3> normalesPeau = new System.Collections.Generic.List<Vector3>();
        const float ToutJusteVisible = 0.1f, LaveAssez = 0.8f;

        // La part lavée de ce que PreparerLavage a retenu (0 à 1).
        public float PartLavee()
        {
            if (peau == null || peau.aLaver == null) return 0f;
            int total = 0, laves = 0;
            for (int i = 0; i < peau.aLaver.Length; i++)
            {
                if (!peau.aLaver[i]) continue;
                total++;
                if (peau.laves[i] >= LaveAssez) laves++;
            }
            return total > 0 ? laves / (float)total : 1f;
        }

        bool DansLaZone(int sommet, int zone) => zone == ZoneEntiere || peau.zones[sommet] == zone;

        const float MilieuDuDos = 0.1f;
        // Le corps, à partir de cette hauteur (m au-dessus de son bas) : presque rien, pas besoin de l'arroser pour finir la partie.
        const float HauteurSalie = 0.45f;
        static readonly int IdRelief = Shader.PropertyToID("_BumpMap"), IdLustreBoue = Shader.PropertyToID("_Lustre");

        void CreerPeauSale()
        {
            SkinnedMeshRenderer source = null;
            foreach (var r in GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (r.name == "Corps" || (!source && r.name.StartsWith("Corps"))) source = r;
            var shader = Shader.Find("Ranch/BoueSommets");
            if (!source || !source.sharedMesh || !shader) return;
            if (!source.sharedMesh.isReadable)
            {
                Debug.LogWarning("Ranch : le maillage du cheval n'est pas lisible : pas de boue sur la peau.", this);
                return;
            }
            var mesh = Instantiate(source.sharedMesh);
            mesh.name = "Boue";
            var objet = new GameObject("Boue");
            objet.transform.SetParent(source.transform.parent, false);
            objet.transform.SetLocalPositionAndRotation(source.transform.localPosition, source.transform.localRotation);
            objet.transform.localScale = source.transform.localScale;
            var rendu = objet.AddComponent<SkinnedMeshRenderer>();
            rendu.sharedMesh = mesh;
            rendu.bones = source.bones;
            rendu.rootBone = source.rootBone;
            rendu.localBounds = source.localBounds;
            rendu.updateWhenOffscreen = source.updateWhenOffscreen;
            var materiau = new Material(shader);
            if (materiauCoque)
            {
                if (materiauCoque.HasProperty(IdRelief) && materiauCoque.GetTexture(IdRelief)) materiau.SetTexture(IdRelief, materiauCoque.GetTexture(IdRelief));
            }
            rendu.sharedMaterial = materiau;
            rendu.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rendu.receiveShadows = false;

            int n = mesh.vertexCount;
            peau = new PeauSale { source = source, rendu = rendu, mesh = mesh, materiau = materiau, zones = new byte[n], salis = new bool[n], laves = new float[n], cotes = new float[n],
                                  couleurs = new Color[n], triangles = mesh.triangles, etendues = new Bounds[ZoneEntiere + 1] };
            PeauAnimee.Sommets(source, peau.sommets, null);
            float bas = float.MaxValue, haut = float.MinValue;
            var locaux = new System.Collections.Generic.List<Vector3>(n);
            for (int i = 0; i < Mathf.Min(n, peau.sommets.Count); i++)
            {
                locaux.Add(transform.InverseTransformPoint(peau.sommets[i]));
                bas = Mathf.Min(bas, locaux[i].y);
                haut = Mathf.Max(haut, locaux[i].y);
            }
            float limite = Mathf.Lerp(bas, haut, hauteurPattes);
            var vues = new bool[ZoneEntiere + 1];
            for (int i = 0; i < locaux.Count; i++)
            {
                Vector3 v = locaux[i];
                bool patte = v.y < limite;
                int zone = patte ? (v.z >= 0f ? 0 : 2) + (v.x >= 0f ? 1 : 0) : NombrePattes;
                peau.zones[i] = (byte)zone;
                peau.cotes[i] = v.x;
                peau.salis[i] = v.y < limite + HauteurSalie;
                foreach (int z in new[] { zone, ZoneEntiere })
                {
                    if (vues[z]) peau.etendues[z].Encapsulate(v);
                    else peau.etendues[z] = new Bounds(v, Vector3.zero);
                    vues[z] = true;
                }
            }
            // La position de repos : la saleté y est accrochée (le corps n'a pas d'UV libres).
            mesh.SetUVs(3, locaux);
            materiau.SetFloat("_HautPattes", Mathf.Lerp(bas, limite, hautBoue));
            materiau.SetFloat("_BasCorps", limite);
        }

        void AppliquerPeau()
        {
            if (peau == null) return;
            // La couleur des sommets est lue telle quelle, en linéaire : sans la conversion, une terre sombre s'affiche beige.
            float humide = corps.humide;
            for (int i = 0; i < NombrePattes; i++) humide = Mathf.Max(humide, pattes[i].humide);
            peau.rendu.sharedMaterial.SetFloat(IdLustreBoue, Mathf.Lerp(0.05f, 0.55f, humide));
            // (2026-12-09) la couleur de chaque zone, calculée une fois (5 zones), plus pour chaque sommet ; alpha : le niveau de la zone
            for (int z = 0; z <= NombrePattes; z++)
            {
                var zone = z >= NombrePattes ? corps : pattes[z];
                float niveau = Mathf.Clamp01(niveauGele[z] >= 0f ? niveauGele[z] : zone.quantite);
                Color couleur = Color.Lerp(zone.couleur, zone.couleur * 0.7f, zone.humide).linear;
                couleur.a = niveau < 0.03f ? 0f : niveau;
                couleurZones[z] = couleur;
            }
            for (int i = 0; i < peau.couleurs.Length; i++)
            {
                // Le shader en fait son voile de poussière, et choisit où elle se pose.
                Color couleur = couleurZones[peau.zones[i]];
                couleur.a *= 1f - peau.laves[i];
                peau.couleurs[i] = couleur;
            }
            peau.mesh.colors = peau.couleurs;
        }

        // Le jet frappe la zone : il cherche le premier triangle de la peau qu'il touche (le maillage est en grandes facettes : un jet entre trois sommets doit compter), et
        // la boue part autour du point touché et sur ce triangle ; à la même profondeur, le dessous : une patte est fine, l'eau en fait le tour.
        bool NettoyerPeau(int zone, Vector3 origine, Vector3 direction, float rayon)
        {
            if (peau.imageSommets != Time.frameCount)
            {
                peau.imageSommets = Time.frameCount;
                PeauAnimee.Sommets(peau.source, peau.sommets, null);
            }
            var sommets = peau.sommets;
            if (sommets.Count != peau.zones.Length) return false;
            var tris = peau.triangles;
            float premier = float.MaxValue;
            int touche = -1;
            for (int k = 0; k < tris.Length; k += 3)
                if (Rencontre(origine, direction, sommets[tris[k]], sommets[tris[k + 1]], sommets[tris[k + 2]], out float t) && t < premier)
                {
                    premier = t;
                    touche = k;
                }
            if (touche < 0) return false;
            Vector3 point = origine + direction * premier;
            float portee = rayon * 1.6f;
            for (int i = 0; i < sommets.Count; i++)
            {
                if (!DansLaZone(i, zone)) continue;
                Vector3 v = sommets[i] - origine;
                float t = Vector3.Dot(v, direction);
                float d = (v - direction * t).magnitude;
                if (t > premier + EpaisseurLavee || d > portee) continue;
                peau.laves[i] = Mathf.Max(peau.laves[i], 1f - Mathf.Pow(d / portee, 4f));
            }
            for (int k = 0; k < 3; k++)
                if (DansLaZone(tris[touche + k], zone)) peau.laves[tris[touche + k]] = 1f;
            aChange = true;
            return true;
        }

        // Le rayon traverse ce triangle (Möller-Trumbore), à `t` de son départ.
        static bool Rencontre(Vector3 o, Vector3 d, Vector3 a, Vector3 b, Vector3 c, out float t)
        {
            t = 0f;
            Vector3 ab = b - a, ac = c - a, p = Vector3.Cross(d, ac);
            float det = Vector3.Dot(ab, p);
            if (Mathf.Abs(det) < 1e-7f) return false;
            float inverse = 1f / det;
            Vector3 s = o - a;
            float u = Vector3.Dot(s, p) * inverse;
            if (u < 0f || u > 1f) return false;
            Vector3 q = Vector3.Cross(s, ab);
            float v = Vector3.Dot(d, q) * inverse;
            if (v < 0f || u + v > 1f) return false;
            t = Vector3.Dot(ac, q) * inverse;
            return t > 0f;
        }

        const float EpaisseurLavee = 0.45f;

        // La copie suit la morphologie du cheval (ses formes).
        void SuivreMorpho()
        {
            if (peau == null || Time.time < prochaineMorpho) return;
            prochaineMorpho = Time.time + 0.5f;
            for (int i = 0; i < peau.mesh.blendShapeCount; i++) peau.rendu.SetBlendShapeWeight(i, peau.source.GetBlendShapeWeight(i));
        }

        // Une valeur changée dans l'inspecteur en Play se voit tout de suite.
        void OnValidate() => aChange = true;
    }
}
