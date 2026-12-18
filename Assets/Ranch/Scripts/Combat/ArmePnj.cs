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
    // (2026-12-16) Personne ne s'en sert pour l'instant : c'était le racket des boutiques, parti avec les commerces à acheter.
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
        // Ce qui se passe (pour le journal de celui qui le commande).
        public System.Action<string> Journal;

        GameObject arme;
        Transform bouche;
        Light eclair;
        AudioSource haut;
        Transform cible;
        bool feu, corpsPris;
        float prochainTir, prochainFace, finEclair, poids;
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
            if (arme || !EnEtat) return;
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
            if (!EnEtat || !laCible) return;
            Sortir();
            if (cible != laCible) Dire($"braque {Nom(laCible)}");
            cible = laCible;
            PrendreCorps();
            // il ne se bat plus aux poings
            var c = GetComponent<CombattantPnj>();
            if (c && c.EnCombat) c.Cesser("sort son arme");
        }

        public void Feu(Transform laCible)
        {
            if (!EnEtat || !laCible) return;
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

        // Debout et vivant (au sol, il ne tient plus rien).
        bool EnEtat => !vie || (!vie.EstKO && !vie.Mort);

        // ───── chaque image ─────

        void Update()
        {
            if (eclair && eclair.enabled && Time.time >= finEclair) eclair.enabled = false;
            if (!EnEtat) { if (arme) { Ranger(); Dire("tombe : l'arme lui échappe"); } return; }
            if (!cible) return;
            if (CibleHorsJeu(cible)) { Dire($"{Nom(cible)} est à terre"); cible = null; feu = false; return; }
            // face à sa cible (pas pendant un pas qu'on lui fait faire : il avance ou recule, l'arme toujours sur elle)
            if (Time.time >= prochainFace && Corps.CheminFini)
            {
                prochainFace = Time.time + 0.3f;
                Corps.FaireFace(cible.position - transform.position, true);
            }
            if (feu && poids > 0.85f && Time.time >= prochainTir) Tirer();
        }

        // Le bras (IK, après l'animation) et l'arme dans la main.
        void LateUpdate()
        {
            poids = Mathf.MoveTowards(poids, cible && EnEtat ? 1f : 0f, Time.deltaTime / 0.25f);
            if (!arme) return;
            var epaule = Os(HumanBodyBones.RightUpperArm);
            var coude = Os(HumanBodyBones.RightLowerArm);
            var main = Os(HumanBodyBones.RightHand);
            Vector3 avant = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
            if (cible && epaule && coude && main && poids > 0f)
            {
                Vector3 vise = PointVise(cible);
                Vector3 dir = (vise - epaule.position).normalized;
                Vector3 pole = Vector3.Cross(Vector3.up, dir).normalized * 0.4f + Vector3.down * 0.9f;
                GestePnj.PoserBras(epaule, coude, main, epaule.position + dir * 0.6f, pole, poids);
            }
            Vector3 position = main ? main.position : transform.position + Vector3.up * 1f + avant * 0.3f;
            Quaternion bas = Quaternion.LookRotation((avant * 0.35f + Vector3.down).normalized, avant);
            Quaternion haut = cible ? Quaternion.LookRotation((PointVise(cible) - position).normalized, Vector3.up) : bas;
            arme.transform.SetPositionAndRotation(position, Quaternion.Slerp(bas, haut, poids));
        }

        // ───── le tir ─────

        void Tirer()
        {
            prochainTir = Time.time + (R ? R.cadenceTirPnj : 0.9f) * Random.Range(0.85f, 1.2f);
            Tirs++;
            Vector3 depart = bouche ? bouche.position : arme ? arme.transform.position : transform.position + Vector3.up * 1.4f;
            Vector3 vise = PointVise(cible);
            float distance = Vector3.Distance(depart, vise);
            float chance = Mathf.Lerp(R ? R.precisionPnjPres : 0.6f, R ? R.precisionPnjLoin : 0.15f, Mathf.InverseLerp(3f, 25f, distance));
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

            // le premier obstacle qui n'est pas lui-même
            int n = Physics.RaycastNonAlloc(depart, direction, touches, 80f, ~0, QueryTriggerInteraction.Ignore);
            System.Array.Sort(touches, 0, n, ParDistance);
            for (int i = 0; i < n; i++)
            {
                var t = touches[i].transform;
                if (t.IsChildOf(transform)) continue;
                // le joueur
                var joueur = t.GetComponentInParent<Joueur>();
                if (joueur)
                {
                    var vieJoueur = Vie.De(joueur);
                    float avant = vieJoueur ? vieJoueur.Valeur : 0f;
                    if (vieJoueur) vieJoueur.Encaisser(R ? R.degatsBalleJoueur : 25f, transform, false);
                    EffetCoup.Jouer(touches[i].point);
                    Dire($"tir n° {Tirs} : TOUCHE LE JOUEUR à {touches[i].distance:0.0} m : vie {avant:0} → {(vieJoueur ? vieJoueur.Valeur : 0f):0}{(vieJoueur && vieJoueur.EstKO ? " : K.O." : "")}");
                    return;
                }
                // un PNJ : la balle doit passer près de son corps (sa capsule est large)
                var c = CombattantPnj.De(t);
                if (c)
                {
                    if (!Pistolet.DansLeCorps(c.transform, depart, direction)) continue;
                    bool tete = juste && Random.value < (R ? R.chanceTetePnj : 0.1f);
                    float degats = tete ? (R ? R.degatsTetePnj : 100f) : (R ? R.degatsBallePnj : 40f);
                    var v = Vie.De(c);
                    float avant = v ? v.Valeur : 0f;
                    EffetCoup.Jouer(Pistolet.PointSurLeCorps(c.transform, depart, direction, touches[i].point));
                    c.PrendreCoup(degats, transform, null, true);
                    Dire($"tir n° {Tirs} : touche {Nom(c.transform)}{(tete ? " À LA TÊTE" : "")} à {touches[i].distance:0.0} m : vie {avant:0} → {(v ? v.Valeur : 0f):0}{(v && v.Mort ? " : MORT" : "")}");
                    return;
                }
                // le décor
                EffetCoup.Jouer(touches[i].point);
                if (!touches[i].rigidbody) Pistolet.TrouDeBalle(touches[i].point, touches[i].normal);
                Dire($"tir n° {Tirs} : {(juste ? "le décor arrête la balle" : "raté")} (« {t.name} » à {touches[i].distance:0.0} m ; chance de toucher {chance * 100f:0} % à {distance:0.0} m)");
                return;
            }
            Dire($"tir n° {Tirs} : raté, rien touché (chance {chance * 100f:0} % à {distance:0.0} m)");
        }

        // Où il vise : la poitrine (l'os du torse), sinon 1,3 m au-dessus de ses pieds.
        public static Vector3 PointVise(Transform t)
        {
            if (!t) return Vector3.zero;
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

        void OnDisable() { RendreCorps(); if (arme) Destroy(arme); arme = null; cible = null; feu = false; }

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
