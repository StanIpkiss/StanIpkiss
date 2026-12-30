using UnityEngine;
using UnityEngine.InputSystem;

namespace Ranch
{
    // Ce que le joueur vise au centre de l'écran : propose [E] sur les objets
    // interactifs et affiche la fiche d'un bœuf simplement en le regardant.
    public class Interaction : MonoBehaviour
    {
        [SerializeField] Joueur joueur;
        [SerializeField] Camera cameraJoueur;
        [SerializeField] Mains mains;
        [SerializeField] InterfaceJeu interfaceJeu;
        [SerializeField] ReglagesRanch reglages;
        [Tooltip("Pose des véhicules, terrains, abreuvoirs et râteliers tenus en main.")]
        [SerializeField] PoseObjets pose;
        [SerializeField] Key toucheInteraction = Key.E;
        [Tooltip("Distance max pour utiliser un objet avec [E].")]
        [SerializeField] float porteeInteraction = 3f;

        // ───── LA RÈGLE (2026-12-16, Benjamin : « je ne peux pas mettre le tas avec E, seulement avec clic gauche ; quand je veux prendre la
        // brouette, le menu d'interaction s'ouvre et marque prendre la brouette ; cette règle est pour tous les objets ») ─────
        //  - CLIC GAUCHE : utiliser ce qu'on tient (verser le seau, remplir la mangeoire, vider la brouette, poser un abreuvoir…) ;
        //  - [E] : le monde. Sur un objet à prendre, la colonne s'ouvre avec son nom (« Prendre la brouette »), [E] encore le prend.

        // L'image où un clic a servi à ce qu'on tient : il ne donne pas en plus un coup de poing (PoingsJoueur).
        public static int ImageClic { get; private set; } = -1;

        // Le clic gauche de cette image, s'il est pour ce qu'on tient (pas pour un menu ni un dialogue).
        bool ClicObjet(bool tenu = false)
        {
            var souris = Mouse.current;
            if (souris == null || Cursor.lockState != CursorLockMode.Locked || mains.MenuOuvert || DialoguePnj.DialogueBloquant) return false;
            if (tenu) return souris.leftButton.isPressed;
            if (!souris.leftButton.wasPressedThisFrame) return false;
            ImageClic = Time.frameCount;
            return true;
        }

        // Un objet qu'on prend dans les mains : la colonne s'ouvre, même pour cette seule action. (Une bête a déjà sa colonne.)
        bool SePrend(IInteractif cible) => cible is (IObjetInventaire or PoigneeTuyau) and not Animal
            || (cible is RangementTuyau && mains.Inventaire.EnMain is not TuyauArrosage);

        // Ce qu'on vise s'utilise avec ce qu'on tient (seau, graines, panier, selle, tuyau, brouette pleine) : au clic.
        static bool SUtiliseAvecLObjetTenu(IInteractif cible) =>
            cible is PointEauMiniJeu or RemplissageMangeoire or RamassageOeufs or OeufAuSol or SupportSelle or RangementTuyau or Ratelier or BacCompost or SupportFoin or GardeManger;

        // Le nom de la touche de dépose, en texte : refait seulement si le réglage change (pas une chaîne neuve à chaque image).
        Key toucheLacherVue;
        string texteToucheLacherVu;

        string TexteToucheLacher()
        {
            var touche = reglages.toucheLacherSeau;
            if (texteToucheLacherVu == null || touche != toucheLacherVue)
            {
                toucheLacherVue = touche;
                texteToucheLacherVu = touche.ToString();
            }
            return texteToucheLacherVu;
        }

        // L'interface perdue (objet Interface supprimé puis remis, lien cassé) : on reprend celle de la scène.
        void Start()
        {
            if (!interfaceJeu) interfaceJeu = FindAnyObjectByType<InterfaceJeu>();
            if (!interfaceJeu)
            {
                Debug.LogError("Ranch : pas d'interface du joueur (InterfaceJeu) dans la scène : les interactions sont coupées. " +
                               "Reconstruis la scène (menu Ranch) pour la remettre.", this);
                enabled = false;
            }
        }

