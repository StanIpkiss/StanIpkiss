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
        [SerializeField] Chien chien;
        [Tooltip("Pose des véhicules, terrains, abreuvoirs et râteliers tenus en main.")]
        [SerializeField] PoseObjets pose;
        [SerializeField] Key toucheInteraction = Key.E;
        [Tooltip("Distance max pour utiliser un objet avec [E].")]
        [SerializeField] float porteeInteraction = 3f;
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
            // La pancarte en main ou au volant : une seule action, la même touche pour en sortir.
            if (mains.Pancarte)
            {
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
                interfaceJeu.AfficherConsigne(cheval.Consigne);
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
            if (RayonVisee(rayon, portee, out RaycastHit impact))
            {
                animal = impact.collider.GetComponentInParent<Animal>();
                if (impact.distance <= porteeInteraction)
                    cible = impact.collider.GetComponentInParent<IInteractif>();
            }
            // Le tutoriel n'a pas encore expliqué [E] (sauf pour cet objet-là) : rien à utiliser.
            if (cible != null && !ActionsJoueur.PeutUtiliser(cible)) cible = null;

            interfaceJeu.AfficherInspection(animal);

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
                OrdreAuChien(rayon, clavier);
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
            interfaceJeu.AfficherInvite(peutAgir ? $"[{toucheInteraction}] {texte}" : texte, peutAgir);

            if (peutAgir && clavier != null && clavier[toucheInteraction].wasPressedThisFrame)
                cible.Interagir(mains);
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

        // Rien à utiliser devant soi : si on regarde un pâturage, on peut y envoyer le troupeau.
        // Ce que le rayon touche, mais le chien ne cache pas ce qu'il y a derrière lui : s'il se tient devant une porte, un
        // coffre ou une bête, c'est eux qu'on vise (on ne peut lui parler que s'il n'y a rien d'autre à utiliser derrière).
        bool RayonVisee(Ray rayon, float portee, out RaycastHit impact)
        {
            // Sans allocation (appelé à chaque image) : un tampon réutilisé, trié par distance à la main (peu d'impacts).
            int nombre = Physics.RaycastNonAlloc(rayon, impacts, portee, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 1; i < nombre; i++)
            {
                var courant = impacts[i];
                int j = i - 1;
                while (j >= 0 && impacts[j].distance > courant.distance) { impacts[j + 1] = impacts[j]; j--; }
                impacts[j + 1] = courant;
            }
            impact = default;
            if (nombre == 0) return false;
            impact = impacts[0];
            bool chienVise = false;
            for (int i = 0; i < nombre; i++)
            {
                bool estChien = impacts[i].collider.GetComponentInParent<Chien>() != null;
                if (i == 0) chienVise = estChien;
                if (!estChien)
                {
                    if (chienVise) { impact = impacts[i]; chienVise = false; }
                    break;
                }
                // Un chien touché : on regarde si quelque chose d'utilisable est derrière avant de le choisir.
            }
            if (chienVise)
            {
                for (int i = 0; i < nombre; i++)
                    if (!impacts[i].collider.GetComponentInParent<Chien>() && impacts[i].distance <= porteeInteraction
                        && impacts[i].collider.GetComponentInParent<IInteractif>() != null) { impact = impacts[i]; break; }
            }
            return true;
        }

        // Tampon des impacts du rayon de visée (réutilisé à chaque image).
        readonly RaycastHit[] impacts = new RaycastHit[32];

        void OrdreAuChien(Ray rayon, Keyboard clavier)
        {
            Paturage vise = null;
            if (Physics.Raycast(rayon, out RaycastHit impact, reglages.porteeOrdreChien, ~0, QueryTriggerInteraction.Ignore))
                vise = Paturage.Contenant(impact.point);
            // Pas de chien dans un niveau à un seul pâturage.
            if (!vise || !chien || !chien.isActiveAndEnabled || !chien.Disponible || chien.TroupeauDejaDans(vise))
            {
                interfaceJeu.AfficherInvite(null, false);
                return;
            }
            if (!chien.AssezDePlace(vise))
            {
                interfaceJeu.AfficherInvite($"Pas assez de place pour tout le troupeau ({vise.CapaciteBetes} bêtes max)", false);
                return;
            }
            interfaceJeu.AfficherInvite($"[{reglages.toucheChien}] Chien : mener le troupeau ici", true);
            if (clavier != null && clavier[reglages.toucheChien].wasPressedThisFrame) chien.MenerTroupeau(vise);
        }
    }
}
