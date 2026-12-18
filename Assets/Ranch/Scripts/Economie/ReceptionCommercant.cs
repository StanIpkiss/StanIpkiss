using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // LE COMMERÇANT VIENT RECEVOIR SA LIVRAISON (2026-12-17, à l'essai ; avant, il fallait aller le chercher dans sa boutique).
    //  - Une vente est promise et des bêtes du joueur arrivent près de son enclos (dedans, derrière le joueur ou dans la remorque) : il quitte
    //    son comptoir et attend devant l'enclos.
    //  - Le compte y est : il vient au joueur (descendu du véhicule) et l'interpelle : son dialogue habituel, marché conclu, il paye sur place.
    //    Une seule fois : le joueur ferme sans conclure, il ne le harcèle pas.
    //  - C'est payé, ou plus rien n'arrive depuis un moment : il retourne à son comptoir.
    // Posé tout seul par NegociationCommercant.
    public class ReceptionCommercant : MonoBehaviour
    {
        const float PorteeArrivee = 32f;      // une bête du joueur à cette distance de l'enclos (m) : il sort
        const float DistanceAborder = 4f, PorteeJoueur = 45f;
        const float AttenteDepart = 12f;      // plus rien n'arrive : il rentre après ce temps (s)

        NegociationCommercant commercant;
        Vector3 poste, facePoste;
        bool dehors, interpelle;
        float prochainRegard, prochainPas, dernierSigne = -100f, finConversation = -100f;
        readonly List<Vector3> chemin = new List<Vector3>();

        public bool Occupe => dehors || (commercant && commercant.ALivrer != null && Arrivage());

        void Start()
        {
            commercant = GetComponent<NegociationCommercant>();
            poste = transform.position;
            var corps = CorpsPnj.De(transform);
            facePoste = corps ? corps.Avant : transform.forward;
        }

        void Update()
        {
            if (Time.time < prochainRegard) return;
            prochainRegard = Time.time + 0.25f;
            if (DialoguePnj.Parle(transform)) { finConversation = Time.time; return; }
            var remise = GetComponent<RemiseArgent>();
            if (remise && remise.EnCours) { finConversation = Time.time; return; }

            if (commercant.ALivrer == null)
            {
                interpelle = false;
                if (dehors && (DistanceDuJoueur > 4f || Time.time - finConversation > 8f)) Rentrer();
                return;
            }
            if (commercant.CompteBon)
            {
                if (!interpelle) VenirAuJoueur();
                return;
            }
            interpelle = false;
            if (Arrivage()) dernierSigne = Time.time;
            if (!dehors && Time.time - dernierSigne < 1f) Sortir();
            else if (dehors && Time.time - dernierSigne > AttenteDepart) Rentrer();
        }

        float DistanceDuJoueur => Joueur.Actuel ? Vector3.ProjectOnPlane(Joueur.Actuel.transform.position - transform.position, Vector3.up).magnitude : float.MaxValue;

        bool Arrivage()
        {
            var enclos = commercant.Enclos;
            if (!enclos) return false;
            foreach (var b in Bovin.Toutes)
            {
                if (!b || !b.AuJoueur || b.Sauvage) continue;
                if (enclos.Contient(b.transform.position)) return true;
                if (b.AvecLeJoueur && (b.transform.position - enclos.transform.position).sqrMagnitude < PorteeArrivee * PorteeArrivee) return true;
            }
            return false;
        }

        bool Aller(Vector3 but, Vector3 face, string quoi)
        {
            if (Time.time < prochainPas) return false;
            prochainPas = Time.time + 1.2f;
            face.y = 0f;
            var corps = CorpsPnj.De(transform);
            if (!corps) return false;
            if (!Chemin.Trouver(transform.position, but, 0.3f, new[] { transform }, chemin))
            {
                if (quoi != null) NegociationCommercant.Noter($"{commercant.Nom} ne trouve pas de chemin ({quoi})");
                return false;
            }
            corps.SuivreChemin(chemin, face);
            if (quoi != null) NegociationCommercant.Noter($"{commercant.Nom} {quoi}");
            return true;
        }

        void Sortir()
        {
            var enclos = commercant.Enclos;
            if (Aller(enclos.PlaceDevant, enclos.transform.position - enclos.PlaceDevant, "vient attendre la livraison devant l'enclos")) dehors = true;
        }

        void Rentrer()
        {
            if (Aller(poste, facePoste, "retourne à son comptoir")) dehors = false;
        }

        void VenirAuJoueur()
        {
            var mains = Joueur.Actuel ? Joueur.Actuel.GetComponentInChildren<Mains>() : null;
            if (!mains || mains.Vehicule) return;   // (il attend qu'il descende)
            Vector3 vers = Vector3.ProjectOnPlane(Joueur.Actuel.transform.position - transform.position, Vector3.up);
            float d = vers.magnitude;
            if (d > PorteeJoueur) return;
            if (d < DistanceAborder && ProblemeBetesMaigres.VoitLeJoueur(transform, 180f))
            {
                if (!ProblemeBetesMaigres.Aborder(transform)) return;
                interpelle = dehors = true;
                NegociationCommercant.Noter($"{commercant.Nom} a son compte : il aborde le joueur à {d:0.0} m");
                return;
            }
            if (Aller(Joueur.Actuel.transform.position - vers.normalized * Mathf.Min(1.8f, d * 0.5f), vers, dehors ? null : "a son compte, il vient voir le joueur")) dehors = true;
        }
    }
}
