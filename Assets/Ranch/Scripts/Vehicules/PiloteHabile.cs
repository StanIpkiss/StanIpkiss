using System.Collections.Generic;
using UnityEngine;
using Pose = Ranch.DetourVehicule.Pose;

namespace Ranch
{
    // UN CONDUCTEUR HABILE (2026-12-21, Benjamin : « j'étais garé et ils ont foncé sur moi… il faut que ça soit plus intelligent, elle peut dévier sa trajectoire, mais
    // elle va pas venir à chaque fois et se confronter ») ; `Habile`, les Hill qui livrent et le camion de l'abattoir :
    //  - il PRÉVOIT où ses roues l'emmènent (pas seulement où passe son trajet) et freine à temps ;
    //  - quelque chose d'immobile sur sa route (véhicule garé, personne qui ne bouge pas, mur) : il cherche un passage (DetourVehicule), marche arrière comprise ;
    //  - ce qui bouge : il attend que ça passe ;
    //  - `SansIssue` seulement quand il n'y a vraiment aucun passage : là, quelqu'un descend (EquipageBloque).
    public partial class PiloteTrajet
    {
        public bool Habile { get; set; }
        // Arrêté, et aucun passage trouvé (ou quelqu'un gigote devant lui depuis longtemps).
        public bool SansIssue { get; private set; }
        // Il ne peut plus rien faire tout seul : c'est le moment d'aller voir celui qui bloque.
        public bool Coince => Bloque && (!Habile || SansIssue);

        const float AttenteDeCeQuiBouge = 12f;
        DetourVehicule recherche;
        SuiviDetour suivi;
        readonly List<float> placesDesButs = new List<float>();   // où il retrouve sa ligne (m depuis son départ)
        float placeDuBut;
        readonly List<Collider> contreLui = new List<Collider>();   // ce qui le touchait déjà au départ du détour, et à quelle distance
        readonly List<float> contreLuiLoin = new List<float>();
        Rect empreinte;
        float avantReel, demiCabine, solDepart;
        Transform geneVue;
        Vector3 geneOu, departDetour;
        float geneBouge, geneRegard, prochainEssai, arreteDepuis, debutSuivi, regardSuivi;
        int echecs;

        void OublierLeDetour()
        {
            recherche = manoeuvre = null;
            suivi = null;
            sansManoeuvre = false;
            prochaineManoeuvre = 0f;
            SansIssue = false;
            echecs = 0;
            prochainEssai = 0f;
            arreteDepuis = -1f;
            geneVue = null;
            if (!Habile) return;
            empreinte = PlaceBasCote.Mesurer(vehicule);
            var cabine = PlaceBasCote.Mesurer(vehicule, false);
            avantReel = cabine.yMax;
            demiCabine = Mathf.Clamp(cabine.width / 2f, 1f, 1.25f);
        }

        static Vector3 Devant(float cap) => new Vector3(Mathf.Sin(cap), 0f, Mathf.Cos(cap));
        Pose Ici(Transform t) => new Pose(t.position.x, t.position.z, t.eulerAngles.y * Mathf.Deg2Rad);

        // ───── 1. Où il va vraiment passer ─────

        // Il refait à l'avance ses propres coups de volant, sur la distance qu'il regarde : combien de mètres avant de toucher quelque chose (MaxValue : rien).
        float Prevoir(VehiculeAMoteur v, out Collider gene, out bool vivant)
        {
            gene = null;
            vivant = false;
            Obstacle = null;
            DistanceObstacle = float.MaxValue;
            var t = v.transform;
            const float pas = 0.5f;
            float portee = regardDevant + Mathf.Abs(v.Vitesse) * 1.5f, cap = t.eulerAngles.y * Mathf.Deg2Rad, roues = 0f, fait = ligne.Fait;
            Vector3 p = t.position, bout = SurLigne(ligne.Total);
            for (float s = 0f; s <= portee; s += pas)
            {
                Vector3 devant = Devant(cap), centre = p + devant * (avantReel - 0.05f);
                float sol = TrajetVoiture.HauteurSol(centre, t.position.y);
                int n = Physics.OverlapBoxNonAlloc(new Vector3(centre.x, sol + 1.1f, centre.z), new Vector3(demiCabine, 0.85f, 0.35f), touches, Quaternion.LookRotation(devant), ~0, QueryTriggerInteraction.Ignore);
                for (int k = 0; k < n; k++)
                {
                    var c = touches[k];
                    if (!Gene(c, t)) continue;
                    gene = c;
                    vivant = Vivant(c);
                    Obstacle = c.name;
                    return DistanceObstacle = s;
                }
                fait = ligne.Avancer(p.x, p.z, fait);
                float reste = ligne.Total - fait;
                if (reste < 0.6f || (reste < 2.5f && Vector3.Dot(Plat(bout - p), devant) < 0f)) break;   // (arrivé : après, ça ne le gêne pas)
                float max = Mathf.Max(5f, v.BraquagePossible);
                float voulu = Mathf.Clamp(ligne.Roues(p.x, p.z, cap, fait, v.Vitesse, v.Empattement, out _), -max, max);
                roues = Mathf.MoveTowards(roues, voulu, 90f * pas / Mathf.Max(2f, Mathf.Abs(v.Vitesse)));
                cap += pas / v.Empattement * Mathf.Tan(roues * Mathf.Deg2Rad);
                p += Devant(cap) * pas;
            }
            return float.MaxValue;
        }

