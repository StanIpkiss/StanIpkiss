using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // LE HILL AU VOLANT QUI TRAQUE LE JOUEUR. Refait le 2026-12-27 après le 4e essai de Benjamin : « je roule, mais il se passe rien », « on sent pas qu'on
    // est attaqué », « il faudrait vraiment qu'ils réussissent à nous arrêter », « je t'ai jamais demandé qu'ils partent ». Il ne renonce plus.
    //  - RATTRAPER : loin, son moteur est poussé (Loin) : il est à sa hauteur en une dizaine de secondes, même à fond ;
    //  - BARRER : un coup d'épaule à l'avant de la portière (le joueur, en vue intérieure, le voit venir), il passe devant, reste devant où que le joueur
    //    aille, freine, et finit en travers : l'étau par devant ;
    //  - FLANQUER : le deuxième reste à hauteur de la portière et tape, encore et encore : l'étau par le côté ;
    //  - FERMER (livraison avec une arme) : le deuxième pick-up du groupe reste derrière la remorque ; le joueur arrêté, il est pris entre les deux ;
    //  - en face (le joueur roule vers lui) : il se met en travers de la route ;
    //  - DERIVER : son conducteur est mort au volant (le joueur tire par sa fenêtre) : plus de gaz, il part doucement d'un côté et s'arrête ;
    //  - À JOHN (Escorte, VoitureDEscorte ; Benjamin : « un homme de main qui est en voiture […] qui nous suit, qui nous protège ») : le même conducteur.
    //    FERMER : il roule derrière la remorque (ou devant John : PiloteDevant). PERCUTER : il fonce dans le pick-up des Hill qui gêne John (Cible), le moteur de l'autre cale ;
    //  - ROUTE : il suit un trajet : il rentre à son poste, ou il fait sa tournée (Continuer), derrière un autre s'il a un Meneur ; ARRET.
    // UN CONDUCTEUR, PAS UN AIMANT (8e essai : « l'IA, elle est trop intelligente. Dès que je vais à droite, il me bloque direct à droite », « il repart à
    // toute vitesse », « on peut pas le dépasser ») : il voit les écarts du joueur en retard (tempsReaction) ; arrêté en travers, il y reste ; dépassé, il
    // est surpris (repitDepasse) ; il démarre en douceur, sans moteur poussé (Doser).
    //  - LE BÉLIER (2026-12-28, Benjamin : « il faudrait qu'ils puissent vouloir foncer dans le fourgon, pour faire perdre des dégâts ») : de temps en temps, il
    //    fonce dans la remorque, par derrière ou par le côté. Pas sans arrêt (3e essai : « il fonce tout le temps dans sa remorque ») : un long repos entre deux.
    //    Les hommes de John l'en empêchent : l'escorte va d'abord sur lui, les tireurs le visent d'abord, une balle qui touche et il abandonne.
    // Le reste du temps, SansToucher l'écarte de la remorque. La meilleure défense : lui
    // rentrer dedans (Caler). Réglé par simulation (Docs/LivraisonProtegee.md). Il ne voit plus le joueur : il suit ses traces (PisteDeFuite). Il dévie ce qui
    // gêne (un éventail de boîtes devant lui) et, coincé, il recule.
    public partial class PiloteTraqueHill : MonoBehaviour, IPiloteVehicule
    {
        public enum Consigne { Arret, Barrer, Flanquer, Route, Fermer, Derive, Percuter }

        [Tooltip("Écart de côté quand il double (m).")]
        [SerializeField] float ecartDouble = 4.3f;
        [Tooltip("De combien il est plus rapide que le joueur en doublant (m/s).")]
        [SerializeField] float avantageDouble = 9f;
        [Tooltip("Où il tape : à tant de mètres devant le milieu du pick-up du joueur (1,6 : l'aile avant, bien visible du siège).")]
        [SerializeField] float devantPortiere = 1.6f;
        [SerializeField] float vitesseRoute = 11f;

        const float VitesseMax = 31f, Loin = 1.7f, Pres = 1.35f;   // m/s ; son moteur : loin derrière, puis autour du joueur
        const float DemiLongueur = 2.3f, PriseDElan = 0.3f, Derapage = 110f, AngleBarrage = 72f;
        const float RattrapeEcart = 1.5f;                             // m/s : de combien il va plus vite que lui pour se remettre devant
        const float DerriereRemorque = 9f;                         // m : Fermer, son milieu derrière la remorque (la place de baisser la rampe)
        const float CaleDeFace = 30f, CaleDeCote = 15f;            // km/h : le joueur leur rentre dedans plus fort que ça, le moteur cale
        static readonly float[] Eventail = { 0f, 12f, -12f, 25f, -25f, 40f, -40f, 58f, -58f };
        static readonly RaycastHit[] touches = new RaycastHit[24];

        public Consigne Ordre { get; private set; } = Consigne.Arret;
        public VehiculeAMoteur Proie { get; set; }
        public VehiculeAMoteur Vehicule => vehicule;
        // Il est à John : Proie est celui qu'il protège, Cible celui dans qui il fonce.
        public bool Escorte { get; set; }
        public VehiculeAMoteur Cible { get; set; }
        public bool Souffle => Time.time < souffleJusqua;   // (il vient d'en percuter un : il se replace)
        float souffleJusqua = -1f;
        // Sa remorque : à ne pas toucher.
        public BoxCollider Remorque { get; set; }
        // Le joueur est descendu : on va vers lui.
        public Transform ProieAPied { get; set; }
        public PisteDeFuite Piste { get; set; }
        public bool VoitLaProie { get; set; }
        public float LongueurConvoi { get; set; } = 9f;
        public string Etat { get; private set; } = "";
        public bool Arrive { get; private set; }
        public ReglagesLivraison Reglages { get; set; }
        // Il donne un coup d'épaule, là, maintenant.
        public bool EnAttaque => epauleDepuis >= 0f && Time.time - epauleDepuis > PriseDElan;
        // LE BÉLIER : il s'en prend à la remorque (il se place, puis il fonce).
        public bool EnBelier => belierDepuis >= 0f;
        public bool FonceDansLaRemorque => EnBelier && belierFonce >= 0f;
        // Il est devant et il freine.
        public bool EnBarrage => barre;
        // Garé en travers de la route, frein serré : il ne part pas comme une boule de billard.
        public bool FreinAMain { get; set; }
        // Son moteur a calé : on lui est rentré dedans.
        public bool Cale => Time.time < caleJusqua;
        // Ce qui vient de se passer (le journal).
        public System.Action<string> Dire { get; set; }

        VehiculeAMoteur vehicule;
        readonly List<Vector3> trajet = new List<Vector3>();
        float cote, prochainCote, coinceDepuis = -1f, reculeJusqua = -1f, sensRecul = 1f;
        float epauleDepuis = -1f, prochaineEpaule, degageJusqua = -1f;
        int epaules;                 // les coups d'épaule avant de passer devant
        float belierDepuis = -1f, belierFonce = -1f, prochainBelier;
        bool belierDerriere, belierEnPassant;   // par derrière ; il l'a déjà fait en remontant (Barrer : une fois)
        static float dernierBelier = -100f;     // (tous les Hill : jamais deux à la suite)
        bool barre, enFace, pivote;  // devant lui et il freine ; en travers de sa route ; il se tourne
        Vector3 axeBarrage;
        bool plante;                 // arrêté en travers : il n'en bouge plus
        float hesiteJusqua = -1f, elan, repartA = -1f, loinDepuis = -1f;
        // ce qu'il a vu du joueur, dans l'ordre (Retard)
        struct Vu { public float quand, vitesse; public Vector3 lieu, avant; }
        readonly Queue<Vu> vus = new Queue<Vu>();
        Vu dernierVu;
        float prochainFlair;
        bool devine;
        float sensBarrage, dernierX, caleJusqua = -1f, ecarteJusqua = -1f, prochaineFumee;
        bool pousse;                 // le joueur le pousse
        bool cogne;                  // on lui est déjà rentré dedans : il fume un peu

        public static PiloteTraqueHill De(VehiculeAMoteur v)
        {
            var p = v.GetComponent<PiloteTraqueHill>();
            if (!p) p = v.gameObject.AddComponent<PiloteTraqueHill>();
            p.vehicule = v;
            v.Pilote = p;
            return p;
        }

        public void Donner(Consigne ordre)
        {
            if (Ordre == ordre) return;
            if (Ordre == Consigne.Arret || Ordre == Consigne.Route) { prochainBelier = Mathf.Max(prochainBelier, Time.time + Random.Range(3f, 6f)); belierEnPassant = false; }
            Ordre = ordre;
            belierDepuis = belierFonce = -1f;
            if (ordre == Consigne.Derive) { deriveDepuis = Time.time; sensDerive = (Random.value < 0.5f ? -1f : 1f) * Random.Range(0.15f, 0.4f); }
            coinceDepuis = reculeJusqua = degageJusqua = epauleDepuis = -1f;
            prochainCote = 0f;
            barre = enFace = pivote = plante = false;
            epaules = Reglages ? Reglages.Epaules : 1;
            prochaineEpaule = Time.time;
        }

        // Il rentre tranquillement ; « presse » : il rejoint l'autre pick-up de son groupe.
        public void Suivre(List<Vector3> points, bool presse = false, float facteur = 1.3f)
        {
            hate = facteur;
            rejoint = presse;
            trajet.Clear();
            trajet.AddRange(points);
            Arrive = tournee = false;
            Donner(Consigne.Route);
        }

        // Sa tournée (TourneeHill) : la suite du trajet, à mesure.
        public int PointsQuiRestent => trajet.Count;
        public void Continuer(List<Vector3> points)
        {
            if (Ordre != Consigne.Route) trajet.Clear();
            trajet.AddRange(points);
            Arrive = false;
            tournee = true;
            rejoint = false;
            Donner(Consigne.Route);
        }
        bool tournee, rejoint;
        float hate = 1.3f;   // pressé : fois leur vitesse de tournée
        // Il en suit un autre, sur ses traces, sans le dépasser.
        public PiloteTraqueHill Meneur { get; set; }
        readonly PisteDeFuite traces = new PisteDeFuite();
        const float DerriereMeneur = 13f;   // m, de milieu à milieu

        static Vector3 Plat(Vector3 v) { v.y = 0f; return v; }

        // ───── Ce que le joueur lui fait ─────

        // Carambolages : le joueur lui rentre dedans, à « kmh ». Le moteur cale ; les roues libres, on peut le pousser hors du chemin.
        public void Caler(float kmh, bool deCote)
        {
            if (Cale || !Reglages || Reglages.dureeCale <= 0f || kmh < (deCote ? CaleDeCote : CaleDeFace)) return;
            // (pas dans le rebond de son propre coup d'épaule)
            if (EnAttaque || Time.time < degageJusqua - 0.2f || (Ordre != Consigne.Barrer && Ordre != Consigne.Flanquer && Ordre != Consigne.Fermer)) return;
            Dire?.Invoke($"percuté {(deCote ? "de côté" : "de face")} à {kmh:0} km/h : il cale");
            caleJusqua = Time.time + Reglages.dureeCale;
            cogne = true;
            Lacher();
        }

        // Carambolages : la voiture de John lui est rentrée dedans exprès, à « kmh ».
        public void CalerParLEscorte(float kmh)
        {
            if (Cale || !Reglages || Reglages.dureeCale <= 0f || (Ordre != Consigne.Barrer && Ordre != Consigne.Flanquer && Ordre != Consigne.Fermer)) return;
            Dire?.Invoke($"percuté par l'escorte à {kmh:0} km/h : il cale{(EnBelier ? " ; LA REMORQUE EST PROTÉGÉE" : "")}");
            caleJusqua = Time.time + Reglages.dureeCale;
            cogne = true;
            Lacher();
        }

        // CELLE DE DERRIÈRE NE RESTE PLUS EN ARRIÈRE (2026-12-28, Benjamin : « à chaque fois […] il y a une confrontation […] elle est toujours bloquée à
        // l'arrière » ; simulé : le Hill calait contre son capot, elle restait derrière lui à 2 km/h, à 100 m de John en 5 s). En retard, elle a le moteur de
        // celle de devant ; celui qu'elle vient de percuter ne l'arrête plus, elle le pousse et passe.
        const float EnRetardDe = 6f;   // m derrière sa place
        bool Presse => Escorte && (Devant || (Proie && Ordre != Consigne.Route && Ordre != Consigne.Arret && Plat(Proie.transform.position - transform.position).magnitude > LongueurConvoi + DerriereRemorque + EnRetardDe));
        public bool VientDePercuter(VehiculeAMoteur v) => v && v == percute && Time.time < percuteJusqua;   // (celui qu’elle vient de percuter)
        VehiculeAMoteur percute;
        float percuteJusqua = -1f;

        // Il l'a eu : il reprend sa place derrière John.
        public void APercute()
        {
            percute = Cible;
            percuteJusqua = Time.time + 3.5f;
            souffleJusqua = Time.time + ReposEscorte;
            Donner(Consigne.Fermer);
        }

        // Carambolages : son pick-up vient de toucher le convoi.
        public void ATouche()
        {
            degageJusqua = Time.time + 0.6f;
            if (FonceDansLaRemorque) FinirBelier();
            if (epauleDepuis < 0f) return;
            FinirEpaule();
        }

        void FinirEpaule()
        {
            epauleDepuis = -1f;
            prochaineEpaule = Time.time + (Reglages ? Reglages.ReposCoups : 1.7f);
        }

        void FinirBelier()
        {
            belierDepuis = belierFonce = -1f;
            prochainBelier = Time.time + (Reglages ? Random.Range(Reglages.reposBelier.x, Reglages.reposBelier.y) : 12f);
            dernierBelier = Time.time;
        }

        // Une balle a touché quelqu'un dedans : il laisse la remorque.
        public void LacherLaRemorque()
        {
            if (!EnBelier) return;
            FinirBelier();
            hesiteJusqua = Time.time + 1f;
            Dire?.Invoke("touché par une balle, il abandonne ; LA REMORQUE EST PROTÉGÉE");
        }

        const float EntreBeliers = 5f;   // s
        bool PeutBelier(Transform t, float z, float x, float vp)
        {
            if (!Remorque || !Reglages || Reglages.degatsBelier <= 0f || !VoitLaProie || vp < 4f || epauleDepuis >= 0f) return false;
            if (Time.time < prochainBelier || Time.time < hesiteJusqua || Time.time < degageJusqua) return false;
            if (Time.time >= dernierBelier && Time.time < dernierBelier + EntreBeliers) return false;   // (« >= » : l'horloge repart à 0 à chaque Play)
            if (Vector3.Angle(Plat(t.forward), Plat(Remorque.transform.forward)) > 30f) return false;     // (pas en plein virage)
            if (Ordre == Consigne.Fermer) return z < -LongueurConvoi && z > -(LongueurConvoi + DerriereRemorque + 8f) && Mathf.Abs(x) < 5f;
            if (Mathf.Abs(x) < 2.6f || Mathf.Abs(x) > 7f || z < -(LongueurConvoi + 3f)) return false;
            return Ordre == Consigne.Flanquer ? z < 4f : Ordre == Consigne.Barrer && !belierEnPassant && z < -3f;
        }

        // Par derrière : il lève le pied une seconde, puis il fonce. Par le côté : il se met à hauteur de la remorque, puis il se rabat dedans.
        void Belier(Transform t, float vp, out Vector3 vise, out float allure)
        {
            var caisse = Remorque.transform;
            Vector3 milieu = caisse.TransformPoint(Remorque.center), ax = Plat(caisse.forward).normalized, bx = Plat(caisse.right).normalized;
            Vector3 rel = Plat(t.position - milieu);
            float zt = Vector3.Dot(rel, ax), xt = Vector3.Dot(rel, bx), depuis = Time.time - belierDepuis;
            if (belierDerriere)
            {
                if (belierFonce < 0f && depuis > 0.8f) belierFonce = Time.time;
                vise = milieu;
                allure = FonceDansLaRemorque ? vp + 8f : Mathf.Max(0f, vp - 1f);
            }
            else
            {
                float sens = xt < 0f ? -1f : 1f;
                if (belierFonce < 0f && Mathf.Abs(zt) < 2.2f && Mathf.Abs(xt) < 6f) belierFonce = Time.time;
                vise = milieu + ax * (zt + (FonceDansLaRemorque ? 5.5f : 10f)) + bx * (sens * (FonceDansLaRemorque ? -0.8f : ecartDouble));
                allure = Mathf.Max(0f, vp + (FonceDansLaRemorque ? 2f : 0f) + Mathf.Clamp(-zt * 1.5f, -5f, 7f));
            }
            Etat = FonceDansLaRemorque ? "fonce dans ta remorque" : "vise ta remorque";
            if (vp < 3f || (FonceDansLaRemorque ? Time.time - belierFonce > (belierDerriere ? 3.5f : 1.6f) : depuis > 4f))
            {
                Dire?.Invoke("n'a pas réussi à toucher la remorque");
                FinirBelier();
            }
        }

        // Le joueur s'est dégagé : à refaire, avec encore des coups avant.
        void Lacher()
        {
            if (EnBelier) FinirBelier();
            epauleDepuis = -1f;
            barre = enFace = pivote = plante = false;
            epaules = Reglages ? Reglages.Epaules : 1;
            prochaineEpaule = Time.time + 0.5f;
        }

        // Le joueur l'a passé : un moment de surprise.
        void Surprendre()
        {
            Lacher();
            if (Random.value < 0.6f) epaules = 0;   // (il ne recommence pas toujours pareil : souvent, il repasse devant sans taper)
            hesiteJusqua = Time.time + (Reglages ? Reglages.Repit : 1.5f);
        }

        // Où le joueur serait s'il avait continué tout droit depuis « tempsReaction » : son coup de volant ne se voit pas tout de suite.
        void Retard(out Vector3 lieu, out Vector3 avant)
        {
            // (parfois il devine de quel côté le joueur part ; tiré au sort toutes les deux secondes : on ne sait jamais d'avance)
            if (Time.time > prochainFlair) { prochainFlair = Time.time + Random.Range(1.6f, 2.6f); devine = Reglages && Random.value < Reglages.Devine; }
            float retard = devine ? 0.1f : Reglages ? Reglages.Reaction : 0.8f;
            if (devine) foreach (var vu in vus) if (vu.quand <= Time.time - retard) dernierVu = vu;
            while (vus.Count > 0 && vus.Peek().quand <= Time.time - retard) dernierVu = vus.Dequeue();
            if (dernierVu.quand <= 0f || Time.time - dernierVu.quand > 2.5f) { lieu = Proie.transform.position; avant = Plat(Proie.transform.forward).normalized; return; }
            avant = dernierVu.avant;
            lieu = dernierVu.lieu + avant * (dernierVu.vitesse * (Time.time - dernierVu.quand));
        }

        // Son pied sur l'accélérateur : à l'arrêt, le temps d'enclencher ; puis ça monte. Près du joueur, son moteur ne tire pas plus que repriseHill.
        float Doser(VehiculeAMoteur v)
        {
            if (Mathf.Abs(v.Vitesse) < 0.5f && elan <= 0f)
            {
                if (repartA < 0f) repartA = Time.time + Random.Range(0.4f, 0.8f);
                if (Time.time < repartA && !Escorte) return 0f;   // (à John : tout de suite. Elle attendait, se croyait coincée et reculait ; journal du 29/12)
            }
            repartA = -1f;
            elan = Mathf.MoveTowards(elan, 1f, Time.deltaTime / 1.4f);
            if (Presse) return Mathf.Lerp(0.6f, 1f, elan);   // (elle ouvre la route : John ne doit pas l'attendre)
            bool pres = Ordre != Consigne.Route && Proie && Plat(Proie.transform.position - v.transform.position).magnitude < 45f;
            float lance = Mathf.InverseLerp(6f, 14f, v.Vitesse);   // (lancé, il rattrape ; c'est son démarrage qui ne doit pas être celui d'une fusée)
            float reprise = Reglages ? Mathf.Lerp(Reglages.Reprise, 27f, pres ? lance : Mathf.Max(0.5f, lance)) : 24f;
            return Mathf.Clamp01(Mathf.Lerp(0.4f, 1f, elan) * reprise / Mathf.Max(1f, v.AccelerationKmh * v.FacteurMoteur));
        }

        // Ce qu'il pèse dans un choc : calé, on le pousse ; planté devant ou à l'arrêt, il tient.
        void Peser()
        {
            var p = PareChocs.De(vehicule);
            p.Masse = Cale ? 0.8f : FreinAMain && Reglages ? Reglages.poidsBlocage : (barre || enFace || Ordre == Consigne.Arret) && Reglages ? Reglages.poidsBarrage : 1.2f;
            p.Adherence = Cale ? 5f : 12f;
        }

        // Ce qu'on voit : le capot qui fume (il a calé ; un peu, ensuite), les pneus quand il freine devant le joueur.
        void Update()
        {
            if (!vehicule || Time.deltaTime <= 0f) return;
            Peser();
            if (Ordre == Consigne.Route && tournee) traces.Marquer(transform.position); else traces.Effacer();
            if (Time.time < prochaineFumee) return;
            bool derape = (barre || enFace) && Mathf.Abs(vehicule.Vitesse) > 1.5f && !Cale;
            if (!Cale && !cogne && !derape) return;
            prochaineFumee = Time.time + (Cale ? 0.05f : derape ? 0.04f : 0.3f);
            if (derape)
                for (int c = -1; c <= 1; c += 2)
                    EclatsDeChoc.Fumer(transform.TransformPoint(new Vector3(c * 0.8f, 0.25f, -1.4f)), new Color(0.9f, 0.9f, 0.9f, 0.4f), 0.8f, Vector3.up * 0.4f);
            if (Cale || cogne)
                EclatsDeChoc.Fumer(transform.TransformPoint(new Vector3(0f, 1.25f, 1.7f)), Cale ? new Color(0.3f, 0.3f, 0.32f, 0.6f) : new Color(0.65f, 0.65f, 0.67f, 0.35f), Cale ? 0.9f : 0.55f, Vector3.up * 1.6f);
        }

        // ───── Le volant et les pédales ─────

        public bool Commandes(VehiculeAMoteur v, out float gaz, out float frein, out float tourner)
        {
            gaz = frein = tourner = 0f;
            var t = v.transform;
            if (Proie) vus.Enqueue(new Vu { quand = Time.time, vitesse = Proie.Vitesse, lieu = Proie.transform.position, avant = Plat(Proie.transform.forward).normalized });
            while (vus.Count > 600) vus.Dequeue();
            if (Mathf.Abs(v.Vitesse) < 0.3f && Ordre == Consigne.Arret) elan = 0f;
            if (Ordre == Consigne.Derive) { Deriver(v, out frein, out tourner); return true; }
            if (Ordre == Consigne.Arret || (!Proie && Ordre != Consigne.Route)) { frein = 1f; Etat = "arrêté"; return true; }
            if (Cale) { frein = 0.35f; Etat = $"a calé, il repart dans {caleJusqua - Time.time:0} s"; return true; }
            if (Time.time < ecarteJusqua) { frein = 1f; Etat = $"écarté, il repart dans {ecarteJusqua - Time.time:0} s"; return true; }
            if (Time.time < reculeJusqua) { gaz = -0.7f; tourner = sensRecul; Etat = "coincé : il recule"; return true; }

            Vector3 vise;
            float allure;
            bool enArriere = false, eviteLaProie = false, libreDePasser = false;
            pivote = false;
            bool loin = Ordre != Consigne.Route && (!VoitLaProie || LoinDuJoueur(t));
            v.FacteurMoteur = (Reglages ? Reglages.moteurHill : 1.2f) * (Ordre == Consigne.Route ? 1f : Presse ? MoteurDevant : loin ? Loin : Pres);
            if (Ordre == Consigne.Route) { eviteLaProie = true; Rouler(t, out vise, out allure); }
            else if (ProieAPied) VersLePieton(t, out vise, out allure);
            else if (Escorte) { eviteLaProie = true; Escorter(v, out vise, out allure, out enArriere); }
            else Chasser(v, loin, out vise, out allure, out eviteLaProie, out libreDePasser, out enArriere);
            if (enArriere) { gaz = -0.6f; elan = 0f; return true; }

            Vector3 vers = Plat(vise - t.position);
            float angle = vers.sqrMagnitude < 0.04f ? 0f : Vector3.SignedAngle(Plat(t.forward), vers, Vector3.up);

            // ce qui gêne : la direction la plus libre autour de celle qu'il veut
            float portee = 7f + Mathf.Abs(v.Vitesse) * 0.9f, libre = portee;
            float mieux = float.MinValue, choisi = angle;
            if (!pivote)
                foreach (float ecart in Eventail)
                {
                    float a = Mathf.Clamp(angle + ecart, -100f, 100f);
                    float l = Libre(t, a, portee, eviteLaProie, out bool surLaProie);
                    float note = l / portee * 2f - Mathf.Abs(ecart) / 60f;
                    if (note <= mieux) continue;
                    mieux = note;
                    choisi = a;
                    libre = surLaProie || libreDePasser ? portee : l;   // (derrière elle, il ne freine pas : elle avance)
                    if (ecart == 0f && l >= portee) break;
                }

            float braquage = Mathf.Atan(2f * v.Empattement * Mathf.Sin(Mathf.Clamp(choisi, -90f, 90f) * Mathf.Deg2Rad) / Mathf.Clamp(Mathf.Min(libre, vers.magnitude), 4f, 11f)) * Mathf.Rad2Deg;
            tourner = pivote ? 0f : Mathf.Clamp(braquage / Mathf.Max(1f, v.BraquageReel), -1f, 1f);
            float voulait = allure;
            if (!pivote)
            {
                allure = Mathf.Min(allure, Mathf.Lerp(VitesseMax, 5.5f, Mathf.Clamp01((Mathf.Abs(choisi) - 8f) / 52f)));
                // (seulement si quelque chose est là : route dégagée, ce calcul le bloquait à 81 km/h, moteur poussé ou pas)
                if (libre < portee - 0.01f) allure = Mathf.Min(allure, Mathf.Sqrt(18f * Mathf.Max(0f, libre - 1.5f)) + 1f);
            }
            if (allure < 0.3f) frein = 1f;
            else if (v.Vitesse < allure - 0.3f) gaz = Time.time < hesiteJusqua ? 0f : Doser(v);
            else if (v.Vitesse > allure + 0.6f) frein = Mathf.Clamp01((v.Vitesse - allure) / 2f);

            if (Time.time < hesiteJusqua && v.Vitesse < 1.5f) frein = 1f;   // (lancé, il lève juste le pied)
            if (gaz <= 0f) { elan = Mathf.MoveTowards(elan, 0f, Time.deltaTime * 2f); if (Mathf.Abs(v.Vitesse) < 0.3f && allure < 0.3f) repartA = -1f; }

            // coincé : les gaz, et il n'avance pas
            // (l'escorte, le nez dans la haie : elle n'a même plus de quoi accélérer, elle y restait)
            if (Mathf.Abs(v.Vitesse) < 0.6f && (gaz > 0f && allure > 2f || (Escorte && voulait > 2f)))
            {
                if (coinceDepuis < 0f) coinceDepuis = Time.time;
                if (Time.time - coinceDepuis > (Escorte ? 1.4f : 0.9f))
                {
                    reculeJusqua = Time.time + 1f;
                    sensRecul = choisi > 0f ? -1f : 1f;
                    coinceDepuis = -1f;
                }
            }
            else coinceDepuis = -1f;
            return true;
        }

        // Plus personne au volant : le pied quitte la pédale, le volant tourne tout seul, il ralentit, puis il ne bouge plus.
        float deriveDepuis, sensDerive;
        void Deriver(VehiculeAMoteur v, out float frein, out float tourner)
        {
            float t = Time.time - deriveDepuis;
            tourner = sensDerive * Mathf.Clamp01(t / 0.8f);
            frein = Mathf.Abs(v.Vitesse) < 1.5f ? 1f : Mathf.Lerp(0f, 0.45f, (t - 0.3f) / 0.8f);
            elan = 0f;
            Etat = "plus personne au volant";
        }

        // De carrefour en carrefour, jusqu'au dernier point ; il ralentit avant de tourner.
        void Rouler(Transform t, out Vector3 vise, out float allure)
        {
            float allureRoute = (tournee || rejoint) && Reglages ? Reglages.vitesseTournee / 3.6f * (rejoint ? hate : 1f) : vitesseRoute;
            if (Meneur)
            {
                if (Meneur.rejoint && Reglages) allureRoute = Mathf.Max(allureRoute, Reglages.vitesseTournee / 3.6f * Meneur.hate);   // (l'autre se presse : il ne se laisse pas distancer)
                float trop = Plat(Meneur.transform.position - t.position).magnitude - DerriereMeneur;
                if (!Meneur.traces.Devant(t.position, 6f + Mathf.Abs(vehicule.Vitesse) * 0.3f, out vise)) vise = Meneur.transform.position;
                allure = trop < -3f ? 0f : Mathf.Clamp(Mathf.Max(0f, Meneur.vehicule.Vitesse) + trop * 0.6f, 0f, allureRoute * 1.1f);
                Etat = "roule derrière l'autre";
                return;
            }
            while (trajet.Count > 1 && (Plat(trajet[0] - t.position).magnitude < (tournee ? 6f : 9f) || (Plat(trajet[0] - t.position).magnitude < 25f && Vector3.Dot(t.forward, trajet[0] - t.position) < 0f))) trajet.RemoveAt(0);
            Etat = tournee ? "roule sur les routes" : "rentre à son poste";
            if (trajet.Count == 0) { vise = t.position; allure = 0f; Arrive = true; return; }
            vise = trajet[0];
            float reste = Plat(vise - t.position).magnitude;
            allure = allureRoute;
            if (trajet.Count == 1) allure = Mathf.Min(allure, Mathf.Sqrt(8f * Mathf.Max(0f, reste - 2.5f)));
            else if (Vector3.Angle(Plat(trajet[0] - t.position), Plat(trajet[1] - trajet[0])) > 30f) allure = Mathf.Min(allure, Mathf.Sqrt(121f + 14f * Mathf.Max(0f, reste - 10f)));
            if (trajet.Count == 1 && reste < 3.2f) { trajet.Clear(); allure = 0f; Arrive = true; }
        }

        // Il débouche devant lui ou de côté : il lève le pied, il ne l'emboutit pas à pleine vitesse (simulé : 80 km/h de face).
        float SansEcraser(Transform t) => !Proie ? VitesseMax : 5f + Mathf.Sqrt(14f * Mathf.Max(0f, Plat(Proie.transform.position - t.position).magnitude - 22f));

        void VersLePieton(Transform t, out Vector3 vise, out float allure)
        {
            vise = ProieAPied.position;
            allure = Mathf.Clamp(Plat(vise - t.position).magnitude - 8f, 0f, 14f);
            Etat = "vient vers John à pied";
        }

        // Où il est par rapport au joueur : z devant, x à droite (m).
        void Place(Transform t, out float z, out float x)
        {
            Vector3 rel = Plat(t.position - Proie.transform.position);
            z = Vector3.Dot(rel, Plat(Proie.transform.forward).normalized);
            x = Vector3.Dot(rel, Plat(Proie.transform.right).normalized);
        }

        // Encore loin, ou sur l'autre route d'un carrefour : par ses traces, pas à travers la haie.
        bool LoinDuJoueur(Transform t)
        {
            Place(t, out float z, out float x);
            return z < -(LongueurConvoi + 5f) || Mathf.Abs(x) > (z < 0f ? 7f : 14f) || z > 75f;   // (derrière et à plus de 7 m de côté : pas encore dans sa rue)
        }

        // ───── L'escorte de John ─────

        const float ReposEscorte = 4f, ElanEscorte = 8f;   // s entre deux ; m/s de plus que celui qu'il percute

        void Escorter(VehiculeAMoteur v, out Vector3 vise, out float allure, out bool enArriere)
        {
            enArriere = Cede = false;
            var t = v.transform;
            var p = Proie.transform;
            Vector3 f = Plat(p.forward).normalized, r = Plat(p.right).normalized, ici = p.position;
            Place(t, out float z, out float x);
            float vp = Mathf.Max(0f, Proie.Vitesse);
            bool tresLoin = z < -(LongueurConvoi + DerriereRemorque + 25f);
            if (Ordre == Consigne.Percuter && Cible && !tresLoin)
            {
                Place(Cible.transform, out float cz, out float cx);
                if (cz > 3.5f && z < 2.5f)
                {
                    // l'autre est devant John : il remonte d'abord le long du convoi
                    if (z < 1f - LongueurConvoi || cote == 0f) ChoisirCote(p, r);
                    vise = ici + f * (z + 11f) + r * (cote * ecartDouble);
                    allure = Mathf.Max(vp + avantageDouble, 9f);
                    Etat = "remonte pour te dégager";
                }
                else if (Devant && z > 3.5f && cz < z - 1f && cz > -8f)
                {
                    // l'autre est entre elle et John, ou à la portière de John : elle freine devant lui, il lui rentre dedans
                    vise = ici + f * (z + 10f) + r * Mathf.Clamp(cx, -ecartDouble, ecartDouble);
                    allure = Mathf.Max(0f, Mathf.Min(vp, Cible.Vitesse) - 6f);
                    Etat = "freine devant un Hill";
                }
                else
                {
                    vise = Cible.transform.position + Cible.transform.forward * (Mathf.Max(0f, Cible.Vitesse) * 0.3f) + r * (Mathf.Abs(cx) > 1.5f ? Mathf.Sign(cx) * 0.5f : 0f);
                    allure = Mathf.Max(8f, Cible.Vitesse + ElanEscorte);
                    Etat = "fonce dans un Hill";
                }
                SansToucher(v, z, x, vp, ref vise, ref allure);
                return;
            }
            if (Devant) RoulerDevant(v, z, x, vp, out vise, out allure, out enArriere);
            else SuivreDerriere(v, z, x, vp, out vise, out allure);
        }

        void SuivreDerriere(VehiculeAMoteur v, float z, float x, float vp, out Vector3 vise, out float allure)
        {
            var t = v.transform;
            var p = Proie.transform;
            Vector3 f = Plat(p.forward).normalized, r = Plat(p.right).normalized, ici = p.position;
            Etat = "te suit";
            if (z > -3f)
            {
                // devant John (il vient d'en percuter un) : il s'écarte et le laisse passer
                vise = ici + f * (z + 9f) + r * ((x < 0f ? -1f : 1f) * ecartDouble);
                allure = Mathf.Max(0f, vp - 5f);
                return;
            }
            if (Piste == null || !Piste.Devant(t.position, 9f + v.Vitesse * 0.45f, out vise)) vise = ici;
            float trop = Plat(t.position - ici).magnitude - (LongueurConvoi + DerriereRemorque);
            allure = trop > 25f ? VitesseMax : trop > 0f ? Mathf.Min(VitesseMax, vp + Mathf.Sqrt(9f * trop)) : Mathf.Max(0f, vp + trop);
            Ceder(v, vp, ref vise, ref allure);
            SansToucher(v, z, x, vp, ref vise, ref allure);
        }

        // ELLE LAISSE PASSER CELLE DE DEVANT (2026-12-29, Benjamin : « il faudrait que la voiture arrière laisse passer la voiture avant pour aller à son poste ») :
        // tant que l'autre est derrière John, celle-ci serre à droite et ralentit ; passée, elle lui laisse la place devant elle.
        public PiloteTraqueHill LaissePasser { get; set; }
        // Celle de devant : l'autre, qu'elle doit doubler par la gauche.
        public PiloteTraqueHill Suiveuse { get; set; }
        public bool Cede { get; private set; }
        float cedeDepuis = -1f, cedePlusAvant;
        const float CedeA = 55f, CedeAuPlus = 9f, CedeRepos = 5f;   // m ; s (l'autre est bloquée ailleurs : elle ne l'attend pas sans fin)
        void Ceder(VehiculeAMoteur v, float vp, ref Vector3 vise, ref float allure)
        {
            var c = LaissePasser;
            float cz = 0f;
            if (c) Place(c.transform, out cz, out _);
            Vector3 rel = c ? Plat(c.transform.position - v.transform.position) : Vector3.zero;
            if (Devant || !c || c.Cale || cz > -3f || rel.magnitude > CedeA) { cedeDepuis = -1f; return; }
            if (Time.time < cedePlusAvant) return;
            if (cedeDepuis < 0f) cedeDepuis = Time.time;
            if (Time.time - cedeDepuis > CedeAuPlus) { cedeDepuis = -1f; cedePlusAvant = Time.time + CedeRepos; return; }
            Etat = "laisse passer celle de devant";
            float devance = Vector3.Dot(rel, Plat(v.transform.forward).normalized);
            if (devance > 6f) { allure = Mathf.Min(allure, Mathf.Max(0f, c.vehicule.Vitesse + (devance - 14f) * 0.7f)); return; }
            Cede = true;
            allure = Mathf.Min(allure, Mathf.Max(5f, vp * 0.55f));
            Vector3 vers = Plat(vise - v.transform.position);
            if (vers.sqrMagnitude < 1f || Vector3.Angle(vers, Plat(v.transform.forward)) > 20f) return;   // (elle tourne : elle ne se déporte pas)
            if (Carte && Carte.AuBordDroit(v.transform.position, v.transform.forward, 11f, AuBord, out var bord)) vise = bord;
            else { vers.Normalize(); vise += new Vector3(vers.z, 0f, -vers.x) * 2.2f; }
        }

        // Qui s'occupe de qui : chacun fonce dans un Hill qui poursuit John de près, d'abord celui qui s'en prend à la remorque (2026-12-28, Benjamin : « ils font
        // attention à ce que la cargaison, elle est pas touchée […] à la base, on a des hommes de main pour être protégé de ça ») : même en reprenant son
        // souffle, même un peu derrière elle. Ensuite celui qui barre la route à John ; sinon il reste derrière John.
        const float PresDeJohn = 40f;   // m
        public static float DevantPercute = 3f;
        public static void Repartir(List<PiloteTraqueHill> escorte, List<PiloteTraqueHill> enChasse)
        {
            foreach (var e in escorte)
            {
                if (e.Ordre != Consigne.Fermer && e.Ordre != Consigne.Percuter) continue;
                PiloteTraqueHill mieux = null;
                float note = float.MaxValue;
                foreach (var h in enChasse)
                    {
                        if (e.Souffle && !h.EnBelier) continue;
                        if (h.Cale || Plat(h.transform.position - e.Proie.transform.position).magnitude > PresDeJohn) continue;
                        // (celle de devant garde sa place : l'autre s'en occupe ; seule, seulement ceux qui sont devant lui)
                        if (e.Devant && (escorte.Count > 1 || Vector3.Dot(h.transform.position - e.Proie.transform.position, e.Proie.transform.forward) < DevantPercute)) continue;
                        // (John roule : elle ne ralentit pas pour un Hill qui est derrière elle)
                        if (!e.Devant && e.Proie.Vitesse > 4f && Vector3.Dot(h.transform.position - e.transform.position, e.Proie.transform.forward) < (h.EnBelier ? -8f : -3f)) continue;
                        bool pris = false;
                        foreach (var a in escorte) if (a != e && a.Ordre == Consigne.Percuter && a.Cible == h.vehicule) pris = true;
                        if (pris) continue;
                        float n = Plat(h.transform.position - e.transform.position).magnitude - (h.EnBelier ? 60f : 0f) - (h.EnBarrage ? 15f : 0f) - (e.Cible == h.vehicule ? 8f : 0f);
                        if (n < note) { note = n; mieux = h; }
                    }
                e.Cible = mieux ? mieux.vehicule : null;
                e.Donner(mieux ? Consigne.Percuter : Consigne.Fermer);
            }
        }

        // ───── La chasse ─────

        void Chasser(VehiculeAMoteur v, bool loin, out Vector3 vise, out float allure, out bool eviteLaProie, out bool libreDePasser, out bool enArriere)
        {
            var t = v.transform;
            var p = Proie.transform;
            Vector3 f = Plat(p.forward).normalized, r = Plat(p.right).normalized, ici = p.position;
            Place(t, out float z, out float x);
            float vp = Mathf.Max(0f, Proie.Vitesse), dt = Mathf.Max(0.001f, Time.deltaTime);
            float derive = Mathf.Clamp((x - dernierX) / dt, -12f, 12f);
            dernierX = x;
            eviteLaProie = libreDePasser = enArriere = false;

            // il est en face, le joueur roule vers lui : en travers de la route
            if (!enFace && !barre && VoitLaProie && z > 12f && z < 75f && Mathf.Abs(x) < 9f && vp > 3f && Vector3.Dot(Plat(t.forward).normalized, f) < 0.2f)
            {
                enFace = true;
                CommencerATourner(t, x);
                Dire?.Invoke($"en face, à {z:0} m : il se met en travers");
            }
            if (enFace)
            {
                if (z < 1f || Mathf.Abs(x) > 14f) Surprendre();
                else
                {
                    Pivoter(v, 9f);
                    vise = t.position + t.forward * 8f;
                    allure = 0f;
                    Etat = "en travers de ta route";
                    return;
                }
            }

            // devant : il reste devant, il freine, il finit en travers
            if (barre && (z < 2f || Mathf.Abs(x) > 5.5f)) { Dire?.Invoke("le joueur s'est dégagé"); Surprendre(); }
            // on le pousse : il freine, il ne se replace pas ; écarté du passage, il lui faut un moment pour repartir
            bool traine = PareChocs.De(v).Traine;
            if (pousse && (!traine || z < 1.2f) && (z < 2.8f || Mathf.Abs(x) > 2f))
            {
                pousse = false;
                Dire?.Invoke("écarté du passage");
                Lacher();
                ecarteJusqua = Time.time + (Reglages ? Reglages.repitEcarte : 2f);
            }
            pousse = traine;
            if (z > 0f && traine)
            {
                epauleDepuis = -1f;
                vise = t.position + t.forward * 8f;
                allure = 0f;
                Etat = "tu le pousses";
                return;
            }
            if (!barre && Ordre == Consigne.Barrer && Time.time > hesiteJusqua && !loin && z > 6.5f && z < 30f && Mathf.Abs(x) < 2.4f)
            {
                barre = true;
                epauleDepuis = -1f;
                axeBarrage = Vector3.zero;
                Dire?.Invoke($"devant lui, il freine (le joueur à {vp * 3.6f:0} km/h)");
            }
            if (barre)
            {
                libreDePasser = true;
                // il se remet devant le joueur, là où il croit qu'il est, sans donner de grand coup de volant
                Retard(out var la, out var axe);
                float ecart = Vector3.Dot(Plat(t.position - la), new Vector3(axe.z, 0f, -axe.x));
                vise = la + axe * (Vector3.Dot(Plat(t.position - la), axe) + 10f);
                Etat = "freine devant toi";
                if (plante)
                {
                    Pivoter(v, 5f);
                    allure = 0f;
                    Etat = "en travers devant toi";
                    if (vp > 1.5f || z < 11f) { loinDepuis = -1f; return; }
                }
                if (vp < 1.5f && z > 9f)
                {
                    // il s'est arrêté plus loin, ou il recule : on revient sur lui, le temps de s'en rendre compte
                    allure = 0f;
                    if (loinDepuis < 0f) loinDepuis = Time.time;
                    enArriere = Time.time - loinDepuis > 1.2f && Vector3.Dot(Plat(t.forward).normalized, f) > 0.6f;
                    Etat = "revient sur toi";
                    return;
                }
                loinDepuis = -1f;
                // le joueur s'est décalé : il se remet devant en freinant moins ; il n'accélère pas pour garder sa place
                bool enFaceDeLui = Mathf.Abs(ecart) < 1.7f;
                allure = !enFaceDeLui && z < 16f ? Mathf.Max(3f, vp + (z < 7.5f ? RattrapeEcart : 0f)) : z < 16f ? Mathf.Max(0f, vp - 6f) : Mathf.Max(4f, vp * 0.6f);
                if (v.Vitesse < 5f && vp < 7f)
                {
                    if (axeBarrage == Vector3.zero) CommencerATourner(t, x);
                    plante = true;
                    Pivoter(v, 5f);
                    allure = 0f;
                    Etat = "en travers devant toi";
                }
                return;
            }

            if (!EnBelier && PeutBelier(t, z, x, vp))
            {
                belierDepuis = Time.time;
                belierFonce = -1f;
                belierDerriere = Ordre == Consigne.Fermer;
                if (Ordre == Consigne.Barrer) belierEnPassant = true;
                Dire?.Invoke($"vise la remorque, {(belierDerriere ? "par derrière" : "par le côté")}");
            }
            if (EnBelier) { Belier(t, vp, out vise, out allure); return; }

            if (Ordre == Consigne.Fermer && !(z < -(LongueurConvoi + DerriereRemorque + 25f)))
            {
                float trop = Plat(t.position - ici).magnitude - (LongueurConvoi + DerriereRemorque);
                Etat = "reste derrière toi";
                if (z > -3f)
                {
                    // il l'a dépassé (un carrefour) : il le laisse repasser devant
                    vise = t.position + t.forward * 8f;
                    allure = Mathf.Max(0f, vp - 5f);
                    return;
                }
                if (Piste == null || !Piste.Devant(t.position, 9f + v.Vitesse * 0.45f, out vise)) vise = ici;
                allure = trop > 0f ? Mathf.Min(VitesseMax, vp + Mathf.Sqrt(9f * trop)) : Mathf.Max(0f, vp + trop);
                SansToucher(v, z, x, vp, ref vise, ref allure);
                return;
            }
            if (loin)
            {
                allure = z > -LongueurConvoi ? Mathf.Min(VitesseMax, Mathf.Max(SansEcraser(t), Vector3.Dot(Plat(t.forward).normalized, f) > 0.6f ? vp + 7f : 0f)) : VitesseMax;
                if (Piste != null && Piste.Devant(t.position, 9f + v.Vitesse * 0.45f, out vise)) Etat = VoitLaProie ? "te rattrape" : "suit tes traces";
                else { vise = ici; Etat = "fonce vers toi"; }
            }
            else if (z < -2.5f)
            {
                if (z < 1f - LongueurConvoi) ChoisirCote(p, r);
                if (cote == 0f) cote = x < 0f ? -1f : 1f;
                vise = ici + f * (z + 11f) + r * (cote * ecartDouble);
                allure = Mathf.Max(vp + avantageDouble, 9f);
                eviteLaProie = z < 1f - LongueurConvoi;
                Etat = $"remonte par la {(cote < 0f ? "gauche" : "droite")}";
            }
            else
            {
                if (cote == 0f) cote = x < 0f ? -1f : 1f;
                libreDePasser = true;
                bool peut = Reglages && epauleDepuis < 0f && Time.time > prochaineEpaule && Time.time > degageJusqua && vp > 3f
                    && z > devantPortiere - 2.6f && z < devantPortiere + 1.4f && Mathf.Abs(x) > 2.6f && Mathf.Abs(x) < 6.5f;
                if (peut && (Ordre == Consigne.Flanquer || epaules > 0))
                {
                    cote = x < 0f ? -1f : 1f;
                    epaules--;
                    epauleDepuis = Time.time;
                }
                if (epauleDepuis >= 0f)
                {
                    float a = Time.time - epauleDepuis;
                    bool elan = a < PriseDElan;
                    vise = ici + f * (z + (elan ? 8f : 5.5f)) + r * (cote * (elan ? ecartDouble + 1f : -0.8f));
                    allure = Mathf.Max(0f, vp + (elan ? 1f : 2f) + Mathf.Clamp(devantPortiere - z, -3f, 3f));
                    Etat = elan ? "s'écarte pour te taper" : "te donne un coup d'épaule";
                    if (a > 1.4f) FinirEpaule();
                    return;
                }
                if (Ordre == Consigne.Flanquer)
                {
                    // à hauteur de sa portière : il lui bouche ce côté
                    vise = ici + f * (z + 10f) + r * (cote * (Time.time < degageJusqua ? 5f : 4.1f));
                    allure = Mathf.Max(0f, vp + Mathf.Clamp((devantPortiere - z) * 1.8f, -5f, 6f));
                    Etat = "à ta hauteur";
                }
                else
                {
                    vise = ici + f * (z + (z < 5f ? 11f : 10f)) + r * (z < 5f ? cote * ecartDouble : 0f);
                    allure = vp + avantageDouble;
                    Etat = "passe devant toi";
                }
            }
            SansToucher(v, z, x, vp, ref vise, ref allure);
        }

        void CommencerATourner(Transform t, float x)
        {
            axeBarrage = Plat(t.forward).normalized;
            sensBarrage = x <= 0f ? 1f : -1f;
            if (Vector3.Dot(axeBarrage, Plat(Proie.transform.forward)) < 0f) sensBarrage = -sensBarrage;
        }

        // Le frein à main : il se met en travers en s'arrêtant.
        void Pivoter(VehiculeAMoteur v, float sous)
        {
            var t = v.transform;
            float tourne = Mathf.Abs(Vector3.SignedAngle(axeBarrage, Plat(t.forward), Vector3.up));
            pivote = v.Vitesse < sous && v.Vitesse > 0.6f && tourne < AngleBarrage;
            if (pivote) t.Rotate(0f, sensBarrage * Derapage * Time.deltaTime, 0f);
        }

        // Il ne rentre pas dans la remorque : derrière elle, il garde de quoi freiner ; à côté, trop près, il lève le pied et s'écarte. Elle compte là où elle
        // est vraiment : dans un virage, elle n'est pas dans l'axe du pick-up.
        void SansToucher(VehiculeAMoteur v, float z, float x, float vp, ref Vector3 vise, ref float allure)
        {
            var t = v.transform;
            if (z > -2.5f && z < 0f) z = -2.5f;
            if (z < -2.5f && z > -30f && Mathf.Abs(x) > 5.5f) allure = Mathf.Min(allure, vp + 7f);
            if (!Remorque || z > -1f) return;
            var caisse = Remorque.transform;
            Vector3 rel = Plat(t.position - caisse.TransformPoint(Remorque.center)), ax = Plat(caisse.forward).normalized, bx = Plat(caisse.right).normalized;
            float zt = Vector3.Dot(rel, ax), xt = Vector3.Dot(rel, bx), long_ = Remorque.size.z / 2f, large = Remorque.size.x / 2f + 1.1f;
            // quel que soit l'angle (il débouche d'une autre rue) : jamais plus vite vers elle que ce qu'il peut freiner
            Vector3 vers = -(ax * (zt - Mathf.Clamp(zt, -long_, long_)) + bx * (xt - Mathf.Clamp(xt, 1.1f - large, large - 1.1f)));
            float ecart = vers.magnitude;
            if (ecart > 0.1f)
            {
                vers /= ecart;
                float sien = Mathf.Abs(Vector3.Dot(t.forward, vers)) * DemiLongueur + Mathf.Abs(Vector3.Dot(t.right, vers)) * 1.1f;
                float trop = Vector3.Dot(t.forward * v.Vitesse - ax * vp, vers) - Mathf.Sqrt(14f * Mathf.Max(0f, ecart - sien - 0.6f)) - 0.5f;
                if (trop > 0f) allure = Mathf.Min(allure, Mathf.Max(0f, v.Vitesse - 1f - trop * 1.5f));
            }
            if (zt < -long_)
            {
                if (Mathf.Abs(xt) < large + 0.45f) allure = Mathf.Min(allure, vp + Mathf.Sqrt(12f * Mathf.Max(0f, -zt - long_ - DemiLongueur - 1.5f)));
            }
            else if (zt < long_ + DemiLongueur + 0.2f && Mathf.Abs(xt) < large + 1.05f)
            {
                if (Mathf.Abs(xt) < large + 0.55f && !(Escorte && Devant && zt > 0f)) allure = Mathf.Min(allure, Mathf.Max(0f, vp - 4f));
                vise += bx * ((xt > 0f ? 1f : -1f) * (large + 1.25f - Mathf.Abs(xt)) * 2.2f);
            }
        }

        // Par où passer : à gauche s'il y a la place (son côté de conducteur), sinon à droite.
        void ChoisirCote(Transform p, Vector3 r)
        {
            if (Devant && Suiveuse && Suiveuse.Cede) { cote = -1f; return; }   // (l'autre serre à droite)
            if (cote != 0f && Time.time < prochainCote) return;
            prochainCote = Time.time + 1.5f;
            float gauche = Place(p, -r), droite = Place(p, r);
            // (le deuxième prend l'autre côté : l'étau)
            cote = Ordre == Consigne.Flanquer ? (droite >= gauche - 1f ? 1f : -1f) : gauche >= droite - 1f ? -1f : 1f;
        }

        // La place sur ce côté du joueur (m, jusqu'à 8).
        static float Place(Transform p, Vector3 sens)
        {
            float libre = 8f;
            int n = Physics.RaycastNonAlloc(p.position + Vector3.up * 1f, sens, touches, 8f, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) if (!touches[i].transform.IsChildOf(p)) libre = Mathf.Min(libre, touches[i].distance);
            return libre;
        }

        float Libre(Transform t, float angle, float portee, bool eviteLaProie, out bool surLaProie)
        {
            surLaProie = false;
            Vector3 dir = Quaternion.Euler(0f, angle, 0f) * Plat(t.forward).normalized;
            int n = Physics.BoxCastNonAlloc(t.position + Vector3.up * 1.05f, new Vector3(1.05f, 0.4f, 0.2f), dir, touches, Quaternion.LookRotation(dir), portee + DemiLongueur, ~0, QueryTriggerInteraction.Ignore);
            float libre = portee;
            for (int i = 0; i < n; i++)
            {
                var c = touches[i].collider;
                if (touches[i].distance <= 0f || c is TerrainCollider || c.transform.IsChildOf(t) || c.GetComponentInParent<HommeDeMain>()) continue;
                bool elle = Proie && c.transform.IsChildOf(Proie.transform);
                if (elle && !eviteLaProie) continue;
                if (Ordre == Consigne.Percuter && Cible && c.transform.IsChildOf(Cible.transform)) continue;
                if (Escorte && VientDePercuter(percute) && c.transform.IsChildOf(percute.transform)) continue;
                if (Ordre == Consigne.Route && Meneur && c.transform.IsChildOf(Meneur.transform)) continue;   // (il garde sa distance)
                float d = Mathf.Max(0f, touches[i].distance - DemiLongueur);
                if (d < libre) { libre = d; surLaProie = elle; }
            }
            return libre;
        }
    }
}