        void Update()
        {
            // On lit la pancarte sur place : on peut tourner la tête mais pas marcher.
            joueur.DeplacementBloque = mains.Occupe || mains.Vehicule || mains.Monture || mains.Pancarte || mains.Siege || PoingsJoueur.KO;
            // En selle : les jauges du cheval en bas de l'écran (pas pendant un mini-jeu).
            interfaceJeu.AfficherMonture(mains.Monture && mains.Monture.EnSelle && !mains.MiniJeuEnCours ? mains.Monture : null);
            // un menu vient de se fermer à cette image (par [E]) : cette touche ne fait rien d'autre (sinon elle le rouvrait)
            if (Time.frameCount == MenuFlottant.ImageFermeture) return;

            var clavier = Keyboard.current;
            // La pancarte en main ou au volant : une seule action, la même touche pour en sortir.
            if (mains.Pancarte)
            {
                // La fiche d'un cheval (box, rond) : sa fiche à la souris la ferme ([E] ou Échap) et la raccroche.
                if (mains.Pancarte.SeClique)
                {
                    interfaceJeu.Viser(false);
                    return;
                }
                // Échap la raccroche aussi.
                if (clavier != null && clavier.escapeKey.wasPressedThisFrame) mains.Pancarte.Remettre();
                SeuleAction(mains.Pancarte.Remettre, clavier);
                return;
            }
            if (mains.Vehicule)
            {
                SeuleAction(mains.Vehicule.Descendre, clavier);
                if (mains.Vehicule) interfaceJeu.PointAuVolant(TirParLaVitre.Point, TirParLaVitre.Eclat);
                return;
            }
            if (mains.Siege)
            {
                SeuleAction(mains.Siege.Lever, clavier);
                return;
            }
            // À cheval : [E] descend, au pas (au trot ou au galop, il faut ralentir). Rien ne l'écrit (aucun texte d'aide).
            if (mains.Monture)
            {
                var cheval = mains.Monture;
                // Une séance d'éducation en cours (ou son bilan) s'affiche en bas.
                interfaceJeu.AfficherConsigne(cheval.TexteSeance);
                // La selle visée, une corde à y poser ou à y reprendre : [E] le fait, au lieu de descendre.
                bool corde = cheval.PeutManierCorde(mains);
                // une bête vient d'être prise au lasso : le choix est ouvert ; refermé, [E] descend comme d'habitude
                if (!corde && !mains.Occupe && !mains.MenuOuvert && clavier != null && ChoixDuLasso(clavier, true)) return;
                // (2026-12-19) une barrière visée depuis le cheval : [E] l'ouvre ou la ferme, sans descendre
                var barriere = corde || mains.Occupe || mains.MenuOuvert ? null : BarriereDuCavalier(cheval);
                // (2026-12-19, Benjamin : « le lasso est resté, je pouvais plus l'enlever de la bête ») : la bête qui suit, ou une choisie, regardée
                // depuis la selle : sa colonne (la laisser, la choisir, lui enlever la corde)
                var encordee = corde || barriere || mains.Occupe || mains.MenuOuvert || clavier == null ? null : BeteEncordee(true);
                if (encordee)
                {
                    colonneEncordee = true;
                    interfaceJeu.AfficherConsigne(null);
                    string texteBete = encordee.Decrire(mains, out bool peutBete);
                    GererColonne(encordee, encordee, texteBete, peutBete, clavier);
                    return;
                }
                if (colonneEncordee) ChoixActions.Cacher();
                colonneEncordee = false;
                interfaceJeu.Viser(corde || barriere);
                if (clavier != null && clavier[toucheInteraction].wasPressedThisFrame)
                {
                    if (corde) cheval.ManierCorde(mains);
                    else if (barriere) barriere.Interagir(mains);
                    else if (cheval.PeutDescendre) cheval.Descendre();
                }
                return;
            }

            string texteToucheLacher = TexteToucheLacher();
            CoffrePose.ToucheRamasser = texteToucheLacher;
            // Un coffre vide posé par le joueur, visé : la touche de dépose le ramasse (il retourne dans l'inventaire).
            if (clavier != null && !mains.Occupe && clavier[reglages.toucheLacherSeau].wasPressedThisFrame && cameraJoueur
                && Physics.Raycast(new Ray(cameraJoueur.transform.position, cameraJoueur.transform.forward), out RaycastHit visee, porteeInteraction, ~0, QueryTriggerInteraction.Ignore))
            {
                var coffrePose = visee.collider.GetComponentInParent<CoffrePose>();
                if (coffrePose && coffrePose.Videe)
                {
                    var type = coffrePose.Rang == 0 ? TypeObjet.CoffrePetit : coffrePose.Rang == 2 ? TypeObjet.CoffreGrand : TypeObjet.Coffre;
                    if (mains.Inventaire.Ajouter(mains.Inventaire.Nouveau(type)))
                    {
                        coffrePose.Ramasser();
                        interfaceJeu.AfficherMessage("Coffre ramassé");
                        return;
                    }
                    interfaceJeu.AfficherMessage("Inventaire plein");
                    return;
                }
            }

            // Un cheval sellé, visé, les mains vides : la touche de dépose reprend la selle.
            if (clavier != null && !mains.Occupe && mains.Inventaire.EnMain == null && clavier[reglages.toucheLacherSeau].wasPressedThisFrame && cameraJoueur
                && Physics.Raycast(new Ray(cameraJoueur.transform.position, cameraJoueur.transform.forward), out RaycastHit viseeCheval, porteeInteraction, ~0, QueryTriggerInteraction.Ignore))
            {
                var chevalVise = viseeCheval.collider.GetComponentInParent<Cheval>();
                if (chevalVise && chevalVise.EstSelle && !chevalVise.Sauvage)
                {
                    string refusSelle = chevalVise.Desseller(mains);
                    interfaceJeu.AfficherMessage(refusSelle ?? "Selle reprise");
                    return;
                }
            }

            var recipient = mains.Recipient;
            // La même touche lâche ce qu'on tient : la bête menée, la brouette poussée, sinon le seau ou la bonbonne.
            // (Pas encore expliqué dans le tutoriel : voir ActionsJoueur.)
            if (clavier != null && !mains.Occupe && ActionsJoueur.Poser && clavier[reglages.toucheLacherSeau].wasPressedThisFrame)
            {
                // Lâchée en visant le pick-up : dans sa benne.
                // Un objet porté (carton, meuble) : posé devant soi.
                if (mains.Porte)
                {
                    mains.Porte.Lacher(joueur.transform);
                    return;
                }
                var benneLachee = mains.PouleTenue && RayonVisee(new Ray(cameraJoueur.transform.position, cameraJoueur.transform.forward),
                    porteeInteraction, out RaycastHit viseeBenne) ? BennePoules.De(viseeBenne.collider) : null;
                if (benneLachee)
                {
                    if (!benneLachee.Recevoir(mains)) interfaceJeu.AfficherMessage("La benne est pleine");
                }
                else if (mains.PouleTenue)
                {
                    string refus = mains.PouleTenue.Poser(joueur.transform);
                    if (refus != null) interfaceJeu.AfficherMessage(refus);
                }
                // (2026-12-07, Benjamin : « pour que la bête arrête de nous suivre, pas le bouton G ») : la bête menée se lâche depuis sa
                // colonne des actions ([E] sur elle), plus ici
                else if (mains.Brouette) mains.Brouette.Lacher();
                // (2026-12-18, Benjamin : « corrige le G qui fait disparaître le lasso » : [G] le posait avec une bête au bout, elle restait
                // « dans » un lasso disparu) : le lasso qui n'est pas roulé (lancé, au sol, sur une bête) ne se pose pas
                else if (mains.Inventaire.EnMain is Lasso lassoTenu && !lassoTenu.Roule) { }
                else if (mains.Inventaire.EnMain is ObjetTenu tenu)
                {
                    tenu.Poser(joueur.transform);
                    mains.Inventaire.Retirer(tenu);
                }
                else if (recipient && recipient.EnMain)
                {
                    recipient.Poser();
                    mains.Inventaire.Retirer(recipient);
                }
            }

            IInteractif cible = null;
            // Rayon droit devant la caméra, c'est-à-dire au centre de l'écran.
            var rayon = new Ray(cameraJoueur.transform.position, cameraJoueur.transform.forward);
            bool vise = RayonVisee(rayon, porteeInteraction, out RaycastHit impact);
            if (vise) cible = InteractifDe(impact.collider);
            // Le cheval se vise en entier : il suffit de le regarder (la boîte de son modèle, pas seulement la capsule de son corps), sauf si quelque chose d'autre est devant.
            if (cible is not Cheval)
            {
                var regarde = Cheval.Regarde(rayon, porteeInteraction, out float distanceCheval);
                if (regarde && (!vise || distanceCheval < impact.distance + 0.3f) && (cible == null || distanceCheval < impact.distance)) cible = regarde;
            }
            // (2026-12-30) une vache qui met bas : [E] sur elle, on l'aide (NaissanceVeau)
            if (cible is Bovin enTravail && enTravail.Naissance) cible = enTravail.Naissance;
            // (2026-12-20) une vache ou un taureau sans corde : comme si on ne visait rien ; tout passe par le lasso
            if (cible is Bovin sansCorde && !sansCorde.Sauvage && !sansCorde.SUtilise(mains)) cible = null;
            // (2026-12-16) une bête suit le joueur : l'enclos de vente se vise en entier, d'un peu plus loin ([E] : elle y va seule)
            if (mains.BeteMenee && (cible == null || (cible is Bovin autre && autre != mains.BeteMenee)))
            {
                var enclos = EnclosVente.Vise(rayon);
                if (enclos) cible = enclos;
            }
            // (2026-12-17) le bouton dans le van se vise d'un peu plus loin : du pied de la rampe
            if (cible == null || cible is Remorque)
            {
                var bouton = BoutonVan.Vise(rayon);
                if (bouton) cible = bouton;
            }
            // (2026-12-19) l'attache de la remorque : accrocher, décrocher (le corps invisible du véhicule, devant elle, ne la cache pas)
            if (cible == null || cible is Remorque || cible is Vehicule)
            {
                var attache = AttacheRemorque.Vise(rayon, porteeInteraction, joueur.transform);
                if (attache) cible = attache;
            }
            // (2026-12-19) une bête qui suit, sa corde dans la main : [E] en la regardant, même hors de portée (journal : elle attend à 3-4 m, [E]
            // porte à 3 m, et elle recule quand on approche : on ne pouvait plus lui enlever la corde)
            if (cible == null && !BeteAuLasso && BeteEncordee(false) is Bovin encordeeAPied) cible = encordeeAPied;
            // (2026-12-19) la caisse de la remorque, où il n'y a rien à faire, ne cache pas la colonne de la bête au lasso (la porte, le bouton, l'attache : si)
            if (cible is Remorque caisse && BeteAuLasso && caisse.Decrire(mains, out _) == null) cible = null;
            // (2026-12-17) une bête au bout du lasso et rien d'autre de visé : le choix (la faire suivre, la relâcher), sans devoir la viser
            if (!mains.Occupe && !mains.MenuOuvert && clavier != null && !Menace.EnCours && !MenuDialogue.SuiteAffichee
                && (cible == null || ReferenceEquals(cible, BeteAuLasso)) && ChoixDuLasso(clavier, false)) return;
            // Le tutoriel n'a pas encore expliqué [E] (sauf pour cet objet-là) : rien à utiliser.
            if (cible != null && !ActionsJoueur.PeutUtiliser(cible)) cible = null;
            // Un véhicule exposé à vendre (parking d'un concessionnaire) : rien tant qu'il n'est pas acheté.
            if (cible != null && VehiculeEnVitrine.Bloque(cible)) cible = null;
            // (2026-11-30) quelqu'un tenu en joue : la colonne est celle de l'arme (Menace : intimider…) ; [E] fait l'option, pas « parler »
            if (Menace.EnCours)
            {
                interfaceJeu.AfficherConsigne(null);
                interfaceJeu.Viser(false);
                return;
            }
            // (2026-11-30) une réplique affiche « [E] Suivant » : [E] fait passer la réplique, il n'utilise rien dans le monde
            if (MenuDialogue.SuiteAffichee)
            {
                interfaceJeu.AfficherConsigne(null);
                interfaceJeu.Viser(false);
                ChoixActions.Cacher();
                return;
            }
            // la colonne des actions (ChoixActions) disparaît dès qu'on ne vise plus ce qui la proposait, ou qu'on a les mains prises
            if ((cible is not IActionsColonne && !SePrend(cible)) || mains.Occupe || mains.PouleTenue || mains.Porte) ChoixActions.Cacher();

            // Un objet porté à deux mains (carton, meuble) : on ne fait rien d'autre que le ranger dans le coffre d'un véhicule ([E] : le
            // menu du coffre s'ouvre) ou le poser.
            if (mains.Porte)
            {
                interfaceJeu.AfficherConsigne(null);
                // un menu ouvert (le coffre) : rien ici — sinon le [E] qui le ferme le rouvrait aussitôt (2026-11-28, Benjamin : « on ne peut
                // pas faire retour avec E »)
                if (mains.Occupe || mains.MenuOuvert)
                {
                    interfaceJeu.Viser(false);
                    return;
                }
                var coffre = vise ? CoffreVehicule.Vise(impact.collider) : null;   // le coffre seulement, pas une portière
                // ou la porte du coffre (le hayon) : elle s'ouvre, et l'objet va dans le coffre
                PieceOuvrante hayon = null;
                if (!coffre && vise)
                {
                    var vehiculeVise = impact.collider.GetComponentInParent<Vehicule>();
                    hayon = vehiculeVise ? vehiculeVise.PorteDuCoffreVisee(mains) : null;
                    if (hayon) coffre = CoffreVehicule.De(vehiculeVise);
                }
                if (coffre)
                {
                    string texteCoffre = coffre.Decrire(mains, out bool peutOuvrir);
                    interfaceJeu.AfficherInvite(texteCoffre, peutOuvrir);
                    if (peutOuvrir && clavier != null && clavier[toucheInteraction].wasPressedThisFrame)
                    {
                        if (hayon) hayon.Ouvrir();
                        coffre.Interagir(mains);   // le menu : il glisse lui-même l'objet porté depuis la case « dans les mains »
                    }
                    return;
                }
                interfaceJeu.Viser(false);
                return;
            }

            // Une poule dans les bras : on ne fait rien d'autre que la poser.
            if (mains.PouleTenue)
            {
                interfaceJeu.AfficherConsigne(null);
                // Le pick-up visé n'importe où (ridelle, cabine…) : c'est sa benne qu'on vise.
                var benneVisee = vise ? BennePoules.De(impact.collider) : null;
                if (benneVisee) cible = benneVisee;
                // Sauf un véhicule qui transporte des poules (la benne du pick-up, la remorque) : on y met la poule ([E]).
                if (cible is ITransportePoules)
                {
                    cible.Decrire(mains, out bool peutMettre);
                    interfaceJeu.Viser(peutMettre);
                    if (peutMettre && clavier != null && clavier[toucheInteraction].wasPressedThisFrame) cible.Interagir(mains);
                    return;
                }
                interfaceJeu.Viser(false);
                return;
            }

            interfaceJeu.AfficherConsigne(null);
            if (mains.Occupe)
            {
                interfaceJeu.Viser(false);
                return;
            }
            // Un rangement visé s'ouvre même avec un objet à poser en main (pour l'y ranger).
            if (cible is not Stockage && ActionsJoueur.Poser && pose && pose.Gerer(rayon, clavier, ClicObjet)) return;
            // Le tuyau de la citerne en main : seuls ses gestes (le mettre dans la source, le poser, le ranger).
            if (mains.Tuyau)
            {
                mains.Tuyau.GererEnMain(cible, ClicObjet(), interfaceJeu);
                return;
            }
            if (cible == null)
            {
                // (2026-12-16) la brouette de fumier poussée dans un pâturage : clic gauche TENU, elle s'épand en marchant
                var lieu = FumierPaturage.PourEpandre(mains);
                // la fourche en main : le viseur s'ouvre sur un tas qu'elle peut prendre (clic gauche, Fourche)
                interfaceJeu.Viser(lieu || (mains.Inventaire.EnMain is Fourche fourche && (fourche.TasVise(rayon) || fourche.RatelierVise(rayon) || fourche.MelangeVise(rayon)))
                    || (mains.Inventaire.EnMain is OutilDuJoueur outil && outil.ADuTravail));   // (la faux devant un champ mûr, le marteau devant un chantier)
                // (un nouvel appui ; tenu, il reprend dès que le sol a de la place)
                bool tenu = ClicObjet(true);
                if (!tenu || !mains.Brouette) epand = false;
                else if (lieu && ClicObjet()) epand = true;
                if (epand && lieu) lieu.Epandre(mains.Brouette, Time.deltaTime);
                return;
            }

            // Un commerçant fermé à cette heure : on lui parle, il dit seulement qu'il est fermé (2026-12-21 ; avant, [E] ne faisait rien).
            var horaires = HorairesDe(cible);
            if (horaires && !horaires.Ouvert)
            {
                var ferme = horaires.DialogueFerme;
                bool parler = ferme && ferme.PeutParler && ferme.Proche(mains);
                interfaceJeu.Viser(parler);
                if (parler && clavier != null && clavier[toucheInteraction].wasPressedThisFrame) horaires.DireFerme(mains);
                return;
            }

            string texte = cible.Decrire(mains, out bool peutAgir);
            // Ce qui propose plusieurs actions (le cheval…) : leur COLONNE à côté de [E] (ChoixActions ; 2026-11-14, Benjamin : « ce game
            // feel est beaucoup mieux que la roue, on garde ce système » ; la roue d'actions est supprimée)
            var colonne = cible as IActionsColonne;
            if (clavier != null && (colonne != null || (peutAgir && SePrend(cible))))
            {
                GererColonne(colonne, cible, texte, peutAgir, clavier);
                return;
            }
            ChoixActions.Cacher();   // (un objet qu'on ne peut plus prendre)
            interfaceJeu.AfficherInvite(texte, peutAgir);

            if (SUtiliseAvecLObjetTenu(cible))
            {
                // (la fourche fait elle-même son geste dans le bac : Fourche)
                if (peutAgir && mains.Inventaire.EnMain is not (Fourche or OutilDuJoueur) && ClicObjet()) cible.Interagir(mains);
                return;
            }
            if (peutAgir && clavier != null && clavier[toucheInteraction].wasPressedThisFrame)
                cible.Interagir(mains);
        }

