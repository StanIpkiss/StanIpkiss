using UnityEngine;

namespace Ranch
{
    // La brosse du cheval : un objet qu'on prend ([E]) et qu'on tient devant soi, poils vers l'avant. En main, « Brosser » dans la roue d'actions du cheval lance le
    // même mini-jeu que le lavage (LavageCheval) avec la brosse à la place du pistolet : on brosse chaque partie du cheval (l'encolure, le dos, le flanc, la croupe, puis
    // les pattes sales), la saleté part où elle passe (voir Salissure, Debourrage étape 3). [G] la laisse par terre. Non sauvegardée.
    public class Brosse : ObjetTenu
    {
        public override TypeObjet Type => TypeObjet.Brosse;
        public override string Nom => "la brosse";

        LavageCheval brossage;

        // Brosse ce cheval : le mini-jeu de lavage (un objet à part, créé à la première fois : il déplace son propre repère, qui ne doit pas suivre la brosse) prend la brosse en
        // main et la promène sur le cheval.
        public void Brosser(Cheval cheval, Mains mains)
        {
            if (!brossage) brossage = new GameObject("BrossageCheval").AddComponent<LavageCheval>();
            brossage.Brosser(cheval, mains, this);
        }

        void OnDestroy()
        {
            if (brossage) Destroy(brossage.gameObject);
        }
    }
}
