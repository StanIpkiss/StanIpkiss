using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // L'ACCUEIL DU GRAND ABATTOIR (2026-12-22, Benjamin : « on choisit à qui on les livre » ; « celles qui vont pas, elles ne rentrent pas dans l'enclos et la
    // personne, elle le dit » ; « s'il y a un seul commerçant qui attend, il part tout seul ») :
    //  - une bête n'entre que si un commerçant la prend ; elle est alors à lui (Bovin.Pour). Deux commerçants attendent : le joueur choisit, au bouton de la
    //    remorque (RemorqueDescente) ou sur l'enclos s'il les amène à pied (EnclosVente) ;
    //  - les autres ne rentrent pas, et l'employé de la barrière vient dire pourquoi (dialogue « AbattoirRefuse », Ranch > Dialogues, Systèmes).
    public partial class AbattoirCentral
    {
        public const string NoeudRefus = "AbattoirRefuse";

        // Le grand abattoir à qui est cet enclos (null : l'enclos d'un commerçant, rien ne change).
        public static AbattoirCentral De(EnclosVente e)
        {
            if (e) foreach (var a in tous) if (a && a.enclos == e) return a;
            return null;
        }

        // Ceux à qui il manque encore des bêtes, le plus pressé d'abord.
        public List<NegociationCommercant> QuiAttendent()
        {
            var liste = new List<NegociationCommercant>();
            foreach (var k in clients) if (k.commercant && k.commercant.AttendDesBetes) liste.Add(k.commercant);
            liste.Sort((a, b) => a.Presse.CompareTo(b.Presse));
            return liste;
        }

        // Ceux qui attendent et prendraient cette bête.
        public List<NegociationCommercant> QuiLaPrend(Bovin b)
        {
            var liste = QuiAttendent();
            liste.RemoveAll(c => c.Juge(b) != NegociationCommercant.Refus.Aucun);
            return liste;
        }

        // Cette bête est pour lui (null : pour celui qui la prend). Pas « Aucun » : elle n'entre pas, et voilà pourquoi.
        public NegociationCommercant.Refus Attribuer(Bovin b, NegociationCommercant pour = null)
        {
            b.Pour = null;
            var refus = pour ? pour.Juge(b) : NegociationCommercant.Refus.Personne;
            if (!pour)
            {
                var preneurs = QuiLaPrend(b);
                if (preneurs.Count > 0) { pour = preneurs[0]; refus = NegociationCommercant.Refus.Aucun; }
                else
                {
                    var attendent = QuiAttendent();
                    if (attendent.Count > 0) refus = attendent[0].Juge(b);
                    else foreach (var k in clients) if (k.commercant && k.commercant.ARecevoir) refus = NegociationCommercant.Refus.EnTrop;   // (tout est déjà dans l'enclos)
                }
            }
            if (refus == NegociationCommercant.Refus.Aucun) b.Pour = pour;
            Dire($"{b.Nom}, {b.Poids:0} kg : {(b.Pour ? "pour " + b.Pour.Nom : "refusée, " + refus)}");
            return refus;
        }

        // Quatre fois par seconde : une bête repartie, ou d'une vente finie, n'est plus à personne ; une bête lâchée dans l'enclos sans passer par un choix
        // (au lasso, une partie d'avant) va à celui qui la prend.
        void TenirLesLots()
        {
            foreach (var b in Bovin.Toutes)
            {
                if (!b || !b.AuJoueur || b.Sauvage) continue;
                bool dedans = !b.AvecLeJoueur && enclos.Contient(b.transform.position);
                if (b.Pour && ClientDe(b.Pour) != null)
                {
                    bool arrive = dedans || b.VaDansEnclos == enclos || b.DansLeCheminDuVan || (b.Transportee && Remorque.Toutes.Exists(r => r && r.EnDescente && System.Array.IndexOf(r.Betes, b) >= 0));
                    if (!arrive || !b.Pour.ARecevoir) b.Pour = null;
                }
                if (dedans && !b.Pour)
                {
                    var preneurs = QuiLaPrend(b);
                    if (preneurs.Count > 0) b.Pour = preneurs[0];
                }
            }
        }

        // ───── L'employé le dit ─────

        // Ce que lit son dialogue : legere, sexe, trop, personne.
        public static string DernierRefus { get; private set; } = "personne";
        NegociationCommercant.Refus aDire;

        // (plusieurs bêtes refusées d'un coup : une seule phrase, la première raison ; celle qu'un autre commerçant attend n'est pas refusée : elle est pour lui)
        public void Refuser(Bovin b, NegociationCommercant.Refus pourquoi)
        {
            if (QuiLaPrend(b).Count == 0 && aDire == NegociationCommercant.Refus.Aucun) aDire = pourquoi;
        }

        // Il va voir le joueur et le lui dit. Le joueur au volant, à cheval ou parti : il ne court pas après lui.
        IEnumerator DireLeRefus()
        {
            recoit = true;
            DernierRefus = aDire switch
            {
                NegociationCommercant.Refus.Legere => "legere",
                NegociationCommercant.Refus.PasDemandee => "sexe",
                NegociationCommercant.Refus.EnTrop => "trop",
                _ => "personne",
            };
            aDire = NegociationCommercant.Refus.Aucun;
            var dialogue = Agacement.DialogueDe(receptionniste);
            var mains = Joueur.Actuel ? Joueur.Actuel.GetComponentInChildren<Mains>() : null;
            if (dialogue && mains)
            {
                Dire($"l'employé va dire au joueur qu'il refuse ({DernierRefus})");
                var corps = CorpsPnj.De(receptionniste);
                float limite = Time.time + 15f, ordre = 0f;
                float Loin() => Vector3.ProjectOnPlane(Joueur.Actuel.transform.position - receptionniste.position, Vector3.up).magnitude;
                while (Time.time < limite && Loin() > 2.4f && Loin() < 40f)
                {
                    if (Time.time >= ordre)
                    {
                        ordre = Time.time + 0.8f;
                        Vector3 lui = Joueur.Actuel.transform.position, vers = Vector3.ProjectOnPlane(receptionniste.position - lui, Vector3.up).normalized, but = lui + vers * 1.6f;
                        but.y = receptionniste.position.y;
                        corps.Courir(Loin() > 8f);
                        if (Chemin.Trouver(receptionniste.position, but, 0.35f, new[] { receptionniste }, cheminRefus)) corps.SuivreChemin(cheminRefus, -vers);
                    }
                    yield return null;
                }
                corps.Courir(false);
                corps.Arreter();
                corps.FaireFace(Vector3.ProjectOnPlane(Joueur.Actuel.transform.position - receptionniste.position, Vector3.up));
                // (une autre conversation, un menu : il attend un peu)
                for (limite = Time.time + 6f; Time.time < limite && (!dialogue.PeutParler || mains.MenuOuvert);) yield return null;
                if (Loin() < 15f && dialogue.PeutParler && !mains.MenuOuvert && !mains.Vehicule && !mains.Monture)
                {
                    string avant = dialogue.NoeudImpose;
                    dialogue.NoeudImpose = NoeudRefus;
                    dialogue.Interagir(mains);
                    yield return null;
                    while (DialoguePnj.Parle(receptionniste)) yield return null;
                    dialogue.NoeudImpose = avant;
                }
                else Dire("l'employé n'a pas pu le dire au joueur");
            }
            // (son compte y est : il enchaîne sur la barrière, sans repasser par son poste)
            if (!QuelquUnEstComplet) yield return MainPnj.Aller(receptionniste, faceReception, posteReception);
            recoit = false;
        }
        static readonly List<Vector3> cheminRefus = new List<Vector3>();

        bool QuelquUnEstComplet
        {
            get
            {
                foreach (var k in clients) if (k.commercant && k.commercant.PourLAbattoir) return true;
                return false;
            }
        }
    }
}
