using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;

namespace Ranch
{
    // LA BOUCLE DES CLANS — PROTOTYPE (2026-12-03, Docs/BoucleClans.md ; son GDD : Construire → Protéger → Corrompre, « l'argent seul ne te
    // protège pas », « des ressources soumises à un permis : statut, argent, ou illégalité »). Active seulement dans une scène où « La
    // mairie » est posée (la copie d'essai de la carte principale) : la vraie partie n'est pas touchée.
    //  - LES PERMIS (ReglagesRanch.permis : élevage au-delà de `betesSansPermis` bêtes, commerce, grand terrain, vente en gros) :
    //    · honnête : au guichet de la mairie (MenuMairie), avec la renommée requise et le prix officiel ;
    //    · corrompu : chez le shérif (MenuSherif), sans condition, à `partPrixCorruption` du prix ; tu dois alors aux Hill une FAVEUR (le
    //      prix officiel) : ils prennent `partVentesHill` de chaque bête vendue jusqu'à ce qu'elle soit réglée (ou réglée d'un coup chez le
    //      shérif) ; chaque semaine, `risqueCorruptionParSemaine` que ça se sache : renommée −`perteRenommeeMagouille`, permis arrangés
    //      retirés, faveur effacée ;
    //    · sans permis : tous les `joursEntreControles` jours, le SHÉRIF CONTRÔLE (sa voiture vient à ton ranch pour la journée) :
    //      amende = `amendeFoisPrix` × le prix de chaque permis qui manque ; les bêtes en trop sont saisies.
    //  - LES CLANS JOUENT CHAQUE JOUR, sans toi :
    //    · Fox : tous les `joursEntreReservationsFox` jours, ils RÉSERVENT un terrain libre (pancarte « RESERVED – FOX REALTY » à côté de sa
    //      pancarte, message) ; `joursReservationFox` jours plus tard, s'il n'est pas à toi, il est À EUX (« SOLD ») : il se rachète encore
    //      à l'agence, mais × `facteurPrixTerrainFox` (rien n'est fermé pour de bon) ;
    //    · Hill : certains jours (`chanceLivraisonHill`), leur camion est garé devant l'abattoir : ce jour-là, le boucher et l'abattoir
    //      paient × `prixJourLivraisonHill` ;
    //    · Reed : chaque semaine, le prix de leur foin change (× `facteurFoinReed`).
    // Sauvé (Sauvegarde : boucleClans). Debug [F8] > Boucle ; journal Logs/Tests/boucle_clans.txt.
    public class BoucleClans : MonoBehaviour
    {
        public enum Permis { Elevage, Commerce, GrandTerrain, VenteEnGros }
        const int NombrePermis = 4;

        [System.Serializable]
        public class Etat
        {
            public bool[] possede = new bool[NombrePermis];
            public bool[] arrange = new bool[NombrePermis];
            public float faveur;
            public int jourControle = -1, semaineRisque = -1, jourReservation = -1, jourFinReservation = -1, jourLivraisonHill = -1, semaineFoin = -1;
            public string terrainReserve = "";
            public List<string> terrainsFox = new List<string>();
            public float facteurFoin = 1f;
        }
        static Etat etat = new Etat();

        public static BoucleClans Instance { get; private set; }
        public static bool Active => Instance;
        static ReglagesRanch R => ReglagesRanch.Charges;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() { etat = new Etat(); journal?.Dispose(); journal = null; }

        // Posée toute seule dans une scène où la mairie est posée (la copie d'essai de la carte).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Creer()
        {
            if (Instance || !GameObject.Find("La mairie")) return;
            new GameObject("Boucle des clans").AddComponent<BoucleClans>();
        }

        int jourVu = -1;
        GameObject camionHill, voitureSherif;
        readonly Dictionary<string, TMP_Text> pancartesFox = new Dictionary<string, TMP_Text>();
        float prochainControle, prochainesPancartes;

        void OnEnable()
        {
            Instance = this;
            Acheteur.BeteVendue += BeteVendue;
            Acheteur.FacteurMarche = FacteurBoucher;
            MenuAgenceFox.FacteurPrix = FacteurTerrain;
        }

