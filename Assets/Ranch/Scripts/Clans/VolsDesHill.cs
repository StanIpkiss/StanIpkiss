using System.IO;
using UnityEngine;

namespace Ranch
{
    // QUAND les Hill viennent voler des bêtes sur la carte principale (2026-11-25, Benjamin : « tu peux le brancher à la carte principale ? » ;
    // Docs/VolDeBetes.md). EN JOURNÉE (Benjamin : « sinon le joueur dort à chaque fois avant 20 h ») : chaque jour, à une heure au hasard de 6 h à 23 h (`heuresVolBetes`), un tirage : leur chance dépend de la Renommée (fort, faible, aucun),
    // jamais deux vols à moins de `joursEntreVols`, jamais sous `betesMinVol` bêtes. Le pâturage visé : celui qui a le plus de bêtes et où leur
    // pick-up peut venir (RouteVol). Le joueur dort avant l'heure : ils ne viennent pas ce jour-là.
    // Posé tout seul dans les scènes de la dette (la carte principale). Le vol lui-même : VolDeBetes.
    public class VolsDesHill : MonoBehaviour
    {
        static VolsDesHill instance;
        public static VolsDesHill Instance => instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() => instance = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Brancher() => PoseAutomatique.Abonner<VolsDesHill>("Vols des Hill", scene =>
        {
            var r = ReglagesRanch.Charges;
            return r && r.scenesAvecDette != null && System.Array.IndexOf(r.scenesAvecDette, scene.name) >= 0;
        });

        [Header("État (lecture en Play)")]
        [SerializeField] int dernierVol = -100;
        [SerializeField] int dernierTirage;
        [SerializeField] float heureDuTirage = -1f;
        [SerializeField] int jourDuTirage = -1;
        [SerializeField] string etat = "attend son heure";

        Temps temps;
        VolDeBetes enCours;
        float prochain, prochaineMesure;

        public VolDeBetes EnCours => enCours;
        public string Etat => enCours ? $"{enCours.EtapeEnCours} : {enCours.Detail}" : etat;

        static ReglagesRanch Reglages => ReglagesRanch.Charges;

        void Awake()
        {
            if (instance && instance != this) { Destroy(this); return; }
            instance = this;
        }

        void OnDestroy() { if (instance == this) instance = null; }

        void Update()
        {
            if (Time.time < prochain) return;
            prochain = Time.time + 1f;
            if (!temps) temps = FindAnyObjectByType<Temps>();
            if (!temps || !Reglages) return;
            if (enCours)
            {
                // (2026-11-25, Benjamin : « quand le joueur n'est pas dans son pâturage ou aux alentours, les employés le préviennent »)
                if (!prevenu && enCours.EtapeEnCours == VolDeBetes.Etape.Charge && !JoueurAuxAlentours)
                {
                    prevenu = true;
                    Prevenir();
                }
                // une SAISIE partie avec la bête : sa valeur est retirée de la dette, dès le départ (payés ou repoussés : rien)
                if (saisieEnCours && !saisieComptee && enCours.EtapeEnCours == VolDeBetes.Etape.Parti && enCours.Visee && enCours.DansLaRemorque(enCours.Visee))
                {
                    saisieComptee = true;
                    Dette.RetirerSaisie(valeurSaisie, nomSaisie);
                    Noter($"saisie : {nomSaisie} est partie, sa valeur ({valeurSaisie} $) est retirée de la dette");
                }
                if (enCours.Termine)
                {
                    saisieEnCours = false;
                    Noter("tout est retiré");
                    enCours.Retirer();
                    enCours = null;
                    etat = "attend son heure";
                }
                else if (Time.time >= prochaineMesure)
                {
                    prochaineMesure = Time.time + 2f;
                    if (enCours.EtapeEnCours != VolDeBetes.Etape.Parti && enCours.EtapeEnCours != VolDeBetes.Etape.Repousse) Noter("(mesure) " + Mesure());
                }
                return;
            }
            if (reprendreA >= 0f && Time.time >= reprendreA)
            {
                reprendreA = -1f;
                string refus = Lancer();
                etat = refus == null ? "le vol reprend (partie rechargée)" : $"le vol ne reprend pas : {refus}";
                Noter(etat);
                return;
            }
            // une SAISIE demandée par la banque (deux échéances manquées de suite) : ils viennent dès que l'heure le permet (en journée),
            // une tentative par jour si la route manque
            if (saisiesDemandees > 0 && !temps.HeureFigee && temps.Heure >= Reglages.heuresVolBetes.x && temps.Heure < Reglages.heuresVolBetes.y
                && jourEssaiSaisie != temps.Jour)
            {
                jourEssaiSaisie = temps.Jour;
                string refus = LancerSaisie();
                etat = refus == null ? "ils viennent saisir une bête" : $"la saisie n'a pas pu se faire : {refus}";
                Noter($"jour {temps.Jour} : {etat}");
                return;
            }
            // (2026-12-01) le MOTEUR DES CLANS tire désormais chaque jour pour les trois clans (respect + taille) : il lance lui-même les
            // vols (LancerVolDuMoteur) ; les saisies ci-dessus restent ici
            if (MoteurClans.Actif) { etat = "le moteur des clans décide"; return; }
            if (temps.HeureFigee || dernierTirage == temps.Jour) return;
            if (jourDuTirage != temps.Jour)
            {
                // une heure au hasard dans ce qui reste de la journée (il a dormi avant celle d'hier : oubliée)
                jourDuTirage = temps.Jour;
                heureDuTirage = Random.Range(Mathf.Clamp(temps.Heure, Reglages.heuresVolBetes.x, Reglages.heuresVolBetes.y), Reglages.heuresVolBetes.y);
            }
            if (temps.Heure < heureDuTirage) return;
            dernierTirage = temps.Jour;
            Tirer();
        }

