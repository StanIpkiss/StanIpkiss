using UnityEngine;

namespace Ranch
{
    // Le TÉLÉPHONE de John (prefab Objets/Telephone, 2026-11-18, tranche jouable étape 2) : TelephoneJoueur le sort et le range ([Tab]).
    // Sorti, il est levé devant la vue, du côté de la main libre (la droite, ou la gauche si la droite tient un objet), et cette main va
    // dessus (CorpsJoueur.MainDroiteSur : cinématique inverse du bras) : il est DANS la main, comme tout objet tenu (CLAUDE.md), et les
    // autres joueurs le voient. Son point de prise et sa place dans la vue se règlent ici, sur le prefab.
    public class Telephone : MonoBehaviour
    {
        [Header("Prise en main")]
        [Tooltip("Le point de prise : là où va le poignet (enfant du téléphone, sous son bas). Vide : 9 cm sous son centre, 2 cm derrière.")]
        [SerializeField] Transform pointDePrise;
        [Tooltip("Place du téléphone dans la vue (repère de la caméra : x à droite, y en haut, z devant), main DROITE ; la gauche est en miroir.")]
        [SerializeField] Vector3 positionDansLaVue = new Vector3(0.11f, -0.13f, 0.34f);
        [Tooltip("Rotation dans la vue (degrés), main droite : l'écran tourné vers les yeux, un peu penché.")]
        [SerializeField] Vector3 rotationDansLaVue = new Vector3(-28f, -12f, 0f);
        [Tooltip("Temps (s) pour le lever ou le baisser.")]
        [SerializeField, Min(0.01f)] float dureeGeste = 0.25f;
        [Tooltip("Distance (m) sous la vue d'où il monte (et où il redescend avant d'être rangé).")]
        [SerializeField, Min(0f)] float descente = 0.25f;

        float sorti;          // 0 rangé, 1 levé
        bool voulu;

        // Levé (ou en train de monter) ; faux une fois redescendu.
        public bool Visible => sorti > 0.001f;
        public bool Leve => sorti >= 0.999f;

        public void Lever(bool oui) => voulu = oui;

        // Placé devant la caméra, la main libre dessus. Appelé chaque image par TelephoneJoueur (avant le LateUpdate du corps).
        public void Placer(Transform camera, CorpsJoueur corps, bool corpsVisible)
        {
            sorti = Mathf.MoveTowards(sorti, voulu ? 1f : 0f, Time.deltaTime / dureeGeste);
            bool montre = sorti > 0.001f && camera;
            if (gameObject.activeSelf != montre) gameObject.SetActive(montre);
            if (!montre) return;

            bool gauche = corps && corps.MainLibreGauche;
            Vector3 p = positionDansLaVue;
            Vector3 r = rotationDansLaVue;
            if (gauche) { p.x = -p.x; r.y = -r.y; r.z = -r.z; }
            float k = Mathf.SmoothStep(0f, 1f, sorti);
            p.y -= descente * (1f - k);
            transform.SetPositionAndRotation(camera.TransformPoint(p), camera.rotation * Quaternion.Euler(r));

            // La main libre dessus (rien avec un objet à deux mains : le téléphone n'est alors pas sorti, voir TelephoneJoueur).
            if (!corps || !corpsVisible || !corps.MainLibreDisponible) return;
            corps.MainDroiteSur = PointDePrise;
            // L'écran est sur la face -Z (vers les yeux) ; la main est derrière, la paume tournée vers le téléphone (vers les yeux).
            corps.PaumeVers = -transform.forward;
            corps.DoigtsSens = transform.up;
        }

        Vector3 PointDePrise => pointDePrise ? pointDePrise.position : transform.position - transform.up * 0.09f + transform.forward * 0.02f;
    }
}
