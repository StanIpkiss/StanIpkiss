using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Une bête : des besoins qui baissent avec le temps, une santé et un poids
    // qui en découlent, et un comportement autonome (boire, brouter, flâner).
    // Côté eau, tout est pensé pour que le geste du joueur ait une réponse :
    // une bête assoiffée attend devant le bac vide, les bêtes accourent quand
    // on verse, et elles remuent la queue en buvant.
    public class Bovin : Animal, IInteractif, ICibleLasso, IApprivoisable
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

        // Faux pendant le tutoriel : pas de gestation ni de naissance naturelles (c'est le tutoriel qui les décide).
        public static bool ReproductionNaturelle = true;
        // Vrai au début du tutoriel : la vache pleine attend l'étape de la naissance.
        public static bool GestationEnPause;
        // Vrai pendant le tutoriel : la santé ne descend jamais à 0 (aucune bête ne meurt).
        public static bool Immortelles;
        // Faux pendant le tutoriel : les bêtes ne s'échappent pas par une barrière ouverte.
        public static bool EvasionsPossibles = true;

        // Toutes les bêtes actives du ranch (remplie par OnEnable/OnDisable) : sert à trouver un taureau dans le même pâturage, et évite
        // de fouiller la scène (FindObjectsByType) pour les compter. Ne pas détruire ni créer de bête en la parcourant.
        static readonly List<Bovin> toutes = new List<Bovin>();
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
        enum Activite { Errance, VersAbreuvoir, Boit, Broute, VersRatelier, MangeFoin, Conduite, Menee, Transportee, VersLaBarriere, Sort, Echappee }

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
        public float PrixKgAbattoir => prixKgAbattoir;
        public float PrixKgBoucher => prixKgBoucher;
        public float PoidsNaissance => poidsNaissance;
        public float PoidsDepart => poidsAdulteDepart;
        public float MinutesCroissance => minutesCroissance;
        public float MinutesGestation => minutesGestation;
        float PoidsMax => poidsMax;
        float MinutesRepos => minutesRepos;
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
        public override float Soif => soif;
        public override float Faim => faim;
        public override float Sante => sante;
        public float Poids => poids;
        public Sexe SexeBete => sexe;

        // Les bêtes de départ ont l'âge adulte mais n'ont pas d'historique : leur qualité part de leur arrivée.
        public bool EstAdulte => ageMinutes >= MinutesCroissance;
        public float AgeMois => ageMinutes * 60f / reglages.secondesParMois;
        // Minutes avant la naissance du veau (0 = pas pleine).
        public float MinutesAvantNaissance => gestationRestante;

        // Ce que montre la fiche : sexe, veau, ou vache pleine avec le temps avant la naissance ; échappée, d'abord ça.
        public string Description => Sauvage
            ? (sexe == Sexe.Vache ? "Vache sauvage" : "Taureau sauvage")
            : Echappee && laissee ? $"{DescriptionBete} · laissée hors du pâturage (ne boit ni ne mange) : reprends-la au licol"
            : Echappee ? $"{DescriptionBete} · ÉCHAPPÉE : ramène-la au licol ou avec le chien" : DescriptionBete;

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
        }

        // Maîtrisée au lasso : elle devient une bête du ranch (le pâturage le plus proche la compte), menée au bout de
        // la corde. Même bête, même nom, même robe. Elle reste au bout de la corde.
        public ICibleLasso Apprivoiser(Mains mains)
        {
            RejoindrePaturage();
            Prendre(mains);
            return this;
        }

        // Devenue sauvage (case cochée en jeu) : elle quitte le joueur qui la menait et son pâturage.
        public void DevenirSauvage()
        {
            if (meneur) meneur.BeteMenee = null;
            meneur = null;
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
            acheteur.BeteMenee = this;
        }

        Mains meneurAuDepart;
        BeteSauvee restauree;
        int numero;

        // Appelé juste après Instantiate (avant Start) pour une bête rechargée depuis la sauvegarde.
        public void PreparerRestauration(BeteSauvee sauvee, Paturage paturageSauve)
        {
            restauree = sauvee;
            sexe = (Sexe)sauvee.sexe;
            paturage = paturageSauve;
        }

        // L'état de la bête pour la sauvegarde. Une bête au licol ou dans la benne est
        // rangée dans son pâturage (elle y sera au rechargement).
        public BeteSauvee Sauver() => new BeteSauvee
        {
            numero = numero, sexe = (int)sexe, paturage = paturage ? paturage.name : "",
            // Une bête échappée est sauvée dans son pâturage (au rechargement, elle y est).
            position = AvecLeJoueur || EnConduite || Echappee ? paturage.PointAleatoire() : transform.position,
            rotationY = transform.eulerAngles.y,
            soif = soif, faim = faim, sante = sante, poids = poids, ageMinutes = ageMinutes,
            gestationRestante = gestationRestante, reposRestant = reposRestant,
            cumulJauges = cumulJauges, minutesSuivies = minutesSuivies,
            cumulNoteNourriture = cumulNoteNourriture, unitesMangees = unitesMangees,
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
                ChangerDePaturage(depart);
            }

            if (restauree != null)
            {
                var r = restauree;
                numero = r.numero;
                soif = r.soif; faim = r.faim; sante = r.sante; poids = r.poids; ageMinutes = r.ageMinutes;
                gestationRestante = r.gestationRestante; reposRestant = r.reposRestant;
                cumulJauges = r.cumulJauges; minutesSuivies = r.minutesSuivies;
                cumulNoteNourriture = r.cumulNoteNourriture; unitesMangees = r.unitesMangees;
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
            else if (!Sauvage) CommencerErrance();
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
            if (meneur) meneur.BeteMenee = null;
        }

        void Update()
        {
            // Sauvage : BeteSauvage la mène ; ni besoins, ni pâturage.
            if (Sauvage)
            {
                AjusterTaille();
                return;
            }
            // Plus sauvage (case décochée en jeu) mais sans pâturage : elle rejoint le plus proche, et y flâne.
            if (!paturage)
            {
                RejoindrePaturage();
                if (!paturage) return;
                if (activite != Activite.Menee) CommencerErrance();
            }
            // Dans la remorque, tout est figé (jauges, santé, âge) : le trajet ne pénalise pas la bête.
            if (activite != Activite.Transportee) EvoluerAvecLeTemps(paturage.DeltaMinutes);
            Reproduire(paturage.DeltaMinutes);
            switch (activite)
            {
                case Activite.Conduite: AvancerSousConduite(); break;
                case Activite.Menee: SuivreMeneur(); break;
                case Activite.Transportee: break;
                default:
                    ChoisirActivite();
                    Agir();
                    break;
            }
            AnimerTeteEtQueue();
            AjusterTaille();
        }

        // ───── Conduite par le chien ─────

        public Paturage Paturage => paturage;
        public bool EnConduite => activite == Activite.Conduite;

        // Poussée par le chien : la bête suit le chemin de barrière en barrière jusqu'au pâturage visé.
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

        public bool AvecLeJoueur => activite == Activite.Menee || activite == Activite.Transportee;
        public bool Transportee => activite == Activite.Transportee;
        bool Libre => !AvecLeJoueur && !EnConduite;

        public string Decrire(Mains mains, out bool peutAgir)
        {
            peutAgir = false;
            if (Sauvage) return null;
            if (activite == Activite.Menee) return PeutEtreLachee ? TexteLacher : PasDeLacher();
            if (mains.BeteMenee) return $"Tu mènes déjà {mains.BeteMenee.Nom}";
            if (mains.Brouette) return mains.LibererBrouette;
            if (mains.Recipient.EnMain) return mains.LibererRecipient;
            if (mains.Pancarte) return "Les mains sont prises par la pancarte (remets-la sur son poteau)";
            if (EnConduite) return "Le chien la mène";
            peutAgir = true;
            return Transportee ? $"Faire descendre {Nom}" : $"Prendre {Nom} au licol";
        }


        public void Interagir(Mains mains)
        {
            if (Transportee) vehicule.Decharger(this, mains);
            else Prendre(mains);
        }

        // Libre (ni menée, ni dans la benne, ni conduite par le chien) : un lasso peut l'attraper, même échappée.
        // Sauvage, c'est son composant BeteSauvage que le lasso attrape (elle se débat), pas elle.
        public bool PeutEtreAttrapee => !Sauvage && Libre;

        // Le lasso s'est refermé sur son cou : elle est menée comme au licol. Faux si elle n'est pas libre, ou si le
        // joueur mène déjà une bête.
        public bool Attraper(Mains mains, Lasso lasso)
        {
            if (Sauvage || !Libre || mains.BeteMenee) return false;
            Prendre(mains);
            return true;
        }

        public bool TenueAuLasso(Mains mains, Lasso lasso) => mains.BeteMenee == this;

        // Clic droit sur le lasso : dans un pâturage où elle peut vivre, elle y est lâchée ; ailleurs (dehors, ou un
        // pâturage plein), elle repart libre là où elle est (à reprendre au licol, au lasso ou avec le chien).
        public void EnleverLeLasso(Mains mains)
        {
            if (activite != Activite.Menee) return;
            if (PeutEtreLachee) Lacher();
            else LaisserIci();
        }

        void Prendre(Mains mains)
        {
            laissee = false;
            LibererPlaces();
            meneur = mains;
            mains.BeteMenee = this;
            activite = Activite.Menee;
        }

        public bool PeutEtreLachee => PasDeLacher() == null;

        // Pourquoi on ne peut pas la lâcher ici (null : on peut). Elle compte déjà pour son propre pâturage.
        public string PasDeLacher()
        {
            var ici = Paturage.Contenant(transform.position);
            if (ici && ici != paturage && ici.Plein) return $"Ce pâturage est plein ({ici.Occupants} / {ici.CapaciteBetes} bêtes)";
            return null;
        }

        // L'invite de [G] : dans un pâturage elle y vivra, dehors elle reste là.
        public string TexteLacher => Paturage.Contenant(transform.position)
            ? $"[{reglages.toucheLacherSeau}] Lâcher {Nom} ici"
            : $"[{reglages.toucheLacherSeau}] Laisser {Nom} ici";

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
            meneur.BeteMenee = null;
            meneur = null;
            if (ici != paturage) ChangerDePaturage(ici);
            CommencerErrance();
        }

        // Laissée hors d'un pâturage : elle flâne autour de cet endroit, sans boire ni manger, et ne rentre pas seule
        // (comme une bête échappée) ; on la reprend au licol, au lasso ou avec le chien. Elle compte toujours pour son
        // pâturage.
        void LaisserIci()
        {
            meneur.BeteMenee = null;
            meneur = null;
            laissee = true;
            activite = Activite.Echappee;
            centreEchappee = transform.position;
            destination = PointDehors();
            finPause = Time.time + 1f;
        }

        // Elle suit le joueur à quelques pas derrière lui. Distancée (le joueur court, ou la tire au lasso depuis son
        // cheval), elle se dépêche : plus elle est loin, plus elle va vite.
        void SuivreMeneur()
        {
            Vector3 joueur = meneur.Joueur.transform.position;
            Vector3 ecart = joueur - transform.position;
            ecart.y = 0f;
            float vitesse = Mathf.Clamp((ecart.magnitude - 2.5f) * 1.5f, reglages.vitesseBeteMenee, 10f);
            if (ecart.magnitude > 2.5f) Avancer(joueur, vitesse);
            else Regarder(joueur);
        }

        // Debout dans la benne : elle suit la camionnette sans que leurs corps se gênent.
        public void MonterDans(Remorque remorque, Transform place)
        {
            meneur.BeteMenee = null;
            meneur = null;
            vehicule = remorque;
            activite = Activite.Transportee;
            corps.enabled = false;
            transform.SetParent(place, false);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            corps.enabled = true;
            Physics.IgnoreCollision(corps, remorque.CorpsPickUp, true);
        }

        // Posée au sol derrière la camionnette, déjà au licol du joueur.
        public void DescendreA(Vector3 position, Mains mains)
        {
            Physics.IgnoreCollision(corps, vehicule.CorpsPickUp, false);
            vehicule = null;
            transform.SetParent(null);
            corps.enabled = false;
            transform.position = position;
            corps.enabled = true;
            Prendre(mains);
        }

        // La bête vit désormais ici : elle boit à ses abreuvoirs (le plus proche qui a de l'eau) et mange à ce râtelier.
        void ChangerDePaturage(Paturage nouveau)
        {
            QuitterPaturage();
            paturage = nouveau;
            abreuvoir = paturage.Abreuvoir;
            ratelier = paturage.Ratelier;
            paturage.Arrivee();
            paturage.EauVersee += AccourirBoire;
            paturage.FoinDepose += AccourirManger;
        }

        void QuitterPaturage()
        {
            if (!paturage) return;
            LibererPlaces();
            paturage.Depart();
            paturage.EauVersee -= AccourirBoire;
            paturage.FoinDepose -= AccourirManger;
        }

        // Règles « par minute », appliquées en continu à chaque frame
        // pour éviter des sauts brusques.
        void EvoluerAvecLeTemps(float minutes)
        {
            soif = Mathf.Max(0f, soif - BaisseSoifParMinute * minutes);
            faim = Mathf.Max(0f, faim - BaisseFaimParMinute * minutes);

            sante = Mathf.Clamp(sante + SanteGagnee(minutes, reglages.seuilBienNourri, reglages.gainSanteParMinute,
                reglages.perteSante, reglages.secondesPerteUneJaugeVide, reglages.secondesPerteDeuxJaugesVides), Immortelles ? 1f : 0f, 100f);

            ageMinutes += minutes;
            SuivreJauges(minutes);
        }

        bool BienNourrie => soif > reglages.seuilBienNourri && faim > reglages.seuilBienNourri;

        // Une vache adulte et bien nourrie, avec un taureau adulte et bien nourri dans le
        // même pâturage, devient pleine ; elle met bas au bout de la gestation, puis se repose.
        // Le soin décide donc des naissances.
        void Reproduire(float minutes)
        {
            // Avec le joueur (licol, camionnette), tout est en pause : pas de naissance dans la benne.
            if (sexe != Sexe.Vache || !EstAdulte || AvecLeJoueur || GestationEnPause) return;
            if (gestationRestante > 0f)
            {
                // Plafonné au réglage : si on raccourcit la gestation, une vache déjà pleine en profite tout de suite.
                gestationRestante = Mathf.Min(gestationRestante, MinutesGestation) - minutes;
                if (gestationRestante <= 0f) MettreBas();
                return;
            }
            if (reposRestant > 0f)
            {
                reposRestant = Mathf.Min(reposRestant, MinutesRepos) - minutes;
                return;
            }
            // Pas de nouvelle gestation pendant le tutoriel (celle de départ suffit), ni si le pâturage
            // n'a plus de place pour le veau (bêtes présentes + veaux à naître).
            if (!BienNourrie || EnConduite || !ReproductionNaturelle) return;
            int veauxANaitre = 0;
            foreach (var autre in toutes)
                if (autre.paturage == paturage && autre.gestationRestante > 0f) veauxANaitre++;
            if (paturage.Occupants + veauxANaitre >= paturage.CapaciteBetes) return;
            foreach (var autre in toutes)
                if (autre.sexe == Sexe.Taureau && autre.EstAdulte && autre.paturage == paturage && autre.BienNourrie && autre.Libre)
                {
                    gestationRestante = MinutesGestation;
                    return;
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

        Bovin MettreBas()
        {
            gestationRestante = 0f;
            reposRestant = MinutesRepos;
            // Le veau est du prefab de son sexe (avec ses propres réglages) ; sans prefab renseigné, une copie de la mère.
            var sexeDuVeau = Random.value < 0.5f ? Sexe.Vache : Sexe.Taureau;
            var modele = ModelePour(sexeDuVeau);
            var veau = modele ? Instantiate(modele, transform.position - transform.forward * 1.5f, transform.rotation)
                              : Instantiate(this, transform.position - transform.forward * 1.5f, transform.rotation);
            if (modele) veau.PreparerPaturage(paturage);
            veau.PreparerNaissance(sexeDuVeau);
            DernierVeau = veau;
            return veau;
        }

        bool EauDisponible => paturage.EauDisponible;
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
            switch (activite)
            {
                case Activite.VersAbreuvoir:
                    if (!DoitAllerBoire || !abreuvoir) CommencerErrance();
                    else if (Changer(paturage.AbreuvoirPour(transform.position), abreuvoir, abreuvoir.Eau > 0.5f)) AllerAbreuvoir();
                    // Sa place peut avancer quand une autre bête s'en va.
                    else destination = abreuvoir.PlacePour(this);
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
                    if (faim >= Rassasiee || paturage.Herbe <= 0f) CommencerErrance();
                    else if (soif < reglages.seuilSoif && EauDisponible) AllerAbreuvoir();
                    break;

                case Activite.VersRatelier:
                    if (!ratelier || !paturage.FoinDisponible) CommencerErrance();
                    else if (Changer(paturage.RatelierPour(transform.position), ratelier, ratelier.Contenu.quantite >= 1f)) AllerRatelier();
                    else destination = ratelier.PlacePour(this);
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
                    else if (soif < reglages.seuilSoif && EauDisponible) AllerAbreuvoir();
                    break;

                case Activite.Errance:
                    // La soif passe avant la faim, et la bête va au bac même vide pour l'attendre :
                    // ça montre au joueur qu'on compte sur lui (sauf si elle a faim et de quoi manger).
                    // Pour manger, l'herbe d'abord ; le foin du râtelier quand le pâturage est épuisé.
                    if (DoitAllerBoire) AllerAbreuvoir();
                    else if (faim < reglages.seuilFaim)
                    {
                        if (paturage.Herbe >= 1f) activite = Activite.Broute;
                        else if (paturage.FoinDisponible) AllerRatelier();
                    }
                    break;
            }
        }

        // Vaut-il mieux aller au point « meilleur » qu'à « actuel » ? Oui si l'actuel est vide, ou si le meilleur
        // est nettement plus près (une marge, pour ne pas hésiter sans fin entre deux points à même distance).
        bool Changer(Component meilleur, Component actuel, bool actuelRempli)
        {
            const float Marge = 1.5f;
            if (!meilleur || meilleur == actuel) return false;
            if (!actuelRempli) return true;
            float versActuel = Vector3.Distance(transform.position, actuel.transform.position);
            return Vector3.Distance(transform.position, meilleur.transform.position) < versActuel - Marge;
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
                    if (Time.time < finPause) break;
                    if (Avancer(destination, reglages.vitesseErrance) || Bloquee())
                    {
                        finPause = Time.time + Random.Range(reglages.pauseErrance.x, reglages.pauseErrance.y);
                        destination = PointDErrance();
                        TenterEvasion();
                    }
                    break;

                case Activite.VersLaBarriere:
                    // Refermée entre-temps : elle retourne flâner.
                    if (!barriereEvasion || !barriereEvasion.Ouverte) CommencerErrance();
                    else if (Avancer(destination, reglages.vitesseErrance) || ArriveeGenee())
                    {
                        destination = paturage.DerriereLaBarriere(barriereEvasion);
                        activite = Activite.Sort;
                    }
                    else if (Bloquee()) CommencerErrance();
                    break;

                case Activite.Sort:
                    if (Avancer(destination, reglages.vitesseErrance) || ArriveeGenee())
                    {
                        laissee = false;
                        activite = Activite.Echappee;
                        centreEchappee = transform.position;
                        destination = PointDehors();
                    }
                    else if (Bloquee()) CommencerErrance();
                    break;

                case Activite.Echappee:
                    // Elle erre dehors, sans boire ni manger, et ne rentre pas seule.
                    if (Time.time < finPause) break;
                    if (Avancer(destination, reglages.vitesseErrance) || Bloquee())
                    {
                        finPause = Time.time + Random.Range(reglages.pauseErrance.x, reglages.pauseErrance.y);
                        destination = PointDehors();
                    }
                    break;

                case Activite.VersAbreuvoir:
                    if (Avancer(destination, reglages.vitesseVersAbreuvoir) || ArriveeGenee())
                    {
                        Regarder(transform.position + abreuvoir.FacePour(this));
                        if (abreuvoir.Eau > 0.5f && abreuvoir.AuBord(this)) activite = Activite.Boit;
                    }
                    // Bloquée loin de sa place (clôture, autre bac…) : elle essaie l'autre côté du bac.
                    else if (Bloquee()) destination = abreuvoir.ChangerDeCote(this);
                    break;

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
                    if ((Avancer(destination, reglages.vitesseVersAbreuvoir) || ArriveeGenee()) && ratelier.AuBord(this))
                        activite = Activite.MangeFoin;
                    break;

                case Activite.MangeFoin:
                {
                    Regarder(transform.position - ratelier.transform.forward);
                    var nourriture = ratelier.Contenu.nourriture;
                    if (!nourriture) break;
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
            poids += PoidsPris(unites * nourriture.gainPoids * reglages.multiplicateurPrisePoids
                     * (EstAdulte ? 1f : reglages.multiplicateurCroissanceVeau), poids, Mathf.Max(1f, PoidsMax));
        }

        // Appelé pendant qu'on verse : la réponse immédiate du troupeau au geste du joueur.
        void AccourirBoire()
        {
            if ((activite == Activite.Errance || activite == Activite.Broute) && soif < reglages.seuilAppelEau)
                AllerAbreuvoir();
        }

        // Appelé quand on dépose du foin : comme pour l'eau, les bêtes un peu affamées accourent.
        void AccourirManger()
        {
            // Seulement si le pâturage est épuisé : sinon elles préfèrent l'herbe.
            if ((activite == Activite.Errance || activite == Activite.Broute) && paturage.Herbe < 1f
                && faim < reglages.seuilAppelNourriture && soif >= reglages.seuilSoif)
                AllerRatelier();
        }

        void AllerRatelier()
        {
            LibererPlaces();
            ratelier = paturage.RatelierPour(transform.position);
            // Pâturage sans râtelier : rien à manger là, elle continue de flâner.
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
            abreuvoir = paturage.AbreuvoirPour(transform.position);
            // Pâturage sans aucun abreuvoir : elle n'a nulle part où boire, elle continue de flâner.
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
            if (!EvasionsPossibles || Chien.AuTravail || Random.value >= reglages.chanceEvasion) return;
            var barriere = paturage.BarriereOuverte();
            if (!barriere) return;
            LibererPlaces();
            barriereEvasion = barriere;
            destination = paturage.DevantLaBarriere(barriere);
            activite = Activite.VersLaBarriere;
        }

        // Un point dehors, près de l'endroit où elle est sortie : jamais dans un pâturage (elle ne rentre pas seule).
        Vector3 PointDehors()
        {
            for (int essai = 0; essai < 8; essai++)
            {
                var cercle = Random.insideUnitCircle * reglages.rayonEchappee;
                Vector3 point = centreEchappee + new Vector3(cercle.x, 0f, cercle.y);
                if (!Paturage.Contenant(point)) return point;
            }
            return transform.position;
        }

        void CommencerErrance()
        {
            LibererPlaces();
            activite = Activite.Errance;
            destination = PointDErrance();
        }

        // Un point du pâturage où flâner, qu'elle peut rejoindre tout droit : rien de solide entre elle et lui
        // (clôture, bac, coffre…). Sans ça, un point derrière la clôture la ferait pousser contre elle et glisser
        // jusque dans un coin. Aucun point libre : elle reste où elle est (elle réessaiera après sa pause).
        Vector3 PointDErrance()
        {
            for (int essai = 0; essai < 12; essai++)
            {
                Vector3 point = paturage.PointAleatoire();
                if (PeutAllerToutDroit(point)) return point;
            }
            return transform.position;
        }

        bool PeutAllerToutDroit(Vector3 point)
        {
            Vector3 origine = transform.TransformPoint(corps.center);
            Vector3 ecart = point - transform.position;
            ecart.y = 0f;
            float distance = ecart.magnitude;
            if (distance < 0.1f) return true;
            float rayon = corps.radius * 0.9f;
            foreach (var impact in Physics.SphereCastAll(origine, rayon, ecart / distance, distance, ~0, QueryTriggerInteraction.Ignore))
            {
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
            float reference = Mathf.Max(1f, PoidsDepart);
            transform.localScale = Vector3.one * Mathf.Sqrt(Mathf.Max(poids, 1f) / reference);
        }
    }
}
