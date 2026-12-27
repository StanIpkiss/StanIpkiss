using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // TUÉ D'UNE BALLE (Tomber ; 2026-12-27, 19e essai de Benjamin : « un rigid body et pas une animation », « quand on le tue, il tombe, il s'écroule et
    // c'est instantané ») : le même corps physique ; il s'écroule sur place, à peine poussé par la balle (CombattantPnj.Mourir).
    // UN HOMME RENVERSÉ PAR UN PICK-UP (2026-12-27, 6e essai de Benjamin : « il faudrait que je puisse les écraser », « il faudrait qu'il y ait un rigid
    // body »). Ses os deviennent des corps physiques reliés entre eux : il part avec le choc, roule, et reste à terre. Pas de sang.
    // Comme ChuteCheval : les corps sont posés au moment du choc, sur la pose qu'il avait. Les membres : ceux de l'Animator humanoïde.
    // Les véhicules et le joueur ne butent pas dessus : HommesEtVoitures le pousse devant le pare-chocs ; à terre, on roule dessus.
    public class CorpsFauche : MonoBehaviour
    {
        public class Morceau
        {
            public Rigidbody corps;
            public CapsuleCollider capsule;
            public float rayon;
            public bool tronc;
        }

        class Segment
        {
            public Transform os;
            public Vector3 de, a;
            public float rayon, masse;
            public Segment parent;
            public Rigidbody corps;
            public CapsuleCollider capsule;
            public Vector3 place;      // (sa place et son sens d'avant, pour le relever)
            public Quaternion sens;
        }

        public IReadOnlyList<Morceau> Morceaux => morceaux;
        // On lui a déjà roulé dessus.
        public bool Ecrase { get; set; }

        const float VitesseMax = 17f;   // m/s : au-delà, il s'envolerait
        readonly List<Morceau> morceaux = new List<Morceau>();
        static PhysicsMaterial matiere;

        // « vitesse » : celle du véhicule là où il l'a touché. « ignorer » : ce qu'il ne heurte pas (les véhicules, le joueur). Faux si son modèle n'a pas
        // les os qu'il faut : il tombe alors avec son animation.
        public static CorpsFauche Faucher(Transform homme, Vector3 vitesse, IEnumerable<Collider> ignorer)
        {
            var animator = homme.GetComponentInChildren<Animator>();
            if (!animator || !animator.isHuman) return null;
            var c = homme.gameObject.AddComponent<CorpsFauche>();
            if (c.Construire(animator, vitesse, ignorer)) return c;
            Destroy(c);
            return null;
        }

        // Un corps vient de tomber sous une balle (HommesEtVoitures le tient hors des voitures).
        public static event System.Action<CorpsFauche> Tombe;

        // Mort debout : il lâche tout, là où il est. « balle » : son sens ; « elan » : la vitesse à laquelle il courait.
        public static CorpsFauche Tomber(Transform homme, Vector3 balle, Vector3 elan)
        {
            if (homme.TryGetComponent(out CorpsFauche deja)) return deja;
            var c = Faucher(homme, Vector3.zero, SansHeurter());
            if (!c) return null;
            balle.y = 0f;
            balle = balle.normalized;
            foreach (var s in c.segments)
                s.corps.linearVelocity = elan + balle * (s.corps == c.buste ? 2.2f : s.corps == c.tete ? 1.6f : 0.4f) + Random.insideUnitSphere * 0.15f;
            Tombe?.Invoke(c);
            return c;
        }

        // Ce que ni un corps ni une arme tombée ne heurtent : les voitures, les remorques, le joueur (ils buteraient dessus).
        public static List<Collider> SansHeurter()
        {
            var liste = new List<Collider>();
            void Prendre<T>() where T : Component { foreach (var t in FindObjectsByType<T>(FindObjectsSortMode.None)) foreach (var c in t.GetComponentsInChildren<Collider>()) if (c.enabled && !c.isTrigger) liste.Add(c); }
            Prendre<Vehicule>();
            Prendre<Remorque>();
            Prendre<Joueur>();
            return liste;
        }

        List<Segment> segments;
        readonly List<MonoBehaviour> eteints = new List<MonoBehaviour>();
        Rigidbody buste, tete;
        Animator anim;

        // Essai : il se relève comme avant.
        public void Defaire()
        {
            foreach (var s in segments)
            {
                foreach (var j in s.os.GetComponents<Joint>()) DestroyImmediate(j);
                if (s.capsule) Destroy(s.capsule.gameObject);
            }
            foreach (var s in segments)
            {
                if (s.corps) DestroyImmediate(s.corps);
                s.os.SetLocalPositionAndRotation(s.place, s.sens);
            }
            if (anim) anim.enabled = true;
            foreach (var m in eteints) if (m) m.enabled = true;
            DestroyImmediate(this);
        }

        bool Construire(Animator animator, Vector3 vitesse, IEnumerable<Collider> ignorer)
        {
            Transform Os(HumanBodyBones b) => animator.GetBoneTransform(b);
            Transform bassin = Os(HumanBodyBones.Hips), dos = Os(HumanBodyBones.Chest) ? Os(HumanBodyBones.Chest) : Os(HumanBodyBones.Spine), crane = Os(HumanBodyBones.Head);
            Transform brasG = Os(HumanBodyBones.LeftUpperArm), brasD = Os(HumanBodyBones.RightUpperArm), cuisseG = Os(HumanBodyBones.LeftUpperLeg), cuisseD = Os(HumanBodyBones.RightUpperLeg);
            if (!bassin || !dos || !crane || !brasG || !brasD || !cuisseG || !cuisseD) return false;
            Transform cou = Os(HumanBodyBones.Neck) ? Os(HumanBodyBones.Neck) : crane;
            Vector3 haut = (cou.position - bassin.position).normalized;
            Vector3 droite = Vector3.ProjectOnPlane(brasD.position - brasG.position, haut).normalized, devant = Vector3.Cross(droite, haut);
            float taille = Mathf.Clamp((crane.position - bassin.position).magnitude / 0.62f, 0.8f, 1.3f);   // (1 : un homme d'1,80 m)

            segments = new List<Segment>();
            anim = animator;
            Segment Poser(Transform os, Vector3 de, Vector3 a, float rayon, float masse, Segment parent)
            {
                var s = new Segment { os = os, place = os.localPosition, sens = os.localRotation, de = de, a = a, rayon = rayon * taille, masse = masse, parent = parent };
                segments.Add(s);
                return s;
            }
            var sBassin = Poser(bassin, (cuisseG.position + cuisseD.position) / 2f, dos.position, 0.13f, 16f, null);
            var sDos = Poser(dos, dos.position + haut * (0.06f * taille), cou.position, 0.15f, 26f, sBassin);
            var sTete = Poser(crane, crane.position + haut * (0.05f * taille), crane.position + haut * (0.17f * taille), 0.1f, 6f, sDos);
            var membres = new List<(Segment haut, Segment bas, bool jambe)>();
            void Membre(Transform a, HumanBodyBones milieu, HumanBodyBones bout, bool jambe)
            {
                Transform b = Os(milieu), c = Os(bout);
                if (!b || !c) return;
                var s1 = Poser(a, a.position, b.position, jambe ? 0.08f : 0.05f, jambe ? 9f : 3f, jambe ? sBassin : sDos);
                var s2 = Poser(b, b.position, c.position + (c.position - b.position).normalized * ((jambe ? 0.06f : 0.12f) * taille), jambe ? 0.055f : 0.042f, jambe ? 5f : 2.5f, s1);
                membres.Add((s1, s2, jambe));
            }
            Membre(brasG, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, false);
            Membre(brasD, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, false);
            Membre(cuisseG, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, true);
            Membre(cuisseD, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, true);

            // plus rien ne pose ses os
            animator.enabled = false;
            foreach (var m in GetComponentsInChildren<MonoBehaviour>(true))
                if (m is CorpsPnj || m is RegardConversation || m is GestePnj || m is PoseAssisePnj || m is ArmePnj || m is TenirLeVentre)
                    if (m.enabled) { m.enabled = false; eteints.Add(m); }
            foreach (var r in GetComponentsInChildren<SkinnedMeshRenderer>(true)) r.updateWhenOffscreen = true;

            if (!matiere) matiere = new PhysicsMaterial("Corps renversé") { dynamicFriction = 0.65f, staticFriction = 0.7f, bounciness = 0f };
            foreach (var s in segments) Corps(s);
            buste = sDos.corps;
            tete = sTete.corps;
            var limites = new Limites { droite = droite, devant = devant, haut = haut };
            limites.Relier(sDos, droite, devant, -45f, 25f, 20f, 20f);
            limites.Relier(sTete, droite, devant, -40f, 30f, 30f, 25f);
            foreach (var (s1, s2, jambe) in membres)
            {
                if (jambe)
                {
                    // de combien sa cuisse est déjà levée devant lui
                    float leve = Mathf.Clamp(-Vector3.SignedAngle(-haut, Vector3.ProjectOnPlane(s1.a - s1.de, droite), droite), -30f, 90f);
                    limites.Relier(s1, droite, devant, -(25f + leve), Mathf.Max(5f, 85f - leve), 30f, 15f);
                }
                else limites.Relier(s1, (s1.a - s1.de).normalized, droite, -35f, 35f, 80f, 80f);
                limites.Plier(s1, s2, jambe);
            }
            for (int i = 0; i < segments.Count; i++)
                for (int j = i + 1; j < segments.Count; j++) Physics.IgnoreCollision(segments[i].capsule, segments[j].capsule, true);
            Ignorer(ignorer);

            // le choc : le pare-chocs prend les jambes et le bassin, le haut du corps bascule
            vitesse.y = 0f;
            vitesse = Vector3.ClampMagnitude(vitesse, VitesseMax);
            float sol = transform.position.y, fort = vitesse.magnitude;
            foreach (var s in segments)
            {
                float hauteur = s.corps.worldCenterOfMass.y - sol;
                s.corps.linearVelocity = vitesse * Mathf.Lerp(1f, 0.7f, Mathf.InverseLerp(0.8f, 1.6f, hauteur)) + Vector3.up * (0.8f + fort * 0.11f) + Random.insideUnitSphere * (0.3f + fort * 0.04f);
            }
            sBassin.corps.angularVelocity = Vector3.up * Random.Range(-2.5f, 2.5f);
            return true;
        }

        public void Ignorer(IEnumerable<Collider> ceux)
        {
            foreach (var c in ceux) if (c) foreach (var m in morceaux) if (m.capsule) Physics.IgnoreCollision(m.capsule, c, true);
        }

        void Corps(Segment s)
        {
            var o = new GameObject("Corps " + s.os.name);
            Vector3 axe = s.a - s.de;
            float longueur = Mathf.Max(0.02f, axe.magnitude), echelle = Mathf.Max(0.0001f, Mathf.Abs(s.os.lossyScale.x));
            o.transform.SetParent(s.os, false);
            o.transform.SetPositionAndRotation((s.de + s.a) / 2f, axe.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(axe) : Quaternion.identity);
            s.capsule = o.AddComponent<CapsuleCollider>();
            s.capsule.direction = 2;
            s.capsule.radius = s.rayon / echelle;
            s.capsule.height = (longueur + s.rayon * 1.2f) / echelle;
            s.capsule.sharedMaterial = matiere;
            var c = s.os.gameObject.AddComponent<Rigidbody>();
            c.mass = s.masse;
            c.linearDamping = 0.05f;
            c.angularDamping = 1.5f;
            c.maxAngularVelocity = 14f;
            c.maxDepenetrationVelocity = 3f;
            c.interpolation = RigidbodyInterpolation.None;
            c.solverIterations = 12;
            c.solverVelocityIterations = 6;
            s.corps = c;
            morceaux.Add(new Morceau { corps = c, capsule = s.capsule, rayon = s.rayon, tronc = s.masse > 10f });
        }

        // Les articulations. Les angles : ceux de l'outil Ragdoll d'Unity (négatif : le sens où le genou se plie, autour de la droite du corps).
        struct Limites
        {
            public Vector3 droite, devant, haut;

            public void Relier(Segment s, Vector3 axe, Vector3 autre, float bas, float haut_, float ecart1, float ecart2)
            {
                Vector3 travers = Vector3.ProjectOnPlane(autre, axe);
                if (travers.sqrMagnitude < 0.02f) travers = Vector3.ProjectOnPlane(haut, axe);
                var j = s.os.gameObject.AddComponent<CharacterJoint>();
                j.connectedBody = s.parent.corps;
                j.anchor = Vector3.zero;
                j.axis = s.os.InverseTransformDirection(axe);
                j.swingAxis = s.os.InverseTransformDirection(travers.normalized);
                j.lowTwistLimit = new SoftJointLimit { limit = bas };
                j.highTwistLimit = new SoftJointLimit { limit = haut_ };
                j.swing1Limit = new SoftJointLimit { limit = ecart1 };
                j.swing2Limit = new SoftJointLimit { limit = ecart2 };
                j.enableProjection = true;
                j.enablePreprocessing = false;
                j.enableCollision = false;
            }

            // Un genou, un coude : il se plie dans un seul sens. Déjà plié : autour du même axe ; tendu : le genou vers l'arrière, le coude vers l'avant.
            public void Plier(Segment s1, Segment s2, bool jambe)
            {
                Vector3 a = (s1.a - s1.de).normalized, b = (s2.a - s2.de).normalized, normal = Vector3.Cross(a, jambe ? -devant : devant);
                if (normal.sqrMagnitude < 0.05f) normal = jambe ? droite : -droite;
                Vector3 axe = Vector3.Cross(a, b);
                float plie = Vector3.Angle(a, b);
                if (plie < 12f || (jambe && Vector3.Dot(axe, normal) < 0f)) { axe = normal; plie = 0f; }
                Relier(s2, axe.normalized, a, -Mathf.Max(10f, 125f - plie), plie + 1f, 4f, 4f);
            }
        }
    }
}
