using UnityEngine;
using UnityEngine.InputSystem;

namespace Ranch
{
    // Ce qu'on fait d'un objet à poser tenu en main (voir ObjetAPoser) :
    // - un abreuvoir : son emprise suit le regard, au sol, verte s'il tient dans un pâturage sans être
    //   sur un objet (les autres abreuvoirs compris), rouge sinon ; [R] le tourne, [E] le pose : c'est un
    //   abreuvoir de plus pour ce pâturage, vide (sauf relié à la source : toujours plein) ;
    // - un râtelier : [E] en visant celui d'un pâturage l'installe à sa place ;
    // - une mangeoire ou un abreuvoir de poulailler : comme un abreuvoir, mais dans l'enclos d'un poulailler
    //   (en plus de ceux qui y sont déjà).
    // (Les terrains ne passent pas par l'inventaire : ils s'installent depuis le PC de la propriété.)
    // Tant qu'il est en main, le clic gauche (avant : [E]) ne sert qu'à ça (la touche de sa case le range ; le magasin reste accessible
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
        const string touche = "clic gauche";
        // L'aperçu de l'objet à sa future place (le contour montre la place qu'il prend).
        readonly Fantome apercu = new Fantome();

        void Awake()
        {
            // Lien perdu dans la scène (réglage du prefab Joueur qui ne s'applique plus) : on recrée le contour plutôt
            // que de lancer une erreur à chaque image, ce qui coupait toutes les interactions.
            if (!contour)
            {
                Debug.LogWarning("Ranch : PoseObjets n'avait plus son contour (lien perdu dans la scène) : il est recréé au lancement.", this);
                contour = new GameObject("ContourPose").AddComponent<LineRenderer>();
                var shader = Shader.Find("Universal Render Pipeline/Unlit");
                contour.material = new Material(shader ? shader : Shader.Find("Sprites/Default"));
                contour.useWorldSpace = true;
                contour.widthMultiplier = 0.2f;
                contour.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            contour.enabled = false;
        }

        // Le contour et l'aperçu disparaissent dès qu'on ne pose plus (objet rangé, menu, véhicule…).
        void LateUpdate()
        {
            if (frameGeree == Time.frameCount) return;
            contour.enabled = false;
            apercu.Cacher();
        }

        // Vrai si un objet à poser est en main : l'interaction habituelle est alors remplacée.
        public bool Gerer(Ray regard, Keyboard clavier, System.Func<bool, bool> clic)
        {
            contour.enabled = false;
            apercu.Cacher();
            if (mains.Inventaire.EnMain is not ObjetAPoser objet) return false;
            frameGeree = Time.frameCount;
            bool agir = clic(false);   // (Interaction.ClicObjet : ce qu'on tient s'utilise au clic gauche)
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
                case TypeObjet.AbreuvoirPouleSimple:
                case TypeObjet.AbreuvoirPouleMoyen:
                case TypeObjet.AbreuvoirPouleGrand:
                {
                    if (clavier != null && clavier[toucheTourner].wasPressedThisFrame) rotation = (rotation + 90f) % 360f;
                    var modele = reglages.AbreuvoirPoule(ReglagesRanch.RangAbreuvoirPoule(objet.Type));
                    PlacerDansPoulailler(objet, regard, agir, ranger, modele ? modele.gameObject : null,
                        (p, position, tour) => p.AjouterAbreuvoir(modele, position, tour));
                    break;
                }
                case TypeObjet.CoffrePetit:
                case TypeObjet.Coffre:
                case TypeObjet.CoffreGrand:
                    if (clavier != null && clavier[toucheTourner].wasPressedThisFrame) rotation = (rotation + 90f) % 360f;
                    PlacerCoffre(objet, regard, agir, ranger);
                    break;
                case TypeObjet.MangeoireSimple:
                case TypeObjet.MangeoireMoyenne:
                case TypeObjet.MangeoireGrande:
                {
                    if (clavier != null && clavier[toucheTourner].wasPressedThisFrame) rotation = (rotation + 90f) % 360f;
                    var modele = reglages.MangeoireDeRang(ReglagesRanch.RangMangeoire(objet.Type));
                    PlacerDansPoulailler(objet, regard, agir, ranger, modele ? modele.gameObject : null,
                        (p, position, tour) => p.AjouterMangeoire(modele, position, tour));
                    break;
                }
            }
            return true;
        }

        // ───── Coffre : où l'on veut dans une propriété, pas sur un objet ─────

