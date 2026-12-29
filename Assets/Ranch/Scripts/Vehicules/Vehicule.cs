using UnityEngine;
using UnityEngine.InputSystem;

namespace Ranch
{
    // Ce qu'ont en commun tous les véhicules (pick-up, voiture citerne, quad) : on monte avec [E] et on
    // conduit (ZQSD), le joueur assis sur le siège ; on descend avec [E]. Près d'une de ses places de garage,
    // il s'y range tout seul. Un CharacterController lui sert de corps. Chaque véhicule ajoute le reste
    // dans son propre script (Camionnette, VoitureCiterne, Quad).
    public class Vehicule : MonoBehaviour, IInteractif, IActionsColonne
    {
        [SerializeField] protected ReglagesRanch reglages;
        [Tooltip("Place des pieds du conducteur (le joueur y est posé pendant la conduite).")]
        [SerializeField] Transform siege;
        [Tooltip("Nom dans l'invite (« Monter dans … »).")]
        [SerializeField] protected string nom = "le véhicule";
        [Tooltip("Décalage de la place du joueur au volant (m, repère du véhicule : x à droite, y en haut, z en avant) : monter ou "
                 + "descendre la caméra dans la cabine (2026-11-16, « caméra mal placée dans la cabine »). Se règle en Play.")]
        [SerializeField] Vector3 decalageYeux;
        [Tooltip("Combien le regard penche avec la cabine dans une pente : 1 = tout (la route reste au même endroit de l'image), 0 = l'horizon reste droit.")]
        [SerializeField, Range(0f, 1f)] float suiviPente = 1f;
        [Tooltip("Vitesse à laquelle le regard prend la pente (plus bas : plus doux, les bosses se sentent moins).")]
        [SerializeField, Min(0.5f)] float douceurRegardPente = 6f;

        [Tooltip("Où le joueur se retrouve en descendant (m, repère du véhicule) : à côté de la portière du conducteur.")]
        [SerializeField] Vector3 descente = new Vector3(-2.2f, 0f, 0f);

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
        protected float vitesse;   // m/s, négative en marche arrière
        AudioSource sourceKlaxon;
        float prochainBruitKlaxon;

        public string Nom => nom;
        public Collider Corps => corps;
        public bool EstConduite => conducteur;
        // La place du conducteur (ses yeux : siège + décalage) : un passager se place en miroir (tutoriel, les Hill).
        public Vector3 YeuxConducteur => siege ? siege.position + transform.rotation * decalageYeux : transform.position;
        // Quelqu'un au volant, et rien ne le retient : les pédales et le volant répondent.
        protected bool AuVolant => conducteur && !Immobilise;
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
            pieces = GetComponentsInChildren<PieceOuvrante>(true);
            // Ses propres colliders (la boîte de la caisse, qu'on vise et que le joueur ne traverse pas) ne gênent pas son corps.
            if (corps)
                foreach (var c in GetComponentsInChildren<Collider>(true))
                    if (c != corps) Physics.IgnoreCollision(corps, c);
            // son coffre prêt dès le départ (le pick-up : sur sa benne), pour que viser la benne l'ouvre (CoffreVehicule)
            CoffreVehicule.De(this);
        }

        PieceOuvrante[] pieces = new PieceOuvrante[0];

        const float PorteeVisee = 4f;

        // La porte du coffre (le hayon) que le joueur regarde, si le véhicule a un coffre et qu'on ne le conduit pas ; null sinon.
        public PieceOuvrante PorteDuCoffreVisee(Mains mains)
        {
            if (conducteur) return null;
            var piece = PieceVisee(mains);
            return piece && piece.PorteDuCoffre && CoffreVehicule.De(this) ? piece : null;
        }

        // La pièce qui s'ouvre (PieceOuvrante) que le joueur regarde ; null : la caisse, ou rien à ouvrir.
        protected PieceOuvrante PieceVisee(Mains mains)
        {
            if (pieces.Length == 0 || !mains || !mains.CameraJoueur) return null;
            var camera = mains.CameraJoueur;
            var rayon = new Ray(camera.position, camera.forward);
            PieceOuvrante visee = null;
            float plusPres = PorteeVisee;
            foreach (var piece in pieces)
                if (piece && piece.Visee(rayon, out float distance) && distance < plusPres) { plusPres = distance; visee = piece; }
            return visee;
        }

