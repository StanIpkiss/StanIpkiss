using UnityEngine;
using UnityEngine.InputSystem;

namespace Ranch
{
    // Ce qu'on fait d'un objet à poser tenu en main (voir ObjetAPoser) :
    // - un abreuvoir : son emprise suit le regard, au sol, verte s'il tient dans un pâturage sans être
    //   sur un objet (les autres abreuvoirs compris), rouge sinon ; [R] le tourne, [E] le pose : c'est un
    //   abreuvoir de plus pour ce pâturage, vide (sauf relié à la source : toujours plein) ;
    // - un râtelier : [E] en visant celui d'un pâturage l'installe à sa place.
    // (Les terrains ne passent pas par l'inventaire : ils s'installent depuis le PC de la propriété.)
    // Tant qu'il est en main, [E] ne sert qu'à ça (la touche de sa case le range ; le magasin reste accessible
    // en rangeant l'objet).
    public class PoseObjets : MonoBehaviour
    {
        [SerializeField] ReglagesRanch reglages;
        [SerializeField] Mains mains;
        [SerializeField] InterfaceJeu interfaceJeu;
        [SerializeField] Key toucheTourner = Key.R;
        [Tooltip("Distance max du sol visé pour poser.")]
        [SerializeField] float portee = 40f;
        [Tooltip("Distance max de l'abreuvoir ou du râtelier visé pour l'installer.")]
        [SerializeField] float porteeInstallation = 4f;

        [Header("Abreuvoirs (prefabs posés tels quels)")]
        [SerializeField] Abreuvoir modeleSimple;
        [SerializeField] Abreuvoir modeleDouble;
        [SerializeField] Abreuvoir modeleSource;

        [Header("Contour")]
        [SerializeField] LineRenderer contour;
        [SerializeField] Color couleurValide = new Color(0.3f, 0.9f, 0.3f);
        [SerializeField] Color couleurInvalide = new Color(0.95f, 0.25f, 0.2f);

        float rotation;
        int frameGeree;
        Key touche;
        // L'aperçu de l'objet à sa future place (le contour montre la place qu'il prend).
        readonly Fantome apercu = new Fantome();

        void Awake() => contour.enabled = false;

        // Le contour et l'aperçu disparaissent dès qu'on ne pose plus (objet rangé, menu, véhicule…).
        void LateUpdate()
        {
            if (frameGeree == Time.frameCount) return;
            contour.enabled = false;
            apercu.Cacher();
        }

        // Vrai si un objet à poser est en main : l'interaction habituelle est alors remplacée.
        public bool Gerer(Ray regard, Keyboard clavier, Key toucheInteraction)
        {
            contour.enabled = false;
            apercu.Cacher();
            if (mains.Inventaire.EnMain is not ObjetAPoser objet) return false;
            frameGeree = Time.frameCount;
            touche = toucheInteraction;
            bool agir = clavier != null && clavier[toucheInteraction].wasPressedThisFrame;
            string ranger = $"[{mains.Inventaire.Touche(objet)}] ranger";
            switch (objet.Type)
            {
                case TypeObjet.GrandRatelier:
                    Installer(objet, regard, agir, ranger);
                    break;
                case TypeObjet.AbreuvoirSimple:
                case TypeObjet.AbreuvoirDouble:
                case TypeObjet.AbreuvoirSource:
                    if (clavier != null && clavier[toucheTourner].wasPressedThisFrame) rotation = (rotation + 90f) % 360f;
                    PlacerAbreuvoir(objet, regard, agir, ranger);
                    break;
            }
            return true;
        }

        // ───── Abreuvoir, râtelier : sur celui d'un pâturage ─────

        void Installer(ObjetAPoser objet, Ray regard, bool agir, string ranger)
        {
            string nom = ObjetAPoser.Nom(objet);
            Paturage paturage = null;
            if (Physics.Raycast(regard, out RaycastHit impact, porteeInstallation, ~0, QueryTriggerInteraction.Ignore))
            {
                var abreuvoir = impact.collider.GetComponentInParent<Abreuvoir>();
                var ratelier = impact.collider.GetComponentInParent<Ratelier>();
                foreach (var p in Paturage.Tous)
                    if ((abreuvoir && p.Abreuvoir == abreuvoir) || (ratelier && p.Ratelier == ratelier)) paturage = p;
            }
            string refus = !paturage ? $"{nom} : vise le râtelier d'un pâturage"
                : paturage.Ratelier.Amelioration >= 1 ? "Ce pâturage a déjà un grand râtelier" : null;
            if (refus != null)
            {
                interfaceJeu.AfficherInvite($"{refus}    {ranger}", false);
                return;
            }
            interfaceJeu.AfficherInvite($"[{touche}] Installer : {nom}    {ranger}", true);
            if (!agir) return;
            paturage.Ratelier.Ameliorer();
            mains.Inventaire.Retirer(objet);
            interfaceJeu.AfficherMessage($"{nom} installé");
        }

        // ───── Abreuvoir : où l'on veut dans un pâturage, pas sur un objet ─────

