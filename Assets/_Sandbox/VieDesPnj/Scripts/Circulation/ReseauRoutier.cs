using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // LE RÉSEAU ROUTIER lisible en jeu (étape 1 des PNJ en voiture, 2026-11-16 ; Benjamin : « la plupart des PNJ auront des véhicules ;
    // ils cherchent une place de parking, se garent, puis vont à leur activité ; la voiture sert si la destination n'est pas proche » ;
    // choix : vraie conduite, avec le VehiculeAMoteur).
    // Généré depuis le tracé des routes de la carte (le même que celui qui pose les rubans du pack : ConstructeurRoutesKit.ReseauKit) par
    // « Ranch > PNJ > Circulation : générer le réseau routier » ; rangé dans Resources (Charge), rien dans la scène.
    //  - des NŒUDS (carrefours, T, bouts de route) et des TRONÇONS entre deux nœuds (le tracé de l'axe, au sol, et la demi-largeur de la
    //    chaussée) ; on roule à DROITE : la voie d'un sens est l'axe décalé vers la droite (VoieDroite) ;
    //  - des PLACES DE PARKING : le long des trottoirs des grandes rues de Beckwood, sur les parkings peints, dans l'allée de chaque maison ;
    //    chacune avec son point d'ACCÈS sur la voie (là où la voiture quitte la route pour s'y garer).
    public class ReseauRoutier : ScriptableObject
    {
        public const string NomRessource = "ReseauRoutier";

        [Serializable]
        public class Noeud
        {
            public Vector3 position;
            public List<int> troncons = new List<int>();
        }

        [Serializable]
        public class Troncon
        {
            public int a, b;                          // nœuds de début et de fin
            public List<Vector3> axe = new List<Vector3>();   // de a vers b, au sol (dessus de la chaussée)
            public float demiChaussee = 4f;
            public float longueur;
            [Tooltip("Au bout a / b : un carrefour avec sa BANDE D'ARRÊT peinte (au bord de la tuile).")]
            public bool stopA, stopB;
            [Tooltip("Distance du milieu du nœud a / b où la route recommence (le bord de la tuile du carrefour, la bande d'arrêt).")]
            public float retraitA = 1f, retraitB = 1f;
        }

        public enum GenrePlace { Rue, Parking, Allee }

        [Serializable]
        public class Place
        {
            public GenrePlace genre;
            public Vector3 position;                  // le milieu de la voiture garée, au sol
            public float cap;                         // le sens où regarde l'avant de la voiture garée (degrés, autour de Y)
            public Vector3 acces;                     // le point de la voie d'où l'on s'y gare
            public int troncon = -1;                  // le tronçon de ce point d'accès
            public bool versB;                        // le sens de la voie d'accès (de a vers b ?)
            public int lot = -1;                      // une allée : le numéro de la maison (QuartierResidentiel.Lot)
            public Quaternion Rotation => Quaternion.Euler(0f, cap, 0f);
        }

        public List<Noeud> noeuds = new List<Noeud>();
        public List<Troncon> troncons = new List<Troncon>();
        public List<Place> places = new List<Place>();

        // Les places de parking prises en ce moment (en jeu : une voiture garée ou qui y va) ; rien n'est enregistré.
        [System.NonSerialized] public readonly HashSet<Place> occupees = new HashSet<Place>();
        public bool Libre(Place p) => p != null && !occupees.Contains(p);

        // La place libre (parking, ou allée si « allees ») la plus proche de « point », à moins de « portee » m ; null : aucune.
        public Place PlaceLibreLaPlusProche(Vector3 point, float portee, bool allees = false)
        {
            Place meilleure = null;
            float d = portee * portee;
            foreach (var p in places)
            {
                if (p.genre == GenrePlace.Allee && !allees) continue;
                if (!Libre(p)) continue;
                float e = Vector3.ProjectOnPlane(p.position - point, Vector3.up).sqrMagnitude;
                if (e < d) { d = e; meilleure = p; }
            }
            return meilleure;
        }

        // L'allée de la maison la plus proche de « point » (celle d'un habitant).
        public Place AlleeLaPlusProche(Vector3 point)
        {
            Place meilleure = null;
            float d = float.MaxValue;
            foreach (var p in places)
            {
                if (p.genre != GenrePlace.Allee) continue;
                float e = Vector3.ProjectOnPlane(p.position - point, Vector3.up).sqrMagnitude;
                if (e < d) { d = e; meilleure = p; }
            }
            return meilleure;
        }

        static ReseauRoutier charge;
        // Une scène d'essai a sa propre route (EssaiVolComplet) ; null : de nouveau celle de la carte.
        public static void Remplacer(ReseauRoutier r) => charge = r;
        public static ReseauRoutier Charge => charge ? charge : charge = Resources.Load<ReseauRoutier>(NomRessource);

        // (2026-11-17, audit) En Play rapide, l'asset chargé reste en mémoire d'un Play à l'autre, et avec lui « occupees » (un champ
        // d'instance de ScriptableObject : PlayRapide ne le remet pas) : les places prises au Play d'avant restaient prises pour toujours.
        // Au début de chaque Play, avant la scène, on vide les places prises de tout réseau déjà chargé.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ViderPlacesPrises()
        {
            foreach (var r in Resources.FindObjectsOfTypeAll<ReseauRoutier>()) r.occupees.Clear();
        }

        // ───── Les VOIES, telles qu'elles sont PEINTES (2026-11-16, Benjamin : « il prend la mauvaise voie ; regarde les flèches gauche et
        // droite, elles disent quelle voie prendre ; la voie de droite permet de tourner à droite ou d'aller en face ») ─────
        // Le ruban de route (ConstructeurRoutesKitRuban) répète la chaussée du modèle « copies » fois de chaque côté de l'axe, de 0,3 m
        // (CentreZoneKit) à la ligne de bord ; une rue de Beckwood (demi-chaussée >= 4,5 m) a DEUX voies par sens : la flèche « gauche »
        // est peinte sur la voie du milieu, la flèche « droite » sur la voie du trottoir (un tiret les sépare). Une route de 8 m : une voie.
        // Mêmes nombres que le ruban (à garder ensemble) :
        const float CentreZone = 0.3f, LargeurBords = 0.8f, LargeurVoieModele = 1.7f, DemiChausseeDeuxVoies = 4.5f;

        static int Copies(float ha)
        {
            float brut = (ha - LargeurBords) / LargeurVoieModele;
            return ha < 3.4f ? Mathf.Max(1, Mathf.RoundToInt(brut)) : 2 * Mathf.Max(1, Mathf.RoundToInt(brut / 2f));
        }

        // Deux voies par sens (une pour tourner à gauche, une pour aller tout droit ou à droite) ?
        public bool DeuxVoies(Troncon t) => t.demiChaussee >= DemiChausseeDeuxVoies && Copies(t.demiChaussee) >= 2;

        // Le milieu de la voie de DROITE (tout droit, à droite ; la seule sur une route simple), depuis l'axe (m).
        public float Decalage(Troncon t)
        {
            int n = Copies(t.demiChaussee);
            float w = (t.demiChaussee - LargeurBords) / n;
            if (!DeuxVoies(t)) return CentreZone + n * w / 2f;
            int moitie = n / 2;
            return CentreZone + moitie * w + (n - moitie) * w / 2f;
        }

        // Le milieu de la voie de GAUCHE (pour tourner à gauche) ; une route simple : sa seule voie.
        public float DecalageGauche(Troncon t)
        {
            if (!DeuxVoies(t)) return Decalage(t);
            int n = Copies(t.demiChaussee);
            float w = (t.demiChaussee - LargeurBords) / n;
            return CentreZone + (n / 2) * w / 2f;
        }

        // La voie de droite d'un tronçon dans un sens : son axe décalé vers la droite du sens de marche.
        public List<Vector3> VoieDroite(int indexTroncon, bool versB)
        {
            var t = troncons[indexTroncon];
            var voie = new List<Vector3>(t.axe.Count);
            float d = Decalage(t);
            int n = t.axe.Count;
            for (int k = 0; k < n; k++)
            {
                int i = versB ? k : n - 1 - k;
                Vector3 avant = Tangente(t.axe, i, versB);
                Vector3 droite = new Vector3(avant.z, 0f, -avant.x);
                voie.Add(t.axe[i] + droite * d);
            }
            return voie;
        }

        static Vector3 Tangente(List<Vector3> axe, int i, bool versB)
        {
            Vector3 a = axe[Mathf.Max(0, i - 1)], b = axe[Mathf.Min(axe.Count - 1, i + 1)];
            Vector3 t = Vector3.ProjectOnPlane(b - a, Vector3.up);
            if (!versB) t = -t;
            return t.sqrMagnitude > 1e-6f ? t.normalized : Vector3.forward;
        }

        // ───── En voiture : l'itinéraire (étape 2) ─────

        // L'abscisse (m depuis a) du point de l'axe du tronçon i le plus proche de p.
        public float AbscisseSur(int i, Vector3 p)
        {
            var axe = troncons[i].axe;
            float cumul = 0f, meilleure = float.MaxValue, abscisse = 0f;
            for (int k = 0; k + 1 < axe.Count; k++)
            {
                Vector3 a = axe[k], b = axe[k + 1];
                Vector3 ab = b - a; ab.y = 0f;
                float l = ab.magnitude;
                if (l < 1e-4f) continue;
                Vector3 ap = p - a; ap.y = 0f;
                float s = Mathf.Clamp(Vector3.Dot(ap, ab) / l, 0f, l);
                float d = (ap - ab * (s / l)).sqrMagnitude;
                if (d < meilleure) { meilleure = d; abscisse = cumul + s; }
                cumul += l;
            }
            return abscisse;
        }

        // Le point de l'axe à l'abscisse s, et la direction de a vers b.
        public Vector3 SurAxe(int i, float s, out Vector3 direction)
        {
            var axe = troncons[i].axe;
            float cumul = 0f;
            for (int k = 0; k + 1 < axe.Count; k++)
            {
                Vector3 a = axe[k], b = axe[k + 1];
                float l = Vector3.ProjectOnPlane(b - a, Vector3.up).magnitude;
                if (s <= cumul + l || k + 2 == axe.Count)
                {
                    direction = Vector3.ProjectOnPlane(b - a, Vector3.up).normalized;
                    return Vector3.Lerp(a, b, l > 1e-4f ? Mathf.Clamp01((s - cumul) / l) : 0f);
                }
                cumul += l;
            }
            direction = Vector3.forward;
            return axe[0];
        }

        // Le milieu de la voie de droite, dans ce sens, à l'abscisse s.
        public Vector3 SurVoie(int i, bool versB, float s) => SurVoie(i, versB, s, Decalage(troncons[i]));

        public Vector3 SurVoie(int i, bool versB, float s, float decalage)
        {
            var p = SurAxe(i, s, out var d);
            if (!versB) d = -d;
            return p + new Vector3(d.z, 0f, -d.x) * decalage;
        }

        [Tooltip("Pour tourner à gauche, il passe sur la voie de gauche entre ces distances (m) avant le carrefour.")]
        public Vector2 changementVoie = new Vector2(45f, 20f);

        // Ajoute la voie du tronçon i, dans ce sens, de l'abscisse s0 à s1 (un point tous les 4 m) ; « gaucheALaFin » : il tourne à gauche
        // au bout, il passe sur la voie de gauche (en douceur, entre changementVoie.x et .y m avant la fin).
        void AjouterVoie(int i, bool versB, float s0, float s1, List<Vector3> points, bool gaucheALaFin = false)
        {
            var t = troncons[i];
            float droite = Decalage(t), gauche = DecalageGauche(t);
            float l = Mathf.Abs(s1 - s0);
            int n = Mathf.Max(1, Mathf.CeilToInt(l / 4f));
            for (int k = 0; k <= n; k++)
            {
                float s = Mathf.Lerp(s0, s1, (float)k / n);
                float avantLaFin = Mathf.Abs(s1 - s);
                float part = gaucheALaFin ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(changementVoie.x, changementVoie.y, avantLaFin)) : 0f;
                points.Add(SurVoie(i, versB, s, Mathf.Lerp(droite, gauche, part)));
            }
        }

        // Le virage au bout du morceau « avant » vers « apres » tourne-t-il à gauche (plus de 35 degrés) ?
        bool TourneAGauche((int troncon, bool sens, float s0, float s1) avant, (int troncon, bool sens, float s0, float s1) apres)
        {
            SurAxe(avant.troncon, avant.s1, out var d0); if (!avant.sens) d0 = -d0;
            SurAxe(apres.troncon, apres.s0, out var d1); if (!apres.sens) d1 = -d1;
            return Vector3.SignedAngle(d0, d1, Vector3.up) < -35f;   // vu du dessus, négatif = vers la gauche
        }

        // L'itinéraire d'une voiture qui est en « depart », l'avant vers « avant », jusqu'à la place « dest » : sa voie dans son sens, les
        // tronçons les plus courts d'un carrefour à l'autre (Dijkstra sur les nœuds), la voie jusqu'au point d'accès, puis la place (en
        // entrant par l'arrière de la place). « carrefours » : les nœuds traversés où se croisent au moins 3 routes (il y marque l'arrêt),
        // avec leur position. Faux : pas de chemin.
        public bool Itineraire(Vector3 depart, Vector3 avant, Place dest, List<Vector3> points, List<Vector3> carrefours, List<int> noeudsArrets = null)
        {
            points.Clear();
            carrefours?.Clear();
            noeudsArrets?.Clear();
            if (dest == null || dest.troncon < 0 || dest.troncon >= troncons.Count) return false;
            if (!PlusProche(depart, out int ts, out _, out float sDep, out _)) return false;
            SurAxe(ts, sDep, out var tangente);
            bool vB = Vector3.Dot(avant, tangente) >= 0f;
            int td = dest.troncon;
            bool dB = dest.versB;
            float sDest = AbscisseSur(td, dest.acces);
            var t0 = troncons[ts];

            if (ts == td && vB == dB && (vB ? sDest > sDep + 2f : sDest < sDep - 2f))
                AjouterVoie(ts, vB, sDep, sDest, points);
            else
            {
                int debut = vB ? t0.b : t0.a;
                int but = dB ? troncons[td].a : troncons[td].b;
                int n = noeuds.Count;
                var dist = new float[n];
                var parTroncon = new int[n];
                var depuis = new int[n];
                var fait = new bool[n];
                for (int i = 0; i < n; i++) { dist[i] = float.MaxValue; parTroncon[i] = -1; depuis[i] = -1; }
                dist[debut] = 0f;
                parTroncon[debut] = ts;   // pas de demi-tour au premier carrefour (sauf impasse)
                for (int tour = 0; tour < n; tour++)
                {
                    int u = -1;
                    for (int i = 0; i < n; i++) if (!fait[i] && dist[i] < float.MaxValue && (u < 0 || dist[i] < dist[u])) u = i;
                    if (u < 0 || u == but) break;
                    fait[u] = true;
                    foreach (int k in noeuds[u].troncons)
                    {
                        var t = troncons[k];
                        int v = t.a == u ? t.b : t.a;
                        // demi-tour sur la route d'où l'on vient : seulement au bout d'une impasse
                        if (k == parTroncon[u] && noeuds[u].troncons.Count > 1) continue;
                        float d = dist[u] + t.longueur;
                        if (d < dist[v]) { dist[v] = d; parTroncon[v] = k; depuis[v] = u; }
                    }
                }
                if (dist[but] == float.MaxValue) return false;
                var etapes = new List<(int troncon, int de)>();
                for (int v = but; v != debut; v = depuis[v]) etapes.Add((parTroncon[v], depuis[v]));
                etapes.Reverse();

                // Les morceaux de voie, chacun coupé au BORD des carrefours (la moitié de la plus large route qui y arrive), et entre deux
                // morceaux un VIRAGE ARRONDI qui reste dans les voies : une courbe de Bézier de la fin de sa voie au début de la suivante,
                // tirée vers le croisement des deux voies (2026-11-16, Benjamin : « il prend la mauvaise voie » : avant, la voie était
                // coupée à 3 m du milieu et la voiture coupait le virage en ligne droite, par la voie d'en face).
                var morceaux = new List<(int troncon, bool sens, float s0, float s1)>();
                morceaux.Add((ts, vB, sDep, vB ? t0.longueur - t0.retraitB : t0.retraitA));
                foreach (var (k, de) in etapes)
                {
                    var t = troncons[k];
                    bool sens = t.a == de;
                    morceaux.Add((k, sens, sens ? t.retraitA : t.longueur - t.retraitB, sens ? t.longueur - t.retraitB : t.retraitA));
                }
                var tDest = troncons[td];
                morceaux.Add((td, dB, dB ? tDest.retraitA : tDest.longueur - tDest.retraitB, sDest));
                for (int m = 0; m < morceaux.Count; m++)
                {
                    var (k, sens, s0, s1) = morceaux[m];
                    // un morceau qui irait À L'ENVERS (2026-11-16, mesure : « virage 177° » : la voiture démarrait ou arrivait tout près
                    // d'un carrefour, le morceau reculait et elle faisait demi-tour par l'autre voie) : le premier part directement de
                    // son bout, le dernier s'arrête à son début, un morceau du milieu plus court que ses deux retraits : son milieu
                    if (sens ? s1 < s0 : s1 > s0)
                    {
                        if (m == 0) s0 = s1;
                        else if (m == morceaux.Count - 1) s1 = s0;
                        else s0 = s1 = (s0 + s1) / 2f;
                    }
                    if (m > 0)
                    {
                        var avantMorceau = morceaux[m - 1];
                        var tAvant = troncons[avantMorceau.troncon];
                        int noeud = avantMorceau.sens ? tAvant.b : tAvant.a;
                        Virage(points, avantMorceau, (k, sens, s0, s1), noeuds[noeud].position);
                    }
                    bool gauche = m + 1 < morceaux.Count && TourneAGauche((k, sens, s0, s1), morceaux[m + 1]);
                    AjouterVoie(k, sens, s0, s1, points, gauche);
                    // la bande d'arrêt au bout de ce morceau (un carrefour avant le morceau suivant) : le dernier point, sur sa voie
                    var tm = troncons[k];
                    if (m + 1 < morceaux.Count && (sens ? tm.stopB : tm.stopA))
                    {
                        carrefours?.Add(points[points.Count - 1]);
                        noeudsArrets?.Add(sens ? tm.b : tm.a);
                    }
                }
            }
            // un parking : on quitte la voie pour l'allée du parking, devant la place
            if (dest.genre == GenrePlace.Parking) points.Add(dest.acces);
            // la place : on y entre par l'arrière, en marche avant
            Vector3 nez = dest.Rotation * Vector3.forward;
            points.Add(dest.position - nez * 4.5f);
            points.Add(dest.position);
            // les points en double (morceaux qui se touchent) s'en vont
            for (int i = points.Count - 1; i > 0; i--)
                if (Vector3.ProjectOnPlane(points[i] - points[i - 1], Vector3.up).sqrMagnitude < 0.09f) points.RemoveAt(i - 1);
            return true;
        }

        // Où la voie s'arrête avant le milieu d'un nœud : au bord d'un carrefour (la moitié de la plus large route qui y arrive + 1 m) ;
        // sur un simple coude (2 routes), presque au milieu.
        float Retrait(int noeud)
        {
            var n = noeuds[noeud];
            if (n.troncons.Count < 3) return 1f;
            float plusLarge = 0f;
            foreach (int k in n.troncons) plusLarge = Mathf.Max(plusLarge, troncons[k].demiChaussee);
            return plusLarge + 1f;
        }

        // Le virage entre la fin du morceau « avant » et le début du morceau « apres » : Bézier tirée vers le croisement de leurs voies.
        [Tooltip("Virage à droite : le point de contrôle de la courbe est tiré de cette part vers le milieu du carrefour (0 = il serre le coin du trottoir).")]
        [Range(0f, 0.9f)] public float elargirVirageDroite = 0.5f;

        // Le rayon d'un carrefour : du milieu au bord de sa tuile (la plus grande bande d'arrêt), au moins 4 m.
        public float RayonCarrefour(int noeud)
        {
            float r = 4f;
            foreach (int k in noeuds[noeud].troncons)
            {
                var t = troncons[k];
                if (t.a == noeud) r = Mathf.Max(r, t.retraitA);
                if (t.b == noeud) r = Mathf.Max(r, t.retraitB);
            }
            return r;
        }

        void Virage(List<Vector3> points, (int troncon, bool sens, float s0, float s1) avant, (int troncon, bool sens, float s0, float s1) apres, Vector3 centre)
        {
            // depuis là où il est vraiment (la voie de gauche s'il tourne à gauche), vers la voie de droite de la rue suivante
            Vector3 p0 = points.Count > 0 ? points[points.Count - 1] : SurVoie(avant.troncon, avant.sens, avant.s1), p2 = SurVoie(apres.troncon, apres.sens, apres.s0);
            SurAxe(avant.troncon, avant.s1, out var d0); if (!avant.sens) d0 = -d0;
            SurAxe(apres.troncon, apres.s0, out var d1); if (!apres.sens) d1 = -d1;
            Vector3 controle = (p0 + p2) / 2f;
            float croise = d0.x * d1.z - d0.z * d1.x;
            if (Mathf.Abs(croise) > 0.15f)
            {
                // p0 + d0 × t = p2 − d1 × u (à plat)
                Vector3 ecart = p2 - p0;
                float t = (ecart.x * d1.z - ecart.z * d1.x) / croise;
                float u = (d0.x * ecart.z - d0.z * ecart.x) / croise;
                if (t > 0f && u > 0f && t < 40f) { controle = p0 + d0 * t; controle.y = (p0.y + p2.y) / 2f; }
                // à droite, on serre le coin du trottoir et les roues arrière (qui coupent toujours plus court) montaient dessus
                // (2026-11-16, capture de Benjamin) : le contrôle est tiré vers le milieu du carrefour, le virage s'élargit
                if (croise < 0f) { var c = Vector3.Lerp(controle, centre, elargirVirageDroite); c.y = controle.y; controle = c; }
            }
            const int Pas = 6;
            for (int i = 1; i < Pas; i++)
            {
                float f = (float)i / Pas;
                points.Add((1 - f) * (1 - f) * p0 + 2f * (1 - f) * f * controle + f * f * p2);
            }
        }

        void Carrefour(int noeud, List<Vector3> carrefours)
        {
            if (carrefours != null && noeuds[noeud].troncons.Count >= 3) carrefours.Add(noeuds[noeud].position);
        }

        // ───── À pied : les trottoirs d'abord (2026-11-16, Benjamin : « les PNJ marchent sur les trottoirs ; ils peuvent marcher sur
        // l'herbe, mais en priorité les trottoirs ») ─────
        [Header("À pied (coût du sol pour le chemin des PNJ)")]
        [Tooltip("Largeur du trottoir au bord de la chaussée (m) : le pack fait 1,5 m.")]
        public float largeurTrottoir = 1.6f;
        [Tooltip("Coût de la chaussée (on la traverse, on n'y marche pas).")]
        public float coutChaussee = 5f;
        [Tooltip("Coût du reste (herbe, terre, cours) : plus haut, ils font de plus grands détours par les trottoirs.")]
        public float coutAilleurs = 2.5f;

        const float TailleCase = 20f;
        Dictionary<long, List<(int troncon, int segment)>> grille;

        // Le réseau a été refait (générateur) : l'index sera refait au prochain usage.
        public void Invalider() => grille = null;
        void OnEnable() => grille = null;

        static long Cle(int x, int z) => ((long)x << 32) ^ (uint)z;

        void Indexer()
        {
            grille = new Dictionary<long, List<(int, int)>>();
            for (int i = 0; i < troncons.Count; i++)
            {
                var axe = troncons[i].axe;
                float marge = troncons[i].demiChaussee + largeurTrottoir + 1f;
                for (int k = 0; k + 1 < axe.Count; k++)
                {
                    Vector3 a = axe[k], b = axe[k + 1];
                    int x0 = Mathf.FloorToInt((Mathf.Min(a.x, b.x) - marge) / TailleCase), x1 = Mathf.FloorToInt((Mathf.Max(a.x, b.x) + marge) / TailleCase);
                    int z0 = Mathf.FloorToInt((Mathf.Min(a.z, b.z) - marge) / TailleCase), z1 = Mathf.FloorToInt((Mathf.Max(a.z, b.z) + marge) / TailleCase);
                    for (int x = x0; x <= x1; x++)
                        for (int z = z0; z <= z1; z++)
                        {
                            long c = Cle(x, z);
                            if (!grille.TryGetValue(c, out var liste)) grille[c] = liste = new List<(int, int)>();
                            liste.Add((i, k));
                        }
                }
            }
        }

        // Le coût de marcher en p : 1 sur un trottoir, coutChaussee sur la chaussée, coutAilleurs ailleurs (pour Chemin.Trouver).
        public float CoutPieton(Vector3 p)
        {
            if (grille == null) Indexer();
            if (!grille.TryGetValue(Cle(Mathf.FloorToInt(p.x / TailleCase), Mathf.FloorToInt(p.z / TailleCase)), out var liste)) return coutAilleurs;
            bool trottoir = false;
            foreach (var (i, k) in liste)
            {
                var t = troncons[i];
                Vector3 a = t.axe[k], b = t.axe[k + 1];
                Vector2 ab = new Vector2(b.x - a.x, b.z - a.z), ap = new Vector2(p.x - a.x, p.z - a.z);
                float l2 = ab.sqrMagnitude;
                float s = l2 > 1e-6f ? Mathf.Clamp01(Vector2.Dot(ap, ab) / l2) : 0f;
                float d = (ap - ab * s).magnitude;
                if (d < t.demiChaussee) return coutChaussee;   // sur la chaussée d'une route (même si le trottoir d'une autre est là)
                if (d < t.demiChaussee + largeurTrottoir) trottoir = true;
            }
            return trottoir ? 1f : coutAilleurs;
        }

        // Le point de l'axe le plus proche de p : le tronçon, la distance à l'axe, l'abscisse (m depuis a).
        public bool PlusProche(Vector3 p, out int indexTroncon, out float distance, out float abscisse, out Vector3 point)
        {
            indexTroncon = -1; distance = float.MaxValue; abscisse = 0f; point = p;
            for (int i = 0; i < troncons.Count; i++)
            {
                var axe = troncons[i].axe;
                float cumul = 0f;
                for (int k = 0; k + 1 < axe.Count; k++)
                {
                    Vector3 a = axe[k], b = axe[k + 1];
                    Vector3 ab = b - a; ab.y = 0f;
                    float l = ab.magnitude;
                    if (l < 1e-4f) continue;
                    Vector3 ap = p - a; ap.y = 0f;
                    float s = Mathf.Clamp(Vector3.Dot(ap, ab) / l, 0f, l);
                    Vector3 q = a + (b - a) * (s / l);
                    float d = Vector3.ProjectOnPlane(p - q, Vector3.up).magnitude;
                    if (d < distance) { distance = d; indexTroncon = i; abscisse = cumul + s; point = q; }
                    cumul += l;
                }
            }
            return indexTroncon >= 0;
        }
    }
}
