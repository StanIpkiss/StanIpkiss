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
    //    remet dans la botte. Le foin ne se jette jamais par terre : rien de visé pour lui, il reste sur les dents.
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

        protected override void Awake()
        {
            base.Awake();
            toutes.Add(this);
            if (!charge) return;
            tailleCharge = charge.localScale;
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
            butDuGeste = but;
            avance = 0f;
            fait = redemande = retombe = false;
        }

        // ───── Le foin : de la grosse botte au râtelier ─────

        public bool PeutPrendre(SupportFoin s) => EnMain && !Occupee && Vide && s && s.PeutPrendre;

        public bool PeutRemettre(SupportFoin s) => EnMain && !Occupee && !Vide && s && s.PeutRemettre(contenu.nourriture);

        public bool PeutVider(Ratelier r) => EnMain && !Occupee && !Vide && r && !contenu.nourriture.PourLaTerre && r.Contenu.Accepte(contenu.nourriture)
                                             && r.Contenu.QuantiteMax(contenu.nourriture, r.CapacitePlace) > 0.5f;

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
            if (!Vide)
            {
                // la botte qu'on regarde : le foin s'y remet, et rien d'autre (surtout pas dans le râtelier d'à côté)
                if (support && !contenu.nourriture.PourLaTerre)
                {
                    if (!PeutRemettre(support)) return;
                    Commencer(Geste.Vider, null, null, null, support.PointDeLaBotte(impact.point) + Vector3.up * 0.45f);
                    botte = support;
                    return;
                }
                var b = Vise<Brouette>(touche, impact);
                var c = Vise<BacCompost>(touche, impact);
                var r = contenu.nourriture.PourLaTerre ? null : Vise<Ratelier>(touche, impact);
                if (PeutVider(b)) Vider(b);
                else if (PeutAgirSur(c)) AgirSur(c, impact.point);
                else if (PeutVider(r))
                {
                    Commencer(Geste.Vider, null, null, null, r.DessusDuFoin + Vector3.up * 0.45f);
                    ratelier = r;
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
                Commencer(Geste.Piquer, null, null, null, support.PointDeLaBotte(impact.point));
                botte = support;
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

            avance += Time.deltaTime / (geste == Geste.Vider ? dureeVider : geste == Geste.Retourner ? dureeRetourner : dureePiquer + dureeLever);
            if (avance >= 1f)
            {
                avance = -1f;
                MontrerCharge();
                PlacerEnMain();
                if (redemande && Vide && PeutUtiliser()) Piquer();   // (chargée : un double clic ne jette pas ce qu'on vient de prendre)
                redemande = false;
                return;
            }
            if (geste == Geste.Vider) GesteVider(tenue);
            else if (geste == Geste.Retourner) GesteRetourner(tenue);
            else GestePiquer(tenue);
        }

        // Des hanches vers le but : où va la tête, et dans quel sens.
        void VersLeBut(Transform tenue, out Vector3 tete, out Quaternion vise)
        {
            Vector3 hanches = tenue.position + Vector3.down * 0.45f + tenue.right * 0.1f;
            Vector3 ecart = butDuGeste - hanches, sens = ecart.normalized;
            tete = hanches + sens * Mathf.Clamp(ecart.magnitude - 0.35f, 0.75f, allonge);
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

        // Au-dessus de la caisse, du bac ou du sol, elle se retourne et revient.
        void GesteVider(Transform tenue)
        {
            if (!fait && avance >= 0.5f) Transferer();
            Vector3 oeil = tenue.position, sens = (butDuGeste - oeil).normalized;
            Vector3 tete = oeil + sens * Mathf.Min(allonge, Mathf.Max(0.8f, (butDuGeste - oeil).magnitude - 0.3f));
            float la = Mathf.Sin(avance * Mathf.PI);
            la = la * la * (3f - 2f * la);
            float tour = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.25f, 0.5f, avance)) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.6f, 0.9f, avance)));
            transform.SetPositionAndRotation(Vector3.Lerp(tenue.TransformPoint(ReposPosition), tete, la),
                Quaternion.Slerp(tenue.rotation * ReposRotation, Quaternion.LookRotation(sens) * Quaternion.Euler(0f, 0f, 170f * tour), la));
        }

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
                else if (botte) contenu.Retirer(botte.Remettre(contenu.nourriture, contenu.quantite, butDuGeste));
                else if (ratelier) contenu.Retirer(ratelier.Deposer(contenu.nourriture, contenu.quantite, contenu.age));
                else if (FumierPaturage.Jeter(contenu.nourriture, butDuGeste + Vector3.down * HauteurDuJet, contenu.quantite)) contenu.quantite = 0f;
            }
            else
            {
                if (geste == Geste.Piquer && botte) contenu.Ajouter(botte.Foin, botte.Prendre(butDuGeste), 0f, contenance);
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
            MontrerCharge();
        }

        static readonly int IdCouleur = Shader.PropertyToID("_BaseColor");
        static readonly Color CouleurMelange = new Color(0.45f, 0.34f, 0.15f);
        MaterialPropertyBlock bloc;

        // Ce qu'il y a sur les dents, à sa couleur (fumier brun, compost noir) ; en retournant le mélange, la fourchée qu'elle soulève.
        void MontrerCharge()
        {
            if (!charge) return;
            bool melange = Occupee && geste == Geste.Retourner && !retombe;
            bool foin = chargeFoin && !Vide && contenu.nourriture.type == TypeNourriture.Foin;
            if (chargeFoin) chargeFoin.gameObject.SetActive(foin);
            charge.gameObject.SetActive(!foin && (!Vide || melange));
            if (foin)
            {
                chargeFoin.transform.localScale = Vector3.one * Mathf.Lerp(0.55f, 1.15f, contenu.quantite / contenance);
                chargeFoin.Montrer(1f, contenu.nourriture);
                return;
            }
            // (le foin est léger : une grosse touffe)
            charge.localScale = tailleCharge * (melange ? 0.9f : Mathf.Lerp(0.6f, 1f, contenu.quantite / contenance) * (!Vide && !contenu.nourriture.PourLaTerre ? 1.5f : 1f));
            if (Vide && !melange) return;
            bloc ??= new MaterialPropertyBlock();
            bloc.SetColor(IdCouleur, melange ? CouleurMelange : contenu.nourriture.CouleurDebug);
            charge.GetComponent<Renderer>().SetPropertyBlock(bloc);
        }
    }
}
