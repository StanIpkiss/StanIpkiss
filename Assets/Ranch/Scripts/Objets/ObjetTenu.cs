using UnityEngine;

namespace Ranch
{
    // Ce qu'ont en commun les objets du joueur qu'on tient devant soi (panier, sac de graines) : ils vont dans
    // l'inventaire, se tiennent devant la caméra à leur place (réglée sur l'objet lui-même, jamais déduite de sa
    // place dans un prefab), se posent au sol [G] et se reprennent avec [E].
    // Chaque objet ajoute ce qui lui est propre dans son script (Panier, SacGraines).
    public abstract class ObjetTenu : MonoBehaviour, IInteractif, IObjetInventaire
    {
        [Header("Tenu en main")]
        [Tooltip("Position dans les mains, par rapport à la caméra.")]
        [SerializeField] protected Vector3 positionEnMain = new Vector3(0.25f, -0.3f, 0.6f);
        [Tooltip("Image de la case d'inventaire.")]
        [SerializeField] protected Sprite image;
        [Tooltip("Collider activé seulement quand il est posé, pour pouvoir le viser et le reprendre.")]
        [SerializeField] protected Collider prise;

        public abstract TypeObjet Type { get; }
        public virtual int Niveau => 0;
        public Sprite Image => image;
        // Pour les messages et l'invite (« Prendre le panier »).
        public abstract string Nom { get; }

        // Faux quand il est posé au sol ou rangé dans l'inventaire.
        public bool EnMain { get; private set; }
        public bool EstPose => !EnMain && gameObject.activeSelf;

        protected virtual void Awake()
        {
            if (prise) prise.enabled = true;
        }

        public virtual string Decrire(Mains mains, out bool peutAgir)
        {
            peutAgir = !EnMain && !mains.BeteMenee && !mains.Pancarte && mains.Inventaire.APlace;
            if (mains.Pancarte) return "Les mains sont prises par la pancarte (remets-la sur son poteau)";
            if (mains.BeteMenee) return $"Les mains sont prises par le licol de {mains.BeteMenee.Nom}";
            if (!mains.Inventaire.APlace) return "Inventaire plein";
            return $"Prendre {Nom}";
        }

        public void Interagir(Mains mains) => mains.Inventaire.Prendre(this);

        // Dans les mains : tenu devant la caméra (accroché au point de tenue, que le corps rapproche si la main n'atteint pas), il la suit.
        public virtual void Sortir(Mains mains)
        {
            Tracer("sorti dans la main du joueur");
            gameObject.SetActive(true);
            transform.SetParent(mains.PointDeTenue, false);
            EnMain = true;
            if (prise) prise.enabled = false;
            PlacerEnMain();
        }

        // Sa place devant la caméra (un objet peut la faire bouger : balancement, ramassage…).
        protected virtual void PlacerEnMain()
        {
            transform.localPosition = positionEnMain;
            transform.localRotation = Quaternion.identity;
        }

        // Porté par un employé : dans sa main (« main », son repère), visible, jusqu'à ce qu'il le range.
        public void Porter(Transform main)
        {
            Tracer($"porté par « {(main ? main.root.name : "?")} »");
            gameObject.SetActive(true);
            transform.SetParent(main, false);
            transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            EnMain = false;
            if (prise) prise.enabled = false;
        }

        // Rangé dans l'inventaire : caché, il garde son contenu.
        public virtual void Ranger()
        {
            Tracer("rangé (caché)");
            transform.SetParent(null, true);
            EnMain = false;
            gameObject.SetActive(false);
        }

        // ───── (2026-12-04, Benjamin : « parfois mon panier disparaît, je ne le voyais pas dans mes mains ») : le dernier mouvement de
        // l'objet et qui l'a fait (les méthodes du jeu qui l'ont appelé), lu par le journal Logs/Tests/objet_en_main.txt (InventaireJoueur).
        public string DerniereAction { get; private set; } = "";

        void Tracer(string quoi)
        {
#if UNITY_EDITOR
            var pile = new System.Diagnostics.StackTrace(2, false);
            var appelants = new System.Collections.Generic.List<string>();
            for (int i = 0; i < pile.FrameCount && appelants.Count < 5; i++)
            {
                var m = pile.GetFrame(i).GetMethod();
                var t = m?.DeclaringType;
                if (t == null || t.Namespace == null || !t.Namespace.StartsWith("Ranch")) continue;
                string nom = t.Name.Contains("<") ? t.Name : $"{t.Name}.{m.Name}";
                if (appelants.Count == 0 || appelants[appelants.Count - 1] != nom) appelants.Add(nom);
            }
            DerniereAction = $"{Time.time:0.00} s : {quoi} ← {string.Join(" ← ", appelants)}";
#endif
        }

        // Posé au sol devant le joueur.
        public void Poser(Transform joueur)
        {
            Vector3 devant = joueur.position + joueur.forward * 0.8f + Vector3.up;
            Vector3 sol = Physics.Raycast(devant, Vector3.down, out RaycastHit impact, 3f, ~0, QueryTriggerInteraction.Ignore)
                ? impact.point : devant + Vector3.down;
            PoserA(sol, joueur.eulerAngles.y);
        }

        // Posé au sol à cet endroit (aussi pour la sauvegarde).
        public virtual void PoserA(Vector3 position, float rotationY)
        {
            Tracer($"posé à ({position.x:0.0},{position.z:0.0})");
            gameObject.SetActive(true);
            transform.SetParent(null, true);
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, rotationY, 0f));
            EnMain = false;
            if (prise) prise.enabled = true;
        }
    }
}