        static bool Vivant(Collider c) => c is CharacterController && !c.GetComponentInParent<Vehicule>() || c.GetComponentInParent<Animal>() || c.GetComponentInParent<Joueur>() || c.GetComponentInParent<CorpsPnj>();

        // Le tout dont ce collider est un morceau (la voiture, pas son capot).
        static Transform Objet(Collider c)
        {
            Component tout = c.GetComponentInParent<Vehicule>();
            if (!tout) tout = c.GetComponentInParent<Remorque>();
            if (!tout) tout = c.GetComponentInParent<Animal>();
            if (!tout) tout = c.GetComponentInParent<Joueur>();
            if (!tout) tout = c.GetComponentInParent<CorpsPnj>();
            return tout ? tout.transform : c.transform;
        }

        // ───── 2. Quelque chose le gêne : par où passer ? ─────

        void ChercherUnPassage(VehiculeAMoteur v, Collider gene, float libre)
        {
            if (v.Retenu || libre == float.MaxValue)
            {
                recherche = null;
                geneVue = null;
                arreteDepuis = -1f;
                if (!v.Retenu) { echecs = 0; SansIssue = false; }
                return;
            }
            // ça bouge ? (regardé 4 fois par seconde ; une personne ou une bête : immobile depuis une seconde et demie)
            var objet = Objet(gene);
            if (objet != geneVue) { geneVue = objet; geneOu = objet.position; geneBouge = Vivant(gene) || gene.GetComponentInParent<Vehicule>() ? Time.time : -10f; geneRegard = Time.time + 0.25f; }
            else if (Time.time >= geneRegard)
            {
                geneRegard = Time.time + 0.25f;
                if (Plat(objet.position - geneOu).magnitude > 0.12f) geneBouge = Time.time;
                geneOu = objet.position;
            }
            bool bouge = Time.time - geneBouge < (Vivant(gene) ? 1.5f : 0.7f);
            bool arrete = Mathf.Abs(v.Vitesse) < 0.3f;
            if (!arrete) arreteDepuis = -1f;
            else if (arreteDepuis < 0f) arreteDepuis = Time.time;
            if (bouge)
            {
                recherche = null;
                SansIssue = arrete && Time.time - arreteDepuis > AttenteDeCeQuiBouge;
                return;
            }
            if (recherche == null)
            {
                if (Time.time < prochainEssai) return;
                recherche = PreparerRecherche(v, libre);
            }
            recherche.Chercher(2.0);
            if (!recherche.Fini) return;
            if (recherche.Chemin != null)
            {
                bool recule = recherche.Chemin.Exists(p => p.arriere);
                Noter?.Invoke($"(conduite) « {gene.name} » à {libre:0.0} m devant : il a trouvé un passage{(recule ? ", en reculant d'abord" : "")} ({recherche.Chemin.Count * 1.5f:0} m, {recherche.Essais} essais)");
                placeDuBut = placesDesButs[recherche.But];
                suivi = new SuiviDetour(recherche.Chemin, v.Empattement);
                debutSuivi = Time.time;
                echecs = 0;
                SansIssue = false;
            }
            else
            {
                if (arrete) echecs++;
                prochainEssai = Time.time + (echecs < 2 ? 1.5f : 4f);
                if (echecs == 2) Noter?.Invoke($"(conduite) « {gene.name} » à {libre:0.0} m devant : aucun passage ({recherche.Essais} essais, {placesDesButs.Count} endroits où reprendre sa route ; il fait {empreinte.height:0.0} × {empreinte.width:0.0} m)");
                SansIssue = echecs >= 2;
            }
            recherche = null;
        }

        DetourVehicule PreparerRecherche(VehiculeAMoteur v, float libre)
        {
            var t = v.transform;
            departDetour = t.position;
            solDepart = TrajetVoiture.HauteurSol(t.position, t.position.y);
            // son trajet, tous les mètres, avec sa direction
            var trajet = new List<Pose>();
            var places = new List<float>();
            for (float s = ligne.Fait; trajet.Count < 55; s += 1f)
            {
                var ou = SurLigne(Mathf.Min(s, ligne.Total));
                trajet.Add(new Pose(ou.x, ou.z, ligne.Cap(s)));
                places.Add(Mathf.Min(s, ligne.Total));
                if (s >= ligne.Total) break;
            }
            for (int i = 0; i < trajet.Count; i++)
            {
                Pose a = trajet[Mathf.Max(0, i - 2)], b = trajet[Mathf.Min(trajet.Count - 1, i + 2)], p = trajet[i];
                if (Mathf.Abs(b.x - a.x) + Mathf.Abs(b.z - a.z) > 0.1f) p.cap = Mathf.Atan2(b.x - a.x, b.z - a.z);
                trajet[i] = p;
            }
            // ce qui le touche déjà : il a le droit de s'en éloigner
            contreLui.Clear();
            contreLuiLoin.Clear();
            Vector3 milieu = Milieu(Ici(t));
            foreach (var c in Dessus(v, Ici(t), 0.3f)) { contreLui.Add(c); contreLuiLoin.Add(Loin(c, milieu)); }
            // il reprend sa route après l'obstacle : les premiers endroits où il tient en entier, une fois passé ce qui gêne
            var buts = new List<Pose>();
            placesDesButs.Clear();
            int premier = 0, debutGene = -1;
            for (int i = 0; i < trajet.Count && i <= libre + 6f; i++) if (!Tient(v, trajet[i], 0.15f, false)) { debutGene = i; break; }
            premier = Mathf.Min(5, trajet.Count - 1);
            if (debutGene >= 0)
            {
                premier = trajet.Count;
                for (int i = debutGene + 1; i < trajet.Count; i++) if (Tient(v, trajet[i], 0.15f, false)) { premier = i; break; }
            }
            for (int i = premier; i < trajet.Count && buts.Count < 14; i++)
                if (Tient(v, trajet[i], 0.15f, false)) { buts.Add(trajet[i]); placesDesButs.Add(places[i]); }
            float rayon = v.Empattement / Mathf.Tan(Mathf.Atan(v.Empattement / v.RayonBraquage) * 0.87f);   // (un peu moins que son braquage à fond)
            return new DetourVehicule(Ici(t), buts, trajet, rayon, p => Tient(v, p, 0.3f, true));
        }

        Vector3 Milieu(Pose p) => new Vector3(p.x, 0f, p.z) + Quaternion.Euler(0f, p.cap * Mathf.Rad2Deg, 0f) * new Vector3(empreinte.center.x, 0f, empreinte.center.y);

        static float Loin(Collider c, Vector3 p)
        {
            p.y = c.bounds.center.y;
            return Plat(c.bounds.ClosestPoint(p) - p).magnitude;
        }

        // Ce qu'il toucherait à cet endroit, lui et sa remorque.
        static readonly Collider[] dessus = new Collider[32];
        static readonly List<Collider> trouves = new List<Collider>();
        List<Collider> Dessus(VehiculeAMoteur v, Pose p, float marge)
        {
            trouves.Clear();
            Vector3 m = Milieu(p);
            m.y = TrajetVoiture.HauteurSol(m, solDepart) + 1.3f;
            int n = Physics.OverlapBoxNonAlloc(m, new Vector3(empreinte.width / 2f + marge, 0.95f, empreinte.height / 2f + marge), dessus, Quaternion.Euler(0f, p.cap * Mathf.Rad2Deg, 0f), ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) if (Gene(dessus[i], v.transform)) trouves.Add(dessus[i]);
            return trouves;
        }

        bool Tient(VehiculeAMoteur v, Pose p, float marge, bool enPartant)
        {
            // (une pente trop raide : pas par là)
            Vector3 ici = new Vector3(p.x, solDepart, p.z);
            float loin = Plat(ici - departDetour).magnitude;
            if (loin > 1f && Mathf.Abs(TrajetVoiture.HauteurSol(ici, solDepart) - solDepart) > 0.5f + loin * 0.25f) return false;
            foreach (var c in Dessus(v, p, marge))
            {
                int k = enPartant ? contreLui.IndexOf(c) : -1;
                if (k < 0 || loin > 4f || Loin(c, Milieu(p)) < contreLuiLoin[k] - 0.05f) return false;
            }
            return true;
        }

        // ───── 3. Il le prend ─────

        bool SuivreLePassage(VehiculeAMoteur v, ref float gaz, ref float frein, ref float tourner)
        {
            if (suivi == null) return false;
            var t = v.transform;
            if (v.Retenu || Time.time - debutSuivi > 45f) { suivi = null; ligne.NouveauDepart(); return false; }
            suivi.Commander(Ici(t), v.Vitesse, out float roues, out float allure);
            if (suivi.Arrive)
            {
                suivi = null;
                tempsBloque = 0f;
                ligne.Reprendre(placeDuBut);
                return false;
            }
            // quelqu'un s'est mis dans le passage : il s'arrête, et il cherchera autrement
            if (Time.time >= regardSuivi)
            {
                regardSuivi = Time.time + 0.15f;
                for (int i = suivi.Index; i < Mathf.Min(suivi.Index + 3, suivi.Chemin.Count); i++)
                    foreach (var c in Dessus(v, suivi.Chemin[i], 0f))
                        if (!contreLui.Contains(c))
                        {
                            Noter?.Invoke($"(conduite) « {c.name} » s'est mis dans son passage : il s'arrête");
                            suivi = null;
                            prochainEssai = Time.time + 0.8f;
                            return true;
                        }
            }
            tourner = Mathf.Clamp(roues / Mathf.Max(5f, v.BraquagePossible), -1f, 1f);
            float va = v.Vitesse, sens = Mathf.Sign(allure);
            if (allure == 0f || va * sens < -0.1f) { frein = 1f; return true; }
            float ecart = Mathf.Abs(allure) - Mathf.Abs(va);
            frein = ecart < -0.3f ? Mathf.Clamp01(-ecart / 3f + 0.15f) : 0f;
            if (ecart > 0f) gaz = sens * Mathf.Clamp(ecart / 2f, 0.15f, 0.7f);
            return true;
        }

        // ───── 4. Perdu : il s'arrête, réfléchit, et fait UNE manœuvre (2026-12-22, « il tournait en rond devant la boucherie ») ─────
        // Presque un tour sans avancer sur sa ligne, 30 m pour rien, ou sa route est derrière lui : une manœuvre en avant et en arrière pour la retrouver.
        DetourVehicule manoeuvre;
        bool sansManoeuvre;
        float prochaineManoeuvre;

        bool RetrouverSaLigne(VehiculeAMoteur v, ref float frein)
        {
            var t = v.transform;
            if (manoeuvre == null)
            {
                if (Time.time < prochaineManoeuvre || ligne.Reste < 2.5f) return false;
                bool derriere = Vector3.Angle(Plat(t.forward), Plat(SurLigne(ligne.Fait + 5f) - t.position)) > 110f;
                if (!ligne.Perdu && !derriere) return false;
                frein = 1f;
                if (Mathf.Abs(v.Vitesse) > 0.1f) return true;
                Noter?.Invoke($"(conduite) {(derriere ? "sa route est derrière lui" : "il tourne sans avancer")} : il cherche une manœuvre");
                recherche = null;
                manoeuvre = PreparerRecherche(v, -7f);   // (rien devant lui à passer : n'importe où plus loin sur sa ligne)
            }
            frein = 1f;
            manoeuvre.Chercher(2.0);
            if (!manoeuvre.Fini) return true;
            if (manoeuvre.Chemin != null)
            {
                Noter?.Invoke($"(conduite) manœuvre trouvée ({manoeuvre.Chemin.Count * 1.5f:0} m, {manoeuvre.Essais} essais)");
                placeDuBut = placesDesButs[manoeuvre.But];
                suivi = new SuiviDetour(manoeuvre.Chemin, v.Empattement);
                debutSuivi = Time.time;
                ligne.NouveauDepart();
            }
            else
            {
                Noter?.Invoke($"(conduite) aucune manœuvre ({manoeuvre.Essais} essais)");
                sansManoeuvre = ligne.Perdu;   // (ReculerBientot prend la suite)
                prochaineManoeuvre = Time.time + 3f;
            }
            manoeuvre = null;
            return true;
        }
    }
}
