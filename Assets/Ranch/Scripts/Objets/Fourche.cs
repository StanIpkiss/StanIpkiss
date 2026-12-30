using UnityEngine;
using UnityEngine.InputSystem;

namespace Ranch
{
    // La fourche tenue à deux mains (2026-12-16, Docs/Fumier.md ; Benjamin : « que je puisse cliquer avec le clic gauche »). CLIC GAUCHE, là où
    // on regarde ; UNE fourchée à la fois (« il ne peut pas prendre un autre tas avant de l'avoir déposé ou jeté ») :
    //  - vide : elle pique et soulève un tas, ou une fourchée de compost prêt ; dans le bac à compost rempli, elle retourne le mélange ; sinon
    //    elle pique le sol et revient ;
    //  - chargée : elle se vide dans la brouette ou le bac visés ; ailleurs, elle jette sa charge par terre, devant (un tas qu'on peut reprendre).
    //  - (2026-12-22, à l'essai) le FOIN : vide, une fourchée de la grosse botte (SupportFoin) ; chargée, elle se vide dans le râtelier visé, ou se
    //    remet dans la botte ; dans la mangeoire des croisements aussi, et vide elle y retourne le mélange, comme dans le bac à compost (MangeoireMelange). Le foin ne se jette jamais par terre : rien de visé pour lui, il reste sur les dents.
    // Repère : l'origine est à la tête, les dents vers +Z, le manche vers -Z.
    // (À la grange, le foin garde son mini-jeu, MiniJeuFourche : une autre fourche, posée contre le tas.)
    public class Fourche : ObjetTenu
    {
        [Tooltip("Comment elle est tournée dans les mains (degrés, par rapport à la caméra).")]
        [SerializeField] Vector3 rotationEnMain = new Vector3(8f, -6f, 0f);
        [Tooltip("Ce qu'elle porte (unités) : un tas en fait 10 ou 20 ; une fourchée de compost la remplit.")]
        [SerializeField, Min(1f)] float contenance = 30f;
        [Tooltip("Ce qu'on voit sur les dents.")]
        [SerializeField] Transform charge;
        [Tooltip("Le foin sur les dents, en vraie paille (2026-12-22) ; vide : la même motte que le fumier.")]
        [SerializeField] FormePaille chargeFoin;
        [Header("Le geste (clic gauche)")]
        [Tooltip("Secondes pour que les dents arrivent dans le tas.")]
        [SerializeField, Min(0.05f)] float dureePiquer = 0.2f;
        [Tooltip("Secondes pour soulever et ramener la fourche.")]
        [SerializeField, Min(0.05f)] float dureeLever = 0.42f;
        [Header("Prendre du foin dans la botte : plus lent, on le voit s'arracher")]
        [Tooltip("Secondes où les dents forcent : le foin résiste et se soulève.")]
        [SerializeField, Min(0.01f)] float dureeForcer = 0.08f;
        [Tooltip("Secondes où la touffe s'arrache de la botte, pendant que le trou se creuse.")]
        [SerializeField, Min(0.05f)] float dureeArracher = 0.24f;
        [Tooltip("Secondes pour ramener la fourche chargée.")]
        [SerializeField, Min(0.05f)] float dureeRamener = 0.22f;
        [Tooltip("Secondes pour verser le foin dans le râtelier : la fourche se retourne sur place, le foin tombe et se disperse.")]
        [SerializeField, Min(0.6f)] float dureeVerserFoin = 0.75f;
        [Tooltip("À combien il faut être de la botte ou du milieu du râtelier pour prendre ou verser du foin (m).")]
        [SerializeField, Min(0.8f)] float procheDuFoin = 1.5f;
        [Header("Les autres gestes")]
        [Tooltip("Secondes pour se vider dans la brouette.")]
        [SerializeField, Min(0.1f)] float dureeVider = 0.75f;
        [Tooltip("Secondes pour retourner une fourchée dans le bac à compost.")]
        [SerializeField, Min(0.1f)] float dureeRetourner = 0.85f;
        [Tooltip("De combien les dents se relèvent en arrachant le tas (degrés).")]
        [SerializeField, Range(0f, 60f)] float levier = 26f;
        [Tooltip("La petite secousse de la vue quand les dents touchent (degrés ; 0 : aucune).")]
        [SerializeField, Min(0f)] float secousse = 0.9f;
        [Tooltip("Jusqu'où va la tête de la fourche pendant le geste (m) : plus loin, les mains ne suivent plus.")]
        [SerializeField, Min(0.5f)] float allonge = 1.7f;

