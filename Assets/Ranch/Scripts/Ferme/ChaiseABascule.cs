using UnityEngine;
using UnityEngine.InputSystem;

namespace Ranch
{
    // Une chaise à bascule : [E] pour s'y asseoir, [E] pour se lever. Assis, elle se balance doucement et la vue suit
    // le mouvement ; [Z] (en avant) la fait balancer plus fort, [S] la freine. On peut regarder autour de soi, changer
    // d'objet ou fumer. Relevé, elle se balance encore un peu avant de s'arrêter.
    // Le modèle (prefab Ferme/ChaiseABascule) : la partie qui bascule roule sur ses patins (arcs de cercle).
    public class ChaiseABascule : MonoBehaviour, IInteractif
    {
        [Header("Modèle")]
        [Tooltip("Tout ce qui bascule (patins, assise, dossier) : pivot au sol, sous le milieu des patins.")]
        [SerializeField] Transform bascule;
        [Tooltip("Où sont les yeux du joueur assis (dans la partie qui bascule) ; son axe Z regarde devant la chaise.")]
        [SerializeField] Transform yeux;
        [Tooltip("Rayon des patins (m) : la chaise roule dessus sans glisser.")]
        [SerializeField, Min(0.1f)] float rayonPatins = 1.2f;
        [Tooltip("Où le joueur se retrouve en se levant, devant la chaise (m).")]
        [SerializeField] float distanceLever = 0.9f;

        [Header("Balancement")]
        [Tooltip("Amplitude (degrés) assis, sans rien faire.")]
        [SerializeField, Min(0f)] float amplitudeAssis = 5f;
        [Tooltip("Amplitude (degrés) en poussant fort ([Z] maintenu).")]
        [SerializeField, Min(0f)] float amplitudeForte = 11f;
        [Tooltip("Secondes pour un aller-retour.")]
        [SerializeField, Min(0.2f)] float periode = 2.4f;
        [Tooltip("Secondes pour que le balancement change d'amplitude (on pousse, on freine).")]
        [SerializeField, Min(0.05f)] float reactivite = 1.2f;
        [Tooltip("Secondes pour que la chaise vide s'arrête.")]
        [SerializeField, Min(0.05f)] float arretVide = 2.5f;
        [Tooltip("Part du balancement que suit la tête (0 = la vue ne penche pas, 1 = autant que la chaise).")]
        [SerializeField, Range(0f, 1f)] float suiviTete = 0.7f;

        Mains assis;
        Transform corps;
        CharacterController controleur;
        float amplitude, phase, angle;

        // La partie qui bascule : un PNJ assis y est posé et se balance avec elle.
        public Transform Bascule => bascule;

        // Un PNJ y est assis (Stanley…) : elle se balance doucement et on ne peut pas s'y asseoir.
        public bool OccupeeParUnPnj { get; set; }

        public string Decrire(Mains mains, out bool peutAgir)
        {
            peutAgir = false;
            if (OccupeeParUnPnj) return "Occupée";
            if (mains.BeteMenee) return $"Les mains sont prises par le licol de {mains.BeteMenee.Nom}";
            if (mains.Brouette) return mains.LibererBrouette;
            if (mains.PouleTenue) return "Pose d'abord la poule";
            if (mains.Tuyau) return "Range d'abord le tuyau de la citerne";
            peutAgir = true;
            return "S'asseoir";
        }

        public void Interagir(Mains mains)
        {
            assis = mains;
            corps = mains.Joueur.transform;
            controleur = corps.GetComponent<CharacterController>();
            controleur.enabled = false;
            // On s'assoit face à l'avant de la chaise.
            corps.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            mains.Siege = this;
        }

        // Debout, devant la chaise.
        public void Lever()
        {
            if (!assis) return;
            corps.position = transform.position + transform.forward * distanceLever + Vector3.up * 0.05f;
            controleur.enabled = true;
            assis.Siege = null;
            assis = null;
        }

        void Update()
        {
            float voulue = 0f, delai = arretVide;
            if (assis)
            {
                var clavier = Keyboard.current;
                bool pousse = clavier != null && clavier.wKey.isPressed, freine = clavier != null && clavier.sKey.isPressed;
                voulue = freine ? 0f : pousse ? amplitudeForte : amplitudeAssis;
                delai = reactivite;
            }
            else if (OccupeeParUnPnj)
            {
                voulue = amplitudeAssis;
                delai = reactivite;
            }
            amplitude = Mathf.Lerp(amplitude, voulue, 1f - Mathf.Exp(-Time.deltaTime / delai));
            phase = (phase + Time.deltaTime / periode * Mathf.PI * 2f) % (Mathf.PI * 2f);
            angle = amplitude * Mathf.Sin(phase);
            Rouler(angle);
        }

        // La partie qui bascule roule sur ses patins : elle tourne de « degres » autour de l'axe X, et le centre des
        // arcs avance d'autant de patin déroulé (sans glisser).
        void Rouler(float degres)
        {
            if (!bascule) return;
            var rotation = Quaternion.Euler(degres, 0f, 0f);
            Vector3 centre = new Vector3(0f, rayonPatins, rayonPatins * degres * Mathf.Deg2Rad);
            bascule.SetLocalPositionAndRotation(centre + rotation * new Vector3(0f, -rayonPatins, 0f), rotation);
        }

        // Le joueur suit ses yeux sur la chaise, et sa tête penche avec elle (par-dessus son regard à la souris).
        void LateUpdate()
        {
            if (!assis || !yeux) return;
            var camera = assis.CameraJoueur;
            corps.position += yeux.position - camera.position;
            // Joueur remet l'inclinaison de la caméra à chaque image : on y ajoute celle de la chaise, sans cumuler.
            camera.rotation = Quaternion.AngleAxis(angle * suiviTete, transform.right) * camera.rotation;
        }

        void OnDisable() => Lever();
    }
}
