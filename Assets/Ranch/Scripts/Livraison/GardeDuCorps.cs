using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // SES HOMMES LE PROTÈGENT À PIED (2026-12-29, Benjamin : « il descend de la voiture, les hommes de main ils le sécurisent », « rester autour, comme des agents
    // de sécurité, comme une escorte » ; Docs/LivraisonProtegee.md). Refait après son 1er essai : « on se sent pas du tout protégé, ils courent dans tous les sens,
    // je croyais que c'était un bug » : leurs places tournaient avec John, un demi-tour les envoyait tous de l'autre côté. Maintenant :
    //  - CHACUN GARDE SA PLACE, du même côté de John (au nord il reste au nord), choisie une fois, la plus proche de lui ; ils ne se croisent plus.
    //  - Ils bougent ENSEMBLE et s'arrêtent ensemble : John fait quelques pas ou tourne sur lui-même, personne ne bouge ; il s'en va vraiment, ils avancent à son allure.
    //  - Il s'arrête : ils s'arrêtent où ils sont, le dos à lui, et surveillent.
    //  - Pas la place (un mur, une haie) : à la file derrière lui, sur ses traces, au lieu de chercher un autre endroit.
    //  - Il entre quelque part (un toit au-dessus de lui) : ils restent dehors, pas dans le passage de la porte. Jamais derrière la remorque : ses bêtes en descendent.
    // Quand ils descendent et remontent : HommeDeJohn (celui à côté de lui), VoitureDEscorte. Des Hill : TireurHill les prend.
    public class GardeDuCorps : MonoBehaviour
    {
        // Les places autour de lui quand il descend : l'angle à partir de là où il regarde (à droite : +), et la distance (m).
        static readonly Vector2[] Places = { new Vector2(125f, 2.8f), new Vector2(-125f, 3.2f), new Vector2(50f, 4.2f), new Vector2(-50f, 4.2f), new Vector2(180f, 4.6f) };
        const float IlPart = 2.5f, Passage = 1.4f, DerriereLaRemorque = 9f, TropLoin = 7f;   // m
        const float Marche = 1.8f, CourseMax = 6.5f;                                         // m/s
        static readonly Collider[] touches = new Collider[16];
        static readonly RaycastHit[] impacts = new RaycastHit[16];

        // ───── John, une fois par image pour tous ─────

        static int mesureA = -1;
        static Vector3 centre, ancre, avant, allure, entre;   // entre : dans quel sens il est entré
        static float arretDepuis, prochainToit;
        static bool dedans, avance;
        static readonly GardeDuCorps[] prises = new GardeDuCorps[5];
        static readonly Vector3[] decalages = new Vector3[5];
        static readonly List<Vector3> traces = new List<Vector3>();

        static Vector3 Plat(Vector3 v) { v.y = 0f; return v; }

        static void Mesurer(LivraisonProtegee mission)
        {
            if (mesureA == Time.frameCount) return;
            var john = mission.Joueur.transform;
            Vector3 ici = john.position;
            // (il vient de descendre, ou on l'a déplacé : de nouvelles places)
            bool neuf = mesureA < Time.frameCount - 5 || mesureA > Time.frameCount || Plat(ici - avant).magnitude > 4f;
            mesureA = Time.frameCount;
            if (neuf)
            {
                Quaternion face = Quaternion.LookRotation(Plat(john.forward).sqrMagnitude > 0.01f ? Plat(john.forward) : Vector3.forward);
                for (int i = 0; i < Places.Length; i++) { prises[i] = null; decalages[i] = face * Quaternion.Euler(0f, Places[i].x, 0f) * Vector3.forward * Places[i].y; }
                centre = ancre = avant = ici;
                allure = Vector3.zero;
                entre = face * Vector3.forward;
                arretDepuis = prochainToit = 0f;
                dedans = avance = false;
                traces.Clear();
            }
            allure = Vector3.Lerp(allure, Plat(ici - avant) / Mathf.Max(0.001f, Time.deltaTime), 1f - Mathf.Exp(-5f * Time.deltaTime));
            avant = ici;
            if (Time.time >= prochainToit)
            {
                prochainToit = Time.time + 0.2f;
                bool toit = SousUnToit(ici, john);
                if (toit && !dedans && allure.magnitude > 0.3f) entre = allure.normalized;
                dedans = toit;
            }
            if (dedans) { if (avance) { avance = false; ancre = centre; } return; }
            centre = ici;
            if (traces.Count == 0 || Plat(traces[traces.Count - 1] - ici).magnitude > 0.5f) { traces.Add(ici); if (traces.Count > 40) traces.RemoveAt(0); }
            if (!avance) { arretDepuis = 0f; avance = Plat(ici - ancre).magnitude > IlPart; return; }
            arretDepuis = allure.magnitude < 0.5f ? arretDepuis + Time.deltaTime : 0f;
            if (arretDepuis > 0.4f) { avance = false; ancre = ici; }
        }

        static bool SousUnToit(Vector3 p, Transform john)
        {
            int n = Physics.RaycastNonAlloc(p + Vector3.up * 1.2f, Vector3.up, impacts, 9f, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) if (!impacts[i].transform.IsChildOf(john) && !impacts[i].collider.GetComponentInParent<HommeDeMain>()) return true;
            return false;
        }

        // Sur ses traces, à « loin » mètres derrière lui.
        static Vector3 SurSesTraces(float loin)
        {
            Vector3 la = centre;
            for (int i = traces.Count - 1; i >= 0 && loin > 0f; i--)
            {
                loin -= Plat(traces[i] - la).magnitude;
                la = traces[i];
            }
            return la;
        }

        // ───── Lui ─────

        LivraisonProtegee mission;
        HommeDeMain homme;
        int place = -1, garde = -10;
        Vector3 but, ordonne;
        float prochainChoix, prochainOrdre, prochainRegard, alaFileJusqua;
        bool bouge, court, enGarde;
        int departs, courses;             // pour le journal
        float debut, enCourse, aLaFile;
        float marcheAvant, courseAvant;   // ses allures à lui, rendues quand il ne garde plus

        public static GardeDuCorps De(HommeDeMain h, LivraisonProtegee m)
        {
            if (!h.TryGetComponent(out GardeDuCorps g)) { g = h.gameObject.AddComponent<GardeDuCorps>(); g.homme = h; }
            g.mission = m;
            return g;
        }

        void Update() { if (enGarde && Time.frameCount > garde + 1) Relacher(); }
        void OnDisable() { if (enGarde) Relacher(); }

        void Relacher()
        {
            LivraisonProtegee.Noter($"garde à pied, {name} : place {place + 1}, {Time.time - debut:0} s, {departs} départ(s), {courses} course(s), {enCourse:0} s en courant, {aLaFile:0} s à la file");
            enGarde = bouge = court = false;
            homme.Corps.AllureMarche = marcheAvant;
            homme.Corps.AllureCourse = courseAvant;
            if (place >= 0 && prises[place] == this) prises[place] = null;
            place = -1;
        }

        // Une image de garde.
        public void Garder()
        {
            if (homme.AuSol || homme.Assis || Time.deltaTime <= 0f) return;
            Mesurer(mission);
            garde = Time.frameCount;
            if (!enGarde)
            {
                enGarde = true;
                departs = courses = 0;
                enCourse = aLaFile = 0f;
                debut = Time.time;
                marcheAvant = homme.Corps.AllureMarche;
                courseAvant = homme.Corps.AllureCourse;
                homme.Corps.AllureMarche = Marche;
                prochainChoix = prochainOrdre = alaFileJusqua = 0f;
            }
            if (homme.Pris) return;
            Vector3 ici = transform.position;
            if (place < 0 || prises[place] != this) PrendreUnePlace(ici);
            if (Time.time >= prochainChoix) { prochainChoix = Time.time + 0.3f; Choisir(ici); }

            float loin = Plat(but - ici).magnitude;
            if (!bouge && loin > (avance ? 0.8f : 1.8f)) { bouge = true; prochainOrdre = 0f; departs++; }
            if (!bouge) { Surveiller(ici); return; }
            if (!avance && (loin < 0.7f || (homme.Corps.CheminFini && Time.time > prochainOrdre && loin < 1.8f)))
            {
                bouge = court = false;
                prochainRegard = Time.time + Random.Range(0.2f, 0.8f);
                homme.Corps.Arreter();
                return;
            }
            // au pas si John marche doucement, sinon à son allure à lui : ni coup d'arrêt, ni sprint pour deux mètres
            float vite = avance ? allure.magnitude : 0f;
            bool couraitDeja = court;
            court = court ? loin > 1f || vite > Marche : loin > 4f || (vite > Marche + 0.3f && loin > 1f);
            if (court && !couraitDeja) courses++;
            if (court) enCourse += Time.deltaTime;
            if (avance && Time.time < alaFileJusqua) aLaFile += Time.deltaTime;
            homme.Corps.AllureCourse = Mathf.Clamp(vite + loin * 0.5f, 2.8f, CourseMax);
            homme.Corps.Courir(court);
            if (Time.time < prochainOrdre) return;
            // (un peu plus loin que sa place tant que John avance : son chemin ne finit pas entre deux ordres)
            Vector3 vers = but + (avance ? Vector3.ClampMagnitude(allure, 5f) * 0.8f : Vector3.zero);
            if (!homme.Corps.CheminFini && Plat(vers - ordonne).magnitude < 0.6f) return;
            prochainOrdre = Time.time + 0.4f;
            ordonne = vers;
            homme.Ordonner(vers, court);
        }

        // Le dos à John ; de temps en temps, un coup d'œil un peu à côté.
        void Surveiller(Vector3 ici)
        {
            if (Time.time < prochainRegard) return;
            prochainRegard = Time.time + Random.Range(5f, 9f);
            Vector3 dehors = Plat(ici - centre);
            if (dehors.sqrMagnitude > 0.1f) homme.Regarder(ici + Quaternion.Euler(0f, Random.Range(-30f, 30f), 0f) * dehors);
        }

        // La place libre la plus proche de lui ; il la garde tant que John est à pied.
        void PrendreUnePlace(Vector3 ici)
        {
            place = -1;
            float mieux = float.MaxValue;
            for (int i = 0; i < prises.Length; i++)
            {
                var p = prises[i];
                if (p && p != this && p.enGarde && !p.homme.AuSol && !p.homme.Assis) continue;
                float d = Plat(centre + decalages[i] - ici).magnitude;
                if (d < mieux) { mieux = d; place = i; }
            }
            if (place < 0) place = prises.Length - 1;   // (plus de cinq : jamais aujourd'hui)
            prises[place] = this;
            but = ici;
            prochainChoix = 0f;
        }

        void Choisir(Vector3 ici)
        {
            Vector3 sienne = centre + decalages[place];
            if (Time.time >= alaFileJusqua && Convient(sienne)) { but = sienne; return; }
            if (avance)
            {
                if (Time.time >= alaFileJusqua) alaFileJusqua = Time.time + 1.5f;   // (pas une fois à sa place, une fois à la file)
                but = SurSesTraces(2.4f + 1.2f * place);
                return;
            }
            // arrêté : là où il est, si ça va ; sinon un pas de côté, hors du passage
            if (Plat(ici - centre).magnitude < TropLoin && !DansLePassage(ici)) { but = ici; return; }
            Vector3 cote = new Vector3(entre.z, 0f, -entre.x);
            float sens = Vector3.Dot(ici - centre, cote) < 0f ? -1f : 1f;
            foreach (float s in new[] { sens, -sens })
            {
                Vector3 la = centre - entre * (1.2f + 0.6f * place) + cote * (s * (Passage + 1f));
                if (Convient(la)) { but = la; return; }
            }
            but = SurSesTraces(2.4f + 1.2f * place);
        }

        // Le passage de la porte par où John est entré ; là où ses bêtes descendent.
        bool DansLePassage(Vector3 p)
        {
            if (dedans && Mathf.Abs(Vector3.Dot(p - centre, new Vector3(entre.z, 0f, -entre.x))) < Passage) return true;
            var caisse = mission.CaisseRemorque;
            if (!caisse || !caisse.gameObject.activeInHierarchy) return false;
            Vector3 r = caisse.transform.InverseTransformPoint(p) - caisse.center;
            return Mathf.Abs(r.x) < caisse.size.x / 2f + 1.2f && r.z < caisse.size.z / 2f && r.z > -caisse.size.z / 2f - DerriereLaRemorque;
        }

        bool Convient(Vector3 p)
        {
            if (DansLePassage(p)) return false;
            int n = Physics.OverlapCapsuleNonAlloc(p + Vector3.up * 0.7f, p + Vector3.up * 1.6f, 0.4f, touches, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) if (Gene(touches[i])) return false;
            // pas de l'autre côté d'un mur ou d'une haie
            Vector3 d = Plat(p - centre);
            n = Physics.RaycastNonAlloc(centre + Vector3.up * 1.2f, d.normalized, impacts, d.magnitude, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) if (Gene(impacts[i].collider) && !impacts[i].collider.GetComponentInParent<VehiculeAMoteur>()) return false;
            return true;
        }

        bool Gene(Collider c) => !(c is TerrainCollider) && !c.GetComponentInParent<HommeDeMain>() && !c.transform.IsChildOf(mission.Joueur.transform);
    }
}
