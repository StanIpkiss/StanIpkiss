using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Le chien de berger. Il reste où il est tant que le joueur est proche (on
    // peut se retourner, le regarder et lui parler avec [E]) et le rejoint s'il
    // s'éloigne. Sur ordre, il court se placer derrière le troupeau et le pousse
    // vers l'autre pâturage : les bêtes avancent devant lui en passant par les
    // barrières. Il passe sous les clôtures comme un vrai chien (il ne bute sur rien).
    public class Chien : MonoBehaviour, IInteractif
    {
        enum Etat { AuPied, VersTroupeau, Conduit }

        [SerializeField] ReglagesRanch reglages;
        [SerializeField] Transform joueur;
        [Tooltip("Distance derrière le troupeau à laquelle le chien le pousse (m).")]
        [SerializeField] float distanceDerriere = 3.5f;
        [Tooltip("Au-delà de cette distance, le chien rejoint le joueur (m).")]
        [SerializeField] float distanceRappel = 8f;
        [Tooltip("Distance à laquelle il s'arrête près du joueur (m).")]
        [SerializeField] float distanceArret = 3f;
        [Tooltip("La zone du ranch : il ne suit pas le joueur au-dehors (vide = partout).")]
        [SerializeField] Bounds[] zonesRanch;
        [Tooltip("Où il attend quand le joueur quitte le ranch (sa niche).")]
        [SerializeField] Transform niche;

        readonly List<Boeuf> conduits = new List<Boeuf>();
        // Les barrières qu'il a ouvertes pour faire passer le troupeau : il les referme une fois tout le monde passé.
        readonly List<Barriere> ouvertesParLeChien = new List<Barriere>();
        Etat etat;
        Paturage destination;
        bool rejoint;

        public bool Disponible => etat == Etat.AuPied;
        // Vrai tant qu'un chien mène le troupeau : les bêtes ne cherchent pas à s'échapper par les barrières qu'il a ouvertes.
        public static bool AuTravail { get; private set; }

        // Une bête à mener : qui n'est pas avec le joueur, et pas déjà dans ce pâturage (sauf échappée : elle est dehors).
        static bool AMener(Boeuf boeuf, Paturage cible) => !boeuf.AvecLeJoueur && (boeuf.Paturage != cible || boeuf.Echappee);

        // Il ouvre la barrière de la porte du troupeau de chaque pâturage sur le chemin (départs et arrivée).
        void OuvrirLeChemin()
        {
            ouvertesParLeChien.Clear();
            var paturages = new HashSet<Paturage> { destination };
            foreach (var boeuf in conduits) if (!boeuf.Echappee && boeuf.Paturage) paturages.Add(boeuf.Paturage);
            foreach (var paturage in paturages)
            {
                var barriere = paturage.BarriereDeLaPorte;
                if (!barriere || barriere.Ouverte) continue;
                barriere.Ouvrir();
                ouvertesParLeChien.Add(barriere);
            }
        }

        void RefermerLeChemin()
        {
            foreach (var barriere in ouvertesParLeChien) if (barriere) barriere.Fermer();
            ouvertesParLeChien.Clear();
        }

        // Le pâturage peut-il accueillir tout le troupeau (les bêtes qui y sont et celles à y mener) ?
        public bool AssezDePlace(Paturage cible)
        {
            int total = 0;
            foreach (var boeuf in FindObjectsByType<Boeuf>(FindObjectsSortMode.None))
                if (!boeuf.AvecLeJoueur) total++;
            return total <= cible.CapaciteBetes;
        }

        // Retourne faux s'il n'y a aucune bête à déplacer (tout le troupeau y est déjà) ou pas assez de place.
        public bool MenerTroupeau(Paturage cible)
        {
            if (!AssezDePlace(cible)) return false;
            conduits.Clear();
            foreach (var boeuf in FindObjectsByType<Boeuf>(FindObjectsSortMode.None))
                if (AMener(boeuf, cible)) conduits.Add(boeuf);
            if (conduits.Count == 0) return false;
            destination = cible;
            etat = Etat.VersTroupeau;
            AuTravail = true;
            OuvrirLeChemin();
            return true;
        }

        // L'ordre donné en parlant au chien : mener le troupeau dans le pâturage où il y a le moins de bêtes.
        public string Decrire(Mains mains, out bool peutAgir)
        {
            peutAgir = false;
            if (!Disponible) return "Le chien est au travail";
            var cible = PaturageLeMoinsOccupe();
            if (!cible || TroupeauDejaDans(cible)) return "Le chien attend";
            if (!AssezDePlace(cible)) return $"Pas assez de place dans {cible.NomAffiche} pour tout le troupeau";
            peutAgir = true;
            return $"Chien : mener le troupeau dans {cible.NomAffiche}";
        }

        public void Interagir(Mains mains)
        {
            var cible = PaturageLeMoinsOccupe();
            if (cible) MenerTroupeau(cible);
        }

        static Paturage PaturageLeMoinsOccupe()
        {
            Paturage meilleur = null;
            foreach (var paturage in Paturage.Tous)
                if (!meilleur || paturage.Occupants < meilleur.Occupants) meilleur = paturage;
            return meilleur;
        }

        public bool TroupeauDejaDans(Paturage cible)
        {
            foreach (var boeuf in FindObjectsByType<Boeuf>(FindObjectsSortMode.None))
                if (AMener(boeuf, cible)) return false;
            return true;
        }

        void Update()
        {
            switch (etat)
            {
                case Etat.AuPied:
                {
                    // Le joueur a quitté le ranch (vers la ville) : il rentre à sa niche et l'attend.
                    if (!AuRanch(joueur.position))
                    {
                        if (niche) Courir(niche.position, reglages.vitesseChien, 0.5f);
                        rejoint = true;
                        break;
                    }
                    // Il reste sur place tant que le joueur est proche, et le rejoint s'il s'éloigne.
                    Vector3 ecart = joueur.position - transform.position;
                    ecart.y = 0f;
                    if (ecart.magnitude > distanceRappel) rejoint = true;
                    if (rejoint && Courir(joueur.position, reglages.vitesseChien, distanceArret)) rejoint = false;
                    break;
                }
                case Etat.VersTroupeau:
                    // Une fois derrière le troupeau, les bêtes se mettent en marche.
                    if (Courir(DerriereTroupeau(), reglages.vitesseChien, 1.5f))
                    {
                        foreach (var boeuf in conduits) boeuf.Conduire(destination);
                        etat = Etat.Conduit;
                    }
                    break;

                case Etat.Conduit:
                    conduits.RemoveAll(b => !b || !b.EnConduite);
                    if (conduits.Count == 0)
                    {
                        // Tout le monde est passé : il referme derrière lui.
                        RefermerLeChemin();
                        AuTravail = false;
                        etat = Etat.AuPied;
                        rejoint = true;
                    }
                    else Courir(DerriereTroupeau(), reglages.vitesseConduite + 1f, 0.5f);
                    break;
            }
        }

        void OnDisable() => AuTravail = false;

        bool AuRanch(Vector3 position)
        {
            if (zonesRanch == null || zonesRanch.Length == 0) return true;
            foreach (var zone in zonesRanch)
                if (position.x >= zone.min.x && position.x <= zone.max.x && position.z >= zone.min.z && position.z <= zone.max.z) return true;
            return false;
        }

        // Derrière le troupeau, à l'opposé de l'endroit où il doit aller.
        Vector3 DerriereTroupeau()
        {
            Vector3 centre = Vector3.zero;
            foreach (var boeuf in conduits) centre += boeuf.transform.position;
            centre /= Mathf.Max(1, conduits.Count);
            Vector3 versBut = destination.Porte.position - centre;
            versBut.y = 0f;
            if (versBut.sqrMagnitude < 0.01f) versBut = Vector3.forward;
            return centre - versBut.normalized * distanceDerriere;
        }

        // Retourne vrai une fois arrivé à moins de « tolerance ».
        bool Courir(Vector3 cible, float vitesse, float tolerance)
        {
            Vector3 ecart = cible - transform.position;
            ecart.y = 0f;
            float distance = ecart.magnitude;
            if (distance <= tolerance) return true;
            Vector3 direction = ecart / distance;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), 360f * Time.deltaTime);
            transform.position += direction * Mathf.Min(Mathf.Min(vitesse, distance * 3f) * Time.deltaTime, distance);
            return false;
        }
    }
}
