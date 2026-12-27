using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Ranch
{
    // L'ARME DE POING (2026-11-30, Benjamin : « ranger, positionner l'arme dans la main, tirer, mettre des dégâts ; pour le prototype,
    // seulement l'arme de poing » ; Docs/Armes.md). Le modèle est le M1911 du pack « Low Poly Weapons VOL.1 » (un prototype, remplacé plus
    // tard). Décisions de Benjamin :
    //  - une CASE D'INVENTAIRE : sa touche (1 à 6) le sort dans la main, la même le range (comme tout objet) ;
    //  - CLIC DROIT tenu = viser (l'arme vient au centre, à deux mains, la vue se resserre, le tir est précis) ; CLIC GAUCHE = tirer (sans
    //    viser aussi, moins précis) ;
    //  - un CHARGEUR (`chargeur`, 7) et [R] pour recharger (`dureeRecharge`) ; réserve ILLIMITÉE pour le prototype ;
    //  - ÇA TUE : une balle enlève `degatsCorps`, `degatsTete` à la tête ; à 0 le PNJ meurt (Vie.Mort : il reste au sol ; CombattantPnj).
    // Chaque tir : un BRUIT déclaré (`bruitTir` : les bêtes ont peur, Bruits.Emettre) ; touché, un PNJ est AGRESSÉ (un délit que les témoins
    // voient), tué, c'est un MEURTRE (CombattantPnj). Le coup part du centre de l'écran (le viseur), avec une dispersion.
    // Tenu comme tout objet : sa place devant la caméra est réglée ICI (jamais déduite du prefab), la main du corps vient sur sa crosse
    // (PriseEnMain, réglée par ce script : une main à la hanche, deux en visant).
    // (avant Interaction : quand l'arme tient la colonne des options, Interaction la laisse tranquille cette image-là)
    [DefaultExecutionOrder(-20)]
    public class Pistolet : ObjetTenu
    {
        [Header("Modèle (posé par « Créer le prefab du pistolet »)")]
        [Tooltip("Le bout du canon : d'où part l'éclair ; son avant = l'axe du canon.")]
        [SerializeField] Transform bouche;
        [Tooltip("Hauteur (m) du dessus de la culasse (les organes de visée) au-dessus de l'origine (la crosse).")]
        [SerializeField] float hauteurMire = 0.035f;

        [Header("Tenue (par rapport à la caméra)")]
        [Tooltip("Rotation à la hanche (degrés).")]
        [SerializeField] Vector3 rotationEnMain = new Vector3(-3f, -4f, 0f);
        [Tooltip("En visant : distance (m) de l'arme devant l'œil.")]
        [SerializeField, Min(0.1f)] float distanceVisee = 0.3f;
        [Tooltip("En visant : les organes de visée un peu sous l'œil (m).")]
        [SerializeField] float sousLOeil = 0.012f;
        [Tooltip("Secondes pour lever l'arme en visée (ou la redescendre).")]
        [SerializeField, Min(0.02f)] float dureeVisee = 0.16f;
        [Tooltip("Degrés de champ de vision en moins en visant.")]
        [SerializeField, Range(0f, 40f)] float zoomVisee = 12f;

        [Header("Prise en main (repère de l'arme)")]
        [Tooltip("Où va le poignet droit (m), et vers où pointent ses doigts.")]
        [SerializeField] Vector3 poignetDroit = new Vector3(0.015f, -0.045f, -0.06f);
        [SerializeField] Vector3 doigtsDroits = new Vector3(-0.01f, 0.0f, 0.02f);
        [Tooltip("En visant, la main gauche vient soutenir la droite : son poignet (m).")]
        [SerializeField] Vector3 poignetGaucheVisee = new Vector3(-0.045f, -0.06f, -0.04f);

        [Header("Tir")]
        [Tooltip("Balles dans un chargeur plein.")]
        [SerializeField, Min(1)] int chargeur = 7;
        [Tooltip("Secondes minimum entre deux tirs (un coup par clic).")]
        [SerializeField, Min(0.05f)] float cadence = 0.22f;
        [Tooltip("Secondes pour recharger ([R]).")]
        [SerializeField, Min(0.1f)] float dureeRecharge = 1.6f;
        [Tooltip("Portée (m) : au-delà, la balle ne touche rien.")]
        [SerializeField, Min(5f)] float portee = 80f;
        [Tooltip("Vie qu'enlève une balle au corps (100 = une vie pleine).")]
        [SerializeField, Min(0f)] float degatsCorps = 40f;
        [Tooltip("Vie qu'enlève une balle dans la tête.")]
        [SerializeField, Min(0f)] float degatsTete = 100f;
        [Tooltip("Rayon (m) autour de la tête (os Head) qui compte comme « la tête ».")]
        [SerializeField, Min(0.02f)] float rayonTete = 0.13f;
        [Tooltip("Écart du tir (degrés) sans viser, et en visant.")]
        [SerializeField] Vector2 dispersion = new Vector2(3f, 0.35f);

        [Header("Recul")]
        [Tooltip("Le regard monte de tant de degrés à chaque tir (sans viser, en visant).")]
        [SerializeField] Vector2 reculRegard = new Vector2(2.2f, 1.4f);
        [Tooltip("L'arme recule (m) et se relève (degrés) à chaque tir, puis revient.")]
        [SerializeField] float reculArme = 0.045f;
        [SerializeField] float releveArme = 10f;
        [Tooltip("Secondes pour que l'arme revienne après un tir.")]
        [SerializeField, Min(0.02f)] float retourRecul = 0.12f;

        [Header("Bruit et son")]
        [Tooltip("Le bruit d'un tir (les bêtes l'entendent : Bruits.Emettre).")]
        [SerializeField] Bruit bruitTir = new Bruit(GenreBruit.Autre, 0.95f, 90f);
        [Tooltip("Son du tir (vide : un son fabriqué, provisoire).")]
        [SerializeField] AudioClip sonTir;
        [SerializeField, Range(0f, 1f)] float volumeTir = 0.8f;

        static readonly List<Pistolet> tous = new List<Pistolet>();
        public static IReadOnlyList<Pistolet> Tous => tous;
        // Le dernier tir du joueur : quand, et d'où (2026-11-30).
        public static float DernierTir { get; private set; } = -100f;
        public static Vector3 OuDernierTir { get; private set; }

        // Ce qui se passe (l'essai l'écrit dans son journal) : tir, touché, tête, mort, rechargement.
        public static event System.Action<string> Evenement;

        public override TypeObjet Type => TypeObjet.Pistolet;
        public override string Nom => "le pistolet";
        public int Balles { get; private set; } = -1;
        public int Chargeur => chargeur;
        public bool Vise => poidsVisee > 0.5f;
        // Le joueur vise-t-il avec une arme (n'importe où) ? Alors aucun PNJ ne lui lance de dialogue (2026-11-30, Benjamin : « j'étais en
        // train de viser et le dialogue apparaît et coupe tout le gameplay »).
        public static bool JoueurVise
        {
            get { foreach (var p in tous) if (p && p.EnMain && (p.poidsVisee > 0.05f || p.ParLaVitre)) return true; return false; }
        }
        public bool Recharge => finRecharge > 0f;
        public float PartRecharge => Recharge ? 1f - Mathf.Clamp01((finRecharge - Time.time) / dureeRecharge) : 0f;

        Mains mains;
        PriseEnMain priseMain;
        AudioSource haut;
        Light eclair;
        Renderer flamme;
        float poidsVisee, prochainTir, finRecharge = -1f, recul, finEclair;
        bool viseAvant;

        protected override void Awake()
        {
            base.Awake();
            tous.Add(this);
            if (Balles < 0) Balles = chargeur;
            priseMain = GetComponent<PriseEnMain>();
            if (!priseMain) priseMain = gameObject.AddComponent<PriseEnMain>();
            ReglerPrise(false);
            // (une copie a déjà le haut-parleur et l'éclair de son modèle : on les reprend)
            haut = GetComponent<AudioSource>();
            if (!haut) haut = gameObject.AddComponent<AudioSource>();
            haut.playOnAwake = false;
            haut.spatialBlend = 0f;
            CreerEclair();
        }

        void OnDestroy() => tous.Remove(this);

        // Un pistolet neuf, chargeur plein, rangé : une copie de celui-ci.
        public Pistolet Copier()
        {
            var copie = Instantiate(this);
            copie.name = "Pistolet";
            copie.Balles = copie.chargeur;
            copie.Ranger();
            return copie;
        }

        // Sauvegarde : les balles du chargeur (-1 : une ancienne partie, plein).
        public void RestaurerBalles(int balles) => Balles = balles < 0 ? chargeur : Mathf.Clamp(balles, 0, chargeur);

        // ───── Par la fenêtre du pick-up (TirParLaVitre, 2026-12-27) : c'est lui qui la place, vise et décide du tir ─────

        public bool ParLaVitre { get; private set; }
        // Où va le poignet, et vers où pointent les doigts, quand la main gauche la tient seule (repère de l'arme).
        public Vector3 PoignetGaucheSeul => new Vector3(-poignetDroit.x, poignetDroit.y, poignetDroit.z);
        public Vector3 DoigtsGaucheSeul => new Vector3(-doigtsDroits.x, doigtsDroits.y, doigtsDroits.z);
        public Vector3 Canon => bouche ? bouche.position : transform.position;
        // Le recul du moment (1 : le coup part), et ce qu'il fait à l'arme (m, degrés).
        public float PartRecul => recul;
        public float ReculArme => reculArme;
        public float Releve => releveArme;
        public bool PretATirer => !Recharge && Balles > 0 && Time.time >= prochainTir;

        // Au volant : sortie sans toucher à sa case de l'inventaire (en descendant, il reprend ce qu'il avait en main).
        public void SortirParLaVitre(Mains mains)
        {
            this.mains = mains;
            ParLaVitre = true;
            poidsVisee = recul = 0f;
            finRecharge = -1f;
            base.Sortir(mains);
            Dire($"sorti par la fenêtre ({Balles}/{chargeur} balles)");
        }

        public void CommencerARecharger()
        {
            if (Recharge || Balles >= chargeur) return;
            finRecharge = Time.time + dureeRecharge;
            JouerClic(0.7f);
            Dire("recharge…");
        }

        // Un coup, du canon vers là. « parMetre » : la balle compte si elle passe à tant de cm par mètre d'un homme assis (les deux roulent).
        // « aSoi » : ce qu'elle ne touche pas (son pick-up, sa remorque).
        public void TirerParLaVitre(Vector3 canon, Vector3 vers, float ecart, float parMetre, System.Func<Transform, bool> aSoi, out bool touche, out bool mort)
        {
            Partir();
            Vector3 sens = vers.normalized;
            Balle(canon, Devier(sens, Vector3.up, Vector3.Cross(Vector3.up, sens).normalized, ecart), ecart, parMetre, aSoi, out touche, out mort);
        }

        // ───── En main ─────

        public override void Sortir(Mains mains)
        {
            this.mains = mains;
            ParLaVitre = false;
            poidsVisee = recul = 0f;
            finRecharge = -1f;
            base.Sortir(mains);
            Dire($"sorti ({Balles}/{chargeur} balles)");
        }

        public override void Ranger()
        {
            LacherVisee();
            ParLaVitre = false;
            finRecharge = -1f;
            base.Ranger();
        }

        public override void PoserA(Vector3 position, float rotationY)
        {
            LacherVisee();
            ParLaVitre = false;
            finRecharge = -1f;
            base.PoserA(position, rotationY);
        }

        void LacherVisee()
        {
            if (Menace.EnCours) { Menace.EnCours = false; Menace.Vise = null; ChoixActions.Cacher(); }
            MarqueCible.Cacher();
            menace = null;
            poidsVisee = 0f;
            if (mains && mains.Joueur) mains.Joueur.ZoomVisee = 0f;
            if (viseAvant) ReglerPrise(false);
            viseAvant = false;
            if (eclair) eclair.enabled = false;
            if (flamme) flamme.enabled = false;
            EcranArme.Cacher();
        }

        // Pas pendant un geste, un menu, un dialogue, au volant, K.O., ni curseur libre.
        bool PeutUtiliser() => mains && Cursor.lockState == CursorLockMode.Locked && !mains.Occupe && !mains.MenuOuvert && !mains.Vehicule
                               && !DialoguePnj.DialogueBloquant && !PoingsJoueur.KO && ReferenceEquals(mains.Inventaire.EnMain, this);

        void Update()
        {
            if (!EnMain || !mains) return;
            if (ParLaVitre) { FinirDeRecharger(); EcranArme.Montrer(Balles, chargeur, PartRecharge); return; }
            bool peut = PeutUtiliser();
            var souris = Mouse.current;
            var clavier = Keyboard.current;

            // viser (clic droit tenu)
            bool vise = peut && !Recharge && souris != null && souris.rightButton.isPressed;
            poidsVisee = Mathf.MoveTowards(poidsVisee, vise ? 1f : 0f, Time.deltaTime / dureeVisee);
            if (mains.Joueur) mains.Joueur.ZoomVisee = zoomVisee * Mathf.SmoothStep(0f, 1f, poidsVisee);
            if (Vise != viseAvant) { viseAvant = Vise; ReglerPrise(viseAvant); }

            // recharger ([R])
            FinirDeRecharger();
            if (peut && clavier != null && clavier.rKey.wasPressedThisFrame) CommencerARecharger();

            // tirer (clic gauche : un coup par clic)
            if (peut && !Recharge && souris != null && souris.leftButton.wasPressedThisFrame && Time.time >= prochainTir)
            {
                if (Balles > 0) Tirer();
                else { JouerClic(0.5f); prochainTir = Time.time + cadence; Dire("clic à vide (chargeur vide : [R])"); }
            }

            GererMenace(peut && Vise, clavier);
            EcranArme.Montrer(Balles, chargeur, PartRecharge);
        }

        void FinirDeRecharger()
        {
            if (!Recharge || Time.time < finRecharge) return;
            finRecharge = -1f;
            Balles = chargeur;
            JouerClic(0.9f);
            Dire($"rechargé ({Balles} balles)");
        }

        // ───── Sous la menace (Menace ; 2026-11-30, Benjamin : « à la Red Dead ») ─────
        // En visant quelqu'un : la colonne de ses options apparaît tout de suite ; molette pour choisir, [E] pour le faire.
        readonly List<ActionColonne> options = new List<ActionColonne>();
        readonly List<string> nomsOptions = new List<string>();
        readonly List<bool> possiblesOptions = new List<bool>();
        Transform menace;
        [Tooltip("Jusqu'à quelle distance (m) viser quelqu'un fait apparaître ses options.")]
        [SerializeField, Min(2f)] float porteeMenace = 25f;

        void GererMenace(bool vise, Keyboard clavier)
        {
            // (une conversation à l'écran : pas la colonne en plus ; une seule chose à lire à la fois)
            Transform cible = vise && !MenuDialogue.Ouverte ? PersonneVisee() : null;
            if (cible) Menace.Options(cible, mains, options);
            else options.Clear();
            if (options.Count == 0)
            {
                if (Menace.EnCours) { Menace.EnCours = false; Menace.Vise = null; ChoixActions.Cacher(); }
                MarqueCible.Cacher();
                menace = null;
                return;
            }
            nomsOptions.Clear();
            possiblesOptions.Clear();
            foreach (var o in options) { nomsOptions.Add(o.nom); possiblesOptions.Add(o.possible); }
            Menace.EnCours = true;
            Menace.Vise = cible;
            ChoixActions.Montrer(nomsOptions, possiblesOptions, 1);
            // (2026-11-30, maquette, option B « à la touche ») : une nouvelle personne visée : la colonne est FERMÉE ; son nom et un losange
            // au-dessus de sa tête, une touche E discrète près du viseur ; [E] ouvre la colonne ; molette ; [E] fait l'option
            if (!ReferenceEquals(cible, menace)) { menace = cible; ChoixActions.Fermer(); }
            if (!vueCamera) vueCamera = mains.CameraJoueur ? mains.CameraJoueur.GetComponent<Camera>() : null;
            MarqueCible.Montrer(TeteDe(cible), ProfilPnj.NomDe(cible), !ChoixActions.Visible, vueCamera);
            bool appui = clavier != null && clavier.eKey.wasPressedThisFrame;
            if (!ChoixActions.Visible)
            {
                if (appui) ChoixActions.Ouvrir();
                return;
            }
            var souris = Mouse.current;
            float molette = souris != null ? souris.scroll.ReadValue().y : 0f;
            if (molette > 0.01f) ChoixActions.Defiler(-1);
            else if (molette < -0.01f) ChoixActions.Defiler(1);
            if (!appui) return;
            int choix = ChoixActions.Choisi;
            if (ChoixActions.Valider() && choix < options.Count)
            {
                Dire($"sous la menace : « {options[choix].nom} » sur {cible.name}");
                options[choix].agir?.Invoke();
            }
        }

        Camera vueCamera;

        // Au-dessus de sa tête (os Head + 32 cm ; sans corps animé : 2,1 m au-dessus de ses pieds).
        static Vector3 TeteDe(Transform pnj)
        {
            var animator = DialoguePnj.RacineDe(pnj).GetComponentInChildren<Animator>();
            var tete = animator && animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.Head) : null;
            return tete ? tete.position + Vector3.up * 0.32f : pnj.position + Vector3.up * 2.1f;
        }

        // La personne au centre de la vue (un PNJ vivant, son corps près du rayon), à moins de `porteeMenace`.
        Transform PersonneVisee()
        {
            var vue = mains.CameraJoueur;
            var joueur = mains.Joueur ? mains.Joueur.transform : mains.transform;
            int n = Physics.RaycastNonAlloc(vue.position, vue.forward, touches, porteeMenace, ~0, QueryTriggerInteraction.Ignore);
            System.Array.Sort(touches, 0, n, ParDistance);
            for (int i = 0; i < n; i++)
            {
                if (touches[i].transform.IsChildOf(joueur) || HommeDeMain.Ami(touches[i].transform)) continue;
                var c = CombattantPnj.De(touches[i].transform);
                if (!c) return null;   // un mur devant
                if (!DansLeCorps(c.transform, vue.position, vue.forward)) continue;
                var vie = Vie.De(c);
                return vie && vie.Mort ? null : c.transform;
            }
            return null;
        }

        void LateUpdate()
        {
            if (!EnMain) return;
            recul = Mathf.MoveTowards(recul, 0f, Time.deltaTime / retourRecul);
            PlacerEnMain();
            if (finEclair > 0f && Time.time >= finEclair)
            {
                finEclair = -1f;
                if (eclair) eclair.enabled = false;
                if (flamme) flamme.enabled = false;
            }
        }

        // De la hanche (à droite, un peu bas) au centre de la vue (les organes de visée sur la ligne de l'œil), avec le recul.
        protected override void PlacerEnMain()
        {
            if (ParLaVitre) return;
            float s = Mathf.SmoothStep(0f, 1f, poidsVisee);
            var visee = new Vector3(0f, -hauteurMire - sousLOeil, distanceVisee);
            Vector3 position = Vector3.Lerp(positionEnMain, visee, s) + Vector3.back * reculArme * recul;
            var rotation = Quaternion.Slerp(Quaternion.Euler(rotationEnMain), Quaternion.identity, s) * Quaternion.Euler(-releveArme * recul, 0f, 0f);
            transform.localPosition = position;
            transform.localRotation = rotation;
        }

        // La main droite sur la crosse ; en visant, la gauche vient la soutenir.
        void ReglerPrise(bool deuxMains)
        {
            if (priseMain) priseMain.Regler(null, poignetDroit, doigtsDroits, deuxMains, poignetGaucheVisee);
        }

        // ───── Le tir ─────

        void Tirer()
        {
            var vue = mains.CameraJoueur;
            float ecart = Mathf.Lerp(dispersion.x, dispersion.y, poidsVisee);
            Vector3 direction = Devier(vue.forward, vue.up, vue.right, ecart);
            if (mains.Joueur) mains.Joueur.Recul(Mathf.Lerp(reculRegard.x, reculRegard.y, poidsVisee));
            Partir();
            Balle(vue.position, direction, ecart, 0f, null, out _, out _);
        }

        static Vector3 Devier(Vector3 sens, Vector3 enHaut, Vector3 aDroite, float ecart)
        {
            Vector2 hasard = Random.insideUnitCircle * ecart;
            return Quaternion.AngleAxis(hasard.x, enHaut) * Quaternion.AngleAxis(hasard.y, aDroite) * sens;
        }

        // Le coup part : l'arme recule, le son, l'éclair, le bruit (les bêtes l'entendent).
        void Partir()
        {
            Balles--;
            prochainTir = Time.time + cadence;
            recul = 1f;
            DernierTir = Time.time;
            OuDernierTir = transform.position;
            if (haut) haut.PlayOneShot(sonTir ? sonTir : SonFabrique(), volumeTir);
            Eclairer();
            Bruits.Emettre(bruitTir, bouche ? bouche.position : transform.position);
            DialoguePnj.Combat(transform.position, "coup de feu");   // un tir coupe la conversation, touché ou pas (2026-11-30)
        }

        // Ce que la balle touche (le premier obstacle qui n'est pas le joueur).
        void Balle(Vector3 depart, Vector3 direction, float ecart, float parMetre, System.Func<Transform, bool> aSoi, out bool touche, out bool mort)
        {
            touche = mort = false;
            var joueur = mains.Joueur ? mains.Joueur.transform : mains.transform;
            int n = Physics.RaycastNonAlloc(depart, direction, touches, portee, ~0, QueryTriggerInteraction.Ignore);
            System.Array.Sort(touches, 0, n, ParDistance);
            RaycastHit? premier = null;
            CombattantPnj combattant = null;
            for (int i = 0; i < n; i++)
            {
                if (touches[i].transform.IsChildOf(joueur) || (aSoi != null && aSoi(touches[i].transform)) || HommeDeMain.Ami(touches[i].transform)) continue;
                // un PNJ : sa capsule est large (1 m) ; la balle doit passer près de son CORPS (ses os), sinon elle continue
                var c = CombattantPnj.De(touches[i].transform);
                if (c && !DansLeCorps(c.transform, depart, direction)) continue;
                premier = touches[i];
                combattant = c;
                break;
            }
            // un homme assis dans une voiture : sa vitre ne l'arrête pas
            var assis = AssisVise(depart, direction, portee, premier?.distance ?? portee, premier?.transform, rayonTete, parMetre, out bool enPleineTete, out Vector3 surLui);
            if (assis)
            {
                EffetCoup.Jouer(surLui);
                var lui = CombattantPnj.De(assis.transform);
                var saVie = Vie.De(lui);
                float vieAvant = saVie.Valeur;
                lui.PrendreCoup(enPleineTete ? degatsTete : DegatsAssis, joueur, mains, true);
                touche = true;
                mort = saVie.Mort;
                Dire($"tir ({Balles} restantes) : {assis.name}, assis dans sa voiture, touché {(enPleineTete ? "À LA TÊTE" : "au corps")} à {Vector3.Distance(depart, surLui):0.0} m : " +
                     $"vie {vieAvant:0} → {saVie.Valeur:0}{(mort ? " : MORT" : "")} (écart {ecart:0.0}°)");
                return;
            }
            if (premier == null) { Dire($"tir ({Balles} restantes) : rien touché (écart {ecart:0.0}°)"); return; }
            var impact = premier.Value;
            if (combattant) impact.point = PointSurLeCorps(combattant.transform, depart, direction, impact.point);
            EffetCoup.Jouer(impact.point);
            if (!combattant)
            {
                if (!impact.rigidbody && !Roule(impact.transform)) TrouDeBalle(impact.point, impact.normal);
                Dire($"tir ({Balles} restantes) : touche « {impact.transform.name} » à {impact.distance:0.0} m (pas un PNJ) ; écart {ecart:0.0}°");
                Impact?.Invoke(impact.point, impact.transform);
                return;
            }
            bool tete = DansLaTete(combattant.transform, depart, direction);
            float degats = tete ? degatsTete : degatsCorps;
            var vie = Vie.De(combattant);
            float avant = vie ? vie.Valeur : 0f;
            combattant.PrendreCoup(degats, joueur, mains, true);
            touche = true;
            mort = vie && vie.Mort;
            Dire($"tir ({Balles} restantes) : {combattant.name} touché {(tete ? "À LA TÊTE" : "au corps")} à {impact.distance:0.0} m : " +
                 $"vie {avant:0} → {(vie ? vie.Valeur : 0f):0}{(vie && vie.Mort ? " : MORT" : "")} (visée {poidsVisee:0.0}, écart {ecart:0.0}°)");
        }

        readonly RaycastHit[] touches = new RaycastHit[32];

        // ───── Un homme assis dans une voiture (2026-12-27) : ses colliders sont coupés, la balle touche la boîte de la voiture. On regarde si elle passe
        // par sa tête ou le haut de son corps (là où il était dessiné : PoseAssisePnj). ─────
        const float DegatsAssis = 50f, RayonBuste = 0.2f;

        // « avant » et « obstacle » : ce que la balle rencontre d'abord ; sa propre voiture ne le protège pas. « parMetre » : la tolérance (compte au corps).
        public static HommeDeMain AssisVise(Vector3 depart, Vector3 direction, float portee, float avant, Transform obstacle, float rayonTete, float parMetre, out bool tete, out Vector3 point)
        {
            HommeDeMain choisi = null;
            tete = false;
            point = depart;
            float mieux = float.MaxValue;
            foreach (var h in HommeDeMain.DansUneVoiture)
            {
                if (!h || h.AuSol || h.AvecJohn || !h.TryGetComponent(out PoseAssisePnj pose) || !pose.Mesuree) continue;
                Vector3 t = pose.Tete, b = pose.Buste;
                float loin = Vector3.Dot(b - depart, direction);
                if (loin < 0.5f || loin > portee) continue;
                if (avant < loin && !(obstacle && h.transform.parent && obstacle.IsChildOf(h.transform.parent))) continue;
                float dT = DistanceAuRayon(t, depart, direction), dB = Mathf.Min(DistanceAuRayon(b, depart, direction), DistanceAuRayon(Vector3.Lerp(b, t, 0.5f), depart, direction));
                bool enTete = dT <= rayonTete, enPlein = enTete || dB <= RayonBuste;
                if (!enPlein && (parMetre <= 0f || Mathf.Min(dT - rayonTete, dB - RayonBuste) > 0.04f + parMetre * loin)) continue;
                float note = loin + (enPlein ? 0f : 1000f);
                if (note >= mieux) continue;
                mieux = note;
                choisi = h;
                tete = enTete;
                point = depart + direction * Mathf.Max(0f, Vector3.Dot((enTete ? t : b) - depart, direction) - 0.1f);
            }
            return choisi;
        }

        // Où la balle a touché un décor (l'essai mesure la précision sur ses cibles).
        public static event System.Action<Vector3, Transform> Impact;

        // Une trace de balle (un petit disque sombre posé sur la surface, sur un décor immobile) ; les 40 dernières restent.
        static readonly Queue<GameObject> traces = new Queue<GameObject>();
        static Material materiauTrace;

        // (un véhicule ou sa remorque : il repart, la trace resterait en l'air)
        public static bool Roule(Transform t) => t.GetComponentInParent<Vehicule>() || t.GetComponentInParent<Remorque>();

        public static void TrouDeBalle(Vector3 point, Vector3 normale)
        {
            GameObject trace = null;
            if (traces.Count >= 40) trace = traces.Dequeue();
            if (!trace)   // (aussi une trace d'une scène quittée, détruite avec elle)
            {
                trace = GameObject.CreatePrimitive(PrimitiveType.Quad);
                trace.name = "Trace de balle";
                Destroy(trace.GetComponent<Collider>());
                if (!materiauTrace)
                {
                    var shader = Shader.Find("Universal Render Pipeline/Unlit");
                    materiauTrace = shader ? new Material(shader) { color = new Color(0.06f, 0.05f, 0.05f) } : null;
                }
                var rendu = trace.GetComponent<Renderer>();
                if (materiauTrace) rendu.sharedMaterial = materiauTrace;
                rendu.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            trace.transform.SetPositionAndRotation(point + normale * 0.003f, Quaternion.LookRotation(-normale) * Quaternion.Euler(0f, 0f, Random.Range(0f, 360f)));
            trace.transform.localScale = Vector3.one * 0.035f;
            traces.Enqueue(trace);
        }

        static readonly IComparer<RaycastHit> ParDistance = Comparer<RaycastHit>.Create((a, b) => a.distance.CompareTo(b.distance));

        // Les os du corps qu'une balle peut toucher, et la distance (m) à l'os qui compte comme « dans le corps ».
        static readonly HumanBodyBones[] OsDuCorps =
        {
            HumanBodyBones.Head, HumanBodyBones.Neck, HumanBodyBones.Chest, HumanBodyBones.Spine, HumanBodyBones.Hips,
            HumanBodyBones.LeftUpperArm, HumanBodyBones.RightUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.RightLowerArm,
            HumanBodyBones.LeftUpperLeg, HumanBodyBones.RightUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg,
        };
        const float RayonCorps = 0.2f;

        static float DistanceAuRayon(Vector3 point, Vector3 depart, Vector3 direction)
        {
            Vector3 plusPres = depart + direction * Mathf.Max(0f, Vector3.Dot(point - depart, direction));
            return Vector3.Distance(plusPres, point);
        }

        // La balle passe-t-elle près d'un os de son corps (sans corps animé : sa capsule suffit) ?
        public static bool DansLeCorps(Transform pnj, Vector3 depart, Vector3 direction)
        {
            var animator = DialoguePnj.RacineDe(pnj).GetComponentInChildren<Animator>();
            if (!animator || !animator.isHuman) return true;
            foreach (var os in OsDuCorps)
            {
                var t = animator.GetBoneTransform(os);
                if (t && DistanceAuRayon(t.position, depart, direction) <= RayonCorps) return true;
            }
            return false;
        }

        // Le point d'impact sur le corps (l'os le plus proche de la balle, ramené sur elle) : la poussière sort là, pas sur la capsule.
        public static Vector3 PointSurLeCorps(Transform pnj, Vector3 depart, Vector3 direction, Vector3 parDefaut)
        {
            var animator = DialoguePnj.RacineDe(pnj).GetComponentInChildren<Animator>();
            if (!animator || !animator.isHuman) return parDefaut;
            float meilleur = float.MaxValue;
            Vector3 point = parDefaut;
            foreach (var os in OsDuCorps)
            {
                var t = animator.GetBoneTransform(os);
                if (!t) continue;
                float d = DistanceAuRayon(t.position, depart, direction);
                if (d >= meilleur) continue;
                meilleur = d;
                point = depart + direction * Mathf.Max(0f, Vector3.Dot(t.position - depart, direction) - 0.1f);
            }
            return point;
        }

        // La balle passe-t-elle près de sa tête (os Head du corps animé) ?
        bool DansLaTete(Transform pnj, Vector3 depart, Vector3 direction)
        {
            var animator = DialoguePnj.RacineDe(pnj).GetComponentInChildren<Animator>();
            var tete = animator && animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.Head) : null;
            if (!tete) return false;
            Vector3 centre = tete.position + Vector3.up * 0.06f;
            Vector3 versCentre = centre - depart;
            Vector3 plusPres = depart + direction * Mathf.Max(0f, Vector3.Dot(versCentre, direction));
            return Vector3.Distance(plusPres, centre) <= rayonTete;
        }

        // ───── L'éclair et le son ─────

        void CreerEclair()
        {
            var parent = bouche ? bouche : transform;
            var deja = parent.Find("Eclair");
            if (deja)
            {
                eclair = deja.GetComponent<Light>();
                var f = parent.Find("Flamme");
                flamme = f ? f.GetComponent<Renderer>() : null;
                if (eclair) eclair.enabled = false;
                if (flamme) flamme.enabled = false;
                return;
            }
            var lumiere = new GameObject("Eclair");
            lumiere.transform.SetParent(parent, false);
            eclair = lumiere.AddComponent<Light>();
            eclair.type = LightType.Point;
            eclair.range = 5f;
            eclair.intensity = 6f;
            eclair.color = new Color(1f, 0.78f, 0.45f);
            eclair.shadows = LightShadows.None;
            eclair.enabled = false;
            var boule = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            boule.name = "Flamme";
            Destroy(boule.GetComponent<Collider>());
            boule.transform.SetParent(parent, false);
            boule.transform.localPosition = Vector3.forward * 0.03f;
            boule.transform.localScale = new Vector3(0.035f, 0.035f, 0.07f);
            flamme = boule.GetComponent<Renderer>();
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader) flamme.material = new Material(shader) { color = new Color(1f, 0.85f, 0.5f) };
            flamme.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            flamme.enabled = false;
        }

        void Eclairer()
        {
            finEclair = Time.time + 0.045f;
            if (eclair) eclair.enabled = true;
            if (flamme)
            {
                flamme.enabled = true;
                flamme.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            }
        }

        // Le son du tir, fabriqué (provisoire, en attendant un vrai son) : un claquement de bruit qui s'éteint vite et un coup sourd grave.
        static AudioClip sonFabrique, clicFabrique;

        public static AudioClip SonFabrique()
        {
            if (sonFabrique) return sonFabrique;
            const int frequence = 44100;
            int n = (int)(frequence * 0.5f);
            var donnees = new float[n];
            var hasard = new System.Random(7);
            float filtre = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)frequence;
                float bruit = (float)(hasard.NextDouble() * 2.0 - 1.0);
                filtre += (bruit - filtre) * 0.35f;   // un peu moins aigu
                float claque = filtre * Mathf.Exp(-t * 32f);
                float sourd = Mathf.Sin(2f * Mathf.PI * 58f * t) * Mathf.Exp(-t * 11f) * 0.7f;
                float attaque = Mathf.Clamp01(t / 0.0015f);
                donnees[i] = Mathf.Clamp((claque + sourd) * attaque, -1f, 1f) * 0.9f;
            }
            sonFabrique = AudioClip.Create("Tir (fabriqué)", n, 1, frequence, false);
            sonFabrique.SetData(donnees, 0);
            return sonFabrique;
        }

        void JouerClic(float volume)
        {
            if (!haut) return;
            if (!clicFabrique)
            {
                const int frequence = 44100;
                int n = (int)(frequence * 0.05f);
                var donnees = new float[n];
                var hasard = new System.Random(3);
                for (int i = 0; i < n; i++)
                {
                    float t = i / (float)frequence;
                    donnees[i] = (float)(hasard.NextDouble() * 2.0 - 1.0) * Mathf.Exp(-t * 180f) * 0.8f
                                 + Mathf.Sin(2f * Mathf.PI * 2400f * t) * Mathf.Exp(-t * 120f) * 0.3f;
                }
                clicFabrique = AudioClip.Create("Clic d'arme (fabriqué)", n, 1, frequence, false);
                clicFabrique.SetData(donnees, 0);
            }
            haut.PlayOneShot(clicFabrique, volume);
        }

        void Dire(string quoi)
        {
            Evenement?.Invoke(quoi);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() { Evenement = null; Impact = null; traces.Clear(); }
    }
}
