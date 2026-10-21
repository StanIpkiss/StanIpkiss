using UnityEngine;

namespace Ranch
{
    // Mini-jeu du versement à l'abreuvoir : on tient le seau au bord du bac et
    // on règle sa hauteur et son inclinaison. L'eau ne sort que si le bord le
    // plus bas passe sous le niveau d'eau du seau ; plus on penche, plus le jet
    // est fort et va loin (mais l'eau ne fait que déborder : quelques m/s au plus). Le jet suit une vraie trajectoire en cloche : trop
    // faible il tombe devant le bac, trop fort il passe par-dessus. Seule l'eau
    // qui tombe dans le bac compte, le reste est perdu.
    [DefaultExecutionOrder(50)]
    public class Versement : PointEauMiniJeu
    {
        enum Impact { Bac, Bord, Sol }

        const float PasTrajectoire = 0.01f;

        [Header("Versement (repère : +Z = côté joueur, le bac est centré sur l'origine)")]
        [SerializeField] Abreuvoir abreuvoir;
        [SerializeField] LineRenderer jet;
        [Tooltip("Demi-largeur intérieure du bac (le long de Z du repère).")]
        [SerializeField] float demiLargeurInterieure = 0.4f;
        [Tooltip("Demi-largeur extérieure du bac, bords compris.")]
        [SerializeField] float demiLargeurExterieure = 0.5f;
        [SerializeField] float hauteurBords = 0.6f;
        [Tooltip("Hauteur d'eau (dans le seau) au-dessus du bord bas pour verser au maximum.")]
        [SerializeField] float chargeMax = 0.08f;
        [Tooltip("Unités d'eau par seconde au maximum.")]
        [SerializeField] float debitMax = 18f;
        [Tooltip("Multiplie la vitesse de sortie de l'eau (physique : racine(2 g × hauteur d'eau au-dessus du bord)).")]
        [SerializeField] float facteurVitesseJet = 1.6f;

        [Header("Ressenti du jet")]
        [Tooltip("Épaisseur au bord du seau (multipliée par la largeur du LineRenderer) ; le jet s'affine en tombant.")]
        [SerializeField] float epaisseurBord = 1.3f;
        [Tooltip("Le récipient tremble un peu pendant que l'eau sort (selon la force du jet).")]
        [SerializeField] float secousse = 0.4f;

        [Header("Abreuvoir siphoïde (on verse dans le trou en haut de la cuve)")]
        [Tooltip("Hauteur (repère) où s'arrête le jet une fois entré par l'ouverture. -1 : à la surface de l'eau de " +
                 "l'abreuvoir (bac ouvert). Siphoïde : juste sous le trou, l'eau disparaît dans la cuve.")]
        [SerializeField] float arriveeDansLeBac = -1f;
        [Tooltip("Le bouchon de la cuve (vide : pas de bouchon). Au début du geste, le joueur clique dessus pour l'ouvrir ; " +
                 "il se referme quand on repart.")]
        [SerializeField] BouchonAbreuvoir bouchon;
        [Tooltip("Distance (pixels, sur un écran de 1080 de haut) à laquelle un clic touche le bouchon.")]
        [SerializeField, Min(1f)] float rayonClicBouchon = 60f;

        // Pendant le geste du joueur : le bouchon est encore fermé, la souris sert à cliquer dessus (le seau attend).
        bool attendBouchon;

        readonly Vector3[] trajectoire = new Vector3[80];

        // Ce qu'a fait le jet à l'image précédente (l'employé corrige son geste d'après lui) : l'eau coule-t-elle, où
        // est-elle tombée, et à quel endroit le long de Z.
        bool coule;
        Impact dernierImpact;
        float arrivee, derniereForce;
        // La force de jet que vise l'employé : juste assez pour verser au débit maximal de l'abreuvoir (comme un joueur
        // qui penche franchement) ; baissée si le jet passe par-dessus le bac.
        float forceVoulue = -1f;

        // L'employé tient l'ouverture au-dessus de la moitié proche du bac, assez haut pour que le seau passe le bord.
        protected override float DistanceEmploye => demiLargeurInterieure * 0.3f + (recipient ? recipient.RayonOuverture : 0.1f);
        protected override float HauteurDepartEmploye => hauteurBords + (recipient ? recipient.HauteurTotale : 0.25f) + 0.08f;
        // Il se tient de son côté du bac (+Z), à bout de bras du seau.
        public override Vector3 PlaceDuGeste => Repere.TransformPoint(0f, 0f, DistanceEmploye + 0.65f);

