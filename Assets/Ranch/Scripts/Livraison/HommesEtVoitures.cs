using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // LES HOMMES DES HILL ET LES VÉHICULES (2026-12-27, 6e essai de Benjamin : « il faudrait que je puisse les écraser », « ils traversent les voitures, c'est
    // pas du tout agréable »). Un PNJ marche sans physique (CorpsPnj) : rien ne l'arrêtait. Après chaque pas, ici :
    //  - une voiture est pleine : il est remis dehors ; pour aller frapper John de l'autre côté, il en fait le tour ;
    //  - le pick-up de John ou sa remorque le touche assez vite (ReglagesLivraison.vitesseEcraser) : il est renversé (CorpsFauche), K.O. pour de bon ;
    //  - à terre, on lui roule dessus.
    // Autour : le chemin d'un homme qui contourne ce qui est garé là, pour GuetHill. Abri : où se cacher derrière un de leurs pick-up, pour TireurHill.
    [DefaultExecutionOrder(40)]
    public class HommesEtVoitures : MonoBehaviour
    {
        const float Rayon = 0.35f, Large = 0.3f, Coin = 0.6f;   // m : un homme ; ce qui gêne son chemin ; de combien il prend large au coin
        const float DessousPickUp = 0.5f, HautPickUp = 1.9f, HautRemorque = 3f;

        struct Obstacle
        {
            public Transform voiture;   // (une remorque : vide)
            public ChocsDeBoites.Boite boite;
            public Vector3 vitesse, centre;
            public float tour, sol, haut;
            public bool aJohn, escorte;   // escorte : une voiture de ses hommes
        }

        // Quel groupe, à quelle vitesse (m/s).
        public event Action<GuetHill, HommeDeMain, float> Renverse;
        // Il vient de rouler sur un corps à terre.
        public event Action RouleDessus;

        LivraisonProtegee mission;
        PareChocs john;
        Transform remorque;
        BoxCollider caisse;
        Vector3 dernierLieu, vitesseRemorque;
        float dernierLacet, tourRemorque;
        readonly List<Obstacle> obstacles = new List<Obstacle>();
        int releveA = -1;   // (l'image où ils ont été mesurés)
        readonly List<Vector3> points = new List<Vector3>();
        readonly List<CorpsFauche> corps = new List<CorpsFauche>();
        readonly Dictionary<HommeDeMain, (List<Vector3> chemin, float jusqua)> detours = new Dictionary<HommeDeMain, (List<Vector3>, float)>();

        static Vector3 Plat(Vector3 v) { v.y = 0f; return v; }
        static Vector2 Plan(Vector3 v) => new Vector2(v.x, v.z);

        public void Preparer(LivraisonProtegee m, PareChocs lui, Remorque r)
        {
            mission = m;
            john = lui;
            remorque = r.transform;
            caisse = r.GetComponent<BoxCollider>();
            dernierLieu = remorque.position;
        }

        // Tué d'une balle : son corps tombe aussi hors des voitures, et on peut rouler dessus.
        void OnEnable() => CorpsFauche.Tombe += Prendre;
        void OnDisable() => CorpsFauche.Tombe -= Prendre;
        void Prendre(CorpsFauche c) { if (mission && !corps.Contains(c)) corps.Add(c); }

        // Une nouvelle partie : plus personne à terre.
        public void Oublier()
        {
            corps.Clear();
            detours.Clear();
        }

        void Relever()
        {
            releveA = Time.frameCount;
            obstacles.Clear();
            obstacles.Add(new Obstacle { voiture = john.transform, boite = john.Boite, vitesse = john.Vitesse, tour = john.Vrille, centre = john.transform.position, sol = john.transform.position.y, haut = HautPickUp, aJohn = true });
            if (caisse && remorque.gameObject.activeInHierarchy)
                obstacles.Add(new Obstacle
                {
                    boite = new ChocsDeBoites.Boite(remorque.TransformPoint(caisse.center), remorque.forward, caisse.size.x / 2f, caisse.size.z / 2f),
                    vitesse = vitesseRemorque, tour = tourRemorque, centre = remorque.position, sol = remorque.position.y, haut = HautRemorque, aJohn = true
                });
            foreach (var g in mission.Groupes)
                if (g && g.PickUp.gameObject.activeInHierarchy)
                {
                    var p = PareChocs.De(g.PickUp);
                    obstacles.Add(new Obstacle { voiture = p.transform, boite = p.Boite, vitesse = p.Vitesse, tour = p.Vrille, centre = p.transform.position, sol = p.transform.position.y, haut = HautPickUp });
                }
            foreach (var e in mission.Escorte)
                if (e && e.PickUp.gameObject.activeInHierarchy)
                {
                    var p = PareChocs.De(e.PickUp);
                    obstacles.Add(new Obstacle { voiture = p.transform, boite = p.Boite, vitesse = p.Vitesse, tour = p.Vrille, centre = p.transform.position, sol = p.transform.position.y, haut = HautPickUp, escorte = true });
                }
        }

        static Vector3 VitesseA(in Obstacle o, Vector3 ici)
        {
            Vector2 v = ChocsDeBoites.VitesseAuPoint(Plan(o.vitesse), o.tour, Plan(o.centre), Plan(ici));
            return new Vector3(v.x, 0f, v.y);
        }

        // Par où sortir de cette boîte, agrandie de « marge » : la face la plus proche ; celle qui arrive sur lui si elle vient d'avancer jusque-là.
        static bool Dedans(in Obstacle o, Vector3 p, float marge, Vector3 vitesse, float dt, out Vector3 sortie, out float profondeur)
        {
            Vector2 r = Plan(p) - o.boite.centre;
            float x = Vector2.Dot(r, o.boite.droite), z = Vector2.Dot(r, o.boite.avant);
            float dx = o.boite.demiLargeur + marge - Mathf.Abs(x), dz = o.boite.demiLongueur + marge - Mathf.Abs(z);
            sortie = Vector3.zero;
            profondeur = 0f;
            if (dx <= 0f || dz <= 0f) return false;
            float avance = Vector2.Dot(Plan(vitesse), o.boite.avant) * Mathf.Sign(z);
            bool parLeBout = dz < dx || (avance > 0f && dz < avance * dt + 0.15f && dx > 0.12f);
            Vector2 n = parLeBout ? o.boite.avant * Mathf.Sign(z) : o.boite.droite * Mathf.Sign(x);
            sortie = new Vector3(n.x, 0f, n.y);
            profondeur = parLeBout ? dz : dx;
            return true;
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || !mission) return;
            vitesseRemorque = Plat(remorque.position - dernierLieu) / dt;
            tourRemorque = Mathf.DeltaAngle(dernierLacet, remorque.eulerAngles.y) * Mathf.Deg2Rad / dt;
            dernierLieu = remorque.position;
            dernierLacet = remorque.eulerAngles.y;
            bool enRoute = mission.EnCours == LivraisonProtegee.Moment.Route;
            if (!enRoute && !(mission.Boucle && mission.EnCours == LivraisonProtegee.Moment.Gagnee)) { obstacles.Clear(); return; }   // (en ville aussi : ses hommes sont à pied autour de lui)
            if (vitesseRemorque.sqrMagnitude > 1600f) { vitesseRemorque = Vector3.zero; tourRemorque = 0f; }   // (déplacée d'un coup)
            Relever();
            // (sorti du pick-up, John a de nouveau un corps : il marche à côté d'eux, il ne bute pas dessus)
            if (etaitAuVolant && !mission.AuVolant) foreach (var c in corps) if (c) c.Ignorer(Presents(mission.Joueur));
            etaitAuVolant = mission.AuVolant;
            if (enRoute) foreach (var g in mission.Groupes)
                foreach (var h in g.Hommes)
                    if (h && !h.Assis && !h.AuSol && h.gameObject.activeInHierarchy) Tenir(g, h, dt);
            foreach (var ami in mission.Amis)   // (les hommes à John : jamais renversés, ils s'écartent)
                if (ami && !ami.Assis && !ami.AuSol && ami.gameObject.activeInHierarchy) Tenir(null, ami, dt);
        }

        void Tenir(GuetHill g, HommeDeMain h, float dt)
        {
            if (g && mission.EstArrache && g.EstPortier(h)) return;   // (il le sort de force : SortiDeForce le place)
            FaireLeTour(h);
            for (int passe = 0; passe < 2; passe++)
            {
                bool touche = false;
                foreach (var o in obstacles)
                {
                    Vector3 p = h.transform.position, v = VitesseA(o, p);
                    if (!Dedans(o, p, Rayon, v, dt, out var sortie, out float profondeur)) continue;
                    float vite = Vector3.Dot(v, sortie);
                    touche = true;
                    if (g && o.aJohn && mission.AuVolant && vite > mission.Reglages.vitesseEcraser / 3.6f) { Renverser(g, h, v); return; }
                    h.transform.position = p + sortie * (profondeur + 0.005f);
                }
                if (!touche) return;
            }
            // pris entre deux voitures : il se faufile dehors
            if (!Libre(h.transform.position)) h.transform.position = Vector3.MoveTowards(h.transform.position, Dehors(h.transform.position), 5f * dt);
        }

        // Personne ne serait dans une voiture ici.
        public bool Libre(Vector3 p)
        {
            foreach (var o in obstacles) if (Dedans(o, p, Rayon - 0.02f, Vector3.zero, 0f, out _, out _)) return false;
            return true;
        }

        // L'endroit libre le plus proche, au coin d'une voiture.
        public Vector3 Dehors(Vector3 p)
        {
            Vector3 mieux = p;
            float loin = float.MaxValue;
            foreach (var o in obstacles)
                for (int i = 0; i < 8; i++)
                {
                    float x = i < 4 ? ((i & 1) == 0 ? -1f : 1f) : i == 4 ? -1f : i == 5 ? 1f : 0f, z = i < 4 ? ((i & 2) == 0 ? -1f : 1f) : i == 6 ? -1f : i == 7 ? 1f : 0f;
                    Vector2 c = o.boite.centre + o.boite.droite * (x * (o.boite.demiLargeur + Coin)) + o.boite.avant * (z * (o.boite.demiLongueur + Coin));
                    var la = new Vector3(c.x, p.y, c.y);
                    float d = Plat(la - p).sqrMagnitude;
                    if (d < loin && Libre(la)) { loin = d; mieux = la; }
                }
            return mieux;
        }

        // Il va frapper John et une voiture est entre eux : il en fait le tour (tout seul, il marche droit dedans). Son chemin est refait par CombattantPnj
        // plusieurs fois par seconde : on lui redonne le nôtre à chaque image.
        void FaireLeTour(HommeDeMain h)
        {
            if (!h.EnBagarre || mission.AuVolant || h.Corps.CheminFini) return;
            Vector3 ici = h.transform.position, lui = mission.Joueur.transform.position;
            if (Plat(lui - ici).magnitude < 1.4f || !Gene(ici, lui)) { detours.Remove(h); return; }
            if (!detours.TryGetValue(h, out var d) || Time.time > d.jusqua)
            {
                var chemin = Autour(ici, lui);
                for (int i = 0; i < chemin.Count; i++) chemin[i] = new Vector3(chemin[i].x, ici.y, chemin[i].z);
                detours[h] = d = (chemin, Time.time + 0.25f);
            }
            h.Corps.SuivreChemin(d.chemin);
        }

        // ───── Renversé ─────

        bool etaitAuVolant;
        static List<Collider> Presents(Component de)
        {
            var liste = new List<Collider>();
            foreach (var c in de.GetComponentsInChildren<Collider>()) if (c.enabled) liste.Add(c);
            return liste;
        }

        void Renverser(GuetHill g, HommeDeMain h, Vector3 vitesse)
        {
            Vector3 ici = h.transform.position;
            Vie.De(h).Encaisser(100000f, mission.Joueur.transform);   // (d'abord le K.O. : il lâche tout, ses colliders sont coupés)
            var ignorer = new List<Collider>(Presents(john));
            ignorer.AddRange(Presents(remorque));
            ignorer.AddRange(Presents(mission.Joueur));
            foreach (var autre in mission.Groupes) if (autre) ignorer.AddRange(Presents(autre.PickUp));
            foreach (var e in mission.Escorte) if (e) ignorer.AddRange(Presents(e.PickUp));
            var c = CorpsFauche.Faucher(h.transform, vitesse, ignorer);
            if (c) corps.Add(c);
            PoussiereTroupeau.Lever(ici, 10, 0.6f, 1.4f);
            Renverse?.Invoke(g, h, vitesse.magnitude);
        }

        // Le corps devant le pare-chocs est emporté ; tombé dessous, on roule dessus (les roues montent : RouesAuSol).
        void FixedUpdate()
        {
            if (corps.Count == 0 || !mission || obstacles.Count == 0) return;
            float dt = Time.fixedDeltaTime;
            foreach (var c in corps)
            {
                if (!c) continue;
                foreach (var m in c.Morceaux)
                {
                    if (!m.corps) continue;
                    Vector3 p = m.corps.worldCenterOfMass;
                    foreach (var o in obstacles)
                    {
                        float hauteur = p.y - o.sol;
                        if (hauteur > o.haut) continue;
                        Vector3 v = VitesseA(o, p);
                        if (!Dedans(o, p, m.rayon, v, dt, out var sortie, out float profondeur)) continue;
                        if (hauteur < DessousPickUp)
                        {
                            if (o.aJohn && m.tronc && !c.Ecrase && v.sqrMagnitude > 1f) { c.Ecrase = true; RouleDessus?.Invoke(); }
                            continue;
                        }
                        float voulue = Vector3.Dot(v, sortie) + Mathf.Min(3f, 0.3f + profondeur * 6f), manque = voulue - Vector3.Dot(m.corps.linearVelocity, sortie);
                        if (manque > 0f) m.corps.linearVelocity += sortie * manque;
                    }
                }
            }
        }

        // ───── Contourner ─────

        // De là à là sans traverser une voiture : les coins par où passer, puis le but. Le plus court, en regardant tous les coins de toutes les voitures.
        public List<Vector3> Autour(Vector3 de, Vector3 but)
        {
            if (releveA != Time.frameCount) Relever();
            foreach (var o in obstacles) if (Dedans(o, but, Rayon, Vector3.zero, 0f, out var sortie, out float profondeur)) but += sortie * profondeur;
            if (!Gene(de, but)) return new List<Vector3> { but };
            points.Clear();
            points.Add(de);
            points.Add(but);
            foreach (var o in obstacles)
                for (int i = 0; i < 8; i++)
                {
                    float large = i < 4 ? Coin : 0.4f;
                    Vector2 c = o.boite.centre + o.boite.droite * ((o.boite.demiLargeur + large) * ((i & 1) == 0 ? -1f : 1f)) + o.boite.avant * ((o.boite.demiLongueur + large) * ((i & 2) == 0 ? -1f : 1f));
                    var coin = new Vector3(c.x, but.y, c.y);
                    if (Libre(coin)) points.Add(coin);
                }
            int n = points.Count;
            var cout = new float[n];
            var venu = new int[n];
            var fait = new bool[n];
            for (int i = 1; i < n; i++) cout[i] = float.MaxValue;
            while (true)
            {
                int ici = -1;
                for (int i = 0; i < n; i++) if (!fait[i] && cout[i] < float.MaxValue && (ici < 0 || cout[i] < cout[ici])) ici = i;
                if (ici < 0 || ici == 1) break;
                fait[ici] = true;
                for (int i = 1; i < n; i++)
                {
                    if (fait[i]) continue;
                    float total = cout[ici] + Plat(points[i] - points[ici]).magnitude;
                    if (total >= cout[i] || Gene(points[ici], points[i])) continue;
                    cout[i] = total;
                    venu[i] = ici;
                }
            }
            var chemin = new List<Vector3> { but };
            if (cout[1] < float.MaxValue) for (int i = venu[1]; i != 0; i = venu[i]) chemin.Insert(0, points[i]);
            else if (!Libre(de)) chemin.Insert(0, Dehors(de));
            return chemin;
        }

        // Une voiture sur cette ligne droite.
        bool Gene(Vector3 de, Vector3 a)
        {
            foreach (var o in obstacles) if (Coupe(o, de, a)) return true;
            return false;
        }

        // ───── S'abriter (TireurHill) ─────

        // De là, le voit-on ? (vu de dessus ; assis, sa propre voiture ne le cache pas)
        public bool VoitJohn(Vector3 de) => Voit(de, mission.Joueur.transform);
        public bool Voit(Vector3 de, Transform lui)
        {
            if (releveA != Time.frameCount) Relever();
            Transform sienne = null;
            if (lui == mission.Joueur.transform) sienne = mission.AuVolant ? john.transform : null;
            else { var h = lui.GetComponent<HommeDeMain>(); if (h && h.Assis) sienne = lui.parent; }
            Vector3 la = lui.position;
            foreach (var o in obstacles) if (!(sienne && o.voiture == sienne) && Coupe(o, de, la, 0f)) return false;
            return true;
        }

        // Derrière une voiture arrêtée, plutôt un de leurs pick-up, par rapport à celui qu'ils visent : où se cacher, et le pas de côté pour lui tirer dessus. « pris » : la place d'un
        // autre. « voit » : de ce pas de côté, il le voit. « chezJohn » : l'homme de John, derrière le pick-up ou la remorque de John, sinon une voiture des
        // Hill toute proche. « autres » : ceux qui lui tirent aussi dessus ; mieux vaut être caché d'eux tous. Faux : aucun abri.
        public bool Abri(Vector3 homme, Transform vise, bool chezJohn, Predicate<Vector3> pris, out Vector3 cache, out Vector3 sortie, out bool voit, List<Transform> autres = null)
        {
            if (releveA != Time.frameCount) Relever();
            cache = sortie = homme;
            voit = false;
            Vector3 lui = vise.position;
            float mieux = float.MaxValue;
            foreach (var o in obstacles)
            {
                bool aNous = o.aJohn || o.escorte, aEux = chezJohn && !aNous;
                // (un Hill prend ce qu'il y a : une voiture à John tout près, si John n'est pas dedans)
                if ((aNous && !chezJohn && (Plat(o.centre - homme).magnitude > 9f || (o.aJohn && mission.AuVolant))) || o.vitesse.sqrMagnitude > 1f || (aEux && Plat(o.centre - homme).magnitude > 9f)) continue;
                Vector2 vers = (Plan(lui) - o.boite.centre).normalized;
                for (int face = 0; face < 4; face++)
                {
                    bool flanc = face < 2;
                    float sens = (face & 1) == 0 ? 1f : -1f;
                    Vector2 n = (flanc ? o.boite.droite : o.boite.avant) * sens, t = flanc ? o.boite.avant : o.boite.droite;
                    if (Vector2.Dot(n, vers) > -0.25f) continue;   // (ce côté-là regarde John)
                    float loin = (flanc ? o.boite.demiLargeur : o.boite.demiLongueur) + 0.6f, bout = flanc ? o.boite.demiLongueur : o.boite.demiLargeur;
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Vector2 c = o.boite.centre + n * loin + t * (s * (bout - 0.6f));
                        var la = new Vector3(c.x, homme.y, c.y);
                        if (!Libre(la) || !Coupe(o, lui, la, 0f) || pris(la)) continue;
                        // le pas de côté : juste assez pour le voir
                        Vector3 dehors = la;
                        bool vu = false;
                        for (float pas = 0.7f; pas < 3f && !vu; pas += 0.5f)
                        {
                            Vector2 d = o.boite.centre + n * loin + t * (s * (bout + pas));
                            var ici = new Vector3(d.x, homme.y, d.y);
                            if (!Libre(ici)) break;
                            dehors = ici;
                            vu = Voit(ici, vise);
                            Vector3 plusLoin = ici + new Vector3(t.x, 0f, t.y) * (s * 0.35f);
                            if (vu && Libre(plusLoin) && Voit(plusLoin, vise)) dehors = plusLoin;   // (pas au ras de la carrosserie)
                        }
                        float aLui = Plat(la - lui).magnitude;
                        float note = Plat(la - homme).magnitude + (vu ? 0f : 9f) + Mathf.Max(0f, 6f - aLui) * 2f + Mathf.Max(0f, aLui - 20f) + (aEux || (aNous && !chezJohn) ? 3f : 0f);
                        if (note >= mieux) continue;
                        if (autres != null) foreach (var a in autres) if (a && a != vise && Plat(a.position - la).magnitude < 35f && Voit(la, a)) note += 5f;
                        if (note >= mieux) continue;
                        mieux = note;
                        cache = la;
                        sortie = dehors;
                        voit = vu;
                    }
                }
            }
            return mieux < float.MaxValue;
        }

        static bool Coupe(in Obstacle o, Vector3 de, Vector3 a, float marge = Large)
        {
            Vector2 r = Plan(de) - o.boite.centre, d = Plan(a) - Plan(de);
            float t0 = 0f, t1 = 1f;
            return Tranche(Vector2.Dot(r, o.boite.droite), Vector2.Dot(d, o.boite.droite), o.boite.demiLargeur + marge, ref t0, ref t1)
                && Tranche(Vector2.Dot(r, o.boite.avant), Vector2.Dot(d, o.boite.avant), o.boite.demiLongueur + marge, ref t0, ref t1);
        }

        // La part du trajet (0 à 1) passée entre ces deux bords.
        static bool Tranche(float p, float v, float demi, ref float t0, ref float t1)
        {
            if (Mathf.Abs(v) < 0.0001f) return Mathf.Abs(p) < demi;
            float a = (-demi - p) / v, b = (demi - p) / v;
            t0 = Mathf.Max(t0, Mathf.Min(a, b));
            t1 = Mathf.Min(t1, Mathf.Max(a, b));
            return t0 < t1;
        }
    }
}
