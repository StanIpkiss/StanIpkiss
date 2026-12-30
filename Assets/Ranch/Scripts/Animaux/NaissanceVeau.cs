using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Ranch
{
    // FAIRE NAÎTRE UN VEAU (2026-12-30, Docs/Croisement.md « La naissance » ; Benjamin : « qu'on puisse tirer le veau avec la souris », « une belle animation, quelque
    // chose de joli »). On ne peut pas rater, et on peut partir ([E]) et revenir : le veau reste où il en est.
    //  1. TIRER : la vache est couchée, deux sabots dépassent. Le joueur attrape une patte ou la tête à la souris et tire : le corps mou suit (VeauMou), lentement,
    //     mieux quand la vache pousse. Il lâche, reprend plus près, et le veau finit dehors.
    //  2. Dès qu'il est sorti, on ne peut plus le tirer. Il est dans l'herbe, tout mouillé, brun : le même pour toutes les races.
    //  3. Il sèche tout seul, petit à petit : sa vraie robe apparaît.
    //  4. Il se lève en tremblant ; le nom de sa race et ses qualités s'écrivent à côté de lui. Puis le vrai veau prend sa place.
    // Créé par la vache (BovinNaissance). Réglages : ReglagesCroisement. Les poses ont été mises au point sur les modèles dans Blender.
    public class NaissanceVeau : MiniJeu
    {
        enum Etape { Tirer, Relache, SeCoucher, Reposer, SeLever, Decouvrir, Fini }

        // Au début, deux sabots dépassent de tant (m) ; son corps passe à cette hauteur dans l'ouverture ; il sort en pente douce (degrés).
        const float SortieDebut = 0.17f, Axe = 0.5f, BoutDuSabot = 0.12f, Pente = 8f;
        const float DureeCoucher = 0.8f, DureeLever = 2.7f, DureeRelache = 0.9f;

        public static readonly List<NaissanceVeau> Toutes = new List<NaissanceVeau>();
        // Son veau est sec : la mère, la race, où il est.
        public static event System.Action<Bovin, RaceBovin, Vector3> Decouverte;
        public static event System.Action<string> Dit;
        public static bool EnTrain { get { foreach (var n in Toutes) if (n && n.actif) return true; return false; } }

        public Bovin Mere { get; private set; }
        public float Cote { get; private set; } = 1f;
        public bool Installee { get; private set; }
        public bool Dehors => etape != Etape.Tirer;
        public float Pousse { get; private set; }
        // Il commence à se lever : sa mère aussi.
        public bool Leve => etape >= Etape.SeLever;
        public float ResteAuVentre => Dehors ? 0f : 1f - 0.85f * Sorti;
        float Sorti => mou != null ? mou.Avancee : 0f;
        public Vector3 PlaceDuVeau { get; private set; }
        public string EnClair => etape switch
        {
            Etape.Tirer => $"{(!actif ? "attend John" : tenu >= 0 ? "John tire" : "John est là")}, veau sorti à {Sorti * 100f:0} %",
            Etape.Reposer => $"couché, il sèche ({seche * 100f:0} %)",
            _ => etape.ToString()
        };

        Etape etape = Etape.Tirer;
        float depuis;   // (secondes dans cette étape)
        RaceBovin race;
        ReglagesCroisement regl;
        Bovin.Sexe sexe;

        // le veau qu'on voit naître : son corps seul, posé par ce script
        CorpsBovin veau;
        Transform corps;
        SkinnedMeshRenderer peau;
        Mesh maillage;
        Material robe;
        Material[] matieres;
        Transform[] os;
        int[] pattes;                                     // 0 : le reste ; 1 : patte arrière ; 2 : patte avant
        Quaternion[] debout, enSortie, couche, coucheTete;   // (dans l'ordre de os)
        float taille = 1f;

        public static NaissanceVeau Creer(Bovin mere)
        {
            var n = new GameObject("Naissance").AddComponent<NaissanceVeau>();
            n.Preparer(mere);
            return n;
        }

        void OnEnable() => Toutes.Add(this);
        void OnDisable() => Toutes.Remove(this);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() => Toutes.Clear();

        void OnDestroy()
        {
            if (maillage) Destroy(maillage);
            if (poche) { Destroy(poche.sharedMesh); Destroy(poche.sharedMaterial); }
            if (matieres != null) foreach (var m in matieres) if (m) Destroy(m);
            Montrer(true);
        }

        // ───── Le veau ─────

        void Preparer(Bovin mere)
        {
            Mere = mere;
            race = mere.RaceAttendue;
            regl = race.reglages;
            sexe = Random.value < 0.5f ? Bovin.Sexe.Vache : Bovin.Sexe.Taureau;
            taille = race.taille;
            veau = Instantiate(mere.ModeleDuVeau(sexe), transform, false);
            veau.enabled = false;
            foreach (var a in veau.GetComponentsInChildren<Animator>()) a.enabled = false;
            foreach (var c in veau.GetComponentsInChildren<Collider>()) c.enabled = false;
            corps = veau.transform;
            corps.localScale = Vector3.one * taille;
            peau = veau.Peau;
            robe = peau.sharedMaterials[0];
            int sansRobe = peau.sharedMesh.subMeshCount;
            veau.PorterRace(race);
            Mouiller(peau.sharedMesh.subMeshCount > sansRobe);
            PreparerLesPoses();
            veau.gameObject.SetActive(false);
        }

        static readonly int Coupe = Shader.PropertyToID("_Coupe"), Eclat = Shader.PropertyToID("_Eclat"), Image = Shader.PropertyToID("_BaseMap"), Teinte = Shader.PropertyToID("_BaseColor"), Lisse = Shader.PropertyToID("_Smoothness");

        void Mouiller(bool avecRobe)
        {
            maillage = Instantiate(peau.sharedMesh);
            seches = new Color32[maillage.vertexCount];
            secs = new float[seches.Length];
            for (int i = 0; i < seches.Length; i++)
            {
                seches[i] = new Color32(0, 0, 0, 255);
                secs[i] = 0f;
            }
            maillage.colors32 = seches;
            peau.sharedMesh = maillage;
            MesurerSesHauteurs();
            peau.updateWhenOffscreen = true;   // (ses poses sortent du cadre prévu pour ses animations)
            MettreDansSaPoche();
            var shader = Shader.Find("Ranch/VeauMouille");
            if (!shader) { Debug.LogWarning("Ranch : le shader du veau mouillé est introuvable, il naît déjà sec."); return; }
            var avant = peau.sharedMaterials;
            matieres = new Material[avant.Length];
            for (int i = 0; i < avant.Length; i++)
            {
                matieres[i] = new Material(shader) { name = "Veau mouillé" };
                if (!avant[i]) continue;
                if (avant[i].HasProperty(Image)) matieres[i].SetTexture(Image, avant[i].GetTexture(Image));
                if (avant[i].HasProperty(Teinte)) matieres[i].SetColor(Teinte, avant[i].GetColor(Teinte));
                if (avant[i].HasProperty(Lisse)) matieres[i].SetFloat("_Lissage", avant[i].GetFloat(Lisse));
                matieres[i].SetFloat("_Poil", i == (avecRobe ? avant.Length - 1 : 0) ? 1f : 0f);
            }
            peau.sharedMaterials = matieres;
        }

        // Où est chaque point sur le veau debout (repère du veau, en m) : le dos sèche d'abord, les pattes en dernier.
        readonly List<Vector3> places = new List<Vector3>();

        void MesurerSesHauteurs()
        {
            PeauAnimee.Sommets(peau, places, null);
            for (int i = 0; i < places.Count; i++)
            {
                places[i] = corps.InverseTransformPoint(places[i]);
                if (i < secs.Length) secs[i] = 0.45f * Mathf.Clamp01(1f - places[i].y / 0.9f) + Random.Range(0f, 0.05f);
            }
        }

        // ───── La poche : une peau humide et transparente autour de lui ─────

        SkinnedMeshRenderer poche;
        float resteDePoche = 1f;
        static readonly int Reste = Shader.PropertyToID("_Reste");

        void MettreDansSaPoche()
        {
            var shader = Shader.Find("Ranch/VeauPoche");
            if (!shader || places.Count != maillage.vertexCount) return;
            var m = Instantiate(maillage);
            m.name = "Poche";
            m.ClearBlendShapes();
            m.triangles = maillage.triangles;   // (un seul morceau)
            // la même normale pour tous les sommets au même endroit : la peau reste d'un seul tenant quand elle gonfle
            var normales = m.normals;
            var sommes = new Dictionary<Vector3Int, Vector3>();
            Vector3Int Cle(int i) => Vector3Int.RoundToInt(places[i] * 2000f);
            for (int i = 0; i < normales.Length; i++) { sommes.TryGetValue(Cle(i), out var n); sommes[Cle(i)] = n + normales[i]; }
            for (int i = 0; i < normales.Length; i++) if (sommes[Cle(i)].sqrMagnitude > 1e-6f) normales[i] = sommes[Cle(i)].normalized;
            m.normals = normales;
            m.SetUVs(1, places);
            var o = new GameObject("Poche");
            o.transform.SetParent(corps, false);
            poche = o.AddComponent<SkinnedMeshRenderer>();
            poche.bones = peau.bones;
            poche.rootBone = peau.rootBone;
            poche.sharedMesh = m;
            poche.sharedMaterial = new Material(shader) { name = "Poche" };
            poche.updateWhenOffscreen = true;
            poche.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // Elle se déchire un peu pendant qu'on tire, puis glisse et s'en va petit à petit.
        void FondreLaPoche(float dt)
        {
            if (!poche || !poche.enabled) return;
            float voulu = Dehors ? 0f : 1f - 0.3f * Sorti;
            resteDePoche = Mathf.MoveTowards(resteDePoche, voulu, dt * (Dehors ? 1f / (regl.secondesDeSechage * 0.75f) : 0.3f));
            poche.sharedMaterial.SetFloat(Reste, resteDePoche);
            if (resteDePoche <= 0f) poche.enabled = false;
        }

        // ───── Ses poses : chaque os vise une direction (repère du veau : x à droite, y en haut, z devant) ─────

        void PreparerLesPoses()
        {
            os = corps.GetComponentsInChildren<Transform>(true);
            pattes = new int[os.Length];
            for (int i = 0; i < os.Length; i++) pattes[i] = os[i].name.Contains("_AR.") ? 1 : os[i].name.Contains("_AV.") ? 2 : 0;
            debout = Lire();

            foreach (string c in new[] { ".L", ".R" })
            {
                Viser("Haut_AV" + c, "Milieu_AV" + c, 0f, -0.42f, 0.9f);
                Viser("Milieu_AV" + c, "Bas_AV" + c, 0f, -0.05f, 1f);
                Viser("Bas_AV" + c, "Sabot_AV" + c, 0f, 0f, 1f);
                Plier("Sabot_AV" + c, 60f);
                Viser("Haut_AR" + c, "Milieu_AR" + c, 0f, -0.35f, -0.94f);
                Viser("Milieu_AR" + c, "Bas_AR" + c, 0f, -0.1f, -1f);
                Viser("Bas_AR" + c, "Sabot_AR" + c, 0f, -0.05f, -1f);
                Plier("Sabot_AR" + c, 20f);
            }
            Viser("Cou", "Cou2", 0f, -0.1f, 1f);
            Viser("Cou2", "Tete", 0f, -0.12f, 1f);
            Viser("Tete", "Machoire", 0f, -0.35f, 1f);
            enSortie = Lire();

            Mettre(debout, debout, 0f, 0f, 0f);
            foreach (string c in new[] { ".L", ".R" })
            {
                float x = Mathf.Sign(Place("Haut_AV" + c).x);
                Viser("Haut_AV" + c, "Milieu_AV" + c, 0.25f * x, -0.75f, -0.5f);
                Viser("Milieu_AV" + c, "Bas_AV" + c, 0.1f * x, -0.25f, 1f);
                Viser("Bas_AV" + c, "Sabot_AV" + c, 0f, 0.12f, -1f);
                Plier("Sabot_AV" + c, 60f);
                Viser("Haut_AR" + c, "Milieu_AR" + c, 0.5f * x, -0.45f, 0.75f);
                Viser("Milieu_AR" + c, "Bas_AR" + c, 0.15f * x, -0.45f, -1f);
                Viser("Bas_AR" + c, "Sabot_AR" + c, 0.1f * x, -0.12f, 1f);
            }
            coucheTete = Lire();
            Viser("Cou", "Cou2", 0.1f, -0.25f, 1f);
            Viser("Cou2", "Tete", 0.15f, -0.3f, 1f);
            Viser("Tete", "Machoire", 0.1f, -0.35f, 1f);
            couche = Lire();
        }

        Quaternion[] Lire() => System.Array.ConvertAll(os, o => o.localRotation);

        // De la pose a à la pose b : une part pour le corps, une pour les pattes arrière, une pour les pattes avant.
        void Mettre(Quaternion[] a, Quaternion[] b, float reste, float arriere, float avant)
        {
            // (le premier est le corps entier : il se place à part)
            for (int i = 1; i < os.Length; i++) os[i].localRotation = Quaternion.Slerp(a[i], b[i], pattes[i] == 1 ? arriere : pattes[i] == 2 ? avant : reste);
        }

        Vector3 Place(string nom) { var o = veau.Os(nom); return o ? corps.InverseTransformPoint(o.position) : Vector3.zero; }

        void Viser(string nom, string bout, float x, float y, float z)
        {
            Transform o = veau.Os(nom), vers = veau.Os(bout);
            if (o && vers) o.rotation = Quaternion.FromToRotation(vers.position - o.position, corps.TransformDirection(new Vector3(x, y, z))) * o.rotation;
        }

        void Plier(string nom, float angle)
        {
            var o = veau.Os(nom);
            if (o) o.rotation = Quaternion.AngleAxis(angle, corps.right) * o.rotation;
        }

        // Dans la vache, à l'envers d'elle, deux sabots dehors ; son corps mou part de là.
        void MettreDansLaVache()
        {
            Mettre(enSortie, enSortie, 0f, 0f, 0f);
            float bout = (Place("Sabot_AV.L").z + Place("Sabot_AV.R").z) / 2f + BoutDuSabot;
            var sens = transform.rotation * Quaternion.Euler(0f, 180f, 0f) * Quaternion.Euler(Pente, 0f, 0f);
            Vector3 ouverture = Mere.CorpsVivant.Ouverture;
            corps.SetPositionAndRotation(ouverture + sens * (new Vector3(0f, -Axe, SortieDebut - bout) * taille), sens);
            var points = new Vector3[VeauMou.Nombre];
            for (int i = 0; i < articulations.Length; i++) points[i] = veau.Os(articulations[i]).position;
            points[VeauMou.Museau] = points[VeauMou.Tete] + (veau.Os("Machoire").position - points[VeauMou.Tete]).normalized * (0.2f * taille);
            points[VeauMou.Ventre] = corps.TransformPoint(new Vector3(0f, 0.4f, 0.02f));
            // son tronc dans son propre repère, pour le retrouver depuis les points
            Vector3 L(int i) => corps.InverseTransformPoint(points[i]);
            tronc0 = Quaternion.Inverse(Tronc(L(0), L(4), L(8), L(12)));
            milieu0 = (L(0) + L(4) + L(8) + L(12)) / 4f;
            mou = new VeauMou(points, taille, ouverture, sens * Vector3.forward, -transform.forward);
            tenu = -1;
        }

        static readonly string[] articulations =
        {
            "Haut_AV.L", "Milieu_AV.L", "Bas_AV.L", "Sabot_AV.L", "Haut_AV.R", "Milieu_AV.R", "Bas_AV.R", "Sabot_AV.R",
            "Haut_AR.L", "Milieu_AR.L", "Bas_AR.L", "Sabot_AR.L", "Haut_AR.R", "Milieu_AR.R", "Bas_AR.R", "Sabot_AR.R", "Cou", "Cou2", "Tete"
        };
        VeauMou mou;
        Quaternion tronc0 = Quaternion.identity;
        Vector3 milieu0;

        static Quaternion Tronc(Vector3 avG, Vector3 avD, Vector3 arG, Vector3 arD)
        {
            Vector3 devant = avG + avD - arG - arD, cote = avD - avG + arD - arG;
            return Quaternion.LookRotation(devant, Vector3.Cross(devant, cote));
        }

        // Les os suivent les points : le tronc, puis chaque os vise l'articulation suivante.
        void SuivreLeCorpsMou()
        {
            var p = mou.Points;
            Mettre(enSortie, enSortie, 0f, 0f, 0f);
            var sens = Tronc(p[0], p[4], p[8], p[12]) * tronc0;
            corps.SetPositionAndRotation(mou.Milieu - sens * (milieu0 * taille), sens);
            for (int patte = 0; patte < 16; patte += 4)
                for (int k = 0; k < 3; k++) ViserPoint(articulations[patte + k], articulations[patte + k + 1], p[patte + k + 1] - p[patte + k]);
            ViserPoint("Cou", "Cou2", p[VeauMou.Cou2] - p[VeauMou.Cou]);
            ViserPoint("Cou2", "Tete", p[VeauMou.Tete] - p[VeauMou.Cou2]);
            ViserPoint("Tete", "Machoire", p[VeauMou.Museau] - p[VeauMou.Tete]);
        }

        void ViserPoint(string nom, string bout, Vector3 vers)
        {
            Transform o = veau.Os(nom), b = veau.Os(bout);
            if (vers.sqrMagnitude > 1e-8f) o.rotation = Quaternion.FromToRotation(b.position - o.position, vers) * o.rotation;
        }

        void Couper(Vector4 plan)
        {
            if (matieres != null) foreach (var m in matieres) m.SetVector(Coupe, plan);
            if (poche) poche.sharedMaterial.SetVector(Coupe, plan);
        }

        // Posé au sol dans la pose du moment : ce qui est le plus bas touche, derrière comme devant.
        void PlacerAuSol(out Vector3 position, out Quaternion sens)
        {
            float Bas(string nom, float rayon) => Mathf.Min(Place(nom + ".L").y, Place(nom + ".R").y) - rayon;
            float ar = Mathf.Min(Bas("Sabot_AR", 0.088f), Bas("Bas_AR", 0.05f), Bas("Milieu_AR", 0.07f), Place("Bassin").y - 0.23f);
            float av = Mathf.Min(Bas("Sabot_AV", 0.088f), Bas("Bas_AV", 0.045f), Bas("Milieu_AV", 0.05f), Place("Dos").y - 0.26f);
            var penche = Quaternion.Euler(Mathf.Atan2(av - ar, 0.51f) * Mathf.Rad2Deg, 0f, 0f);
            sens = capDuVeau * penche;
            position = PlaceDuVeau + capDuVeau * ((new Vector3(0f, 0f, -0.24f) + penche * new Vector3(0f, -ar, 0.24f)) * taille);
        }

        Quaternion capDuVeau = Quaternion.identity;

        // ───── La vache s'est mise en place ─────

        public void SInstaller()
        {
            Installee = true;
            var elle = Mere.CorpsVivant.transform;
            transform.SetPositionAndRotation(elle.position, Quaternion.LookRotation(Vector3.ProjectOnPlane(elle.forward, Vector3.up)));
            bool droite = Mere.PlacePourVoir(transform.TransformPoint(2.1f, 0f, -2.2f)), gauche = Mere.PlacePourVoir(transform.TransformPoint(-2.1f, 0f, -2.2f));
            Cote = droite || !gauche ? 1f : -1f;
            PlaceDuVeau = AuSol(transform.TransformPoint(0f, 0f, -2f));
            capDuVeau = transform.rotation * Quaternion.Euler(0f, 180f, 0f);
            longueurLibre = Mere.LongueurLibre();
            MettreDansLaVache();
            Dit?.Invoke($"{Mere.Nom} est couchée, elle attend John");
        }

        Vector3 AuSol(Vector3 p) { p.y = TerrainJeu.SolOuRoute(p, transform.position.y, transform); return p; }

        // ───── Le mini-jeu ─────

        public override string Decrire(Mains mainsDuJoueur, out bool peutAgir)
        {
            peutAgir = Libre && Installee && etape == Etape.Tirer && !mainsDuJoueur.Occupe;
            return Langue.T("Aider la vache");
        }

        protected override bool OutilALaSouris => false;
        protected override void PlacerOutil() { }

        // la caméra : de côté, la vache et le veau dans l'image ; puis près du veau, là où on l'a tiré ; puis un peu plus loin pour lire son nom
        float plan;
        protected override Vector3 PositionCadrage => Cadrer(new Vector3(2.1f, 1f, -2.3f), new Vector3(1.6f, 0.95f, -0.6f), new Vector3(2f, 1.05f, -0.75f));
        protected override Vector3 PointVise => Cadrer(new Vector3(0f, 0.38f, -1.35f), new Vector3(0f, 0.35f, 0f), new Vector3(0f, 0.68f, 0f));
        Vector3 Cadrer(Vector3 a, Vector3 b, Vector3 c)
        {
            // (b et c : depuis le veau)
            Vector3 ici = transform.InverseTransformPoint(PlaceDuVeau), cote = new Vector3(Cote, 1f, 1f);
            a = Vector3.Scale(a, cote);
            b = ici + Vector3.Scale(b, cote);
            c = ici + Vector3.Scale(c, cote);
            return plan < 1f ? Vector3.Lerp(a, b, Mathf.SmoothStep(0f, 1f, plan)) : Vector3.Lerp(b, c, Mathf.SmoothStep(0f, 1f, plan - 1f));
        }

        float entreeA;
        readonly List<Renderer> caches = new List<Renderer>();

        protected override void Commencer()
        {
            entreeA = Time.time;
            vue = mains.CameraJoueur.GetComponent<Camera>();
            if (!vue) vue = Camera.main;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            // ce qu'il a en main (la fourche…) ne flotte pas dans l'image : son corps est caché
            if (mains.Inventaire && mains.Inventaire.EnMain is Component tenu && tenu)
                foreach (var r in tenu.GetComponentsInChildren<Renderer>()) if (r.enabled) { r.enabled = false; caches.Add(r); }
            Dit?.Invoke($"John aide {Mere.Nom}");
        }

        void Montrer(bool oui)
        {
            foreach (var r in caches) if (r) r.enabled = oui;
            caches.Clear();
        }

        protected override void Terminer()
        {
            tenu = -1;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            Montrer(true);
            if (etape == Etape.Tirer) Dit?.Invoke($"John s'arrête : {EnClair}");
        }

        void Passer(Etape suivante)
        {
            etape = suivante;
            depuis = 0f;
            Dit?.Invoke($"naissance : {EnClair}");
        }

        protected override void MettreAJour()
        {
            if (etape == Etape.Fini) return;
            if (!Mere) { Quitter(); Destroy(gameObject, 1f); etape = Etape.Fini; return; }
            // (menée ailleurs avant que le veau sorte : elle se remettra en place)
            if (!Dehors && !Mere.Naissance) Installee = false;
            bool visible = Dehors || Installee;
            if (veau.gameObject.activeSelf != visible) veau.gameObject.SetActive(visible);
            if (!visible) return;

            float dt = Time.deltaTime;
            depuis += dt;
            plan = Mathf.MoveTowards(plan, etape <= Etape.Relache ? 0f : etape == Etape.Decouvrir || (etape == Etape.SeLever && depuis > 1f) ? 2f : 1f, dt / 0.8f);
            FondreLaPoche(dt);
            if (Dehors) Secher(dt);
            switch (etape)
            {
                case Etape.Tirer: Tirer(dt); break;
                case Etape.Relache: Relacher(dt); break;
                case Etape.SeCoucher: SeCoucher(); break;
                case Etape.Reposer: Reposer(); break;
                case Etape.SeLever: SeLever(); break;
                case Etape.Decouvrir:
                    PoserDebout(1f);
                    if (depuis > regl.secondesDuNom) Finir();
                    break;
            }
        }

        // ───── 1. L'attraper et tirer ─────

        float horloge;
        int tenu = -1;
        Plane planDuGeste;
        Vector3 main;

        void Tirer(float dt)
        {
            horloge += dt;
            float u = horloge % (regl.dureePoussee + regl.reposEntrePoussees) / regl.dureePoussee;
            // (seule, elle pousse moins fort)
            Pousse = u < 1f ? Mathf.Pow(Mathf.Sin(u * Mathf.PI), 0.6f) * (actif ? 1f : 0.45f) : 0f;
            Attraper();
            mou.Avancer(dt, Mere.CorpsVivant.Ouverture, PlaceDuVeau.y, tenu, main, Mathf.Lerp(regl.vitesseSansPousser, regl.vitesseQuandEllePousse, Pousse));
            if (!mou.ToutDehors) return;
            // sorti : il échappe des mains, on ne peut plus le tirer ni le tourner
            Pousse = 0f;
            tenu = -1;
            Eclairer(-1);
            Cursor.visible = false;
            Passer(Etape.Relache);
        }

        // Clic gauche tenu sur une patte ou la tête : elle suit la souris. Relâché : elle retombe.
        void Attraper()
        {
            var souris = Mouse.current;
            if (!actif || souris == null || !vue || Time.time - entreeA < 0.4f) { tenu = -1; Eclairer(-1); return; }
            Vector2 ecran = souris.position.ReadValue();
            if (tenu >= 0 && !souris.leftButton.isPressed) tenu = -1;
            int sous = tenu >= 0 ? tenu : SousLaSouris(ecran);
            if (tenu < 0 && sous >= 0 && souris.leftButton.wasPressedThisFrame)
            {
                tenu = sous;
                planDuGeste = new Plane(-vue.transform.forward, mou.Points[tenu]);
            }
            if (tenu >= 0)
            {
                var rayon = vue.ScreenPointToRay(ecran);
                if (planDuGeste.Raycast(rayon, out float loin))
                {
                    // (jamais dans la vache, sous l'herbe, ni trop loin d'elle)
                    Vector3 p = transform.InverseTransformPoint(rayon.GetPoint(loin));
                    main = transform.TransformPoint(new Vector3(Mathf.Clamp(p.x, -0.6f, 0.6f), Mathf.Clamp(p.y, 0.05f, 1.3f), Mathf.Clamp(p.z, -longueurLibre, -0.9f)));
                }
            }
            Eclairer(sous);
        }

        int SousLaSouris(Vector2 ecran)
        {
            int trouve = -1;
            float mieux = 0.075f * Screen.height;
            for (int i = 0; i < VeauMou.Ventre; i++)
            {
                if (!mou.EstDehors(i)) continue;
                Vector3 p = vue.WorldToScreenPoint(mou.Points[i]);
                float d = Vector2.Distance(p, ecran);
                if (p.z < 0f || d >= mieux) continue;
                mieux = d;
                trouve = i;
            }
            return trouve;
        }

        // Ce qu'on peut attraper s'éclaire doucement sous la souris ; dans la main, un peu plus.
        void Eclairer(int point)
        {
            if (matieres == null) return;
            Vector4 e = point < 0 ? Vector4.zero : new Vector4(mou.Points[point].x, mou.Points[point].y, mou.Points[point].z, tenu >= 0 ? 1f : 0.65f);
            foreach (var m in matieres) m.SetVector(Eclat, e);
        }

        // ───── 2. Dehors : il retombe tout mou dans l'herbe, puis il se met sur le ventre ─────

        Vector3 pivotDepart;
        Quaternion sensDepart;
        Quaternion[] poseDepart;
        static readonly Vector3 Pivot = new Vector3(0f, 0.5f, 0f);

        void Relacher(float dt)
        {
            mou.Avancer(dt, Mere.CorpsVivant ? Mere.CorpsVivant.Ouverture : PlaceDuVeau + Vector3.up, PlaceDuVeau.y, -1, main, 0f);
            if (depuis < DureeRelache) return;
            SuivreLeCorpsMou();
            Couper(new Vector4(0f, 0f, 0f, 1f));
            PlaceDuVeau = AuSol(mou.Milieu);
            Vector3 devant = Vector3.ProjectOnPlane(corps.forward, Vector3.up);
            if (devant.sqrMagnitude > 0.01f) capDuVeau = Quaternion.LookRotation(devant);
            EviterLaCloture();
            pivotDepart = corps.TransformPoint(Pivot);
            sensDepart = corps.rotation;
            poseDepart = Lire();
            Passer(Etape.SeCoucher);
            if (actif) RapprocherJohn();
        }

        float longueurLibre = 3.4f;

        // Ni sa tête ni sa croupe dans un poteau : au besoin il se tourne un peu, ou se couche un peu plus près de sa mère.
        void EviterLaCloture()
        {
            float mieux = float.MaxValue;
            Vector3 ou = PlaceDuVeau, vers = transform.forward;
            var cap = capDuVeau;
            foreach (float pres in new[] { 0f, 0.3f, 0.6f, 0.9f })
                foreach (float angle in new[] { 0f, 25f, -25f, 50f, -50f, 80f, -80f })
                {
                    float cout = pres * 60f + Mathf.Abs(angle);
                    if (cout >= mieux) continue;
                    Vector3 p = ou + vers * pres;
                    var c = cap * Quaternion.Euler(0f, angle, 0f);
                    bool place = true;
                    foreach (float z in new[] { 0.95f, 0.5f, 0f, -0.5f })
                    {
                        Vector3 point = p + c * Vector3.forward * (z * taille);
                        place &= Mere.PlacePourVoir(point) && transform.InverseTransformPoint(point).z < -1.15f;
                    }
                    if (!place) continue;
                    mieux = cout;
                    PlaceDuVeau = AuSol(p);
                    capDuVeau = c;
                }
        }

        void SeCoucher()
        {
            float u = Mathf.SmoothStep(0f, 1f, depuis / DureeCoucher);
            Mettre(couche, couche, 0f, 0f, 0f);
            PlacerAuSol(out var position, out var sens);
            Vector3 fin = position + sens * (Pivot * taille);
            Mettre(poseDepart, couche, u, u, u);
            var ici = Quaternion.Slerp(sensDepart, sens, u);
            corps.SetPositionAndRotation(Vector3.Lerp(pivotDepart, fin, u) - ici * (Pivot * taille), ici);
            if (depuis >= DureeCoucher) Passer(Etape.Reposer);
        }

        // La caméra n'est plus sur ses yeux : on le met là où elle regarde, le veau n'apparaîtra pas dans ses jambes.
        void RapprocherJohn()
        {
            Vector3 p = PlaceDuVeau + transform.right * (1.6f * Cote) - transform.forward * 0.6f;
            if (!Mere.PlacePourVoir(p)) return;
            p = AuSol(p) + Vector3.up * 0.05f;
            var john = mains.Joueur;
            var controleur = john.GetComponent<CharacterController>();
            if (controleur) controleur.enabled = false;
            john.transform.SetPositionAndRotation(p, Quaternion.LookRotation(Vector3.ProjectOnPlane(PlaceDuVeau - p, Vector3.up)));
            if (controleur) controleur.enabled = true;
        }

        // ───── 3. Il sèche tout seul ─────

        Camera vue;
        Color32[] seches;
        float[] secs;   // (le moment où chaque point commence à sécher)
        float seche;    // 0 : trempé ; 1 : sec

        // Tout doucement, du dos vers les pattes, dès qu'il est dehors et jusqu'à ce qu'il soit debout.
        void Secher(float dt)
        {
            if (seche >= 1f) return;
            seche = Mathf.Min(1f, seche + dt / regl.secondesDeSechage);
            for (int i = 0; i < seches.Length; i++) seches[i].r = (byte)(255f * Mathf.Clamp01((seche - secs[i]) / 0.5f));
            maillage.colors32 = seches;
        }

        // Couché : il relève la tête et respire, le temps de sécher en grande partie.
        void Reposer()
        {
            float duree = Mathf.Max(1.5f, regl.secondesDeSechage - DureeRelache - DureeCoucher - DureeLever);
            Mettre(couche, coucheTete, Mathf.SmoothStep(0f, 1f, depuis / Mathf.Min(duree, 2.5f)), 0f, 0f);
            PlacerAuSol(out var position, out var sens);
            corps.SetPositionAndRotation(position + Vector3.up * (0.006f * Mathf.Sin(depuis * 5f)), sens);
            if (depuis >= duree) Passer(Etape.SeLever);
        }

        // ───── 4. Il se lève, et on sait ce que c'est ─────

        void SeLever()
        {
            float u = Mathf.Clamp01(depuis / DureeLever);
            // il s'y reprend à deux fois
            PoserDebout(Mathf.Clamp01(u * 1.02f - 0.13f * Mathf.Sin(Mathf.Clamp01((u - 0.42f) / 0.36f) * Mathf.PI)));
            if (u < 1f) return;
            Decouverte?.Invoke(Mere, race, PlaceDuVeau);
            Passer(Etape.Decouvrir);
            Nommer();
        }

        void PoserDebout(float u)
        {
            // l'arrière d'abord, puis l'avant
            float ar = Mathf.SmoothStep(0f, 1f, u / 0.55f), av = Mathf.SmoothStep(0f, 1f, (u - 0.4f) / 0.6f);
            Mettre(coucheTete, debout, Mathf.SmoothStep(0f, 1f, u), ar, av);
            PlacerAuSol(out var position, out var sens);
            float tremble = etape == Etape.Decouvrir ? 0.7f * Mathf.Exp(-1.2f * depuis) : Mathf.Clamp01(u * 5f);
            var roule = Quaternion.AngleAxis((1.1f * Mathf.Sin(Time.time * 21f) + 1.6f * Mathf.Sin(Time.time * 4.3f)) * tremble, sens * Vector3.forward);
            // (il penche autour de ses pieds)
            corps.SetPositionAndRotation(PlaceDuVeau + roule * (position - PlaceDuVeau), roule * sens);
        }

        bool finit;

        void Finir()
        {
            if (finit) return;
            finit = true;
            StartCoroutine(Remplacer());
        }

        // Le vrai veau, à la même place et dans le même sens ; on n'enlève l'autre que quand son corps est là.
        IEnumerator Remplacer()
        {
            etape = Etape.Fini;
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
            var vrai = Mere.FaireNaitre(sexe, PlaceDuVeau, capDuVeau, robe);
            var enPlus = new List<Renderer>();
            foreach (var r in vrai.GetComponentsInChildren<Renderer>()) if (r.enabled) { r.enabled = false; enPlus.Add(r); }
            yield return null;
            foreach (var r in enPlus) if (r) r.enabled = true;
            veau.gameObject.SetActive(false);
            Installee = false;
            Quitter();
            // (la caméra revient à John avant que ce mini-jeu disparaisse)
            for (float t = 0f; t < 1.5f; t += Time.deltaTime) yield return null;
            Destroy(gameObject);
        }

        // ───── Ce qu'on dessine : le corps mou, le nom ─────

        protected override void LateUpdate()
        {
            base.LateUpdate();   // (la caméra)
            if (etape <= Etape.Relache && Installee && mou != null && Mere && Mere.CorpsVivant)
            {
                SuivreLeCorpsMou();
                // ce qui est encore dans la vache ne se voit pas
                Vector3 n = -transform.forward;
                Couper(new Vector4(n.x, n.y, n.z, -Vector3.Dot(n, Mere.CorpsVivant.Ouverture)));
            }
            if (nom) nom.alpha = Mathf.MoveTowards(nom.alpha, etape == Etape.Decouvrir && depuis < regl.secondesDuNom - 0.3f ? 1f : 0f, Time.deltaTime / 0.3f);
        }

        static CanvasGroup Toile(Transform parent, string titre, float l, float h)
        {
            var o = new GameObject(titre, typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
            var canvas = o.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 6;
            var r = (RectTransform)o.transform;
            r.SetParent(parent, false);
            r.sizeDelta = new Vector2(l, h);
            r.localScale = Vector3.one * 0.001f;   // (en millimètres)
            var groupe = o.GetComponent<CanvasGroup>();
            groupe.interactable = groupe.blocksRaycasts = false;
            groupe.alpha = 0f;
            return groupe;
        }

        static readonly Color Clair = new Color32(250, 243, 228, 255), Or = new Color32(246, 205, 120, 255), Ombre = new Color32(24, 17, 11, 255);
        CanvasGroup nom;

        // Le nom de sa race en grand, ses deux qualités dessous, au-dessus de lui.
        void Nommer()
        {
            nom = Toile(transform, "Sa race", 1500f, 330f);
            InteractionMangeoire.Dessin(nom.transform, "Halo", -100f, -120f, 1700f, 570f).color = new Color(Ombre.r, Ombre.g, Ombre.b, 0.8f);
            InteractionMangeoire.Ecrire(nom.transform, 0f, 20f, 1500f, 180f, 150, Clair, titre: true).text = race.nom;
            var traits = regl.Traits(race).ConvertAll(t => Langue.T(t));
            InteractionMangeoire.Ecrire(nom.transform, 0f, 200f, 1500f, 90f, 66, Or).text = string.Join("   |   ", traits);
            Vector3 ou = PlaceDuVeau + Vector3.up * (0.98f * taille + 0.2f), oeil = transform.TransformPoint(PositionCadrage);
            nom.transform.SetPositionAndRotation(ou, Quaternion.LookRotation(ou - oeil));
            Dit?.Invoke($"il s'est levé : {race.nom}");
        }
    }
}