        void OnDisable()
        {
            if (Instance == this) Instance = null;
            Acheteur.BeteVendue -= BeteVendue;
            if (Acheteur.FacteurMarche == FacteurBoucher) Acheteur.FacteurMarche = null;
            if (MenuAgenceFox.FacteurPrix == FacteurTerrain) MenuAgenceFox.FacteurPrix = null;
            MenuBoutiqueTutoriel.FacteurPrixFoin = 1f;
        }

        void Start()
        {
            jourVu = Temps.JourActuel;
            if (etat.jourReservation < 0) etat.jourReservation = jourVu + 1;
            // (le 1er contrôle : pas dès la 1re seconde, au bout de « joursEntreControles » jours)
            if (etat.jourControle < 0) etat.jourControle = jourVu;
            if (etat.semaineFoin < 0) NouveauPrixFoin();
            MenuBoutiqueTutoriel.FacteurPrixFoin = etat.facteurFoin;
            MontrerFox();
            Noter($"début : jour {jourVu} ; permis {ListePermis()} ; faveur {etat.faveur:0} $ ; renommée {RenommeeJoueur:0} ; {Betes()} bête(s), {Commerces()} commerce(s), " +
                  $"{GrandsTerrains()} grand(s) terrain(s) ; foin ×{etat.facteurFoin:0.00}");
        }

        void Update()
        {
            int jour = Temps.JourActuel;
            if (jour != jourVu) { jourVu = jour; NouveauJour(jour); }
            // un terrain réservé que tu viens d'acheter : la pancarte des Fox s'en va tout de suite
            if (Time.time >= prochainesPancartes) { prochainesPancartes = Time.time + 2f; if (!string.IsNullOrEmpty(etat.terrainReserve) && Terrain(etat.terrainReserve) is TerrainAVendre tr && tr.Achete) FinReservationFox(jour); MontrerFox(); }
            // le contrôle du shérif : le jour venu, à partir de 9 h
            var t = Temps.Horloge;
            if (Time.time >= prochainControle && t && t.Heure >= 9f && jour >= etat.jourControle + Mathf.Max(1, R ? R.joursEntreControles : 2))
            {
                prochainControle = Time.time + 1f;
                Controler(jour);
            }
        }

        // ───── Chaque nouveau jour : les clans jouent ─────

        void NouveauJour(int jour)
        {
            var r = R;
            if (!r) return;
            // la voiture du shérif et le camion des Hill ne restent qu'une journée
            if (voitureSherif) Destroy(voitureSherif);
            if (camionHill) Destroy(camionHill);
            // Reed : le prix du foin, chaque semaine
            if (jour / 7 != etat.semaineFoin) NouveauPrixFoin();
            // Hill : leurs bêtes à l'abattoir, certains jours
            if (Random.value < r.chanceLivraisonHill) LivraisonHill(jour);
            // Fox : la réservation arrive à son terme, puis une nouvelle
            FinReservationFox(jour);
            if (string.IsNullOrEmpty(etat.terrainReserve) && jour >= etat.jourReservation) ReserverTerrain(jour);
            // la magouille, une fois par semaine
            if (etat.faveur > 0.5f && jour / 7 != etat.semaineRisque)
            {
                etat.semaineRisque = jour / 7;
                if (Random.value < r.risqueCorruptionParSemaine) Decouverte();
                else Noter($"semaine {jour / 7} : ta magouille ne se sait pas (risque {r.risqueCorruptionParSemaine:P0})");
            }
        }

        void NouveauPrixFoin()
        {
            var r = R;
            etat.semaineFoin = Temps.JourActuel / 7;
            etat.facteurFoin = r ? Mathf.Round(Random.Range(r.facteurFoinReed.x, r.facteurFoinReed.y) * 20f) / 20f : 1f;
            MenuBoutiqueTutoriel.FacteurPrixFoin = etat.facteurFoin;
            Noter($"Reed : le prix du foin passe à ×{etat.facteurFoin:0.00} ({(r ? Mathf.RoundToInt(r.prixStockFoin * etat.facteurFoin) : 0)} $ le stock)");
        }

