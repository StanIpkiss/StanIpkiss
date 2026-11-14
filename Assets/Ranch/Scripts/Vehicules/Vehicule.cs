using UnityEngine;
using UnityEngine.InputSystem;

namespace Ranch
{
    // Ce qu'ont en commun tous les véhicules (pick-up, voiture citerne, quad) : on monte avec [E] et on
    // conduit (ZQSD), le joueur assis sur le siège ; on descend avec [E]. Près d'une de ses places de garage,
    // il s'y range tout seul. Un CharacterController lui sert de corps. Chaque véhicule ajoute le reste
    // dans son propre script (Camionnette, VoitureCiterne, Quad).
    public class Vehicule : MonoBehaviour, IInteractif
    {
        [SerializeField] protected ReglagesRanch reglages;
        [Tooltip("Place des pieds du conducteur (le joueur y est posé pendant la conduite).")]
        [SerializeField] Transform siege;
        [Tooltip("Nom dans l'invite (« Monter dans … »).")]
        [SerializeField] protected string nom = "le véhicule";

        [Header("Garage")]
        [Tooltip("Places où il se gare tout seul quand on en descend assez près (facultatif).")]
        [SerializeField] protected Transform[] places = new Transform[0];
        [SerializeField] protected float rayonGarage = 5f;

        [Header("Klaxon")]
        [Tooltip("Tenue, le véhicule klaxonne (au volant).")]
        [SerializeField] Key toucheKlaxon = Key.H;
        [Tooltip("Ce que les bêtes en entendent (Bruits) : à 0,6 sur 35 m, un cheval fait un écart à moins de 14 m environ et s'alerte à moins de 26 m.")]
        [SerializeField] Bruit bruitKlaxon = new Bruit(GenreBruit.Klaxon, 0.6f, 35f);
        [Tooltip("Klaxon tenu : les bêtes l'entendent de nouveau toutes les tant de secondes.")]
        [SerializeField, Min(0.1f)] float intervalleBruitKlaxon = 1.5f;
        [SerializeField, Range(0f, 1f)] float volumeKlaxon = 0.7f;
        [Tooltip("Au-delà de cette distance (m), le joueur ne l'entend plus.")]
        [SerializeField, Min(1f)] float distanceSonKlaxon = 120f;

        protected CharacterController corps;
        Mains conducteur;
        Transform placeActuelle;
        float vitesse;
        AudioSource sourceKlaxon;
        float prochainBruitKlaxon;

        public string Nom => nom;
        public Collider Corps => corps;
        public bool EstConduite => conducteur;
        // Le tutoriel l'immobilise (il attend un passager) : les touches ne le font plus avancer.
        public bool Immobilise { get; set; }

        // Arrêt net (ramené en arrière par la zone du tutoriel…).
        public void Arreter() => vitesse = 0f;
        public bool EstGareeA(Transform place) => !conducteur && placeActuelle && placeActuelle == place;

        // Sauvegarde : la place où il est garé (-1 : nulle part).
        public int IndexPlace => placeActuelle ? System.Array.IndexOf(places, placeActuelle) : -1;

        protected virtual void Awake()
        {
            corps = GetComponent<CharacterController>();
        }

        // Un véhicule fait EN JEU (une voiture garée du quartier qu'on vole : VoitureVolee) : son siège, son nom, les réglages.
        protected void Equiper(Transform siegeConducteur, string nomVehicule)
        {
            siege = siegeConducteur;
            nom = nomVehicule;
            if (!reglages) reglages = ReglagesRanch.Charges;
            if (!corps) corps = GetComponent<CharacterController>();
        }

        // Sa place a été déplacée (grange déplacée au PC) : garé dessus, il la suit.
        public void SuivrePlace()
        {
            if (placeActuelle && !conducteur) Restaurer(placeActuelle.position, placeActuelle.rotation, IndexPlace);
        }

        public void Restaurer(Vector3 position, Quaternion rotation, int indexPlace)
        {
            corps.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            corps.enabled = true;
            placeActuelle = indexPlace >= 0 && indexPlace < places.Length ? places[indexPlace] : null;
        }

        // Ce qui empêche de monter (null : on peut).
        protected virtual string Refus(Mains mains)
        {
            if (mains.Brouette) return mains.LibererBrouette;
            if (mains.BeteMenee) return $"Lâche d'abord {mains.BeteMenee.Nom}";
            return null;
        }

        public virtual string Decrire(Mains mains, out bool peutAgir)
        {
            string refus = Refus(mains) ?? (CoteConducteur(mains) ? null : "Passe côté conducteur pour monter");
            peutAgir = refus == null;
            return refus ?? $"Monter dans {nom}";
        }

