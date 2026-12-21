using UnityEngine;

namespace Ranch
{
    // Les heures d'ouverture d'un commerçant (acheteur de bêtes, magasin, agence…), posées sur lui :
    // fermé, il dit seulement qu'il est fermé et quand il ouvre, et son menu ouvert se referme à la
    // fermeture. Lu par Interaction et par les menus (MenuPnj), pour tous les commerces.
    public class HorairesOuverture : MonoBehaviour
    {
        [Tooltip("Heure d'ouverture.")]
        [Range(0f, 24f)] [SerializeField] float ouverture = 6f;
        [Tooltip("Heure de fermeture. Plus petite que l'ouverture : ouvert la nuit (ex. 18 → 4). Égale : ouvert toute la journée.")]
        [Range(0f, 24f)] [SerializeField] float fermeture = 22f;
        [Tooltip("Ouvert à minuit, quand l'horloge est arrêtée en attendant que le joueur aille dormir.")]
        [SerializeField] bool ouvertAMinuit;
        [SerializeField] Temps temps;

        // C'EST FERMÉ (2026-12-21, Benjamin : « je pouvais plus interagir avec le commerçant… il faut un feedback ») : on lui parle, il le dit (dialogue
        // « MagasinFerme », Ranch > Dialogues, Systèmes). Seulement ceux qui tiennent un commerce : les hommes des clans ont aussi ce composant.
        public const string Noeud = "MagasinFerme";
        public float Ouverture => ouverture;

        DialoguePnj dialogue;
        bool cherche;
        public DialoguePnj DialogueFerme
        {
            get
            {
                if (cherche) return dialogue;
                cherche = true;
                var vendeur = GetComponentInChildren<VendeurMenu>();
                if (!GetComponentInChildren<NegociationCommercant>() && !GetComponentInChildren<Acheteur>() && !(vendeur && vendeur.ABoutique)) return null;
                return dialogue = vendeur ? vendeur.SonDialogue : GetComponentInChildren<DialoguePnj>();
            }
        }

        public void DireFerme(Mains mains)
        {
            var d = DialogueFerme;
            string avant = d.NoeudImpose;
            d.NoeudImpose = Noeud;
            d.Interagir(mains);
            d.NoeudImpose = avant;
        }

        [Yarn.Unity.YarnFunction("heure_ouverture"), MotDialogue("HeureOuverture", "l'heure à laquelle ce commerçant ouvre")]
        public static string MotOuverture()
        {
            var h = PontYarn.PnjObjetEnCours ? PontYarn.PnjObjetEnCours.GetComponentInParent<HorairesOuverture>() : null;
            return Temps.FormatHeure(h ? h.ouverture : 6f);
        }

        void Awake()
        {
            if (!temps) temps = FindAnyObjectByType<Temps>();
        }

        public bool Ouvert
        {
            get
            {
                if (!temps) return true;
                float heure = temps.Heure;
                if (temps.Minuit) return ouvertAMinuit;
                if (Mathf.Approximately(ouverture, fermeture)) return true;
                return ouverture < fermeture
                    ? heure >= ouverture && heure < fermeture
                    : heure >= ouverture || heure < fermeture;
            }
        }
    }
}