        void PlacerCoffre(ObjetAPoser objet, Ray regard, bool agir, string ranger)
        {
            string nom = ObjetAPoser.Nom(objet);
            string tourner = $"[{toucheTourner}] tourner";
            int rangCoffre = ReglagesRanch.RangCoffre(objet.Type);
            var modele = reglages.CoffreDeRang(rangCoffre);
            if (!modele)
            {
                interfaceJeu.AfficherInvite($"{nom} : pas de modèle dans les réglages    {ranger}", false);
                return;
            }
            // Le point touché ne sert qu'aux poulaillers ; à vide, le regard au bout de sa portée.
            Vector3 pointVise = Physics.Raycast(regard, out RaycastHit impact, portee, ~0, QueryTriggerInteraction.Ignore) ? impact.point : regard.GetPoint(portee);
            // La boîte des meshes est dans le repère du modèle : on y applique son échelle (les grands coffres sont agrandis).
            var brute = FormeDe(modele.gameObject);
            float echelle = modele.transform.lossyScale.x;
            var forme = new Bounds(brute.center * echelle, brute.size * echelle);
            Vector2 centreLocal = new Vector2(forme.center.x, forme.center.z), taille = new Vector2(forme.size.x, forme.size.z);

            // Un coffre s'accroche à la clôture : au grillage d'un poulailler (dehors, à la place la plus proche du regard dans une partie
            // entre deux poteaux) ou à la clôture du devant d'un pâturage (de part et d'autre de l'entrée). Jamais posé au sol.
            var poulaillerAmarre = Poulailler.Amarre(pointVise, taille, 2.5f, out var centreAmarre, out var versDehors, out int coteAmarre, out string refusAmarre);
            Paturage paturageAmarre = null;
            if (!poulaillerAmarre) paturageAmarre = Paturage.Amarre(regard, taille, 3.5f, out centreAmarre, out versDehors);
            if (!poulaillerAmarre && !paturageAmarre)
                return;
            // Ouvert vers l'extérieur, le dos contre la clôture : le côté fixe le sens.
            float angle = Quaternion.LookRotation(versDehors).eulerAngles.y;
            var tour = Quaternion.Euler(0f, angle, 0f);
            Vector3 sol = centreAmarre;
            // La hauteur vient de l'enclos (pas du point visé : le rayon peut toucher le haut d'un grillage ou d'un toit) ; pour un
            // pâturage, le centre est déjà à hauteur de main.
            sol.y = poulaillerAmarre ? poulaillerAmarre.transform.position.y : centreAmarre.y;
            Vector3 position = sol - tour * new Vector3(centreLocal.x, 0f, centreLocal.y);
            position.y = sol.y;
            // Les rangements déjà là (coffres posés, coffre du pâturage, armoire…) : on ne se superpose pas à ce qu'ils occupent.
            if (refusAmarre == null)
            {
                var voulu = Deplacable.Rectangle(sol, angle, Vector2.zero, taille);
                voulu = new Rect(voulu.x - 0.05f, voulu.y - 0.05f, voulu.width + 0.1f, voulu.height + 0.1f);
                foreach (var autre in Stockage.Tous)
                    if (autre && autre.isActiveAndEnabled && CoffrePose.EmpriseDe(autre.gameObject).Overlaps(voulu))
                        refusAmarre = "la place est prise par un autre rangement : déplace-toi le long de la clôture";
            }
            // Pas de contour vert ou rouge : le coffre n'apparaît que là où on peut le poser.
            if (refusAmarre != null)
            {
                interfaceJeu.AfficherInvite($"{nom} : {refusAmarre}    {ranger}", false);
                return;
            }
            apercu.Montrer(modele.gameObject, position, tour);
            interfaceJeu.AfficherInvite($"[{touche}] Accrocher : {nom}    {ranger}", true);
            if (!agir) return;

            var coffre = Instantiate(modele, position, tour);
            coffre.name = modele.name;
            var pose = coffre.gameObject.AddComponent<CoffrePose>();
            pose.Preparer(rangCoffre, poulaillerAmarre);
            if (poulaillerAmarre) poulaillerAmarre.RetenirCoffre(coffre.gameObject, coteAmarre, centreAmarre, versDehors, taille);
            // Organisable depuis le PC (déplacer, ranger dans le stock), comme les autres éléments du ranch.
            coffre.gameObject.AddComponent<Deplacable>().Configurer(rangCoffre == 0 ? "le petit coffre" : rangCoffre == 2 ? "le grand coffre" : "le coffre moyen", centreLocal, taille, reglages.ImageCoffre(rangCoffre),
                "Un coffre posé dans ta propriété : range-y paniers, seaux et sacs.");
            mains.Inventaire.Retirer(objet);
            interfaceJeu.AfficherMessage($"{nom} posé");
        }

        // Le rectangle (agrandi de 25 cm : on ne le colle pas au grillage) touche-t-il l'enclos d'un poulailler ou un pâturage ?
        // Les grillages n'ont pas tous de collider : on teste les coins, les milieux des côtés et le centre.
        static bool DansUnEnclos(Rect rectangle, float hauteur)
        {
            const float marge = 0.25f;
            float x0 = rectangle.xMin - marge, x1 = rectangle.xMax + marge, z0 = rectangle.yMin - marge, z1 = rectangle.yMax + marge;
            float xm = (x0 + x1) / 2f, zm = (z0 + z1) / 2f;
            foreach (var (x, z) in new[] { (x0, z0), (x1, z0), (x1, z1), (x0, z1), (xm, z0), (xm, z1), (x0, zm), (x1, zm), (xm, zm) })
            {
                var point = new Vector3(x, hauteur, z);
                if (Poulailler.Contenant(point) || Paturage.Contenant(point)) return true;
            }
            return false;
        }

