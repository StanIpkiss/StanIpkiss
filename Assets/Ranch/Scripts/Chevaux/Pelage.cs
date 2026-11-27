using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Le pelage d'un cheval : plus ou moins emmêlé, partie par partie (l'encolure et la crinière, le dos, les flancs, la croupe et la queue). Rien à voir avec la saleté
    // (Salissure : la boue, la terre, la poussière, qu'on lave au tuyau) : un cheval bien lavé peut avoir le poil emmêlé, et il faut le laver avant de le brosser (trop sale, la brosse
    // ne passe pas : `saleteMaxPourBrosser`).
    // 0 : brossé, soyeux ; 1 : feutré, plein de nœuds. Ce qui l'emmêle (par minute de jeu) :
    //  - le temps (poils morts, mue), jusqu'à un plafond : un cheval qu'on oublie n'est pas hirsute pour autant ;
    //  - la paille et le foin du box, dans la crinière et la queue ;
    //  - la sueur, quand on le monte : sous la selle (dos, flancs), de plus en plus avec la vitesse ;
    //  - n'avoir jamais été soigné (un cheval sauvage).
    // La brosse (Brosse, mini-jeu LavageCheval) le démêle partie par partie. Voir Docs/Elevage.md.
    // Rendu : comme la boue de Salissure, des coques (ici une plaque sur chaque face du modèle, un peu au-dessus) avec une texture de touffes emmêlées dont le seuil de découpe suit
    // le niveau ; la brosse y perce des trous là où elle passe. Une plaque par face : brosser le dos ne démêle pas le flanc. Sans matériau (migration), il n'y a que la valeur.
    [RequireComponent(typeof(Cheval))]
    public class Pelage : MonoBehaviour
    {
        public const int Encolure = 0, Dos = 1, Flancs = 2, Croupe = 3, Zones = 4;
        public static readonly string[] Noms = { "l'encolure", "le dos", "les flancs", "la croupe" };

        [Header("Ce qui l'emmêle (par minute de jeu)")]
        [Tooltip("Poils morts, mue : partout, jusqu'à `plafondTemps`.")]
        [SerializeField, Min(0f)] float parMinute = 0.01f;
        [SerializeField, Range(0f, 1f)] float plafondTemps = 0.5f;
        [Tooltip("Paille et foin dans la crinière et la queue, quand il est dans un box (jusqu'à `plafondTemps`).")]
        [SerializeField, Min(0f)] float auBox = 0.01f;
        [Tooltip("Sueur sous la selle (dos, flancs), par minute à plein effort (6 m/s et plus).")]
        [SerializeField, Min(0f)] float sueur = 0.15f;

        [Header("Brosser")]
        [Tooltip("Sous cette valeur, la partie est brossée.")]
        [SerializeField, Range(0f, 0.5f)] float seuilBrosse = 0.1f;
        [Tooltip("Saleté du cheval (0 à 1) au-delà de laquelle on ne peut pas le brosser : il faut le laver d'abord. La poussière seule (0,45 au plus) ne gêne pas.")]
        [SerializeField, Range(0f, 1f)] float saleteMaxPourBrosser = 0.5f;

        [Header("Rendu")]
        [Tooltip("Matériau de départ des touffes (facultatif : sans lui, le jeu en crée un, URP Lit à découpe par seuil). La texture des touffes est toujours dessinée par le jeu.")]
        [SerializeField] Material materiauPoils;
        [Tooltip("Hauteur (m) des plaques au-dessus du modèle.")]
        [SerializeField, Min(0.001f)] float epaisseur = 0.012f;

        [Header("État (0 brossé, 1 feutré) : encolure, dos, flancs, croupe")]
        [SerializeField] float[] emmelement = new float[Zones];

        // Une plaque sur une face du modèle : sa zone, sa couleur, sa peinture (copie de la texture que la brosse perce).
        class Coque
        {
            public Renderer rendu;
            public int zone;
            public Color couleur;
            public Texture2D peinture;
            public Color32[] pixels;
            public float niveauPeinture;
            // La plaque, dans le repère de son conteneur : son centre, ses axes (u, v), sa normale (vers l'extérieur) et ses demi-dimensions (m).
            public Transform conteneur;
            public Vector3 centre, axeU, axeV, normale;
            public float demiU, demiV;
        }

        const int TaillePeinture = 128;

        Cheval cheval;
        Vector3 dernierePosition;
        bool hirsuteDonne, aChange = true, construit;
        float prochainRendu;
        readonly List<Coque> coques = new List<Coque>();
        // Pendant le brossage d'une zone : le niveau qu'on montre (-1 : celui du moment).
        readonly float[] niveauGele = { -1f, -1f, -1f, -1f };
        MaterialPropertyBlock bloc;
        Texture2D textureTouffes;
        Material materielPlaques;
        static Texture2D textureCommune;
        static Material materielCommun;

        static readonly int IdCouleur = Shader.PropertyToID("_BaseColor");
        static readonly int IdSeuil = Shader.PropertyToID("_Cutoff");
        static readonly int IdLustre = Shader.PropertyToID("_Smoothness");
        static readonly int IdTexture = Shader.PropertyToID("_BaseMap");

        // ───── Ce qu'on lit ─────

        public float Zone(int zone) => emmelement[zone];
        // Ce que montrent les mèches (PelageModele) : pendant le brossage de la zone, son niveau du début (elles ne partent que sous la brosse).
        public float ZoneAffichee(int zone) => niveauGele[zone] >= 0f ? niveauGele[zone] : emmelement[zone];
        public bool Brossee(int zone) => emmelement[zone] <= seuilBrosse;

        public bool TouteBrossee
        {
            get
            {
                for (int i = 0; i < Zones; i++)
                    if (!Brossee(i)) return false;
                return true;
            }
        }

        // Trop sale pour être brossé : il faut d'abord le laver.
        public bool TropSale => cheval && cheval.Salissure != null && cheval.Salissure.Salete > saleteMaxPourBrosser;

        // ───── Brosser ─────

        // La partie descend à cette valeur (elle ne remonte pas ici).
        // La sauvegarde : le niveau tel quel (il peut monter).
        public void Restaurer(int zone, float valeur)
        {
            emmelement[zone] = Mathf.Clamp01(valeur);
            aChange = true;
        }

        public void Fixer(int zone, float valeur)
        {
            if (valeur >= emmelement[zone]) return;
            emmelement[zone] = Mathf.Max(0f, valeur);
            aChange = true;
        }

        // Début du brossage d'une partie : les touffes qu'on voit sont figées à leur niveau d'avant (elles s'effacent là où la brosse passe, pas partout à la fois).
        public void Geler(int zone)
        {
            Construire();
            rapportFait = false;
            // Déjà figée (son premier côté vient d'être brossé) : elle garde le niveau du tout début.
            if (niveauGele[zone] < 0f) niveauGele[zone] = emmelement[zone];
            foreach (var coque in coques)
                if (coque.zone == zone) Repeindre(coque);
            aChange = true;
        }

        // Fin du brossage de cette partie : les touffes s'affichent de nouveau selon l'emmêlement (les trous restent tant qu'il n'a pas repris).
        public void Degeler(int zone)
        {
            niveauGele[zone] = -1f;
            foreach (var coque in coques)
                if (coque.zone == zone) coque.niveauPeinture = emmelement[zone];
            aChange = true;
        }

        // La brosse (rayon origine → direction, en monde) frotte cette partie : le rayon traverse la plaque de touffes la plus proche tournée vers lui (un plan : son point d'entrée donne
        // la place dans la texture), et un trou de rayon « rayon » (m) s'y ouvre. Vrai si une plaque est touchée.
        public bool Brosser(int zone, Vector3 origine, Vector3 direction, float rayon)
        {
            // Le modèle animé n'a pas de plaques : ses mèches se couchent sous la brosse (PelageModele.Coucher).
            if (coques.Count == 0) return false;
            if (!textureTouffes || !textureTouffes.isReadable)
            {
                Rapport("la texture des touffes n'est pas lisible");
                return false;
            }
            Coque touchee = null;
            int candidates = 0, face = 0;
            float plusProche = float.MaxValue;
            Vector2 uv = default;
            foreach (var coque in coques)
            {
                if (coque.zone != zone || !coque.rendu.enabled) continue;
                candidates++;
                Vector3 o = coque.conteneur.InverseTransformPoint(origine), d = coque.conteneur.InverseTransformDirection(direction).normalized;
                float vers = Vector3.Dot(d, coque.normale);
                if (vers >= -1e-4f) continue;
                face++;
                float s = Vector3.Dot(coque.centre - o, coque.normale) / vers;
                if (s <= 0f || s >= plusProche) continue;
                Vector3 point = o + d * s - coque.centre;
                float a = Vector3.Dot(point, coque.axeU) / (2f * coque.demiU) + 0.5f, b = Vector3.Dot(point, coque.axeV) / (2f * coque.demiV) + 0.5f;
                if (a < 0f || a > 1f || b < 0f || b > 1f) continue;
                plusProche = s;
                touchee = coque;
                uv = new Vector2(a, b);
            }
            if (touchee == null)
            {
                Rapport($"le rayon ne traverse aucune plaque (zone {zone} : {candidates} plaques visibles, {face} tournées vers le rayon)");
                return false;
            }
            if (!rapportFait) Rapport($"un trou est percé (zone {zone}, uv {uv}, rayon {rayon} m, plaque de {touchee.demiU * 2f} x {touchee.demiV * 2f} m)");
            Percer(touchee, uv, rayon);
            aChange = true;
            prochainRendu = 0f;
            return true;
        }

        // Un seul message par brossage de partie (dans la Console, en jaune) : ce que fait la brosse, pour comprendre quand rien ne s'efface.
        bool rapportFait;

        void Rapport(string message)
        {
            if (rapportFait) return;
            rapportFait = true;
            Debug.LogWarning($"Ranch, brossage ({name}) : {message}.");
        }

        // Un trou dans la peinture de la plaque (copie de la texture), centré en « uv », de rayon « rayon » (m) : franc au centre, doux au bord.
        void Percer(Coque coque, Vector2 uv, float rayon)
        {
            if (!coque.peinture)
            {
                coque.peinture = new Texture2D(TaillePeinture, TaillePeinture, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Peinture des touffes" };
                coque.pixels = new Color32[TaillePeinture * TaillePeinture];
                for (int y = 0; y < TaillePeinture; y++)
                    for (int x = 0; x < TaillePeinture; x++)
                        coque.pixels[y * TaillePeinture + x] = textureTouffes.GetPixelBilinear((x + 0.5f) / TaillePeinture, (y + 0.5f) / TaillePeinture);
            }
            // Le rayon en texels, sur chaque axe (la plaque n'est pas carrée : le trou est rond sur le cheval).
            float rx = rayon / (2f * coque.demiU) * TaillePeinture, ry = rayon / (2f * coque.demiV) * TaillePeinture;
            float cx = uv.x * TaillePeinture, cy = uv.y * TaillePeinture;
            int x0 = Mathf.Max(0, Mathf.FloorToInt(cx - rx)), x1 = Mathf.Min(TaillePeinture - 1, Mathf.CeilToInt(cx + rx));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(cy - ry)), y1 = Mathf.Min(TaillePeinture - 1, Mathf.CeilToInt(cy + ry));
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float nx = (x + 0.5f - cx) / rx, ny = (y + 0.5f - cy) / ry;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    if (r >= 1f) continue;
                    var pixel = coque.pixels[y * TaillePeinture + x];
                    pixel.a = (byte)(pixel.a * Mathf.SmoothStep(0.45f, 1f, r));
                    coque.pixels[y * TaillePeinture + x] = pixel;
                }
            coque.peinture.SetPixels32(coque.pixels);
            coque.peinture.Apply(false);
        }

        // Un cheval qu'on n'a jamais soigné : le poil est feutré partout (une seule fois).
        public void Hirsute()
        {
            if (hirsuteDonne) return;
            hirsuteDonne = true;
            for (int i = 0; i < Zones; i++) emmelement[i] = Mathf.Max(emmelement[i], Random.Range(0.6f, 1f));
            aChange = true;
        }

        // ───── Vie ─────

        void Awake()
        {
            cheval = GetComponent<Cheval>();
            if (emmelement == null || emmelement.Length != Zones) emmelement = new float[Zones];
            // Le modèle animé a besoin de PelageModele pour montrer le poil (nuances de la robe non brossée, mèches qui partent au brossage) : posé ici
            // s'il manque (migration « Cheval : pelage non brossé » pas passée : la robe restait unie, Benjamin : « il n'y a pas la robe avec les taches »).
            var anime = transform.Find("ModeleAnime");
            if (anime && !anime.GetComponentInChildren<PelageModele>(true) && anime.GetComponentInChildren<SkinnedMeshRenderer>(true))
                anime.gameObject.AddComponent<PelageModele>();
            Construire();
        }

        void Start() => dernierePosition = transform.position;

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || cheval.Sauvage) return;
            float minutes = Temps.MinutesEcoulees;
            Vector3 position = transform.position;
            float vitesse = (position - dernierePosition).magnitude / dt;
            dernierePosition = position;

            for (int i = 0; i < Zones; i++) Ajouter(i, parMinute * minutes, plafondTemps);
            if (BoxCheval.Contenant(position))
            {
                Ajouter(Encolure, auBox * minutes, plafondTemps);
                Ajouter(Croupe, auBox * minutes, plafondTemps);
            }
            if (cheval.EnSelle)
            {
                float effort = Mathf.Clamp01(vitesse / 6f) * sueur * minutes;
                Ajouter(Dos, effort, 1f);
                Ajouter(Flancs, effort, 1f);
            }

            if (aChange && Time.time >= prochainRendu)
            {
                prochainRendu = Time.time + 0.2f;
                aChange = false;
                Appliquer();
            }
        }

        // Plus emmêlé, mais jamais au-delà du plafond (ce qui l'est déjà davantage ne baisse pas).
        void Ajouter(int zone, float quantite, float plafond)
        {
            if (quantite <= 0f) return;
            float apres = Mathf.Max(emmelement[zone], Mathf.Min(plafond, emmelement[zone] + quantite));
            if (apres == emmelement[zone]) return;
            emmelement[zone] = apres;
            aChange = true;
        }

        // ───── Rendu ─────

        void Construire()
        {
            if (construit) return;
            construit = true;
            var modele = transform.Find("Modele");
            if (!modele) return;
            // La texture et le matériau sont dessinés par le jeu (une fois pour tous les chevaux) : il n'y a rien à poser dans l'éditeur.
            textureTouffes = TextureDesTouffes();
            materielPlaques = MaterielDesPlaques(materiauPoils, textureTouffes);
            bloc = new MaterialPropertyBlock();
            // Le corps : le dessus est le dos, les côtés sont les flancs ; la croupe, le poitrail et l'encolure sur leurs côtés (et le dessus de la croupe et du poitrail).
            AjouterFaces(modele.Find("Corps"), (Vector3.up, Dos), (Vector3.right, Flancs), (Vector3.left, Flancs));
            AjouterFaces(modele.Find("Croupe"), (Vector3.up, Croupe), (Vector3.right, Croupe), (Vector3.left, Croupe));
            AjouterFaces(modele.Find("Poitrail"), (Vector3.up, Encolure), (Vector3.right, Encolure), (Vector3.left, Encolure));
            AjouterFaces(modele.Find("Cou/Encolure"), (Vector3.right, Encolure), (Vector3.left, Encolure));
            Appliquer();
        }

        // Une plaque sur chaque face demandée du morceau (cube) : même repère que lui (mètres), un peu au-dessus de la face.
        void AjouterFaces(Transform source, params (Vector3 normale, int zone)[] faces)
        {
            if (!source || !source.GetComponent<MeshFilter>()) return;
            var sourceRendu = source.GetComponent<Renderer>();
            if (sourceRendu && !sourceRendu.enabled) return;   // morceau caché (cheval en cubes remplacé par le modèle animé) : pas de plaques de poils dans le vide
            var materiauSource = sourceRendu ? sourceRendu.sharedMaterial : null;
            Color couleur = materiauSource && materiauSource.HasProperty(IdCouleur) ? materiauSource.GetColor(IdCouleur) : new Color(0.45f, 0.26f, 0.14f);
            Vector3 taille = source.localScale;
            foreach (var (normale, zone) in faces)
            {
                Vector3 u = Mathf.Abs(normale.x) > 0.5f ? Vector3.up : Vector3.right;
                Vector3 v = Vector3.Cross(normale, u);
                float su = Mathf.Abs(Vector3.Dot(u, taille)) * 0.5f, sv = Mathf.Abs(Vector3.Dot(v, taille)) * 0.5f;
                Vector3 centre = normale * (0.5f * Mathf.Abs(Vector3.Dot(normale, taille)) + epaisseur);
                var maillage = new Mesh { name = "Plaque de poils" };
                maillage.vertices = new[] { centre - u * su - v * sv, centre + u * su - v * sv, centre + u * su + v * sv, centre - u * su + v * sv };
                maillage.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f) };
                maillage.normals = new[] { normale, normale, normale, normale };
                // Le sens des triangles : vers l'extérieur de la face.
                bool direct = Vector3.Dot(Vector3.Cross(maillage.vertices[1] - maillage.vertices[0], maillage.vertices[2] - maillage.vertices[0]), normale) > 0f;
                maillage.triangles = direct ? new[] { 0, 1, 2, 0, 2, 3 } : new[] { 0, 2, 1, 0, 3, 2 };
                maillage.RecalculateBounds();
                var objet = new GameObject("Poils");
                objet.transform.SetParent(source.parent, false);
                objet.transform.SetLocalPositionAndRotation(source.localPosition, source.localRotation);
                objet.AddComponent<MeshFilter>().sharedMesh = maillage;
                var rendu = objet.AddComponent<MeshRenderer>();
                rendu.sharedMaterial = materielPlaques;
                rendu.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                rendu.receiveShadows = false;
                rendu.enabled = false;
                coques.Add(new Coque { rendu = rendu, zone = zone, couleur = couleur, conteneur = objet.transform, centre = centre, axeU = u, axeV = v, normale = normale, demiU = su, demiV = sv });
            }
        }

        // Les trous d'une plaque sont rebouchés (la texture d'origine revient).
        void Repeindre(Coque coque)
        {
            if (coque.peinture) Destroy(coque.peinture);
            coque.peinture = null;
            coque.pixels = null;
        }

        void Appliquer()
        {
            if (coques.Count == 0) return;
            if (bloc == null) bloc = new MaterialPropertyBlock();
            foreach (var coque in coques)
            {
                float niveau = niveauGele[coque.zone] >= 0f ? niveauGele[coque.zone] : emmelement[coque.zone];
                // Le pelage s'est emmêlé davantage depuis le brossage : les trous ne tiennent plus.
                if (niveauGele[coque.zone] < 0f && coque.peinture && niveau > coque.niveauPeinture + 0.2f) Repeindre(coque);
                bool visible = niveau > 0.05f;
                if (coque.rendu.enabled != visible) coque.rendu.enabled = visible;
                if (!visible) continue;
                // Des touffes plus claires et plus sombres que la robe, mates : la texture module la couleur.
                Color couleur = coque.couleur * 1.6f;
                couleur.a = 1f;
                coque.rendu.GetPropertyBlock(bloc);
                bloc.SetFloat(IdSeuil, 1f - niveau);
                bloc.SetColor(IdCouleur, couleur);
                bloc.SetFloat(IdLustre, 0.02f);
                if (coque.peinture) bloc.SetTexture(IdTexture, coque.peinture);
                else if (textureTouffes) bloc.SetTexture(IdTexture, textureTouffes);
                coque.rendu.SetPropertyBlock(bloc);
            }
        }

        void OnDestroy()
        {
            foreach (var coque in coques)
            {
                if (coque.peinture) Destroy(coque.peinture);
                if (coque.rendu && coque.rendu.TryGetComponent<MeshFilter>(out var filtre) && filtre.sharedMesh) Destroy(filtre.sharedMesh);
            }
        }

        // ───── La texture et le matériau des touffes (dessinés par le jeu) ─────

        // 256 × 256 : des traînées de poil feutré, allongées dans le sens du corps, qui se chevauchent, les unes sombres et les autres claires (du bon contraste avec la robe). Le gris du pixel module
        // la couleur de la robe ; l'alpha est le « seuil » de la traînée (doux sur ses bords, qui partent les premiers) : le matériau découpe tout ce qui est sous le seuil de coupe, et ce seuil
        // descend quand le pelage s'emmêle. Hors des traînées, l'alpha est 0 (rien). Lisible par le jeu : la brosse y perce des trous.
        static Texture2D TextureDesTouffes()
        {
            if (textureCommune) return textureCommune;
            const int T = 256;
            var hasard = new System.Random(3141);
            float Tirage() => (float)hasard.NextDouble();
            var alpha = new float[T * T];
            var gris = new float[T * T];
            for (int k = 0; k < 340; k++)
            {
                float cx = Tirage() * T, cy = Tirage() * T;
                float angle = (Tirage() - 0.5f) * 0.7f;
                float longueur = 24f + Tirage() * 56f, largeur = 2.2f + Tirage() * 3.6f;
                float seuil = 0.25f + Tirage() * 0.72f;
                // Sombres ou claires : jamais entre les deux (sinon on ne les distingue pas de la robe).
                float teinte = Tirage() < 0.5f ? 0.28f + Tirage() * 0.15f : 0.85f + Tirage() * 0.15f;
                Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)), nor = new Vector2(-dir.y, dir.x);
                int marge = Mathf.CeilToInt(longueur * 0.5f + largeur + 2f);
                for (int dy = -marge; dy <= marge; dy++)
                    for (int dx = -marge; dx <= marge; dx++)
                    {
                        float along = (dx * dir.x + dy * dir.y) / (longueur * 0.5f), across = (dx * nor.x + dy * nor.y) / largeur;
                        float forme = 1f - (along * along * 0.55f + across * across);
                        if (forme <= 0f) continue;
                        int x = Mathf.RoundToInt(cx + dx), y = Mathf.RoundToInt(cy + dy);
                        if (x < 0 || y < 0 || x >= T || y >= T) continue;
                        int i = y * T + x;
                        float a = seuil * Mathf.Clamp01(forme * 1.6f);
                        if (a <= alpha[i]) continue;
                        alpha[i] = a;
                        gris[i] = teinte;
                    }
            }
            var pixels = new Color32[T * T];
            for (int i = 0; i < pixels.Length; i++)
            {
                byte g = (byte)((alpha[i] > 0f ? gris[i] : 0.5f) * 255f);
                pixels[i] = new Color32(g, g, g, (byte)(alpha[i] * 0.97f * 255f));
            }
            textureCommune = new Texture2D(T, T, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, name = "Touffes emmêlées" };
            textureCommune.SetPixels32(pixels);
            textureCommune.Apply(true, false);
            return textureCommune;
        }

        // Le matériau des plaques : URP Lit à deux faces, découpe par seuil (le seuil et la couleur sont posés par plaque), mat.
        static Material MaterielDesPlaques(Material depart, Texture2D texture)
        {
            if (materielCommun) return materielCommun;
            Material materiau;
            if (depart) materiau = new Material(depart);
            else
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                if (!shader) shader = Shader.Find("Standard");
                materiau = new Material(shader);
            }
            materiau.name = "Touffes emmêlées";
            materiau.SetFloat("_Cull", 0f);
            materiau.SetFloat("_AlphaClip", 1f);
            materiau.SetFloat("_Cutoff", 0.5f);
            materiau.EnableKeyword("_ALPHATEST_ON");
            materiau.SetOverrideTag("RenderType", "TransparentCutout");
            materiau.renderQueue = 2450;
            materiau.SetFloat("_Smoothness", 0.02f);
            materiau.SetFloat("_Metallic", 0f);
            materiau.SetTexture("_BaseMap", texture);
            materiau.mainTexture = texture;
            return materielCommun = materiau;
        }

        // Une valeur changée dans l'inspecteur en Play se voit tout de suite.
        void OnValidate() => aChange = true;

        // Pour essayer (menu du composant dans l'inspecteur, en Play).
        [ContextMenu("Tout emmêler")]
        void ToutEmmeler()
        {
            for (int i = 0; i < Zones; i++) emmelement[i] = 1f;
            aChange = true;
        }

        [ContextMenu("Tout brosser")]
        void ToutBrosser()
        {
            for (int i = 0; i < Zones; i++) emmelement[i] = 0f;
            aChange = true;
        }
    }
}