        public const float Portee = 2.7f;
        const float PorteeBrouette = 3f;

        public override TypeObjet Type => TypeObjet.Fourche;
        public override string Nom => "la fourche";

        readonly Lot contenu = new Lot();
        public Lot Contenu => contenu;   // (pour la sauvegarde)

        // Toutes les fourches à fumier (en main, rangées ou posées).
        static readonly System.Collections.Generic.List<Fourche> toutes = new System.Collections.Generic.List<Fourche>();
        public static System.Collections.Generic.IReadOnlyList<Fourche> Toutes => toutes;
        const float AuDessusDuSol = 0.03f;
        public bool Vide => contenu.Vide;
        public float Quantite => contenu.quantite;

        Mains mains;
        enum Geste { Piquer, Vider, Retourner }
        Geste geste;
        TasFumier tas;
        Brouette brouette;
        BacCompost bac;
        SupportFoin botte;
        Ratelier ratelier;
        MangeoireMelange melange;
        bool retombe;         // en retournant le mélange : la fourchée est retombée
        float avance = -1f;   // < 0 : pas de geste ; sinon 0 → 1
        bool fait, redemande;
        Vector3 butDuGeste;
        float finSecousse = -1f;
        public bool Occupee => avance >= 0f;

        // Pour le journal de l'essai.
        public int Coups { get; private set; }
        public int CoupsDansLeVide { get; private set; }

        Vector3 tailleCharge;
        Quaternion sensDuFoin = Quaternion.identity;
        const float FoinAuDessus = 0.17f;   // les dents passent sous la touffe
        float dansLeFlanc;                  // piqué bas, dans le côté de la botte : la touffe sort vers le joueur au lieu de monter (0 à 1)

        protected override void Awake()
        {
            base.Awake();
            toutes.Add(this);
            if (!charge) return;
            tailleCharge = charge.localScale;
            if (chargeFoin) sensDuFoin = chargeFoin.transform.localRotation;
            var forme = charge.GetComponent<MeshFilter>();
            if (forme) forme.sharedMesh = FormeFumier.Dome(2);
            MontrerCharge();
        }

        void OnDestroy() => toutes.Remove(this);

        // Posée là où la sauvegarde l'avait laissée (PoserA la relève : sans ça, elle monterait de 3 cm à chaque chargement).
        public void RemettreA(Vector3 position, float rotationY) => PoserA(position + Vector3.down * AuDessusDuSol, rotationY);

        // Le tas que ce regard désigne, si elle peut le prendre : vide seulement (le viseur s'ouvre : Interaction).
        public TasFumier TasVise(Ray regard) => Vide ? TasFumier.Vise(regard, Portee) : null;

        public bool PeutVider(Brouette b) => EnMain && !Occupee && !Vide && b && b.Contenu.Accepte(contenu.nourriture)
                                             && b.Contenu.QuantiteMax(contenu.nourriture, b.CapacitePlace) > 0.5f;

        public void Vider(Brouette b)
        {
            if (PeutVider(b)) Commencer(Geste.Vider, null, b, null, b.CentreCaisse + Vector3.up * 0.4f);
        }

        // Le bac à compost : y vider du fumier, reprendre du compost prêt, ou retourner le mélange.
        public bool PeutAgirSur(BacCompost b) => EnMain && !Occupee && b && (Vide ? b.PeutPrendre || b.PeutMelanger : b.Prend(contenu.nourriture));

        public void AgirSur(BacCompost b, Vector3 regarde)
        {
            if (!PeutAgirSur(b)) return;
            Vector3 point = b.PointDuTas(regarde);
            if (!Vide) Commencer(Geste.Vider, null, null, b, point + Vector3.up * 0.45f);
            else Commencer(b.PeutPrendre ? Geste.Piquer : Geste.Retourner, null, null, b, point);
        }

        void Commencer(Geste g, TasFumier t, Brouette b, BacCompost c, Vector3 but)
        {
            geste = g;
            tas = t;
            brouette = b;
            bac = c;
            botte = null;
            ratelier = null;
            melange = null;
            versePaille = false;
            butDuGeste = but;
            avance = 0f;
            distanceDuGeste = float.MaxValue;
            fait = redemande = retombe = false;
        }

