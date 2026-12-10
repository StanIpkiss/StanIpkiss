using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Ranch
{
    // LES COMMANDES DE CHEVAUX (2026-12-09, Benjamin : « similaire aux autres permis » ; « une étoile, un cheval pas du tout précis ; plus
    // ça monte, plus c'est précis, par exemple la race » ; « une étoile, il peut demander juste une compétence, n'importe laquelle » ; « on
    // peut pas vendre à des clients moins cher que le prix de base » ; Docs/Education.md « Missions de chevaux » ; chiffres : tableau Google,
    // onglet « Chevaux »). Comme les commandes de bêtes (même appli « Commandes » du téléphone, mêmes étoiles, mêmes paliers), mais :
    //  - OUVERTES PAR LE « Permis pour les chevaux » (au bureau du comté) ; sans lui, la vente directe aux acheteurs de chevaux reste ouverte.
    //  - LES CLIENTS (`ReglagesRanch.clientsChevaux`) : les ranchs voisins (leur éleveur, à l'enclos de livraison des bêtes) et l'acheteur
    //    de compétition (posé dans la carte). Chacun a sa SPÉCIALITÉ (compétition ou particulier).
    //  - LA DEMANDE, UN CHEVAL : 1★ au moins une compétence, n'importe laquelle ; 2★ en plus sa race, OU une compétence précise de la
    //    spécialité du client ; 3★ sa race + les 3 compétences de la spécialité + en pleine forme (`etatPleineFormeCheval`).
    //  - LE PRIX, fixé à l'offre : la valeur du cheval demandé (le plus haut du prix de sa race chez l'éleveur, de toutes les races si elle
    //    n'est pas demandée, et de sa vente directe en parfait état avec les compétences demandées) × `bonusChevauxParEtoiles` × le palier.
    //    Toujours plus que ce qu'il coûte à l'achat et qu'en vente directe.
    //  - LE DÉLAI : `joursChevauxParEtoiles` (le temps de dresser), en jours du jeu.
    //  - LA LIVRAISON : le cheval amené près du client (au licol, monté puis descendu, ou dans le van garé à moins de `rayonAcheteurChevaux`) ;
    //    on lui parle, sa boutique montre la colonne « Commande » : chaque cheval amené, grisé s'il ne convient pas (et pourquoi). Vendu :
    //    payé au prix de la commande, la commande est réussie (+renommée). L'heure passée : ratée (−renommée).
    // Sauvé (Sauvegarde.Partie.commandesChevaux). Journal : Logs/Tests/commandes_chevaux.txt. [F8] > Vendre.
    public class CommandesChevaux : MonoBehaviour
    {
        static CommandesChevaux instance;
        public static CommandesChevaux Instance => instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier()
        {
            instance = null;
            NouvelleOffre = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Brancher()
        {
            PoseAutomatique.Abonner<CommandesChevaux>("Commandes de chevaux", scene =>
            {
                var r = ReglagesRanch.Charges;
                return r && r.SceneAvecDette(scene.name);
            });
            // le message d'un client qui s'ouvre (le permis obtenu, sa renommée atteinte)
            TelephoneJoueur.Declarer(new TelephoneJoueur.SorteMessage
            {
                prefixe = PrefixeNouveau,
                contact = cle => cle.Substring(PrefixeNouveau.Length),
                bulles = (cle, bulles) => bulles.Add(Langue.T("Bonjour. On entend parler de vos chevaux : on aimerait vous en acheter.")),
            });
            TelephoneJoueur.DeclarerContacts(43, ContactsNouveaux);
        }

        const string PrefixeNouveau = "nouveauclientchevaux|";

        static void ContactsNouveaux(List<string> liste)
        {
            foreach (var cle in TelephoneJoueur.MessagesRecus())
                if (cle.StartsWith(PrefixeNouveau) && !liste.Contains(cle.Substring(PrefixeNouveau.Length))) liste.Add(cle.Substring(PrefixeNouveau.Length));
        }

        // ───── Les données (sauvées) ─────

        // Les compétences, dans une commande : 0-2 compétition (Saut, Arrêt glissé, Sprint), 3-5 particulier (désensibilisation, tenir la
        // corde, diriger le troupeau).
        public const int NombreCompetences = 6;

        [System.Serializable]
        public class Commande
        {
            public int id;
            public string client;
            public int etoiles;
            public int race = -1;                // RaceCheval demandée ; -1 : toute race
            public int competence = -1;          // la compétence demandée (0-5) ; -1 : au moins une, n'importe laquelle
            public bool specialiteComplete;      // 3★ : les 3 compétences de la spécialité du client
            public int specialite;               // AcheteurChevaux.Profil du client
            public float etatMin;                // 0 : tout état
            public int prix;
            public float offreJusqua;            // offre pas encore acceptée : elle s'en va à cette heure absolue (jour × 24 + heure)
            public float echeance = -1f;         // acceptée : à livrer avant cette heure absolue
            public float delai;                  // le temps pour livrer une fois acceptée (heures du jeu)
            public bool acceptee;
            public int palier = -1;              // le palier de renommée de la mission (PaliersMissions)
            public int Palier => palier >= 0 ? palier : PaliersMissions.DuJoueur;
            public int Etoiles => Mathf.Clamp(etoiles, 1, 3);
        }

        [System.Serializable]
        class Etat
        {
            public List<Commande> commandes = new List<Commande>();
            // l'heure à partir de laquelle chaque offre peut revenir : [palier × 3 + étoiles − 1]
            public float[] prochaineParPalier = new float[0];
            public int prochainId = 1;
            public int reussies, ratees;
            // les clients déjà ouverts au joueur ; ceux qui viennent de s'ouvrir (leur 1re offre passe avant les autres)
            public List<string> connus = new List<string>();
            public bool connusFaits;
            public List<string> nouveaux = new List<string>();
        }

        Etat etat = new Etat();
        Temps temps;
        float prochain;
        static ReglagesRanch Reglages => ReglagesRanch.Charges;

        public static IReadOnlyList<Commande> Commandes => instance ? instance.etat.commandes : new List<Commande>();
        public static bool NouvelleOffre { get; private set; }
        public static void OffresVues() => NouvelleOffre = false;

        void Awake()
        {
            if (instance && instance != this) { Destroy(this); return; }
            instance = this;
        }

        void OnDestroy() { if (instance == this) instance = null; }

        float Maintenant => temps ? temps.Jour * 24f + temps.Heure : 0f;

        // ───── Les clients ─────

        public static ReglagesRanch.ClientChevaux Client(string nom)
        {
            var r = Reglages;
            if (!r || r.clientsChevaux == null) return null;
            foreach (var c in r.clientsChevaux) if (c != null && c.nom == nom) return c;
            return null;
        }

        static bool LieuAcheteur(ReglagesRanch.ClientChevaux c, out AcheteurChevaux.Profil profil)
        {
            profil = AcheteurChevaux.Profil.Competition;
            if (c == null) return false;
            if (c.lieu == "@competition") return true;
            if (c.lieu == "@particulier") { profil = AcheteurChevaux.Profil.Particulier; return true; }
            return false;
        }

        // L'acheteur de chevaux de la carte de ce profil (pas celui d'un éleveur, posé pour une commande).
        static AcheteurChevaux AcheteurDeLaCarte(AcheteurChevaux.Profil profil)
        {
            foreach (var a in AcheteurChevaux.Tous)
                if (a && !a.CommandesSeulement && a.ProfilRecherche == profil) return a;
            return null;
        }

        // Quelqu'un achètera chez lui : l'acheteur de la carte, ou l'éleveur de son ranch (posé avec l'enclos des bêtes, à l'acceptation).
        public static bool PeutAcheter(ReglagesRanch.ClientChevaux c)
        {
            if (c == null) return false;
            if (LieuAcheteur(c, out var profil)) return AcheteurDeLaCarte(profil);
            var ranch = CommandesBetes.Client(c.lieu);
            return ranch != null && CommandesBetes.Lieu(ranch) && CommandesBetes.PeutAcheter(ranch);
        }

        // Où le joueur lui vend : l'acheteur de la carte, ou l'éleveur de son ranch (posé tout de suite s'il ne l'est pas, avec son enclos).
        public static Transform OuVendre(ReglagesRanch.ClientChevaux c, out string comment)
        {
            comment = "";
            if (c == null) { comment = "client inconnu"; return null; }
            if (LieuAcheteur(c, out var profil))
            {
                var a = AcheteurDeLaCarte(profil);
                comment = a ? $"l'acheteur de chevaux « {a.name} »" : $"PAS D'ACHETEUR DE CHEVAUX ({profil}) dans la carte";
                return a ? a.transform : null;
            }
            var ranch = CommandesBetes.Client(c.lieu);
            if (ranch == null) { comment = $"« {c.lieu} » n'est pas un client des bêtes"; return null; }
            CommandesBetes.EnclosDe(ranch, out string enclos);
            var eleveur = CommandesBetes.AcheteurDe(ranch);
            comment = eleveur ? $"l'éleveur de {ranch.nom} (enclos : {enclos})" : $"PAS D'ÉLEVEUR à {ranch.nom} ({enclos})";
            return eleveur ? eleveur.transform : null;
        }

        // Le joueur a un cheval à lui (acheté, pas sauvage) : les clients qui attendent le permis l'écrivent (BureauDuComte).
        public static bool JoueurAUnCheval()
        {
            foreach (var c in Cheval.Tous) if (c && !c.Sauvage) return true;
            foreach (var z in ZoneRanch.Toutes) if (z && z.ChevauxEnAttente.Count > 0) return true;
            return false;
        }

        bool Occupe(string client) => etat.commandes.Exists(c => c.client == client);

        static float Par(float[] valeurs, int etoiles, float sinon) =>
            valeurs != null && valeurs.Length >= etoiles && etoiles >= 1 ? valeurs[etoiles - 1] : sinon;

        // ───── Les compétences ─────

        public static string NomCompetence(int k) => k switch
        {
            0 => EducationCheval.Nom(CompetenceCompetition.Saut),
            1 => EducationCheval.Nom(CompetenceCompetition.ArretGlisse),
            2 => EducationCheval.Nom(CompetenceCompetition.Sprint),
            3 => "Désensibilisation",
            4 => "Tenir la corde",
            _ => "Diriger le troupeau",
        };

        public static bool A(Cheval ch, int k)
        {
            var e = ch ? ch.GetComponent<EducationCheval>() : null;
            if (!e) return false;
            return k switch
            {
                0 => e.Acquise(CompetenceCompetition.Saut),
                1 => e.Acquise(CompetenceCompetition.ArretGlisse),
                2 => e.Acquise(CompetenceCompetition.Sprint),
                3 => e.DesensibilisationAcquise,
                4 => e.CordeAcquise,
                _ => e.TroupeauAcquis,
            };
        }

        static int PremiereDe(int specialite) => specialite == (int)AcheteurChevaux.Profil.Competition ? 0 : 3;

        public static int Acquises(Cheval ch)
        {
            int n = 0;
            for (int k = 0; k < NombreCompetences; k++) if (A(ch, k)) n++;
            return n;
        }

        static int AcquisesDe(Cheval ch, int specialite)
        {
            int n = 0, de = PremiereDe(specialite);
            for (int k = de; k < de + 3; k++) if (A(ch, k)) n++;
            return n;
        }

        static string NomRace(int race) => EleveurChevaux.NomRace((RaceCheval)race);

        static string NomSpecialite(int specialite) => specialite == (int)AcheteurChevaux.Profil.Competition ? "compétition" : "particulier";

        // ───── Ce que demande une commande, en clair (téléphone, objectif, boutique) ─────

        // « 1 cheval », « 1 Quarter Horse ».
        public static string Quoi(Commande c) => c.race >= 0 ? $"1 {NomRace(c.race)}" : Langue.T("1 cheval");

        public static string Exigences(Commande c)
        {
            if (c.specialiteComplete)
                return $"{string.Format(Langue.T("toute la spécialité {0}"), Langue.T(NomSpecialite(c.specialite)))} · {Langue.T("en pleine forme")}";
            if (c.competence >= 0) return Langue.T(NomCompetence(c.competence));
            return Langue.T("au moins une compétence");
        }

        // Ce cheval convient-il ? Null : oui ; sinon pourquoi non (la boutique, le journal), traduit.
        public static string Refus(Cheval ch, Commande c)
        {
            if (!ch || c == null) return Langue.T("Pas de commande");
            if (ch.Sauvage) return string.Format(Langue.T("{0} est encore sauvage"), ch.name);
            if (c.race >= 0 && (int)ch.Race != c.race) return string.Format(Langue.T("Il faut un cheval de race {0}"), NomRace(c.race));
            if (c.specialiteComplete)
            {
                int n = AcquisesDe(ch, c.specialite);
                if (n < 3) return string.Format(Langue.T("Il lui manque {0} compétence(s) de la spécialité {1}"), 3 - n, Langue.T(NomSpecialite(c.specialite)));
            }
            else if (c.competence >= 0)
            {
                if (!A(ch, c.competence)) return string.Format(Langue.T("Il faut la compétence « {0} »"), Langue.T(NomCompetence(c.competence)));
            }
            else if (Acquises(ch) < 1) return Langue.T("Il faut au moins une compétence acquise");
            if (c.etatMin > 0f)
            {
                float e = AcheteurChevaux.Etat(ch);
                if (e < c.etatMin) return string.Format(Langue.T("Pas en pleine forme ({0} % sur {1} %)"), Mathf.RoundToInt(e * 100f), Mathf.RoundToInt(c.etatMin * 100f));
            }
            return null;
        }

        // ───── Le prix (tableau Google, onglet « Chevaux ») ─────

        static int PrixRace(int race, ReglagesRanch r)
        {
            int plus = 0;
            if (r.chevauxEnVente == null) return 0;
            foreach (var o in r.chevauxEnVente)
                if (o != null && (race < 0 || (int)o.race == race)) plus = Mathf.Max(plus, o.prix);
            return plus;
        }

        public static int PrixDe(int etoiles, int race, int competences, int palier, ReglagesRanch r)
        {
            float venteDirecte = (r.prixBaseChevalVendu + competences * r.prixParCompetence) * r.facteurEtatCheval.y;
            float valeur = Mathf.Max(PrixRace(race, r), venteDirecte);
            return Mathf.RoundToInt(r.PrixAuPalier(valeur * Par(r.bonusChevauxParEtoiles, etoiles, 1.2f), palier) / 10f) * 10;
        }

        // ───── Chaque seconde ─────

        void Update()
        {
            if (Time.time < prochain) return;
            prochain = Time.time + 1f;
            if (!temps) temps = FindAnyObjectByType<Temps>();
            if (!temps || !Reglages) return;
            float maintenant = Maintenant;

            for (int i = etat.commandes.Count - 1; i >= 0; i--)
            {
                var c = etat.commandes[i];
                if (!c.acceptee && maintenant >= c.offreJusqua)
                {
                    Noter($"offre {c.Etoiles}★ de {c.client} ({Quoi(c)}, {Exigences(c)}) pas acceptée à temps : elle s'en va");
                    etat.commandes.RemoveAt(i);
                    PlusDOffre(c.Etoiles, c.Palier);
                }
                else if (c.acceptee && maintenant >= c.echeance) Rater(c);
            }
            foreach (var c in new List<Commande>(etat.commandes))
                if (c.acceptee) Suivre(c);

            VoirNouveauxClients();
            var r = Reglages;
            if (temps.HeureFigee || temps.Heure < r.heuresCommandes.x || temps.Heure >= r.heuresCommandes.y) return;
            if (!clientsNotes) NoterClients();
            AssurerProchaines();
            for (int p = 0; p <= PaliersMissions.DuJoueur && p < PaliersMissions.Nombre; p++)
            {
                if (!PaliersMissions.Coche(p)) continue;
                for (int n = PaliersMissions.Sans1Etoile(p) ? 2 : 1; n <= 3; n++)
                {
                    int case_ = p * 3 + n - 1;
                    if (maintenant < etat.prochaineParPalier[case_]) continue;
                    int niveau = n, palier = p;
                    if (etat.commandes.Exists(x => !x.acceptee && x.Etoiles == niveau && x.Palier == palier)) continue;
                    // (pas de client libre : on réessaie dans une demi-heure du jeu, sans remplir le journal)
                    etat.prochaineParPalier[case_] = maintenant + 0.5f;
                    Proposer(null, n, p, false);
                }
            }
        }

        void AssurerProchaines()
        {
            int cases = PaliersMissions.Nombre * 3;
            if (etat.prochaineParPalier == null || etat.prochaineParPalier.Length != cases) etat.prochaineParPalier = new float[cases];
        }

        void PlusDOffre(int etoiles, int palier)
        {
            AssurerProchaines();
            var r = Reglages;
            int case_ = Mathf.Clamp(palier, 0, PaliersMissions.Nombre - 1) * 3 + Mathf.Clamp(etoiles, 1, 3) - 1;
            etat.prochaineParPalier[case_] = Maintenant + (r ? r.heuresEntreCommandesChevaux : 3f);
        }

        public static void RetirerOffresDuPalier(int palier)
        {
            if (!instance) return;
            int n = instance.etat.commandes.RemoveAll(c => !c.acceptee && c.Palier == palier);
            if (n > 0) instance.Noter($"palier {Renommee.NomPalier(palier)} coupé : {n} offre(s) de chevaux s'en vont");
        }

        static bool Ouvert(ReglagesRanch.ClientChevaux c, float renommee) =>
            c != null && renommee >= c.renommeeRequise && (string.IsNullOrEmpty(c.permisRequis) || BureauDuComte.A(c.permisRequis));

        bool clientsNotes;
        void NoterClients()
        {
            clientsNotes = true;
            var r = Reglages;
            float renommee = Renommee.ValeurDe(null);
            var lignes = new List<string>();
            foreach (var c in r.clientsChevaux)
            {
                if (c == null) continue;
                lignes.Add($"{c.nom} ({c.lieu}, {NomSpecialite((int)c.specialite)}) : {(PeutAcheter(c) ? "quelqu'un achète" : "PERSONNE POUR ACHETER")}" +
                           $"{(renommee < c.renommeeRequise ? $", renommée {c.renommeeRequise:0} pas encore" : "")}" +
                           $"{(!string.IsNullOrEmpty(c.permisRequis) && !BureauDuComte.A(c.permisRequis) ? $", « {c.permisRequis} » manquant" : "")}");
            }
            Noter($"CLIENTS (renommée {renommee:0}) : {string.Join(" ; ", lignes)}");
        }

        // Un client qui s'ouvre (permis, renommée, quelqu'un pour acheter) l'écrit au téléphone ; sa première offre passe avant les autres.
        void VoirNouveauxClients()
        {
            var r = Reglages;
            if (r.clientsChevaux == null) return;
            float renommee = Renommee.ValeurDe(null);
            foreach (var c in r.clientsChevaux)
            {
                if (c == null || etat.connus.Contains(c.nom) || !Ouvert(c, renommee)) continue;
                etat.connus.Add(c.nom);
                if (!etat.connusFaits) continue;
                if (!PeutAcheter(c)) { Noter($"{c.nom} s'ouvre, mais personne pour acheter : il n'écrit pas"); continue; }
                if (!etat.nouveaux.Contains(c.nom)) etat.nouveaux.Add(c.nom);
                TelephoneJoueur.Recevoir(PrefixeNouveau + c.nom);
                Noter($"NOUVEAU CLIENT : {c.nom} écrit (renommée {renommee:0}) ; sa première offre passe avant les autres");
            }
            etat.connusFaits = true;
        }

        // Une offre (quiForce : ce client, sans renommée ni permis : debug ; etoiles 1-3 ; palier : -1 celui du joueur). Null : faite ;
        // sinon pourquoi non.
        string Proposer(string quiForce, int etoiles, int palier = -1, bool noterRefus = true)
        {
            var r = Reglages;
            if (palier < 0) palier = PaliersMissions.DuJoueur;
            float renommee = Renommee.ValeurDe(null);
            var possibles = new List<ReglagesRanch.ClientChevaux>();
            foreach (var c in r.clientsChevaux)
            {
                if (c == null) continue;
                if (quiForce != null ? c.nom != quiForce : !Ouvert(c, renommee)) continue;
                if (Occupe(c.nom) || !PeutAcheter(c)) continue;
                possibles.Add(c);
            }
            if (possibles.Count == 0)
            {
                string pourquoi = quiForce != null ? $"{quiForce} : déjà une commande, ou personne pour acheter" : "aucun client libre (permis, renommée, ou déjà une commande)";
                if (noterRefus) Noter($"pas d'offre {etoiles}★ : {pourquoi}");
                return pourquoi;
            }
            var nouveaux = quiForce == null ? possibles.FindAll(x => etat.nouveaux.Contains(x.nom)) : possibles;
            if (nouveaux.Count == 0) nouveaux = possibles;
            var client = nouveaux[Random.Range(0, nouveaux.Count)];
            etat.nouveaux.Remove(client.nom);

            int niveau = Mathf.Clamp(etoiles, 1, 3);
            int specialite = (int)client.specialite;
            var commande = new Commande
            {
                id = etat.prochainId++,
                client = client.nom,
                etoiles = niveau,
                specialite = specialite,
                palier = palier,
                offreJusqua = Maintenant + r.heuresPourAccepterChevaux,
                delai = Mathf.Max(1f, Par(r.joursChevauxParEtoiles, niveau, 3f) * 24f),
            };
            int competences = 1;
            if (niveau == 2)
            {
                // une précision : sa race, ou une compétence de la spécialité du client
                if (Random.value < 0.5f) commande.race = Random.Range(0, System.Enum.GetValues(typeof(RaceCheval)).Length);
                else commande.competence = PremiereDe(specialite) + Random.Range(0, 3);
            }
            else if (niveau == 3)
            {
                commande.race = Random.Range(0, System.Enum.GetValues(typeof(RaceCheval)).Length);
                commande.specialiteComplete = true;
                commande.etatMin = r.etatPleineFormeCheval;
                competences = 3;
            }
            commande.prix = PrixDe(niveau, commande.race, competences, palier, r);
            etat.commandes.Add(commande);
            NouvelleOffre = true;
            TelephoneJoueur.Sonner();
            Noter($"OFFRE {Renommee.NomPalier(palier)} {niveau}★ de {client.nom} : {Quoi(commande)} ({Exigences(commande)}), {commande.prix} $, " +
                  $"à livrer en {commande.delai / 24f:0.#} jour(s), à accepter avant {Temps.FormatHeure(commande.offreJusqua % 24f)}");
            return null;
        }

        // (l'essai : TOUT LANCER) une offre de chaque niveau tout de suite, chacune d'un client différent (les 1★ au palier le plus haut qui en
        // a encore) ; rend ce qui s'est passé.
        public static string OffresDeChaqueNiveau()
        {
            if (!instance) return "pas de commandes de chevaux dans cette scène";
            var faits = new List<string>();
            int palier = PaliersMissions.DuJoueur;
            for (int n = 1; n <= 3; n++)
            {
                int p = palier;
                while (n == 1 && p > 0 && PaliersMissions.Sans1Etoile(p)) p--;
                int niveau = n, pp = p;
                if (instance.etat.commandes.Exists(x => !x.acceptee && x.Etoiles == niveau && x.Palier == pp)) { faits.Add($"{n}★ déjà là"); continue; }
                string refus = instance.Proposer(null, n, p);
                faits.Add(refus == null ? $"{n}★ proposée ({Renommee.NomPalier(p)})" : $"{n}★ : {refus}");
            }
            return string.Join(" ; ", faits);
        }

        // ───── Ce que le téléphone fait ─────

        public static void Accepter(int id)
        {
            if (!instance) return;
            var c = instance.etat.commandes.Find(x => x.id == id);
            if (c == null || c.acceptee) return;
            c.acceptee = true;
            instance.PlusDOffre(c.Etoiles, c.Palier);
            c.echeance = instance.Maintenant + (c.delai > 0f ? c.delai : 24f);
            instance.Noter($"ACCEPTÉE : {c.client}, {Quoi(c)} ({Exigences(c)}), {c.prix} $, avant le jour {Mathf.FloorToInt(c.echeance / 24f)} à {Temps.FormatHeure(c.echeance % 24f)}");
            instance.Suivre(c);
        }

        public static void Refuser(int id)
        {
            if (!instance) return;
            var c = instance.etat.commandes.Find(x => x.id == id);
            if (c == null || c.acceptee) return;
            instance.etat.commandes.Remove(c);
            instance.PlusDOffre(c.Etoiles, c.Palier);
            instance.Noter($"refusée : {c.Etoiles}★ {c.client} ({Quoi(c)})");
        }

        // « 14:00 », « le lendemain à 14:00 », « dans 3 jours à 14:00 ».
        public static string Avant(float echeance)
        {
            int jours = Mathf.FloorToInt(echeance / 24f) - Temps.JourActuel;
            if (jours <= 1) return CommandesBetes.Avant(echeance);
            return string.Format(Langue.T("dans {0} jours à {1}"), jours, Temps.FormatHeure(echeance % 24f));
        }

        // « Livrer en 3 jours » (une offre).
        public static string Delai(Commande c)
        {
            float jours = c.delai / 24f;
            return jours <= 1.01f ? Langue.T("Livrer en 1 jour") : string.Format(Langue.T("Livrer en {0} jours"), jours.ToString("0.#"));
        }

        // ───── La livraison ─────

        static string CleObjectif(Commande c) => $"commande_chevaux_{c.id}";

        static string TexteObjectif(Commande c) =>
            string.Format(Langue.T("Livrer un cheval : {0}, avant {1}"), Langue.T(c.client), Avant(c.echeance));

        readonly HashSet<int> suivies = new HashSet<int>();

        // Une commande acceptée : où vendre (l'éleveur posé s'il le faut) et son objectif (une fois).
        void Suivre(Commande c)
        {
            if (suivies.Contains(c.id)) return;
            suivies.Add(c.id);
            var ou = OuVendre(Client(c.client), out string comment);
            Objectifs.Ajouter(CleObjectif(c), TexteObjectif(c));
            if (ou) Objectifs.Placer(CleObjectif(c), ou);
            Noter(ou ? $"{c.client} : vendre à {comment}, en ({ou.position.x:0},{ou.position.z:0})" : $"{c.client} : PERSONNE OÙ VENDRE ({comment})");
        }

        // La commande acceptée d'un client (l'éleveur de son ranch l'ouvre). Null : aucune.
        public static Commande AccepteePour(string client)
        {
            if (!instance || string.IsNullOrEmpty(client)) return null;
            return instance.etat.commandes.Find(c => c.acceptee && c.client == client);
        }

        // La commande acceptée chez cet acheteur (sa colonne « Commande »). Null : aucune.
        public static Commande AccepteeChez(AcheteurChevaux a)
        {
            if (!instance || !a) return null;
            if (a.CommandesSeulement) return AccepteePour(a.ClientCommandes);
            foreach (var c in instance.etat.commandes)
            {
                if (!c.acceptee) continue;
                if (LieuAcheteur(Client(c.client), out var profil) && profil == a.ProfilRecherche) return c;
            }
            return null;
        }

        // Vendu à la colonne « Commande » (la boutique l'a payé au prix de la commande) : réussie.
        public static void Vendu(int id, Cheval ch)
        {
            if (!instance) return;
            var c = instance.etat.commandes.Find(x => x.id == id);
            if (c == null) return;
            instance.Noter($"vendu pour la commande : « {(ch ? ch.name : "?")} » ({(ch ? EleveurChevaux.NomRace(ch.Race) : "?")}, {(ch ? Acquises(ch) : 0)} compétence(s), " +
                           $"état {(ch ? AcheteurChevaux.Etat(ch) * 100f : 0f):0} %) à {c.client}, {c.prix} $");
            instance.Reussir(c);
        }

        void Reussir(Commande c)
        {
            var mains = Joueur.Actuel ? Joueur.Actuel.GetComponent<Mains>() : null;
            if (mains && mains.Inventaire) mains.Inventaire.Annoncer(string.Format(Langue.T("Commande livrée : {0}"), Langue.T(c.client)));
            // (2026-12-10) plus de renommée à chaque mission : elle compte dans le paquet (Renommee.MissionReussie)
            float gain = Renommee.MissionReussie(null);
            etat.reussies++;
            Objectifs.Cocher(CleObjectif(c));
            Finir(c);
            Noter($"RÉUSSIE : {c.client}, {c.prix} $, {(gain > 0f ? $"paquet rempli : renommée +{gain:0.#}" : $"paquet {Renommee.Paquet(null)}")}, mission {c.Etoiles}★");
        }

        void Rater(Commande c)
        {
            var r = Reglages;
            float perte = r ? r.renommeeCommandeChevauxRatee : 2f;
            Renommee.Changer(null, -perte);
            etat.ratees++;
            Objectifs.Echouer(CleObjectif(c), string.Format(Langue.T("Commande ratée : {0}"), Langue.T(c.client)));
            Finir(c);
            Noter($"RATÉE : {c.client}, {Quoi(c)}, renommée −{perte:0.#}, mission {c.Etoiles}★");
        }

        void Finir(Commande c)
        {
            etat.commandes.Remove(c);
            suivies.Remove(c.id);
        }

        // ───── La sauvegarde ─────

        public static string Sauver() => instance ? JsonUtility.ToJson(instance.etat) : null;

        public static void Restaurer(string json)
        {
            if (!instance || string.IsNullOrEmpty(json)) return;
            instance.etat = JsonUtility.FromJson<Etat>(json) ?? new Etat();
            instance.suivies.Clear();
            // (les objectifs reviennent à la prochaine seconde : Update)
        }

        // ───── [F8] > Vendre ─────

        public static void DessinerMissions()
        {
            if (!instance) { GUILayout.Label("Pas de commandes de chevaux dans cette scène."); return; }
            var r = Reglages;
            GUILayout.BeginHorizontal();
            string permis = r && r.clientsChevaux != null && r.clientsChevaux.Length > 0 ? r.clientsChevaux[0].permisRequis : "";
            bool aPermis = string.IsNullOrEmpty(permis) || BureauDuComte.A(permis);
            DebugJeu.SousTitre($"CHEVAUX   ·   réussies {instance.etat.reussies}, ratées {instance.etat.ratees}{(aPermis ? "" : $"   ·   FERMÉES : pas de « {permis} »")}");
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            GUILayout.Label("   Faire venir une offre :", GUILayout.Width(170f));
            for (int n = 1; n <= 3; n++)
                if (GUILayout.Button($"{n}★", GUILayout.Width(50f)))
                {
                    string refus = instance.Proposer(null, n);
                    if (refus != null) Debug.Log($"Ranch : commandes de chevaux : pas d'offre : {refus}");
                }
            GUILayout.EndHorizontal();
            if (instance.etat.commandes.Count == 0) DebugJeu.Note("   aucune offre ni commande");
            foreach (var c in new List<Commande>(instance.etat.commandes))
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label($"   {Renommee.NomPalier(c.Palier)} {c.Etoiles}★ {c.client} : {Quoi(c)} ({Exigences(c)}), {c.prix} $ — " +
                                (c.acceptee ? $"à livrer avant le jour {Mathf.FloorToInt(c.echeance / 24f)} à {Temps.FormatHeure(c.echeance % 24f)}"
                                            : $"offre jusqu'à {Temps.FormatHeure(c.offreJusqua % 24f)}"));
                if (!c.acceptee && GUILayout.Button("Accepter", GUILayout.Width(100f))) Accepter(c.id);
                if (c.acceptee && GUILayout.Button("Heure passée", GUILayout.Width(100f))) instance.Rater(c);
                GUILayout.EndHorizontal();
            }
        }

        // ───── Le journal (éditeur) : Logs/Tests/commandes_chevaux.txt ─────

#if UNITY_EDITOR
        const string Journal = "Logs/Tests/commandes_chevaux.txt";
        static bool journalOuvert;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void RouvrirJournal() => journalOuvert = false;
#endif

        public static void NoterJournal(string quoi)
        {
            if (instance) instance.Noter(quoi);
            else Debug.Log("Ranch : commandes de chevaux : " + quoi);
        }

        void Noter(string quoi)
        {
            string ligne = $"[{Time.timeSinceLevelLoad:0.0} s, {(temps ? temps.HeureAffichee : "?")}] {quoi}";
            Debug.Log("Ranch : commandes de chevaux : " + ligne, this);
#if UNITY_EDITOR
            try
            {
                if (!journalOuvert)
                {
                    journalOuvert = true;
                    Directory.CreateDirectory(Path.GetDirectoryName(Journal));
                    File.WriteAllText(Journal, $"Commandes de chevaux — {System.DateTime.Now:yyyy-MM-dd HH:mm:ss}\n");
                }
                File.AppendAllText(Journal, ligne + "\n");
            }
            catch (System.Exception) { }
#endif
        }
    }
}
