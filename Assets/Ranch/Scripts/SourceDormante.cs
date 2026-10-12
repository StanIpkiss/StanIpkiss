using UnityEngine;

namespace Ranch
{
    // Source à eau dormante : un bassin d'eau calme, sans jet. On y remplit le
    // seau en le plongeant, comme en vrai : un seau vide FLOTTE, donc droit on
    // ne peut pas l'enfoncer et rien n'entre. Il faut le descendre jusqu'à l'eau
    // (hauteur) puis le pencher (inclinaison) pour que le bord passe sous la
    // surface : l'eau entre par là. Plus il se remplit, plus il s'enfonce.
    [DefaultExecutionOrder(50)]
    public class SourceDormante : PointEauMiniJeu
    {
        [Header("Eau dormante (repère local)")]
        [SerializeField] float hauteurSurface = 0.35f;
        [Tooltip("De combien le seau s'enfonce sous la surface : vide → plein.")]
        [SerializeField] Vector2 enfoncement = new Vector2(0.04f, 0.2f);
        [Tooltip("Profondeur du bord sous la surface pour un remplissage au débit maximal.")]
        [SerializeField] float profondeurDebitMax = 0.08f;
        [Tooltip("Au-delà de cette inclinaison, l'ouverture regarde vers le bas : l'eau n'entre plus.")]
        [SerializeField] float inclinaisonMax = 110f;

        bool touchaitLEau;

        void Start()
        {
            sonEau.clip = SonsEau.Ecoulement;
            sonEau.loop = true;
            sonEau.volume = 0f;
            sonEau.Play();
        }

        // Flottaison : le fond du seau ne descend pas plus bas que son enfoncement,
        // qui dépend de l'eau qu'il contient déjà.
        protected override float HauteurMinimale(float inclinaisonActuelle)
        {
            float remplissage = recipient ? recipient.Eau / recipient.Capacite : 0f;
            float fond = hauteurSurface - Mathf.Lerp(enfoncement.x, enfoncement.y, remplissage);
            float hauteurRecipient = recipient ? recipient.HauteurTotale : 0f;
            return Mathf.Max(limitesHauteur.x, fond + hauteurRecipient * Mathf.Cos(inclinaisonActuelle * Mathf.Deg2Rad));
        }

        protected override void FaireCoulerEau()
        {
            float volumeCible = 0f;
            if (actif && recipient)
            {
                LireRecipient(out Vector2 ouverture, out Vector2 axe);
                Vector2 travers = new Vector2(axe.y, -axe.x);
                Vector2 bord = ouverture - travers * Mathf.Sign(Vector2.Dot(travers, Vector2.up)) * recipient.RayonOuverture;
                Vector2 fond = ouverture - axe * recipient.HauteurTotale;
                float pointBas = Mathf.Min(bord.y, fond.y - Mathf.Abs(travers.y) * recipient.RayonOuverture);

                // Le seau touche l'eau : petite gerbe et « plouf ».
                bool toucheLEau = pointBas < hauteurSurface;
                if (toucheLEau && !touchaitLEau)
                {
                    Eclabousser(VersMonde(new Vector2(ouverture.x, hauteurSurface)), 600f);
                    sonEau.PlayOneShot(SonsEau.Plouf, 0.5f);
                }
                touchaitLEau = toucheLEau;

                // L'eau entre par le bord le plus bas, s'il est sous la surface et que l'ouverture ne regarde pas vers le bas.
                float profondeur = hauteurSurface - bord.y;
                float ouvertureVersLeHaut = Mathf.Clamp01((inclinaisonMax - Vector2.Angle(axe, Vector2.up)) / 20f);
                float facteur = Mathf.Clamp01(profondeur / profondeurDebitMax) * ouvertureVersLeHaut;
                if (facteur > 0f && recipient.Remplir(recipient.DebitRemplissage * facteur * Time.deltaTime) > 0f)
                {
                    Eclabousser(VersMonde(new Vector2(bord.x, hauteurSurface)), 70f * facteur);
                    volumeCible = 0.6f * facteur;
                    // Comme une bouteille qu'on remplit : la note monte avec le niveau.
                    sonEau.pitch = Mathf.Lerp(1f, 1.7f, recipient.Eau / recipient.Capacite);
                }
            }
            else touchaitLEau = false;
            sonEau.volume = Mathf.MoveTowards(sonEau.volume, volumeCible, Time.deltaTime * 3f);
        }
    }
}
