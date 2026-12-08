using UnityEngine;

namespace Ranch
{
    // LA BENNE du pick-up 4x4 (2026-11-17, Benjamin : « je ne peux pas mettre la poule dans le pick-up ») : sur la boîte de collision du bas
    // de la benne (« Benne », posée par l'outil des collisions par morceaux). C'est elle qu'on vise pour se servir du coffre du pick-up
    // (CoffreVehicule) : l'ouvrir, y ranger ce qu'on a en main. Sans coffre : ce qu'on fait avec le véhicule (monter, ouvrir…).
    // LES POULES PRENNENT UNE CASE DU COFFRE (2026-12-08, Benjamin : « les poules ne prennent pas la place des slots, on peut en mettre
    // autant qu'on veut ; reprends le système des slots ») : plus de places à part (l'ancien `poulesMax`, 4, hors des 6 cases). Poule dans
    // les bras, [E] sur la benne ouvre le menu du coffre (« Ouvrir : Benne (2/6) ») : on la glisse de « dans les mains » vers une case.
    // Lâchée [G] sur le pick-up (ou libre sur sa tôle) : la première case libre ; coffre plein : refusée.
    // (Dans son propre fichier : rangée dans ITransportePoules.cs, Unity ne pouvait pas la brancher, le prefab avait un script manquant.)
    // ITransportePoules : la marque d'un véhicule où mettre la poule tenue (Interaction) ; les poules sont dans son coffre.
    public class BennePoules : MonoBehaviour, IInteractif, ITransportePoules
    {
        CoffreVehicule Coffre => vehicule ? CoffreVehicule.De(vehicule) : null;

        Vehicule vehicule;

        void Awake() => vehicule = GetComponentInParent<Vehicule>();

        public Collider CorpsDuVehicule => vehicule ? vehicule.Corps : null;

        // (les poules sont rangées dans le coffre : c'est lui qui les rend)
        public void RetirerPoule(Poule poule)
        {
            var coffre = Coffre;
            if (coffre) coffre.RetirerPoule(poule);
        }

        public string Decrire(Mains mains, out bool peutAgir)
        {
            var coffre = Coffre;
            if (coffre) return coffre.Decrire(mains, out peutAgir);
            if (vehicule && !mains.PouleTenue) return vehicule.Decrire(mains, out peutAgir);
            peutAgir = false;
            return "";
        }

        public void Interagir(Mains mains)
        {
            var coffre = Coffre;
            if (coffre) coffre.Interagir(mains);
            else if (vehicule && !mains.PouleTenue) vehicule.Interagir(mains);
        }

        // La poule tenue, lâchée sur le pick-up : dans la première case libre du coffre (faux : coffre plein).
        public bool Recevoir(Mains mains) => mains && Accueillir(mains.PouleTenue, "lâchée par le joueur");

        // Une poule (dans les bras, ou libre sur le pick-up) va dans la première case libre du coffre (faux : plein).
        public bool Accueillir(Poule poule, string comment)
        {
            if (!poule) return false;
            var coffre = Coffre;
            if (!coffre) return false;
            if (coffre.CaseDe(poule) >= 0) return true;
            int i = coffre.CaseLibre;
            if (i < 0) { Poule.Noter($"coffre plein, poule refusée ({comment})"); return false; }
            coffre.Ranger(i, poule);
            Poule.Noter($"poule dans la case {i + 1} du coffre ({comment}) : {poule.transform.position:F2}");
            return true;
        }

        // La benne du pick-up touché par ce collider (la benne, une ridelle, la cabine, le corps…) ; null : ce n'est pas un pick-up à benne.
        // 2026-11-17 (Benjamin : « elle traverse le pick-up et elle tombe ») : une poule LÂCHÉE sur le pick-up y était posée libre,
        // flânait et tombait en roulant ; elle va maintenant dans le coffre, quoi qu'on vise du pick-up.
        public static BennePoules De(Collider collider)
        {
            if (!collider) return null;
            var benne = collider.GetComponentInParent<BennePoules>();
            if (benne) return benne;
            var v = collider.GetComponentInParent<Vehicule>();
            if (!v) return null;
            benne = v.GetComponentInChildren<BennePoules>();
            if (benne) return benne;
            // Le prefab garde un script manquant tant que l'outil des collisions n'a pas été relancé : la benne se branche ici, sur sa boîte.
            foreach (var t in v.GetComponentsInChildren<BoxCollider>())
                if (t.name == "Benne") return t.gameObject.AddComponent<BennePoules>();
            return null;
        }
    }
}
