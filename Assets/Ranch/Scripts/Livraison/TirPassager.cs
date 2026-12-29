using UnityEngine;

namespace Ranch
{
    // LE PASSAGER TIRE PAR SA FENÊTRE (2026-12-27, 15e essai de Benjamin : « c'est beaucoup trop facile », « il n'y avait pas vraiment de confrontation » :
    // assis, les Hill ne tiraient jamais). Pour les Hill qui poursuivent John, et pour l'homme de main de John.
    //  - Il voit sa cible de son côté : la vitre descend, il se penche dehors, tire quelques balles, puis il rentre et ça recommence.
    //  - La même pose que John à sa fenêtre (PoseFenetre), en miroir : il couvre la droite et l'arrière, jamais la gauche. La remorque arrête ses balles.
    // Celui qui le commande appelle Couvrir à chaque image (GuetHill, HommeDeJohn) ; plus d'appel : il rentre. Le pistolet, la balle : ArmePnj.
    // (après PoseAssisePnj, qui l'assoit)
    [DefaultExecutionOrder(1010)]
    public class TirPassager : MonoBehaviour
    {
        const float DureeSortie = 0.35f, PremiereRafale = 1.2f;   // s
        const float PorteeHill = 32f, PorteeAllie = 42f;          // m
        static readonly Vector2 Balles = new Vector2(2f, 4f), Repos = new Vector2(1.4f, 2.4f);

        HommeDeMain homme;
        LivraisonProtegee mission;
        ArmePnj arme;
        PoseAssisePnj pose;
        Animator anim;
        Vehicule vehicule;
        TirParLaVitre.Vitre vitre;
        Transform cible;
        bool allie, ligne;
        int demandeA = -1, tirsDebut, balles;
        float sorti, prochaineRafale, finRafale, prochainRegard, ligneVue = -10f, lacet, vitesseLacet;
        static readonly RaycastHit[] touches = new RaycastHit[32];

        // Il est dehors, l'arme au bout du bras.
        public bool Dehors => sorti > 0.5f;

        public static TirPassager De(HommeDeMain h, LivraisonProtegee m, bool allie)
        {
            var t = h.GetComponent<TirPassager>();
            if (t) return t;
            t = h.gameObject.AddComponent<TirPassager>();
            t.homme = h;
            t.mission = m;
            t.allie = allie;
            t.arme = ArmePnj.De(h.transform);
            t.arme.AvecJohn = allie;
            t.arme.Journal = LivraisonProtegee.NoterUnTirDePnj;
            t.anim = h.GetComponentInChildren<Animator>();
            return t;
        }

        // À chaque image : il tire sur ceux qu'il peut avoir, de la place passager de ce véhicule.
        public void Couvrir(Vehicule v)
        {
            if (homme.AuSol || !homme.Assis) return;
            if (vehicule != v)
            {
                vitre?.Remettre();
                vehicule = v;
                var porte = PassagerVehicule.Portiere(v);
                var rendu = porte ? porte.GetComponent<MeshRenderer>() : null;
                vitre = TirParLaVitre.Vitre.Verre(rendu) >= 0 ? new TirParLaVitre.Vitre(rendu, 1f) : null;
                prochaineRafale = Time.time + PremiereRafale;
            }
            if (Time.time - derniereDemande > 2f) prochaineRafale = Mathf.Max(prochaineRafale, Time.time + PremiereRafale);
            derniereDemande = Time.time;
            demandeA = Time.frameCount;
        }
        float derniereDemande = -10f;

