using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // UN SALARIÉ QUI PART EN LIVRAISON (2026-12-28, Benjamin : « ils peuvent tout faire, quand le joueur aura plein de personnel il pourra décider qui fait le
    // transport » ; « perdu pour de bon, c'est intéressant ! » ; Docs/LivraisonProtegee.md).
    //  - IL PART (2026-12-29, Benjamin : « direct dans la voiture et que les tâches, elles soient abandonnées […] il faut que ça soit rapide » ; avant, il finissait et
    //    venait à pied : « j'attends, c'est pas du tout agréable ») : il lâche tout et il est assis. Dans la voiture, c'est un corps qui sait se battre, habillé
    //    comme lui (EquipeLivraison.Homme) : celui du ranch se cache.
    //  - RENTRÉ : il descend et reprend ses tâches, restées à lui.
    //  - TUÉ : il n'existe plus, même après un chargement (EmployeSauve.mort). « Les tâches, du coup, elles sont disponibles » : à donner à un autre au PC.
    // Qui l'appelle, et quand : LivraisonBoucle.SuivreLesDeparts.
    public partial class Employe
    {
        public bool EnLivraison { get; private set; }
        public bool Mort { get; private set; }

        // (un corps détruit avec sa scène n'y compte plus)
        static readonly List<Employe> morts = new List<Employe>();
        public static IEnumerable<EmployeSauve> SauverLesMorts()
        {
            morts.RemoveAll(e => !e);
            foreach (var e in morts) yield return e.Sauver();
        }

        readonly List<Collider> collidersCaches = new List<Collider>();

        // Dans la voiture, tout de suite, ce qu'il porte rendu.
        public void PartirEnLivraison()
        {
            if (EnLivraison || !Recrute) return;
            RendreSesAffaires();
            EnLivraison = true;
            if (Corps) Corps.Arreter();
            CorpsCache.Cacher(transform);
            foreach (var c in GetComponentsInChildren<Collider>(true)) if (c.enabled) { c.enabled = false; collidersCaches.Add(c); }
            Evenement?.Invoke(this, "part en livraison");
        }

        // « ou » : à côté de sa portière ; null : devant la maison.
        public void RentrerDeLivraison(Vector3? ou = null)
        {
            if (!EnLivraison) return;
            EnLivraison = false;
            CorpsCache.Montrer(transform);
            foreach (var c in collidersCaches) if (c) c.enabled = true;
            collidersCaches.Clear();
            var la = ou ?? PointAttente;
            if (Corps) Corps.Teleporter(la, transform.forward);
            else transform.position = la;
            Evenement?.Invoke(this, "rentre de livraison");
        }

        // Pour de bon. « annoncer » : faux au chargement d'une partie.
        public void Mourir(bool annoncer = true)
        {
            if (Mort) return;
            if (annoncer)
            {
                var mains = FindAnyObjectByType<Mains>();
                if (mains && mains.Inventaire) mains.Inventaire.Annoncer(taches.Count > 0 ? $"{nom} est mort. Ses tâches sont libres" : $"{nom} est mort");
            }
            Evenement?.Invoke(this, "est MORT");
            Renvoyer();
            Mort = true;
            morts.Add(this);
            gameObject.SetActive(false);
        }

        // Pour un essai : il travaille déjà pour John, sans la conversation.
        public void DejaEmbauche(float loyauteVoulue) => Restaurer(new EmployeSauve
        {
            recrute = true, loyaute = loyauteVoulue, jourPaye = -1, jourCompte = -1, jourRale = -1, jourPrime = -1000, jourRefus = -1000,
            position = transform.position, rotationY = transform.eulerAngles.y,
        });
    }
}
