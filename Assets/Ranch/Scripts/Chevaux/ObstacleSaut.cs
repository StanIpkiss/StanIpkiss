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
            barre.transform.SetLocalPositionAndRotation(position, rotation);
            if (renversePar) Physics.IgnoreCollision(renversePar, colliderBarre, false);
            renversePar = null;
            remise = -1f;
        }
    }
}
