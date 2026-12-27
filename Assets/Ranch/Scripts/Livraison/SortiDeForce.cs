using System;
using UnityEngine;

namespace Ranch
{
    // JOHN ARRACHÉ DE SON PICK-UP, vu par ses yeux (2026-12-27, Benjamin : « ils ne peuvent pas me faire descendre de la voiture », « j'avais même pas vu, je
    // comprenais pas trop »). La portière est ouverte, le Hill a la main dedans (GuetHill) :
    //  1. SAISI : sa tête se tourne vers celui qui l'attrape ; 2. JETÉ dehors, il roule ; 3. À TERRE, il voit l'autre au-dessus de lui ;
    //  4. DEBOUT face à lui, les poings prêts. Deux secondes, le joueur ne commande rien ; après, la bagarre.
    // (après le siège et la caisse, qui posent la caméra)
    [DefaultExecutionOrder(1000)]
    public class SortiDeForce : MonoBehaviour
    {
        const float Saisi = 0.45f, Jete = 0.5f, ATerre = 0.45f, Debout = 0.7f;

        Mains mains;
        Joueur joueur;
        Transform vue, epaule, coude, main;
        VehiculeAMoteur vehicule;
        HommeDeMain qui;
        Action descendu, fini;
        Vector3 yeux, de, sol, place;
        Quaternion rotationDe, rotationSol;
        float cote, t, secousse;
        int etape;

        static readonly Collider[] touches = new Collider[16];

        // « cote » : -1, par sa portière ; 1, par celle du passager. « descendu » : il vient de quitter son siège ; « fini » : il est debout et libre.
        public static SortiDeForce Lancer(Mains mains, VehiculeAMoteur v, HommeDeMain qui, float cote, Action descendu, Action fini)
        {
            var s = new GameObject("John sorti de force").AddComponent<SortiDeForce>();
            s.mains = mains;
            s.joueur = mains.Joueur;
            s.vue = mains.CameraJoueur;
            s.vehicule = v;
            s.qui = qui;
            s.cote = cote;
            s.descendu = descendu;
            s.fini = fini;
            s.yeux = s.vue.localPosition;
            s.rotationDe = s.vue.rotation;
            s.Tenir(true);
            v.Immobilise = true;
            var a = qui.GetComponentInChildren<Animator>();
            if (a && a.isHuman)
            {
                s.epaule = a.GetBoneTransform(HumanBodyBones.RightUpperArm);
                s.coude = a.GetBoneTransform(HumanBodyBones.RightLowerArm);
                s.main = a.GetBoneTransform(HumanBodyBones.RightHand);
            }
            return s;
        }

        void Tenir(bool oui)
        {
            joueur.RegardBloque = joueur.DeplacementBloque = oui;
            mains.MiniJeuEnCours = oui;
        }

        // Tout s'arrête là (la partie recommence).
        public void Annuler()
        {
            if (vehicule) vehicule.Immobilise = false;
            if (joueur) Tenir(false);
            Destroy(gameObject);
        }

        Vector3 Tete => qui.transform.position + Vector3.up * 1.62f;

