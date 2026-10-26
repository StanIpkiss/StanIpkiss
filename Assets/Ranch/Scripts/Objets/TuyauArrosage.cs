using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Le tuyau d'arrosage de l'écurie : son pistolet est accroché au poste de lavage (PosteLavage) ; on le prend ([E]), le tuyau le suit depuis
    // l'enrouleur (il traîne par terre), et [E] sur un cheval dans son box le lave (mini-jeu LavageCheval). [G] le laisse par terre ; pour le ranger, [E] sur l'enrouleur (le
    // pistolet retourne à son crochet). Trop loin de l'enrouleur (PosteLavage.longueur), il t'échappe des mains et reste par terre. Non sauvegardé.
    public class TuyauArrosage : ObjetTenu
    {
        static readonly List<TuyauArrosage> tous = new List<TuyauArrosage>();
        public static IReadOnlyList<TuyauArrosage> Tous => tous;

        public override TypeObjet Type => TypeObjet.TuyauArrosage;
        public override string Nom => "le tuyau d'arrosage";

        // Accroché à son poste (pas emporté).
        public bool AuPoste { get; private set; } = true;
        public PosteLavage Poste { get; private set; }

        Transform maison;
        Vector3 positionMaison;
        Quaternion rotationMaison;

        protected override void Awake()
        {
            base.Awake();
            Poste = GetComponentInParent<PosteLavage>();
            maison = transform.parent;
            positionMaison = transform.localPosition;
            rotationMaison = transform.localRotation;
            tous.Add(this);
        }

        void OnDestroy() => tous.Remove(this);

        public override void Sortir(Mains mains)
        {
            base.Sortir(mains);
            AuPoste = false;
        }

        // Lâché ([G]) : il reste par terre, le tuyau derrière lui (on le range en le reprenant puis [E] sur l'enrouleur, voir RangementTuyau).
        // Un peu relevé : le pivot est à la poignée.
        public override void PoserA(Vector3 position, float rotationY) => base.PoserA(position + Vector3.up * 0.04f, rotationY);

        // Le pistolet retourne à son crochet (rangé sur l'enrouleur, ou reprise d'une sauvegarde).
        public void RemettreAuPoste()
        {
            Ranger();
            AuPoste = true;
            Masquer(false);
            gameObject.SetActive(true);
            transform.SetParent(maison, false);
            transform.SetLocalPositionAndRotation(positionMaison, rotationMaison);
            if (prise) prise.enabled = true;
        }

        // Pendant le lavage, le pistolet qu'on voit est celui du mini-jeu : celui-ci se cache.
        public void Masquer(bool masque)
        {
            foreach (var rendu in GetComponentsInChildren<Renderer>(true)) rendu.enabled = !masque;
        }

        public void Laver(Cheval cheval, Mains mains)
        {
            if (Poste && Poste.Lavage) Poste.Lavage.Laver(cheval, mains, this);
        }
    }
}