        bool epand;   // l'épandage du fumier est en cours (clic gauche tenu)

        // ───── la colonne des actions (ChoixActions) ─────

        readonly System.Collections.Generic.List<System.Action> actionsColonne = new System.Collections.Generic.List<System.Action>();
        readonly System.Collections.Generic.List<string> nomsColonne = new System.Collections.Generic.List<string>();
        readonly System.Collections.Generic.List<bool> possiblesColonne = new System.Collections.Generic.List<bool>();
        // Ses actions : l'habituelle d'abord (monter, mener…), puis les autres qui font quelque chose (pas son état : les jauges).
        // [E] ouvre la colonne ; molette ; [E] fait l'action ; « Retour » ou regarder ailleurs referme.
        // Une seule action : [E] la fait tout de suite, sauf un objet à prendre (« source » vide : SePrend), dont le nom s'affiche d'abord.
        //
        // Les listes ne sont refaites (elles allouent : liste, lambdas, phrases) que si la cible change, si son texte ou son « possible » change,
        // si l'image d'avant n'a pas passé par ici (regard ailleurs, mains prises, monture…), toutes les 0,1 s, et SURTOUT à l'image d'un appui
        // sur [E] : l'action lancée vient toujours d'une liste fraîche.
        IInteractif cibleColonne;
        string texteColonne;
        bool peutAgirColonne;
        object enMainColonne;
        int imageColonne = -10;
        float prochaineColonne;
        const float IntervalleColonne = 0.1f;