        // ───── Le foin : de la grosse botte au râtelier ─────

        public bool PeutPrendre(SupportFoin s) => EnMain && !Occupee && Vide && s && s.PeutPrendre && s.Distance(Yeux) <= procheDuFoin;

        Vector3 Yeux => mains && mains.CameraJoueur ? mains.CameraJoueur.position : transform.position;

        // Ce point, ramené à portée de fourche (on peut regarder le bout du râtelier).
        Vector3 APortee(Vector3 p)
        {
            Vector3 yeux = Yeux, d = p - yeux;
            d.y = 0f;
            Vector3 pres = yeux + Vector3.ClampMagnitude(d, allonge + 0.1f);
            return new Vector3(pres.x, p.y, pres.z);
        }

        public bool PeutRemettre(SupportFoin s) => EnMain && !Occupee && !Vide && s && s.PeutRemettre(contenu.nourriture) && s.Distance(Yeux) <= procheDuFoin;

        public bool PeutVider(Ratelier r) => EnMain && !Occupee && !Vide && r && !contenu.nourriture.PourLaTerre && r.Contenu.Accepte(contenu.nourriture)
                                             && r.Contenu.QuantiteMax(contenu.nourriture, r.CapacitePlace) > 0.5f;

        // Le râtelier que ce regard désigne, si elle peut y verser (le viseur s'ouvre : Interaction) : tout son volume compte, pas seulement ses barreaux.
        public Ratelier RatelierVise(Ray regard)
        {
            if (Vide || contenu.nourriture.PourLaTerre) return null;
            var r = Ratelier.Regarde(regard, PorteeBrouette, out _);
            return PeutVerser(r) ? r : null;
        }

        // Y verser, d'ici : le viseur et le clic demandent la même chose.
        public bool PeutVerser(Ratelier r) => PeutVider(r) && r.Distance(Yeux) <= procheDuFoin;

        // La mangeoire des croisements regardée, si elle peut y verser ce qu'elle porte, ou y mélanger (une seule nourriture dedans : la reprendre).
        public MangeoireMelange MelangeVise(Ray regard)
        {
            if (!EnMain || Occupee) return null;
            var m = MangeoireMelange.Visee(regard, PorteeBrouette, out _);
            return m && m.Distance(Yeux) <= procheDuFoin && (Vide ? m.PeutMelanger || m.PeutReprendre : m.PeutRecevoir(contenu.nourriture)) ? m : null;
        }

        static readonly Collider[] autour = new Collider[24];

        // La brouette ou le bac regardés ; visés un peu à côté (60 cm), ça compte : on ne jette pas par terre ce qu'on voulait y mettre.
        static T Vise<T>(bool touche, RaycastHit impact) where T : Component
        {
            if (!touche) return null;
            var direct = impact.collider.GetComponentInParent<T>();
            if (direct) return direct;
            int n = Physics.OverlapSphereNonAlloc(impact.point, 0.6f, autour, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var pres = autour[i].GetComponentInParent<T>();
                if (pres) return pres;
            }
            return null;
        }

