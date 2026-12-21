using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Un PNJ au volant qui suit des POINTS donnés (pas le réseau routier) : le pick-up des voleurs de bêtes, qui roule à travers champs. La
    // vraie voiture (VehiculeAMoteur : poussée, freinage, braquage) reçoit ses pédales et son volant.
    //
    // Il CONDUIT PRUDEMMENT (2026-11-29, Benjamin : « il doit bien conduire, c'est pas juste une exception ; faut qu'il fasse attention aux
    // collisions » ; avant, il fonçait dans un portail et montait dessus) :
    //  - il REGARDE DEVANT LUI le long de son trajet : des boîtes de sa largeur, de 0,2 à 2 m au-dessus du sol, tous les 1,5 m, d'autant
    //    plus loin qu'il va vite (regardDevant + 1,5 s de route). Pas compté : lui-même et ce qu'il tire, le sol, une route, une bête dans sa
    //    remorque ;
    //  - il FREINE à temps : sa vitesse permet de s'arrêter à « arretAvant » m de ce qu'il va toucher ;
    //  - il CONTOURNE un obstacle fixe (portail, clôture, mur, véhicule garé) : dès qu'il le voit sur son trajet, il cherche un chemin
    //    autour (GrilleVehicule, la même que pour préparer le vol) jusqu'au premier point libre après lui, et le prend. Rien trouvé : il
    //    attend (Bloque), et celui qui l'a envoyé décide (le vol : « coincé » au bout de 5 s) ;
    //  - devant une bête ou une personne (le joueur compris), il s'arrête et attend qu'elle passe.
    public partial class PiloteTrajet : MonoBehaviour, IPiloteVehicule
    {
        readonly List<Vector3> points = new List<Vector3>();
        int index;
        float vitesseVoulue = 6f;
        VehiculeAMoteur vehicule;

        [Tooltip("Distance (m) de base où il regarde devant lui ; s'y ajoute 1,5 s de route à sa vitesse.")]
        [SerializeField] float regardDevant = 6f;
        [Tooltip("Il s'arrête à cette distance (m) de ce qu'il va toucher.")]
        [SerializeField] float arretAvant = 1.2f;
        [Tooltip("Freinage qu'il s'autorise pour s'arrêter devant un obstacle (m/s²).")]
        [SerializeField] float freinageConfort = 2.5f;
        [Tooltip("Demi-largeur (m) regardée devant lui (le pick-up fait ~2 m de large : 1,1 laisse 10 cm de chaque côté).")]
        [SerializeField] float demiLargeur = 1.1f;
        [Tooltip("Du centre du véhicule à son avant (m).")]
        [SerializeField] float avant = 2.6f;

        public bool Arrive { get; private set; } = true;
        public bool Bloque { get; private set; }
        // Arrêté pour une bête ou une personne devant lui (elle va passer) ; faux : arrêté devant un obstacle fixe qu'il n'a pas pu contourner.
        public bool AttendQuelquun { get; private set; }
        // Ce qui le gêne devant (nom) et à quelle distance de son avant (m) ; null : rien.
        public string Obstacle { get; private set; }
        public float DistanceObstacle { get; private set; } = float.MaxValue;
        // Le journal de celui qui l'a envoyé (le vol de bêtes) : obstacles vus, détours.
        public System.Action<string> Noter;

        public static PiloteTrajet De(VehiculeAMoteur v)
        {
            var p = v.GetComponent<PiloteTrajet>();
            if (!p) p = v.gameObject.AddComponent<PiloteTrajet>();
            p.vehicule = v;
            return p;
        }

        public void Aller(IEnumerable<Vector3> trajet, float vitesse)
        {
            points.Clear();
            points.AddRange(trajet);
            index = 0;
            vitesseVoulue = vitesse;
            Arrive = points.Count == 0;
            vehicule.Pilote = this;
            dernierDetour = -10f;
            detoursRates = 0;
            route.Clear();
            route.AddRange(points);
            progres = 0;
            recul = tempsRecul = tempsBloque = sansAvancer = 0f;
            OublierLeDetour();
        }

        // ───── MANŒUVRER (2026-12-21, le camion de l'abattoir : « bloqué, il ne retournait plus à l'abattoir ») ─────
        // Une étape à l'intérieur du cercle qu'il peut prendre : il tournerait autour sans fin ; il passe à la suivante. Coincé devant un mur, ou plus aucune étape
        // passée depuis longtemps : il recule en braquant, puis reprend son trajet là où il en était. Rien de tout ça sans `Manoeuvre`.
        public bool Manoeuvre { get; set; }
        [Tooltip("Manœuvre : du centre du véhicule à son arrière, et de combien il recule (m).")]
        [SerializeField] float arriere = 2.1f, longueurRecul = 6f;
        readonly List<Vector3> route = new List<Vector3>();
        int progres;
        float recul, tempsRecul, tempsBloque, sansAvancer;

        bool TropSerre(VehiculeAMoteur v, Vector3 p)
        {
            var t = v.transform;
            Vector3 l = Plat(t.InverseTransformPoint(p));
            float r = v.RayonBraquage;
            return l.magnitude < 12f && (l - new Vector3(l.x > 0f ? r : -r, 0f, 0f)).magnitude < r * 0.95f;
        }

        // Vrai : il recule, ses commandes sont prêtes.
        bool Reculer(VehiculeAMoteur v, ref float gaz, ref float frein, ref float tourner)
        {
            var t = v.transform;
            for (int j = progres; j < Mathf.Min(progres + 3, route.Count); j++)
                if (Plat(route[j] - t.position).magnitude < 5f) { progres = j + 1; sansAvancer = 0f; }
            if (recul <= 0f) return false;
            float dt = Time.deltaTime;
            recul -= Mathf.Abs(Mathf.Min(0f, v.Vitesse)) * dt;
            tempsRecul += dt;
            bool gene = false;
            int n = Physics.OverlapBoxNonAlloc(t.position - t.forward * (arriere + 0.8f) + Vector3.up * 1.1f, new Vector3(demiLargeur, 0.9f, 0.75f), touches, t.rotation, ~0, QueryTriggerInteraction.Ignore);
            for (int k = 0; k < n; k++) if (Gene(touches[k], t)) gene = true;
            if (gene || recul <= 0f || tempsRecul > 9f)
            {
                recul = 0f;
                tempsBloque = sansAvancer = 0f;
                int j = progres;
                while (j < route.Count - 1 && (Plat(route[j] - t.position).magnitude < 4f || TropSerre(v, route[j]))) j++;
                points.Clear();
                for (int i = Mathf.Min(j, route.Count - 1); i < route.Count; i++) points.Add(route[i]);
                index = 0;
                dernierDetour = Time.time;
                Noter?.Invoke($"(conduite) il a reculé, il reprend sa route à l'étape {j + 1}/{route.Count}");
                frein = 1f;
                return true;
            }
            Vector3 vers = Plat(points[index] - t.position);
            tourner = Vector3.SignedAngle(Plat(t.forward), vers, Vector3.up) > 0f ? -1f : 1f;   // (en reculant, l'avant part de l'autre côté)
            frein = 0f;
            if (v.Vitesse > -2f) gaz = -0.6f;
            return true;
        }

        void ReculerBientot()
        {
            sansAvancer = AttendQuelquun ? 0f : sansAvancer + Time.deltaTime;
            tempsBloque = Bloque && !AttendQuelquun ? tempsBloque + Time.deltaTime : 0f;
            if (tempsBloque < 1f && sansAvancer < 14f) return;
            Noter?.Invoke($"(conduite) {(tempsBloque >= 1f ? $"coincé devant « {Obstacle} »" : "il n'avance plus vers son étape")} : il recule");
            recul = longueurRecul;
            tempsRecul = tempsBloque = sansAvancer = 0f;
        }

        // Pour le journal : où il est, où il va.
        public string Etat => vehicule ? $"en ({transform.position.x:0.0};{transform.position.z:0.0}), cap {transform.eulerAngles.y:0}°, {vehicule.Vitesse * 3.6f:0} km/h, vers {(index < points.Count ? $"({points[index].x:0};{points[index].z:0})" : "rien")}"
            + (recul > 0f ? ", recule" : "") + (Obstacle != null ? $", « {Obstacle} » à {DistanceObstacle:0.0} m" : "") : "";

        static Vector3 Plat(Vector3 v) => Vector3.ProjectOnPlane(v, Vector3.up);

        // ÉVITER (2026-12-03, voir PiloteVehicule.Evite) : un obstacle devant (même une personne) : il braque vers un côté libre au lieu
        // d'attendre ; aucun : comme avant.
        public bool Evite { get; set; }
        float angleEvitement = float.NaN, finEvitement;

        public bool Commandes(VehiculeAMoteur v, out float gaz, out float frein, out float tourner)
        {
            gaz = tourner = 0f;
            frein = 1f;
            Bloque = false;
            AttendQuelquun = false;
            if (Arrive) return true;
            var t = v.transform;
            if (Habile && SuivreLePassage(v, ref gaz, ref frein, ref tourner)) return true;
            if (Manoeuvre && !v.Retenu && Reculer(v, ref gaz, ref frein, ref tourner)) return true;
            // (un point passé de côté, tout près derrière lui : au suivant, il ne tourne pas autour)
            while (index < points.Count - 1 && (Plat(points[index] - t.position).magnitude is var d && (d < 4f || (d < 8f && Vector3.Dot(Plat(points[index] - t.position), t.forward) < 0f) || (Manoeuvre && TropSerre(v, points[index]))))) index++;
            var vers = Plat(points[index] - t.position);
            bool dernier = index == points.Count - 1;
            float distance = vers.magnitude;
            float devant = Vector3.Dot(vers, t.forward);
            if (dernier && (distance < 0.6f || devant < 0f))
            {
                Arrive = true;
                return true;
            }
            float angle = Vector3.SignedAngle(Plat(t.forward), vers, Vector3.up);
            tourner = Mathf.Clamp(angle / Mathf.Max(5f, v.BraquagePossible), -1f, 1f);
            float voulue = Mathf.Lerp(vitesseVoulue, 2.2f, Mathf.Clamp01(Mathf.Abs(angle) / 45f));
            if (dernier) voulue = Mathf.Min(voulue, Mathf.Sqrt(Mathf.Max(0f, distance - 0.4f) * 2f * 1.8f) + 0.4f);

            // ── ce qu'il y a devant lui, sur son trajet ──
            float libre = Habile ? Prevoir(v, out var gene, out bool vivant) : DevantLibre(t, Mathf.Abs(v.Vitesse), out gene, out vivant);
            if (Habile) ChercherUnPassage(v, gene, libre);
            if (Evite && libre < 12f && !(Time.time < finEvitement))
            {
                float a = EvitementVehicule.DirectionLibre(t, avant, demiLargeur, Mathf.Max(6f, libre + 6f), angle);
                if (!float.IsNaN(a)) { angleEvitement = a; finEvitement = Time.time + 1.2f; }
            }
            if (Evite && Time.time < finEvitement && !float.IsNaN(angleEvitement))
            {
                tourner = Mathf.Clamp(angleEvitement / Mathf.Max(5f, v.BraquagePossible), -1f, 1f);
                voulue = Mathf.Min(voulue, Mathf.Max(vitesseVoulue * 0.6f, 4f));
            }
            else if (libre < float.MaxValue)
            {
                // un obstacle FIXE : il cherche à le contourner (une fois toutes les 2 s au plus)
                if (!Habile && !vivant && Time.time - dernierDetour > 2f && (!Manoeuvre || libre > 2f)) Contourner(t, gene, libre);
                // la vitesse qui lui permet de s'arrêter à « arretAvant » m
                float marge = Mathf.Max(0f, libre - arretAvant);
                voulue = Mathf.Min(voulue, Mathf.Sqrt(2f * freinageConfort * marge));
                // (2026-12-21) la voiture ou la remorque du joueur, et lui pas loin : on ne manœuvre pas, on va le lui dire (EquipageBloque)
                if (voulue < 0.3f) { voulue = 0f; Bloque = true; AttendQuelquun = vivant || (Agacement.EstAuJoueur(gene, out _) && Agacement.Loin(t.position) < 25f); }
            }
            if (Manoeuvre && !v.Retenu && !(Habile && Bloque && !SansIssue)) ReculerBientot();
            if (v.Vitesse > voulue + 0.3f || (voulue == 0f && v.Vitesse > 0.05f)) { frein = Mathf.Clamp01((v.Vitesse - voulue) / 3f + 0.15f); if (voulue == 0f) frein = 1f; return true; }
            if (voulue == 0f) return true;
            frein = 0f;
            gaz = Mathf.Clamp01((voulue - v.Vitesse) / 2f);
            return true;
        }

        // La distance (m, depuis son avant) jusqu'à ce qui le gêne SUR SON TRAJET ; MaxValue : rien. « vivant » : une bête ou une personne
        // (il attend, il ne contourne pas).
        static readonly Collider[] touches = new Collider[24];
        float DevantLibre(Transform t, float vitesse, out Collider gene, out bool vivant)
        {
            gene = null;
            vivant = false;
            Obstacle = null;
            DistanceObstacle = float.MaxValue;
            float portee = regardDevant + vitesse * 1.5f;
            var demi = new Vector3(demiLargeur, 0.9f, 0.75f);
            // le trajet devant lui : sa position, puis les points qui restent
            Vector3 precedent = t.position;
            float parcouru = 0f;
            int i = index;
            Vector3 suivant = points[i];
            // la première boîte juste devant le capot, dans son axe
            for (float d = avant + 0.75f; d <= avant + portee;)
            {
                Vector3 centre, dir;
                if (d <= avant + 1.5f) { centre = t.position + t.forward * d; dir = t.forward; }
                else
                {
                    // le long des points
                    float reste = d - parcouru;
                    while (true)
                    {
                        float seg = Plat(suivant - precedent).magnitude;
                        if (reste <= seg || i >= points.Count - 1) break;
                        reste -= seg;
                        parcouru += seg;
                        precedent = suivant;
                        suivant = points[++i];
                    }
                    Vector3 s = Plat(suivant - precedent);
                    if (s.sqrMagnitude < 1e-4f) break;
                    dir = s.normalized;
                    if (reste > s.magnitude + 0.5f) break;   // au-delà du dernier point : rien à regarder
                    centre = precedent + dir * reste;
                }
                float sol = TrajetVoiture.HauteurSol(centre, t.position.y);
                var rot = Quaternion.LookRotation(Plat(dir).sqrMagnitude > 1e-4f ? Plat(dir) : t.forward);
                int n = Physics.OverlapBoxNonAlloc(new Vector3(centre.x, sol + 1.1f, centre.z), demi, touches, rot, ~0, QueryTriggerInteraction.Ignore);
                for (int k = 0; k < n; k++)
                {
                    var c = touches[k];
                    if (!Gene(c, t)) continue;
                    gene = c;
                    vivant = c.GetComponentInParent<Animal>() || c.GetComponentInParent<Joueur>() || c.GetComponentInParent<HommeDeMain>()
                             || c is CharacterController || c.GetComponentInParent<Employe>();
                    Obstacle = c.name;
                    DistanceObstacle = Mathf.Max(0f, d - avant - 0.75f);
                    return DistanceObstacle;
                }
                d += 1.5f;
            }
            return float.MaxValue;
        }

        // Ce qui compte comme obstacle devant lui.
        static bool Gene(Collider c, Transform lui)
        {
            if (!c || c is TerrainCollider || c.transform.IsChildOf(lui)) return false;
            if (c.GetComponent<SolMarchable>()) return false;
            var bete = c.GetComponentInParent<Bovin>();
            if (bete && bete.Transportee) return false;   // dans sa remorque
            // un petit objet libre (seau, sac…) qu'il pousserait : pas un obstacle ; une bête, une personne : oui
            if (c.attachedRigidbody && !c.attachedRigidbody.isKinematic && !c.GetComponentInParent<Animal>() && c.bounds.size.y < 0.6f) return false;
            return true;
        }

        // ── le détour ──
        float dernierDetour = -10f;
        int detoursRates;

        void Contourner(Transform t, Collider gene, float libre)
        {
            dernierDetour = Time.time;
            // le but : le premier point du trajet à au moins 6 m après l'obstacle, et libre
            Vector3 obstacle = t.position + t.forward * (avant + libre + 0.75f);
            int cible = -1;
            for (int i = index; i < points.Count; i++)
            {
                if (Plat(points[i] - t.position).magnitude < Plat(obstacle - t.position).magnitude + 6f) continue;
                cible = i;
                break;
            }
            if (cible < 0) cible = points.Count - 1;
            Vector3 but = points[cible];
            float rayon = Mathf.Clamp(Plat(but - t.position).magnitude * 0.75f + 12f, 15f, 45f);
            var grille = new GrilleVehicule(null, (t.position + but) / 2f, rayon, new[] { t });
            var detour = grille.Vers(t.position, Plat(t.forward).normalized, but);
            if (detour == null || detour.Count < 2)
            {
                detoursRates++;
                Noter?.Invoke($"(conduite) « {gene.name} » à {libre:0.0} m devant : aucun détour trouvé ({detoursRates}) ; il attend");
                return;
            }
            // le détour remplace le trajet jusqu'au but
            var nouveaux = new List<Vector3>(detour);
            for (int i = cible + 1; i < points.Count; i++) nouveaux.Add(points[i]);
            points.Clear();
            points.AddRange(nouveaux);
            index = 0;
            Noter?.Invoke($"(conduite) « {gene.name} » à {libre:0.0} m devant : détour de {detour.Count} points jusqu'en ({but.x:0},{but.z:0})");
        }
    }
}
