using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Le pelage non brossé sur le modèle animé du cheval (prefab Chevaux/ChevalModele). Lit l'état de `Pelage` (sur le prefab `Cheval`,
    // un parent : 0 brossé, 1 feutré, par zone : encolure, dos, flancs, croupe) et le donne au shader Ranch/CouleurSommets du corps et des
    // mèches (`_AvecTeinte`, `_DesordreZones`, `_DesordreMeches`) : le corps prend ses nuances de roux non brossées, les mèches apparaissent.
    // Sans `Pelage` (le modèle posé seul), `desordreSeul`.
    // Au brossage (LavageCheval, mode brosse) : pendant qu'une partie se brosse, le corps et les mèches gardent le désordre du début (Pelage.Geler) et
    // ne changent que là où passe la brosse (`Coucher`) : chaque mèche se couche et rentre dans la peau, un peu de poussière monte, et le corps
    // perd ses nuances non brossées sous la brosse (l'alpha de ses couleurs de sommets, sur une copie de son maillage). L'avancement d'une partie,
    // c'est la part des mèches qu'on voyait (de l'œil du joueur) qui sont couchées. Les mèches couchées et le corps brossé reviennent quand le poil
    // s'emmêle de nouveau (`repousse`).
    // Le FBX doit être lisible (Read/Write à l'import) : sinon, pas de mèches couchées ni de contact, le reste marche.
    public class PelageModele : MonoBehaviour
    {
        [Tooltip("Sans Pelage dans les parents (modèle posé seul) : le désordre de chaque zone (encolure, dos, flancs, croupe), 0 brossé, 1 non brossé.")]
        [SerializeField] Vector4 desordreSeul = Vector4.one;
        [Tooltip("Multiplie l'emmêlement de Pelage avant de le donner au shader (1 : feutré = toutes les mèches).")]
        [SerializeField, Min(0f)] float gain = 1f;

        [Header("Brossage : les mèches sous la brosse")]
        [Tooltip("Secondes pour qu'une mèche touchée par la brosse se couche et rentre dans la peau.")]
        [SerializeField, Min(0.05f)] float dureeCouche = 0.35f;
        [Tooltip("Ce qui reste de la longueur d'une mèche couchée (0 : ramenée à sa racine, 1 : entière).")]
        [SerializeField, Range(0f, 1f)] float longueurCouchee = 0.4f;
        [Tooltip("De combien une mèche couchée s'enfonce sous la peau, en part de sa longueur.")]
        [SerializeField, Range(0f, 1f)] float enfoncement = 0.3f;
        [Header("Brossage : un peu de poussière")]
        [Tooltip("Chance (0 à 1) qu'une mèche couchée qu'on voyait fasse monter une bouffée de poussière (0 : pas de poussière).")]
        [SerializeField, Range(0f, 1f)] float poussiereParMeche = 0.35f;
        [Tooltip("Opacité d'une bouffée (très léger : 0,1 à 0,2).")]
        [SerializeField, Range(0f, 1f)] float opacitePoussiere = 0.14f;
        [SerializeField] Color couleurPoussiere = new Color(0.82f, 0.74f, 0.62f);
        [Tooltip("Taille (m) d'une bouffée au départ : entre ces deux valeurs (elle grossit ensuite jusqu'à ×2,2).")]
        [SerializeField] Vector2 taillePoussiere = new Vector2(0.04f, 0.08f);
        [Tooltip("Matériau des bouffées (facultatif : vide, le jeu en crée un, URP Particles/Unlit transparent).")]
        [SerializeField] Material materiauPoussiere;
        [Header("Brossage : repousse")]
        [Tooltip("Quand le poil d'une zone s'est emmêlé de nouveau de cette quantité depuis le brossage, ses mèches couchées se relèvent.")]
        [SerializeField, Range(0.02f, 0.5f)] float repousse = 0.15f;

        static readonly int IdAvecTeinte = Shader.PropertyToID("_AvecTeinte");
        static readonly int IdDesordre = Shader.PropertyToID("_DesordreZones");
        static readonly int IdDesordreMeches = Shader.PropertyToID("_DesordreMeches");

        Pelage pelage;
        Renderer[] rendus;
        MaterialPropertyBlock bloc;
        Vector4 dernier = new Vector4(-1, -1, -1, -1), dernierMeches = new Vector4(-1, -1, -1, -1);

        public Vector4 Desordre { get; private set; }
        public Vector4 DesordreMeches { get; private set; }

        // Un autre pelage du modèle (Pelage_LOD1, le pelage allégé) : ses mèches se couchent avec celles du pelage complet, aux mêmes endroits. Sans LODGroup
        // (migration pas passée), les deux sont dessinés l'un sur l'autre : seules celles du complet se couchaient, et rien ne semblait partir avant la fin.
        class AutrePelage
        {
            public SkinnedMeshRenderer peau;
            public MechesPelage meches;
            public Mesh maillage;
            public Vector3[] travail;
            public float[] couche;
            public readonly List<int> enCours = new List<int>();
            Matrix4x4[] matrices;
            int image = -1;

            public Vector3 Racine(int m)
            {
                if (image != Time.frameCount)
                {
                    image = Time.frameCount;
                    MechesPelage.Matrices(peau, maillage.bindposes, ref matrices);
                }
                return MechesPelage.Placer(meches.racines[m], meches.poids[m], matrices);
            }
        }

        readonly List<AutrePelage> autres = new List<AutrePelage>();

        // Les mèches (LOD0) : leur maillage à ce cheval (copie : on en couche les sommets), l'état de chacune.
        SkinnedMeshRenderer peauMeches, peauCorps;
        MechesPelage meches;
        Mesh maillageMeches;
        Vector3[] travail;
        float[] couche;                   // 0 debout, 1 couchée
        readonly List<int> enCours = new List<int>();
        readonly int[] couchees = new int[Pelage.Zones];
        readonly bool[] touchee = new bool[Pelage.Zones];
        readonly float[] niveauAuBrossage = { 1f, 1f, 1f, 1f };
        Matrix4x4[] matricesMeches, matricesCorps;
        int imageMatricesMeches = -1;
        // Le corps, pour trouver où la brosse touche la peau, et sa copie dont on éclaircit les nuances sous la brosse (alpha des couleurs de sommets).
        Vector3[] corpsRepos, corpsMonde;
        BoneWeight[] corpsPoids;
        int[] corpsTriangles, corpsZones;
        int imageCorps = -1;
        Mesh maillageCorps;
        Color[] corpsCouleurs;
        float[] corpsAlpha, corpsBrosse;
        readonly List<int> corpsEnCours = new List<int>();
        // La partie qu'on brosse : les mèches qu'on y voit (de l'œil du joueur).
        readonly List<int> partie = new List<int>();
        readonly List<Vector3> racinesPartie = new List<Vector3>();
        bool prepare;
        ParticleSystem poussiere;

        public bool MechesLisibles => Preparer() && meches != null;
        public int MechesCouchees(int zone) => couchees[zone];
        public int MechesEnCours => enCours.Count;
        public int MechesDeLaPartie => partie.Count;
        // Le banc : les alphas des couleurs du corps dans le FBX (min, max) : 1 attendu, le shader en multiplie les nuances non brossées.
        public Vector2 AlphaCorpsOrigine { get; private set; }
        public int SommetsCorpsBrosses { get; private set; }

        void Awake()
        {
            pelage = GetComponentInParent<Pelage>();
            var tous = GetComponentsInChildren<SkinnedMeshRenderer>(true);
            rendus = System.Array.FindAll(tous, r => r.name == "Corps" || r.name.StartsWith("Pelage"));
            bloc = new MaterialPropertyBlock();
            foreach (var r in tous)
            {
                if (r.name == "Pelage") peauMeches = r;
                else if (r.name == "Corps") peauCorps = r;
            }
        }

        void LateUpdate()
        {
            // d : l'état du pelage (il décide quand les mèches couchées se relèvent) ; dm : ce qu'on montre (le corps et les mèches), figé pendant le brossage d'une partie.
            Vector4 d = desordreSeul, dm = desordreSeul;
            if (pelage)
            {
                d = new Vector4(pelage.Zone(Pelage.Encolure), pelage.Zone(Pelage.Dos), pelage.Zone(Pelage.Flancs), pelage.Zone(Pelage.Croupe)) * gain;
                dm = new Vector4(pelage.ZoneAffichee(Pelage.Encolure), pelage.ZoneAffichee(Pelage.Dos), pelage.ZoneAffichee(Pelage.Flancs), pelage.ZoneAffichee(Pelage.Croupe)) * gain;
            }
            d = Vector4.Min(Vector4.Max(d, Vector4.zero), Vector4.one);
            dm = Vector4.Min(Vector4.Max(dm, Vector4.zero), Vector4.one);
            Desordre = d;
            DesordreMeches = dm;
            if ((d - dernier).sqrMagnitude >= 1e-6f || (dm - dernierMeches).sqrMagnitude >= 1e-6f)
            {
                dernier = d;
                dernierMeches = dm;
                foreach (var r in rendus)
                {
                    r.GetPropertyBlock(bloc);
                    bloc.SetFloat(IdAvecTeinte, 1f);
                    bloc.SetVector(IdDesordre, dm);
                    bloc.SetVector(IdDesordreMeches, dm);
                    r.SetPropertyBlock(bloc);
                }
            }
            if (meches != null)
            {
                Repousser(d);
                Animer();
            }
        }

        // ───── Préparer (une fois, au premier brossage) ─────

        bool Preparer()
        {
            if (prepare) return meches != null;
            prepare = true;
            if (!peauMeches || !peauCorps) return false;
            meches = MechesPelage.De(peauMeches.sharedMesh);
            var corps = peauCorps.sharedMesh;
            if (meches == null || !corps.isReadable)
            {
                meches = null;
                Debug.LogWarning($"Ranch, pelage ({name}) : le maillage du cheval n'est pas lisible (Read/Write coupé à l'import de Cheval.fbx) : les mèches ne se couchent pas sous la brosse.");
                return false;
            }
            // Une copie du maillage des mèches pour ce cheval : on en couche les sommets sans toucher aux autres chevaux.
            maillageMeches = Instantiate(peauMeches.sharedMesh);
            maillageMeches.name = peauMeches.sharedMesh.name + " (brossé)";
            maillageMeches.MarkDynamic();
            peauMeches.sharedMesh = maillageMeches;
            travail = (Vector3[])meches.positions.Clone();
            couche = new float[meches.Nombre];
            foreach (var r in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (r == peauMeches || !r.name.StartsWith("Pelage")) continue;
                var autresMeches = MechesPelage.De(r.sharedMesh);
                if (autresMeches == null) continue;
                var autre = new AutrePelage { peau = r, meches = autresMeches, maillage = Instantiate(r.sharedMesh), travail = (Vector3[])autresMeches.positions.Clone(), couche = new float[autresMeches.Nombre] };
                autre.maillage.name = r.sharedMesh.name + " (brossé)";
                autre.maillage.MarkDynamic();
                r.sharedMesh = autre.maillage;
                autres.Add(autre);
            }
            corpsRepos = corps.vertices;
            corpsPoids = corps.boneWeights;
            corpsTriangles = corps.triangles;
            corpsMonde = new Vector3[corpsRepos.Length];
            // Le corps : une copie à ce cheval, dont l'alpha des couleurs de sommets dit « non brossé » (1) ou « brossé » (0) ; sa zone est dans UV1.y.
            var uv1 = new List<Vector2>();
            corps.GetUVs(1, uv1);
            corpsCouleurs = corps.colors;
            if (corpsCouleurs.Length == corpsRepos.Length && uv1.Count == corpsRepos.Length)
            {
                maillageCorps = Instantiate(corps);
                maillageCorps.name = corps.name + " (brossé)";
                peauCorps.sharedMesh = maillageCorps;
                corpsZones = new int[corpsRepos.Length];
                corpsAlpha = new float[corpsRepos.Length];
                corpsBrosse = new float[corpsRepos.Length];
                float amin = 1f, amax = 0f;
                for (int i = 0; i < corpsRepos.Length; i++)
                {
                    corpsZones[i] = Mathf.Clamp(Mathf.RoundToInt(uv1[i].y), 0, Pelage.Zones - 1);
                    corpsAlpha[i] = corpsCouleurs[i].a;
                    amin = Mathf.Min(amin, corpsAlpha[i]);
                    amax = Mathf.Max(amax, corpsAlpha[i]);
                }
                AlphaCorpsOrigine = new Vector2(amin, amax);
            }
            else corpsCouleurs = null;
            return true;
        }

        void OnDestroy()
        {
            if (maillageMeches) Destroy(maillageMeches);
            foreach (var autre in autres)
                if (autre.maillage) Destroy(autre.maillage);
            if (maillageCorps) Destroy(maillageCorps);
        }

        // Les racines des mèches dans le monde (une fois par image).
        Vector3 Racine(int m)
        {
            if (imageMatricesMeches != Time.frameCount)
            {
                imageMatricesMeches = Time.frameCount;
                MechesPelage.Matrices(peauMeches, maillageMeches.bindposes, ref matricesMeches);
            }
            return MechesPelage.Placer(meches.racines[m], meches.poids[m], matricesMeches);
        }

        // ───── Où est la peau ─────

        // Le corps tel qu'il est posé à cette image (une fois par image).
        void CorpsDuMoment()
        {
            if (imageCorps == Time.frameCount) return;
            imageCorps = Time.frameCount;
            MechesPelage.Matrices(peauCorps, peauCorps.sharedMesh.bindposes, ref matricesCorps);
            for (int i = 0; i < corpsRepos.Length; i++) corpsMonde[i] = MechesPelage.Placer(corpsRepos[i], corpsPoids[i], matricesCorps);
        }

        // Le rayon (monde) touche-t-il la peau du corps ? Le point le plus proche, et la normale de la facette (vers le rayon).
        public bool Contact(Vector3 origine, Vector3 direction, float distanceMax, out Vector3 point, out Vector3 normale)
        {
            point = normale = default;
            if (!Preparer()) return false;
            CorpsDuMoment();
            direction.Normalize();
            float meilleur = distanceMax;
            bool touche = false;
            for (int t = 0; t < corpsTriangles.Length; t += 3)
            {
                Vector3 a = corpsMonde[corpsTriangles[t]], b = corpsMonde[corpsTriangles[t + 1]], c = corpsMonde[corpsTriangles[t + 2]];
                // Möller-Trumbore, des deux côtés.
                Vector3 ab = b - a, ac = c - a, p = Vector3.Cross(direction, ac);
                float det = Vector3.Dot(ab, p);
                if (Mathf.Abs(det) < 1e-9f) continue;
                float inv = 1f / det;
                Vector3 s = origine - a;
                float u = Vector3.Dot(s, p) * inv;
                if (u < 0f || u > 1f) continue;
                Vector3 q = Vector3.Cross(s, ab);
                float v = Vector3.Dot(direction, q) * inv;
                if (v < 0f || u + v > 1f) continue;
                float d = Vector3.Dot(ac, q) * inv;
                if (d <= 0f || d >= meilleur) continue;
                meilleur = d;
                touche = true;
                normale = Vector3.Cross(ab, ac).normalized;
            }
            if (!touche) return false;
            if (Vector3.Dot(normale, direction) > 0f) normale = -normale;
            point = origine + direction * meilleur;
            return true;
        }

        // Le début d'une partie : les mèches de cette zone qu'on voit de l'œil du joueur (elles se voient : tirage sous le désordre ; tournées vers
        // lui ; rien du corps entre elles et lui). L'avancement se compte sur elles. Rend leurs racines (monde) ; vide sans mèches lisibles.
        public IReadOnlyList<Vector3> CommencerPartie(int zone, Vector3 oeil)
        {
            partie.Clear();
            racinesPartie.Clear();
            if (!Preparer()) return racinesPartie;
            float seuil = pelage ? pelage.ZoneAffichee(zone) * gain : desordreSeul[zone];
            for (int m = 0; m < meches.Nombre; m++)
            {
                if (meches.zones[m] != zone || meches.tirages[m] >= seuil || couche[m] > 0f) continue;
                Vector3 racine = Racine(m), vers = racine - oeil;
                if (Vector3.Dot(MechesPelage.Tourner(meches.normales[m], meches.poids[m], matricesMeches), vers) >= 0f) continue;   // tournée de l'autre côté
                float d = vers.magnitude;
                if (Contact(oeil, vers, d + 0.05f, out var peau, out _) && (peau - oeil).magnitude < d - 0.04f) continue;            // cachée par le corps
                partie.Add(m);
                racinesPartie.Add(racine);
            }
            return racinesPartie;
        }

        // Les racines (monde) des mèches de la partie qui restent debout (le banc d'essai).
        public List<Vector3> RacinesRestantes()
        {
            var liste = new List<Vector3>();
            foreach (int m in partie)
                if (couche[m] <= 0f) liste.Add(Racine(m));
            return liste;
        }

        // La part des mèches de la partie qui sont couchées (1 : il n'y avait rien à brosser).
        public float Avancement
        {
            get
            {
                if (partie.Count == 0) return 1f;
                int n = 0;
                foreach (int m in partie)
                    if (couche[m] > 0f) n++;
                return n / (float)partie.Count;
            }
        }

        // Les racines des mèches de cette zone, dans le monde (pour le banc d'essai) ; vide sans mèches lisibles.
        public List<(Vector3 racine, bool couchee, bool visible)> MechesDeZone(int zone)
        {
            var liste = new List<(Vector3, bool, bool)>();
            if (!Preparer()) return liste;
            float seuil = DesordreMeches[zone];
            for (int m = 0; m < meches.Nombre; m++)
                if (meches.zones[m] == zone) liste.Add((Racine(m), couche[m] > 0f, meches.tirages[m] < seuil));
            return liste;
        }

        // Les mèches de cette zone dans les autres pelages (allégé), pour le banc d'essai : racine (monde), couchée ou non, nom du pelage.
        public List<(Vector3 racine, bool couchee, string pelage, bool visible)> MechesDesAutresPelages(int zone)
        {
            var liste = new List<(Vector3, bool, string, bool)>();
            if (!Preparer()) return liste;
            float seuil = DesordreMeches[zone];
            foreach (var autre in autres)
                for (int m = 0; m < autre.meches.Nombre; m++)
                    if (autre.meches.zones[m] == zone) liste.Add((autre.Racine(m), autre.couche[m] > 0f, autre.peau.name, autre.meches.tirages[m] < seuil));
            return liste;
        }

        // La fin d'une partie : tout ce qui reste de la zone du côté de l'œil (`lesDeuxCotes` : partout) se couche, et le corps y reprend sa robe, avec la
        // même animation qu'au passage de la brosse. Une partie finie à `PartFinie` ne laisse rien debout (Benjamin : « il reste des poils et il dit que
        // c'est terminé »).
        public void FinirPartie(int zone, Vector3 oeil, bool lesDeuxCotes)
        {
            if (!Preparer()) return;
            Transform cheval = pelage ? pelage.transform : transform;
            float signe = Mathf.Sign(cheval.InverseTransformPoint(oeil).x);
            bool DeCeCote(Vector3 p) => lesDeuxCotes || cheval.InverseTransformPoint(p).x * signe > -0.03f;
            for (int m = 0; m < meches.Nombre; m++)
            {
                if (meches.zones[m] != zone || couche[m] > 0f || !DeCeCote(Racine(m))) continue;
                couche[m] = 1e-4f;
                enCours.Add(m);
                couchees[zone]++;
            }
            foreach (var autre in autres)
                for (int m = 0; m < autre.meches.Nombre; m++)
                {
                    if (autre.meches.zones[m] != zone || autre.couche[m] > 0f || !DeCeCote(autre.Racine(m))) continue;
                    autre.couche[m] = 1e-4f;
                    autre.enCours.Add(m);
                }
            if (corpsCouleurs != null)
            {
                CorpsDuMoment();
                for (int i = 0; i < corpsMonde.Length; i++)
                {
                    if (corpsZones[i] != zone || corpsBrosse[i] > 0f || !DeCeCote(corpsMonde[i])) continue;
                    corpsBrosse[i] = 1e-4f;
                    corpsEnCours.Add(i);
                }
            }
            touchee[zone] = true;
            if (pelage) niveauAuBrossage[zone] = pelage.Zone(zone);
        }

        // Le banc : les sommets du corps de cette zone qui ont encore leurs nuances non brossées (alpha > 0,5, et la zone montrée non brossée), et leurs
        // positions (monde).
        public List<Vector3> CorpsNonBrosse(int zone)
        {
            var liste = new List<Vector3>();
            if (!Preparer() || corpsCouleurs == null || DesordreMeches[zone] <= 0.01f) return liste;
            CorpsDuMoment();
            for (int i = 0; i < corpsMonde.Length; i++)
                if (corpsZones[i] == zone && corpsCouleurs[i].a > 0.5f * corpsAlpha[i] && corpsAlpha[i] > 0f) liste.Add(corpsMonde[i]);
            return liste;
        }

        // ───── Coucher les mèches ─────

        // La brosse frotte autour de « point » (monde), dans un rayon (m) : les mèches de cette zone dont la racine y est se couchent (une fois
        // chacune) ; celles qu'on voyait font parfois monter un peu de poussière. Avec « regard » (direction de l'œil au point) : ce qui est SOUS LA BROSSE À L'ÉCRAN,
        // à `rayon` du regard et à moins de 2 × `rayon` en profondeur (vu en biais, le dessus du dos fuit derrière le point touché : une sphère
        // autour de lui laissait debout des mèches qu'on voyait sous la brosse). Rend le nombre de mèches couchées par ce passage.
        public int Coucher(int zone, Vector3 point, float rayon, Vector3 regard = default)
        {
            if (!Preparer()) return 0;
            float r2 = rayon * rayon, seuil = DesordreMeches[zone];
            bool parLeRegard = regard.sqrMagnitude > 0.5f;
            bool Sous(Vector3 p)
            {
                Vector3 d = p - point;
                if (!parLeRegard) return d.sqrMagnitude <= r2;
                float profondeur = Vector3.Dot(d, regard);
                return profondeur >= -2f * rayon && profondeur <= 2f * rayon && (d - regard * profondeur).sqrMagnitude <= r2;
            }
            int nouvelles = 0;
            for (int m = 0; m < meches.Nombre; m++)
            {
                if (meches.zones[m] != zone || couche[m] > 0f) continue;
                Vector3 racine = Racine(m);
                if (!Sous(racine)) continue;
                couche[m] = 1e-4f;
                enCours.Add(m);
                couchees[zone]++;
                nouvelles++;
                if (meches.tirages[m] < seuil) LacherPoussiere(racine, MechesPelage.Tourner(meches.normales[m], meches.poids[m], matricesMeches).normalized);
            }
            // Les mèches des autres pelages (allégé) au même endroit.
            foreach (var autre in autres)
                for (int m = 0; m < autre.meches.Nombre; m++)
                {
                    if (autre.meches.zones[m] != zone || autre.couche[m] > 0f || !Sous(autre.Racine(m))) continue;
                    autre.couche[m] = 1e-4f;
                    autre.enCours.Add(m);
                    touchee[zone] = true;
                }
            // Le corps sous la brosse perd ses nuances non brossées.
            if (corpsCouleurs != null)
            {
                CorpsDuMoment();
                for (int i = 0; i < corpsMonde.Length; i++)
                {
                    if (corpsZones[i] != zone || corpsBrosse[i] > 0f || !Sous(corpsMonde[i])) continue;
                    corpsBrosse[i] = 1e-4f;
                    corpsEnCours.Add(i);
                    SommetsCorpsBrosses++;
                    touchee[zone] = true;
                }
            }
            if (nouvelles > 0) touchee[zone] = true;
            if (pelage) niveauAuBrossage[zone] = pelage.Zone(zone);
            return nouvelles;
        }

        // Les mèches qui se couchent (raccourcies vers leur racine et enfoncées sous la peau) et le corps qui reprend sa robe, en `dureeCouche`.
        void Animer()
        {
            float pas = Time.deltaTime / dureeCouche;
            if (enCours.Count > 0)
            {
                for (int i = enCours.Count - 1; i >= 0; i--)
                {
                    int m = enCours[i];
                    couche[m] = Mathf.Min(1f, couche[m] + pas);
                    Poser(meches, travail, m, couche[m]);
                    if (couche[m] >= 1f) enCours.RemoveAt(i);
                }
                maillageMeches.SetVertices(travail);
            }
            foreach (var autre in autres)
            {
                if (autre.enCours.Count == 0) continue;
                for (int i = autre.enCours.Count - 1; i >= 0; i--)
                {
                    int m = autre.enCours[i];
                    autre.couche[m] = Mathf.Min(1f, autre.couche[m] + pas);
                    Poser(autre.meches, autre.travail, m, autre.couche[m]);
                    if (autre.couche[m] >= 1f) autre.enCours.RemoveAt(i);
                }
                autre.maillage.SetVertices(autre.travail);
            }
            if (corpsEnCours.Count > 0)
            {
                for (int i = corpsEnCours.Count - 1; i >= 0; i--)
                {
                    int s = corpsEnCours[i];
                    corpsBrosse[s] = Mathf.Min(1f, corpsBrosse[s] + pas);
                    corpsCouleurs[s].a = corpsAlpha[s] * (1f - Mathf.SmoothStep(0f, 1f, corpsBrosse[s]));
                    if (corpsBrosse[s] >= 1f) corpsEnCours.RemoveAt(i);
                }
                maillageCorps.SetColors(corpsCouleurs);
            }
        }

        void Poser(MechesPelage lesMeches, Vector3[] sommets, int m, float avancement)
        {
            float e = Mathf.SmoothStep(0f, 1f, avancement);
            Vector3 racine = lesMeches.racines[m], descente = lesMeches.normales[m] * (enfoncement * lesMeches.longueurs[m] * e);
            float garde = Mathf.Lerp(1f, longueurCouchee, e);
            foreach (int s in lesMeches.sommets[m]) sommets[s] = racine + (lesMeches.positions[s] - racine) * garde - descente;
        }

        // Le poil d'une zone s'est emmêlé de nouveau depuis son brossage : ses mèches couchées se relèvent (elles réapparaissent avec leur tirage) et le
        // corps reprend ses nuances.
        void Repousser(Vector4 desordre)
        {
            bool change = false, changeCorps = false;
            for (int z = 0; z < Pelage.Zones; z++)
            {
                niveauAuBrossage[z] = Mathf.Min(niveauAuBrossage[z], desordre[z]);
                if (!touchee[z] || desordre[z] <= niveauAuBrossage[z] + repousse) continue;
                for (int m = 0; m < meches.Nombre; m++)
                {
                    if (meches.zones[m] != z || couche[m] <= 0f) continue;
                    couche[m] = 0f;
                    enCours.Remove(m);
                    foreach (int s in meches.sommets[m]) travail[s] = meches.positions[s];
                    change = true;
                }
                foreach (var autre in autres)
                {
                    bool releve = false;
                    for (int m = 0; m < autre.meches.Nombre; m++)
                    {
                        if (autre.meches.zones[m] != z || autre.couche[m] <= 0f) continue;
                        autre.couche[m] = 0f;
                        autre.enCours.Remove(m);
                        foreach (int s in autre.meches.sommets[m]) autre.travail[s] = autre.meches.positions[s];
                        releve = true;
                    }
                    if (releve) autre.maillage.SetVertices(autre.travail);
                }
                if (corpsCouleurs != null)
                    for (int s = 0; s < corpsBrosse.Length; s++)
                    {
                        if (corpsZones[s] != z || corpsBrosse[s] <= 0f) continue;
                        corpsBrosse[s] = 0f;
                        corpsEnCours.Remove(s);
                        corpsCouleurs[s].a = corpsAlpha[s];
                        changeCorps = true;
                    }
                couchees[z] = 0;
                touchee[z] = false;
                niveauAuBrossage[z] = desordre[z];
            }
            if (change) maillageMeches.SetVertices(travail);
            if (changeCorps) maillageCorps.SetColors(corpsCouleurs);
        }

        // ───── Un peu de poussière ─────

        // Une mèche couchée qu'on voyait fait parfois (`poussiereParMeche`) monter une petite bouffée de poussière, très légère, qui flotte, grossit et s'efface.
        // (Avant : des brins de poil qui s'envolaient ; Benjamin n'en veut plus, 2026-10-27.)
        void LacherPoussiere(Vector3 racine, Vector3 normale)
        {
            if (poussiereParMeche <= 0f || Random.value > poussiereParMeche) return;
            if (!poussiere) poussiere = CreerPoussiere();
            if (!poussiere) return;
            var emis = new ParticleSystem.EmitParams
            {
                position = racine + normale * 0.02f + Random.insideUnitSphere * 0.02f,
                velocity = normale * Random.Range(0.04f, 0.12f) + Vector3.up * Random.Range(0.03f, 0.1f) + Random.insideUnitSphere * 0.03f,
                startSize = Random.Range(taillePoussiere.x, taillePoussiere.y),
                startColor = new Color(couleurPoussiere.r, couleurPoussiere.g, couleurPoussiere.b, opacitePoussiere * Random.Range(0.6f, 1f)),
                startLifetime = Random.Range(1f, 1.8f),
                rotation = Random.Range(0f, 360f),
            };
            poussiere.Emit(emis, 1);
        }

        ParticleSystem CreerPoussiere()
        {
            var objet = new GameObject("Poussière du brossage");
            objet.transform.SetParent(transform, false);
            var systeme = objet.AddComponent<ParticleSystem>();
            systeme.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var principal = systeme.main;
            principal.loop = false;
            principal.playOnAwake = false;
            principal.simulationSpace = ParticleSystemSimulationSpace.World;
            principal.gravityModifier = -0.01f;
            principal.maxParticles = 200;
            var emission = systeme.emission;
            emission.enabled = false;
            var forme = systeme.shape;
            forme.enabled = false;
            // L'air la freine : elle flotte sur place.
            var frein = systeme.limitVelocityOverLifetime;
            frein.enabled = true;
            frein.limit = 0.4f;
            frein.drag = 1.5f;
            var taille = systeme.sizeOverLifetime;
            taille.enabled = true;
            taille.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(1f, 2.2f)));
            // Elle apparaît doucement et s'efface.
            var couleur = systeme.colorOverLifetime;
            couleur.enabled = true;
            var degrade = new Gradient();
            degrade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0f, 1f) });
            couleur.color = degrade;
            var tourne = systeme.rotationOverLifetime;
            tourne.enabled = true;
            tourne.z = new ParticleSystem.MinMaxCurve(-0.5f, 0.5f);
            var rendu = systeme.GetComponent<ParticleSystemRenderer>();
            rendu.renderMode = ParticleSystemRenderMode.Billboard;
            rendu.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rendu.receiveShadows = false;
            rendu.sharedMaterial = materiauPoussiere ? materiauPoussiere : MateriauPoussiere();
            systeme.Play();
            return systeme;
        }

        static Material materiauPoussiereCree;

        // Sans matériau posé dans l'inspecteur : URP Particles/Unlit transparent (comme la fumée de la cigarette), avec un disque très doux.
        static Material MateriauPoussiere()
        {
            if (materiauPoussiereCree) return materiauPoussiereCree;
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (!shader) return null;
            const int T = 64;
            var disque = new Texture2D(T, T, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Poussière douce" };
            for (int y = 0; y < T; y++)
                for (int x = 0; x < T; x++)
                {
                    float r = new Vector2(x - T / 2f + 0.5f, y - T / 2f + 0.5f).magnitude / (T / 2f);
                    float a = Mathf.Clamp01(1f - r);
                    disque.SetPixel(x, y, new Color(1f, 1f, 1f, a * a * a));
                }
            disque.Apply();
            var m = new Material(shader) { name = "Poussière du brossage", renderQueue = 3000 };
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetTexture("_BaseMap", disque);
            m.SetColor("_BaseColor", Color.white);
            return materiauPoussiereCree = m;
        }
    }
}