        void LateUpdate()
        {
            if (!qui || !joueur) { Annuler(); return; }
            float dt = Time.deltaTime;
            t += dt;
            secousse = Mathf.MoveTowards(secousse, 0f, dt * 2.4f);
            switch (etape)
            {
                case 0:
                {
                    // il l'attrape : sa tête part vers lui
                    float k = Mathf.Clamp01(t / Saisi), doux = Mathf.SmoothStep(0f, 1f, k);
                    Vector3 p = joueur.transform.TransformPoint(yeux);
                    p += (Tete - p).normalized * (0.22f * k * k);
                    var r = Quaternion.LookRotation(Tete - p) * Quaternion.Euler(0f, 0f, cote * 9f * k);
                    Poser(p, Quaternion.Slerp(rotationDe, r, Mathf.Clamp01(doux * 1.35f)), 1.2f * k);
                    if (k >= 1f) Sortir();
                    break;
                }
                case 1:
                {
                    // dehors, en roulant
                    float k = Mathf.Clamp01(t / Jete), doux = k * k * (2f - k);
                    Vector3 p = Vector3.Lerp(de, sol, doux) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * 0.12f);
                    Poser(p, Quaternion.Slerp(rotationDe, rotationSol, Mathf.SmoothStep(0f, 1f, k)) * Quaternion.Euler(Mathf.Sin(k * Mathf.PI) * 24f, 0f, -cote * Mathf.Sin(k * Mathf.PI) * 45f), 0f);
                    if (k < 1f) break;
                    Suivante();
                    secousse = 1f;
                    EcranCombat.Coup();
                    PoussiereTroupeau.Lever(place, 14, 0.8f, 1.6f);
                    break;
                }
                case 2:
                {
                    // à terre, il lève les yeux
                    float k = Mathf.Clamp01(t / ATerre);
                    Poser(sol + Vector3.up * (0.03f * Mathf.Sin(k * Mathf.PI)), rotationSol, secousse * secousse * 5f);
                    if (k >= 1f) { Suivante(); rotationDe = vue.rotation; }
                    break;
                }
                case 3:
                {
                    // il se relève face à lui
                    float k = Mathf.Clamp01(t / Debout), doux = Mathf.SmoothStep(0f, 1f, k);
                    Vector3 debout = joueur.transform.position + Vector3.up * joueur.HauteurYeux;
                    var r = Quaternion.LookRotation(Tete + Vector3.down * 0.12f - debout);
                    Poser(Vector3.Lerp(sol, debout, doux), Quaternion.Slerp(rotationDe, r, doux) * Quaternion.Euler(Mathf.Sin(k * Mathf.PI) * 10f, 0f, 0f), 0f);
                    if (k >= 1f) Finir();
                    break;
                }
            }
            // sa main sur lui, jusqu'à ce qu'il le jette
            if (etape <= 1 && epaule && coude && main)
            {
                float poids = etape == 0 ? Mathf.Clamp01(t / 0.2f) : 1f - Mathf.Clamp01(t / 0.25f);
                if (poids > 0f) GestePnj.PoserBras(epaule, coude, main, vue.position + Vector3.down * 0.3f, Vector3.down + qui.transform.right * 0.5f, poids);
            }
        }

        void Suivante() { etape++; t = 0f; }

        void Poser(Vector3 p, Quaternion r, float tremble)
        {
            float a = Time.time;
            vue.SetPositionAndRotation(p, r * Quaternion.Euler(Mathf.Sin(a * 47f) * tremble, 0f, Mathf.Cos(a * 39f) * tremble));
        }

        void Sortir()
        {
            de = vue.position;
            rotationDe = vue.rotation;
            vehicule.Descendre();
            vehicule.Immobilise = false;
            place = PlaceLibre();
            var corps = joueur.GetComponent<CharacterController>();
            corps.enabled = false;
            joueur.transform.position = place + Vector3.up * 0.05f;
            corps.enabled = true;
            sol = place + Vector3.up * 0.34f;
            rotationSol = Quaternion.LookRotation(Tete - sol) * Quaternion.Euler(0f, 0f, -cote * 62f);
            descendu?.Invoke();
            Suivante();
        }

        // Par terre, à deux pas de la portière : là où il n'y a rien.
        Vector3 PlaceLibre()
        {
            var t0 = vehicule.transform;
            Vector3 premiere = Vector3.zero;
            for (int i = 0; i < 6; i++)
            {
                float c = i < 3 ? cote : -cote;
                var p = t0.TransformPoint(new Vector3(c * 3.1f, 0f, i % 3 == 0 ? -0.5f : i % 3 == 1 ? -2.2f : 2.4f));
                p.y = TrajetVoiture.HauteurSol(p, p.y);
                if (i == 0) premiere = p;
                int n = Physics.OverlapCapsuleNonAlloc(p + Vector3.up * 0.6f, p + Vector3.up * 1.5f, 0.38f, touches, ~0, QueryTriggerInteraction.Ignore);
                bool libre = true;
                for (int j = 0; j < n && libre; j++)
                    libre = touches[j] is TerrainCollider || touches[j].transform.IsChildOf(joueur.transform) || touches[j].GetComponentInParent<HommeDeMain>();
                if (libre) return p;
            }
            return premiere;
        }

        void Finir()
        {
            joueur.ReprendreRegard();
            Tenir(false);
            fini?.Invoke();
            Destroy(gameObject);
        }
    }
}
