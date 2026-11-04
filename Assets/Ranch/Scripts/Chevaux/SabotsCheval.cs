using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Le bruit des sabots du cheval (modèle animé), selon le sol (SolSonore.Lire : herbe, cailloux, bois…) et l'allure que joue l'animation. Les sons
    // sont dans `sons` (SonsSabots) : des COUPS (un fichier court = un sabot, joué à chaque sabot qui se pose) ou des FOULÉES ENTIÈRES (un fichier
    // long, joué une fois par foulée, découpé sur les sabots).
    //  - Le contact de chaque sabot est lu sur son os, après l'animation : sa hauteur au-dessus du sol (un rayon vers le bas), comparée au point le plus
    //    bas de sa dernière FenetreBas. « Posé » sous `seuilPose` (ou `avanceSon` avant d'y arriver), « levé » au-dessus de `seuilLeve`.
    //  - Une source par sabot, dans le prefab (`sourcesSabots`, réglables : volume, Min / Max Distance) : elle joue les coups. Les morceaux de foulée
    //    passent par une COPIE de cette source, faite en jeu : un morceau programmé ne touche jamais aux coups (avant, les deux se coupaient et
    //    changeaient la hauteur l'un de l'autre).
    //  - Une foulée part quand le SABOT DE TÊTE se pose (celui qui suit le plus long silence de la foulée, appris en jouant), ou, si aucune ne joue, au
    //    premier appui. Ses coups (repérés dans le fichier) sont joués chacun depuis le sabot qui se pose à ce moment-là, dans l'ordre des pattes, à
    //    partir de celui qui l'a lancée. Ordre pas encore connu : la foulée entière part du sabot qui l'a lancée.
    //  - Changement d'allure, arrêt, chute, éloignement : la foulée en cours est coupée (avant, elle continuait par-dessus la nouvelle allure : doublon
    //    au passage galop -> pas, silence au passage trot -> canter).
    //  - Au-delà de la Max Distance des sources, rien n'est calculé.
    [RequireComponent(typeof(Cheval))]
    public class SabotsCheval : MonoBehaviour
    {
        [Tooltip("Les sons, par sol et par allure (Assets/Ranch/Sons/Cheval/SonsSabots).")]
        [SerializeField] SonsSabots sons;
        [Tooltip("Le sabot est posé quand il redescend à moins de cette hauteur (m) de son point le plus bas.")]
        [SerializeField, Min(0.005f)] float seuilPose = 0.04f;
        [Tooltip("Le sabot est levé quand il remonte au-dessus de cette hauteur (m) : un nouvel appui ne compte qu'après. Pas sous 0,11 : en fin d'appui, " +
                 "le sabot bascule sur la pince et son os remonte de 9 cm (il comptait deux fois au trot) ; pas au-dessus de 0,15 : au pas, il ne se " +
                 "lève que de 16 cm.")]
        [SerializeField, Min(0.01f)] float seuilLeve = 0.12f;
        [Tooltip("Le son part ce temps (s) AVANT que le sabot touche le sol : à monter si le son arrive après le pas, à baisser s'il arrive avant. " +
                 "Calculé avec la vitesse de descente du sabot : le même décalage au pas, au trot et au galop.")]
        [SerializeField, Range(0f, 0.2f)] float avanceSon = 0.05f;
        [Tooltip("Temps minimum (s) entre deux appuis du même sabot (au galop, un sabot revient toutes les 0,48 s ; dans le fondu galop -> pas, un " +
                 "sabot sonnait deux fois à 0,18 s).")]
        [SerializeField, Min(0f)] float intervalleMin = 0.2f;
        [Tooltip("Deux coups plus proches que ça (s) n'en font qu'un : au trot, les diagonales se posent à 0-17 ms d'écart ; au galop, les deux " +
                 "postérieurs à 67 ms et les deux antérieurs à 83 ms (une seule image d'écart : à 0,075 s, selon les images/s, une paire passait ou " +
                 "non et le son se doublait par moments) ; les deux paires sont à 150 ms l'une de l'autre ; pivot : 50 ms. 0,11 : chaque paire du " +
                 "galop fait un coup. Mesuré au banc (ChevalSabots, ChevalSabotsBalade, aussi à 30 images/s).")]
        [SerializeField, Min(0f)] float fusionCoups = 0.11f;
        [Header("Sources du son (dans le prefab : réglables ici)")]
        [Tooltip("Une Audio Source par sabot, posée sous son os : 0 avant gauche, 1 avant droit, 2 arrière gauche, 3 arrière droit. Leurs réglages " +
                 "(volume, Min / Max Distance, spatialisation) sont gardés ; en jeu, la courbe de distance est refaite d'après Min et Max (plein volume " +
                 "jusqu'à Min, baisse, silence à Max), et une copie est faite pour les morceaux de foulée. Vide : créée en jeu avec les distances de " +
                 "SonsSabots.")]
        [SerializeField] AudioSource[] sourcesSabots = new AudioSource[4];

        static readonly string[] NomsSabots = { "f_leg_5_L", "f_leg_5_R", "b_leg_5_L", "b_leg_5_R" };
        static readonly int EtatMarche = Animator.StringToHash("Marche");
        static readonly int EtatRecul = Animator.StringToHash("Recul");
        static readonly int EtatTourneGauche = Animator.StringToHash("TourneGauche");
        static readonly int EtatTourneDroite = Animator.StringToHash("TourneDroite");
        static readonly int EtatTrot = Animator.StringToHash("Trot");
        static readonly int EtatCanter = Animator.StringToHash("Canter");
        static readonly int EtatGalop = Animator.StringToHash("Galop");
        // Un autre sabot de tête n'est pris que si le silence avant lui est plus long d'au moins cette part de foulée.
        const float MargeTete = 0.05f;
        // Un sabot levé plus longtemps que ça (s) a un point le plus bas faux : il le réapprend.
        const float LeveMax = 1f;
        // Le point le plus bas d'un sabot : le plus bas de ses hauteurs des dernières FenetreBas secondes (plus long que la foulée la plus lente).
        // Avant, un minimum qui ne remontait que de 5 cm/s : quand l'allure change (à l'arrêt, l'os du sabot est plus bas qu'en marchant), il restait
        // trop bas et les appuis n'étaient plus vus pendant 1 à 2 s.
        const float FenetreBas = 1.5f;

        class Sabot
        {
            public Transform os;
            public AudioSource source;    // les coups (celle du prefab)
            public AudioSource morceau;   // les morceaux de foulée (sa copie, faite en jeu)
            public AudioSource poids;     // la couche de poids (faite en jeu, mêmes réglages que `source`)
            public AudioLowPassFilter filtre;   // la coupure des aigus de ses coups (faite en jeu)
            public float bas = float.NaN;
            public bool pose = true;
            public float dernierAppui = -10f;
            public float leve;                       // quand il s'est levé
            public float dessusAvant = float.NaN;    // sa hauteur au-dessus du point le plus bas à l'image d'avant
            public readonly Queue<(float t, float h)> recentes = new Queue<(float t, float h)>();   // ses hauteurs de la dernière FenetreBas
        }

        Cheval cheval;
        Animator animator;
        Sabot[] sabots = new Sabot[0];
        readonly HashSet<Collider> lesSiens = new HashSet<Collider>();
        readonly RaycastHit[] impacts = new RaycastHit[8];
        static AudioListener oreille;
        static float prochaineRechercheOreille;

        // La foulée de l'animation : l'état suivi, son temps normalisé, sa vitesse (foulées par seconde), la phase de chaque appui, le sabot de tête.
        int etatSuivi;
        float tempsAvant, foulesParSeconde;
        readonly float[] phases = { float.NaN, float.NaN, float.NaN, float.NaN };
        int tete = -1;
        readonly int[] ordre = new int[4];
        float dernierAppui = -10f, dernierCoup = -10f, debutFoulee = -10f, finFoulee = -10f;
        // Le fichier joué juste avant, par cheval (« dans l'ordre » : avant, il était dans SonsSabots, partagé par tous les chevaux).
        AudioClip dernierCoupJoue, derniereFouleeJouee, dernierImpactJoue;

        // Pour le banc d'essai : chaque appui (sabot 0 avant gauche, 1 avant droit, 2 arrière gauche, 3 arrière droit ; sol ; allure), qu'il sonne ou
        // non ; chaque foulée lancée (sol, allure, vitesse de lecture, sabot qui l'a lancée) ; chaque coup joué (sabot, fichier, hauteur).
        public event Action<int, TypeSol, AllureSabots> Appui;
        public event Action<TypeSol, AllureSabots, float, int> Foulee;
        public event Action<int, AudioClip, float> Coup;
        public int NombreAppuis { get; private set; }
        public int CoupsFusionnes { get; private set; }      // appuis sans son : trop près du coup d'un autre sabot (fusionCoups)
        public int FouleesEnMorceaux { get; private set; }   // foulées découpées sur les sabots
        public SonsSabots Sons { get => sons; set => sons = value; }
        public int Tete => tete;
        // La source qui joue les coups du sabot i, et celle qui joue ses morceaux de foulée.
        public AudioSource SourceSabot(int i) => i < sabots.Length ? sabots[i].source : null;
        public AudioSource SourceMorceau(int i) => i < sabots.Length ? sabots[i].morceau : null;
        // La durée (s) d'une foulée de l'animation en cours, NaN si elle ne joue pas.
        public float DureeFoulee => foulesParSeconde > 0.05f ? 1f / foulesParSeconde : float.NaN;
        bool FouleeEnCours => Time.time < finFoulee;
        // Pour le banc : l'état de la foulée, et celui d'un sabot (hauteur brute au-dessus du sol, point le plus bas retenu, posé).
        public string EtatFoulee => $"tête {tete}, foulée en cours {FouleeEnCours} (encore {finFoulee - Time.time:F2} s), foulée {DureeFoulee:F2} s, " +
                                    $"allure {AllureDeFoulee()?.ToString() ?? "aucune"}";
        public (float hauteur, float bas, bool pose) EtatSabot(int i) => (HauteurAuSol(sabots[i], out _, out _), sabots[i].bas, sabots[i].pose);
        public float HauteurSabot(int i) => i < sabots.Length && !float.IsNaN(sabots[i].bas) ? HauteurAuSol(sabots[i], out _, out _) - sabots[i].bas : float.NaN;

        void Awake()
        {
            cheval = GetComponent<Cheval>();
            animator = GetComponentInChildren<Animator>();
            foreach (var c in GetComponentsInChildren<Collider>(true)) lesSiens.Add(c);
            var liste = new List<Sabot>();
            var os = GetComponentsInChildren<Transform>(true);
            foreach (var nom in NomsSabots)
            {
                var t = Array.Find(os, x => x.name == nom);
                if (t) liste.Add(new Sabot { os = t });
            }
            sabots = liste.ToArray();
            for (int i = 0; i < sabots.Length; i++)
            {
                var s = sabots[i];
                s.source = i < sourcesSabots.Length && sourcesSabots[i] ? sourcesSabots[i] : NouvelleSource(s.os.gameObject);
                Attenuation(s.source);
                s.morceau = Copie(s.source);
            }
            // Les débuts des coups de chaque foulée, calculés maintenant (avant : au premier galop, un à-coup audible).
            if (sons) foreach (var clip in sons.Foulees()) DebutsDesCoups(clip);
            if (sabots.Length < 4) Debug.LogWarning($"SabotsCheval : {sabots.Length} sabots trouvés sur 4 sur {name} (os {string.Join(", ", NomsSabots)}).");
        }

        void LateUpdate()
        {
            if (sabots.Length < 4) return;
            // L'oreille qui écoute, cherchée au plus une fois par seconde quand on n'en a pas (toutes coupées : sinon une recherche par image).
            if ((!oreille || !oreille.isActiveAndEnabled) && Time.time >= prochaineRechercheOreille)
            {
                oreille = OreilleActive();
                prochaineRechercheOreille = Time.time + 1f;   // (temps de jeu : le banc le fait passer plus vite que le temps réel)
            }
            float distanceMax = 0f;
            foreach (var s in sabots) distanceMax = Mathf.Max(distanceMax, s.source.maxDistance);
            float dt = Time.deltaTime;
            // Trop loin pour être entendu, ou en train de tomber (pantin physique, puis relevage : l'animation est coupée, les os sont n'importe où) :
            // rien n'est calculé ; tout repart de zéro ensuite (point le plus bas de chaque sabot, foulée, vitesse de l'animation).
            bool loin = oreille && (oreille.transform.position - transform.position).sqrMagnitude > distanceMax * distanceMax;
            if (loin || cheval.EnChute || (animator && !animator.enabled))
            {
                foreach (var s in sabots) Reapprendre(s);
                RepartirDeZero();
                return;
            }
            SuivreLaFoulee(dt);

            for (int i = 0; i < sabots.Length; i++)
            {
                var s = sabots[i];
                float h = HauteurAuSol(s, out var sol, out var point);
                if (float.IsNaN(h)) continue;   // pas de sol dessous (au-dessus du vide, ou très haut en l'air)
                // Levé depuis trop longtemps (aucune allure ne garde un sabot en l'air plus d'une seconde) : son point le plus bas est faux.
                if (!s.pose && Time.time - s.leve > LeveMax) Reapprendre(s);
                s.bas = Bas(s, h, Time.time);
                float dessus = h - s.bas;
                // La vitesse de descente (m/s) : le temps qu'il lui reste avant de toucher, pour faire partir le son `avanceSon` plus tôt.
                float descente = float.IsNaN(s.dessusAvant) || dt <= 0f ? 0f : (s.dessusAvant - dessus) / dt;
                s.dessusAvant = dessus;
                bool bientot = descente > 0.1f && (dessus - seuilPose) / descente <= avanceSon;
                if (s.pose)
                {
                    if (dessus > seuilLeve) { s.pose = false; s.leve = Time.time; }
                }
                else if (dessus < seuilPose || bientot)
                {
                    s.pose = true;
                    // Un même sabot ne se repose pas avant une demi-foulée (au début du trot, l'un sonnait deux fois à 0,23 s pour une foulée de 0,6 s).
                    float minimum = float.IsNaN(DureeFoulee) ? intervalleMin : Mathf.Max(intervalleMin, 0.5f * DureeFoulee);
                    if (Time.time - s.dernierAppui >= minimum)
                    {
                        s.dernierAppui = Time.time;
                        Appuyer(i, s, SolSonore.Lire(sol, point));
                    }
                }
            }
            // Arrêté au milieu d'une foulée (plus aucun sabot ne se pose) : les morceaux encore prévus sont coupés.
            float duree = float.IsNaN(DureeFoulee) ? 1f : DureeFoulee;
            if (FouleeEnCours && Time.time - dernierAppui > 0.6f * duree + 0.1f) CouperFoulee();
        }

        // L'état de l'animation et sa vitesse en foulées par seconde (son temps normalisé avance de 1 par foulée). Un nouvel état (une autre allure) :
        // la foulée en cours est coupée et l'ordre des sabots réappris.
        void SuivreLaFoulee(float dt)
        {
            if (!animator || !animator.isActiveAndEnabled || dt <= 0f) { foulesParSeconde = 0f; return; }
            var etat = animator.GetCurrentAnimatorStateInfo(0);
            if (etat.shortNameHash != etatSuivi)
            {
                etatSuivi = etat.shortNameHash;
                for (int i = 0; i < 4; i++) phases[i] = float.NaN;
                tete = -1;
                foulesParSeconde = 0f;
                CouperFoulee();
            }
            else
            {
                float vitesse = (etat.normalizedTime - tempsAvant) / dt;
                if (vitesse > 0f) foulesParSeconde = foulesParSeconde <= 0f ? vitesse : Mathf.Lerp(foulesParSeconde, vitesse, 1f - Mathf.Exp(-6f * dt));
            }
            tempsAvant = etat.normalizedTime;
        }

        // Après une pause (loin, chute, animation coupée) : la foulée, l'état suivi et sa vitesse repartent de zéro (sinon la vitesse de l'animation
        // était calculée contre un temps d'avant la pause).
        void RepartirDeZero()
        {
            CouperFoulee();
            etatSuivi = 0;
            foulesParSeconde = 0f;
            tete = -1;
            for (int i = 0; i < 4; i++) phases[i] = float.NaN;
        }

        void Appuyer(int i, Sabot s, TypeSol sol)
        {
            var allure = AllureDeFoulee();
            NombreAppuis++;
            dernierAppui = Time.time;
            Appui?.Invoke(i, sol, allure ?? AllureSelonVitesse());
            if (!sons) return;
            if (allure == null)
            {
                if (!Fusionne()) JouerCoup(i, s, sons.ChoisirImpact(sol, ref dernierImpactJoue, out float v), v, sons.Bruts(sol, null));
                return;
            }
            if (sons.CoupsPour(sol, allure.Value))
            {
                // Des coups : un à chaque sabot qui se pose. Le son est choisi après la fusion : un coup fusionné ne fait pas avancer la liste.
                if (!Fusionne()) JouerCoup(i, s, sons.Choisir(sol, allure.Value, ref dernierCoupJoue, out float volume), volume, sons.Bruts(sol, allure.Value));
                return;
            }

            phases[i] = Mathf.Repeat(tempsAvant, 1f);
            ChoisirTete();
            // Au sabot de tête (pas moins de 0,6 foulée après la précédente), ou à n'importe quel appui si aucune foulée ne joue.
            float duree = float.IsNaN(DureeFoulee) ? 0.5f : DureeFoulee;
            bool teteLance = i == tete && Time.time - debutFoulee > 0.6f * duree;
            if (teteLance || !FouleeEnCours) LancerFoulee(i, sol, allure.Value);
        }

        // Le sabot qui suit le plus long silence de la foulée (connu quand les 4 ont une phase).
        void ChoisirTete()
        {
            for (int i = 0; i < 4; i++) if (float.IsNaN(phases[i])) return;
            int candidat = -1;
            float meilleur = -1f;
            for (int i = 0; i < 4; i++)
            {
                float avant = SilenceAvant(i);
                if (avant > meilleur) { meilleur = avant; candidat = i; }
            }
            if (tete < 0 || meilleur > SilenceAvant(tete) + MargeTete) tete = candidat;
        }

        // La part de foulée entre l'appui du sabot i et l'appui précédent (d'un autre sabot).
        float SilenceAvant(int i)
        {
            float plusCourt = 1f;
            for (int j = 0; j < 4; j++)
                if (j != i) plusCourt = Mathf.Min(plusCourt, Mathf.Repeat(phases[i] - phases[j], 1f));
            return plusCourt;
        }

        // Une foulée entière : ses coups, chacun depuis le sabot qui se pose à ce moment-là (dans l'ordre des pattes à partir de celui qui l'a lancée),
        // au rythme de l'enregistrement, accéléré ou ralenti pour durer une foulée de l'animation.
        void LancerFoulee(int i, TypeSol sol, AllureSabots allure)
        {
            var clip = sons.Choisir(sol, allure, ref derniereFouleeJouee, out float volume);
            if (!clip) return;
            CouperFoulee();   // la précédente ne joue pas par-dessus
            float duree = float.IsNaN(DureeFoulee) ? clip.length : DureeFoulee;
            float ecart = sons.EcartVitesseMax;
            float vitesse = Mathf.Clamp(clip.length / duree, 1f - ecart, 1f + ecart);
            var debuts = DebutsDesCoups(clip);
            int morceaux = debuts.Length >= 2 && OrdreDepuis(i) ? Mathf.Min(debuts.Length, 4) : 1;
            if (morceaux == 1) { ordre[0] = i; debuts = new[] { 0f }; }
            double depart = AudioSettings.dspTime + 0.01;
            // Les morceaux jouent depuis le même objet que les coups : le filtre des aigus s'y applique aussi (coupé pour un sol « sons bruts »).
            bool brut = sons.Bruts(sol, allure);
            for (int k = 0; k < morceaux; k++)
            {
                int n = ordre[k];
                var source = sabots[n].morceau;
                bool anterieur = n < 2;
                Filtrer(sabots[n], brut);
                source.Stop();
                source.clip = clip;
                source.pitch = vitesse * sons.Hauteur(anterieur);
                source.volume = volume * sabots[n].source.volume * sons.Volume(anterieur);
                source.time = debuts[k];
                source.PlayScheduled(depart + (debuts[k] - debuts[0]) / vitesse);
                if (k + 1 < morceaux) source.SetScheduledEndTime(depart + (debuts[k + 1] - debuts[0]) / vitesse);
            }
            if (morceaux > 1) FouleesEnMorceaux++;
            debutFoulee = Time.time;
            finFoulee = Time.time + (clip.length - debuts[0]) / vitesse;
            Foulee?.Invoke(sol, allure, vitesse, i);
        }

        // Les sabots dans l'ordre de leurs appuis, en partant du sabot `premier` ; false si les phases des 4 ne sont pas encore connues.
        bool OrdreDepuis(int premier)
        {
            for (int k = 0; k < 4; k++) if (float.IsNaN(phases[k])) return false;
            for (int k = 0; k < 4; k++) ordre[k] = k;
            // Tri par insertion (4 éléments, sans allocation) sur la phase relative au premier.
            for (int a = 1; a < 4; a++)
            {
                int v = ordre[a];
                float cle = Mathf.Repeat(phases[v] - phases[premier], 1f);
                int b = a - 1;
                while (b >= 0 && Mathf.Repeat(phases[ordre[b]] - phases[premier], 1f) > cle) { ordre[b + 1] = ordre[b]; b--; }
                ordre[b + 1] = v;
            }
            return true;
        }

        void CouperFoulee()
        {
            foreach (var s in sabots) if (s.morceau) s.morceau.Stop();
            finFoulee = -10f;
        }

        // Un autre sabot vient de sonner à l'instant : c'est le même temps (diagonales du trot, postérieurs du galop), un seul son.
        bool Fusionne()
        {
            if (Time.time - dernierCoup >= fusionCoups) return false;
            CoupsFusionnes++;
            return true;
        }

        // Un coup depuis la source du sabot (celle du prefab, qui ne joue que des coups) : hauteur et volume des pattes avant ou arrière, un peu de hasard.
        // `brut` : un sol « sons bruts » (SonsSabots) : ni filtre, ni hauteur générale, ni couche de poids, variante d'origine.
        void JouerCoup(int i, Sabot s, AudioClip clip, float volume, bool brut)
        {
            if (!clip) return;
            dernierCoup = Time.time;
            bool anterieur = i < 2;
            float v = brut ? SonsSabots.VariationHauteurBrute : sons.VariationHauteurImpacts;
            Filtrer(s, brut);
            s.source.pitch = sons.Hauteur(anterieur) * (brut ? 1f : sons.HauteurGenerale) * (1f + UnityEngine.Random.Range(-v, v));
            s.source.PlayOneShot(clip, volume * sons.Volume(anterieur));
            // La couche de poids, en même temps (« trop léger quand il court »).
            var poids = !brut && sons.VolumePoids > 0f ? sons.ChoisirPoids(ref dernierPoidsJoue) : null;
            if (poids)
            {
                var p = SourcePoids(s);
                p.pitch = sons.HauteurPoids * (1f + UnityEngine.Random.Range(-v, v));
                p.PlayOneShot(poids, volume * sons.VolumePoids * sons.Volume(anterieur));
                CouchesPoids++;
            }
            Coup?.Invoke(i, clip, s.source.pitch);
        }

        AudioClip dernierPoidsJoue;
        // Le banc : les couches de poids jouées.
        public int CouchesPoids { get; private set; }

        // La coupure des aigus sur la source des coups du sabot (`SonsSabots.coupureAigus` ; 0 : filtre éteint).
        void Filtrer(Sabot s, bool brut)
        {
            float coupure = brut ? 0f : sons.CoupureAigus;
            if (!s.filtre)
            {
                if (coupure <= 0f) return;
                s.filtre = s.source.GetComponent<AudioLowPassFilter>();
                if (!s.filtre) s.filtre = s.source.gameObject.AddComponent<AudioLowPassFilter>();
            }
            s.filtre.enabled = coupure > 0f;
            if (coupure > 0f) s.filtre.cutoffFrequency = coupure;
        }

        // La source de la couche de poids : un enfant de la source du sabot, mêmes réglages (spatialisation, distances, courbe).
        AudioSource SourcePoids(Sabot s)
        {
            if (s.poids) return s.poids;
            var objet = new GameObject("Poids");
            objet.transform.SetParent(s.source.transform, false);
            var p = objet.AddComponent<AudioSource>();
            var m = s.source;
            p.playOnAwake = false;
            p.outputAudioMixerGroup = m.outputAudioMixerGroup;
            p.spatialBlend = m.spatialBlend;
            p.minDistance = m.minDistance;
            p.maxDistance = m.maxDistance;
            p.rolloffMode = m.rolloffMode;
            if (m.rolloffMode == AudioRolloffMode.Custom) p.SetCustomCurve(AudioSourceCurveType.CustomRolloff, m.GetCustomCurve(AudioSourceCurveType.CustomRolloff));
            p.dopplerLevel = m.dopplerLevel;
            p.spread = m.spread;
            p.priority = m.priority;
            p.volume = m.volume;
            return s.poids = p;
        }

        // Le début (s) de chaque coup dans un fichier : là où le son remonte au-dessus de 30 % de son maximum (enveloppe par 5 ms), en reculant
        // jusqu'au pied de la montée. Calculé une fois par fichier (à l'Awake), seulement s'il est chargé ; oublié à chaque nouvelle partie.
        static readonly Dictionary<AudioClip, float[]> debutsParClip = new Dictionary<AudioClip, float[]>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier()
        {
            debutsParClip.Clear();
            oreille = null;
            prochaineRechercheOreille = 0f;
        }

        static float[] DebutsDesCoups(AudioClip clip)
        {
            if (debutsParClip.TryGetValue(clip, out var connus)) return connus;
            if (clip.loadState != AudioDataLoadState.Loaded) return new float[0];   // pas gardé : recalculé quand il sera chargé
            var debuts = new List<float>();
            var donnees = new float[clip.samples * clip.channels];
            if (clip.GetData(donnees, 0))
            {
                int pas = Mathf.Max(1, clip.frequency / 200) * clip.channels;
                var env = new List<float>();
                float max = 0f;
                for (int i = 0; i < donnees.Length; i += pas)
                {
                    float m = 0f;
                    for (int k = i; k < i + pas && k < donnees.Length; k++) m = Mathf.Max(m, Mathf.Abs(donnees[k]));
                    env.Add(m);
                    max = Mathf.Max(max, m);
                }
                bool enHaut = false;
                for (int i = 0; i < env.Count && max > 0f; i++)
                {
                    if (!enHaut && env[i] > 0.3f * max)
                    {
                        int j = i;
                        while (j > 0 && env[j - 1] < env[j] && env[j - 1] > 0.05f * max) j--;
                        debuts.Add(j * pas / (float)(clip.frequency * clip.channels));
                        enHaut = true;
                    }
                    else if (enHaut && env[i] < 0.15f * max) enHaut = false;
                }
            }
            var resultat = debuts.ToArray();
            debutsParClip[clip] = resultat;
            return resultat;
        }

        static void Reapprendre(Sabot s)
        {
            s.bas = float.NaN;
            s.pose = true;
            s.dessusAvant = float.NaN;
            s.recentes.Clear();
        }

        static float Bas(Sabot s, float h, float maintenant)
        {
            s.recentes.Enqueue((maintenant, h));
            while (s.recentes.Count > 0 && maintenant - s.recentes.Peek().t > FenetreBas) s.recentes.Dequeue();
            float bas = h;
            foreach (var r in s.recentes) bas = Mathf.Min(bas, r.h);
            return bas;
        }

        // La courbe de distance de la source, d'après SES Min et Max Distance (réglées dans l'inspecteur) : plein volume jusqu'à Min, puis baisse
        // en Min / distance (comme « Logarithmic »), et extinction douce jusqu'à 0 exactement à Max. Avec « Logarithmic » seule, Unity n'éteint jamais le
        // son (il cesse de baisser à Max) et le cheval, plus calculé au-delà de Max, se taisait d'un coup (mesuré : -29 dB à 10 m, rien à 15 m).
        static void Attenuation(AudioSource source)
        {
            float min = Mathf.Max(0.01f, source.minDistance), max = Mathf.Max(min * 1.01f, source.maxDistance);
            const int Points = 24;
            var cles = new Keyframe[Points + 1];
            for (int k = 0; k <= Points; k++)
            {
                float x = k / (float)Points;                       // la distance, en part de Max (ce qu'attend la courbe d'Unity)
                float d = x * max;
                float v = d <= min ? 1f : min / d;
                v *= 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.6f, 1f, x));   // les derniers 40 % : jusqu'à 0
                cles[k] = new Keyframe(x, v);
            }
            var courbe = new AnimationCurve(cles);
            for (int k = 0; k < courbe.length; k++) courbe.SmoothTangents(k, 0f);
            source.rolloffMode = AudioRolloffMode.Custom;
            source.SetCustomCurve(AudioSourceCurveType.CustomRolloff, courbe);
        }

        // La source des morceaux de foulée d'un sabot : une copie de sa source (mêmes réglages et même courbe), sur le même objet.
        static AudioSource Copie(AudioSource modele)
        {
            var copie = modele.gameObject.AddComponent<AudioSource>();
            copie.playOnAwake = false;
            copie.outputAudioMixerGroup = modele.outputAudioMixerGroup;
            copie.spatialBlend = modele.spatialBlend;
            copie.spread = modele.spread;
            copie.dopplerLevel = modele.dopplerLevel;
            copie.priority = modele.priority;
            copie.reverbZoneMix = modele.reverbZoneMix;
            copie.minDistance = modele.minDistance;
            copie.maxDistance = modele.maxDistance;
            copie.rolloffMode = AudioRolloffMode.Custom;
            copie.SetCustomCurve(AudioSourceCurveType.CustomRolloff, modele.GetCustomCurve(AudioSourceCurveType.CustomRolloff));
            copie.mute = modele.mute;
            return copie;
        }

        AudioSource NouvelleSource(GameObject objet)
        {
            var source = objet.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.dopplerLevel = 0f;
            source.minDistance = sons ? sons.DistanceMin : 2f;
            source.maxDistance = sons ? sons.DistanceMax : 40f;
            return source;
        }

        // L'allure de l'état en cours, s'il a des foulées (marche, recul et virage sur place sonnent comme le pas ; le canter comme le galop) ; null sinon.
        AllureSabots? AllureDeFoulee()
        {
            int e = etatSuivi;
            if (e == EtatMarche || e == EtatRecul || e == EtatTourneGauche || e == EtatTourneDroite) return AllureSabots.Pas;
            if (e == EtatTrot) return AllureSabots.Trot;
            if (e == EtatCanter || e == EtatGalop) return AllureSabots.Galop;
            return null;
        }

        AllureSabots AllureSelonVitesse()
        {
            float v = Mathf.Abs(cheval.Vitesse);
            return v < 3f ? AllureSabots.Pas : v < 6f ? AllureSabots.Trot : AllureSabots.Galop;
        }

        // L'AudioListener qui écoute (un désactivé, comme celui du joueur quand une autre caméra a la main, ne compte pas).
        static AudioListener OreilleActive()
        {
            foreach (var l in FindObjectsByType<AudioListener>(FindObjectsSortMode.None)) if (l.isActiveAndEnabled) return l;
            return null;
        }

        // La hauteur de l'os au-dessus du sol (le premier collider sous lui qui n'est pas le cheval), NaN sans sol à moins de 2 m.
        float HauteurAuSol(Sabot s, out Collider sol, out Vector3 point)
        {
            sol = null;
            point = s.os.position;
            int n = Physics.RaycastNonAlloc(s.os.position + Vector3.up * 0.5f, Vector3.down, impacts, 2.5f, ~0, QueryTriggerInteraction.Ignore);
            float meilleur = float.MaxValue;
            for (int k = 0; k < n; k++)
            {
                var c = impacts[k].collider;
                if (lesSiens.Contains(c) || c is CharacterController || impacts[k].distance >= meilleur) continue;
                meilleur = impacts[k].distance;
                sol = c;
                point = impacts[k].point;
            }
            return sol ? s.os.position.y - point.y : float.NaN;
        }
    }
}