        void LivraisonHill(int jour)
        {
            etat.jourLivraisonHill = jour;
            var abattoir = FindAnyObjectByType<Abattoir>();
            var r = R;
            if (abattoir && r && r.prefabVehiculeJoueur)
            {
                // (2026-12-07) au parc de vente, sa place devant le hangar de l'abattoir ; sinon 7 m devant l'abattoir
                var place = GameObject.Find("PlaceCamionAbattoir");
                var p = place ? place.transform.position : abattoir.transform.position + abattoir.transform.forward * 7f;
                p.y = TerrainJeu.SolOuRoute(p, p.y);
                var sens = place ? place.transform.rotation : Quaternion.LookRotation(abattoir.transform.right);
                camionHill = Instantiate(r.prefabVehiculeJoueur, p, sens).gameObject;
                camionHill.name = "Camion des Hill";
                Ecriteau(camionHill.transform, "HILL CATTLE CO.", new Color(0.55f, 0.12f, 0.1f));
            }
            Noter($"Hill : leur camion amène leurs bêtes à l'abattoir aujourd'hui : le boucher et l'abattoir paient ×{(r ? r.prixJourLivraisonHill : 1f):0.00}");
        }

        void ReserverTerrain(int jour)
        {
            var r = R;
            TerrainAVendre choisi = null;
            var joueur = Joueur.Actuel;
            float meilleure = float.MaxValue;
            foreach (var t in TerrainAVendre.Tous)
            {
                if (!t || t.Achete || etat.terrainsFox.Contains(t.name)) continue;
                // le plus proche de John : ça le concerne
                float d = joueur ? (t.Centre - joueur.transform.position).sqrMagnitude : Random.value;
                if (d < meilleure) { meilleure = d; choisi = t; }
            }
            etat.jourReservation = jour + (r ? r.joursEntreReservationsFox : 4);
            if (!choisi) return;
            etat.terrainReserve = choisi.name;
            etat.jourFinReservation = jour + (r ? r.joursReservationFox : 7);
            MontrerFox();
            Message("Fox Realty", "reserve", choisi.nomTerrain, r ? r.joursReservationFox : 7);
            Noter($"Fox : ils réservent « {choisi.nomTerrain} » ; à eux le jour {etat.jourFinReservation} si tu ne l'achètes pas avant");
        }

        void FinReservationFox(int jour)
        {
            if (string.IsNullOrEmpty(etat.terrainReserve)) return;
            var t = Terrain(etat.terrainReserve);
            if (!t || t.Achete)
            {
                Noter($"Fox : « {(t ? t.nomTerrain : etat.terrainReserve)} » leur a échappé : tu l'as acheté avant eux");
                etat.terrainReserve = "";
                MontrerFox();
                return;
            }
            if (jour < etat.jourFinReservation) return;
            etat.terrainsFox.Add(t.name);
            etat.terrainReserve = "";
            MontrerFox();
            Message("Fox Realty", "achete", t.nomTerrain, 0);
            Noter($"Fox : « {t.nomTerrain} » est à eux ; il se rachète à l'agence ×{(R ? R.facteurPrixTerrainFox : 1.5f):0.0}");
        }

        static TerrainAVendre Terrain(string nom)
        {
            foreach (var t in TerrainAVendre.Tous) if (t && t.name == nom) return t;
            return null;
        }

        // Les pancartes des Fox, à côté de celle du terrain : « RESERVED » (réservé), « SOLD » (à eux) ; plus rien s'il est à toi.
        void MontrerFox()
        {
            foreach (var t in TerrainAVendre.Tous)
            {
                if (!t) continue;
                string texte = t.Achete ? null : t.name == etat.terrainReserve ? "RESERVED\nFOX REALTY" : etat.terrainsFox.Contains(t.name) ? "SOLD\nFOX REALTY" : null;
                pancartesFox.TryGetValue(t.name, out var p);
                if (texte == null) { if (p) p.transform.parent.gameObject.SetActive(false); continue; }
                if (!p) pancartesFox[t.name] = p = PancarteFox(t);
                p.transform.parent.gameObject.SetActive(true);
                p.text = texte;
            }
        }

