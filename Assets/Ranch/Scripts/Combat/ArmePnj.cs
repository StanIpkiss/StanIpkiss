using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // UNE ARME DANS LA MAIN D'UN PNJ (2026-11-30, Benjamin : « que l'employé qui a l'arme puisse braquer les clans et se défendre ; arme
    // aussi ceux qui rackettent ; je veux voir une situation où ça dégénère » ; Docs/Armes.md). Posée par code (ArmePnj.De) :
    //  - Sortir / Ranger : le pistolet (le même modèle que celui du joueur, ReglagesRanch.prefabPistolet, sans son script) dans sa main
    //    droite, canon vers le bas tant qu'il ne vise personne ;
    //  - Braquer(cible) : il s'arrête, se tourne vers elle, le bras tendu (IK : GestePnj.PoserBras), le canon sur sa poitrine ;
    //  - Feu(cible) : il tire toutes les `cadenceTirPnj` s ; il touche selon la distance (ReglagesRanch > Armes) ; le décor entre eux arrête
    //    la balle, et une balle ratée peut toucher quelqu'un d'autre ; sur un PNJ : CombattantPnj.PrendreCoup (elle peut tuer) ; sur le
    //    joueur : sa Vie (K.O. à 0, pas la mort) ;
    //  - chaque tir : le son, l'éclair, un bruit déclaré (les bêtes ont peur), la conversation en cours se coupe (DialoguePnj.Combat).
    // Tant qu'il vise, son corps est à lui (CorpsPnj.Suspendre : sa routine attend) et il ne se bat plus aux poings. K.O. ou mort : l'arme
    // tombe (rangée). Celui qui le commande choisit ses cibles ; ArmePnj ne décide rien.
    // Qui s'en sert : la livraison à protéger (2026-12-27) : à pied, TireurHill (à l'abri entre deux sorties) ; assis dans une voiture, TirPassager (il
    // pose lui-même le bras : PoseAilleurs). Une cible assise dans une voiture : une balle juste passe par la vitre.
    public class ArmePnj : MonoBehaviour
    {
        static ReglagesRanch R => ReglagesRanch.Charges;

        // L'arme de ce PNJ (posée s'il manque).
        public static ArmePnj De(Transform t)
        {
            if (!t) return null;
            var racine = DialoguePnj.RacineDe(t);
            var a = racine.GetComponent<ArmePnj>();
            return a ? a : racine.gameObject.AddComponent<ArmePnj>();
        }

        // Celle qu'il a déjà (sans en poser).
        public static ArmePnj Sur(Transform t) => t ? DialoguePnj.RacineDe(t).GetComponent<ArmePnj>() : null;
        // Il a son arme à la main (sortie, visant ou non).
        public static bool Tient(Transform t) { var a = Sur(t); return a && a.Sortie; }

        public bool Sortie => arme;
        public bool Braque => cible;
        public bool Tire => feu && cible;
        public Transform Cible => cible;
        public int Tirs { get; private set; }
        // Comme il vise (1 : ReglagesRanch > Armes) et ce que ses balles enlèvent au joueur (négatif : ReglagesRanch) : à celui qui le commande.
        public float Precision { get; set; } = 1f;
        public float DegatsJoueur { get; set; } = -1f;
        // Il est du côté de John : ses balles ne touchent ni John ni un autre homme à lui.
        public bool AvecJohn { get; set; }
        // Assis dans cette voiture : elle n'arrête pas ses balles (sa remorque, si). Son bras et l'arme sont posés par TirPassager.
        public Transform SaVoiture { get; set; }
        public bool PoseAilleurs { get; set; }
        public float PartRecul => recul * recul;
        public void Placer(Vector3 lieu, Quaternion sens) { if (arme) arme.transform.SetPositionAndRotation(lieu, sens); }
        // Ce qui se passe (pour le journal de celui qui le commande).
        public System.Action<string> Journal;

        GameObject arme;
        Transform bouche;
        Light eclair;
        AudioSource haut;
        Transform cible;
        bool feu, corpsPris;
        float prochainTir, finEclair, poids, recul;
        Vie vie;
        Animator anim;
        CorpsPnj corps;
        readonly RaycastHit[] touches = new RaycastHit[16];
        static readonly IComparer<RaycastHit> ParDistance = Comparer<RaycastHit>.Create((a, b) => a.distance.CompareTo(b.distance));

        Animator Anim => anim ? anim : anim = GetComponentInChildren<Animator>();
        CorpsPnj Corps => corps ? corps : corps = CorpsPnj.De(transform);
        Transform Os(HumanBodyBones os) => Anim && Anim.isHuman ? Anim.GetBoneTransform(os) : null;

        void Awake() => vie = Vie.De(this);

        // ───── ce que les autres demandent ─────

        public void Sortir()
        {
            if (arme || !PeutTenir) return;
            var modele = R ? R.prefabPistolet : null;
            if (modele)
            {
                // une copie du pistolet du joueur, SANS ses scripts (créée inactive : son Awake ne tourne pas)
                var attente = new GameObject("(arme en préparation)");
                attente.SetActive(false);
                arme = Instantiate(modele.gameObject, attente.transform);
                foreach (var b in arme.GetComponentsInChildren<MonoBehaviour>(true)) DestroyImmediate(b);
                foreach (var c in arme.GetComponentsInChildren<Collider>(true)) DestroyImmediate(c);
                foreach (var rb in arme.GetComponentsInChildren<Rigidbody>(true)) DestroyImmediate(rb);
                foreach (var s in arme.GetComponentsInChildren<AudioSource>(true)) DestroyImmediate(s);
                arme.transform.SetParent(transform, false);
                Destroy(attente);
                arme.SetActive(true);
                bouche = arme.transform.Find("Bouche");
                if (bouche) { var e = bouche.Find("Eclair"); if (e) Destroy(e.gameObject); var f = bouche.Find("Flamme"); if (f) Destroy(f.gameObject); }
            }
            else
            {
                arme = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(arme.GetComponent<Collider>());
                arme.transform.SetParent(transform, false);
                arme.transform.localScale = new Vector3(0.04f, 0.1f, 0.22f);
            }
            arme.name = "Arme du PNJ";
            // (audit 2026-12-02) DANS la main : accrochée à l'os de sa main droite (elle suit le bras même si LateUpdate ne la replace pas) ;
            // LateUpdate l'oriente toujours vers la cible
            var os = Os(HumanBodyBones.RightHand);
            if (os) arme.transform.SetParent(os, true);
            CreerEclair();
            Dire("sort son arme");
        }

        public void Braquer(Transform laCible)
        {
            if (!PeutTenir || !laCible) return;
            Sortir();
            if (cible != laCible) Dire($"braque {Nom(laCible)}");
            cible = laCible;
            Corps.Visee = laCible;   // (il lui fait face, même en marchant)
            PrendreCorps();
            // il ne se bat plus aux poings
            var c = GetComponent<CombattantPnj>();
            if (c && c.EnCombat) c.Cesser("sort son arme");
        }

        public void Feu(Transform laCible)
        {
            if (!PeutTenir || !laCible) return;
            bool nouveau = !feu || cible != laCible;
            Braquer(laCible);
            if (nouveau) { feu = true; prochainTir = Mathf.Max(prochainTir, Time.time + (R ? R.delaiPremierTirPnj : 0.4f)); Dire($"ouvre le feu sur {Nom(laCible)}"); }
        }

        public void CesserLeFeu() => feu = false;

        // Il baisse son arme (toujours à la main, canon vers le sol) et rend son corps.
        public void Baisser()
        {
            if (cible) Dire("baisse son arme");
            cible = null;
            feu = false;
            if (corps) corps.Visee = null;
            RendreCorps();
        }

        public void Ranger()
        {
            Baisser();
            if (arme) { Destroy(arme); Dire("range son arme"); }
            arme = null;
            bouche = null;
            eclair = null;
        }

        // Blessé trop gravement pour tenir une arme (la livraison à protéger, HommeDeJohn).
        public bool Desarme { get; set; }
        bool PeutTenir => EnEtat && !Desarme;

        // L'arme lui échappe et tombe pour de vrai (2026-12-27, Benjamin : « il fasse tomber son arme »). Assis : entre les deux sièges.
        public void Lacher(Vector3 elan)
        {
            var bac = TryGetComponent(out HommeDeMain h) && h.Assis && TryGetComponent(out PoseAssisePnj pose) ? PassagerVehicule.Bac(pose.assise) : null;
            if (bac) Sortir();   // (rentré, il ne la montrait plus : on la voit tomber quand même)
            if (!arme) return;
            Dire("lâche son arme");
            if (eclair) eclair.enabled = false;
            if (bac) ArmeTombee.TomberDansLaCabine(arme, transform, Os(HumanBodyBones.RightHand), bac);
            else ArmeTombee.Tomber(arme, elan);
            arme = null;
            Ranger();
        }

        // Debout et vivant (au sol, il ne tient plus rien).
        bool EnEtat => !vie || (!vie.EstKO && !vie.Mort);

        // ───── chaque image ─────

        void Update()
        {
            if (eclair && eclair.enabled && Time.time >= finEclair) eclair.enabled = false;
            if (!EnEtat) { if (arme) { Ranger(); Dire("tombe : l'arme lui échappe"); } return; }
            if (!cible) return;
            if (CibleHorsJeu(cible)) { Dire($"{Nom(cible)} est à terre"); cible = null; feu = false; Corps.Visee = null; return; }
            if (feu && poids > 0.85f && Time.time >= prochainTir && DeFace(30f)) Tirer();
        }

        // Son corps est tourné vers sa cible, à tant de degrés près : sinon il se tourne d'abord, le bras baissé (2026-12-28, Benjamin : « il tirait dans
        // son dos »). Assis dans une voiture, TirPassager s'en occupe.
        bool DeFace(float angle) => PoseAilleurs || Vector3.Angle(Vector3.ProjectOnPlane(cible.position - transform.position, Vector3.up), Corps.Avant) < angle;

        // Le bras (IK, après l'animation) et l'arme dans la main.
        void LateUpdate()
        {
            poids = Mathf.MoveTowards(poids, cible && EnEtat && DeFace(55f) ? 1f : 0f, Time.deltaTime / 0.25f);
            recul = Mathf.MoveTowards(recul, 0f, Time.deltaTime / 0.28f);
            float saute = recul * recul;   // (le coup part : l'arme saute, le bras plie, l'épaule encaisse)
            if (!arme || PoseAilleurs) return;
            var epaule = Os(HumanBodyBones.RightUpperArm);
            var coude = Os(HumanBodyBones.RightLowerArm);
            var main = Os(HumanBodyBones.RightHand);
            Vector3 avant = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
            if (cible && epaule && coude && main && poids > 0f)
            {
                var buste = Os(HumanBodyBones.Chest);
                if (buste && saute > 0f) buste.rotation = Quaternion.AngleAxis(-6f * saute, Vector3.Cross(Vector3.up, avant)) * Quaternion.AngleAxis(5f * saute, Vector3.up) * buste.rotation;
                Vector3 vise = PointVise(cible);
                Vector3 dir = (vise - epaule.position).normalized;
                Vector3 pole = Vector3.Cross(Vector3.up, dir).normalized * 0.4f + Vector3.down * 0.9f;
                GestePnj.PoserBras(epaule, coude, main, epaule.position + dir * (0.6f - 0.09f * saute) + Vector3.up * (0.07f * saute), pole, poids);
            }
            Vector3 position = main ? main.position : transform.position + Vector3.up * 1f + avant * 0.3f;
            Quaternion bas = Quaternion.LookRotation((avant * 0.35f + Vector3.down).normalized, avant);
            Quaternion haut = cible ? Quaternion.LookRotation((PointVise(cible) - position).normalized, Vector3.up) : bas;
            if (cible) haut *= Quaternion.Euler(-24f * saute, 0f, 0f);
            arme.transform.SetPositionAndRotation(position, Quaternion.Slerp(bas, haut, poids));
        }

        // ───── le tir ─────

        void Tirer()
        {
            prochainTir = Time.time + (R ? R.cadenceTirPnj : 0.9f) * Random.Range(0.85f, 1.2f);
            Tirs++;
            recul = 1f;
            Vector3 depart = bouche ? bouche.position : arme ? arme.transform.position : transform.position + Vector3.up * 1.4f;
            Vector3 vise = PointVise(cible);
            float distance = Vector3.Distance(depart, vise);
            float chance = Mathf.Lerp(R ? R.precisionPnjPres : 0.6f, R ? R.precisionPnjLoin : 0.15f, Mathf.InverseLerp(3f, 25f, distance)) * Precision;
            bool juste = Random.value < chance;
            Vector3 direction = (vise - depart).normalized;
            if (!juste)
            {
                // raté : la balle part à côté (un peu haut, bas, à gauche, à droite)
                Vector3 droite = Vector3.Cross(Vector3.up, direction).normalized;
                direction = Quaternion.AngleAxis(Random.Range(2.5f, 7f) * (Random.value < 0.5f ? -1f : 1f), Vector3.up)
                          * Quaternion.AngleAxis(Random.Range(-4f, 4f), droite) * direction;
            }

            // le son, l'éclair, le bruit, la conversation coupée
            if (!haut) { haut = gameObject.AddComponent<AudioSource>(); haut.playOnAwake = false; haut.spatialBlend = 1f; haut.minDistance = 4f; haut.maxDistance = 120f; }
            haut.PlayOneShot(Pistolet.SonFabrique(), 0.8f);
            if (eclair) { eclair.enabled = true; finEclair = Time.time + 0.05f; }
            Bruits.Emettre(new Bruit(GenreBruit.Autre, 0.95f, 90f), depart);
            DialoguePnj.Combat(depart, $"{name} tire");

            // dans une voiture : elle l'entoure ; une balle juste passe par la vitre (pas à travers la remorque)
            var vise_ = cible.GetComponentInParent<Joueur>();
            var habitacle = VoitureDe(cible);

            // le premier obstacle qui n'est pas lui-même
            int n = Physics.RaycastNonAlloc(depart, direction, touches, 80f, ~0, QueryTriggerInteraction.Ignore);
            System.Array.Sort(touches, 0, n, ParDistance);
            for (int i = 0; i < n; i++)
            {
                var t = touches[i].transform;
                if (t.IsChildOf(transform)) continue;
                bool remorque = t.GetComponentInParent<Remorque>();
                if (SaVoiture && !remorque && t.IsChildOf(SaVoiture)) continue;
                bool parLaVitre = juste && habitacle && !remorque && t.IsChildOf(habitacle);
                if (AvecJohn && !parLaVitre && (t.GetComponentInParent<Joueur>() || HommeDeMain.Ami(t))) continue;
                // le joueur
                var joueur = parLaVitre ? vise_ : t.GetComponentInParent<Joueur>();
                if (joueur)
                {
                    var vieJoueur = Vie.De(joueur);
                    float avant = vieJoueur ? vieJoueur.Valeur : 0f;
                    if (vieJoueur) vieJoueur.Encaisser(DegatsJoueur >= 0f ? DegatsJoueur : R ? R.degatsBalleJoueur : 25f, transform, false);
                    EffetCoup.Jouer(touches[i].point);
                    Dire($"tir n° {Tirs} : TOUCHE LE JOUEUR à {touches[i].distance:0.0} m : vie {avant:0} → {(vieJoueur ? vieJoueur.Valeur : 0f):0}{(vieJoueur && vieJoueur.EstKO ? " : K.O." : "")}");
                    return;
                }
                // un PNJ : la balle doit passer près de son corps (sa capsule est large)
                var c = CombattantPnj.De(parLaVitre ? cible : t);
                if (c)
                {
                    if (!parLaVitre && !Pistolet.DansLeCorps(c.transform, depart, direction)) continue;
                    // (un homme à John encaisse comme John : jamais mort d'une seule balle ; Benjamin : « que ça soit pas trop du hasard »)
                    bool ami = HommeDeMain.Ami(c.transform);
                    bool tete = juste && !ami && Random.value < (R ? R.chanceTetePnj : 0.1f);
                    float degats = ami ? (DegatsJoueur >= 0f ? DegatsJoueur : R ? R.degatsBalleJoueur : 25f) : tete ? (R ? R.degatsTetePnj : 100f) : (R ? R.degatsBallePnj : 40f);
                    var v = Vie.De(c);
                    float avant = v ? v.Valeur : 0f;
                    EffetCoup.Jouer(parLaVitre ? vise : Pistolet.PointSurLeCorps(c.transform, depart, direction, touches[i].point));
                    c.PrendreCoup(degats, transform, null, true);
                    Dire($"tir n° {Tirs} : touche {Nom(c.transform)}{(tete ? " À LA TÊTE" : "")} à {touches[i].distance:0.0} m : vie {avant:0} → {(v ? v.Valeur : 0f):0}{(v && v.Mort ? " : MORT" : "")}");
                    return;
                }
                // le décor
                EffetCoup.Jouer(touches[i].point);
                if (!touches[i].rigidbody && !Pistolet.Roule(t)) Pistolet.TrouDeBalle(touches[i].point, touches[i].normal);
                Dire($"tir n° {Tirs} : {(juste ? "le décor arrête la balle" : "raté")} (« {t.name} » à {touches[i].distance:0.0} m ; chance de toucher {chance * 100f:0} % à {distance:0.0} m)");
                return;
            }
            Dire($"tir n° {Tirs} : raté, rien touché (chance {chance * 100f:0} % à {distance:0.0} m)");
        }

        // La voiture où il est assis (John ou un PNJ) ; null : à pied.
        public static Transform VoitureDe(Transform t)
        {
            if (!t) return null;
            var joueur = t.GetComponentInParent<Joueur>();
            if (joueur)
            {
                var mains = joueur.GetComponentInChildren<Mains>();
                return mains && mains.Vehicule ? mains.Vehicule.transform : null;
            }
            var h = t.GetComponentInParent<HommeDeMain>();
            return h && h.Assis ? h.transform.parent : null;
        }

        // Où il vise : la poitrine (l'os du torse), sinon 1,3 m au-dessus de ses pieds.
        public static Vector3 PointVise(Transform t)
        {
            if (!t) return Vector3.zero;
            if (t.TryGetComponent(out PoseAssisePnj assis) && assis.enabled && assis.Mesuree) return assis.Buste;
            var racine = t.GetComponentInParent<Joueur>() ? t.GetComponentInParent<Joueur>().transform : DialoguePnj.RacineDe(t);
            var a = racine.GetComponentInChildren<Animator>();
            var torse = a && a.isHuman ? a.GetBoneTransform(HumanBodyBones.Chest) : null;
            return torse ? torse.position : racine.position + Vector3.up * 1.3f;
        }

        // Sa cible n'est plus à viser (au sol, morte, partie).
        static bool CibleHorsJeu(Transform t)
        {
            if (!t || !t.gameObject.activeInHierarchy) return true;
            var v = Vie.De(t);
            return v && (v.EstKO || v.Mort);
        }

        // ───── le corps, l'éclair, le journal ─────

        void PrendreCorps()
        {
            if (corpsPris) return;
            corpsPris = true;
            Corps.Suspendre();
        }

        void RendreCorps()
        {
            if (!corpsPris) return;
            corpsPris = false;
            if (corps) corps.Reprendre();
        }

        void OnDisable() { if (corps) corps.Visee = null; RendreCorps(); if (arme) Destroy(arme); arme = null; cible = null; feu = false; }

        void CreerEclair()
        {
            var parent = bouche ? bouche : arme.transform;
            var lumiere = new GameObject("Eclair");
            lumiere.transform.SetParent(parent, false);
            lumiere.transform.localPosition = Vector3.forward * 0.03f;
            eclair = lumiere.AddComponent<Light>();
            eclair.type = LightType.Point;
            eclair.range = 5f;
            eclair.intensity = 6f;
            eclair.color = new Color(1f, 0.78f, 0.45f);
            eclair.shadows = LightShadows.None;
            eclair.enabled = false;
        }

        static string Nom(Transform t)
        {
            if (!t) return "?";
            if (t.GetComponentInParent<Joueur>()) return "le joueur";
            return ProfilPnj.NomDe(DialoguePnj.RacineDe(t));
        }

        void Dire(string quoi)
        {
            string ligne = $"{ProfilPnj.NomDe(transform)} {quoi}";
            if (Journal != null) Journal(ligne);
            else Debug.Log($"Ranch : arme d'un PNJ : {ligne}");
        }
    }
}
