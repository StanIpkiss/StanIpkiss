using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Une bête : des besoins qui baissent avec le temps, une santé et un poids
    // qui en découlent, et un comportement autonome (boire, brouter, flâner).
    // Côté eau, tout est pensé pour que le geste du joueur ait une réponse :
    // une bête assoiffée attend devant le bac vide, les bêtes accourent quand
    // on verse, et elles remuent la queue en buvant.
    public class Boeuf : MonoBehaviour, IInteractif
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

        // Toutes les bêtes du ranch : sert à trouver un taureau dans le même pâturage.
        static readonly List<Boeuf> toutes = new List<Boeuf>();

        static readonly Color[] Robes =
        {
            new Color(0.45f, 0.28f, 0.16f), // brun
            new Color(0.13f, 0.12f, 0.11f), // noir
            new Color(0.92f, 0.87f, 0.74f), // crème
            new Color(0.72f, 0.36f, 0.15f), // roux
            new Color(0.55f, 0.52f, 0.48f), // gris
        };

        // Rassasiée un peu avant 100 : sinon la baisse continue des besoins
        // l'empêcherait de jamais finir de boire.
        const float Rassasiee = 98f;
        const float AngleTeteBaissee = 60f;
        const float DureeContentement = 3f;
        // Au-delà, une bête qui n'avance plus (coincée contre une clôture ou une autre bête) change de but.
        const float DureeBlocageMax = 1.5f;

        enum Activite { Errance, VersAbreuvoir, Boit, Broute, VersRatelier, MangeFoin, Conduite, Menee, Transportee }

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

        // Ce qui distingue une vache d'un taureau (le prefab sert aux deux sexes).
        [System.Serializable]
        public class StatsSexe
        {
            [Tooltip("Poids que la bête approche sans le dépasser : la prise de poids ralentit à mesure qu'elle s'en rapproche.")]
            public float poidsMax;
            [Tooltip("Multiplie la baisse de la faim (1,2 = mange 20 % de plus, et grossit d'autant).")]
            public float multiplicateurFaim = 1f;

            public StatsSexe(float poidsMax, float multiplicateurFaim)
            {
                this.poidsMax = poidsMax;
                this.multiplicateurFaim = multiplicateurFaim;
            }
        }

        [SerializeField] StatsSexe statsVache = new StatsSexe(600f, 1f);
        [SerializeField] StatsSexe statsTaureau = new StatsSexe(750f, 1.2f);
        StatsSexe Stats => sexe == Sexe.Taureau ? statsTaureau : statsVache;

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
        CharacterController corps;
        Mains meneur;
        Remorque vehicule;
        // Effet sur la santé : ce que la bête mange, et depuis combien de minutes elle ne mange que ça.
        Nourriture dernierRepas;
        float minutesMemeNourriture;
        [Tooltip("Coché : la bête commence veau (poids de naissance, âge 0).")]
        [SerializeField] bool estNe;
        float tempsBloque;
        float finPause;
        float finContentement;

        public string Nom { get; private set; }
        public float Soif => soif;
        public float Faim => faim;
        public float Sante => sante;
        public float Poids => poids;
        public Sexe SexeBete => sexe;

        // Qualité de l'élevage (0-100) : moitié la moyenne des jauges (soif, faim, santé) sur toute
        // la vie de la bête, moitié la note moyenne de ce qu'elle a mangé.
        // Les bêtes de départ ont l'âge adulte mais n'ont pas d'historique : la moyenne part de leur arrivée.
        // Non sérialisés : un veau (copie de sa mère) repart de zéro.
        float cumulJauges, minutesSuivies, cumulNoteNourriture, unitesMangees;
        float JaugesActuelles => (soif + faim + sante) / 3f;
        public float Qualite
        {
            get
            {
                float jauges = minutesSuivies > 0f ? cumulJauges / minutesSuivies : JaugesActuelles;
                return unitesMangees > 0f ? (jauges + cumulNoteNourriture / unitesMangees) / 2f : jauges;
            }
        }
        public bool EstAdulte => ageMinutes >= reglages.minutesCroissance;
        public float AgeMois => ageMinutes * 60f / reglages.secondesParMois;
        // Minutes avant la naissance du veau (0 = pas pleine).
        public float MinutesAvantNaissance => gestationRestante;

        // Ce que montre la fiche : sexe, veau, ou vache pleine avec le temps avant la naissance.
        public string Description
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
            position = AvecLeJoueur || EnConduite ? paturage.PointAleatoire() : transform.position,
            rotationY = transform.eulerAngles.y,
            soif = soif, faim = faim, sante = sante, poids = poids, ageMinutes = ageMinutes,
            gestationRestante = gestationRestante, reposRestant = reposRestant,
            cumulJauges = cumulJauges, minutesSuivies = minutesSuivies,
            cumulNoteNourriture = cumulNoteNourriture, unitesMangees = unitesMangees,
        };

        void Awake()
        {
            corps = GetComponent<CharacterController>();
        }

        void Start()
        {
            // Permet de glisser le prefab à la main dans la scène pour tester.
            if (!paturage) paturage = FindAnyObjectByType<Paturage>();
            var depart = paturage;
            paturage = null;
            ChangerDePaturage(depart);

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
                poids = estNe ? reglages.poidsNaissance : reglages.poidsDepart;
                ageMinutes = estNe ? 0f : reglages.minutesCroissance;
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
                if (rendu) rendu.material.color = robe;

            if (meneurAuDepart) Prendre(meneurAuDepart);
            else CommencerErrance();
            finPause = Time.time + Random.Range(0f, reglages.pauseErrance.y);
            AjusterTaille();
        }

        void OnDestroy()
        {
            QuitterPaturage();
            // Vendue pendant qu'on la menait : le licol est libéré.
            if (meneur) meneur.BeteMenee = null;
        }

        void Update()
        {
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
        public void Conduire(Paturage cible)
        {
            if (cible == paturage || AvecLeJoueur) return;
            LibererPlaces();
            chemin = paturage.CheminVers(cible);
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
            if (activite == Activite.Menee) return PeutEtreLachee ? $"[{reglages.toucheLacherSeau}] Lâcher {Nom} ici" : PasDeLacher();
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

        void Prendre(Mains mains)
        {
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
            if (!ici) return "Lâche-la dans un pâturage";
            if (ici != paturage && ici.Plein) return $"Ce pâturage est plein ({ici.Occupants} / {ici.CapaciteBetes} bêtes)";
            return null;
        }

        // Lâchée dans un pâturage, elle y vit désormais.
        public void Lacher()
        {
            var ici = Paturage.Contenant(transform.position);
            if (!ici || !PeutEtreLachee) return;
            meneur.BeteMenee = null;
            meneur = null;
            if (ici != paturage) ChangerDePaturage(ici);
            CommencerErrance();
        }

        // Elle suit le joueur à quelques pas derrière lui.
        void SuivreMeneur()
        {
            Vector3 joueur = meneur.Joueur.transform.position;
            Vector3 ecart = joueur - transform.position;
            ecart.y = 0f;
            if (ecart.magnitude > 2.5f) Avancer(joueur, reglages.vitesseBeteMenee);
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
            soif = Mathf.Max(0f, soif - reglages.BaisseSoifParMinute * minutes);
            faim = Mathf.Max(0f, faim - reglages.BaisseFaimParMinute * Stats.multiplicateurFaim * minutes);

            bool enManque = soif <= 0f || faim <= 0f;
            bool bienNourrie = soif > reglages.seuilBienNourri && faim > reglages.seuilBienNourri;

            // Effet de la nourriture sur la santé : positif tant qu'elle en mange, négatif si
            // c'est sa seule nourriture depuis trop longtemps.
            if (dernierRepas)
            {
                minutesMemeNourriture += minutes;
                if (dernierRepas.effetSante == EffetSante.Positif) sante += dernierRepas.santeParMinute * minutes;
                else if (dernierRepas.effetSante == EffetSante.NegatifALaLongue && minutesMemeNourriture > dernierRepas.minutesAvantEffetNegatif)
                    sante -= dernierRepas.santeParMinute * minutes;
            }

            if (enManque) sante -= reglages.perteSanteParMinute * minutes;
            else if (bienNourrie) sante += reglages.gainSanteParMinute * minutes;
            sante = Mathf.Clamp(sante, Immortelles ? 1f : 0f, 100f);

            ageMinutes += minutes;
            cumulJauges += JaugesActuelles * minutes;
            minutesSuivies += minutes;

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
                gestationRestante = Mathf.Min(gestationRestante, reglages.minutesGestation) - minutes;
                if (gestationRestante <= 0f) MettreBas();
                return;
            }
            if (reposRestant > 0f)
            {
                reposRestant = Mathf.Min(reposRestant, reglages.minutesReposApresNaissance) - minutes;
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
                    gestationRestante = reglages.minutesGestation;
                    return;
                }
        }

        // ───── Pour le tutoriel ─────

        public void RendrePleine(float minutes) => gestationRestante = minutes;

        // La naissance tout de suite (mini-jeu de vêlage réussi) ; retourne le veau.
        public Boeuf MettreBasMaintenant() => MettreBas();

        // Le dernier veau de cette vache (null si elle n'a pas encore mis bas).
        public Boeuf DernierVeau { get; private set; }

        // Appelé juste après Instantiate (avant Start) : le pâturage où elle vivra.
        public void PreparerPaturage(Paturage paturageDeDepart) => paturage = paturageDeDepart;

        Boeuf MettreBas()
        {
            gestationRestante = 0f;
            reposRestant = reglages.minutesReposApresNaissance;
            var veau = Instantiate(this, transform.position - transform.forward * 1.5f, transform.rotation);
            veau.PreparerNaissance(Random.value < 0.5f ? Sexe.Vache : Sexe.Taureau);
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
                        destination = paturage.PointAleatoire();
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
                    // Le râtelier se vide selon la durée réglée (minutesRatelierPourUneBete),
                    // sans changer ce que la nourriture apporte à la bête.
                    float parPoint = reglages.FoinRatelierParPointDeFaim(ratelier.ContenancePetit);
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
            if (nourriture != dernierRepas) minutesMemeNourriture = 0f;
            dernierRepas = nourriture;
            faim += unites * nourriture.valeurNutritive;
            cumulNoteNourriture += reglages.NoteNourriture(nourriture) * unites;
            unitesMangees += unites;
            float rapport = poids / Mathf.Max(1f, Stats.poidsMax);
            float ralenti = Mathf.Max(0f, 1f - rapport * rapport);
            poids += unites * nourriture.gainPoids * reglages.multiplicateurPrisePoids
                     * (EstAdulte ? 1f : reglages.multiplicateurCroissanceVeau) * ralenti;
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

        void CommencerErrance()
        {
            LibererPlaces();
            activite = Activite.Errance;
            destination = paturage.PointAleatoire();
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

        // Déplacement vers la cible avec un vrai corps (CharacterController) : la bête
        // glisse le long des clôtures et des autres bêtes au lieu de les traverser.
        // Retourne vrai une fois arrivée.
        bool Avancer(Vector3 cible, float vitesse)
        {
            Vector3 versCible = cible - transform.position;
            versCible.y = 0f;
            float distance = versCible.magnitude;
            if (distance < 0.15f)
            {
                tempsBloque = 0f;
                return true;
            }

            Vector3 direction = versCible / distance;
            Regarder(cible);
            // Ralentit tant qu'elle n'est pas tournée vers sa cible : évite de « glisser » de côté.
            float alignement = Mathf.Max(0.2f, Vector3.Dot(transform.forward, direction));
            float voulu = Mathf.Min(vitesse * alignement * Time.deltaTime, distance);
            Vector3 avant = transform.position;
            corps.Move(direction * voulu + Vector3.down * 5f * Time.deltaTime);
            Vector3 fait = transform.position - avant;
            fait.y = 0f;
            tempsBloque = fait.magnitude < voulu * 0.3f ? tempsBloque + Time.deltaTime : 0f;
            return false;
        }

        bool Bloquee()
        {
            if (tempsBloque < DureeBlocageMax) return false;
            tempsBloque = 0f;
            return true;
        }

        // Coincée tout près de sa place (une autre bête la gêne) : elle s'arrête là.
        bool ArriveeGenee()
        {
            Vector3 ecart = destination - transform.position;
            ecart.y = 0f;
            return tempsBloque > 0.5f && ecart.magnitude < 1.5f;
        }

        void Regarder(Vector3 point)
        {
            Vector3 direction = point - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f) return;
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation, Quaternion.LookRotation(direction), 120f * Time.deltaTime);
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
            float reference = Mathf.Max(1f, reglages.poidsDepart);
            transform.localScale = Vector3.one * Mathf.Sqrt(Mathf.Max(poids, 1f) / reference);
        }
    }
}