        static TMP_Text PancarteFox(TerrainAVendre t)
        {
            var racine = new GameObject($"Pancarte Fox ({t.nomTerrain})").transform;
            var p = t.transform.position + t.transform.right * 2.5f;
            p.y = TerrainJeu.Sol(p, p.y);
            racine.SetPositionAndRotation(p, t.transform.rotation);
            var poteau = GameObject.CreatePrimitive(PrimitiveType.Cube);
            poteau.transform.SetParent(racine, false);
            poteau.transform.localPosition = new Vector3(0f, 1f, 0f);
            poteau.transform.localScale = new Vector3(0.12f, 2f, 0.12f);
            var panneau = GameObject.CreatePrimitive(PrimitiveType.Cube);
            panneau.transform.SetParent(racine, false);
            panneau.transform.localPosition = new Vector3(0f, 2.1f, 0f);
            panneau.transform.localScale = new Vector3(1.8f, 0.9f, 0.08f);
            panneau.GetComponent<Renderer>().material.color = new Color(0.93f, 0.43f, 0.1f);
            var texte = new GameObject("Texte").AddComponent<TextMeshPro>();
            texte.transform.SetParent(racine, false);
            texte.transform.localPosition = new Vector3(0f, 2.1f, -0.06f);
            texte.fontSize = 2.6f;
            texte.alignment = TextAlignmentOptions.Center;
            texte.color = Color.white;
            texte.rectTransform.sizeDelta = new Vector2(1.7f, 0.85f);
            if (StyleRanch.Titre) texte.font = StyleRanch.Titre;
            return texte;
        }

        static void Ecriteau(Transform vehicule, string texte, Color couleur)
        {
            var t = new GameObject("Écriteau").AddComponent<TextMeshPro>();
            t.transform.SetParent(vehicule, false);
            t.transform.localPosition = new Vector3(0f, 2.6f, 0f);
            t.text = texte;
            t.fontSize = 4f;
            t.alignment = TextAlignmentOptions.Center;
            t.color = couleur;
            t.rectTransform.sizeDelta = new Vector2(6f, 1f);
            if (StyleRanch.Titre) t.font = StyleRanch.Titre;
            t.gameObject.AddComponent<FaceCamera>();
        }

        // ───── Les prix (boucher et abattoir, terrains des Fox) ─────

        static float FacteurBoucher(Acheteur a) => R && etat.jourLivraisonHill == Temps.JourActuel ? R.prixJourLivraisonHill : 1f;
        static float FacteurTerrain(TerrainAVendre t) => t && etat.terrainsFox.Contains(t.name) && R ? R.facteurPrixTerrainFox : 1f;

        // ───── Les permis ─────

        public static bool A(Permis p) => etat.possede[(int)p];
        public static bool Arrange(Permis p) => etat.arrange[(int)p];
        public static float Faveur => etat.faveur;
        public static ReglagesRanch.ReglePermis Regle(Permis p) => R && R.permis != null && (int)p < R.permis.Length ? R.permis[(int)p] : null;
        public static float RenommeeJoueur => Joueur.Actuel ? Renommee.ValeurDe(Joueur.Actuel) : 0f;

        // Au guichet (honnête) : faux s'il manque la renommée. (Le prix est pris par le menu, MenuMagasin, et rendu si c'est faux.)
        public static bool Obtenir(Permis p)
        {
            var regle = Regle(p);
            if (regle == null || A(p) || RenommeeJoueur < regle.renommeeRequise) return false;
            etat.possede[(int)p] = true;
            etat.arrange[(int)p] = false;
            Noter($"mairie : {regle.nom} obtenu honnêtement ({regle.prix} $, renommée {RenommeeJoueur:0})");
            return true;
        }

        // Chez le shérif (arrangé) : moins cher, sans condition ; une faveur aux Hill (le prix officiel).
        public static bool Arranger(Permis p)
        {
            var regle = Regle(p);
            if (regle == null || A(p)) return false;
            int prix = PrixArrange(p);   // (pris par le menu)
            etat.possede[(int)p] = true;
            etat.arrange[(int)p] = true;
            etat.faveur += regle.prix;
            Noter($"shérif : {regle.nom} ARRANGÉ ({prix} $) ; tu dois une faveur aux Hill : {etat.faveur:0} $ (ils prennent {R.partVentesHill:P0} de chaque vente)");
            return true;
        }

        public static int PrixArrange(Permis p)
        {
            var regle = Regle(p);
            return regle == null || !R ? 0 : Mathf.RoundToInt(regle.prix * R.partPrixCorruption / 10f) * 10;
        }

        // Régler la faveur d'un coup (chez le shérif ; le montant est pris par le menu) : les permis arrangés deviennent propres, plus de risque.
        public static bool ReglerFaveur()
        {
            int du = Mathf.CeilToInt(etat.faveur);
            if (du <= 0) return false;
            Solder($"faveur réglée d'un coup ({du} $)");
            return true;
        }

