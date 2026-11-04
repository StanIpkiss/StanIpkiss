#if UNITY_EDITOR
using System.Collections;
using UnityEngine;

namespace Ranch.Tests
{
    // Le cheval dans son box ne se met plus face au joueur qui s'approche (2026-10-28, Benjamin : « si je m'approche de lui il fait sa vie »).
    // Un vrai box (prefab BoxEcurie), un cheval rassasié dedans, le joueur qui tourne lentement autour à 3,5 m pendant 25 s : part du temps où
    // le cheval est tourné vers lui (à moins de 25°). Avant, au repos, il le suivait (il pivotait vers lui) ; au hasard, ~14 % du temps.
    public class ChevalBoxVieLibre : Scenario
    {
        public override string Description => "box : le cheval fait sa vie, il ne se tourne pas vers le joueur qui tourne autour";
        public override float DureeMax => 40f;

        public override IEnumerator Jouer(Banc banc)
        {
            banc.Sol(300f, Banc.Arene);
            var boxObjet = banc.Poser("BoxEcurie", Banc.Arene);
            yield return null;
            var box = boxObjet.GetComponentInChildren<BoxCheval>();
            banc.Verifier(box, "le box a son BoxCheval");
            if (!box) yield break;
            Vector3 centre = box.transform.position;   // le milieu du box (BoxCheval.Contient : centré sur lui)
            var objet = banc.Poser("Cheval", centre + Vector3.up * 0.05f);
            banc.Verifier(BoxCheval.Contenant(objet.transform.position) == box, "le cheval est dans le box");

            // Le joueur : celui de la scène ouverte s'il y en a un, sinon le prefab ; déplacé à la main (contrôleur coupé le temps de l'essai).
            var joueur = Object.FindAnyObjectByType<Joueur>();
            if (!joueur) joueur = banc.Poser("Joueur", centre + new Vector3(3.5f, 0f, 0f)).GetComponent<Joueur>();
            var controleur = joueur.GetComponent<CharacterController>();
            bool controleurAvant = controleur && controleur.enabled;
            if (controleur) controleur.enabled = false;

            yield return banc.Attendre(1f);
            int face = 0, images = 0;
            float tour = 0f;
            for (float fin = banc.Temps + 25f; banc.Temps < fin;)
            {
                tour += 0.25f * Time.deltaTime;   // ~1 tour en 25 s
                joueur.transform.position = centre + new Vector3(Mathf.Cos(tour), 0f, Mathf.Sin(tour)) * 3.5f;
                yield return null;
                Vector3 versLui = Vector3.ProjectOnPlane(joueur.transform.position - objet.transform.position, Vector3.up);
                if (Vector3.Angle(Vector3.ProjectOnPlane(objet.transform.forward, Vector3.up), versLui) < 25f) face++;
                images++;
            }
            if (controleur) controleur.enabled = controleurAvant;
            float part = 100f * face / Mathf.Max(1, images);
            banc.Mesurer("part_face_au_joueur_pct", part);
            banc.Verifier(part < 40f, $"le cheval ne suit pas le joueur : tourné vers lui {part:F0} % du temps (au hasard ~14 %)");
            banc.Verifier(BoxCheval.Contenant(objet.transform.position) == box, "il est resté dans son box");
        }
    }
}
#endif
