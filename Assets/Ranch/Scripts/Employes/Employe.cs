using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Les rôles qu'on peut donner à un employé. Toujours ajouter à la fin.
    public enum RoleEmploye { Aucun, Soigneur, Ramasseur }

    // Un employé du ranch (prefab Prefabs/Employes/Ouvrier) : un PNJ qu'on embauche en lui parlant ([E]). Embauché, il va
    // attendre ses ordres devant la maison du ranch. Tout se règle au PC, page Salariés (PageSalaries) : son rôle, les
    // zones dont il s'occupe (pâturages, poulaillers), son matériel.
    // Il travaille seul pendant ses horaires, avec le matériel qu'on lui a donné. L'embauche ne coûte rien ; son salaire
    // (ReglagesRanch, section Employés) se paie chaque jour au PC (bouton « Payer ») : tant qu'il n'est pas payé du jour,
    // il ne travaille pas. Sans ordres, sans travail ou hors service, il attend devant la maison.
    // Soigneur (boire et manger) : il fait d'abord le plus urgent de ses zones, avec le matériel qu'il a :
    //   - l'eau : son seau (pris dans l'armoire) rempli à la source, vidé dans l'abreuvoir ;
    //   - le foin : la brouette qu'on lui a désignée, chargée à la fourche à la grange, vidée dans le râtelier, puis
    //     ramenée là où il l'a prise ;
    //   - les graines : un sac pris dans l'armoire, versé dans la mangeoire du poulailler (vide, le sac disparaît).
    // Ramasseur d'œufs : il prend un panier dans le coffre du poulailler, ramasse les œufs des nids, et range le panier
    // dans le coffre quand il est plein (ou qu'il n'y a plus d'œufs, ou en fin de journée).
    // Il passe par la barrière des enclos (il l'ouvre et la referme derrière lui) et marche en ligne droite d'une étape à
    // l'autre.
    public class Employe : MonoBehaviour, IInteractif
    {
        [SerializeField] ReglagesRanch reglages;
        [SerializeField] string nom = "Marcel";
        [Tooltip("Où il porte son seau : à hauteur de main, sur le côté (le seau est accroché par son fond).")]
        [SerializeField] Transform main;
        [Tooltip("Son visage (photo de sa tête) : montré au PC, au-dessus des zones dont il s'occupe.")]
        [SerializeField] Sprite visage;

        static readonly List<Employe> tous = new List<Employe>();
        public static IReadOnlyList<Employe> Tous => tous;

        readonly List<Component> zones = new List<Component>();
        Temps temps;
        Vector3 maison;
        int jourPaye = -1;

        public string Nom => nom;
        public Sprite Visage => visage;
        public bool Recrute { get; private set; }
        // Changer de rôle efface ce qu'on lui avait confié (stocks, poulaillers).
        RoleEmploye role;
        public RoleEmploye Role
        {
            get => role;
            set
            {
                if (role == value) return;
                role = value;
                zones.Clear();
                stocks.Clear();
            }
        }
        public Recipient Seau { get; private set; }
        // Les pâturages et poulaillers dont il s'occupe.
        public IReadOnlyList<Component> Zones => zones;
        // Ce qu'il fait en ce moment (affiché dans son menu).
        public string Activite { get; private set; } = "";

        public int Salaire => reglages.salaireEmploye;
        int Jour => temps ? temps.Jour : 1;
        float Heure => temps ? temps.Heure : 12f;
        public bool PayeAujourdhui => jourPaye == Jour;
        public bool EnService => Heure >= reglages.heureDebutTravail && Heure < reglages.heureFinTravail;
        public string Horaires => $"de {Temps.FormatHeure(reglages.heureDebutTravail)} à {Temps.FormatHeure(reglages.heureFinTravail)}";

        // Pourquoi il ne travaille pas en ce moment (null : il peut travailler).
        public string Empechement
        {
            get
            {
                if (!Recrute) return "pas embauché";
                if (!PayeAujourdhui) return "attend sa paie du jour";
                if (!EnService) return $"hors service (il travaille {Horaires})";
                if (Role == RoleEmploye.Aucun) return "attend un rôle";
                if (Role == RoleEmploye.Soigneur && stocks.Count == 0) return "attend des stocks";
                if (Role == RoleEmploye.Ramasseur && zones.Count == 0) return "attend un poulailler";
                return null;
            }
        }

        bool Empeche() => Empechement != null;

        // Ce qu'il répond quand le joueur lui demande pourquoi il ne travaille pas (null : il travaille). Mis à jour
        // par sa journée, là où il s'arrête.
        string raison;
        public string Raison => raison;

        // Sa réponse quand quelque chose l'empêche de travailler (voir Empechement).
        string RaisonDEmpechement()
        {
            if (!PayeAujourdhui) return "Tu ne m'as pas payé aujourd'hui.";
            if (!EnService)
            {
                string debut = Temps.FormatHeure(reglages.heureDebutTravail);
                return Heure < reglages.heureDebutTravail ? $"Je commence à {debut}." : $"Ma journée est finie, je reprends demain à {debut}.";
            }
            if (Role == RoleEmploye.Aucun) return "Tu ne m'as donné aucun rôle.";
            if (Role == RoleEmploye.Soigneur && stocks.Count == 0) return "Tu ne m'as rien confié à entretenir.";
            if (Role == RoleEmploye.Ramasseur && zones.Count == 0) return "Tu ne m'as confié aucun poulailler.";
            return null;
        }

        void Awake()
        {
            maison = transform.position;
        }

        void OnEnable() => tous.Add(this);
        void OnDisable() => tous.Remove(this);

        void Start()
        {
            temps = FindAnyObjectByType<Temps>();
            StartCoroutine(Vivre());
        }

        // ───── Avec le joueur ─────

        public string Decrire(Mains mains, out bool peutAgir)
        {
            peutAgir = true;
            return $"Parler à {nom}";
        }

        // Au PC : le joueur lui paie sa journée (faux : déjà payé, ou pas assez d'argent). Sans paie du jour, il ne
        // travaille pas.
        public bool Payer()
        {
            if (!Recrute || PayeAujourdhui || !Argent.Depenser(Salaire)) return false;
            PlaytestTracker.NoterAchat("Salaire : " + nom, 1, Salaire);
            jourPaye = Jour;
            return true;
        }

        public void Interagir(Mains mains)
        {
            // Une conversation : il se tourne vers le joueur.
            Regarder(mains.transform.position);
            if (!Recrute)
            {
                // L'embauche ne coûte rien : il faut ensuite le payer au PC pour qu'il travaille.
                MenuDialogue.Ouvrir(mains, nom, $"Bonjour ! Je cherche du travail, pour {Salaire} € par jour.",
                    ("T'embaucher", () =>
                    {
                        Recrute = true;
                        return "Merci chef ! Je t'attends devant la maison.";
                    }),
                    ("Au revoir", null));
                return;
            }
            // Embauché : s'il ne fait rien, on peut lui demander pourquoi (sa réponse est lue au moment de la question).
            if (raison != null)
                MenuDialogue.Ouvrir(mains, nom, "Oui chef ?",
                    ("Pourquoi tu ne travailles pas ?", () => raison ?? "Je m'y remets !"),
                    ("Au revoir", null));
            else
                MenuDialogue.Ouvrir(mains, nom, "Je suis au travail, chef.", ("Au revoir", null));
        }

        static readonly WaitForSeconds attenteEmpeche = new WaitForSeconds(0.5f);

        // Où il attend ses ordres (et la fin de sa journée) : devant la maison du ranch, à côté des autres salariés.
        // Sans maison dans la scène : là où il était au départ.
        // Le poste de gestion (le PC de la maison) : cherché une fois, puis gardé.
        PosteDeGestion posteGarde;
        PosteDeGestion Poste => posteGarde ? posteGarde : (posteGarde = FindAnyObjectByType<PosteDeGestion>());

        Vector3 PointAttente
        {
            get
            {
                var poste = Poste;
                if (!poste) return maison;
                int rang = 0;
                foreach (var e in tous)
                {
                    if (e == this) break;
                    if (e.Recrute) rang++;
                }
                Vector3 point = poste.transform.root.TransformPoint(new Vector3(-1.5f + rang * 1.2f, 0f, 4.5f));
                point.y = transform.position.y;
                return point;
            }
        }

        // Ramasseur : les poulaillers qu'on lui confie (au plus ReglagesRanch.poulaillersMaxRamasseur).
        public int ZonesMax => reglages.poulaillersMaxRamasseur;
        public bool ZonesPleines => zones.Count >= ZonesMax;

        // Confie le poulailler, ou le retire s'il l'était déjà. Faux : il en a déjà le maximum.
        public bool BasculerZone(Component zone)
        {
            if (zones.Remove(zone)) return true;
            if (ZonesPleines || !ZoneUtile(zone)) return false;
            zones.Add(zone);
            return true;
        }

        // ───── Soigneur : les stocks qu'on lui confie (abreuvoirs, râteliers, mangeoires) ─────

        readonly List<Component> stocks = new List<Component>();
        public IReadOnlyList<Component> Stocks => stocks;
        public int StocksMax => reglages.stocksMaxSoigneur;
        public bool StocksPleins => stocks.Count >= StocksMax;
        public bool SOccupeDuStock(Component stock) => stocks.Contains(stock);

        // Confie le stock, ou le retire s'il l'était déjà. Faux : il en a déjà le maximum.
        public bool BasculerStock(Component stock)
        {
            if (stocks.Remove(stock))
            {
                // Plus de râtelier : sa brouette est libre pour un autre.
                if (!EntretientDuFoin) DonnerBrouette(null);
                return true;
            }
            if (StocksPleins) return false;
            stocks.Add(stock);
            return true;
        }

        // Ce dont il a besoin, selon ce qu'il entretient : l'eau (une source, et un seau dans sa réserve), le foin (une
        // brouette), les graines (des sacs dans sa réserve).
        public bool EntretientDeLEau => stocks.Exists(s => s is Abreuvoir);
        public bool EntretientDuFoin => stocks.Exists(s => s is Ratelier);
        public bool EntretientDesGraines => stocks.Exists(s => s is Mangeoire);

        // Les stocks qu'un soigneur peut remplir dans une zone : abreuvoirs (sauf ceux reliés à la source, qui se
        // remplissent seuls) et râteliers d'un pâturage ; abreuvoirs et mangeoires d'un poulailler.
        public static List<Component> StocksDe(Component zone)
        {
            var liste = new List<Component>();
            switch (zone)
            {
                case Paturage p:
                    foreach (var a in p.Abreuvoirs) if (a && !a.RelieALaSource) liste.Add(a);
                    if (p.Ratelier) liste.Add(p.Ratelier);
                    foreach (var r in p.Rateliers) if (r && !liste.Contains(r)) liste.Add(r);
                    break;
                case Poulailler q:
                    foreach (var a in q.Abreuvoirs) if (a) liste.Add(a);
                    foreach (var m in q.Mangeoires) if (m) liste.Add(m);
                    break;
            }
            return liste;
        }

        // « Abreuvoir », « Râtelier 2 » (numéroté s'il y en a plusieurs dans sa zone) ; avec « · sa zone » au besoin.
        public static string NomDeStock(Component stock, bool avecZone = false)
        {
            string sorte = stock switch
            {
                Abreuvoir => "Abreuvoir",
                Ratelier => "Râtelier",
                Mangeoire => "Mangeoire",
                _ => "Stock",
            };
            var zone = ZoneDe(stock.transform.position);
            int numero = 0, memes = 0;
            if (zone)
                foreach (var autre in StocksDe(zone))
                {
                    if (autre.GetType() != stock.GetType()) continue;
                    memes++;
                    if (autre == stock) numero = memes;
                }
            string nom = memes > 1 ? $"{sorte} {numero}" : sorte;
            return avecZone && zone ? $"{nom} · {NomDeZone(zone)}" : nom;
        }

        // ───── La source qu'on lui donne (soigneur) : il n'en prend pas d'autre ─────

        Source sourceDonnee;
        public Source Source => sourceDonnee;
        public void DonnerSource(Source source) => sourceDonnee = source;

        // La grange où il charge sa brouette : la plus proche de sa brouette (null : aucune).
        Grange GrangeLaPlusProche()
        {
            Vector3 depuis = brouette ? brouette.transform.position : transform.position;
            Grange choisie = null;
            foreach (var g in FindObjectsByType<Grange>(FindObjectsSortMode.None))
                if (g.EmplacementBrouette && (!choisie || (g.transform.position - depuis).sqrMagnitude < (choisie.transform.position - depuis).sqrMagnitude))
                    choisie = g;
            return choisie;
        }

        // Au PC : lui donner cette brouette (null : aucune). Elle est retirée à celui qui l'avait.
        public void DonnerBrouette(Brouette nouvelle)
        {
            if (pousse || brouette == nouvelle) return;
            if (!nouvelle) brouette = null;
            else ConfierBrouette(nouvelle);
        }

        // ───── Sa brouette (soigneur) : désignée au PC, il va la prendre là où elle est ─────

        Brouette brouette;
        // Vrai pendant qu'il la pousse (elle est placée devant lui à chaque image).
        bool pousse;
        public Brouette Brouette => brouette;

        // Libre pour lui : dans le monde, ni dans les mains du joueur, ni poussée par un autre.
        bool BrouetteDisponible => brouette && brouette.gameObject.activeInHierarchy && !brouette.PousseeParLeJoueur
                                   && (!brouette.Employe || brouette.Employe == this);

        // Au PC : lui désigner cette brouette (elle est retirée à celui qui l'avait), ou la lui retirer.
        public void ConfierBrouette(Brouette nouvelle)
        {
            if (pousse) return;
            if (brouette == nouvelle)
            {
                brouette = null;
                return;
            }
            foreach (var autre in tous)
                if (autre != this && autre.brouette == nouvelle && !autre.pousse) autre.brouette = null;
            brouette = nouvelle;
        }

        // L'employé à qui cette brouette est désignée (null : personne).
        public static Employe AQuiEst(Brouette b)
        {
            foreach (var e in tous) if (e.Recrute && e.brouette == b) return e;
            return null;
        }

        void LateUpdate()
        {
            if (!pousse || !brouette) return;
            Vector3 devant = transform.forward;
            devant.y = 0f;
            devant.Normalize();
            brouette.transform.SetPositionAndRotation(transform.position + devant * DistanceBrouette, Quaternion.LookRotation(devant));
        }

        const float DistanceBrouette = 1.3f;

        void PrendreBrouette()
        {
            Regarder(brouette.transform.position);
            Vector3 sens = brouette.transform.forward;
            sens.y = 0f;
            if (sens.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(sens);
            brouette.PrendrePar(this);
            pousse = true;
        }

        void LacherBrouette(Vector3 position, Quaternion rotation)
        {
            pousse = false;
            brouette.LacherPar(this, position, rotation);
        }

        // Derrière une brouette posée là, prêt à la pousser.
        Vector3 DerriereLaBrouette(Vector3 position, Quaternion rotation)
        {
            Vector3 sens = rotation * Vector3.forward;
            sens.y = 0f;
            Vector3 point = position - sens.normalized * DistanceBrouette;
            point.y = transform.position.y;
            return point;
        }

        // Le râtelier de ses stocks qui a le plus besoin de foin, sous le seuil des réglages (null : aucun).
        Ratelier RatelierAServir()
        {
            Ratelier choisi = null;
            foreach (var stock in stocks)
                if (stock is Ratelier r && r && NiveauDe(r) < reglages.seuilRatelierEmploye && (!choisi || NiveauDe(r) < NiveauDe(choisi)))
                    choisi = r;
            return choisi;
        }

        // Un tour complet : prendre la brouette, la charger à la grange, la vider dans le râtelier, la ramener.
        // Seul un renvoi l'interrompt (il ne laisse pas la brouette au milieu du ranch à la fin de sa journée).
        IEnumerator Nourrir(Ratelier ratelier)
        {
            Func<bool> renvoye = () => !Recrute;
            var grange = GrangeLaPlusProche();
            if (!grange)
            {
                Activite = "ne trouve pas de grange";
                raison = "Je ne trouve pas de grange.";
                yield return Attendre(2f, Empeche);
                yield break;
            }
            var stock = grange.Contenu;
            if (stock.Vide && brouette.Contenu.Vide)
            {
                Activite = "attend : la grange est vide";
                raison = "La grange est vide, je n'ai plus de foin.";
                yield return Attendre(2f, Empeche);
                yield break;
            }

            // Là où il prend la brouette : il l'y ramènera.
            Vector3 departPosition = brouette.transform.position;
            Quaternion departRotation = brouette.transform.rotation;
            Activite = "va chercher sa brouette";
            yield return Rejoindre(DerriereLaBrouette(departPosition, departRotation), ZoneDe(departPosition), renvoye);
            if (renvoye() || !BrouetteDisponible) yield break;
            PrendreBrouette();

            // À la grange : il la gare devant le stock et la remplit à la fourche, comme le joueur (le mini-jeu de la
            // grange : piquer le tas, porter au-dessus de la brouette, retourner), jusqu'à ce qu'elle soit pleine.
            var garage = grange.EmplacementBrouette;
            if (!stock.Vide && brouette.Contenu.Accepte(stock.nourriture) && brouette.Contenu.QuantiteMax(stock.nourriture, brouette.CapacitePlace) > 1f)
            {
                Activite = "charge sa brouette à la grange";
                yield return Rejoindre(DerriereLaBrouette(garage.position, garage.rotation), null, renvoye);
                if (renvoye()) yield break;
                LacherBrouette(garage.position, garage.rotation);
                Vector3 place = grange.PlaceDuGeste;
                place.y = transform.position.y;
                yield return Marcher(place, renvoye);
                Regarder(grange.PointDuGeste);
                while (!grange.Libre && !renvoye())
                {
                    Activite = "attend son tour";
                    yield return null;
                }
                Activite = "charge sa brouette à la grange";
                if (!renvoye() && grange.Utiliser(this))
                {
                    for (float limite = Time.time + 90f; !renvoye() && !grange.GesteFini && Time.time < limite;) yield return null;
                    grange.Liberer(this);
                    // La fourche retourne contre le tas.
                    yield return Attendre(0.3f, renvoye);
                }
                if (renvoye()) yield break;
                yield return Marcher(DerriereLaBrouette(garage.position, garage.rotation), renvoye);
                if (renvoye() || !BrouetteDisponible) yield break;
                PrendreBrouette();
            }

            // Au râtelier : il la vide d'un coup, comme le joueur.
            if (!brouette.Contenu.Vide)
            {
                var zone = ZoneDe(ratelier.transform.position);
                Activite = $"apporte du foin {NomDeZone(zone, dans: true)}";
                var forme = Abreuvoir.BoiteDesMeshes(ratelier.transform);
                Vector3 place = PlaceDevant(ratelier.transform, forme, zone, DistanceBrouette + 0.4f);
                yield return Rejoindre(place, zone, renvoye);
                if (renvoye()) yield break;
                Regarder(ratelier.transform.TransformPoint(forme.center));
                yield return Attendre(0.4f, renvoye);
                var charge = brouette.Contenu;
                charge.Retirer(ratelier.Deposer(charge.nourriture, charge.quantite, charge.age));
                yield return Attendre(0.4f, renvoye);
            }

            // Il la ramène là où il l'a prise.
            bool rienCharge = brouette.Contenu.Vide;
            Activite = "range sa brouette";
            yield return Rejoindre(DerriereLaBrouette(departPosition, departRotation), ZoneDe(departPosition), renvoye);
            if (renvoye()) yield break;
            transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(departRotation * Vector3.forward, Vector3.up));
            LacherBrouette(departPosition, departRotation);
            // Il n'a rien pu charger : il ne recommence pas tout de suite (sinon il tournerait en rond).
            if (rienCharge)
            {
                Activite = "n'arrive pas à charger sa brouette";
                raison = "Je n'arrive pas à prendre de foin à la grange.";
                yield return Attendre(10f, renvoye);
            }
        }

        // ───── Son seau (soigneur) : il le prend dans sa réserve quand il doit faire l'eau, et l'y range en fin de journée ─────

        // Un seau (ou une bonbonne) qu'il a, ou un dans sa réserve.
        bool SeauDisponible => Seau || SeauDansLaReserve(out _);

        bool SeauDansLaReserve(out Recipient trouve)
        {
            trouve = null;
            if (!reserve) return false;
            for (int i = 0; i < reserve.NombreCases; i++)
                if (reserve.Case(i) is Recipient r)
                {
                    trouve = r;
                    return true;
                }
            return false;
        }

        // Rien n'est à l'abri : un seau à ranger (hors service, ou plus soigneur), s'il y a de la place quelque part.
        bool SeauARanger => Recrute && Seau && (Empeche() || Role != RoleEmploye.Soigneur) && OuRanger() && Time.time >= prochainRangement;
        float prochainRangement;

        // Sa réserve si elle a de la place, sinon l'armoire la plus proche qui en a (null : tout est plein).
        Stockage OuRanger()
        {
            if (reserve && reserve.CaseLibre >= 0) return reserve;
            Stockage choisi = null;
            foreach (var a in Armoire.Toutes)
                if (a.CaseLibre >= 0 && (!choisi || (a.Devant - transform.position).sqrMagnitude < (choisi.Devant - transform.position).sqrMagnitude))
                    choisi = a;
            return choisi;
        }

        // Il va à sa réserve, l'ouvre, prend un seau et la referme.
        IEnumerator ChercherSeau()
        {
            if (!SeauDansLaReserve(out _)) yield break;
            Activite = $"va chercher un seau {(reserve is Armoire ? "à l'armoire" : "au coffre")}";
            yield return Rejoindre(reserve.Devant, null, Empeche);
            if (Empeche() || !reserve) yield break;
            Regarder(reserve.transform.position);
            reserve.Ouvert = true;
            yield return Attendre(0.5f, () => false);
            if (SeauDansLaReserve(out var seau))
            {
                reserve.Remplacer(reserve.CaseDe(seau), null);
                seau.Porter(main);
                Seau = seau;
            }
            yield return Attendre(0.3f, () => false);
            reserve.Ouvert = false;
        }

        // Il range son seau dans sa réserve (ou l'armoire la plus proche qui a de la place).
        IEnumerator RangerSeau()
        {
            var ou = OuRanger();
            if (!ou)
            {
                prochainRangement = Time.time + 5f;
                yield break;
            }
            Activite = $"range {Seau.Nom} {(ou is Armoire ? "dans l'armoire" : "dans le coffre")}";
            yield return Rejoindre(ou.Devant, null, () => !Recrute || !Seau);
            if (!Recrute || !Seau) yield break;
            Regarder(ou.transform.position);
            ou.Ouvert = true;
            yield return Attendre(0.5f, () => false);
            if (ou.CaseLibre >= 0 && Seau)
            {
                ou.Remplacer(ou.CaseLibre, Seau);
                Seau = null;
            }
            else prochainRangement = Time.time + 5f;
            yield return Attendre(0.3f, () => false);
            ou.Ouvert = false;
        }

        // Il est renvoyé : son seau retourne tout de suite dans sa réserve (ou une armoire qui a de la place ; sinon
        // posé à ses pieds).
        public void Renvoyer()
        {
            // Sa brouette reste là où elle est, et n'est plus à lui ; pareil pour sa source.
            if (pousse && brouette) LacherBrouette(brouette.transform.position, brouette.transform.rotation);
            brouette = null;
            sourceDonnee = null;
            if (Seau)
            {
                var seau = Seau;
                Seau = null;
                var libre = OuRanger();
                if (libre) libre.Remplacer(libre.CaseLibre, seau);
                else seau.PoserA(transform.position + transform.right * 0.6f, transform.eulerAngles.y);
            }
            // Son panier retourne dans son coffre, son sac de graines dans l'armoire (pleins : posés à ses pieds).
            if (panier)
            {
                var coffre = coffreDuPanier;
                if (coffre && coffre.CaseLibre >= 0) coffre.Remplacer(coffre.CaseLibre, panier);
                else panier.PoserA(transform.position - transform.right * 0.6f, transform.eulerAngles.y);
                panier = null;
                coffreDuPanier = null;
            }
            if (sac)
            {
                Stockage libre = reserve && reserve.CaseLibre >= 0 ? reserve : null;
                if (!libre) foreach (var armoire in Armoire.Toutes) if (armoire.CaseLibre >= 0) { libre = armoire; break; }
                if (libre) libre.Remplacer(libre.CaseLibre, sac);
                else sac.PoserA(transform.position + transform.forward * 0.6f, transform.eulerAngles.y);
                sac = null;
            }
            reserve = null;
            Recrute = false;
            Role = RoleEmploye.Aucun;
            zones.Clear();
            jourPaye = -1;
        }

        // ───── Sa journée ─────

        IEnumerator Vivre()
        {
            while (true)
            {
                raison = null;
                // Fin de journée (ou plus soigneur) : son seau retourne à l'abri.
                if (SeauARanger)
                {
                    yield return RangerSeau();
                    continue;
                }

                if (Empeche())
                {
                    // Le ramasseur range d'abord son panier dans le coffre.
                    if (Recrute && panier)
                    {
                        yield return RangerPanier();
                        continue;
                    }
                    Activite = Empechement;
                    if (Recrute) raison = RaisonDEmpechement();
                    var attente = PointAttente;
                    if (Recrute && (transform.position - attente).sqrMagnitude > 0.04f)
                    {
                        Activite = $"va devant la maison ({Empechement})";
                        yield return Rejoindre(attente, null, () => !Empeche() || SeauARanger);
                        // Tourné vers la porte : on le voit en sortant de la maison.
                        if (Empeche() && Poste is { } poste) Regarder(poste.transform.root.position);
                    }
                    // Empêché : inutile de tout recalculer à chaque image.
                    yield return attenteEmpeche;
                    continue;
                }

                if (Role == RoleEmploye.Ramasseur)
                {
                    yield return Ramasser();
                    continue;
                }

                // Soigneur : le plus urgent de ce qu'il peut faire avec son matériel (le niveau rapporté à son seuil).
                var abreuvoir = AbreuvoirAServir();
                var ratelier = RatelierAServir();
                var mangeoire = MangeoireAServir();
                float urgenceEau = abreuvoir && SeauDisponible && sourceDonnee ? abreuvoir.Niveau / Mathf.Max(0.01f, reglages.seuilAbreuvoirEmploye) : float.MaxValue;
                float urgenceFoin = ratelier && BrouetteDisponible ? NiveauDe(ratelier) / Mathf.Max(0.01f, reglages.seuilRatelierEmploye) : float.MaxValue;
                float urgenceGraines = mangeoire && SacDisponible ? NiveauDe(mangeoire) / Mathf.Max(0.01f, reglages.seuilMangeoireEmploye) : float.MaxValue;
                if (urgenceEau == float.MaxValue && urgenceFoin == float.MaxValue && urgenceGraines == float.MaxValue)
                {
                    Activite = (abreuvoir || mangeoire) && !reserve && !Seau ? "il lui manque une réserve"
                        : abreuvoir && !SeauDisponible ? "il manque un seau dans sa réserve"
                        : abreuvoir && !sourceDonnee ? "il lui manque une source"
                        : ratelier && !brouette ? "il lui manque une brouette"
                        : ratelier && !BrouetteDisponible ? "sa brouette n'est pas disponible"
                        : mangeoire && !SacDisponible ? "il manque un sac de graines dans sa réserve"
                        : "attend : tout est rempli";
                    raison = (abreuvoir || mangeoire) && !reserve && !Seau ? "Tu ne m'as pas donné de réserve où prendre mon matériel."
                        : abreuvoir && !SeauDisponible ? "Il n'y a pas de seau dans ma réserve."
                        : abreuvoir && !sourceDonnee ? "Tu ne m'as pas donné de source pour l'eau."
                        : ratelier && !brouette ? "Tu ne m'as pas donné de brouette."
                        : ratelier && !BrouetteDisponible ? "Ma brouette n'est pas disponible."
                        : mangeoire && !SacDisponible ? "Il n'y a plus de sac de graines dans ma réserve."
                        : "J'ai fini, tout est rempli.";
                    yield return AttendreALaMaison();
                    continue;
                }
                if (urgenceFoin <= urgenceEau && urgenceFoin <= urgenceGraines) yield return Nourrir(ratelier);
                else if (urgenceGraines <= urgenceEau) yield return RemplirMangeoire(mangeoire);
                else
                {
                    // Pas de seau en main : il en prend un dans sa réserve.
                    if (!Seau)
                    {
                        yield return ChercherSeau();
                        if (!Seau) continue;
                    }
                    if (!Seau.EstPlein) yield return RemplirSeau();
                    if (ArretEau()) continue;
                    yield return Verser(AbreuvoirAServir() ?? abreuvoir);
                }
            }
        }

        bool ArretEau() => Empeche() || !Seau;

        // Rien à faire : il retourne attendre devant la maison, et en repart dès qu'il y a du travail (son activité
        // dit pourquoi il attend).
        IEnumerator AttendreALaMaison()
        {
            Func<bool> repartir = () => Empeche() || ADuTravail() || SeauARanger;
            var attente = PointAttente;
            if ((transform.position - attente).sqrMagnitude > 0.04f)
            {
                yield return Rejoindre(attente, null, repartir);
                // Tourné vers la porte : on le voit en sortant de la maison.
                if (!repartir() && Poste is { } poste) Regarder(poste.transform.root.position);
            }
            yield return Attendre(1f, repartir);
        }

        // Y a-t-il quelque chose qu'il peut faire, avec son matériel, dans ce qu'on lui a confié ?
        bool ADuTravail() => Role switch
        {
            RoleEmploye.Soigneur => (AbreuvoirAServir() && SeauDisponible && sourceDonnee) || (RatelierAServir() && BrouetteDisponible)
                                    || (MangeoireAServir() && SacDisponible),
            RoleEmploye.Ramasseur => PoulaillerAvecOeufs(),
            _ => false,
        };

        static float NiveauDe(Ratelier r) => r.CapacitePlace > 0f ? r.Contenu.quantite / r.CapacitePlace : 1f;
        static float NiveauDe(Mangeoire m) => m.Contenance > 0f ? m.Contenu.quantite / m.Contenance : 1f;

        // ───── Sa réserve : le rangement (armoire, coffre) qu'on lui donne, où il prend les objets dont il a besoin ─────

        Stockage reserve;
        public Stockage Reserve => reserve;
        public void DonnerReserve(Stockage nouvelle) => reserve = nouvelle;

        // ───── Les graines (soigneur, poulaillers) : un sac pris dans sa réserve ─────

        SacGraines sac;

        // Un sac qu'il porte encore (pas vide), ou un dans sa réserve.
        bool SacDisponible => (sac && !sac.Vide) || SacDansLaReserve(out _);

        bool SacDansLaReserve(out SacGraines trouve)
        {
            trouve = null;
            if (!reserve) return false;
            for (int i = 0; i < reserve.NombreCases; i++)
                if (reserve.Case(i) is SacGraines s && !s.Vide)
                {
                    trouve = s;
                    return true;
                }
            return false;
        }

        // La mangeoire de ses stocks qui a le plus besoin de graines, sous le seuil (null : aucune).
        Mangeoire MangeoireAServir()
        {
            Mangeoire choisie = null;
            foreach (var stock in stocks)
                if (stock is Mangeoire m && m && NiveauDe(m) < reglages.seuilMangeoireEmploye && (!choisie || NiveauDe(m) < NiveauDe(choisie)))
                    choisie = m;
            return choisie;
        }

        IEnumerator RemplirMangeoire(Mangeoire mangeoire)
        {
            // Un sac : celui qu'il porte encore, sinon un pris dans sa réserve.
            if (!sac || sac.Vide)
            {
                if (!SacDansLaReserve(out var nouveau)) yield break;
                var armoire = reserve;
                Activite = $"va chercher un sac de graines {(armoire is Armoire ? "à l'armoire" : "au coffre")}";
                yield return Rejoindre(armoire.Devant, null, Empeche);
                if (Empeche()) yield break;
                Regarder(armoire.transform.position);
                armoire.Ouvert = true;
                yield return Attendre(0.5f, () => false);
                int place = armoire.CaseDe(nouveau);
                if (place >= 0)
                {
                    armoire.Remplacer(place, null);
                    nouveau.Porter(main);
                    sac = nouveau;
                }
                yield return Attendre(0.3f, () => false);
                armoire.Ouvert = false;
                if (!sac) yield break;
            }

            var zone = ZoneDe(mangeoire.transform.position);
            Activite = $"remplit la mangeoire {NomDeZone(zone, dans: true)}";
            var forme = Abreuvoir.BoiteDesMeshes(mangeoire.transform);
            yield return Rejoindre(PlaceDevant(mangeoire.transform, forme, zone, 0.5f), zone, Empeche);
            if (Empeche()) yield break;
            Regarder(mangeoire.transform.position);
            // Le sac penché au-dessus du bac ; les graines coulent.
            Vector3 versBac = APlat(mangeoire.transform.position, mangeoire.transform.position, 0f) - APlat(transform.position, transform.position, 0f);
            versBac = versBac.sqrMagnitude > 0.0001f ? versBac.normalized : transform.forward;
            Vector3 dessus = new Vector3(transform.position.x, mangeoire.HauteurSurface + 0.35f, transform.position.z) + versBac * 0.5f;
            yield return BougerObjet(sac.transform, dessus, Quaternion.FromToRotation(Vector3.up, Vector3.Slerp(Vector3.up, versBac, 0.8f)), 0.45f);
            var graines = sac.Graines;
            while (!Empeche() && sac && !sac.Vide && mangeoire.Accepte(graines) && !mangeoire.Pleine(graines))
            {
                float place = mangeoire.Contenu.QuantiteMax(graines, mangeoire.Contenance);
                mangeoire.Ajouter(graines, sac.Retirer(Mathf.Min(reglages.grainesParSecondeEmploye * Time.deltaTime, place)));
                yield return null;
            }
            if (sac && sac.Vide)
            {
                Destroy(sac.gameObject);
                sac = null;
            }
            else if (sac) yield return BougerObjet(sac.transform, null, Quaternion.identity, 0.4f);
        }

        // ───── Les œufs (ramasseur) : un panier pris dans le coffre du poulailler ─────

        Panier panier;
        Coffre coffreDuPanier;
        public Panier Panier => panier;

        // Le poulailler de ses zones qui a le plus d'œufs dans ses nids (null : aucun œuf).
        Poulailler PoulaillerAvecOeufs()
        {
            Poulailler choisi = null;
            foreach (var zone in zones)
                if (zone is Poulailler p && p.Oeufs > 0 && (!choisi || p.Oeufs > choisi.Oeufs)) choisi = p;
            return choisi;
        }

        // Les paniers qui l'attendent dans les coffres de ses poulaillers (pas pleins).
        public int PaniersDisponibles
        {
            get
            {
                int n = 0;
                foreach (var zone in zones)
                    if (zone is Poulailler p && p.Coffre)
                        for (int i = 0; i < p.Coffre.NombreCases; i++)
                            if (p.Coffre.Case(i) is Panier pa && !pa.Plein) n++;
                return n;
            }
        }

        IEnumerator Ramasser()
        {
            var poulailler = PoulaillerAvecOeufs();
            if (!poulailler)
            {
                // Plus d'œufs : il range son panier, puis attend.
                if (panier)
                {
                    yield return RangerPanier();
                    yield break;
                }
                Activite = "attend : pas d'œufs";
                raison = "J'ai fini, j'ai ramassé tous les œufs.";
                yield return AttendreALaMaison();
                yield break;
            }
            // Panier plein : il le range ; pas de panier : il en prend un dans le coffre du poulailler.
            if (panier && panier.Plein)
            {
                yield return RangerPanier();
                yield break;
            }
            if (!panier)
            {
                var coffre = poulailler.Coffre;
                Panier vide = null;
                if (coffre)
                    for (int i = 0; i < coffre.NombreCases && !vide; i++)
                        if (coffre.Case(i) is Panier p && !p.Plein) vide = p;
                if (!vide)
                {
                    Activite = "il n'y a pas de panier dans le coffre";
                    raison = $"Il n'y a pas de panier vide dans le coffre du poulailler « {poulailler.name} ».";
                    yield return Attendre(2f, Empeche);
                    yield break;
                }
                Activite = "prend un panier dans le coffre";
                yield return Rejoindre(coffre.Devant, null, Empeche);
                if (Empeche()) yield break;
                Regarder(coffre.transform.position);
                coffre.Ouvert = true;
                yield return Attendre(0.5f, () => false);
                int place = coffre.CaseDe(vide);
                if (place >= 0)
                {
                    coffre.Remplacer(place, null);
                    vide.Porter(main);
                    panier = vide;
                    coffreDuPanier = coffre;
                }
                yield return Attendre(0.3f, () => false);
                coffre.Ouvert = false;
                yield break;
            }

            // Il ramasse, nid par nid, jusqu'à ce que le panier soit plein.
            Activite = "ramasse les œufs";
            for (int i = 0; i < poulailler.NombreDeNids && !panier.Plein; i++)
            {
                if (poulailler.OeufsDans(i) == 0) continue;
                var nid = poulailler.Nid(i);
                Vector3 local = poulailler.transform.InverseTransformPoint(nid.position);
                local.z -= 0.9f;
                yield return Rejoindre(poulailler.transform.TransformPoint(local), poulailler, Empeche);
                if (Empeche()) yield break;
                Regarder(nid.position);
                while (!Empeche() && panier && !panier.Plein && poulailler.OeufsDans(i) > 0)
                {
                    yield return Attendre(reglages.secondesParOeufEmploye, Empeche);
                    if (Empeche() || !panier) yield break;
                    GameObject oeuf = null;
                    foreach (var o in poulailler.OeufsDuNid(i)) { oeuf = o; break; }
                    if (!oeuf) break;
                    // Le foin et les plumes écartés, l'œuf vole jusqu'au panier.
                    var couverture = Poulailler.CouvertureDe(oeuf);
                    if (couverture)
                    {
                        couverture.SetParent(null, true);
                        Destroy(couverture.gameObject);
                    }
                    if (poulailler.PrendreOeuf(i, oeuf) && !panier.Recevoir(oeuf)) poulailler.RemettreOeuf(oeuf, i);
                }
            }
        }

        // Il range son panier dans le coffre d'où il l'a pris (ou celui d'un de ses poulaillers ; tous pleins : il le
        // pose à ses pieds).
        IEnumerator RangerPanier()
        {
            var coffre = coffreDuPanier;
            if (!coffre || coffre.CaseLibre < 0)
            {
                coffre = null;
                foreach (var zone in zones)
                    if (zone is Poulailler p && p.Coffre && p.Coffre.CaseLibre >= 0) { coffre = p.Coffre; break; }
            }
            if (!coffre)
            {
                panier.PoserA(transform.position + transform.right * 0.6f, transform.eulerAngles.y);
                panier = null;
                yield break;
            }
            Activite = "range son panier dans le coffre";
            yield return Rejoindre(coffre.Devant, null, () => !Recrute);
            if (!Recrute || !panier) yield break;
            Regarder(coffre.transform.position);
            coffre.Ouvert = true;
            yield return Attendre(0.5f, () => false);
            int place = coffre.CaseLibre;
            if (place >= 0 && panier)
            {
                coffre.Remplacer(place, panier);
                panier = null;
                coffreDuPanier = null;
            }
            yield return Attendre(0.3f, () => false);
            coffre.Ouvert = false;
        }

        static IEnumerator Attendre(float secondes, Func<bool> arreter)
        {
            for (float fin = Time.time + secondes; Time.time < fin && !arreter();) yield return null;
        }

        // L'abreuvoir de ses stocks qui a le plus besoin d'eau, sous le seuil des réglages (null : aucun).
        Abreuvoir AbreuvoirAServir()
        {
            Abreuvoir choisi = null;
            foreach (var stock in stocks)
                if (stock is Abreuvoir a && a && a.Niveau < reglages.seuilAbreuvoirEmploye && (!choisi || a.Niveau < choisi.Niveau)) choisi = a;
            return choisi;
        }

        IEnumerator RemplirSeau()
        {
            var source = sourceDonnee;
            if (!source)
            {
                Activite = "il lui manque une source";
                raison = "Tu ne m'as pas donné de source pour l'eau.";
                yield return Attendre(2f, ArretEau);
                yield break;
            }
            // Comme le joueur : le seau tenu sous le filet de la source, jusqu'à ce qu'il soit plein.
            Activite = "remplit son seau à la source";
            yield return GesteEau(source, () => Seau.EstPlein);
        }

        // Un mini-jeu de l'eau (source, abreuvoir), fait comme le joueur : il se place là où l'on fait le geste, attend
        // que personne ne s'en serve, y amène son seau, s'en sert (le mini-jeu tient le seau et fait couler l'eau) jusqu'à
        // « fini » (ou 40 s au plus), puis reprend son seau.
        IEnumerator GesteEau(PointEauMiniJeu point, Func<bool> fini)
        {
            Vector3 place = point.PlaceDuGeste;
            yield return Rejoindre(place, ZoneDe(place), ArretEau);
            if (ArretEau()) yield break;
            Regarder(point.PointDuGeste);
            string activite = Activite;
            while (!point.Libre && !ArretEau())
            {
                Activite = "attend son tour";
                yield return null;
            }
            Activite = activite;
            if (ArretEau()) yield break;
            point.PoseDepart(Seau, out var position, out var rotation);
            yield return BougerSeau(position, rotation, 0.45f);
            if (ArretEau() || !point.Utiliser(this, Seau))
            {
                yield return BougerSeau(null, Quaternion.identity, 0.4f);
                yield break;
            }
            for (float limite = Time.time + 40f; !ArretEau() && !fini() && Time.time < limite;) yield return null;
            point.Liberer(this);
            yield return BougerSeau(null, Quaternion.identity, 0.45f);
        }

        IEnumerator Verser(Abreuvoir abreuvoir)
        {
            var zone = ZoneDe(abreuvoir.transform.position);
            Activite = $"remplit l'abreuvoir {NomDeZone(zone, dans: true)}";
            // Comme le joueur : le mini-jeu du versement de cet abreuvoir (le jet, les éclaboussures), jusqu'à ce que le
            // seau soit vide ou l'abreuvoir plein.
            var versement = abreuvoir.GetComponentInChildren<Versement>();
            if (versement)
            {
                yield return GesteEau(versement, () => Seau.EstVide || abreuvoir.EstPlein);
                if (zone is Paturage pature) pature.SignalerEau();
                yield break;
            }
            // (Sans mini-jeu sur cet abreuvoir : il verse directement.)
            var forme = abreuvoir.FormeLocale;
            Vector3 place = PlaceDevant(abreuvoir.transform, forme, zone, 0.5f);
            yield return Rejoindre(place, zone, ArretEau);
            if (ArretEau()) yield break;
            Regarder(abreuvoir.transform.position);

            // Le seau au-dessus du bord le plus proche, penché vers le bac.
            float haut = abreuvoir.transform.TransformPoint(0f, forme.max.y, 0f).y;
            Vector3 centre = abreuvoir.transform.TransformPoint(forme.center);
            Vector3 versBac = APlat(centre, transform.position, 0f) - APlat(transform.position, transform.position, 0f);
            versBac = versBac.sqrMagnitude > 0.0001f ? versBac.normalized : transform.forward;
            Vector3 dessus = new Vector3(transform.position.x, haut + 0.25f, transform.position.z) + versBac * 0.55f;
            yield return BougerSeau(dessus, Quaternion.FromToRotation(Vector3.up, Vector3.Slerp(Vector3.up, versBac, 0.75f)), 0.45f);
            while (!ArretEau() && !Seau.EstVide && !abreuvoir.EstPlein)
            {
                float debit = Mathf.Min(Seau.DebitRemplissage, abreuvoir.DebitEntree) * Time.deltaTime;
                float sortie = Seau.Vider(debit);
                float entree = abreuvoir.Ajouter(sortie);
                if (entree < sortie) Seau.Remplir(sortie - entree);
                abreuvoir.Agiter(1.5f * Time.deltaTime);
                yield return null;
            }
            if (zone is Paturage paturage) paturage.SignalerEau();
            yield return BougerSeau(null, Quaternion.identity, 0.4f);
        }

        // Le seau va de sa main à « cible » (null : retour dans la main), en « duree » secondes.
        IEnumerator BougerSeau(Vector3? cible, Quaternion rotation, float duree) =>
            BougerObjet(Seau ? Seau.transform : null, cible, rotation, duree);

        // Un objet qu'il tient (seau, sac) va de sa main à « cible » (null : retour dans la main). S'il quitte sa main
        // entre-temps (le joueur le reprend), on le laisse.
        IEnumerator BougerObjet(Transform objet, Vector3? cible, Quaternion rotation, float duree)
        {
            if (!objet) yield break;
            Vector3 depart = objet.position;
            Quaternion rotationDepart = objet.rotation;
            for (float t = 0f; t < 1f; t += Time.deltaTime / duree)
            {
                if (!objet || objet.parent != main) yield break;
                float s = Mathf.SmoothStep(0f, 1f, t);
                Vector3 arrivee = cible ?? main.position;
                Quaternion rotationArrivee = cible.HasValue ? rotation : main.rotation;
                objet.SetPositionAndRotation(Vector3.Lerp(depart, arrivee, s), Quaternion.Slerp(rotationDepart, rotationArrivee, s));
                yield return null;
            }
            if (!objet || objet.parent != main) yield break;
            if (cible.HasValue) objet.SetPositionAndRotation(cible.Value, rotation);
            else objet.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        }

        // ───── Se déplacer ─────

        // Jusqu'à « but » (dans « zoneBut », ou dehors si null) : il sort de l'enclos où il est par sa barrière, entre
        // dans celui du but par la sienne, puis y va. « arreter » interrompt le trajet (pas au milieu d'une barrière).
        IEnumerator Rejoindre(Vector3 but, Component zoneBut, Func<bool> arreter)
        {
            var ici = ZoneDe(transform.position);
            if (ici && ici != zoneBut)
            {
                yield return Traverser(ici, true, arreter);
                if (arreter()) yield break;
            }
            if (zoneBut && ZoneDe(transform.position) != zoneBut)
            {
                yield return Traverser(zoneBut, false, arreter);
                if (arreter()) yield break;
            }
            yield return Marcher(but, arreter);
        }

        // Passer la barrière d'un enclos : il l'ouvre si elle est fermée, passe, et la referme derrière lui.
        IEnumerator Traverser(Component zone, bool sortir, Func<bool> arreter)
        {
            if (!Passage(zone, out var barriere, out var dedans, out var dehors)) yield break;
            yield return Marcher(sortir ? dedans : dehors, arreter);
            if (arreter()) yield break;
            bool ouverteParLui = !barriere.Ouverte;
            if (ouverteParLui)
            {
                barriere.Ouvrir();
                yield return Attendre(0.8f, () => false);
            }
            // À travers la barrière ouverte : tout droit.
            yield return MarcherDroit(sortir ? dehors : dedans, () => false, false);
            if (ouverteParLui) barriere.Fermer();
        }

        readonly List<Vector3> chemin = new List<Vector3>();
        // Vrai quand MarcherDroit s'est arrêté devant un obstacle qui n'était pas là au départ.
        bool bloqueEnRoute;
        // Le rayon de son corps pour passer (plus large quand il pousse la brouette).
        float RayonDeMarche => pousse ? 0.55f : 0.35f;
        // Ce qui ne le gêne pas : lui-même (et ce qu'il porte), et la brouette qu'il pousse.
        Transform[] Ignores() => pousse && brouette ? new[] { transform, brouette.transform } : new[] { transform };

        // Jusqu'à « but », en contournant murs, clôtures et bâtiments (voir Chemin). Bloqué en route (une brouette posée,
        // une barrière refermée…), il cherche un autre chemin ; sans chemin, il y va tout droit.
        IEnumerator Marcher(Vector3 but, Func<bool> arreter)
        {
            but.y = transform.position.y;
            for (int essai = 0; essai < 3 && !arreter(); essai++)
            {
                bool trouve = Chemin.Trouver(transform.position, but, RayonDeMarche, Ignores(), chemin);
                if (!trouve) break;
                bloqueEnRoute = false;
                foreach (var point in chemin.ToArray())
                {
                    yield return MarcherDroit(point, arreter, true, but);
                    if (bloqueEnRoute || arreter()) break;
                }
                if (!bloqueEnRoute) yield break;
            }
            yield return MarcherDroit(but, arreter, false);
        }

        // Tout droit jusqu'à « but ». « surveiller » : il s'arrête si un obstacle lui barre la route (sauf tout près de
        // son but final, souvent contre un bac ou une brouette).
        IEnumerator MarcherDroit(Vector3 but, Func<bool> arreter, bool surveiller, Vector3 butFinal = default)
        {
            Vector3 depart = transform.position;
            while (!arreter())
            {
                Vector3 ecart = but - transform.position;
                ecart.y = 0f;
                float distance = ecart.magnitude;
                if (distance <= 0.05f) yield break;
                Vector3 direction = ecart / distance;
                Vector3 suivant = transform.position + direction * Mathf.Min(reglages.vitesseEmploye * Time.deltaTime, distance);
                if (surveiller && (transform.position - depart).sqrMagnitude > 0.25f && (butFinal - suivant).sqrMagnitude > 1.5f
                    && !Chemin.Libre(suivant + direction * 0.2f, RayonDeMarche, Ignores()))
                {
                    bloqueEnRoute = true;
                    yield break;
                }
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), 360f * Time.deltaTime);
                transform.position = suivant;
                yield return null;
            }
        }

        void Regarder(Vector3 point)
        {
            Vector3 direction = point - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(direction);
        }

        // « point », à sa hauteur à lui, reculé de « recul » mètres vers « depuis ».
        Vector3 APlat(Vector3 point, Vector3 depuis, float recul)
        {
            Vector3 vers = depuis - point;
            vers.y = 0f;
            Vector3 resultat = point + (vers.sqrMagnitude > 0.0001f ? vers.normalized * recul : Vector3.zero);
            resultat.y = transform.position.y;
            return resultat;
        }

        // Où se tenir pour s'en servir : à « recul » mètres d'un des quatre côtés de l'objet (bac, râtelier), dans sa
        // zone, le plus près de lui.
        Vector3 PlaceDevant(Transform t, Bounds forme, Component zone, float recul)
        {
            Vector3 centre = t.TransformPoint(forme.center);
            Vector3 meilleure = APlat(centre, transform.position, 1f + recul);
            float meilleureDistance = float.MaxValue;
            foreach (var cote in new[] { t.forward * (forme.extents.z + recul), -t.forward * (forme.extents.z + recul),
                         t.right * (forme.extents.x + recul), -t.right * (forme.extents.x + recul) })
            {
                Vector3 place = centre + cote;
                place.y = transform.position.y;
                if (zone && !Contient(zone, place)) continue;
                float distance = (place - transform.position).sqrMagnitude;
                if (distance < meilleureDistance)
                {
                    meilleureDistance = distance;
                    meilleure = place;
                }
            }
            return meilleure;
        }

        // ───── Les enclos (pâturages, poulaillers) ─────

        // L'enclos (poulailler, sinon pâturage) qui contient cette position (null : aucun).
        public static Component ZoneDe(Vector3 position)
        {
            foreach (var poulailler in Poulailler.Tous) if (poulailler.Contient(position)) return poulailler;
            return Paturage.Contenant(position);
        }

        // Les quatre coins d'un enclos, au sol (pour l'entourer sur la vue du ciel du PC).
        public static Vector3[] Coins(Component zone)
        {
            Vector2 taille = zone switch
            {
                Paturage p => p.Taille,
                Poulailler q => q.Taille,
                _ => Vector2.zero,
            };
            var t = zone.transform;
            float x = taille.x / 2f, z = taille.y / 2f;
            return new[] { t.TransformPoint(-x, 0f, -z), t.TransformPoint(x, 0f, -z), t.TransformPoint(x, 0f, z), t.TransformPoint(-x, 0f, z) };
        }

        public bool SOccupeDe(Component zone) => zones.Contains(zone);

        // Une zone où son rôle a quelque chose à faire (le ramasseur : seulement les poulaillers).
        public bool ZoneUtile(Component zone) => zone is Poulailler;

        static bool Contient(Component zone, Vector3 position) => zone switch
        {
            Paturage p => p.Contient(position),
            Poulailler q => q.Contient(position),
            _ => false,
        };

        // Sa barrière, le point juste devant (dedans) et juste derrière (dehors). Faux : pas de barrière.
        static bool Passage(Component zone, out Barriere barriere, out Vector3 dedans, out Vector3 dehors)
        {
            dedans = dehors = Vector3.zero;
            switch (zone)
            {
                case Paturage p:
                    barriere = p.BarriereDeLaPorte;
                    if (!barriere) return false;
                    dedans = p.DevantLaBarriere(barriere, 1.5f);
                    dehors = p.DerriereLaBarriere(barriere, 1.5f);
                    return true;
                case Poulailler q:
                    barriere = q.Barriere;
                    if (!barriere) return false;
                    dedans = q.DevantLaBarriere;
                    dehors = q.DerriereLaBarriere;
                    return true;
                default:
                    barriere = null;
                    return false;
            }
        }

        // Le nom d'une zone pour le menu (« le terrain niveau 1 », « Poulailler « PoulaillerPetit » ») ; avec
        // « dans » devant pour une phrase (« remplit l'abreuvoir dans le terrain niveau 1 »).
        public static string NomDeZone(Component zone, bool dans = false) => zone switch
        {
            Paturage p => dans ? $"dans {p.NomAffiche}" : p.NomAffiche,
            Poulailler q => dans ? $"dans le poulailler « {q.name} »" : $"Poulailler « {q.name} »",
            _ => "",
        };
    }
}
