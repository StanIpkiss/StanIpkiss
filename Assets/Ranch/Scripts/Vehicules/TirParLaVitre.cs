using UnityEngine;
using UnityEngine.InputSystem;

namespace Ranch
{
    // JOHN TIRE PAR SA FENÊTRE EN CONDUISANT (2026-12-27, Benjamin : « il faudrait que l'arme il sorte la main à la fenêtre comme ça et il tire là où on
    // vise », « il peut pas tirer à l'intérieur de la voiture », « il faut vraiment que ça soit quali »).
    //  - CLIC DROIT tenu : la vitre descend, il se penche, sa main gauche sort avec le pistolet ; la droite reste au volant. Un point au centre : là où on vise.
    //  - CLIC GAUCHE : il tire. Sans viser, il sort le bras, tire (moins précis), puis le rentre. [R] : il rentre le bras, recharge, le ressort.
    //  - La balle part du CANON, dehors, vers le point visé : jamais à travers la cabine. Son propre pick-up ou sa remorque devant : le point s'efface, il ne tire pas.
    //  - En regardant derrière, il sort la tête : il voit le long de sa remorque. Son regard bute là, et à droite au bord de la cabine (RetenirLeRegard).
    // Pour un véhicule qui a une portière vitrée (le PickUp4x4). La pose : PoseFenetre. Le bras et le corps : CorpsJoueurVolant. La balle : Pistolet.
    // Posé tout seul sur le joueur quand il prend le volant. Rien à sauver. (après Vehicule, qui place le joueur ; avant CorpsJoueur)
    [DefaultExecutionOrder(150)]
    public class TirParLaVitre : MonoBehaviour
    {
        const float DureeSortie = 0.26f, DureeRentree = 0.32f;          // s : le bras
        const float ResteDehors = 1.1f, VitreRemonte = 1.6f;            // s : après un tir sans viser ; après avoir rentré le bras
        const float Zoom = 6f, ReculVise = 1.1f, ReculVite = 1.9f;      // degrés
        const float EcartVise = 0.45f, EcartVite = 1.7f, Portee = 80f;  // degrés ; m
        const float ToleranceParMetre = 0.008f;                         // m : les deux roulent, une balle qui passe tout près d'un homme compte

        // Le point au centre de l'écran, au volant : 0, aucun ; sa force ; et une balle qui vient de toucher quelqu'un (1, puis il s'éteint).
        public static float Point { get; private set; }
        public static float Eclat { get; private set; }

        Mains mains;
        Vehicule vehicule;
        PieceOuvrante portiere;
        Pistolet arme;
        Transform cam;
        float sorti, vise, dehorsJusqua = -1f, tirVouluJusqua = -1f, rentreA = -10f;
        float lacet, haut, vitesseLacet;
        Vector3 crosse;
        bool libre;
        Vector3 pointVise;

