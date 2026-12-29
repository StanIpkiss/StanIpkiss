using UnityEngine;
using UnityEngine.InputSystem;

namespace Ranch
{
    // LA FAUX ET LE MARTEAU DE JOHN (essai « Le ranch qui grandit », 2026-12-29 ; Benjamin : « le joueur, il est tout seul […] et au fur et à mesure il pourra grandir ») : au début
    // il fait tout lui-même. En main, CLIC GAUCHE : un coup (gardé appuyé, il continue).
    //  - la faux : les touffes mûres du champ de foin, devant lui (ChampDeFoin) ;
    //  - le marteau : le chantier devant lui avance (Chantier).
    // Plus tard, il envoie un homme du PC à sa place. Rien devant : le geste se fait, sans effet.
    public class OutilDuJoueur : ObjetTenu
    {
        [SerializeField] GenreOutil genre = GenreOutil.Faux;
        [Tooltip("Comment il est tourné dans les mains (degrés, par rapport à la caméra).")]
        [SerializeField] Vector3 rotationEnMain = new Vector3(18f, -4f, 0f);
        [Header("Le geste (clic gauche)")]
        [Tooltip("Durée d'un coup (s).")]
        [SerializeField, Min(0.2f)] float duree = 0.85f;
        [Tooltip("Autour de quoi il tourne pendant le geste : vers les mains (repère de la caméra).")]
        [SerializeField] Vector3 pivot = new Vector3(0.05f, -0.35f, 0.15f);
        [Tooltip("De combien il tourne en prenant de l'élan, puis au bout du coup (degrés).")]
        [SerializeField] Vector3 elan = new Vector3(0f, 48f, 0f), fin = new Vector3(0f, -52f, 0f);
        [Header("Ce qu'il touche")]
        [Tooltip("La faux : à combien devant lui, et sur quel rayon (m). Le marteau : jusqu'où le chantier est à portée.")]
        [SerializeField, Min(0.2f)] float devant = 1.7f;
        [SerializeField, Min(0.2f)] float rayon = 1.45f;

        public override TypeObjet Type => genre == GenreOutil.Marteau ? TypeObjet.Marteau : TypeObjet.Faux;
        public override string Nom => genre == GenreOutil.Marteau ? "le marteau" : "la faux";

        Mains mains;
        float avance = -1f;   // < 0 : pas de geste ; sinon 0 → 1
        bool fait;
        const float Elan = 0.42f, Coup = 0.6f;   // (parts du geste : l'élan, puis le coup)

        public override void Sortir(Mains lesMains)
        {
            mains = lesMains;
            avance = -1f;
            base.Sortir(lesMains);
        }

        public override void Ranger()
        {
            avance = -1f;
            base.Ranger();
        }

        protected override void PlacerEnMain() => Placer(Quaternion.identity);

        void Placer(Quaternion tour) => transform.SetLocalPositionAndRotation(pivot + tour * (positionEnMain - pivot), tour * Quaternion.Euler(rotationEnMain));

        bool PeutUtiliser() => mains && Cursor.lockState == CursorLockMode.Locked && !mains.Occupe && !mains.MenuOuvert && !mains.Vehicule && !mains.Monture
                               && !mains.Siege && !DialoguePnj.DialogueBloquant && !PoingsJoueur.KO && ReferenceEquals(mains.Inventaire.EnMain, this);

        void Update()
        {
            if (!EnMain) return;
            if (avance < 0f)
            {
                var souris = Mouse.current;
                if (souris == null || !souris.leftButton.isPressed || !PeutUtiliser()) return;
                avance = 0f;
                fait = false;
            }
            avance += Time.deltaTime / duree;
            if (avance >= 1f)
            {
                avance = -1f;
                PlacerEnMain();
                return;
            }
            Quaternion a = Quaternion.Euler(elan), b = Quaternion.Euler(fin), tour;
            if (avance < Elan) tour = Quaternion.Slerp(Quaternion.identity, a, Mathf.SmoothStep(0f, 1f, avance / Elan));
            else if (avance < Coup)
            {
                float t = (avance - Elan) / (Coup - Elan);
                tour = Quaternion.Slerp(a, b, t * t);
            }
            else
            {
                if (!fait) { fait = true; Agir(); }
                tour = Quaternion.Slerp(b, Quaternion.identity, Mathf.SmoothStep(0f, 1f, (avance - Coup) / (1f - Coup)));
            }
            Placer(tour);
        }

        // Le point devant lui, au sol.
        Vector3 PointDevant
        {
            get
            {
                Vector3 avant = mains.CameraJoueur.forward;
                avant.y = 0f;
                return mains.Joueur.transform.position + (avant.sqrMagnitude > 0.001f ? avant.normalized : mains.Joueur.transform.forward) * devant;
            }
        }

        Chantier ChantierDevant()
        {
            Vector3 moi = mains.Joueur.transform.position, p = PointDevant;
            Vector2 debut = new Vector2(moi.x, moi.z), bout = new Vector2(p.x, p.z);
            foreach (var t in TravailRanch.Tous)
            {
                if (t is not Chantier c || c.Fini) continue;
                var place = c.Emprise;
                for (int i = 0; i <= 4; i++) if (place.Contient(Vector2.Lerp(debut, bout, i / 4f))) return c;
            }
            return null;
        }

        // Y a-t-il quelque chose à faire là où il regarde ? (le viseur s'ouvre : Interaction)
        public bool ADuTravail => EnMain && mains && (genre == GenreOutil.Marteau ? ChantierDevant() : ChampDeFoin.AFaucher(PointDevant, rayon));

        void Agir()
        {
            if (genre == GenreOutil.Faux) { ChampDeFoin.Faucher(PointDevant, rayon); return; }
            var chantier = ChantierDevant();
            if (chantier) chantier.Avancer(ForetRanch.Actuelle ? ForetRanch.Actuelle.Reglages.coupsDeJohn : 1);
        }

#if UNITY_EDITOR
        // Ses réglages de départ (le générateur) ; ensuite ils se règlent sur le prefab.
        public void Configurer(GenreOutil sonGenre, Vector3 position, Vector3 rotation, float saDuree, Vector3 sonPivot, Vector3 sonElan, Vector3 saFin, Sprite sonImage, Collider saPrise)
        {
            genre = sonGenre;
            positionEnMain = position;
            rotationEnMain = rotation;
            duree = saDuree;
            pivot = sonPivot;
            elan = sonElan;
            fin = saFin;
            image = sonImage;
            prise = saPrise;
        }
#endif
    }
}
