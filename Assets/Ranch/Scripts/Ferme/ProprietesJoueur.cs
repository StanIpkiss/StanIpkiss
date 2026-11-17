using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Les PROPRIÉTÉS DU JOUEUR, pour y livrer ce qu'il achète (2026-11-14, Benjamin : un véhicule de Beckwood Trucks « à chercher au
    // magasin ou livré chez le joueur, au choix de sa propriété ») :
    //  - les terrains qui ont son PC (PosteDeGestion → sa ZoneRanch : le ranch de départ, un terrain construit) ;
    //  - les terrains achetés à l'agence des Fox (TerrainAVendre.Achete).
    // Et, pour chacune, une PLACE LIBRE au sol juste à côté (hors de la clôture), où garer un véhicule livré.
    public static class ProprietesJoueur
    {
        public struct Propriete
        {
            public string nom;
            public Vector3 centre;
            public Quaternion rotation;
            public Vector2 taille;
        }

        // Ses HABITATIONS seulement (une maison et son PC) : où livrer un véhicule (Benjamin, 2026-11-14 : « la carte avec seulement les
        // habitations du joueur »).
        // Mémorisées quelques secondes (les menus des commerces la demandent plusieurs fois par seconde, une fois par véhicule en vente) : une
        // liste jamais modifiée une fois rendue, remplacée par une neuve à l'échéance. Un terrain acheté ou construit apparaît au plus
        // DureeMemoire plus tard, ou tout de suite à l'ouverture d'un commerce (Invalider).
        const float DureeMemoire = 3f;
        static List<Propriete> habitationsMemorisees;
        static float habitationsJusqua;

        // Oublie la liste mémorisée (à l'ouverture d'un commerce, ou si les habitations viennent de changer).
        public static void Invalider() => habitationsMemorisees = null;

        public static List<Propriete> Habitations()
        {
            float maintenant = Time.unscaledTime;
            // (une échéance très lointaine : un reste d'un Play précédent)
            if (habitationsMemorisees != null && maintenant < habitationsJusqua && habitationsJusqua < maintenant + DureeMemoire * 2f) return habitationsMemorisees;
            var liste = new List<Propriete>();
            foreach (var poste in Object.FindObjectsByType<PosteDeGestion>(FindObjectsSortMode.None))
            {
                var zone = poste ? poste.Zone : null;
                if (zone) Ajouter(liste, zone.Nom, zone.transform.position, zone.transform.rotation, zone.Taille);
            }
            habitationsMemorisees = liste;
            habitationsJusqua = maintenant + DureeMemoire;
            return liste;
        }

        public static List<Propriete> Toutes()
        {
            var liste = new List<Propriete>();
            foreach (var poste in Object.FindObjectsByType<PosteDeGestion>(FindObjectsSortMode.None))
            {
                var zone = poste ? poste.Zone : null;
                if (zone) Ajouter(liste, zone.Nom, zone.transform.position, zone.transform.rotation, zone.Taille);
            }
            foreach (var terrain in TerrainAVendre.Tous)
                if (terrain && terrain.Achete) Ajouter(liste, terrain.nomTerrain, terrain.Centre, Quaternion.identity, terrain.taille);
            return liste;
        }

        // Une même propriété vue deux fois (son PC et sa pancarte) : une seule ; deux noms pareils : numérotés.
        static void Ajouter(List<Propriete> liste, string nom, Vector3 centre, Quaternion rotation, Vector2 taille)
        {
            foreach (var p in liste)
                if ((p.centre - centre).sqrMagnitude < 25f * 25f) return;
            string unique = string.IsNullOrWhiteSpace(nom) ? "Ta propriété" : nom;
            int n = 2;
            while (liste.Exists(p => p.nom == unique)) unique = $"{nom} {n++}";
            liste.Add(new Propriete { nom = unique, centre = centre, rotation = rotation, taille = taille });
        }

        // Une place libre et plate au sol, à 5 m de la limite de la propriété (devant, puis sur les côtés, puis derrière), assez grande pour
        // « demi » (la demi-taille du véhicule) ; le véhicule y est parallèle au bord. Aucune : devant la propriété.
        public static Vector3 PlaceLivraison(Propriete p, Vector3 demi, out Quaternion rotation)
        {
            Vector3 avant = p.rotation * Vector3.forward, droite = p.rotation * Vector3.right;
            float dx = p.taille.x / 2f + 5f, dz = p.taille.y / 2f + 5f;
            var cotes = new[]
            {
                (-avant, dz, droite, p.taille.x), (droite, dx, avant, p.taille.y),
                (-droite, dx, avant, p.taille.y), (avant, dz, droite, p.taille.x),
            };
            foreach (var (sortie, distance, long_, longueur) in cotes)
                foreach (float part in new[] { 0f, -0.3f, 0.3f })
                {
                    Vector3 point = p.centre + sortie * distance + long_ * (part * longueur);
                    if (!AuSol(point, out Vector3 sol)) continue;
                    var sens = Quaternion.LookRotation(long_, Vector3.up);
                    if (!Libre(sol, sens, demi)) continue;
                    rotation = sens;
                    return sol;
                }
            rotation = Quaternion.LookRotation(droite, Vector3.up);
            Vector3 devant = p.centre - avant * dz;
            return AuSol(devant, out Vector3 repli) ? repli : devant;
        }

        // Le sol sous ce point (le plus haut obstacle touché d'en haut) ; faux si c'est un toit ou une pente trop forte.
        static bool AuSol(Vector3 point, out Vector3 sol)
        {
            sol = point;
            if (!Physics.Raycast(point + Vector3.up * 40f, Vector3.down, out var impact, 120f, ~0, QueryTriggerInteraction.Ignore)) return false;
            sol = impact.point;
            return impact.normal.y > 0.85f && !(impact.collider is MeshCollider m && m.GetComponentInParent<Rigidbody>());
        }

        static bool Libre(Vector3 sol, Quaternion sens, Vector3 demi, GameObject saufLui = null)
        {
            foreach (var c in Physics.OverlapBox(sol + Vector3.up * (demi.y + 0.2f), demi, sens, ~0, QueryTriggerInteraction.Ignore))
                if (c && !(c is TerrainCollider) && !(saufLui && c.transform.IsChildOf(saufLui.transform))) return false;
            return true;
        }

        // La demi-taille d'un véhicule (largeur, hauteur, longueur), d'après ses rendus.
        static Vector3 DemiTaille(GameObject vehicule)
        {
            var bornes = new Bounds(vehicule.transform.position, Vector3.zero);
            foreach (var r in vehicule.GetComponentsInChildren<Renderer>()) bornes.Encapsulate(r.bounds);
            float largeur = Mathf.Min(bornes.extents.x, bornes.extents.z), longueur = Mathf.Max(bornes.extents.x, bornes.extents.z);
            return new Vector3(Mathf.Clamp(largeur, 0.8f, 2f), Mathf.Clamp(bornes.extents.y, 0.6f, 1.6f), Mathf.Clamp(longueur, 1.2f, 4f));
        }

        // Le véhicule acheté « au magasin » : sur la PLACE DE RETRAIT du magasin (Benjamin, 2026-11-14 : « sur une place dédiée ; s'il y a
        // déjà un véhicule sur la place, il se met à côté ») : la place, sinon à côté (à droite, à gauche, de plus en plus loin).
        public static void GarerSurPlace(GameObject vehicule, Transform place)
        {
            var demi = DemiTaille(vehicule);
            float pas = demi.x * 2f + 1.2f;
            for (int k = 0; k < 9; k++)
            {
                int cote = k == 0 ? 0 : (k % 2 == 1 ? 1 : -1) * ((k + 1) / 2);
                Vector3 point = place.position + place.right * (cote * pas);
                if (!AuSol(point, out var sol)) sol = point;
                if (!Libre(sol, place.rotation, demi, vehicule)) continue;
                Deplacer(vehicule, sol, place.rotation);
                return;
            }
            Deplacer(vehicule, place.position, place.rotation);   // tout est pris : sur la place quand même
        }

        // Le véhicule (ou la remorque) amené à cette propriété, garé sur une place libre.
        public static void Livrer(GameObject vehicule, Propriete p)
        {
            var place = PlaceLivraison(p, DemiTaille(vehicule), out var sens);
            Deplacer(vehicule, place, sens);
        }

        static void Deplacer(GameObject vehicule, Vector3 place, Quaternion sens)
        {
            var controleur = vehicule.GetComponent<CharacterController>();
            if (controleur) controleur.enabled = false;
            vehicule.transform.SetPositionAndRotation(place, sens);
            if (controleur) controleur.enabled = true;
            if (vehicule.TryGetComponent(out Rigidbody corps))
            {
                corps.position = place;
                corps.rotation = sens;
                if (!corps.isKinematic) { corps.linearVelocity = Vector3.zero; corps.angularVelocity = Vector3.zero; }
            }
            Physics.SyncTransforms();
        }
    }
}