        void GererColonne(IActionsColonne source, IInteractif cible, string texte, bool peutAgir, Keyboard clavier)
        {
            bool appui = clavier[toucheInteraction].wasPressedThisFrame;
            // l'objet en main change les actions (brosse → licol…) sans changer la cible : il fait refaire la liste tout de suite
            object enMain = mains && mains.Inventaire ? mains.Inventaire.EnMain : null;
            bool refaire = appui || !ReferenceEquals(cible, cibleColonne) || imageColonne != Time.frameCount - 1
                || Time.unscaledTime >= prochaineColonne || peutAgir != peutAgirColonne || texte != texteColonne
                || !ReferenceEquals(enMain, enMainColonne);
            imageColonne = Time.frameCount;
            if (refaire)
            {
                cibleColonne = cible;
                enMainColonne = enMain;
                texteColonne = texte;
                peutAgirColonne = peutAgir;
                prochaineColonne = Time.unscaledTime + IntervalleColonne;
                actionsColonne.Clear();
                nomsColonne.Clear();
                possiblesColonne.Clear();
                if (!string.IsNullOrEmpty(texte))
                {
                    nomsColonne.Add(texte);
                    possiblesColonne.Add(peutAgir);
                    actionsColonne.Add(() => cible.Interagir(mains));
                }
                // son état (les jauges) n'y est pas : Benjamin, 2026-11-14 : « le joueur voit les points du cheval quand il monte, ça suffit »
                if (source != null) foreach (var a in source.ActionsColonne(mains))
                {
                    // (une ligne grisée n'a rien à faire : elle se montre quand même, pour dire pourquoi on ne peut pas)
                    if (a == null || (a.agir == null && a.possible) || string.IsNullOrEmpty(a.nom)) continue;
                    nomsColonne.Add(a.nom);
                    possiblesColonne.Add(a.possible);
                    actionsColonne.Add(a.agir);
                }
            }
            // rien à proposer : pas de viseur « utilisable » (2026-12-11)
            interfaceJeu.Viser(nomsColonne.Count > 0);
            ChoixActions.Montrer(nomsColonne, possiblesColonne, source == null || source.ColonneMemeSeule ? 1 : 2);

            if (ChoixActions.Visible)
            {
                var souris = Mouse.current;
                float molette = souris != null ? souris.scroll.ReadValue().y : 0f;
                if (molette > 0.01f) ChoixActions.Defiler(-1);
                else if (molette < -0.01f) ChoixActions.Defiler(1);
            }
            if (!appui) return;
            if (!ChoixActions.Visible)
            {
                if (ChoixActions.Ouvrir()) return;
                // une seule action : tout de suite
                if (actionsColonne.Count == 1 && possiblesColonne[0]) actionsColonne[0]?.Invoke();
                return;
            }
            int choix = ChoixActions.Choisi;
            if (ChoixActions.Valider() && choix < actionsColonne.Count) actionsColonne[choix]?.Invoke();
        }

