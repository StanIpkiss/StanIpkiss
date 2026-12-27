using UnityEngine;

namespace Ranch
{
    // UNE ARME QUI TOMBE DES MAINS D'UN PNJ (2026-12-27 ; ArmePnj.Lacher) : elle tombe, rebondit, se pose. Posée, ce n'est plus qu'un décor : rien ne bute
    // dessus, on ne la ramasse pas. Elle s'en va au bout de deux minutes.
    // DANS UNE CABINE (Benjamin : « faudrait qu'on ait un feedback de l'arme qui tombe » ; elle disparaissait) : il porte les mains à son ventre, elle lui
    // échappe et tombe entre les deux sièges, où John la voit ; elle y reste tant que cet homme est là. Pas de physique : la cabine roule.
    [DefaultExecutionOrder(1030)]   // (après TenirLeVentre : elle suit sa main)
    public class ArmeTombee : MonoBehaviour
    {
        const float SePose = 3f, Reste = 120f;   // s

        const float Tenue = 0.4f, Chute = 0.34f, Rebond = 0.2f, HautRebond = 0.035f;   // s, s, s, m

        Transform homme, main, lieu;   // dans une cabine : à qui elle était, sa main, où elle se pose
        Vector3 de, pose;
        Quaternion deSens, poseSens;
        bool enMain;
        Rigidbody corps;
        BoxCollider boite;
        float depuis;

        public static void Tomber(GameObject arme, Vector3 elan)
        {
            arme.transform.SetParent(null, true);
            arme.name = "Arme tombée";
            arme.AddComponent<ArmeTombee>().Commencer(elan);
        }

        // lieu : où est son milieu une fois posée, entre les sièges (PassagerVehicule.Bac), accroché à la carrosserie.
        public static void TomberDansLaCabine(GameObject arme, Transform homme, Transform main, Transform lieu)
        {
            arme.transform.SetParent(lieu, true);
            arme.name = "Arme tombée";
            var a = arme.AddComponent<ArmeTombee>();
            a.homme = homme;
            a.main = main;
            a.lieu = lieu;
            a.enMain = true;
            a.depuis = Time.time;
            // couchée sur le côté, le canon au fond du bac, la crosse sur l'accoudoir
            a.poseSens = Quaternion.LookRotation(new Vector3(0f, -0.423f, 0.906f), Vector3.right);
            a.Boite(out var b);
            a.pose = -(a.poseSens * Vector3.Scale(b.center, arme.transform.localScale));
        }

        void LateUpdate()
        {
            if (!lieu) return;
            if (!homme) { Destroy(gameObject); return; }
            float age = Time.time - depuis;
            if (enMain)
            {
                if (main) transform.position = main.position;
                transform.localRotation = Quaternion.Slerp(transform.localRotation, Quaternion.LookRotation(new Vector3(-0.5f, -0.4f, 0.7f)), Time.deltaTime * 8f);
                if (age < Tenue) return;
                enMain = false;
                depuis = Time.time;
                de = transform.localPosition;
                deSens = transform.localRotation;
                return;
            }
            if (age < Chute)
            {
                float t = age / Chute;
                Vector3 p = Vector3.Lerp(de, pose, t);
                p.y = Mathf.Lerp(de.y, pose.y, t * t) + 0.12f * t * (1f - t);   // (par-dessus sa cuisse)
                transform.localPosition = p;
                transform.localRotation = Quaternion.Slerp(deSens, poseSens, t) * Quaternion.Euler(0f, 0f, 25f * Mathf.Sin(t * Mathf.PI));
                return;
            }
            float r = Mathf.Clamp01((age - Chute) / Rebond);
            transform.localPosition = pose + Vector3.up * (HautRebond * 4f * r * (1f - r));
            transform.localRotation = Quaternion.Euler(0f, 9f * Mathf.Sin(r * Mathf.PI), 0f) * poseSens;
        }

        // Sa boîte dans son repère, d'après ses maillages (faux : aucun).
        bool Boite(out Bounds b)
        {
            b = new Bounds();
            bool vide = true;
            foreach (var m in GetComponentsInChildren<MeshFilter>())
            {
                if (!m.sharedMesh) continue;
                var vers = transform.worldToLocalMatrix * m.transform.localToWorldMatrix;
                var s = m.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 p = vers.MultiplyPoint3x4(s.center + Vector3.Scale(s.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1)));
                    if (vide) b = new Bounds(p, Vector3.zero); else b.Encapsulate(p);
                    vide = false;
                }
            }
            return !vide;
        }

        void Commencer(Vector3 elan)
        {
            depuis = Time.time;
            boite = gameObject.AddComponent<BoxCollider>();
            if (Boite(out var b)) { boite.center = b.center; boite.size = b.size; }
            corps = gameObject.AddComponent<Rigidbody>();
            corps.mass = 1f;
            corps.interpolation = RigidbodyInterpolation.Interpolate;
            corps.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            corps.linearVelocity = elan + Vector3.up * 0.6f;
            corps.angularVelocity = Random.insideUnitSphere * 7f;
            foreach (var c in CorpsFauche.SansHeurter()) Physics.IgnoreCollision(boite, c, true);
        }

        void Update()
        {
            if (lieu || enMain) return;
            float age = Time.time - depuis;
            if (corps && (age > SePose || (age > 0.5f && corps.IsSleeping())))
            {
                Destroy(corps);
                Destroy(boite);
            }
            if (age > Reste) Destroy(gameObject);
        }
    }
}