        // ───── Équipement de poulailler (abreuvoir, mangeoire) : en plus des autres, où il y a de la place dans l'enclos ─────

        // Comme un abreuvoir de pâturage : l'emprise suit le regard (au sol, par pas de 10 cm), verte s'il tient
        // dans l'enclos sans être sur un objet (cabane, nids, grillage, autres mangeoires et abreuvoirs), rouge sinon.
        void PlacerDansPoulailler(ObjetAPoser objet, Ray regard, bool agir, string ranger, GameObject modele,
            System.Action<Poulailler, Vector3, Quaternion> ajouter)
        {
            string nom = ObjetAPoser.Nom(objet);
            string tourner = $"[{toucheTourner}] tourner";
            if (!modele)
            {
                interfaceJeu.AfficherInvite($"{nom} : pas de modèle dans les réglages (section Poules)    {ranger}", false);
                return;
            }
            Poulailler poulailler = null;
            if (Physics.Raycast(regard, out RaycastHit impact, portee, ~0, QueryTriggerInteraction.Ignore))
                poulailler = Poulailler.Contenant(impact.point);
            if (!poulailler)
            {
                interfaceJeu.AfficherInvite($"{nom} : vise le sol d'un poulailler    {ranger}", false);
                return;
            }
            var forme = FormeDe(modele);
            Vector2 centreLocal = new Vector2(forme.center.x, forme.center.z), taille = new Vector2(forme.size.x, forme.size.z);

            // Au sol de l'enclos, même si le regard tombe sur le toit de la cabane (la place y est alors refusée).
            Vector3 sol = new Vector3(Mathf.Round(impact.point.x * 10f) / 10f, poulailler.transform.position.y, Mathf.Round(impact.point.z * 10f) / 10f);
            var tour = Quaternion.Euler(0f, rotation, 0f);
            Vector3 position = sol - tour * new Vector3(centreLocal.x, 0f, centreLocal.y);
            position.y = poulailler.transform.position.y;
            Rect rectangle = Deplacable.Rectangle(position, rotation, centreLocal, taille);

            string refus = RefusPlace(p => poulailler.Contient(p), "il doit tenir dans l'enclos", rectangle, sol.y, position, tour, forme);
            Tracer(rectangle, sol.y + 0.15f, refus == null ? couleurValide : couleurInvalide);
            apercu.Montrer(modele, position, tour);
            if (refus != null)
            {
                interfaceJeu.AfficherInvite($"{nom} : {refus}    {tourner}    {ranger}", false);
                return;
            }
            interfaceJeu.AfficherInvite($"[{touche}] Poser : {nom}    {tourner}    {ranger}", true);
            if (!agir) return;

            ajouter(poulailler, position, tour);
            mains.Inventaire.Retirer(objet);
            interfaceJeu.AfficherMessage($"{nom} posé");
        }

        // La boîte des meshes de chaque modèle, calculée une fois.
        readonly System.Collections.Generic.Dictionary<GameObject, Bounds> formes = new System.Collections.Generic.Dictionary<GameObject, Bounds>();

        Bounds FormeDe(GameObject modele)
        {
            if (!formes.TryGetValue(modele, out var forme)) formes[modele] = forme = Abreuvoir.BoiteDesMeshes(modele.transform);
            return forme;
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

            string refus = RefusPlace(p => paturage.Contient(p), "il doit tenir dans le pâturage", rectangle, sol.y, position, tour, forme);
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

        // Tout entier dans sa zone (pâturage, enclos du poulailler), et rien de solide là où sera sa forme (abreuvoir,
        // râtelier, mangeoire, objet posé, clôture…) : la boîte vérifiée est celle de ses meshes, tournée comme lui,
        // à peine réduite pour qu'on puisse le coller à un autre. Les bêtes (elles s'écartent), le joueur et le sol
        // ne comptent pas.
        string RefusPlace(System.Func<Vector3, bool> contient, string horsZone, Rect rectangle, float hauteurSol, Vector3 position,
            Quaternion tour, Bounds forme)
        {
            foreach (var coin in new[] { rectangle.min, rectangle.max, new Vector2(rectangle.xMin, rectangle.yMax), new Vector2(rectangle.xMax, rectangle.yMin) })
                if (!contient(new Vector3(coin.x, hauteurSol, coin.y))) return horsZone;

            const float marge = 0.03f, auDessusDuSol = 0.05f;
            float bas = Mathf.Max(forme.min.y, auDessusDuSol), haut = Mathf.Max(forme.max.y, bas + 0.1f);
            var centreLocal = new Vector3(forme.center.x, (bas + haut) / 2f, forme.center.z);
            var centre = new Vector3(position.x, hauteurSol, position.z) + tour * centreLocal;
            var demiTaille = new Vector3(Mathf.Max(0.01f, forme.extents.x - marge), (haut - bas) / 2f, Mathf.Max(0.01f, forme.extents.z - marge));
            foreach (var collider in Physics.OverlapBox(centre, demiTaille, tour, ~0, QueryTriggerInteraction.Ignore))
            {
                if (collider.GetComponentInParent<Animal>() || collider.CompareTag("Player")) continue;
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