        // La colonne des actions (ChoixActions) propose CE QU'ON VISE (Benjamin, 2026-11-15) : la portière conducteur visée,
        // « Monter » puis l'ouvrir / la fermer ; une autre pièce (hayon, portière passager) : seulement elle ([E] tout de suite) ;
        // la caisse : « Monter ». Sans pièce (camionnette, quad…), rien ne change.
        // Un véhicule qui a des pièces à ouvrir montre toujours sa colonne, même pour une seule action (la portière passager,
        // le hayon) ; les autres (camionnette, quad…) montent tout de suite avec [E], comme avant.
        public bool ColonneMemeSeule => pieces.Length > 0;

        public virtual System.Collections.Generic.List<ActionColonne> ActionsColonne(Mains mains)
        {
            var piece = PieceVisee(mains);
            // le coffre ne se gère QU'EN VISANT LE COFFRE, jamais depuis une portière (2026-11-28, Benjamin ; CoffreVehicule) ; la porte du
            // coffre (le hayon) laisse le choix : l'ouvrir (l'habituelle), ou ouvrir le coffre / y ranger ce qu'on tient, en l'ouvrant
            var hayon = PorteDuCoffreVisee(mains);
            if (hayon)
                return new System.Collections.Generic.List<ActionColonne> { CoffreVehicule.De(this).ActionPar(mains, hayon) };
            // Rien à proposer : une liste vide partagée (lue seulement par Interaction.GererColonne), sans allocation.
            if (!piece || !piece.Entree) return aucuneActionColonne;
            var actions = new System.Collections.Generic.List<ActionColonne>();
            actions.Add(piece.Action(mains));
            return actions;
        }

        static readonly System.Collections.Generic.List<ActionColonne> aucuneActionColonne = new System.Collections.Generic.List<ActionColonne>();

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

        // Plus à lui (la voiture rendue aux Reed, 2026-11-29) : on ne monte plus dedans ; la raison dite (null : on peut).
        public string HorsService { get; set; }

        // Ce qui empêche de monter (null : on peut).
        protected virtual string Refus(Mains mains)
        {
            if (!string.IsNullOrEmpty(HorsService)) return HorsService;
            if (mains.Brouette) return mains.LibererBrouette;
            if (mains.BeteMenee) return $"Tu mènes déjà {mains.BeteMenee.Nom}";   // l'état, pas le conseil (audit 2026-11-17)
            return null;
        }

        public virtual string Decrire(Mains mains, out bool peutAgir)
        {
            var piece = PieceVisee(mains);
            if (piece && !piece.Entree)
            {
                var action = piece.Action(mains);
                peutAgir = action.possible;
                return action.nom;
            }
            string refus = Refus(mains) ?? (CoteConducteur(mains) ? null : "Passe côté conducteur pour monter");
            peutAgir = refus == null;
            return refus ?? $"Monter dans {nom}";
        }

        // On monte par la portière du conducteur : le joueur doit être à gauche du véhicule
        // (le côté où il descend).
        protected bool CoteConducteur(Mains mains) => transform.InverseTransformPoint(mains.Joueur.transform.position).x < 0f;

        public virtual void Interagir(Mains mains)
        {
            var piece = PieceVisee(mains);
            if (piece && !piece.Entree) piece.Basculer();
            else Monter(mains);
        }

        // MONTER PAR LA PORTIÈRE (2026-11-16, Benjamin : « si le joueur choisit de monter directement dans la voiture, il ouvre la porte et
        // monte ») : la portière d'entrée (PieceOuvrante « entree ») s'ouvre, il monte quand elle est presque ouverte, puis elle se
        // referme ; déjà ouverte, il monte tout de suite et elle se referme. Sans portière : comme avant.
        PieceOuvrante Portiere
        {
            get
            {
                foreach (var p in pieces) if (p && p.Entree) return p;
                return null;
            }
        }
        bool monteEnCours;

        protected void Monter(Mains mains)
        {
            var portiere = Portiere;
            if (!portiere) { MonterMaintenant(mains); return; }
            if (monteEnCours) return;
            StartCoroutine(MonterParLaPortiere(mains, portiere));
        }

        System.Collections.IEnumerator MonterParLaPortiere(Mains mains, PieceOuvrante portiere)
        {
            monteEnCours = true;
            if (!portiere.Ouverte)
            {
                portiere.Ouvrir();
                yield return new WaitForSeconds(portiere.Duree * 0.85f);
            }
            if (mains && !conducteur) MonterMaintenant(mains);
            yield return new WaitForSeconds(0.3f);
            portiere.FermerDoucement();
            monteEnCours = false;
        }

