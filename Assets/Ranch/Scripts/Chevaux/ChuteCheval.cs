using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Ranch
{
    // La chute du cheval qui percute un obstacle au galop (déclenchée par Cheval.Chuter), à la Red Dead Redemption :
    //  - le CAVALIER est projeté (le joueur devient un corps physique, il vole puis roule au sol) ; la caméra se renverse puis se redresse ;
    //  - le CHEVAL devient un ragdoll : ses os reçoivent des corps physiques (capsules et articulations, posés au moment de la chute à partir de
    //    la forme du modèle) et il bascule et roule selon sa vitesse et le choc ;
    //  - quelques secondes plus tard, le cavalier se relève (le cheval aussi, en se redressant en une seconde et demie).
    // Posé tout seul sur le cheval (Cheval.Awake) quand il a le modèle animé (« ModeleAnime », voir Docs/Chevaux.md) ; sans lui, le cavalier est quand
    // même projeté et le cheval reste étourdi un instant.
    // Les tailles et limites des articulations sont des estimations à régler à l'œil (tableau `Segments`).
    public class ChuteCheval : MonoBehaviour
    {
        [Header("Durées (s)")]
        [SerializeField, Min(0.5f)] float auSolMin = 2.5f;
        [SerializeField, Min(1f)] float auSolMax = 7f;
        [SerializeField, Min(0.2f)] float relevage = 1.5f;
        [Tooltip("Le cavalier se relève cette durée après s'être immobilisé.")]
        [SerializeField, Min(0f)] float joueurAuSol = 1.5f;
        [Header("Physique")]
        [SerializeField, Min(50f)] float masseCheval = 500f;
        [Tooltip("Part de la vitesse du cheval gardée par le cavalier projeté.")]
        [SerializeField, Range(0f, 1.5f)] float partVitesseJoueur = 0.9f;
        [Tooltip("Vitesse verticale (m/s) donnée au cavalier.")]
        [SerializeField, Min(0f)] float lancerJoueur = 4f;
        [Tooltip("Rotation (rad/s) du cheval vers l'avant, au galop : il bascule sur le nez.")]
        [SerializeField, Min(0f)] float basculeCheval = 3.5f;
        [Tooltip("Le tonus des articulations (par kg du segment) : plus il est haut, moins les membres balancent.")]
        [SerializeField, Min(0f)] float amortissementArticulations = 1.5f;
        [Header("Son")]
        [Tooltip("Le corps qui tombe (un tiré au hasard ; vide : muet). Pack « All In One Horse » : Body_Falls/Horse_Body_Fall_Ground_*.")]
        [SerializeField] AudioClip[] sonsChute = new AudioClip[0];
        [Tooltip("Secondes entre le choc et le bruit du corps au sol (le temps qu'il bascule).")]
        [SerializeField, Min(0f)] float delaiSonChute = 0.35f;
        [SerializeField, Range(0f, 1f)] float volumeChute = 1f;

        // Un corps du ragdoll : un os, la capsule qui le couvre, son articulation avec le corps du dessus.
        // Dimensions en mètres DU MODÈLE (avant l'échelle du prefab).
        struct Def
        {
            public string nom, os, fin, parent;
            public float rayon, masse, limX, limY, limZ;
            public Def(string nom, string os, string fin, string parent, float rayon, float masse, float limX, float limY, float limZ)
            { this.nom = nom; this.os = os; this.fin = fin; this.parent = parent; this.rayon = rayon; this.masse = masse; this.limX = limX; this.limY = limY; this.limZ = limZ; }
        }

        static readonly Def[] Segments =
        {
            new Def("bassin", "pelvis", "spine_2", null, 0.115f, 90f, 0, 0, 0),
            new Def("poitrail", "spine_3", "neck_1", "bassin", 0.115f, 130f, 20, 12, 12),
            new Def("cou", "neck_1", "head", "poitrail", 0.055f, 40f, 70, 40, 30),
            new Def("tete", "head", "*museau", "cou", 0.05f, 25f, 70, 35, 25),
            new Def("avG_haut", "f_leg_1_L", "f_leg_3_L", "poitrail", 0.04f, 40f, 75, 12, 20),
            new Def("avG_bas", "f_leg_3_L", "f_leg_5_L", "avG_haut", 0.022f, 18f, 70, 5, 5),
            new Def("avD_haut", "f_leg_1_R", "f_leg_3_R", "poitrail", 0.04f, 40f, 75, 12, 20),
            new Def("avD_bas", "f_leg_3_R", "f_leg_5_R", "avD_haut", 0.022f, 18f, 70, 5, 5),
            new Def("arG_haut", "b_leg_1_L", "b_leg_3_L", "bassin", 0.05f, 50f, 75, 12, 20),
            new Def("arG_bas", "b_leg_3_L", "b_leg_5_L", "arG_haut", 0.025f, 22f, 70, 5, 5),
            new Def("arD_haut", "b_leg_1_R", "b_leg_3_R", "bassin", 0.05f, 50f, 75, 12, 20),
            new Def("arD_bas", "b_leg_3_R", "b_leg_5_R", "arD_haut", 0.025f, 22f, 70, 5, 5),
        };

        class Corps
        {
            public Def def;
            public Transform os;
            public Vector3 centreLocal, directionLocale;
            public float longueur;       // m, dans le monde
            public Rigidbody rb;
        }

        Cheval cheval;
        Vector3 impactPoint, impactNormale;   // le choc : sur l'obstacle, normale à plat tournée vers le cheval
        GameObject paroi;                     // mur invisible posé là le temps de la chute : les pattes ne passent pas entre les lisses d'une clôture
        Animator animator;
        Transform[] tous;
        Vector3[] reposPosition;
        Quaternion[] reposRotation;
        readonly List<Corps> corps = new List<Corps>();
        readonly List<Collider> collidersRagdoll = new List<Collider>();
        SkinnedMeshRenderer[] rendus;
        bool pret;
        Transform racineModele;
        float echelle = 1f;
        Collider[] collidersJoueur = new Collider[0];   // tous ceux du cavalier projeté (sa capsule, ceux de ses enfants) : le ragdoll ne les heurte pas

        void Awake()
        {
            cheval = GetComponent<Cheval>();
            var modele = transform.Find("ModeleAnime");
            animator = modele ? modele.GetComponentInChildren<Animator>(true) : null;
            if (!animator) return;
            racineModele = animator.transform;
            echelle = racineModele.lossyScale.x;
            // La pose du FBX (au repos) : la forme des capsules, et la pose où revenir quand il se relève.
            tous = racineModele.GetComponentsInChildren<Transform>(true).Where(t => t != racineModele).ToArray();
            reposPosition = tous.Select(t => t.localPosition).ToArray();
            reposRotation = tous.Select(t => t.localRotation).ToArray();
            rendus = racineModele.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            var os = new Dictionary<string, Transform>(System.StringComparer.Ordinal);
            foreach (var t in tous) os[t.name] = t;
            foreach (var d in Segments)
            {
                if (!os.TryGetValue(d.os, out var bone)) continue;
                Vector3 a = bone.position, b;
                if (d.fin == "*museau") b = a + (racineModele.forward * 0.16f - racineModele.up * 0.107f) * echelle;
                else if (os.TryGetValue(d.fin, out var fin)) b = fin.position + (d.fin.EndsWith("_5_L") || d.fin.EndsWith("_5_R") ? -racineModele.up * 0.045f * echelle : Vector3.zero);
                else continue;
                if ((b - a).sqrMagnitude < 1e-6f) continue;
                corps.Add(new Corps
                {
                    def = d,
                    os = bone,
                    centreLocal = bone.InverseTransformPoint((a + b) * 0.5f),
                    directionLocale = bone.InverseTransformDirection((b - a).normalized),
                    longueur = (b - a).magnitude,
                });
            }
            pret = corps.Count == Segments.Length;
            if (!pret) Debug.LogWarning($"Ranch : chute du cheval : {corps.Count}/{Segments.Length} os trouvés dans le modèle animé : pas de ragdoll (le cavalier est quand même projeté).", this);
        }

        // Pour les tests (banc d'essai) : le nom, la position, la vitesse et la vitesse de rotation (rad/s) de chaque corps du ragdoll.
        public IEnumerable<(string nom, Vector3 position, Vector3 vitesse, float rotation)> EtatDesCorps()
        {
            foreach (var c in corps) if (c.rb) yield return (c.def.nom, c.os.position, c.rb.linearVelocity, c.rb.angularVelocity.magnitude);
        }

        // Lancé par Cheval.Chuter : `cavalier` est déjà descendu de selle (sa Monture est nulle), `vitesse` est celle du cheval au choc.
        public void Lancer(Mains cavalier, Vector3 vitesse, Vector3 pointChoc, Vector3 normaleChoc)
        {
            impactPoint = pointChoc;
            impactNormale = normaleChoc;
            impactNormale.y = 0f;
            impactNormale = impactNormale.sqrMagnitude > 0.01f ? impactNormale.normalized : -transform.forward;
            enChute = true;
            StartCoroutine(Sequence(cavalier, vitesse));
        }

        // Une chute en cours (de Lancer jusqu'à FinDeChute) : si le cheval est désactivé ou détruit en pleine chute, OnDisable la finit tout de suite.
        bool enChute;
        // La matière des capsules du ragdoll : une seule pour ce cheval (refaite si besoin), détruite avec lui.
        PhysicsMaterial matiere;

        // Désactivé en pleine chute (la coroutine s'arrête) : le ragdoll est défait, le cheval remis debout dans sa pose de repos, l'Animator reprend, et
        // Cheval.FinDeChute rend le corps (sinon EnChute restait vrai et le CharacterController coupé pour toujours).
        void OnDisable()
        {
            if (!enChute) return;
            enChute = false;
            StopAllCoroutines();
            if (pret)
            {
                RetirerPhysique();
                RendreLaMain();
            }
            if (cheval && cheval.EnChute) cheval.FinDeChute();
        }

        void OnDestroy()
        {
            if (matiere) Destroy(matiere);
        }

        // Le corps qui touche le sol, `delaiSonChute` après le choc, là où est le cheval.
        IEnumerator SonDeChute()
        {
            yield return new WaitForSeconds(delaiSonChute);
            var clip = sonsChute[Random.Range(0, sonsChute.Length)];
            if (!clip) yield break;
            var source = GetComponent<AudioSource>();
            if (!source)
            {
                source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 1f;
                source.minDistance = 3f;
                source.maxDistance = 40f;
            }
            source.PlayOneShot(clip, volumeChute);
        }

        IEnumerator Sequence(Mains cavalier, Vector3 vitesse)
        {
            var joueur = cavalier.Joueur;
            ProjeterJoueur(joueur, vitesse);
            if (sonsChute != null && sonsChute.Length > 0) StartCoroutine(SonDeChute());
            if (pret) yield return RagdollEtRelevage(vitesse, joueur);
            else yield return new WaitForSeconds(auSolMin + relevage);
            enChute = false;
            cheval.FinDeChute();
        }

        // ───── Le cavalier ─────

        // Projeté (ChuteJoueur, commun avec la ruade) : il garde une part de la vitesse du cheval, monte un peu, part un peu de côté.
        void ProjeterJoueur(Joueur joueur, Vector3 vitesse)
        {
            Vector3 lateral = Vector3.Cross(Vector3.up, vitesse.sqrMagnitude > 0.01f ? vitesse : transform.forward).normalized;
            ChuteJoueur.Renverser(joueur, vitesse * partVitesseJoueur + Vector3.up * lancerJoueur + lateral * Random.Range(-1.5f, 1.5f), joueurAuSol, auSolMin, auSolMax);
            collidersJoueur = joueur.GetComponentsInChildren<Collider>(true);
        }

        // ───── Le cheval ─────

        IEnumerator RagdollEtRelevage(Vector3 vitesse, Joueur joueur)
        {
            Reculer();
            PoserParoi();
            Activer(vitesse);
            float t = 0f, calme = 0f;
            while (true)
            {
                t += Time.deltaTime;
                bool immobile = corps.All(c => c.rb.linearVelocity.sqrMagnitude < 0.2f && c.rb.angularVelocity.sqrMagnitude < 1f);
                calme = immobile ? calme + Time.deltaTime : 0f;
                if ((calme > 0.8f && t > auSolMin) || t > auSolMax) break;
                yield return null;
            }
            yield return Relever();
        }

        // Le modèle dépasse du CharacterController (la tête surtout) : au choc, le museau et le poitrail sont déjà dans la clôture ou derrière. On
        // recule le cheval jusqu'à ce que tous ses corps soient du bon côté de l'obstacle, avant de les rendre physiques.
        void Reculer()
        {
            float pire = float.NegativeInfinity;
            foreach (var c in corps)
            {
                Vector3 centre = c.os.TransformPoint(c.centreLocal);
                Vector3 axe = c.os.TransformDirection(c.directionLocale) * (c.longueur * 0.5f);
                float marge = c.def.rayon * echelle;
                foreach (var bout in new[] { centre + axe, centre - axe })
                    pire = Mathf.Max(pire, Vector3.Dot(bout - impactPoint, -impactNormale) + marge);
            }
            if (pire > -0.05f) transform.position += impactNormale * (pire + 0.05f);
        }

        // Un mur invisible de l'obstacle (large, haut, mince) : le ragdoll ne peut ni le traverser ni glisser entre les barres. Le cavalier le survole.
        void PoserParoi()
        {
            paroi = new GameObject("Paroi de chute");
            paroi.transform.SetPositionAndRotation(
                new Vector3(impactPoint.x, transform.position.y + 1.5f, impactPoint.z) - impactNormale * 0.15f,
                Quaternion.LookRotation(impactNormale, Vector3.up));
            var boite = paroi.AddComponent<BoxCollider>();
            boite.size = new Vector3(8f, 3f, 0.3f);
            foreach (var cj in collidersJoueur) if (cj) Physics.IgnoreCollision(boite, cj, true);
        }

        // Une place où le cheval debout ne rentre dans rien : d'abord là, sinon de plus en plus loin en s'éloignant de l'obstacle.
        Vector3 PlaceLibre(Vector3 point)
        {
            var cc = GetComponent<CharacterController>();
            if (!cc) return point;
            for (float d = 0f; d <= 3.01f; d += 0.5f)
                for (int k = 0; k < (d == 0f ? 1 : 8); k++)
                {
                    Vector3 p = point + Quaternion.Euler(0f, k * 45f, 0f) * impactNormale * d;
                    if (Physics.Raycast(p + Vector3.up * 2f, Vector3.down, out var sol, 6f, ~0, QueryTriggerInteraction.Ignore)) p = sol.point;
                    float h = Mathf.Max(cc.height, cc.radius * 2f + 0.01f);
                    Vector3 bas = p + Vector3.up * (cc.radius + 0.1f), haut = p + Vector3.up * (h - cc.radius);
                    if (!Physics.CheckCapsule(bas, haut, cc.radius, ~0, QueryTriggerInteraction.Ignore)) return p;
                }
            return point;
        }

        // Les corps physiques sont posés sur les os dans leur pose du moment (les limites des articulations se mesurent depuis cette pose).
        void Activer(Vector3 vitesse)
        {
            string essai = System.Environment.GetEnvironmentVariable("CHUTE_ESSAI") ?? "";   // réglage de mise au point (voir Docs/Tests.md), vide en jeu
            animator.enabled = false;
            foreach (var r in rendus) r.updateWhenOffscreen = true;
            var regard = GetComponentInChildren<RegardCheval>(true);
            if (regard) regard.enabled = false;
            var pilotage = GetComponent<ChevalAnimation>();
            if (pilotage) pilotage.enabled = false;

            // Une seule matière par cheval, gardée d'une chute à l'autre (avant : une nouvelle à chaque chute, jamais détruite).
            if (!matiere) matiere = new PhysicsMaterial("Ragdoll cheval") { dynamicFriction = 0.7f, staticFriction = 0.8f, bounciness = 0f };
            float facteurMasse = masseCheval / Segments.Sum(d => d.masse);
            Vector3 lateral = racineModele.right;
            foreach (var c in corps)
            {
                // La capsule : un enfant de l'os, orienté de l'os vers l'os suivant.
                var objet = new GameObject("Ragdoll " + c.def.nom);
                objet.transform.SetParent(c.os, false);
                objet.transform.localPosition = c.centreLocal;
                objet.transform.localRotation = Quaternion.FromToRotation(Vector3.forward, c.directionLocale);
                float echelleOs = Mathf.Max(0.01f, c.os.lossyScale.x);
                var capsule = objet.AddComponent<CapsuleCollider>();
                if (essai.Contains("sanscollider")) capsule.enabled = false;
                capsule.direction = 2;
                capsule.radius = c.def.rayon * echelle / echelleOs;
                capsule.height = c.longueur / echelleOs + capsule.radius;
                capsule.sharedMaterial = matiere;
                collidersRagdoll.Add(capsule);
                foreach (var cj in collidersJoueur) if (cj) Physics.IgnoreCollision(capsule, cj, true);

                c.rb = c.os.gameObject.AddComponent<Rigidbody>();
                c.rb.mass = c.def.masse * facteurMasse;
                c.rb.linearDamping = 0.05f;
                c.rb.angularDamping = c.def.nom.StartsWith("av") || c.def.nom.StartsWith("ar") ? 2f : c.def.nom == "cou" || c.def.nom == "tete" ? 0.15f : 0.5f;   // les jambes ne fouettent pas
                c.rb.maxAngularVelocity = 12f;
                c.rb.maxDepenetrationVelocity = 2f;
                c.rb.interpolation = RigidbodyInterpolation.None;
                c.rb.collisionDetectionMode = CollisionDetectionMode.Discrete;
                c.rb.solverIterations = 12;
                c.rb.solverVelocityIterations = 6;
            }
            // Les articulations (après les corps : il faut les deux bouts).
            foreach (var c in corps)
            {
                if (c.def.parent == null) continue;
                if (essai.Contains("sansjoint")) continue;
                var parent = corps.First(p => p.def.nom == c.def.parent);
                var joint = c.os.gameObject.AddComponent<ConfigurableJoint>();
                joint.connectedBody = parent.rb;
                joint.autoConfigureConnectedAnchor = true;
                joint.xMotion = joint.yMotion = joint.zMotion = ConfigurableJointMotion.Locked;
                joint.axis = c.os.InverseTransformDirection(lateral);
                joint.secondaryAxis = c.os.InverseTransformDirection(Vector3.up);
                joint.angularXMotion = joint.angularYMotion = joint.angularZMotion = essai.Contains("librejoint") ? ConfigurableJointMotion.Free : ConfigurableJointMotion.Limited;
                joint.lowAngularXLimit = new SoftJointLimit { limit = -c.def.limX };
                joint.highAngularXLimit = new SoftJointLimit { limit = c.def.limX };
                joint.angularYLimit = new SoftJointLimit { limit = c.def.limY };
                joint.angularZLimit = new SoftJointLimit { limit = c.def.limZ };
                joint.projectionMode = JointProjectionMode.None;
                // Le tonus des muscles : l'articulation freine les mouvements (sans ressort : elle ne cherche pas de pose).
                joint.rotationDriveMode = RotationDriveMode.Slerp;
                joint.slerpDrive = new JointDrive { positionSpring = 0f, positionDamper = c.rb.mass * amortissementArticulations * (c.def.nom == "cou" || c.def.nom == "tete" ? 0.2f : 1f), maximumForce = float.MaxValue };
                joint.enableCollision = false;
            }
            // Pas de collision entre les corps du ragdoll (les jambes passent dans le corps : moins de nœuds, pas de tremblements).
            for (int i = 0; i < collidersRagdoll.Count; i++)
                for (int j = i + 1; j < collidersRagdoll.Count; j++)
                    Physics.IgnoreCollision(collidersRagdoll[i], collidersRagdoll[j], true);

            // L'élan : tout part avec le cheval, le tronc bascule vers l'avant (sur le nez), l'arrière-main se soulève.
            float v = vitesse.magnitude;
            float part = Mathf.Clamp01(v / 9f);
            foreach (var c in corps)
            {
                c.rb.linearVelocity = vitesse * 0.8f;   // chaque corps garde sa vitesse : la paroi arrête ce qui la touche, le reste continue et se plie
                if (c.def.nom.StartsWith("ar")) c.rb.linearVelocity += Vector3.up * 2.5f * part;
            }
            var bassin = corps.First(c => c.def.nom == "bassin").rb;
            var poitrail = corps.First(c => c.def.nom == "poitrail").rb;
            bassin.angularVelocity = lateral * basculeCheval * part;
            poitrail.angularVelocity = lateral * basculeCheval * part * 0.7f;
            bassin.AddForce(Vector3.up * 2f * part, ForceMode.VelocityChange);   // (VelocityChange : en m/s, sans tenir compte de la masse)
        }

        // Le cheval se relève : le ragdoll disparaît, la pose couchée est gardée, le corps est reposé debout à cet endroit, puis chaque os revient en une
        // seconde et demie à sa pose de repos ; l'Animator reprend ensuite.
        IEnumerator Relever()
        {
            var pelvis = corps.First(c => c.def.nom == "bassin").os;
            var poitrail = corps.First(c => c.def.nom == "poitrail").os;
            // Où il se relève : sous le bassin, dans le sens de son corps (du bassin vers le poitrail) à plat.
            Vector3 devant = poitrail.position - pelvis.position;
            devant.y = 0f;
            if (devant.sqrMagnitude < 0.01f) devant = transform.forward;
            Vector3 point = pelvis.position;
            if (Physics.Raycast(point + Vector3.up * 2f, Vector3.down, out var sol, 6f, ~0, QueryTriggerInteraction.Ignore)) point = sol.point;

            // Les poses couchées (monde), avant de défaire la physique.
            var positions = tous.Select(t => t.position).ToArray();
            var rotations = tous.Select(t => t.rotation).ToArray();
            RetirerPhysique();
            yield return null;   // les destructions sont faites en fin d'image
            point = PlaceLibre(point);

            // Le corps reposé debout, la pose couchée remise (les os suivent leurs parents : on les replace du haut vers le bas).
            transform.SetPositionAndRotation(point, Quaternion.LookRotation(devant.normalized, Vector3.up));
            for (int i = 0; i < tous.Length; i++) tous[i].SetPositionAndRotation(positions[i], rotations[i]);
            var departPosition = tous.Select(t => t.localPosition).ToArray();
            var departRotation = tous.Select(t => t.localRotation).ToArray();

            float tt = 0f;
            while (tt < 1f)
            {
                tt += Time.deltaTime / relevage;
                float s = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(tt));
                for (int i = 0; i < tous.Length; i++)
                {
                    tous[i].localPosition = Vector3.Lerp(departPosition[i], reposPosition[i], s);
                    tous[i].localRotation = Quaternion.Slerp(departRotation[i], reposRotation[i], s);
                }
                yield return null;
            }
            RendreLaMain();
        }

        // Le ragdoll défait : articulations, corps physiques, capsules et paroi détruits (en fin d'image).
        void RetirerPhysique()
        {
            foreach (var c in corps)
            {
                if (!c.os) continue;
                foreach (var j in c.os.GetComponents<ConfigurableJoint>()) Destroy(j);
            }
            foreach (var c in corps) if (c.rb) Destroy(c.rb);
            foreach (var col in collidersRagdoll) if (col) Destroy(col.gameObject);
            collidersRagdoll.Clear();
            if (paroi) Destroy(paroi);
        }

        // Debout : chaque os à sa pose de repos, l'Animator, le regard et le pilotage des animations reprennent.
        void RendreLaMain()
        {
            for (int i = 0; i < tous.Length; i++) if (tous[i]) tous[i].SetLocalPositionAndRotation(reposPosition[i], reposRotation[i]);
            foreach (var r in rendus) if (r) r.updateWhenOffscreen = false;
            if (!animator) return;
            animator.enabled = true;
            // (Désactivé en pleine chute, le cheval peut être inactif : l'Animator se recale de lui-même à sa réactivation.)
            if (animator.isActiveAndEnabled)
            {
                animator.Rebind();
                animator.Update(0f);
            }
            var regard = GetComponentInChildren<RegardCheval>(true);
            if (regard) regard.enabled = true;
            var pilotage = GetComponent<ChevalAnimation>();
            if (pilotage) pilotage.enabled = true;
        }
    }
}
