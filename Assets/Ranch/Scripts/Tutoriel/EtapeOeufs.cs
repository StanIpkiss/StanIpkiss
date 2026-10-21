using UnityEngine;

namespace Ranch
{
    // Le tutoriel, 3e geste : ramasser les œufs des nids dans le panier. Quand l'étape commence, les nids ont assez
    // d'œufs pour remplir le panier jusqu'à « oeufsAuPanier » ; se débloquent la barrière du poulailler et le ramassage
    // dans ses nids. Réussi quand le panier en a autant (et que John a fini son geste). [F9] : ils vont dans le panier.
    public class EtapeOeufs : EtapeAvecStanley
    {
        [Header("Les œufs")]
        [SerializeField] Poulailler poulailler;
        [Tooltip("Œufs à avoir dans le panier pour réussir (au plus ce qu'il contient) : les nids en reçoivent autant.")]
        [SerializeField, Min(1)] int oeufsAuPanier = 6;
        [Tooltip("Œufs présents au début de l'étape (nids + panier), même s'il en faut moins : 6 pour que 3 restent dans les nids. 0 : juste ce qu'il faut pour le but.")]
        [SerializeField, Min(0)] int oeufsAuDepart;

        void Reset()
        {
            explication = new[]
            {
                new Replique("Stanley", "Et le plus important : les œufs. Prends le panier et ramasse ceux qui sont dans les nids."),
                new Replique("Stanley", "Écarte la paille et les plumes, puis porte chaque œuf jusqu'au panier."),
            };
            rappels = new[]
            {
                new Replique("Stanley", "Les nids sont dans la cabane du poulailler."),
                new Replique("Stanley", "Prends le panier en main pour ramasser les œufs."),
            };
            fin = new[] { new Replique("Stanley", "Bravo, fiston. Un panier plein, tu n'as pas perdu la main.") };
        }

        int Voulus
        {
            get
            {
                var panier = DansLInventaire<Panier>();
                return panier ? Mathf.Min(oeufsAuPanier, panier.Contenance) : oeufsAuPanier;
            }
        }

        protected override void Debloquer()
        {
            if (!poulailler) return;
            var panier = DansLInventaire<Panier>();
            int manquent = Mathf.Max(Voulus, oeufsAuDepart) - (panier ? panier.Oeufs : 0) - poulailler.Oeufs;
            if (manquent > 0) poulailler.AjouterOeufs(manquent);
            ActionsJoueur.Permettre(poulailler.Barriere);
            foreach (var ramassage in poulailler.GetComponentsInChildren<RamassageOeufs>(true)) ActionsJoueur.Permettre(ramassage);
        }

        protected override bool Reussie()
        {
            if (mains.Occupe) return false;
            var panier = DansLInventaire<Panier>();
            return panier ? panier.Oeufs >= Voulus : poulailler && poulailler.Oeufs == 0;
        }

        // Les œufs des nids vont dans le panier (autant qu'il peut en tenir), complétés jusqu'au nombre voulu.
        protected override void Passer()
        {
            if (!poulailler) return;
            poulailler.ViderLesNids();
            var panier = DansLInventaire<Panier>();
            if (panier) panier.RestaurerOeufs(Mathf.Max(panier.Oeufs, Voulus));
        }

        protected override string Mission
        {
            get
            {
                var panier = DansLInventaire<Panier>();
                return $"Ramasser les œufs ({(panier ? panier.Oeufs : 0)}/{Voulus})";
            }
        }

        // Le nid qui a encore des œufs.
        protected override Vector3 But
        {
            get
            {
                if (!poulailler) return joueur.transform.position;
                for (int i = 0; i < poulailler.NombreDeNids; i++)
                    if (poulailler.OeufsDans(i) > 0) return poulailler.Nid(i).position;
                return poulailler.transform.position;
            }
        }
    }
}
