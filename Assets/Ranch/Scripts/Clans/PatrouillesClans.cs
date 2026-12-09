using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Ranch
{
    // LES VOITURES DES HILL EN VILLE (2026-12-03 ; Docs/BoucleClans.md). Benjamin : « trois jours que je joue et je n'ai vu aucun clan ; je
    // me fiche de la renommée et du respect : tous les jours, une voiture des Hill doit être dans la ville et tourner » ; puis « il faut
    // vraiment que je sente qu'ils patrouillent, qu'ils bougent ; quitte à en mettre plusieurs ; le joueur doit les éviter pour vendre
    // ses œufs ». Chaque jour, pendant `heuresHillEnVille` (6 h-22 h), `voituresHillEnVille` voitures des Hill tournent en ville (PatrouilleClan),
    // chacune avec ses hommes (`hommesPatrouille`, 4 par voiture, sans doublon). Pas de tirage, ni renommée ni respect. Une voiture
    // partie ou disparue dans la journée : une autre revient 30 s plus tard ; repoussée (tous ses hommes au sol) : celle-là ne revient
    // pas ce jour-là. Posé tout seul dans les scènes de la dette (la carte principale).
    // Aussi (même jour, « des gens du clan qui marchent dans la ville » ; puis « la ville est vide ; des petits groupes, pas tous au même
    // endroit, cohérent ») : `nombreGroupesHillAPied` (6) groupes de `hommesParGroupeAPied` (3) Hill à pied (`hommesAPied`), chacun avec SON QUARTIER dans le centre
    // (les commerces à moins de `rayonVilleAPied` de celui des œufs ; les quartiers choisis le plus loin possible les uns des autres), où
    // il marche autour des commerces et sur les trottoirs (PatrouilleClan.LancerAPied) ; ils apparaissent dans leur quartier, hors de vue.
    // PAS SAUVÉ (dit à Benjamin) : les voitures et les groupes en cours ; au chargement, ils reviennent (hors de vue) si c'est l'heure.
    public class PatrouillesClans : MonoBehaviour
    {
        static PatrouillesClans instance;
        public static PatrouillesClans Instance => instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() => instance = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Brancher() => PoseAutomatique.Abonner<PatrouillesClans>("Patrouilles des clans", scene =>
        {
            var r = ReglagesRanch.Charges;
            return r && r.SceneAvecDette(scene.name);
        });

        [Header("État (lecture en Play)")]
        [SerializeField] string etat = "attend";
        [SerializeField] int jourRepoussees = -1;
        [SerializeField] int repousseesAujourdhui;

        Temps temps;
        // une case par voiture (son équipe d'hommes) ; null : pas en ville
        PatrouilleClan[] voitures = new PatrouilleClan[0];
        // les groupes à pied (même principe)
        PatrouilleClan[] groupes = new PatrouilleClan[0];
        [SerializeField] int groupesRepoussesAujourdhui;
        float prochainGroupe, prochaineMesureGroupes;
        float prochain, prochaineMesure, prochainEssai;

        public IReadOnlyList<PatrouilleClan> Voitures => voitures;
        public IReadOnlyList<PatrouilleClan> Groupes => groupes;
        public PatrouilleClan EnCours { get { foreach (var v in voitures) if (v) return v; return null; } }
        public string Etat => etat;
        // Elles doivent être en ville maintenant (l'heure, les réglages).
        public bool Heure
        {
            get
            {
                var r = Reglages;
                return r && temps && r.patrouillesActives && temps.Heure >= r.heuresHillEnVille.x && temps.Heure < r.heuresHillEnVille.y;
            }
        }
        // Combien en ville en ce moment.
        public int EnVille { get { int n = 0; foreach (var v in voitures) if (v) n++; foreach (var g in groupes) if (g) n++; return n; } }

        static ReglagesRanch Reglages => ReglagesRanch.Charges;

        void Awake()
        {
            if (instance && instance != this) { Destroy(this); return; }
            instance = this;
            Temps.NuitSautee += Dormi;
        }

        void OnDestroy()
        {
            Temps.NuitSautee -= Dormi;
            if (instance == this) instance = null;
        }

        // (2026-12-03, Benjamin : « si le joueur dort, ça réinitialise le racket »)
        void Dormi()
        {
            if (PatrouilleClan.RacketLibreA < 0f) return;
            PatrouilleClan.OublierLimite();
            Noter("le joueur a dormi : les Hill peuvent de nouveau le racketter");
        }

        // Les équipes : les hommes des réglages, 4 par voiture, dans l'ordre (le premier de chaque équipe est son chef).
        static List<GameObject[]> Equipes()
        {
            var r = Reglages;
            var equipes = new List<GameObject[]>();
            if (!r || r.hommesPatrouille == null) return equipes;
            var tous = System.Array.FindAll(r.hommesPatrouille, h => h);
            int voulues = Mathf.Max(1, r.voituresHillEnVille);
            for (int k = 0; k < voulues; k++)
            {
                int debut = k * 4;
                if (debut >= tous.Length) break;
                int n = Mathf.Min(4, tous.Length - debut);
                if (n < 2 && k > 0) break;   // (pas de voiture avec un seul homme)
                var equipe = new GameObject[n];
                System.Array.Copy(tous, debut, equipe, 0, n);
                equipes.Add(equipe);
            }
            return equipes;
        }

        // Les groupes à pied : 2 hommes chacun, dans l'ordre de « hommesAPied ».
        static List<GameObject[]> GroupesAPied()
        {
            var r = Reglages;
            var liste = new List<GameObject[]>();
            if (!r || r.hommesAPied == null) return liste;
            var tous = System.Array.FindAll(r.hommesAPied, h => h);
            int parGroupe = Mathf.Max(1, r.hommesParGroupeAPied);
            for (int k = 0; k < r.nombreGroupesHillAPied && k * parGroupe < tous.Length; k++)
            {
                int n = Mathf.Min(parGroupe, tous.Length - k * parGroupe);
                var g = new GameObject[n];
                System.Array.Copy(tous, k * parGroupe, g, 0, n);
                liste.Add(g);
            }
            return liste;
        }

        // Les groupes à pied : retirés, finis, repoussés ; et un qui manque arrive (un à la fois).
        void SuivreGroupes()
        {
            var equipes = GroupesAPied();
            if (groupes.Length != equipes.Count) System.Array.Resize(ref groupes, equipes.Count);
            bool mesurer = Time.time >= prochaineMesureGroupes;
            if (mesurer) prochaineMesureGroupes = Time.time + 2f;
            for (int k = 0; k < groupes.Length; k++)
            {
                var g = groupes[k];
                if ((object)g == null) continue;
                if (!g) { groupes[k] = null; prochainGroupe = 0f; continue; }   // (retiré la nuit : il revient dès que c'est l'heure)
                if (g.EtapeEnCours == PatrouilleClan.Etape.Repoussee && !g.CompteeRepoussee)
                {
                    g.CompteeRepoussee = true;
                    groupesRepoussesAujourdhui |= 1 << k;
                    Noter($"groupe à pied {k + 1} repoussé : il ne revient pas aujourd'hui");
                }
                if (g.Termine)
                {
                    Noter($"groupe à pied {k + 1} fini ({g.EtapeEnCours}, {g.OeufsPris} œufs pris) : retiré");
                    g.Retirer();
                    groupes[k] = null;
                    prochainGroupe = Time.time + 30f;
                }
                else if (mesurer && g.EtapeEnCours != PatrouilleClan.Etape.Partie && g.EtapeEnCours != PatrouilleClan.Etape.Repoussee)
                    Noter($"(mesure) groupe à pied {k + 1} : " + Mesure(g));
            }
            if (!Heure || Time.time < prochainGroupe) return;
            prochainGroupe = Time.time + 5f;
            // tous ceux qui manquent, d'un coup (chacun dans son quartier)
            for (int k = 0; k < groupes.Length; k++)
            {
                if ((object)groupes[k] != null || (groupesRepoussesAujourdhui & (1 << k)) != 0) continue;
                string refus = LancerGroupe(k, equipes[k]);
                if (refus != null) { Noter($"pas de groupe à pied {k + 1} : {refus}"); prochainGroupe = Time.time + 15f; }
            }
        }

        // Les quartiers des groupes à pied : parmi les commerces du centre, le 1er près de celui des œufs, puis chaque suivant le plus loin
        // possible des quartiers déjà pris (ils ne se retrouvent pas tous au même endroit).
        static List<Transform> Quartiers(List<Transform> centre, Transform oeufs, int nombre)
        {
            var pris = new List<Transform>();
            if (centre.Count == 0) return pris;
            pris.Add(oeufs && centre.Contains(oeufs) ? oeufs : centre[0]);
            while (pris.Count < nombre)
            {
                Transform meilleur = null;
                float loin = -1f;
                foreach (var c in centre)
                {
                    if (pris.Contains(c)) continue;
                    float d = float.MaxValue;
                    foreach (var q in pris) d = Mathf.Min(d, Vector3.Distance(c.position, q.position));
                    if (d > loin) { loin = d; meilleur = c; }
                }
                // (moins de commerces que de groupes : on repart du début, ils partagent un quartier)
                pris.Add(meilleur ? meilleur : centre[pris.Count % centre.Count]);
            }
            return pris;
        }

        // Le groupe à pied n° k : dans son quartier, sur un trottoir que le joueur ne voit pas (sinon assez loin de lui).
        string LancerGroupe(int k, GameObject[] equipe)
        {
            var r = Reglages;
            if (equipe == null || equipe.Length == 0) return "ReglagesRanch > Hommes A Pied est vide";
            var oeufs = CommerceDesOeufs();
            var tous = CommercesDeLaVille(oeufs);
            var centre = oeufs ? tous.FindAll(c => Vector3.Distance(c.position, oeufs.position) <= r.rayonVilleAPied) : tous;
            if (centre.Count == 0) return "aucun commerce dans le centre";
            var quartiers = Quartiers(centre, oeufs, Mathf.Max(groupes.Length, k + 1));
            var leQuartier = quartiers[k];
            Vector3 coeur = PatrouilleClan.Trottoir(leQuartier.position);
            var joueur = Joueur.Actuel;
            // un trottoir du quartier, hors de vue (12 essais), sinon à plus de 35 m du joueur
            Vector3 depart = coeur;
            bool trouve = false;
            for (int essai = 0; essai < 12 && !trouve; essai++)
            {
                var d = essai == 0 ? Vector2.zero : Random.insideUnitCircle * r.rayonQuartierAPied;
                Vector3 p = PatrouilleClan.Trottoir(coeur + new Vector3(d.x, 0f, d.y));
                if (Vector3.Distance(p, coeur) > r.rayonQuartierAPied * 1.3f) continue;
                if (HommeDeMain.Vu(p, 120f) || (joueur && Vector3.Distance(p, joueur.transform.position) < 20f)) continue;
                depart = p; trouve = true;
            }
            if (!trouve && joueur && Vector3.Distance(coeur, joueur.transform.position) < 35f) return $"le joueur est dans son quartier ({ProfilPnj.NomDe(leQuartier)}) : plus tard";
            var patrouille = new GameObject($"Hill à pied {k + 1}").AddComponent<PatrouilleClan>();
            int numero = k + 1;
            patrouille.Evenement += quoi => Noter($"groupe à pied {numero} : {quoi}");
            // (2026-12-03, « écarte les membres des Hill, ils sont tous au même endroit » ; journal : 2 groupes et une voiture devant le
            // même commerce, qui était dans la ronde de plusieurs quartiers) : chaque commerce n'appartient qu'au quartier le plus proche
            var autour = centre.FindAll(c =>
            {
                if (Vector3.Distance(c.position, leQuartier.position) > r.rayonQuartierAPied) return false;
                foreach (var q in quartiers)
                    if (q != leQuartier && Vector3.Distance(c.position, q.position) < Vector3.Distance(c.position, leQuartier.position)) return false;
                return true;
            });
            if (!autour.Contains(leQuartier)) autour.Add(leQuartier);
            Transform premier = autour.Count > 1 ? autour.Find(c => c != leQuartier) : leQuartier;
            Vector3 vers = Vector3.ProjectOnPlane(premier.position - depart, Vector3.up);
            patrouille.LancerAPied(equipe, autour, oeufs, premier, depart, vers.sqrMagnitude > 0.01f ? Quaternion.LookRotation(vers) : Quaternion.identity, Clan.Hill,
                                   coeur, r.rayonQuartierAPied);
            groupes[k] = patrouille;
            Noter($"groupe à pied {k + 1} ({equipe.Length} hommes, chef {equipe[0].name}) : quartier {ProfilPnj.NomDe(leQuartier)} ({coeur.x:0},{coeur.z:0}), " +
                  $"{autour.Count} commerce(s) à moins de {r.rayonQuartierAPied:0} m ; apparaît en ({depart.x:0},{depart.z:0}){(trouve ? "" : " (visible : le joueur est loin)")}");
            return null;
        }

        void Update()
        {
            if (Time.time < prochain) return;
            prochain = Time.time + 1f;
            if (!temps) temps = FindAnyObjectByType<Temps>();
            if (!temps || !Reglages) return;
            var equipes = Equipes();
            if (voitures.Length != equipes.Count) System.Array.Resize(ref voitures, equipes.Count);
            if (jourRepoussees != temps.Jour) { jourRepoussees = temps.Jour; repousseesAujourdhui = 0; groupesRepoussesAujourdhui = 0; }

            for (int k = 0; k < voitures.Length; k++)
            {
                var v = voitures[k];
                if ((object)v == null) continue;
                if (!v) { voitures[k] = null; prochainEssai = Time.time + 3f; Noter($"voiture {k + 1} retirée"); continue; }   // (la nuit : elle revient dès que c'est l'heure)
                if (v.EtapeEnCours == PatrouilleClan.Etape.Repoussee && !v.CompteeRepoussee)
                {
                    v.CompteeRepoussee = true;
                    repousseesAujourdhui |= 1 << k;
                    Noter($"voiture {k + 1} repoussée : elle ne revient pas aujourd'hui");
                }
                if (v.Termine)
                {
                    Noter($"voiture {k + 1} finie ({v.EtapeEnCours}, {v.OeufsPris} œufs pris) : tout est retiré");
                    v.Retirer();
                    voitures[k] = null;
                    prochainEssai = Time.time + 30f;
                }
            }
            if (Time.time >= prochaineMesure)
            {
                prochaineMesure = Time.time + 2f;
                for (int k = 0; k < voitures.Length; k++)
                    if (voitures[k] && voitures[k].EtapeEnCours != PatrouilleClan.Etape.Partie && voitures[k].EtapeEnCours != PatrouilleClan.Etape.Repoussee)
                        Noter($"(mesure) voiture {k + 1} : " + Mesure(voitures[k]));
            }

            SuivreGroupes();
            if (!Heure) { etat = $"hors de leurs heures ({EnVille} en ville)"; return; }
            if (Time.time < prochainEssai) { etat = $"{EnVille} voiture(s) en ville"; return; }
            for (int k = 0; k < voitures.Length; k++)
            {
                if ((object)voitures[k] != null || (repousseesAujourdhui & (1 << k)) != 0) continue;
                prochainEssai = Time.time + 8f;   // (une à la fois ; pas de route trouvée : un nouvel essai plus tard)
                string refus = Lancer(k, equipes[k]);
                etat = refus == null ? $"la voiture {k + 1} arrive en ville" : $"pas de voiture {k + 1} : {refus}";
                Noter($"jour {temps.Jour}, {temps.HeureAffichee} : {etat}");
                if (refus != null) prochainEssai = Time.time + 30f;
                break;
            }
        }

        // Le commerce qui rachète les œufs (le plus proche du joueur s'il y en a plusieurs) : le PNJ qui les achète.
        static Transform CommerceDesOeufs()
        {
            Transform choisi = null;
            float meilleur = float.MaxValue;
            var joueur = Joueur.Actuel;
            // (un menu peut être un panneau caché sous le PNJ : on regarde si le PNJ, lui, est là)
            foreach (var m in FindObjectsByType<MenuBoutiqueTutoriel>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!m || !m.AcheteLesOeufs) continue;
                var pnj = DialoguePnj.RacineDe(m.transform);
                if (!pnj.gameObject.activeInHierarchy) continue;
                float d = joueur ? Vector3.Distance(pnj.position, joueur.transform.position) : 0f;
                if (d < meilleur) { meilleur = d; choisi = pnj; }
            }
            return choisi;
        }

        // Les commerces de la ville : les PNJ qui tiennent une boutique ou achètent des bêtes, à moins de 350 m de celui des œufs (pas
        // l'éleveur ou l'abattoir hors de la ville), un par endroit (12 m).
        // Les trois recherches dans toute la scène sont gardées 30 s (chaque lancement de voiture ou de groupe les refaisait) ; ce qui change
        // d'un appel à l'autre (actif ou non, boutique ou non, distance à celui des œufs) est relu à chaque fois sur les objets gardés.
        const float DureeListeCommerces = 30f;
        float commercesLusA = float.NegativeInfinity;
        VendeurMenu[] vendeursVus = new VendeurMenu[0];
        Acheteur[] acheteursVus = new Acheteur[0];
        MenuBoutiqueTutoriel[] menusVus = new MenuBoutiqueTutoriel[0];

        List<Transform> CommercesDeLaVille(Transform oeufs)
        {
            if (Time.time - commercesLusA >= DureeListeCommerces)
            {
                commercesLusA = Time.time;
                vendeursVus = FindObjectsByType<VendeurMenu>(FindObjectsSortMode.None);
                acheteursVus = FindObjectsByType<Acheteur>(FindObjectsSortMode.None);
                menusVus = FindObjectsByType<MenuBoutiqueTutoriel>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            }
            var liste = new List<Transform>();
            void Ajouter(Component c)
            {
                if (!c) return;
                var pnj = DialoguePnj.RacineDe(c.transform);
                if (!pnj.gameObject.activeInHierarchy) return;
                if (oeufs && Vector3.Distance(pnj.position, oeufs.position) > 350f) return;
                foreach (var deja in liste) if (Vector3.Distance(deja.position, pnj.position) < 12f) return;
                liste.Add(pnj);
            }
            if (oeufs) liste.Add(oeufs);
            foreach (var v in vendeursVus) if (v && v.ABoutique) Ajouter(v);
            foreach (var a in acheteursVus) Ajouter(a);
            foreach (var m in menusVus) Ajouter(m);
            return liste;
        }

        // La voiture n° k part, avec cette équipe. Null : elle vient ; sinon pourquoi non.
        string Lancer(int k, GameObject[] equipe)
        {
            if (k < voitures.Length && voitures[k]) return "elle est déjà là";
            var r = Reglages;
            if (!r.voiturePatrouille) return "ReglagesRanch > Voiture Patrouille est vide";
            if (equipe == null || equipe.Length == 0) return "ReglagesRanch > Hommes Patrouille est vide";
            var reseau = ReseauRoutier.Charge;
            if (!reseau) return "pas de réseau routier";
            var oeufs = CommerceDesOeufs();
            var commerces = CommercesDeLaVille(oeufs);
            if (commerces.Count == 0) return "aucun commerce en ville";
            // la 1re arrive vers celui des œufs, les autres vers un autre commerce (elles ne se suivent pas)
            var commerce = k == 0 && oeufs ? oeufs : commerces[Random.Range(0, commerces.Count)];
            var place = RouteVol.PlaceDeRue(reseau, commerce.position);
            if (place == null) return "pas de rue près du commerce";
            if (!RouteVol.NaissancePour(reseau, place, out var naissance, out var sens)) return "pas d'endroit hors de vue d'où venir par la route";
            var objet = Instantiate(r.voiturePatrouille, naissance, sens);
            objet.name = $"Voiture des Hill {k + 1}";
            // (le joueur ne monte pas dans leur voiture : 1er essai, il l'avait prise)
            if (!objet.GetComponent<VehiculeEnVitrine>()) objet.AddComponent<VehiculeEnVitrine>();
            var voiture = objet.GetComponent<VehiculeAMoteur>();
            if (!voiture) { Destroy(objet); return $"la voiture « {r.voiturePatrouille.name} » ne roule pas (pas de VehiculeAMoteur)"; }
            var patrouille = new GameObject($"Patrouille des Hill {k + 1}").AddComponent<PatrouilleClan>();
            int numero = k + 1;
            patrouille.Evenement += quoi => Noter($"voiture {numero} : {quoi}");
            patrouille.Lancer(voiture, equipe, commerces, oeufs, commerce, Clan.Hill);
            if (k >= voitures.Length) System.Array.Resize(ref voitures, k + 1);
            voitures[k] = patrouille;
            var noms = commerces.ConvertAll(c => ProfilPnj.NomDe(c));
            Noter($"voiture {k + 1} ({equipe.Length} hommes, chef {equipe[0].name}) part de ({naissance.x:0},{naissance.z:0}), à {Vector3.Distance(naissance, commerce.position):0} m de " +
                  $"{ProfilPnj.NomDe(commerce)} ; {commerces.Count} commerce(s) dans la tournée : {string.Join(", ", noms)}");
            return null;
        }

        // Essai ([F8]) : toutes celles qui manquent, tout de suite.
        public string EssaiLancer()
        {
            if (!temps) temps = FindAnyObjectByType<Temps>();
            var equipes = Equipes();
            if (voitures.Length != equipes.Count) System.Array.Resize(ref voitures, equipes.Count);
            string refus = null;
            int lancees = 0;
            for (int k = 0; k < equipes.Count; k++)
            {
                if (voitures[k]) continue;
                string r = Lancer(k, equipes[k]);
                if (r == null) lancees++; else refus = r;
            }
            var aPied = GroupesAPied();
            if (groupes.Length != aPied.Count) System.Array.Resize(ref groupes, aPied.Count);
            for (int k = 0; k < aPied.Count; k++)
            {
                if (groupes[k]) continue;
                string r = LancerGroupe(k, aPied[k]);
                if (r == null) lancees++; else refus = r;
            }
            etat = lancees > 0 ? $"{lancees} voiture(s) ou groupe(s) arrivent (essai)" : $"essai refusé : {refus ?? "elles sont déjà toutes là"}";
            Noter(etat);
            return lancees > 0 ? null : refus ?? "elles sont déjà toutes là";
        }

        // Essai ([F8]) : la voiture ou le groupe le plus proche du joueur le poursuit tout de suite (comme s'il avait refusé).
        public string EssaiPoursuite()
        {
            var j = Joueur.Actuel;
            if (!j) return "pas de joueur";
            PatrouilleClan proche = null;
            float meilleur = float.MaxValue;
            foreach (var liste in new[] { voitures, groupes })
                foreach (var p in liste)
                {
                    if (!p || p.EtapeEnCours == PatrouilleClan.Etape.Partie || p.EtapeEnCours == PatrouilleClan.Etape.Repoussee) continue;
                    var c = p.Chef;
                    if (!c) continue;
                    float d = Vector3.Distance(c.transform.position, j.transform.position);
                    if (d < meilleur) { meilleur = d; proche = p; }
                }
            if (!proche) return "aucun Hill en ville";
            proche.EssaiPoursuite();
            Noter($"ESSAI : {proche.name} (à {meilleur:0} m) poursuit le joueur");
            return null;
        }

        // ESSAI DE LA CHASSE EN VOITURE ([F8], 2026-12-03 : « fais une IA intelligente ») : le joueur au volant ; la voiture des Hill n° 1
        // est retirée et reposée sur la route, à 40 m derrière lui, tournée vers lui ; elle le prend en chasse tout de suite (le pilote de
        // poursuite), puis reprend sa tournée. Le journal dit tout, seconde par seconde.
        public string EssaiChasse()
        {
            var j = Joueur.Actuel;
            var mains = j ? j.GetComponent<Mains>() : null;
            if (!mains || !(mains.Vehicule is VehiculeAMoteur)) return "monte d'abord dans une voiture";
            var r = Reglages;
            if (!r || !r.voiturePatrouille) return "ReglagesRanch > Voiture Patrouille est vide";
            var equipes = Equipes();
            if (equipes.Count == 0) return "ReglagesRanch > Hommes Patrouille est vide";
            if (voitures.Length != equipes.Count) System.Array.Resize(ref voitures, equipes.Count);
            if (voitures[0]) { voitures[0].Retirer(); voitures[0] = null; }
            // 40 m derrière lui, sur la route la plus proche, tournée vers lui
            var v = mains.Vehicule.transform;
            Vector3 derriere = v.position - v.forward * 40f;
            var reseau = ReseauRoutier.Charge;
            if (reseau && reseau.PlusProche(derriere, out _, out _, out _, out Vector3 surRoute)) derriere = surRoute;
            derriere.y = TerrainJeu.SolOuRoute(derriere, v.position.y) + 0.1f;
            Vector3 vers = Vector3.ProjectOnPlane(v.position - derriere, Vector3.up);
            var objet = Instantiate(r.voiturePatrouille, derriere, vers.sqrMagnitude > 0.01f ? Quaternion.LookRotation(vers) : v.rotation);
            objet.name = "Voiture des Hill 1 (essai de chasse)";
            if (!objet.GetComponent<VehiculeEnVitrine>()) objet.AddComponent<VehiculeEnVitrine>();
            var voiture = objet.GetComponent<VehiculeAMoteur>();
            var oeufs = CommerceDesOeufs();
            var patrouille = new GameObject("Patrouille des Hill 1 (essai)").AddComponent<PatrouilleClan>();
            patrouille.Evenement += quoi => Noter($"voiture 1 : {quoi}");
            patrouille.LancerChasseDEssai(voiture, equipes[0], CommercesDeLaVille(oeufs), oeufs, Clan.Hill);
            voitures[0] = patrouille;
            Noter($"ESSAI DE CHASSE : voiture des Hill posée en ({derriere.x:0},{derriere.z:0}), à {Vector3.Distance(derriere, v.position):0} m du joueur");
            return null;
        }

        public void EssaiRetirer()
        {
            for (int k = 0; k < groupes.Length; k++)
            {
                if (!groupes[k]) continue;
                groupes[k].Retirer();
                groupes[k] = null;
            }
            prochainGroupe = Time.time + 30f;
            for (int k = 0; k < voitures.Length; k++)
            {
                if (!voitures[k]) continue;
                voitures[k].Retirer();
                voitures[k] = null;
            }
            Noter("voitures retirées (essai)");
            etat = "attend";
            prochainEssai = Time.time + 30f;
        }

        // ───── Le journal (éditeur) : Logs/Tests/patrouille_clan.txt ─────

        static string Mesure(PatrouilleClan p)
        {
            var j = Joueur.Actuel;
            var mains = j ? j.GetComponent<Mains>() : null;
            var lignes = new List<string>();
            foreach (var h in p.Hommes)
                if (h) lignes.Add($"{h.name.Replace(" (patrouille)", "")} {Position(h.transform)}{(h.Assis ? " assis" : "")}{(h.EnBagarre ? " en bagarre" : "")}{(h.AuSol ? " AU SOL" : "")}");
            float loin = j && p.Voiture ? Vector3.Distance(j.transform.position, p.Voiture.transform.position) : -1f;
            return $"{p.EtapeEnCours} ({(p.Commerce ? ProfilPnj.NomDe(p.Commerce) : "?")}) ; devant depuis {p.TempsDevant:0} s ; voiture {(p.Voiture ? $"{Position(p.Voiture.transform)} {p.Voiture.Vitesse:0.0} m/s" : "absente")}"
                   + $"{(p.Bloquee != null ? $" BLOQUÉE par {p.Bloquee}" : "")} ; " + string.Join(" ; ", lignes)
                   + $" ; joueur {(j ? Position(j.transform) : "absent")} à {loin:0} m, {ContratFox.OeufsDuJoueur(mains)} œufs{(mains && mains.Vehicule ? ", en voiture" : "")}";
        }

        static string Position(Transform t) => $"({t.position.x:0};{t.position.z:0})";

        // Un AUTRE groupe ou une autre voiture des Hill est-il déjà là (arrêté devant ce commerce, ou à moins de 25 m de lui) ?
        // (2026-12-03 : « ils sont tous au même endroit » : on ne s'arrête pas là où d'autres Hill traînent déjà)
        public static bool DejaQuelquUn(Transform commerce, PatrouilleClan sauf)
        {
            if (!instance || !commerce) return false;
            foreach (var liste in new[] { instance.voitures, instance.groupes })
                foreach (var p in liste)
                {
                    if (!p || p == sauf || p.EtapeEnCours == PatrouilleClan.Etape.Partie || p.EtapeEnCours == PatrouilleClan.Etape.Repoussee) continue;
                    if (p.Commerce == commerce && (p.EtapeEnCours == PatrouilleClan.Etape.Devant || p.EtapeEnCours == PatrouilleClan.Etape.Parle)) return true;
                    foreach (var h in p.Hommes)
                        if (h && !h.Assis && Vector3.Distance(h.transform.position, commerce.position) < 25f) return true;
                }
            return false;
        }

#if UNITY_EDITOR
        const string Journal = "Logs/Tests/patrouille_clan.txt";
        bool journalOuvert;
#endif

        void Noter(string quoi)
        {
            string ligne = $"[{Time.timeSinceLevelLoad:0.0} s] {quoi}";
            if (!quoi.Contains("(mesure)")) Debug.Log("Ranch : patrouilles des clans : " + ligne, this);
#if UNITY_EDITOR
            try
            {
                if (!journalOuvert)
                {
                    journalOuvert = true;
                    Directory.CreateDirectory(Path.GetDirectoryName(Journal));
                    File.WriteAllText(Journal, $"Patrouilles des clans — {System.DateTime.Now:yyyy-MM-dd HH:mm:ss}\n");
                }
                File.AppendAllText(Journal, ligne + "\n");
            }
            catch (System.Exception) { }
#endif
        }
    }
}
