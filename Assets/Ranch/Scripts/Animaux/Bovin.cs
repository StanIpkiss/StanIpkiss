using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Une bête : des besoins qui baissent avec le temps, une santé et un poids
    // qui en découlent, et un comportement autonome (boire, brouter, flâner).
    // Côté eau, tout est pensé pour que le geste du joueur ait une réponse :
    // une bête assoiffée attend devant le bac vide, les bêtes accourent quand
    // on verse, et elles remuent la queue en buvant.
    public partial class Bovin : Animal, IInteractif, ICibleLasso, IApprivoisable, ITenuParCheval
    {
        public enum Sexe { Vache, Taureau }

        // Un nom et une robe par bête : on s'attache plus à « Gaston le roux »
        // qu'à « Bovin 2 », et on la retrouve plus vite dans le pré.
        static readonly string[] NomsMales =
        {
            "Gaston", "Hercule", "Marcel", "Fernand", "Bourru", "Lucien",
            "Anatole", "Firmin", "Achille", "Barnabé", "Léon", "Octave"
        };
        static readonly string[] NomsFemelles =
        {
            "Marguerite", "Noiraude", "Caramel", "Pâquerette", "Rosalie", "Biscotte",
            "Violette", "Duchesse", "Praline", "Capucine", "Mirabelle", "Églantine"
        };

        // Faux pendant le tutoriel : le joueur ne peut pas lancer de reproduction (c'est le tutoriel qui décide de la naissance).
        // (2026-12-07 : la reproduction n'est plus automatique, elle se lance dans la colonne des actions : LancerReproduction.)
        public static bool ReproductionPermise = true;
        // Vrai au début du tutoriel : la vache pleine attend l'étape de la naissance.
        public static bool GestationEnPause;
        // Vrai pendant le tutoriel : la santé ne descend jamais à 0 (aucune bête ne meurt).
        public static bool Immortelles;
        // Faux pendant le tutoriel : les bêtes ne s'échappent pas par une barrière ouverte.
        public static bool EvasionsPossibles = true;

        // Toutes les bêtes actives du ranch (remplie par OnEnable/OnDisable) : sert à trouver un taureau dans le même pâturage, et évite
        // de fouiller la scène (FindObjectsByType) pour les compter. Ne pas détruire ni créer de bête en la parcourant.
        static readonly List<Bovin> toutes = new List<Bovin>();
        // Tampon commun des balayages d'obstacles (fuite, errance) : pas de tableau alloué à chaque balayage.
        static readonly RaycastHit[] impactsBalayage = new RaycastHit[256];
        public static IReadOnlyList<Bovin> Toutes => toutes;

        static readonly Color[] Robes =
        {
            new Color(0.45f, 0.28f, 0.16f), // brun
            new Color(0.13f, 0.12f, 0.11f), // noir
            new Color(0.92f, 0.87f, 0.74f), // crème
            new Color(0.72f, 0.36f, 0.15f), // roux
            new Color(0.55f, 0.52f, 0.48f), // gris
        };

        const float AngleTeteBaissee = 60f;
        const float DureeContentement = 3f;

        // Les dernières : s'échapper par une barrière ouverte (aller devant, passer), puis errer dehors.
        // Van : elle marche seule jusqu'à sa place dans le van, ou en sort à reculons (2026-12-07).
        // Reproduction : lancée par le joueur, le taureau rejoint la vache et reste avec elle (2026-12-07).
        enum Activite { Errance, VersAbreuvoir, Boit, Broute, VersRatelier, MangeFoin, Conduite, Menee, Transportee, VersLaBarriere, Sort, Echappee, Van, Reproduction, VersEnclos, Choisie }

        [SerializeField] ReglagesRanch reglages;
        [SerializeField] Paturage paturage;
        [Tooltip("Pivot de la tête, baissé quand la bête boit ou broute.")]
        [SerializeField] Transform tete;
        [Tooltip("Pivot de la queue, qui remue quand la bête boit.")]
        [SerializeField] Transform queue;
        [Tooltip("Parties du corps qui prennent la couleur de la robe.")]
        [SerializeField] Renderer[] rendusRobe;
        [SerializeField] Sexe sexe;
        [Tooltip("Visibles seulement sur un taureau.")]
        [SerializeField] GameObject[] cornes;
        [Tooltip("Visible seulement sur une vache.")]
        [SerializeField] GameObject pis;
        [Tooltip("Au licol du joueur : l'écart (m) qu'elle garde entre lui et le bout de son corps (tête ou croupe), pas son centre.")]
        [SerializeField, Min(0.5f)] float ecartMenee = 2.5f;

        // Les réglages de cette bête : chaque prefab (Vache, Taureau) a les siens, indépendants. Valeurs par défaut = celles
        // d'une vache ; seuils, vitesses et valeurs de départ communs restent dans ReglagesRanch.
        [Header("Réglages de cette bête")]
        [Tooltip("Poids (kg) d'un veau qui vient de naître.")]
        [SerializeField, Min(0.001f)] float poidsNaissance = 60f;
        [Tooltip("Poids (kg) d'une bête adulte au départ. Sert aussi de référence à sa taille (taille = racine de poids ÷ ce poids).")]
        [SerializeField, Min(0.001f)] float poidsAdulteDepart = 250f;
        [Tooltip("Poids (kg) que la bête approche sans le dépasser : la prise de poids ralentit à mesure qu'elle s'en rapproche.")]
        [SerializeField, Min(0.001f)] float poidsMax = 600f;
        [Tooltip("Minutes pour qu'un veau devienne adulte.")]
        [SerializeField, Min(0f)] float minutesCroissance = 3.3f;
        [Tooltip("Secondes pour que la jauge de faim passe de pleine (100) à vide.")]
        [SerializeField, Min(1f)] float secondesFaimPleineAVide = 225f;
        [Tooltip("Secondes pour que la jauge de soif passe de pleine (100) à vide.")]
        [SerializeField, Min(1f)] float secondesSoifPleineAVide = 300f;
        [Tooltip("Foin consommé au râtelier, en kg par minute, en moyenne : 1 = 1 kg par minute. Elle mange seulement " +
                 "quand elle a faim, et ce qu'elle prend remplit exactement la faim perdue.")]
        [SerializeField, Min(0.001f)] float kgFoinParMinute = 26.7f;
        [Tooltip("Vache : minutes de gestation.")]
        [SerializeField, Min(0f)] float minutesGestation = 1.1f;
        [Tooltip("Vache : minutes de repos après une naissance.")]
        [SerializeField, Min(0f)] float minutesRepos = 5f;
        [Tooltip("Vache : secondes que le taureau reste avec elle, une fois arrivé, avant qu'elle soit pleine (reproduction lancée par le joueur).")]
        [SerializeField, Min(0f)] float secondesEnsemble = 6f;
        [Tooltip("Vache : secondes laissées au taureau pour la rejoindre ; au-delà (bloqué, trop loin), la reproduction est abandonnée.")]
        [SerializeField, Min(1f)] float secondesPourRejoindre = 40f;

        [Header("Prix de cette bête")]
        [Tooltip("Prix d'un adulte de ce sexe au marché aux bêtes (€).")]
        [SerializeField, Min(0)] int prixAchatAdulte = 2000;
        [Tooltip("Prix au kilo payé par l'abattoir pour cette bête (€/kg).")]
        [SerializeField, Min(0f)] float prixKgAbattoir = 1f;
        [Tooltip("Prix au kilo payé par le boucher pour cette bête (€/kg), avant le multiplicateur du palier atteint.")]
        [SerializeField, Min(0f)] float prixKgBoucher = 2f;
        [Tooltip("Les prix d'un veau de ce sexe (achat au marché, vente à l'abattoir) : prefab Veau, commun à la vache et au taureau.")]
        [SerializeField] Veau veau;

        [Header("Prefabs des deux sexes (les naissances, le marché et la sauvegarde choisissent le bon)")]
        [SerializeField] Bovin modeleVache;
        [SerializeField] Bovin modeleTaureau;

        // Le prefab du bon sexe (null s'il n'est pas renseigné : l'appelant garde son modèle).
        public Bovin ModelePour(Sexe sexeVoulu) => sexeVoulu == Sexe.Taureau ? modeleTaureau : modeleVache;

        public int PrixAchatVeau => veau ? veau.PrixAchat(sexe) : 0;
        public int PrixAchatAdulte => prixAchatAdulte;
        public int PrixVenteVeau => veau ? veau.PrixVente(sexe) : 0;
        public float PrixKgAbattoir => race ? race.PrixKg : prixKgAbattoir;
        public float PrixKgBoucher => prixKgBoucher;
        // (une bête de race : les siens, BovinRace)
        public float PoidsNaissance => race ? race.poidsNaissance * FacteurSexe : poidsNaissance;
        public float PoidsDepart => race ? race.poidsAdulte * FacteurSexe : poidsAdulteDepart;
        public float MinutesCroissance => race ? race.reglages.minutesCroissance : minutesCroissance;
        public float MinutesGestation => race ? race.reglages.minutesGestation : minutesGestation;
        float PoidsMax => race ? PoidsDepart : poidsMax;
        float MinutesRepos => race ? race.reglages.minutesRepos : minutesRepos;
        float BaisseFaimParMinute => 100f * 60f / secondesFaimPleineAVide;
        float BaisseSoifParMinute => 100f * 60f / secondesSoifPleineAVide;
        // Foin (kg) pris au râtelier par point de faim regagné.
        float FoinParPointDeFaim => kgFoinParMinute / BaisseFaimParMinute;

        [Header("État — piloté en jeu (modifiable en Play pour tester)")]
        [SerializeField, Range(0f, 100f)] float soif;
        [SerializeField, Range(0f, 100f)] float faim;
        [SerializeField, Range(0f, 100f)] float sante;
        [SerializeField] float poids;
        [Tooltip("Âge en minutes.")]
        [SerializeField] float ageMinutes;
        [Tooltip("Minutes avant la naissance (0 = pas pleine).")]
        [SerializeField] float gestationRestante;
        [SerializeField] float reposRestant;
        [SerializeField] Activite activite;

        Abreuvoir abreuvoir;
        Ratelier ratelier;
        Vector3[] chemin;
        int etapeChemin;
        Paturage paturageVise;
        Vector3 destination;
        Mains meneur;
        Remorque vehicule;
        [Tooltip("Coché : la bête commence veau (poids de naissance, âge 0).")]
        [SerializeField] bool estNe;
        float finPause;
        float finContentement;

        public string Nom { get; private set; }
        protected override float SeuilEtat => reglages ? reglages.seuilBienNourri : 50f;
        public override float Soif => soif;
        public override float Faim => faim;
        public override float Sante => sante;
        public float Poids => poids;

        // « Capucine (440 kg) » dans la colonne des actions (2026-12-17, Benjamin : « on ne peut pas voir le poids des bêtes qu'on prend »).
        // Colonne ouverte : il ne bouge plus (une liste qui change la referme). Arrondi en dessous : « 500 kg » veut dire qu'elle les a.
        string nomEtPoids;
        public string NomEtPoids
        {
            get
            {
                if (nomEtPoids == null || !ChoixActions.Visible) nomEtPoids = $"{Nom} ({Mathf.FloorToInt(poids)} kg)";
                return nomEtPoids;
            }
        }
        public Sexe SexeBete => sexe;

        // Les bêtes de départ ont l'âge adulte mais n'ont pas d'historique : leur qualité part de leur arrivée.
        public bool EstAdulte => ageMinutes >= MinutesCroissance;
        public float AgeMois => ageMinutes * 60f / reglages.secondesParMois;
        // Minutes avant la naissance du veau (0 = pas pleine).
        public float MinutesAvantNaissance => gestationRestante;
        // Minutes avant qu'un veau devienne adulte (0 = adulte). Son âge avance sur l'horloge de son pâturage, comme la gestation.
        public float MinutesAvantAdulte => Mathf.Max(0f, MinutesCroissance - ageMinutes) / RythmeCroissance;

        // Son poids dans tant de minutes si elle mange à sa faim ce qu'elle mange en ce moment (l'herbe, sinon) : le même calcul que Manger et PoidsPris, en
        // continu (2026-12-17, les poids minimum des commerçants). Sans pâturage, elle ne mange pas : son poids d'aujourd'hui.
        public float PoidsPrevu(float minutes)
        {
            var herbe = !paturage ? null : DernierRepas ? DernierRepas : paturage.NourritureHerbe;
            if (!herbe || herbe.valeurNutritive <= 0f || minutes <= 0f) return poids;
            float max = Mathf.Max(1f, PoidsMax), rapport = Mathf.Clamp(poids / max, 0f, 0.9999f);
            float parMinute = BaisseFaimParMinute / herbe.valeurNutritive * herbe.gainPoids * reglages.multiplicateurPrisePoids;
            float veau = Mathf.Min(minutes, MinutesAvantAdulte);
            float effort = 0.5f * Mathf.Log((1f + rapport) / (1f - rapport)) + parMinute / max * (veau * reglages.multiplicateurCroissanceVeau + minutes - veau);
            return Mathf.Max(poids, max * (float)System.Math.Tanh(effort));
        }

        // Ce que montre la fiche : sexe, veau, ou vache pleine avec le temps avant la naissance ; échappée, d'abord ça.
        public string Description => Sauvage
            ? (sexe == Sexe.Vache ? "Vache sauvage" : "Taureau sauvage")
            : Echappee && laissee ? $"{DescriptionBete} · laissée hors du pâturage (ne boit ni ne mange) : reprends-la au licol"
            : Echappee ? $"{DescriptionBete} · ÉCHAPPÉE : ramène-la au licol, au lasso, ou pousse-la vers un pâturage" : DescriptionBete;

        string DescriptionBete
        {
            get
            {
                if (!EstAdulte) return sexe == Sexe.Taureau ? "Veau mâle" : "Veau femelle";
                if (sexe == Sexe.Taureau) return "Taureau";
                if (gestationRestante > 0f)
                {
                    int secondes = Mathf.CeilToInt(gestationRestante * 60f);
                    return $"Vache · pleine, naissance dans {secondes / 60} min {secondes % 60:00}";
                }
                return "Vache";
            }
        }

        void OnEnable() => toutes.Add(this);
        void OnDisable() => toutes.Remove(this);

        // Sauvage (case « Sauvage » de son composant BeteSauvage) : à personne, sans pâturage ; c'est BeteSauvage qui
        // la mène, jusqu'à ce qu'on la maîtrise au lasso (Apprivoiser).
        BeteSauvage sauvage;
        public bool Sauvage => sauvage && sauvage.Sauvage;

        protected override void Awake()
        {
            base.Awake();
            sauvage = GetComponent<BeteSauvage>();
            croissance = GetComponent<CroissanceBovin>();
        }

        // Maîtrisée au lasso : elle devient une bête du ranch (le pâturage le plus proche la compte), menée au bout de
        // la corde. Même bête, même nom, même robe. Elle reste au bout de la corde.
        public ICibleLasso Apprivoiser(Mains mains)
        {
            AuJoueur = true;
            RejoindrePaturage();
            Prendre(mains);
            return this;
        }

        // Devenue sauvage (case cochée en jeu) : elle quitte le joueur qui la menait et son pâturage.
        public void DevenirSauvage()
        {
            if (meneur) meneur.RetirerMenee(this);
            meneur = null;
            chevalQuiTient = null;
            QuitterPaturage();
            paturage = null;
            activite = Activite.Errance;
        }

        // À elle maintenant un pâturage : le plus proche la compte (sans pâturage, elle n'a ni herbe ni horloge).
        void RejoindrePaturage()
        {
            Paturage plusProche = null;
            foreach (var p in Paturage.Tous)
                if (!plusProche || (p.transform.position - transform.position).sqrMagnitude < (plusProche.transform.position - transform.position).sqrMagnitude)
                    plusProche = p;
            if (plusProche) ChangerDePaturage(plusProche);
        }

        // Appelé juste après Instantiate (avant Start) pour un veau qui vient de naître.
        public void PreparerNaissance(Sexe sexeDuVeau)
        {
            estNe = true;
            sexe = sexeDuVeau;
            gestationRestante = 0f;
            reposRestant = 0f;
        }

        // Appelé juste après Instantiate (avant Start) pour une bête achetée au marché :
        // veau ou adulte, et déjà au licol du joueur.
        public void PreparerAchat(Sexe sexeAchete, bool veau, Mains acheteur)
        {
            if (veau) PreparerNaissance(sexeAchete);
            else sexe = sexeAchete;
            meneurAuDepart = acheteur;
            AuJoueur = true;
            acheteur.AjouterMenee(this);
        }

        // Appelé juste après Instantiate (avant Start) pour une bête achetée au marché et LIVRÉE dans un pâturage du joueur
        // (2026-11-29, Benjamin : « on choisit où la mettre dans son terrain et elle va direct dans le pâturage »).
        public void PreparerAchatAuPaturage(Sexe sexeAchete, bool veau, Paturage destination)
        {
            if (veau) PreparerNaissance(sexeAchete);
            else sexe = sexeAchete;
            AuJoueur = true;
            paturage = destination;
        }

        Mains meneurAuDepart;
        BeteSauvee restauree;
        // Au joueur (2026-11-26, sauvegarde) : achetée, apprivoisée, ou dans un de ses pâturages ; même sans pâturage (la carte principale avant
        // le premier pâturage), elle est sauvée. Les bêtes du marché, elles, ne le sont pas.
        public bool AuJoueur { get => auJoueur && !volee && !auPnj; private set => auJoueur = value; }
        bool auJoueur;

        // (2026-12-21) À UN PNJ (les bêtes que les Hill livrent), jamais au joueur : ni comptée, ni jugée (poids), ni sauvée, ni prise au lasso ou choisie, même
        // si elle se croit au pâturage le plus proche. À appeler juste après Instantiate.
        bool auPnj;
        public void PreparerPourPnj() => auPnj = true;

        // ───── (2026-12-18) VOLÉE : les Hill l'ont revendue, marquée, dans l'enclos d'un acheteur (BetesVolees). Tant qu'elle y est, elle n'est
        // plus comptée comme à toi (ni livrée, ni promise) ; [E] « Reprendre … » : elle te suit. Le jour venu, sans être vue, elle s'en va. ─────
        bool volee;
        int voleeJusqua;
        public bool Volee => volee;
        public int VoleeJusqua => voleeJusqua;

        public void Voler(EnclosVente enclos, int jusqua)
        {
            if (meneur) meneur.RetirerMenee(this);
            meneur = null;
            meneurPnj = null;
            Vector3 p = enclos.PointInterieur();
            p.y = TerrainJeu.SolOuRoute(p, p.y + 2f, null);
            if (vehicule)
            {
                vehicule.Liberer(this);
                DescendreLibre(p);
            }
            else
            {
                Teleporter(p, transform.rotation);
                LaisserIci();
            }
            volee = true;
            voleeJusqua = jusqua;
        }

        public void Reprendre(Mains mains)
        {
            if (!volee) return;
            volee = false;
            voleeJusqua = 0;
            BetesVolees.Noter($"{NomEtPoids} reprise par le joueur");
            SuivreJoueur(mains);
        }

        // (essai : « fin des jours ») le dernier jour est passé
        public void EssaiFinDuVol() { if (volee) voleeJusqua = 0; }

        void VerifierVol()
        {
            var horloge = Temps.Horloge;
            if (!horloge || horloge.Jour <= voleeJusqua || HommeDeMain.Vu(transform.position, 150f)) return;
            BetesVolees.Noter($"{NomEtPoids} n'a pas été reprise à temps : partie");
            Destroy(gameObject);
        }
        int numero;

        // (2026-12-18) la marque du ranch, posée au fer (FerAMarquer) : 0 pas marquée, 1 sur la hanche droite, −1 la gauche. Pour toujours.
        int marque;
        public bool Marquee => marque != 0;
        public int Marque => marque;

        public void Marquer(int cote, bool chaude = true)
        {
            if (marque != 0) return;
            marque = cote >= 0 ? 1 : -1;
            if (croissance && !CorpsVivant) return;   // (au chargement : posée dès que son corps est là, ModeleChange)
            MarqueFer.Poser(this, marque, chaude);
        }

        // (essai seulement : « Effacer toutes les marques ») 
        public void EffacerMarque()
        {
            marque = 0;
            foreach (var m in GetComponentsInChildren<MarqueFer>(true)) Destroy(m.gameObject);
        }
        public int Numero => numero;   // (le même après un chargement)

        // Appelé juste après Instantiate (avant Start) pour une bête rechargée depuis la sauvegarde.
        public void PreparerRestauration(BeteSauvee sauvee, Paturage paturageSauve)
        {
            restauree = sauvee;
            AuJoueur = true;
            sexe = (Sexe)sauvee.sexe;
            paturage = paturageSauve;
        }

        // L'état de la bête pour la sauvegarde. Une bête au licol ou dans la benne est
        // rangée dans son pâturage (elle y sera au rechargement).
        public BeteSauvee Sauver() => new BeteSauvee
        {
            numero = numero, sexe = (int)sexe, paturage = paturage ? paturage.name : "",
            // Une bête échappée est sauvée dans son pâturage (au rechargement, elle y est).
            position = !volee && paturage && (AvecLeJoueur || EnConduite || Echappee || (Choisie && !DansSonPaturage)) ? paturage.PointAleatoire() : transform.position,
            voleeJusqua = volee ? voleeJusqua : 0,
            rotationY = transform.eulerAngles.y,
            soif = soif, faim = faim, sante = sante, poids = poids, ageMinutes = ageMinutes,
            gestationRestante = gestationRestante, reposRestant = reposRestant,
            cumulJauges = cumulJauges, minutesSuivies = minutesSuivies,
            cumulNoteNourriture = cumulNoteNourriture, unitesMangees = unitesMangees,
            marque = marque,
            pour = Pour && !AvecLeJoueur ? Pour.name : "",
        };

        void Start()
        {
            // Une bête sauvage n'a pas de pâturage (elle en aura un une fois apprivoisée).
            if (!Sauvage)
            {
                // Permet de glisser le prefab à la main dans la scène pour tester.
                if (!paturage) paturage = FindAnyObjectByType<Paturage>();
                var depart = paturage;
                paturage = null;
                // Aucun pâturage dans la scène (la carte principale, 2026-11-10) : elle vit dehors, là où elle est (VivreSansPaturage).
                if (depart) ChangerDePaturage(depart);
            }

            if (restauree != null)
            {
                var r = restauree;
                numero = r.numero;
                soif = r.soif; faim = r.faim; sante = r.sante; poids = r.poids; ageMinutes = r.ageMinutes;
                gestationRestante = r.gestationRestante; reposRestant = r.reposRestant;
                cumulJauges = r.cumulJauges; minutesSuivies = r.minutesSuivies;
                cumulNoteNourriture = r.cumulNoteNourriture; unitesMangees = r.unitesMangees;
                if (r.marque != 0) Marquer(r.marque, false);
                if (!string.IsNullOrEmpty(r.pour)) foreach (var c in NegociationCommercant.Tous) if (c && c.name == r.pour) Pour = c;
                if (r.voleeJusqua > 0) { volee = true; voleeJusqua = r.voleeJusqua; }
            }
            else
            {
                // Les bêtes de départ sont adultes ; un veau naît petit.
                poids = estNe ? PoidsNaissance : PoidsDepart;
                ageMinutes = estNe ? 0f : MinutesCroissance;
                soif = reglages.soifDepart;
                faim = reglages.faimDepart;
                sante = reglages.santeDepart;
                numero = Paturage.AttribuerNumero();
            }
            var noms = sexe == Sexe.Taureau ? NomsMales : NomsFemelles;
            Nom = noms[numero % noms.Length];
            if (numero >= noms.Length) Nom += " " + (numero / noms.Length + 1);
            foreach (var corne in cornes) if (corne) corne.SetActive(sexe == Sexe.Taureau);
            if (pis) pis.SetActive(sexe == Sexe.Vache);
            Color robe = Robes[numero % Robes.Length];
            foreach (var rendu in rendusRobe)
                if (rendu)
                {
                    var instance = rendu.material;   // une instance par rendu : détruite avec la bête (OnDestroy)
                    instance.color = robe;
                    materielsRobe.Add(instance);
                }

            if (meneurAuDepart) Prendre(meneurAuDepart);
            else if (volee) LaisserIci();
            else if (!Sauvage)
            {
                if (paturage) CommencerErrance();
                else ResterDehors();
            }
            finPause = Time.time + Random.Range(0f, reglages.pauseErrance.y);
            AjusterTaille();
        }

        // Les matériaux propres à cette bête (sa robe) : à détruire avec elle, sinon ils s'accumulent à chaque naissance.
        readonly List<Material> materielsRobe = new List<Material>();

        void OnDestroy()
        {
            foreach (var materiel in materielsRobe)
                if (materiel) Destroy(materiel);
            materielsRobe.Clear();
            QuitterPaturage();
            // Vendue pendant qu'on la menait : le licol est libéré.
            if (meneur) meneur.RetirerMenee(this);
        }

        void Update()
        {
            SeRedresser();
            EcarterToutes();   // (2026-12-19) chacune sa place, une fois par image (BovinEspace)
            // (2026-12-20) vendue : le commerçant l'emmène (BovinConvoi)
            if (convoi)
            {
                SuivreLeConvoi();
                AnimerTeteEtQueue();
                AjusterTaille();
                return;
            }
            // Sauvage : BeteSauvage la mène ; ni besoins, ni pâturage.
            if (Sauvage)
            {
                AjusterTaille();
                return;
            }
            if (volee)
            {
                VerifierVol();
                if (!this) return;
            }
            // (2026-12-19) montée sur un abreuvoir, un râtelier… : elle en descend d'abord (BovinPerchee)
            if (RedescendreSiPerchee())
            {
                AnimerTeteEtQueue();
                AjusterTaille();
                return;
            }
            // Plus sauvage (case décochée en jeu) mais sans pâturage : elle rejoint le plus proche, et y flâne.
            if (!paturage)
            {
                RejoindrePaturage();
                if (!paturage)
                {
                    VivreSansPaturage();
                    return;
                }
                if (activite != Activite.Menee && activite != Activite.Van && activite != Activite.Transportee && activite != Activite.VersEnclos) CommencerErrance();
            }
            // Dans la remorque, tout est figé (jauges, santé, âge) : le trajet ne pénalise pas la bête.
            if (activite != Activite.Transportee) EvoluerAvecLeTemps(paturage.DeltaMinutes);
            AvancerGestation(paturage.DeltaMinutes);
            // (2026-12-18) le fer à marquer en main, tout près : elle s'arrête et attend (ni le joueur ne la pousse, ni elle ne flâne)
            if ((Libre || activite == Activite.Menee) && FerAMarquer.Retient(this))
            {
                AnimerTeteEtQueue();
                AjusterTaille();
                return;
            }
            // (2026-12-19) choisie : conduite avec son groupe, par le cavalier (BovinChoisie, TroupeauChoisi)
            if (Choisie)
            {
                AvancerChoisie();
                AnimerTeteEtQueue();
                AjusterTaille();
                return;
            }
            // (2026-12-30) une vache de race met bas, et les autres laissent la place au veau (BovinNaissance)
            if (VivreLeTravail() || FaireDeLaPlace())
            {
                AnimerTeteEtQueue();
                AjusterTaille();
                return;
            }
            // Le joueur (à pied ou à cheval) pousse les bêtes libres : elles s'écartent de lui (voir Rabattre).
            if (!Libre) rabattue = false;
            else if (Rabattre())
            {
                AnimerTeteEtQueue();
                AjusterTaille();
                return;
            }
            switch (activite)
            {
                case Activite.Conduite: AvancerSousConduite(); break;
                case Activite.Menee: SuivreMeneur(); break;
                case Activite.Transportee: break;
                case Activite.Van: AvancerDansVan(); break;
                case Activite.VersEnclos: AvancerVersEnclos(); break;
                case Activite.Reproduction: AvancerReproduction(); break;
                default:
                    ChoisirActivite();
                    Agir();
                    break;
            }
            AnimerTeteEtQueue();
            AjusterTaille();
        }

        // ───── Rabattage : le joueur oriente les bêtes ─────
        // (2026-12-22, « dès que je bouge, elles réagissent… il faudrait que ça soit plus subtil ») À pied, il MARCHE : elles vivent leur vie ;
        // celle dont il est tout PROCHE le regarde, puis s'écarte de quelques pas (ReagirDePres). Il COURT vers elles : elles lèvent la
        // tête vers lui, puis partent au trot, à l'opposé de lui mais en CONTOURNANT ce qui les gêne (clôture, bac, autres bêtes) : elles longent
        // la clôture vers l'ouverture au lieu de s'y coller, et suivent le mouvement de leurs voisines (le troupeau reste groupé). Elles
        // ralentissent doucement quand il s'arrête. Une bête qui entre dans un autre pâturage y vit désormais, s'il reste de la place. Debout
        // (ou en menant une bête au licol), le joueur ne pousse pas : on peut les approcher, les soigner, les prendre au licol.

        // Allure minimale (m/s) : à cheval, pour qu'elles lui laissent le passage ; à pied, pour que celle qui est tout près s'écarte.
        const float AllureMiniDuRabattage = 1f;
        // Mètres parcourus par le joueur en approchant d'elle (redescend dès qu'il s'arrête ou s'en va) : un petit pas ne compte pas.
        float approche;
        const float DistanceDeVueObstacle = 4f, VirageDeFuite = 200f, AccelerationDeFuite = 2.2f, DecelerationDeFuite = 2.5f;

        float dernierChangementDePaturage = -100f;

        Mains mainsDuJoueur;
        bool rabattue;
        float prochainControleDePaturage, debutDeZone = -1f, reactivite = -1f, vitesseDeFuite;
        Vector3 directionDeFuite;
        // Contrôleur du joueur mémorisé (et le joueur à qui il appartient).
        Joueur controleurJoueurDe;
        CharacterController controleurJoueur;

        // Vrai : la bête fuit ou finit de s'arrêter cette image (elle ne fait rien d'autre).
        bool Rabattre()
        {
            var joueur = Joueur.Actuel;
            if (!joueur || Sauvage || (vaAttendre && activite == Activite.Echappee)) return FinirRabattage();   // (descendue du van : elle va se ranger)
            // Dans un enclos de vente, elle attend l'acheteur : le joueur qui passe ne la fait pas fuir (elle sortirait par l'entrée).
            if (EnclosVente.Contenant(transform.position)) return FinirRabattage();
            if (reactivite < 0f) reactivite = Random.Range(0.85f, 1.15f);
            if (!mainsDuJoueur) mainsDuJoueur = joueur.GetComponent<Mains>();
            bool aCheval = mainsDuJoueur && mainsDuJoueur.Monture && mainsDuJoueur.Monture.EnSelle;
            bool pousse = !(mainsDuJoueur && mainsDuJoueur.BeteMenee);
            // Le contrôleur du joueur est cherché une seule fois (et de nouveau si le joueur change).
            if (controleurJoueurDe != joueur)
            {
                controleurJoueurDe = joueur;
                controleurJoueur = joueur.GetComponent<CharacterController>();
            }
            float allure = aCheval ? Mathf.Abs(mainsDuJoueur.Monture.Vitesse)
                : (controleurJoueur ? new Vector3(controleurJoueur.velocity.x, 0f, controleurJoueur.velocity.z).magnitude : 0f);
            float rayon = reglages.rayonFuitePied * reactivite;
            // (2026-12-19) il travaille avec ses bêtes (le lasso en main à cheval, ou des bêtes choisies) : les autres ne fuient pas, elles
            // s'écartent seulement quand il arrive sur elles
            // (2026-12-19, « elles s'en vont toutes vers le portillon, vu que je suis derrière ») à cheval, toujours : seules les bêtes choisies se
            // conduisent ; les autres font un pas de côté pour le laisser passer, et ne sortent pas du pâturage.
            bool calme = TroupeauChoisi.AuTravail || aCheval;
            if (calme) rayon = Mathf.Min(rayon, reglages.ecartAutresBetes);
            Vector3 ecart = transform.position - joueur.transform.position;
            ecart.y = 0f;
            float distance = calme ? EcartDuCorps(joueur.transform.position) : ecart.magnitude;
            Vector3 sens = aCheval ? mainsDuJoueur.Monture.transform.forward * Mathf.Sign(mainsDuJoueur.Monture.Vitesse)
                : controleurJoueur ? controleurJoueur.velocity : Vector3.zero;
            sens.y = 0f;
            sens.Normalize();
            bool joueurPousse = pousse && allure >= AllureMiniDuRabattage && ecart.sqrMagnitude > 0.0025f;
            float versElle = Vector3.Dot(ecart.normalized, sens);
            if (versElle <= 0f) joueurPousse = false;   // il l'a dépassée, ou il s'en va
            if (!calme)
            {
                bool court = allure >= reglages.allurePourPousser;
                float bord = distance < rayon ? EcartDuCorps(joueur.transform.position) : 100f;
                bool approcheDElle = joueurPousse && (court ? versElle > 0.6f && distance < rayon : bord < reglages.ecartEnMarchant);
                approche = approcheDElle ? Mathf.Min(approche + allure * Time.deltaTime, 5f) : Mathf.MoveTowards(approche, 0f, 2f * Time.deltaTime);
                if (court)
                {
                    finDeLEcart = 0f;
                    if (!rabattue && approche < reglages.pasAvantReaction && !VoisineEnFuite()) joueurPousse = false;
                }
                else
                {
                    joueurPousse = false;
                    if (!rabattue && pousse && !joueur.Accroupi && ReagirDePres(ecart, bord, approcheDElle && approche >= reglages.pasAvantReaction)) return true;
                }
            }
            else approche = finDeLEcart = 0f;
            // Dans la zone du joueur, ou un peu plus loin mais avec une voisine qui fuit : le troupeau suit le mouvement.
            bool dansLaZone = joueurPousse && (distance < rayon || (!calme && distance < rayon * 1.6f && VoisineEnFuite()));
            resteDedans = calme && paturage && activite != Activite.Echappee && paturage.Contient(transform.position);

            if (!dansLaZone)
            {
                debutDeZone = -1f;
                // Elle ne s'arrête pas net : elle finit sa course en ralentissant, dans la même direction.
                if (rabattue && vitesseDeFuite > 0.1f)
                {
                    vitesseDeFuite = Mathf.MoveTowards(vitesseDeFuite, 0f, DecelerationDeFuite * Time.deltaTime);
                    Foncer();
                    return true;
                }
                vitesseDeFuite = 0f;
                return FinirRabattage();
            }

            // Elle voit le joueur arriver : elle tourne la TÊTE vers lui un instant avant de partir, pas le corps (il ferait demi-tour deux fois).
            // Chacune réagit à son rythme ; celle qui suit une voisine part tout de suite.
            if (debutDeZone < 0f) debutDeZone = Time.time;
            if (!rabattue)
            {
                if (!calme && !VoisineEnFuite())
                {
                    NoterCap(-ecart);
                    float delai = reglages.delaiReaction * reactivite;
                    if (Time.time - debutDeZone < delai) return true;
                }
                rabattue = true;
                LibererPlaces();
                if (activite != Activite.Echappee) activite = Activite.Errance;
                directionDeFuite = transform.forward;
                vitesseDeFuite = 0f;
            }

            float urgence = Mathf.Clamp01(1f - distance / rayon);
            // Celle qui suit le troupeau garde un trot franc même si elle est loin du joueur.
            urgence = Mathf.Max(urgence, 0.5f);
            float trot = reglages.vitesseTrotPied * reactivite;
            float voulue = Mathf.Lerp(reglages.vitesseErrance * 2f, trot, urgence);
            vitesseDeFuite = Mathf.MoveTowards(vitesseDeFuite, voulue, AccelerationDeFuite * Time.deltaTime);
            Vector3 versLeJoueur = ecart.sqrMagnitude > 0.0025f ? -ecart.normalized : transform.forward;
            Vector3 desiree = calme && sens != Vector3.zero ? PasDeCote(ecart, sens) : DirectionDesiree(-versLeJoueur, versLeJoueur);
            Vector3 choisie = MeilleureDirectionDeFuite(desiree);
            directionDeFuite = Vector3.RotateTowards(directionDeFuite, choisie, VirageDeFuite * Mathf.Deg2Rad * Time.deltaTime, 0f);
            Foncer();

            // Elle entre dans un autre pâturage : elle y vit désormais, s'il reste de la place.
            if (Time.time >= prochainControleDePaturage)
            {
                prochainControleDePaturage = Time.time + 0.25f;
                var ici = Paturage.Contenant(transform.position);
                if (ici && ici != paturage && !ici.Plein)
                {
                    ChangerDePaturage(ici);
                    laissee = false;
                }
            }
            return true;
        }

        // ───── Le joueur est tout près, à pied et sans courir (2026-12-22, « quand je suis proche d'une bête, il faut qu'elle réagisse ») ─────
        // D'abord elle tourne la tête vers lui (celle qui broute la relève) ; plus près, s'il approche encore, elle s'écarte de quelques pas francs, puis
        // reprend ce qu'elle faisait. Les autres ne bougent pas. Celle qui boit ou mange au bac y reste.

        float finDeLEcart, finDuRegard, prochainRegard;
        Vector3 pointDEcart;
        bool Regarde => Time.time < finDuRegard;

        // Vrai : elle s'écarte cette image.
        bool ReagirDePres(Vector3 loin, float bord, bool tropPres)
        {
            if (Time.time < finDeLEcart)
            {
                if (!Cheminer(pointDEcart, reglages.vitesseErrance * 1.8f, false) && !Bloquee()) return true;
                FinirLEcart();
                return false;
            }
            if (finDeLEcart > 0f) FinirLEcart();

            bool derange = activite == Activite.Errance || activite == Activite.Echappee || activite == Activite.Broute
                || activite == Activite.VersAbreuvoir || activite == Activite.VersRatelier;
            if (!derange || bord > reglages.distanceRegard) return false;
            if (Time.time >= prochainRegard)
            {
                finDuRegard = Time.time + Random.Range(2.5f, 4f);
                prochainRegard = finDuRegard + Random.Range(4f, 8f);
            }
            // (derrière elle : elle ne se tord pas le cou)
            if (Regarde && Vector3.Angle(transform.forward, -loin) < 130f) NoterCap(-loin);
            if (!tropPres || !TrouverUnEcart(loin.normalized)) return false;
            approche = 0f;
            tempsBloque = 0f;
            finDeLEcart = Time.time + 6f;
#if UNITY_EDITOR
            NoterDeplacement($"DE PRÈS : {Nom} s'écarte ({activite}), joueur à {bord:0.0} m de son corps, {Vector3.Angle(transform.forward, pointDEcart - transform.position):0}° à tourner");
#endif
            return true;
        }

        // Quelques mètres plus loin : à l'écart du joueur, plutôt devant elle, là où il y a de la place.
        bool TrouverUnEcart(Vector3 loin)
        {
            float meilleure = float.MinValue;
            for (int pas = -3; pas <= 3; pas++)
            {
                Vector3 direction = Quaternion.Euler(0f, pas * 30f, 0f) * loin;
                Vector3 point = transform.position + direction * 4f;
                if (activite == Activite.Echappee ? Paturage.Contenant(point) : !paturage.Contient(point, 1f)) continue;
                float note = Vector3.Dot(direction, loin) + 0.8f * Vector3.Dot(direction, transform.forward) + 0.2f * Mathf.Min(4f, EspaceAutour(point));
                if (note <= meilleure || !PeutAllerToutDroit(point)) continue;
                meilleure = note;
                pointDEcart = point;
            }
            return meilleure > float.MinValue;
        }

        // Elle allait boire, manger ou brouter : elle y retourne. Elle flânait : elle souffle un moment là où elle est.
        void FinirLEcart()
        {
            finDeLEcart = 0f;
            tempsBloque = 0f;
            if (activite != Activite.Errance && activite != Activite.Echappee) return;
            destination = transform.position;
            FaireUnePause(true);
        }

        // Elle ne franchit pas la clôture de son pâturage, même par une barrière ouverte (elle s'écarte d'un cavalier, elle ne fuit pas).
        bool resteDedans;

        // Hors de la route du cavalier, du côté où elle est déjà ; de l'autre si elle y est coincée.
        Vector3 PasDeCote(Vector3 ecart, Vector3 sens)
        {
            Vector3 droite = Vector3.Cross(Vector3.up, sens);
            float decalage = Vector3.Dot(ecart, droite);
            if (Mathf.Abs(decalage) > 0.4f) coteEvite = Mathf.Sign(decalage);
            Vector3 origine = transform.TransformPoint(corps.center);
            float Libre(Vector3 d) => Mathf.Min(DistanceLibre(origine, d, DemiLargeur * 0.9f), resteDedans ? paturage.AvantLaCloture(transform.position, d, 1.2f) : 100f);
            if (Mathf.Abs(decalage) < 1.5f && Libre(droite * coteEvite) < 1.5f && Libre(-droite * coteEvite) > 2f) coteEvite = -coteEvite;
            return (droite * coteEvite + sens * 0.2f).normalized;
        }

        // Une bête proche qui est en train de fuir (le troupeau suit son mouvement).
        bool VoisineEnFuite()
        {
            foreach (var autre in toutes)
            {
                if (autre == this || !autre.rabattue || autre.vitesseDeFuite < 1f) continue;
                if ((autre.transform.position - transform.position).sqrMagnitude <= 49f) return true;
            }
            return false;
        }

        // Où elle va : là où le JOUEUR la pousse, c'est-à-dire à l'opposé de lui. Elle ne choisit pas seule de passer par la barrière : c'est le
        // joueur qui la guide, en se plaçant du bon côté. Seul coup de pouce : tout près de l'issue (barrière ouverte, puis porte du pâturage
        // voisin), si le joueur la pousse à peu près dans cette direction, elle se laisse aller vers le passage au lieu de buter sur la clôture.
        Vector3 DirectionDesiree(Vector3 loin, Vector3 versLeJoueur)
        {
            // Juste après être entrée dans un nouveau pâturage, elle n'est plus attirée vers la sortie de celui-ci.
            if (Time.time - dernierChangementDePaturage < 15f || !TrouverBut(out Vector3 but)) return loin;
            Vector3 versLeBut = but - transform.position;
            versLeBut.y = 0f;
            float distance = versLeBut.magnitude;
            if (distance < 0.01f || distance > DistanceDuCoupDePouce) return loin;
            versLeBut /= distance;
            // Poussée dans une autre direction : elle suit le joueur, pas l'ouverture.
            if (Vector3.Dot(versLeBut, loin) < 0.35f) return loin;
            // Plus elle est près de l'issue, plus elle s'y laisse guider.
            float aide = Mathf.Lerp(0.3f, 0.9f, 1f - distance / DistanceDuCoupDePouce);
            return Vector3.Lerp(loin, versLeBut, aide).normalized;
        }

        const float DistanceDuCoupDePouce = 7f;

        // Le prochain point à atteindre pour sortir : devant la barrière ouverte, puis derrière, puis la porte du pâturage voisin, puis
        // dedans. Sans état : il se déduit de là où elle est (dans son pâturage ou dehors, alignée ou non sur le passage).
        bool TrouverBut(out Vector3 but)
        {
            but = default;
            if (!paturage) return false;
            Vector3 position = transform.position;
            var dedans = Paturage.Contenant(position);
            if (dedans == paturage)
            {
                var barriere = paturage.BarriereOuverteLaPlusProche(position);
                if (!barriere) return false;
                Vector3 dehors = barriere.VersLExterieur(paturage.transform.position);
                Vector3 depuis = position - barriere.Milieu;
                depuis.y = 0f;
                float profondeur = Vector3.Dot(depuis, dehors);
                float decalage = Mathf.Abs(Vector3.Dot(depuis, Vector3.Cross(Vector3.up, dehors)));
                // Loin du passage et pas dans son axe : elle va d'abord devant la barrière ; alignée, elle passe.
                but = decalage > 1.2f && profondeur < -0.5f ? paturage.DevantLaBarriere(barriere, 2.5f) : paturage.DerriereLaBarriere(barriere, 3f);
                return true;
            }
            // Dehors (ou dans un autre pâturage qui ne l'a pas encore accueillie) : vers la porte du pâturage voisin.
            var cible = paturage.AutrePaturageAccueillant(position);
            if (!cible) return false;
            var porte = cible.Porte;
            Vector3 ecart = position - porte.position;
            ecart.y = 0f;
            float avance = Vector3.Dot(ecart, porte.forward);
            float lateral = Mathf.Abs(Vector3.Dot(ecart, porte.right));
            but = avance < -2.5f && lateral > 1.5f ? porte.position - porte.forward * 4f : porte.position + porte.forward * 3f;
            return true;
        }

        // Avance dans la direction de fuite, à la vitesse courante, en se tournant dans le même sens.
        void Foncer()
        {
            if (directionDeFuite.sqrMagnitude < 0.0001f) return;
            if (resteDedans && paturage && paturage.AvantLaCloture(transform.position, directionDeFuite, 0.8f) < 0.2f)
            {
                vitesseDeFuite = 0f;
                return;
            }
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(directionDeFuite), VirageDeFuite * Time.deltaTime);
            // Ralentie tant qu'elle n'est pas tournée dans le sens de sa fuite (pas de glissade de côté).
            float alignement = Mathf.Max(0.3f, Vector3.Dot(transform.forward, directionDeFuite));
            Vector3 avant = transform.position;
            corps.Move(directionDeFuite * (vitesseDeFuite * alignement * Time.deltaTime) + Vector3.down * 5f * Time.deltaTime);
        }

        // La direction à prendre : la direction désirée, mais déviée vers là où c'est libre (contourner une clôture, un bac), dans le sens de
        // ses voisines qui fuient aussi, et à bonne distance d'elles (pas d'embouteillage).
        Vector3 MeilleureDirectionDeFuite(Vector3 desiree)
        {
            Vector3 origine = transform.TransformPoint(corps.center);
            float rayonBalayage = corps.radius * 0.9f * transform.lossyScale.x;
            Vector3 voisines = Vector3.zero, separation = Vector3.zero;
            foreach (var autre in toutes)
            {
                if (autre == this) continue;
                Vector3 ecartVoisine = transform.position - autre.transform.position;
                ecartVoisine.y = 0f;
                float d2 = ecartVoisine.sqrMagnitude;
                if (d2 < 4f && d2 > 0.0001f) separation += ecartVoisine / Mathf.Sqrt(d2) * (1f - Mathf.Sqrt(d2) / 2f);
                if (autre.rabattue && autre.vitesseDeFuite >= 0.5f && d2 <= 36f) voisines += autre.directionDeFuite;
            }
            if (voisines.sqrMagnitude > 0.01f) voisines.Normalize();
            if (separation.sqrMagnitude > 0.01f) separation.Normalize();

            Vector3 meilleure = desiree;
            float meilleurScore = float.MinValue;
            for (int pas = -4; pas <= 4; pas++)
            {
                Vector3 direction = Quaternion.Euler(0f, pas * 25f, 0f) * desiree;
                float libre = DistanceLibre(origine, direction, rayonBalayage);
                // (une barrière ouverte n'est pas une issue pour elle)
                if (resteDedans) libre = Mathf.Min(libre, paturage.AvantLaCloture(transform.position, direction, 1.2f));
                // Ce qui est libre loin devant compte autant que la direction désirée : on longe la clôture au lieu de s'y coller.
                float score = Vector3.Dot(direction, desiree) * 1f + (libre / DistanceDeVueObstacle) * 1.6f;
                if (voisines != Vector3.zero) score += Vector3.Dot(direction, voisines) * 0.4f;
                if (separation != Vector3.zero) score += Vector3.Dot(direction, separation) * 0.5f;
                // Garder la direction qu'elle a déjà : pas de zigzag d'une image à l'autre.
                score += Vector3.Dot(direction, directionDeFuite) * 0.3f;
                if (score > meilleurScore)
                {
                    meilleurScore = score;
                    meilleure = direction;
                }
            }
            return meilleure;
        }

        // Jusqu'où elle peut aller tout droit dans cette direction (au plus DistanceDeVueObstacle) : rien de solide devant (clôture, bac…).
        float DistanceLibre(Vector3 origine, Vector3 direction, float rayon)
        {
            float libre = DistanceDeVueObstacle;
            int nombre = Physics.SphereCastNonAlloc(origine, rayon, direction, impactsBalayage, DistanceDeVueObstacle, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < nombre; i++)
            {
                var impact = impactsBalayage[i];
                var c = impact.collider;
                if (c == corps || c is TerrainCollider || c is CharacterController || c.CompareTag("Player")) continue;
                if (c.GetComponentInParent<Animal>() || c.GetComponentInParent<Employe>()) continue;
                if (impact.distance <= 0f && impact.point == Vector3.zero) continue;
                libre = Mathf.Min(libre, impact.distance);
            }
            return libre;
        }

        // Le joueur ne la pousse plus et elle est arrêtée : elle reprend sa vie là où elle est (dans son pâturage, dans un autre qui
        // l'accueille, ou dehors).
        bool FinirRabattage()
        {
            if (!rabattue) return false;
            rabattue = false;
            vitesseDeFuite = 0f;
            var ici = Paturage.Contenant(transform.position);
            if (ici && (ici == paturage || !ici.Plein))
            {
                if (ici != paturage) ChangerDePaturage(ici);
                laissee = false;
                CommencerErrance();
            }
            else
            {
                // Hors de tout pâturage (ou dans un pâturage plein) : elle erre dehors, comme une bête échappée ; on peut la pousser encore.
                laissee = false;
                if (activite != Activite.Echappee) NoterSortie("poussée par le joueur");
                activite = Activite.Echappee;
                centreEchappee = transform.position;
                destination = PointDehors();
                finPause = Time.time + 1f;
            }
            return false;
        }

        // ───── Conduite (tutoriel) ─────

        public Paturage Paturage => auPnj ? null : paturage;
        public bool EnConduite => activite == Activite.Conduite;

        // Conduite (tutoriel) : la bête suit le chemin de barrière en barrière jusqu'au pâturage visé.
        // Échappée : depuis dehors, par la porte du pâturage visé (même si c'est le sien).
        public void Conduire(Paturage cible)
        {
            if (AvecLeJoueur || (cible == paturage && !Echappee)) return;
            LibererPlaces();
            chemin = Echappee ? cible.CheminDepuisDehors() : paturage.CheminVers(cible);
            etapeChemin = 0;
            paturageVise = cible;
            activite = Activite.Conduite;
        }

        void AvancerSousConduite()
        {
            Vector3 point = chemin[etapeChemin];
            Vector3 ecart = point - transform.position;
            ecart.y = 0f;
            Avancer(point, reglages.vitesseConduite);
            // Étapes larges : plusieurs bêtes passent la même barrière, elles ne peuvent pas toutes toucher le point.
            bool derniere = etapeChemin == chemin.Length - 1;
            if (ecart.magnitude < (derniere ? 0.5f : 1.5f) || (tempsBloque > 0.5f && ecart.magnitude < 3f))
            {
                tempsBloque = 0f;
                etapeChemin++;
                if (etapeChemin >= chemin.Length)
                {
                    ChangerDePaturage(paturageVise);
                    CommencerErrance();
                }
            }
        }

        // ───── Menée au licol par le joueur, ou transportée dans la camionnette ─────
        // Pendant ce temps elle compte encore pour son pâturage ; elle en change quand on la lâche dans un autre.

        public bool AvecLeJoueur => activite == Activite.Menee || activite == Activite.Transportee || activite == Activite.Van || activite == Activite.VersEnclos;
        public bool Transportee => activite == Activite.Transportee;
        public bool Libre => !AvecLeJoueur && !EnConduite;


        // PLUS AUCUNE INTERACTION SANS LE LASSO (2026-12-20, Benjamin : « le joueur ne pourra plus interagir avec la bête sans le lasso ; c'est
        // vraiment le lasso qui fait suivre la bête, la mettre dans la remorque, etc. ») : libre, volée ou menée par un voleur, [E] ne propose rien, on
        // la prend au lasso. Restent : celle qui a SA corde (au lasso, qui le suit, choisie, tenue par son cheval), et celle d'un véhicule sans
        // bouton (dans une remorque, c'est le bouton rouge qui les fait descendre). La corde lancée et le fer ne passent pas par ici.
        public bool SUtilise(Mains mains) => (activite == Activite.Menee && meneur == mains && !meneurPnj) || chevalQuiTient || Choisie
            || (Transportee && vehicule && (!vehicule.EstUnVan || (mains.BeteMenee && !vehicule.PorteOuverte)));

        public string Decrire(Mains mains, out bool peutAgir)
        {
            peutAgir = false;
            if (Sauvage || !SUtilise(mains)) return null;
            // elle marche seule vers sa place du van (ou en sort), ou vers l'enclos : rien à faire
            if (activite == Activite.Van || activite == Activite.VersEnclos) return null;
            if (Choisie) return null;   // (seulement « Enlever la corde », ActionsColonne)
            // Un cheval la tient : [E] reprend la corde.
            if (chevalQuiTient)
            {
                peutAgir = true;
                return $"Reprendre {Nom}";
            }
            // (2026-12-07, Benjamin : « pour que la bête arrête de nous suivre, pas le bouton G : quand on réinteragit avec elle, la colonne ») :
            // celle qui le suit : [E] ouvre la colonne, « Lâcher / Laisser X ici » (dans un pâturage elle y vit, dehors elle reste là)
            if (activite == Activite.Menee && !meneurPnj)
            {
                if (meneur != mains) return null;
                // (2026-12-18, tout passe par le lasso) au bout du lasso : elle suit déjà, sa corde arrive dans la main ; rien à choisir
                if (Lasso.Retient(this)) return null;
                // (2026-12-19) toujours possible : dans un pâturage plein, elle est laissée là, comme au lasso (avant : refusé, la corde restait)
                peutAgir = true;
                return TexteLacher;
            }
            // (2026-12-17) plusieurs bêtes peuvent le suivre ; celle du van visée pendant qu'il en mène : c'est le van qu'il vise
            if (mains.BeteMenee && Transportee && !(vehicule && vehicule.EstUnVan && vehicule.PorteOuverte)) return vehicule ? vehicule.Decrire(mains, out peutAgir) : null;
            if (mains.Brouette) return mains.LibererBrouette;
            if (mains.Recipient.EnMain) return mains.LibererRecipient;
            if (mains.Pancarte) return "Les mains sont prises par la pancarte (remets-la sur son poteau)";
            peutAgir = true;
            return $"Faire descendre {NomEtPoids}";
        }

        // [E] ouvre sa colonne, même pour une seule action ; sauf celle qui le suit (2026-12-18) : [E] la lâche tout de suite.
        // (2026-12-18, Benjamin : « pour enlever le lasso, je veux faire E et qu'il y ait une interaction : le bouton lâcher le lasso ») : au
        // bout du lasso, [E] ouvre la colonne (« Lâcher le lasso » / « Retour ») au lieu de le lâcher tout de suite.
        public override bool ColonneMemeSeule => !(activite == Activite.Menee && meneur && !meneurPnj) || Lasso.Retient(this);

        // Elle suit le joueur à pied, sans lasso sur elle : sa corde va de son cou à la main (CordeMenee).
        public bool MeneeParLeJoueur => activite == Activite.Menee && meneur && !meneurPnj && !chevalQuiTient && !Lasso.Retient(this);
        public Mains Meneur => meneur;

        public void Interagir(Mains mains)
        {
            if (activite == Activite.Van || activite == Activite.VersEnclos || !SUtilise(mains)) return;
            if (chevalQuiTient) chevalQuiTient.Corde.Rendre(chevalQuiTient, mains);
            else if (Transportee && mains.BeteMenee && !(vehicule.EstUnVan && vehicule.PorteOuverte)) vehicule.Interagir(mains);
            else if (Transportee) vehicule.Decharger(this, mains);
            else if (activite == Activite.Menee && meneur == mains && !meneurPnj)
            {
                var corde = Lasso.QuiTient(this);
                if (corde) corde.Detacher();   // elle suit, la corde revient
                else EnleverLeLasso(mains);
            }
        }

        // Prise au lasso, le cavalier descendu : un cheval qui sait le faire la tient (CordeDeSelle) : elle reste près de lui, les mains du joueur sont libres.
        Cheval chevalQuiTient;
        public Cheval TenuPar => chevalQuiTient;

        public void ConfierAuCheval(Cheval cheval)
        {
            if (meneur) meneur.RetirerMenee(this);
            meneur = null;
            chevalQuiTient = cheval;
        }

        public void ReprendreDuCheval(Mains mains)
        {
            chevalQuiTient = null;
            Prendre(mains);
        }

        // Libre (ni menée, ni dans la benne, ni conduite par le chien) : un lasso peut l'attraper, même échappée.
        // Sauvage, c'est son composant BeteSauvage que le lasso attrape (elle se débat), pas elle.
        // (2026-12-20) aussi une bête volée, ou celle qu'un voleur emmène : c'est au lasso qu'on les reprend.
        public bool PeutEtreAttrapee => !Sauvage && !auPnj && (Libre || MeneeParPnj);

        // Le lasso s'est refermé sur son cou : elle est au bout de la corde. Faux si elle n'est pas libre. (2026-12-17 : d'autres bêtes
        // peuvent déjà suivre le joueur.)
        public bool Attraper(Mains mains, Lasso lasso)
        {
            if (!PeutEtreAttrapee) return false;
            if (volee) Reprendre(mains);
            if (meneur != mains) Prendre(mains);
            return true;
        }

        public bool TenueAuLasso(Mains mains, Lasso lasso) => activite == Activite.Menee && meneur == mains;

        // Clic droit sur le lasso : dans un pâturage où elle peut vivre, elle y est lâchée ; ailleurs (dehors, ou un
        // pâturage plein), elle repart libre là où elle est (à reprendre au licol, au lasso ou avec le chien).
        public void EnleverLeLasso(Mains mains)
        {
            if (activite != Activite.Menee) return;
            if (PeutEtreLachee) Lacher();
            else LaisserIci();
        }

        // ───── Menée par un PNJ (2026-11-25, le vol de bêtes : VolDeBetes) : elle le suit comme elle suit le joueur ; le joueur peut la lui
        // reprendre ([E]). ─────
        Transform meneurPnj;
        public bool MeneeParPnj => meneurPnj && activite == Activite.Menee;

        public bool PrendreParPnj(Transform pnj)
        {
            if (!pnj || Sauvage || !Libre) return false;
            laissee = false;
            rabattue = false;
            LibererPlaces();
            meneurPnj = pnj;
            activite = Activite.Menee;
            return true;
        }

        // Il la lâche : dans un pâturage qui l'accueille, elle y vit ; ailleurs, elle flâne là (à reprendre).
        public void LaisserParPnj()
        {
            if (!meneurPnj) return;
            meneurPnj = null;
            if (activite != Activite.Menee) return;
            var ici = Paturage.Contenant(transform.position);
            if (ici && (ici == paturage || !ici.Plein))
            {
                if (ici != paturage) ChangerDePaturage(ici);
                CommencerErrance();
            }
            else LaisserIci();
        }

        void Prendre(Mains mains)
        {
            meneurPnj = null;
            laissee = false;
            vanQuitte = null;
            LibererPlaces();
            meneur = mains;
            longueurTenue = -1f;
            PreparerEcart();
            mains.AjouterMenee(this);
            activite = Activite.Menee;
            if (!GetComponent<CordeMenee>()) gameObject.AddComponent<CordeMenee>();
        }

        public bool PeutEtreLachee => PasDeLacher() == null;

        // Pourquoi on ne peut pas la lâcher ici (null : on peut). Elle compte déjà pour son propre pâturage.
        public string PasDeLacher()
        {
            var ici = Paturage.Contenant(transform.position);
            if (ici && ici != paturage && ici.Plein) return $"Ce pâturage est plein ({ici.Occupants} / {ici.CapaciteBetes} bêtes)";
            return null;
        }

        // La ligne de sa colonne quand elle suit le joueur (2026-12-07 : plus de [G]) : dans un pâturage elle y vivra, dehors elle reste là.
        public string TexteLacher => Paturage.Contenant(transform.position) && PeutEtreLachee
            ? $"Lâcher {Nom} ici"
            : $"Laisser {Nom} ici";

        // Lâchée dans un pâturage, elle y vit désormais ; dehors, elle reste là où on l'a laissée.
        public void Lacher()
        {
            if (activite != Activite.Menee || !PeutEtreLachee) return;
            var ici = Paturage.Contenant(transform.position);
            if (!ici)
            {
                LaisserIci();
                return;
            }
            meneur.RetirerMenee(this);
            meneur = null;
            if (ici != paturage) ChangerDePaturage(ici);
            CommencerErrance();
        }

        // Laissée hors d'un pâturage : elle flâne autour de cet endroit, sans boire ni manger, et ne rentre pas seule
        // (comme une bête échappée) ; on la reprend au licol ou au lasso, ou on la pousse. Elle compte toujours pour son
        // pâturage.
        void LaisserIci()
        {
            if (meneur) meneur.RetirerMenee(this);
            meneur = null;
            laissee = true;
            vaAttendre = false;
            activite = Activite.Echappee;
            centreEchappee = transform.position;
            destination = PointDehors();
            finPause = Time.time + 1f;
        }

        // Elle suit le joueur à quelques pas derrière lui. Distancée (le joueur court, ou la tire au lasso depuis son
        // cheval), elle se dépêche : plus elle est loin, plus elle va vite.
        void SuivreMeneur()
        {
            // Plus personne ne la tient (le PNJ qui la menait a disparu) : elle reste là.
            if (!chevalQuiTient && !meneurPnj && !meneur) { LaisserIci(); return; }
            // Tenue par un cheval : c'est lui qu'elle suit, à la longueur de la corde. Par un PNJ : lui. Sinon le joueur.
            Vector3 joueur = chevalQuiTient ? chevalQuiTient.transform.position : meneurPnj ? meneurPnj.position : meneur.Joueur.transform.position;
            Vector3 ecart = joueur - transform.position;
            ecart.y = 0f;
            // (2026-12-07, Benjamin : « elle reste collée à moi ; il faut qu'elle reste à 2 ou 3 m ») : menée par le JOUEUR, l'écart se compte
            // jusqu'au bout de son corps (2,5 m entre les centres laissaient ~1 m devant sa tête) ; elle repart quand il dépasse de 0,4 m
            // (sans à-coups à l'arrêt). Le cheval et le PNJ qui la mènent gardent l'ancien écart, entre les centres.
            if (!chevalQuiTient && !meneurPnj)
            {
                if (TenirTete(joueur, ecart.magnitude)) return;
                if (AuBoutDeLaCorde(joueur, ecart.magnitude)) return;
                if (SEcarterDuVan(joueur, ecart.magnitude)) return;
                SuivreLaTrace(joueur);
                return;
            }
            float vitesse = Mathf.Clamp((ecart.magnitude - 2.5f) * 1.5f, reglages.vitesseBeteMenee, 10f);
            if (ecart.magnitude > 2.5f) Avancer(joueur, vitesse);
            else Regarder(joueur);
        }

        bool rattrapeMeneur;

        // ───── (2026-12-18) Elle marche sur la TRACE du joueur (Mains.Trace), en FILE : la 1re à `ecartMenee` de lui (au bout de son
        // museau), chaque suivante une longueur de bête + `ecartFile` plus loin. Elle passe donc là où il est passé (autour des clôtures, des
        // granges) au lieu d'aller tout droit. Il revient vers elle : elle s'arrête ; trop près de sa tête, elle recule face à lui. ─────
        [Tooltip("En file derrière le joueur : l'écart (m) entre la croupe d'une bête et le museau de la suivante.")]
        [SerializeField, Min(0.2f)] float ecartFile = 1f;
        [Tooltip("Le joueur revient sur elle : à moins de cet écart (m, jusqu'à son museau), elle recule face à lui.")]
        [SerializeField, Min(0.2f)] float ecartRecul = 1.3f;
        float prochaineNoteSuivi;
        string modeSuivi = "";

        void SuivreLaTrace(Vector3 joueur)
        {
            var trace = meneur.Trace;
            if (boutAvant < 0f) MesurerBouts();
            float echelle = Mathf.Abs(transform.lossyScale.z);
            int rang = Mathf.Max(0, meneur.BetesMenees.IndexOf(this));
            // la distance voulue, le long de la trace, du joueur à son centre
            float voulue = ecartMenee + boutAvant * echelle + rang * ((boutAvant + boutArriere) * echelle + ecartFile);
            Vector3 ici = transform.position;
            ici.y = 0f;
            Vector3 lui = joueur;
            lui.y = 0f;

            // trop près de sa tête (il revient sur elle) : elle recule, face à lui
            float auMuseau = EcartAuCorps(joueur);
            if (rang == 0 && auMuseau < ecartRecul)
            {
                Vector3 loin = ici - lui;
                if (loin.sqrMagnitude < 0.0001f) loin = -transform.forward;
                loin.Normalize();
                Regarder(joueur);
                corps.Move(loin * (reglages.vitesseBeteMenee * 0.5f * Time.deltaTime) + Vector3.down * 5f * Time.deltaTime);
                NoterSuivi("recule", rang, auMuseau, voulue, 0f);
                return;
            }

            // le point de la trace le plus proche d'elle, et la distance (le long de la trace) jusqu'au joueur
            int proche = -1;
            float mieux = float.MaxValue;
            for (int k = 0; k < trace.Count; k++)
            {
                float d = (trace[k] - ici).sqrMagnitude;
                if (d < mieux) { mieux = d; proche = k; }
            }
            float surTrace = proche < 0 ? (lui - ici).magnitude : Mathf.Sqrt(mieux);
            float jusquaLui = 0f;
            if (proche >= 0)
            {
                for (int k = proche; k < trace.Count - 1; k++) jusquaLui += (trace[k + 1] - trace[k]).magnitude;
                jusquaLui += (lui - trace[trace.Count - 1]).magnitude + surTrace;
            }
            else jusquaLui = surTrace;
            // plus courte en ligne droite (il est revenu vers elle) : c'est celle-là qui compte
            jusquaLui = Mathf.Min(jusquaLui, Mathf.Max((lui - ici).magnitude, 0f) + (rang == 0 ? 0f : 99f));

            if (jusquaLui > voulue + 0.4f) rattrapeMeneur = true;
            else if (jusquaLui <= voulue) rattrapeMeneur = false;
            if (!rattrapeMeneur)
            {
                // elle attend : la tête vers lui (la 1re) ou vers la bête de devant
                Regarder(rang == 0 ? joueur : meneur.BetesMenees[rang - 1].transform.position);
                NoterSuivi("attend", rang, jusquaLui, voulue, surTrace);
                return;
            }
            // la carotte : 1,5 m plus loin sur la trace que son point le plus proche (jamais plus loin que la place voulue)
            Vector3 vise = lui;
            if (proche >= 0)
            {
                float reste = 1.5f, limite = jusquaLui - voulue;
                reste = Mathf.Min(reste, Mathf.Max(0.3f, limite));
                vise = trace[proche];
                Vector3 depuis = ici;
                // loin de la trace : elle la rejoint d'abord
                if (surTrace > 1.5f) vise = trace[proche];
                else
                {
                    for (int k = proche; k <= trace.Count; k++)
                    {
                        Vector3 suivant = k < trace.Count ? trace[k] : lui;
                        float l = (suivant - depuis).magnitude;
                        if (l >= reste) { vise = depuis + (suivant - depuis) * (reste / Mathf.Max(0.001f, l)); break; }
                        reste -= l;
                        depuis = suivant;
                        vise = suivant;
                    }
                }
            }
            vise.y = transform.position.y;
            // (2026-12-19) à pied : à l'allure du joueur, en douceur (avant : des élans de 4 m/s au moins puis l'arrêt, jusqu'à 10 pour le rattraper) ;
            // un peu plus vite que lui, pour revenir après un détour
            float vitesse = meneur.Monture ? Mathf.Clamp((jusquaLui - voulue) * 1.5f, reglages.vitesseBeteMenee, 10f)
                : Mathf.Clamp((jusquaLui - voulue) * 1.5f, 1.2f, reglages.allureAvecBete * 1.3f);
            if (PasserSurSaTrace(vise, vitesse))
            {
                NoterSuivi("passe (était coincée)", rang, jusquaLui, voulue, surTrace);
                return;
            }
            Avancer(vise, vitesse, 0.05f);
            NoterSuivi(surTrace > 1.5f ? "rejoint la trace" : "avance", rang, jusquaLui, voulue, surTrace);
        }

        // Le journal du suivi (Logs/Tests/suivre.txt), deux fois par seconde par bête.
        void NoterSuivi(string mode, int rang, float jusquaLui, float voulue, float surTrace)
        {
            if (Time.time < prochaineNoteSuivi && mode == modeSuivi) return;
            prochaineNoteSuivi = Time.time + 0.5f;
            modeSuivi = mode;
#if UNITY_EDITOR
            try
            {
                string dossier = System.IO.Path.Combine(Application.dataPath, "..", "Logs", "Tests");
                System.IO.Directory.CreateDirectory(dossier);
                System.IO.File.AppendAllText(System.IO.Path.Combine(dossier, "suivre.txt"),
                    $"[{Time.time:0.0}] {Nom} rang {rang} : {mode} · jusqu'au joueur {jusquaLui:0.0} m (voulu {voulue:0.0}) · écart à la trace {surTrace:0.0} m · bloquée {tempsBloque:0.0} s · trace {meneur.Trace.Count} points\n");
            }
            catch (System.Exception) { }
#endif
        }

        // Au bout du lasso, pas encore « Faire suivre » (2026-12-17) : elle reste où elle a été prise ; elle ne vient que tirée, quand le
        // joueur s'éloigne plus que la corde déroulée.
        float longueurTenue = -1f;
        public float LongueurTenue => longueurTenue;
        bool AuBoutDeLaCorde(Vector3 joueur, float distance)
        {
            var corde = Lasso.QuiTient(this);
            if (!corde) return false;
            // (2026-12-18, « que le lasso reste sur la bête ») : le lasso reste sur son cou et elle suit le joueur dès qu'il marche, sur sa
            // trace, comme une bête menée (avant, elle restait où elle avait été prise jusqu'à ce que la corde la tire)
            // (à cheval, rien ne change : la corde la tire)
            if (meneur && !meneur.Monture) return false;
            if (longueurTenue < 0f) longueurTenue = Mathf.Clamp(distance + 0.5f, 4f, Mathf.Max(4f, corde.LongueurCorde - 1f));
            if (distance > longueurTenue) rattrapeMeneur = true;
            else if (distance < longueurTenue - 1f) rattrapeMeneur = false;
            if (rattrapeMeneur) Avancer(joueur, Mathf.Clamp((distance - longueurTenue + 1f) * 1.5f, reglages.vitesseBeteMenee, 10f));
            else Regarder(joueur);
            return true;
        }

        // Descendue avec les autres (« toutes les bêtes ») : elle suit déjà le joueur, mais dégage d'abord la rampe et y attend que le van soit
        // vide ; s'il s'en va, elle le suit tout de suite.
        Remorque vanQuitte;
        public bool AttendPresDuVan => vanQuitte;
        Vector3 pointEcart;
        bool ecartee;

        public void DegagerLaRampe(Remorque van, Vector3 point)
        {
            if (activite != Activite.Menee) { AttendreA(point); return; }   // (le joueur est déjà reparti au volant)
            vanQuitte = van;
            pointEcart = point;
            ecartee = false;
            tempsBloque = 0f;
        }

        bool SEcarterDuVan(Vector3 joueur, float distance)
        {
            if (!vanQuitte) return false;
            if (!vanQuitte.EnDescente || distance > 14f) { vanQuitte = null; return false; }
            if (ecartee) Regarder(joueur);
            else ecartee = Avancer(pointEcart, reglages.vitesseBeteMenee * 0.6f, 0.4f) || Bloquee();
            return true;
        }

        // Ses mains peuvent mener une bête (il n'est pas au volant, rien de lourd dans les mains).
        static bool PeutMener(Mains m) => m && !m.Vehicule && !m.Brouette && !m.Pancarte && !(m.Recipient && m.Recipient.EnMain);
        // Le bout du MODÈLE visible, devant et derrière, dans son repère sans échelle (mesuré une fois sur ses rendus).
        // (2026-12-07, 2e essai : compté sur ses colliders, il restait 2,3-2,9 m jusqu'à la boîte mais 3,0-3,4 m entre les centres : la
        // boîte ne dépasse que de ~0,7 m, la tête de ~1,3 m ; la tête restait à ~1,5 m du joueur.)
        float boutAvant = -1f, boutArriere;

        void MesurerBouts()
        {
            if (croissance && croissance.Corps)
            {
                boutAvant = croissance.Corps.Avant * croissance.Corps.transform.localScale.z;
                boutArriere = croissance.Corps.Arriere * croissance.Corps.transform.localScale.z;
                return;
            }
            boutAvant = 0f;
            boutArriere = 0f;
            var versLocal = transform.worldToLocalMatrix;
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                if (!(r is MeshRenderer || r is SkinnedMeshRenderer)) continue;
                var b = r.localBounds;
                var m = versLocal * r.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 coin = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
                    float z = m.MultiplyPoint3x4(coin).z;
                    boutAvant = Mathf.Max(boutAvant, z);
                    boutArriere = Mathf.Max(boutArriere, -z);
                }
            }
            if (boutAvant <= 0.01f && boutArriere <= 0.01f) boutAvant = boutArriere = 1.2f;   // (aucun rendu : une demi-vache)
        }

        // La distance à plat entre ce point et le bout de son corps de ce côté (le museau s'il est devant elle, la croupe derrière).
        public float EcartAuCorps(Vector3 point)
        {
            if (boutAvant < 0f) MesurerBouts();
            Vector3 vers = point - transform.position;
            vers.y = 0f;
            float echelle = Mathf.Abs(transform.lossyScale.z);
            float bout = (Vector3.Dot(vers, transform.forward) >= 0f ? boutAvant : boutArriere) * echelle;
            return Mathf.Max(0f, vers.magnitude - bout);
        }

        // Debout dans la benne : elle suit la camionnette sans que leurs corps se gênent.
        public void MonterDans(Remorque remorque, Transform place)
        {
            if (meneur) meneur.RetirerMenee(this);
            meneur = null;
            meneurPnj = null;
            LibererPlaces();
            vehicule = remorque;
            activite = Activite.Transportee;
            corps.enabled = false;
            transform.SetParent(place, false);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            corps.enabled = true;
            // (2026-12-07, le van) ni les parois ni le pick-up ne la repoussent
            remorque.IgnorerCorps(corps, true);
        }

        // Posée au sol, libre (les voleurs la rendent : VolDeBetes) : elle flâne là, à ramener.
        public void DescendreLibre(Vector3 position)
        {
            if (!vehicule) return;
            corps.enabled = true;
            vehicule.IgnorerCorps(corps, false);
            vehicule = null;
            transform.SetParent(null);
            transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            corps.enabled = false;
            transform.position = position;
            corps.enabled = true;
            LaisserIci();
        }

        // Posée au sol derrière la camionnette, déjà au licol du joueur.
        public void DescendreA(Vector3 position, Mains mains)
        {
            corps.enabled = true;
            vehicule.IgnorerCorps(corps, false);
            vehicule = null;
            transform.SetParent(null);
            corps.enabled = false;
            transform.position = position;
            corps.enabled = true;
            Prendre(mains);
        }

        // ───── Le van (2026-12-07, Benjamin : « je vise la place et je mets la bête ; elle va toute seule dans son truc. Pour la sortir :
        // je fais sortir et là elle sort, elle recule ») ─────
        // 1. Approche : avec son corps, au pied de la rampe dans l'axe de sa place (en contournant le van s'il le faut ; bloquée plus de
        //    DureeBlocageMax, elle passe quand même, sans corps).
        // 2. Tourne : face au van, sur place.
        // 3. Monte : tout droit dans l'axe, la rampe puis le plancher, penchée selon la pente sous ses pattes, jusqu'à sa place (museau
        //    derrière l'avant).
        // 4. Recule (sortie) : le même axe à l'envers, toujours face au van, jusqu'au sol derrière ; puis elle suit le joueur qui l'a fait sortir.
        enum EtapeVan { Approche, Tourne, Monte, Recule, Parc }
        EtapeVan etapeVan;
        int placeVan, pointVan;
        bool fantomeVan;
        float lacetVan, debutVan;
        Mains sortiePour;
        System.Action<Bovin> apresSortie;
        readonly List<Vector3> pointsVan = new List<Vector3>();

        public bool DansLeCheminDuVan => activite == Activite.Van;
        // Pour le journal de l'essai : où elle en est.
        public string EtapeDuVan => activite != Activite.Van ? null : etapeVan == EtapeVan.Recule ? "sort du van à reculons"
            : etapeVan == EtapeVan.Parc ? (sortDuParc ? "revient du parc d'attente" : "va dans le parc d'attente")
            : etapeVan == EtapeVan.Approche ? (fantomeVan ? "va au pied de la rampe (passe sans corps)" : "va au pied de la rampe")
            : etapeVan == EtapeVan.Tourne ? "se tourne vers le van" : "monte dans le van";
        // La longueur de son modèle devant et derrière son centre (m, à sa taille).
        public float BoutAvantMetres { get { if (boutAvant < 0f) MesurerBouts(); return boutAvant * Mathf.Abs(transform.lossyScale.z); } }
        public float BoutArriereMetres { get { if (boutAvant < 0f) MesurerBouts(); return boutArriere * Mathf.Abs(transform.lossyScale.z); } }

        public bool MonteDansVan => activite == Activite.Van && etapeVan == EtapeVan.Monte;

        // Elle suit ce joueur (l'essai : « 4 bêtes me suivent »).
        public void SuivreJoueur(Mains mains)
        {
            if (!PeutMener(mains) || Transportee || DansLeCheminDuVan) return;
            if (meneur && meneur != mains) meneur.RetirerMenee(this);
            if (meneur != mains) Prendre(mains);
        }

        public void EntrerDansVan(Remorque van, int place)
        {
            // (2026-12-17, journal : chaque bête restait coincée 2,5 à 5 s au pied de la rampe, contre le joueur ou la porte ouverte) : ni l'un
            // ni l'autre ne la bloque ; l'oubli se fait tout seul quand son corps est coupé, au pied de la rampe
            van.IgnorerCorps(corps, true);
            var joueur = Joueur.Actuel ? Joueur.Actuel.GetComponent<CharacterController>() : null;
            if (joueur && joueur.enabled && corps.enabled) Physics.IgnoreCollision(corps, joueur, true);
            // (2026-12-19) ni son cheval
            var cavalier = Joueur.Actuel ? Joueur.Actuel.GetComponentInChildren<Mains>() : null;
            var cheval = cavalier && cavalier.Monture ? cavalier.Monture.GetComponent<CharacterController>() : null;
            if (cheval && cheval.enabled && corps.enabled) Physics.IgnoreCollision(corps, cheval, true);
            if (meneur) meneur.RetirerMenee(this);
            meneur = null;
            meneurPnj = null;
            laissee = false;
            rabattue = false;
            LibererPlaces();
            vehicule = van;
            placeVan = place;
            activite = Activite.Van;
            etapeVan = EtapeVan.Approche;
            van.CheminDeSol(place, transform.position, BoutAvantMetres, pointsVan);
            pointVan = 0;
            fantomeVan = false;
            tempsBloque = 0f;
            debutVan = Time.time;
            Debug.Log($"Ranch : {Nom} va dans le van {van.name}, place {place} ({pointsVan.Count} points au sol ; modèle : {BoutAvantMetres:0.00} m devant, " +
                      $"{BoutArriereMetres:0.00} m derrière son centre).", this);
        }

        // « mains » : elle suit ensuite ce joueur ; « apres » : ce qu'elle fait une fois en bas (l'enclos, attendre à l'écart).
        public void SortirDuVan(Mains mains, System.Action<Bovin> apres = null)
        {
            if (!Transportee || !vehicule) return;
            sortiePour = mains;
            apresSortie = apres;
            placeVan = System.Array.IndexOf(vehicule.Betes, this);
            corps.enabled = false;
            transform.SetParent(vehicule.transform, true);
            lacetVan = transform.localEulerAngles.y;
            activite = Activite.Van;
            etapeVan = EtapeVan.Recule;
            debutVan = Time.time;
            Debug.Log($"Ranch : {Nom} sort du van {vehicule.name} à reculons.", this);
        }

        void AvancerDansVan()
        {
            // le van a disparu (vendu, détruit) : elle reste là où elle est
            if (!vehicule || placeVan < 0)
            {
                transform.SetParent(null, true);
                transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
                corps.enabled = true;
                vehicule = null;
                LaisserIci();
                return;
            }
            var van = vehicule;
            switch (etapeVan)
            {
                case EtapeVan.Approche:
                {
                    Vector3 cible = van.transform.TransformPoint(pointsVan[pointVan]);
                    float vitesse = Mathf.Max(reglages.vitesseBeteMenee, 1.2f);
                    bool arrivee;
                    if (fantomeVan)
                    {
                        Vector3 p = Vector3.MoveTowards(new Vector3(transform.position.x, 0f, transform.position.z), new Vector3(cible.x, 0f, cible.z), vitesse * Time.deltaTime);
                        p.y = TerrainJeu.SolOuRoute(p, transform.position.y, transform);
                        transform.position = p;
                        Regarder(cible);
                        arrivee = new Vector2(p.x - cible.x, p.z - cible.z).sqrMagnitude < 0.09f;
                    }
                    else
                    {
                        arrivee = Avancer(cible, vitesse, 0.3f);
                        if (!arrivee && Bloquee())
                        {
                            fantomeVan = true;
                            corps.enabled = false;
                            Debug.Log($"Ranch : {Nom} est bloquée en allant au van : elle passe sans corps.", this);
                        }
                    }
                    if (!arrivee) break;
                    if (++pointVan < pointsVan.Count) break;
                    // au pied de la rampe : elle est désormais dans le repère du van (il peut bouger, elle avec)
                    corps.enabled = false;
                    transform.SetParent(van.transform, true);
                    lacetVan = transform.localEulerAngles.y;
                    etapeVan = EtapeVan.Tourne;
                    break;
                }
                case EtapeVan.Tourne:
                {
                    lacetVan = Mathf.MoveTowardsAngle(lacetVan, 0f, 150f * Time.deltaTime);
                    PoserDansVan(transform.localPosition.z, van.FinDePlace(placeVan, BoutAvantMetres).x, 0f);
                    if (Mathf.Abs(Mathf.DeltaAngle(lacetVan, 0f)) < 1f) etapeVan = EtapeVan.Monte;
                    break;
                }
                case EtapeVan.Monte:
                {
                    Vector3 fin = van.FinDePlace(placeVan, BoutAvantMetres);
                    float avant = transform.localPosition.z;
                    float z = Mathf.MoveTowards(avant, fin.z, van.VitesseMontee * Time.deltaTime);
                    PoserDansVan(z, fin.x, van.VitesseMontee);
                    PasDansVan(van, Mathf.Abs(z - avant));
                    if (Mathf.Abs(z - fin.z) < 0.001f) ArriverDansVan(van);
                    break;
                }
                case EtapeVan.Parc: AvancerParc(); break;
                case EtapeVan.Recule:
                {
                    Vector3 fin = van.FinDeRecul(placeVan, BoutAvantMetres);
                    float avant = transform.localPosition.z;
                    float z = Mathf.MoveTowards(avant, fin.z, van.VitesseRecul * Time.deltaTime);
                    PoserDansVan(z, fin.x, van.VitesseRecul);
                    PasDansVan(van, Mathf.Abs(z - avant));
                    if (Mathf.Abs(z - fin.z) < 0.001f) SortieDuVanFinie(van);
                    break;
                }
            }
        }

        // Dans le repère du van, à ce z : à la hauteur du sol sous ses pattes avant et arrière, penchée selon la pente (la rampe).
        void PoserDansVan(float z, float xVoulu, float vitesseX)
        {
            var van = vehicule;
            float avant = 0.6f * BoutAvantMetres, arriere = 0.6f * BoutArriereMetres;
            float hAvant = van.HauteurSol(z + avant), hArriere = van.HauteurSol(z - arriere);
            float y = Mathf.Lerp(hArriere, hAvant, arriere / Mathf.Max(0.01f, avant + arriere));
            float x = Mathf.MoveTowards(transform.localPosition.x, xVoulu, Mathf.Max(0.3f, vitesseX) * Time.deltaTime);
            transform.localPosition = new Vector3(x, y, z);
            float pente = Mathf.Atan2(hAvant - hArriere, Mathf.Max(0.01f, avant + arriere)) * Mathf.Rad2Deg;
            transform.localRotation = Quaternion.Euler(-pente, lacetVan, 0f);
        }

        // (2026-12-18, Benjamin : « je veux vraiment un truc où c'est satisfaisant » au chargement) : sur la rampe et le plancher, un coup de
        // sabot sourd à chaque pas (`pasSurRampe` m de marche), et le van encaisse son poids (Remorque.Encaisser : la caisse se tasse un peu).
        [Tooltip("Dans le van : un coup de sabot tous les combien de mètres de marche (rampe et plancher).")]
        [SerializeField, Min(0.1f)] float pasSurRampe = 0.45f;
        [Tooltip("Volume des sabots sur la rampe et le plancher du van (0 : aucun son).")]
        [SerializeField, Range(0f, 1f)] float volumeSabotsVan = 0.7f;
        float marcheDansVan;

        void PasDansVan(Remorque van, float marche)
        {
            marcheDansVan += marche;
            if (marcheDansVan < pasSurRampe) return;
            marcheDansVan -= pasSurRampe;
            // seulement sur la rampe ou le plancher (pas au sol derrière)
            if (transform.localPosition.z < van.BasDeRampeZ) return;
            if (volumeSabotsVan > 0f)
                AudioSource.PlayClipAtPoint(SonsBetes.SabotSurBois(Random.Range(0, 3)), transform.position + Vector3.up * 0.2f, volumeSabotsVan * Random.Range(0.8f, 1f));
            van.Encaisser(transform.localPosition.x, Poids * 0.25f);
        }

        void ArriverDansVan(Remorque van)
        {
            // le dernier pas, tout son poids posé : le van se tasse
            van.Encaisser(transform.localPosition.x, Poids);
            activite = Activite.Transportee;
            transform.SetParent(van.PlaceBete(placeVan), true);
            transform.localRotation = Quaternion.identity;
            corps.enabled = true;
            van.IgnorerCorps(corps, true);
            van.BeteInstallee();
            Debug.Log($"Ranch : {Nom} est à sa place dans le van (place {placeVan}, {Time.time - debutVan:0.0} s depuis l'ordre).", this);
        }

        void SortieDuVanFinie(Remorque van)
        {
            van.Liberer(this);
            transform.SetParent(null, true);
            Vector3 p = transform.position;
            p.y = TerrainJeu.SolOuRoute(p, p.y, transform);
            transform.SetPositionAndRotation(p, Quaternion.Euler(0f, transform.eulerAngles.y, 0f));
            corps.enabled = true;
            van.IgnorerCorps(corps, false);
            vehicule = null;
            Debug.Log($"Ranch : {Nom} est sortie du van ({Time.time - debutVan:0.0} s).", this);
            if (PeutMener(sortiePour)) Prendre(sortiePour);
            else LaisserIci();
            sortiePour = null;
            var suite = apresSortie;
            apresSortie = null;
            suite?.Invoke(this);
        }

        // Elle va attendre là, dehors, d'un bon pas (le van qu'on vide) ; descendue dans un pâturage qui l'accueille, elle y vit.
        bool vaAttendre;
        public void AttendreA(Vector3 point)
        {
            var ici = Paturage.Contenant(transform.position);
            if (ici && (ici == paturage || !ici.Plein))
            {
                if (ici != paturage) ChangerDePaturage(ici);
                CommencerErrance();
                return;
            }
            LaisserIci();
            centreEchappee = destination = point;
            finPause = 0f;
            tempsBloque = 0f;
            vaAttendre = true;
        }

        // ───── L'enclos de vente (2026-12-16, Benjamin : « elles se heurtent sur les barrières, elle veut pas rentrer ; il faudrait que le
        // joueur puisse cliquer dans l'enclos et dire à la bête d'y aller ») : comme le van, elle y va SEULE. Avec son corps jusque devant
        // l'entrée (elle contourne la clôture ; bloquée, elle passe sans corps), puis sans corps par l'entrée jusqu'à une place libre. ─────
        EnclosVente enclosVise;
        readonly List<Vector3> pointsEnclos = new List<Vector3>();
        int pointEnclos, pointEntree;
        bool sansCorps;

        // (2026-12-22) À l'abattoir : le commerçant à qui elle est livrée (AbattoirCentral.Attribuer) ; null : à personne.
        public NegociationCommercant Pour { get; set; }
        // Ce que la remorque avait perdu à l'arrivée (%, LivraisonProtegee) : le commerçant paye moins. Elle, elle n'a rien.
        public float AbimeTransport { get; set; }

        // L'enclos où elle va (null : elle n'y va pas) et la place qu'elle y prendra.
        public EnclosVente VaDansEnclos => activite == Activite.VersEnclos ? enclosVise : null;
        public Vector3 PlaceDansEnclos => pointsEnclos.Count > 0 ? pointsEnclos[pointsEnclos.Count - 1] : transform.position;

        // « quai » : elle descend d'une remorque garée devant la barrière ouverte : elle y va, puis tout droit dedans.
        public void AllerDansEnclos(EnclosVente enclos, QuaiLivraison quai = null, float cote = 0f)
        {
            if (!enclos) return;
            if (meneur) meneur.RetirerMenee(this);
            meneur = null;
            meneurPnj = null;
            laissee = false;
            rabattue = false;
            LibererPlaces();
            enclosVise = enclos;
            pointEntree = enclos.CheminVers(transform.position, enclos.PlaceLibre(this), pointsEnclos);
            if (quai)
            {
                pointEntree = quai.CheminVers(transform.position, pointsEnclos[pointsEnclos.Count - 1], pointsEnclos, cote);
            }
            pointEnclos = 0;
            sansCorps = false;
            tempsBloque = 0f;
            activite = Activite.VersEnclos;
        }

        void AvancerVersEnclos()
        {
            if (!enclosVise)
            {
                corps.enabled = true;
                LaisserIci();
                return;
            }
            if (!sansCorps && pointEnclos >= pointEntree) SansCorps();
            Vector3 cible = pointsEnclos[pointEnclos];
            float vitesse = reglages.vitesseBeteMenee * 0.75f;
            bool arrivee;
            if (sansCorps) arrivee = AvancerSansCorps(cible, vitesse, 0.3f);
            else
            {
                arrivee = Avancer(cible, vitesse, 0.5f);
                if (!arrivee && Bloquee()) SansCorps();
            }
            if (!arrivee || ++pointEnclos < pointsEnclos.Count) return;
            corps.enabled = true;
            enclosVise = null;
            LaisserIci();   // dans un enclos, elle y reste
        }

        void SansCorps()
        {
            sansCorps = true;
            corps.enabled = false;
        }

        // Comme Avancer (elle tourne, et ralentit tant qu'elle n'est pas en face), mais rien ne l'arrête. Vrai : arrivée.
        bool AvancerSansCorps(Vector3 cible, float vitesse, float tolerance)
        {
            Vector3 vers = cible - transform.position;
            vers.y = 0f;
            float distance = vers.magnitude;
            if (distance < tolerance) return true;
            Regarder(cible);
            float alignement = Mathf.Max(0.15f, Vector3.Dot(transform.forward, vers / distance));
            Vector3 p = transform.position + vers / distance * Mathf.Min(vitesse * alignement * Time.deltaTime, distance);
            p.y = TerrainJeu.SolOuRoute(p, transform.position.y, transform);
            transform.position = p;
            return false;
        }

        // La bête vit désormais ici : elle boit à ses abreuvoirs (le plus proche qui a de l'eau) et mange à ce râtelier.
        void ChangerDePaturage(Paturage nouveau)
        {
            AuJoueur = true;
            dernierChangementDePaturage = Time.time;
            QuitterPaturage();
            paturage = nouveau;
            abreuvoir = paturage.Abreuvoir;
            ratelier = paturage.Ratelier;
            if (!auPnj) paturage.Arrivee();
            paturage.EauVersee += AccourirBoire;
            paturage.FoinDepose += AccourirManger;
        }

        void QuitterPaturage()
        {
            if (!paturage) return;
            LibererPlaces();
            if (!auPnj) paturage.Depart();
            paturage.EauVersee -= AccourirBoire;
            paturage.FoinDepose -= AccourirManger;
        }

        // Règles « par minute », appliquées en continu à chaque frame
        // pour éviter des sauts brusques.
        void EvoluerAvecLeTemps(float minutes)
        {
            soif = Mathf.Max(0f, soif - BaisseSoifParMinute * minutes);
            faim = Mathf.Max(0f, faim - BaisseFaimParMinute * Appetit * minutes);

            sante = Mathf.Clamp(sante + SanteGagnee(minutes, reglages.seuilBienNourri, reglages.gainSanteParMinute,
                reglages.perteSante, reglages.secondesPerteUneJaugeVide, reglages.secondesPerteDeuxJaugesVides), Immortelles ? 1f : 0f, 100f);

            ageMinutes += minutes * RythmeCroissance;
            SuivreJauges(minutes);
            if (race) EvoluerSelonLaRace();
        }

        // Sa santé change à cause du lieu où elle vit (FumierPaturage : trop de fumier, ou bien propre).
        public void ChangerSante(float points)
        {
            sante = Mathf.Clamp(sante + points, Immortelles ? 1f : 0f, 100f);
            if (points < 0f) MontrerDetresse();
        }

        bool BienNourrie => soif > reglages.seuilBienNourri && faim > reglages.seuilBienNourri;

        // Une vache pleine met bas au bout de la gestation, puis se repose. Elle ne devient plus pleine toute seule (2026-12-07) :
        // c'est le joueur qui lance la reproduction (LancerReproduction, colonne des actions).
        void AvancerGestation(float minutes)
        {
            // Avec le joueur (licol, camionnette), tout est en pause : pas de naissance dans la benne.
            if (sexe != Sexe.Vache || !EstAdulte || AvecLeJoueur || GestationEnPause) return;
            if (enTravail) return;   // (elle attend le joueur : BovinNaissance)
            if (gestationRestante > 0f)
            {
                // Plafonné au réglage : si on raccourcit la gestation, une vache déjà pleine en profite tout de suite.
                gestationRestante = Mathf.Min(gestationRestante, MinutesGestation) - minutes;
                if (gestationRestante <= 0f && !CommencerLeTravail()) MettreBas();
                return;
            }
            if (reposRestant > 0f) reposRestant = Mathf.Min(reposRestant, MinutesRepos) - minutes;
        }

        // ───── Reproduction lancée par le joueur (2026-12-07, Benjamin : « quand on interagit avec un taureau ou une vache, si les
        // conditions le permettent, pouvoir lancer la reproduction » ; plus rien d'automatique). Dans la colonne des actions de la vache
        // comme du taureau : « Reproduire avec X » (le partenaire possible le plus proche du même pâturage), grisée avec la raison sinon.
        // Le taureau marche jusqu'à la vache (derrière elle), ils restent ensemble secondesEnsemble, puis elle est pleine. ─────

        Bovin partenaire;
        bool ensemble;
        float debutReproduction, finEnsemble;
        string refusReproductionAnnonce = "";
        public bool EnReproduction => activite == Activite.Reproduction;

        // La MÊME action à pied et à cheval, aux mêmes distances (2026-12-19, Benjamin : « faut que j'aie le bouton d'interaction dans la roue, comme sur
        // le cheval » ; « pourquoi ce n'est absolument pas les mêmes distances ? »).
        ActionColonne ActionChoisir(Mains mains)
        {
            if (!mains.Monture && (mains.PouleTenue || !PeutMener(mains))) return null;
            // (en pleine lutte, d'abord la maîtriser)
            string refus = ResisteAuLasso ? "elle se débat" : TroupeauChoisi.RefusRemorque(this);
            return refus == null ? new ActionColonne { nom = "Choisir cette bête", agir = Choisir }
                : new ActionColonne { nom = $"Choisir cette bête ({refus})", possible = false, raison = refus, agir = Choisir };
        }

        public override List<ActionColonne> ActionsColonne(Mains mains)
        {
            if (activite == Activite.Menee && meneur == mains && !meneurPnj && Lasso.Retient(this)) return new List<ActionColonne>
            {
                // (2026-12-19, Benjamin : « sur le cheval, avec le lasso, on fait choisir cette bête » ; puis à pied aussi, pareil)
                // (2026-12-19, « quand la remorque est pleine, il ne faut pas que ça soit possible ») : grisée, et elle dit pourquoi
                // (2026-12-19, « si la remorque est très loin, faut que le joueur le sache ») : pareil, « remorque trop loin »
                ActionChoisir(mains),
                ActionReproduire(),
                new ActionColonne { nom = "Lâcher le lasso", agir = () => EnleverLeLasso(mains) },
            };
            if (activite == Activite.Menee && meneur == mains && !meneurPnj) return new List<ActionColonne>
            {
                ActionChoisir(mains) is ActionColonne choix && (choix.possible || mains.Monture || choix.raison != "pas de remorque") ? choix : null,
                mains.BetesMenees.Count < 2 ? null : new ActionColonne { nom = "Lâcher toutes les bêtes ici", agir = () => { foreach (var b in mains.BetesMenees.ToArray()) b.EnleverLeLasso(mains); } },
            };
            // (2026-12-19, « je pouvais plus l'enlever de la bête ») : une choisie garde la corde au cou ; on la lui enlève, elle reprend sa vie là
            if (Choisie) return new List<ActionColonne> { new ActionColonne { nom = "Enlever la corde", agir = NePlusChoisir } };
            return Sauvage ? base.ActionsColonne(mains) : new List<ActionColonne>();
        }

        // Au bout du lasso, dans son pâturage (2026-12-20 ; avant, sur une bête libre). Null : elle n'y est pas.
        ActionColonne ActionReproduire()
        {
            if (!DansSonPaturage || race) return null;   // (une bête de race : dans l'enclos, EnclosCroisement)
            string refus = RefusReproduction(out Bovin autre);
            if (ResisteAuLasso) refus = "elle se débat";
            // La colonne grise la ligne sans dire pourquoi (aucun texte d'aide à l'écran) : la raison va dans la console, une fois par changement.
            if (refus != refusReproductionAnnonce)
            {
                refusReproductionAnnonce = refus;
                Debug.Log(refus == null ? $"Ranch : {Nom} peut se reproduire avec {autre.Nom}."
                    : $"Ranch : {Nom} ne peut pas se reproduire : {refus} (soif {soif:0}, faim {faim:0}, seuil {reglages.seuilBienNourri:0} ; " +
                      $"pâturage {(paturage ? $"{paturage.name} {paturage.Occupants}/{paturage.CapaciteBetes} bêtes" : "aucun")}).", this);
            }
            return new ActionColonne
            {
                nom = autre ? $"Reproduire avec {autre.Nom}" : "Reproduire", possible = refus == null, raison = refus,
                // (La colonne a pu rester ouverte pendant que les choses changeaient : on revérifie.)
                agir = () => { if (DansSonPaturage && !ResisteAuLasso && RefusReproduction(out Bovin choisi) == null) LancerReproduction(choisi); },
            };
        }

        // Null si la reproduction est possible (« choisi » = le partenaire) ; sinon la raison, et « choisi » = le partenaire le plus proche
        // s'il y en a un (c'est peut-être lui qui ne peut pas).
        string RefusReproduction(out Bovin choisi)
        {
            choisi = null;
            if (!paturage || Echappee) return $"{Nom} n'est pas dans un pâturage";
            if (!ReproductionPermise) return "Pas maintenant";
            string refus = RefusPourReproduire();
            if (refus != null) return refus;
            // Place pour le veau : bêtes présentes + veaux à naître (vaches pleines ou avec un taureau en ce moment).
            int veauxANaitre = 0;
            foreach (var autre in toutes)
                if (autre.paturage == paturage && autre.sexe == Sexe.Vache && (autre.gestationRestante > 0f || autre.EnReproduction)) veauxANaitre++;
            if (paturage.Occupants + veauxANaitre >= paturage.CapaciteBetes) return "Plus de place pour un veau dans ce pâturage";

            Bovin pret = null, plusProche = null;
            float distancePret = float.MaxValue, distanceProche = float.MaxValue;
            foreach (var autre in toutes)
            {
                if (autre == this || autre.sexe == sexe || autre.paturage != paturage || autre.Sauvage || !autre.EstAdulte || !autre.Libre || autre.Echappee) continue;
                float distance = (autre.transform.position - transform.position).sqrMagnitude;
                if (distance < distanceProche) { distanceProche = distance; plusProche = autre; }
                if (distance < distancePret && autre.RefusPourReproduire() == null) { distancePret = distance; pret = autre; }
            }
            if (pret) { choisi = pret; return null; }
            if (plusProche) { choisi = plusProche; return plusProche.RefusPourReproduire(); }
            return sexe == Sexe.Vache ? "Pas de taureau adulte dans ce pâturage" : "Pas de vache adulte dans ce pâturage";
        }

        // Ce qui empêche CETTE bête de se reproduire maintenant (null : rien).
        string RefusPourReproduire()
        {
            if (!EstAdulte) return $"{Nom} est encore un veau";
            if (Choisie) return $"{Nom} est choisie pour partir";
            if (EnReproduction) return partenaire ? $"{Nom} est déjà avec {partenaire.Nom}" : $"{Nom} n'est pas libre";
            if (sexe == Sexe.Vache && gestationRestante > 0f) return $"{Nom} est déjà pleine";
            if (sexe == Sexe.Vache && reposRestant > 0f) return $"{Nom} se remet de son vêlage";
            if (soif <= reglages.seuilBienNourri) return $"{Nom} a soif";
            if (faim <= reglages.seuilBienNourri) return $"{Nom} a faim";
            return null;
        }

        void LancerReproduction(Bovin autre)
        {
            var vache = sexe == Sexe.Vache ? this : autre;
            var taureau = sexe == Sexe.Vache ? autre : this;
            vache.CommencerReproduction(taureau);
            taureau.CommencerReproduction(vache);
            Debug.Log($"Ranch : reproduction lancée : {taureau.Nom} va rejoindre {vache.Nom} " +
                      $"({Vector3.Distance(taureau.transform.position, vache.transform.position):0.0} m).", vache);
        }

        void CommencerReproduction(Bovin autre)
        {
            if (meneur) meneur.RetirerMenee(this);   // (elle était au bout du lasso : il revient)
            meneur = null;
            LibererPlaces();
            activite = Activite.Reproduction;
            partenaire = autre;
            ensemble = false;
            debutReproduction = Time.time;
            tempsBloque = 0f;
        }

        void FinirReproduction()
        {
            partenaire = null;
            ensemble = false;
            CommencerErrance();
        }

        void AvancerReproduction()
        {
            // L'autre n'y est plus (pris au licol, au lasso, poussé par le joueur, vendu, changé de pâturage) : chacun reprend sa vie.
            if (!partenaire || !partenaire.EnReproduction || partenaire.partenaire != this || partenaire.paturage != paturage)
            {
                Debug.Log($"Ranch : reproduction interrompue ({Nom} : {(partenaire ? partenaire.Nom + " n'est plus avec elle" : "le partenaire a disparu")}).", this);
                FinirReproduction();
                return;
            }
            if (sexe == Sexe.Vache)
            {
                // Elle l'attend sur place ; le taureau compte sur elle pour le temps passé ensemble.
                if (!ensemble)
                {
                    if (Time.time - debutReproduction <= secondesPourRejoindre) return;
                    Debug.Log($"Ranch : reproduction abandonnée : {partenaire.Nom} n'a pas rejoint {Nom} en {secondesPourRejoindre:0} s " +
                              $"(encore {Vector3.Distance(partenaire.transform.position, transform.position):0.0} m).", this);
                }
                else
                {
                    if (Time.time < finEnsemble) return;
                    gestationRestante = MinutesGestation;
                    Debug.Log($"Ranch : {Nom} est pleine ({partenaire.Nom}) : naissance dans {MinutesGestation:0.0} min.", this);
                }
                var taureau = partenaire;
                FinirReproduction();
                taureau.FinirReproduction();
                return;
            }

            // Le taureau : il va se placer derrière elle, dans son axe, puis reste là, tourné comme elle.
            var vache = partenaire;
            Vector3 avantVache = vache.transform.forward;
            avantVache.y = 0f;
            avantVache = avantVache.sqrMagnitude > 0.0001f ? avantVache.normalized : Vector3.forward;
            if (ensemble)
            {
                Regarder(transform.position + avantVache);
                return;
            }
            Vector3 derriere = vache.transform.position - avantVache * (vache.BoutArriereMetres + 0.5f * BoutAvantMetres);
            Vector3 versLui = transform.position - vache.transform.position;
            versLui.y = 0f;
            // Devant elle ou à côté : il la contourne par son côté avant d'aller derrière (sinon il pousse contre elle).
            Vector3 cible = derriere;
            float longueurVache = vache.BoutAvantMetres + vache.BoutArriereMetres;
            if (Vector3.Dot(versLui, avantVache) > -vache.BoutArriereMetres && versLui.magnitude < longueurVache + 2f)
            {
                Vector3 cote = Vector3.Cross(Vector3.up, avantVache) * (Vector3.Dot(versLui, Vector3.Cross(Vector3.up, avantVache)) >= 0f ? 1f : -1f);
                // (un mètre plus en arrière que sa croupe : une fois là, il n'est plus « à côté », il va derrière elle)
                cible = vache.transform.position + cote * 2f - avantVache * (vache.BoutArriereMetres + 1f);
            }
            Vector3 ecart = derriere - transform.position;
            ecart.y = 0f;
            bool arrive = Avancer(cible, reglages.vitesseVersAbreuvoir, 0.4f) && cible == derriere;
            if (arrive || (tempsBloque > 0.5f && ecart.magnitude < 1.5f))
            {
                ensemble = vache.ensemble = true;
                vache.finEnsemble = Time.time + vache.secondesEnsemble;
                Debug.Log($"Ranch : {Nom} a rejoint {vache.Nom} en {Time.time - debutReproduction:0.0} s ; ensemble {vache.secondesEnsemble:0} s.", vache);
            }
        }

        // ───── Pour le tutoriel ─────

        public void RendrePleine(float minutes) => gestationRestante = minutes;

        // La naissance tout de suite (mini-jeu de vêlage réussi) ; retourne le veau.
        public Bovin MettreBasMaintenant() => MettreBas();

        // Le dernier veau de cette vache (null si elle n'a pas encore mis bas).
        public Bovin DernierVeau { get; private set; }

        // Appelé juste après Instantiate (avant Start) : le pâturage où elle vivra.
        public void PreparerPaturage(Paturage paturageDeDepart) => paturage = paturageDeDepart;

        // (sexe et place choisis d'avance : le mini-jeu de naissance)
        Bovin MettreBas(Sexe? sexeVoulu = null, Vector3? place = null, Quaternion? sens = null)
        {
            gestationRestante = 0f;
            reposRestant = MinutesRepos;
            // Le veau est du prefab de son sexe (avec ses propres réglages) ; sans prefab renseigné, une copie de la mère.
            var sexeDuVeau = sexeVoulu ?? (Random.value < 0.5f ? Sexe.Vache : Sexe.Taureau);
            Vector3 ou = place ?? PlaceDuVeau();
            var cap = sens ?? transform.rotation;
            var modele = ModelePour(sexeDuVeau);
            var veau = modele ? Instantiate(modele, ou, cap) : Instantiate(this, ou, cap);
            if (modele) veau.PreparerPaturage(paturage);
            veau.PreparerNaissance(sexeDuVeau);
            NaitreDeRace(veau);
            DernierVeau = veau;
            return veau;
        }

        bool EauDisponible => paturage.EauDisponible;
        // L'herbe devant sa bouche.
        Vector3 Bouchee => transform.position + transform.forward * 1.3f;
        bool NourritureDisponible => paturage.Herbe >= 1f || paturage.FoinDisponible;

        // Elle a soif : elle va au bac (même vide, pour l'attendre), sauf si le bac est vide
        // et qu'elle a faim avec de quoi manger : elle mange d'abord, puis reviendra attendre l'eau.
        // (Seulement s'il y a au moins un abreuvoir dans son pâturage : sinon elle n'a nulle part où aller.)
        bool DoitAllerBoire => soif < reglages.seuilSoif && AUnAbreuvoir && (EauDisponible || !(faim < reglages.seuilFaim && NourritureDisponible));

        bool AUnAbreuvoir
        {
            get
            {
                bool oui = paturage.Abreuvoirs.Count > 0;
                if (!oui && !averti)
                {
                    averti = true;
                    Debug.LogWarning($"Ranch : {Nom} a soif mais aucun abreuvoir n'est dans la zone de {paturage.NomAffiche} ({paturage.name}).", this);
                }
                return oui;
            }
        }
        bool averti;

        // Pour boire comme pour manger, elle va au point le plus proche d'elle qui est rempli (le plus proche
        // tout court s'ils sont tous vides, pour y attendre). En chemin, si un autre devient le meilleur
        // (le sien s'est vidé, ou on vient d'en remplir un plus près), elle change d'avis.
        void ChoisirActivite()
        {
            PointDisparu();
            if (ChoisirLeMelange()) return;   // (une bête de race dans l'enclos des croisements : BovinRace)
            switch (activite)
            {
                case Activite.VersAbreuvoir:
                    if (!abreuvoir || (!DoitAllerBoire && !(accourt && abreuvoir.Eau > 0.5f))) CommencerErrance();
                    // Vide, et un autre a de l'eau et une place.
                    else if (abreuvoir.Eau <= 0.5f && EauDisponible && PlaceAuBac(true)) AllerAbreuvoir();
                    else
                    {
                        destination = abreuvoir.PlacePour(this);
                        if (!abreuvoir.AuBord(this)) RenoncerAuBac(true);
                    }
                    break;

                case Activite.Boit:
                    if (soif >= Rassasiee)
                    {
                        finContentement = Time.time + DureeContentement;
                        CommencerErrance();
                    }
                    else if (abreuvoir.Eau <= 0f)
                    {
                        // Bac vide en plein milieu : si elle a encore soif, elle va à un autre bac qui a de l'eau,
                        // ou reste attendre devant celui-ci.
                        if (soif < reglages.seuilSoif && EauDisponible) AllerAbreuvoir();
                        else if (soif < reglages.seuilSoif) activite = Activite.VersAbreuvoir;
                        else CommencerErrance();
                    }
                    break;

                case Activite.Broute:
                    if (faim >= Rassasiee || paturage.Herbe <= 0f || !paturage.HerbeSous(Bouchee) || (Serree && faim >= reglages.seuilFaim - 15f)) CommencerErrance();
                    else if (soif < reglages.seuilSoif && EauDisponible && PlaceAuBac(true)) AllerAbreuvoir();
                    break;

                case Activite.VersRatelier:
                    if (!ratelier || !paturage.FoinDisponible) CommencerErrance();
                    else if (ratelier.Contenu.quantite < 1f && PlaceAuBac(false)) AllerRatelier();
                    else
                    {
                        destination = ratelier.PlacePour(this);
                        if (!ratelier.AuBord(this)) RenoncerAuBac(false);
                    }
                    break;

                case Activite.MangeFoin:
                    if (faim >= Rassasiee)
                    {
                        finContentement = Time.time + DureeContentement;
                        CommencerErrance();
                    }
                    // Râtelier vide en plein repas : un autre qui a du foin, sinon elle repart.
                    else if (ratelier.Contenu.quantite <= 0f)
                    {
                        if (paturage.FoinDisponible) AllerRatelier();
                        else CommencerErrance();
                    }
                    else if (soif < reglages.seuilSoif && EauDisponible && PlaceAuBac(true)) AllerAbreuvoir();
                    break;

                case Activite.Errance:
                    // La soif passe avant la faim, et la bête va au bac même vide pour l'attendre :
                    // ça montre au joueur qu'on compte sur lui (sauf si elle a faim et de quoi manger).
                    // Pour manger, l'herbe d'abord ; le foin du râtelier quand le pâturage est épuisé.
                    // Seulement s'il y a une place pour elle : sinon elle continue sa vie ailleurs, et y va quand une place se libère.
                    if (DoitAllerBoire && PlaceAuBac(true)) AllerAbreuvoir();
                    else if (faim < reglages.seuilFaim)
                    {
                        if (paturage.MeilleurQueLHerbe && PlaceAuBac(false)) AllerRatelier();   // du foin de qualité : avant l'herbe
                        // (pas collée à une autre : elle va brouter plus loin, sauf si elle a vraiment faim)
                        else if (paturage.Herbe >= 1f && paturage.HerbeSous(Bouchee) && (!Serree || faim < reglages.seuilFaim - 15f)) activite = Activite.Broute;
                        // (herbe par endroits, rien sous elle : elle cherche en flânant ; vraiment affamée, elle va au foin)
                        else if (paturage.FoinDisponible && (paturage.Herbe < 1f || faim < reglages.seuilFaim - 20f) && PlaceAuBac(false)) AllerRatelier();
                    }
                    break;
            }
        }

        // Son abreuvoir ou son râtelier a disparu (rangé, supprimé) : elle repart flâner, et en cherchera un autre.
        void PointDisparu()
        {
            if ((activite == Activite.VersAbreuvoir || activite == Activite.Boit) && !abreuvoir) CommencerErrance();
            if ((activite == Activite.VersRatelier || activite == Activite.MangeFoin) && !ratelier) CommencerErrance();
        }

        void Agir()
        {
            PointDisparu();
            switch (activite)
            {
                case Activite.Errance:
                {
                    if (Time.time < finPause && !Serree) break;
                    finPause = 0f;
                    // (son prochain coin se choisit en repartant : les autres ont bougé pendant sa pause)
                    if (butAtteint == destination) destination = PointDErrance();
                    butAtteint = null;
                    bool arrivee = Cheminer(destination, reglages.vitesseErrance, false);
                    if (arrivee || Bloquee())
                    {
                        FaireUnePause(arrivee);
                        TenterEvasion();
                    }
                    break;
                }

                case Activite.VersLaBarriere:
                    // Refermée entre-temps : elle retourne flâner.
                    if (!barriereEvasion || !barriereEvasion.OuvertePourLesBetes || AvecUnCavalier) CommencerErrance();
                    else if (Cheminer(destination, reglages.vitesseErrance, false, 0.5f) || ArriveeGenee())
                    {
                        destination = paturage.DerriereLaBarriere(barriereEvasion);
                        activite = Activite.Sort;
                    }
                    else if (Bloquee()) CommencerErrance();
                    break;

                case Activite.Sort:
                    if (AvecUnCavalier && paturage.Contient(transform.position)) CommencerErrance();
                    else if (Cheminer(destination, reglages.vitesseErrance, false, 0.5f) || ArriveeGenee())
                    {
                        laissee = false;
                        activite = Activite.Echappee;
                        NoterSortie("partie seule par la barrière ouverte");
                        centreEchappee = transform.position;
                        destination = PointDehors();
                    }
                    else if (Bloquee()) CommencerErrance();
                    break;

                case Activite.Echappee:
                    // Elle erre dehors, sans boire ni manger, et ne rentre pas seule (sauf le joueur à cheval : RentrerSeule).
                {
                    if (RentrerSeule()) break;
                    if (Time.time < finPause && !Serree) break;
                    finPause = 0f;
                    if (butAtteint == destination) destination = PointDehors();
                    butAtteint = null;
                    bool arrivee = Cheminer(destination, vaAttendre ? reglages.vitesseBeteMenee * 0.6f : reglages.vitesseErrance, false);
                    if (arrivee || Bloquee())
                    {
                        vaAttendre = false;
                        FaireUnePause(arrivee);
                    }
                    break;
                }

                case Activite.VersAbreuvoir:
                {
                    bool auBord = abreuvoir.AuBord(this);
                    if (Cheminer(destination, reglages.vitesseVersAbreuvoir, auBord) || ArriveeGenee())
                    {
                        Regarder(transform.position + abreuvoir.FacePour(this));
                        if (abreuvoir.Eau > 0.5f && auBord) activite = Activite.Boit;
                    }
                    // Bloquée loin de sa place (clôture, autre bac…) : elle essaie l'autre côté du bac.
                    else if (Bloquee())
                        destination = abreuvoir.ChangerDeCote(this);
                    break;
                }

                case Activite.Boit:
                {
                    Regarder(transform.position + abreuvoir.FacePour(this));
                    float points = reglages.soifRegagneeParSeconde * Time.deltaTime;
                    float ratio = reglages.eauParPointDeSoif;
                    // On ne regagne que ce que l'abreuvoir peut réellement fournir.
                    soif += ratio > 0f ? abreuvoir.Retirer(points * ratio) / ratio : points;
                    abreuvoir.Agiter(0.4f * Time.deltaTime);
                    break;
                }

                case Activite.Broute:
                {
                    // L'herbe s'use avec le temps (voir Paturage) : brouter ne fait que nourrir la bête.
                    var herbe = paturage.NourritureHerbe;
                    Manger(herbe, reglages.faimRegagneeParSeconde * Time.deltaTime / herbe.valeurNutritive);
                    break;
                }

                case Activite.VersRatelier:
                {
                    bool auBord = ratelier.AuBord(this);
                    if (Cheminer(destination, reglages.vitesseVersAbreuvoir, auBord) || ArriveeGenee())
                    {
                        if (auBord) activite = Activite.MangeFoin;
                    }
                    else if (Bloquee()) RenoncerAuBac(false);   // elle n'y arrive pas : elle laisse sa place et réessaiera
                    break;
                }

                case Activite.MangeFoin:
                {
                    Regarder(transform.position - ratelier.transform.forward);
                    var nourriture = ratelier.Contenu.nourriture;
                    if (!nourriture || MangerLeMelange(nourriture)) break;
                    // Le râtelier se vide selon la consommation réglée (kgFoinParMinute),
                    // sans changer ce que la nourriture apporte à la bête.
                    float parPoint = FoinParPointDeFaim;
                    float points = ratelier.Retirer(reglages.faimRegagneeParSeconde * Time.deltaTime * parPoint) / parPoint;
                    Manger(nourriture, points / nourriture.valeurNutritive);
                    break;
                }
            }
            soif = Mathf.Min(soif, 100f);
            faim = Mathf.Min(faim, 100f);
        }

        // Manger « unites » de nourriture : la faim monte de sa valeur nutritive,
        // le poids de son gain de poids (plus pour un veau, qui grandit), de moins en moins
        // en approchant du poids max : vite au début, puis lentement, sans jamais le dépasser.
        void Manger(Nourriture nourriture, float unites)
        {
            if (unites <= 0f) return;
            faim += unites * nourriture.valeurNutritive;
            NoterRepas(nourriture, unites, reglages.NoteNourriture(nourriture));
            if (race) return;   // (son poids : celui de sa race, BovinRace)
            poids += PoidsPris(unites * nourriture.gainPoids * reglages.multiplicateurPrisePoids
                     * (EstAdulte ? 1f : reglages.multiplicateurCroissanceVeau), poids, Mathf.Max(1f, PoidsMax));
        }

        // Appelé pendant qu'on verse : la réponse immédiate du troupeau au geste du joueur.
        void AccourirBoire()
        {
            if ((activite != Activite.Errance && activite != Activite.Broute) || soif >= reglages.seuilAppelEau) return;
            // Plus de place au bac : elle ne vient pas s'y entasser.
            if (!PlaceAuBac(true)) return;
            AllerAbreuvoir();
            accourt = activite == Activite.VersAbreuvoir;
        }

        // Appelé quand on dépose du foin : comme pour l'eau, les bêtes un peu affamées accourent.
        void AccourirManger()
        {
            // Seulement si le pâturage est épuisé : sinon elles préfèrent l'herbe.
            if ((activite == Activite.Errance || activite == Activite.Broute) && (paturage.Herbe < 1f || paturage.MeilleurQueLHerbe)
                && faim < reglages.seuilAppelNourriture && soif >= reglages.seuilSoif)
            {
                if (paturage.RatelierLibrePour(this)) AllerRatelier();
            }
        }

        void AllerRatelier()
        {
            LibererPlaces();
            ratelier = paturage.RatelierLibrePour(this);
            // Pas de râtelier, ou plus de place : elle continue de flâner.
            if (!ratelier)
            {
                CommencerErrance();
                return;
            }
            activite = Activite.VersRatelier;
            destination = ratelier.PlacePour(this);
        }

        void AllerAbreuvoir()
        {
            LibererPlaces();
            abreuvoir = paturage.AbreuvoirLibrePour(this);
            // Pas d'abreuvoir, ou plus de place : elle continue de flâner.
            if (!abreuvoir)
            {
                CommencerErrance();
                return;
            }
            activite = Activite.VersAbreuvoir;
            destination = abreuvoir.PlacePour(this);
        }

        // ───── S'échapper ─────

        // Sortie par une barrière ouverte : elle erre dehors autour de l'endroit où elle est sortie.
        public bool Echappee => activite == Activite.Echappee;
        Barriere barriereEvasion;
        Vector3 centreEchappee;
        // Vrai si le joueur l'a laissée là (pas sortie seule par une barrière) : sa fiche le dit autrement.
        bool laissee;

        // Elle vient de choisir où flâner : si une barrière de son pâturage est ouverte, elle peut aller voir dehors.
        // (Pas pendant le tutoriel, ni pendant que le chien mène le troupeau.)
        void TenterEvasion()
        {
            if (!EvasionsPossibles || AvecUnCavalier || Random.value >= reglages.chanceEvasion) return;
            var barriere = paturage.BarriereOuverte();
            if (!barriere) return;
            LibererPlaces();
            barriereEvasion = barriere;
            destination = paturage.DevantLaBarriere(barriere);
            activite = Activite.VersLaBarriere;
        }

        // Sans aucun pâturage dans la scène : elle flâne dehors autour de là où elle est (comme laissée hors d'un pâturage), sans boire ni
        // manger ni vieillir ; on la prend au licol, on la pousse, on la lâche. Dès qu'un pâturage existe, elle le rejoint (Update).
        void ResterDehors()
        {
            LibererPlaces();
            laissee = true;
            activite = Activite.Echappee;
            centreEchappee = transform.position;
            destination = PointDehors();
            finPause = Time.time + 1f;
        }

        void VivreSansPaturage()
        {
            if (activite == Activite.Van) AvancerDansVan();
            else if (activite == Activite.VersEnclos) AvancerVersEnclos();
            else if (Choisie) AvancerChoisie();
            else if (activite != Activite.Transportee)
            {
                if (!Libre) rabattue = false;
                else if (Rabattre())
                {
                    AnimerTeteEtQueue();
                    AjusterTaille();
                    return;
                }
                if (activite == Activite.Menee) SuivreMeneur();
                else
                {
                    if (activite != Activite.Echappee) ResterDehors();
                    Agir();
                }
            }
            AnimerTeteEtQueue();
            AjusterTaille();
        }

        void CommencerErrance()
        {
            LibererPlaces();
            activite = Activite.Errance;
            butAtteint = null;
            destination = PointDErrance();
        }

        // Arrivée dans son coin : elle s'arrête un moment. Elle a buté contre quelque chose : elle repart presque tout de suite, ailleurs.
        void FaireUnePause(bool arrivee)
        {
            vientDeButer = !arrivee;
            if (!arrivee) NoterDemiTour();
            finPause = Time.time + (arrivee ? Random.Range(reglages.pauseErrance.x, reglages.pauseErrance.y) : 0.4f);
            butAtteint = destination;
        }

        // Rien de solide entre elle et ce point (clôture, bac, coffre…).
        bool PeutAllerToutDroit(Vector3 point)
        {
            Vector3 origine = transform.TransformPoint(corps.center);
            Vector3 ecart = point - transform.position;
            ecart.y = 0f;
            float distance = ecart.magnitude;
            if (distance < 0.1f) return true;
            float rayon = corps.radius * 0.9f;
            int nombre = Physics.SphereCastNonAlloc(origine, rayon, ecart / distance, impactsBalayage, distance, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < nombre; i++)
            {
                var impact = impactsBalayage[i];
                var c = impact.collider;
                // Ce qui bouge (bêtes, joueur, employés) ne compte pas, ni le sol, ni ce qui la touche déjà.
                if (c == corps || c is TerrainCollider || c is CharacterController || c.CompareTag("Player")) continue;
                if (c.GetComponentInParent<Animal>() || c.GetComponentInParent<Employe>()) continue;
                if (impact.distance <= 0f && impact.point == Vector3.zero) continue;
                return false;
            }
            return true;
        }

        // Son pâturage a été déplacé (PC) : elle est emmenée avec lui, et repart flâner.
        public void Teleporter(Vector3 position, Quaternion rotation)
        {
            corps.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            corps.enabled = true;
            if (!EnConduite) CommencerErrance();
        }

        // Elle quitte sa place à l'abreuvoir et au râtelier (une autre peut la prendre).
        void LibererPlaces()
        {
            accourt = false;
            if (abreuvoir) abreuvoir.Liberer(this);
            if (ratelier) ratelier.Liberer(this);
        }

        // Coincée tout près de sa place (une autre bête la gêne) : elle s'arrête là.
        bool ArriveeGenee()
        {
            Vector3 ecart = destination - transform.position;
            ecart.y = 0f;
            return tempsBloque > 0.5f && ecart.magnitude < 1.5f;
        }

        void AnimerTeteEtQueue()
        {
            if (tete)
            {
                bool baissee = activite == Activite.Boit || activite == Activite.Broute || activite == Activite.MangeFoin;
                Quaternion cible = Quaternion.Euler(baissee ? AngleTeteBaissee : 0f, 0f, 0f);
                tete.localRotation = Quaternion.RotateTowards(tete.localRotation, cible, 90f * Time.deltaTime);
            }
            if (queue)
            {
                // Remue en buvant ou en mangeant le foin, et encore un peu après : la bête est contente.
                bool contente = activite == Activite.Boit || activite == Activite.MangeFoin || Time.time < finContentement;
                float angle = contente ? Mathf.Sin(Time.time * 9f) * 30f : Mathf.Sin(Time.time * 1.3f) * 4f;
                queue.localRotation = Quaternion.Euler(0f, 0f, angle);
            }
        }

        // La taille suit le poids : on VOIT ses bêtes profiter (ou maigrir).
        // Racine carrée pour rester lisible sans que les gros bœufs deviennent des géants.
        void AjusterTaille()
        {
            if (croissance) { croissance.Suivre(this); return; }   // (les vrais modèles, un par âge : CroissanceBovin)
            float reference = Mathf.Max(1f, PoidsDepart);
            Vector3 taille = Vector3.one * Mathf.Sqrt(Mathf.Max(poids, 1f) / reference);
            // Rien à réécrire si la taille n'a pas changé (évite de prévenir le Transform et ses enfants pour rien) ; on compare à la
            // taille réelle, donc une échelle changée ailleurs (changement de parent) est quand même remise.
            if (transform.localScale == taille) return;
            transform.localScale = taille;
        }
    }
}
