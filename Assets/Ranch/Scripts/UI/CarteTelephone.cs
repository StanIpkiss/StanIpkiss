using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Ranch
{
    // L'APPLI « CARTE » DU TÉLÉPHONE (2026-12-02, Benjamin : « il faut vérifier qu'il y a tous les commerces dans la ville et qu'on puisse
    // les voir d'un coup d'œil, pour que j'y aille facilement » → choisi : pour le joueur, une carte, dans une appli du téléphone ;
    // Docs/BoucleJouable.md, Telephone.md). La page Carte d'EcranTelephone (le téléphone passe à l'HORIZONTALE, au milieu de l'écran) :
    //  - TOUTE la carte jouée au départ (« le désert et le haut de la colline ») : ses lieux (RepereCarte) et les territoires des clans,
    //    plus 200 m (comme la photo vue du ciel validée) ; glisser (clic gauche maintenu) DÉPLACE, la molette ZOOME autour de la souris ;
    //  - chaque commerce : un BADGE rond de la couleur de sa catégorie avec le PICTOGRAMME de ce qu'il est (2e essai, Benjamin : « les
    //    icônes, on n'arrive pas à comprendre ce que c'est ») : cuisse (boucher), couperet (abattoir), tête de bœuf (marché), sac de grain
    //    (nourriture), marteau (quincaillerie), fer à cheval (sellerie), seau (matériel agricole), pick-up (véhicules), clé (agence des Fox),
    //    clôture (pâturages), colonnes (banque), boutique (tes commerces, ceux à vendre), drapeau (clans) ; son NOM dans une étiquette
    //    sombre au-dessus (deux qui se chevauchent : le plus important garde la sienne, l'autre revient en zoomant ; le survolé toujours) ;
    //  - John : une flèche bleue, tournée là où il regarde ;
    //  - un CLIC sur un badge (sans glisser) ouvre sa FICHE en bas à gauche (« quand on clique, on ne sait pas ce que c'est ») : son
    //    pictogramme, sa catégorie, son nom, ce qu'on y fait, sa distance, et « Y aller » (pose le REPÈRE : sur la boussole comme une tâche
    //    suivie, un anneau sur la carte ; « Enlever le repère » le retire) ; un clic ailleurs sur la carte la ferme ; arrivé à moins de
    //    15 m, le repère s'efface. Le repère est sauvé (Sauvegarde.Partie.repereCarte).
    // Les commerces sont trouvés dans la scène à chaque ouverture (rien à régler).
    public class CarteTelephone : MonoBehaviour
    {
        // (2026-12-02, Benjamin : « si le joueur possède un commerce, il faut que ce soit la même couleur qu'un terrain à lui ») : ce qui est
        // À TOI (ton ranch, tes terrains, tes commerces) a UNE couleur, ce qui est À VENDRE (terrains de l'agence, commerces) en a une autre ;
        // le pictogramme dit ce que c'est (maison, clôture, boutique).
        public enum Genre { VendreBetes, AcheterBetes, Nourriture, Materiel, Terrains, Banque, AToi, AVendre, Clans, Famille }
        public enum Picto { Steak, Couperet, Bovin, Sac, Marteau, FerACheval, Seau, Voiture, Cle, Cloture, Banque, Boutique, Drapeau, Maison }

        public struct Lieu
        {
            public string nom;          // en français (traduit à l'affichage)
            public Genre genre;
            public Picto picto;
            public string description;  // ce qu'on y fait (en français)
            public Vector3 position;
            public Component source;    // pour la fiche : la caisse ou le prix d'un commerce
        }

        static readonly (Genre genre, string nom, Color couleur)[] Genres =
        {
            // (les couleurs de la maquette validée)
            (Genre.VendreBetes, "Vendre tes bêtes", new Color(0.784f, 0.22f, 0.184f)),
            (Genre.AcheterBetes, "Acheter des bêtes", new Color(0.541f, 0.353f, 0.196f)),
            (Genre.Nourriture, "Nourriture et graines", new Color(0.851f, 0.604f, 0.071f)),
            (Genre.Materiel, "Matériel", new Color(0.239f, 0.498f, 0.839f)),
            (Genre.Terrains, "Terrains", new Color(0.169f, 0.541f, 0.271f)),
            (Genre.Banque, "Banque", new Color(0.365f, 0.392f, 0.439f)),
            (Genre.AToi, "À toi", new Color(0.941f, 0.498f, 0.075f)),
            (Genre.AVendre, "À louer, à vendre", new Color(0.078f, 0.604f, 0.604f)),
            (Genre.Clans, "Clans", new Color(0.478f, 0.31f, 0.698f)),
            (Genre.Famille, "Famille", new Color(0.753f, 0.337f, 0.498f)),
        };

        public static Color CouleurDe(Genre g) { foreach (var x in Genres) if (x.genre == g) return x.couleur; return Color.gray; }
        static string NomDe(Genre g) { foreach (var x in Genres) if (x.genre == g) return x.nom; return ""; }

        static Sprite SpriteDe(Picto p) => p switch
        {
            Picto.Steak => IconesBoucher.Cuisse(),
            Picto.Couperet => IconesBoucher.Couperets(),
            Picto.Bovin => IconesBoucher.Bovin(),
            Picto.Sac => IconesBoucher.SacGrain(),
            Picto.Marteau => IconesBoucher.Marteau(),
            Picto.FerACheval => IconesBoucher.FerACheval(),
            Picto.Seau => IconesBoucher.Seau(),
            Picto.Voiture => IconesCarte.De(IconesCarte.Forme.Voiture),
            Picto.Cle => IconesCarte.De(IconesCarte.Forme.Cle),
            Picto.Cloture => IconesBoucher.Cloture(),
            Picto.Banque => IconesCarte.De(IconesCarte.Forme.Mairie),
            Picto.Boutique => IconesBoucher.Boutique(),
            Picto.Maison => IconesCarte.De(IconesCarte.Forme.Maison),
            _ => IconesBoucher.Drapeau(),
        };

        // ───── le repère (sauvé) ─────
        public static bool ARepere { get; private set; }
        public static Vector3 Repere { get; private set; }
        public static string NomRepere { get; private set; } = "";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() { ARepere = false; NomRepere = ""; }

        public static bool EstLeRepere(Lieu l) => ARepere && (Repere - l.position).sqrMagnitude < 1f;

        public static void Poser(Lieu l)
        {
            ARepere = true;
            Repere = l.position;
            NomRepere = l.nom;
        }

        public static void Enlever() { ARepere = false; NomRepere = ""; }

        // La sauvegarde : [x, y, z] et le nom ; null : pas de repère.
        public static float[] Instantane() => ARepere ? new[] { Repere.x, Repere.y, Repere.z } : null;
        public static void Restaurer(float[] p, string nom)
        {
            if (p == null || p.Length < 3) { Enlever(); return; }
            ARepere = true;
            Repere = new Vector3(p[0], p[1], p[2]);
            NomRepere = nom ?? "";
        }

        // Arrivé : le repère s'efface (appelé par la boussole).
        public static void Verifier(Vector3 joueur)
        {
            if (!ARepere) return;
            var d = Repere - joueur;
            d.y = 0f;
            if (d.sqrMagnitude < 15f * 15f) Enlever();
        }

        // ───── les commerces de la scène ─────

        public static void Lister(List<Lieu> lieux)
        {
            lieux.Clear();
            var vus = new HashSet<GameObject>();
            void Ajouter(Component c, string nom, Genre g, Picto picto, string description)
            {
                if (!c || string.IsNullOrEmpty(nom)) return;
                if (vus.Contains(c.gameObject)) return;
                vus.Add(c.gameObject);
                lieux.Add(new Lieu { nom = nom, genre = g, picto = picto, description = description, position = c.transform.position, source = c });
            }
            foreach (var a in Object.FindObjectsByType<Acheteur>(FindObjectsSortMode.None))
            {
                if (!a.isActiveAndEnabled) continue;
                if (a is Abattoir) Ajouter(a, a.NomBoutique, Genre.VendreBetes, Picto.Couperet, "Achète toutes tes bêtes, au poids.");
                else Ajouter(a, a.NomBoutique, Genre.VendreBetes, Picto.Steak, "Achète tes bêtes selon leur qualité.");
            }
            foreach (var v in Object.FindObjectsByType<VendeurMenu>(FindObjectsSortMode.None))
            {
                if (!v.isActiveAndEnabled || !v.ABoutique || vus.Contains(v.gameObject)) continue;
                if (v.GetComponentInParent<Acheteur>()) continue;
                var menu = v.GetComponentInChildren<MenuPnj>(true);
                if (!menu) continue;
                string titre = menu is MenuMagasin m ? m.TitreAffiche : "";
                // (audit 2026-12-02) chaque boutique est classée par CE QU'ELLE VEND, plus par des morceaux de son titre (renommée, elle
                // perdait son icône sans erreur)
                switch (menu)
                {
                    case MenuAgenceFox _:
                        Ajouter(v, "Agence des Fox", Genre.Terrains, Picto.Cle, "Vend les terrains de la vallée."); break;
                    case AcheteurChevaux ac:
                        Ajouter(v, ac.ProfilRecherche == AcheteurChevaux.Profil.Competition ? "Chevaux de compétition" : "Chevaux de particulier", Genre.VendreBetes, Picto.FerACheval,
                            ac.ProfilRecherche == AcheteurChevaux.Profil.Competition ? "Achète tes chevaux dressés pour la compétition : saut, arrêt glissé, sprint."
                                : "Achète tes chevaux dressés pour les particuliers : calmes, ils tiennent la corde, mènent le troupeau."); break;
                    case EleveurChevaux _:
                        Ajouter(v, "Éleveur de chevaux", Genre.AcheterBetes, Picto.FerACheval, "Des chevaux débourrés, et des écuries pour les loger."); break;
                    case MenuMarche _:
                        Ajouter(v, titre, Genre.AcheterBetes, Picto.Bovin, "Vend des veaux, des vaches et des taureaux."); break;
                    case VentePaturages _:
                        Ajouter(v, titre, Genre.Terrains, Picto.Cloture, "Vend des pâturages pour ton ranch."); break;
                    case MenuTerrains _:
                        Ajouter(v, "Agence foncière", Genre.Terrains, Picto.Cloture, "Vend des pâturages pour ton ranch."); break;
                    case MarchandFoin _:
                        Ajouter(v, titre, Genre.Nourriture, Picto.Sac, "Foin, graines ; rachète tes œufs."); break;
                    case MenuBoutiqueTutoriel bt when bt.VendDeLaNourriture:
                        Ajouter(v, titre, Genre.Nourriture, Picto.Sac, "Foin, graines, poules, poulaillers, granges."); break;
                    case Boutique b when b.Vehicules != null && b.Vehicules.Count > 0:
                        Ajouter(v, titre, Genre.Materiel, Picto.Voiture, "Voiture citerne, quad, remorque à bétail."); break;
                    case Boutique b when b.Vend(TypeObjet.Selle) || b.Vend(TypeObjet.Licol) || b.Vend(TypeObjet.Longe) || b.Vend(TypeObjet.Brosse):
                        Ajouter(v, titre, Genre.Materiel, Picto.FerACheval, "Selles, licols, longes, brosses, lasso."); break;
                    case Boutique b when b.Vend(TypeObjet.AbreuvoirSimple) || b.Vend(TypeObjet.AbreuvoirDouble) || b.Vend(TypeObjet.AbreuvoirSource)
                                         || b.Vend(TypeObjet.GrandRatelier):
                        Ajouter(v, titre, Genre.Materiel, Picto.Seau, "Abreuvoirs, râteliers, mangeoires."); break;
                    case MenuMagasin _:
                        Ajouter(v, titre, Genre.Materiel, Picto.Marteau, "Seaux, bonbonnes, brouettes, paniers, coffres."); break;
                }
            }
            foreach (var c in CommerceAVendre.Tous)
            {
                if (!c || !c.isActiveAndEnabled) continue;
                // (Benjamin : « pas des noms comme Barber : le joueur doit comprendre qu'il peut LOUER DES LOCAUX ») : « Local à louer »
                Ajouter(c, c.NomAffiche, c.Achete ? Genre.AToi : Genre.AVendre, Picto.Boutique, "");
            }
            // (2026-12-02, « il manque ce qu'on peut acheter ») tes propriétés : ton ranch (la maison et son PC), tes terrains achetés aux Fox
            var tesZones = ZoneRanch.DuJoueurToutes();
            var principale = ZoneRanch.DuJoueur();
            foreach (var z in tesZones)
                Ajouter(z, z == principale ? "Ton ranch" : z.Nom, Genre.AToi, z == principale ? Picto.Maison : Picto.Cloture, "");
            // les terrains de l'agence des Fox : achetés (sans zone à eux : leur centre), et à vendre
            foreach (var t in TerrainAVendre.Tous)
            {
                if (!t) continue;
                if (t.Achete)
                {
                    bool dejaVu = false;
                    foreach (var z in tesZones) if (z && z.Contient(t.Centre)) dejaVu = true;
                    if (!dejaVu) AjouterEn(t, t.Centre, t.nomTerrain, Genre.AToi, Picto.Cloture);
                }
                else AjouterEn(t, t.Centre, $"{t.nomTerrain} · {t.taille.x:0} × {t.taille.y:0} m", Genre.AVendre, Picto.Cloture);
            }
            void AjouterEn(Component c, Vector3 ou, string nom, Genre g, Picto picto)
            {
                if (!c || string.IsNullOrEmpty(nom) || vus.Contains(c.gameObject)) return;
                vus.Add(c.gameObject);
                lieux.Add(new Lieu { nom = nom, genre = g, picto = picto, description = "", position = ou, source = c });
            }
            var banque = GameObject.Find(Dette.NomBanque);
            if (banque) Ajouter(banque.transform, "Hill National Bank", Genre.Banque, Picto.Banque, "La banque des Hill : ta dette se paie ici.");
            // (la maquette validée) la maison de Stanley (Benjamin : « il manque la maison de Stanley ») et les clans : à leurs repères
            bool fox = false, reed = false;
            foreach (var r in Object.FindObjectsByType<RepereCarte>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                string n = r.nom ?? "";
                if (n.Contains("Stanley")) Ajouter(r, "Maison de Stanley", Genre.Famille, Picto.Maison, "Chez ton père. Sa ferme, ses poules.");
                else if (n == "Clan des Fox") { fox = true; Ajouter(r, "Villa des Fox", Genre.Clans, Picto.Drapeau, "Le clan Fox : leurs contrats."); }
                // (2026-12-04, Benjamin : « les Hill étaient affichés à un endroit du désert alors qu'il n'y avait personne » : leur
                // domaine n'existe pas encore dans le monde ; ni marque ni panneau tant qu'il n'y est pas, voir RepereMontre)
                else if (n == "Clan des Hill") continue;
                else if (n == "Clan des Reed") { reed = true; Ajouter(r, "Ranch des Reed", Genre.Clans, Picto.Drapeau, "Le clan Reed : leurs contrats."); }
            }
            var bureau = fox ? null : ContratFox.LieuDuBureau();
            if (bureau) Ajouter(bureau, "Villa des Fox", Genre.Clans, Picto.Drapeau, "Le clan Fox : leurs contrats.");
            var chefReed = reed ? null : VolReed.Chef;
            if (chefReed) Ajouter(chefReed, "Ranch des Reed", Genre.Clans, Picto.Drapeau, "Le clan Reed : leurs contrats.");
            // l'ordre : celui qui garde son étiquette quand deux se chevauchent (tes commerces et les commerces utiles d'abord)
            lieux.Sort((a, b) => Priorite(a.genre).CompareTo(Priorite(b.genre)));
        }

        static int Priorite(Genre g) => g switch
        {
            Genre.AToi => 0, Genre.Famille => 1, Genre.VendreBetes => 2, Genre.AcheterBetes => 3, Genre.Nourriture => 4, Genre.Banque => 5,
            Genre.Terrains => 6, Genre.Materiel => 7, Genre.Clans => 8, _ => 9,
        };

        // Ce qu'on y fait (la fiche) : pour un commerce achetable, ce qui change (la caisse, le prix pour lui).
        static string Description(Lieu l)
        {
            if (l.source is CommerceAVendre c)
            {
                if (c.Achete)
                    return c.Caisse ? string.Format(Langue.T("Ton commerce. Dans la caisse : {0} $"), Dette.Montant(Mathf.FloorToInt(c.Caisse.Argent))) : Langue.T("Ton commerce.");
                return c.localVide
                    ? string.Format(Langue.T("Un local à louer à l'agence des Fox : à partir de {0} $ pour toi. Tu choisis ce qu'il devient."), Dette.Montant(c.Prix(Joueur.Actuel)))
                    : string.Format(Langue.T("À vendre par l'agence des Fox : {0} $ pour toi."), Dette.Montant(c.Prix(Joueur.Actuel)));
            }
            if (l.source is TerrainAVendre t)
            {
                string taille = $"{t.taille.x:0} × {t.taille.y:0} m";
                if (t.Achete) return string.Format(Langue.T("Ton terrain ({0})."), taille);
                var r = ReglagesRanch.Charges;
                int prix = r ? r.PrixTerrainFox(t.PrixDeBase(r), StatutSocial.ValeurDe(Joueur.Actuel, Clan.Fox)) : t.PrixDeBase(null);
                return prix < 0 ? string.Format(Langue.T("Terrain de {0} : les Fox refusent de te le vendre."), taille)
                    : string.Format(Langue.T("Terrain de {0}, à l'agence des Fox : {1} $ pour toi."), taille, Dette.Montant(prix));
            }
            if (l.source is ZoneRanch z)
                return string.Format(Langue.T("Ta propriété ({0})."), $"{z.Taille.x:0} × {z.Taille.y:0} m");
            return Langue.T(l.description);
        }

        // TOUTE LA CARTE (Benjamin, 2026-12-02, 2e fois : « la carte, c'est TOUT : la colline en haut à gauche, le désert ; arrête de me
        // faire le centre-ville » ; 1er essai : seuls les repères ACTIFS comptaient, la colline des Fox sortait du cadre, et avec elle ses
        // terrains). L'union de tout ce qu'on connaît, objets inactifs compris : les lieux nommés (RepereCarte) et les territoires des clans
        // plus 200 m (comme la photo vue du ciel validée : x −750 à 452, z −890 à 420), la zone de l'agence des Fox (validée, collines du nord
        // et désert compris), chaque terrain à vendre, chaque propriété, chaque lieu montré, plus 80 m. Sans rien : les terrains.
        // (le calcul est commun avec la carte illustrée et la photo vue du ciel : ZoneDuMonde)
        public static Rect ZoneDuJeu(List<Lieu> lieux)
        {
            var points = new List<Vector3>();
            if (lieux != null) foreach (var l in lieux) points.Add(l.position);
            if (ZoneDuMonde.Calculer(200f, false, out var zone, points, ZoneDuMonde.MargeTerrains)) return zone;
            return ZoneDuMonde.Terrains(out zone) ? zone : new Rect(-500f, -500f, 1000f, 1000f);
        }

        // ───── la page ─────

        const float ZoomMax = 0.35f;   // mètres par pixel au plus près
        const float Badge = 38f, BadgeSurvole = 46f;
        static readonly Color HorsCarte = new Color(0.62f, 0.72f, 0.50f, 1f);   // (le bord de la carte illustrée)
        static readonly Color FondEtiquette = new Color(0.08f, 0.08f, 0.09f, 0.82f), FondFiche = new Color(0.09f, 0.1f, 0.11f, 0.95f);
        static readonly Color Gris = new Color(1f, 1f, 1f, 0.6f), Vert = new Color(0.3f, 0.72f, 0.42f, 1f), Rouge = new Color(0.78f, 0.3f, 0.27f, 1f);

        class Marque
        {
            public RectTransform badge, etiquette;
            public Image fond, ombre, picto;
            public Sprite sprite;
            public TextMeshProUGUI nom;
        }

        RectTransform page, vue, plan, marques, etiquettes, calqueParcelles, calquePanneaux;

        // ───── les TERRAINS en parcelles (Benjamin : « quand un terrain peut être acheté, il faut qu'il soit visible sur la map, pour voir
        // sa taille ») : à vendre, fond bleu-vert et bordure pointillée ; à toi, fond et bordure orange ; un piquet blanc à chaque coin ─────
        class Parcelle { public Rect monde; public RectTransform rt; }
        readonly List<Parcelle> parcelles = new List<Parcelle>();

        // ───── les PANNEAUX des lieux (les repères de la carte) : un petit panneau vert sur son poteau ; Beckwood sur une banderole rouge ─────
        class Panneau { public Vector3 position; public RectTransform rt; public Vector2 taille; public bool banderole; }
        readonly List<Panneau> panneaux = new List<Panneau>();
        static readonly Color VertPanneau = new Color(0.184f, 0.478f, 0.227f), RougeBanderole = new Color(0.847f, 0.149f, 0.184f);

        // Un repère montré sur la carte : pas celui des Hill (2026-12-04 : rien n'est construit à leur repère, dans le désert).
        static bool RepereMontre(RepereCarte r) => r && r.nom != "Clan des Hill";

        // le nom écrit sur la carte d'un repère (les clans : le nom de leur lieu)
        static string NomDuLieu(string repere) => repere switch
        {
            "Clan des Fox" => "Villa des Fox", "Clan des Hill" => "Domaine des Hill", "Clan des Reed" => "Ranch des Reed", _ => repere,
        };

        void RemplirParcelles()
        {
            foreach (var p in parcelles) if (p.rt) Destroy(p.rt.gameObject);
            parcelles.Clear();
            var tesZones = ZoneRanch.DuJoueurToutes();
            foreach (var z in tesZones)
                if (z) Ajouter(new Rect(z.transform.position.x - z.Taille.x / 2f, z.transform.position.z - z.Taille.y / 2f, z.Taille.x, z.Taille.y), true);
            foreach (var t in TerrainAVendre.Tous)
            {
                if (!t) continue;
                bool dejaVu = false;
                foreach (var z in tesZones) if (z && z.Contient(t.Centre)) dejaVu = true;
                if (t.Achete && dejaVu) continue;
                Ajouter(new Rect(t.Centre.x - t.taille.x / 2f, t.Centre.z - t.taille.y / 2f, t.taille.x, t.taille.y), t.Achete);
            }

            void Ajouter(Rect monde, bool aToi)
            {
                var c = aToi ? CouleurDe(Genre.AToi) : CouleurDe(Genre.AVendre);
                var fondP = FabriqueUI.Panneau(calqueParcelles, aToi ? "Parcelle à toi" : "Parcelle à vendre", new Color(c.r, c.g, c.b, 0.22f));
                var rt = fondP.rectTransform;
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
                // les bords : blanc dessous, la couleur dessus (en pointillés : à vendre)
                Bord(rt, Color.white, 5f, false);
                Bord(rt, c, 3f, !aToi);
                foreach (var coin in new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) })
                {
                    var piquet = FabriqueUI.Panneau(rt, "Piquet", Color.white);
                    piquet.rectTransform.anchorMin = piquet.rectTransform.anchorMax = coin;
                    piquet.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                    piquet.rectTransform.sizeDelta = new Vector2(7f, 7f);
                    piquet.rectTransform.anchoredPosition = Vector2.zero;
                }
                parcelles.Add(new Parcelle { monde = monde, rt = rt });
            }
        }

        // Les quatre bords d'une parcelle (épaisseur fixe à l'écran, quelle que soit sa taille) ; en pointillés : un motif répété.
        static void Bord(RectTransform parent, Color c, float epaisseur, bool pointilles)
        {
            for (int k = 0; k < 4; k++)
            {
                bool horizontal = k < 2;
                var b = FabriqueUI.Panneau(parent, "Bord", c);
                var r = b.rectTransform;
                r.anchorMin = horizontal ? new Vector2(0f, k) : new Vector2(k - 2, 0f);
                r.anchorMax = horizontal ? new Vector2(1f, k) : new Vector2(k - 2, 1f);
                r.pivot = new Vector2(0.5f, 0.5f);
                r.sizeDelta = horizontal ? new Vector2(0f, epaisseur) : new Vector2(epaisseur, 0f);
                r.anchoredPosition = Vector2.zero;
                if (pointilles) { b.sprite = Pointille(horizontal); b.type = Image.Type.Tiled; }
            }
        }

        static Sprite pointilleH, pointilleV;
        static Sprite Pointille(bool horizontal)
        {
            ref var s = ref (horizontal ? ref pointilleH : ref pointilleV);
            if (s) return s;
            int l = horizontal ? 16 : 4, h = horizontal ? 4 : 16;
            var t = new Texture2D(l, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat, name = "Pointillé" };
            var px = new Color32[l * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < l; x++) px[y * l + x] = (horizontal ? x : y) < 10 ? new Color32(255, 255, 255, 255) : new Color32(255, 255, 255, 0);
            t.SetPixels32(px);
            t.Apply(false);
            return s = Sprite.Create(t, new Rect(0, 0, l, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }

        void RemplirPanneaux()
        {
            foreach (var p in panneaux) if (p.rt) Destroy(p.rt.gameObject);
            panneaux.Clear();
            foreach (var r in Object.FindObjectsByType<RepereCarte>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!r || string.IsNullOrEmpty(r.nom) || !RepereMontre(r)) continue;
                string nom = NomDuLieu(r.nom);
                bool banderole = nom == "Beckwood";
                var racine = FabriqueUI.Rect("Panneau " + nom, calquePanneaux);
                racine.anchorMin = racine.anchorMax = new Vector2(0.5f, 0.5f);
                racine.pivot = new Vector2(0.5f, banderole ? 0.5f : 0f);
                var texte = FabriqueUI.Texte(racine, "Nom", nom, banderole ? 22 : 13, TextAnchor.MiddleCenter, Color.white);   // (traduit, puis en capitales)
                texte.fontStyle |= FontStyles.UpperCase;
                texte.font = banderole ? StyleRanch.Titre : StyleRanch.Grasse;
                texte.characterSpacing = banderole ? 6f : 3f;
                texte.textWrappingMode = TextWrappingModes.NoWrap;
                float l = Mathf.Ceil(texte.preferredWidth + (banderole ? 40f : 14f)), h = banderole ? 36f : 21f, poteau = banderole ? 0f : 10f;
                racine.sizeDelta = new Vector2(l, h + poteau);
                if (!banderole)
                {
                    var p = FabriqueUI.Panneau(racine, "Poteau", new Color(0.43f, 0.38f, 0.32f));
                    p.rectTransform.anchorMin = p.rectTransform.anchorMax = p.rectTransform.pivot = new Vector2(0.5f, 0f);
                    p.rectTransform.sizeDelta = new Vector2(2.5f, poteau + 2f);
                    p.rectTransform.anchoredPosition = Vector2.zero;
                }
                // le bord clair (panneau) ou l'ombre (banderole), puis le panneau, puis le texte
                var bord = FabriqueUI.Panneau(racine, "Bord", banderole ? new Color(0.56f, 0.08f, 0.09f) : new Color(0.91f, 0.95f, 0.87f));
                bord.rectTransform.anchorMin = bord.rectTransform.anchorMax = bord.rectTransform.pivot = new Vector2(0.5f, 1f);
                bord.rectTransform.sizeDelta = new Vector2(l, h);
                bord.rectTransform.anchoredPosition = banderole ? new Vector2(0f, -3f) : Vector2.zero;
                var plaque = FabriqueUI.Panneau(racine, "Plaque", banderole ? RougeBanderole : VertPanneau);
                plaque.rectTransform.anchorMin = plaque.rectTransform.anchorMax = plaque.rectTransform.pivot = new Vector2(0.5f, 1f);
                plaque.rectTransform.sizeDelta = banderole ? new Vector2(l, h) : new Vector2(l - 3f, h - 3f);
                plaque.rectTransform.anchoredPosition = banderole ? Vector2.zero : new Vector2(0f, -1.5f);
                texte.rectTransform.SetAsLastSibling();
                texte.rectTransform.anchorMin = texte.rectTransform.anchorMax = texte.rectTransform.pivot = new Vector2(0.5f, 1f);
                texte.rectTransform.sizeDelta = new Vector2(l, h);
                texte.rectTransform.anchoredPosition = Vector2.zero;
                panneaux.Add(new Panneau { position = r.transform.position, rt = racine, taille = racine.sizeDelta, banderole = banderole });
            }
        }

        // ───── un pictogramme CENTRÉ dans son rond (Benjamin : « les icônes ne sont pas au centre ») : sa vraie place dans son image, mesurée
        // une fois (décalage et agrandissement) ─────
        static readonly Dictionary<Sprite, Vector3> cadrages = new Dictionary<Sprite, Vector3>();
        static Vector3 Cadrage(Sprite s)
        {
            if (!s) return new Vector3(0f, 0f, 1f);
            if (cadrages.TryGetValue(s, out var c)) return c;
            c = new Vector3(0f, 0f, 1f);
            try
            {
                var r = s.rect;
                int w = (int)r.width, h = (int)r.height;
                var px = s.texture.GetPixels((int)r.x, (int)r.y, w, h);
                int x0 = w, y0 = h, x1 = -1, y1 = -1;
                for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (px[y * w + x].a > 0.2f) { x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x); y0 = Mathf.Min(y0, y); y1 = Mathf.Max(y1, y); }
                if (x1 >= 0)
                {
                    float cx = (x0 + x1 + 1) / 2f, cy = (y0 + y1 + 1) / 2f, cote = Mathf.Max(x1 - x0 + 1, y1 - y0 + 1);
                    c = new Vector3((w / 2f - cx) / w, (h / 2f - cy) / h, Mathf.Clamp(Mathf.Max(w, h) / cote, 1f, 1.6f));
                }
            }
            catch (System.Exception) { }   // (une image non lisible : telle quelle)
            cadrages[s] = c;
            return c;
        }

        // Place un pictogramme dans son rond : centré d'après sa vraie forme, à la taille « cote ».
        static void Cadrer(Image picto, Sprite s, float cote)
        {
            picto.sprite = s;
            var c = Cadrage(s);
            var r = picto.rectTransform;
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f);
            float taille = cote * c.z;
            r.sizeDelta = new Vector2(taille, taille);
            r.anchoredPosition = new Vector2(c.x * taille, c.y * taille);
        }
        RawImage fond;
        RectTransform john, cercleRepere;
        readonly List<Lieu> lieux = new List<Lieu>();
        readonly List<Marque> marquesLieux = new List<Marque>();
        readonly List<Rect> pris = new List<Rect>();
        Rect zoneTexture, zoneJeu;
        Vector2 centre;          // le centre de la vue (x, z du monde)
        float metresParPixel = 1f;
        bool glisse, appuye;
        Vector2 sourisAppui, sourisAvant;
        int survole = -1, choisi = -1;

        // la fiche du lieu choisi
        RectTransform fiche;
        Image ficheBadge, fichePicto, boutonFond;
        TextMeshProUGUI ficheGenre, ficheNom, ficheTexte, ficheDistance, boutonTexte;

        public void Construire(RectTransform p)
        {
            page = p;
            var cadre = FabriqueUI.Panneau(page, "Vue", HorsCarte);
            vue = cadre.rectTransform;
            FabriqueUI.Etirer(vue);
            vue.gameObject.AddComponent<RectMask2D>();
            plan = FabriqueUI.Rect("Plan", vue);
            plan.anchorMin = plan.anchorMax = plan.pivot = new Vector2(0.5f, 0.5f);
            fond = plan.gameObject.AddComponent<RawImage>();
            fond.raycastTarget = false;
            // (la maquette validée) les terrains en parcelles, puis les panneaux des lieux, sous les badges
            calqueParcelles = FabriqueUI.Rect("Parcelles", vue);
            FabriqueUI.Etirer(calqueParcelles);
            calquePanneaux = FabriqueUI.Rect("Panneaux", vue);
            FabriqueUI.Etirer(calquePanneaux);
            marques = FabriqueUI.Rect("Marques", vue);
            FabriqueUI.Etirer(marques);
            // les étiquettes au-dessus de TOUS les badges (1er essai : celle d'un lieu passait sous le badge du voisin)
            etiquettes = FabriqueUI.Rect("Étiquettes", vue);
            FabriqueUI.Etirer(etiquettes);
            ConstruireFiche();
        }

        void ConstruireFiche()
        {
            const float l = 470f, h = 170f;
            var f = FabriqueUI.Panneau(vue, "Fiche", Color.white);
            StyleRanch.PoserRelief(f, l, h, 18f, new Color(0.15f, 0.16f, 0.18f), FondFiche, new Color(0f, 0f, 0f, 0.9f), 0.12f);
            f.raycastTarget = true;
            fiche = f.rectTransform;
            FabriqueUI.Placer(fiche, new Vector2(0f, 0f), new Vector2(18f, 18f), new Vector2(l, h));
            ficheBadge = FabriqueUI.Panneau(fiche, "Badge", Color.white);
            ficheBadge.sprite = StyleRanch.Relief(84f, 84f, 42f, Color.white, new Color(0.86f, 0.86f, 0.86f), new Color(1f, 1f, 1f, 1f), 0.2f);
            FabriqueUI.Placer(ficheBadge.rectTransform, new Vector2(0f, 1f), new Vector2(20f, -20f), new Vector2(84f, 84f));
            fichePicto = FabriqueUI.Panneau(ficheBadge.transform, "Picto", Color.white);
            fichePicto.preserveAspect = true;
            FabriqueUI.Placer(fichePicto.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(54f, 54f));

            ficheGenre = FabriqueUI.Texte(fiche, "Genre", "", 15, TextAnchor.UpperLeft, Color.white);
            ficheGenre.font = StyleRanch.Grasse;
            ficheGenre.characterSpacing = 3f;
            FabriqueUI.Placer(ficheGenre.rectTransform, new Vector2(0f, 1f), new Vector2(122f, -18f), new Vector2(l - 140f, 20f));
            ficheNom = FabriqueUI.Texte(fiche, "Nom", "", 26, TextAnchor.UpperLeft, Color.white);
            ficheNom.font = StyleRanch.Titre;
            ficheNom.textWrappingMode = TextWrappingModes.NoWrap;
            ficheNom.overflowMode = TextOverflowModes.Ellipsis;
            FabriqueUI.Placer(ficheNom.rectTransform, new Vector2(0f, 1f), new Vector2(122f, -38f), new Vector2(l - 140f, 34f));
            ficheTexte = FabriqueUI.Texte(fiche, "Texte", "", 18, TextAnchor.UpperLeft, new Color(1f, 1f, 1f, 0.85f));
            ficheTexte.font = StyleRanch.Courante;
            FabriqueUI.Placer(ficheTexte.rectTransform, new Vector2(0f, 1f), new Vector2(122f, -76f), new Vector2(l - 140f, 46f));
            ficheDistance = FabriqueUI.Texte(fiche, "Distance", "", 18, TextAnchor.MiddleLeft, Gris);
            ficheDistance.font = StyleRanch.Moyenne;
            FabriqueUI.Placer(ficheDistance.rectTransform, new Vector2(0f, 0f), new Vector2(122f, 16f), new Vector2(150f, 40f));

            var bouton = FabriqueUI.Panneau(fiche, "Y aller", Color.white);
            bouton.sprite = StyleRanch.Relief(190f, 44f, 12f, Color.white, new Color(0.86f, 0.86f, 0.86f), new Color(0f, 0f, 0f, 0.5f), 0.25f);
            bouton.raycastTarget = true;
            boutonFond = bouton;
            FabriqueUI.Placer(bouton.rectTransform, new Vector2(1f, 0f), new Vector2(-18f, 16f), new Vector2(190f, 44f));
            boutonTexte = FabriqueUI.Texte(bouton.transform, "Texte", "", 19, TextAnchor.MiddleCenter, Color.white);
            boutonTexte.font = StyleRanch.Grasse;
            FabriqueUI.Etirer(boutonTexte.rectTransform);
            var b = bouton.gameObject.AddComponent<Button>();
            b.targetGraphic = bouton;
            SonsInterface.Brancher(b);
            b.onClick.AddListener(BasculerRepere);
            fiche.gameObject.SetActive(false);
        }

        void BasculerRepere()
        {
            if (choisi < 0 || choisi >= lieux.Count) return;
            var l = lieux[choisi];
            if (EstLeRepere(l)) Enlever(); else Poser(l);
        }

        // Ouverte : les commerces de la scène, toute la carte, aucune fiche.
        public void Ouvrir()
        {
            Lister(lieux);
            zoneJeu = ZoneDuJeu(lieux);
            Debug.Log($"Ranch : carte du téléphone : toute la carte x {zoneJeu.xMin:0} à {zoneJeu.xMax:0}, z {zoneJeu.yMin:0} à {zoneJeu.yMax:0} ; {lieux.Count} lieux " +
                      $"(à toi {lieux.FindAll(l => l.genre == Genre.AToi).Count}, à vendre {lieux.FindAll(l => l.genre == Genre.AVendre).Count}, dont terrains {lieux.FindAll(l => l.source is TerrainAVendre).Count}).");
            choisi = -1;
            ChoisirTexture();
            RemplirParcelles();
            RemplirPanneaux();
            RemplirMarques();
            ToutVoir();
        }

        void ChoisirTexture()
        {
            var agence = FindAnyObjectByType<MenuAgenceFox>(FindObjectsInactive.Include);
            bool couvre(Rect z) => z.width > 0f && z.xMin <= zoneJeu.xMin + 1f && z.yMin <= zoneJeu.yMin + 1f && z.xMax >= zoneJeu.xMax - 1f && z.yMax >= zoneJeu.yMax - 1f;
            // (2026-12-02) d'abord la carte ILLUSTRÉE (le style validé), dessinée une fois par l'outil ; même si elle ne couvre pas tout (le reste
            // prend la couleur des bords)
            var r = ReglagesRanch.Charges;
            if (r && r.carteIllustree && r.zoneCarteIllustree.width > 0f) { fond.texture = r.carteIllustree; zoneTexture = r.zoneCarteIllustree; }
            else if (agence && agence.CarteDAvance && couvre(agence.ZoneDAvance)) { fond.texture = agence.CarteDAvance; zoneTexture = agence.ZoneDAvance; }
            else if (CarteDessinee.Prete && couvre(CarteDessinee.Zone)) { fond.texture = CarteDessinee.Texture; zoneTexture = CarteDessinee.Zone; }
            else
            {
                // dessinée maintenant, pour toute la carte jouée (carrée) ; elle apparaît au fur et à mesure
                float cote = Mathf.Max(zoneJeu.width, zoneJeu.height);
                zoneTexture = new Rect(zoneJeu.center.x - cote / 2f, zoneJeu.center.y - cote / 2f, cote, cote);
                if (!CarteDessinee.EnCours) StartCoroutine(CarteDessinee.Dessiner(zoneTexture));
                fond.texture = CarteDessinee.Texture;
            }
            fond.color = fond.texture ? Color.white : HorsCarte;
        }

        float ZoomToutVoir()
        {
            var taille = vue.rect.size;
            if (taille.x < 1f || taille.y < 1f) return 1f;
            return Mathf.Max(zoneJeu.width / taille.x, zoneJeu.height / taille.y);
        }

        void ToutVoir()
        {
            metresParPixel = ZoomToutVoir();
            centre = zoneJeu.center;
            Borner();
        }

        // La vue reste sur la carte jouée.
        void Borner()
        {
            metresParPixel = Mathf.Clamp(metresParPixel, ZoomMax, Mathf.Max(ZoomMax, ZoomToutVoir()));
            var demi = vue.rect.size * metresParPixel / 2f;
            centre.x = demi.x * 2f >= zoneJeu.width ? zoneJeu.center.x : Mathf.Clamp(centre.x, zoneJeu.xMin + demi.x, zoneJeu.xMax - demi.x);
            centre.y = demi.y * 2f >= zoneJeu.height ? zoneJeu.center.y : Mathf.Clamp(centre.y, zoneJeu.yMin + demi.y, zoneJeu.yMax - demi.y);
        }

        Vector2 VersVue(Vector3 p) => new Vector2(p.x - centre.x, p.z - centre.y) / metresParPixel;
        Vector2 VersMonde(Vector2 v) => centre + v * metresParPixel;

        static Sprite Disque(float d, Color bord) => StyleRanch.Relief(d, d, d / 2f, Color.white, new Color(0.86f, 0.86f, 0.86f), bord, 0.22f);

        void RemplirMarques()
        {
            foreach (var m in marquesLieux)
            {
                if (m.badge) Destroy(m.badge.gameObject);
                if (m.etiquette) Destroy(m.etiquette.gameObject);
            }
            marquesLieux.Clear();
            if (!cercleRepere)
            {
                var anneau = FabriqueUI.Panneau(marques, "Repère", Color.white);
                anneau.sprite = StyleRanch.Relief(64f, 64f, 32f, Color.white, Color.white, Color.white, 0f);
                cercleRepere = anneau.rectTransform;
                cercleRepere.anchorMin = cercleRepere.anchorMax = cercleRepere.pivot = new Vector2(0.5f, 0.5f);
                cercleRepere.sizeDelta = new Vector2(62f, 62f);
                var trou = FabriqueUI.Panneau(cercleRepere, "Trou", new Color(1f, 0.55f, 0.1f, 0.35f));
                trou.sprite = StyleRanch.Relief(52f, 52f, 26f, Color.white, Color.white, Color.white, 0f);
                FabriqueUI.Placer(trou.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(52f, 52f));
            }
            cercleRepere.SetAsFirstSibling();
            foreach (var l in lieux)
            {
                var m = new Marque();
                // l'ombre, le disque blanc (le bord), le disque de couleur, le pictogramme
                var ombre = FabriqueUI.Panneau(marques, l.nom, new Color(0f, 0f, 0f, 0.35f));
                ombre.sprite = StyleRanch.Relief(64f, 64f, 32f, Color.white, Color.white, Color.white, 0f);
                m.badge = ombre.rectTransform;
                m.ombre = ombre;
                m.badge.anchorMin = m.badge.anchorMax = m.badge.pivot = new Vector2(0.5f, 0.5f);
                m.badge.sizeDelta = new Vector2(Badge, Badge);
                var blanc = FabriqueUI.Panneau(m.badge, "Bord", Color.white);
                blanc.sprite = StyleRanch.Relief(64f, 64f, 32f, Color.white, Color.white, Color.white, 0f);
                Etirer(blanc.rectTransform, 2f, -1f);
                m.fond = FabriqueUI.Panneau(blanc.rectTransform, "Couleur", CouleurDe(l.genre));
                m.fond.sprite = Disque(64f, new Color(0f, 0f, 0f, 0.25f));
                Etirer(m.fond.rectTransform, 3f, 0f);
                m.picto = FabriqueUI.Panneau(m.fond.rectTransform, "Picto", Color.white);
                m.picto.preserveAspect = true;
                m.sprite = SpriteDe(l.picto);
                Cadrer(m.picto, m.sprite, Badge * 0.62f);
                // l'étiquette : son nom, sur un fond sombre arrondi (placée à côté du badge, là où il y a de la place : MettreAJour)
                var etiquette = FabriqueUI.Panneau(etiquettes, "Étiquette " + l.nom, Color.white);
                m.etiquette = etiquette.rectTransform;
                m.etiquette.anchorMin = m.etiquette.anchorMax = m.etiquette.pivot = new Vector2(0.5f, 0.5f);
                m.nom = FabriqueUI.Texte(m.etiquette, "Nom", l.nom, 17, TextAnchor.MiddleCenter, Color.white);
                m.nom.font = StyleRanch.Grasse;
                m.nom.textWrappingMode = TextWrappingModes.NoWrap;
                FabriqueUI.Etirer(m.nom.rectTransform);
                float largeur = Mathf.Ceil(Mathf.Min(300f, m.nom.preferredWidth + 20f));
                m.etiquette.sizeDelta = new Vector2(largeur, 26f);
                // (2026-12-09) étirée : une texture pour toutes les étiquettes, plus une par largeur de nom (saccade à l'ouverture de la carte)
                StyleRanch.PoserRelief(etiquette, largeur, 26f, 13f, Color.white, Color.white, Color.white, 0f);
                etiquette.color = FondEtiquette;
                marquesLieux.Add(m);
            }
            // John : seulement sa flèche (Benjamin : « pas forcément le cercle autour ») : la flèche blanche un peu plus grande dessous, la
            // bleue dessus (un liseré blanc), centrées
            if (!john)
            {
                john = FabriqueUI.Rect("John", marques);
                john.anchorMin = john.anchorMax = john.pivot = new Vector2(0.5f, 0.5f);
                john.sizeDelta = new Vector2(30f, 30f);
                var blanche = FabriqueUI.Panneau(john, "Liseré", Color.white);
                blanche.preserveAspect = true;
                Cadrer(blanche, IconesBoucher.Fleche(), 32f);
                var bleue = FabriqueUI.Panneau(john, "Flèche", new Color(0.18f, 0.47f, 0.91f));
                bleue.preserveAspect = true;
                Cadrer(bleue, IconesBoucher.Fleche(), 23f);
            }
            john.SetAsLastSibling();
            fiche.SetAsLastSibling();
        }

        static void Etirer(RectTransform r, float marge, float descente)
        {
            FabriqueUI.Etirer(r, marge);
            r.anchoredPosition = new Vector2(0f, descente);
        }

        // Chaque image, la page ouverte : la souris (glisser, molette, clic), le plan, les badges et leurs étiquettes, John, le repère, la fiche.
        public void MettreAJour()
        {
            if (!fond.texture && CarteDessinee.Texture && !(ReglagesRanch.Charges && ReglagesRanch.Charges.carteIllustree)) { fond.texture = CarteDessinee.Texture; fond.color = Color.white; }
            Souris();
            Borner();

            plan.sizeDelta = zoneTexture.size / metresParPixel;
            plan.anchoredPosition = VersVue(new Vector3(zoneTexture.center.x, 0f, zoneTexture.center.y));

            // 1. les badges (plus petits vue de loin) ; leurs places sont prises d'abord : aucune étiquette ne cache un badge
            var demi = vue.rect.size / 2f;
            float loin = ZoomToutVoir();
            float pres = Mathf.InverseLerp(loin, Mathf.Max(ZoomMax, loin * 0.3f), metresParPixel);
            float normal = Mathf.Lerp(Badge * 0.8f, Badge, pres);
            pris.Clear();
            for (int i = 0; i < marquesLieux.Count && i < lieux.Count; i++)
            {
                var m = marquesLieux[i];
                var v = VersVue(lieux[i].position);
                bool dedans = Mathf.Abs(v.x) < demi.x + 30f && Mathf.Abs(v.y) < demi.y + 30f;
                if (m.badge.gameObject.activeSelf != dedans) m.badge.gameObject.SetActive(dedans);
                if (!dedans) { if (m.etiquette.gameObject.activeSelf) m.etiquette.gameObject.SetActive(false); continue; }
                bool enAvant = i == survole || i == choisi;
                m.badge.anchoredPosition = v;
                float cote = enAvant ? BadgeSurvole : normal;
                var avant = m.badge.sizeDelta;
                m.badge.sizeDelta = Vector2.MoveTowards(avant, new Vector2(cote, cote), 200f * Time.unscaledDeltaTime);
                if (m.badge.sizeDelta != avant) Cadrer(m.picto, m.sprite, m.badge.sizeDelta.x * 0.62f);
                if (enAvant) m.badge.SetAsLastSibling();
                pris.Add(new Rect(v.x - cote / 2f, v.y - cote / 2f, cote, cote));
            }
            // 2. les étiquettes : la survolée et la choisie d'abord, puis par importance ; chacune au-dessus de son badge, sinon dessous, à
            // droite, à gauche ; nulle part sans chevaucher : cachée (elle revient en zoomant)
            for (int passe = 0; passe < 2; passe++)
                for (int i = 0; i < marquesLieux.Count && i < lieux.Count; i++)
                {
                    var m = marquesLieux[i];
                    if (!m.badge.gameObject.activeSelf) continue;
                    bool enAvant = i == survole || i == choisi;
                    if ((passe == 0) != enAvant) continue;
                    var v = m.badge.anchoredPosition;
                    float r = m.badge.sizeDelta.x / 2f;
                    var t = m.etiquette.sizeDelta;
                    var places = new[]
                    {
                        new Vector2(v.x, v.y + r + 3f + t.y / 2f), new Vector2(v.x, v.y - r - 3f - t.y / 2f),
                        new Vector2(v.x + r + 4f + t.x / 2f, v.y), new Vector2(v.x - r - 4f - t.x / 2f, v.y),
                    };
                    bool libre = false;
                    Vector2 choisie = places[0];
                    foreach (var p in places)
                    {
                        var rect = new Rect(p.x - t.x / 2f, p.y - t.y / 2f, t.x, t.y);
                        bool ok = true;
                        foreach (var q in pris)
                        {
                            if (q.Overlaps(rect) && !(q.center == v)) { ok = false; break; }
                        }
                        if (!ok) continue;
                        libre = true;
                        choisie = p;
                        pris.Add(rect);
                        break;
                    }
                    if (!libre && enAvant) { libre = true; choisie = places[0]; }   // la survolée : toujours, au-dessus
                    if (m.etiquette.gameObject.activeSelf != libre) m.etiquette.gameObject.SetActive(libre);
                    if (libre) m.etiquette.anchoredPosition = choisie;
                    if (enAvant) m.etiquette.SetAsLastSibling();
                }
            // 3. les parcelles : à leur taille (elles suivent le zoom)
            foreach (var p in parcelles)
            {
                p.rt.anchoredPosition = VersVue(new Vector3(p.monde.center.x, 0f, p.monde.center.y));
                p.rt.sizeDelta = p.monde.size / metresParPixel;
            }
            // 4. les panneaux des lieux : là où ils ne cachent ni un badge, ni une étiquette, ni un autre panneau (sinon ils reviennent en
            // zoomant) ; la banderole de Beckwood d'abord
            for (int passe = 0; passe < 2; passe++)
                foreach (var p in panneaux)
                {
                    if (p.banderole != (passe == 0)) continue;
                    var v = VersVue(p.position);
                    var t = p.taille;
                    var rect = p.banderole ? new Rect(v.x - t.x / 2f, v.y - t.y / 2f, t.x, t.y) : new Rect(v.x - t.x / 2f, v.y, t.x, t.y);
                    bool voir = Mathf.Abs(v.x) < demi.x + t.x && Mathf.Abs(v.y) < demi.y + t.y;
                    if (voir) foreach (var q in pris) if (q.Overlaps(rect)) { voir = false; break; }
                    if (p.rt.gameObject.activeSelf != voir) p.rt.gameObject.SetActive(voir);
                    if (!voir) continue;
                    p.rt.anchoredPosition = v;
                    pris.Add(rect);
                }
            if (john)
            {
                var j = Joueur.Actuel;
                john.gameObject.SetActive(j);
                if (j)
                {
                    john.anchoredPosition = VersVue(j.transform.position);
                    var cam = Camera.main;
                    float cap = cam ? cam.transform.eulerAngles.y : j.transform.eulerAngles.y;
                    john.localRotation = Quaternion.Euler(0f, 0f, -cap);
                }
                john.SetAsLastSibling();
            }
            if (cercleRepere)
            {
                cercleRepere.gameObject.SetActive(ARepere);
                if (ARepere) cercleRepere.anchoredPosition = VersVue(Repere);
            }
            MettreAJourFiche();
        }

        void MettreAJourFiche()
        {
            bool montre = choisi >= 0 && choisi < lieux.Count;
            if (fiche.gameObject.activeSelf != montre) fiche.gameObject.SetActive(montre);
            if (!montre) return;
            fiche.SetAsLastSibling();
            var l = lieux[choisi];
            var couleur = CouleurDe(l.genre);
            ficheBadge.color = couleur;
            if (fichePicto.sprite != SpriteDe(l.picto)) Cadrer(fichePicto, SpriteDe(l.picto), 50f);
            Ecrire(ficheGenre, Langue.T(NomDe(l.genre)).ToUpperInvariant());
            ficheGenre.color = Color.Lerp(couleur, Color.white, 0.35f);
            Ecrire(ficheNom, Langue.T(l.nom));
            Ecrire(ficheTexte, Description(l));
            var j = Joueur.Actuel;
            if (j)
            {
                var d = l.position - j.transform.position;
                d.y = 0f;
                int m = Mathf.RoundToInt(d.magnitude);
                Ecrire(ficheDistance, m >= 1000 ? $"{m / 1000f:0.0} km" : $"{m} m");
            }
            else Ecrire(ficheDistance, "");
            bool repere = EstLeRepere(l);
            boutonFond.color = repere ? Rouge : Vert;
            Ecrire(boutonTexte, Langue.T(repere ? "Enlever le repère" : "Y aller"));
        }

        static void Ecrire(TMP_Text t, string texte) { if (t.text != texte) t.text = texte; }

        // Glisser (clic gauche maintenu) déplace ; la molette zoome autour de la souris ; un clic sans glisser sur un badge ouvre sa fiche,
        // ailleurs sur la carte la ferme. La fiche elle-même garde ses clics (son bouton).
        void Souris()
        {
            var souris = Mouse.current;
            survole = -1;
            if (souris == null) return;
            Vector2 ecran = souris.position.ReadValue();
            bool surFiche = fiche.gameObject.activeSelf && RectTransformUtility.RectangleContainsScreenPoint(fiche, ecran, null);
            bool dansVue = !surFiche && RectTransformUtility.RectangleContainsScreenPoint(vue, ecran, null);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(vue, ecran, null, out var local);
            local -= (Vector2.one * 0.5f - vue.pivot) * vue.rect.size;

            if (dansVue)
            {
                float meilleur = (Badge * 0.65f) * (Badge * 0.65f);
                for (int i = 0; i < marquesLieux.Count && i < lieux.Count; i++)
                {
                    if (!marquesLieux[i].badge.gameObject.activeSelf) continue;
                    float d = (marquesLieux[i].badge.anchoredPosition - local).sqrMagnitude;
                    if (d < meilleur) { meilleur = d; survole = i; }
                }
            }

            float molette = dansVue ? souris.scroll.ReadValue().y : 0f;
            if (Mathf.Abs(molette) > 0.01f)
            {
                var avant = VersMonde(local);
                metresParPixel *= Mathf.Pow(0.85f, Mathf.Sign(molette));
                Borner();
                centre += avant - VersMonde(local);
            }

            if (souris.leftButton.wasPressedThisFrame && dansVue) { appuye = true; glisse = false; sourisAppui = sourisAvant = ecran; }
            if (appuye && souris.leftButton.isPressed)
            {
                if (!glisse && (ecran - sourisAppui).sqrMagnitude > 6f * 6f) glisse = true;
                if (glisse)
                {
                    float echelle = vue.lossyScale.x > 0f ? 1f / vue.lossyScale.x : 1f;
                    centre -= (ecran - sourisAvant) * echelle * metresParPixel;
                }
                sourisAvant = ecran;
            }
            if (appuye && souris.leftButton.wasReleasedThisFrame)
            {
                if (!glisse)
                {
                    if (survole >= 0) { choisi = survole; SonsInterface.Sons.commun.clic.Jouer(); }
                    else choisi = -1;
                }
                appuye = glisse = false;
            }
        }
    }
}
