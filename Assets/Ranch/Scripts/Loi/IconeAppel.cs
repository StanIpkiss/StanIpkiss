using UnityEngine;

namespace Ranch
{
    // Une ICÔNE au-dessus de la tête d'un PNJ (2026-11-14, Benjamin : « je n'ai aucun feedback du témoin qui appelle le shérif : fais une
    // icône de téléphone qui appelle au-dessus de sa tête ») : un rond de couleur, une image blanche dessus (dessinée par code,
    // IconesBoucher), tournée vers la caméra, qui bat ; plus grande de loin pour rester lisible. Une image, pas de texte.
    //  - Montrer(racine) : le TÉLÉPHONE qui sonne, sur rouge sombre, le temps d'un appel (TemoinPnj l'enlève à la fin) ;
    //  - Alerte(racine, durée) : un « ! » sur orange, quelques instants (le témoin vient de voir quelque chose).
    public class IconeAppel : MonoBehaviour
    {
        const float Taille = 0.45f;   // m, de près
        static readonly Color Rouge = new Color(0.75f, 0.12f, 0.1f, 0.95f), Orange = new Color(0.95f, 0.55f, 0.1f, 0.95f);

        Transform tete, racine, cameraJoueur;
        float finA = -1f;
        bool calme;

        public static IconeAppel Montrer(Transform racine) => Creer(racine, IconesBoucher.Telephone(), Rouge, 0.72f);

        // Une autre image sur un fond de couleur, jusqu'à ce qu'on la détruise (2026-12-11 : le boucher bloqué faute d'argent, DEC-004).
        // calme : elle ne bat pas (2026-12-29, un homme du ranch qui n'a rien à faire).
        public static IconeAppel Montrer(Transform racine, Sprite image, Color fond, bool calme = false)
        {
            var icone = Creer(racine, image, fond, 0.66f);
            icone.calme = calme;
            return icone;
        }

        public static IconeAppel Alerte(Transform racine, float duree)
        {
            var icone = Creer(racine, IconesBoucher.Exclamation(), Orange, 0.62f);
            icone.finA = Time.time + duree;
            return icone;
        }

        static IconeAppel Creer(Transform racine, Sprite image, Color couleurFond, float tailleImage)
        {
            var o = new GameObject("Icone au-dessus de la tete");
            var icone = o.AddComponent<IconeAppel>();
            icone.racine = racine;
            var animator = racine.GetComponentInChildren<Animator>();
            if (animator && animator.isHuman) icone.tete = animator.GetBoneTransform(HumanBodyBones.Head);

            var rond = new GameObject("Rond").transform;
            rond.SetParent(o.transform, false);
            var fond = rond.gameObject.AddComponent<SpriteRenderer>();
            fond.sprite = IconesDessinees.Cercle();
            fond.color = couleurFond;
            fond.sortingOrder = 10;
            var dessus = new GameObject("Image").AddComponent<SpriteRenderer>();
            dessus.transform.SetParent(rond, false);
            dessus.transform.localPosition = new Vector3(0f, 0f, -0.01f);
            dessus.sprite = image;
            dessus.color = Color.white;
            dessus.sortingOrder = 11;
            // les deux images à la même taille (un rond de 1 m, puis l'échelle)
            Ajuster(fond, 1f);
            Ajuster(dessus, tailleImage);
            icone.Suivre();
            return icone;
        }

        static void Ajuster(SpriteRenderer rendu, float taille)
        {
            var b = rendu.sprite ? rendu.sprite.bounds.size : Vector3.one;
            float m = Mathf.Max(b.x, b.y);
            if (m > 0.0001f) rendu.transform.localScale = Vector3.one * (taille / m);
        }

        void LateUpdate()
        {
            if (finA >= 0f && Time.time >= finA) { Destroy(gameObject); return; }
            Suivre();
        }

        void Suivre()
        {
            if (!racine) { Destroy(gameObject); return; }
            transform.position = (tete ? tete.position + Vector3.up * 0.5f : racine.position + Vector3.up * 2.3f);
            if (!cameraJoueur) cameraJoueur = Camera.main ? Camera.main.transform : null;
            float distance = 8f;
            if (cameraJoueur)
            {
                transform.rotation = Quaternion.LookRotation(transform.position - cameraJoueur.position, Vector3.up);
                distance = Vector3.Distance(cameraJoueur.position, transform.position);
            }
            // il bat comme une sonnerie ; plus grand de loin
            float battement = calme ? 1f : 1f + 0.12f * Mathf.Max(0f, Mathf.Sin(Time.time * 14f)) * (Mathf.Repeat(Time.time, 1.2f) < 0.6f ? 1f : 0f);
            transform.localScale = Vector3.one * Taille * Mathf.Clamp(distance / 8f, 1f, 4f) * battement;
        }
    }
}