        // La barrière que vise le cavalier (d'un peu plus loin qu'à pied : il est haut, son cheval s'arrête avant), null sinon.
        static readonly RaycastHit[] viseesCavalier = new RaycastHit[16];
        Barriere BarriereDuCavalier(Cheval cheval)
        {
            if (!cameraJoueur) return null;
            int n = Physics.RaycastNonAlloc(new Ray(cameraJoueur.transform.position, cameraJoueur.transform.forward), viseesCavalier, 7f, ~0, QueryTriggerInteraction.Ignore);
            Collider premier = null;
            float mieux = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                var c = viseesCavalier[i].collider;
                if (viseesCavalier[i].distance >= mieux || c.transform.IsChildOf(cheval.transform) || c.transform.IsChildOf(joueur.transform)) continue;
                mieux = viseesCavalier[i].distance;
                premier = c;
            }
            return premier ? premier.GetComponentInParent<Barriere>() : null;
        }

        // La bête du ranch au bout du lasso tenu en main (null : aucune).
        Bovin BeteAuLasso => mains.Inventaire && mains.Inventaire.EnMain is Lasso lasso ? lasso.BeteTenue : null;
        // Une bête du joueur qui porte une corde, et qu'il regarde : celle qui le suit (de loin : la corde va jusqu'à sa main) ; à cheval, aussi une
        // choisie, de près (plus loin, il est en train de les conduire). Null : aucune.
        const float PorteeCordeMain = 12f, PorteeChoisie = 6f;
        bool colonneEncordee;
        Bovin BeteEncordee(bool aCheval)
        {
            if (!cameraJoueur) return null;
            Vector3 oeil = cameraJoueur.transform.position, regard = cameraJoueur.transform.forward;
            Bovin choix = null;
            float mieux = float.MaxValue;
            void Voir(Bovin b, float portee)
            {
                if (!b) return;
                // son corps (au milieu) ou son cou, à moins de 0,9 m de ce qu'on regarde
                float ecart = float.MaxValue, loin = 0f;
                for (int i = 0; i < 2; i++)
                {
                    Vector3 vers = (i == 0 ? b.transform.position + Vector3.up : Lasso.CouDeLaBete(b)) - oeil;
                    float devant = Vector3.Dot(vers, regard);
                    if (devant <= 0f) continue;
                    float e = (vers - regard * devant).magnitude;
                    if (e < ecart) { ecart = e; loin = devant; }
                }
                if (ecart > 0.9f || loin > portee || loin >= mieux) return;
                mieux = loin;
                choix = b;
            }
            foreach (var b in mains.BetesMenees) if (b.MeneeParLeJoueur) Voir(b, PorteeCordeMain);
            if (aCheval) foreach (var b in TroupeauChoisi.Betes) Voir(b, PorteeChoisie);
            return choix;
        }