        // Le coup de fourche, là où on regarde.
        void Piquer()
        {
            var vue = mains.CameraJoueur;
            if (!vue) return;
            var regard = new Ray(vue.position, vue.forward);
            bool touche = Physics.Raycast(regard, out RaycastHit impact, PorteeBrouette, ~0, QueryTriggerInteraction.Ignore);
            if (touche && impact.collider.GetComponent<AccrocheFourche>()) return;   // (sa place sur le support : [E] l'y raccroche)
            var support = touche ? impact.collider.GetComponentInParent<SupportFoin>() : null;
            var auge = Vide || !contenu.nourriture.PourLaTerre ? MangeoireMelange.Visee(regard, PorteeBrouette, out _) : null;
            if (auge && !support && (!Vide || auge.PeutMelanger || auge.PeutReprendre))
            {
                if (auge.Distance(Yeux) > procheDuFoin) return;
                if (!MelangeVise(regard)) { auge.Refuser(contenu.nourriture); return; }   // (déjà dedans, ou il y en a déjà deux : ça reste sur les dents)
                Vector3 dedans = auge.OuVerser(APortee(auge.OuVerser(regard)));
                Commencer(!Vide ? Geste.Vider : auge.PeutMelanger ? Geste.Retourner : Geste.Piquer, null, null, null, Vide ? dedans : dedans + Vector3.up * 0.45f);
                melange = auge;
                versePaille = geste == Geste.Vider && EnPaille;
                return;
            }
            if (!Vide)
            {
                // la botte qu'on regarde : le foin s'y remet, et rien d'autre (surtout pas dans le râtelier d'à côté)
                if (support && !contenu.nourriture.PourLaTerre && !(Ratelier.Regarde(regard, PorteeBrouette, out float loin) && loin < impact.distance - 0.3f))
                {
                    if (!PeutRemettre(support)) return;
                    Commencer(Geste.Vider, null, null, null, support.PointDeLaBotte(APortee(impact.point)) + Vector3.up * 0.45f);
                    botte = support;
                    versePaille = EnPaille;
                    return;
                }
                var b = Vise<Brouette>(touche, impact);
                var c = Vise<BacCompost>(touche, impact);
                var r = RatelierVise(regard);
                if (PeutVider(b)) Vider(b);
                else if (PeutAgirSur(c)) AgirSur(c, impact.point);
                else if (PeutVider(r))
                {
                    Commencer(Geste.Vider, null, null, null, r.OuVerser(APortee(r.OuVerser(regard))) + Vector3.up * 0.45f);
                    ratelier = r;
                    versePaille = EnPaille;
                }
                else if (!b && !c && contenu.nourriture.PourLaTerre) Jeter(vue, touche, impact);
                // (une brouette ou un bac qui n'en veut pas : rien, la charge reste sur la fourche)
                return;
            }
            var compost = touche ? impact.collider.GetComponentInParent<BacCompost>() : null;
            if (PeutAgirSur(compost)) { AgirSur(compost, impact.point); return; }
            if (support && support.Ficelee) { support.Vibrer(); return; }   // (d'abord les ficelles)
            if (PeutPrendre(support))
            {
                Commencer(Geste.Piquer, null, null, null, support.PointDeLaBotte(APortee(impact.point), FoinAuDessus));
                botte = support;
                dansLeFlanc = Mathf.Clamp01((support.AuDessus(butDuGeste) - FoinAuDessus - 0.08f) / 0.3f);
                support.Preparer(butDuGeste);
                return;
            }
            var t = TasVise(regard);
            Coups++;
            if (!t) CoupsDansLeVide++;
            Commencer(Geste.Piquer, t, null, null, t ? t.transform.position + Vector3.up * 0.06f : touche ? impact.point : regard.GetPoint(allonge));
        }

        // Par terre, devant soi.
        void Jeter(Transform vue, bool touche, RaycastHit impact)
        {
            Vector3 devant = mains.Joueur ? mains.Joueur.transform.forward : vue.forward;
            devant.y = 0f;
            devant.Normalize();
            Vector3 vers = impact.point - vue.position;
            vers.y = 0f;
            Vector3 sol = vue.position + devant * (touche ? Mathf.Clamp(vers.magnitude, 0.9f, 1.6f) : 1.5f);
            sol.y = TerrainJeu.Sol(sol, mains.Joueur ? mains.Joueur.transform.position.y : vue.position.y - 1.65f) + 0.02f;
            Commencer(Geste.Vider, null, null, null, sol + Vector3.up * HauteurDuJet);
        }
        const float HauteurDuJet = 0.4f;

        bool PeutUtiliser() => mains && Cursor.lockState == CursorLockMode.Locked && !mains.Occupe && !mains.MenuOuvert && !mains.Vehicule && !mains.Monture
                               && !mains.Siege && !DialoguePnj.DialogueBloquant && !PoingsJoueur.KO && ReferenceEquals(mains.Inventaire.EnMain, this);

        public override void Sortir(Mains mains)
        {
            this.mains = mains;
            avance = -1f;
            MontrerCharge();
            base.Sortir(mains);
        }

        public override void Ranger()
        {
            avance = -1f;
            MontrerCharge();
            CalmerLaVue();
            base.Ranger();
        }

        public override void PoserA(Vector3 position, float rotationY)
        {
            avance = -1f;
            MontrerCharge();
            CalmerLaVue();
            base.PoserA(position + Vector3.up * AuDessusDuSol, rotationY);
        }

        // Raccrochée à sa place (AccrocheFourche) : debout, les dents en haut.
        public void Accrocher(Transform place)
        {
            PoserA(place.position, 0f);
            transform.SetPositionAndRotation(place.position, place.rotation);
        }

