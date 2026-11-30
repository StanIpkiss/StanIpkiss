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
            // Le sifflet, à pied ou à cheval : les bêtes sortent par la barrière ouverte.
            if (clavier != null && !mains.Occupe && !mains.Vehicule && !mains.Siege && !mains.Pancarte
                && clavier[reglages.toucheSifflet].wasPressedThisFrame) Siffler();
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
                interfaceJeu.Viser(corde);
                if (clavier != null && clavier[toucheInteraction].wasPressedThisFrame)
                {
                    if (corde) cheval.ManierCorde(mains);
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
                else if (mains.BeteMenee) mains.BeteMenee.Lacher();
                else if (mains.Brouette) mains.Brouette.Lacher();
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
            if (cible is not IActionsColonne || mains.Occupe || mains.PouleTenue || mains.Porte) ChoixActions.Cacher();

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
            if (cible is not Stockage && ActionsJoueur.Poser && pose && pose.Gerer(rayon, clavier, toucheInteraction)) return;
            // Le tuyau de la citerne en main : seuls ses gestes (le mettre dans la source, le poser, le ranger).
            if (mains.Tuyau)
            {
                mains.Tuyau.GererEnMain(cible, clavier, interfaceJeu);
                return;
            }
            if (cible == null)
            {
                interfaceJeu.Viser(false);
                // (mesure provisoire, 2026-11-29 : « l'interaction avec la secrétaire ne marche pas » : [E] ne trouvait rien) : ce que touche le rayon
                if (clavier != null && clavier[toucheInteraction].wasPressedThisFrame)
                    Debug.Log(vise ? $"Ranch : [E] sur rien d'utilisable : le rayon touche « {impact.collider.name} » ({impact.collider.GetType().Name}, sous « {(impact.collider.transform.parent ? impact.collider.transform.parent.name : "-")} ») à {impact.distance:0.00} m"
                                   : $"Ranch : [E] sur rien : le rayon ne touche rien à moins de {porteeInteraction:0.0} m");
                return;
            }

            // Un commerçant fermé à cette heure : on ne peut pas lui parler.
            var horaires = HorairesDe(cible);
            if (horaires && !horaires.Ouvert)
            {
                interfaceJeu.Viser(false);
                return;
            }

            string texte = cible.Decrire(mains, out bool peutAgir);
            // Ce qui propose plusieurs actions (le cheval…) : leur COLONNE à côté de [E] (ChoixActions ; 2026-11-14, Benjamin : « ce game
            // feel est beaucoup mieux que la roue, on garde ce système » ; la roue d'actions est supprimée)
            if (cible is IActionsColonne colonne && clavier != null)
            {
                GererColonne(colonne, cible, texte, peutAgir, clavier);
                return;
            }
            interfaceJeu.AfficherInvite(texte, peutAgir);

            // (mesure provisoire, 2026-11-26 : « l'interaction avec un PNJ n'affiche rien »)
            if (clavier != null && clavier[toucheInteraction].wasPressedThisFrame)
                Debug.Log($"Ranch : [E] sur {((Component)cible).name} ({cible.GetType().Name}) « {texte} » : {(peutAgir ? "possible" : "PAS possible")}");
            if (peutAgir && clavier != null && clavier[toucheInteraction].wasPressedThisFrame)
                cible.Interagir(mains);
        }

        // ───── la colonne des actions (ChoixActions) ─────

        readonly System.Collections.Generic.List<System.Action> actionsColonne = new System.Collections.Generic.List<System.Action>();
        readonly System.Collections.Generic.List<string> nomsColonne = new System.Collections.Generic.List<string>();
        readonly System.Collections.Generic.List<bool> possiblesColonne = new System.Collections.Generic.List<bool>();
        // Ses actions : l'habituelle d'abord (monter, mener…), puis les autres qui font quelque chose (pas son état : les jauges).
        // [E] ouvre la colonne ; molette ; [E] fait l'action ; « Retour » ou regarder ailleurs referme.
        // Une seule action : [E] la fait tout de suite, comme avant.
        //
        // Les listes ne sont refaites (elles allouent : liste, lambdas, phrases) que si la cible change, si son texte ou son « possible » change,
        // si l'image d'avant n'a pas passé par ici (regard ailleurs, mains prises, monture…), toutes les 0,1 s, et SURTOUT à l'image d'un appui
        // sur [E] : l'action lancée vient toujours d'une liste fraîche.
        IActionsColonne sourceColonne;
        string texteColonne;
        bool peutAgirColonne;
        object enMainColonne;
        int imageColonne = -10;
        float prochaineColonne;
        const float IntervalleColonne = 0.1f;

        void GererColonne(IActionsColonne source, IInteractif cible, string texte, bool peutAgir, Keyboard clavier)
        {
            interfaceJeu.Viser(true);
            bool appui = clavier[toucheInteraction].wasPressedThisFrame;
            // l'objet en main change les actions (brosse → licol…) sans changer la cible : il fait refaire la liste tout de suite
            object enMain = mains && mains.Inventaire ? mains.Inventaire.EnMain : null;
            bool refaire = appui || !ReferenceEquals(source, sourceColonne) || imageColonne != Time.frameCount - 1
                || Time.unscaledTime >= prochaineColonne || peutAgir != peutAgirColonne || texte != texteColonne
                || !ReferenceEquals(enMain, enMainColonne);
            imageColonne = Time.frameCount;
            if (refaire)
            {
                sourceColonne = source;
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
                foreach (var a in source.ActionsColonne(mains))
                {
                    if (a == null || a.agir == null || string.IsNullOrEmpty(a.nom)) continue;
                    nomsColonne.Add(a.nom);
                    possiblesColonne.Add(a.possible);
                    actionsColonne.Add(a.agir);
                }
            }
            ChoixActions.Montrer(nomsColonne, possiblesColonne, source.ColonneMemeSeule ? 1 : 2);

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

        // Siffle : les bêtes à portée obéissent si une barrière est ouverte (elles sortent et vont dans l'autre pâturage).
        void Siffler()
        {
            bool ouverte = false;
            foreach (var barriere in Barriere.Toutes)
                if (barriere.Ouverte) { ouverte = true; break; }
            if (!ouverte)
            {
                interfaceJeu.AfficherMessage("Aucune barrière ouverte");
                return;
            }
            Bovin.Siffler(joueur.transform.position, reglages.porteeSifflet, reglages.dureeSifflet);
            interfaceJeu.AfficherMessage("Tu siffles");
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