        // Le tirage du jour.
        void Tirer()
        {
            float chance = Chance(out string pourquoi);
            float de = Random.value;
            if (chance <= 0f) { etat = $"pas aujourd'hui : {pourquoi}"; Noter($"jour {temps.Jour} : {etat}"); return; }
            if (de >= chance) { etat = $"pas aujourd'hui : le tirage ({pourquoi}, chance {chance:P0})"; Noter($"jour {temps.Jour} : {etat}"); return; }
            string refus = Lancer();
            etat = refus == null ? "ils viennent" : $"ils n'ont pas pu venir : {refus}";
            Noter($"jour {temps.Jour} : {etat}");
        }

        static int Troupeau()
        {
            int n = 0;
            foreach (var b in Bovin.Toutes) if (b && b.Paturage && !b.Sauvage) n++;
            return n;
        }

        // La chance qu'ils viennent aujourd'hui (0 : jamais), et pourquoi.
        public float Chance(out string pourquoi)
        {
            var r = Reglages;
            int troupeau = Troupeau();
            if (r.BetesVolees(troupeau) <= 0) { pourquoi = $"{troupeau} bête(s), il en faut {r.betesMinVol}"; return 0f; }
            if (temps && temps.Jour - dernierVol < r.joursEntreVols) { pourquoi = $"dernier vol au jour {dernierVol}"; return 0f; }
            float renommee = Renommee.ValeurDe(Joueur.Actuel);
            if (renommee >= r.renommeeSansVol) { pourquoi = $"renommée {renommee:0}"; return 0f; }
            bool fort = renommee < r.renommeeRisqueFort;
            pourquoi = $"renommée {renommee:0}, risque {(fort ? "fort" : "faible")}";
            return fort ? r.chanceVolFort : r.chanceVolFaible;
        }

        // ───── Les SAISIES de la banque (2026-11-29 ; Dette : dès la 2e échéance manquée de suite, une par semaine manquée) : comme un vol
        // (Benjamin : option 3, « comme un vol » : payer, se battre, laisser faire), mais pour LA BÊTE LA PLUS CHÈRE du joueur ; partie avec
        // eux : sa valeur est retirée de la dette. ─────
        [SerializeField] int saisiesDemandees;
        int jourEssaiSaisie = -1;
        bool saisieEnCours, saisieComptee;
        int valeurSaisie;
        string nomSaisie;

        public static void DemanderSaisie()
        {
            if (!instance) { Debug.LogWarning("Ranch : saisie demandée, mais pas de « Vols des Hill » dans la scène."); return; }
            instance.saisiesDemandees++;
            instance.Noter($"la banque demande une saisie ({instance.saisiesDemandees} en attente)");
        }

        public static int SaisiesDemandees => instance ? instance.saisiesDemandees : 0;

        // La valeur d'une bête (son prix d'achat : adulte, sinon veau).
        public static int Valeur(Bovin b) => !b ? 0 : b.PrixAchatAdulte > 0 ? b.PrixAchatAdulte : b.PrixAchatVeau;

