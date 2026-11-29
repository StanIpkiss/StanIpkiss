using UnityEngine;

namespace Ranch
{
    // LA BENNE du pick-up 4x4 (2026-11-17, Benjamin : « je ne peux pas mettre la poule dans le pick-up ») : sur la boîte de collision du bas
    // de la benne (« Benne », posée par l'outil des collisions par morceaux). Une poule dans les bras : on vise le pick-up, [E] « Mettre la
    // poule dans la benne » (ou on l'y lâche) ; elle s'y tient immobile et suit le véhicule ; on la reprend en la visant. Sans poule : ce
    // qu'on fait avec le véhicule (monter, ouvrir…).
    // (Dans son propre fichier : rangée dans ITransportePoules.cs, Unity ne pouvait pas la brancher, le prefab avait un script manquant.)
    public class BennePoules : MonoBehaviour, IInteractif, ITransportePoules
    {
        // Sans poule, la benne visée EST le coffre du pick-up (CoffreVehicule, 2026-11-28 : « le coffre se gère seulement en interagissant
        // avec le coffre ») : l'ouvrir, ou y ranger ce qu'on a en main.
        CoffreVehicule Coffre => vehicule ? CoffreVehicule.De(vehicule) : null;

        [Tooltip("Combien de poules la benne peut porter.")]
        [SerializeField, Min(1)] int poulesMax = 4;

        Vehicule vehicule;
        BoxCollider boite;
        Poule[] poules;

        void Awake()
        {
            vehicule = GetComponentInParent<Vehicule>();
            boite = GetComponent<BoxCollider>();
            poules = new Poule[poulesMax];
        }

        public Collider CorpsDuVehicule => vehicule ? vehicule.Corps : null;

        public void RetirerPoule(Poule poule)
        {
            int i = System.Array.IndexOf(poules, poule);
            if (i >= 0) poules[i] = null;
        }

        int Libre() => System.Array.FindIndex(poules, p => !p);

        public string Decrire(Mains mains, out bool peutAgir)
        {
            if (mains.PouleTenue)
            {
                peutAgir = Libre() >= 0 && (!vehicule || !vehicule.EstConduite);
                return peutAgir ? "Mettre la poule dans la benne" : "La benne est pleine";
            }
            var coffre = Coffre;
            if (coffre) return coffre.Decrire(mains, out peutAgir);
            if (vehicule) return vehicule.Decrire(mains, out peutAgir);
            peutAgir = false;
            return "";
        }

        public void Interagir(Mains mains)
        {
            if (!mains.PouleTenue)
            {
                var coffre = Coffre;
                if (coffre) coffre.Interagir(mains);
                else if (vehicule) vehicule.Interagir(mains);
                return;
            }
            Recevoir(mains);
        }

        // La poule tenue va à une place libre de la benne (faux : benne pleine).
        public bool Recevoir(Mains mains) => mains && Accueillir(mains.PouleTenue, "mise par le joueur");

        // Une poule (dans les bras, ou libre sur le pick-up) va à une place libre (faux : benne pleine).
        public bool Accueillir(Poule poule, string comment)
        {
            if (!poule) return false;
            if (System.Array.IndexOf(poules, poule) >= 0) return true;
            int i = Libre();
            if (i < 0) { Poule.Noter($"benne pleine, poule refusée ({comment})"); return false; }
            poules[i] = poule;
            poule.MonterDans(this, transform, Place(i));
            Poule.Noter($"poule dans la benne, place {i} ({comment}) : {poule.transform.position:F2}, plancher à {transform.TransformPoint(Place(i)).y:F2} m");
            return true;
        }

        // La benne du pick-up touché par ce collider (la benne, une ridelle, la cabine, le corps…) ; null : ce n'est pas un pick-up à benne.
        // 2026-11-17 (Benjamin : « elle traverse le pick-up et elle tombe ») : une poule LÂCHÉE sur le pick-up y était posée libre,
        // flânait et tombait en roulant ; elle va maintenant à sa place dans la benne, quoi qu'on vise du pick-up.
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

        // Tous les colliders du véhicule (les morceaux : châssis, cabine, ridelles…) : la poule transportée n'en touche aucun.
        public Collider[] CollidersDuVehicule =>
            vehicule ? vehicule.GetComponentsInChildren<Collider>() : GetComponentsInChildren<Collider>();

        // La place n° i sur le plancher de la benne (le dessus de sa boîte) : deux de front, une rangée tous les 0,6 m vers l'arrière.
        Vector3 Place(int i)
        {
            Vector3 c = boite ? boite.center : Vector3.zero, s = boite ? boite.size : new Vector3(1.6f, 0.4f, 1.8f);
            float x = (i % 2 == 0 ? -0.22f : 0.22f) * s.x;
            float z = c.z + s.z * 0.3f - (i / 2) * 0.6f;
            return new Vector3(c.x + x, c.y + s.y * 0.5f + 0.02f, z);
        }
    }
}