        // Touché : il rentre tout de suite, et n'en ressort pas avant tant de secondes.
        public void SeBaisser(float secondes) => prochaineRafale = Mathf.Max(prochaineRafale, Time.time + secondes);

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || !vehicule) return;
            if (homme.AuSol || !homme.Assis) { Finir(); return; }
            pose = homme.GetComponent<PoseAssisePnj>();
            bool demande = Time.frameCount - demandeA <= 1;
            if (demande && Time.time >= prochainRegard)
            {
                prochainRegard = Time.time + 0.12f;
                Chercher();
            }
            if (!demande) ligne = false;
            if (ligne) ligneVue = Time.time;
            bool tire = demande && cible && Time.time >= prochaineRafale && Time.time - ligneVue < 0.7f;
            sorti = Mathf.MoveTowards(sorti, tire ? 1f : 0f, dt / DureeSortie);
            if (vitre != null) vitre.Avancer(tire || sorti > 0f, dt);
            arme.PoseAilleurs = true;
            if (!tire)
            {
                if (finRafale > 0f) { arme.Baisser(); finRafale = 0f; prochaineRafale = Mathf.Max(prochaineRafale, Time.time + 0.4f); }
                if (sorti <= 0f && arme.Sortie) arme.Ranger();
                return;
            }
            if (finRafale <= 0f)
            {
                balles = Mathf.RoundToInt(Random.Range(Balles.x, Balles.y));
                tirsDebut = arme.Tirs;
                finRafale = Time.time + 1.6f + balles * 1.2f;
                arme.SaVoiture = vehicule.transform;
                arme.Braquer(cible);
            }
            arme.Precision = mission.Adresse(allie, cible) * (Mathf.Abs(Vitesse) > 3f ? 0.8f : 1f);
            if (!allie) arme.DegatsJoueur = mission.Reglages.degatsDeLeursBalles;
            if (sorti >= 0.98f && ligne) { if (!arme.Tire || arme.Cible != cible) arme.Feu(cible); }
            else arme.CesserLeFeu();
            if (arme.Tirs - tirsDebut < balles && Time.time < finRafale) return;
            // la rafale est finie : il rentre la tête
            arme.Baisser();
            finRafale = 0f;
            prochaineRafale = Time.time + Random.Range(Repos.x, Repos.y) * (allie ? 1f : mission.Reglages.ReposRafale);
            cible = null;
        }

        float Vitesse => vehicule is VehiculeAMoteur m ? m.Vitesse : 0f;

        // La cible : la même tant qu'il l'a ; sinon, une qu'il peut toucher d'ici.
        void Chercher()
        {
            float portee = allie ? PorteeAllie : PorteeHill;
            if (cible && LivraisonProtegee.AViser(cible) && !(allie && mission.PlusUrgent(cible)) && Peut(cible, portee)) { ligne = true; return; }
            ligne = false;
            if (finRafale > 0f && cible && LivraisonProtegee.AViser(cible) && Time.time - ligneVue < 0.7f) return;   // (une haie passe entre eux)
            Transform mieux = null;
            float note = float.MaxValue;
            foreach (var t in mission.Cibles(allie))
            {
                float n = (t.position - transform.position).magnitude * Random.Range(0.6f, 1.4f) + mission.Delaisse(t);
                if (!allie && t == mission.Joueur.transform) n -= 15f;   // (les Hill : John d'abord ; Benjamin, 28/12)
                if (n >= note || !Peut(t, portee)) continue;
                note = n;
                mieux = t;
            }
            if (mieux) { cible = mieux; ligne = true; }
        }

        static Vector3 Miroir(Vector3 v) => new Vector3(-v.x, v.y, v.z);

        // Son lacet dans le miroir (0 : devant ; -90 : par sa fenêtre), et la crosse là-bas.
        float Lacet(Vector3 point)
        {
            Vector3 v = vehicule.transform.InverseTransformPoint(point) - new Vector3(0.9f, 1.7f, 0.2f);
            return -Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg;
        }

        bool Peut(Transform t, float portee)
        {
            Vector3 point = ArmePnj.PointVise(t);
            float l = Lacet(point);
            if (l > PoseFenetre.ADroite || l < PoseFenetre.Derriere) return false;
            var v = vehicule.transform;
            PoseFenetre.Lire(l, 0f, out _, out Vector3 crosse, out _);
            Vector3 canon = v.TransformPoint(Miroir(crosse)), vers = point - canon;
            canon += vers.normalized * 0.2f;
            if (vers.magnitude > portee || !PoseFenetre.Libre(Miroir(v.InverseTransformPoint(canon)), Miroir(v.InverseTransformPoint(point)))) return false;
            // rien entre eux : ni haie, ni remorque, ni un autre pick-up
            var sienne = ArmePnj.VoitureDe(t);
            int n = Physics.RaycastNonAlloc(canon, vers.normalized, touches, vers.magnitude, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var c = touches[i].transform;
                if (c.IsChildOf(transform) || c.IsChildOf(t)) continue;
                bool remorque = c.GetComponentInParent<Remorque>();
                if (!remorque && (c.IsChildOf(v) || (sienne && c.IsChildOf(sienne)))) continue;
                return false;
            }
            return true;
        }

        // Il n'est plus assis, ou il est tombé.
        void Finir()
        {
            vitre?.Remettre();
            vitre = null;
            vehicule = null;
            cible = null;
            sorti = finRafale = 0f;
            ligne = false;
            if (!arme) return;
            arme.PoseAilleurs = false;
            arme.SaVoiture = null;
            arme.Baisser();
        }

        void OnDisable() => Finir();

        // ───── Le corps ─────

        void LateUpdate()
        {
            if (!vehicule) return;
            vitre?.Dessiner(vehicule.transform);
            if (sorti <= 0f || !pose || !pose.Mesuree || !anim || !anim.isHuman) return;
            float s = Mathf.SmoothStep(0f, 1f, sorti);
            Transform O(HumanBodyBones b) => anim.GetBoneTransform(b);
            Transform hanches = O(HumanBodyBones.Hips), colonne = O(HumanBodyBones.Spine), tete = O(HumanBodyBones.Head);
            Transform epaule = O(HumanBodyBones.RightUpperArm), coude = O(HumanBodyBones.RightLowerArm), main = O(HumanBodyBones.RightHand);
            if (!hanches || !colonne || !tete || !epaule || !coude || !main) return;

            Vector3 point = cible ? ArmePnj.PointVise(cible) : vehicule.transform.TransformPoint(new Vector3(8f, 1.7f, 4f));
            lacet = Mathf.SmoothDamp(lacet, PoseFenetre.Borner(Lacet(point)), ref vitesseLacet, 0.07f, 900f, Time.deltaTime);
            float haut = Mathf.Asin(Mathf.Clamp((point - tete.position).normalized.y, -1f, 1f)) * Mathf.Rad2Deg;
            PoseFenetre.Lire(lacet, haut, out Vector3 yeux, out Vector3 crosse, out float buste);

            Vector3 cible_ = vehicule.DansLaCabine(Miroir(yeux)), regard = Vector3.ProjectOnPlane(point - cible_, Vector3.up).normalized;

            // le corps se tourne, se penche dehors et se soulève du siège : la tête va où va celle de John, en miroir (assis, il est plus bas que lui)
            Vector3 voulue = Vector3.Lerp(tete.position, cible_ - regard * 0.1f - Vector3.up * 0.087f, s);
            colonne.rotation = Quaternion.AngleAxis(-buste * s, Vector3.up) * colonne.rotation;
            hanches.position += Vector3.ClampMagnitude(Vector3.ProjectOnPlane(voulue - tete.position, Vector3.up) * 0.35f, 0.18f);
            colonne.rotation = Quaternion.FromToRotation(tete.position - colonne.position, voulue - colonne.position) * colonne.rotation;
            hanches.position += Vector3.ClampMagnitude(voulue - tete.position, 0.4f);
            tete.rotation = Quaternion.AngleAxis(Mathf.Clamp(-lacet + buste, -70f, 70f) * s, Vector3.up) * tete.rotation;

            pose.Caler(1f, 0f);   // ses pieds restent au plancher

            // le bras : du siège, par le milieu de la fenêtre, jusqu'au bout
            Vector3 depart = new Vector3(0.44f, 1.47f, 0.33f), fenetre = new Vector3(0.70f, 1.73f, 0.27f);
            Vector3 lieu = vehicule.DansLaCabine(Vector3.Lerp(Vector3.Lerp(depart, fenetre, s), Vector3.Lerp(fenetre, Miroir(crosse), s), s));
            Vector3 vers = (point - lieu).normalized;
            float saute = arme.PartRecul;
            lieu -= vers * (0.07f * saute);
            GestePnj.PoserBras(epaule, coude, main, lieu, Vector3.down * 0.55f - vers * 0.6f + vehicule.transform.right * 0.5f, Mathf.Clamp01(sorti * 4f));   // (le coude au-dessus de la portière)
            Vector3 sens = Vector3.Slerp((vehicule.transform.right + vehicule.transform.forward * 0.6f + Vector3.up * 0.25f).normalized, vers, s);
            arme.Placer(main.position, Quaternion.LookRotation(sens, Vector3.up) * Quaternion.Euler(-24f * saute, 0f, 0f));
            pose.Mesurer();
        }
    }
}
