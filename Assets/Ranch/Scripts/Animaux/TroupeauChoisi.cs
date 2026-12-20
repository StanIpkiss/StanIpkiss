using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // LES BÊTES CHOISIES, conduites à cheval jusqu'à la remorque (2026-12-19, l'idée de Benjamin : « avec son cheval, il va devoir bien orienter
    // les bêtes vers la remorque… agréable à jouer et pas non plus difficile » ; « pour l'instant elles sont pas du tout agréables à
    // orienter »). Avant (Bovin.Rabattre), chaque bête fuyait seule, par à-coups. Ici, elles forment UN groupe :
    //  - le cavalier avance vers elles : elles partent, et elles savent PAR OÙ (CheminTroupeau : le chemin vers la barrière, puis vers la rampe,
    //    qui contourne les clôtures, les bacs et le cavalier). Lui décide quand et à quelle allure : derrière elles, elles filent ; devant,
    //    elles le contournent plus lentement. (2026-12-19, premier essai : elles fuyaient à l'opposé du cheval ; comme on entre par la
    //    barrière, elles finissaient coincées au fond, « il n'y a pas de cerveau ») ;
    //  - elles gardent leur élan `elanTroupeau` s : le temps de tourner son cheval ;
    //  - la première arrive à la barrière : les autres la suivent toutes seules ;
    //  - dehors, à `rayonMontee` m de la rampe : elles montent une par une (Remorque.FaireMonterChoisies).
    // À PIED (2026-12-19, Benjamin : « à pied, un peu plus compliqué de diriger les bêtes ; à cheval, c'est beaucoup plus simple » ; il a choisi « on la
    // pousse, comme à cheval, mais elle est moins docile ») : elles s'éloignent de LUI, pas là où il regarde. Bien placé derrière elles (par rapport au
    // bon chemin), elles y vont droit ; de côté, elles partent de travers et il doit se replacer. Ni élan, ni chemin tout seul vers la barrière.
    // Ici, ce que fait le GROUPE, calculé une fois par image ; ce que fait chaque bête : BovinChoisie.cs. Réglages : ReglagesRanch.
    public static class TroupeauChoisi
    {
        static readonly List<Bovin> betes = new List<Bovin>();
        static int image = -1;
        static float derniereConduite, prochaineNote;
        const float EcartAPied = 4f;   // à pied, elles gardent cet écart (m) devant lui
        static string derniereEtape = "";

        // Le côté que le cavalier pousse : dans le pâturage, ou dehors.
        public static bool CoteDedans { get; private set; }
        public static Vector3 CentreDedans { get; private set; }
        public static Vector3 CentreDehors { get; private set; }
        public static int NombreDedans { get; private set; }
        public static int NombreDehors { get; private set; }
        // Où va le groupe, et à quelle vitesse (m/s) ; 0 : personne ne le pousse.
        public static Vector3 Direction { get; private set; } = Vector3.forward;
        public static float Vitesse { get; private set; }
        // La barrière qu'elles sont en train de passer (null : aucune).
        public static Barriere Passage { get; private set; }
        public static Remorque Van { get; private set; }
        public static string Etape { get; private set; } = "";
        public static float EcartCavalier { get; private set; }
        public static float Aide { get; private set; }
        // Où elles vont (la barrière, la rampe) ; faux : nulle part, elles s'éloignent seulement du cavalier.
        public static bool ABut { get; private set; }
        public static Vector3 But { get; private set; }
        // Ce qu'il reste à marcher, en moyenne, à celles du côté conduit.
        public static float ResteMoyen { get; private set; }
        static float elanJusqua;
        // Il les pousse à pied.
        public static bool APied { get; private set; }
        static float dernierePoussee = -10f;
        // À pied ou en selle, il pousse ses bêtes (ou vient de s'arrêter) : il lève les mains et les agite (CorpsJoueur).
        public static bool Pousse => Existe && Time.time - dernierePoussee < 0.6f;
        public static Vector3 CentreConduit => CoteDedans ? CentreDedans : CentreDehors;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier()
        {
            betes.Clear();
            image = -1;
            derniereConduite = prochaineNote = 0f;
            dernierePoussee = -10f;
            Vitesse = elanJusqua = 0f;
            ABut = false;
            Passage = null;
            Van = null;
            Etape = derniereEtape = "";
        }

        public static List<Bovin> Betes { get { Calculer(); return betes; } }
        public static bool Existe => Betes.Count > 0;

        // Le joueur est au travail avec ses bêtes (des bêtes choisies, ou à cheval le lasso en main) : les AUTRES ne fuient pas devant son
        // cheval et ne s'échappent pas par la barrière ouverte.
        public static bool AuTravail
        {
            get
            {
                if (Existe) return true;
                var mains = MainsDuJoueur;
                return mains && mains.Monture && mains.Inventaire && mains.Inventaire.EnMain is Lasso;
            }
        }

        public static bool ACheval
        {
            get
            {
                var mains = MainsDuJoueur;
                return mains && mains.Monture && mains.Monture.EnSelle;
            }
        }

        static Joueur joueurVu;
        static Mains mainsVues;
        static CharacterController corpsVu;
        static Mains MainsDuJoueur
        {
            get
            {
                var joueur = Joueur.Actuel;
                if (!joueur) return null;
                if (joueur != joueurVu || !mainsVues)
                {
                    joueurVu = joueur;
                    mainsVues = joueur.GetComponentInChildren<Mains>();
                    corpsVu = joueur.GetComponent<CharacterController>();
                }
                return mainsVues;
            }
        }

        // Autant de bêtes choisies que de places libres dans la remorque dont il se sert : on n'en choisit pas une de plus. C'est celle dont la porte
        // est ouverte ; sinon celle qui est accrochée à un véhicule ; sinon, celles garées près d'ici (une remorque vide garée dans un coin ne
        // compte donc pas quand la sienne est pleine).
        // Et elle doit être PRÈS DU PÂTURAGE (2026-12-19, Benjamin : « si la remorque est très loin, faut que le joueur le sache… une zone
        // maximum » ; avant, à 70 m, on pouvait choisir sans savoir où les mener) : DansLaZone.
        // Null : on peut choisir cette bête ; sinon pourquoi on ne peut pas (écrit entre parenthèses dans l'action, grisée).
        public static string RefusRemorque(Bovin bete)
        {
            int places = 0, mieux = 0;
            bool uneRemorque = false;
            foreach (var v in Remorque.Toutes)
            {
                if (!v || !v.GareePourLesBetes) continue;
                uneRemorque = true;
                if (!DansLaZone(v, bete)) continue;
                int sert = v.PorteOuverte ? 3 : v.Accrochee ? 2 : 1;
                if (sert < mieux) continue;
                if (sert > mieux) { mieux = sert; places = 0; }
                places += v.PlacesLibres;
            }
            if (mieux == 0) return uneRemorque ? "remorque trop loin" : "pas de remorque";
            return Betes.Count >= places ? "remorque pleine" : null;
        }

        // Le pied de la rampe à `distanceMaxRemorque` m au plus d'une barrière de son pâturage ; une bête qui n'est pas dans son pâturage : de la bête.
        static bool DansLaZone(Remorque van, Bovin bete)
        {
            var r = ReglagesRanch.Charges;
            if (!r) return true;
            if (bete.Paturage && DuPaturage(van, bete.Paturage) <= r.distanceMaxRemorque) return true;
            bool parLaBete = !bete.DansSonPaturage || bete.Paturage.Barrieres.Count == 0;
            return parLaBete && Vector3.ProjectOnPlane(van.PiedDeRampe - bete.transform.position, Vector3.up).magnitude <= r.distanceMaxRemorque;
        }

        // De la rampe à la barrière la plus proche de ce pâturage (m, à plat) ; 0 : elle est garée dedans.
        public static float DuPaturage(Remorque van, Paturage pre)
        {
            Vector3 pied = van.PiedDeRampe;
            if (pre.Contient(pied)) return 0f;
            float mieux = float.MaxValue;
            foreach (var b in pre.Barrieres)
                if (b) mieux = Mathf.Min(mieux, Vector3.ProjectOnPlane(b.Milieu - pied, Vector3.up).magnitude);
            return mieux;
        }

        // Une bête vient d'être choisie.
        public static void Choisie(Bovin bete)
        {
            image = -1;
            derniereConduite = Time.time;
            Noter($"CHOISIE : {bete.NomEtPoids} ({Betes.Count} en tout)");
        }

        // Une image.
        static void Calculer()
        {
            if (image == Time.frameCount) return;
            image = Time.frameCount;
            betes.Clear();
            foreach (var b in Bovin.Toutes) if (b && b.Choisie) betes.Add(b);
            if (betes.Count == 0)
            {
                Vitesse = 0f;
                Passage = null;
                if (Etape.Length > 0) Changer("");
                return;
            }
            var r = ReglagesRanch.Charges;
            var mains = MainsDuJoueur;
            if (!r || !mains) return;
            float dt = Time.deltaTime;

            // ───── le cavalier (à pied aussi, plus lentement) ─────
            bool monte = mains.Monture && mains.Monture.EnSelle;
            APied = !monte;
            Vector3 lui = monte ? mains.Monture.transform.position : mains.Joueur.transform.position;
            float allure;
            Vector3 devant;
            if (monte)
            {
                allure = Mathf.Max(0f, mains.Monture.Vitesse);
                devant = Plat(mains.Monture.transform.forward);
            }
            else
            {
                devant = corpsVu && corpsVu.enabled ? corpsVu.velocity : Vector3.zero;
                devant.y = 0f;
                allure = mains.Vehicule ? 0f : devant.magnitude;
                devant = allure > 0.1f ? devant / allure : Plat(mains.Joueur.transform.forward);
            }

            // ───── le groupe : celles dans le pâturage, celles dehors ─────
            Vector3 dedans = Vector3.zero, dehors = Vector3.zero;
            int nDedans = 0, nDehors = 0;
            float ecart = float.MaxValue;
            foreach (var b in betes)
            {
                if (b.VersLaRampe) continue;   // (elle monte : elle n'est plus du groupe qu'il conduit)
                Vector3 p = b.transform.position;
                bool d = b.DansSonPaturage;
                if (d) { dedans += p; nDedans++; } else { dehors += p; nDehors++; }
                float a = Vector3.ProjectOnPlane(p - lui, Vector3.up).magnitude;
                if (a < ecart) { ecart = a; CoteDedans = d; }
            }
            CentreDedans = nDedans > 0 ? dedans / nDedans : Vector3.zero;
            CentreDehors = nDehors > 0 ? dehors / nDehors : Vector3.zero;
            if (nDedans == 0) CoteDedans = false;
            else if (nDehors == 0) CoteDedans = true;
            NombreDedans = nDedans;
            NombreDehors = nDehors;
            EcartCavalier = ecart;
            Vector3 centre = CoteDedans ? CentreDedans : nDehors > 0 ? CentreDehors : betes[0].transform.position;

            ChoisirVan(nDehors > 0 ? CentreDehors : centre);

            // ───── le but : LE PIED DE LA RAMPE, d'où qu'elles soient (le chemin passe tout seul par la barrière ouverte) ; un seul but du début à
            // la fin (2026-12-19 : avec un but à la barrière puis un autre au van, elles s'entassaient et tournaient en rond entre les deux) ─────
            Vector3 but = Vector3.zero;
            bool aBut = false;
            bool encoreDedans = CoteDedans || (Passage && nDedans > 0);
            var barriere = encoreDedans ? BarrierePour(centre) : null;
            bool sortieOuverte = barriere && barriere.OuvertePourLesBetes;
            if (Van && (!encoreDedans || sortieOuverte) && Vector3.Distance(Van.PiedDeRampe, centre) < 45f) { but = Van.PointDeFile; aBut = true; }
            // (pas de van : dehors, devant la barrière ; barrière fermée : elles vont l'attendre devant)
            else if (barriere) { but = sortieOuverte ? PreDe().DerriereLaBarriere(barriere, 6f) : PreDe().DevantLaBarriere(barriere, 3f); aBut = true; }
            ABut = aBut;
            But = but;
            if (aBut)
            {
                CheminTroupeau.Avancer(centre, but, lui);
                aBut = CheminTroupeau.Pret(but);
                ResteMoyen = 0f;
                foreach (var b in betes) if (!b.VersLaRampe && b.DansSonPaturage == CoteDedans) ResteMoyen += CheminTroupeau.Reste(b.transform.position) / (CoteDedans ? nDedans : nDehors);
            }

            // ───── la poussée ─────
            Vector3 versCentre = Vector3.ProjectOnPlane(centre - lui, Vector3.up);
            float distanceCentre = versCentre.magnitude;
            Vector3 loin = distanceCentre > 0.5f ? versCentre / distanceCentre : devant;
            float face = Vector3.Dot(devant, loin);
            // (un cheval dressé au troupeau les pousse de plus loin : SeanceTroupeau)
            var monture = MainsDuJoueur ? MainsDuJoueur.Monture : null;
            float portee = monte ? r.porteeTroupeau * (monture ? monture.BonusRabattage : 1f) : r.rayonFuitePied;
            float tenue = monte ? r.ecartTroupeau : Mathf.Min(EcartAPied, r.ecartTroupeau);
            bool pousse = allure > 0.3f && ecart < portee && (face > 0.1f || distanceCentre < 4f);
            float voulue = 0f;
            Aide = 0f;
            if (pousse)
            {
                // à `ecartTroupeau` du cavalier, elles vont à son allure ; plus loin, de moins en moins (il les rattrape) ; plus près, elles pressent le pas
                float prise = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(tenue + 1.5f, portee, ecart));
                voulue = allure * Mathf.Max(0.4f, face) * prise + Mathf.Max(0f, tenue - ecart) * 0.8f;
                voulue = Mathf.Min(voulue, monte ? r.vitesseMaxTroupeau : r.vitesseTrotPied);
                // jamais à la traîne : poussées, elles marchent
                voulue = Mathf.Max(voulue, 1.5f);
                // surtout là où regarde le cheval : il se tourne, elles se tournent
                Vector3 direction = (devant * 0.75f + loin * (0.25f * Mathf.Clamp01(distanceCentre / 4f))).normalized;
                if (!monte)
                {
                    // à pied : à l'opposé de lui ; bien derrière (à 20° près), elles prennent le bon chemin ; au-delà de 45°, plus du tout
                    direction = loin;
                    if (aBut && CheminTroupeau.Direction(centre, out var bonChemin))
                    {
                        float angle = Vector3.Angle(loin, bonChemin);
                        Aide = angle / 180f;
                        direction = Vector3.Slerp(loin, bonChemin, r.aideAPied * (1f - Mathf.InverseLerp(20f, 45f, angle)));
                    }
                }
                Direction = Vitesse < 0.3f ? direction : Vector3.RotateTowards(Direction, direction, r.virageTroupeau * Mathf.Deg2Rad * dt, 0f);
                // (dans le pâturage seulement : dehors, c'est le cheval qui les mène, sans élan ni ralenti)
                if (monte && aBut && CoteDedans && CheminTroupeau.Direction(centre, out var chemin))
                {
                    // derrière elles, elles filent ; devant, elles le contournent au pas
                    float accord = (Vector3.Dot(Direction, chemin) + 1f) * 0.5f;
                    Aide = 1f - accord;
                    voulue *= Mathf.Lerp(0.65f, 1f, accord);
                    elanJusqua = Time.time + r.elanTroupeau;
                }
                derniereConduite = Time.time;
                dernierePoussee = Time.time;
            }
            if (monte && aBut && CoteDedans && Time.time < elanJusqua) voulue = Mathf.Max(voulue, 1.6f);
            Vitesse = Mathf.MoveTowards(Vitesse, voulue, (voulue > Vitesse ? 3f : 2f) * dt);

            // ───── la première arrive à la barrière : elles passent toutes ─────
            if (Passage && (!Passage.OuvertePourLesBetes || !betes.Exists(b => !b.VersLaRampe && (b.PasseLaBarriere(Passage) || b.DansLaSortie(Passage)))))
            {
                Passage = null;
                Vitesse = elanJusqua = 0f;
            }
            if (!Passage && sortieOuverte && Vitesse > 0.4f)
                foreach (var b in betes)
                    if (b.DansSonPaturage && Vector3.ProjectOnPlane(barriere.Milieu - b.transform.position, Vector3.up).magnitude < 4.5f) { Passage = barriere; break; }

            // ───── à `rayonMontee` m de la rampe (2,5) : CELLE-LÀ monte toute seule ; les autres, il faut les y amener (2026-12-19, Benjamin : « on ne
            // dirige plus trop, elles vont direct au véhicule… 2 ou 3 mètres ») ─────
            // (porte fermée : elles attendent devant ; c'est le joueur qui l'ouvre, jamais elles)
            bool pret = Van && Van.PorteOuverte && (Van.EmbarqueChoisies || Van.PreteAEmbarquer);
            int enRoute = 0;
            foreach (var b in betes)
            {
                if (!pret) b.VersLaRampe = false;
                if (b.VersLaRampe) enRoute++;
            }
            if (pret)
                foreach (var b in betes)
                {
                    if (b.VersLaRampe || enRoute >= Van.PlacesLibres || b.EcartDuCorps(Van.PiedDeRampe) > r.rayonMontee) continue;
                    // (de l'autre côté d'une clôture : elle doit d'abord sortir)
                    if (b.DansSonPaturage && !(aBut && !CheminTroupeau.Bouche(b.transform.position) && CheminTroupeau.Reste(b.transform.position) < 12f)) continue;
                    b.VersLaRampe = true;
                    enRoute++;
                    Noter($"À LA RAMPE : {b.Nom}, à {b.EcartDuCorps(Van.PiedDeRampe):0.0} m : elle monte seule");
                }
            if (enRoute > 0 && !Van.EmbarqueChoisies) Van.FaireMonterChoisies(mains);
            RangerLaFile();

            // ───── oubliées (le joueur est parti faire autre chose) : elles reprennent leur vie ─────
            if (Time.time - derniereConduite > 120f && ecart > 40f && !(Van && Van.EmbarqueChoisies))
            {
                Noter("oubliées : elles reprennent leur vie");
                foreach (var b in betes) b.NePlusChoisir();
                image = -1;
                return;
            }

            Changer(Van && Van.EmbarqueChoisies ? "elles montent dans le van" : Passage ? "elles passent la barrière"
                : Vitesse > 0.2f ? (APied ? "tu les pousses à pied" : aBut ? (CoteDedans ? "elles vont à la barrière" : "tu les conduis dehors") : "elles s'éloignent de toi (pas de but)")
                : "elles attendent");
            if (Time.time >= prochaineNote && (Vitesse > 0.2f || Passage || (Van && Van.EmbarqueChoisies)))
            {
                prochaineNote = Time.time + 0.5f;
                float etendue = 0f;
                foreach (var b in betes) if (b.DansSonPaturage == CoteDedans) etendue = Mathf.Max(etendue, Vector3.Distance(b.transform.position, centre));
                Noter($"{Etape} · {(monte ? "cheval" : "John à pied")} {allure:0.0} m/s à {ecart:0.0} m · groupe {Vitesse:0.0} m/s (voulu {voulue:0.0}), étendue {etendue:0.0} m · à contresens {Aide:0.00}" +
                      $" · {nDedans} dedans, {nDehors} dehors · but {(aBut ? ResteMoyen.ToString("0") + " m de chemin" : ABut ? "chemin en calcul" : "aucun")}");
                NoterDetails();
            }
        }

        // ───── LA FILE devant la rampe : la plus proche d'abord ; l'ordre ne change que quand une est montée (sinon elles se doublent sans arrêt) ─────
        static readonly List<Bovin> file = new List<Bovin>();
        static void RangerLaFile()
        {
            if (!(Van && Van.EmbarqueChoisies)) { file.Clear(); return; }
            int n = 0;
            foreach (var b in betes) if (PeutMonter(b, Van)) n++;
            if (file.Count == n && file.TrueForAll(b => b && b.Choisie && PeutMonter(b, Van))) return;
            file.Clear();
            foreach (var b in betes) if (PeutMonter(b, Van)) file.Add(b);
            file.Sort((a, b) => CheminTroupeau.Reste(a.transform.position).CompareTo(CheminTroupeau.Reste(b.transform.position)));
        }
        public static int Rang(Bovin b) => Mathf.Max(0, file.IndexOf(b));

        // Cette bête monte-t-elle dans ce van ? (amenée assez près de sa rampe)
        public static bool PeutMonter(Bovin b, Remorque van) => van == Van && b.VersLaRampe;

        static void Changer(string etape)
        {
            Etape = etape;
            if (etape == derniereEtape) return;
            derniereEtape = etape;
            Noter(etape.Length > 0 ? $"→ {etape}" : "→ plus aucune bête choisie");
        }

        // Le van où les mener : le plus proche avec de la place, à l'arrêt, sans personne au volant, pas trop loin du pâturage (DansLaZone) ;
        // une porte déjà ouverte passe avant.
        static void ChoisirVan(Vector3 depuis)
        {
            if (Van && Van.EmbarqueChoisies) return;
            Van = null;
            float mieux = float.MaxValue;
            foreach (var v in Remorque.Toutes)
            {
                if (!v || !v.PreteAEmbarquer || !betes.Exists(b => DansLaZone(v, b))) continue;
                float d = Vector3.Distance(v.PiedDeRampe, depuis) + (v.PorteOuverte ? 0f : 30f);
                if (d < mieux) { mieux = d; Van = v; }
            }
        }

        // Au journal : le van, la barrière, et où en est chacune (position, chemin restant, ce qui bouche).
        static void NoterDetails()
        {
            if (Van) Noter($"   rampe ({Van.PiedDeRampe.x:0.0}, {Van.PiedDeRampe.z:0.0}) · but ({But.x:0.0}, {But.z:0.0}) · places libres {Van.PlacesLibres}");
            foreach (var b in betes)
            {
                Vector3 p = b.transform.position;
                Noter($"   {b.Nom} ({p.x:0.0}, {p.z:0.0}) cap {b.transform.eulerAngles.y:0}° · {(b.DansSonPaturage ? "dedans" : "dehors")} · reste {CheminTroupeau.Reste(p):0.0} · {b.EtatChoisie}" +
                      (CheminTroupeau.Bouche(p) ? " · BOUCHÉ par " + CheminTroupeau.Bouchon(p) : ""));
            }
        }

        static Paturage PreDe()
        {
            foreach (var b in betes) if (b.DansSonPaturage) return b.Paturage;
            return null;
        }

        // La barrière par où elles sortent : une ouverte d'abord ; la plus proche du van, sinon la plus proche d'elles.
        static Barriere BarrierePour(Vector3 centre)
        {
            var pre = PreDe();
            if (!pre) return null;
            Vector3 depuis = Van ? Van.PiedDeRampe : centre;
            Barriere choisie = null;
            float mieux = float.MaxValue;
            foreach (var b in pre.Barrieres)
            {
                if (!b) continue;
                float d = (b.Milieu - depuis).sqrMagnitude + (b.OuvertePourLesBetes ? 0f : 1e6f);
                if (d < mieux) { mieux = d; choisie = b; }
            }
            return choisie;
        }

        static Vector3 Plat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude > 0.0001f ? v.normalized : Vector3.forward;
        }

        // Le journal : Logs/Tests/troupeau.txt.
        public static void Noter(string texte)
        {
#if UNITY_EDITOR
            try
            {
                string dossier = System.IO.Path.Combine(Application.dataPath, "..", "Logs", "Tests");
                System.IO.Directory.CreateDirectory(dossier);
                System.IO.File.AppendAllText(System.IO.Path.Combine(dossier, "troupeau.txt"), $"[{Time.time:0.0}] {texte}\n");
            }
            catch (System.Exception) { }
#endif
        }
    }
}
