using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Ranch
{
    // LE MOTEUR DES CLANS (2026-12-01, Docs/ClansMecaniques.md « LE MOTEUR DES CLANS » ; Benjamin : « les clans ne font rien d'eux-mêmes » →
    // « on construit le moteur des clans », étape 1). CHAQUE JOUR, POUR CHAQUE CLAN (Hill, Reed, Fox), à une heure au hasard de la journée
    // (`heuresVolBetes`, comme les vols des Hill), un tirage : t'attaque-t-il aujourd'hui ?
    //  - CE QUI DÉCIDE (validé : « respect + taille ») : ce qu'il pense de toi (son palier : ennemi, mal vu, inconnu, apprécié ; ton ALLIÉ
    //    ne t'attaque jamais) × ta TAILLE (troupeau, terrains, commerces : petit, ×`chanceQuandPetit` ; gros, ×1) × ta RENOMMÉE qui le fait
    //    hésiter (−`dissuasionRenommee` à 100) ; les Hill tes alliés te PROTÈGENT (les autres × `protectionHill`) ; jamais deux attaques du
    //    même clan à moins de `joursEntreAttaquesClan` jours.
    //  - COMMENT IL ATTAQUE (les attaques qui existent ; validé) : les Hill VOLENT tes bêtes (VolsDesHill, dont ce moteur reprend le tirage
    //    quotidien ; les saisies de la banque restent là-bas) ou RACKETTENT ta boutique de leur quartier (RacketClan) ; les Reed rackettent
    //    (l'attaque de tes employés sur la route : étape 3) ; les Fox font monter ce que paient tes commerces (étape 2, `LancerHausseFox`).
    // Posé tout seul dans les scènes de la dette (la carte principale), comme VolsDesHill. Journal : Logs/Tests/moteur_clans.txt.
    // Sauvé : Sauvegarde.Partie.moteurClans (le jour de la dernière attaque et du dernier tirage, par clan ; le dernier jour de la hausse des Fox).
    // (audit 2026-12-02) La hausse des Fox passe aux commerces par MenacesCommerce (IHausseFournisseurs) : le commerce ne connaît pas les clans.
    public class MoteurClans : MonoBehaviour, IHausseFournisseurs
    {
        static MoteurClans instance;
        public static MoteurClans Instance => instance;
        // Il tire pour les clans (VolsDesHill ne tire plus seul).
        public static bool Actif => instance && instance.isActiveAndEnabled;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() => instance = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Brancher() => PoseAutomatique.Abonner<MoteurClans>("Moteur des clans", scene =>
        {
            var r = ReglagesRanch.Charges;
            return r && r.scenesAvecDette != null && System.Array.IndexOf(r.scenesAvecDette, scene.name) >= 0;
        });

        // l'état d'un clan pour la journée (et ce que montre la fenêtre de debug)
        public class EtatClan
        {
            public Clan clan;
            public int derniereAttaque = -100, dernierTirage = -1, jourDuTirage = -1;
            public float heureDuTirage = -1f, chance;
            public string pourquoi = "", dernierResultat = "pas encore de tirage";
        }

        readonly EtatClan[] etats = { new EtatClan { clan = Clan.Hill }, new EtatClan { clan = Clan.Reed }, new EtatClan { clan = Clan.Fox } };
        public IReadOnlyList<EtatClan> Etats => etats;

        Temps temps;
        float prochain;
        StreamWriter journal;
        static ReglagesRanch R => ReglagesRanch.Charges;

        void Awake()
        {
            if (instance && instance != this) { Destroy(this); return; }
            instance = this;
            MenacesCommerce.DonnerHausse(this);
        }

        void OnDestroy()
        {
            MenacesCommerce.RetirerHausse(this);
            if (instance == this) instance = null;
            journal?.Dispose();
            journal = null;
        }

        void Update()
        {
            if (Time.time < prochain) return;
            prochain = Time.time + 1f;
            if (!temps) temps = FindAnyObjectByType<Temps>();
            if (!temps || !R) return;
            // (audit 2026-12-02 : la chance n'est plus recalculée chaque seconde pour les trois clans, seulement au tirage et quand la
            // fenêtre de debug la montre : ActualiserChances)
            foreach (var e in etats)
            {
                if (temps.HeureFigee || e.dernierTirage == temps.Jour) continue;
                if (e.jourDuTirage != temps.Jour)
                {
                    // une heure au hasard dans ce qui reste de la journée (il a dormi avant celle d'hier : oubliée)
                    e.jourDuTirage = temps.Jour;
                    e.heureDuTirage = Random.Range(Mathf.Clamp(temps.Heure, R.heuresVolBetes.x, R.heuresVolBetes.y), R.heuresVolBetes.y);
                }
                if (temps.Heure < e.heureDuTirage) continue;
                e.dernierTirage = temps.Jour;
                Tirer(e, false);
            }
        }

        // ───── la chance qu'un clan t'attaque aujourd'hui ─────

        public float Chance(Clan clan, out string pourquoi)
        {
            var joueur = Joueur.Actuel;
            float respect = joueur ? StatutSocial.ValeurDe(joueur, clan) : 0f;
            var palier = Clans.PalierDe(respect);
            float baseChance = palier switch
            {
                Palier.Ennemi => R.attaqueEnnemi,
                Palier.MalVu => R.attaqueMalVu,
                Palier.Inconnu => R.attaqueInconnu,
                Palier.Apprecie => R.attaqueApprecie,
                _ => 0f,
            };
            if (palier == Palier.Allie) { pourquoi = $"ton allié ({respect:0}) : il ne t'attaque pas"; return 0f; }
            float taille = Taille(out string detailTaille);
            float renommee = joueur ? Renommee.ValeurDe(joueur) : 0f;
            float chance = baseChance * Mathf.Lerp(R.chanceQuandPetit, 1f, taille) * (1f - R.dissuasionRenommee * renommee / 100f);
            bool protege = clan != Clan.Hill && joueur && Clans.PalierDe(StatutSocial.ValeurDe(joueur, Clan.Hill)) == Palier.Allie;
            if (protege) chance *= R.protectionHill;
            pourquoi = $"{NomPalier(palier)} ({respect:0}) {baseChance:P0} × taille {taille:0.00} ({detailTaille}) × renommée {renommee:0}{(protege ? " × protégé par les Hill" : "")}";
            return Mathf.Clamp01(chance);
        }

        // Ta taille (0 à 1) : ton troupeau, tes terrains, tes commerces.
        public static float Taille(out string detail)
        {
            var r = R;
            int troupeau = 0;
            foreach (var b in Bovin.Toutes) if (b && b.Paturage && !b.Sauvage) troupeau++;
            int terrains = ZoneRanch.DuJoueurToutes().Count;
            int commerces = 0;
            foreach (var c in CommerceAVendre.Tous) if (c && c.Achete) commerces++;
            detail = $"{troupeau} bête(s), {terrains} terrain(s), {commerces} commerce(s)";
            if (!r) return 0f;
            return Mathf.Clamp01(Mathf.Min(1f, troupeau / (float)r.tailleTroupeauRef) * 0.5f + Mathf.Min(1f, terrains / (float)r.tailleTerrainsRef) * 0.25f
                                 + Mathf.Min(1f, commerces / (float)r.tailleCommercesRef) * 0.25f);
        }

        static string NomPalier(Palier p) => p switch
        {
            Palier.Ennemi => "ennemi", Palier.MalVu => "mal vu", Palier.Inconnu => "inconnu", Palier.Apprecie => "apprécié", _ => "allié",
        };

        // ───── le tirage, l'attaque ─────

        // Le tirage du jour (force : l'essai, sans tirage ni écart de jours).
        public void Tirer(EtatClan e, bool force)
        {
            int jour = temps ? temps.Jour : 0;
            e.chance = Chance(e.clan, out e.pourquoi);
            if (!force)
            {
                if (jour - e.derniereAttaque < R.joursEntreAttaquesClan) { Resultat(e, $"pas aujourd'hui : dernière attaque au jour {e.derniereAttaque}"); return; }
                if (e.chance <= 0f) { Resultat(e, $"pas aujourd'hui : {e.pourquoi}"); return; }
                float de = Random.value;
                if (de >= e.chance) { Resultat(e, $"pas aujourd'hui : le tirage ({e.chance:P0} : {e.pourquoi})"); return; }
            }
            string fait = Attaquer(e.clan);
            if (fait.StartsWith("ATTAQUE")) e.derniereAttaque = jour;
            Resultat(e, $"{(force ? "(essai) " : "")}{fait}  [{e.chance:P0} : {e.pourquoi}]");
        }

        // La fenêtre de debug montre la chance du jour : recalculée une fois par seconde au plus, seulement quand elle est ouverte.
        float prochaineChance;
        public void ActualiserChances()
        {
            if (!R || Time.unscaledTime < prochaineChance) return;
            prochaineChance = Time.unscaledTime + 1f;
            foreach (var e in etats) e.chance = Chance(e.clan, out e.pourquoi);
        }

        // Il attaque à sa façon, parmi ce qui est possible aujourd'hui ; rend ce qui s'est passé.
        string Attaquer(Clan clan)
        {
            var possibles = new List<(string nom, System.Func<string> lancer)>();
            string pourquoiPas = "";
            if (clan == Clan.Hill)
            {
                var vols = VolsDesHill.Instance;
                string pv = "pas de vols des Hill dans la scène";
                if (vols && vols.PeutVoler(out pv)) possibles.Add(("vol de bêtes", () => vols.LancerVolDuMoteur()));
                else pourquoiPas += $"vol : {pv} ; ";
            }
            if (clan == Clan.Hill || clan == Clan.Reed)
            {
                bool racketPossible = false;
                foreach (var r in RacketClan.Tous)
                {
                    if (!r || r.Clan != clan || !r.Commerce || !r.Commerce.Achete) continue;
                    if (!r.AuCalme) continue;
                    var racket = r;
                    possibles.Add(($"racket de « {r.Commerce.nomCommerce} »", () => { racket.Lancer(); return null; }));
                    racketPossible = true;
                    break;
                }
                if (!racketPossible) pourquoiPas += "racket : aucune de tes boutiques dans son quartier ; ";
            }
            if (clan == Clan.Fox)
            {
                // un commerce sans personne au comptoir ne vend rien, donc n'achète rien à ses fournisseurs : rien à viser
                bool unQuiTourne = false, unAchete = false;
                foreach (var c in CommerceAVendre.Tous)
                {
                    if (!c || !c.Achete) continue;
                    unAchete = true;
                    if (c.RecetteParSemaine > 0) { unQuiTourne = true; break; }
                }
                if (unQuiTourne) possibles.Add(("hausse des fournisseurs", LancerHausseFox));
                else pourquoiPas += unAchete ? "hausse : aucun de tes commerces n'a d'employé à son poste (il ne vend rien) ; " : "hausse : tu n'as aucun commerce ; ";
            }
            if (possibles.Count == 0) return $"il voulait t'attaquer, mais n'a rien à viser ({pourquoiPas.TrimEnd(' ', ';')})";
            var choix = possibles[Random.Range(0, possibles.Count)];
            string refus = choix.lancer();
            return refus == null ? $"ATTAQUE : {choix.nom}" : $"il voulait t'attaquer ({choix.nom}), mais : {refus}";
        }

        // ───── l'attaque des FOX (étape 2, validé : « ils font monter ce que paient tes commerces ») : leurs fournisseurs augmentent ;
        // pendant `joursHausseFox` jours, chaque commerce à toi paie en plus `hausseFoxFournisseurs` de sa recette (pris sur ce qui entre
        // dans la caisse ; montré au PC de la boutique, « Hausse des Fox ») ; un de tes commerçants te l'écrit. Une nouvelle attaque
        // pendant la hausse la prolonge. ─────

        int jourFinHausseFox = -1; // le dernier jour de la hausse (compris)

        // La part de la recette que tes commerces paient en plus aujourd'hui (0 : pas de hausse).
        public static float HausseFox => instance && R && Temps.JourActuel <= instance.jourFinHausseFox ? R.hausseFoxFournisseurs : 0f;
        // (IHausseFournisseurs) ce que les commerces lisent (MenacesCommerce.HausseFournisseurs)
        public float PartHausse => HausseFox;
        public static int JourFinHausseFox => instance ? instance.jourFinHausseFox : -1;

        string LancerHausseFox()
        {
            int jour = temps ? temps.Jour : Temps.JourActuel;
            jourFinHausseFox = jour + Mathf.Max(1, R.joursHausseFox) - 1;
            int pct = Mathf.RoundToInt(R.hausseFoxFournisseurs * 100f);
            // un de tes commerçants te prévient (le premier à son poste)
            foreach (var c in CommerceAVendre.Tous)
            {
                if (!c || !c.Achete) continue;
                foreach (var e in c.Equipe)
                    if (e.AuPoste && !string.IsNullOrEmpty(e.nom))
                    {
                        MessagesBoutique.Envoyer(e.nom, "fournisseurs", Clan.Fox, pct);
                        Noter($"Fox : hausse de {pct} % jusqu'au jour {jourFinHausseFox} ; {e.nom} ({c.nomCommerce}) te prévient");
                        return null;
                    }
            }
            Noter($"Fox : hausse de {pct} % jusqu'au jour {jourFinHausseFox} ; aucun commerçant pour te prévenir");
            return null;
        }

        // L'essai : arrêter la hausse.
        public static void ArreterHausseFox() { if (instance) instance.jourFinHausseFox = -1; }

        void Resultat(EtatClan e, string quoi)
        {
            e.dernierResultat = quoi;
            Noter($"jour {(temps ? temps.Jour : 0)}, {Clans.Nom(e.clan)} : {quoi}");
        }

        // ───── la sauvegarde : par clan, le jour de la dernière attaque et du dernier tirage ─────

        public static int[] Instantane()
        {
            if (!instance) return null;
            var v = new List<int>();
            foreach (var e in instance.etats) { v.Add(e.derniereAttaque); v.Add(e.dernierTirage); }
            v.Add(instance.jourFinHausseFox);
            return v.ToArray();
        }

        public static void Restaurer(int[] valeurs)
        {
            if (!instance || valeurs == null) return;
            for (int i = 0; i < instance.etats.Length && 2 * i + 1 < valeurs.Length; i++)
            {
                instance.etats[i].derniereAttaque = valeurs[2 * i];
                instance.etats[i].dernierTirage = valeurs[2 * i + 1];
            }
            // la hausse des Fox (absente d'une partie d'avant l'étape 2 : pas de hausse)
            int iHausse = 2 * instance.etats.Length;
            instance.jourFinHausseFox = valeurs.Length > iHausse ? valeurs[iHausse] : -1;
        }

        // ───── le journal (éditeur) : Logs/Tests/moteur_clans.txt ─────

        void Noter(string quoi)
        {
            Debug.Log($"Ranch : moteur des clans : {quoi}");
#if UNITY_EDITOR
            try
            {
                if (journal == null)
                {
                    Directory.CreateDirectory("Logs/Tests");
                    journal = new StreamWriter("Logs/Tests/moteur_clans.txt", false) { AutoFlush = true };
                    journal.WriteLine($"Moteur des clans — {System.DateTime.Now:yyyy-MM-dd HH:mm:ss}");
                }
                journal.WriteLine($"[{Time.time:0} s, {(temps ? temps.HeureAffichee : "?")}] {quoi}");
            }
            catch (System.Exception ex) { Debug.LogWarning($"Ranch : moteur des clans : journal impossible ({ex.Message})."); }
#endif
        }
    }
}
