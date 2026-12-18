using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Ranch
{
    // UN COMMERCE QUE LE JOUEUR PEUT POSSÉDER (2026-11-29, prototype « Acheter un commerce », Docs/CommercesPossedes.md ; la boucle validée
    // avec Benjamin : Gagner → Posséder → Défendre, ClansMecaniques.md). Ce prototype : seulement l'ACHAT.
    //  - une pancarte « À VENDRE » sur la façade (PancarteCommerce) : on la lit comme toutes les pancartes ; la fiche dit le prix, ce qu'il
    //    rapporte par semaine, le clan du quartier, et le prix pour LUI selon son respect chez les Fox (ce sont eux qui vendent) ;
    //  - un AGENT DES FOX attend devant (un vrai PNJ, son dialogue) : « Je le prends » (action « acheter_commerce », grisée s'il n'a pas
    //    assez) → le joueur TRACE SA SIGNATURE à la souris (SignatureContrat) → l'argent est pris → une courte scène : le tampon de l'agent,
    //    puis la caméra sur la FAÇADE : l'enseigne prend son nom, un son, la renommée monte → la caisse (CaisseCommerce) se met à recevoir
    //    la recette ;
    //  - sauvé : acheté ou non, et ce qu'il y a dans la caisse (Sauvegarde.Partie.commerces).
    // Pas encore (prochaines étapes) : la poignée de main et les clés en main, les attaques, les gardes, la renommée qui bloque l'achat.
    public partial class CommerceAVendre : MonoBehaviour
    {
        [Header("Le commerce")]
        [Tooltip("Son nom (enseigne, fiche, dialogue de l'agent). Sert aussi d'identifiant dans la sauvegarde : unique dans la scène.")]
        public string nomCommerce = "Garage";
        [Tooltip("Son prix de base ($), avant le respect chez les Fox (prix FICTIF : les vrais viendront du tableau Google).")]
        [Min(1)] public int prixDeBase = 6000;
        [Tooltip("Ce qu'il rapporte par semaine ($), versé petit à petit dans sa caisse pendant la journée (FICTIF).")]
        [Min(0)] public int recetteParSemaine = 400;
        [Tooltip("Le clan du quartier où il est (écrit sur la fiche ; plus tard : qui l'attaque).")]
        public Clan clanDuQuartier = Clan.Hill;
        [Tooltip("La renommée gagnée à l'achat (0 à 100).")]
        [Min(0f)] public float renommeeAchat = 5f;
        [Tooltip("Un LOCAL VIDE (2026-11-29, choix B) : il ne rapporte rien tant que le joueur n'a pas choisi ce qu'il devient (liste « Types " +
                 "Commerce » de ReglagesRanch) ; le type choisi donne sa recette et le nom de l'enseigne.")]
        public bool localVide;
        [Tooltip("La renommée gagnée en ouvrant un commerce dans un local vide.")]
        [Min(0f)] public float renommeeOuverture = 3f;
        [Tooltip("(2026-12-02, prototype du marché de la viande) Une boutique TENUE PAR LE CLAN du quartier (la boucherie des Hill) : pas à " +
                 "vendre, ses clients viennent quand même (sans employé du joueur ni caisse) ; ce qu'elle vend : CommerceAVendre.VenteEnStock.")]
        public bool tenuParLeClan;
        [Tooltip("(2026-12-11) Les clients des commerces (ReglagesRanch.clientsCommerce) viennent faire la recette. Décoché : ce commerce a ses " +
                 "propres clients (la boucherie du prototype économique : l'habitant, BoucherieIndependante) ; sa fiche ne promet pas de recette.")]
        public bool clientsAutomatiques = true;

        [Header("Le personnel")]
        [Tooltip("Le COMMERÇANT d'origine (2026-11-29, validé : un commerce racheté garde son commerçant, qui travaille pour le joueur). Sans " +
                 "employé, le commerce ne rapporte rien (un local vide : on recrute au PC de la boutique).")]
        [SerializeField] Transform commercant;
        [Tooltip("Le salaire par semaine du commerçant d'origine ($, FICTIF) : il s'accumule jour après jour ; le joueur le paie au PC de la boutique.")]
        [Min(0)] public int salaireParSemaine = 150;
        [Tooltip("Le nombre d'employés au plus (2026-11-29, Benjamin : « 2 employés maximum pour le proto, il faut rester simple »).")]
        [Min(1)] public int employesMax = 2;
        [Tooltip("Ce que rapporte en plus le 2e employé (part de la recette, multipliée par sa qualité) : 0,5 = +50 %.")]
        [Range(0f, 1f)] public float partDeuxiemeEmploye = 0.5f;
        [Tooltip("Où se tient le commerçant (derrière le comptoir) : un candidat embauché y va ; le 2e se met 1,3 m à côté. Vide : derrière la caisse.")]
        [SerializeField] Transform posteCommercant;
        [Tooltip("D'où arrive un candidat embauché (au bout de la rue). Vide : 28 m le long de la façade.")]
        [SerializeField] Transform arriveeCandidat;
        [Tooltip("(Carte principale) La porte : un repère dehors sur le trottoir et un dedans ; ceux qui entrent ou sortent passent par elle. Vides : en ligne droite (l'essai).")]
        [SerializeField] Transform porteDehors;
        [SerializeField] Transform porteDedans;

        // Ce point est-il dedans (du côté de la porte du dedans, par rapport au mur de façade) ? Sans repères : non.
        public bool Dedans(Vector3 p)
        {
            if (!porteDehors || !porteDedans) return false;
            Vector3 n = porteDedans.position - porteDehors.position;
            return Vector3.Dot(p - (porteDedans.position + porteDehors.position) * 0.5f, n) > 0f;
        }

        // Le chemin de « depuis » à « but » : par la porte s'il faut entrer ou sortir ; sinon (ou sans repères : l'essai) tout droit.
        public Vector3[] Chemin(Vector3 depuis, Vector3 but)
        {
            if (!porteDehors || !porteDedans) return new[] { but };
            bool a = Dedans(depuis), b = Dedans(but);
            if (a == b) return new[] { but };
            return a ? new[] { porteDedans.position, porteDehors.position, but } : new[] { porteDehors.position, porteDedans.position, but };
        }

        [Header("Sur place")]
        [Tooltip("L'enseigne de la façade (texte) : son nom y est écrit à l'achat.")]
        [SerializeField] TMP_Text enseigne;
        [Tooltip("L'enseigne une fois acheté : {0} = le nom du commerce (en majuscules), {1} = le nom du joueur (en majuscules).")]
        [SerializeField] string enseigneAchetee = "{0} {1}";
        [Tooltip("La pancarte « À VENDRE » (cachée une fois acheté).")]
        [SerializeField] GameObject pancarteAVendre;
        [Tooltip("La caisse du commerce.")]
        [SerializeField] CaisseCommerce caisse;
        [Tooltip("L'agent des Fox qui le vend (son dialogue propose l'achat).")]
        [SerializeField] Transform agent;
        [Tooltip("D'où la caméra regarde la façade au moment où l'enseigne change (vide : 9 m devant elle).")]
        [SerializeField] Transform vueFacade;
        [Tooltip("Où l'agent s'en va une fois le commerce vendu (vide : 26 m plus loin le long de la façade). Arrivé là, hors de la vue du joueur, il n'est plus là.")]
        [SerializeField] Transform departAgent;

        [Header("La scène de l'achat")]
        [Tooltip("Secondes sur la façade, l'enseigne changée.")]
        [Min(0.5f)] public float dureeFacade = 3.2f;
        [Tooltip("Secondes du vol de la caméra jusqu'à la façade (et retour).")]
        [Min(0.1f)] public float dureeVol = 1.1f;
        [SerializeField] SonInterface sonTampon = new SonInterface();
        [SerializeField] SonInterface sonVictoire = new SonInterface();

        public bool Achete { get; private set; }
        // Ce que le local vide est devenu (nom d'un TypeCommerce) ; vide : rien encore (ou ce n'est pas un local vide).
        public string Amenagement { get; private set; }
        public TypeCommerce Type => localVide && R ? R.TrouverTypeCommerce(Amenagement) : null;
        // Un local vide acheté, pas encore aménagé : le joueur choisit ce qu'il devient.
        public bool AAmenager => Achete && localVide && Type == null;
        // (le personnel : son équipe, ses salaires, l'embauche : CommerceAVendre.Personnel.cs)
        public CaisseCommerce Caisse => caisse;
        public Transform Agent => agent;
        // Vrai pendant la signature et la scène qui suit (le dialogue ne repropose pas l'achat).
        public bool AchatEnCours { get; private set; }

        public static readonly List<CommerceAVendre> Tous = new List<CommerceAVendre>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() => Tous.Clear();

        void Awake() { if (!Tous.Contains(this)) Tous.Add(this); }
        void OnDestroy() => Tous.Remove(this);

        // (audit 2026-12-02) la scène de l'enseigne prend la main du joueur (HUD caché, regard arrêté) : interrompue (commerce désactivé,
        // changement de scène), elle la rend quand même — InterfaceJeu.Masquer est un compteur, le HUD restait caché
        Mains mainsPrises;
        bool mainPrise;
        void PrendreLaMain(Mains mains)
        {
            if (mainPrise || !mains) return;
            mainPrise = true;
            mainsPrises = mains;
            mains.MiniJeuEnCours = true;
            if (mains.Joueur) mains.Joueur.RegardBloque = true;
            InterfaceJeu.Masquer(true);
        }
        void RendreLaMain()
        {
            if (!mainPrise) return;
            mainPrise = false;
            InterfaceJeu.Masquer(false);   // (même si le joueur n'existe plus : le compteur du HUD redescend)
            if (mainsPrises)
            {
                mainsPrises.MiniJeuEnCours = false;
                if (mainsPrises.Joueur) mainsPrises.Joueur.RegardBloque = false;
            }
            mainsPrises = null;
        }
        void OnDisable() => RendreLaMain();

        static ReglagesRanch R => ReglagesRanch.Charges;

        // Le prix pour ce joueur : ce sont les Fox qui vendent, leur prix suit son respect chez eux (le même calcul que leurs terrains).
        // UN LOCAL VIDE : UN SEUL PRIX (2026-12-01, Benjamin : « on ne paye plus un local avec un prix plus un autre prix avec ce qu'on veut
        // en faire ; quand on s'adresse à l'agent des Fox, il y a direct le menu où on choisit ce qu'on veut faire de notre local ; un seul
        // prix, sinon ça revient trop cher ») : le prix d'un local vide est celui de ce qu'il devient (TypeCommerce.prix, le local compris),
        // selon le respect chez les Fox ; « Prix » d'un local vide : le moins cher (« à partir de »).
        public int Prix(Component joueur)
        {
            if (localVide && R && R.typesCommerce != null && R.typesCommerce.Length > 0)
            {
                int moins = int.MaxValue;
                foreach (var t in R.typesCommerce) if (t != null) moins = Mathf.Min(moins, PrixDe(t, joueur));
                if (moins < int.MaxValue) return moins;
            }
            return PrixFox(prixDeBase, joueur);
        }

        // Le prix d'un local vide qui devient ce type (le local compris), pour ce joueur.
        public int PrixDe(TypeCommerce t, Component joueur) => t == null ? Prix(joueur) : PrixFox(t.coutInstallation, joueur);

        static int PrixFox(int base_, Component joueur)
        {
            float respect = StatutSocial.ValeurDe(joueur, Clan.Fox);
            return R ? R.PrixTerrainFox(base_, respect) : base_;
        }

        public bool PeutAcheter(Component joueur) => !Achete && !AchatEnCours && Argent.Solde >= Prix(joueur);
        public bool PeutAcheter(TypeCommerce t, Component joueur) => !Achete && !AchatEnCours && t != null && Argent.Solde >= PrixDe(t, joueur);

        static bool Meme(Transform pnj, Transform t) => t && (pnj == t || pnj.IsChildOf(t) || t.IsChildOf(pnj));

        // Le commerce dont un PNJ est l'agent ou le commerçant (le dialogue), sinon le plus proche de lui (à 25 m au plus).
        public static CommerceAVendre DeAgent(Transform pnj)
        {
            if (!pnj) return null;
            CommerceAVendre proche = null;
            float d2 = 25f * 25f;
            foreach (var c in Tous)
            {
                if (!c) continue;
                if (Meme(pnj, c.agent) || c.EmployeDe(pnj) != null) return c;
                float d = (c.transform.position - pnj.position).sqrMagnitude;
                if (d < d2) { d2 = d; proche = c; }
            }
            return proche;
        }

        public static CommerceAVendre ParNom(string nom)
        {
            foreach (var c in Tous) if (c && c.nomCommerce == nom) return c;
            return null;
        }

        // LE NOM QUE LE JOUEUR VOIT (2026-12-02, Benjamin : « ne mets pas des noms comme Barber : il faut que le joueur comprenne qu'il peut
        // LOUER DES LOCAUX » ; choisi : juste le nom, l'achat ne change pas) : un local vide pas encore à lui, « Local à louer » (jamais le nom
        // de l'ancienne enseigne) ; à lui, ce qu'il en a fait (« Bar »), ou « Ton local » s'il n'a rien choisi ; un commerce qui a déjà son
        // commerçant (l'essai du garage) garde son nom. En français : traduit à l'affichage.
        public string NomAffiche => !localVide ? nomCommerce : !Achete ? "Local à louer" : Type != null ? Type.nom : "Ton local";

        // La pancarte de la façade d'un local vide dit « À LOUER » (le texte posé dans la scène, « À VENDRE », est remplacé au lancement).
        void Start()
        {
            if (!localVide || !pancarteAVendre) return;
            foreach (var t in pancarteAVendre.GetComponentsInChildren<TMP_Text>(true))
                if (t.text == "À VENDRE") t.text = Langue.T("À LOUER");
        }

        // La fiche de la pancarte (en français : traduite à l'affichage).
        public string Fiche(Component joueur)
        {
            int prix = Prix(joueur);
            string ligneRespect = prix == prixDeBase ? "" :
                prix < prixDeBase ? $"\nPour toi : {Dette.Montant(prix)} $ (les Fox t'apprécient)" : $"\nPour toi : {Dette.Montant(prix)} $ (les Fox te voient mal)";
            string rapporte = localVide ? "Local vide : à toi de choisir ce qu'il devient"
                : !clientsAutomatiques ? $"Salaire du commerçant : {Dette.Montant(salaireParSemaine)} $ par semaine"   // (ce qu'il rapporte : ce qu'on voit dans la boutique)
                : $"Rapporte : {Dette.Montant(recetteParSemaine)} $ par semaine\nSalaire du commerçant : {Dette.Montant(salaireParSemaine)} $ par semaine";
            // (2026-12-11) un commerce indépendant : pas de ligne « Quartier » vide
            string quartier = clanDuQuartier == Clan.Aucun ? "" : $"\nQuartier : {Clans.Nom(clanDuQuartier)}";
            // un local vide : son prix dépend de ce qu'il devient (2026-12-01 : un seul prix) : « à partir de » le moins cher, pour lui
            if (localVide)
                return $"<b>À LOUER</b>\n<size=24>Local à louer</size>\n\nPrix : à partir de {Dette.Montant(prix)} $\n"
                       + $"{rapporte}{quartier}\n\nPar l'agence des Fox";
            return $"<b>À VENDRE</b>\n<size=24>{nomCommerce}</size>\n\nPrix : {Dette.Montant(prixDeBase)} ${ligneRespect}\n"
                   + $"{rapporte}{quartier}\n\nVendu par l'agence des Fox";
        }

        // ───── L'achat ─────

        // « Je le prends » (le dialogue de l'agent) : la signature, puis l'argent, puis la scène.
        // (2026-12-01) un local vide s'achète AVEC ce qu'il devient (le choix « Que devient ce local ? » ouvert par l'agent) : un seul prix
        TypeCommerce typeAchete;
        int PrixAchat(Mains mains) => typeAchete != null ? PrixDe(typeAchete, mains) : Prix(mains);

        public void LancerAchat(Mains mains, TypeCommerce type = null)
        {
            if (!mains || Achete || AchatEnCours) return;
            AchatEnCours = true;
            typeAchete = localVide ? type : null;
            // (2026-12-02 : jamais le nom de l'ancienne enseigne) « Bar · Local à louer »
            string quoi = typeAchete != null ? $"{Langue.T(typeAchete.nom)} · {Langue.T(NomAffiche)}" : Langue.T(NomAffiche);
            Noter($"le joueur dit « Je le prends »{(typeAchete != null ? $" ({typeAchete.nom}, {PrixAchat(mains)} $)" : "")} : signature");
            SignatureContrat.Ouvrir(mains, quoi, PrixAchat(mains), () => StartCoroutine(ApresSignature(mains)), () =>
            {
                AchatEnCours = false;
                typeAchete = null;
                Noter("signature abandonnée : rien n'est acheté");
            });
        }

        IEnumerator ApresSignature(Mains mains)
        {
            int prix = PrixAchat(mains);
            if (!Argent.Depenser(prix))
            {
                AchatEnCours = false;
                SonsInterface.Sons.commun.refus.Jouer();
                Noter("pas assez d'argent au moment de payer : rien n'est acheté");
                yield break;
            }
            PlaytestTracker.NoterAchat(nomCommerce, 1, prix);
            Noter($"signé et payé : {prix} $");
            PrendreLaMain(mains);

            // le tampon de l'agent (il se tourne vers le joueur)
            if (agent)
            {
                var vers = Vector3.ProjectOnPlane(mains.transform.position - agent.position, Vector3.up);
                if (vers.sqrMagnitude > 0.01f) agent.rotation = Quaternion.LookRotation(vers);
            }
            yield return new WaitForSeconds(0.35f);
            sonTampon.JouerOu(SonsInterface.Sons.commun.clic);
            yield return new WaitForSeconds(0.7f);

            // la caméra vole jusqu'à la façade
            var camera = mains.CameraJoueur;
            var parent = camera.parent;
            Vector3 positionLocale = camera.localPosition;
            Quaternion rotationLocale = camera.localRotation;
            camera.SetParent(null, true);
            Vector3 depart = camera.position;
            Quaternion departRot = camera.rotation;
            Pose(out var cible, out var cibleRot);
            yield return Voler(camera, depart, departRot, cible, cibleRot);

            // l'enseigne change : SON nom
            Achete = true;
            AchatEnCours = false;
            if (typeAchete != null) { Amenagement = typeAchete.nom; typeAchete = null; }   // (un local vide : il devient tout de suite ce qu'il a choisi)
            if (pancarteAVendre) pancarteAVendre.SetActive(false);
            EcrireEnseigne(mains);
            if (enseigne) StartCoroutine(Sauter(enseigne.transform));
            if (sonVictoire.clip) sonVictoire.Jouer(); else MenuBoucher.JouerSonVente();
            if (renommeeAchat > 0f) Renommee.Changer(mains, renommeeAchat);
            if (localVide && Type != null && renommeeOuverture > 0f) Renommee.Changer(mains, renommeeOuverture);
            if (caisse && !AAmenager) caisse.Ouvrir(this);   // (un local pas encore aménagé : la caisse ouvre avec son commerce)
            mains.Inventaire.Annoncer(localVide && Type != null ? $"{Langue.T(Type.nom)} : il est à toi" : $"{nomCommerce} : il est à toi");
            Noter($"l'enseigne affiche « {(enseigne ? enseigne.text : "?")} » ; renommée +{renommeeAchat:0}");
            yield return new WaitForSeconds(dureeFacade);

            // retour
            yield return Voler(camera, cible, cibleRot, depart, departRot);
            camera.SetParent(parent, true);
            camera.localPosition = positionLocale;
            camera.localRotation = rotationLocale;
            RendreLaMain();
            Noter("fin de la scène : le joueur reprend la main");
            // (2026-11-29, Benjamin : « la personne à qui j'achète, il faudrait qu'elle s'en aille une fois acheté ») : l'agent s'en va à pied
            if (!agent) yield break;
            // un local vide : l'agent reste et vient lui demander ce qu'il en fait (son dialogue : local_a_amenager → choisir_amenagement) ;
            // il partira une fois le commerce ouvert (Amenager)
            if (AAmenager)   // (une ancienne partie : un local acheté sans rien choisir)
            {
                yield return new WaitForSeconds(0.4f);
                var vendeur = agent.GetComponentInChildren<VendeurMenu>();
                if (vendeur && mains) vendeur.Aborder(mains);
                Noter("l'agent demande ce que devient le local");
                yield break;
            }
            StartCoroutine(AgentPart());
        }

        // L'agent descend le trottoir et s'en va ; il n'est plus là seulement une fois loin et hors de la vue du joueur (un PNJ ne disparaît
        // jamais sous ses yeux).
        IEnumerator AgentPart()
        {
            var corps = CorpsPnj.De(agent);
            if (!corps) yield break;
            Vector3 but = departAgent ? departAgent.position : agent.position - transform.right * 26f;
            yield return new WaitForSeconds(0.6f);
            corps.AllerA(but);
            Noter($"l'agent s'en va vers ({but.x:0}, {but.z:0})");
            for (float limite = Time.time + 60f; agent && agent.gameObject.activeInHierarchy && Time.time < limite; )
            {
                if (corps.Arrive && !VuParLeJoueur(agent.position)) break;
                yield return new WaitForSeconds(0.25f);
            }
            while (agent && agent.gameObject.activeInHierarchy && VuParLeJoueur(agent.position)) yield return new WaitForSeconds(0.25f);
            if (agent && agent.gameObject.activeInHierarchy)
            {
                agent.gameObject.SetActive(false);
                Noter("l'agent est parti (hors de vue)");
            }
        }

        // Le joueur le voit : à moins de 12 m, ou dans son champ de vision (60° de chaque côté) à moins de 60 m.
        static bool VuParLeJoueur(Vector3 p)
        {
            var cam = Camera.main;
            if (!cam) return false;
            Vector3 vers = p - cam.transform.position;
            if (vers.magnitude < 12f) return true;
            return vers.magnitude < 60f && Vector3.Angle(cam.transform.forward, vers) < 60f;
        }

        void Pose(out Vector3 position, out Quaternion rotation)
        {
            if (vueFacade) { position = vueFacade.position; rotation = vueFacade.rotation; return; }
            var vise = enseigne ? enseigne.transform.position : transform.position + Vector3.up * 3f;
            var devant = enseigne ? -enseigne.transform.forward : transform.forward;
            devant = Vector3.ProjectOnPlane(devant, Vector3.up).normalized;
            if (devant.sqrMagnitude < 0.01f) devant = transform.forward;
            position = vise + devant * 9f + Vector3.down * 1.2f;
            rotation = Quaternion.LookRotation(vise - position);
        }

        IEnumerator Voler(Transform camera, Vector3 a, Quaternion ra, Vector3 b, Quaternion rb)
        {
            for (float t = 0f; t < 1f; t += Time.deltaTime / dureeVol)
            {
                float s = Mathf.SmoothStep(0f, 1f, t);
                camera.SetPositionAndRotation(Vector3.Lerp(a, b, s), Quaternion.Slerp(ra, rb, s));
                yield return null;
            }
            camera.SetPositionAndRotation(b, rb);
        }

        static IEnumerator Sauter(Transform t)
        {
            Vector3 echelle = t.localScale;
            for (float k = 0f; k < 1f; k += Time.deltaTime / 0.45f)
            {
                t.localScale = echelle * (1f + Mathf.Sin(k * Mathf.PI) * 0.18f);
                yield return null;
            }
            t.localScale = echelle;
        }

        void EcrireEnseigne(Component joueur)
        {
            if (!enseigne) return;
            string nomJoueur = IdentiteJoueur.NomDe(joueur);
            string famille = string.IsNullOrEmpty(nomJoueur) ? "" : nomJoueur.Trim();
            int espace = famille.LastIndexOf(' ');
            if (espace >= 0) famille = famille.Substring(espace + 1);   // « GARAGE MORGAN » : le nom de famille
            // un local vide : son nom seul tant qu'il est vide, puis « BAR MORGAN » quand il est aménagé
            string quoi = localVide ? (Type != null ? Langue.T(Type.nom) : "") : Langue.T(nomCommerce);
            enseigne.text = string.Format(enseigneAchetee, quoi.ToUpperInvariant(), famille.ToUpperInvariant()).Trim();
        }

        // ───── Aménager un local vide (2026-11-29, choix B) : ChoixAmenagement appelle ceci ─────

        public bool PeutAmenager(TypeCommerce t) => AAmenager && t != null && Argent.Solde >= t.coutInstallation;

        public void Amenager(TypeCommerce t, Mains mains)
        {
            if (!AAmenager || t == null) return;
            if (!Argent.Depenser(t.coutInstallation)) { SonsInterface.Sons.commun.refus.Jouer(); return; }
            PlaytestTracker.NoterAchat($"{nomCommerce} : {t.nom}", 1, t.coutInstallation);
            Amenagement = t.nom;
            EcrireEnseigne(mains);
            if (enseigne) StartCoroutine(Sauter(enseigne.transform));
            if (sonVictoire.clip) sonVictoire.Jouer(); else MenuBoucher.JouerSonVente();
            if (renommeeOuverture > 0f) Renommee.Changer(mains, renommeeOuverture);
            if (caisse) caisse.Ouvrir(this);
            if (mains) mains.Inventaire.Annoncer($"{Langue.T(t.nom)} : ouvert");
            Noter($"aménagé en « {t.nom} » ({t.coutInstallation} $ ; rapporte {t.recetteParSemaine} $ par semaine) ; enseigne « {(enseigne ? enseigne.text : "?")} »");
            // son travail est fait : l'agent s'en va
            if (agent && agent.gameObject.activeInHierarchy) StartCoroutine(AgentPart());
        }

        // ───── Sauvegarde (Sauvegarde.Partie.commerces) ─────

        public void Restaurer(bool achete, float argentEnCaisse, string amenagement = null)
        {
            Achete = achete;
            AchatEnCours = false;
            Amenagement = string.IsNullOrEmpty(amenagement) ? null : amenagement;
            if (!achete) return;
            if (pancarteAVendre) pancarteAVendre.SetActive(false);
            if (agent) agent.gameObject.SetActive(AAmenager);   // vendu : l'agent était parti (un local pas encore aménagé : il attend encore)
            EcrireEnseigne(FindAnyObjectByType<Mains>());
            if (caisse && !AAmenager) { caisse.Ouvrir(this); caisse.Restaurer(argentEnCaisse); }
        }

        // ───── Mesure (Logs/Tests/achat_commerce.txt, l'essai) ─────
        public static event System.Action<string> Evenement;
        public void Noter(string quoi) => Evenement?.Invoke($"« {nomCommerce} » : {quoi}");

#if UNITY_EDITOR
        // Essai (clic droit sur le composant, en Play) : remet le commerce à vendre (sans rendre l'argent).
        [ContextMenu("Essai : remettre à vendre")]
        void EssaiRemettre()
        {
            Achete = false;
            AchatEnCours = false;
            Amenagement = null;
            if (enseigne) enseigne.text = localVide ? "" : Langue.T(nomCommerce).ToUpperInvariant();
            if (pancarteAVendre) pancarteAVendre.SetActive(true);
            if (caisse) caisse.Fermer();
            if (agent && !agent.gameObject.activeSelf)
            {
                agent.gameObject.SetActive(true);
                CorpsPnj.De(agent)?.Teleporter(transform.position - transform.forward * 1.4f - transform.right * 2.6f, -transform.forward);
            }
        }
#endif
    }
}