        static void Solder(string comment)
        {
            etat.faveur = 0f;
            for (int i = 0; i < NombrePermis; i++) etat.arrange[i] = false;
            if (Instance) Instance.Message("Shérif", "quittes", "", 0);
            Noter($"shérif : {comment} : vous êtes quittes, tes permis sont propres");
        }

        // Une bête vendue : tant que la faveur court, les Hill prennent leur part.
        void BeteVendue(Acheteur a, Bovin bete, int prix)
        {
            if (etat.faveur <= 0.5f || !R) return;
            int part = Mathf.Min(Mathf.CeilToInt(etat.faveur), Mathf.RoundToInt(prix * R.partVentesHill));
            if (part <= 0) return;
            // (le prix est ajouté juste après cet événement : la part est prise sur la vente, d'où une dépense « à crédit »)
            Argent.Ajouter(-part);
            etat.faveur -= part;
            Noter($"vente de {(bete ? bete.Nom : "?")} ({prix} $) : les Hill prennent {part} $ ; faveur restante {etat.faveur:0} $");
            if (etat.faveur <= 0.5f) Solder("faveur remboursée sur tes ventes");
        }

        void Decouverte()
        {
            var joueur = Joueur.Actuel;
            float perte = R ? R.perteRenommeeMagouille : 20f;
            if (joueur) Renommee.Changer(joueur, -perte);
            var retires = new List<string>();
            for (int i = 0; i < NombrePermis; i++)
                if (etat.arrange[i]) { etat.possede[i] = false; etat.arrange[i] = false; retires.Add(Regle((Permis)i)?.nom); }
            etat.faveur = 0f;
            Message("Shérif", "decouvert", string.Join(", ", retires), Mathf.RoundToInt(perte));
            Noter($"MAGOUILLE DÉCOUVERTE : renommée −{perte:0} ; permis retirés : {string.Join(", ", retires)}");
        }

        // ───── Le contrôle du shérif ─────

        public static int Betes()
        {
            int n = 0;
            foreach (var b in Bovin.Toutes) if (b && b.AuJoueur) n++;
            foreach (var z in ZoneRanch.Toutes) if (z) n += z.BetesEnAttente.Count;
            return n;
        }

        public static int Commerces()
        {
            int n = 0;
            foreach (var c in CommerceAVendre.Tous) if (c && c.Achete) n++;
            return n;
        }

        public static int GrandsTerrains()
        {
            int n = 0;
            float seuil = R ? R.surfaceGrandTerrain : 10000f;
            foreach (var t in TerrainAVendre.Tous) if (t && t.Achete && t.taille.x * t.taille.y > seuil) n++;
            return n;
        }

        // Ce qui manque aujourd'hui (les permis qu'il faudrait et qu'on n'a pas).
        public static List<Permis> Infractions()
        {
            var liste = new List<Permis>();
            if (!A(Permis.Elevage) && Betes() > (R ? R.betesSansPermis : 10)) liste.Add(Permis.Elevage);
            if (!A(Permis.Commerce) && Commerces() > 0) liste.Add(Permis.Commerce);
            if (!A(Permis.GrandTerrain) && GrandsTerrains() > 0) liste.Add(Permis.GrandTerrain);
            return liste;
        }

        void Controler(int jour)
        {
            etat.jourControle = jour;
            var infractions = Infractions();
            if (infractions.Count == 0) { Noter($"contrôle du shérif : tout est en règle ({Betes()} bête(s), {Commerces()} commerce(s), {GrandsTerrains()} grand(s) terrain(s))"); return; }
            var r = R;
            int amende = 0;
            var noms = new List<string>();
            foreach (var p in infractions) { var regle = Regle(p); amende += Mathf.RoundToInt((regle != null ? regle.prix : 0) * (r ? r.amendeFoisPrix : 2f)); noms.Add(regle?.nom); }
            Argent.Ajouter(-amende);
            int saisies = infractions.Contains(Permis.Elevage) ? Saisir(Betes() - (r ? r.betesSansPermis : 10)) : 0;
            VenirAuRanch();
            Message("Shérif", "controle", string.Join(", ", noms), amende, saisies);
            Noter($"CONTRÔLE DU SHÉRIF : il manque {string.Join(", ", noms)} : amende {amende} $ ; {saisies} bête(s) saisie(s)");
        }

