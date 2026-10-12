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

        void Update()
        {
            // On lit la pancarte sur place : on peut tourner la tête mais pas marcher.
            joueur.DeplacementBloque = mains.Occupe || mains.Vehicule || mains.Pancarte;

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

            var recipient = mains.Recipient;
            // La même touche lâche ce qu'on tient : la bête menée, la brouette poussée, sinon le seau ou la bonbonne.
            if (clavier != null && !mains.Occupe && clavier[reglages.toucheLacherSeau].wasPressedThisFrame)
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
            if (Physics.Raycast(rayon, out RaycastHit impact, portee, ~0, QueryTriggerInteraction.Ignore))
            {
                animal = impact.collider.GetComponentInParent<Animal>();
                if (impact.distance <= porteeInteraction)
                    cible = impact.collider.GetComponentInParent<IInteractif>();
            }

            interfaceJeu.AfficherInspection(animal);

            // Une poule dans les bras : on ne fait rien d'autre que la poser.
            if (mains.PouleTenue)
            {
                interfaceJeu.AfficherConsigne(null);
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
            if (pose && pose.Gerer(rayon, clavier, toucheInteraction)) return;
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
                interfaceJeu.AfficherInvite(raison == null ? $"[{reglages.toucheLacherSeau}] Lâcher {bete.Nom} ici" : $"{bete.Nom} te suit : {char.ToLower(raison[0])}{raison.Substring(1)}", raison == null);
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
