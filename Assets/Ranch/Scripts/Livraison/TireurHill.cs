using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // UN HILL QUI TIRE (2026-12-27, Benjamin : « quand on a une arme, les hommes de main, ils ripostent aussi avec des armes », « si on fait pas attention, on
    // peut vite mourir »). Descendu de son pick-up, il court s'abriter derrière ; il attend son tour, fait un pas de côté, tire deux ou trois balles, et
    // retourne se cacher. C'est à ce moment-là qu'on peut l'avoir ; de derrière son abri, sa tête dépasse à peine du capot.
    //  - Ils ne sortent pas tous ensemble (ReglagesLivraison.tireursEnsemble) ; touché, il se remet tout de suite à l'abri.
    //  - John introuvable (caché derrière sa remorque) : au bout d'un moment, l'un d'eux le contourne.
    // LE MÊME POUR L'HOMME DE JOHN (« allie » ; HommeDeJohn) : il s'abrite derrière le pick-up ou la remorque de John, et tire sur les Hill. Il ne va jamais
    // les contourner. Quand il est là, les Hill ont deux cibles : John, et lui.
    // Il ne reste jamais planté sous les balles (19e essai de Benjamin : « on le tirait dessus, il était bloqué ou il bougeait pas ») : un Hill le voit, il
    // tire tout de suite, abri ou pas (Riposter) ; touché, il se retourne contre celui qui l'a touché ; aucun abri : il change de place entre deux rafales.
    // LES HILL VOIENT CLAIR (2026-12-28, Benjamin : « ils allaient vers les hommes de main et ils tiraient dessus, alors que j'étais juste à côté », « s'ils
    // me voient, ils me tirent dessus », « qu'ils se mettent à couvert ») :
    //  - John vu, c'est lui (Note) ; de loin, pas tous sur lui : les autres s'occupent de ses hommes. Revu trois fois par seconde (Reconsiderer) ;
    //  - il apparaît à côté : le temps de réagir, il tire, abri ou pas (Surpris) ;
    //  - il s'abrite de tous ceux qui peuvent l'avoir, derrière n'importe quelle voiture arrêtée, accroupi (AccroupiPnj) ; il se relève pour tirer.
    // GuetHill l'appelle à chaque image tant que ça se bat (Combattre). Le pistolet, le bras, la balle : ArmePnj. Les abris : HommesEtVoitures.Abri.
    public class TireurHill : MonoBehaviour
    {
        enum Geste { Repos, Court, Cache, Sort, Tire, Touche }

        const float RayonContourne = 11f;   // m : à quelle distance de lui il va quand il le contourne

        static readonly List<TireurHill> tous = new List<TireurHill>();

        HommeDeMain homme;
        ArmePnj arme;
        LivraisonProtegee mission;
        Transform cible;
        bool allie;
        float delai = -1f;
        Vie vie;
        Geste geste;
        Vector3 cache, sortie, but;
        float jusqua, premierTir, prochainExamen, prochainOrdre, dernierVu, dernierPas;
        int tirsDebut, balles;
        Transform agresseur;              // le dernier qui l'a touché
        bool touche, contourne, rienVu;   // rienVu : sorti pour rien, il ne le voyait pas de là
        static Vector3 lieuJohn;
        static float vitesseJohn;
        static int mesureA = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() { tous.Clear(); mesureA = -1; vitesseJohn = 0f; }

        public static TireurHill De(HommeDeMain h, LivraisonProtegee m, bool allie = false)
        {
            var t = h.GetComponent<TireurHill>();
            if (t) return t;
            t = h.gameObject.AddComponent<TireurHill>();
            t.homme = h;
            t.mission = m;
            t.allie = allie;
            t.arme = ArmePnj.De(h.transform);
            t.arme.AvecJohn = allie;
            t.arme.Journal = LivraisonProtegee.NoterUnTirDePnj;
            t.vie = Vie.De(h);
            t.vie.Touche += (d, qui) => { t.touche = true; t.agresseur = qui; };
            return t;
        }

        void OnEnable() => tous.Add(this);
        void OnDisable() => tous.Remove(this);

        // Sorti de son abri (il tire, ou il y va).
        public bool Expose => !homme.AuSol && (geste == Geste.Sort || geste == Geste.Tire || geste == Geste.Touche);
        // (les Hill : ceux qui visent John se comptent entre eux ; un autre qui tire sur ses hommes ne leur prend pas leur tour)
        int Exposes { get { int n = 0; foreach (var t in tous) if (t != this && t.Expose && t.allie == allie && (allie || !SurJohn || t.SurJohn)) n++; return n; } }
        bool SurJohn => !allie && cible == mission.Joueur.transform;
        static bool UnContourne { get { foreach (var t in tous) if (t.contourne && t.Expose) return true; return false; } }

        static Vector3 Plat(Vector3 v) { v.y = 0f; return v; }
        ReglagesLivraison R => mission.Reglages;
        // Celui qu'il vise ; plus à viser : un autre.
        Transform Cible => cible ? cible : mission.Joueur.transform;
        bool LeVoit(Vector3 de) => mission.Hommes.Voit(de, Cible);

        // Le plus près, plutôt un qu'il voit. (« Autre » : le hasard partage les Hill entre John et son homme.)
        bool Choisir()
        {
            float mieux = float.MaxValue;
            Transform avant = cible;
            cible = null;
            foreach (var t in mission.Cibles(allie))
            {
                float loin = Reste(t.position);
                bool vu = mission.Hommes.Voit(transform.position, t);
                float note = allie ? loin * Random.Range(0.6f, 1.4f) + (vu ? 0f : 12f) - (t == avant ? 4f : 0f)
                    : Note(loin, vu && (loin > 40f || Degage(transform.position, t.position)), t == mission.Joueur.transform, t == avant, t == agresseur && Time.time - blesseA < 3f, DejaSurJohn >= R.Tireurs);
                note += mission.Delaisse(t);
                if (note < mieux) { mieux = note; cible = t; }
            }
            return cible;
        }

        // Un Hill : qui viser ? Le plus petit gagne. John vu passe avant ses hommes, sauf un homme à bout portant quand John est loin ; « assez » : ils sont
        // déjà assez sur lui (de près, ça ne compte pas).
        public static float Note(float loin, bool vu, bool john, bool meme, bool maTouche, bool assez)
        {
            float n = loin + (vu ? 0f : 12f) - (meme ? 4f : 0f) - (maTouche ? 8f : 0f);
            if (john) return vu ? n * 0.6f - 16f + (assez && !meme && loin > 12f ? 24f : 0f) : n - 3f;
            return vu && loin < 4f ? n - 10f : n;
        }
        int DejaSurJohn { get { int n = 0; foreach (var t in tous) if (t != this && !t.allie && t.geste != Geste.Repos && !t.homme.AuSol && t.SurJohn) n++; return n; } }

        // Les premiers tirs, dans tant de secondes (GuetHill : au barrage, ils l'attendaient).
        public void Presser(float secondes) { if (geste == Geste.Repos) delai = secondes; }
        float Reste(Vector3 p) => Plat(p - transform.position).magnitude;

        // Fini pour lui (il remonte, la partie s'arrête) : l'arme rangée.
        public void Finir()
        {
            if (geste == Geste.Repos) return;
            geste = Geste.Repos;
            contourne = false;
            arme.Ranger();
            AccroupiPnj.De(homme).Baisse = false;
        }

        void Commencer()
        {
            premierTir = Time.time + (delai >= 0f ? delai : allie ? 0.8f : JohnACote ? Mathf.Min(1.2f, R.PremiersTirs) : R.PremiersTirs);
            delai = -1f;
            dernierVu = Time.time;
            touche = false;
            arme.DegatsJoueur = R.degatsDeLeursBalles;
            arme.Sortir();
            SAbriter(0f);
        }

        // John à pied, juste là, et il le voit.
        bool JohnACote => !mission.AuVolant && LivraisonProtegee.AViser(mission.Joueur.transform) && Reste(mission.Joueur.transform.position) < 14f && LeVoit(transform.position, mission.Joueur.transform);

        // À quelle vitesse John se déplace (une mesure par image, pour tous).
        static void Mesurer(Vector3 lieu)
        {
            if (mesureA == Time.frameCount) return;
            float v = mesureA < 0 || Time.deltaTime <= 0f ? 0f : Plat(lieu - lieuJohn).magnitude / Time.deltaTime;
            vitesseJohn = Mathf.Lerp(vitesseJohn, Mathf.Min(v, 12f), Time.deltaTime * 8f);
            lieuJohn = lieu;
            mesureA = Time.frameCount;
        }

        // Faux : personne à viser.
        public bool Combattre()
        {
            if (homme.AuSol || Time.deltaTime <= 0f) return false;
            Mesurer(mission.Joueur.transform.position);
            if (!(cible && LivraisonProtegee.AViser(cible)) && !Choisir()) { Finir(); return false; }
            if (geste == Geste.Repos) Commencer();
            if (homme.EnBagarre) CombattantPnj.De(transform).Cesser("il a une arme");
            arme.Precision = mission.Adresse(allie, cible) * (!allie && cible == mission.Joueur.transform && !mission.AuVolant && vitesseJohn > 2f ? R.precisionSiTuBouges : 1f);
            bool blesse = touche;
            touche = false;
            if (allie && blesse && agresseur && LivraisonProtegee.AViser(agresseur) && !HommeDeMain.Ami(agresseur)) cible = agresseur;
            if (blesse) blesseA = Time.time;
            if (!allie) Reconsiderer();
            AccroupiPnj.De(homme).Baisse = geste == Geste.Cache && !LeVoit(transform.position);
            switch (geste)
            {
                case Geste.Court:
                    if (!allie && Surpris(blesse, ToutPres)) break;
                    if (Arrive(0.45f) || Time.time > jusqua) { geste = Geste.Cache; jusqua = Time.time + (allie ? Random.Range(R.tempsCache.x, R.tempsCache.y) * 0.5f : R.TempsCache) * attente; homme.Corps.Arreter(); }
                    break;
                case Geste.Cache:
                    if (allie ? Riposter(blesse) : Surpris(blesse, DePres)) break;
                    if (blesse) { jusqua = Mathf.Max(jusqua, Time.time + 0.8f); prochainExamen = 0f; }
                    Attendre();
                    break;
                case Geste.Sort:
                    if (blesse && !contourne) { SAbriter(1.3f); break; }
                    // (il ne s'arrête que s'il le voit : trente centimètres trop tôt, son abri lui cache John)
                    if (Arrive(LeVoit(transform.position) ? 0.35f : 0.12f) || Time.time > jusqua) Viser();
                    break;
                case Geste.Tire:
                    if (blesse) { Chanceler(); break; }
                    Tirer();
                    break;
                case Geste.Touche:   // (il encaisse sur place, puis il court se cacher)
                    if (Time.time > jusqua) SAbriter(1.3f);
                    break;
            }
            return true;
        }

        // ───── Un Hill : il voit ce qui se passe ─────

        float blesseA = -10f, prochainChoix, reagitA;
        Transform surprise;

        // John vient d'apparaître (ou de se cacher) : il change de cible tout de suite.
        void Reconsiderer()
        {
            if (Time.time < prochainChoix || geste == Geste.Touche) return;
            prochainChoix = Time.time + Random.Range(0.3f, 0.45f);
            var avant = cible;
            if (!Choisir()) { cible = avant; return; }
            if (contourne && geste == Geste.Sort && LeVoit(transform.position) && Reste(Cible.position) < 15f && Degage(transform.position, Cible.position)) { Viser(); return; }
            if (cible == avant) return;
            LivraisonProtegee.Noter($"{name} : vise {(SurJohn ? "John" : cible.name)}, à {Reste(cible.position):0} m");
            prochainExamen = 0f;
            contourne = false;
            if (geste == Geste.Tire) { arme.Feu(Cible); dernierPas = Time.time; }
            else if (geste == Geste.Sort) SAbriter(0.3f);
        }

        // Quelqu'un est là, à découvert, et il le voit : le temps de réagir, puis il tire ; de moins près, d'abord un abri s'il y en a un à côté.
        bool Surpris(bool blesse, float jusqua)
        {
            if (blesse) premierTir = Mathf.Min(premierTir, Time.time + 0.2f);
            else if (Time.time < prochaineAlerte) return false;
            prochaineAlerte = Time.time + 0.1f;
            float loin = Reste(Cible.position);
            if (loin > jusqua || !LeVoit(transform.position) || !Degage(transform.position, Cible.position)) { surprise = null; return false; }
            if (surprise != cible) { surprise = cible; reagitA = Time.time + (blesse ? 0.2f : Random.Range(0.35f, 0.6f)); }
            if (Time.time < reagitA || Time.time < premierTir) return false;
            if ((loin > ToutPres || vie.Part < 0.6f) && Time.time > prochaineFuite && Abrite(out _, out _))
            {
                prochaineFuite = Time.time + 2.5f;
                SAbriter(0.6f);
                return true;
            }
            if (Exposes >= R.Tireurs + (loin > ToutPres ? 0 : 1)) return false;
            Viser();
            return true;
        }

        void Chanceler()
        {
            geste = Geste.Touche;
            contourne = false;
            arme.Baisser();
            homme.Corps.Arreter();
            jusqua = Time.time + (allie ? 0.2f : 0.55f);
        }

        // ───── Marcher ─────

        float attente = 1f;

        void Aller(Vector3 ou, bool courir, float secondes)
        {
            but = ou;
            jusqua = Time.time + secondes;
            prochainOrdre = 0f;
            Avancer(courir);
        }

        bool court;
        void Avancer(bool courir)
        {
            court = courir;
            prochainOrdre = Time.time + 0.6f;
            homme.Suivre(mission.Hommes.Autour(transform.position, but), courir);
        }

        bool Arrive(float aPeu)
        {
            if (Reste(but) < aPeu) return true;
            if (Time.time >= prochainOrdre) Avancer(court);   // (les voitures bougent : le chemin est refait)
            return false;
        }

        // ───── Se cacher ─────

        bool Pris(Vector3 p)
        {
            foreach (var t in tous) if (t != this && !t.homme.AuSol && t.geste != Geste.Repos && Plat(t.cache - p).magnitude < 1.1f) return true;
            return false;
        }

        // « longtemps » : à multiplier au temps qu'il reste caché.
        void SAbriter(float longtemps)
        {
            arme.Baisser();
            attente = longtemps;
            contourne = false;
            geste = Geste.Court;
            if (longtemps >= 1f) reagitA = Mathf.Max(reagitA, Time.time + 1.2f);   // (sa rafale est finie, ou il est touché : d'abord l'abri)
            Choisir();
            if (!mission.Hommes.Abri(transform.position, Cible, allie, Pris, out cache, out sortie, out _, mission.Cibles(allie)))
            {
                // aucun abri : il s'écarte un peu, face à lui
                cache = sortie = AilleursATirer();
            }
            prochainExamen = Time.time + 0.4f;
            Aller(cache, true, 2f + Reste(cache) / 4f);
        }

        void Attendre()
        {
            homme.Regarder(Cible.position);
            if (Time.time >= prochainExamen)
            {
                prochainExamen = Time.time + 0.5f;
                bool abri = mission.Hommes.Abri(transform.position, Cible, allie, Pris, out var mieux, out var dehors, out bool voit, mission.Cibles(allie));
                bool decouvert = LeVoit(transform.position);
                if (abri && decouvert && Plat(mieux - transform.position).magnitude > 0.8f) { SAbriter(0.4f); return; }   // (John a tourné : il change de côté)
                if (abri && Plat(mieux - cache).magnitude < 0.8f) sortie = dehors;
                else if (abri && voit && !LeVoit(sortie)) { cache = mieux; sortie = dehors; }
            }
            bool leVerrait = LeVoit(sortie) && Plat(sortie - Cible.position).magnitude < 45f;
            if (allie && !leVerrait && Time.time >= jusqua) { jusqua = Time.time + 0.4f; if (ChangerDePlace()) return; }   // (caché, celui-là ; un autre ?)
            if (leVerrait && !rienVu) dernierVu = Time.time;   // (il attend son tour, pas la peine de le contourner)
            if (Time.time < jusqua || Time.time < premierTir || Exposes >= (allie ? 1 : R.Tireurs)) return;
            if (!allie && Time.time - dernierVu > R.Patience && !UnContourne && Contourner(out var flanc)) Sortir(flanc, true, 2f + Reste(flanc) / 3.5f);
            else if (leVerrait) Sortir(sortie, false, 2.5f);
        }

        // ───── L'homme de John : jamais planté ─────

        const float DePres = 25f, ToutPres = 9f;   // m
        float prochaineAlerte, prochaineFuite;

        // Un abri à moins de 6 m, ailleurs qu'ici, où personne ne le voit.
        bool Abrite(out Vector3 la, out Vector3 dehors)
        {
            var eux = mission.Cibles(allie);
            if (!mission.Hommes.Abri(transform.position, Cible, allie, Pris, out la, out dehors, out _, eux)) return false;
            if (Reste(la) < 0.6f || Reste(la) > 6f) return false;
            foreach (var t in eux) if (Reste(t.position) < 35f && LeVoit(la, t)) return false;
            return true;
        }

        // Un Hill proche le voit : il n'est pas caché, attendre ne sert à rien. Il lui tire dessus d'où il est.
        bool Riposter(bool blesse)
        {
            if (!blesse && Time.time < prochaineAlerte) return false;
            prochaineAlerte = Time.time + 0.15f;
            Transform mieux = null;
            float loin = DePres;
            foreach (var t in mission.Cibles(true))
            {
                float d = Reste(t.position) - (blesse && t == agresseur ? 10f : 0f);
                if (d >= loin || !LeVoit(transform.position, t) || !Degage(transform.position, t.position)) continue;
                loin = d;
                mieux = t;
            }
            if (!mieux) return false;
            cible = mieux;
            // de plus loin, ou déjà bien touché : d'abord un endroit où aucun ne le voit, s'il y en a un à côté
            if ((loin > ToutPres || vie.Part < 0.6f) && Time.time > prochaineFuite && Abrite(out var c, out _))
            {
                prochaineFuite = Time.time + 2.5f;
                SAbriter(0.6f);
                return true;
            }
            Viser();
            return true;
        }

        bool LeVoit(Vector3 de, Transform t) => mission.Hommes.Voit(de, t);

        // D'ici, il ne peut avoir personne : l'abri le plus proche d'où il en verrait un.
        bool ChangerDePlace()
        {
            float loin = 14f;
            Transform celui = null;
            Vector3 la = cache, dehors = sortie;
            foreach (var t in mission.Cibles(true).ToArray())
            {
                if (Reste(t.position) > 45f || !mission.Hommes.Abri(transform.position, t, true, Pris, out var c, out var s, out bool voit) || !voit || Reste(c) >= loin) continue;
                loin = Reste(c);
                celui = t;
                la = c;
                dehors = s;
            }
            if (!celui) return false;
            cible = celui;
            cache = la;
            sortie = dehors;
            if (loin < 0.8f) return false;
            attente = 0.4f;
            geste = Geste.Court;
            Aller(cache, true, 2f + loin / 4f);
            return true;
        }

        // Rien pour se cacher : quelques pas de côté, là où le moins de Hill le voient.
        Vector3 AilleursATirer()
        {
            Vector3 mieux = transform.position;
            float note = float.MaxValue;
            float tour = Random.Range(0f, 45f);
            for (int i = 0; i < 8; i++)
            {
                Vector3 p = transform.position + Quaternion.Euler(0f, tour + i * 45f, 0f) * Vector3.forward * 2.6f;
                if (!mission.Hommes.Libre(p) || !Degage(transform.position, p)) continue;
                float n = Random.Range(0f, 1f) + Mathf.Max(0f, 5f - Plat(p - Cible.position).magnitude) + 0.2f * Plat(p - mission.Joueur.transform.position).magnitude;
                foreach (var t in mission.Cibles(allie)) if (LeVoit(p, t)) n += 1f;
                if (n < note) { note = n; mieux = p; }
            }
            return mieux;
        }

        void Sortir(Vector3 ou, bool loin, float secondes)
        {
            contourne = loin;
            geste = Geste.Sort;
            if (!loin) arme.Braquer(Cible);
            Aller(ou, loin, secondes);
        }

        // Autour de John, un endroit d'où on le voit : le plus près.
        bool Contourner(out Vector3 ou)
        {
            ou = Vector3.zero;
            float mieux = float.MaxValue;
            Vector3 lui = Cible.position;
            for (int i = 0; i < 16; i++)
            {
                Vector3 p = lui + Quaternion.Euler(0f, i * 22.5f, 0f) * Vector3.forward * RayonContourne;
                p.y = transform.position.y;
                if (!mission.Hommes.Libre(p) || !LeVoit(p) || !Degage(p, lui)) continue;
                float d = Reste(p);
                if (d < mieux) { mieux = d; ou = p; }
            }
            return mieux < float.MaxValue;
        }

        static readonly RaycastHit[] touches = new RaycastHit[24];

        // Ni haie, ni mur, ni arbre entre ces deux points.
        static bool Degage(Vector3 a, Vector3 b)
        {
            Vector3 de = a + Vector3.up * 1.4f, vers = b + Vector3.up * 1.3f - de;
            int n = Physics.RaycastNonAlloc(de, vers.normalized, touches, vers.magnitude, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var c = touches[i].collider;
                if (c is CharacterController || c.GetComponentInParent<Vehicule>() || c.GetComponentInParent<Remorque>() || c.GetComponentInParent<HommeDeMain>() || c.GetComponentInParent<Animal>()) continue;
                return false;
            }
            return true;
        }

        // ───── Tirer ─────

        void Viser()
        {
            geste = Geste.Tire;
            rienVu = true;
            homme.Corps.Arreter();
            tirsDebut = arme.Tirs;
            balles = Mathf.RoundToInt(Random.Range(R.ballesParSortie.x, R.ballesParSortie.y));
            jusqua = Time.time + 1.2f + balles * 1.3f;
            dernierPas = Time.time;
            arme.Feu(Cible);
        }

        void Tirer()
        {
            bool voit = LeVoit(transform.position) && Degage(transform.position, Cible.position);
            if (voit) { rienVu = false; dernierVu = dernierPas = Time.time; if (!arme.Tire) arme.Feu(Cible); }
            else arme.CesserLeFeu();
            if (arme.Tirs - tirsDebut >= balles || Time.time > jusqua || Time.time - dernierPas > 1.2f) SAbriter(1f);
        }
    }
}