        // Au repos ; chargée, elle pèse : un peu plus basse, les dents relevées.
        float Poids => contenance > 0f ? contenu.quantite / contenance : 0f;
        Vector3 ReposPosition => positionEnMain + new Vector3(0f, -0.05f, -0.06f) * Poids;
        Quaternion ReposRotation => Quaternion.Euler(rotationEnMain + new Vector3(-9f, 0f, 0f) * Poids);

        protected override void PlacerEnMain()
        {
            transform.localPosition = ReposPosition;
            transform.localRotation = ReposRotation;
        }

        void Update()
        {
            if (finSecousse >= 0f && mains && mains.Joueur)
            {
                float reste = Mathf.Clamp01((finSecousse - Time.time) / 0.16f);
                mains.Joueur.SecousseCamera = new Vector2(secousse * reste, 0f);
                if (reste <= 0f) finSecousse = -1f;
            }
            if (!EnMain) return;
            var souris = Mouse.current;
            if (souris != null && souris.leftButton.wasPressedThisFrame && PeutUtiliser())
            {
                if (!Occupee) Piquer();
                else redemande = avance > 0.35f;   // cliqué un peu tôt : le coup suivant part tout seul
            }
            if (!Occupee) return;
            var tenue = transform.parent;
            if (!tenue) { avance = -1f; return; }

            avance += Time.deltaTime / (geste == Geste.Vider ? (versePaille ? dureeVerserFoin : dureeVider) : geste == Geste.Retourner ? dureeRetourner : botte ? DureeFoin : dureePiquer + dureeLever);
            if (avance >= 1f)
            {
                avance = -1f;
                MontrerCharge();
                PlacerEnMain();
                if (redemande && Vide && PeutUtiliser()) Piquer();   // (chargée : un double clic ne jette pas ce qu'on vient de prendre)
                redemande = false;
                return;
            }
            if (geste == Geste.Vider && versePaille) GesteVerserFoin(tenue);
            else if (geste == Geste.Vider) GesteVider(tenue);
            else if (geste == Geste.Retourner) GesteRetourner(tenue);
            else if (botte) GesteFoin(tenue);
            else GestePiquer(tenue);
        }

        // (2026-12-22, Benjamin : « les bras, si je recule, ils s'éloignent ») Le but est fixe dans le monde : en reculant, la fourche ne va jamais plus loin
        // qu'au début du geste, elle vient avec le joueur.
        float distanceDuGeste;
        float Atteindre(float d) => distanceDuGeste = Mathf.Min(d, distanceDuGeste);

        // Des hanches vers le but : où va la tête, et dans quel sens.
        void VersLeBut(Transform tenue, out Vector3 tete, out Quaternion vise)
        {
            Vector3 hanches = tenue.position + Vector3.down * 0.45f + tenue.right * 0.1f;
            Vector3 ecart = butDuGeste - hanches, sens = ecart.normalized;
            tete = hanches + sens * Atteindre(Mathf.Clamp(ecart.magnitude - 0.35f, 0.75f, allonge));
            vise = Quaternion.LookRotation(sens);
        }

        // Elle part des hanches : les dents filent dans le tas, l'arrachent en se relevant, et reviennent chargées.
        void GestePiquer(Transform tenue)
        {
            float impact = dureePiquer / (dureePiquer + dureeLever);
            if (!fait && tas) butDuGeste = tas.transform.position + Vector3.up * 0.06f;
            VersLeBut(tenue, out Vector3 tete, out Quaternion vise);
            float la;
            if (avance < impact)
            {
                la = avance / impact;
                la *= la;      // elle accélère jusqu'au choc
            }
            else
            {
                if (!fait) Transferer();
                float t = (avance - impact) / (1f - impact);
                la = 1f - Mathf.SmoothStep(0f, 1f, t);
                // le levier : les dents se relèvent d'abord, puis tout remonte
                vise *= Quaternion.Euler(-levier * Mathf.Sin(Mathf.Clamp01(t * 1.6f) * Mathf.PI * 0.5f), 0f, 0f);
                tete += Vector3.up * (0.14f * Mathf.Sin(t * Mathf.PI));
            }
            transform.SetPositionAndRotation(Vector3.Lerp(tenue.TransformPoint(ReposPosition), tete, la), Quaternion.Slerp(tenue.rotation * ReposRotation, vise, la));
        }

