using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Un cheval que vend l'éleveur (ReglagesRanch.chevauxEnVente, prix FICTIFS) : sa race, son nom en boutique, son prix, sa phrase.
    [System.Serializable]
    public class ChevalEnVente
    {
        public RaceCheval race;
        public string nom = "Quarter Horse";
        [Min(0)] public int prix = 2500;
        public string description = "";
    }

    // UNE ÉCURIE ACHETÉE chez l'éleveur de chevaux (2026-12-02, Docs/BoucleJouable.md : « le cheval vit dans une écurie à acheter, comme
    // la grange ») : un bâtiment acheté (BatimentAchete : sa ligne dans la table, livrée au stock de la propriété du joueur, posée depuis son
    // PC, sauvée avec sa place), avec ses box (BoxCheval) ; un cheval acheté arrive dans un box libre. Posée sur l'instance du prefab
    // Prefabs/Chevaux/Ecurie quand on la pose. Ne se range pas avec des chevaux dedans ; déplacée, elle les emmène.
    public class EcurieAchetee : BatimentAchete
    {
        public override TypeBatiment Type => TypeBatiment.Ecurie;

        public static IReadOnlyList<EcurieAchetee> Toutes => DuType<EcurieAchetee>();

        public override string RefusRanger() => ADesChevaux() ? "il y a des chevaux dedans" : null;

        // Déplacée au PC : elle emmène les chevaux de ses box : d'abord la liste, puis le déplacement (audit 2026-12-02 : un cheval déplacé
        // pouvait retomber dans un box suivant, encore à l'ancienne place, et être déplacé deux fois).
        public override void SuivreDeplacement(System.Func<Vector3, Vector3> suivre, Quaternion tour)
        {
            var aDeplacer = new HashSet<Cheval>();
            foreach (var box in Box)
                foreach (var cheval in Cheval.Tous)
                    if (cheval && !cheval.EnSelle && !cheval.DansRemorque && box.Contient(cheval.transform.position)) aDeplacer.Add(cheval);
            foreach (var cheval in aDeplacer)
            {
                var corpsCheval = cheval.GetComponent<CharacterController>();
                if (corpsCheval) corpsCheval.enabled = false;
                cheval.transform.SetPositionAndRotation(suivre(cheval.transform.position), tour * cheval.transform.rotation);
                if (corpsCheval) corpsCheval.enabled = true;
            }
        }

        // Ses box, et ceux qui n'ont pas de cheval dedans.
        public BoxCheval[] Box => GetComponentsInChildren<BoxCheval>();

        public BoxCheval BoxLibre()
        {
            foreach (var box in Box)
            {
                bool occupe = false;
                foreach (var c in Cheval.Tous) if (c && box.Contient(c.transform.position)) { occupe = true; break; }
                if (!occupe) return box;
            }
            return null;
        }

        public bool ADesChevaux()
        {
            foreach (var box in Box) foreach (var c in Cheval.Tous) if (c && box.Contient(c.transform.position)) return true;
            return false;
        }

        // Un box libre dans une écurie du joueur (null : aucune écurie, ou toutes pleines).
        public static BoxCheval UnBoxLibre()
        {
            foreach (var batiment in Tous) { var b = batiment is EcurieAchetee e && e ? e.BoxLibre() : null; if (b) return b; }
            return null;
        }
    }
}