        // En descendant : la portière s'ouvre, puis se referme derrière lui.
        System.Collections.IEnumerator OuvrirPuisFermer(PieceOuvrante portiere)
        {
            portiere.Ouvrir();
            yield return new WaitForSeconds(portiere.Duree + 0.5f);
            portiere.FermerDoucement();
        }

        // Au volant tout de suite, sans la portière (le rechargement d'une partie sauvée au volant).
        public void MettreAuVolant(Mains mains)
        {
            if (mains && !conducteur) MonterMaintenant(mains);
        }

        // John l'a conduit au moins une fois (2026-11-18, Benjamin : « je n'arrive pas à sauver le pick-up que j'ai pris à Stanley ») : la
        // sauvegarde le garde là où il l'a laissé (Sauvegarde.vehiculesConduits), même s'il n'est ni le sien ni acheté.
        public bool ConduitParLeJoueur { get; set; }

        void MonterMaintenant(Mains mains)
        {
            ConduitParLeJoueur = true;
            conducteur = mains;
            placeActuelle = null;
            penteRegard = Quaternion.identity;
            mains.Vehicule = this;
            if (mains.Inventaire) mains.Inventaire.RangerPourMonter();   // mains libres au volant
            mains.Joueur.GetComponent<CharacterController>().enabled = false;
            TirParLaVitre.Monter(mains, this);
        }

        // Une place où il peut se garer en ce moment (le pick-up refuse la place du stock avec la remorque).
        protected virtual bool PeutSeGarerA(Transform place) => true;

        // En descendant près d'une place, il s'y range tout seul.
        public void Descendre()
        {
            if (!conducteur) return;
            TirParLaVitre.Quitter(conducteur);   // (l'arme rangée avant qu'il reprenne ce qu'il avait en main)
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

            var portiere = Portiere;
            if (portiere && isActiveAndEnabled) StartCoroutine(OuvrirPuisFermer(portiere));
            var joueur = conducteur.Joueur.transform;
            joueur.position = transform.position + transform.rotation * descente + Vector3.up * 0.05f;
            joueur.GetComponent<CharacterController>().enabled = true;
            conducteur.Vehicule = null;
            if (conducteur.Inventaire) conducteur.Inventaire.ReprendreEnDescendant();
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

        // Conduite simple (vitesse fixe des réglages) ; VehiculeAMoteur la remplace par un vrai moteur.
        protected virtual void Conduire()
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
        RouesAuSol sol;

        protected virtual void LateUpdate()
        {
            if (!conducteur) return;
            // Ses YEUX suivent la carrosserie posée sur la route (RouesAuSol), pas ses pieds : 1,60 m plus haut, la caméra restée à la verticale
            // glissait de 33 cm dans la cabine à 12° (2026-12-29, « dans une pente elle recule énormément »).
            Vector3 place = siege.position + transform.rotation * (decalageYeux + PencheConducteur);
            var joueur = conducteur.Joueur;
            if (!sol) sol = GetComponent<RouesAuSol>();
            if (!sol) { joueur.transform.position = place; return; }
            sol.Poser();
            joueur.transform.position = sol.CorrigerYeux(place, joueur.HauteurYeux) - Vector3.up * joueur.HauteurYeux;
            penteRegard = Quaternion.Slerp(penteRegard, Quaternion.Slerp(Quaternion.identity, sol.PenteMonde, suiviPente), 1f - Mathf.Exp(-douceurRegardPente * Time.deltaTime));
            joueur.PencherRegard(penteRegard);
        }
        Quaternion penteRegard = Quaternion.identity;

        Vector3 Corriger(Vector3 monde)
        {
            if (!sol) sol = GetComponent<RouesAuSol>();
            return sol ? sol.Corriger(monde) : monde;
        }

        // Le conducteur se penche (m, repère du véhicule) : par sa fenêtre, pour tirer (TirParLaVitre).
        public Vector3 PencheConducteur { get; set; }
        // Un point de la cabine (repère du véhicule), là où il est dessiné : elle penche avec la route.
        public Vector3 DansLaCabine(Vector3 local) => Corriger(transform.TransformPoint(local));
    }
}