        float DureeFoin => dureePiquer + dureeForcer + dureeArracher + dureeRamener;

        // Dans la grosse botte : les dents s'enfoncent, forcent (le foin se soulève, une touffe se ramasse dessus), l'arrachent vers le haut, et reviennent.
        void GesteFoin(Transform tenue)
        {
            const float Monte = 0.32f;
            VersLeBut(tenue, out Vector3 tete, out Quaternion vise);
            float s = avance * DureeFoin, la, descend;   // descend : la hauteur, après le recul (sinon la touffe traversait le bord de la botte)
            tete += vise * Vector3.forward * Mathf.Clamp(allonge - distanceDuGeste, 0f, 0.1f);   // bien dans le foin, sans trop tendre les bras
            if (s < dureePiquer)
            {
                la = s / dureePiquer;
                la *= la;
                descend = la;
            }
            else
            {
                if (!fait)
                {
                    transform.SetPositionAndRotation(tete, vise);   // (la touffe se prend là où sont vraiment les dents)
                    Transferer();
                }
                s -= dureePiquer;
                float force = Mathf.Clamp01(s / dureeForcer), arrache = Mathf.Clamp01((s - dureeForcer) / dureeArracher), ramene = Mathf.Clamp01((s - dureeForcer - dureeArracher) / dureeRamener);
                float monte = arrache * arrache * (3f - 2f * arrache);
                // il résiste : le manche plie et tremble un peu, puis ça vient
                float angle = levier * (0.4f * Mathf.Sin(force * Mathf.PI * 0.5f) + 0.6f * monte) + 0.8f * Mathf.Sin(s * 55f) * force * (1f - arrache);
                vise *= Quaternion.Euler(-angle, 0f, 0f);
                tete += Vector3.up * (0.05f * force + (Monte - 0.05f) * monte * (1f - 0.8f * dansLeFlanc)) - vise * Vector3.forward * (Mathf.Lerp(0.12f, 0.5f, dansLeFlanc) * monte);
                la = 1f - Mathf.SmoothStep(0f, 1f, ramene * 1.5f);
                descend = 1f - Mathf.SmoothStep(0f, 1f, (ramene - 0.35f) / 0.65f);
            }
            Vector3 repos = tenue.TransformPoint(ReposPosition), place = Vector3.Lerp(repos, tete, la);
            place.y = Mathf.Lerp(repos.y, tete.y, descend);
            transform.SetPositionAndRotation(place, Quaternion.Slerp(tenue.rotation * ReposRotation, vise, la));
        }