        void PlacerAbreuvoir(ObjetAPoser objet, Ray regard, bool agir, string ranger)
        {
            string nom = ObjetAPoser.Nom(objet);
            string tourner = $"[{toucheTourner}] tourner";
            if (!Physics.Raycast(regard, out RaycastHit impact, portee, ~0, QueryTriggerInteraction.Ignore))
            {
                interfaceJeu.AfficherInvite($"{nom} : vise le sol d'un pâturage    {ranger}", false);
                return;
            }
            var paturage = Paturage.Contenant(impact.point);
            if (!paturage)
            {
                interfaceJeu.AfficherInvite($"{nom} : vise le sol d'un pâturage    {ranger}", false);
                return;
            }
            var abreuvoir = Modele(Genre(objet.Type));
            if (!abreuvoir)
            {
                interfaceJeu.AfficherInvite($"{nom} : pas de modèle d'abreuvoir dans cette scène    {ranger}", false);
                return;
            }
            var forme = abreuvoir.FormeLocale;
            Vector2 centreLocal = new Vector2(forme.center.x, forme.center.z), taille = new Vector2(forme.size.x, forme.size.z);

            // Le regard tient le centre de l'emprise, comme pour un terrain.
            Vector3 sol = new Vector3(Mathf.Round(impact.point.x * 2f) / 2f, impact.point.y, Mathf.Round(impact.point.z * 2f) / 2f);
            var tour = Quaternion.Euler(0f, rotation, 0f);
            Vector3 position = sol - tour * new Vector3(centreLocal.x, 0f, centreLocal.y);
            position.y = paturage.transform.position.y;
            Rect rectangle = Deplacable.Rectangle(position, rotation, centreLocal, taille);

            string refus = RefusPlaceAbreuvoir(paturage, rectangle, sol.y, position, tour, forme);
            Tracer(rectangle, sol.y + 0.15f, refus == null ? couleurValide : couleurInvalide);
            apercu.Montrer(abreuvoir.gameObject, position, tour);
            if (refus != null)
            {
                interfaceJeu.AfficherInvite($"{nom} : {refus}    {tourner}    {ranger}", false);
                return;
            }
            interfaceJeu.AfficherInvite($"[{touche}] Poser : {nom}    {tourner}    {ranger}", true);
            if (!agir) return;

            AjouterAbreuvoir(paturage, Genre(objet.Type), position, tour, 0f);
            mains.Inventaire.Retirer(objet);
            interfaceJeu.AfficherMessage($"{nom} posé");
        }

        public static GenreAbreuvoir Genre(TypeObjet type) => type switch
        {
            TypeObjet.AbreuvoirDouble => GenreAbreuvoir.Double,
            TypeObjet.AbreuvoirSource => GenreAbreuvoir.Source,
            _ => GenreAbreuvoir.Simple,
        };

        // Le prefab de chaque sorte d'abreuvoir (aussi lu par le magasin pour afficher les contenances).
        public Abreuvoir Modele(GenreAbreuvoir genre) => genre switch
        {
            GenreAbreuvoir.Double => modeleDouble,
            GenreAbreuvoir.Source => modeleSource,
            _ => modeleSimple,
        };

        // Un abreuvoir de plus dans le pâturage, de son prefab (forme, contenance, mini-jeu de versement),
        // avec son eau. Sert aussi au rechargement d'une sauvegarde.
        public Abreuvoir AjouterAbreuvoir(Paturage paturage, GenreAbreuvoir genre, Vector3 position, Quaternion rotation, float eau, float stockCiterne = 0f)
        {
            var modele = Modele(genre);
            if (!modele) return null;
            var nouveau = Instantiate(modele, position, rotation, paturage.transform);
            nouveau.name = modele.name;
            nouveau.Restaurer(eau);
            nouveau.RestaurerCiterne(stockCiterne);
            return nouveau;
        }

        // Tout entier dans le pâturage, et rien de solide là où sera sa forme (abreuvoir, râtelier, objet posé,
        // clôture…) : la boîte vérifiée est celle de ses meshes, tournée comme lui, à peine réduite pour qu'on
        // puisse le coller à un autre. Les bêtes (elles s'écartent), le joueur et le sol ne comptent pas.
        string RefusPlaceAbreuvoir(Paturage paturage, Rect rectangle, float hauteurSol, Vector3 position, Quaternion tour, Bounds forme)
        {
            foreach (var coin in new[] { rectangle.min, rectangle.max, new Vector2(rectangle.xMin, rectangle.yMax), new Vector2(rectangle.xMax, rectangle.yMin) })
                if (!paturage.Contient(new Vector3(coin.x, hauteurSol, coin.y))) return "il doit tenir dans le pâturage";

            const float marge = 0.03f, auDessusDuSol = 0.05f;
            float bas = Mathf.Max(forme.min.y, auDessusDuSol), haut = Mathf.Max(forme.max.y, bas + 0.1f);
            var centreLocal = new Vector3(forme.center.x, (bas + haut) / 2f, forme.center.z);
            var centre = new Vector3(position.x, hauteurSol, position.z) + tour * centreLocal;
            var demiTaille = new Vector3(Mathf.Max(0.01f, forme.extents.x - marge), (haut - bas) / 2f, Mathf.Max(0.01f, forme.extents.z - marge));
            foreach (var collider in Physics.OverlapBox(centre, demiTaille, tour, ~0, QueryTriggerInteraction.Ignore))
            {
                if (collider.GetComponentInParent<Boeuf>() || collider.CompareTag("Player")) continue;
                return "la place est prise";
            }
            return null;
        }

        void Tracer(Rect rectangle, float y, Color couleur)
        {
            contour.enabled = true;
            contour.positionCount = 4;
            contour.loop = true;
            contour.SetPositions(new[]
            {
                new Vector3(rectangle.xMin, y, rectangle.yMin), new Vector3(rectangle.xMax, y, rectangle.yMin),
                new Vector3(rectangle.xMax, y, rectangle.yMax), new Vector3(rectangle.xMin, y, rectangle.yMax),
            });
            contour.material.color = couleur;
        }
    }
}