        // La bête la plus chère du joueur, dans un pâturage (pas sauvage, pas avec lui).
        static Bovin LaPlusChere()
        {
            Bovin choisie = null;
            foreach (var b in Bovin.Toutes)
            {
                if (!b || !b.Paturage || b.Sauvage || b.AvecLeJoueur || !b.Paturage.Contient(b.transform.position)) continue;
                if (!choisie || Valeur(b) > Valeur(choisie)) choisie = b;
            }
            return choisie;
        }

        string LancerSaisie()
        {
            if (enCours) return "un vol est déjà en cours";
            var r = Reglages;
            if (!r.prefabVolDesHill) return "ReglagesRanch > Prefab Vol Des Hill est vide";
            var bete = LaPlusChere();
            if (!bete) { saisiesDemandees = 0; return "aucune bête à saisir (la saisie est oubliée)"; }
            var route = RouteVol.Trouver(bete.Paturage, out string refus);
            if (route == null) return $"« {bete.Paturage.name} » : {refus}";
            var objet = Instantiate(r.prefabVolDesHill, route.naissance, route.sens);
            objet.name = "Saisie des Hill";
            var vol = objet.GetComponent<VolDeBetes>();
            vol.Preparer(bete.Paturage, route);
            vol.Visee = bete;
            vol.Evenement += Noter;
            if (!vol.Lancer()) { vol.Retirer(); return "la saisie n'a pas démarré"; }
            enCours = vol;
            prevenu = false;
            saisiesDemandees--;
            saisieEnCours = true;
            saisieComptee = false;
            valeurSaisie = Valeur(bete);
            nomSaisie = bete.Nom;
            dernierVol = temps ? temps.Jour : 0;
            Noter($"SAISIE : ils viennent prendre {bete.Nom} (valeur {Valeur(bete)} $) à « {bete.Paturage.name} »");
            return null;
        }

        // Essai ([F8]) : une saisie tout de suite.
        public string EssaiSaisie()
        {
            if (!temps) temps = FindAnyObjectByType<Temps>();
            saisiesDemandees++;
            string refus = LancerSaisie();
            if (refus != null) saisiesDemandees = Mathf.Max(0, saisiesDemandees - 1);
            etat = refus == null ? "saisie (essai)" : $"saisie refusée : {refus}";
            Noter(etat);
            return refus;
        }

        // (2026-12-01) Le moteur des clans : un vol peut-il partir aujourd'hui (pas de vol en cours, assez de bêtes, assez de jours depuis le
        // dernier) ? Puis le lancer. Null : ils viennent ; sinon pourquoi non.
        public bool PeutVoler(out string pourquoi)
        {
            var r = Reglages;
            if (enCours) { pourquoi = "un vol est déjà en cours"; return false; }
            if (!r) { pourquoi = "pas de réglages"; return false; }
            int troupeau = Troupeau();
            if (r.BetesVolees(troupeau) <= 0) { pourquoi = $"{troupeau} bête(s), il en faut {r.betesMinVol}"; return false; }
            if (temps && temps.Jour - dernierVol < r.joursEntreVols) { pourquoi = $"dernier vol au jour {dernierVol}"; return false; }
            pourquoi = null;
            return true;
        }

        public string LancerVolDuMoteur()
        {
            if (!temps) temps = FindAnyObjectByType<Temps>();
            string refus = Lancer();
            etat = refus == null ? "ils viennent (moteur des clans)" : $"ils n'ont pas pu venir : {refus}";
            Noter($"jour {(temps ? temps.Jour : 0)} : {etat}");
            return refus;
        }

