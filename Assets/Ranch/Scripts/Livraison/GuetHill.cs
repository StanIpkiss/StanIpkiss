using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // UN GROUPE DES HILL POSTÉ À UN ANGLE DE ROUTE (2026-12-27, l'idée de Benjamin : « des pick-up des Hill avec des hommes de main » arrêtés à des
    // angles ; « c'est au joueur de faire attention et de choisir les bonnes routes »). Un pick-up, deux hommes debout devant.
    //  0. TOURNE (9e essai : « c'est trop facile pour livrer […] je vérifie qu'il y a personne et voilà ») : certains groupes roulent sur les routes, assis dans
    //     leur pick-up (TourneeHill) ; ils voient devant eux, presque rien derrière. S'ils le voient, ils le poursuivent tout de suite.
    //  1. GUETTE : ils surveillent. Le joueur en vue, ils le reconnaissent peu à peu (Soupcon) : passer vite et loin, ça passe.
    //  2. EMBARQUE : ils courent à leur pick-up (quelques secondes d'avance pour le joueur) ; 3. POURSUIT (PiloteTraqueHill). Un groupe ne le chasse que
    //     s'il l'a vu LUI-MÊME (6e essai : « j'ai pas compris pourquoi je me suis fait repérer par une autre voiture […] elle était hyper loin »). Il ne
    //     renonce que s'il ne le voit plus pendant longtemps (il RENTRE à son poste), ou s'il est livré (il s'arrête).
    //  4. AFFRONTE : le joueur arrêté, ils descendent et courent à sa portière. Le premier arrivé s'y ACCROCHE et l'ouvre : avancer ou reculer un peu ne
    //     suffit plus à l'en empêcher, il faut repartir pour de bon (vitesseSecouer). Puis il le sort de force (SortiDeForce), et c'est aux poings, l'un
    //     après l'autre. Il repart avant : ils remontent et reprennent la poursuite. Les deux à terre, aux poings ou renversés (HommesEtVoitures), à
    //     n'importe quel moment : BATTU.
    // BARRE (13e essai : « j'ai eu aucune interaction ») : une fois par livraison, son pick-up et celui de son Binome en travers de la route, nez à nez, les hommes
    //     derrière. Le joueur s'arrête, pousse ou fonce dedans : ils sont sur lui (AFFRONTE). Il fait demi-tour ou passe : ils embarquent et le poursuivent.
    // LIVRÉ AVEC UNE ARME (LivraisonProtegee.AvecArme) : deux groupes ensemble (Binome), l'un devant, l'autre derrière ; ils ne vont plus à sa portière, ils se
    // mettent à l'abri et tirent (TireurHill).
    // ILS TIRENT AUSSI EN ROULANT (15e essai : « c'est beaucoup trop facile », « il n'y avait pas vraiment de confrontation ») : avec une arme, le passager se
    // penche par sa fenêtre et tire (TirPassager). Au barrage, dès que John est à portée ou qu'il tire, ils se mettent à l'abri et ripostent, même s'il
    // roule ; ils ne remontent que s'il s'en va.
    // IL EST ARRIVÉ (ou rentré chez lui) : ils remontent, font demi-tour et s'en vont par la route, loin de lui (2026-12-28, Benjamin : « il faudrait qu'ils
    // s'en aillent, parce que là ils restent et ne bougent plus ») ; LivraisonProtegee les enlève dès qu'il ne les voit plus.
    // EN PANNE : John a tué leur conducteur en tirant par sa fenêtre (TirParLaVitre). Leur pick-up dérive et s'arrête ; ils ne le poursuivent plus. S'il en
    // reste un, il descend, et il tire si John est tout près.
    // Neuf : rien de l'ancien vol (VolDeBetes) ni des patrouilles. Les hommes, leurs coups et leur vie : HommeDeMain, CombattantPnj, Vie.
    public class GuetHill : MonoBehaviour
    {
        public enum Etape { Guette, Barre, Tourne, Embarque, Poursuit, Affronte, Rentre, Battu, Fige, EnPanne }

        [SerializeField] VehiculeAMoteur pickUp;
        [Tooltip("Le conducteur d'abord.")]
        [SerializeField] HommeDeMain[] hommes = new HommeDeMain[0];
        [Tooltip("Où ils se tiennent au poste (repère du pick-up).")]
        [SerializeField] Vector3[] debout = { new Vector3(-1.1f, 0f, 3.6f), new Vector3(1.2f, 0f, 3.3f) };

        public Etape EtapeEnCours { get; private set; } = Etape.Guette;
        public VehiculeAMoteur PickUp => pickUp;
        public IReadOnlyList<HommeDeMain> Hommes => hommes;
        public PiloteTraqueHill Pilote => pilote;
        // 0 : ils n'ont rien vu ; 1 : c'est lui.
        public float Soupcon { get; private set; }
        public bool EnChasse => EtapeEnCours == Etape.Embarque || EtapeEnCours == Etape.Poursuit || EtapeEnCours == Etape.Affronte;
        public bool Voit { get; private set; }
        public float Distance { get; private set; } = 999f;

        LivraisonProtegee mission;
        ReglagesLivraison reglages;
        PiloteTraqueHill pilote;
        Transform assiseConducteur, mainGauche, mainDroite, assisePassager;
        Vector3 retour;   // son poste
        float prochainRegard, dernierVu, arretDepuis, prochainTour, sortiA = -1f, revuDepuis;
        readonly Dictionary<HommeDeMain, float> prochainOrdre = new Dictionary<HommeDeMain, float>();
        // celui qui va à la portière, de quel côté (-1 : le conducteur), depuis quand il la tient
        HommeDeMain portier;
        PieceOuvrante portiere;
        float cotePortiere = -1f, tientDepuis = -1f, prochaineSecousse;
        // quand il lui fonce dessus : ont-ils le réflexe de sauter de côté ? (tiré une fois)
        readonly Dictionary<HommeDeMain, (bool saute, float jusqua)> reflexes = new Dictionary<HommeDeMain, (bool, float)>();
        public bool EstPortier(HommeDeMain h) => h == portier;
        // Avec une arme : l'autre pick-up du même groupe.
        public GuetHill Binome { get; set; }
        // Avec une arme : quelqu'un de ce groupe est encore debout (leur pick-up se pousse moins vite).
        public bool SeDefend => mission && mission.AvecArme && (!Hors || (Binome && !Binome.Hors));
        bool Hors => EtapeEnCours == Etape.Battu || EtapeEnCours == Etape.EnPanne;
        Vector3 lieuArret;
        const float CourseHill = 6.5f, PorteeAccroche = 1.5f;
        static readonly RaycastHit[] touches = new RaycastHit[32];

        static Vector3 Plat(Vector3 v) { v.y = 0f; return v; }
        VehiculeAMoteur Proie => mission.PickUp;
        // Ce qu'ils cherchent : le pick-up du joueur, ou lui s'il est descendu et s'en éloigne.
        Vector3 Cible => mission.AuVolant ? Proie.transform.position : mission.Joueur.transform.position;

        public string Etat
        {
            get
            {
                string s = EtapeEnCours switch
                {
                    Etape.Guette => Soupcon > 0.02f ? $"guettent : te reconnaissent à {Soupcon * 100f:0} %" : "guettent",
                    Etape.Barre => vuAuBarrage ? "barrent la route, ils t'ont vu" : "barrent la route",
                    Etape.Tourne => Soupcon > 0.02f ? $"roulent : te reconnaissent à {Soupcon * 100f:0} %" : pilote.Etat.Replace("roule", "roulent"),
                    Etape.Embarque => "courent à leur pick-up",
                    Etape.Poursuit => "te poursuivent : " + pilote.Etat + (Voit ? "" : $" (te perdent dans {Mathf.Max(0f, reglages.secondesSansTeVoir - (Time.time - dernierVu)):0} s)"),
                    Etape.Affronte when mission.AvecArme => "te tirent dessus",
                    Etape.Affronte => tientDepuis >= 0f ? "tiennent ta portière" : mission.AuVolant ? "courent à ta portière" : "à pied, sur toi",
                    Etape.Rentre => "abandonnent et rentrent",
                    Etape.Battu => "à terre tous les deux",
                    Etape.EnPanne => "n'ont plus de conducteur",
                    _ => "arrêtés",
                };
                return s + $" ; à {Distance:0} m";
            }
        }

        void Dire(string quoi) => LivraisonProtegee.Noter($"{name} : {quoi}");

        // ───── La mise en place ─────

        public void Preparer(LivraisonProtegee m, ReglagesLivraison r, Transform place)
        {
            mission = m;
            reglages = r;
            retour = place.position;
            pilote = PiloteTraqueHill.De(pickUp);
            pilote.Proie = Proie;
            pilote.Piste = m.Piste;
            pilote.LongueurConvoi = m.LongueurConvoi;
            pilote.Remorque = m.CaisseRemorque;
            pilote.Reglages = r;
            pilote.Dire = Dire;
            pickUp.FacteurMoteur = r.moteurHill;
            pickUp.HorsService = "C'est le pick-up des Hill";
            PareChocs.De(pickUp);
            Sieges();
            for (int i = 0; i < hommes.Length; i++)
            {
                hommes[i].transform.SetParent(transform, true);
                Vector3 p = Debout(i);
                hommes[i].Corps.Teleporter(p, pickUp.transform.forward);
                Traversable(hommes[i]);
                var h = hommes[i];
                Vie.De(h).Touche += (degats, qui) => { if (h && h.Assis && pilote) pilote.LacherLaRemorque(); };   // (une balle : il laisse la remorque)
            }
        }

        Vector3 Debout(int i) => AuSol(pickUp.transform.TransformPoint(debout[i % debout.Length]));
        static Vector3 AuSol(Vector3 p) { p.y = TrajetVoiture.HauteurSol(p, p.y); return p; }

        void Sieges()
        {
            Transform volant = null;
            foreach (var t in pickUp.GetComponentsInChildren<Transform>(true)) if (t.name == "SteeringWheel") { volant = t; break; }
            Vector3 v = volant ? pickUp.transform.InverseTransformPoint(volant.position) : new Vector3(-0.45f, 1.2f, 0.6f);
            var sol = pickUp.GetComponent<RouesAuSol>();
            Transform Repere(string nom, Vector3 local)
            {
                var t = new GameObject(nom).transform;
                t.SetParent(sol && sol.Modele ? sol.Modele : pickUp.transform, false);
                t.SetPositionAndRotation(pickUp.transform.TransformPoint(local), pickUp.transform.rotation);
                return t;
            }
            assiseConducteur = PassagerVehicule.AvecPlancher(Repere("Assise conducteur", v + PassagerVehicule.BassinDepuisVolant));
            mainGauche = Repere("Main gauche", v + Vector3.left * 0.18f);
            mainDroite = Repere("Main droite", v + Vector3.right * 0.18f);
            assisePassager = PassagerVehicule.AvecPlancher(Repere("Assise passager", new Vector3(-v.x, v.y, v.z) + PassagerVehicule.BassinDepuisVolant));
        }

        // Fini (livré ou perdu) : plus personne ne bouge, sauf ce que la scène de la poubelle leur demande.
        public void Figer()
        {
            StopAllCoroutines();
            Desarmer();
            EtapeEnCours = Etape.Fige;
            if (pilote) pilote.Donner(PiloteTraqueHill.Consigne.Arret);
        }

        void Desarmer() { if (mission.AvecArme) foreach (var h in hommes) if (h) TireurHill.De(h, mission).Finir(); }

        // Les hommes encore debout de ce groupe, sortis du pick-up.
        public List<HommeDeMain> Valides()
        {
            var liste = new List<HommeDeMain>();
            foreach (var h in hommes) if (h && !h.AuSol) { Sortir(h); liste.Add(h); }
            return liste;
        }

        public void Retirer()
        {
            foreach (var h in hommes) if (h) Destroy(h.gameObject);   // (à pied, ils ne sont plus sous le groupe)
            Destroy(gameObject);
        }

        // ───── Chaque image ─────

        void Update()
        {
            if (!mission || EtapeEnCours == Etape.Fige || Time.deltaTime <= 0f) return;
            Distance = Plat(Cible - pickUp.transform.position).magnitude;
            if (Time.time >= prochainRegard)
            {
                prochainRegard = Time.time + 0.15f;
                Voit = Distance < (EnChasse ? 95f : reglages.porteeVue) && (EtapeEnCours != Etape.Tourne || TourneeHill.DansLeurVue(pickUp.transform.position, pickUp.transform.forward, Cible)) && VueLibre();
                if (Voit) dernierVu = Time.time;
            }
            if (Binome && Binome.Voit && EnChasse) dernierVu = Time.time;   // (ils se parlent)
            pilote.VoitLaProie = Voit;
            if (EtapeEnCours != Etape.Battu && TousATerre) { StopAllCoroutines(); Lacher(); Battre(); }
            if (ConducteurMort && !Hors) TomberEnPanne();
            foreach (var h in hommes) Esquiver(h);
            // (descendu et loin de son pick-up : ils viennent vers lui)
            pilote.ProieAPied = !mission.AuVolant && Plat(mission.Joueur.transform.position - Proie.transform.position).magnitude > 6f ? mission.Joueur.transform : null;

            switch (EtapeEnCours)
            {
                case Etape.Guette: Guetter(); break;
                case Etape.Barre: Attendre(); break;
                case Etape.Tourne: Tourner(); break;
                case Etape.Poursuit: Poursuivre(); break;
                case Etape.Affronte: Affronter(); break;
                case Etape.Rentre: Rentrer(); break;
                case Etape.EnPanne: ResterLa(); break;
            }
        }

        bool TousATerre { get { foreach (var h in hommes) if (h && !h.AuSol) return false; return true; } }

        // Rien de fixe (une haie, une maison) entre eux et lui ; un véhicule ou quelqu'un ne cache pas.
        bool VueLibre()
        {
            Vector3 de = pickUp.transform.position + Vector3.up * 1.7f, vers = Cible + Vector3.up * 1.5f - de;
            int n = Physics.RaycastNonAlloc(de, vers.normalized, touches, vers.magnitude, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var c = touches[i].collider;
                if (c is CharacterController || c.GetComponentInParent<Vehicule>() || c.GetComponentInParent<Remorque>() || c.GetComponentInParent<HommeDeMain>() || c.GetComponentInParent<Animal>()) continue;
                return false;
            }
            return true;
        }

        // ───── Ils barrent la route ─────

        bool vuAuBarrage;
        float auPlusPres, vuDepuis;
        public bool Rencontre => vuAuBarrage;

        // « sens » : celui du joueur. « cote » : la moitié de la route que ce pick-up ferme (1 : à sa droite).
        public void Barrer(Vector3 milieu, Vector3 sens, float cote)
        {
            StopAllCoroutines();
            EtapeEnCours = Etape.Barre;
            roule = second = vuAuBarrage = false;
            Soupcon = arretDepuis = 0f;
            auPlusPres = 999f;
            pilote.Meneur = null;
            pilote.Donner(PiloteTraqueHill.Consigne.Arret);
            pilote.FreinAMain = true;
            Vector3 droite = new Vector3(sens.z, 0f, -sens.x);
            // (3 m : plus écartés, on file entre les deux à 47 km/h ; mesuré, banc.exe barrage chocs)
            Poser(milieu + droite * (cote * 3f), -droite * (cote * 0.97f) - sens * 0.22f);
            retour = pickUp.transform.position;
            for (int i = 0; i < hommes.Length; i++)
            {
                if (hommes[i].AuSol) continue;
                Sortir(hommes[i]);
                hommes[i].Corps.Teleporter(AuSol(milieu + droite * (cote * (i == 0 ? 5.6f : 4f)) + sens * 2.7f), -sens);
            }
        }

        // Il arrive : ils l'attendent de pied ferme.
        void Remarquer()
        {
            if (vuAuBarrage) return;
            vuAuBarrage = true;
            vuDepuis = Time.time;
            Soupcon = 1f;
            Dire($"barrent la route, ils l'ont vu à {Distance:0} m");
            mission.BarrageVu();
            if (Binome) Binome.Alerter();
        }

        void Attendre()
        {
            if (mission.AlAbri) return;
            bool percute = Time.time - PareChocs.De(pickUp).DernierCoup < 0.3f;
            bool coupDeFeu = mission.AvecArme && Time.time - Pistolet.DernierTir < 0.3f && Plat(Pistolet.OuDernierTir - pickUp.transform.position).magnitude < 90f;
            if (!vuAuBarrage)
            {
                // (tout près, ils l'entendent : passer derrière la haie ne suffit pas)
                float temps = Mathf.Lerp(reglages.tempsPourVoir.x, reglages.tempsPourVoir.y, Distance / Mathf.Max(1f, reglages.porteeVue));
                Soupcon = Mathf.Clamp01(Soupcon + Time.deltaTime * (Voit || Distance < 40f ? 1f / Mathf.Max(0.05f, temps) : -0.4f));
                if (Soupcon < 1f && !percute && !coupDeFeu) return;
                Remarquer();
            }
            if (Time.time >= prochainTour)
            {
                prochainTour = Time.time + 0.3f;
                foreach (var h in hommes) if (!h.AuSol && !h.Pris && !h.Assis) h.Regarder(Cible);
            }
            auPlusPres = Mathf.Min(auPlusPres, Distance);
            // arrêté devant eux, ou dans leurs portières : ils y vont
            arretDepuis = Arrete && Distance < Portee ? arretDepuis + Time.deltaTime : 0f;
            // avec une arme : ils ripostent dès qu'il est à portée, sans attendre qu'il s'arrête
            if (percute || arretDepuis > 0.4f || coupDeFeu || (mission.AvecArme && Distance < PorteeBarrage)) { Descendre(); return; }
            // il fait demi-tour, il est passé, ou il attend plus loin : ils viennent le chercher
            if (Distance > auPlusPres + 14f || (Distance > 25f && Time.time - vuDepuis > 8f)) Quitter();
        }

        void Quitter()
        {
            if (EtapeEnCours != Etape.Barre) return;
            Dire("quittent le barrage");
            StartCoroutine(Embarquer());
            if (Binome) Binome.Quitter();
        }

        // ───── Ils roulent ─────

        TourneeHill tournee;
        public bool Second => second;
        bool venait, sEnVa;
        bool roule, second;   // il fait des tournées ; il suit le premier pick-up de son groupe
        float prochainRappel;
        static readonly List<Vector3> suite = new List<Vector3>();

        // « leSecond » : derrière son binôme.
        public void PartirEnTournee(Vector3 p, Vector3 sens, bool leSecond)
        {
            roule = true;
            second = leSecond;
            Poser(p, sens);
            AsseoirTous();
            CommencerATourner();
        }

        void CommencerATourner()
        {
            EtapeEnCours = Etape.Tourne;
            Soupcon = 0f;
            tournee = null;
            venait = sEnVa = false;
            prochainRappel = 0f;
            pilote.Meneur = null;
            pilote.Donner(PiloteTraqueHill.Consigne.Arret);   // (l'ancien trajet est oublié)
        }

        void Tourner()
        {
            if (Reconnaitre()) return;
            if (second && Binome && Binome.EtapeEnCours == Etape.Tourne)
            {
                // derrière l'autre ; perdu de vue, il le rejoint par la route
                tournee = null;
                // (l'autre part seul en renfort : celui-là reste au loin)
                if (mission.Renfort == Binome)
                {
                    if (sEnVa) return;
                    sEnVa = true;
                    pilote.Meneur = null;
                    pilote.Suivre(mission.Carte.Itineraire(pickUp.transform.position, mission.Carte.AuLoin(Cible)), true, CarteLivraison.VitessePresse);
                    return;
                }
                sEnVa = false;
                bool pres = Plat(Binome.pickUp.transform.position - pickUp.transform.position).magnitude < 40f;
                pilote.Meneur = pres ? Binome.pilote : null;
                if (Time.time < prochainRappel) return;
                prochainRappel = Time.time + 3f;
                pilote.Suivre(mission.Carte.Itineraire(pickUp.transform.position, Binome.pickUp.transform.position), true, CarteLivraison.VitessePresse * 1.15f);
                return;
            }
            pilote.Meneur = null;
            // John se bat à l'arrêt : celui qui venait, ou qui passe par là, s'en va
            if (!mission.CombatArrete) sEnVa = false;
            else if (!sEnVa && mission.Renfort != this && (venait || Distance < 250f))
            {
                sEnVa = true;
                tournee = null;
                pilote.Suivre(mission.Carte.Itineraire(pickUp.transform.position, mission.Carte.AuLoin(Cible)), true, CarteLivraison.VitessePresse);
                Dire($"ne vient plus (John se bat à l'arrêt), à {Distance:0} m");
            }
            venait = mission.Rabatteur == this || mission.Renfort == this;
            if (mission.Renfort == this) sEnVa = false;
            if (sEnVa) return;
            if (venait)
            {
                // personne ne l'a encore vu : celui-là vient lui couper la route
                tournee = null;
                if (Time.time < prochainRappel) return;
                prochainRappel = Time.time + 1f;
                pilote.Suivre(mission.CheminPourLeCouper(pickUp.transform.position), true, CarteLivraison.VitessePresse);
                return;
            }
            if (tournee == null)
            {
                tournee = mission.Carte.NouvelleTournee(pickUp.transform.position, pickUp.transform.forward, () => Cible, reglages.surTonChemin);
                pilote.Donner(PiloteTraqueHill.Consigne.Arret);
            }
            if (pilote.Ordre == PiloteTraqueHill.Consigne.Route && pilote.PointsQuiRestent > 2) return;
            suite.Clear();
            tournee.Suite(Tournees(), Time.time, suite);
            pilote.Continuer(suite);
        }

        IEnumerable<TourneeHill> Tournees() { foreach (var g in mission.Groupes) if (g && g != this && g.EtapeEnCours == Etape.Tourne) yield return g.tournee; }

        void Guetter()
        {
            if (Reconnaitre() || Time.time < prochainTour) return;
            prochainTour = Time.time + (Soupcon > 0.2f ? 0.3f : Random.Range(2.5f, 5f));
            foreach (var h in hommes)
            {
                if (h.AuSol || h.Pris || h.Assis) continue;
                h.Regarder(Soupcon > 0.2f ? Cible : h.transform.position + Quaternion.Euler(0f, Random.Range(-70f, 70f), 0f) * pickUp.transform.forward * 5f);
            }
        }

        // Peu à peu, ils voient que c'est lui. Vrai : ils viennent de partir après lui.
        bool Reconnaitre()
        {
            float temps = Mathf.Lerp(reglages.tempsPourVoir.x, reglages.tempsPourVoir.y, Distance / Mathf.Max(1f, reglages.porteeVue));
            bool lui = Voit && !mission.AlAbri && Time.time > distraitsJusqua;
            Soupcon = Mathf.Clamp01(Soupcon + Time.deltaTime * (lui ? 1f / Mathf.Max(0.05f, temps) : -0.4f));
            // (il leur rentre dedans : pas besoin de le reconnaître)
            // (avec une arme : il leur tire dessus de loin)
            // (John se bat à l'arrêt : ceux qui roulent n'accourent pas au bruit, il faut qu'ils le voient)
            bool coupDeFeu = mission.AvecArme && !(mission.CombatArrete && EtapeEnCours == Etape.Tourne) && Time.time - Pistolet.DernierTir < 0.3f && Plat(Pistolet.OuDernierTir - pickUp.transform.position).magnitude < 90f;
            // (en roulant, ils peuvent frotter une haie : seulement s'il est là)
            bool percute = !mission.AlAbri && Time.time - PareChocs.De(pickUp).DernierCoup < 0.3f && (EtapeEnCours != Etape.Tourne || Distance < 16f);
            if (Soupcon < 1f && !coupDeFeu && !percute) return false;
            Alerter();
            return true;
        }

        public void Alerter()
        {
            if (EtapeEnCours == Etape.Barre) { Remarquer(); return; }
            if (EtapeEnCours != Etape.Guette && EtapeEnCours != Etape.Rentre && EtapeEnCours != Etape.Tourne) return;
            bool assis = EtapeEnCours != Etape.Guette;
            Soupcon = 1f;
            Dire($"l'ont vu, à {Distance:0} m");
            if (assis) Partir();
            else StartCoroutine(Embarquer());
            if (Binome && mission.Renfort != this) Binome.Alerter();   // (en renfort, il vient seul)
        }

        // (la fenêtre d'essai) D'un coup là, assis dans leur pick-up, à ses trousses.
        public void ApparaitreDerriere(Vector3 p, Vector3 sens)
        {
            StopAllCoroutines();
            Poser(p, sens);
            AsseoirTous();
            Soupcon = 1f;
            Partir();
        }

        void Poser(Vector3 p, Vector3 sens)
        {
            p.y = TrajetVoiture.HauteurSol(p, p.y) + 0.03f;
            if (pickUp.Corps) pickUp.Corps.enabled = false;
            pickUp.transform.SetPositionAndRotation(p, Quaternion.LookRotation(Plat(sens)));
            if (pickUp.Corps) pickUp.Corps.enabled = true;
            pickUp.Arreter();
            PareChocs.De(pickUp).Calmer();
        }

        void AsseoirTous()
        {
            for (int i = 0; i < hommes.Length; i++)
                if (!hommes[i].AuSol && !hommes[i].Assis) hommes[i].Asseoir(pickUp.transform, i == 0 ? assiseConducteur : assisePassager, i == 0 ? mainGauche : null, i == 0 ? mainDroite : null);
        }

        // (la fenêtre d'essai) Debout là, en plein milieu, à regarder ailleurs pendant « secondes ».
        public void PosterLa(Vector3 p, Vector3 sens, float secondes)
        {
            Poser(p, sens);
            pilote.FreinAMain = false;
            if (EtapeEnCours == Etape.Tourne || EtapeEnCours == Etape.Barre)
            {
                EtapeEnCours = Etape.Guette;
                pilote.Meneur = null;
                pilote.Donner(PiloteTraqueHill.Consigne.Arret);
                foreach (var h in hommes) Sortir(h);
            }
            for (int i = 0; i < hommes.Length; i++)
                if (!hommes[i].AuSol && !hommes[i].Assis) hommes[i].Corps.Teleporter(Debout(i), pickUp.transform.forward);
            Soupcon = 0f;
            distraitsJusqua = Time.time + secondes;
        }
        float distraitsJusqua = -1f;

        // Chacun court à sa portière et monte. Le conducteur à terre : l'autre prend le volant.
        IEnumerator Embarquer()
        {
            EtapeEnCours = Etape.Embarque;
            Desarmer();
            pilote.Donner(PiloteTraqueHill.Consigne.Arret);
            bool volant = true;
            var montent = new List<Coroutine>();
            foreach (var h in hommes)
            {
                if (h.AuSol) continue;
                CombattantPnj.De(h.transform).Cesser("il est reparti");
                montent.Add(StartCoroutine(Monter(h, volant)));
                volant = false;
            }
            if (montent.Count == 0) { Battre(); yield break; }
            foreach (var m in montent) yield return m;
            bool conduit = false;
            foreach (var h in hommes) conduit |= h.Assis && !h.AuSol;
            if (!conduit) { Battre(); yield break; }
            Partir();
        }

        IEnumerator Monter(HommeDeMain h, bool auVolant)
        {
            if (h.Assis) yield break;
            float cote = auVolant ? -1f : 1f;
            Vector3 portiere = AuSol(pickUp.transform.TransformPoint(new Vector3(cote * 1.55f, 0f, 0.4f)));
            float limite = Time.time + 6f;
            // (autour des voitures : tout droit, il traverserait le capot)
            var chemin = mission.Hommes.Autour(h.transform.position, portiere);
            if (chemin.Count > 1)
            {
                h.Suivre(chemin, true);
                while (!h.AuSol && !h.Corps.CheminFini && Time.time < limite) yield return null;
            }
            yield return h.Aller(portiere, () => h.AuSol || Time.time > limite, true, Plat(h.transform.position - portiere).magnitude < 4f);
            if (h.AuSol) yield break;
            yield return new WaitForSeconds(0.25f);
            if (!h.AuSol) h.Asseoir(pickUp.transform, auVolant ? assiseConducteur : assisePassager, auVolant ? mainGauche : null, auVolant ? mainDroite : null);
        }

        void Partir()
        {
            EtapeEnCours = Etape.Poursuit;
            ARenonce = false;
            pilote.FreinAMain = false;
            pilote.Meneur = null;
            dernierVu = Time.time;
            arretDepuis = 0f;
            Role(PiloteTraqueHill.Consigne.Barrer);
            Dire("poursuite");
        }

        // Ils ne le voient plus depuis trop longtemps.
        bool Perdu()
        {
            if (Time.time - dernierVu < reglages.secondesSansTeVoir) return false;
            Abandonner("ils ne le voient plus");
            return true;
        }

        // Il est arrivé : un temps pour comprendre (pas tous ensemble), puis demi-tour, et ils s'en vont loin de lui.
        public bool ARenonce { get; private set; }
        float partA = -1f;
        void Renoncer()
        {
            Dire("il est à l'abri : ils s'en vont");
            ARenonce = true;
            EtapeEnCours = Etape.Rentre;
            Soupcon = revuDepuis = 0f;
            partA = Time.time + Random.Range(0.5f, 3f);
            pilote.FreinAMain = false;
            pilote.Meneur = null;
            pilote.Donner(PiloteTraqueHill.Consigne.Arret);
        }

        // À pied, sans voiture : il s'en va par la route.
        readonly HashSet<HommeDeMain> partis = new HashSet<HommeDeMain>();
        void PartirAPied(HommeDeMain h)
        {
            TireurHill.De(h, mission).Finir();
            if (partis.Add(h)) h.Suivre(mission.Carte.Itineraire(h.transform.position, mission.Carte.AuLoin(Cible)), true);
        }

        // Qui passe devant, qui reste sur le côté : la mission le décide (LivraisonProtegee).
        public void Role(PiloteTraqueHill.Consigne role)
        {
            if (EtapeEnCours == Etape.Poursuit) pilote.Donner(role);
        }

        // (il pousse un pick-up au pas : c'est arrêté aussi)
        bool Arrete => !mission.AuVolant || Mathf.Abs(Proie.Vitesse) < (mission.PousseUnHill ? 3.6f : 1.3f);
        // D'où ils descendent pour lui. (avec une arme, celui de derrière laisse la place de la rampe ; à pied, ils s'arrêtent de plus loin)
        float Portee => mission.AvecArme ? (mission.AuVolant ? mission.LongueurConvoi + 14f : 32f) : mission.AuVolant ? mission.LongueurConvoi + 9f : 13f;

        void Poursuivre()
        {
            if (mission.AlAbri) { Renoncer(); return; }
            if (Perdu()) return;
            if (mission.AvecArme) foreach (var h in hommes) if (h.Assis && !h.AuSol && pickUp.transform.InverseTransformPoint(h.transform.position).x > 0f) TirPassager.De(h, mission, false).Couvrir(pickUp);
            bool pres = Distance < Portee && Mathf.Abs(pickUp.Vitesse) < 3f;
            arretDepuis = Arrete && pres ? arretDepuis + Time.deltaTime : 0f;
            if (arretDepuis >= reglages.tempsArrete) Descendre();
        }

        void Descendre()
        {
            bool barrage = EtapeEnCours == Etape.Barre;
            EtapeEnCours = Etape.Affronte;
            pilote.Donner(PiloteTraqueHill.Consigne.Arret);
            prochainOrdre.Clear();
            sortiA = mission.AuVolant ? -1f : Time.time;
            portier = null;
            tientDepuis = -1f;
            lieuArret = Cible;
            deBarrage = barrage;
            plusPres = float.MaxValue;
            horsPortee = 0f;
            if (barrage && mission.AvecArme) foreach (var h in hommes) if (!h.AuSol) TireurHill.De(h, mission).Presser(RiposteBarrage);
            foreach (var h in hommes) { Sortir(h); if (!h.AuSol) h.Corps.AllureCourse = CourseHill; }
            Dire(barrage && mission.AvecArme ? $"à l'abri, ils ripostent, à {Distance:0} m" : mission.AuVolant ? "ils l'ont arrêté, ils descendent" : "ils descendent, il est à pied");
            if (barrage && Binome && Binome.EtapeEnCours == Etape.Barre) Binome.Descendre();
        }

        void Sortir(HommeDeMain h)
        {
            if (!h || !h.Assis || h.AuSol) return;   // (mort sur son siège, il y reste)
            float cote = pickUp.transform.InverseTransformPoint(h.transform.position).x < 0f ? -1f : 1f;
            Vector3 dehors = pickUp.transform.TransformPoint(new Vector3(cote * 1.6f, 0f, 0.3f));
            if (mission.Hommes && !mission.Hommes.Libre(dehors)) dehors = mission.Hommes.Dehors(dehors);   // (une voiture est collée à sa portière)
            h.SeLever(AuSol(dehors), pickUp.transform.right * cote);
            Traversable(h);
        }

        // Un pick-up ne bute pas sur eux comme sur un mur : il les écarte ou les renverse (HommesEtVoitures).
        void Traversable(HommeDeMain h)
        {
            foreach (var c in h.GetComponentsInChildren<Collider>())
            {
                if (Proie.Corps) Physics.IgnoreCollision(c, Proie.Corps, true);
                if (pickUp.Corps) Physics.IgnoreCollision(c, pickUp.Corps, true);
                foreach (var g in mission.Groupes) if (g && g.pickUp.Corps) Physics.IgnoreCollision(c, g.pickUp.Corps, true);
                foreach (var e in mission.Escorte) if (e && e.PickUp.Corps) Physics.IgnoreCollision(c, e.PickUp.Corps, true);
            }
        }

        // Le joueur leur fonce dessus : parfois un saut de côté ; le plus souvent, pas le temps (ReglagesLivraison.chanceEsquive).
        void Esquiver(HommeDeMain h)
        {
            if (!mission.AuVolant || h.Assis || h.AuSol || Mathf.Abs(Proie.Vitesse) < 3f || (h == portier && tientDepuis >= 0f)) return;
            if (prochainOrdre.TryGetValue(h, out float quand) && Time.time < quand) return;
            Vector3 ici = Proie.transform.InverseTransformPoint(h.transform.position);
            float sens = Mathf.Sign(Proie.Vitesse), devant = ici.z * sens;
            if (devant < 0f || devant > 3f + Mathf.Abs(Proie.Vitesse) * 0.7f || Mathf.Abs(ici.x) > 1.7f) return;
            if (!reflexes.TryGetValue(h, out var r) || Time.time > r.jusqua) reflexes[h] = r = (Random.value < reglages.chanceEsquive, Time.time + 2.5f);
            if (!r.saute) return;
            prochainOrdre[h] = Time.time + 0.9f;
            h.Ordonner(Proie.transform.TransformPoint(new Vector3(ici.x < 0f ? -3.2f : 3.2f, 0f, ici.z + sens * 0.5f)), true, true);
        }

        const float PorteeBarrage = 48f, RiposteBarrage = 0.8f;   // m ; s avant leurs premiers tirs
        bool deBarrage;
        float plusPres, horsPortee;

        // Il a une arme : chacun à l'abri, et ils tirent.
        void Fusiller()
        {
            if (mission.AlAbri && (mission.AuVolant || mission.Finie)) { StartCoroutine(Embarquer()); return; }   // (puis Renoncer)
            float loin = float.MaxValue;
            foreach (var h in hommes) if (!h.AuSol) loin = Mathf.Min(loin, Plat(Cible - h.transform.position).magnitude);
            // au barrage, il arrivait en roulant : il ne « repart » que s'il s'éloigne ; de loin, ils tiennent un moment, puis viennent le chercher
            plusPres = Mathf.Min(plusPres, loin);
            horsPortee = loin > 50f && loin < 1000f ? horsPortee + Time.deltaTime : 0f;
            bool roule = mission.AuVolant && Mathf.Abs(Proie.Vitesse) > 3f && (deBarrage ? loin > 18f && loin > plusPres + 14f : Plat(Cible - lieuArret).magnitude > 12f);
            if (roule || horsPortee > (deBarrage ? 5f : 0f))
            {
                Dire("il repart : ils remontent");
                StartCoroutine(Embarquer());
                return;
            }
            foreach (var h in hommes) if (!h.AuSol && !h.Assis) TireurHill.De(h, mission).Combattre();
        }

        void Affronter()
        {
            if (mission.AvecArme) { Fusiller(); return; }
            // il est en train d'être sorti de force : l'autre regarde
            if (mission.EstArrache) { foreach (var h in hommes) if (!h.AuSol && !h.Pris) h.Regarder(mission.Joueur.transform.position); return; }
            if (mission.AlAbri && (mission.AuVolant || mission.Finie)) { Lacher(); StartCoroutine(Embarquer()); return; }
            // il a filé
            float loin = float.MaxValue;
            foreach (var h in hommes) if (!h.AuSol) loin = Mathf.Min(loin, Plat(Cible - h.transform.position).magnitude);
            if (tientDepuis < 0f && ((mission.AuVolant && Mathf.Abs(Proie.Vitesse) > 3f && loin > 9f) || loin > 26f))
            {
                Dire("il repart : ils remontent");
                portier = null;
                StartCoroutine(Embarquer());
                return;
            }
            if (mission.AuVolant)
            {
                sortiA = -1f;
                foreach (var h in hommes) if (h.EnBagarre && !h.AuSol) CombattantPnj.De(h.transform).Cesser("il est remonté dans son pick-up");
                SortirLeJoueur();
                return;
            }
            if (tientDepuis >= 0f) Lacher();   // (descendu tout seul)
            if (sortiA < 0f) sortiA = Time.time;
            // celui qui l'a sorti frappe le premier
            var premier = portier && !portier.AuSol ? portier : null;
            foreach (var h in hommes) if (!premier && !h.AuSol) premier = h;
            foreach (var h in hommes) if (!h.AuSol) Frapper(h, h == premier);
        }

        // ───── La portière ─────

        // Leur pick-up est collé à cette portière : on ne peut pas l'ouvrir.
        bool Encombree(float cote)
        {
            Vector3 p = Proie.transform.TransformPoint(new Vector3(cote * 1.8f, 0f, 0.5f));
            foreach (var g in mission.Groupes) if (g && PareChocs.De(g.PickUp).Boite.Contient(new Vector2(p.x, p.z))) return true;
            return false;
        }

        Vector3 Portiere(float cote) => AuSol(Proie.transform.TransformPoint(new Vector3(cote * 1.75f, 0f, 0.55f)));

        void SortirLeJoueur()
        {
            if (!portier || portier.AuSol)
            {
                Lacher();
                cotePortiere = Encombree(-1f) && !Encombree(1f) ? 1f : -1f;
                float mieux = float.MaxValue;
                foreach (var h in hommes)
                {
                    if (h.AuSol) continue;
                    float d = Plat(h.transform.position - Portiere(cotePortiere)).magnitude;
                    if (d < mieux) { mieux = d; portier = h; }
                }
            }
            // l'autre va de l'autre côté
            foreach (var h in hommes)
            {
                if (h == portier || h.AuSol) continue;
                Vector3 la = AuSol(Proie.transform.TransformPoint(new Vector3(-cotePortiere * 2.4f, 0f, 0.55f)));   // (hors du passage de la remorque)
                float loin = Plat(la - h.transform.position).magnitude;
                if (loin > 0.9f) Ordonner(h, la, loin); else h.Regarder(Proie.transform.position);
            }
            Vector3 place = Portiere(cotePortiere);
            if (tientDepuis < 0f)
            {
                float reste = Plat(place - portier.transform.position).magnitude;
                if (reste > PorteeAccroche) { Ordonner(portier, place, reste); return; }
                if (Mathf.Abs(Proie.Vitesse) > reglages.vitesseSecouer) return;
                tientDepuis = Time.time;
                portiere = PortiereDe(cotePortiere);
                if (portiere && !portiere.Ouverte) portiere.Ouvrir();
                mission.Secouer(Proie.transform.right * (cotePortiere * 2f));
                Dire(cotePortiere < 0f ? "l'un d'eux ouvre sa portière" : "l'un d'eux ouvre la portière passager");
            }
            // accroché : il suit le pick-up
            portier.Corps.Arreter();
            portier.transform.position = Vector3.MoveTowards(portier.transform.position, place, (5f + Mathf.Abs(Proie.Vitesse)) * Time.deltaTime);
            portier.Regarder(Proie.transform.position);
            if (Mathf.Abs(Proie.Vitesse) > reglages.vitesseSecouer)
            {
                Dire($"il l'a secoué : lâché à {Mathf.Abs(Proie.Vitesse) * 3.6f:0} km/h");
                prochainOrdre[portier] = Time.time + 0.8f;
                Lacher();
                // (il s'écarte : la remorque arrive derrière)
                if (!portier.Pris) portier.Ordonner(Proie.transform.TransformPoint(new Vector3(cotePortiere * 3.3f, 0f, 0.4f)), true, true);
                portier = null;
                return;
            }
            if (Time.time > prochaineSecousse)
            {
                prochaineSecousse = Time.time + 0.32f;
                mission.Secouer(Proie.transform.right * (cotePortiere * Random.Range(1.2f, 2.2f)));   // (il tire dessus)
            }
            if (Time.time - tientDepuis < reglages.secondesPortiere) return;
            Dire("ils le sortent de son pick-up");
            tientDepuis = -1f;
            portiere = null;
            mission.SortirDuVehicule(portier, cotePortiere, () => sortiA = Time.time);
        }

        // La portière de ce côté (jamais le hayon).
        PieceOuvrante PortiereDe(float cote)
        {
            foreach (var p in Proie.GetComponentsInChildren<PieceOuvrante>(true))
                if (!p.PorteDuCoffre && !p.GetComponentInParent<Remorque>() && Proie.transform.InverseTransformPoint(p.transform.position).x * cote > 0.3f) return p;
            return null;
        }

        void Lacher()
        {
            if (tientDepuis >= 0f && portiere && portiere.Ouverte) portiere.FermerDoucement();
            tientDepuis = -1f;
            portiere = null;
        }

        void Ordonner(HommeDeMain h, Vector3 but, float reste)
        {
            if (h.Pris || (prochainOrdre.TryGetValue(h, out float quand) && Time.time < quand)) return;
            prochainOrdre[h] = Time.time + 0.6f;
            // une voiture en travers du chemin : il en fait le tour
            var chemin = mission.Hommes.Autour(h.transform.position, but);
            if (chemin.Count > 1) h.Suivre(chemin, true);
            else h.Ordonner(but, true, reste < 2f);
        }

        // L'un après l'autre : le deuxième s'y met après quelques secondes, ou quand le premier tombe.
        void Frapper(HommeDeMain h, bool premier)
        {
            if (h.EnBagarre) return;
            bool seul = true;
            foreach (var autre in hommes) if (autre != h && !autre.AuSol) seul = false;
            float attente = premier || seul ? 0.2f : reglages.attenteDuSecond;
            Vector3 lui = mission.Joueur.transform.position;
            float reste = Plat(lui - h.transform.position).magnitude;
            if (Time.time - sortiA >= attente && mission.HommesQuiFrappent < reglages.hommesEnsemble) { if (reste < 14f) h.SeBattre(mission.Joueur); else Ordonner(h, lui, reste); return; }
            if (reste > 3.5f) Ordonner(h, lui + Plat(h.transform.position - lui).normalized * 2.8f, reste);
            else h.Regarder(lui);
        }

        void Battre()
        {
            EtapeEnCours = Etape.Battu;
            pilote.Donner(ConducteurMort ? PiloteTraqueHill.Consigne.Derive : PiloteTraqueHill.Consigne.Arret);
            Dire("à terre tous les deux");
        }

        // ───── Leur conducteur est mort au volant ─────

        const float PresDeLaPanne = 45f;   // m : celui qui reste tire si John est là
        float panneDepuis;
        bool panneArretee;

        bool ConducteurMort
        {
            get
            {
                foreach (var h in hommes) if (h && h.Assis && h.AuSol && pickUp.transform.InverseTransformPoint(h.transform.position).x < 0f) return true;
                return false;
            }
        }

        void TomberEnPanne()
        {
            StopAllCoroutines();
            Lacher();
            portier = null;
            EtapeEnCours = Etape.EnPanne;
            Soupcon = 0f;
            panneDepuis = Time.time;
            panneArretee = false;
            pilote.FreinAMain = false;
            pilote.Meneur = null;
            pilote.Donner(PiloteTraqueHill.Consigne.Derive);
            Dire($"leur conducteur est mort au volant, à {pickUp.Vitesse * 3.6f:0} km/h : ils ne le poursuivent plus");
        }

        void ResterLa()
        {
            if (!panneArretee)
            {
                if (Time.time - panneDepuis < 0.8f || (Mathf.Abs(pickUp.Vitesse) > 0.8f && Time.time - panneDepuis < 9f)) return;
                panneArretee = true;
                foreach (var h in hommes) { Sortir(h); if (!h.AuSol) h.Corps.AllureCourse = CourseHill; }
            }
            foreach (var h in hommes)
            {
                if (h.AuSol || h.Assis) continue;
                if (mission.Finie) { PartirAPied(h); continue; }
                float loin = Plat(Cible - h.transform.position).magnitude;
                if (!mission.AvecArme) { if (!mission.AuVolant && loin < 14f) h.SeBattre(mission.Joueur); }
                else if (loin < PresDeLaPanne && !mission.AlAbri) TireurHill.De(h, mission).Combattre();
                else TireurHill.De(h, mission).Finir();
            }
        }

        // ───── Ils rentrent ─────

        void Abandonner(string pourquoi)
        {
            Dire($"abandonnent : {pourquoi}");
            if (roule) { CommencerATourner(); return; }   // (ils reprennent leur tournée, de là où ils sont)
            EtapeEnCours = Etape.Rentre;
            Soupcon = 0f;
            revuDepuis = 0f;
            pilote.Suivre(mission.Carte.Itineraire(pickUp.transform.position, retour));
        }

        void Rentrer()
        {
            // ils le revoient en chemin
            revuDepuis = Voit && !mission.AlAbri && Distance < reglages.porteeVue ? revuDepuis + Time.deltaTime : 0f;
            Soupcon = Mathf.Clamp01(revuDepuis / 1.2f);
            if (Soupcon >= 1f) { Alerter(); return; }
            if (ARenonce)
            {
                if (partA >= 0f)
                {
                    if (Time.time < partA) return;
                    partA = -1f;
                    pilote.Suivre(mission.Carte.Itineraire(pickUp.transform.position, mission.Carte.AuLoin(Cible)), true);
                }
                else if (pilote.Arrive) { ARenonce = false; CommencerATourner(); }
                return;
            }
            if (!pilote.Arrive || Mathf.Abs(pickUp.Vitesse) > 0.3f) return;
            foreach (var h in hommes) Sortir(h);
            for (int i = 0; i < hommes.Length; i++) if (!hommes[i].AuSol) hommes[i].Ordonner(Debout(i));
            EtapeEnCours = Etape.Guette;
            prochainTour = Time.time + 4f;
            Dire("de retour à leur poste");
        }
    }
}
