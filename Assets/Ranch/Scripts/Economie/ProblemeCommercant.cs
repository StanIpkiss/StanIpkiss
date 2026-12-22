using UnityEngine;

namespace Ranch
{
    // LE PROBLÈME D'UN COMMERÇANT (2026-12-16, Benjamin : « pour pouvoir marchander avec un commerçant, il faudrait qu'on puisse résoudre un
    // problème qu'il a » ; Docs/NegociationBoucherie.md) : la porte d'entrée. Tant qu'il n'est pas réglé, il ne négocie pas
    // (NegociationCommercant.PeutNegocier). Un seul par commerçant, toujours le même pour lui : une classe par problème, sur son prefab.
    //  - Le dialogue : il en parle, le joueur dit qu'il peut faire mieux (Accepter : l'objectif) ; ce qu'il voulait est là (Fait) : il
    //    l'accepte (Regler).
    // Sauvé avec son commerçant (SauvegardeNegociation, 2026-12-22) ; ce qu'un problème a en plus : SauverLeReste / RelireLeReste.
    [RequireComponent(typeof(NegociationCommercant))]
    public abstract class ProblemeCommercant : MonoBehaviour
    {
        public bool Accepte { get; private set; }   // le joueur a dit qu'il s'en occupait
        public bool Regle { get; private set; }

        // Ce qu'il voulait est là ; ou c'est là, mais pas assez bien.
        public abstract bool Fait { get; }
        public virtual bool Presque => false;

        // Pour ses phrases : ce qu'il demande, ce qu'il manque.
        public abstract int Demande { get; }
        public virtual int Manque => 0;

        protected abstract string TexteObjectif { get; }
        protected abstract Vector3 LieuObjectif { get; }
        // Il a ce qu'il voulait (jamais d'argent pour un problème : c'est la porte d'entrée, pas une vente).
        protected abstract void Conclure();

        NegociationCommercant commercant;
        public NegociationCommercant Commercant => commercant ? commercant : commercant = GetComponent<NegociationCommercant>();

        public string Etat => Regle ? "regle" : !Accepte ? "inconnu" : Fait ? "fait" : Presque ? "presque" : "cherche";

        const string CleObjectif = "probleme-commercant";
        string objectif;

        public void Accepter()
        {
            if (Accepte || Regle) return;
            Accepte = true;
            NegociationCommercant.Noter($"PROBLÈME de {Commercant.Nom} accepté{(TexteObjectif.Length > 0 ? " : " + TexteObjectif : "")}");
            SuivreObjectif();
            ALAcceptation();
        }

        // Un problème qui se règle par une vente (ProblemeNombreImpose) : la promettre ; payée, c'est réglé ; loupée, il en reparle.
        protected virtual void ALAcceptation() { }
        protected void ReglerParLaVente()
        {
            if (Regle) return;
            Regle = true;
            NegociationCommercant.Noter($"PROBLÈME RÉGLÉ : {Commercant.Nom} accepte de négocier");
        }
        protected void Reprendre() => Accepte = false;

        // La sauvegarde : ce que ce problème a en plus (null : rien).
        public virtual string SauverLeReste() => null;
        protected virtual void RelireLeReste(string reste) { }
        public void Reprendre(bool accepte, bool regle, string reste)
        {
            if (objectif != null) Objectifs.Retirer(CleObjectif);
            objectif = null;
            Accepte = accepte;
            Regle = regle;
            if (!string.IsNullOrEmpty(reste)) RelireLeReste(reste);
            SuivreObjectif();
        }

        public void Regler()
        {
            if (!Accepte || Regle || !Fait) return;
            Conclure();
            Regle = true;
            Objectifs.Cocher(CleObjectif);
            NegociationCommercant.Noter($"PROBLÈME RÉGLÉ : {Commercant.Nom} accepte de négocier");
        }

        protected void SuivreObjectif()
        {
            if (!Accepte || Regle) return;
            string texte = TexteObjectif;
            if (texte.Length == 0) return;   // (la vente a le sien)
            if (texte != objectif) Objectifs.Ajouter(CleObjectif, objectif = texte);
            Objectifs.Placer(CleObjectif, LieuObjectif);
        }

        // Essai (étape par étape) : comme si le joueur n'était jamais venu.
        protected void EssaiOublier()
        {
            if (objectif != null) Objectifs.Retirer(CleObjectif);
            objectif = null;
            Accepte = Regle = false;
        }

        // Essai (fenêtre de debug) : réglé d'un coup.
        public void EssaiRegler()
        {
            if (Regle) return;
            Regle = true;
            if (objectif != null) Objectifs.Retirer(CleObjectif);
            NegociationCommercant.Noter("essai : problème réglé d'un coup");
        }
    }
}