        // Le vol commence. Null : ils viennent ; sinon pourquoi non.
        string Lancer()
        {
            if (enCours) return "un vol est déjà en cours";
            var r = Reglages;
            if (!r.prefabVolDesHill) return "ReglagesRanch > Prefab Vol Des Hill est vide";
            if (r.BetesVolees(Troupeau()) <= 0) return $"moins de {r.betesMinVol} bêtes";
            // le pâturage le plus rempli d'abord
            var paturages = new System.Collections.Generic.List<(Paturage p, int n)>();
            foreach (var p in Paturage.Tous)
            {
                int n = 0;
                foreach (var b in Bovin.Toutes) if (b && b.Paturage == p && !b.Sauvage && !b.AvecLeJoueur && p.Contient(b.transform.position)) n++;
                if (n > 0) paturages.Add((p, n));
            }
            paturages.Sort((a, b) => b.n.CompareTo(a.n));
            string refus = "aucune bête dans un pâturage";
            int essais = 0;
            foreach (var (p, n) in paturages)
            {
                if (++essais > 2) break;   // (une recherche coûte : les deux plus remplis seulement)
                var route = RouteVol.Trouver(p, out refus);
                if (route == null) { Noter($"« {p.name} » ({n} bêtes) : {refus}"); continue; }
                var objet = Instantiate(r.prefabVolDesHill, route.naissance, route.sens);
                objet.name = "Vol des Hill";
                var vol = objet.GetComponent<VolDeBetes>();
                vol.Preparer(p, route);
                vol.Evenement += Noter;
                if (!vol.Lancer()) { vol.Retirer(); return "le vol n'a pas démarré"; }
                enCours = vol;
                prevenu = false;
                dernierVol = temps ? temps.Jour : 0;
                Noter($"ils viennent à « {p.name} » ({n} bêtes) : partent de ({route.naissance.x:0},{route.naissance.z:0}), s'arrêtent en ({route.arret.x:0},{route.arret.z:0}), "
                      + $"hors route {route.versArret.Count * 2} m à l'aller, {route.versRoute.Count * 2} m au retour ; recherche {route.duree} ms");
                // (mesure du 2026-11-29 : le pick-up restait coincé dans un portail) ce que le pick-up toucherait sur son chemin hors route
                Noter($"(mesure) chemin hors route, aller ({route.versArret[0].x:0},{route.versArret[0].z:0}) → ({route.arret.x:0},{route.arret.z:0}) ; il toucherait :\n    {RouteVol.ObstaclesLe(route.versArret)}");
                Noter($"(mesure) retour ; il toucherait :\n    {RouteVol.ObstaclesLe(route.versRoute)}");
                return null;
            }
            return refus;
        }

        // ───── Un EMPLOYÉ prévient le joueur (2026-11-25, Benjamin : « un des employés les plus fidèles envoie un message que les Hill sont
        // venus voler ; les autres, pas forcément fidèles, peuvent en envoyer un, mais ce sera toujours un employé loyal qui sera prioritaire ») :
        // ceux qui travaillent à cette heure, près du pâturage, du plus loyal au moins loyal ; le premier qui se décide envoie, un seul message.
        // Loyal (loyautePrevientToujours) : toujours ; sinon sa loyauté est sa chance. Personne : le joueur ne sait rien. ─────
        bool prevenu;

        bool JoueurAuxAlentours
        {
            get
            {
                var j = Joueur.Actuel;
                return j && enCours.Cible.Contient(j.transform.position, -Reglages.distanceJoueurAuxAlentours);
            }
        }
        // Essai : celui-ci compte comme présent.
        [System.NonSerialized] public Employe essaiSurPlace;

        void Prevenir()
        {
            var r = Reglages;
            var presents = new System.Collections.Generic.List<Employe>();
            foreach (var e in Employe.Tous)
            {
                if (!e || !e.Recrute) continue;
                bool la = e.EnService && Vector3.ProjectOnPlane(e.transform.position - enCours.Cible.transform.position, Vector3.up).magnitude <= r.distanceEmployePrevient;
                if (la || e == essaiSurPlace) presents.Add(e);
            }
            presents.Sort((a, b) => b.Loyaute.CompareTo(a.Loyaute));
            foreach (var e in presents)
            {
                bool loyal = e.Loyaute >= r.loyautePrevientToujours;
                if (!loyal && Random.value >= e.Loyaute / 100f) { Noter($"{e.Nom} (loyauté {e.Loyaute:0}) ne dit rien"); continue; }
                TelephoneJoueur.Recevoir(MessagesVolHill.Cle(e.Nom, temps ? temps.Jour : 0, loyal, enCours.Quota));
                Noter($"{e.Nom} (loyauté {e.Loyaute:0}) prévient le joueur");
                return;
            }
            Noter(presents.Count == 0 ? "aucun employé sur place : personne ne prévient" : "aucun employé ne prévient");
        }

        // Essai : l'employé envoie son message maintenant, où que soit le joueur.
        public void EssaiMessage()
        {
            var qui = essaiSurPlace;
            if (!qui) foreach (var e in Employe.Tous) if (e && e.Recrute) { qui = e; break; }
            if (!qui || !qui.Recrute) { Debug.LogWarning("Ranch : vols des Hill : aucun employé embauché pour envoyer le message."); return; }
            TelephoneJoueur.EssaiRecevoir(MessagesVolHill.Cle(qui.Nom, temps ? temps.Jour : 0, qui.Loyaute >= Reglages.loyautePrevientToujours, enCours ? enCours.Quota : 1));
            Noter($"{qui.Nom} envoie le message (bouton d'essai)");
        }

