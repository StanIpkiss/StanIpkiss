using System;
using System.Collections;
using UnityEngine;

namespace Ranch
{
    // LA HACHE OU LE MARTEAU d'un homme du ranch (essai du ranch dans la forêt, 2026-12-29) : dans sa main droite tant qu'il a un travail. Pendant un coup, l'outil suit son
    // arc (il se lève, s'abat, repart) et les bras le tiennent (GestePnj.PoserBras). Geste provisoire (Benjamin : « les animations, c'est pas très grave »).
    [DefaultExecutionOrder(210)]
    public class OutilEnMain : MonoBehaviour
    {
        Employe homme;
        CorpsPnj corps;
        Animator animator;
        GameObject outil;
        GameObject modele;
        GenreOutil genre;
        bool frappe;
        float lever;   // 0 : au contact ; 1 : l'outil levé
        float poids;

        public static OutilEnMain De(Employe e)
        {
            var o = e.GetComponent<OutilEnMain>();
            if (!o) o = e.gameObject.AddComponent<OutilEnMain>();
            o.homme = e;
            return o;
        }

        // Un coup : l'outil se lève, s'abat (« impact »), et repart un peu.
        public IEnumerator Coup(float duree, Action impact, Func<bool> arreter)
        {
            frappe = true;
            float part = lever;
            for (float t = 0f; t < 1f && !arreter(); t += Time.deltaTime / (duree * 0.5f))
            {
                lever = Mathf.Lerp(part, 1f, Mathf.SmoothStep(0f, 1f, t));
                yield return null;
            }
            for (float t = 0f; t < 1f && !arreter(); t += Time.deltaTime / (duree * 0.16f))
            {
                lever = 1f - t * t;
                yield return null;
            }
            lever = 0f;
            if (!arreter()) impact();
            for (float fin = Time.time + duree * 0.34f; Time.time < fin && !arreter();) yield return null;
            frappe = false;
        }

        // Le manche de la faux vers le sol, à cet angle devant lui ; la lame à plat, vers sa gauche.
        static Quaternion Balayage(float angle)
        {
            Vector3 devant = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
            return Quaternion.LookRotation(Quaternion.Euler(0f, -90f, 0f) * devant, devant * 0.76f + Vector3.down * 0.65f);
        }

        void LateUpdate()
        {
            bool tenu = homme && homme.TientSonOutil;
            if (outil && outil.activeSelf != tenu) outil.SetActive(tenu);
            if (!tenu || !ForetRanch.Actuelle) { poids = 0f; frappe = false; return; }
            var voulu = ForetRanch.Actuelle.ModeleOutil(homme.Travail.Outil);
            if (!voulu) return;
            if (modele != voulu)
            {
                if (outil) Destroy(outil);
                modele = voulu;
                genre = homme.Travail.Outil;
                outil = Instantiate(voulu, transform);
                outil.name = genre.ToString();
            }
            if (!corps) corps = CorpsPnj.De(transform);
            if (!animator)
            {
                foreach (var a in GetComponentsInChildren<Animator>()) if (a.isHuman) { animator = a; break; }
                if (!animator) return;
            }
            Vector3 avant = corps ? corps.Avant : transform.forward;
            avant.y = 0f;
            var repere = Quaternion.LookRotation(avant.sqrMagnitude > 0.001f ? avant.normalized : transform.forward);
            var mainDroite = animator.GetBoneTransform(HumanBodyBones.RightHand);
            poids = Mathf.MoveTowards(poids, frappe ? 1f : 0f, Time.deltaTime * 5f);

            // porté : dans la main, le manche vers l'avant et vers le bas
            Vector3 prisePortee = mainDroite.position;
            Quaternion sensPorte = repere * Quaternion.LookRotation(Vector3.down, new Vector3(0f, 0.25f, 1f));
            // au travail : l'arc de l'outil devant lui
            bool hache = genre == GenreOutil.Hache;
            Vector3 leve = hache ? new Vector3(0.24f, 1.3f, 0.16f) : new Vector3(0.28f, 1.42f, 0.2f);
            Vector3 bas = hache ? new Vector3(0.1f, 1f, 0.4f) : new Vector3(0.16f, 1.12f, 0.46f);
            Quaternion sensLeve = hache ? Quaternion.LookRotation(new Vector3(-0.35f, 0.3f, 1f), new Vector3(0.55f, 0.8f, -0.25f))
                                        : Quaternion.LookRotation(new Vector3(0f, 0.3f, 1f), new Vector3(0f, 1f, -0.3f));
            Quaternion sensBas = hache ? Quaternion.LookRotation(new Vector3(-0.85f, -0.35f, -0.15f), new Vector3(-0.12f, 0.02f, 1f))
                                       : Quaternion.LookRotation(new Vector3(0f, -1f, 0.25f), new Vector3(0f, 0.25f, 1f));
            if (genre == GenreOutil.Faux)
            {
                // la faux : portée debout, la lame en haut ; au travail, elle balaie l'herbe de la droite vers la gauche
                prisePortee += Vector3.down * 0.45f;
                sensPorte = repere * Quaternion.LookRotation(Vector3.left, Vector3.up);
                leve = new Vector3(0.26f, 1.02f, 0.2f);
                bas = new Vector3(0.04f, 1f, 0.3f);
                sensLeve = Balayage(48f);
                sensBas = Balayage(-50f);
            }
            Vector3 priseTravail = transform.position + repere * Vector3.Lerp(bas, leve, lever);
            Quaternion sensTravail = repere * Quaternion.Slerp(sensBas, sensLeve, lever);

            Vector3 prise = Vector3.Lerp(prisePortee, priseTravail, poids);
            outil.transform.SetPositionAndRotation(prise, Quaternion.Slerp(sensPorte, sensTravail, poids));
            if (poids <= 0.001f) return;

            // les bras tiennent l'outil : la main droite au bout du manche, la gauche un peu plus haut (la hache) ou devant elle (le clou)
            GestePnj.PoserBras(animator.GetBoneTransform(HumanBodyBones.RightUpperArm), animator.GetBoneTransform(HumanBodyBones.RightLowerArm), mainDroite,
                prise, repere * new Vector3(0.7f, -0.6f, -0.3f), poids);
            Vector3 gauche = genre != GenreOutil.Marteau ? prise + outil.transform.up * (hache ? 0.26f : 0.4f) : transform.position + repere * new Vector3(-0.1f, 1.08f, 0.44f);
            GestePnj.PoserBras(animator.GetBoneTransform(HumanBodyBones.LeftUpperArm), animator.GetBoneTransform(HumanBodyBones.LeftLowerArm),
                animator.GetBoneTransform(HumanBodyBones.LeftHand), gauche, repere * new Vector3(-0.7f, -0.6f, -0.3f), poids);
        }
    }
}
