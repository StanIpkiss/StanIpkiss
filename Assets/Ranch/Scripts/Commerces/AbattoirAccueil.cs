using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Ranch
{
    // L'ACCUEIL DU GRAND ABATTOIR (2026-12-22, Benjamin : « on choisit à qui on les livre » ; « celles qui vont pas, elles ne rentrent pas dans l'enclos et la
    // personne, elle le dit » ; « s'il y a un seul commerçant qui attend, il part tout seul ») :
    //  - L'EMPLOYÉ SAIT, LE JOUEUR N'A RIEN À DIRE (2026-12-23 : la question « C'est pour qui ? », essayée, REFUSÉE : « il me valide tout, ça a aucun sens ») : il
    //    répartit les bêtes entre ceux qui attendent, le plus pressé d'abord (Repartir) ; chacune est à UN commerçant (Bovin.Pour) ;
    //  - il les compte sur sa planchette (PlanchettePnj), depuis la barrière, jamais sur la remorque ; tout en bas, il vient dire LE BILAN (« AbattoirBilan ») ;
    //  - celles que personne ne prendrait ne rentrent pas ; il dit pourquoi, juste après (« AbattoirRefuse »). Les deux : Ranch > Dialogues, Systèmes.
    public partial class AbattoirCentral
    {
        public const string NoeudRefus = "AbattoirRefuse", NoeudBilan = "AbattoirBilan";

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

        // De ces bêtes, chacune à celui qui la prend, le plus pressé d'abord ; rend celles que personne ne prendrait. D'abord celles qui n'ont qu'un preneur (une
        // légère ne perd pas sa place pour une lourde que l'autre prendrait aussi).
        public HashSet<Bovin> Repartir(List<Bovin> betes)
        {
            if (Direct) return RefuserLesLegeres(betes);
            var refusees = new HashSet<Bovin>();
            foreach (var b in betes) b.Pour = null;
            foreach (var b in betes.OrderBy(b => QuiLaPrend(b).Count).ToList())
            {
                var preneurs = QuiLaPrend(b);
                if (preneurs.Count > 0) { Donner(b, preneurs[0]); continue; }
                var pourquoi = NegociationCommercant.Refus.Personne;
                var attendent = QuiAttendent();
                if (attendent.Count > 0) pourquoi = attendent[0].Juge(b);
                else foreach (var k in clients) if (k.commercant && (k.commercant.ALivrer != null || k.commercant.ARecevoir)) pourquoi = NegociationCommercant.Refus.EnTrop;   // (le compte y est)
                refusees.Add(b);
                if (aDire == NegociationCommercant.Refus.Aucun) aRefuser.Clear();
                aRefuser[b] = pourquoi;
                if (aDire == NegociationCommercant.Refus.Aucun) aDire = pourquoi;   // (plusieurs refusées : une seule phrase)
                Dire($"{b.Nom}, {b.Poids:0} kg : refusée, {pourquoi}");
            }
            return refusees;
        }

        void Donner(Bovin b, NegociationCommercant pour)
        {
            b.Pour = pour;
            Dire($"{b.Nom}, {b.Poids:0} kg : pour {pour.Nom}");
        }

        // Celles qu'il a comptées à l'entrée depuis son dernier bilan, par commerçant.
        readonly HashSet<Bovin> comptees = new HashSet<Bovin>();
        readonly Dictionary<NegociationCommercant, int> aAnnoncer = new Dictionary<NegociationCommercant, int>();
        float derniereComptee;
        const float AvantLaBarriere = 0.8f;   // (m : le temps que sa main arrive sur la feuille)

        // Quatre fois par seconde : une bête repartie, ou d'une vente finie, n'est plus à personne ; une bête lâchée dans l'enclos sans être répartie va à celui
        // qui la prend ; chaque bête qui entre est comptée.
        void TenirLesLots()
        {
            comptees.RemoveWhere(b => !b);
            foreach (var b in Bovin.Toutes)
            {
                if (!b || !b.AuJoueur || b.Sauvage) continue;
                bool dedans = !b.AvecLeJoueur && enclos.Contient(b.transform.position);
                bool arrive = dedans || b.VaDansEnclos == enclos || b.DansLeCheminDuVan || (b.Transportee && Remorque.Toutes.Exists(r => r && r.EnDescente && System.Array.IndexOf(r.Betes, b) >= 0));
                if (b.Pour && ClientDe(b.Pour) != null && (!arrive || !b.Pour.ARecevoir)) b.Pour = null;
                if (!arrive) comptees.Remove(b);
                // (comptée quand elle PASSE la barrière, pas une fois à sa place : 2026-12-23, Benjamin : « il les note quand elles sont au milieu de l'enclos »)
                if (!dedans && !(b.VaDansEnclos == enclos && enclos.Distance(b.transform.position) < AvantLaBarriere)) continue;
                if (Direct) { if (!CompterDirect(b)) continue; }
                else
                {
                    if (!b.Pour)
                    {
                        var preneurs = QuiLaPrend(b);
                        if (preneurs.Count == 0) continue;
                        Donner(b, preneurs[0]);
                    }
                    if (!comptees.Add(b)) continue;
                    aAnnoncer.TryGetValue(b.Pour, out int n);
                    aAnnoncer[b.Pour] = n + 1;
                }
                derniereComptee = Time.time;
                if (planchette) planchette.Compter();
            }
        }

        // ───── L'employé le dit ─────

        // Ce que lit son dialogue : legere, sexe, trop, personne.
        public static string DernierRefus { get; private set; } = "personne";
        NegociationCommercant.Refus aDire;

        // Celles qu'il a refusées et pourquoi, pas encore dites.
        readonly Dictionary<Bovin, NegociationCommercant.Refus> aRefuser = new Dictionary<Bovin, NegociationCommercant.Refus>();

        // (2026-12-23, Benjamin : « on comprend pas trop ce qu'il veut dire ; il faudrait dire à la fin : fais attention, t'avais des bêtes qui n'étaient pas
        // comprises dans la commande ») : combien, et pourquoi si c'est pareil pour toutes. Déjà traduite ; pas de « : » (Yarn).
        string Avertissement()
        {
            if (Direct) return AvertissementDirect();
            int n = Mathf.Max(1, aRefuser.Count);
            bool pareil = aRefuser.Values.Distinct().Count() < 2;
            string s = n > 1 ? string.Format(Langue.T("Fais attention, tu avais {0} bêtes qui n'étaient pas dans la commande."), n)
                : Langue.T("Fais attention, tu avais une bête qui n'était pas dans la commande.");
            string suite = pareil && aDire == NegociationCommercant.Refus.Legere ? (n > 1 ? "Elles sont trop légères, tu les gardes." : "Elle est trop légère, tu la gardes.")
                : pareil && aDire == NegociationCommercant.Refus.EnTrop ? (n > 1 ? "J'ai déjà mon compte, tu les gardes." : "J'ai déjà mon compte, tu la gardes.")
                : n > 1 ? "Tu les gardes." : "Tu la gardes.";
            return $"{s} {Langue.T(suite)}";
        }

        PlanchettePnj planchette;
        // Sa phrase (« J'ai 2 bêtes pour Sam Miller et 2 bêtes pour le gérant du supermarché. Va te faire payer. »), déjà traduite. Pas de « : » (Yarn y voit un nom).
        public static string DernierBilan { get; private set; } = "";
        float prochainEssai;

        string Bilan()
        {
            var parts = new List<string>();
            bool paye = false;
            foreach (var (c, n) in aAnnoncer.Select(p => (p.Key, p.Value)))
            {
                if (!c) continue;
                parts.Add($"{n} {Langue.T(n > 1 ? "bêtes" : "bête")} {Langue.T("pour")} {Langue.T(c.Appele)}");
                paye |= c.ALivrer != null && !c.AttendDesBetes;
            }
            string liste = parts.Count < 2 ? string.Concat(parts) : $"{string.Join(", ", parts.Take(parts.Count - 1))} {Langue.T("et")} {parts[parts.Count - 1]}";
            string s = string.Format(Langue.T("J'ai {0}."), liste);
            foreach (var c in QuiAttendent()) s += " " + string.Format(Langue.T("Il en manque {0} pour {1}."), c.Manquent, Langue.T(c.Appele));
            return paye ? $"{s} {Langue.T("Va te faire payer.")}" : s;
        }

        // La dernière a passé la barrière (et la remorque a fini : une refusée remonte).
        bool ToutesEntrees
        {
            get
            {
                if (quai && quai.Remorque && quai.Remorque.EnDescente) return false;
                foreach (var b in Bovin.Toutes) if (b && b.AuJoueur && b.VaDansEnclos == enclos && !comptees.Contains(b)) return false;
                return true;
            }
        }

        // IL COMPTE : on ne peut pas lui parler (2026-12-23, Benjamin : « qu'on puisse pas interagir avec l'employé au moment où il compte les bêtes »), de la
        // première bête qui descend jusqu'à son bilan, que lui seul commence.
        DialoguePnj sonDialogue;
        bool vaParler;   // (il est devant le joueur, il va lui parler)
        bool Compte => aAnnoncer.Count > 0 || aPayer.Count > 0 || aDire != NegociationCommercant.Refus.Aucun || !ToutesEntrees;

        // Il vient dire son compte, et ce qu'il a refusé. Vrai : il y va. Le joueur au volant, à cheval : il attend (et fait entrer les bêtes en attendant) ;
        // sur la rampe, près du bouton : il lui parle d'à côté ; parti : il laisse tomber, les missions sont cochées.
        bool FaireLeBilan()
        {
            if (aAnnoncer.Count == 0 && aPayer.Count == 0 && aDire == NegociationCommercant.Refus.Aucun) return false;
            if (!ToutesEntrees || !Joueur.Actuel) return false;
            // (le joueur est au volant, dans un menu : il l'attend un peu avant d'aller faire entrer les bêtes, sinon son bilan vient 45 s trop tard)
            bool patiente = Time.time < derniereComptee + 8f;
            if (Time.time < derniereComptee + 0.6f || Time.time < prochainEssai) return patiente;
            Vector3 lui = Joueur.Actuel.transform.position;
            if ((lui - receptionniste.position).sqrMagnitude > 40f * 40f)
            {
                aAnnoncer.Clear();   // (pas aPayer : il les payera à son retour)
                aDire = NegociationCommercant.Refus.Aucun;
                return false;
            }
            var mains = Joueur.Actuel.GetComponentInChildren<Mains>();
            if (!mains || mains.Vehicule || mains.Monture || mains.MenuOuvert || DialoguePnj.Parle(receptionniste))
            {
                if (!patiente) return false;
                if (Time.time > derniereComptee + 7.7f) Dire($"le bilan attend : {(!mains ? "pas de joueur" : mains.Vehicule ? "au volant" : mains.Monture ? "à cheval" : mains.MenuOuvert ? "un menu est ouvert" : "il parle déjà")}");
                return true;
            }
            StartCoroutine(DireLeBilan());
            return true;
        }

        static Remorque RemorqueSous(Vector3 p) => Remorque.Toutes.Find(r => r && r.EstUnVan && r.SousLesPieds(p));

        IEnumerator DireLeBilan()
        {
            recoit = true;
            bool dit = true;
            if (aPayer.Count > 0)
            {
                yield return PayerDirect();
                dit = aParle;
            }
            if (aAnnoncer.Count > 0)
            {
                DernierBilan = Bilan();
                var dites = aAnnoncer.ToList();
                Dire($"bilan : {DernierBilan}");
                yield return AllerParler(NoeudBilan);
                dit = aParle;
                // (seulement celles de sa phrase : une bête entrée pendant qu'il parlait sera annoncée après)
                if (dit)
                    foreach (var d in dites)
                        if (aAnnoncer.TryGetValue(d.Key, out int n))
                        {
                            if (n > d.Value) aAnnoncer[d.Key] = n - d.Value;
                            else aAnnoncer.Remove(d.Key);
                        }
            }
            if (dit && aDire != NegociationCommercant.Refus.Aucun)
            {
                DernierRefus = aDire switch
                {
                    NegociationCommercant.Refus.Legere => "legere",
                    NegociationCommercant.Refus.PasDemandee => "sexe",
                    NegociationCommercant.Refus.EnTrop => "trop",
                    _ => "personne",
                };
                Dire($"il dit ce qu'il refuse ({DernierRefus})");
                // (personne n'a rien commandé : son dialogue « L'abattoir refuse des bêtes » ; sinon, l'avertissement, dit par le dialogue du bilan)
                bool commande = aDire != NegociationCommercant.Refus.Personne;
                var dites = aRefuser.Keys.ToList();
                if (commande) DernierBilan = Avertissement();
                if (commande) Dire($"avertissement : {DernierBilan}");
                yield return AllerParler(commande ? NoeudBilan : NoeudRefus);
                dit = aParle;
                // (pareil : une bête refusée pendant qu'il parlait aura son explication)
                if (dit)
                {
                    foreach (var b in dites) aRefuser.Remove(b);
                    aDire = aRefuser.Count > 0 ? aRefuser.Values.First() : NegociationCommercant.Refus.Aucun;
                }
            }
            if (!dit) prochainEssai = Time.time + 3f;
            // (des bêtes à faire entrer : il enchaîne, sans repasser par son poste)
            if (aRentrer.Count == 0 && payees.Count == 0) yield return MainPnj.Aller(receptionniste, faceReception, posteReception);
            recoit = false;
        }

        // Il marche jusqu'au joueur et lui parle, jusqu'au bout de la conversation.
        bool aParle;   // (la conversation a eu lieu)
        IEnumerator AllerParler(string noeud)
        {
            aParle = false;
            var dialogue = Agacement.DialogueDe(receptionniste);
            var mains = Joueur.Actuel ? Joueur.Actuel.GetComponentInChildren<Mains>() : null;
            if (dialogue && mains)
            {
                var corps = CorpsPnj.De(receptionniste);
                float limite = Time.time + 15f, ordre = 0f;
                // (le joueur est sur la rampe : il va à côté d'elle, du côté du bouton)
                Vector3? ACote() { var r = RemorqueSous(Joueur.Actuel.transform.position); return r ? r.ACote(Joueur.Actuel.transform.position) : (Vector3?)null; }
                bool Arrive() => RemorqueSous(receptionniste.position + corps.Avant * 0.5f) || (ACote() is Vector3 la && Vector3.ProjectOnPlane(la - receptionniste.position, Vector3.up).magnitude < 0.5f);
                float Loin() => Vector3.ProjectOnPlane(Joueur.Actuel.transform.position - receptionniste.position, Vector3.up).magnitude;
                // (jamais sur la remorque ni sur sa rampe : il s'arrête avant, et parle de là)
                while (Time.time < limite && Loin() > 2.4f && Loin() < 40f && !Arrive())
                {
                    if (Time.time >= ordre)
                    {
                        ordre = Time.time + 0.8f;
                        Vector3 lui = Joueur.Actuel.transform.position, vers = Vector3.ProjectOnPlane(receptionniste.position - lui, Vector3.up).normalized, but = ACote() ?? lui + vers * 1.6f;
                        but.y = receptionniste.position.y;
                        corps.Courir(Loin() > 8f);
                        if (Chemin.Trouver(receptionniste.position, but, 0.35f, new[] { receptionniste }, cheminRefus)) corps.SuivreChemin(cheminRefus, -vers);
                    }
                    yield return null;
                }
                corps.Courir(false);
                corps.Arreter();
                corps.FaireFace(Vector3.ProjectOnPlane(Joueur.Actuel.transform.position - receptionniste.position, Vector3.up));
                vaParler = true;
                dialogue.Occupe = false;
                // (une autre conversation, un menu : il attend un peu)
                for (limite = Time.time + 6f; Time.time < limite && (!dialogue.PeutParler || mains.MenuOuvert);) yield return null;
                if (Loin() < 15f && dialogue.PeutParler && !mains.MenuOuvert && !mains.Vehicule && !mains.Monture)
                {
                    string avant = dialogue.NoeudImpose;
                    dialogue.NoeudImpose = noeud;
                    dialogue.Interagir(mains);
                    aParle = true;
                    yield return null;
                    while (DialoguePnj.Parle(receptionniste)) yield return null;
                    dialogue.NoeudImpose = avant;
                }
                else Dire("l'employé n'a pas pu le dire au joueur");
                vaParler = false;
            }
        }
        static readonly List<Vector3> cheminRefus = new List<Vector3>();
    }
}