        // Essai : tout de suite, sans tirage ni Renommée.
        public string EssaiLancer()
        {
            if (!temps) temps = FindAnyObjectByType<Temps>();
            string refus = Lancer();
            etat = refus == null ? "ils viennent (essai)" : $"essai refusé : {refus}";
            Noter(etat);
            return refus;
        }

        // ───── Le journal (éditeur) : Logs/Tests/vol_carte.txt ─────

        string Mesure()
        {
            var j = Joueur.Actuel;
            var v = enCours;
            string Homme(string nom, HommeDeMain h) => $"{nom} {Position(h.transform)}{(h.Assis ? " assis" : "")}{(h.EnBagarre ? " en bagarre" : "")}{(h.AuSol ? " AU SOL" : "")}";
            return $"{v.EtapeEnCours} ; pick-up {Position(v.PickUp.transform)} {v.PickUp.Vitesse:0.0} m/s ; chargées {v.Chargees}/{v.Quota} ; "
                   + $"{Homme("chargeur", v.Chargeur)} ; {Homme("guetteur", v.Guetteur)} ; joueur {(j ? Position(j.transform) : "absent")}";
        }

        static string Position(Transform t) => $"({t.position.x:0},{t.position.y:0.0},{t.position.z:0})";

#if UNITY_EDITOR
        const string Journal = "Logs/Tests/vol_carte.txt";
        bool journalOuvert;
#endif

        void Noter(string quoi)
        {
            string ligne = $"[{Time.timeSinceLevelLoad:0.0} s] {quoi}";
            if (!quoi.StartsWith("(mesure)")) Debug.Log("Ranch : vols des Hill : " + ligne, this);
#if UNITY_EDITOR
            try
            {
                if (!journalOuvert)
                {
                    journalOuvert = true;
                    Directory.CreateDirectory(Path.GetDirectoryName(Journal));
                    File.WriteAllText(Journal, $"Vols des Hill sur la carte — {System.DateTime.Now:yyyy-MM-dd HH:mm:ss}\n");
                }
                File.AppendAllText(Journal, ligne + "\n");
            }
            catch (System.Exception) { }
#endif
        }

        // ───── La sauvegarde (un vol en cours n'est pas sauvé : ses bêtes le sont, il ne reprend pas) ─────

        // jour du dernier vol, jour du dernier tirage, un vol en cours (1 : il reprend au chargement, par la route ; 2 : une saisie en cours,
        // redemandée), les saisies en attente
        public static int[] Instantane()
        {
            if (!instance) return null;
            var v = instance.enCours;
            bool enRoute = v && v.EtapeEnCours != VolDeBetes.Etape.Parti && v.EtapeEnCours != VolDeBetes.Etape.Repousse && v.EtapeEnCours != VolDeBetes.Etape.Attend;
            return new[] { instance.dernierVol, instance.dernierTirage, enRoute ? (v.EstUneSaisie ? 2 : 1) : 0, instance.saisiesDemandees };
        }

        // Une bête du joueur au moment de sauvegarder : 0 rien de spécial ; 1 volée (partis avec elle : pas sauvée) ; 2 dans leur remorque,
        // pas encore emmenée (sauvée dans son pâturage).
        public static int SortDe(Bovin bete)
        {
            var v = instance ? instance.enCours : null;
            if (!v || !bete || !v.DansLaRemorque(bete)) return 0;
            return v.EtapeEnCours == VolDeBetes.Etape.Parti ? 1 : 2;
        }

        // Un vol en cours à la sauvegarde : il reprend, depuis la route, peu après le chargement.
        float reprendreA = -1f;

        public static void Restaurer(int[] valeurs)
        {
            if (!instance || valeurs == null || valeurs.Length < 2) return;
            instance.dernierVol = valeurs[0];
            instance.dernierTirage = valeurs[1];
            if (valeurs.Length > 2 && valeurs[2] == 1) instance.reprendreA = Time.time + 4f;
            instance.saisiesDemandees = valeurs.Length > 3 ? valeurs[3] : 0;
            if (valeurs.Length > 2 && valeurs[2] == 2) instance.saisiesDemandees++;   // la saisie en cours revient (elle repart de la route)
        }
    }
}
