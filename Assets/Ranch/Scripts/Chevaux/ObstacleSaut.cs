using UnityEngine;

namespace Ranch
{
    // Un obstacle de carrière : deux chandeliers et une barre posée dessus. Le cheval ne freine pas devant la barre (c'est
    // au cavalier de sauter) ; s'il la touche, elle tombe (une vraie chute, avec la physique), et elle est remise en
    // place quelques secondes plus tard. Posé sur chaque obstacle du prefab Chevaux/Carriere.
    public class ObstacleSaut : MonoBehaviour
    {
        [Tooltip("La barre : un Rigidbody, immobile tant qu'on ne la touche pas.")]
        [SerializeField] Rigidbody barre;
        [Tooltip("Secondes avant que la barre tombée soit remise sur ses chandeliers.")]
        [SerializeField, Min(0.5f)] float dureeAvantRemise = 4f;
        [Tooltip("Part de la vitesse du cheval donnée à la barre quand il la touche.")]
        [SerializeField, Min(0f)] float forceChoc = 0.6f;

        Collider colliderBarre, renversePar;
        Vector3 position;
        Quaternion rotation;
        float remise = -1f;

        public bool Tombee => remise >= 0f;

        void Awake()
        {
            if (!barre)
            {
                Debug.LogError("Ranch : obstacle sans barre (champ « Barre »).", this);
                enabled = false;
                return;
            }
            colliderBarre = barre.GetComponent<Collider>();
            position = barre.transform.localPosition;
            rotation = barre.transform.localRotation;
            barre.isKinematic = true;
        }

        public bool EstBarre(Collider collider) => collider && collider == colliderBarre;
        public Collider ColliderBarre => colliderBarre;

        // La barre posée plus haut (ou plus bas) : de `hauteur` m au-dessus du sol (SeanceAmeliorationSaut : la barre qui monte) ; ses taquets suivent. RemettreHauteur :
        // à sa hauteur d'origine.
        float decalage;
        Transform[] taquets;
        Vector3[] taquetsDepart;
        public float HauteurActuelle => position.y + decalage;
        public void PoserHauteur(float hauteur)
        {
            if (!barre) return;
            if (taquets == null)
            {
                taquets = System.Array.FindAll(GetComponentsInChildren<Transform>(), t => t.name == "Taquet");
                taquetsDepart = System.Array.ConvertAll(taquets, t => t.localPosition);
            }
            decalage = hauteur - position.y;
            for (int i = 0; i < taquets.Length; i++) if (taquets[i]) taquets[i].localPosition = taquetsDepart[i] + Vector3.up * decalage;
            if (!Tombee) barre.transform.SetLocalPositionAndRotation(position + Vector3.up * decalage, rotation);
        }
        public void RemettreHauteur()
        {
            if (taquets == null || decalage == 0f) return;
            PoserHauteur(position.y);
        }

        // La barre en SURBRILLANCE (la séance de saut : c'est celle-là qu'il faut sauter) : elle pulse en jaune vif ; 0 l'éteint.
        Renderer[] rendusBarre;
        static MaterialPropertyBlock bloc;
        public void Surligner(float force)
        {
            if (!barre) return;
            if (rendusBarre == null) rendusBarre = barre.GetComponentsInChildren<Renderer>();
            if (bloc == null) bloc = new MaterialPropertyBlock();
            foreach (var rendu in rendusBarre)
            {
                if (!rendu) continue;
                if (force <= 0f) { rendu.SetPropertyBlock(null); continue; }
                rendu.GetPropertyBlock(bloc);
                var jaune = Color.Lerp(Color.white, new Color(1f, 0.85f, 0.1f), force);
                bloc.SetColor("_BaseColor", jaune);
                bloc.SetColor("_Color", jaune);
                bloc.SetColor("_EmissionColor", new Color(1f, 0.8f, 0.1f) * force * 0.8f);
                rendu.SetPropertyBlock(bloc);
            }
        }
        // La hauteur de la barre en place (au-dessus du pied de l'obstacle) ; le milieu de la barre, au sol, pour y poser un cerne.
        public float HauteurBarre => barre ? position.y : 0f;
        public Vector3 PiedDeLaBarre => barre ? transform.TransformPoint(new Vector3(position.x, 0f, position.z)) : transform.position;

        static readonly System.Collections.Generic.List<ObstacleSaut> tous = new System.Collections.Generic.List<ObstacleSaut>();
        public static System.Collections.Generic.IReadOnlyList<ObstacleSaut> Tous => tous;
        void OnEnable() => tous.Add(this);
        void OnDisable() => tous.Remove(this);

        // Un saut de « depart » à « arrivee » (à plat) passe-t-il par-dessus la barre ? Le trajet coupe la ligne de la barre, entre ses deux bouts.
        public bool EstFranchiPar(Vector3 depart, Vector3 arrivee)
        {
            if (!colliderBarre) return false;
            // La barre : sa ligne, le long de son plus grand côté (un cube allongé, quelle que soit l'orientation de l'obstacle).
            var t0 = colliderBarre.transform;
            Vector3 s = t0.lossyScale;
            Vector3 axe = s.x >= s.y && s.x >= s.z ? t0.right : s.y >= s.z ? t0.up : t0.forward;
            float demi = Mathf.Max(s.x, Mathf.Max(s.y, s.z)) / 2f;
            axe = Vector3.ProjectOnPlane(axe, Vector3.up).normalized;
            Vector3 c = colliderBarre.bounds.center;
            Vector2 p0 = new Vector2(depart.x - c.x, depart.z - c.z), p1 = new Vector2(arrivee.x - c.x, arrivee.z - c.z);
            Vector2 a = new Vector2(axe.x, axe.z), n = new Vector2(-a.y, a.x);
            float d0 = Vector2.Dot(p0, n), d1 = Vector2.Dot(p1, n);
            if (d0 * d1 > 0f) return false;
            float t = d0 / (d0 - d1);
            Vector2 coupe = Vector2.Lerp(p0, p1, t);
            return Mathf.Abs(Vector2.Dot(coupe, a)) <= demi;
        }

        // Le cheval (son corps « cheval ») la touche à cette vitesse : elle part avec lui et tombe ; il passe à travers.
        public void Renverser(Collider cheval, Vector3 vitesse)
        {
            if (Tombee || !enabled) return;
            renversePar = cheval;
            if (cheval) Physics.IgnoreCollision(cheval, colliderBarre, true);
            barre.isKinematic = false;
            barre.AddForce(vitesse * forceChoc, ForceMode.VelocityChange);
            barre.AddTorque(Random.insideUnitSphere * 2f, ForceMode.VelocityChange);
            remise = Time.time + dureeAvantRemise;
        }

        void Update()
        {
            if (Tombee && Time.time >= remise) Remettre();
        }

        void Remettre()
        {
            barre.isKinematic = true;
            barre.transform.SetLocalPositionAndRotation(position + Vector3.up * decalage, rotation);
            if (renversePar) Physics.IgnoreCollision(renversePar, colliderBarre, false);
            renversePar = null;
            remise = -1f;
        }
    }
}