        // On monte par la portière du conducteur : le joueur doit être à gauche du véhicule
        // (le côté où il descend).
        protected bool CoteConducteur(Mains mains) => transform.InverseTransformPoint(mains.Joueur.transform.position).x < 0f;

        public virtual void Interagir(Mains mains) => Monter(mains);

        protected void Monter(Mains mains)
        {
            conducteur = mains;
            placeActuelle = null;
            mains.Vehicule = this;
            mains.Joueur.GetComponent<CharacterController>().enabled = false;
        }

        // Une place où il peut se garer en ce moment (le pick-up refuse la place du stock avec la remorque).
        protected virtual bool PeutSeGarerA(Transform place) => true;

        // En descendant près d'une place, il s'y range tout seul.
        public void Descendre()
        {
            if (!conducteur) return;
            vitesse = 0f;
            Transform proche = null;
            float meilleure = rayonGarage;
            foreach (var place in places)
            {
                if (!place || !PeutSeGarerA(place)) continue;
                Vector3 ecart = place.position - transform.position;
                ecart.y = 0f;
                if (ecart.magnitude <= meilleure) { meilleure = ecart.magnitude; proche = place; }
            }
            if (proche)
            {
                corps.enabled = false;
                transform.SetPositionAndRotation(proche.position, proche.rotation);
                corps.enabled = true;
                placeActuelle = proche;
            }

            var joueur = conducteur.Joueur.transform;
            joueur.position = transform.position - transform.right * 2.2f + Vector3.up * 0.05f;
            joueur.GetComponent<CharacterController>().enabled = true;
            conducteur.Vehicule = null;
            conducteur = null;
        }

        protected virtual void Update()
        {
            Conduire();
            Klaxonner();
        }

        void Klaxonner()
        {
            var clavier = Keyboard.current;
            if (!conducteur || clavier == null || Immobilise || Time.timeScale <= 0f || !clavier[toucheKlaxon].isPressed)
            {
                if (sourceKlaxon && sourceKlaxon.isPlaying) sourceKlaxon.Stop();
                prochainBruitKlaxon = 0f;
                return;
            }
            if (!sourceKlaxon)
            {
                sourceKlaxon = gameObject.AddComponent<AudioSource>();
                sourceKlaxon.playOnAwake = false;
                sourceKlaxon.loop = true;
                sourceKlaxon.clip = SonsVehicules.Klaxon;
                sourceKlaxon.spatialBlend = 1f;
                sourceKlaxon.rolloffMode = AudioRolloffMode.Linear;
                sourceKlaxon.minDistance = 3f;
                sourceKlaxon.dopplerLevel = 0f;
            }
            sourceKlaxon.volume = volumeKlaxon;
            sourceKlaxon.maxDistance = distanceSonKlaxon;
            if (!sourceKlaxon.isPlaying) sourceKlaxon.Play();
            if (Time.time < prochainBruitKlaxon) return;
            prochainBruitKlaxon = Time.time + intervalleBruitKlaxon;
            Bruits.Emettre(bruitKlaxon, transform.position);
        }

        void Conduire()
        {
            float avancer = 0f, tourner = 0f;
            var clavier = Keyboard.current;
            if (conducteur && clavier != null && !Immobilise)
            {
                // Touches physiques : ZQSD sur AZERTY, WASD sur QWERTY.
                if (clavier.wKey.isPressed) avancer += 1f;
                if (clavier.sKey.isPressed) avancer -= 1f;
                if (clavier.dKey.isPressed) tourner += 1f;
                if (clavier.aKey.isPressed) tourner -= 1f;
            }
            float cible = avancer * reglages.vitesseCamionnette * (avancer < 0f ? 0.5f : 1f);
            vitesse = Mathf.MoveTowards(vitesse, cible, reglages.vitesseCamionnette * 0.8f * Time.deltaTime);
            // On ne tourne qu'en roulant, et dans l'autre sens en marche arrière.
            float braquage = tourner * reglages.vitesseRotationCamionnette * Mathf.Clamp(vitesse / 4f, -1f, 1f);
            transform.Rotate(0f, braquage * Time.deltaTime, 0f);
            if (Mathf.Abs(vitesse) > 0.01f)
                corps.Move(transform.forward * vitesse * Time.deltaTime + Vector3.down * 2f * Time.deltaTime);
        }

        // Le conducteur suit son siège (il regarde librement autour de lui).
        protected virtual void LateUpdate()
        {
            if (conducteur) conducteur.Joueur.transform.position = siege.position;
        }
    }
}