        // Dans le bac : elle pique, lève une fourchée, la retourne sur elle-même, la laisse retomber, et revient.
        void GesteRetourner(Transform tenue)
        {
            const float Impact = 0.22f, Haut = 0.5f, Retombe = 0.62f, Fin = 0.72f;
            VersLeBut(tenue, out Vector3 tete, out Quaternion vise);
            if (!fait && avance >= Impact) Transferer();
            if (!retombe && avance >= Retombe)
            {
                retombe = true;
                if (bac) bac.Retourner();
                else if (melange) melange.Retourner(butDuGeste);
                AudioSource.PlayClipAtPoint(FormeFumier.Bruit, butDuGeste, 0.9f);
                MontrerCharge();
            }
            float la = avance < Impact ? (avance / Impact) * (avance / Impact) : 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Fin, 1f, avance));
            float leve = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Impact, Haut, avance));
            float tour = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Haut - 0.08f, Retombe, avance)) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Fin, 0.95f, avance)));
            tete += Vector3.up * (0.42f * leve);
            vise *= Quaternion.Euler(-levier * leve, 0f, 170f * tour);
            transform.SetPositionAndRotation(Vector3.Lerp(tenue.TransformPoint(ReposPosition), tete, la), Quaternion.Slerp(tenue.rotation * ReposRotation, vise, la));
        }

        // Le foin (2026-12-22, Benjamin : « au lieu qu'il fasse un balayement… là où il verse, il faut que sa fourche elle se retourne et que ça se disperse ») : elle
        // vient au-dessus de l'endroit regardé, se retourne sur place, une petite secousse décroche les derniers brins, et elle revient.
        void GesteVerserFoin(Transform tenue)
        {
            const float Depart = 0.26f, Revient = Depart + ChutePaille.Lache + 0.03f;
            float s = avance * dureeVerserFoin;
            // des hanches (des yeux, le manche passait devant la vue)
            Vector3 hanches = tenue.position + Vector3.down * 0.45f + tenue.right * 0.1f, vers = butDuGeste - hanches;
            Vector3 tete = hanches + vers.normalized * Atteindre(Mathf.Min(allonge, Mathf.Max(0.5f, vers.magnitude - 0.27f)));   // (la charge juste au-dessus de l'endroit)
            sensDuGeste = Quaternion.LookRotation(vers.normalized);
            if (!fait && s >= Depart) Transferer();
            tete += Vector3.up * (0.035f * Mathf.Sin(Mathf.Clamp01((s - Depart - 0.04f) / 0.14f) * Mathf.PI * 2f));
            float retour = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Revient, dureeVerserFoin, s));
            float tour = 180f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.1f, 0.34f, s)) * (1f - retour), la = Mathf.SmoothStep(0f, 1f, s / 0.18f) * (1f - retour);
            transform.SetPositionAndRotation(Vector3.Lerp(tenue.TransformPoint(ReposPosition), tete, la),
                Quaternion.Slerp(tenue.rotation * ReposRotation, sensDuGeste * Quaternion.Euler(0f, 0f, tour), la));
        }
        Quaternion sensDuGeste;

        // Au-dessus de la caisse, du bac ou du sol, elle se retourne et revient.
        void GesteVider(Transform tenue)
        {
            if (!fait && avance >= 0.5f) Transferer();
            Vector3 oeil = tenue.position, sens = (butDuGeste - oeil).normalized;
            Vector3 tete = oeil + sens * Atteindre(Mathf.Min(allonge, Mathf.Max(0.8f, (butDuGeste - oeil).magnitude - 0.3f)));
            float la = Mathf.Sin(avance * Mathf.PI);
            la = la * la * (3f - 2f * la);
            float tour = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.25f, 0.5f, avance)) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.6f, 0.9f, avance)));
            transform.SetPositionAndRotation(Vector3.Lerp(tenue.TransformPoint(ReposPosition), tete, la),
                Quaternion.Slerp(tenue.rotation * ReposRotation, Quaternion.LookRotation(sens) * Quaternion.Euler(0f, 0f, 170f * tour), la));
        }

        // Le foin en vraie paille, versé dans le râtelier ou la botte : on le voit tomber (PailleEnMouvement).
        bool EnPaille => chargeFoin && chargeFoin.gameObject.activeSelf;
        bool versePaille;

        void CalmerLaVue()
        {
            if (finSecousse >= 0f && mains && mains.Joueur) mains.Joueur.SecousseCamera = Vector2.zero;
            finSecousse = -1f;
        }

        void Transferer()
        {
            fait = true;
            float volume = 0.9f;
            if (geste == Geste.Vider)
            {
                if (brouette) contenu.Retirer(brouette.Recevoir(contenu.nourriture, contenu.quantite, contenu.age));
                else if (bac) { contenu.Retirer(bac.Recevoir(contenu.nourriture, contenu.quantite)); volume = 0f; }   // (le bac fait son bruit)
                else if (botte || ratelier || melange)
                {
                    Vector3 dessus = butDuGeste + Vector3.down * 0.45f;
                    float chute = versePaille ? MouvementPaille.Temps(chargeFoin.transform.position.y - dessus.y) : 0f;
                    var retournee = sensDuGeste * Quaternion.Euler(0f, 0f, 180f) * (chargeFoin ? chargeFoin.transform.localRotation : Quaternion.identity);
                    float entre;
                    if (melange) entre = melange.Recevoir(contenu, versePaille ? chargeFoin : null, dessus, retournee);
                    else if (botte)
                    {
                        // (les brins se placent avant que la forme de la botte change)
                        if (versePaille && botte.PeutRemettre(contenu.nourriture)) PailleEnMouvement.Verser(ref pailleVersee, chargeFoin, dessus, retournee, botte.SurLeFoin, chute + MouvementPaille.Monte);
                        entre = botte.Remettre(contenu.nourriture, contenu.quantite, butDuGeste, chute);
                    }
                    else if (versePaille && ratelier.EnPaille) entre = ratelier.VerserFourchee(contenu, chargeFoin, dessus, retournee);
                    else entre = ratelier.Deposer(contenu.nourriture, contenu.quantite, contenu.age);
                    contenu.Retirer(entre);
                }
                else if (FumierPaturage.Jeter(contenu.nourriture, butDuGeste + Vector3.down * HauteurDuJet, contenu.quantite)) contenu.quantite = 0f;
            }
            else
            {
                if (geste == Geste.Piquer && botte)
                {
                    bool enPaille = chargeFoin && botte.Foin.EnPaille;
                    if (enPaille)
                    {
                        chargeFoin.gameObject.SetActive(true);
                        chargeFoin.transform.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * sensDuFoin;   // (jamais deux fois la même touffe)
                        chargeFoin.transform.localScale = Vector3.one * Mathf.Lerp(0.55f, 1.15f, Mathf.Min(botte.Quantite, botte.ParFourchee) / contenance);
                        chargeFoin.Montrer(1f, botte.Foin);
                    }
                    contenu.Ajouter(botte.Foin, botte.Prendre(butDuGeste, dureeForcer, dureeArracher), 0f, contenance);
                    if (enPaille) PailleEnMouvement.Ramasser(ref paillePrise, chargeFoin, botte);
                }
                else if (geste == Geste.Piquer && melange)
                {
                    if (melange.Reprendre(out float kilos) is Nourriture reprise && reprise) contenu.Ajouter(reprise, kilos, 0f, contenance);
                }
                else if (geste == Geste.Piquer && bac) contenu.Ajouter(bac.FicheCompost, bac.Prendre(contenance), 0f, contenance);
                else if (geste == Geste.Piquer && tas)
                {
                    var fumier = tas.Fumier;
                    contenu.Ajouter(fumier, tas.Retirer(contenu.QuantiteMax(fumier, contenance)), 0f, contenance);
                }
                else if (geste == Geste.Piquer) volume = 0.35f;
                if (secousse > 0f) finSecousse = Time.time + 0.16f;
            }
            if (volume > 0f) AudioSource.PlayClipAtPoint(FormeFumier.Bruit, butDuGeste, volume);
            MontrerCharge(geste == Geste.Piquer && botte);
        }

        float TailleFoin => Mathf.Lerp(0.55f, 1.15f, contenu.quantite / contenance);
        static readonly int IdCouleur = Shader.PropertyToID("_BaseColor");
        static readonly Color CouleurMelange = new Color(0.45f, 0.34f, 0.15f);
        MaterialPropertyBlock bloc;

        // Ce qu'il y a sur les dents, à sa couleur (fumier brun, compost noir) ; en retournant le mélange, la fourchée qu'elle soulève.
        // (enPrise : ses brins y arrivent encore, un par un)
        PailleEnMouvement paillePrise, pailleVersee;
        void MontrerCharge(bool enPrise = false)
        {
            if (!enPrise && paillePrise && paillePrise.gameObject.activeSelf) paillePrise.Arreter();
            if (!charge) return;
            bool retourne = Occupee && geste == Geste.Retourner && !retombe;
            if (retourne && melange && chargeFoin)
            {
                // la fourchée qu'elle soulève dans la mangeoire
                charge.gameObject.SetActive(false);
                chargeFoin.gameObject.SetActive(true);
                chargeFoin.transform.localScale = Vector3.one * 0.7f;
                chargeFoin.Montrer(1f, melange.Soulevee(butDuGeste));
                return;
            }
            bool foin = chargeFoin && !Vide && contenu.nourriture.EnPaille;
            if (chargeFoin) chargeFoin.gameObject.SetActive(foin);
            charge.gameObject.SetActive(!foin && (!Vide || retourne));
            if (foin)
            {
                chargeFoin.transform.localScale = Vector3.one * TailleFoin;
                chargeFoin.Montrer(1f, contenu.nourriture);
                return;
            }
            // (le foin est léger : une grosse touffe)
            charge.localScale = tailleCharge * (retourne ? 0.9f : Mathf.Lerp(0.6f, 1f, contenu.quantite / contenance) * (!Vide && !contenu.nourriture.PourLaTerre ? 1.5f : 1f));
            if (Vide && !retourne) return;
            bloc ??= new MaterialPropertyBlock();
            bloc.SetColor(IdCouleur, retourne ? CouleurMelange : contenu.nourriture.CouleurDebug);
            charge.GetComponent<Renderer>().SetPropertyBlock(bloc);
        }
    }
}
