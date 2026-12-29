using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Un employé du ranch (prefab Prefabs/Employes/Ouvrier) : un PNJ qu'on embauche en lui parlant ([E]). Embauché, il va
    // attendre ses ordres devant la maison du ranch. Tout se règle au PC, onglet Salariés (EcranPC, VueTachesPC) : ses TÂCHES (au plus
    // ReglagesRanch.tachesMaxEmploye, 2 ; 2026-11-21, à la place des rôles Soigneur / Ramasseur). Une tâche (TacheEmploye) :
    // quoi, où, l'objet, où il le prend.
    // Il travaille seul pendant ses horaires. L'embauche ne coûte rien ; son salaire (ReglagesRanch, section Employés) se paie
    // chaque jour au PC (bouton « Payer ») : tant qu'il n'est pas payé du jour, il ne travaille pas. Sans tâche, sans travail ou
    // hors service, il attend devant la maison. Il fait d'abord la plus urgente de ses tâches :
    //   - l'eau : un seau pris dans le rangement de la tâche, rempli à la source de la tâche, vidé dans l'abreuvoir ;
    //   - le foin : la brouette de la tâche, chargée à la fourche à la grange, vidée dans le râtelier, puis ramenée là où il
    //     l'a prise ;
    //   - les graines : un sac pris dans le rangement de la tâche, versé dans la mangeoire (vide, le sac disparaît) ;
    //   - les œufs : un panier pris dans le rangement de la tâche (le coffre du poulailler d'office), les œufs des nids, et le
    //     panier rangé quand il est plein (ou qu'il n'y a plus d'œufs, ou en fin de journée).
    // Avant de passer à une autre tâche, il range l'objet qu'il tient s'il ne sert pas à la suivante.
    // Il passe par la barrière des enclos (il l'ouvre et la referme derrière lui) et marche en ligne droite d'une étape à
    // l'autre.
    public partial class Employe : MonoBehaviour, IInteractif
    {
        [SerializeField] ReglagesRanch reglages;
        [SerializeField] string nom = "Marcel";
        [Tooltip("Où il porte son seau : à hauteur de main, sur le côté (le seau est accroché par son fond).")]
        [SerializeField] Transform main;
        [Tooltip("Son visage (photo de sa tête) : montré au PC, au-dessus des zones dont il s'occupe.")]
        [SerializeField] Sprite visage;

        static readonly List<Employe> tous = new List<Employe>();
        public static IReadOnlyList<Employe> Tous => tous;

        Temps temps;
        Vector3 maison;
        int jourPaye = -1;

        // ───── La LOYAUTÉ envers le joueur (2026-11-18, Benjamin ; règles revues le 2026-11-22 ; Docs/Employes.md) ─────
        // À l'embauche : son trait Loyauté (CaracterePnj.loyaute). Ensuite : une journée payée ou pas payée ne change rien (2026-12-07),
        // + pour une prime (une au plus tous les « joursEntrePrimes » jours). À partir de seuilVerrouLoyaute (80) elle est VERROUILLÉE
        // (ne descend plus jamais). Chaque matin (au changement de jour) :
        //   - à seuilDemissionPossible (25) ou moins, il peut DÉMISSIONNER (chance de chanceDemissionAuSeuil à chanceDemissionAZero) ;
        //   - à seuilRaleLoyaute (50) ou moins, il peut RÂLER : il ne travaille pas de la journée, même payé (chanceRaleAuSeuil → chanceRaleAZero).
        // Réglages : ReglagesRanch > Employés.
        [Header("Loyauté (lecture en Play)")]
        [SerializeField, Range(0f, 100f)] float loyaute = 50f;
        [SerializeField] bool loyauteVerrouillee;
        int jourCompte = -1;
        // le jour où il râle (il ne travaille pas ce jour-là), et celui de sa dernière prime
        int jourRale = -1, jourDernierePrime = -1000;

        public float Loyaute => loyaute;
        // Sa loyauté s'il est embauché à son prix (2026-11-24, Benjamin : « 85 alors que je ne l'ai pas embauché et que je n'ai pas de
        // renommée, ça n'a pas de sens ») : une base, un bonus selon son caractère (trait Loyauté), un bonus selon la Renommée du joueur,
        // jamais au-dessus du maximum ; « Loyal » se gagne ensuite.
        public float LoyauteDepart => Mathf.Min(Mathf.Max(reglages.loyauteDepartBase, reglages.loyauteDepartMax),
            reglages.loyauteDepartBase + reglages.loyauteDepartCaractere * CaracterePnj.De(transform).loyaute / 100f +
            reglages.loyauteDepartRenommee * Mathf.Clamp01(RenommeeDuJoueur / 100f));
        public bool LoyauteVerrouillee => loyauteVerrouillee;
        // Il râle aujourd'hui : il ne travaille pas, même payé. (2026-12-03, Benjamin : « enlève ça, ce n'est pas du tout agréable » : un
        // salarié embauché à 50 râlait par hasard sans aucune raison) seulement SOUS le seuil : remonté au-dessus (une prime), il reprend.
        public bool Rale => Recrute && jourRale == Jour && loyaute < reglages.seuilRaleLoyaute;

        // Ce qui arrive à la loyauté et à l'embauche (le panneau d'essai l'écrit dans son journal).
        public static event Action<Employe, string> Evenement;

        public void ChangerLoyaute(float ecart, string pourquoi)
        {
            if (ecart < 0f && loyauteVerrouillee) { Evenement?.Invoke(this, $"{pourquoi} : {ecart:+0;-0} ignoré (loyauté verrouillée)"); return; }
            float avant = loyaute;
            loyaute = Mathf.Clamp(loyaute + ecart, 0f, 100f);
            if (!loyauteVerrouillee && loyaute >= reglages.seuilVerrouLoyaute)
            {
                loyauteVerrouillee = true;
                Evenement?.Invoke(this, $"loyauté VERROUILLÉE à {loyaute:0} (elle ne descendra plus)");
            }
            Evenement?.Invoke(this, $"{pourquoi} : loyauté {avant:0} → {loyaute:0}");
            // le joueur la voit bouger (2026-11-23 : « faut plus de feedback, on ne voit pas sa loyauté »)
            BarreLoyaute.Montrer(this, avant, loyaute, EnConversation);
        }

        // L'embauche (le dialogue : « Est-ce que ça vous intéresserait de travailler pour moi ? » → carte Faire… « L'embaucher »).
        public void Embaucher()
        {
            if (Recrute) return;
            Recrute = true;
            loyaute = LoyauteDepart;
            loyauteVerrouillee = loyaute >= reglages.seuilVerrouLoyaute;
            jourCompte = Jour;
            jourRale = -1;
            jourDernierePrime = -1000;
            VieDHabitant(false);
            Evenement?.Invoke(this, $"embauché, loyauté de départ {loyaute:0}{(loyauteVerrouillee ? " (verrouillée)" : "")}");
            BarreLoyaute.Montrer(this, loyaute, loyaute, EnConversation);
        }

        // Une prime (le dialogue : « Lui donner une prime ») : faux si pas embauché, pas assez d'argent, ou trop tôt après la dernière.
        public bool PeutRecevoirPrime => Recrute && Argent.Solde >= reglages.primeEmploye && Jour - jourDernierePrime >= reglages.joursEntrePrimes;
        // Le jour où il pourra recevoir la prochaine prime.
        public int JourProchainePrime => jourDernierePrime + reglages.joursEntrePrimes;
        public bool DonnerPrime()
        {
            if (!PeutRecevoirPrime || !Argent.Depenser(reglages.primeEmploye)) return false;
            jourDernierePrime = Jour;
            PlaytestTracker.NoterAchat("Prime : " + nom, 1, reglages.primeEmploye);
            ChangerLoyaute(reglages.gainLoyautePrime, $"prime de {reglages.primeEmploye} $");
            return true;
        }

        // Chaque jour qui passe : le matin, il peut démissionner ou râler (selon sa loyauté).
        void Update()
        {
            MontrerSonBesoin();
            if (!Recrute || !temps) return;
            if (jourCompte < 0) jourCompte = Jour;
            while (jourCompte < Jour && Recrute)
            {
                // (2026-12-07, Benjamin : une journée pas payée ne coûte plus de loyauté, « je trouve pas ça utile »)
                jourCompte++;
                if (DecideDeDemissionner()) { Demissionner(); break; }
                DecideDeRaler(jourCompte);
            }
        }

        // La chance d'un matin : nulle au-dessus du seuil ; au seuil, « auSeuil » ; vers « aZero » quand la loyauté descend à 0.
        // « strict » : rien AU seuil, seulement en dessous (râler, 2026-12-03).
        float Chance(float seuil, float auSeuil, float aZero, bool strict = false) =>
            (strict ? loyaute >= seuil : loyaute > seuil) ? 0f : Mathf.Lerp(aZero, auSeuil, seuil > 0f ? Mathf.Clamp01(loyaute / seuil) : 1f);

        bool DecideDeDemissionner()
        {
            float chance = Chance(reglages.seuilDemissionPossible, reglages.chanceDemissionAuSeuil, reglages.chanceDemissionAZero);
            if (chance <= 0f) return false;
            bool part = UnityEngine.Random.value < chance;
            Evenement?.Invoke(this, $"matin : démission ? chance {chance:P0} (loyauté {loyaute:0}) → {(part ? "IL PART" : "il reste")}");
            return part;
        }

        void DecideDeRaler(int jour)
        {
            float chance = Chance(reglages.seuilRaleLoyaute, reglages.chanceRaleAuSeuil, reglages.chanceRaleAZero, strict: true);
            if (chance <= 0f) return;
            bool rale = UnityEngine.Random.value < chance;
            if (rale) jourRale = jour;
            Evenement?.Invoke(this, $"matin : râler ? chance {chance:P0} (loyauté {loyaute:0}) → {(rale ? "IL RÂLE, il ne travaillera pas aujourd'hui" : "il travaille")}");
        }

        void Demissionner()
        {
            Evenement?.Invoke(this, $"DÉMISSIONNE (loyauté {loyaute:0})");
            var mains = FindAnyObjectByType<Mains>();
            if (mains && mains.Inventaire) mains.Inventaire.Annoncer($"{nom} a démissionné");
            Renvoyer();
        }

        public string Nom => nom;

        // Sa main (où il porte seau, sac, brassée) : celle réglée sur le prefab ; un habitant devenu employé : la main droite de son corps.
        Transform Main
        {
            get
            {
                if (main) return main;
                var animator = GetComponentInChildren<Animator>();
                var os = animator && animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.RightHand) : null;
                return os ? os : transform;
            }
        }

        // Un habitant devenu candidat (RecrutementPnj) : ses réglages et son nom.
        public void Preparer(string sonNom)
        {
            if (!reglages) reglages = ReglagesRanch.Charges;
            if (!string.IsNullOrEmpty(sonNom)) nom = sonNom;
        }

        // Embauché, sa vie d'habitant s'arrête (2026-11-26, Benjamin : « il ne fait plus ce qu'il faisait avant ») ; renvoyé, elle reprend.
        void VieDHabitant(bool oui)
        {
            Behaviour vie = GetComponent<CerveauPnj>();
            if (!vie) vie = GetComponent<FlanerPnj>();   // le promeneur
            if (!vie || vie.enabled == oui) return;
            if (!oui && Corps) Corps.Arreter();
            vie.enabled = oui;
        }
        public Sprite Visage => visage;
        public bool Recrute { get; private set; }
        public Recipient Seau { get; private set; }

        // ───── Ses TÂCHES (2026-11-21 ; revu le 2026-11-27, maquette validée « Tâches des employés ») ─────
        // Une tâche du PC (au plus TachesMax, 2) = UNE ZONE + jusqu'à 2 choses à REMPLIR (abreuvoir, mangeoire, râtelier) + EN PLUS,
        // s'il le faut, RAMASSER LES ŒUFS (ne compte pas dans les 2). Chaque chose est un TRAVAIL (TacheEmploye : son objet, sa provision) ;
        // « taches » est la liste de tous ses travaux (il fait le plus urgent), chacun rangé dans sa tâche du PC (TacheEmploye.Groupe).

        readonly List<TacheEmploye> taches = new List<TacheEmploye>();
        // la zone de chaque tâche du PC (elle existe avant qu'on coche quoi que ce soit)
        readonly Component[] zonesTaches = new Component[4];
        public IReadOnlyList<TacheEmploye> Taches => taches;
        public int TachesMax => Mathf.Clamp(reglages.tachesMaxEmploye, 1, 4);
        public const int RemplirMax = 2;

        public Component ZoneDeTache(int groupe) => groupe >= 0 && groupe < TachesMax ? zonesTaches[groupe] : null;
        public List<TacheEmploye> TravauxDe(int groupe)
        {
            var liste = new List<TacheEmploye>();
            foreach (var t in taches) if (t.Groupe == groupe) liste.Add(t);
            // les choses à remplir d'abord, les œufs en dernier
            liste.Sort((a, b) => (a.Ramasse ? 1 : 0) - (b.Ramasse ? 1 : 0));
            return liste;
        }
        public int RemplirDans(int groupe) { int n = 0; foreach (var t in taches) if (t.Groupe == groupe && !t.Ramasse) n++; return n; }
        // Une tâche du PC prête : sa zone, au moins une chose, et chaque chose complète.
        public bool TacheComplete(int groupe)
        {
            if (!ZoneDeTache(groupe)) return false;
            bool une = false;
            foreach (var t in taches) if (t.Groupe == groupe) { if (!t.Complete) return false; une = true; }
            return une;
        }
        // Le nom d'une tâche du PC : « Remplir la mangeoire + Ramasser les œufs ».
        public string NomDeTache(int groupe)
        {
            var mots = new List<string>();
            foreach (var t in TravauxDe(groupe)) mots.Add(TacheEmploye.Travail(t.type));
            return string.Join(" + ", mots);
        }

        // Peut-il prendre ce travail de plus dans cette tâche ? (2 à remplir au plus ; les œufs une fois, en plus)
        public bool PeutPrendre(int groupe, TypeTache type)
        {
            if (groupe < 0 || groupe >= TachesMax) return false;
            if (type == TypeTache.Oeufs) { foreach (var t in taches) if (t.Groupe == groupe && t.Ramasse) return false; return true; }
            return RemplirDans(groupe) < RemplirMax;
        }

        public void RetirerTache(TacheEmploye tache)
        {
            if (!taches.Remove(tache)) return;
            // Sa brouette (foin) n'est plus à lui s'il ne la pousse pas.
            if (tache.Prise is Brouette b && b == brouette && !pousse) brouette = null;
            Evenement?.Invoke(this, $"travail retiré{(tache.TypeConnu ? " : " + TacheEmploye.Travail(tache.type) : "")}");
        }

        // Toute une tâche du PC : sa zone et ses travaux.
        public void RetirerGroupe(int groupe)
        {
            foreach (var t in TravauxDe(groupe)) RetirerTache(t);
            if (groupe >= 0 && groupe < zonesTaches.Length) zonesTaches[groupe] = null;
        }

        // 1. La zone d'une tâche du PC (un poulailler, un pâturage, un box). Une autre zone efface ce qu'il y faisait.
        public bool ReglerZone(int groupe, Component zone)
        {
            if (groupe < 0 || groupe >= TachesMax || !TacheEmploye.EstZone(zone)) return false;
            if (zonesTaches[groupe] != zone) foreach (var t in TravauxDe(groupe)) RetirerTache(t);
            zonesTaches[groupe] = zone;
            return true;
        }

        // 2. Cocher / décocher une chose à faire dans la zone (un abreuvoir, un râtelier, une mangeoire ; le poulailler : ses œufs).
        // Faux : ce n'est pas un lieu de la zone, ou il n'y a plus de place (2 à remplir ; les œufs en plus).
        // UNE TÂCHE = UNE SEULE PERSONNE (2026-12-29, Benjamin : « c'est pas possible que 2 employés peuvent prendre la même tâche ») : faux si un autre, présent au
        // ranch, l'a déjà. Celui qui l'a est en livraison : elle change de mains, et il rentre sans elle (« on fait le A alors »).
        public bool Cocher(int groupe, Component lieu)
        {
            var zone = ZoneDeTache(groupe);
            if (!zone || !TacheEmploye.LieuxDe(zone).Contains(lieu) || !TacheEmploye.TypeDe(lieu, out var type)) return false;
            foreach (var t in TravauxDe(groupe))
                if (t.Lieu == lieu) { RetirerTache(t); return true; }
            if (!PeutPrendre(groupe, type)) return false;
            if (PrisParUnAutre(lieu)) return false;
            foreach (var e in tous) if (e != this) e.LaisserSaTache(lieu, nom);
            var tache = new TacheEmploye { Groupe = groupe, Zone = zone, type = type, Lieu = lieu };
            taches.Add(tache);
            Evenement?.Invoke(this, $"nouveau travail : {TacheEmploye.Travail(type)}");
            return true;
        }

        // Un autre salarié, présent au ranch, s'en occupe déjà.
        public bool PrisParUnAutre(Component lieu)
        {
            foreach (var e in tous)
                if (e != this && e.Recrute && !e.EnLivraison && e.taches.Exists(t => t.Lieu == lieu)) return true;
            return false;
        }

        void LaisserSaTache(Component lieu, string aQui)
        {
            foreach (var t in taches.FindAll(t => t.Lieu == lieu))
            {
                RetirerTache(t);
                if (TravauxDe(t.Groupe).Count == 0) RetirerGroupe(t.Groupe);
                Evenement?.Invoke(this, $"en livraison : sa tâche est donnée à {aQui}");
            }
        }

        // 2. Le rangement où il prend ses objets (armoire, coffre), ou la brouette (foin : retirée à l'employé qui l'avait).
        public bool ReglerPrise(TacheEmploye tache, Component prise)
        {
            if (!taches.Contains(tache) || !(prise is Stockage || prise is Brouette)) return false;
            if (tache.TypeConnu && !TacheEmploye.PriseConvient(tache.type, prise)) return false;
            if (prise is Brouette nouvelle)
            {
                if (pousse) return false;
                foreach (var autre in tous)
                    if (autre != this && !autre.pousse)
                        foreach (var t in autre.taches)
                            if (t.Prise == nouvelle) t.Prise = null;
            }
            tache.Prise = prise;
            return true;
        }

        // 4. La provision : une source (eau), une grange (foin) ; pour les œufs, le rangement où il pose les paniers pleins.
        public bool ReglerProvision(TacheEmploye tache, Component provision)
        {
            if (!taches.Contains(tache)) return false;
            if (tache.AvecDepot)
            {
                if (provision is not Stockage depot) return false;
                tache.Depot = depot;
                return true;
            }
            if (!tache.AvecProvision) return false;
            if (tache.type == TypeTache.Eau ? provision is not Source : provision is not Grange) return false;
            tache.Provision = provision;
            return true;
        }

        // Une tâche d'un autre salarié (ou de lui) sur cet endroit (null : personne).
        public static Employe QuiSOccupeDe(Component lieu, out TacheEmploye laTache)
        {
            foreach (var e in tous)
                if (e.Recrute)
                    foreach (var t in e.taches)
                        if (t.Lieu == lieu) { laTache = t; return e; }
            laTache = null;
            return null;
        }
        // Ce qu'il fait en ce moment (affiché dans son menu).
        // (2026-12-03, Benjamin : « il met aussi longtemps à faire les tâches, il est lent » : chaque changement est écrit, avec l'heure du
        // jeu et où il est, dans Logs/Tests/employes.txt : on voit où passe son temps)
        public string Activite
        {
            get => activite;
            private set
            {
                if (value == activite) return;
                activite = value;
                NoterActivite(value);
            }
        }
        string activite = "";
        float debutActivite;
        Vector3 departActivite;

#if UNITY_EDITOR
        static bool journalEmployesOuvert;
        const string JournalEmployes = "Logs/Tests/employes.txt";
#endif

        void NoterActivite(string nouvelle)
        {
#if UNITY_EDITOR
            if (!Application.isPlaying) return;
            try
            {
                if (!journalEmployesOuvert)
                {
                    journalEmployesOuvert = true;
                    System.IO.Directory.CreateDirectory("Logs/Tests");
                    System.IO.File.WriteAllText(JournalEmployes, $"Employés — {System.DateTime.Now:yyyy-MM-dd HH:mm:ss}\n");
                }
                var p = transform.position;
                float duree = Time.time - debutActivite, marche = Vector3.Distance(departActivite, p);
                string chez = TerrainDeTravail && TerrainDeTravail.Contient(p) ? "sur son terrain" : "HORS DE SON TERRAIN";
                System.IO.File.AppendAllText(JournalEmployes, $"[{Time.time:0.0} s, {(temps ? temps.HeureAffichee : "?")}] {nom} ({p.x:0},{p.z:0}, {chez}) : " +
                    $"« {nouvelle} » (le précédent a duré {duree:0.0} s, {marche:0} m parcourus)\n");
            }
            catch (System.Exception) { }
#endif
            debutActivite = Time.time;
            departActivite = transform.position;
        }

        // Son salaire par jour : celui conclu à l'embauche (selon le statut social du joueur et la négociation) ; sinon celui des réglages.
        public int Salaire => salaireConclu > 0 ? salaireConclu : reglages.salaireEmploye;
        int salaireConclu;

        // ───── L'embauche : le salaire qu'il demande selon le statut social du joueur, et la négociation (2026-11-23, Benjamin) ─────

        // La RENOMMÉE du joueur (0 à 100, toute la ville) : c'est elle qui fixe le salaire qu'il demande (2026-11-23, Benjamin : le
        // « statut social » de la négociation, c'est la Renommée, pas le respect d'un clan).
        public float RenommeeDuJoueur => Renommee.ValeurDe(null);

        // Le palier de la Renommée : -1 bas (il demande plus), 0 milieu, 1 haut (il demande moins).
        int Palier => RenommeeDuJoueur < reglages.renommeePalierBas ? -1 : RenommeeDuJoueur >= reglages.renommeePalierHaut ? 1 : 0;

        // Le salaire par jour qu'il demande au joueur.
        public int SalaireDemande => Mathf.Max(1, Mathf.RoundToInt(reglages.salaireEmploye *
            (Palier < 0 ? 1f + reglages.majorationStatutBas : Palier > 0 ? 1f - reglages.remiseStatutHaut : 1f)));

        // La négociation (2026-11-23, Benjamin) : une CHANCE d'accepter (palier de Renommée, « −10 % » ou « −25 % », un peu plus s'il est
        // loyal de caractère) ; s'il accepte une baisse, sa loyauté de départ baisse d'autant (ReglagesRanch > Employés).
        Vector2 ChancesNegociation => Palier < 0 ? reglages.chanceNegociationBas : Palier > 0 ? reglages.chanceNegociationHaut : reglages.chanceNegociationMoyen;
        Vector2 PertesNegociation => Palier < 0 ? reglages.perteLoyauteNegociationBas : Palier > 0 ? reglages.perteLoyauteNegociationHaut : reglages.perteLoyauteNegociationMoyen;

        // La chance qu'il accepte cette baisse (0 à 1), et la loyauté de départ qu'il perdrait.
        public float ChanceDAccepter(float baisse)
        {
            float chance = baisse <= 0.15f ? ChancesNegociation.x : ChancesNegociation.y;
            return Mathf.Clamp01(chance * (0.8f + 0.4f * CaracterePnj.De(transform).loyaute / 100f));
        }
        public float PerteDeLoyaute(float baisse) => baisse <= 0.15f ? PertesNegociation.x : PertesNegociation.y;
        // Il a refusé une offre : on ne peut plus lui demander de travailler avant « joursApresRefusEmbauche » jour(s).
        int jourRefus = -1000;
        public bool RefuseAujourdhui => Jour - jourRefus < reglages.joursApresRefusEmbauche;
        // La dernière offre a-t-elle été acceptée (le dialogue lit la réponse juste après) ?
        public bool OffreAcceptee { get; private set; }

        // Le joueur accepte son prix : il est embauché à ce salaire.
        public void EmbaucherAuPrixDemande()
        {
            if (Recrute || RefuseAujourdhui) return;
            salaireConclu = SalaireDemande;
            Evenement?.Invoke(this, $"embauche au prix demandé : {salaireConclu} $/jour (Renommée du joueur {RenommeeDuJoueur:0})");
            Embaucher();
        }

        // Le salaire que le joueur propose en baissant de « baisse » (0,1 = 10 %) : le montant affiché dans le choix du dialogue.
        public int SalairePropose(float baisse) => Mathf.Max(1, Mathf.RoundToInt(SalaireDemande * (1f - baisse)));

        // Le joueur propose « baisse » de moins (0,1 = 10 %) : un tirage (ChanceDAccepter). Accepté : il est embauché à ce salaire, avec une
        // loyauté de départ plus basse (PerteDeLoyaute) ; refusé : on ne peut plus lui demander de travailler de la journée.
        public bool Proposer(float baisse)
        {
            OffreAcceptee = false;
            if (Recrute || RefuseAujourdhui) return false;
            int prix = SalaireDemande, offre = SalairePropose(baisse);
            float chance = ChanceDAccepter(baisse), perte = PerteDeLoyaute(baisse);
            OffreAcceptee = UnityEngine.Random.value < chance;
            Evenement?.Invoke(this, $"négociation : demande {prix} $, offre {offre} $ (−{baisse:P0}), chance d'accepter {chance:P0} " +
                                    $"(Renommée du joueur {RenommeeDuJoueur:0}) → {(OffreAcceptee ? $"ACCEPTE, loyauté de départ −{perte:0}" : "REFUSE, plus de demande aujourd'hui")}");
            if (!OffreAcceptee)
            {
                jourRefus = Jour;
                return false;
            }
            salaireConclu = offre;
            Embaucher();
            // payé moins qu'il ne voulait : il commence moins loyal (et sa loyauté n'est verrouillée que si elle reste assez haute)
            float trait = loyaute;
            loyaute = Mathf.Clamp(loyaute - perte, 0f, 100f);
            loyauteVerrouillee = loyaute >= reglages.seuilVerrouLoyaute;
            Evenement?.Invoke(this, $"loyauté de départ après la négociation : {loyaute:0}{(loyauteVerrouillee ? " (verrouillée)" : "")}");
            // la baisse se voit : de sa loyauté s'il avait eu son prix, à celle de l'offre acceptée
            BarreLoyaute.Montrer(this, trait, loyaute, true);
            return true;
        }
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
                if (DuVoisin) return EnService ? null : "chez lui, pour la nuit";   // (EmployeVoisin)
                if (!Recrute) return "pas embauché";
                if (EnLivraison) return "en livraison";
                // (2026-12-29, l'essai du ranch dans la forêt) ils mangent au lieu d'être payés, et vont au travail donné au PC (EmployeForet)
                if (ForetRanch.Actuelle)
                {
                    if (!EnService) return $"hors service (il travaille {Horaires})";
                    if (AttendSaPaie) return "attend sa paie du jour";
                    if (!AMange) return "n'a rien à manger";
                    if (VaTravailler) return null;
                }
                else if (!PayeAujourdhui) return "attend sa paie du jour";
                if (Rale) return $"râle : il ne travaille pas aujourd'hui (loyauté {loyaute:0})";
                if (!EnService) return $"hors service (il travaille {Horaires})";
                if (taches.Count == 0) return "attend une tâche";
                if (!taches.Exists(t => t.Complete)) return "attend que sa tâche soit complète";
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
            if (ForetRanch.Actuelle)
            {
                if (EnService && AttendSaPaie) return "Tu ne m'as pas payé aujourd'hui.";
                if (EnService && !AMange) return "Je n'ai rien à manger.";
            }
            else if (!PayeAujourdhui) return "Tu ne m'as pas payé aujourd'hui.";
            if (Rale) return "J'en ai marre. Aujourd'hui, je ne fais rien.";
            if (!EnService)
            {
                string debut = Temps.FormatHeure(reglages.heureDebutTravail);
                return Heure < reglages.heureDebutTravail ? $"Je commence à {debut}." : $"Ma journée est finie, je reprends demain à {debut}.";
            }
            if (taches.Count == 0) return "Tu ne m'as donné aucune tâche.";
            if (!taches.Exists(t => t.Complete)) return "Il me manque quelque chose pour ma tâche : regarde à l'ordinateur.";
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
            peutAgir = !DuVoisin;
            return DuVoisin ? null : $"Parler à {nom}";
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
            // Il a un dialogue (2026-11-18 : on embauche par le système de dialogue, « Est-ce que ça vous intéresserait de travailler pour
            // moi ? ») : c'est lui qui parle. Sinon, l'ancienne conversation codée (Marcel).
            var dialogue = GetComponentInChildren<DialoguePnj>();
            if (dialogue && dialogue.PeutParler)
            {
                dialogue.Interagir(mains);
                // à un employé, on voit sa loyauté pendant toute la conversation ; un candidat : seulement au moment de la négociation
                // (DialoguesEmploye.MontrerStatutSocial ; 2026-11-24, Benjamin)
                if (Recrute) BarreLoyaute.Montrer(this, loyaute, loyaute, true);
                return;
            }
            if (!Recrute)
            {
                // L'embauche ne coûte rien : il faut ensuite le payer au PC pour qu'il travaille.
                MenuDialogue.Ouvrir(mains, nom, $"Bonjour ! Je cherche du travail, pour {Salaire} € par jour.",
                    ("T'embaucher", () =>
                    {
                        Embaucher();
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
        // ───── Son TERRAIN (2026-11-18, Benjamin : « dans le dialogue, le joueur lui dit à quel terrain aller ») : la propriété où il travaille
        // (carte Faire… « Lui dire sur quel terrain travailler », DialoguesEmploye). Il attend ses ordres devant la maison (le PC) de ce
        // terrain ; un terrain sans maison : en son milieu. Aucun terrain donné : devant le premier PC trouvé, comme avant. ─────
        ZoneRanch terrain;
        public ZoneRanch Terrain => terrain;

        // IL RESTE SUR SON TERRAIN (2026-12-03, Benjamin : « s'il est attribué à un terrain, il reste que sur ce terrain-là ; s'il n'a plus de
        // place, il ne va pas ranger à l'autre bout de la carte ») : tout ce qu'il prend, range ou remplit est sur le terrain où il est affecté
        // (sans terrain donné : le terrain du joueur, celui de son PC).
        public ZoneRanch TerrainDeTravail => terrain ? terrain : ZoneRanch.DuJoueur();
        public bool SurSonTerrain(Component c) => c && TerrainDeTravail && TerrainDeTravail.Contient(c.transform.position);

        public void Affecter(ZoneRanch nouveau)
        {
            terrain = nouveau;
            posteGarde = null;
            prochaineRecherchePoste = 0f;
            Evenement?.Invoke(this, $"envoyé sur « {(nouveau ? nouveau.Nom : "aucun terrain")} »");
        }

        // Le poste de gestion (le PC de la maison) : celui de son terrain (un PC actif), sinon le premier ; cherché une fois, puis gardé.
        PosteDeGestion posteGarde;
        // Pas de PC trouvé : on ne refait pas la recherche (toute la scène) avant 5 s.
        float prochaineRecherchePoste;
        PosteDeGestion Poste
        {
            get
            {
                if (posteGarde) return posteGarde;
                if (Time.time < prochaineRecherchePoste) return null;
                foreach (var p in FindObjectsByType<PosteDeGestion>(FindObjectsSortMode.None))
                    if (p && (!terrain || p.Zone == terrain)) return posteGarde = p;
                prochaineRecherchePoste = Time.time + 5f;
                return null;
            }
        }

        Vector3 PointAttente
        {
            get
            {
                if (ForetRanch.Actuelle) return ForetRanch.Actuelle.PlaceDAttente(this);   // (l'essai du ranch dans la forêt)
                var poste = Poste;
                if (!poste && terrain)
                {
                    Vector3 milieu = terrain.transform.position;
                    milieu.y = transform.position.y;
                    return milieu;
                }
                if (!poste) return maison;
                int rang = 0;
                foreach (var e in tous)
                {
                    if (e == this) break;
                    if (e.Recrute) rang++;
                }
                var maisonDuPc = MaisonDe(poste);
                Vector3 point;
                // (2026-12-08, Benjamin : « quand je suis dans la cabane, les employés me bloquent et je ne peux plus sortir ») : la petite
                // maison n'a pas de PorteMaison, le point se calculait depuis le PC (4,5 m devant l'écran) et tombait PILE dans l'ouverture
                // de la porte (x de -0,6 à 0,6 ; employés à -0,5 et 0,7). Maintenant : devant la façade (+Z de la maison), À GAUCHE de la
                // porte, à 0,8 m de son emprise : le passage reste libre.
                // (2026-12-29, « ils bloquent l'entrée, je ne peux pas passer ») : pareil pour une maison posée dans la scène, sans Deplacable.
                if (maisonDuPc != poste.transform)
                {
                    MesurerLaMaison(maisonDuPc, out var centre, out var taille);
                    var local = new Vector3(centre.x - 2.2f - rang * 1.2f, 0f, centre.y + taille.y / 2f + 0.8f);
                    point = maisonDuPc.position + Quaternion.Euler(0f, maisonDuPc.eulerAngles.y, 0f) * local;
                }
                else point = maisonDuPc.TransformPoint(new Vector3(-1.5f + rang * 1.2f, 0f, 4.5f));
                point.y = transform.position.y;
                return point;
            }
        }

        // Son emprise au sol : celle du Deplacable, sinon mesurée une fois sur ses maillages.
        Transform maisonMesuree;
        Vector2 centreMaison, tailleMaison;
        void MesurerLaMaison(Transform laMaison, out Vector2 centre, out Vector2 taille)
        {
            if (laMaison.GetComponent<Deplacable>() is { } d) { centre = d.CentreEmprise; taille = d.Emprise; return; }
            if (maisonMesuree != laMaison)
            {
                Deplacable.EmpriseDe(laMaison.gameObject, out centreMaison, out tailleMaison);
                maisonMesuree = laMaison;
            }
            centre = centreMaison;
            taille = tailleMaison;
        }

        // La maison du PC : le plus petit parent du PC qui contient la porte de la maison (2026-11-27, Benjamin : « il s'en va… est-ce
        // qu'il sait où est le terrain ? » : c'était transform.root, juste dans la scène d'essai où la maison est à la racine ; dans la carte,
        // la racine est un grand objet de la carte, et le point « devant la maison » tombait ailleurs). Sans porte : le PC lui-même.
        // D'abord le plus petit parent déplaçable au PC (la maison elle-même : la petite maison n'a pas de PorteMaison, 2026-12-08).
        // Sinon, celui qui contient aussi le lit ou l'armoire : les petites maisons posées dans une scène n'ont ni l'un ni l'autre (2026-12-29).
        static Transform MaisonDe(PosteDeGestion poste)
        {
            for (var t = poste.transform; t; t = t.parent)
                if (t.GetComponent<Deplacable>() && !t.GetComponent<Paturage>()) return t;
            for (var t = poste.transform; t; t = t.parent)
                if (t.GetComponentInChildren<PorteMaison>(true) || t.GetComponentInChildren<Lit>(true) || t.GetComponentInChildren<Armoire>(true)) return t;
            return poste.transform;
        }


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
                case BoxCheval b:
                    if (b.Bac && !b.Bac.RelieALaSource) liste.Add(b.Bac);
                    if (b.Manger) liste.Add(b.Manger);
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

        // ───── Sa brouette (tâche du foin) : celle de la tâche, il va la prendre là où elle est ─────

        // La brouette de la tâche du foin en cours (celle qu'il va chercher, ou qu'il pousse).
        Brouette brouette;
        // Vrai pendant qu'il la pousse (elle est placée devant lui à chaque image).
        bool pousse;
        public Brouette Brouette => brouette;

        // Libre pour lui : dans le monde, ni dans les mains du joueur, ni poussée par un autre.
        bool BrouetteLibre(Brouette b) => b && b.gameObject.activeInHierarchy && !b.PousseeParLeJoueur && (!b.Employe || b.Employe == this);
        bool BrouetteDisponible => BrouetteLibre(brouette);

        // L'employé dont une tâche utilise cette brouette (null : personne).
        public static Employe AQuiEst(Brouette b)
        {
            foreach (var e in tous)
                if (e.Recrute)
                    foreach (var t in e.taches)
                        if (t.Prise == b) return e;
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

        // La grange où il va charger (ou charge) sa brouette : la place devant le stock est à lui jusqu'à ce qu'il reparte.
        Grange chargeA;
        bool UnAutreCharge(Grange grange)
        {
            foreach (var e in tous) if (e != this && e.chargeA == grange) return true;
            return false;
        }

        // Un tour complet : prendre la brouette, la charger à la grange, la vider dans le râtelier, la ramener.
        // Seul un renvoi l'interrompt (il ne laisse pas la brouette au milieu du ranch à la fin de sa journée).
        IEnumerator Nourrir(Ratelier ratelier, Grange choisie)
        {
            Func<bool> renvoye = () => !Recrute || EnLivraison;
            // la grange de la tâche (sa provision) ; sans elle, la plus proche
            var grange = choisie && choisie.EmplacementBrouette ? choisie : GrangeLaPlusProche();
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
                // un seul à la fois devant le stock (2026-11-24) : sinon deux brouettes se garent l'une dans l'autre
                while (!renvoye() && UnAutreCharge(grange))
                {
                    Activite = "attend son tour";
                    yield return null;
                }
                if (renvoye()) yield break;
                chargeA = grange;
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
                chargeA = null;
            }

            // Au râtelier : il la vide d'un coup, comme le joueur (dans un box, trop étroit : voir ViderAuBox).
            bool rienCharge = brouette.Contenu.Vide;
            if (!rienCharge && ZoneDe(ratelier.transform.position) is BoxCheval box)
            {
                yield return ViderAuBox(ratelier, box, renvoye);
                if (renvoye() || !pousse) yield break;
            }
            else if (!rienCharge)
            {
                var zone = ZoneDe(ratelier.transform.position);
                Activite = $"apporte du foin {NomDeZone(zone, dans: true)}";
                var forme = Abreuvoir.BoiteDesMeshes(ratelier.transform);
                Vector3 place = PlaceDevant(ratelier.transform, forme, zone, DistanceBrouette + 0.4f);
                // (2026-12-22) pris dans la clôture : il le remplit du dehors, sans entrer chez les bêtes (elles mangent du côté +Z)
                if (zone && zone.GetComponent<PaturageCloture>())
                {
                    Vector3 dehors = ratelier.transform.TransformPoint(forme.center) - ratelier.transform.forward * (forme.extents.z + DistanceBrouette + 0.4f);
                    dehors.y = transform.position.y;
                    if (PlaceLibre(dehors)) { place = dehors; zone = null; }
                }
                yield return Rejoindre(place, zone, renvoye);
                if (renvoye()) yield break;
                Regarder(ratelier.transform.TransformPoint(forme.center));
                yield return Attendre(0.4f, renvoye);
                if (renvoye() || !brouette) yield break;   // (parti en livraison à cet instant : la brouette n'est plus à lui)
                var charge = brouette.Contenu;
                charge.Retirer(ratelier.Deposer(charge.nourriture, charge.quantite, charge.age));
                yield return Attendre(0.4f, renvoye);
            }

            // Il la ramène là où il l'a prise.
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

        // Le foin d'un box (2026-11-25, Benjamin : la brouette rentrait dans le cheval, l'employé montait dans le bac) : la brouette reste
        // dans l'allée, à côté de la porte ; il entre à pied, une brassée de foin à la main, autant de fois qu'il faut, puis reprend la brouette.
        IEnumerator ViderAuBox(Ratelier ratelier, BoxCheval box, Func<bool> renvoye)
        {
            Activite = $"apporte du foin {NomDeZone(box, dans: true)}";
            Vector3 place = box.transform.TransformPoint(new Vector3(-DistanceBrouette, 0f, box.Taille.y * 0.5f + 0.95f));
            place.y = transform.position.y;
            var sens = Quaternion.LookRotation(Vector3.ProjectOnPlane(-box.transform.right, Vector3.up));
            yield return Rejoindre(DerriereLaBrouette(place, sens), null, renvoye);
            if (renvoye() || !pousse) yield break;
            Regarder(place);
            yield return Attendre(0.8f, renvoye);
            if (renvoye() || !pousse) yield break;
            LacherBrouette(place, sens);

            var forme = Abreuvoir.BoiteDesMeshes(ratelier.transform);
            while (!renvoye() && BrouetteDisponible && !brouette.Contenu.Vide)
            {
                var charge = brouette.Contenu;
                var nourriture = charge.nourriture;
                float age = charge.age;
                if (!ratelier.Contenu.Accepte(nourriture)) break;
                float quantite = Mathf.Min(reglages.capaciteFourche, ratelier.Contenu.QuantiteMax(nourriture, ratelier.CapacitePlace));
                if (quantite < 0.5f) break;
                Regarder(brouette.transform.position);
                yield return Attendre(0.5f, renvoye);
                if (renvoye() || !BrouetteDisponible) break;
                float pris = charge.Retirer(quantite);
                var brassee = Brassee();
                yield return Rejoindre(PlaceDevant(ratelier.transform, forme, box, 0.45f), box, renvoye);
                float depose = 0f;
                if (!renvoye())
                {
                    Regarder(ratelier.transform.TransformPoint(forme.center));
                    yield return Attendre(0.5f, renvoye);
                    if (!renvoye()) depose = ratelier.Deposer(nourriture, pris, age);
                }
                if (brassee) Destroy(brassee);
                // ce qui n'est pas entré retourne dans la brouette
                if (pris - depose > 0.01f && brouette) brouette.Contenu.Ajouter(nourriture, pris - depose, age, brouette.CapacitePlace);
                if (renvoye()) yield break;
                yield return Rejoindre(DerriereLaBrouette(place, sens), null, renvoye);
                if (depose <= 0f) break;
            }
            if (renvoye() || !BrouetteDisponible) yield break;
            PrendreBrouette();
        }

        // La brassée de foin, dans sa main.
        GameObject Brassee()
        {
            var o = GameObject.CreatePrimitive(PrimitiveType.Cube);
            o.name = "Brassée de foin";
            Destroy(o.GetComponent<Collider>());
            foreach (var r in brouette.GetComponentsInChildren<Renderer>(true))
                if (r.name == "Foin") { o.GetComponent<Renderer>().sharedMaterial = r.sharedMaterial; break; }
            var animator = GetComponentInChildren<Animator>();
            var os = animator && animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.RightHand) : null;
            o.transform.SetParent(os ? os : Main, false);
            o.transform.localPosition = Vector3.zero;
            var parent = o.transform.parent.lossyScale;
            o.transform.localScale = new Vector3(0.4f / Mathf.Max(0.001f, parent.x), 0.25f / Mathf.Max(0.001f, parent.y), 0.3f / Mathf.Max(0.001f, parent.z));
            return o;
        }

        // ───── Son seau (tâche de l'eau) : il le prend dans le rangement de la tâche, et l'y range en fin de journée ─────

        // Un seau (ou une bonbonne) qu'il a, ou un dans ce rangement.
        bool SeauDisponible(Stockage ou) => Seau || SeauDans(ou, out _);

        static bool SeauDans(Stockage ou, out Recipient trouve)
        {
            trouve = null;
            if (!ou) return false;
            for (int i = 0; i < ou.NombreCases; i++)
                if (ou.Case(i) is Recipient r)
                {
                    trouve = r;
                    return true;
                }
            return false;
        }

        // Rien n'est à l'abri : un seau à ranger (hors service, ou plus de tâche de l'eau), s'il y a de la place quelque part.
        bool SeauARanger => Recrute && Seau && (Empeche() || !taches.Exists(t => t.TypeConnu && t.type == TypeTache.Eau)) && OuRanger() && Time.time >= prochainRangement;
        float prochainRangement;

        // Le rangement de sa tâche de l'eau s'il a de la place, sinon l'armoire la plus proche qui en a (null : tout est plein).
        Stockage OuRanger() => OuRanger(RangementDe(TypeTache.Eau));

        Stockage OuRanger(Stockage prefere)
        {
            if (prefere && prefere.CaseLibrePour(Seau) >= 0 && SurSonTerrain(prefere)) return prefere;
            Stockage choisi = null;
            // (2026-12-03 : il allait ranger son seau dans l'armoire la plus proche de TOUTE la carte, chez Stanley : seulement sur SON
            // terrain ; plus de place sur son terrain : il garde son seau)
            foreach (var a in Armoire.Toutes)
                if (a.CaseLibrePour(Seau) >= 0 && SurSonTerrain(a) && (!choisi || (a.Devant - transform.position).sqrMagnitude < (choisi.Devant - transform.position).sqrMagnitude))
                    choisi = a;
            return choisi;
        }

        // Le rangement de sa première tâche de ce type (null : aucun).
        Stockage RangementDe(TypeTache type)
        {
            foreach (var t in taches) if (t.type == type && t.Rangement) return t.Rangement;
            return null;
        }

        // Il va au rangement, l'ouvre, prend un seau et le referme.
        IEnumerator ChercherSeau(Stockage ou)
        {
            if (!SeauDans(ou, out _)) yield break;
            Activite = $"va chercher un seau {(ou is Armoire ? "à l'armoire" : "au coffre")}";
            yield return Rejoindre(ou.Devant, null, Empeche);
            if (Empeche() || !ou) yield break;
            Regarder(ou.transform.position);
            ou.Ouvert = true;
            yield return Attendre(0.5f, () => false);
            if (!EnLivraison && SeauDans(ou, out var seau))
            {
                int pris = ou.CaseDe(seau);
                ou.Remplacer(pris, null);
                ou.Reserver(pris, seau, this);   // (sa case lui reste gardée : 2026-12-03)
                seau.Porter(Main);
                Seau = seau;
                origineSeau = ou;
            }
            yield return Attendre(0.3f, () => false);
            ou.Ouvert = false;
        }

        // (2026-12-04, Benjamin : « je veux qu'il remette un objet là où il l'a pris ») : le rangement d'où il a pris son seau, son sac,
        // son panier ; sa case lui y est gardée (Stockage.Reserver). Plus là ou plein : comme avant.
        Stockage origineSeau, origineSac;

        static Stockage LaOuIlLAPris(Stockage origine, IObjetInventaire objet) =>
            origine && objet != null && origine.CaseLibrePour(objet) >= 0 ? origine : null;

        // Il range son seau là où il l'a pris (sinon dans sa réserve, ou l'armoire la plus proche qui a de la place).
        IEnumerator RangerSeau()
        {
            var ou = LaOuIlLAPris(origineSeau, Seau) ?? OuRanger();
            if (!ou)
            {
                prochainRangement = Time.time + 5f;
                yield break;
            }
            Activite = $"range {Seau.Nom} {(ou is Armoire ? "dans l'armoire" : "dans le coffre")}";
            yield return Rejoindre(ou.Devant, null, () => !Recrute || EnLivraison || !Seau);
            if (!Recrute || EnLivraison || !Seau) yield break;
            Regarder(ou.transform.position);
            ou.Ouvert = true;
            yield return Attendre(0.5f, () => false);
            if (Seau && ou.CaseLibrePour(Seau) >= 0)
            {
                ou.Remplacer(ou.CaseLibrePour(Seau), Seau);
                Seau = null;
                origineSeau = null;
            }
            else prochainRangement = Time.time + 5f;
            yield return Attendre(0.3f, () => false);
            ou.Ouvert = false;
        }

        // Il est renvoyé : ses affaires sont rendues, et il redevient un habitant.
        public void Renvoyer()
        {
            RentrerDeLivraison();
            RendreSesAffaires();
            Recrute = false;
            VieDHabitant(true);
            taches.Clear();
            Array.Clear(zonesTaches, 0, zonesTaches.Length);
            jourPaye = -1;
            salaireConclu = 0;
        }

        // Il s'arrête là (renvoyé, ou il part en livraison) : son seau retourne tout de suite dans sa réserve (ou une armoire qui a de la
        // place ; sinon posé à ses pieds).
        void RendreSesAffaires()
        {
            // Sa brouette reste là où elle est, et n'est plus à lui.
            if (pousse && brouette) LacherBrouette(brouette.transform.position, brouette.transform.rotation);
            brouette = null;
            chargeA = null;
            if (Seau)
            {
                var seau = Seau;
                Seau = null;
                var libre = LaOuIlLAPris(origineSeau, seau) ?? OuRanger();
                origineSeau = null;
                if (libre && libre.CaseLibrePour(seau) >= 0) libre.Remplacer(libre.CaseLibrePour(seau), seau);
                else seau.PoserA(transform.position + transform.right * 0.6f, transform.eulerAngles.y);
            }
            // Son panier retourne dans son coffre, son sac de graines dans l'armoire (pleins : posés à ses pieds).
            VerifierPanier();
            if (panier)
            {
                var coffre = coffreDuPanier;
                if (coffre && coffre.CaseLibrePour(panier) >= 0) coffre.Remplacer(coffre.CaseLibrePour(panier), panier);
                else panier.PoserA(transform.position - transform.right * 0.6f, transform.eulerAngles.y);
                panier = null;
                coffreDuPanier = null;
            }
            if (sac)
            {
                var libre = LaOuIlLAPris(origineSac, sac) ?? OuRanger(RangementDe(TypeTache.Graines));
                origineSac = null;
                if (libre && libre.CaseLibrePour(sac) >= 0) libre.Remplacer(libre.CaseLibrePour(sac), sac);
                else sac.PoserA(transform.position + transform.forward * 0.6f, transform.eulerAngles.y);
                sac = null;
            }
            // en voiture : il descend tout de suite
            if (passager != null) passager.Lever();
            passager = null;
            voitureVoulue = null;
        }

        // ───── Sa journée ─────

        IEnumerator Vivre()
        {
            while (true)
            {
                // Le joueur lui parle : il reste là, tourné vers lui, jusqu'à la fin de la conversation.
                while (EnConversation) yield return null;
                raison = null;
                if (DuVoisin) { yield return VivreChezLeVoisin(); continue; }
                // Dans une voiture de la livraison (EmployeLivraison) : il ne travaille pas ici.
                if (EnLivraison)
                {
                    Activite = "en livraison";
                    yield return attenteEmpeche;
                    continue;
                }
                // Le joueur l'emmène à son terrain en voiture (EmployePassager) : il monte, puis descend près du terrain.
                if (voitureVoulue)
                {
                    yield return Voyager();
                    continue;
                }
                // Fin de journée (ou plus soigneur) : son seau retourne à l'abri.
                if (SeauARanger)
                {
                    yield return RangerSeau();
                    continue;
                }

                SuivreSonTravail();
                if (DoitManger)
                {
                    yield return Manger();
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
                        yield return Rejoindre(attente, null, () => !Empeche() || SeauARanger || DoitManger);
                        // Tourné vers la porte : on le voit en sortant de la maison.
                        if (RienAManger) Regarder(ForetRanch.Actuelle.GardeManger.transform.position);
                        else if (Empeche() && Poste is { } poste) Regarder(MaisonDe(poste).position);
                    }
                    // Empêché : inutile de tout recalculer à chaque image.
                    yield return attenteEmpeche;
                    continue;
                }

                if (VaTravailler)
                {
                    yield return Travailler();
                    continue;
                }

                // La plus urgente de ses tâches qu'il peut faire (le niveau rapporté à son seuil ; les œufs : plus il y en a, plus c'est
                // urgent).
                var tache = TacheLaPlusUrgente(out string pourquoiRien, out string reponse);
                if (tache == null)
                {
                    // Le panier n'attend pas dans ses mains : il le range.
                    if (panier)
                    {
                        yield return RangerPanier();
                        continue;
                    }
                    Activite = pourquoiRien;
                    raison = reponse;
                    yield return AttendreALaMaison();
                    continue;
                }
                // L'objet qu'il tient et qui ne sert pas à cette tâche retourne d'abord à l'abri.
                if (panier && tache.type != TypeTache.Oeufs)
                {
                    yield return RangerPanier();
                    continue;
                }
                if (Seau && tache.type == TypeTache.Oeufs && OuRanger())
                {
                    yield return RangerSeau();
                    continue;
                }
                // ce qu'il est en train de remplir (le PC le montre : VisagesPC)
                EnTrainDe = tache.Lieu;
                switch (tache.type)
                {
                    case TypeTache.Foin:
                        brouette = (Brouette)tache.Prise;
                        yield return Nourrir((Ratelier)tache.Lieu, tache.Grange);
                        chargeA = null;
                        break;
                    case TypeTache.Graines:
                        yield return RemplirMangeoire((Mangeoire)tache.Lieu, tache.Rangement);
                        break;
                    case TypeTache.Oeufs:
                        yield return Ramasser(tache);
                        break;
                    default:
                        // Pas de seau en main : il en prend un dans le rangement de la tâche.
                        if (!Seau)
                        {
                            yield return ChercherSeau(tache.Rangement);
                            if (!Seau) { EnTrainDe = null; continue; }
                        }
                        if (!Seau.EstPlein) yield return RemplirSeau(tache.Source);
                        if (ArretEau()) { EnTrainDe = null; continue; }
                        yield return Verser((Abreuvoir)tache.Lieu);
                        break;
                }
                EnTrainDe = null;
            }
        }

        // Ce qu'il remplit en ce moment (l'abreuvoir, le râtelier, la mangeoire, le poulailler de la tâche en cours ; null : rien).
        public Component EnTrainDe { get; private set; }

        // LE TRAVAIL PRÉVU EST À LUI (2026-12-03, Benjamin : « si un employé a prévu une tâche, je ne peux pas faire cette tâche ; s'il a décidé
        // d'aller récupérer des œufs, je ne peux pas récupérer ces œufs-là ») : le salarié qui a choisi ce lieu (il y va ou le fait), sinon
        // null. Le joueur ne peut alors pas y faire le même geste (RamassageOeufs, Versement, RemplissageMangeoire, Ratelier).
        public static Employe QuiFait(Component lieu)
        {
            if (!lieu) return null;
            foreach (var e in tous)
                if (e && e.Recrute && e.EnTrainDe == lieu) return e;
            return null;
        }

        // La tâche complète qu'il peut faire maintenant et qui en a le plus besoin (null : rien ; « activite » et « reponse » disent
        // pourquoi : il manque quelque chose, ou tout est fait).
        TacheEmploye TacheLaPlusUrgente(out string activite, out string reponse)
        {
            TacheEmploye choisie = null;
            float meilleure = float.MaxValue;
            activite = "attend : tout est fait";
            reponse = "J'ai fini, tout est fait.";
            foreach (var t in taches)
            {
                if (!t.Complete) continue;
                float urgence = Urgence(t, out string manque, out string manqueReponse);
                if (manque != null) { activite = manque; reponse = manqueReponse; }
                if (urgence < meilleure) { meilleure = urgence; choisie = t; }
            }
            return choisie;
        }

        // Le besoin d'une tâche, rapporté à son seuil (plus petit = plus urgent ; MaxValue : rien à faire, ou impossible : « manque »
        // dit alors ce qui lui manque).
        float Urgence(TacheEmploye t, out string manque, out string manqueReponse)
        {
            manque = manqueReponse = null;
            switch (t.type)
            {
                case TypeTache.Eau:
                {
                    var a = (Abreuvoir)t.Lieu;
                    if (a.Niveau >= reglages.seuilAbreuvoirEmploye) return float.MaxValue;
                    if (!SeauDisponible(t.Rangement))
                    {
                        manque = $"il manque un seau dans {NomDuRangement(t.Rangement)}";
                        manqueReponse = $"Il n'y a pas de seau dans {NomDuRangement(t.Rangement)}.";
                        return float.MaxValue;
                    }
                    return a.Niveau / Mathf.Max(0.01f, reglages.seuilAbreuvoirEmploye);
                }
                case TypeTache.Foin:
                {
                    var r = (Ratelier)t.Lieu;
                    if (NiveauDe(r) >= reglages.seuilRatelierEmploye) return float.MaxValue;
                    if (!BrouetteLibre((Brouette)t.Prise))
                    {
                        manque = "sa brouette n'est pas disponible";
                        manqueReponse = "Ma brouette n'est pas disponible.";
                        return float.MaxValue;
                    }
                    return NiveauDe(r) / Mathf.Max(0.01f, reglages.seuilRatelierEmploye);
                }
                case TypeTache.Graines:
                {
                    var m = (Mangeoire)t.Lieu;
                    if (NiveauDe(m) >= reglages.seuilMangeoireEmploye) return float.MaxValue;
                    if (!(sac && !sac.Vide) && !SacDans(t.Rangement, out _))
                    {
                        manque = $"il manque un sac de graines dans {NomDuRangement(t.Rangement)}";
                        manqueReponse = $"Il n'y a plus de sac de graines dans {NomDuRangement(t.Rangement)}.";
                        return float.MaxValue;
                    }
                    return NiveauDe(m) / Mathf.Max(0.01f, reglages.seuilMangeoireEmploye);
                }
                default:
                {
                    var p = (Poulailler)t.Lieu;
                    if (p.Oeufs <= 0) return float.MaxValue;
                    if (!panier && TacheEmploye.ObjetsDans(TypeTache.Oeufs, t.Rangement) == 0)
                    {
                        manque = $"il n'y a pas de panier dans {NomDuRangement(t.Rangement)}";
                        manqueReponse = $"Il n'y a pas de panier vide dans {NomDuRangement(t.Rangement)}.";
                        return float.MaxValue;
                    }
                    // Plus il y a d'œufs par nid, plus c'est urgent (entre 1 et 0,2).
                    return Mathf.Lerp(1f, 0.2f, Mathf.Clamp01(p.Oeufs / (float)Mathf.Max(1, p.NombreDeNids)));
                }
            }
        }

        static string NomDuRangement(Stockage s) => !s ? "le rangement" : s is Armoire ? "l'armoire" : "le coffre";

        bool ArretEau() => Empeche() || !Seau;

        // Rien à faire : il retourne attendre devant la maison, et en repart dès qu'il y a du travail (son activité
        // dit pourquoi il attend).
        IEnumerator AttendreALaMaison()
        {
            Func<bool> repartir = () => Empeche() || ADuTravail() || SeauARanger || VaTravailler;
            var attente = PointAttente;
            if ((transform.position - attente).sqrMagnitude > 0.04f)
            {
                yield return Rejoindre(attente, null, repartir);
                // Tourné vers la porte : on le voit en sortant de la maison.
                if (!repartir() && Poste is { } poste) Regarder(MaisonDe(poste).position);
            }
            yield return Attendre(1f, repartir);
        }

        // Y a-t-il une de ses tâches qu'il peut faire maintenant ?
        bool ADuTravail() => TacheLaPlusUrgente(out _, out _) != null;

        static float NiveauDe(Ratelier r) => r.CapacitePlace > 0f ? r.Contenu.quantite / r.CapacitePlace : 1f;
        static float NiveauDe(Mangeoire m) => m.Contenance > 0f ? m.Contenu.quantite / m.Contenance : 1f;

        // ───── Les graines : un sac pris dans le rangement de la tâche ─────

        SacGraines sac;

        static bool SacDans(Stockage ou, out SacGraines trouve)
        {
            trouve = null;
            if (!ou) return false;
            for (int i = 0; i < ou.NombreCases; i++)
                if (ou.Case(i) is SacGraines s && !s.Vide)
                {
                    trouve = s;
                    return true;
                }
            return false;
        }

        IEnumerator RemplirMangeoire(Mangeoire mangeoire, Stockage ou)
        {
            // Un sac : celui qu'il porte encore, sinon un pris dans le rangement de la tâche.
            if (!sac || sac.Vide)
            {
                if (!SacDans(ou, out var nouveau)) yield break;
                var armoire = ou;
                Activite = $"va chercher un sac de graines {(armoire is Armoire ? "à l'armoire" : "au coffre")}";
                yield return Rejoindre(armoire.Devant, null, Empeche);
                if (Empeche()) yield break;
                Regarder(armoire.transform.position);
                armoire.Ouvert = true;
                yield return Attendre(0.5f, () => false);
                int place = armoire.CaseDe(nouveau);
                if (place >= 0 && !EnLivraison)
                {
                    armoire.Remplacer(place, null);
                    armoire.Reserver(place, nouveau, this);   // (sa case lui reste gardée)
                    nouveau.Porter(Main);
                    sac = nouveau;
                    origineSac = armoire;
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
            if (Empeche() || !sac) yield break;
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
                origineSac = null;
            }
            else if (sac) yield return BougerObjet(sac.transform, null, Quaternion.identity, 0.4f);
        }

        // ───── Les œufs : un panier pris dans le rangement de la tâche (d'office, le coffre du poulailler) ─────

        Panier panier;
        Stockage coffreDuPanier;
        public Panier Panier => panier;

        // (2026-12-08, Benjamin : « quand je veux prendre les œufs, le panier disparaît ; c'est à chaque fois un panier du coffre du
        // poulailler ») : au chargement, la sauvegarde remet le panier qu'il portait dans le coffre, mais il croyait encore le tenir ; le
        // joueur le prenait, puis le salarié le « rangeait » (caché) : il disparaissait des mains du joueur. Un panier qui n'est plus dans
        // SA main n'est plus le sien : il l'oublie (sans y toucher).
        void VerifierPanier()
        {
            if (!panier || panier.transform.parent == Main) return;
            Debug.Log($"Ranch : employé {Nom} : le panier qu'il croyait porter n'est plus dans sa main (« {(panier.transform.parent ? panier.transform.parent.name : "aucun")} ») : il l'oublie.", this);
            panier = null;
            coffreDuPanier = null;
        }

        // Au chargement : il reprend sa journée les mains libres (ce qu'il portait a été remis dans son rangement par la sauvegarde).
        void OublierCeQuIlPorte()
        {
            panier = null;
            coffreDuPanier = null;
            sac = null;
            origineSac = null;
            Seau = null;
            origineSeau = null;
        }

        IEnumerator Ramasser(TacheEmploye tache)
        {
            var poulailler = (Poulailler)tache.Lieu;
            VerifierPanier();
            // Panier plein : il le range ; pas de panier : il en prend un dans le rangement de la tâche.
            if (panier && panier.Plein)
            {
                yield return RangerPanier();
                yield break;
            }
            if (!panier)
            {
                var coffre = tache.Rangement;
                Panier vide = null;
                if (coffre)
                    for (int i = 0; i < coffre.NombreCases && !vide; i++)
                        if (coffre.Case(i) is Panier p && !p.Plein) vide = p;
                if (!vide)
                {
                    Activite = $"il n'y a pas de panier dans {NomDuRangement(coffre)}";
                    raison = $"Il n'y a pas de panier vide dans {NomDuRangement(coffre)}.";
                    yield return Attendre(2f, Empeche);
                    yield break;
                }
                Activite = $"prend un panier dans {NomDuRangement(coffre)}";
                yield return Rejoindre(coffre.Devant, null, Empeche);
                if (Empeche()) yield break;
                Regarder(coffre.transform.position);
                coffre.Ouvert = true;
                yield return Attendre(0.5f, () => false);
                int place = coffre.CaseDe(vide);
                if (place >= 0 && !EnLivraison)
                {
                    coffre.Remplacer(place, null);
                    coffre.Reserver(place, vide, this);   // (sa case lui reste gardée)
                    vide.Porter(Main);
                    panier = vide;
                    coffreDuPanier = coffre;
                }
                yield return Attendre(0.3f, () => false);
                coffre.Ouvert = false;
                yield break;
            }

            // Il ramasse, nid par nid, jusqu'à ce que le panier soit plein. Plein : il va le ranger, revient prendre un panier vide et
            // continue tant qu'il reste des œufs (la boucle de sa journée le ramène ici) ; plus d'œufs : il range le panier et passe à la suite.
            Activite = "ramasse les œufs";
            for (int i = 0; i < poulailler.NombreDeNids && panier && !panier.Plein; i++)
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
                    VerifierPanier();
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

        // Il range son panier LÀ OÙ IL L'A PRIS (2026-12-04, Benjamin : « je veux qu'il remette un objet là où il l'a pris » ; avant : dans
        // le rangement des œufs choisi au PC) ; sinon dans un rangement d'une de ses tâches des œufs ; tous pleins : à ses pieds.
        IEnumerator RangerPanier()
        {
            VerifierPanier();
            if (!panier) yield break;
            var coffre = LaOuIlLAPris(coffreDuPanier, panier);
            if (!coffre || coffre.CaseLibrePour(panier) < 0)
            {
                coffre = null;
                foreach (var t in taches)
                    if (t.TypeConnu && t.type == TypeTache.Oeufs)
                    {
                        if (t.Rangement && t.Rangement.CaseLibrePour(panier) >= 0) { coffre = t.Rangement; break; }
                    }
            }
            if (!coffre)
            {
                panier.PoserA(transform.position + transform.right * 0.6f, transform.eulerAngles.y);
                panier = null;
                yield break;
            }
            Activite = $"range son panier dans {NomDuRangement(coffre)}";
            yield return Rejoindre(coffre.Devant, null, () => !Recrute || EnLivraison);
            if (!Recrute || EnLivraison || !panier) yield break;
            Regarder(coffre.transform.position);
            coffre.Ouvert = true;
            yield return Attendre(0.5f, () => false);
            int place = coffre.CaseLibrePour(panier);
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

        IEnumerator RemplirSeau(Source source)
        {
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
                if (!objet || objet.parent != Main) yield break;
                float s = Mathf.SmoothStep(0f, 1f, t);
                Vector3 arrivee = cible ?? Main.position;
                Quaternion rotationArrivee = cible.HasValue ? rotation : Main.rotation;
                objet.SetPositionAndRotation(Vector3.Lerp(depart, arrivee, s), Quaternion.Slerp(rotationDepart, rotationArrivee, s));
                yield return null;
            }
            if (!objet || objet.parent != Main) yield break;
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
            // la clôture d'un TERRAIN entre lui et le but : par son portail (2026-11-27, Benjamin : « une fois arrivé, il n'ouvre pas la
            // barrière du terrain et tourne autour ; il peut ouvrir la barrière et la refermer »)
            if (PortailEntre(transform.position, but, out var portail, out var avant, out var apres))
            {
                yield return PasserLePortail(portail, avant, apres, arreter);
                if (arreter()) yield break;
            }
            if (zoneBut && ZoneDe(transform.position) != zoneBut)
            {
                yield return Traverser(zoneBut, false, arreter);
                if (arreter()) yield break;
            }
            yield return Marcher(but, arreter);
        }

        // Le portail d'un terrain (ZoneRanch) à passer pour aller de « de » à « a » : l'un est dans le terrain, l'autre dehors, et une barrière
        // (pas celle d'un pâturage ni d'un poulailler) est posée sur sa clôture (à moins de 4 m de son bord). « avant » / « apres » : les deux
        // côtés du portail, dans l'ordre du passage. Faux : rien à passer (ou pas de portail : il fait comme avant).
        static bool PortailEntre(Vector3 de, Vector3 a, out Barriere portail, out Vector3 avant, out Vector3 apres)
        {
            portail = null;
            avant = apres = default;
            foreach (var z in ZoneRanch.Toutes)
            {
                if (!z) continue;
                bool dedans = z.Contient(de);
                if (dedans == z.Contient(a)) continue;
                float meilleure = float.MaxValue;
                foreach (var b in Barriere.Toutes)
                {
                    if (!b || !b.gameObject.activeInHierarchy || b.GetComponentInParent<Paturage>() || b.GetComponentInParent<Poulailler>()) continue;
                    var local = z.transform.InverseTransformPoint(b.Milieu);
                    float ex = Mathf.Abs(Mathf.Abs(local.x) - z.Taille.x / 2f), ez = Mathf.Abs(Mathf.Abs(local.z) - z.Taille.y / 2f);
                    bool surLeBord = (ex <= 4f && Mathf.Abs(local.z) <= z.Taille.y / 2f + 4f) || (ez <= 4f && Mathf.Abs(local.x) <= z.Taille.x / 2f + 4f);
                    if (!surLeBord) continue;
                    float d = (b.Milieu - de).sqrMagnitude;
                    if (d < meilleure) { meilleure = d; portail = b; }
                }
                if (!portail) continue;
                Vector3 versDehors = portail.VersLExterieur(z.transform.position);
                Vector3 cote = portail.Milieu + versDehors * 1.5f, interieur = portail.Milieu - versDehors * 1.5f;
                avant = dedans ? interieur : cote;
                apres = dedans ? cote : interieur;
                return true;
            }
            return false;
        }

        // Passer le portail d'un terrain : jusqu'à lui, il l'ouvre s'il est fermé, passe tout droit, et le referme derrière lui.
        IEnumerator PasserLePortail(Barriere portail, Vector3 avant, Vector3 apres, Func<bool> arreter)
        {
            avant.y = apres.y = transform.position.y;
            Debug.Log($"Ranch : employé {nom} : passe le portail « {portail.name} » du terrain ({(portail.Ouverte ? "ouvert" : "fermé")}).", this);
            yield return Marcher(avant, arreter);
            if (arreter() || !portail) yield break;
            bool ouvertParLui = !portail.Ouverte;
            if (ouvertParLui)
            {
                Regarder(portail.Milieu);
                portail.OuvrirPar(this);   // (2026-12-04 : les bêtes ne sortent pas par elle ; refermée seule s'il s'éloigne)
                yield return Attendre(1.2f, () => false);
            }
            yield return MarcherDroit(apres, () => false, false);
            if (ouvertParLui && portail) portail.Fermer();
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
                if (barriere is Barriere b) b.OuvrirPar(this);   // (2026-12-04 : les bêtes ne sortent pas par elle ; refermée seule s'il s'éloigne)
                else barriere.Ouvrir();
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
        // ───── Son corps de PNJ (2026-11-23, Benjamin : « arrête de tester avec des mesh, prends un PNJ au hasard ») : habillé d'un vrai PNJ
        // (ApparencePnj), il marche par CorpsPnj comme tous les PNJ (des ORDRES : suivre un chemin, faire face) ; sans apparence (l'ancien
        // employé en capsule), il glisse comme avant. ─────
        CorpsPnj corps;
        bool corpsCherche;
        CorpsPnj Corps
        {
            get
            {
                if (corpsCherche) return corps;
                corpsCherche = true;
                if (GetComponentInChildren<ApparencePnj>(true)) corps = CorpsPnj.De(transform);
                return corps;
            }
        }

        // Le corps suit ces points jusqu'au bout (ou l'ordre d'arrêter, ou 60 s au plus).
        IEnumerator SuivreParLeCorps(IList<Vector3> points, Func<bool> arreter)
        {
            Corps.SuivreChemin(points);
            yield return null;
            for (float limite = Time.time + 60f; !arreter() && !Corps.CheminFini && Time.time < limite;) yield return null;
            if (!Corps.CheminFini) Corps.Arreter();
        }

        IEnumerator Marcher(Vector3 but, Func<bool> arreter)
        {
            but.y = transform.position.y;
            if (Corps)
            {
                yield return MarcherParLeCorps(but, arreter);
                yield break;
            }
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

        // Avec son corps de PNJ (2026-11-25, Benjamin : « ils montent sur les objets, améliore ça ») : il suit son chemin de près (Precis),
        // autour des objets et des grandes bêtes ; une bête se met devant lui : il s'arrête, attend un peu, et cherche un autre chemin.
        // Toujours bloqué après plusieurs essais : il passe quand même (il ne reste pas coincé).
        IEnumerator MarcherParLeCorps(Vector3 but, Func<bool> arreter)
        {
            Corps.Precis = true;
            const int Essais = 8;
            for (int essai = 0; essai <= Essais && !arreter(); essai++)
            {
                TrouverChemin(but, betes: essai < Essais);
                Corps.SuivreChemin(chemin.ToArray());
                yield return null;
                bool bloque = false;
                float controle = 0f;
                for (float limite = Time.time + 90f; !arreter() && !Corps.CheminFini && Time.time < limite;)
                {
                    if (essai < Essais && Time.time >= controle)
                    {
                        controle = Time.time + 0.2f;
                        Vector3 reste = but - transform.position;
                        reste.y = 0f;
                        if (reste.sqrMagnitude > 1f && BeteDevant()) { bloque = true; break; }
                    }
                    yield return null;
                }
                if (!Corps.CheminFini) Corps.Arreter();
                if (!bloque) yield break;
                yield return Attendre(1f, arreter);
            }
        }

        // Le chemin jusqu'à « but », dans « chemin » : autour des objets et des bêtes ; sinon sans compter les bêtes ; sinon en se faisant
        // plus mince ; en dernier, tout droit.
        void TrouverChemin(Vector3 but, bool betes)
        {
            bool trouve = false;
            if (betes)
            {
                Chemin.BetesGenent = true;
                try { trouve = Chemin.Trouver(transform.position, but, RayonDeMarche, Ignores(), chemin); }
                finally { Chemin.BetesGenent = false; }
            }
            if (!trouve) trouve = Chemin.Trouver(transform.position, but, RayonDeMarche, Ignores(), chemin);
            if (!trouve) trouve = Chemin.Trouver(transform.position, but, 0.28f, Ignores(), chemin);
            if (trouve) return;
            chemin.Clear();
            chemin.Add(but);
        }

        // Une grande bête juste devant lui (et devant la brouette qu'il pousse).
        bool BeteDevant()
        {
            Vector3 avant = Corps.Avant, p = transform.position;
            if (Chemin.BeteA(p + avant * 0.8f, 0.3f)) return true;
            return pousse && (Chemin.BeteA(p + avant * 1.5f, 0.4f) || Chemin.BeteA(p + avant * 2.2f, 0.4f));
        }

        // Tout droit jusqu'à « but ». « surveiller » : il s'arrête si un obstacle lui barre la route (sauf tout près de
        // son but final, souvent contre un bac ou une brouette).
        IEnumerator MarcherDroit(Vector3 but, Func<bool> arreter, bool surveiller, Vector3 butFinal = default)
        {
            if (Corps)
            {
                but.y = transform.position.y;
                yield return SuivreParLeCorps(new[] { but }, arreter);
                yield break;
            }
            Vector3 depart = transform.position;
            while (!arreter())
            {
                // En pleine conversation avec le joueur : il ne part pas (2026-11-18 : embauché, il s'en allait pendant que le joueur
                // choisissait son terrain).
                if (EnConversation) { yield return null; continue; }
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

        // Une conversation avec lui est en cours (son dialogue).
        bool EnConversation => DialoguePnj.Parle(transform);

        void Regarder(Vector3 point)
        {
            Vector3 direction = point - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude <= 0.0001f) return;
            // un vrai PNJ se tourne avec son corps (pas de rotation, pivot doux) ; l'ancien employé, d'un coup
            if (Corps) Corps.FaireFace(direction);
            else transform.rotation = Quaternion.LookRotation(direction);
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
                // une place occupée (un bac, un mur ; et, s'il pousse, là où irait la brouette) ne sert que s'il n'y en a pas d'autre
                // (2026-11-25 : dans un box, il choisissait le coin du bac d'eau)
                if (!PlaceLibre(place) || (pousse && !PlaceLibre(place - cote.normalized * 0.9f))) distance += 100000f;
                if (distance < meilleureDistance)
                {
                    meilleureDistance = distance;
                    meilleure = place;
                }
            }
            return meilleure;
        }

        // On peut s'y tenir : rien de solide, et pas dans un bac (creux : son milieu ne touche rien).
        bool PlaceLibre(Vector3 place)
        {
            foreach (var a in Abreuvoir.Tous)
            {
                if (!a || (a.transform.position - place).sqrMagnitude > 25f) continue;
                var f = a.FormeLocale;
                Vector3 local = a.transform.InverseTransformPoint(place);
                if (f.size.y > 0.3f && Mathf.Abs(local.x - f.center.x) < f.extents.x && Mathf.Abs(local.z - f.center.z) < f.extents.z) return false;
            }
            return Chemin.Libre(place, 0.28f, Ignores());
        }

        // ───── Les enclos (pâturages, poulaillers) ─────

        // L'enclos (poulailler, box à cheval, sinon pâturage) qui contient cette position (null : aucun).
        public static Component ZoneDe(Vector3 position)
        {
            foreach (var poulailler in Poulailler.Tous) if (poulailler.Contient(position)) return poulailler;
            var box = BoxCheval.Contenant(position);
            if (box) return box;
            return Paturage.Contenant(position);
        }

        // Les quatre coins d'un enclos, au sol (pour l'entourer sur la vue du ciel du PC).
        public static Vector3[] Coins(Component zone)
        {
            Vector2 taille = zone switch
            {
                Paturage p => p.Taille,
                Poulailler q => q.Taille,
                BoxCheval b => b.Taille,
                _ => Vector2.zero,
            };
            var t = zone.transform;
            float x = taille.x / 2f, z = taille.y / 2f;
            return new[] { t.TransformPoint(-x, 0f, -z), t.TransformPoint(x, 0f, -z), t.TransformPoint(x, 0f, z), t.TransformPoint(-x, 0f, z) };
        }

        public static bool Contient(Component zone, Vector3 position) => zone switch
        {
            Paturage p => p.Contient(position),
            Poulailler q => q.Contient(position),
            BoxCheval b => b.Contient(position),
            _ => false,
        };

        // Sa barrière (ou la porte du box), le point juste devant (dedans) et juste derrière (dehors). Faux : pas de barrière.
        static bool Passage(Component zone, out IPassage barriere, out Vector3 dedans, out Vector3 dehors)
        {
            dedans = dehors = Vector3.zero;
            barriere = null;
            switch (zone)
            {
                case Paturage p:
                    var b = p.BarriereDeLaPorte;
                    if (!b) return false;
                    barriere = b;
                    dedans = p.DevantLaBarriere(b, 1.5f);
                    dehors = p.DerriereLaBarriere(b, 1.5f);
                    return true;
                case Poulailler q:
                    if (!q.Barriere) return false;
                    barriere = q.Barriere;
                    dedans = q.DevantLaBarriere;
                    dehors = q.DerriereLaBarriere;
                    return true;
                case BoxCheval box:
                    if (!box.Porte) return false;
                    barriere = box.Porte;
                    dedans = box.DevantLaPorte;
                    dehors = box.DerriereLaPorte;
                    return true;
                default:
                    return false;
            }
        }

        // « Box 1 » (l'objet s'appelle « Box1 » dans l'écurie).
        static string NomDeBox(BoxCheval b) => b.name.StartsWith("Box") ? ("Box " + b.name.Substring(3).Trim()).Trim() : b.name;

        // Le nom d'une zone pour le menu (« le terrain niveau 1 », « Poulailler « PoulaillerPetit » ») ; avec
        // « dans » devant pour une phrase (« remplit l'abreuvoir dans le terrain niveau 1 »).
        public static string NomDeZone(Component zone, bool dans = false) => zone switch
        {
            Paturage p => dans ? $"dans {p.NomAffiche}" : p.NomAffiche,
            Poulailler q => dans ? $"dans le poulailler « {q.name} »" : $"Poulailler « {q.name} »",
            BoxCheval b => dans ? $"dans le {NomDeBox(b).ToLowerInvariant()}" : NomDeBox(b),
            _ => "",
        };
    }
}