        // Comme un joueur : il penche vite le seau jusqu'à ce que l'eau coule, puis encore jusqu'au plein débit, en
        // corrigeant d'après le jet : moins s'il passe par-dessus le bac (et il vise alors un jet un peu moins fort), plus
        // s'il tombe trop court ou faiblit (le seau se vide).
        protected override void PiloterEmploye()
        {
            if (forceVoulue < 0f) forceVoulue = Mathf.Clamp(abreuvoir.DebitEntree / Mathf.Max(debitMax, 0.01f) * 1.1f, 0.3f, 1f);
            distance = DistanceEmploye;
            hauteur = Mathf.MoveTowards(hauteur, HauteurDepartEmploye, 0.5f * Time.deltaTime);
            if (!coule) inclinaison += 120f * Time.deltaTime;
            else if (dernierImpact == Impact.Bac)
            {
                if (derniereForce < forceVoulue) inclinaison += 40f * Time.deltaTime;
            }
            else if (arrivee < 0f)
            {
                inclinaison -= 40f * Time.deltaTime;
                forceVoulue = Mathf.Max(0.2f, Mathf.Min(forceVoulue, derniereForce - 0.1f));
            }
            else inclinaison += 40f * Time.deltaTime;
        }

        // Un employé ouvre le bouchon pour verser, et le referme après.
        protected override void QuandEmployeCommence()
        {
            forceVoulue = -1f;
            if (bouchon) bouchon.Ouvrir();
        }

        protected override void QuandEmployeFinit()
        {
            if (bouchon) bouchon.Fermer();
        }

        void Start()
        {
            sonEau.clip = SonsEau.Ecoulement;
            sonEau.loop = true;
            sonEau.volume = 0f;
            sonEau.Play();
        }

        protected override string DecrireAvecRecipient(Recipient recipientDuJoueur, out bool peutAgir)
        {
            peutAgir = false;
            if (abreuvoir.EstPlein) return "Abreuvoir plein";
            string nom = recipientDuJoueur.Nom;
            if (recipientDuJoueur.EstVide) return $"{char.ToUpper(nom[0])}{nom.Substring(1)} est vide · {abreuvoir.Etat}";
            peutAgir = true;
            return $"Vider {nom} · {abreuvoir.Etat}";
        }

        protected override string DecrireSansRecipient() => abreuvoir ? abreuvoir.Etat : null;

        // ───── Le bouchon (abreuvoir siphoïde) : d'abord cliquer dessus, ensuite verser ─────

        protected override bool OutilALaSouris => !attendBouchon;

        protected override string TexteConsigne() =>
            attendBouchon ? "Clique sur le bouchon pour l'ouvrir    [E] Repartir" : base.TexteConsigne();

