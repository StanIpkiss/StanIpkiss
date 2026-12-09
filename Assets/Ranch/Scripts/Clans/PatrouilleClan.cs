using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // UNE PATROUILLE DES HILL EN VILLE (2026-12-03, Benjamin : « un véhicule avec quatre personnes, qui restent environ 20 secondes autour
    // d'un commerce, et après ils s'en vont » ; « nez à nez avec un clan en portant ses œufs : le dialogue comme d'habitude, donner ses
    // œufs ou se battre » ; puis, même jour : « trois jours que je joue et je n'ai vu aucun clan ; tous les jours, une voiture des Hill
    // doit être dans la ville et tourner » ; Docs/BoucleClans.md). Lancée par PatrouillesClans. Tout se passe en vrai :
    //  0. TOUTE LA JOURNÉE (`heuresHillEnVille`), leur voiture TOURNE EN VILLE : d'un commerce à l'autre ; elle passe devant, ou s'y
    //     arrête (`chanceArretCommerce`, et toujours devant celui qui rachète les œufs) ; le soir, elle quitte la ville ;
    //  1. leur voiture vient par la route (de loin, hors de vue) et se gare devant le commerce (une vraie place, sinon le bord de la rue) ;
    //  2. les quatre descendent et se postent entre la voiture et le commerce, `secondesPatrouille` (20 s ; le temps d'une conversation ou
    //     d'une bagarre ne compte pas) ; le joueur passe sans œufs : ils le regardent ;
    //  3. le joueur à pied avec des œufs, à moins de `distancePatrouilleVoitOeufs` de l'un d'eux : le CHEF vient lui parler (dialogue
    //     « PatrouilleOeufs ») : donner ses œufs (ils les prennent et s'en vont) ou se battre (les quatre, aux poings, jusqu'au K.O.) ;
    //     le joueur s'éloigne sans répondre : le chef retourne à sa place (il revient s'il repasse avec ses œufs) ;
    //  4. la bagarre : le joueur K.O., ils lui prennent tous ses œufs et s'en vont ; les quatre au sol, il garde ses œufs et leur voiture
    //     reste là jusqu'au lendemain ;
    //  ★ (2026-12-03, Benjamin : « le joueur doit les éviter pour vendre ses œufs ») EN ROULANT, ils repèrent le joueur à pied avec des
    //    œufs (`distanceVoitureVoitOeufs`, 14 m) : la voiture s'arrête là, ils descendent et le chef vient lui parler ;
    //  ★ (même jour, « c'est lui qui choisit ») le joueur donne UN, DEUX ou TROIS paniers (les plus remplis), pas tous ses œufs ; payé (ou
    //    après une bagarre), plus aucune voiture des Hill ne l'arrête pendant `secondesTranquilleApresPatrouille` ;
    //  ★ bloqués sur la route (1er essai : 48 s derrière le mât d'un réverbère), ils contournent ; sinon ils vont ailleurs ;
    //  ★ (même jour, Benjamin : « des gens du clan qui marchent dans la ville, des gens en voiture ; s'ils sont à côté et voient que j'ai
    //    un panier, ils m'interpellent et me rackettent ») À PIED (LancerAPied, sans voiture) : un petit groupe marche d'un commerce à
    //    l'autre par les trottoirs (le chef devant, les autres derrière), s'arrête devant certains ; le joueur avec des œufs à moins de
    //    `distancePatrouilleVoitOeufs` de l'un d'eux : ils s'arrêtent et le chef vient le racketter (même dialogue) ; le soir, ils
    //    s'éloignent et disparaissent quand le joueur ne les voit plus ;
    //  5. ils remontent et reprennent leur tournée (ceux au sol restent là) ; le soir, ils s'en vont par la route ; la voiture disparaît dès
    //     que le joueur ne la voit plus.
    public class PatrouilleClan : MonoBehaviour
    {
        public enum Etape { Arrive, Tourne, Devant, Parle, Bagarre, Repart, Partie, Repoussee, Poursuite }

        // (le 1er dialogue, « PatrouilleOeufs » : tous les œufs ; puis « PatrouillePaniers » : 1, 2 ou 3 paniers ; gardés tels quels) ;
        // « RacketHill » : 1, 2 ou 3 paniers, REFUSER (la poursuite) ou se battre
        public const string NoeudDialogue = "RacketHill";

        public Etape EtapeEnCours { get; private set; } = Etape.Arrive;
        public string Detail { get; private set; } = "";
        public Clan Clan { get; private set; } = Clan.Hill;
        public Transform Commerce { get; private set; }
        public VehiculeAMoteur Voiture => voiture;
        public IReadOnlyList<HommeDeMain> Hommes => hommes;
        // le premier encore debout (le chef au sol : un autre parle à sa place)
        public HommeDeMain Chef => hommes.Find(h => h && !h.AuSol) ?? (hommes.Count > 0 ? hommes[0] : null);
        public int OeufsPris { get; private set; }
        public int PaniersPris { get; private set; }
        // Ce qui les bloque sur la route en ce moment (null : rien).
        public string Bloquee { get; private set; }
        // (PatrouillesClans : sa repousse est comptée)
        public bool CompteeRepoussee { get; set; }
        // Le temps passé devant le commerce (hors conversation et bagarre) et ce qu'il leur reste.
        public float TempsDevant { get; private set; }
        public event Action<string> Evenement;

        VehiculeAMoteur voiture;
        readonly List<HommeDeMain> hommes = new List<HommeDeMain>();
        readonly List<Transform> sieges = new List<Transform>();
        Transform mainGauche, mainDroite;
        ReseauRoutier.Place place;
        List<Transform> commerces = new List<Transform>();
        Transform commerceOeufs, dernier;
        Vector3[] postes = new Vector3[0];
        bool donne, provoque, bagarre, joueurAuSol, vehiculeParti;
        float prochainAbord, dernierCombat;
        Temps temps;
        int jourFini = -1;

        static ReglagesRanch Reglages => ReglagesRanch.Charges;

        // ───── Ce que disent les dialogues (DialoguesPatrouille) ─────

        static readonly List<PatrouilleClan> toutes = new List<PatrouilleClan>();
        public static IReadOnlyList<PatrouilleClan> Toutes => toutes;
        void OnEnable() => toutes.Add(this);
        void OnDisable() => toutes.Remove(this);

        // EN BAGARRE OU EN POURSUITE, ON NE LEUR PARLE PAS (2026-12-03, Benjamin : « j'ai appuyé sans faire exprès sur un dialogue et la
        // bagarre s'est arrêtée » ; log : [E] sur Rusty Hill en pleine bagarre a lancé son dialogue habituel) : DialoguePnj.PeutParler.
        public bool Hostile => bagarre || refuse || provoque || EtapeEnCours == Etape.Bagarre || EtapeEnCours == Etape.Poursuite;

        public static bool EmpecheDeParler(Transform pnj)
        {
            var h = pnj ? pnj.GetComponentInParent<HommeDeMain>() : null;
            var p = h ? De(h) : null;
            return p && p.Hostile;
        }

        public static PatrouilleClan De(HommeDeMain homme)
        {
            foreach (var p in toutes) if (p && p.hommes.Contains(homme)) return p;
            return null;
        }

        // Le chef peut encore demander les œufs (ni donnés, ni bagarre, pas sur le départ).
        public bool Demande => (EtapeEnCours == Etape.Devant || EtapeEnCours == Etape.Parle) && !donne && !provoque && !bagarre && !refuse;

        // Le joueur donne ses œufs : ils les prennent tous (le panier reste à lui) et s'en vont. (Ancien dialogue « PatrouilleOeufs ».)
        public void Donner()
        {
            if (!Demande) return;
            donne = true;
            int n = PrendreLesOeufs();
            Tranquille();
            Racketté();
            Dire($"le joueur donne ses œufs ({n}) : ils s'en vont");
        }

        // ───── Donner des PANIERS (2026-12-03, Benjamin : « pas qu'il prenne tous ses œufs ; le joueur dit tenez, prenez un panier, 2
        // paniers, 3 paniers ; c'est lui qui choisit ») : ils prennent les n paniers les plus remplis, avec leurs œufs ─────

        // Les paniers du joueur qui ont des œufs.
        public static List<Panier> PaniersDuJoueur()
        {
            var liste = new List<Panier>();
            var mains = MainsDuJoueur;
            if (!mains || !mains.Inventaire) return liste;
            foreach (var objet in mains.Inventaire.Cases)
                if (objet is Panier panier && panier && panier.Oeufs > 0 && !liste.Contains(panier)) liste.Add(panier);
            if (mains.Inventaire.EnMain is Panier enMain && enMain.Oeufs > 0 && !liste.Contains(enMain)) liste.Add(enMain);
            return liste;
        }

        public static bool PeutDonnerPaniers(int n) => PaniersDuJoueur().Count >= n;

        public void DonnerPaniers(int n)
        {
            if (!Demande) return;
            var paniers = PaniersDuJoueur();
            if (paniers.Count < n) return;
            paniers.Sort((a, b) => b.Oeufs.CompareTo(a.Oeufs));
            var mains = MainsDuJoueur;
            int oeufs = 0;
            for (int i = 0; i < n; i++)
            {
                var p = paniers[i];
                oeufs += p.Oeufs;
                mains.Inventaire.Retirer(p);
                Destroy(p.gameObject);
            }
            donne = true;
            OeufsPris += oeufs;
            PaniersPris += n;
            Tranquille();
            Racketté();
            MenuBoucher.JouerSonVente();
            mains.Inventaire.Annoncer(string.Format(Langue.T("− {0} panier(s), {1} œufs : pris par le {2}"), n, oeufs, Langue.T(Clans.Nom(Clan))));
            Dire($"le joueur donne {n} panier(s) ({oeufs} œufs) : ils reprennent leur tournée");
        }

        // Le joueur est tranquille un moment : aucune voiture des Hill ne l'arrête.
        static float tranquilleJusqua;
        public static bool JoueurTranquille => Time.time < tranquilleJusqua || RacketLibreA >= 0f;

        // LA LIMITE DU RACKET (2026-12-03, Benjamin : « il me demande à chaque fois un panier, ça devient pénible » ; puis « pas de case à
        // cocher : dans le jeu ; si le joueur dort, ça réinitialise le racket ») : une fois racketté, plus aucun Hill ne lui demande rien
        // JUSQU'À CE QU'IL DORME (la nuit sautée remet à -1 : PatrouillesClans) ; sauvée (heure absolue du jeu ; -1 : aucune).
        public static float RacketLibreA { get; set; } = -1f;

        // Il a dormi (ou l'essai [F8]) : ils peuvent de nouveau le racketter.
        public static void OublierLimite() { RacketLibreA = -1f; tranquilleJusqua = 0f; }

        static void Racketté()
        {
            RacketLibreA = float.MaxValue;   // (jusqu'à ce qu'il dorme)
        }
        static void Tranquille() => tranquilleJusqua = Time.time + (Reglages ? Reglages.secondesTranquilleApresPatrouille : 180f);

        // ───── LA POURSUITE (2026-12-03, Benjamin : « s'il refuse, le clan le suit ; il essaie de les fuir ; s'il est à X mètres, c'est bon ») :
        // le joueur refuse : à la fin de la conversation, tous ceux debout lui courent après (`vitessePoursuiteHill`). Il leur échappe : le
        // plus proche à plus de `distanceFuite`, ou aucun ne le voit pendant `secondesHorsDeVueFuite`, ou ils abandonnent au bout de
        // `dureeMaxPoursuite` (en voiture : ils courent après lui quand même, la distance le libère vite) ; puis `secondesTranquilleApresFuite` sans racket. Attrapé (`distanceAttrape`) : la
        // bagarre. Journal : la distance de chacun chaque seconde. ─────
        bool refuse;
        public bool EnPoursuite => EtapeEnCours == Etape.Poursuite;

        public void Refuser()
        {
            if (!Demande) return;
            refuse = true;
            Dire("le joueur refuse : ils vont le poursuivre");
        }

        IEnumerator Poursuivre()
        {
            refuse = false;
            var r = Reglages;
            float vitesse = r ? r.vitessePoursuiteHill : 6.8f, fuite = r ? r.distanceFuite : 25f, horsDeVueMax = r ? r.secondesHorsDeVueFuite : 3f;
            float dureeMax = r ? r.dureeMaxPoursuite : 40f, attrape = r ? r.distanceAttrape : 1.6f;
            EtapeEnCours = Etape.Poursuite;
            Dire($"POURSUITE : {hommes.FindAll(h => h && !h.AuSol).Count} hommes courent à {vitesse:0.0} m/s");
            float debut = Time.time, horsDeVue = 0f, prochaineMesure = 0f, prochainOrdre = 0f;
            string fin = null;
            Vector3 avant = Joueur.Actuel ? Joueur.Actuel.transform.position : Vector3.zero;
            while (fin == null)
            {
                yield return new WaitForSeconds(0.2f);
                var joueur = Joueur.Actuel;
                var mains = MainsDuJoueur;
                if (!joueur) { fin = "plus de joueur"; break; }
                var vie = Vie.De(joueur);
                if (vie && vie.EstKO) { fin = "le joueur est au sol"; break; }
                // EN VOITURE (2026-12-03, « je ne me suis jamais fait poursuivre en voiture ») : ceux d'une voiture des Hill y courent et le
                // prennent en chasse ; un groupe à pied court après lui quand même (il les sème à la distance)
                if (mains && mains.Vehicule)
                {
                    float vV = mains.Vehicule is VehiculeAMoteur vm ? Mathf.Abs(vm.Vitesse) : 0f;
                    float dV = DistanceAuPlusProche(mains.Vehicule.transform.position, out _);
                    // presque arrêté, près d'eux : ils vont à sa portière et l'en sortent (2026-12-03)
                    if (vV <= (r ? r.vitesseSortieVoiture : 2.5f) && dV < 15f)
                    {
                        if (SortirDeSaVoiture(false)) { fin = "SORTI DE SA VOITURE : la bagarre"; Bagarre("sorti de sa voiture"); break; }
                        continue;
                    }
                    // il s'en va vraiment : ceux d'une voiture des Hill le prennent en chasse
                    if (voiture && voiture.gameObject.activeInHierarchy && (vV > 3f || dV > 12f))
                    {
                        yield return PoursuiteEnVoiture();
                        fin = finVoiture;
                        break;
                    }
                }
                float d = DistanceAuPlusProche(joueur.transform.position, out var plusProche);
                if (!plusProche) { fin = "plus personne debout"; break; }
                if (d <= attrape) { fin = $"ATTRAPÉ (à {d:0.0} m) : la bagarre"; Bagarre("attrapé pendant la poursuite"); break; }
                if (d > fuite) { fin = $"ÉCHAPPÉ : à {d:0} m du plus proche (plus de {fuite:0} m)"; break; }
                bool vu = QuelquUnLeVoit(joueur.transform.position);
                horsDeVue = vu ? 0f : horsDeVue + 0.2f;
                if (horsDeVue >= horsDeVueMax) { fin = $"ÉCHAPPÉ : perdu de vue {horsDeVue:0.0} s (à {d:0} m)"; break; }
                if (Time.time - debut > dureeMax) { fin = $"ÉCHAPPÉ : ils abandonnent au bout de {dureeMax:0} s (à {d:0} m)"; break; }
                // ils courent vers lui (le chemin refait souvent : il bouge)
                if (Time.time >= prochainOrdre)
                {
                    prochainOrdre = Time.time + 0.4f;
                    foreach (var h in hommes)
                    {
                        if (!h || h.AuSol || h.Assis || h.EnBagarre) continue;
                        h.Corps.AllureCourse = vitesse;
                        float dh = Ecart(h.transform.position, joueur.transform.position);
                        h.Ordonner(joueur.transform.position, courir: true, toutDroit: dh < 6f);
                    }
                }
                if (Time.time >= prochaineMesure)
                {
                    prochaineMesure = Time.time + 1f;
                    float vJoueur = Ecart(joueur.transform.position, avant) / 1f;
                    avant = joueur.transform.position;
                    var lignes = new List<string>();
                    foreach (var h in hommes) if (h && !h.AuSol) lignes.Add($"{h.name.Replace(" (patrouille)", "").Replace("PnjEssai_", "")} {Ecart(h.transform.position, joueur.transform.position):0.0} m ({h.Corps.Vitesse:0.0} m/s)");
                    Dire($"(mesure) poursuite {Time.time - debut:0} s : joueur {vJoueur:0.0} m/s, {(vu ? "vu" : $"hors de vue {horsDeVue:0.0} s")} ; " + string.Join(" ; ", lignes));
                }
            }
            foreach (var h in hommes)
            {
                if (!h) continue;
                h.Corps.AllureCourse = 0f;
                if (!h.EnBagarre && !h.AuSol && !h.Assis) { h.Corps.Courir(false); h.Corps.Arreter(); }
            }
            Dire($"fin de la poursuite : {fin}");
            if (!bagarre)
            {
                EtapeEnCours = Etape.Devant;
                tranquilleJusqua = Time.time + (r ? r.secondesTranquilleApresFuite : 60f);
                donne = true;   // (l'arrêt se termine : ils reprennent leur tournée)
            }
        }

        // ───── LE SORTIR DE SA VOITURE (2026-12-03, Benjamin : « quand je suis dans ma voiture à côté d'eux, ils ne savent plus quoi faire ;
        // s'il y a un PNJ près de ma portière et que je suis à l'arrêt ou que je roule très doucement, il peut me sortir de la voiture ») :
        // le joueur au volant, à moins de `vitesseSortieVoiture` : le plus proche (ou le chef) court à la portière du conducteur ; à moins
        // de 1,6 m, il l'en sort (Vehicule.Descendre). Vrai : il est sorti. ─────
        float prochainOrdrePortiere;
        // (même jour, « ils me sortent de la voiture instantanément, il faut 1 à 2 s ») : il ouvre la portière, puis il lui faut
        // `secondesSortieVoiture` à la portière (la voiture toujours lente) pour le sortir ; s'il repart avant, la portière se referme
        float aLaPortiereDepuis = -1f;
        PieceOuvrante portiereOuverte;

        void LacherLaPortiere()
        {
            if (aLaPortiereDepuis >= 0f && portiereOuverte && portiereOuverte.Ouverte) portiereOuverte.FermerDoucement();
            aLaPortiereDepuis = -1f;
            portiereOuverte = null;
        }

        bool SortirDeSaVoiture(bool leChef)
        {
            var mains = MainsDuJoueur;
            var v = mains ? mains.Vehicule : null;
            if (!v) return false;
            float vitesseVoiture = v is VehiculeAMoteur va ? Mathf.Abs(va.Vitesse) : 0f;
            if (vitesseVoiture > (Reglages ? Reglages.vitesseSortieVoiture : 2.5f)) { LacherLaPortiere(); return false; }
            Vector3 porte = v.transform.position - v.transform.right * 1.9f;
            porte.y = TerrainJeu.SolOuRoute(porte, v.transform.position.y, v.transform);
            HommeDeMain qui = null;
            if (leChef) qui = Chef;
            else
            {
                float meilleur = float.MaxValue;
                foreach (var h in hommes)
                {
                    if (!h || h.AuSol || h.Assis) continue;
                    float e = Ecart(h.transform.position, porte);
                    if (e < meilleur) { meilleur = e; qui = h; }
                }
            }
            if (!qui || qui.AuSol || qui.Assis) { LacherLaPortiere(); return false; }
            float d = Ecart(qui.transform.position, porte);
            if (d > 1.6f)
            {
                if (aLaPortiereDepuis >= 0f) LacherLaPortiere();
                if (Time.time >= prochainOrdrePortiere || qui.Corps.CheminFini)
                {
                    prochainOrdrePortiere = Time.time + 0.5f;
                    qui.Corps.AllureCourse = Reglages ? Reglages.vitessePoursuiteHill : 6.8f;
                    qui.Ordonner(porte, courir: d > 3f, toutDroit: d < 5f);
                }
                return false;
            }
            qui.Corps.Arreter();
            qui.Regarder(v.transform.position);
            // à la portière : il l'ouvre, puis il lui faut un moment pour le sortir
            if (aLaPortiereDepuis < 0f)
            {
                aLaPortiereDepuis = Time.time;
                foreach (var piece in v.GetComponentsInChildren<PieceOuvrante>(true))
                    if (piece.Entree) { portiereOuverte = piece; if (!piece.Ouverte) piece.Ouvrir(); break; }
                Dire($"{qui.name.Replace(" (patrouille)", "").Replace("PnjEssai_", "")} ouvre la portière du joueur");
            }
            float duree = Reglages ? Reglages.secondesSortieVoiture : 1.5f;
            if (Time.time - aLaPortiereDepuis < duree) return false;
            aLaPortiereDepuis = -1f;
            portiereOuverte = null;
            Dire($"{qui.name.Replace(" (patrouille)", "").Replace("PnjEssai_", "")} sort le joueur de sa voiture au bout de {duree:0.0} s (elle roulait à {vitesseVoiture:0.0} m/s)");
            v.Descendre();
            return true;
        }

        // ───── LA CHASSE EN VOITURE ─────
        string finVoiture;

        IEnumerator PoursuiteEnVoiture()
        {
            var r = Reglages;
            finVoiture = null;
            float course = r ? r.vitessePoursuiteHill : 6.8f;
            Dire("le joueur s'enfuit en voiture : ils courent à leur voiture");
            // 1. ils remontent en courant (8 s au plus ; à 15 m ou moins de leur portière, ils sautent dedans)
            var debout = hommes.FindAll(h => h && !h.AuSol && !h.Assis && !h.EnBagarre);
            foreach (var h in debout) { h.Corps.AllureCourse = course; h.Ordonner(Porte(hommes.IndexOf(h)), courir: true); }
            for (float limite = Time.time + 8f; Time.time < limite;)
            {
                bool tous = true;
                foreach (var h in debout)
                {
                    if (!h || h.AuSol || h.Assis) continue;
                    if (Ecart(h.transform.position, Porte(hommes.IndexOf(h))) < 1.8f) Monter(h); else tous = false;
                }
                if (tous) break;
                yield return new WaitForSeconds(0.1f);
            }
            foreach (var h in debout) if (h && !h.AuSol && !h.Assis && Ecart(h.transform.position, voiture.transform.position) < 15f) Monter(h);
            foreach (var h in hommes) if (h) h.Corps.AllureCourse = 0f;
            if (!hommes.Exists(h => h && h.Assis)) { finVoiture = "personne n'a pu remonter : ils restent là"; yield break; }

            // 2. la chasse, au PILOTE DE POURSUITE (2026-12-03, Benjamin : « des grands détours alors qu'il peut aller tout droit ; une IA
            // intelligente ; ne prends pas des trucs déjà faits ») : droit sur lui (là où il sera), il dévie ce qui gêne, la route seulement
            // si un bâtiment cache la ligne droite ; leur vitesse suit le véhicule du joueur (`partVitesseJoueurChasse`)
            var chasse = PilotePoursuite.De(voiture);
            chasse.Regler((r ? r.vitessePoursuiteVoitureKmh : 90f) / 3.6f);
            float part = r ? r.partVitesseJoueurChasse : 0.88f;
            void SuivreLeVehiculeDuJoueur()
            {
                // (2026-12-03, option A) leur vitesse max suit celle du véhicule que conduit le joueur
                var vj = MainsDuJoueur && MainsDuJoueur.Vehicule is VehiculeAMoteur vm ? vm : null;
                if (vj && voiture.VitesseMaxMs > 0.1f) voiture.FacteurMoteur = vj.VitesseMaxMs * part / voiture.VitesseMaxMs;
                chasse.Regler(voiture.VitesseMaxMs * voiture.FacteurMoteur);   // (le pilote ne se bride pas en dessous)
            }
            voiture.FacteurMoteur = part;
            SuivreLeVehiculeDuJoueur();
            float horsDeVue = 0f, horsDeVueMax = r ? r.secondesHorsDeVueVoiture : 3f;
            voiture.Pilote = chasse;
            float fuite = r ? r.distanceFuiteVoiture : 120f, dureeMax = r ? r.dureeMaxPoursuiteVoiture : 60f;
            float debut = Time.time, colle = 0f, prochaineMesure = 0f, vMaxMesuree = 0f;
            Dire($"CHASSE EN VOITURE : {hommes.FindAll(h => h && h.Assis).Count} hommes, pilote de poursuite ; leur vitesse max {voiture.VitesseMaxMs * voiture.FacteurMoteur * 3.6f:0} km/h " +
                 $"({part:P0} de celle du véhicule du joueur)");
            while (finVoiture == null)
            {
                yield return null;
                var joueur = Joueur.Actuel;
                var mains = MainsDuJoueur;
                if (!joueur) { finVoiture = "plus de joueur"; break; }
                Transform cible = mains && mains.Vehicule ? mains.Vehicule.transform : joueur.transform;
                chasse.Cible = cible;
                voiture.Pilote = chasse;
                SuivreLeVehiculeDuJoueur();
                float d = Ecart(voiture.transform.position, cible.position);
                float vJoueur = mains && mains.Vehicule is VehiculeAMoteur va ? Mathf.Abs(va.Vitesse) : 0f;
                vMaxMesuree = Mathf.Max(vMaxMesuree, voiture.Vitesse);
                if (d > fuite) { finVoiture = $"ÉCHAPPÉ EN VOITURE : à {d:0} m d'eux"; break; }
                // (2026-12-03) hors de leur vue (un bâtiment entre eux) assez longtemps : il les a semés
                horsDeVue = chasse.VoitLaCible(voiture) ? 0f : horsDeVue + Time.deltaTime;
                if (horsDeVue >= horsDeVueMax) { finVoiture = $"ÉCHAPPÉ EN VOITURE : perdu de vue {horsDeVue:0.0} s (à {d:0} m)"; break; }
                if (Time.time - debut > dureeMax) { finVoiture = $"ÉCHAPPÉ EN VOITURE : ils abandonnent au bout de {dureeMax:0} s (à {d:0} m)"; break; }
                // rattrapé : collés à lui (9 m) alors qu'il est presque arrêté, 1,5 s ; ou il est descendu à pied près d'eux
                colle = d < 9f && vJoueur < 3f ? colle + Time.deltaTime : 0f;
                bool aPied = !(mains && mains.Vehicule);
                if (colle > 1.5f || (aPied && d < 12f))
                {
                    finVoiture = $"RATTRAPÉ EN VOITURE (à {d:0} m) : ils descendent, la bagarre";
                    break;
                }
                if (Time.time >= prochaineMesure)
                {
                    prochaineMesure = Time.time + 1f;
                    Dire($"(mesure) chasse {Time.time - debut:0} s : à {d:0.0} m du joueur ; eux {voiture.Vitesse:0.0} m/s (voulue {chasse.VitesseVoulue:0.0}), " +
                         $"lui {vJoueur:0.0} m/s{(aPied ? " (à pied)" : "")}{(horsDeVue > 0f ? $", hors de vue {horsDeVue:0.0} s" : "")} ; {chasse.Etat} ; écart d'angle {chasse.EcartAngle:0}°, place devant {chasse.DistanceLibre:0.0} m");
                }
            }
            Dire($"fin de la chasse : leur vitesse la plus haute {vMaxMesuree:0.0} m/s ({vMaxMesuree * 3.6f:0} km/h)");
            voiture.FacteurMoteur = 1f;
            chasse.Cible = null;
            Garer();
            if (finVoiture.StartsWith("RATTRAPÉ"))
            {
                for (float t = 0f; t < 2f && Mathf.Abs(voiture.Vitesse) > 0.3f; t += Time.deltaTime) yield return null;
                for (int i = 0; i < hommes.Count; i++)
                {
                    if (!hommes[i] || !hommes[i].Assis) continue;
                    hommes[i].SeLever(Porte(i), voiture.transform.right * (i % 2 == 0 ? -1f : 1f));
                    occupation.Remove(hommes[i]);
                    yield return new WaitForSeconds(0.1f);
                }
                postes = new Vector3[hommes.Count];
                for (int i = 0; i < hommes.Count; i++) postes[i] = hommes[i] ? hommes[i].transform.position : Vector3.zero;
                bagarre = false;
                Bagarre("rattrapé en voiture");
            }
        }

        // Il saute dans la voiture : le volant s'il est libre, sinon une place libre.
        void Monter(HommeDeMain h)
        {
            bool volantPris = hommes.Exists(x => x && x != h && x.Assis && SiegeDe(x) == 0);
            int siege = !volantPris ? 0 : SiegeLibre();
            h.Asseoir(voiture.transform, sieges[siege], siege == 0 ? mainGauche : null, siege == 0 ? mainDroite : null);
            occupation[h] = siege;
        }

        // L'essai de la chasse en voiture : posée par PatrouillesClans.EssaiChasse, la voiture commence par la chasse.
        bool chasseDEssai;
        public void LancerChasseDEssai(VehiculeAMoteur laVoiture, GameObject[] prefabs, List<Transform> lesCommerces, Transform oeufs, Clan clan)
        {
            chasseDEssai = true;
            Lancer(laVoiture, prefabs, lesCommerces, oeufs, null, clan);
        }

        // ───── L'essai ([F8]) : la poursuite tout de suite (comme s'il avait refusé), là où ils sont ─────
        bool forcerRefus;
        public void EssaiPoursuite()
        {
            forcerRefus = true;
            Dire("ESSAI : la poursuite tout de suite");
        }

        // L'un d'eux le voit-il (rien de solide entre ses yeux et lui) ?
        bool QuelquUnLeVoit(Vector3 joueur)
        {
            Vector3 cible = joueur + Vector3.up * 1.3f;
            foreach (var h in hommes)
            {
                if (!h || h.AuSol || h.Assis) continue;
                Vector3 yeux = h.transform.position + Vector3.up * 1.6f;
                bool bloque = false;
                foreach (var impact in Physics.RaycastAll(yeux, cible - yeux, Vector3.Distance(yeux, cible), ~0, QueryTriggerInteraction.Ignore))
                {
                    var c = impact.collider;
                    if (!c || c.GetComponentInParent<Joueur>() || c.GetComponentInParent<HommeDeMain>() || c.GetComponentInParent<Vehicule>() is { } v && v == voiture) continue;
                    if (c.attachedRigidbody && !c.attachedRigidbody.isKinematic) continue;   // (ce qui bouge ne cache pas)
                    bloque = true;
                    break;
                }
                if (!bloque) return true;
            }
            return false;
        }

        // Le joueur veut se battre : les quatre, dès la fin de la conversation.
        public void Provoquer()
        {
            if (!Demande) return;
            provoque = true;
            Dire("le joueur veut se battre");
        }

        int PrendreLesOeufs()
        {
            var mains = MainsDuJoueur;
            if (!mains || !mains.Inventaire) return 0;
            int n = 0;
            if (mains.Inventaire.EnMain is Panier enMain) while (enMain.RetirerOeuf()) n++;
            foreach (var objet in mains.Inventaire.Cases)
                if (objet is Panier panier) while (panier.RetirerOeuf()) n++;
            OeufsPris += n;
            if (n > 0)
            {
                MenuBoucher.JouerSonVente();
                mains.Inventaire.Annoncer(string.Format(Langue.T("− {0} œufs : pris par le {1}"), n, Langue.T(Clans.Nom(Clan))));
            }
            return n;
        }

        static Mains MainsDuJoueur
        {
            get
            {
                var j = Joueur.Actuel;
                return j ? j.GetComponent<Mains>() : null;
            }
        }

        // ───── Le lancement (PatrouillesClans) ─────

        // La voiture est déjà posée à son point de départ (sur la route, hors de vue) ; les hommes sont créés ici, à côté d'elle.
        // « lesCommerces » : ceux de la ville, où ils passent ; « oeufs » : celui qui rachète les œufs (ils s'y arrêtent toujours) ;
        // « premier » : celui vers qui la voiture arrive.
        public void Lancer(VehiculeAMoteur laVoiture, GameObject[] prefabs, List<Transform> lesCommerces, Transform oeufs, Transform premier, Clan clan)
        {
            voiture = laVoiture;
            commerces = lesCommerces ?? new List<Transform>();
            commerceOeufs = oeufs;
            Commerce = premier;
            Clan = clan;
            voiture.gameObject.AddComponent<ChocVoitureHill>().patrouille = this;
            // les hommes apparaissent un par image au début de Derouler (instancier toute l'équipe d'un coup faisait une saccade)
            ApparitionDesHommes(prefabs, voiture.transform.position + voiture.transform.right * 4f, voiture.transform.rotation);
            Temps.NuitSautee += NuitPassee;
            StartCoroutine(Derouler());
        }

        // À PIED (2026-12-03) : le groupe apparaît en « depart » (sur un trottoir, hors de vue) et marche vers « premier ».
        public bool APied => !voiture;

        // (même jour, Benjamin : « la ville est vide ; des petits groupes, pas tous au même endroit, cohérent : qu'ils marchent autour des
        // commerces ») chaque groupe a SON QUARTIER (« quartier », rayon « rayon ») : il y marche, d'un commerce proche à l'autre ou le long
        // des trottoirs, sans traverser toute la carte.
        Vector3 quartier;
        float rayonQuartier;
        public Vector3 Quartier => quartier;

        public void LancerAPied(GameObject[] prefabs, List<Transform> lesCommerces, Transform oeufs, Transform premier, Vector3 depart, Quaternion sens, Clan clan,
                                Vector3 leQuartier, float rayon)
        {
            quartier = leQuartier;
            rayonQuartier = rayon;
            commerces = lesCommerces ?? new List<Transform>();
            commerceOeufs = oeufs;
            Commerce = premier;
            Clan = clan;
            ApparitionDesHommes(prefabs, depart, sens);
            Temps.NuitSautee += NuitPassee;
            StartCoroutine(DeroulerAPied());
        }

        // Ce qu'il faut pour faire apparaître l'équipe (Derouler / DeroulerAPied : un homme par image, le premier tout de suite).
        GameObject[] equipeAFaire;
        Vector3 ouApparition;
        Quaternion sensApparition;

        void ApparitionDesHommes(GameObject[] prefabs, Vector3 ou, Quaternion sens)
        {
            equipeAFaire = prefabs;
            ouApparition = ou;
            sensApparition = sens;
        }

        // Un homme par image : le premier au moment où la coroutine démarre, les autres aux images suivantes ; le déroulé attend la fin.
        IEnumerator CreerHommesParImage()
        {
            int n = 0;
            foreach (var prefab in equipeAFaire)
            {
                if (!prefab) continue;
                if (n > 0) yield return null;
                CreerUnHomme(prefab, ouApparition, sensApparition, n++);
            }
            equipeAFaire = null;
        }

        // Tous d'un coup (la garde d'une livraison).
        void CreerHommes(GameObject[] prefabs, Vector3 ou, Quaternion sens)
        {
            int n = 0;
            foreach (var prefab in prefabs)
            {
                if (!prefab) continue;
                CreerUnHomme(prefab, ou, sens, n++);
            }
        }

        void CreerUnHomme(GameObject prefab, Vector3 ou, Quaternion sens, int n)
        {
            Vector3 p = ou + sens * Vector3.right * (n * 1.1f);
            p.y = TerrainJeu.SolOuRoute(p, ou.y) + 0.05f;
            var pnj = Instantiate(prefab, p, sens).transform;
            pnj.name = $"{prefab.name} (patrouille)";
            var h = pnj.GetComponent<HommeDeMain>();
            if (!h) h = pnj.gameObject.AddComponent<HommeDeMain>();
            var vie = Vie.De(pnj);
            vie.Touche += (degats, frappeur) =>
            {
                if (frappeur && frappeur.GetComponentInParent<Joueur>()) Bagarre(Time.time - Pistolet.DernierTir < 0.2f ? "le joueur leur tire dessus" : "le joueur frappe");
            };
            hommes.Add(h);
        }

        void OnDestroy()
        {
            Temps.NuitSautee -= NuitPassee;
            LibererPlace();
        }

        void LibererPlace()
        {
            var reseau = ReseauRoutier.Charge;
            if (reseau && place != null) reseau.occupees.Remove(place);
            place = null;
        }

        // Le joueur a dormi : au matin, plus personne.
        void NuitPassee()
        {
            StopAllCoroutines();
            Dire("le joueur dort : au matin, ils ne sont plus là");
            EtapeEnCours = Etape.Partie;
            Retirer();
        }

        // Plus rien d'eux à l'écran : PatrouillesClans peut tout retirer.
        public bool Termine
        {
            get
            {
                if (!vehiculeParti) return false;
                foreach (var h in hommes) if (h && h.gameObject.activeInHierarchy) return false;
                return true;
            }
        }

        public void Retirer()
        {
            foreach (var h in hommes) if (h) Destroy(h.gameObject);
            if (voiture) Destroy(voiture.gameObject);
            vehiculeParti = true;
            Destroy(gameObject);
        }

        void Dire(string quoi)
        {
            Detail = quoi;
            Evenement?.Invoke(quoi);
        }

        void Passer(Etape e, string quoi)
        {
            EtapeEnCours = e;
            if (e == Etape.Repoussee || e == Etape.Partie)
            {
                temps = FindAnyObjectByType<Temps>();
                jourFini = temps ? temps.Jour : 0;
            }
            Dire(quoi);
        }

        // ───── Le déroulé ─────

        IEnumerator Derouler()
        {
            yield return CreerHommesParImage();
            // (leur apparence se monte au lancement : on les assoit habillés)
            yield return new WaitForSeconds(0.5f);
            bool Habille(HommeDeMain h) { var a = h ? h.GetComponentInChildren<Animator>() : null; return a && a.isHuman; }
            for (float limite = Time.time + 5f; Time.time < limite && !hommes.TrueForAll(Habille);) yield return null;
            PreparerSieges();
            for (int i = 0; i < hommes.Count; i++)
                hommes[i].Asseoir(voiture.transform, sieges[Mathf.Min(i, sieges.Count - 1)], i == 0 ? mainGauche : null, i == 0 ? mainDroite : null);
            Passer(Etape.Arrive, $"leur voiture arrive en ville ({hommes.Count} hommes)");
            if (chasseDEssai)
            {
                // L'ESSAI DE LA CHASSE ([F8]) : posés derrière le joueur au volant, ils le prennent en chasse tout de suite
                chasseDEssai = false;
                EtapeEnCours = Etape.Poursuite;
                yield return PoursuiteEnVoiture();
                Dire($"fin de l'essai : {finVoiture}");
                if (bagarre)
                {
                    yield return Patrouiller();
                    if (EtapeEnCours == Etape.Repoussee) yield break;
                    yield return RemonterTous();
                }
                tranquilleJusqua = Time.time + (Reglages ? Reglages.secondesTranquilleApresFuite : 60f);
            }

            // LA TOURNÉE : d'un commerce à l'autre jusqu'au soir
            var reseau = ReseauRoutier.Charge;
            bool premier = true;
            while (EnVille)
            {
                var commerce = premier && Commerce ? Commerce : Prochain();
                premier = false;
                if (!commerce) { Dire("aucun commerce où aller"); break; }
                Commerce = dernier = commerce;
                bool arret = (commerce == commerceOeufs || UnityEngine.Random.value < (Reglages ? Reglages.chanceArretCommerce : 0.35f))
                             && !PatrouillesClans.DejaQuelquUn(commerce, this);   // (d'autres Hill y sont déjà : elle passe)
                ReseauRoutier.Place but = null;
                if (arret) but = reseau.PlaceLibreLaPlusProche(commerce.position, 40f);
                if (but == null) but = RouteVol.PlaceDeRue(reseau, commerce.position);
                if (but == null) { Dire($"pas de rue près de {ProfilPnj.NomDe(commerce)}"); yield return new WaitForSeconds(2f); continue; }
                if (arret) { place = but; reseau.occupees.Add(place); }
                Passer(Etape.Tourne, arret ? $"va s'arrêter devant {ProfilPnj.NomDe(commerce)}" : $"passe devant {ProfilPnj.NomDe(commerce)}");
                yield return Rouler(but, 150f, arret ? 0f : 12f, enTournee: true);
                if (heurte || forcerRefus)
                {
                    LibererPlace();
                    yield return Riposte();
                    if (EtapeEnCours == Etape.Repoussee) yield break;
                    continue;
                }
                if (intercepte)
                {
                    // ils ont vu le joueur avec ses œufs : arrêt ici, tournés vers lui
                    LibererPlace();
                    yield return Arret(joueurVu);
                }
                else if (!arret || bloquee) { LibererPlace(); continue; }
                else yield return Arret(null);
                LibererPlace();
                if (EtapeEnCours == Etape.Repoussee) yield break;
            }
            yield return Partir();
        }

        // ───── LA GARDE D'UNE LIVRAISON (2026-12-03, Benjamin : « sur certaines commandes, des Hill qui attendent, qui nous gênent ; trouver
        // quelque chose pour les contourner ») : posés par CommandesOeufs devant la caisse d'une commande gardée ; ils y restent (gestes,
        // racket, poursuite, bagarre comme les autres) jusqu'à ce que la commande soit finie (« fini »), puis ils s'en vont. ─────
        System.Func<bool> finGarde;
        Vector3 regardGarde;

        public void LancerGarde(GameObject[] prefabs, Vector3 depart, Vector3 poste, Vector3 regard, System.Func<bool> fini, Clan clan)
        {
            Clan = clan;
            finGarde = fini;
            regardGarde = regard;
            Vector3 vers = Vector3.ProjectOnPlane(poste - depart, Vector3.up);
            CreerHommes(prefabs, depart, vers.sqrMagnitude > 0.01f ? Quaternion.LookRotation(vers) : Quaternion.identity);
            Temps.NuitSautee += NuitPassee;
            StartCoroutine(DeroulerGarde(poste));
        }

        IEnumerator DeroulerGarde(Vector3 poste)
        {
            yield return new WaitForSeconds(0.5f);
            Passer(Etape.Arrive, $"{hommes.Count} Hill viennent garder une livraison");
            if (Ecart(Chef ? Chef.transform.position : poste, poste) > 3f) yield return MarcherVers(poste, 60f);
            while (!finGarde())
            {
                // en ligne devant la caisse, tournés vers la rue
                if (!bagarre)
                {
                    Vector3 cote = Vector3.Cross(Vector3.up, Vector3.ProjectOnPlane(regardGarde - poste, Vector3.up).normalized);
                    for (int i = 0; i < hommes.Count; i++)
                        if (hommes[i] && !hommes[i].Pris && !hommes[i].AuSol) hommes[i].Ordonner(poste + cote * ((i - (hommes.Count - 1) / 2f) * 1.6f));
                    yield return new WaitForSeconds(1.5f);
                }
                dureeStation = 1e6f;
                yield return Station(intercepte || bagarre);
                intercepte = false;
                if (EtapeEnCours == Etape.Repoussee) yield break;
            }
            Passer(Etape.Partie, "la commande est finie : les gardes s'en vont");
            var loin = Trottoir(poste + Vector3.ProjectOnPlane(poste - regardGarde, Vector3.up).normalized * 60f);
            foreach (var h in hommes) if (h && !h.AuSol) h.MarcherEnVille(loin);
        }

        // ───── À pied ─────

        IEnumerator DeroulerAPied()
        {
            yield return CreerHommesParImage();
            yield return new WaitForSeconds(0.5f);
            Passer(Etape.Arrive, $"un groupe à pied arrive dans son quartier ({hommes.Count} hommes)");
            // LA RONDE (2026-12-03, « une routine habituelle, qu'ils tournent ») : un circuit fermé dans leur quartier, toujours le même, de
            // commerce en commerce par les trottoirs ; à chaque commerce, un coup d'œil (2-4 s), parfois une halte ; devant Reed Feed, ils
            // TIENNENT la boutique un moment (`secondesGardeHill`) avant de repartir pour un tour
            var ronde = Ronde();
            Dire($"leur ronde : {ronde.Count} étapes ({string.Join(", ", ronde.ConvertAll(e => e.commerce ? ProfilPnj.NomDe(e.commerce) : $"trottoir ({e.point.x:0},{e.point.z:0})"))})");
            int etape = 0;
            // ils commencent par l'étape la plus proche
            for (int i = 1; i < ronde.Count; i++) if (Chef && Ecart(ronde[i].point, Chef.transform.position) < Ecart(ronde[etape].point, Chef.transform.position)) etape = i;
            while (EnVille && ronde.Count > 0)
            {
                var (point, commerce) = ronde[etape];
                etape = (etape + 1) % ronde.Count;
                if (commerce) Commerce = dernier = commerce;
                Passer(Etape.Tourne, commerce ? $"ronde : vers {ProfilPnj.NomDe(commerce)}" : $"ronde : trottoir ({point.x:0},{point.z:0})");
                yield return MarcherVers(point, 90f);
                if (TousAuSol()) { Tranquille(); Passer(Etape.Repoussee, "tous au sol : le joueur garde ses œufs"); yield break; }
                if (intercepte || bagarre) { yield return Station(true); if (EtapeEnCours == Etape.Repoussee) yield break; continue; }
                if (!commerce) continue;
                bool occupe = PatrouillesClans.DejaQuelquUn(commerce, this);   // (d'autres Hill y sont déjà : un coup d'œil seulement)
                if (!occupe && commerce == commerceOeufs) { dureeStation = Reglages ? Reglages.secondesGardeHill : 45f; yield return Station(false); }
                else if (!occupe && UnityEngine.Random.value < (Reglages ? Reglages.chanceArretCommerce : 0.35f)) yield return Station(false);
                else
                {
                    // un coup d'œil en passant
                    foreach (var h in hommes) if (h && !h.Pris && !h.AuSol) { h.Corps.Arreter(); h.Regarder(commerce.position); }
                    yield return new WaitForSeconds(UnityEngine.Random.Range(2f, 4f));
                }
                if (EtapeEnCours == Etape.Repoussee) yield break;
            }
            // le soir : ils s'éloignent vers le commerce le plus loin du joueur, et disparaissent quand on ne les voit plus
            var joueur = Joueur.Actuel;
            Transform loin = null;
            foreach (var c in commerces)
                if (c && (!loin || !joueur || Ecart(c.position, joueur.transform.position) > Ecart(loin.position, joueur.transform.position))) loin = c;
            Passer(Etape.Partie, "fin de leur journée : ils quittent la ville à pied");
            if (loin) foreach (var h in hommes) if (h && !h.AuSol) h.MarcherEnVille(Trottoir(loin.position));
        }

        // Le circuit du quartier : le trottoir devant chaque commerce du quartier, et 4 points de trottoir autour (aux 4 coins, aux 2/3 du
        // rayon), dans l'ordre du tour (l'angle autour du centre) ; deux étapes à moins de 6 m l'une de l'autre n'en font qu'une.
        List<(Vector3 point, Transform commerce)> Ronde()
        {
            var etapes = new List<(Vector3 point, Transform commerce)>();
            foreach (var c in commerces)
                if (c && Ecart(c.position, quartier) <= rayonQuartier) etapes.Add((Trottoir(c.position), c));
            for (int k = 0; k < 4; k++)
            {
                var dir = Quaternion.Euler(0f, 45f + k * 90f, 0f) * Vector3.forward;
                var p = Trottoir(quartier + dir * rayonQuartier * 0.66f);
                if (Ecart(p, quartier) > rayonQuartier * 1.2f) continue;
                if (etapes.Exists(e => Ecart(e.point, p) < 6f)) continue;
                etapes.Add((p, null));
            }
            etapes.Sort((a, b) => Angle(a.point).CompareTo(Angle(b.point)));
            return etapes;
        }

        float Angle(Vector3 p) => Mathf.Atan2(p.z - quartier.z, p.x - quartier.x);

        // Le groupe marche jusqu'au but : le chef par les trottoirs, les autres derrière lui. S'arrête s'ils voient le joueur avec ses
        // œufs (intercepte) ou s'il les frappe (bagarre).
        IEnumerator MarcherVers(Vector3 but, float auPlus)
        {
            intercepte = false;
            HommeDeMain chef = null;
            float prochainOrdre = 0f;
            for (float limite = Time.time + auPlus; Time.time < limite;)
            {
                yield return new WaitForSeconds(0.25f);
                if (TousAuSol() || bagarre) yield break;
                if (forcerRefus) { intercepte = true; joueurVu = Joueur.Actuel ? Joueur.Actuel.transform.position : Vector3.zero; yield break; }
                if (VoitLeJoueurAPied(out joueurVu))
                {
                    intercepte = true;
                    foreach (var h in hommes) if (h && !h.Pris && !h.AuSol) { h.Corps.Arreter(); h.Regarder(joueurVu); }
                    Dire($"ils voient le joueur avec ses œufs (à {DistanceAuPlusProche(joueurVu, out _):0} m) : ils l'interpellent");
                    yield break;
                }
                var c = Chef;
                if (!c || c.AuSol) continue;
                if (c != chef || Time.time >= prochainOrdre)
                {
                    // (un ordre de temps en temps : un passant ou une voiture a pu le dévier)
                    if (c != chef || Ecart(c.transform.position, but) > 3f) c.MarcherEnVille(but);
                    chef = c;
                    prochainOrdre = Time.time + 6f;
                }
                if (Ecart(c.transform.position, but) < 2.5f) { c.Corps.Arreter(); yield break; }
                // les autres suivent, deux de front derrière lui
                int rang = 0;
                foreach (var h in hommes)
                {
                    if (!h || h == c || h.AuSol || h.Pris) continue;
                    Vector3 derriere = c.transform.position - c.transform.forward * (1.6f + rang / 2 * 1.3f) + c.transform.right * (rang % 2 == 0 ? -0.8f : 0.8f);
                    rang++;
                    if (Ecart(h.transform.position, derriere) > 2.2f && (h.Corps.CheminFini || Time.time >= prochainOrdre - 5.5f))
                        h.Ordonner(derriere, courir: Ecart(h.transform.position, derriere) > 6f);
                }
            }
            Dire("pas arrivés (150 s)");
        }

        // Un arrêt à pied : là où ils sont, tournés vers le commerce (ou le joueur) ; le temps devant le commerce (Patrouiller).
        IEnumerator Station(bool pourLeJoueur)
        {
            if (!bagarre) { donne = provoque = joueurAuSol = refuse = false; prochainAbord = 0f; }
            if (forcerRefus) { forcerRefus = false; refuse = true; }   // (l'essai : la poursuite tout de suite)
            postes = new Vector3[hommes.Count];
            for (int i = 0; i < hommes.Count; i++) postes[i] = hommes[i] ? hommes[i].transform.position : Vector3.zero;
            Vector3 regard = pourLeJoueur ? joueurVu : Commerce ? Commerce.position : regardGarde;
            foreach (var h in hommes) if (h && !h.Pris && !h.AuSol) { h.Corps.Arreter(); h.Regarder(regard); }
            if (!bagarre) Passer(Etape.Devant, pourLeJoueur ? "ils interpellent le joueur" : Commerce ? $"ils traînent devant {ProfilPnj.NomDe(Commerce)}" : "ils montent la garde");
            yield return Patrouiller();
            if (EtapeEnCours == Etape.Repoussee) yield break;
            bagarre = joueurAuSol = false;
            Dire("ils reprennent leur marche");
        }

        // ILS LE REPÈRENT (2026-12-03, Benjamin : des Hill qui gardent une livraison, qu'on puisse les contourner ; validé : « ne pas se faire
        // voir ») : à moins de `voit` m de l'un d'eux (× `partVueAccroupi` s'il est accroupi : il peut s'approcher deux fois plus près) ET
        // vu (rien de solide entre leurs yeux et lui : il passe derrière une voiture, un mur, une clôture).
        bool LeRepere(Vector3 joueur, float plusPres, float voit)
        {
            var j = Joueur.Actuel;
            if (j && j.Accroupi) voit *= Reglages ? Reglages.partVueAccroupi : 0.5f;
            return plusPres < voit && QuelquUnLeVoit(joueur);
        }

        // Le joueur à pied avec des œufs, à moins de `distancePatrouilleVoitOeufs` de l'un d'eux (pas s'il vient de payer).
        bool VoitLeJoueurAPied(out Vector3 ou)
        {
            ou = default;
            var joueur = Joueur.Actuel;
            var mains = MainsDuJoueur;
            if (!joueur || !mains || mains.Vehicule || JoueurTranquille || DialoguePnj.UnDialogueEnCours || mains.MiniJeuEnCours) return false;
            var vie = Vie.De(joueur);
            if (vie && vie.EstKO) return false;
            if (ContratFox.OeufsDuJoueur(mains) <= 0) return false;
            if (!LeRepere(joueur.transform.position, DistanceAuPlusProche(joueur.transform.position, out _), Reglages ? Reglages.distancePatrouilleVoitOeufs : 9f)) return false;
            ou = joueur.transform.position;
            return true;
        }

        // Le trottoir devant ce lieu : au bord de la chaussée la plus proche, de son côté.
        public static Vector3 Trottoir(Vector3 lieu)
        {
            var reseau = ReseauRoutier.Charge;
            if (!reseau || !reseau.PlusProche(lieu, out int t, out _, out _, out Vector3 point)) return lieu;
            Vector3 dir = Vector3.ProjectOnPlane(lieu - point, Vector3.up);
            if (dir.sqrMagnitude < 0.01f) return lieu;
            Vector3 p = point + dir.normalized * (reseau.troncons[t].demiChaussee + reseau.largeurTrottoir * 0.5f);
            p.y = TerrainJeu.SolOuRoute(p, lieu.y);
            return p;
        }

        // Ils tournent en ville jusqu'à la fin de `heuresHillEnVille`.
        bool EnVille
        {
            get
            {
                if (!temps) temps = FindAnyObjectByType<Temps>();
                return !temps || !Reglages || temps.Heure < Reglages.heuresHillEnVille.y;
            }
        }

        // Le prochain commerce : un sur trois, celui des œufs ; sinon un autre au hasard (jamais deux fois de suite le même).
        int destinations;
        Transform Prochain()
        {
            destinations++;
            if (commerceOeufs && dernier != commerceOeufs && destinations % 3 == 0) return commerceOeufs;
            var choix = commerces.FindAll(c => c && c != dernier);
            if (choix.Count == 0) return commerceOeufs ? commerceOeufs : dernier;
            return choix[UnityEngine.Random.Range(0, choix.Count)];
        }

        // Un arrêt : garés, ils descendent, se postent (vers le commerce, ou vers « vers » : le joueur repéré), le temps devant le
        // commerce, puis ils remontent.
        IEnumerator Arret(Vector3? vers)
        {
            Garer();
            while (Mathf.Abs(voiture.Vitesse) > 0.2f) yield return null;
            float reste = place != null ? Vector3.ProjectOnPlane(voiture.transform.position - place.position, Vector3.up).magnitude : 0f;
            Dire($"garés à {reste:0.0} m de leur place");
            donne = provoque = bagarre = joueurAuSol = refuse = false;
            prochainAbord = 0f;

            // ils descendent
            for (int i = 0; i < hommes.Count; i++)
            {
                if (!hommes[i] || !hommes[i].Assis) continue;
                hommes[i].SeLever(Porte(i), voiture.transform.right * (i % 2 == 0 ? -1f : 1f));
                yield return new WaitForSeconds(0.25f);
            }
            CalculerPostes(vers);
            for (int i = 0; i < hommes.Count; i++) if (hommes[i] && !hommes[i].AuSol) hommes[i].Ordonner(postes[i]);
            Passer(Etape.Devant, vers.HasValue ? "ils descendent pour le joueur" : $"ils se postent devant {ProfilPnj.NomDe(Commerce)}");

            yield return Patrouiller();

            if (EtapeEnCours == Etape.Repoussee) yield break;
            yield return RemonterTous();
        }

        // Le temps devant le commerce, le joueur, le dialogue, la bagarre.
        // La durée de cet arrêt (s) ; 0 : `secondesPatrouille`.
        float dureeStation;

        IEnumerator Patrouiller()
        {
            float duree = dureeStation > 0f ? dureeStation : Reglages ? Reglages.secondesPatrouille : 20f;
            dureeStation = 0f;
            TempsDevant = 0f;
            prochainsGestes = new float[hommes.Count];
            for (int i = 0; i < prochainsGestes.Length; i++) prochainsGestes[i] = Time.time + UnityEngine.Random.Range(1f, 4f);
            while (true)
            {
                yield return new WaitForSeconds(0.25f);
                if (TousAuSol()) { Tranquille(); Passer(Etape.Repoussee, "les quatre sont au sol : le joueur garde ses œufs, leur voiture reste là jusqu'au lendemain"); yield break; }
                if (joueurAuSol && bagarre) yield break;   // (Update : ils ont pris les œufs, ils s'en vont)
                if (donne && !DialoguePnj.UnDialogueEnCours) yield break;
                // (2026-12-03, Benjamin : « je refuse, je m'éloigne : son dialogue reste, il ne m'attaque pas ») : la dernière réplique (« Tu vas
                // le regretter. ») attendait [E] ; le joueur à plus de 3,5 m : la conversation se ferme et ils y vont tout de suite
                bool sEloigne = Joueur.Actuel && DistanceAuPlusProche(Joueur.Actuel.transform.position, out _) > 3.5f;
                if (provoque && (!DialoguePnj.UnDialogueEnCours || sEloigne)) { Bagarre("le joueur l'a choisi"); continue; }
                if (forcerRefus && !bagarre) { forcerRefus = false; refuse = true; }   // (l'essai [F8] pendant un arrêt)
                if (refuse && (!DialoguePnj.UnDialogueEnCours || sEloigne))
                {
                    if (DialoguePnj.UnDialogueEnCours) DialoguePnj.Interrompre("le joueur s'éloigne après avoir refusé : la poursuite");
                    yield return Poursuivre();
                    if (!bagarre) yield break;   // (échappé : ils reprennent leur tournée)
                    continue;
                }
                if (bagarre)
                {
                    if (hommes.Exists(h => h && EnCombat(h))) { dernierCombat = Time.time; continue; }
                    // il s'est réfugié dans sa voiture sans partir : ils l'en sortent, la bagarre reprend (2026-12-03)
                    var refugie = MainsDuJoueur;
                    if (refugie && refugie.Vehicule)
                    {
                        float vR = refugie.Vehicule is VehiculeAMoteur vm2 ? Mathf.Abs(vm2.Vitesse) : 0f;
                        if (vR <= (Reglages ? Reglages.vitesseSortieVoiture : 2.5f) && DistanceAuPlusProche(refugie.Vehicule.transform.position, out _) < 15f)
                        {
                            dernierCombat = Time.time;
                            if (SortirDeSaVoiture(false)) { var j2 = Joueur.Actuel; foreach (var h in hommes) if (h && !h.AuSol && !h.Assis) h.SeBattre(j2); }
                            continue;
                        }
                    }
                    // (2026-12-03, Benjamin : « je refuse, je pars, ils ne bougent plus » ; journal : il avait choisi « Venez les prendre »,
                    // la bagarre, puis il était parti à pied puis en voiture ; eux restaient plantés là) : le joueur s'éloigne d'une bagarre
                    // (plus personne ne se bat, il est à plus de 4 m et debout) : ils lui COURENT APRÈS, comme s'il avait refusé
                    var fuyard = Joueur.Actuel;
                    var vieJ = fuyard ? Vie.De(fuyard) : null;
                    if (fuyard && !(vieJ && vieJ.EstKO) && Time.time - dernierCombat > 1f && DistanceAuPlusProche(fuyard.transform.position, out _) > 4f)
                    {
                        bagarre = false;
                        Dire("le joueur s'enfuit de la bagarre : ils le poursuivent");
                        yield return Poursuivre();
                        if (!bagarre) yield break;   // (échappé : ils reprennent leur tournée)
                        continue;
                    }
                    if (Time.time - dernierCombat > 10f) { Dire("la bagarre est finie : ils reprennent leur tournée"); yield break; }
                    continue;
                }

                var joueur = Joueur.Actuel;
                var mains = MainsDuJoueur;
                bool parle = Chef && DialoguePnj.Parle(Chef.transform);
                if (EtapeEnCours == Etape.Parle && !parle)
                {
                    // fini sans réponse (il s'est éloigné) : le chef retourne à sa place
                    EtapeEnCours = Etape.Devant;
                    prochainAbord = Time.time + 6f;
                    if (Chef && !Chef.Pris) Chef.Ordonner(postes[0]);
                    Dire("le joueur s'éloigne sans répondre : le chef retourne à sa place");
                }
                if (finGarde != null && finGarde() && !parle) yield break;   // (la commande gardée est finie)
                if (!parle) TempsDevant += 0.25f;
                if (TempsDevant >= duree && !parle) { Dire($"{duree:0} s devant le commerce : ils reprennent leur tournée"); yield break; }
                if (!joueur || !mains) continue;
                var vie = Vie.De(joueur);
                if (vie && vie.EstKO) continue;

                float pres = DistanceAuPlusProche(joueur.transform.position, out _);
                int oeufs = ContratFox.OeufsDuJoueur(mains);
                bool aPied = !mains.Vehicule;
                // il passe près d'eux : ils le regardent
                if (aPied && pres < 12f)
                    foreach (var h in hommes) if (h && !h.Pris && !h.AuSol && h.Corps.CheminFini && (h != Chef || EtapeEnCours == Etape.Devant)) h.Regarder(joueur.transform.position);

                if (EtapeEnCours != Etape.Devant || parle) continue;
                float voit = Reglages ? Reglages.distancePatrouilleVoitOeufs : 9f;
                // (2026-12-03) au volant, presque arrêté, près d'eux, avec ses œufs : le chef va à sa portière et l'en sort (puis lui parle)
                if (!aPied && oeufs > 0 && !JoueurTranquille && Time.time >= prochainAbord && Chef && !Chef.Pris
                    && DistanceAuPlusProche(mains.Vehicule.transform.position, out _) < voit + 4f)
                {
                    if (SortirDeSaVoiture(true)) prochainAbord = Time.time + 0.4f;
                    continue;
                }
                bool peutAborder = aPied && oeufs > 0 && LeRepere(joueur.transform.position, pres, voit) && !JoueurTranquille && Time.time >= prochainAbord && Chef && !Chef.Pris && !Chef.AuSol
                                   && !DialoguePnj.UnDialogueEnCours && !MenuDialogue.Ouverte && !mains.MiniJeuEnCours && !Pistolet.JoueurVise;
                if (!peutAborder)
                {
                    SOccuper(joueur.transform.position, pres);
                    // il venait vers le joueur, qui est reparti : retour à sa place
                    if (Chef && !Chef.Pris && Chef.Corps.CheminFini && Ecart(Chef.transform.position, postes[0]) > 1f
                        && Ecart(Chef.transform.position, joueur.transform.position) > voit + 3f) Chef.Ordonner(postes[0]);
                    continue;
                }
                Vector3 j = joueur.transform.position;
                float d = Ecart(Chef.transform.position, j);
                if (d > 2.4f)
                {
                    Chef.Ordonner(j - Vector3.ProjectOnPlane(j - Chef.transform.position, Vector3.up).normalized * 1.6f, courir: d > 7f);
                    continue;
                }
                Aborder(mains, oeufs);
            }
        }

        // ARRÊTÉS, ILS NE SONT PAS DES STATUES (2026-12-03, Benjamin : « des PNJ restent statiques, ils ne bougent pas ») : chacun, toutes
        // les 4-9 s, fait un pas (à 1,5 m au plus de sa place), puis se tourne vers un autre, vers la rue ou vers le joueur s'il est près.
        float[] prochainsGestes = new float[0];

        void SOccuper(Vector3 joueur, float distanceJoueur)
        {
            if (postes == null || prochainsGestes == null) return;
            for (int i = 0; i < hommes.Count && i < postes.Length && i < prochainsGestes.Length; i++)
            {
                var h = hommes[i];
                if (!h || h.Pris || h.AuSol || h.Assis || Time.time < prochainsGestes[i]) continue;
                if (h == Chef && EtapeEnCours == Etape.Parle) continue;
                prochainsGestes[i] = Time.time + UnityEngine.Random.Range(4f, 9f);
                if (!h.Corps.CheminFini) continue;
                float tirage = UnityEngine.Random.value;
                if (tirage < 0.45f)
                {
                    var d = UnityEngine.Random.insideUnitCircle * 1.5f;
                    h.Ordonner(postes[i] + new Vector3(d.x, 0f, d.y), toutDroit: true);
                }
                else if (distanceJoueur < 15f && tirage < 0.75f) h.Regarder(joueur);
                else
                {
                    // vers un autre (ils discutent), sinon vers la rue
                    var autre = hommes.Find(x => x && x != h && !x.AuSol && !x.Assis);
                    h.Regarder(autre ? autre.transform.position : h.transform.position + UnityEngine.Random.onUnitSphere * 3f);
                }
            }
        }

        void Aborder(Mains mains, int oeufs)
        {
            var dialogue = DialogueDuChef();
            if (!dialogue || !dialogue.PeutParler) { prochainAbord = Time.time + 3f; Dire("le chef ne peut pas parler (pas de dialogue sur sa fiche ?)"); return; }
            Chef.Corps.Arreter();
            Chef.Regarder(mains.transform.position);
            // (2026-12-03) le dialogue du racket pas encore créé (il se crée à la compilation, hors Play) : l'ancien, plutôt que rien
            var projet = dialogue.Projet;
            string noeud = NoeudDialogue;
            if (projet && System.Array.IndexOf(projet.NodeNames, noeud) < 0)
                foreach (var ancien in new[] { "PatrouillePaniers", "PatrouilleOeufs" })
                    if (System.Array.IndexOf(projet.NodeNames, ancien) >= 0) { Dire($"« {noeud} » pas encore créé : l'ancien dialogue « {ancien} »"); noeud = ancien; break; }
            dialogue.NoeudImpose = noeud;
            dialogue.Interagir(mains);
            if (DialoguePnj.Parle(Chef.transform))
            {
                EtapeEnCours = Etape.Parle;
                Dire($"le chef parle au joueur ({oeufs} œufs sur lui)");
            }
            else
            {
                prochainAbord = Time.time + 3f;
                Dire($"le chef n'a pas pu lancer « {NoeudDialogue} » (le dialogue est-il créé ? Outils et debug > « Créer le dialogue de la patrouille »)");
            }
        }

        // Le dialogue de sa fiche, posé sur son corps habillé (comme VendeurMenu).
        DialoguePnj DialogueDuChef()
        {
            if (!Chef) return null;
            var apparence = Chef.GetComponentInChildren<ApparencePnj>();
            if (apparence) return apparence.TryGetComponent(out DialoguePnj d) ? d : apparence.gameObject.AddComponent<DialoguePnj>();
            return Chef.GetComponentInChildren<DialoguePnj>();
        }

        void Bagarre(string pourquoi)
        {
            if (bagarre || EtapeEnCours == Etape.Repart || EtapeEnCours == Etape.Partie || EtapeEnCours == Etape.Repoussee) return;
            bagarre = true;
            dernierCombat = Time.time;
            provoque = false;
            EtapeEnCours = Etape.Bagarre;
            Dire($"bagarre : {pourquoi}");
            DialoguePnj.Interrompre("bagarre avec la patrouille");
            var joueur = Joueur.Actuel;
            foreach (var h in hommes) if (h) h.SeBattre(joueur);
        }

        void Update()
        {
            if (EtapeEnCours == Etape.Partie || EtapeEnCours == Etape.Repoussee) { FaireDisparaitre(); return; }
            if (!bagarre) return;
            var joueur = Joueur.Actuel;
            var vie = joueur ? Vie.De(joueur) : null;
            bool ko = vie && vie.EstKO;
            if (ko && !joueurAuSol)
            {
                joueurAuSol = true;
                foreach (var h in hommes) if (h) h.ReprendreLeDessus();
                int n = PrendreLesOeufs();
                Tranquille();
                Racketté();
                Dire($"le joueur est K.O. : ils lui prennent ses œufs ({n}) et s'en vont");
                return;
            }
            if (ko) return;
            // l'un se bat : les autres aussi (pas ceux qui sont au sol ou assis)
            bool unSeBat = false;
            foreach (var h in hommes) if (h && EnCombat(h)) { unSeBat = true; break; }
            if (unSeBat) foreach (var h in hommes) if (h && !h.Battu && !EnCombat(h)) h.SeBattre(joueur);
        }

        static bool EnCombat(HommeDeMain h)
        {
            var c = h.GetComponent<CombattantPnj>();
            return c && c.EnCombat;
        }

        bool TousAuSol()
        {
            if (hommes.Count == 0) return false;
            foreach (var h in hommes) if (h && !h.AuSol) return false;
            return true;
        }

        // ───── Repartir ─────

        IEnumerator RemonterTous()
        {
            Passer(Etape.Repart, donne ? "ils ont les œufs : ils remontent" : joueurAuSol ? "le joueur est au sol : ils remontent" : "ils remontent");
            // le premier debout prend le volant
            var debout = hommes.FindAll(h => h && !h.AuSol && !h.Assis);
            foreach (var h in debout) StartCoroutine(Remonter(h));
            float fin = Time.time + 25f;
            while (Time.time < fin && debout.Exists(h => h && !h.AuSol && !h.Assis)) yield return null;
            var auVolant = debout.Find(h => h && h.Assis);
            // (déjà dedans : ils y sont remontés pour la chasse en voiture)
            if (!auVolant && !hommes.Exists(h => h && h.Assis)) { Passer(Etape.Repoussee, "personne n'a pu remonter : leur voiture reste là"); yield break; }
            foreach (var h in debout) if (h && !h.Assis && !h.AuSol) h.gameObject.SetActive(false);   // (resté à pied, loin : parti aussi)
            bagarre = joueurAuSol = false;   // (la bagarre de cet arrêt est finie)
            Dire($"ils repartent{(OeufsPris > 0 ? $" ({OeufsPris} œufs pris)" : "")}");
        }

        // Le soir : ils quittent la ville par la route.
        IEnumerator Partir()
        {
            LibererPlace();
            Passer(Etape.Repart, "fin de leur journée : ils quittent la ville");
            var depart = RouteVol.DepartDepuis(ReseauRoutier.Charge, voiture.transform.position, voiture.transform.forward);
            if (depart == null) { Passer(Etape.Partie, "partis (sans route : la voiture disparaît quand le joueur ne la voit plus)"); yield break; }
            yield return Rouler(depart, 180f);
            Passer(Etape.Partie, OeufsPris > 0 ? $"partis avec {OeufsPris} œufs du joueur" : "partis");
        }

        IEnumerator Remonter(HommeDeMain h)
        {
            int i = hommes.IndexOf(h);
            yield return h.Aller(Porte(i), () => h.AuSol || EtapeEnCours != Etape.Repart);
            if (h.AuSol || h.Pris || EtapeEnCours != Etape.Repart) yield break;
            // le volant : le premier arrivé ; les autres, leur siège (ou le premier libre)
            bool volantPris = hommes.Exists(x => x && x != h && x.Assis && x.transform.parent && SiegeDe(x) == 0);
            int siege = !volantPris ? 0 : (i > 0 && !hommes.Exists(x => x && x != h && x.Assis && SiegeDe(x) == i)) ? i : SiegeLibre();
            h.Asseoir(voiture.transform, sieges[siege], siege == 0 ? mainGauche : null, siege == 0 ? mainDroite : null);
            occupation[h] = siege;
        }

        readonly Dictionary<HommeDeMain, int> occupation = new Dictionary<HommeDeMain, int>();
        int SiegeDe(HommeDeMain h) => occupation.TryGetValue(h, out int s) ? s : hommes.IndexOf(h);

        int SiegeLibre()
        {
            for (int s = 1; s < sieges.Count; s++)
                if (!hommes.Exists(x => x && x.Assis && SiegeDe(x) == s)) return s;
            return sieges.Count - 1;
        }

        // ───── La voiture ─────

        // « sansArret » : arrivé à moins de ça (m), il enchaîne sans s'arrêter (la tournée qui passe devant un commerce).
        // « enTournee » : ils guettent le joueur avec ses œufs (intercepte, joueurVu) et contournent ce qui les bloque (sinon : bloquee).
        bool intercepte, bloquee;
        Vector3 joueurVu;

        IEnumerator Rouler(ReseauRoutier.Place but, float auPlus, float sansArret = 0f, bool enTournee = false)
        {
            intercepte = bloquee = false;
            Bloquee = null;
            var pilote = voiture.GetComponent<PiloteVehicule>();
            if (!pilote) pilote = voiture.gameObject.AddComponent<PiloteVehicule>();
            voiture.Pilote = pilote;
            pilote.AllureKmh = Reglages ? Reglages.vitessePatrouilleKmh : 45f;
            pilote.Evite = true;   // (2026-12-03 : ils dévient un obstacle au lieu d'attendre)
            PiloteTrajet.De(voiture).Evite = true;
            if (but == null || !pilote.Aller(but)) { Dire("pas d'itinéraire par la route"); bloquee = true; yield break; }
            int detours = 0;
            float prochainRegard = 0f;
            for (float limite = Time.time + auPlus; !pilote.Arrive && pilote.Actif && Time.time < limite;)
            {
                if (sansArret > 0f && Ecart(voiture.transform.position, but.position) < sansArret) yield break;
                if (enTournee && Time.time >= prochainRegard)
                {
                    prochainRegard = Time.time + 0.25f;
                    if (VoitLeJoueur(out joueurVu)) { intercepte = true; Dire($"ils voient le joueur avec ses œufs (à {Ecart(voiture.transform.position, joueurVu):0} m) : ils s'arrêtent"); break; }
                }
                // (2026-12-03, Benjamin : « quand je tape dans la voiture, ils essaient de m'écraser ») : le détour ignorait le joueur et sa
                // voiture (le chemin passait à travers lui). Percutés, ou bloqués par le joueur plus de 4 s : ils descendent et l'attaquent.
                if (heurte || forcerRefus) break;
                if (enTournee && pilote.AttenteDevant > 0.5f && JoueurDevant())
                {
                    if (pilote.AttenteDevant > 4f) { heurte = true; Dire("le joueur leur barre la route : ils descendent"); break; }
                    yield return null;
                    continue;
                }
                // bloqués (un mât, une voiture garée…) : ils contournent, deux fois au plus ; sinon ils vont ailleurs
                if (enTournee && pilote.AttenteDevant > 5f)
                {
                    Bloquee = pilote.Obstacle;
                    string ou = ObstacleDevant();
                    if (detours >= 2) { Dire($"bloqués par « {pilote.Obstacle} » ({ou}) : ils vont ailleurs"); bloquee = true; break; }
                    detours++;
                    Dire($"bloqués par « {pilote.Obstacle} » ({ou}) : ils contournent");
                    pilote.Arreter();
                    yield return Contourner(pilote);
                    Bloquee = null;
                    voiture.Pilote = pilote;
                    if (!pilote.Aller(but)) { bloquee = true; break; }
                    continue;
                }
                var mains = MainsDuJoueur;
                if (mains && mains.Vehicule == voiture) { Dire("le joueur a pris leur voiture"); break; }
                yield return null;
            }
            if (heurte || forcerRefus) { pilote.Arreter(); Garer(); yield break; }
            if (!pilote.Arrive && !intercepte && !bloquee) Dire($"pas arrivés au bout de {auPlus:0} s (à {(but != null ? Ecart(voiture.transform.position, but.position) : 0f):0} m)");
            pilote.Arreter();
            if (intercepte || bloquee) Garer();
        }

        // ───── Le joueur s'en prend à leur voiture (2026-12-03) ─────
        bool heurte;

        // Le joueur (ou sa voiture) juste devant la leur (6 m).
        bool JoueurDevant()
        {
            var joueur = Joueur.Actuel;
            var mains = MainsDuJoueur;
            if (!joueur) return false;
            Vector3 qui = mains && mains.Vehicule ? mains.Vehicule.transform.position : joueur.transform.position;
            Vector3 vers = Vector3.ProjectOnPlane(qui - voiture.transform.position, Vector3.up);
            return vers.magnitude < 7f && Vector3.Dot(vers.normalized, voiture.transform.forward) > 0.3f;
        }

        // Leur voiture percutée par le joueur ou sa voiture (ChocVoitureHill).
        public void Percutee(float vitesse)
        {
            if (EtapeEnCours == Etape.Partie || EtapeEnCours == Etape.Repoussee || bagarre) return;
            Dire($"le joueur percute leur voiture ({vitesse:0.0} m/s)");
            if (hommes.Exists(h => h && h.Assis)) heurte = true;   // (en route : ils s'arrêtent et descendent)
            else Bagarre("le joueur a percuté leur voiture");
        }

        // Ils s'arrêtent, descendent et se battent (s'il part : la poursuite) ; puis ils remontent et reprennent leur tournée.
        IEnumerator Riposte()
        {
            heurte = false;
            Garer();
            for (float t = 0f; t < 3f && Mathf.Abs(voiture.Vitesse) > 0.3f; t += Time.deltaTime) yield return null;
            donne = provoque = joueurAuSol = refuse = false;
            for (int i = 0; i < hommes.Count; i++)
            {
                if (!hommes[i] || !hommes[i].Assis) continue;
                hommes[i].SeLever(Porte(i), voiture.transform.right * (i % 2 == 0 ? -1f : 1f));
                yield return new WaitForSeconds(0.15f);
            }
            postes = new Vector3[hommes.Count];
            for (int i = 0; i < hommes.Count; i++) postes[i] = hommes[i] ? hommes[i].transform.position : Vector3.zero;
            EtapeEnCours = Etape.Devant;
            bagarre = false;
            if (forcerRefus) { forcerRefus = false; refuse = true; }   // (l'essai : la poursuite, pas la bagarre)
            else Bagarre("le joueur s'en est pris à leur voiture");
            yield return Patrouiller();
            if (EtapeEnCours == Etape.Repoussee) yield break;
            yield return RemonterTous();
        }

        // Le joueur à pied avec des œufs, devant ou à côté de la voiture, assez près (pas s'il vient de payer).
        bool VoitLeJoueur(out Vector3 ou)
        {
            ou = default;
            var joueur = Joueur.Actuel;
            var mains = MainsDuJoueur;
            if (!joueur || !mains || mains.Vehicule || JoueurTranquille || DialoguePnj.UnDialogueEnCours || mains.MiniJeuEnCours) return false;
            var vie = Vie.De(joueur);
            if (vie && vie.EstKO) return false;
            if (ContratFox.OeufsDuJoueur(mains) <= 0) return false;
            Vector3 vers = Vector3.ProjectOnPlane(joueur.transform.position - voiture.transform.position, Vector3.up);
            float voit = Reglages ? Reglages.distanceVoitureVoitOeufs : 14f;
            if (vers.magnitude > voit || Vector3.Dot(vers.normalized, voiture.transform.forward) < -0.3f) return false;
            ou = joueur.transform.position;
            return true;
        }

        // Ce qui est devant (pour le journal) : son chemin, sa position, sa distance.
        string ObstacleDevant()
        {
            var v = voiture.transform;
            foreach (var c in Physics.OverlapBox(v.position + v.forward * 4f + Vector3.up * 1.05f, new Vector3(1.2f, 0.6f, 1.6f), v.rotation, ~0, QueryTriggerInteraction.Ignore))
                if (c && !(c is TerrainCollider) && !c.transform.IsChildOf(v))
                    return $"{RouteVol.Chemin(c.transform)} en ({c.transform.position.x:0.0},{c.transform.position.z:0.0}), à {Ecart(c.transform.position, v.position):0.0} m";
            return "rien de visible juste devant";
        }

        // Un détour autour de ce qui bloque : un chemin libre (grille au sol) jusqu'à la route 12-20 m plus loin, au pas.
        IEnumerator Contourner(PiloteVehicule pilote)
        {
            var v = voiture.transform;
            var points = pilote.Points;
            if (points == null || points.Count < 2) yield break;
            int proche = 0;
            for (int i = 1; i < points.Count; i++) if (Ecart(points[i], v.position) < Ecart(points[proche], v.position)) proche = i;
            var grille = new GrilleVehicule(ReseauRoutier.Charge, v.position, 30f, new[] { v });
            List<Vector3> chemin = null;
            foreach (float loin in new[] { 14f, 18f, 22f, 26f })
            {
                float l = 0f;
                Vector3 but = points[points.Count - 1];
                for (int i = proche + 1; i < points.Count; i++) { l += Ecart(points[i], points[i - 1]); if (l >= loin) { but = points[i]; break; } }
                chemin = grille.Vers(v.position, v.forward, but);
                if (chemin != null) break;
            }
            if (chemin == null) { Dire("pas de détour possible"); yield break; }
            var trajet = PiloteTrajet.De(voiture);
            trajet.Aller(chemin, 4f);
            for (float limite = Time.time + 15f; !trajet.Arrive && Time.time < limite;) yield return null;
            Dire(trajet.Arrive ? "détour fait" : "détour pas fini (15 s)");
        }

        // Garée : elle ne bouge plus (frein).
        void Garer() => PiloteTrajet.De(voiture).Aller(Array.Empty<Vector3>(), 5f);

        // Les quatre places : le conducteur derrière le volant, le passager en miroir, deux à l'arrière.
        void PreparerSieges()
        {
            sieges.Clear();
            var v = voiture.transform;
            Transform volant = null;
            foreach (var t in v.GetComponentsInChildren<Transform>(true)) if (t.name == "SteeringWheel") { volant = t; break; }
            Vector3 s = volant ? v.InverseTransformPoint(volant.position) : new Vector3(-0.45f, 1.2f, 0.6f);
            var sol = v.GetComponent<RouesAuSol>();
            Transform Repere(string nom, Vector3 local)
            {
                var t = new GameObject(nom).transform;
                t.SetParent(sol && sol.Modele ? sol.Modele : v, false);
                t.SetPositionAndRotation(v.TransformPoint(local), v.rotation);
                return t;
            }
            Vector3 bas = new Vector3(0f, -0.38f, -0.55f);
            sieges.Add(Repere("AssiseConducteur", s + bas));
            sieges.Add(Repere("AssisePassager", new Vector3(-s.x, s.y, s.z) + bas));
            sieges.Add(Repere("AssiseArriereGauche", s + bas + new Vector3(0f, 0f, -1.05f)));
            sieges.Add(Repere("AssiseArriereDroite", new Vector3(-s.x, s.y, s.z) + bas + new Vector3(0f, 0f, -1.05f)));
            mainGauche = Repere("MainGauche", s + Vector3.left * 0.18f);
            mainDroite = Repere("MainDroite", s + Vector3.right * 0.18f);
        }

        // Sa portière : à gauche le conducteur et l'arrière gauche, à droite les autres ; à l'avant les deux premiers.
        Vector3 Porte(int i)
        {
            Vector3 p = voiture.transform.TransformPoint(new Vector3(i % 2 == 0 ? -1.7f : 1.7f, 0f, i < 2 ? 0.4f : -1.2f));
            p.y = TerrainJeu.SolOuRoute(p, voiture.transform.position.y, voiture.transform) + 0.05f;
            return p;
        }

        // Leurs places : en ligne entre la voiture et le commerce, à 3-6 m de la voiture, 1,8 m entre chacun ; le chef au milieu.
        void CalculerPostes(Vector3? versJoueur)
        {
            Vector3 c = voiture.transform.position;
            Vector3 cible = versJoueur ?? (Commerce ? Commerce.position : c + voiture.transform.right * 6f);
            Vector3 vers = Vector3.ProjectOnPlane(cible - c, Vector3.up);
            float loin = vers.magnitude;
            vers = loin > 0.1f ? vers / loin : voiture.transform.right;
            Vector3 cote = Vector3.Cross(Vector3.up, vers);
            Vector3 milieu = c + vers * Mathf.Clamp(loin * 0.5f, 3f, 6f);
            float[] decalages = { 0f, -1.8f, 1.8f, 3.6f };
            postes = new Vector3[hommes.Count];
            for (int i = 0; i < postes.Length; i++)
            {
                Vector3 p = milieu + cote * decalages[Mathf.Min(i, decalages.Length - 1)] + (i == 0 ? vers * 0.8f : Vector3.zero);
                p.y = TerrainJeu.SolOuRoute(p, c.y, voiture.transform);
                postes[i] = p;
            }
        }

        float DistanceAuPlusProche(Vector3 point, out HommeDeMain qui)
        {
            qui = null;
            float d = float.MaxValue;
            foreach (var h in hommes)
            {
                if (!h || h.AuSol || h.Assis) continue;
                float e = Ecart(h.transform.position, point);
                if (e < d) { d = e; qui = h; }
            }
            return d;
        }

        static float Ecart(Vector3 a, Vector3 b) => Vector3.ProjectOnPlane(a - b, Vector3.up).magnitude;

        // Partis : la voiture (et ceux qui sont dedans) disparaît dès que le joueur ne la voit plus. Repoussés : le lendemain à partir de
        // 6 h, quand il ne la regarde pas (ceux au sol s'en vont d'eux-mêmes : HommeDeMain).
        void FaireDisparaitre()
        {
            if (APied)
            {
                // à pied : chacun disparaît dès que le joueur ne le voit plus (ceux au sol s'en vont le lendemain : HommeDeMain)
                if (EtapeEnCours == Etape.Partie)
                    foreach (var h in hommes) if (h && h.gameObject.activeSelf && !h.AuSol && !HommeDeMain.Vu(h.transform.position, 80f)) h.gameObject.SetActive(false);
                vehiculeParti = true;
                return;
            }
            if (vehiculeParti || !voiture) { vehiculeParti = true; return; }
            if (EtapeEnCours == Etape.Repoussee && (!temps || temps.Jour <= jourFini || temps.Heure < HommeDeMain.HeureDisparition)) return;
            if (HommeDeMain.Vu(voiture.transform.position, 150f)) return;
            var mains = MainsDuJoueur;
            if (mains && mains.Vehicule == voiture) return;
            vehiculeParti = true;
            foreach (var h in hommes) if (h && !h.AuSol) h.gameObject.SetActive(false);
            voiture.gameObject.SetActive(false);
            Dire("leur voiture n'est plus là");
        }
    }
}
