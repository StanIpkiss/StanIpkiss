using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // LE COMMERÇANT VIENT RECEVOIR SA LIVRAISON (2026-12-17, à l'essai ; avant, il fallait aller le chercher dans sa boutique).
    //  - Une vente est promise et des bêtes du joueur arrivent près de son enclos (dedans, derrière le joueur ou dans la remorque) : il quitte
    //    son comptoir et attend devant l'enclos.
    //  - EN VÉHICULE (2026-12-20, Benjamin : « pour le commerçant, on peut tester ») : il va à la barrière du quai (QuaiLivraison ; elle s'ouvre d'elle-même),
    //    se tourne vers chaque bête qui passe ; le compte bon et la dernière rentrée, il referme, puis vient payer.
    //  - Le compte y est : il vient au joueur (descendu du véhicule) et l'interpelle : son dialogue habituel, marché conclu, il paye sur place.
    //    Une seule fois : le joueur ferme sans conclure, il ne le harcèle pas.
    //  - C'est payé, ou plus rien n'arrive depuis un moment : il retourne à son comptoir.
    // Posé tout seul par NegociationCommercant.
    public class ReceptionCommercant : MonoBehaviour
    {
        const float PorteeArrivee = 32f;      // une bête du joueur à cette distance de l'enclos (m) : il sort
        const float DistanceAborder = 4f, PorteeJoueur = 45f;
        const float PorteeVehicule = 60f;     // … dans une remorque : plus tôt, il doit être à la barrière avant elle (m)
        const float AttenteDepart = 12f;      // plus rien n'arrive : il rentre après ce temps (s)

        NegociationCommercant commercant;
        Vector3 poste, facePoste;
        bool dehors, interpelle;
        float prochainRegard, prochainPas, dernierSigne = -100f, finConversation = -100f;
        readonly List<Vector3> chemin = new List<Vector3>();

        // Il emmène les bêtes vendues (ArriereBoutique) : rien d'autre ne le déplace ; c'est la vitrine qui le ramène à son comptoir.
        bool enConvoi;
        public bool EnConvoi
        {
            get => enConvoi;
            set { enConvoi = value; dehors = recoitAuQuai = interpelle = false; }
        }

        public bool Occupe => enConvoi || dehors || (commercant && commercant.ALivrer != null && Arrivage());

        void Start()
        {
            commercant = GetComponent<NegociationCommercant>();
            poste = transform.position;
            var corps = CorpsPnj.De(transform);
            facePoste = corps ? corps.Avant : transform.forward;
        }

        void Update()
        {
            if (enConvoi || Time.time < prochainRegard) return;
            prochainRegard = Time.time + 0.25f;
            if (DialoguePnj.Parle(transform)) { finConversation = Time.time; return; }
            var remise = GetComponent<RemiseArgent>();
            if (remise && remise.EnCours) { finConversation = Time.time; return; }

            if (commercant.ALivrer == null)
            {
                interpelle = false;
                recoitAuQuai = false;
                if (dehors && (DistanceDuJoueur > 4f || Time.time - finConversation > 8f)) Rentrer();
                return;
            }
            if (commercant.CompteBon)
            {
                if (recoitAuQuai)
                {
                    // la dernière est rentrée : il referme, puis il vient
                    if (BetesEnRoute) { Accueillir(); return; }
                    recoitAuQuai = false;
                    Quai.Refermer();
                    finFermeture = Time.time + 1f;
                    NegociationCommercant.Noter($"{commercant.Nom} referme la barrière");
                }
                if (Time.time < finFermeture) return;
                if (!interpelle) VenirAuJoueur();
                return;
            }
            interpelle = false;
            if (Arrivage()) dernierSigne = Time.time;
            if (Time.time - dernierSigne < 1f) Accueillir();
            else if (dehors && Time.time - dernierSigne > AttenteDepart) Rentrer();
        }

        float DistanceDuJoueur => Joueur.Actuel ? Vector3.ProjectOnPlane(Joueur.Actuel.transform.position - transform.position, Vector3.up).magnitude : float.MaxValue;

        bool parLeQuai;         // ce qui arrive est dans une remorque (sinon : à pied, par le devant)
        bool recoitAuQuai;      // il est au quai (ou il y va) : c'est lui qui refermera
        float finFermeture;
        Vector3 placeVisee;
        QuaiLivraison quai;
        QuaiLivraison Quai => quai ? quai : quai = commercant && commercant.Enclos ? commercant.Enclos.GetComponentInChildren<QuaiLivraison>() : null;

        // Des bêtes descendent encore, ou marchent vers l'enclos.
        bool BetesEnRoute
        {
            get
            {
                if (Quai && Quai.Remorque && Quai.Remorque.EnDescente) return true;
                foreach (var b in Bovin.Toutes) if (b && b.VaDansEnclos == commercant.Enclos) return true;
                return false;
            }
        }

        bool Arrivage()
        {
            var enclos = commercant.Enclos;
            if (!enclos) return false;
            bool vehicule = false, pied = false, dedans = false;
            foreach (var b in Bovin.Toutes)
            {
                if (!b || !b.AuJoueur || b.Sauvage) continue;
                if (enclos.Contient(b.transform.position)) { dedans = true; continue; }
                if (!b.AvecLeJoueur) continue;
                float d = (b.transform.position - enclos.transform.position).sqrMagnitude;
                if (b.Transportee || b.DansLeCheminDuVan) vehicule |= d < PorteeVehicule * PorteeVehicule;
                else if (b.VaDansEnclos == enclos) dedans = true;
                else pied |= d < PorteeArrivee * PorteeArrivee;
            }
            if (vehicule) parLeQuai = true;
            else if (pied) parLeQuai = false;
            return vehicule || pied || dedans;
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

        // À sa place pour recevoir : devant l'enclos, ou à la barrière du quai.
        void Accueillir()
        {
            var enclos = commercant.Enclos;
            var corps = CorpsPnj.De(transform);
            if (!enclos || !corps) return;
            bool auQuai = parLeQuai && Quai;
            Vector3 place = auQuai ? Quai.PlaceAccueil : enclos.PlaceDevant;
            bool la = Vector3.ProjectOnPlane(place - transform.position, Vector3.up).sqrMagnitude < 1.2f * 1.2f;
            bool nouvelle = !dehors || (place - placeVisee).sqrMagnitude > 0.25f;
            if (!la && (nouvelle || corps.CheminFini))
            {
                corps.Courir(auQuai && Quai.Remorque);   // (elle est déjà garée : il se dépêche)
                if (Aller(place, auQuai ? Quai.transform.forward : enclos.transform.position - place, nouvelle ? (auQuai ? "va à la barrière du quai" : "vient attendre la livraison devant l'enclos") : null))
                {
                    dehors = true;
                    placeVisee = place;
                }
            }
            if (la) corps.Courir(false);
            recoitAuQuai = auQuai;
            if (auQuai && la && corps.Arrive) RegarderPasser(corps);
        }

        // Il se tourne vers la bête qui passe le plus près de la barrière, sinon vers la remorque.
        void RegarderPasser(CorpsPnj corps)
        {
            Vector3? quoi = null;
            float pres = float.MaxValue;
            foreach (var b in Bovin.Toutes)
            {
                if (!b || !(b.VaDansEnclos == commercant.Enclos || (b.DansLeCheminDuVan && Quai.Remorque && b.transform.IsChildOf(Quai.Remorque.transform)))) continue;
                float d = (b.transform.position - Quai.transform.position).sqrMagnitude;
                if (d < pres) { pres = d; quoi = b.transform.position; }
            }
            if (!quoi.HasValue && Quai.EnApproche) quoi = Quai.EnApproche.PointArriere;
            if (!quoi.HasValue) return;
            Vector3 vers = Vector3.ProjectOnPlane(quoi.Value - transform.position, Vector3.up);
            if (vers.sqrMagnitude > 0.25f && Vector3.Angle(corps.Avant, vers) > 25f) corps.FaireFace(vers);
        }

        void Rentrer()
        {
            recoitAuQuai = false;
            if (CorpsPnj.De(transform) is CorpsPnj corps && corps) corps.Courir(false);
            if (Aller(poste, facePoste, "retourne à son comptoir")) dehors = false;
        }

        void VenirAuJoueur()
        {
            var mains = Joueur.Actuel ? Joueur.Actuel.GetComponentInChildren<Mains>() : null;
            if (!mains || mains.Vehicule) return;   // (il attend qu'il descende)
            Vector3 vers = Vector3.ProjectOnPlane(Joueur.Actuel.transform.position - transform.position, Vector3.up);
            float d = vers.magnitude;
            if (d > PorteeJoueur) return;
            if (CorpsPnj.De(transform) is CorpsPnj corps && corps) corps.Courir(false);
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
