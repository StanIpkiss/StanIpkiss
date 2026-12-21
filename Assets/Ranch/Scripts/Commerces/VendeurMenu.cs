using UnityEngine;

namespace Ranch
{
    // Un PNJ qui vend quelque chose (objets, terrains, bêtes) : [E] ouvre son menu.
    // S'il a un dialogue (sa fiche d'apparence en a un, 2026-11-11, Benjamin : « il doit afficher le système de dialogue ») : [E] lui
    // PARLE, toujours ; sa boutique s'ouvre depuis le dialogue (action « Ouvrir sa boutique », PontYarn), comme le boucher pour la vente.
    public class VendeurMenu : MonoBehaviour, IInteractif
    {
        [SerializeField] MenuPnj menu;
        [Tooltip("Texte de l'invite quand on le regarde.")]
        [SerializeField] string invite = "Acheter";

        // Il a un dialogue : [E] lui parle (rien pendant une conversation en cours : depuis le 2026-11-30 le joueur peut marcher pendant une
        // réplique ; avant, [E] sur lui ouvrait sa boutique tout de suite parce qu'il ne « pouvait pas parler »).
        public string Decrire(Mains mains, out bool peutAgir)
        {
            var dialogue = Dialogue();
            if (dialogue && dialogue.Projet) { peutAgir = dialogue.PeutParler && dialogue.Proche(mains); return "Parler"; }   // il faut être près de lui
            peutAgir = true;
            return invite;
        }

        public void Interagir(Mains mains)
        {
            var dialogue = Dialogue();
            if (dialogue && dialogue.Projet) { if (dialogue.PeutParler && dialogue.Proche(mains)) dialogue.Interagir(mains); }
            else OuvrirMenu(mains);
        }

        // C'est LUI qui commence la conversation (le patron des Fox quand on entre dans son bureau) : pas besoin que le joueur soit tout près.
        // (2026-11-30) pas pendant que le joueur vise avec une arme : la conversation lui prendrait la souris en plein jeu
        public void Aborder(Mains mains)
        {
            if (Pistolet.JoueurVise) return;
            var dialogue = Dialogue();
            if (dialogue && dialogue.PeutParler) dialogue.Interagir(mains);
        }

        // Sa boutique (appelée aussi par le dialogue).
        public void OuvrirMenu(Mains mains)
        {
            if (!menu) menu = GetComponentInChildren<MenuPnj>(true);   // une boutique réglable posée sur le PNJ (Boutique)
            if (menu && mains) menu.Ouvrir(mains, GetComponentInParent<HorairesOuverture>());
        }

        // A-t-il vraiment une boutique (un menu de vente) ? Sans boutique ni dialogue (le promeneur), c'est un habitant comme un autre.
        public bool ABoutique => menu || GetComponentInChildren<MenuPnj>(true);

        // Le dialogue de sa fiche : posé tout seul sur son corps habillé (« Apparence ») la première fois. Sans dialogue de fiche : celui posé
        // en jeu (RecrutementPnj : le recrutement, 2026-11-27). Null : aucun.
        public DialoguePnj SonDialogue => Dialogue();
        DialoguePnj Dialogue()
        {
            var apparence = GetComponentInChildren<ApparencePnj>();
            if (!apparence || !apparence.Profil || !apparence.Profil.dialogue) return GetComponentInChildren<DialoguePnj>();
            return apparence.TryGetComponent(out DialoguePnj d) ? d : apparence.gameObject.AddComponent<DialoguePnj>();
        }
    }
}
