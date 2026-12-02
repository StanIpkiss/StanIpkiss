using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // UNE CARRIÈRE ACHETÉE chez l'éleveur de chevaux (2026-12-02, Benjamin : « on peut en acheter chez l'éleveur, et aussi utiliser une
    // carrière publique ») : un bâtiment acheté (BatimentAchete : sa ligne dans la table, livrée au stock de la propriété du joueur, posée
    // depuis son PC comme l'écurie, sauvée avec sa place). Les séances de dressage se font dans la carrière la plus proche du cheval
    // (Carriere.LaPlusProche) : la sienne ou la publique. Posée sur l'instance du prefab Prefabs/Chevaux/Carriere quand on la pose.
    public class CarriereAchetee : BatimentAchete
    {
        public override TypeBatiment Type => TypeBatiment.Carriere;

        public static IReadOnlyList<CarriereAchetee> Toutes => DuType<CarriereAchetee>();

        // (audit 2026-12-02) On ne la range pas pendant qu'un cheval y fait sa séance (la séance garde sa carrière jusqu'au bout).
        public override string RefusRanger() => UnChevalEnSeance() ? "un cheval y est en séance" : null;

        // Un cheval en séance ici : une séance (EducationCheval) et le cheval dans son emprise ; ou une séance qui se fait dans une carrière
        // (sprint, désensibilisation, corde, troupeau) et c'est la carrière la plus proche du cheval, celle que la séance a prise en commençant
        // (Carriere.LaPlusProche) : il peut en être sorti un moment. (Les séances ne disent pas quelle carrière elles utilisent.)
        public bool UnChevalEnSeance()
        {
            var deplacable = GetComponent<Deplacable>();
            var carriere = GetComponentInChildren<Carriere>();
            foreach (var cheval in Cheval.Tous)
            {
                if (!cheval) continue;
                var education = cheval.GetComponent<EducationCheval>();
                if (!education) continue;
                bool dansUneCarriere = education.EnSeancePour(CompetenceCompetition.Sprint) || education.EnDesensibilisation || education.EnCorde || education.EnTroupeau;
                if (!dansUneCarriere && !education.EnSeance) continue;
                Vector3 p = cheval.transform.position;
                bool dedans = (carriere && carriere.Contient(p)) || (deplacable && deplacable.EmpriseActuelle.Contient(new Vector2(p.x, p.z)));
                if (dedans) return true;
                if (dansUneCarriere && carriere && Carriere.LaPlusProche(p) == carriere) return true;
            }
            return false;
        }
    }
}