        Bovin proposee;        // celle dont le choix s'est déjà ouvert tout seul
        bool choixDuLasso;     // la colonne à l'écran est la sienne

        // (2026-12-17, Benjamin : « une fois qu'on a pris au lasso la bête, on peut choisir qu'elle nous suive ou non ») : sa colonne s'ouvre
        // toute seule, une fois la bête calmée ; « Retour » la garde au bout de la corde, [E] la rouvre (à pied). Vrai : elle a pris la main sur [E].
        bool ChoixDuLasso(Keyboard clavier, bool aCheval)
        {
            var bete = BeteAuLasso;
            if (!bete)
            {
                proposee = null;
                if (choixDuLasso) ChoixActions.Cacher();
                choixDuLasso = false;
                return false;
            }
            // (2026-12-20, Benjamin : « que le menu s'affiche au moment où on a fini de calmer la bête ») : tant qu'elle se débat, pas de colonne (clic
            // droit : la lâcher) ; calmée, elle s'ouvre toute seule, à chaque fois
            if (bete.ResisteAuLasso)
            {
                proposee = null;
                if (choixDuLasso) ChoixActions.Cacher();
                choixDuLasso = false;
                interfaceJeu.AfficherConsigne(null);
                interfaceJeu.Viser(false);
                return !aCheval;   // (en selle, [E] descend toujours)
            }
            bool nouvelle = bete != proposee;
            // (2026-12-19) à cheval, la colonne refermée : [E] la rouvre si on regarde la bête ; sinon il descend
            if (aCheval && !nouvelle && !ChoixActions.Visible
                && Vector3.Angle(cameraJoueur.transform.forward, Lasso.CouDeLaBete(bete) - cameraJoueur.transform.position) > 12f) return false;
            proposee = bete;
            choixDuLasso = true;
            interfaceJeu.AfficherConsigne(null);
            string texte = bete.Decrire(mains, out bool peutAgir);
            GererColonne(bete, bete, texte, peutAgir, clavier);
            if (nouvelle && !ChoixActions.Visible) ChoixActions.Ouvrir();
            return true;
        }

