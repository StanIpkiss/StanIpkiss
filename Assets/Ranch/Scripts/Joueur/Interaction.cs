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
        [Tooltip("Secondes d'appui sur la touche pour ouvrir la roue d'actions (cheval).")]
        [SerializeField, Min(0.1f)] float delaiRoue = 0.35f;
        [Tooltip("Distance max pour lire la fiche d'un bœuf (plus grande : on surveille de loin).")]
        [SerializeField] float porteeInspection = 10f;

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
            joueur.DeplacementBloque = mains.Occupe || mains.Vehicule || mains.Monture || mains.Pancarte || mains.Siege;

            var clavier = Keyboard.current;
            // Le sifflet, à pied ou à cheval : les bêtes sortent par la barrière ouverte.
            if (clavier != null && !mains.Occupe && !mains.Vehicule && !mains.Siege && !mains.Pancarte
                && clavier[reglages.toucheSifflet].wasPressedThisFrame) Siffler();
            // La pancarte en main ou au volant : une seule action, la même touche pour en sortir.
            if (mains.Pancarte)
            {
                // La fiche d'un cheval : sa fiche à la souris la ferme ([E] ou Échap) et la raccroche ; pas d'invite par-dessus.
                if (mains.Pancarte is FicheCheval)
                {
                    interfaceJeu.AfficherInvite(null, false);
                    return;
                }
                // Échap la raccroche aussi (l'invite n'est plus visible : l'interface est cachée pendant la lecture).
                if (clavier != null && clavier.escapeKey.wasPressedThisFrame) mains.Pancarte.Remettre();
                SeuleAction("Remettre la pancarte", mains.Pancarte.Remettre, clavier);
                return;
            }
            if (mains.Vehicule)
            {
                SeuleAction("Descendre", mains.Vehicule.Descendre, clavier);
                return;
            }
            if (mains.Siege)
            {
                SeuleAction("Se lever", mains.Siege.Lever, clavier);
                return;
            }
            // À cheval : les commandes s'affichent à l'arrêt ; on descend au pas (au trot ou au galop, il faut ralentir).
            if (mains.Monture)
            {
                var cheval = mains.Monture;
                interfaceJeu.AfficherInspection(null);
                // Une séance d'éducation en cours (ou son bilan) s'affiche toujours ; les commandes, à l'arrêt.
                string consigne = cheval.Consigne, seance = cheval.TexteSeance;
                if (seance != null) consigne = consigne != null ? seance + "\n" + consigne : seance;
                interfaceJeu.AfficherConsigne(consigne);
                bool peutDescendre = cheval.PeutDescendre;
                interfaceJeu.AfficherInvite(peutDescendre ? $"[{toucheInteraction}] Descendre" : null, peutDescendre);
                if (peutDescendre && clavier != null && clavier[toucheInteraction].wasPressedThisFrame) cheval.Descendre();
                return;
            }

            CoffrePose.ToucheRamasser = reglages.toucheLacherSeau.ToString();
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
            Cheval.ToucheDesseller = reglages.toucheLacherSeau.ToString();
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
                if (mains.PouleTenue)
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
            Animal animal = null;
            // Rayon droit devant la caméra, c'est-à-dire au centre de l'écran.
            var rayon = new Ray(cameraJoueur.transform.position, cameraJoueur.transform.forward);
            float portee = Mathf.Max(porteeInteraction, porteeInspection);
            bool vise = RayonVisee(rayon, portee, out RaycastHit impact);
            if (vise)
            {
                animal = impact.collider.GetComponentInParent<Animal>();
                if (impact.distance <= porteeInteraction)
                    cible = impact.collider.GetComponentInParent<IInteractif>();
            }
            // Le cheval se vise en entier : il suffit de le regarder (la boîte de son modèle, pas seulement la capsule de son corps), sauf si quelque chose d'autre est devant.
            if (cible is not Cheval)
            {
                var regarde = Cheval.Regarde(rayon, portee, out float distanceCheval);
                if (regarde && (!vise || distanceCheval < impact.distance + 0.3f))
                {
                    if (!animal) animal = regarde;
                    if (distanceCheval <= porteeInteraction && (cible == null || distanceCheval < impact.distance)) cible = regarde;
                }
            }
            // Le tutoriel n'a pas encore expliqué [E] (sauf pour cet objet-là) : rien à utiliser.
            if (cible != null && !ActionsJoueur.PeutUtiliser(cible)) cible = null;
            if (cible is not IActionsRoue) appuiRoue = null;

            // Pendant un mini-jeu (le lavage du cheval…), la fiche de la bête cache la scène : elle disparaît.
            interfaceJeu.AfficherInspection(mains.MiniJeuEnCours ? null : animal);

            // Une poule dans les bras : on ne fait rien d'autre que la poser.
            if (mains.PouleTenue)
            {
                interfaceJeu.AfficherConsigne(null);
                // Sauf un véhicule qui transporte des poules (la benne du pick-up, la remorque) : on y met la poule ([E]).
                if (cible is ITransportePoules)
                {
                    string texteVehicule = cible.Decrire(mains, out bool peutMettre);
                    interfaceJeu.AfficherInvite(peutMettre ? $"[{toucheInteraction}] {texteVehicule}" : texteVehicule, peutMettre);
                    if (peutMettre && clavier != null && clavier[toucheInteraction].wasPressedThisFrame) cible.Interagir(mains);
                    return;
                }
                interfaceJeu.AfficherInvite($"[{reglages.toucheLacherSeau}] Poser la poule (dans un poulailler, elle y vivra)", true);
                return;
            }

            // Pendant un geste, seule sa consigne éventuelle s'affiche (en bas de l'écran).
            interfaceJeu.AfficherConsigne(mains.Occupe ? mains.Consigne : null);
            if (mains.Occupe)
            {
                interfaceJeu.AfficherInvite(null, false);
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
            if (cible == null && mains.BeteMenee)
            {
                var bete = mains.BeteMenee;
                string raison = bete.PasDeLacher();
                interfaceJeu.AfficherInvite(raison == null ? bete.TexteLacher : $"{bete.Nom} te suit : {char.ToLower(raison[0])}{raison.Substring(1)}", raison == null);
                return;
            }
            if (cible == null)
            {
                interfaceJeu.AfficherInvite(null, false);
                return;
            }

            // Un commerçant fermé à cette heure : on ne peut pas lui parler.
            var horaires = HorairesDe(cible);
            if (horaires && !horaires.Ouvert)
            {
                interfaceJeu.AfficherInvite(horaires.Invite, false);
                return;
            }

            string texte = cible.Decrire(mains, out bool peutAgir);
            // Ce qui propose plusieurs actions : appui court = l'action habituelle (au relâchement), appui long = la roue d'actions.
            if (cible is IActionsRoue roue && clavier != null)
            {
                string indice = $"maintiens [{toucheInteraction}] : actions";
                interfaceJeu.AfficherInvite(peutAgir ? $"[{toucheInteraction}] {texte}    ({indice})" : texte == null ? indice : $"{texte}    ({indice})", true);
                var touche = clavier[toucheInteraction];
                if (touche.wasPressedThisFrame)
                {
                    appuiRoue = roue;
                    debutAppui = Time.time;
                }
                if (appuiRoue == roue && touche.isPressed && Time.time - debutAppui >= delaiRoue)
                {
                    appuiRoue = null;
                    RoueActions.Ouvrir(mains, roue.ActionsRoue(mains), toucheInteraction);
                }
                else if (appuiRoue == roue && touche.wasReleasedThisFrame)
                {
                    appuiRoue = null;
                    if (peutAgir) cible.Interagir(mains);
                }
                return;
            }
            interfaceJeu.AfficherInvite(peutAgir ? $"[{toucheInteraction}] {texte}" : texte, peutAgir);

            if (peutAgir && clavier != null && clavier[toucheInteraction].wasPressedThisFrame)
                cible.Interagir(mains);
        }

        // La roue d'actions : la cible dont on a pressé la touche, et depuis quand.
        IActionsRoue appuiRoue;
        float debutAppui;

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

        void SeuleAction(string action, System.Action agir, Keyboard clavier)
        {
            interfaceJeu.AfficherInspection(null);
            interfaceJeu.AfficherConsigne(null);
            interfaceJeu.AfficherInvite($"[{toucheInteraction}] {action}", true);
            if (clavier != null && clavier[toucheInteraction].wasPressedThisFrame) agir();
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