        // Les bêtes en trop saisies : d'abord celles qui attendent au stock, puis celles qui ne sont pas avec John.
        static int Saisir(int enTrop)
        {
            int saisies = 0;
            foreach (var z in ZoneRanch.Toutes)
                while (z && saisies < enTrop && z.BetesEnAttente.Count > 0) { z.RetirerBete(z.BetesEnAttente.Count - 1); saisies++; }
            foreach (var b in new List<Bovin>(Bovin.Toutes))
            {
                if (saisies >= enTrop) break;
                if (!b || !b.AuJoueur || b.AvecLeJoueur) continue;
                Destroy(b.gameObject);
                saisies++;
            }
            return saisies;
        }

        // La voiture du shérif garée à l'entrée de ton ranch pour la journée.
        void VenirAuRanch()
        {
            var r = R;
            var zone = ZoneRanch.DuJoueur();
            if (!zone || !r || !r.prefabVehiculeJoueur) return;
            if (voitureSherif) Destroy(voitureSherif);
            var p = zone.transform.position - zone.transform.forward * (zone.Taille.y / 2f + 5f);
            p.y = TerrainJeu.SolOuRoute(p, p.y);
            voitureSherif = Instantiate(r.prefabVehiculeJoueur, p, Quaternion.LookRotation(zone.transform.right)).gameObject;
            voitureSherif.name = "Voiture du shérif";
            Ecriteau(voitureSherif.transform, "SHERIFF", new Color(0.85f, 0.68f, 0.25f));
        }

        // ───── Les messages (téléphone) ─────

        const string Prefixe = "boucle|";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void DeclarerMessages()
        {
            TelephoneJoueur.Declarer(new TelephoneJoueur.SorteMessage { prefixe = Prefixe, contact = cle => Partie(cle, 1), bulles = Bulles });
            TelephoneJoueur.DeclarerContacts(45, liste =>
            {
                foreach (var cle in TelephoneJoueur.MessagesRecus())
                    if (cle.StartsWith(Prefixe)) { var c = Partie(cle, 1); if (!liste.Contains(c)) liste.Add(c); }
            });
        }

        static string Partie(string cle, int i)
        {
            var v = cle.Substring(Prefixe.Length).Split('|');
            return i < v.Length ? v[i] : "";
        }

        void Message(string contact, string sorte, string quoi, int nombre, int autre = 0) =>
            TelephoneJoueur.Recevoir($"{Prefixe}{TelephoneJoueur.MessagesRecus().Length}|{contact}|{sorte}|{quoi}|{nombre}|{autre}");

        static void Bulles(string cle, List<string> bulles)
        {
            string quoi = Partie(cle, 3), n = Partie(cle, 4), autre = Partie(cle, 5);
            switch (Partie(cle, 2))
            {
                case "reserve": bulles.Add(Langue.T($"Fox Realty a réservé le terrain « {quoi} ». Il sera à nous dans {n} jours.")); break;
                case "achete": bulles.Add(Langue.T($"Le terrain « {quoi} » appartient désormais à Fox Realty.")); break;
                case "controle":
                    bulles.Add(Langue.T($"Contrôle du shérif : il te manque {quoi}. Amende : {n} $."));
                    if (autre != "0" && autre != "") bulles.Add(Langue.T($"{autre} bête(s) en trop saisie(s)."));
                    break;
                case "decouvert": bulles.Add(Langue.T($"Ta petite affaire avec le shérif s'est sue. Permis retirés : {quoi}.")); break;
                case "quittes": bulles.Add(Langue.T("On est quittes. Tes papiers sont en règle.")); break;
            }
        }

        // ───── Sauvegarde ─────

        public static string Sauver() => JsonUtility.ToJson(etat);

        public static void Restaurer(string json)
        {
            if (string.IsNullOrEmpty(json)) return;
            try
            {
                var e = JsonUtility.FromJson<Etat>(json);
                if (e == null) return;
                if (e.possede == null || e.possede.Length != NombrePermis) e.possede = new bool[NombrePermis];
                if (e.arrange == null || e.arrange.Length != NombrePermis) e.arrange = new bool[NombrePermis];
                e.terrainsFox ??= new List<string>();
                etat = e;
                MenuBoutiqueTutoriel.FacteurPrixFoin = etat.facteurFoin;
                if (Instance) Instance.MontrerFox();
                Noter("partie chargée : " + ListePermis());
            }
            catch (System.Exception ex) { Debug.LogWarning($"Ranch : boucle des clans : sauvegarde illisible ({ex.Message})."); }
        }