        // Une seule action possible (au volant, assis, pancarte en main) : [E] la fait. Rien ne l'écrit.
        void SeuleAction(System.Action agir, Keyboard clavier)
        {
            interfaceJeu.AfficherConsigne(null);
            interfaceJeu.Viser(false);
            if (clavier != null && clavier[toucheInteraction].wasPressedThisFrame) agir();
        }

        // L'objet interactif du collider visé : cherché une fois par collider (rechargé s'il change, si l'objet a disparu, ou toutes les 0,5 s
        // pour un composant ajouté après coup), au lieu d'un GetComponentInParent à chaque image.
        Collider colliderVise;
        IInteractif interactifVise;
        float interactifViseJusque;

        IInteractif InteractifDe(Collider collider)
        {
            bool disparu = interactifVise is UnityEngine.Object objet && !objet;
            if (collider != colliderVise || disparu || Time.unscaledTime >= interactifViseJusque)
            {
                colliderVise = collider;
                interactifVise = collider.GetComponentInParent<IInteractif>();
                interactifViseJusque = Time.unscaledTime + 0.5f;
            }
            return interactifVise;
        }

        // Les horaires de la cible visée (null si ce n'est pas un commerce), cherchés une fois par cible.
        IInteractif cibleHoraires;
        HorairesOuverture horairesCible;

        HorairesOuverture HorairesDe(IInteractif cible)
        {
            if (cible != cibleHoraires)
            {
                cibleHoraires = cible;
                horairesCible = ((Component)cible).GetComponentInParent<HorairesOuverture>();
            }
            return horairesCible;
        }

        // Ce que le rayon de visée touche en premier (sans allocation : appelé à chaque image).
        bool RayonVisee(Ray rayon, float portee, out RaycastHit impact)
        {
            int nombre = Physics.RaycastNonAlloc(rayon, impacts, portee, ~0, QueryTriggerInteraction.Ignore);
            impact = default;
            if (nombre == 0) return false;
            // Le plus proche des impacts (trié à la main : peu d'impacts).
            int plusProche = 0;
            for (int i = 1; i < nombre; i++)
                if (impacts[i].distance < impacts[plusProche].distance) plusProche = i;
            impact = impacts[plusProche];
            return true;
        }

        // Tampon des impacts du rayon de visée (réutilisé à chaque image).
        readonly RaycastHit[] impacts = new RaycastHit[32];
    }
}
