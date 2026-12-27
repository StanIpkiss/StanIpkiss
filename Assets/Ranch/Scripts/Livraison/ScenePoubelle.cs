using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

namespace Ranch
{
    // LA PETITE SCÈNE APRÈS UN K.O., PAR LES YEUX DE JOHN (2026-12-27, Benjamin, après l'avoir vue de dehors : « mon corps est hyper rigide » ; « je voyais plus
    // quelque chose où on a la caméra, on peut pas bouger, ils nous portent, et après ils nous jettent dans la poubelle » ; « pour faire peur, pas le tuer »).
    // Couché sur le dos, il voit celui qui le tient par les épaules, puis celui qui le tient par les pieds, puis la poubelle qui approche ; un, deux, hop ;
    // du fond, il les voit se pencher, et le couvercle claque. On ne montre pas son corps. Un clic ou Espace la passe.
    // (après l'animation des hommes : leurs bras sont tendus vers lui)
    [DefaultExecutionOrder(1000)]
    public class ScenePoubelle : MonoBehaviour
    {
        const float Devant = 1.95f, CoteTete = 0.62f, CotePieds = 0.8f, Marche = 4.4f, Hauteur = 1.06f;

        class Bras { public Transform epauleG, coudeG, mainG, epauleD, coudeD, mainD; }

        Camera vue;
        PoubelleHill poubelle;
        List<HommeDeMain> porteurs;
        readonly List<Bras> bras = new List<Bras>();
        Vector3 centre, avant, droite, lance;
        bool passee;
        float prise = 1f, pas;

        public static ScenePoubelle Creer(PoubelleHill p, List<HommeDeMain> qui, Joueur john)
        {
            var s = new GameObject("Scène de la poubelle").AddComponent<ScenePoubelle>();
            s.Preparer(p, qui, john);
            return s;
        }

        void Preparer(PoubelleHill p, List<HommeDeMain> qui, Joueur john)
        {
            poubelle = p;
            porteurs = qui;
            centre = p.transform.position;
            avant = p.transform.forward;
            droite = p.transform.right;

            var sienne = john.GetComponentInChildren<Camera>();
            vue = new GameObject("Les yeux de John").AddComponent<Camera>();
            vue.transform.SetParent(transform, false);
            vue.CopyFrom(sienne);
            vue.depth = sienne.depth + 5f;
            vue.fieldOfView = 64f;
            vue.nearClipPlane = 0.03f;
            vue.GetUniversalAdditionalCameraData().renderPostProcessing = sienne.GetUniversalAdditionalCameraData().renderPostProcessing;

            // l'un aux épaules, l'autre aux pieds, face à la poubelle, à quelques pas
            for (int i = 0; i < porteurs.Count; i++)
            {
                var c = porteurs[i].Corps;
                CombattantPnj.De(porteurs[i].transform).Cesser("il le porte");
                c.Teleporter(Place(i) + avant * Marche, -avant);
                c.Courir(false);
                c.AllureMarche = 1.6f;
                c.Precis = true;
                var a = porteurs[i].GetComponentInChildren<Animator>();
                bras.Add(!a || !a.isHuman ? null : new Bras
                {
                    epauleG = a.GetBoneTransform(HumanBodyBones.LeftUpperArm), coudeG = a.GetBoneTransform(HumanBodyBones.LeftLowerArm), mainG = a.GetBoneTransform(HumanBodyBones.LeftHand),
                    epauleD = a.GetBoneTransform(HumanBodyBones.RightUpperArm), coudeD = a.GetBoneTransform(HumanBodyBones.RightLowerArm), mainD = a.GetBoneTransform(HumanBodyBones.RightHand),
                });
            }
            Porte(0f, 0f);
        }

        Vector3 Place(int i) => centre + avant * Devant + droite * (i == 0 ? CoteTete : -CotePieds);

        void LateUpdate()
        {
            if (prise <= 0f) return;
            for (int i = 0; i < bras.Count; i++)
            {
                var b = bras[i];
                if (b == null) continue;
                var h = porteurs[i].transform;
                Vector3 mains = h.position - avant * 0.44f + Vector3.up * 0.94f + lance * 0.6f, cote = h.right * 0.17f;
                GestePnj.PoserBras(b.epauleG, b.coudeG, b.mainG, mains - cote, Vector3.down - cote * 3f, prise);
                GestePnj.PoserBras(b.epauleD, b.coudeD, b.mainD, mains + cote, Vector3.down + cote * 3f, prise);
            }
        }

        // ───── Ses yeux ─────

        // Sa tête, dans les mains du premier.
        Vector3 Tete => (porteurs.Count > 0 ? porteurs[0].transform.position : centre + avant * Devant) - avant * 0.46f + droite * 0.2f + Vector3.up * Hauteur;
        Vector3 Visage(int i) => porteurs.Count > i ? porteurs[i].transform.position + Vector3.up * 1.6f : centre - droite * 3f + Vector3.up * 2.4f;

        // Regarder ce point, la tête un peu renversée.
        static Quaternion Vers(Vector3 de, Vector3 point, float monte) => Quaternion.LookRotation(point - de) * Quaternion.Euler(-monte, 0f, 0f);

