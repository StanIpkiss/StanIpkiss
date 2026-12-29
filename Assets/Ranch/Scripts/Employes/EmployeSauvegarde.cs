using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // LA SAUVEGARDE D'UN EMPLOYÉ (2026-11-25, Benjamin : « si j'embauche un employé, que je save et que je relance, tout disparaît ? » ;
    // Docs/Employes.md) : l'embauche, son salaire, sa loyauté, sa paie et sa prime, s'il râle, un refus, son terrain, ses tâches et où il est.
    // Ce qu'il porte est sauvé dans le rangement où il l'a pris, sinon à ses pieds (Sauvegarde.SauverObjetsPortes) ; au chargement il reprend sa journée, les mains libres.
    [Serializable]
    public class EmployeSauve
    {
        public string chemin, nom;
        public Vector3 position;
        public float rotationY;
        public bool recrute, loyauteVerrouillee;
        public bool mort;   // tué en livraison (2026-12-28) : il ne revient pas
        public int salaire;
        public float loyaute;
        public int jourPaye, jourCompte, jourRale, jourPrime, jourRefus;
        public LieuSauve terrain = new LieuSauve();
        public List<TacheSauvee> taches = new List<TacheSauvee>();
        // la zone de chaque tâche du PC (2026-11-27) ; absente (ancienne partie) : celle de ses travaux
        public List<LieuSauve> zonesTaches = new List<LieuSauve>();
    }

    [Serializable]
    public class TacheSauvee
    {
        public int type;
        // sa tâche du PC (2026-11-27) ; -1 (ancienne partie) : une tâche par travail, dans l'ordre
        public int groupe = -1;
        public LieuSauve zone = new LieuSauve(), prise = new LieuSauve(), lieu = new LieuSauve(), provision = new LieuSauve(), depot = new LieuSauve();
    }

    // Un endroit du ranch (un abreuvoir, un coffre, un poulailler…) retrouvé après un chargement : son genre, et où il est.
    [Serializable]
    public class LieuSauve
    {
        public string genre = "";   // vide : aucun
        public string chemin = "";
        public Vector3 position;

        static readonly (string genre, Type type)[] Genres =
        {
            ("stockage", typeof(Stockage)), ("brouette", typeof(Brouette)), ("poulailler", typeof(Poulailler)), ("paturage", typeof(Paturage)),
            ("box", typeof(BoxCheval)), ("abreuvoir", typeof(Abreuvoir)), ("ratelier", typeof(Ratelier)), ("mangeoire", typeof(Mangeoire)),
            ("source", typeof(Source)), ("grange", typeof(Grange)), ("terrain", typeof(ZoneRanch)),
        };

        public static LieuSauve De(Component c)
        {
            var l = new LieuSauve();
            if (!c) return l;
            foreach (var (genre, type) in Genres)
                if (type.IsInstanceOfType(c))
                {
                    l.genre = genre;
                    l.chemin = Sauvegarde.CheminDe(c.transform);
                    l.position = c.transform.position;
                    return l;
                }
            Debug.LogWarning($"Ranch : sauvegarde : un lieu de travail de genre inconnu ({c.GetType().Name}) n'est pas sauvé.", c);
            return l;
        }

        // Le même genre, exactement là ; sinon du même nom, au plus près (3 m) ; sinon au plus près (1,5 m). Null : plus là.
        public Component Retrouver()
        {
            if (string.IsNullOrEmpty(genre)) return null;
            Type type = null;
            foreach (var g in Genres) if (g.genre == genre) type = g.type;
            if (type == null) return null;
            Component exact = null, memeNom = null, proche = null;
            float dExact = 0.3f, dNom = 3f, dProche = 1.5f;
            foreach (var o in UnityEngine.Object.FindObjectsByType(type, FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                var c = o as Component;
                if (!c) continue;
                float d = Vector3.Distance(c.transform.position, position);
                if (d < dExact) { dExact = d; exact = c; }
                if (d < dProche) { dProche = d; proche = c; }
                if (d < dNom && Sauvegarde.CheminDe(c.transform) == chemin) { dNom = d; memeNom = c; }
            }
            var trouve = exact ? exact : memeNom ? memeNom : proche;
            if (trouve || (type != typeof(Abreuvoir) && type != typeof(Ratelier))) return trouve;
            // (2026-12-22) une partie d'avant les pâturages à la clôture : son bac est passé du milieu du pré à la clôture du devant
            var pature = Paturage.Contenant(position);
            if (!pature || !pature.GetComponent<PaturageCloture>()) return null;
            return type == typeof(Abreuvoir) ? pature.Abreuvoir : pature.Ratelier;
        }
    }

    public partial class Employe
    {
        public EmployeSauve Sauver()
        {
            var s = new EmployeSauve
            {
                chemin = Sauvegarde.CheminDe(transform), nom = nom, position = PositionASauver, rotationY = transform.eulerAngles.y,
                mort = Mort, recrute = Recrute, salaire = salaireConclu, loyaute = loyaute, loyauteVerrouillee = loyauteVerrouillee,
                jourPaye = jourPaye, jourCompte = jourCompte, jourRale = jourRale, jourPrime = jourDernierePrime, jourRefus = jourRefus,
                terrain = LieuSauve.De(terrain),
            };
            if (Recrute)
            {
                foreach (var t in taches)
                    s.taches.Add(new TacheSauvee
                    {
                        type = (int)t.type, groupe = t.Groupe, zone = LieuSauve.De(t.Zone), prise = LieuSauve.De(t.Prise), lieu = LieuSauve.De(t.Lieu),
                        provision = LieuSauve.De(t.Provision), depot = LieuSauve.De(t.Depot),
                    });
                for (int g = 0; g < TachesMax; g++) s.zonesTaches.Add(LieuSauve.De(zonesTaches[g]));
            }
            return s;
        }

        // Les choses qu'il porte, et le rangement où il les a prises (null : on ne sait pas). La brouette qu'il pousse est sauvée avec les autres.
        public IEnumerable<(IObjetInventaire objet, Stockage rangement)> ObjetsPortes()
        {
            if (Seau) yield return (Seau, PriseDe(TypeTache.Eau));
            VerifierPanier();   // (un panier qui n'est plus dans sa main n'est pas à sauver avec lui : il serait en double)
            if (panier) yield return (panier, coffreDuPanier ? coffreDuPanier : PriseDe(TypeTache.Oeufs));
            if (sac) yield return (sac, PriseDe(TypeTache.Graines));
        }

        Stockage PriseDe(TypeTache type)
        {
            foreach (var t in taches) if (t.TypeConnu && t.type == type && t.Rangement) return t.Rangement;
            return null;
        }

        // Chacun retrouvé par son chemin (puis son nom).
        public static void RestaurerTous(List<EmployeSauve> sauves)
        {
            var libres = new List<Employe>(tous);
            foreach (var s in sauves)
            {
                var e = libres.Find(x => x && x.Nom == s.nom && Sauvegarde.CheminDe(x.transform) == s.chemin);
                if (!e) e = libres.Find(x => x && x.Nom == s.nom);
                if (!e)
                {
                    if (s.recrute) Debug.LogWarning($"Ranch : sauvegarde : l'employé « {s.nom} » n'est plus dans la scène : il n'est pas repris.");
                    continue;
                }
                libres.Remove(e);
                if (s.mort) { e.Mourir(false); continue; }
                try { e.Restaurer(s); }
                catch (Exception erreur) { Debug.LogError($"Ranch : sauvegarde : l'employé « {s.nom} » n'est repris qu'en partie : {erreur}", e); }
                if (s.recrute) Debug.Log($"Ranch : sauvegarde : {s.nom} travaille toujours pour John (loyauté {e.Loyaute:0}, {e.Salaire} $/jour, {e.Taches.Count} tâche(s)).", e);
            }
        }

        public void Restaurer(EmployeSauve s)
        {
            jourRefus = s.jourRefus;
            // (2026-12-08) les mains libres : ce qu'il portait est déjà rendu à son rangement par la sauvegarde (avant, il croyait encore
            // tenir son panier, que le joueur reprenait dans le coffre : en le « rangeant », il le faisait disparaître des mains du joueur)
            OublierCeQuIlPorte();
            if (!s.recrute) return;
            Recrute = true;
            VieDHabitant(false);
            salaireConclu = s.salaire;
            loyaute = Mathf.Clamp(s.loyaute, 0f, 100f);
            loyauteVerrouillee = s.loyauteVerrouillee;
            jourPaye = s.jourPaye;
            jourCompte = s.jourCompte;
            jourRale = s.jourRale;
            jourDernierePrime = s.jourPrime;
            terrain = s.terrain != null ? s.terrain.Retrouver() as ZoneRanch : null;
            posteGarde = null;
            taches.Clear();
            Array.Clear(zonesTaches, 0, zonesTaches.Length);
            if (s.zonesTaches != null)
                for (int g = 0; g < s.zonesTaches.Count && g < TachesMax; g++)
                    if (s.zonesTaches[g] != null && TacheEmploye.EstZone(s.zonesTaches[g].Retrouver())) zonesTaches[g] = s.zonesTaches[g].Retrouver();
            for (int i = 0; i < s.taches.Count; i++)
            {
                var t = s.taches[i];
                int groupe = t.groupe >= 0 ? t.groupe : i;   // ancienne partie : une tâche par travail
                if (groupe >= TachesMax) continue;
                var zone = t.zone.Retrouver();
                if (!zonesTaches[groupe] && TacheEmploye.EstZone(zone)) zonesTaches[groupe] = zone;
                zone = zonesTaches[groupe];
                var lieu = t.lieu.Retrouver();
                // ce qui n'est plus là (ou n'est plus dans sa zone) : à cocher de nouveau au PC
                if (!zone || !lieu || !TacheEmploye.LieuxDe(zone).Contains(lieu) || !TacheEmploye.TypeDe(lieu, out var type) || !PeutPrendre(groupe, type))
                {
                    Debug.LogWarning($"Ranch : sauvegarde : un travail de {nom} ({(TypeTache)t.type}) n'est plus possible après le chargement : à cocher de nouveau au PC.", this);
                    continue;
                }
                var tache = new TacheEmploye
                {
                    Groupe = groupe, type = type, Zone = zone, Lieu = lieu, Prise = t.prise.Retrouver(),
                    Provision = t.provision.Retrouver(), Depot = t.depot.Retrouver() as Stockage,
                };
                if (tache.Prise && !TacheEmploye.PriseConvient(tache.type, tache.Prise)) tache.Prise = null;
                taches.Add(tache);
                if (!tache.Complete)
                    Debug.LogWarning($"Ranch : sauvegarde : un travail de {nom} n'est pas complet après le chargement (étape {tache.EtapeSuivante}) : à finir au PC.", this);
            }
            // là où il était
            if (Corps) Corps.Teleporter(s.position, Quaternion.Euler(0f, s.rotationY, 0f) * Vector3.forward);
            else transform.SetPositionAndRotation(s.position, Quaternion.Euler(0f, s.rotationY, 0f));
        }
    }
}