        protected override void Commencer()
        {
            attendBouchon = bouchon && !bouchon.Ouvert;
            mains.Consigne = TexteConsigne();
            if (!attendBouchon) return;
            bouchon.Souligner(true);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        // On repart : le bouchon se referme, la souris redevient le regard.
        protected override void Terminer()
        {
            base.Terminer();
            if (bouchon)
            {
                bouchon.Souligner(false);
                bouchon.Fermer();
            }
            if (attendBouchon) VerrouillerCurseur();
            attendBouchon = false;
        }

        static void VerrouillerCurseur()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        // Un clic près du bouchon (à l'écran) l'ouvre ; la souris reprend alors le seau.
        void CliquerBouchon()
        {
            var souris = UnityEngine.InputSystem.Mouse.current;
            if (!actif || !attendBouchon || souris == null || !souris.leftButton.wasPressedThisFrame) return;
            var vue = mains.CameraJoueur.GetComponent<Camera>();
            Vector3 ecran = vue.WorldToScreenPoint(bouchon.Centre);
            if (ecran.z <= 0f || Vector2.Distance(ecran, souris.position.ReadValue()) > rayonClicBouchon * Screen.height / 1080f) return;
            bouchon.Souligner(false);
            bouchon.Ouvrir();
            attendBouchon = false;
            VerrouillerCurseur();
            mains.Consigne = TexteConsigne();
        }

        protected override void FaireCoulerEau()
        {
            CliquerBouchon();
            float volumeCible = 0f;
            jet.positionCount = 0;
            coule = false;
            if (EnCours && recipient && !recipient.EstVide && !attendBouchon)
            {
                LireRecipient(out Vector2 ouverture, out Vector2 axe);
                Vector2 travers = new Vector2(axe.y, -axe.x);
                // Bord le plus bas de l'ouverture, et surface de l'eau telle qu'on la voit (à plat,
                // calculée par le seau) : l'eau sort quand elle dépasse ce bord.
                Vector2 bord = ouverture - travers * Mathf.Sign(Vector2.Dot(travers, Vector2.up)) * recipient.RayonOuverture;
                float niveau = Repere.InverseTransformPoint(new Vector3(Repere.position.x, recipient.NiveauEauMonde, Repere.position.z)).y;
                float charge = niveau - bord.y;
                if (axe.y <= 0f) charge = chargeMax;   // seau retourné : tout sort
                if (charge > 0f)
                {
                    float force = Mathf.Clamp01(charge / chargeMax);
                    // Pas plus vite que ce que l'abreuvoir accepte (son temps de remplissage).
                    float sortie = recipient.Vider(Mathf.Min(debitMax * force, abreuvoir.DebitEntree) * Time.deltaTime);
                    // L'eau déborde à la vitesse que lui donne la hauteur d'eau au-dessus du bord
                    // (Torricelli), vers l'extérieur ; seau tourné vers le bas, elle part vers le bas.
                    float vitesseSortie = Mathf.Sqrt(2f * Gravite * Mathf.Min(charge, chargeMax)) * facteurVitesseJet;
                    Vector2 direction = axe.y >= 0f ? new Vector2(Mathf.Sign(axe.x), 0f) : axe;
                    Vector2 vitesse = direction * vitesseSortie;
                    // Bonbonne : le jet part un peu plus haut, au niveau du bouchon.
                    var impact = TracerJet(bord + axe * recipient.RehausseVersement, vitesse, out int n);
                    jet.positionCount = n;
                    for (int i = 0; i < n; i++) jet.SetPosition(i, trajectoire[i]);
                    jet.widthMultiplier = 0.02f + 0.04f * force;
                    DessinerEpaisseur(jet, trajectoire, n, PasTrajectoire, vitesse, epaisseurBord);
                    recipient.Secouer(secousse * force);

                    Vector3 point = trajectoire[n - 1];
                    coule = true;
                    derniereForce = force;
                    dernierImpact = impact;
                    arrivee = Repere.InverseTransformPoint(point).z;
                    if (impact == Impact.Bac)
                    {
                        bool deborde = abreuvoir.Ajouter(sortie) < sortie - 0.0001f;
                        abreuvoir.Agiter(2.5f * force * Time.deltaTime);
                        Eclabousser(point, deborde ? 120f : 60f * force);
                        // Comme une bouteille qu'on remplit : plus le bac est plein, plus la note monte.
                        sonEau.pitch = Mathf.Lerp(0.8f, 1.45f, abreuvoir.Niveau);
                    }
                    else
                    {
                        Eclabousser(point, 100f * force);
                        sonEau.pitch = 0.7f;
                    }
                    volumeCible = 0.3f + 0.4f * force;
                }
            }
            sonEau.volume = Mathf.MoveTowards(sonEau.volume, volumeCible, Time.deltaTime * 4f);
        }

        // Trajectoire du jet depuis le bord du seau, arrêtée au premier obstacle :
        // la surface de l'eau du bac, le haut d'un bord du bac, ou le sol.
        Impact TracerJet(Vector2 depart, Vector2 vitesse, out int n)
        {
            float surface = arriveeDansLeBac >= 0f ? arriveeDansLeBac : abreuvoir.HauteurSurface - Repere.position.y;
            n = 0;
            trajectoire[n++] = VersMonde(depart);
            bool dansLeBac = false;
            Vector2 precedent = depart;
            for (int i = 1; i < trajectoire.Length; i++)
            {
                float t = i * PasTrajectoire;
                Vector2 p = depart + vitesse * t + new Vector2(0f, -0.5f * Gravite * t * t);

                // Passage à hauteur des bords : soit il entre dans le bac, soit il touche un bord.
                if (!dansLeBac && precedent.y > hauteurBords && p.y <= hauteurBords)
                {
                    float k = (precedent.y - hauteurBords) / (precedent.y - p.y);
                    float u = Mathf.Lerp(precedent.x, p.x, k);
                    if (Mathf.Abs(u) < demiLargeurInterieure) dansLeBac = true;
                    else if (Mathf.Abs(u) <= demiLargeurExterieure)
                    {
                        trajectoire[n++] = VersMonde(new Vector2(u, hauteurBords));
                        return Impact.Bord;
                    }
                }
                if (dansLeBac)
                {
                    // Dans le bac, l'eau descend le long des parois jusqu'à la surface.
                    p.x = Mathf.Clamp(p.x, -demiLargeurInterieure, demiLargeurInterieure);
                    if (p.y <= surface)
                    {
                        trajectoire[n++] = VersMonde(new Vector2(p.x, surface));
                        return Impact.Bac;
                    }
                }
                if (p.y <= 0f)
                {
                    trajectoire[n++] = VersMonde(new Vector2(p.x, 0f));
                    return Impact.Sol;
                }
                trajectoire[n++] = VersMonde(p);
                precedent = p;
                if (n == trajectoire.Length) break;
            }
            return dansLeBac ? Impact.Bac : Impact.Sol;
        }

    }
}
