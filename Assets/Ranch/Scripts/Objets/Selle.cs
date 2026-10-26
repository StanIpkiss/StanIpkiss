using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // La selle d'un box : posée sur son support, on la prend ([E]), on la tient devant soi, et [E] sur un cheval la lui met (voir Cheval) : sans
    // selle, on ne monte pas. Sur le cheval, elle suit son dos ; [G] sur lui, les mains vides, la reprend. Lâchée ([G] en main), elle reste
    // où on la pose. Elle n'est pas sauvegardée : à la reprise, elle est revenue sur son support.
    public class Selle : ObjetTenu
    {
        static readonly List<Selle> toutes = new List<Selle>();
        public static IReadOnlyList<Selle> Toutes => toutes;

        public override TypeObjet Type => TypeObjet.Selle;
        public override string Nom => "la selle";

        // Le cheval qui la porte (null : elle est dans un box, en main, rangée ou posée).
        public Cheval Porteur { get; private set; }

        // Sa place de départ : son support dans le box.
        Transform maison;
        Vector3 positionMaison;
        Quaternion rotationMaison;

        protected override void Awake()
        {
            base.Awake();
            maison = transform.parent;
            positionMaison = transform.localPosition;
            rotationMaison = transform.localRotation;
            toutes.Add(this);
        }

        void OnDestroy() => toutes.Remove(this);

        // Mise sur un cheval : elle quitte les mains, se range sur son dos (« dos », position locale) et ne se vise plus.
        public void MettreSur(Cheval cheval, Transform dos, Vector3 positionLocale)
        {
            Ranger();
            Porteur = cheval;
            gameObject.SetActive(true);
            transform.SetParent(dos, false);
            transform.SetLocalPositionAndRotation(positionLocale, Quaternion.identity);
            if (prise) prise.enabled = false;
        }

        // Retirée du cheval : le joueur la prend ensuite en main (Inventaire.Prendre).
        public void QuitterLeCheval()
        {
            Porteur = null;
            Ranger();
        }

        // Rangée sur un support (SupportSelle) : c'est désormais sa place de départ.
        public void Accrocher(Transform parent, Vector3 positionLocale, Quaternion rotationLocale)
        {
            Ranger();
            Porteur = null;
            gameObject.SetActive(true);
            transform.SetParent(parent, false);
            transform.SetLocalPositionAndRotation(positionLocale, rotationLocale);
            if (prise) prise.enabled = true;
            maison = parent;
            positionMaison = positionLocale;
            rotationMaison = rotationLocale;
        }

        // Retour sur son support (reprise d'une sauvegarde).
        public void RemettreAuBox()
        {
            Ranger();
            Porteur = null;
            gameObject.SetActive(true);
            transform.SetParent(maison, false);
            transform.SetLocalPositionAndRotation(positionMaison, rotationMaison);
            if (prise) prise.enabled = true;
        }
    }
}