        // Porté : « avance » (0 à 1) : d'abord l'homme au-dessus de lui, puis celui des pieds, puis la poubelle ; « balance » : l'élan.
        void Porte(float avance, float balance)
        {
            pas += Time.deltaTime * 6.2f;
            float marche = porteurs.Exists(h => !h.Corps.CheminFini) ? 1f : 0f;
            Vector3 p = Tete + Vector3.up * (Mathf.Abs(Mathf.Sin(pas)) * 0.035f * marche) + droite * (Mathf.Sin(pas) * 0.025f * marche);
            lance = -avant * (Mathf.Sin(balance) * 0.42f) + Vector3.up * ((1f - Mathf.Cos(balance)) * 0.3f);
            p += lance;
            var r = Quaternion.Slerp(Vers(p, Visage(0), 0f), Vers(p, Visage(1), 9f), Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.12f, 0.42f, avance)));
            r = Quaternion.Slerp(r, Vers(p, centre + Vector3.up * 1.2f, 6f), Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.6f, 0.95f, avance)));
            r *= Quaternion.Euler(Mathf.Sin(pas * 0.5f) * 1.5f, 0f, Mathf.Sin(pas) * 3f * marche + Mathf.Sin(balance) * 14f);
            vue.transform.SetPositionAndRotation(p, r);
        }

        Vector3 AuFond => poubelle.Fond + Vector3.up * 0.2f - avant * 0.3f;
        Quaternion DuFond => Quaternion.LookRotation(avant * 1.1f + Vector3.up * 0.95f);

        void Couche(float secousse)
        {
            float a = Time.time;
            vue.transform.SetPositionAndRotation(AuFond, DuFond * Quaternion.Euler(Mathf.Sin(a * 41f) * secousse, 0f, 8f + Mathf.Cos(a * 33f) * secousse));
        }

        void Update()
        {
            var souris = Mouse.current;
            var clavier = Keyboard.current;
            if ((souris != null && souris.leftButton.wasPressedThisFrame) || (clavier != null && clavier.spaceKey.wasPressedThisFrame)) passee = true;
        }

        public IEnumerator Jouer()
        {
            passee = false;
            poubelle.Ouvrir();
            for (int i = 0; i < porteurs.Count; i++) porteurs[i].Corps.AllerA(Place(i), -avant);

            // 1. ils le portent
            const float Trajet = 3.1f;
            for (float t = 0f; !passee && t < 4.5f && (t < Trajet || porteurs.Exists(h => !h.Corps.CheminFini)); t += Time.deltaTime) { Porte(Mathf.Clamp01(t / Trajet), 0f); yield return null; }
            // 2. un, deux…
            const float Elan = 1.6f;
            for (float t = 0f; !passee && t < Elan; t += Time.deltaTime) { Porte(1f, Mathf.Sin(t / Elan * Mathf.PI * 4f - Mathf.PI) * Mathf.Lerp(0.5f, 1.15f, t / Elan)); yield return null; }
            // 3. … et hop : le ciel qui tourne
            Vector3 de = vue.transform.position;
            var tourne = vue.transform.rotation;
            const float Vol = 0.72f;
            for (float t = 0f; !passee && t < Vol; t += Time.deltaTime)
            {
                float k = t / Vol, creux = Mathf.Sin(k * Mathf.PI);
                prise = 1f - Mathf.Clamp01(t / 0.18f);   // (ils lâchent)
                vue.transform.SetPositionAndRotation(Vector3.Lerp(de, AuFond, k) + Vector3.up * (creux * 1.05f), Quaternion.Slerp(tourne, DuFond, k * k) * Quaternion.Euler(-creux * 48f, 0f, creux * 80f));
                yield return null;
            }
            prise = 0f;
            poubelle.Trembler(1f);
            // 4. du fond, il les voit se pencher
            for (int i = 0; i < porteurs.Count; i++) porteurs[i].Corps.AllerA(centre + avant * 1.12f + droite * (i == 0 ? 0.42f : -0.42f), -avant);
            for (float t = 0f; !passee && t < 1.9f; t += Time.deltaTime) { Couche(Mathf.Max(0f, 1f - t * 2.2f) * 7f); yield return null; }
            // 5. le couvercle
            poubelle.Claquer();
            for (float t = 0f; t < 0.4f; t += Time.deltaTime) { Couche(t > 0.14f ? (0.4f - t) * 14f : 0f); yield return null; }
            Couche(0f);
            for (int i = 0; i < porteurs.Count; i++) porteurs[i].Corps.AllerA(Place(i) + droite * 4.5f + avant * (0.2f + i * 1.1f));
            StartCoroutine(TaperDeTempsEnTemps());
        }

        // Derrière le message, tant qu'il est ouvert : il pousse le couvercle, le jour entre un instant.
        IEnumerator TaperDeTempsEnTemps()
        {
            while (true)
            {
                yield return new WaitForSeconds(Random.Range(0.9f, 1.4f));
                poubelle.Taper();
                yield return new WaitForSeconds(Random.Range(0.35f, 0.5f));
                poubelle.Taper();
                yield return new WaitForSeconds(Random.Range(1.2f, 2.2f));
            }
        }

        public void Finir()
        {
            poubelle.Fermer();
            Destroy(gameObject);
        }
    }
}
