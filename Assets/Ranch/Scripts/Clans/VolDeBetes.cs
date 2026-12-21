using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // UN VOL DE BÊTES PAR LES HILL (premier essai, 2026-11-25, Benjamin : « on commence à tester avec une scène pour voir comment ça se passe » ;
    // Docs/VolDeBetes.md, ClansMecaniques.md bloc ★). Tout se passe en vrai, personne n'apparaît ni ne disparaît :
    //  1. leur pick-up et sa remorque arrivent (deux hommes) et s'arrêtent devant la barrière du pâturage ;
    //  2. le CHARGEUR ouvre la barrière, va prendre une bête au licol, la mène à la remorque, la fait monter, recommence (au plus
    //     ReglagesRanch.BetesVolees) ; le GUETTEUR garde la barrière ;
    //  3. le joueur approche : le guetteur vient vers lui et lui PARLE (dialogue « VolHill » ; le joueur peut aussi leur parler, [E]) : se
    //     battre, payer (ils rendent les bêtes et s'en vont), ou laisser faire ; pendant ce temps, le chargeur se presse ;
    //  4. le joueur insiste, frappe, ou reprend une bête menée ([E]) : LES DEUX se battent aux poings jusqu'au K.O. (CombattantPnj), personne ne
    //     meurt. Les deux battus : ils repartent avec ce qui est déjà chargé. Le joueur K.O. : ils reprennent le chargement ;
    //  5. ils remontent et s'en vont ; les bêtes volées sont dans la remorque, là où elle s'arrête.
    public class VolDeBetes : MonoBehaviour
    {
        public enum Etape { Attend, Arrive, Charge, Repart, Parti, Repousse }

        [Header("Qui et où")]
        [SerializeField] VehiculeAMoteur pickUp;
        [SerializeField] Remorque remorque;
        [SerializeField] HommeDeMain chargeur;
        [SerializeField] HommeDeMain guetteur;
        [SerializeField] Paturage cible;
        [Tooltip("Le chemin du pick-up : de là où il arrive à son arrêt devant la barrière.")]
        [SerializeField] Transform[] arrivee = new Transform[0];
        [Tooltip("Le chemin pour repartir.")]
        [SerializeField] Transform[] depart = new Transform[0];

        [Header("Le rythme")]
        [SerializeField, Min(1f)] float vitesse = 9f;
        [Tooltip("Secondes pour passer le licol à une bête.")]
        [SerializeField, Min(0f)] float tempsLicol = 0.8f;
        [Tooltip("Secondes pour faire monter une bête dans la remorque.")]
        [SerializeField, Min(0f)] float tempsMonter = 1f;
        // (2026-11-25, Benjamin : « le vol est trop lent, il faut que les voleurs se dépêchent » : ils courent)
        [Tooltip("Ils courent (à pied et avec une bête) au lieu de marcher.")]
        [SerializeField] bool ilsCourent = true;
        [Tooltip("Leur vitesse sur la route (km/h).")]
        [SerializeField, Min(10f)] float vitesseRouteKmh = 55f;
        [Tooltip("Pressé (le joueur est là), ces temps sont multipliés par ça.")]
        [SerializeField, Range(0.2f, 1f)] float presse = 0.6f;

        [Header("Face au joueur")]
        [Tooltip("Le joueur plus près que ça (m) : ils l'ont vu, le guetteur vient vers lui.")]
        [SerializeField, Min(1f)] float distanceAlerte = 14f;
        [Tooltip("Le joueur plus près que ça (m) d'eux ou de la remorque : il insiste.")]
        [SerializeField, Min(1f)] float distanceBagarre = 3.5f;
        [Tooltip("Il insiste depuis ce temps (s) : le guetteur se bat.")]
        [SerializeField, Min(0f)] float patience = 6f;

        public Etape EtapeEnCours { get; private set; } = Etape.Attend;
        public string Detail { get; private set; } = "attend";
        public bool Alerte { get; private set; }
        public int Quota { get; private set; }
        public int Chargees => remorque ? remorque.NombreBetes : 0;
        public HommeDeMain Chargeur => chargeur;
        public HommeDeMain Guetteur => guetteur;
        public VehiculeAMoteur PickUp => pickUp;
        public bool DansLaRemorque(Bovin b)
        {
            if (!remorque || remorque.Betes == null) return false;
            foreach (var x in remorque.Betes) if (x == b) return true;
            return false;
        }
        public Paturage Cible => cible;
        // Ce qui se passe (le journal de l'essai).
        public event Action<string> Evenement;

        Transform assiseConducteur, mainGauche, mainDroite, assisePassager;
        Bovin menee;
        PieceOuvrante portiere;

        // Les deux sont battus, ou le joueur a payé : ils s'en vont.
        bool Abandon => paye || (chargeur.Battu && guetteur.Battu);
        bool paye, laisse, provoque, aborde;

        // ───── Ce que disent les dialogues (DialoguesVol) ─────

        static readonly List<VolDeBetes> tous = new List<VolDeBetes>();
        void OnEnable() => tous.Add(this);
        void OnDisable() => tous.Remove(this);
        public static VolDeBetes De(HommeDeMain homme)
        {
            foreach (var v in tous) if (v && (v.chargeur == homme || v.guetteur == homme)) return v;
            return null;
        }

        public bool PeutNegocier => EtapeEnCours == Etape.Charge && !paye && !laisse && !provoque && !Abandon;
        public int Prix => Quota * (ReglagesRanch.Charges ? ReglagesRanch.Charges.prixParBeteVoulue : 300);

        // Payés : ils rendent ce qu'ils ont chargé et s'en vont.
        public void Payer()
        {
            if (!PeutNegocier || !Argent.Depenser(Prix)) return;
            Dire($"le joueur paie {Prix} $ : ils rendent les bêtes et s'en vont");
            paye = true;
        }

        // Le joueur les laisse faire : ils ne s'occupent plus de lui (sauf s'il frappe ou reprend une bête).
        public void LaisserFaire()
        {
            laisse = true;
            Dire("le joueur les laisse faire");
        }

        // Ils se battent, dès la fin de la conversation.
        public void Provoquer()
        {
            provoque = true;
            Dire("le joueur les provoque");
        }

        void Bagarre(string pourquoi)
        {
            if (paye) return;
            Dire($"bagarre : {pourquoi}");
            laisse = false;
            chargeur.SeBattre(Joueur.Actuel);
            guetteur.SeBattre(Joueur.Actuel);
        }

        void Dire(string quoi)
        {
            Detail = quoi;
            Evenement?.Invoke(quoi);
        }

        void Passer(Etape e, string quoi)
        {
            EtapeEnCours = e;
            if (e == Etape.Parti || e == Etape.Repousse)
            {
                temps = FindAnyObjectByType<Temps>();
                jourFini = temps ? temps.Jour : 0;
            }
            Dire(quoi);
        }

        // ───── Sur la carte (VolsDesHill) : ils viennent par la route, vers n'importe quel pâturage ─────

        RouteVol route;

        public void Preparer(Paturage paturage, RouteVol parOu)
        {
            cible = paturage;
            route = parOu;
            remorque.Atteler(pickUp);
            Temps.NuitSautee += NuitPassee;
        }

        void OnDestroy() => Temps.NuitSautee -= NuitPassee;

        // Le joueur a dormi : tout est fini au matin (ils sont repartis avec ce qui était déjà chargé ; battus : les bêtes sont rendues).
        void NuitPassee()
        {
            if (route == null || EtapeEnCours == Etape.Attend || vehiculeParti) return;
            StopAllCoroutines();
            LacherLaBete();
            if (EtapeEnCours != Etape.Parti && EtapeEnCours != Etape.Repousse)
            {
                if (paye) remorque.ToutDecharger();
                Passer(chargeur.AuSol && guetteur.AuSol ? Etape.Repousse : Etape.Parti, "le joueur dort : ils ne sont plus là au matin");
            }
            Disparaitre();
            chargeur.gameObject.SetActive(false);
            guetteur.gameObject.SetActive(false);
        }

        // Plus rien d'eux à l'écran : VolsDesHill peut tout retirer.
        public bool Termine => vehiculeParti && !chargeur.gameObject.activeInHierarchy && !guetteur.gameObject.activeInHierarchy;

        // (2026-12-21) « garder » : celui que le joueur a mis à terre reste là ; il s'en va seul le lendemain (HommeDeMain)
        public void Retirer(bool garder = false)
        {
            foreach (var h in new[] { chargeur, guetteur }) if (h && !(garder && h.AuSol)) Destroy(h.gameObject);
            if (pickUp) Destroy(pickUp.gameObject);
            Destroy(gameObject);
        }

        // La route, puis à travers champs jusqu'à l'arrêt. Vrai : ils sont assez près de la barrière pour descendre.
        IEnumerator ArriverParLaRoute()
        {
            for (float limite = Time.time + 8f; Time.time < limite && !(chargeur.Assis && guetteur.Assis);) yield return null;
            yield return Rouler(route.arrivee, 200f, 9f);
            if (Vector3.ProjectOnPlane(pickUp.transform.position - route.arret, Vector3.up).magnitude < 130f) yield return RoulerHorsRoute(route.versArret, 0.8f);
        }

        // « sansArret » : arrivé à moins de ça (m), il enchaîne sans s'arrêter.
        IEnumerator Rouler(ReseauRoutier.Place place, float auPlus, float sansArret = 0f)
        {
            var pilote = pickUp.GetComponent<PiloteVehicule>();
            if (!pilote) pilote = pickUp.gameObject.AddComponent<PiloteVehicule>();
            pickUp.Pilote = pilote;
            pilote.AllureKmh = vitesseRouteKmh;
            if (!pilote.Aller(place)) { Dire("pas d'itinéraire par la route"); yield break; }
            for (float limite = Time.time + auPlus; !pilote.Arrive && pilote.Actif && Time.time < limite;)
            {
                if (Vector3.ProjectOnPlane(pickUp.transform.position - place.position, Vector3.up).magnitude < sansArret) break;
                if (pilote.AttenteDevant > 25f) { Dire($"bloqués sur la route par « {pilote.Obstacle} »"); break; }
                yield return null;
            }
            pilote.Arreter();
        }

        // MESURE (2026-11-29) : ce qui touche le pick-up et sa remorque (leurs boîtes, 0,3 m de marge), hors eux-mêmes et le sol.
        string CeQuiLeTouche()
        {
            var lignes = new List<string>();
            var vus = new HashSet<Collider>();
            foreach (var corps in new[] { pickUp ? pickUp.transform : null, remorque ? remorque.transform : null })
            {
                if (!corps) continue;
                var boite = new Bounds(corps.position, Vector3.zero);
                foreach (var r in corps.GetComponentsInChildren<Renderer>()) boite.Encapsulate(r.bounds);
                boite.Expand(0.6f);
                foreach (var c in Physics.OverlapBox(boite.center, boite.extents, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (!c || c is TerrainCollider || c.transform.IsChildOf(transform) || (pickUp && c.transform.IsChildOf(pickUp.transform))
                        || (remorque && c.transform.IsChildOf(remorque.transform)) || c.GetComponentInParent<HommeDeMain>() || !vus.Add(c)) continue;
                    lignes.Add($"{RouteVol.Chemin(c.transform)} ({c.GetType().Name}, haut {c.bounds.max.y:0.0}, {(Chemin.Gene(c, null) ? "obstacle" : "ignoré")} pour la grille)");
                }
            }
            return lignes.Count == 0 ? "rien" : string.Join(" ; ", lignes);
        }

        IEnumerator RoulerHorsRoute(List<Vector3> points, float allure)
        {
            var pilote = PiloteTrajet.De(pickUp);
            pilote.Noter = Dire;
            pilote.Aller(points, vitesse * allure);
            Vector3 derniere = pickUp.transform.position;
            float immobileDepuis = Time.time;
            for (float limite = Time.time + 90f; !pilote.Arrive && Time.time < limite;)
            {
                // (2026-11-29) arrêté pour quelqu'un devant (une bête, le joueur) : il attend ; arrêté devant un obstacle fixe sans détour : coincé
                if (pilote.AttendQuelquun || Vector3.Distance(derniere, pickUp.transform.position) > 0.5f) { derniere = pickUp.transform.position; immobileDepuis = Time.time; }
                if (Time.time - immobileDepuis > 5f)
                {
                    Dire($"le pick-up est coincé en {pickUp.transform.position:0} ; devant : {(pilote.Obstacle != null ? $"« {pilote.Obstacle} » à {pilote.DistanceObstacle:0.0} m" : "rien vu")} ; contre : {CeQuiLeTouche()}");
                    break;
                }
                yield return null;
            }
            pilote.Aller(System.Array.Empty<Vector3>(), vitesse);   // il s'arrête là
            while (Mathf.Abs(pickUp.Vitesse) > 0.2f) yield return null;
        }

        // La remorque suit le relief (sur la carte) : son essieu au sol, penchée entre le pick-up et lui.
        float hauteurRemorque, penteRemorque, remorqueBase;
        bool baseLue;
        void LateUpdate()
        {
            if (route == null || !remorque || !pickUp.gameObject.activeSelf) return;
            var t = remorque.transform;
            if (!baseLue) { baseLue = true; remorqueBase = t.localPosition.y; }
            Vector3 avant = pickUp.transform.position;
            float solAvant = TrajetVoiture.HauteurSol(avant, avant.y), solEssieu = TrajetVoiture.HauteurSol(t.position, avant.y);
            float longueur = Mathf.Max(1f, Vector3.ProjectOnPlane(avant - t.position, Vector3.up).magnitude);
            float k = 1f - Mathf.Exp(-8f * Time.deltaTime);
            hauteurRemorque = Mathf.Lerp(hauteurRemorque, Mathf.Clamp(solEssieu - solAvant, -1f, 1f), k);
            penteRemorque = Mathf.Lerp(penteRemorque, Mathf.Clamp(Mathf.Atan2(solEssieu - solAvant, longueur) * Mathf.Rad2Deg, -10f, 10f), k);
            t.localPosition = new Vector3(t.localPosition.x, remorqueBase + hauteurRemorque, t.localPosition.z);
            t.localRotation = Quaternion.Euler(penteRemorque, 0f, 0f);
        }

        // ───── Le lendemain ─────

        Temps temps;
        int jourFini;
        bool vehiculeParti;

        // Le lendemain à partir de 6 h, leur pick-up et sa remorque ne sont plus là, dès que le joueur ne les regarde pas (2026-11-25, Benjamin).
        // Repoussés : les bêtes restées dedans descendent d'abord, libres. Partis : elles sont emmenées.
        void FaireDisparaitre()
        {
            if (vehiculeParti) return;
            // sur la carte, partis : au bout de leur route, dès que le joueur ne les voit plus ; sinon le lendemain
            bool toutDeSuite = route != null && EtapeEnCours == Etape.Parti;
            if (!toutDeSuite && (!temps || temps.Jour <= jourFini || temps.Heure < HommeDeMain.HeureDisparition)) return;
            if (HommeDeMain.Vu(pickUp.transform.position, 150f) || HommeDeMain.Vu(remorque.transform.position, 150f)) return;
            var joueur = Joueur.Actuel;
            var mains = joueur ? joueur.GetComponent<Mains>() : null;
            if (mains && mains.Vehicule == pickUp) return;
            Disparaitre();
        }

        void Disparaitre()
        {
            vehiculeParti = true;
            int dedans = Chargees;
            bool rendues = EtapeEnCours == Etape.Repousse;
            if (rendues) remorque.ToutDecharger();
            // (2026-12-18) emmenées : une bête marquée est revendue dans l'enclos d'un acheteur (on peut la reprendre) ; sans marque, perdue
            else foreach (var b in remorque.Betes) if (b && !BetesVolees.Revendre(b)) Destroy(b.gameObject);
            pickUp.gameObject.SetActive(false);   // la remorque et ceux qui sont assis dedans en sont les enfants
            // (resté à pied : parti aussi ; au sol : son corps s'en va de son côté)
            foreach (var h in new[] { chargeur, guetteur }) if (!h.Assis && !h.AuSol) h.gameObject.SetActive(false);
            Dire($"leur pick-up n'est plus là ({dedans} bête(s) {(rendues ? "rendue(s)" : "emmenée(s)")})");
        }

        // ───── La mise en place ─────

        void Start()
        {
            remorque.Atteler(pickUp);
            foreach (var p in pickUp.GetComponentsInChildren<PieceOuvrante>(true)) if (p.Entree) { portiere = p; break; }
            // les sièges : le conducteur derrière le volant, le passager en miroir
            Transform volant = null;
            foreach (var t in pickUp.GetComponentsInChildren<Transform>(true)) if (t.name == "SteeringWheel") { volant = t; break; }
            Vector3 v = volant ? pickUp.transform.InverseTransformPoint(volant.position) : new Vector3(-0.45f, 1.2f, 0.6f);
            assiseConducteur = Repere("AssiseVoleur", v + new Vector3(0f, -0.38f, -0.55f));
            mainGauche = Repere("MainGaucheVoleur", v + Vector3.left * 0.18f);
            mainDroite = Repere("MainDroiteVoleur", v + Vector3.right * 0.18f);
            assisePassager = Repere("AssisePassagerVoleur", new Vector3(-v.x, v.y, v.z) + new Vector3(0f, -0.38f, -0.55f));
            StartCoroutine(MonterAuDepart());
        }

        Transform Repere(string nom, Vector3 local)
        {
            var sol = pickUp.GetComponent<RouesAuSol>();
            var t = new GameObject(nom).transform;
            t.SetParent(sol && sol.Modele ? sol.Modele : pickUp.transform, false);
            t.SetPositionAndRotation(pickUp.transform.TransformPoint(local), pickUp.transform.rotation);
            return t;
        }

        // (leur apparence est tirée au hasard au lancement : on les assoit une fois habillés)
        IEnumerator MonterAuDepart()
        {
            yield return new WaitForSeconds(0.5f);
            bool Habille(HommeDeMain h) { var a = h.GetComponentInChildren<Animator>(); return a && a.isHuman; }
            for (float limite = Time.time + 5f; Time.time < limite && !(Habille(chargeur) && Habille(guetteur));) yield return null;
            chargeur.Asseoir(pickUp.transform, assiseConducteur, mainGauche, mainDroite);
            guetteur.Asseoir(pickUp.transform, assisePassager, null, null);
        }

        static IEnumerable<Vector3> Points(Transform[] liste)
        {
            foreach (var t in liste) if (t) yield return t.position;
        }

        Vector3 PorteGauche => AuNiveau(pickUp.transform.TransformPoint(new Vector3(-1.7f, 0f, 0.4f)));
        Vector3 PorteDroite => AuNiveau(pickUp.transform.TransformPoint(new Vector3(1.7f, 0f, 0.4f)));
        Vector3 DerriereRemorque => AuNiveau(remorque.transform.TransformPoint(new Vector3(0f, 0f, -3.2f)));
        Vector3 AuNiveau(Vector3 p) { p.y = remorque.transform.position.y; return p; }

        // ───── Le déroulé ─────

        // LA SAISIE (2026-11-29, Benjamin : la dette pas payée deux semaines de suite ; « comme un vol ») : ils ne viennent que pour CETTE
        // bête (la plus chère du joueur) ; une seule ; même sans le troupeau minimum d'un vol. Null : un vol ordinaire.
        public Bovin Visee { get; set; }
        public bool EstUneSaisie => Visee;

        public bool Lancer()
        {
            if (EtapeEnCours != Etape.Attend) return false;
            int troupeau = 0;
            foreach (var b in Bovin.Toutes) if (b && b.Paturage && !b.Sauvage) troupeau++;
            if (Visee)
            {
                Quota = 1;
                StartCoroutine(Derouler(troupeau));
                return true;
            }
            Quota = ReglagesRanch.Charges ? ReglagesRanch.Charges.BetesVolees(troupeau) : 1;
            if (Quota <= 0) { Dire($"aucun vol : {troupeau} bêtes, il en faut au moins {ReglagesRanch.Charges.betesMinVol}"); return false; }
            StartCoroutine(Derouler(troupeau));
            return true;
        }

        IEnumerator Derouler(int troupeau)
        {
            Passer(Etape.Arrive, $"le pick-up arrive ({troupeau} bêtes, ils en veulent {Quota})");
            var pilote = PiloteTrajet.De(pickUp);
            pilote.Noter = Dire;
            if (route != null)
            {
                yield return ArriverParLaRoute();
                float loin = Vector3.ProjectOnPlane(pickUp.transform.position - cible.transform.position, Vector3.up).magnitude;
                if (loin > 90f) { Passer(Etape.Parti, $"ils n'ont pas pu arriver (restés à {loin:0} m) : ils renoncent"); yield break; }
            }
            else
            {
                pilote.Aller(Points(arrivee), vitesse);
                for (float limite = Time.time + 90f; !pilote.Arrive && Time.time < limite;) yield return null;
            }
            while (Mathf.Abs(pickUp.Vitesse) > 0.2f) yield return null;

            if (portiere && !portiere.Ouverte) portiere.Basculer();
            yield return new WaitForSeconds(0.4f);
            chargeur.SeLever(PorteGauche, -pickUp.transform.right);
            guetteur.SeLever(PorteDroite, pickUp.transform.right);
            if (portiere && portiere.Ouverte) portiere.FermerDoucement();
            Passer(Etape.Charge, "ils descendent");
            StartCoroutine(Guetter());

            yield return Charger();

            if (paye) remorque.ToutDecharger();
            Passer(Etape.Repart, paye ? "payés, ils repartent sans bête" : Abandon ? "les deux sont battus : ils abandonnent" : $"ils repartent ({Chargees} bête(s) chargée(s))");
            StartCoroutine(Remonter(chargeur));
            StartCoroutine(Remonter(guetteur));
            // l'un des deux au volant, l'autre (debout) a 10 s pour le rejoindre ; les deux au sol : ils sont repoussés
            float fin = Time.time + 120f;
            while (!chargeur.Assis && !guetteur.Assis && !(chargeur.AuSol && guetteur.AuSol) && Time.time < fin) yield return null;
            if (!chargeur.Assis && !guetteur.Assis)
            {
                Passer(Etape.Repousse, $"repoussés : leur pick-up reste là avec {Chargees} bête(s)");
                yield break;
            }
            float attente = Time.time + 10f;
            while (!((chargeur.Assis || chargeur.AuSol) && (guetteur.Assis || guetteur.AuSol)) && Time.time < attente) yield return null;
            string seuls = chargeur.AuSol || guetteur.AuSol ? " (l'un des deux est resté au sol)" : chargeur.Assis && guetteur.Assis ? "" : " (l'un des deux est resté à pied)";
            Dire($"le pick-up s'en va avec {Chargees} bête(s){seuls}");
            if (route != null)
            {
                yield return RoulerHorsRoute(route.versRoute, 0.8f);
                yield return Rouler(route.depart, 180f);
            }
            else
            {
                pilote.Aller(Points(depart), vitesse + 2f);
                for (float limite = Time.time + 120f; !pilote.Arrive && Time.time < limite;) yield return null;
            }
            Passer(Etape.Parti, $"partis avec {Chargees} bête(s) sur {Quota} voulue(s)");
        }

        IEnumerator Remonter(HommeDeMain homme)
        {
            bool gauche = homme == chargeur;
            yield return homme.Aller(gauche ? PorteGauche : PorteDroite, () => EtapeEnCours != Etape.Repart || homme.AuSol, courir: ilsCourent || Alerte || Abandon);
            if (EtapeEnCours != Etape.Repart || homme.Pris || homme.AuSol) yield break;
            // le premier arrivé prend le volant
            bool volantPris = chargeur.Assis || guetteur.Assis;
            if (volantPris) homme.Asseoir(pickUp.transform, assisePassager, null, null);
            else homme.Asseoir(pickUp.transform, assiseConducteur, mainGauche, mainDroite);
            Dire($"{(gauche ? "le chargeur" : "le guetteur")} remonte");
        }

        // ───── Le chargeur ─────

        float Duree(float secondes) => secondes * (Alerte ? presse : 1f);

        IEnumerator Charger()
        {
            // (le chargeur au sol : il ne charge plus ; l'autre repart seul s'il peut)
            Func<bool> arreter = () => Abandon || chargeur.AuSol;
            var barriere = cible.BarriereDeLaPorte;
            if (!barriere) { Dire("le pâturage n'a pas de barrière"); yield break; }
            Vector3 dehors = cible.DerriereLaBarriere(barriere, 2.2f), dedans = cible.DevantLaBarriere(barriere, 2.2f);
            yield return chargeur.Aller(dehors, arreter, ilsCourent);
            if (arreter()) yield break;
            if (!barriere.Ouverte)
            {
                chargeur.Regarder(barriere.Milieu);
                yield return chargeur.Attendre(Duree(0.4f), arreter);
                barriere.Ouvrir();
                Dire("le chargeur ouvre la barrière");
                yield return chargeur.Attendre(0.9f, arreter);
            }
            for (int essai = 0; essai < Quota * 3 && !arreter() && Chargees < Quota && remorque.APlace; essai++)
            {
                if (!cible.Contient(chargeur.transform.position))
                {
                    yield return chargeur.Aller(dehors, arreter, ilsCourent);
                    yield return chargeur.Aller(dedans, arreter, ilsCourent, toutDroit: true);
                }
                var bete = BeteLaPlusProche();
                if (!bete) { Dire("plus de bête à prendre"); break; }
                // il la rejoint (elle bouge)
                for (float limite = Time.time + 25f; !arreter() && bete && Time.time < limite && Ecart(chargeur.transform, bete.transform) > 1.9f;)
                {
                    if (!chargeur.Pris) chargeur.Ordonner(bete.transform.position, ilsCourent);
                    yield return chargeur.Attendre(0.3f, arreter);
                }
                if (arreter() || !bete || Ecart(chargeur.transform, bete.transform) > 2.6f) continue;
                chargeur.Corps.Arreter();
                chargeur.Regarder(bete.transform.position);
                yield return chargeur.Attendre(Duree(tempsLicol), arreter);
                if (arreter() || !bete.PrendreParPnj(chargeur.transform)) continue;
                menee = bete;
                Dire($"le chargeur a pris {bete.Nom}");
                Func<bool> perdue = () => arreter() || !bete || !bete.MeneeParPnj;
                yield return Mener(bete, dedans, perdue, false);
                yield return Mener(bete, dehors, perdue, true);
                yield return Mener(bete, DerriereRemorque, perdue, false);
                if (perdue())
                {
                    // (lâchée dans une bagarre : pas reprise)
                    if (!Abandon && menee && bete && bete.AvecLeJoueur) Bagarre("le joueur reprend une bête");
                    menee = null;
                    continue;
                }
                yield return chargeur.Attendre(Duree(tempsMonter), perdue);
                if (perdue()) { menee = null; continue; }
                menee = null;
                if (remorque.ChargerParPnj(bete)) Dire($"{bete.Nom} est dans la remorque ({Chargees} / {Quota})");
            }
            LacherLaBete();
        }

        // Il marche jusqu'au point, et attend que la bête suive.
        IEnumerator Mener(Bovin bete, Vector3 point, Func<bool> perdue, bool toutDroit)
        {
            if (perdue()) yield break;
            yield return chargeur.Aller(point, perdue, ilsCourent, toutDroit);
            for (float limite = Time.time + 7f; !perdue() && Time.time < limite && Ecart(chargeur.transform, bete.transform) > 4f;) yield return null;
        }

        Bovin BeteLaPlusProche()
        {
            // une saisie : la bête visée seulement (encore dans le pâturage, pas avec le joueur)
            if (Visee) return Visee.Paturage == cible && !Visee.AvecLeJoueur && cible.Contient(Visee.transform.position) ? Visee : null;
            Bovin choisie = null;
            foreach (var b in Bovin.Toutes)
            {
                if (!b || b.Paturage != cible || b.AvecLeJoueur || b.Sauvage || !cible.Contient(b.transform.position)) continue;
                if (!choisie || Ecart(chargeur.transform, b.transform) < Ecart(chargeur.transform, choisie.transform)) choisie = b;
            }
            return choisie;
        }

        static float Ecart(Transform a, Transform b) => Vector3.ProjectOnPlane(a.position - b.position, Vector3.up).magnitude;

        void LacherLaBete()
        {
            if (menee && menee.MeneeParPnj) { Dire($"le chargeur lâche {menee.Nom}"); menee.LaisserParPnj(); }
            menee = null;
        }

        void Update()
        {
            if (EtapeEnCours == Etape.Parti || EtapeEnCours == Etape.Repousse) FaireDisparaitre();
            if (EtapeEnCours != Etape.Charge && EtapeEnCours != Etape.Repart) return;
            // une bagarre (ou l'abandon) : il lâche la bête qu'il mène
            if (menee && (chargeur.EnBagarre || Abandon)) LacherLaBete();
            if (provoque && !DialoguePnj.UnDialogueEnCours) { provoque = false; Bagarre("le joueur l'a cherché"); }

            var joueur = Joueur.Actuel;
            var vie = joueur ? Vie.De(joueur) : null;
            bool ko = vie && vie.EstKO;
            if (ko && !joueurAuSol)
            {
                Dire("le joueur est K.O.");
                chargeur.ReprendreLeDessus();
                guetteur.ReprendreLeDessus();
            }
            joueurAuSol = ko;
            // l'un se bat : l'autre aussi (pas celui qui est déjà battu ou assis)
            if (ko || paye) return;
            if (EnCombat(chargeur) && !guetteur.Battu) guetteur.SeBattre(joueur);
            if (EnCombat(guetteur) && !chargeur.Battu) chargeur.SeBattre(joueur);
        }

        bool joueurAuSol;

        static bool EnCombat(HommeDeMain h)
        {
            var c = h.GetComponent<CombattantPnj>();
            return c && c.EnCombat;
        }

        // ───── Le guetteur ─────

        IEnumerator Guetter()
        {
            var barriere = cible.BarriereDeLaPorte;
            Vector3 poste = barriere ? cible.DerriereLaBarriere(barriere, 3f) - pickUp.transform.forward * 3.5f : PorteDroite;
            float colere = 0f;
            guetteur.Ordonner(poste, ilsCourent);
            while (EtapeEnCours == Etape.Charge)
            {
                yield return new WaitForSeconds(0.25f);
                var joueur = Joueur.Actuel;
                if (!joueur || guetteur.Pris || Abandon || DialoguePnj.UnDialogueEnCours) continue;
                var vie = Vie.De(joueur);
                Vector3 j = joueur.transform.position;
                float pres = Mathf.Min(Ecart(joueur.transform, guetteur.transform), Ecart(joueur.transform, chargeur.transform), Ecart(joueur.transform, remorque.transform));
                bool vu = pres < distanceAlerte && !(vie && vie.EstKO);
                if (vu != Alerte)
                {
                    Alerte = vu;
                    Dire(vu ? $"ils ont vu le joueur (à {pres:0} m)" : "le joueur n'est plus là");
                }
                if (!vu)
                {
                    colere = 0f;
                    if (guetteur.Corps.CheminFini && Vector3.ProjectOnPlane(guetteur.transform.position - poste, Vector3.up).magnitude > 1f) guetteur.Ordonner(poste);
                    continue;
                }
                if (laisse)
                {
                    if (guetteur.Corps.CheminFini && Vector3.ProjectOnPlane(guetteur.transform.position - poste, Vector3.up).magnitude > 1f) guetteur.Ordonner(poste);
                    continue;
                }
                // il vient d'abord lui parler (2026-11-25, Benjamin : « je ne peux pas leur parler, ou vice versa »)
                if (!aborde)
                {
                    if (Ecart(joueur.transform, guetteur.transform) > 2.4f) { guetteur.Ordonner(j - Vector3.ProjectOnPlane(j - guetteur.transform.position, Vector3.up).normalized * 1.6f, courir: pres > 7f); continue; }
                    aborde = true;
                    guetteur.Corps.Arreter();
                    var mains = joueur.GetComponent<Mains>();
                    var dialogue = guetteur.GetComponentInChildren<DialoguePnj>();
                    if (dialogue && dialogue.PeutParler && mains && !mains.Vehicule && !mains.MiniJeuEnCours && !MenuDialogue.Ouverte)
                    {
                        Dire("le guetteur parle au joueur");
                        dialogue.Interagir(mains);
                    }
                    continue;
                }
                colere = pres < distanceBagarre ? colere + 0.25f : Mathf.Max(0f, colere - 0.12f);
                if (colere >= patience)
                {
                    colere = 0f;
                    Bagarre("le joueur insiste");
                    continue;
                }
                // entre le joueur et le chargeur
                Vector3 vers = Vector3.ProjectOnPlane(chargeur.transform.position - j, Vector3.up);
                Vector3 barrage = j + vers.normalized * Mathf.Min(2.2f, vers.magnitude * 0.5f);
                if (Vector3.ProjectOnPlane(guetteur.transform.position - barrage, Vector3.up).magnitude > 1.2f) guetteur.Ordonner(barrage, courir: pres < 8f);
                else { guetteur.Corps.Arreter(); guetteur.Regarder(j); }
            }
        }
    }
}