        // Le bras est dehors, ou il y va : le corps de John se voit (CorpsJoueur).
        public bool Visible => vehicule && arme && arme.ParLaVitre;
        public Pistolet Arme => arme;
        // Penché dehors : la cabine ne le protège plus.
        public bool Dehors => Visible && sorti > 0.5f;
        public float Buste { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() => Point = Eclat = 0f;

        // Il vient de prendre le volant.
        public static void Monter(Mains mains, Vehicule v)
        {
            if (!mains || !mains.Joueur) return;
            var porte = PorteVitree(v);
            var t = mains.Joueur.GetComponent<TirParLaVitre>();
            if (!porte) { if (t) t.Finir(); return; }
            if (!t) t = mains.Joueur.gameObject.AddComponent<TirParLaVitre>();
            t.Finir();
            t.mains = mains;
            t.vehicule = v;
            t.portiere = porte;
            t.cam = mains.CameraJoueur;
            t.vitre = new Vitre(porte.GetComponent<MeshRenderer>());
            t.enabled = true;
        }

        // Il descend (avant qu'il reprenne ce qu'il avait en main).
        public static void Quitter(Mains mains)
        {
            var t = mains && mains.Joueur ? mains.Joueur.GetComponent<TirParLaVitre>() : null;
            if (t) t.Finir();
        }

        static PieceOuvrante PorteVitree(Vehicule v)
        {
            foreach (var p in v.GetComponentsInChildren<PieceOuvrante>(true))
                if (p.Entree && Vitre.Verre(p.GetComponent<MeshRenderer>()) >= 0) return p;
            return null;
        }

        void Finir()
        {
            Ranger();
            if (vehicule) vehicule.PencheConducteur = Vector3.zero;
            vitre?.Remettre();
            vitre = null;
            vehicule = null;
            portiere = null;
            enabled = false;
        }

        void OnDisable() => Point = Eclat = 0f;

        void Ranger()
        {
            if (arme && arme.ParLaVitre) arme.Ranger();
            arme = null;
            sorti = vise = Point = Eclat = 0f;
            dehorsJusqua = tirVouluJusqua = -1f;
            if (mains && mains.Joueur) mains.Joueur.ZoomVisee = 0f;
        }

        Pistolet SonPistolet()
        {
            if (mains.Inventaire) foreach (var c in mains.Inventaire.Cases) if (c is Pistolet p && p) return p;
            return null;
        }

        bool Peut() => Cursor.lockState == CursorLockMode.Locked && Time.timeScale > 0f && !mains.Occupe && !mains.MenuOuvert && !DialoguePnj.DialogueBloquant
                       && !PoingsJoueur.KO && !portiere.Ouverte;

        // ───── Ce qu'il demande ─────

        void Update()
        {
            if (!vehicule || !mains || mains.Vehicule != vehicule) { Finir(); return; }
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            if (arme && !arme.ParLaVitre) { arme = null; Ranger(); vehicule.PencheConducteur = Vector3.zero; }   // (une partie rechargée)
            if (arme && mains.MiniJeuEnCours) { Ranger(); vehicule.PencheConducteur = Vector3.zero; }   // (on le sort de force)
            var souris = Mouse.current;
            bool peut = Peut() && souris != null;
            bool tient = peut && souris.rightButton.isPressed, clic = peut && souris.leftButton.wasPressedThisFrame;
            var clavier = Keyboard.current;
            bool recharger = peut && clavier != null && clavier.rKey.wasPressedThisFrame;
            if ((tient || clic || recharger) && !arme) Prendre();
            if (!arme) { retenu = false; vitre.Avancer(false, dt); return; }

            if (clic) { dehorsJusqua = Time.time + ResteDehors; tirVouluJusqua = Time.time + DureeSortie + 0.25f; }
            if (recharger) arme.CommencerARecharger();
            if (clic && arme.Balles <= 0 && !arme.Recharge) { arme.CommencerARecharger(); tirVouluJusqua = -1f; }

            bool dehors = peut && !arme.Recharge && (tient || Time.time < dehorsJusqua);
            sorti = Mathf.MoveTowards(sorti, dehors ? 1f : 0f, dt / (dehors ? DureeSortie : DureeRentree));
            if (tient || dehors || sorti > 0f) RetenirLeRegard(dt); else retenu = false;
            vise = Mathf.MoveTowards(vise, dehors && tient ? 1f : 0f, dt / 0.16f);
            mains.Joueur.ZoomVisee = Zoom * Mathf.SmoothStep(0f, 1f, vise);
            Eclat = Mathf.MoveTowards(Eclat, 0f, dt / 0.22f);
            vitre.Avancer(true, dt);
            if (sorti > 0f || arme.Recharge) rentreA = Time.time;
            if (!dehors && sorti <= 0f && !arme.Recharge && Time.time - rentreA > VitreRemonte) { Ranger(); vehicule.PencheConducteur = Vector3.zero; return; }

            // la tête et le bras suivent le regard, avec un peu de poids ; passer de sa droite à derrière lui : il se retourne par la gauche
            float versLacet = PoseFenetre.Borner(Mathf.DeltaAngle(vehicule.transform.eulerAngles.y, cam.eulerAngles.y));
            lacet = Mathf.SmoothDamp(lacet, versLacet, ref vitesseLacet, 0.05f, 900f, dt);
            haut = -Mathf.DeltaAngle(0f, cam.eulerAngles.x);
            PoseFenetre.Lire(lacet, haut, out var tete, out var voulue, out float buste);
            float s = Mathf.SmoothStep(0f, 1f, sorti);
            Buste = buste * s;
            vehicule.PencheConducteur = (tete - PoseFenetre.Yeux) * s;
            // la main part du volant et passe par le milieu de la fenêtre
            Vector3 depart = new Vector3(-0.44f, 1.47f, 0.33f), fenetre = new Vector3(-0.70f, 1.73f, 0.27f);
            crosse = Vector3.Lerp(Vector3.Lerp(depart, fenetre, s), Vector3.Lerp(fenetre, voulue, s), s);
        }

        // L'arme dehors, il ne regarde que là où il peut la tenir. Il la sort en regardant ailleurs : son regard y vient d'abord, vite mais sans saut.
        bool retenu;
        float suivi, marge;
        void RetenirLeRegard(float dt)
        {
            float regard = Mathf.DeltaAngle(vehicule.transform.eulerAngles.y, cam.eulerAngles.y);
            if (!retenu)
            {
                retenu = true;
                suivi = PoseFenetre.Depart(regard);
                marge = PoseFenetre.Depasse(suivi);
            }
            marge = Mathf.MoveTowards(marge, 0f, 420f * dt);
            suivi = PoseFenetre.Retenir(suivi, regard, marge);
            float trop = Mathf.DeltaAngle(regard, suivi);
            if (Mathf.Abs(trop) > 0.001f) mains.Joueur.transform.Rotate(0f, trop, 0f);
        }

        void Prendre()
        {
            arme = SonPistolet();
            if (!arme) return;
            arme.SortirParLaVitre(mains);
            sorti = vise = 0f;
            rentreA = Time.time;
            vitesseLacet = 0f;
            lacet = PoseFenetre.Borner(Mathf.DeltaAngle(vehicule.transform.eulerAngles.y, cam.eulerAngles.y));
        }

        // ───── L'arme dehors, et la balle (tout le monde a bougé, la caméra est en place) ─────

        void LateUpdate()
        {
            if (!vehicule) return;
            vitre.Dessiner(vehicule.transform);
            if (!Visible) { Point = 0f; return; }
            ChercherLePoint();
            PlacerArme(null, 0f);
            Vector3 canon = arme.Canon;
            libre = LigneLibre(canon);
            float fort = sorti >= 0.98f ? libre ? 1f : 0.22f : 0f;
            Point = fort <= 0f ? 0f : Mathf.MoveTowards(Point, fort, Time.deltaTime * 9f);
            if (sorti < 0.98f || Time.time > tirVouluJusqua || !arme.PretATirer) return;
            tirVouluJusqua = -1f;
            if (!libre) return;
            Physics.SyncTransforms();   // (les voitures là où elles sont à cette image)
            float ecart = Mathf.Lerp(EcartVite, EcartVise, vise);
            arme.TirerParLaVitre(canon, pointVise - canon, ecart, ToleranceParMetre, ASoi, out bool touche, out _);
            mains.Joueur.Recul(Mathf.Lerp(ReculVite, ReculVise, vise));
            if (touche) Eclat = 1f;
        }

        static readonly RaycastHit[] touches = new RaycastHit[32];

        // Son pick-up, sa remorque, lui.
        bool ASoi(Transform t)
        {
            if (t.IsChildOf(vehicule.transform) || t.IsChildOf(mains.Joueur.transform) || HommeDeMain.Ami(t)) return true;
            var tiree = vehicule is VehiculeAMoteur m ? m.RemorqueTiree : null;
            return tiree && t.IsChildOf(tiree.transform);
        }

        // Ce qu'il y a sous le point, au centre de l'écran.
        void ChercherLePoint()
        {
            pointVise = cam.position + cam.forward * Portee;
            float pres = Portee;
            Transform obstacle = null;
            int n = Physics.RaycastNonAlloc(cam.position, cam.forward, touches, Portee, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                if (touches[i].distance >= pres || touches[i].distance < 1.2f || ASoi(touches[i].transform)) continue;
                pres = touches[i].distance;
                pointVise = touches[i].point;
                obstacle = touches[i].transform;
            }
            // dans une voiture : l'homme, pas la boîte qui l'entoure
            if (Pistolet.AssisVise(cam.position, cam.forward, Portee, pres, obstacle, 0.13f, ToleranceParMetre, out _, out Vector3 lui)) pointVise = lui;
        }

        // Ni sa carrosserie ni sa remorque entre le canon et le point.
        bool LigneLibre(Vector3 canon)
        {
            if (Mathf.Abs(Mathf.DeltaAngle(lacet, Mathf.DeltaAngle(vehicule.transform.eulerAngles.y, cam.eulerAngles.y))) > 14f) return false;
            var v = vehicule.transform;
            if (!PoseFenetre.Libre(v.InverseTransformPoint(canon), v.InverseTransformPoint(pointVise))) return false;
            var tiree = vehicule is VehiculeAMoteur m ? m.RemorqueTiree : null;
            if (!tiree) return true;
            Vector3 vers = pointVise - canon;
            int n = Physics.RaycastNonAlloc(canon, vers.normalized, touches, vers.magnitude, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) if (touches[i].transform.IsChildOf(tiree.transform)) return false;
            return true;
        }

        // Le pistolet au bout du bras. « epaule » : la main ne va pas plus loin que « bras » (CorpsJoueur, une fois le corps posé).
        public void PlacerArme(Vector3? epaule, float bras)
        {
            Vector3 lieu = vehicule.DansLaCabine(crosse);
            float s = Mathf.SmoothStep(0f, 1f, sorti);
            Vector3 vers = pointVise - lieu;
            // en sortant, le canon pointe d'abord vers la vitre
            Vector3 sens = Vector3.Slerp((-vehicule.transform.right + vehicule.transform.forward * 0.6f + Vector3.up * 0.25f).normalized, vers.normalized, s);
            if (s > 0.98f && !libre && Mathf.Abs(versDroite) > 0f) sens = Quaternion.AngleAxis(-versDroite, Vector3.up) * sens;
            float r = arme.PartRecul;
            var rotation = Quaternion.LookRotation(sens, Vector3.up) * Quaternion.Euler(-arme.Releve * r, 0f, 0f);
            lieu -= sens * (arme.ReculArme * r);
            if (epaule.HasValue)
            {
                Vector3 poignet = lieu + rotation * arme.PoignetGaucheSeul, e = poignet - epaule.Value;
                if (e.magnitude > bras) lieu += e.normalized * (bras - e.magnitude);
            }
            arme.transform.SetPositionAndRotation(lieu, rotation);
        }

        // Trop à droite pour tirer : le canon reste devant, il ne traverse pas la cabine.
        float versDroite
        {
            get
            {
                float regard = Mathf.DeltaAngle(vehicule.transform.eulerAngles.y, cam.eulerAngles.y);
                return regard > PoseFenetre.ADroite && regard <= 115f ? regard - PoseFenetre.ADroite : 0f;
            }
        }

        // ───── La vitre de sa portière ─────

        Vitre vitre;

        // Elle descend dans la portière quand il sort le bras. Le maillage ne se lit pas en jeu : son verre est dessiné à part (un sous-maillage) le temps de glisser.
        // (TirPassager : la même, à droite)
        public class Vitre
        {
            const float Duree = 0.24f;
            readonly Vector3 enBas;   // m, repère du véhicule : le long de la vitre, qui penche
            readonly MeshRenderer rendu;
            readonly Mesh maillage;
            readonly Material[] matieres;
            readonly int verre;
            float basse;
            bool sansVerre;

            public static int Verre(MeshRenderer r)
            {
                if (!r) return -1;
                var m = r.sharedMaterials;
                for (int i = 0; i < m.Length; i++) if (m[i] && m[i].name.Contains("Glass")) return i;
                return -1;
            }

            // « cote » : -1, celle du conducteur ; 1, celle du passager.
            public Vitre(MeshRenderer r, float cote = -1f)
            {
                enBas = new Vector3(0.135f * cote, -0.42f, 0f);
                rendu = r;
                matieres = r.sharedMaterials;
                verre = Verre(r);
                maillage = r.GetComponent<MeshFilter>().sharedMesh;
            }

            public void Avancer(bool ouvrir, float dt)
            {
                basse = Mathf.MoveTowards(basse, ouvrir ? 1f : 0f, dt / Duree);
                if (basse > 0f != sansVerre) Montrer(basse <= 0f);
            }

            public void Remettre()
            {
                basse = 0f;
                if (sansVerre) Montrer(true);
            }

            // Sans sa dernière matière, ce sous-maillage n'est plus dessiné.
            void Montrer(bool oui)
            {
                sansVerre = !oui;
                if (!rendu) return;
                if (oui) { rendu.sharedMaterials = matieres; rendu.forceRenderingOff = false; return; }
                if (verre == matieres.Length - 1)
                {
                    var reste = new Material[verre];
                    System.Array.Copy(matieres, reste, verre);
                    rendu.sharedMaterials = reste;
                }
                else rendu.forceRenderingOff = true;
            }

            public void Dessiner(Transform vehicule)
            {
                if (!sansVerre || !rendu) return;
                var ici = rendu.localToWorldMatrix;
                int couche = rendu.gameObject.layer;
                if (basse < 1f) Graphics.DrawMesh(maillage, Matrix4x4.Translate(vehicule.TransformVector(enBas * basse)) * ici, matieres[verre], couche, null, verre, null, false);
                if (!rendu.forceRenderingOff) return;
                for (int i = 0; i < matieres.Length && i < maillage.subMeshCount; i++) if (i != verre) Graphics.DrawMesh(maillage, ici, matieres[i], couche, null, i);
            }
        }
    }
}