        // ───── Journal et debug ─────

        static StreamWriter journal;

        static string ListePermis()
        {
            var noms = new List<string>();
            for (int i = 0; i < NombrePermis; i++) if (etat.possede[i]) noms.Add((Regle((Permis)i)?.nom ?? i.ToString()) + (etat.arrange[i] ? " (arrangé)" : ""));
            return noms.Count == 0 ? "aucun" : string.Join(", ", noms);
        }

        static void Noter(string quoi)
        {
            var t = Temps.Horloge;
            Debug.Log("Ranch : boucle des clans : " + quoi);
#if UNITY_EDITOR
            try
            {
                if (journal == null)
                {
                    Directory.CreateDirectory("Logs/Tests");
                    journal = new StreamWriter("Logs/Tests/boucle_clans.txt", false) { AutoFlush = true };
                    journal.WriteLine($"Boucle des clans — {System.DateTime.Now:yyyy-MM-dd HH:mm:ss}");
                }
                journal.WriteLine($"[{Time.time:0} s, jour {Temps.JourActuel} {(t ? t.HeureAffichee : "?")}] {quoi}");
            }
            catch (System.Exception ex) { Debug.LogWarning($"Ranch : boucle des clans : journal impossible ({ex.Message})."); }
#endif
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        // [F8] > Boucle
        public static void DessinerOnglet()
        {
            var m = Instance;
            if (!m) { GUILayout.Label("Pas de boucle des clans ici (elle s'active dans une scène où « La mairie » est posée : la copie d'essai de la carte)."); return; }
            var r = R;
            GUILayout.Label($"Jour {Temps.JourActuel} · renommée {RenommeeJoueur:0} · argent {Argent.Solde} $");
            GUILayout.Label($"Permis : {ListePermis()}");
            GUILayout.Label(etat.faveur > 0.5f ? $"FAVEUR AUX HILL : {etat.faveur:0} $ (ils prennent {r.partVentesHill:P0} de chaque vente ; risque {r.risqueCorruptionParSemaine:P0} par semaine)" : "Pas de faveur due.");
            var inf = Infractions();
            var noms = new List<string>();
            foreach (var p in inf) noms.Add(Regle(p)?.nom);
            GUILayout.Label($"Tu as : {Betes()} bête(s) (sans permis : {r.betesSansPermis}), {Commerces()} commerce(s), {GrandsTerrains()} grand(s) terrain(s)");
            GUILayout.Label(inf.Count == 0 ? "En règle." : $"EN INFRACTION : il manque {string.Join(", ", noms)} ; prochain contrôle le jour {etat.jourControle + r.joursEntreControles}");
            var reserve = Terrain(etat.terrainReserve);
            GUILayout.Label(reserve ? $"Fox : « {reserve.nomTerrain} » réservé, à eux le jour {etat.jourFinReservation}" : $"Fox : prochaine réservation le jour {etat.jourReservation}");
            GUILayout.Label($"Fox possèdent : {(etat.terrainsFox.Count == 0 ? "rien" : string.Join(", ", etat.terrainsFox))}");
            GUILayout.Label(etat.jourLivraisonHill == Temps.JourActuel ? $"Hill : livraison à l'abattoir AUJOURD'HUI (prix ×{r.prixJourLivraisonHill:0.00})" : "Hill : pas de livraison aujourd'hui");
            GUILayout.Label($"Reed : foin ×{etat.facteurFoin:0.00}");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Contrôle maintenant")) m.Controler(Temps.JourActuel);
            if (GUILayout.Button("Fox réservent")) m.ReserverTerrain(Temps.JourActuel);
            if (GUILayout.Button("Hill livrent")) m.LivraisonHill(Temps.JourActuel);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Fox : fin de réservation")) { etat.jourFinReservation = Temps.JourActuel; m.FinReservationFox(Temps.JourActuel); }
            if (GUILayout.Button("Magouille découverte")) m.Decouverte();
            if (GUILayout.Button("Renommée +20") && Joueur.Actuel) Renommee.Changer(Joueur.Actuel, 20f);
            GUILayout.EndHorizontal();
        }
#endif
    }
}
