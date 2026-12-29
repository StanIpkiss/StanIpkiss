using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // UNE VOITURE À JOHN QUI L'ESCORTE (2026-12-27, Benjamin : « un homme de main qui est en voiture, par exemple ? Genre qui nous suit, tout qui nous
    // protège », « je sais pas combien on pourra se faire escorter, donc faut qu'on teste »). Un pick-up bleu, un conducteur et un tireur ; une ou deux.
    //  - ELLE SUIT, derrière la remorque (PiloteTraqueHill, Escorte) ; le tireur tire par sa fenêtre (TirPassager).
    //  - Un Hill poursuit John de près : elle lui fonce dedans, son moteur cale (Repartir, Carambolages) ; puis elle reprend sa place.
    //  - John DESCEND et ça tire : les deux descendent et se battent (TireurHill). Il remonte, ou il n'y a plus personne : ils remontent aussi. Tant qu'il est
    //    au volant, même arrêté, ils restent assis (2026-12-28, Benjamin : « ils descendent que quand je descends ») ; le tireur tire par sa fenêtre.
    //  - Leur vie à l'écran pendant toute la livraison, comme celle de l'homme assis à côté de lui (EcranHomme).
    //  - Le conducteur meurt au volant : la voiture dérive et s'arrête, elle est perdue pour cette livraison ; le tireur descend et se bat là.
    //  - DEVANT JOHN (2026-12-28, Benjamin : « mettre une voiture devant, une voiture derrière, ou alors qu'une voiture devant ») : PiloteDevant.
    //  - LA BOUCLE (LivraisonBoucle) : elle attend garée à la sortie du ranch (Attend) et part quand John passe ; en ville, elle le suit, se
    //    gare en face du quai le temps qu'il décharge, et rentre avec lui (Accompagner, SeRanger).
    //  - SANS BÊTES (2026-12-29) : « C'est prêt », puis il prend la route : elles le suivent pareil, où qu'il aille (LivraisonProtegee.AvecSesHommes, balade).
    //  - JOHN À PIED, SANS HILL (2026-12-29) : la voiture s'arrête, ils descendent et restent autour de lui (Garder, GardeDuCorps) ; il remonte, eux aussi.
    //  - QUI EST DEDANS : EquipeLivraison (la page « Livraison » du PC) : un conducteur, seul ou avec un passager ; un homme sans pistolet reste assis.
    // LivraisonProtegee la crée à chaque départ. Combien, la blessure grave pour eux : pas décidé. Rien à sauver.
    public class VoitureDEscorte : MonoBehaviour
    {
        enum Etape { Roule, Descendus, Remontent, EnPanne, Attend, Accompagne, AuRanch, Garde }

        const float Course = 6.5f, Arrete = 0.7f;   // m/s ; s

        public VehiculeAMoteur PickUp { get; private set; }
        public IReadOnlyList<HommeDeMain> Hommes => hommes;
        public PiloteTraqueHill Pilote { get; private set; }

        LivraisonProtegee mission;
        HommeDeMain[] hommes;
        Transform assiseConducteur, assisePassager, mainGauche, mainDroite;
        Etape etape = Etape.Roule;
        float arretDepuis, panneDepuis, calmeDepuis;
        int rang;
        // Sa place : devant John ; la combientième (0 : la première).
        public bool Devant { get; private set; }
        public int Rang => rang;
        // Garée au ranch, au complet : prête à partir avec lui.
        public bool Prete { get { if (etape != Etape.Attend) return false; foreach (var h in hommes) if (h.AuSol) return false; return true; } }

        static Vector3 Plat(Vector3 v) { v.y = 0f; return v; }
        static Vector3 AuSol(Vector3 p) { p.y = TrajetVoiture.HauteurSol(p, p.y); return p; }
        void Dire(string quoi) => LivraisonProtegee.Noter($"{name} : {quoi}");

        // « modele » : un groupe des Hill (leur pick-up, deux hommes) ; on lui prend sa voiture et ses hommes. « rang » : 0, juste derrière la remorque.
        public static VoitureDEscorte Creer(LivraisonProtegee m, GuetHill modele, int rang, bool devant)
        {
            Depart(m, rang, devant, out var p, out var tourne);
            var g = Instantiate(modele, p, tourne);   // (éteint, comme le modèle)
            var racine = g.gameObject;
            racine.name = rang == 0 ? "Escorte" : $"Escorte {rang + 1}";
            var e = racine.AddComponent<VoitureDEscorte>();
            e.mission = m;
            e.rang = rang;
            e.Devant = devant;
            if (m.Boucle) e.etape = Etape.Attend;
            e.PickUp = g.PickUp;
            e.hommes = new List<HommeDeMain>(g.Hommes).ToArray();
            DestroyImmediate(g);   // (plus rien d'un groupe des Hill)
            var bord = m.Equipe?.ABord(devant);
            if (bord != null && bord[1] == null)
            {
                DestroyImmediate(e.hommes[1].gameObject);
                e.hommes = new[] { e.hommes[0] };
            }
            // (sans le PC : la première du garage, la bleue)
            int modeleChoisi = m.Equipe != null ? m.Equipe.Modele(devant) : 0;
            PeintureVoiture.Peindre(e.PickUp.transform, EquipeLivraison.Garage[Mathf.Max(0, modeleChoisi)].couleur);
            racine.SetActive(true);
            for (int i = 0; i < e.hommes.Length; i++)
            {
                var h = e.hommes[i];
                h.name = $"{racine.name}, {(i == 0 ? "conducteur" : "tireur")}";
                h.AvecJohn = true;
                h.Corps.AllureCourse = Course;
                var apparence = h.GetComponentInChildren<ApparencePnj>();
                var fiche = bord?[i];
                if (fiche != null) fiche.Habiller(apparence);
                else if (apparence) apparence.Habiller(21 + rang * 2 + i);
                if (fiche == null) continue;
                h.name += $" ({fiche.nom})";
                fiche.Suivre(Vie.De(h));
                if (fiche.arme) continue;
                e.sansArme.Add(h);
                ArmePnj.De(h.transform).Desarme = true;
            }
            e.Preparer();
            return e;
        }

        const float DerriereRemorque = 9f, EntreElles = 8f;   // m, de milieu à milieu (PiloteTraqueHill.DerriereRemorque)
        static float Derriere(LivraisonProtegee m, int rang) => m.LongueurConvoi + DerriereRemorque + EntreElles * rang;
        // De combien elle peut être loin de lui sans être en retard.
        float SaPlace => Devant ? DevantJohn : Derriere(mission, rang);
        const float DevantJohn = 17f;

        // Où elle commence : au bord de la route, à la sortie du ranch (la boucle), sinon à sa place autour du convoi.
        public static void Depart(LivraisonProtegee m, int rang, bool devant, out Vector3 p, out Quaternion tourne)
        {
            if (m.Boucle)
            {
                m.Carte.PlaceDAttente(devant ? 0 : 1, out p, out var sens);
                tourne = Quaternion.LookRotation(sens);
            }
            else AutourDeJohn(m, rang, devant, out p, out tourne);
            p = AuSol(p) + Vector3.up * 0.03f;
        }

        static void AutourDeJohn(LivraisonProtegee m, int rang, bool devant, out Vector3 p, out Quaternion tourne)
        {
            Transform john = m.PickUp.transform;
            p = john.position + john.forward * (devant ? DevantJohn : -Derriere(m, rang));
            tourne = john.rotation;
        }

        void Preparer()
        {
            Pilote = PiloteTraqueHill.De(PickUp);
            Pilote.Escorte = true;
            Pilote.Proie = mission.PickUp;
            Pilote.Piste = mission.Piste;
            Pilote.Remorque = mission.CaisseRemorque;
            SaFile(false);
            Pilote.Reglages = mission.Reglages;
            Pilote.VoitLaProie = true;
            Pilote.Devant = Devant;
            Pilote.Carte = mission.Carte;
            Pilote.Dire = Dire;
            PickUp.HorsService = "C'est le pick-up de tes hommes";
            PareChocs.De(PickUp);
            assiseConducteur = PassagerVehicule.AssiseConducteur(PickUp, out mainGauche, out mainDroite);
            assisePassager = PassagerVehicule.Assise(PickUp);
            foreach (var h in hommes) h.transform.SetParent(transform, true);
            for (int i = 0; i < hommes.Length; i++) ecrans.Add(EcranHomme.Creer(Vie.De(hommes[i]), (mission.AvecHomme ? 1 : 0) + rang * 2 + i));
        }

        // Combien il y a entre John et elle quand elle suit (avec ou sans remorque). En ville, celle de devant suit la première : elle est déjà devant l'autre quand il repart.
        void SaFile(bool enVille) => Pilote.LongueurConvoi = mission.LongueurConvoi + EntreElles * (enVille ? Place : Devant ? 0 : rang);

        VoitureDEscorte CelleDeDevant
        {
            get
            {
                if (!Devant) foreach (var e in mission.Escorte) if (e && e.Devant && (e.etape == Etape.Roule || e.etape == Etape.Accompagne)) return e;
                return null;
            }
        }
        // Celle de derrière sait qui laisser passer ; l'autre, qui elle double.
        void SeConnaitre()
        {
            if (Devant) return;
            var d = CelleDeDevant;
            Pilote.LaissePasser = d && !d.garee ? d.Pilote : null;
            if (d) d.Pilote.Suiveuse = Pilote;
        }

        readonly HashSet<HommeDeMain> sansArme = new HashSet<HommeDeMain>();
        bool Arme(HommeDeMain h) => !sansArme.Contains(h);
        bool QuelquUnDArme { get { foreach (var h in hommes) if (!h.AuSol && Arme(h)) return true; return false; } }
        readonly List<EcranHomme> ecrans = new List<EcranHomme>();
        void OnDestroy() { foreach (var e in ecrans) if (e) Destroy(e.gameObject); }

        // Une image après Creer (leurs Start d'abord).
        public void Embarquer()
        {
            for (int i = 0; i < hommes.Length; i++) { Traversable(hommes[i]); Asseoir(hommes[i], i == 0); }
        }

        void Asseoir(HommeDeMain h, bool auVolant)
        {
            if (h.AuSol || h.Assis) return;
            TireurHill.De(h, mission, true).Finir();
            h.Asseoir(PickUp.transform, auVolant ? assiseConducteur : assisePassager, auVolant ? mainGauche : null, auVolant ? mainDroite : null);
        }

        // D'un coup à sa place autour du convoi (la fenêtre d'essai a déplacé John).
        public void Replacer()
        {
            if (etape == Etape.EnPanne) return;
            StopAllCoroutines();
            AutourDeJohn(mission, rang, Devant, out var p, out var tourne);
            if (PickUp.Corps) PickUp.Corps.enabled = false;
            PickUp.transform.SetPositionAndRotation(AuSol(p) + Vector3.up * 0.03f, tourne);
            if (PickUp.Corps) PickUp.Corps.enabled = true;
            PickUp.Arreter();
            PareChocs.De(PickUp).Calmer();
            Remplir();
        }

        public void Retirer()
        {
            foreach (var h in hommes) if (h) Destroy(h.gameObject);
            Destroy(gameObject);
        }

        // La partie est perdue : plus là, pour la scène de la poubelle.
        public void Cacher()
        {
            StopAllCoroutines();
            foreach (var h in hommes) if (h) h.gameObject.SetActive(false);
            gameObject.SetActive(false);
        }

        // ───── Chaque image ─────

        void Update()
        {
            if (!mission || Time.deltaTime <= 0f) return;
            bool enRoute = mission.EnCours == LivraisonProtegee.Moment.Route;
            if (!enRoute && mission.EnCours != LivraisonProtegee.Moment.Gagnee && !(etape == Etape.Attend && mission.AvecSesHommes) && !((etape == Etape.Accompagne || etape == Etape.AuRanch || etape == Etape.Roule || etape == Etape.Garde || etape == Etape.Descendus) && mission.EnCours == LivraisonProtegee.Moment.Ranch)) { Pilote.Donner(PiloteTraqueHill.Consigne.Arret); return; }
            foreach (var h in hommes) if (!h.AuSol && h.EnBagarre) CombattantPnj.De(h.transform).Cesser("il a une arme");
            NoterSaPlace(enRoute);
            SeConnaitre();
            if (etape != Etape.EnPanne && ConducteurMort) TomberEnPanne();
            if (etape == Etape.Roule && mission.Boucle && !enRoute)
            {
                etape = Etape.Accompagne;
                garee = rentre = false;
                immobile = 0f;
                seuleDepuis = -1f;
                // (à l'entrée de la ville, il n'y est pas encore : elle croyait déjà qu'il rentrait)
                if (!balade) { balade = sorti = mission.EnCours == LivraisonProtegee.Moment.Gagnee; loinMax = 0f; }
            }
            else if ((etape == Etape.Accompagne || etape == Etape.AuRanch) && enRoute) { etape = Etape.Roule; balade = false; Pilote.OuvrirLaRoute(Devant, false); Pilote.Donner(PiloteTraqueHill.Consigne.Arret); }   // (il repart livrer)
            switch (etape)
            {
                case Etape.Attend: Attendre(); break;
                case Etape.Accompagne: Accompagner(); Rattraper(); break;
                case Etape.AuRanch: SeRanger(); break;
                case Etape.Roule: Rouler(); Rattraper(); break;
                case Etape.Descendus: SeBattre(); break;
                case Etape.Garde: Garder(); break;
                case Etape.EnPanne: ResterLa(); break;
            }
        }

        // Au journal : ce qu'elle fait, et la part du temps où elle est vraiment devant lui.
        float roule, bienDevant, noteA;
        readonly HashSet<HommeDeMain> tombes = new HashSet<HommeDeMain>();
        string etatNote = "";
        void NoterSaPlace(bool enRoute)
        {
            foreach (var h in hommes) if (h.AuSol && tombes.Add(h)) Dire($"{h.name} est tombé, à {Plat(h.transform.position - mission.Joueur.transform.position).magnitude:0} m de John");
            if (!enRoute && etape != Etape.Accompagne) { if (roule > 5f) Dire($"devant lui {100f * bienDevant / roule:0} % du temps où il roulait ({roule:0} s)"); roule = bienDevant = 0f; return; }
            if (Devant && mission.AuVolant && mission.PickUp.Vitesse > 2f)
            {
                roule += Time.deltaTime;
                if (Loin < 50f && Vector3.Dot(PickUp.transform.position - mission.PickUp.transform.position, mission.PickUp.transform.forward) > 2f) bienDevant += Time.deltaTime;
            }
            string e = (etape == Etape.Roule || etape == Etape.Accompagne ? Pilote.Etat.Split(':')[0] : etape.ToString()) + (Loin > 60f ? ", loin de lui" : "");
            if (e == etatNote || Time.time < noteA) return;
            etatNote = e;
            noteA = Time.time + 1f;
            Dire($"{e} (à {Loin:0} m, {PickUp.Vitesse * 3.6f:0} km/h ; John à {mission.PickUp.Vitesse * 3.6f:0} km/h)");
        }

        float Loin => Plat(mission.PickUp.transform.position - PickUp.transform.position).magnitude;
        bool JohnArrete => !mission.AuVolant || Mathf.Abs(mission.PickUp.Vitesse) < 1.3f;

        // PERDUE (coincée contre un décor, un demi-tour raté) : loin de John qui roule, plus un Hill autour d'elle, et il ne la voit pas : elle reprend la route
        // derrière lui, hors de sa vue, et le rattrape. Jamais tant qu'on se bat autour d'elle : ses hommes laissés derrière risquent leur peau.
        float prochainRegard;
        int perdue;
        const float Perdue = 180f, PerdueAuRetour = 110f, HillAutour = 70f;   // m
        void Rattraper()
        {
            if (Time.time < prochainRegard) return;
            prochainRegard = Time.time + 1f;
            bool seule = mission.AuVolant && mission.PickUp.Vitesse > 4f && Loin > (etape == Etape.Accompagne && rentre ? PerdueAuRetour : Perdue) && mission.PasVu(PickUp.transform.position);
            if (seule)
                foreach (var g in mission.Groupes)
                    foreach (var h in g.Hommes)
                        if (h && !h.AuSol && Plat(h.transform.position - PickUp.transform.position).magnitude < HillAutour) seule = false;
            perdue = seule ? perdue + 1 : 0;
            if (perdue < 4) return;
            if (!mission.Piste.EnArriere(60f, Convient, out var p, out var sens) || Plat(p - mission.PickUp.transform.position).magnitude > Loin - 40f) return;
            perdue = 0;
            Dire($"perdue à {Loin:0} m : elle reprend la route derrière lui, à {Plat(p - mission.PickUp.transform.position).magnitude:0} m");
            if (PickUp.Corps) PickUp.Corps.enabled = false;
            PickUp.transform.SetPositionAndRotation(AuSol(p) + Vector3.up * 0.03f, sens);
            if (PickUp.Corps) PickUp.Corps.enabled = true;
            PickUp.Arreter();
            PareChocs.De(PickUp).Calmer();
            garee = false;
            retourneDepuis = -1f;
            Pilote.Donner(PiloteTraqueHill.Consigne.Arret);
            Suivre();
        }

        bool Convient(Vector3 p, Quaternion sens)
            => mission.PasVu(p) && !Physics.CheckBox(AuSol(p) + Vector3.up * 1.4f, new Vector3(1.25f, 0.9f, 2.6f), sens, ~0, QueryTriggerInteraction.Ignore);

        void Rouler()
        {
            // (John est à pied à côté : elle ne bouge pas, elle ne le bouscule pas)
            if (!mission.AuVolant && Plat(mission.Joueur.transform.position - PickUp.transform.position).magnitude < 14f) Pilote.Donner(PiloteTraqueHill.Consigne.Arret);
            else if (Pilote.Ordre == PiloteTraqueHill.Consigne.Arret) Pilote.Donner(PiloteTraqueHill.Consigne.Fermer);   // (qui percute qui : LivraisonProtegee.Roles)
            foreach (var h in hommes) if (h.Assis && !h.AuSol && Arme(h) && Cote(h) > 0f) TirPassager.De(h, mission, true).Couvrir(PickUp);
            bool la = !mission.AuVolant && Mathf.Abs(PickUp.Vitesse) < 3f && Loin < SaPlace + 12f && (mission.GardeJohn || mission.Cibles(true).Count > 0);
            arretDepuis = la ? arretDepuis + Time.deltaTime : 0f;
            if (arretDepuis > Arrete && QuelquUnDArme) Descendre();
        }

        // Garée à la sortie du ranch : celle de devant part dès qu'il roule vers la sortie (essai de Benjamin, 28/12 : elle attendait qu'il soit à côté d'elle,
        // et restait derrière) ; celle de derrière, quand sa remorque est passée.
        void Attendre()
        {
            Pilote.Donner(PiloteTraqueHill.Consigne.Arret);
            bool livre = mission.EnCours == LivraisonProtegee.Moment.Route;
            if ((!livre && !mission.AvecSesHommes) || !mission.AuVolant) return;
            Depart(mission, rang, Devant, out var place, out var tourne);
            Vector3 john = Plat(mission.PickUp.transform.position - place), sens = tourne * Vector3.forward;
            float avance = Vector3.Dot(john, sens), cote = Mathf.Abs(Vector3.Dot(john, tourne * Vector3.right));
            bool surLaRoute = cote < 12f && Vector3.Dot(mission.PickUp.transform.forward, sens) > 0.6f && mission.PickUp.Vitesse > 1.5f;
            bool versLaSortie = cote < 18f && avance > -50f && Vector3.Dot(mission.PickUp.transform.forward, sens) > 0.3f && mission.PickUp.Vitesse > 1f;
            bool part = Devant ? versLaSortie : surLaRoute && avance > mission.LongueurConvoi + 4f;
            if (!part && john.magnitude < 60f) return;   // (parti par les champs : elle le rattrape)
            etape = Etape.Roule;
            balade = !livre;
            sorti = rentre = garee = false;
            loinMax = 0f;
            SaFile(false);
            Pilote.OuvrirLaRoute(Devant, false);
            Dire(livre ? "John part livrer : elle démarre" : "John part sans bêtes : elle démarre");
        }

        // ───── Livraison faite : ils restent avec lui (2026-12-28, Benjamin : « il faudrait qu'ils m'accompagnent à l'abattoir et pas qu'ils partent ») ─────

        bool garee, rentre;
        float immobile, auRanchDepuis;

        // La combientième au bord de la route : celle de devant d'abord.
        int Place => mission.NombreEscorte < 2 || Devant ? 0 : mission.EscorteDevant ? 1 : rang;

        // PARTI SANS BÊTES : jusqu'en ville, il va où il veut. Il rentre s'il se rapproche nettement du ranch ; il s'en éloigne de nouveau : il ne rentre plus.
        bool balade, sorti;
        float loinMax, presMin;
        const float Nettement = 80f;   // m
        bool IlRentre(Vector3 john)
        {
            bool auRanch = mission.EnCours == LivraisonProtegee.Moment.Ranch;
            sorti |= !auRanch;
            if (auRanch) return sorti;
            float d = Plat(john - mission.Carte.Ranch).magnitude;
            if (rentre)
            {
                presMin = Mathf.Min(presMin, d);
                if (d < presMin + Nettement) return true;
                loinMax = d;
                return false;
            }
            loinMax = Mathf.Max(loinMax, d);
            presMin = d;
            return d < loinMax - Nettement;
        }

        // En ville, elle le suit ; il va au quai : elle se gare en face, de l'autre côté de la rue ; il s'arrête ailleurs : elle se range là. Il repart : elle aussi.
        // Sorti de la ville, chacune reprend sa place, devant ou derrière, jusqu'au ranch.
        float retourneDepuis = -1f;
        void Accompagner()
        {
            var john = mission.PickUp.transform;
            float v = mission.PickUp.Vitesse, ou = mission.DansLaRue(john.position), sienne = mission.DansLaRue(PickUp.transform.position);
            immobile = JohnArrete ? immobile + Time.deltaTime : 0f;
            // John est descendu : dès que la voiture est arrêtée (garée, si elle se garait), ils le rejoignent
            bool arretee = Mathf.Abs(PickUp.Vitesse) < 0.5f && retourneDepuis < 0f && (!garee || Pilote.Arrive || Pilote.Ordre == PiloteTraqueHill.Consigne.Arret);
            arretDepuis = mission.GardeJohn && arretee && Loin < GardeA ? arretDepuis + Time.deltaTime : 0f;
            if (arretDepuis > Arrete) { Proteger(); return; }
            Vector3 rue = mission.BasCote(1f) - mission.BasCote(0f);
            if (retourneDepuis >= 0f)
            {
                // (demi-tour fini : elle peut suivre ses traces ; avant, elle prenait celles de l'aller, dans le mauvais sens)
                if (!Pilote.Arrive && Vector3.Dot(PickUp.transform.forward, rue) > -0.8f && Time.time - retourneDepuis < 9f) return;
                retourneDepuis = -1f;
                garee = false;
                Suivre();
            }
            if (ou < -8f)
            {
                bool maintenant = !balade || IlRentre(john.position);
                if (maintenant != rentre)
                {
                    rentre = maintenant;
                    garee = false;
                    Pilote.OuvrirLaRoute(Devant, rentre);
                    Dire(rentre ? "John rentre : elle rentre avec lui" : "John repart : elle le suit");
                }
                // (finalement il ne part pas : il est descendu avant de quitter le ranch)
                if (balade && !sorti && !mission.AuVolant && immobile > 6f) { balade = false; ArriverAuRanch(); return; }
                bool chezLui = mission.EnCours == LivraisonProtegee.Moment.Ranch;
                if (rentre && Plat(PickUp.transform.position - mission.Carte.Ranch).magnitude < 44f && (chezLui || Loin < 90f)) { ArriverAuRanch(); return; }
                if (!chezLui) seuleDepuis = -1f;
                else if (rentre && (seuleDepuis >= 0f || Loin > 60f || immobile > 2f)) { RentrerSeule(); return; }
                SaFile(false);
                // (John est à pied à côté : elle ne bouge pas)
                if (!mission.AuVolant && Plat(mission.Joueur.transform.position - PickUp.transform.position).magnitude < 14f) { Pilote.Donner(PiloteTraqueHill.Consigne.Arret); return; }
                Suivre();
                return;
            }
            rentre = balade = false;
            seuleDepuis = -1f;
            SaFile(true);
            Pilote.OuvrirLaRoute(false, false);
            bool repart = mission.AuVolant && v > 2f && Vector3.Dot(john.forward, rue) < -0.5f;
            bool auQuai = ou > mission.LeQuai - 75f && !repart;
            if (garee)
            {
                if (Pilote.Arrive) Pilote.Donner(PiloteTraqueHill.Consigne.Arret);
                if (auQuai || !mission.AuVolant || v < 2f) return;
                if (!repart) { if (Loin > 35f) { garee = false; Suivre(); } return; }
                if (ou > sienne - 14f) { passeA = Time.time; return; }   // (la remorque passe d'abord)
                // (puis celle de devant : elle repart la première)
                var d = CelleDeDevant;
                if (d && Time.time - passeA < 5f && mission.DansLaRue(d.PickUp.transform.position) > sienne - 10f) return;
                if (Vector3.Dot(PickUp.transform.forward, rue) < -0.3f) { garee = false; Suivre(); return; }
                retourneDepuis = Time.time;
                Pilote.Suivre(new List<Vector3> { mission.BasCote(sienne - 26f, -2f) }, true, 1f);
                return;
            }
            if (sienne < 0f || !(auQuai || (immobile > 1.5f && Loin < 40f))) { Suivre(); return; }
            garee = true;
            var chemin = new List<Vector3>();
            if (auQuai)
            {
                float place = mission.LeQuai - 14f - 9f * Place;
                if (sienne < place - 24f) chemin.Add(mission.BasCote(place - 16f, 3f));
                chemin.Add(mission.BasCote(place));
            }
            else chemin.Add(mission.BasCote(sienne + (Vector3.Dot(PickUp.transform.forward, rue) < 0f ? -12f : 12f)));
            Pilote.Suivre(chemin, true, 0.7f);
            Dire(auQuai ? "elle se gare en face du quai" : "John s'arrête : elle se range");
        }

        // John est déjà rentré, elle est restée en arrière : elle rentre par les routes, sans ses traces (essai du 29/12 : coincée à 145 m, elle ne revenait jamais).
        // Toujours pas là : LivraisonBoucle la remet à sa place, sans qu'il la voie.
        float passeA, seuleDepuis = -1f;
        const float RentreAuPlus = 40f;   // s
        void RentrerSeule()
        {
            if (seuleDepuis < 0f) { seuleDepuis = Time.time; Dire($"John est rentré, elle est à {Loin:0} m de lui : elle rentre par les routes"); }
            if (Pilote.Ordre != PiloteTraqueHill.Consigne.Route || Pilote.Arrive) Pilote.Suivre(mission.Carte.Itineraire(PickUp.transform.position, mission.Carte.Ranch), true, 1.6f);
        }
        bool NeRentrePas => etape == Etape.Accompagne && seuleDepuis >= 0f && Time.time - seuleDepuis > RentreAuPlus;

        void Suivre() { if (Pilote.Ordre != PiloteTraqueHill.Consigne.Fermer) Pilote.Donner(PiloteTraqueHill.Consigne.Fermer); }

        // Au ranch : celle de devant se range à droite et le laisse passer ; puis demi-tour jusqu'à sa place, prête pour la prochaine.
        bool faitDemiTour;
        void ArriverAuRanch()
        {
            etape = Etape.AuRanch;
            Dire("arrivée au ranch : elle va à sa place");
            seuleDepuis = -1f;
            auRanchDepuis = Time.time;
            faitDemiTour = false;
            if (Place == 0 && Devant) Pilote.Suivre(new List<Vector3> { mission.Carte.RetourAuRanch(out _) }, true, 0.7f);
            else DemiTour();
        }

        void DemiTour()
        {
            faitDemiTour = true;
            mission.Carte.RetourAuRanch(out var parLa);
            mission.Carte.PlaceDAttente(Devant ? 0 : 1, out var place, out var sens);
            if (!Devant) parLa -= sens * 6f;   // (elle arrive lancée, sans s'être rangée : elle tourne plus loin pour finir droite)
            Pilote.Suivre(new List<Vector3> { place + parLa, place }, true, 0.5f);
        }

        void SeRanger()
        {
            float t = Time.time - auRanchDepuis;
            if (!faitDemiTour)
            {
                if (Pilote.Arrive) Pilote.Donner(PiloteTraqueHill.Consigne.Arret);
                // (John est passé, et l'autre voiture aussi)
                Vector3 ranch = mission.Carte.Ranch;
                bool passe = Plat(mission.PickUp.transform.position - ranch).magnitude < Plat(PickUp.transform.position - ranch).magnitude - 14f;
                foreach (var e in mission.Escorte) if (e && e != this && !e.Prete && e.AvecLui) passe = false;
                if ((passe && t > 3f) || t > 16f) DemiTour();
                return;
            }
            if (!Pilote.Arrive && t < 32f) return;
            Pilote.Donner(PiloteTraqueHill.Consigne.Arret);
            etape = Etape.Attend;
            foreach (var h in hommes) if (!h.AuSol) Vie.De(h).Remettre();
            Dire("garée au ranch, prête pour la prochaine");
        }

        // Garée au ranch, personne ne l'attend plus : ses hommes peuvent monter ou descendre.
        public bool Garee => etape == Etape.Attend;
        public Vector3 ParOuMonter(bool auVolant) => AuSol(PickUp.transform.TransformPoint(new Vector3(auVolant ? -1.55f : 1.55f, 0f, 0.4f)));

        // Elle est encore avec lui : LivraisonBoucle ne la remplace pas.
        public bool AvecLui => !NeRentrePas && (etape == Etape.AuRanch || etape == Etape.Garde || (etape == Etape.Accompagne && !mission.PresDuRanch(mission.PickUp.transform.position)) || (Loin < 150f && (etape == Etape.Accompagne || etape == Etape.Remontent || etape == Etape.Descendus || etape == Etape.Roule)));

        // Quelqu'un la voit-il (elle, ou un de ses hommes à pied) ? (LivraisonBoucle)
        public bool Visible(System.Func<Vector3, bool> pasVu)
        {
            if (!pasVu(PickUp.transform.position)) return true;
            foreach (var h in hommes) if (h && !h.Assis && !pasVu(h.transform.position)) return true;
            return false;
        }

        void Descendre()
        {
            etape = Etape.Descendus;
            apresLaGarde = Etape.Roule;
            arretDepuis = 0f;
            Pilote.Donner(PiloteTraqueHill.Consigne.Arret);
            calmeDepuis = 0f;
            foreach (var h in hommes) if (Arme(h)) Sortir(h);
            Dire("John est descendu : ils descendent se battre");
        }

        // ───── Autour de lui, à pied ─────

        const float GardeA = 70f;   // m : garée plus loin que ça, ils restent dedans
        Etape apresLaGarde = Etape.Roule;
        void Proteger()
        {
            etape = Etape.Garde;
            apresLaGarde = Etape.Accompagne;
            arretDepuis = 0f;
            Pilote.Donner(PiloteTraqueHill.Consigne.Arret);
            foreach (var h in hommes) Sortir(h);
            Dire("John est à pied : ils descendent et restent autour de lui");
        }

        void Garder()
        {
            Pilote.Donner(PiloteTraqueHill.Consigne.Arret);
            if (!mission.GardeJohn) { Dire("John remonte : ils remontent"); Remplir(); return; }
            if (mission.Cibles(true).Count > 0) { etape = Etape.Descendus; calmeDepuis = 0f; return; }
            foreach (var h in hommes) if (!h.AuSol && !h.Assis) GardeDuCorps.De(h, mission).Garder();
        }

        void SeBattre()
        {
            bool reste = false;
            foreach (var h in hommes) if (!h.AuSol && !h.Assis && Arme(h)) reste |= TireurHill.De(h, mission, true).Combattre();
            // plus personne : ils remontent tout de suite, même si John est encore à pied ; elle est prête quand il repart
            calmeDepuis = reste ? 0f : calmeDepuis + Time.deltaTime;
            bool parti = mission.AuVolant;   // (dès qu'il est au volant : il ne les attend pas)
            if (!parti && calmeDepuis < 1f) return;
            if (!parti && mission.GardeJohn) { foreach (var h in hommes) if (!h.AuSol && !h.Assis) TireurHill.De(h, mission, true).Finir(); etape = Etape.Garde; return; }
            Dire(parti ? "John remonte : ils remontent" : "plus personne : ils remontent");
            Remplir();
        }

        // ───── Monter, descendre ─────

        void Remplir()
        {
            etape = Etape.Remontent;
            StartCoroutine(Remonter());
        }

        // Le conducteur à terre : l'autre prend le volant.
        IEnumerator Remonter()
        {
            var montent = new List<Coroutine>();
            bool volant = true;
            foreach (var h in hommes)
            {
                if (h.AuSol) continue;
                montent.Add(StartCoroutine(Monter(h, volant)));
                volant = false;
            }
            foreach (var m in montent) yield return m;
            bool conduit = false;
            foreach (var h in hommes) conduit |= h.Assis && !h.AuSol && Cote(h) < 0f;
            if (conduit) { etape = apresLaGarde; apresLaGarde = Etape.Roule; yield break; }
            // (celui du volant est tombé en courant) il reste quelqu'un : il recommence
            foreach (var h in hommes) Sortir(h);
            etape = Vivants ? Etape.Descendus : Etape.EnPanne;
        }

        IEnumerator Monter(HommeDeMain h, bool auVolant)
        {
            if (h.Assis) yield break;
            TireurHill.De(h, mission, true).Finir();
            Vector3 portiere = ParOuMonter(auVolant);
            float limite = Time.time + (apresLaGarde == Etape.Accompagne ? 6f : 4.5f), ordre = 0f;
            while (!h.AuSol && Time.time < limite && Plat(h.transform.position - portiere).magnitude > 1.1f)
            {
                if (Time.time >= ordre) { ordre = Time.time + 0.5f; h.Suivre(mission.Hommes.Autour(h.transform.position, portiere), true); }
                yield return null;
            }
            if (h.AuSol) yield break;
            yield return new WaitForSeconds(0.2f);
            Asseoir(h, auVolant);
        }

        float Cote(HommeDeMain h) => PickUp.transform.InverseTransformPoint(h.transform.position).x;

        void Sortir(HommeDeMain h)
        {
            if (!h.Assis || h.AuSol) return;   // (mort sur son siège, il y reste)
            float cote = Cote(h) < 0f ? -1f : 1f;
            Vector3 dehors = PickUp.transform.TransformPoint(new Vector3(cote * 1.6f, 0f, 0.3f));
            if (!mission.Hommes.Libre(dehors)) dehors = mission.Hommes.Dehors(dehors);
            h.SeLever(AuSol(dehors), PickUp.transform.right * cote);
            h.Corps.AllureCourse = Course;
            Traversable(h);
        }

        // De nouveaux pick-up des Hill sont là.
        public void Traversables() { foreach (var h in hommes) Traversable(h); }

        // Aucune voiture ne bute sur lui (HommesEtVoitures le tient dehors). À refaire quand ses colliders reviennent.
        void Traversable(HommeDeMain h)
        {
            foreach (var c in h.GetComponentsInChildren<Collider>(true))
                foreach (var v in mission.Voitures()) if (v.Corps) Physics.IgnoreCollision(c, v.Corps, true);
        }

        // ───── Le conducteur est mort ─────

        bool Vivants { get { foreach (var h in hommes) if (!h.AuSol) return true; return false; } }
        bool ConducteurMort { get { foreach (var h in hommes) if (h.Assis && h.AuSol && Cote(h) < 0f) return true; return false; } }

        void TomberEnPanne()
        {
            StopAllCoroutines();
            etape = Etape.EnPanne;
            panneDepuis = Time.time;
            Pilote.Donner(PiloteTraqueHill.Consigne.Derive);
            Dire($"le conducteur est mort, à {PickUp.Vitesse * 3.6f:0} km/h : la voiture est perdue");
        }

        void ResterLa()
        {
            if (Time.time - panneDepuis < 0.8f || (Mathf.Abs(PickUp.Vitesse) > 0.8f && Time.time - panneDepuis < 9f)) return;
            foreach (var h in hommes)
            {
                Sortir(h);
                if (!h.AuSol && !h.Assis && Arme(h)) TireurHill.De(h, mission, true).Combattre();
            }
        }
    }
}
