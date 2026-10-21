using UnityEngine;
using UnityEngine.InputSystem;

namespace Ranch
{
    // Base du mini-jeu de la fourche : la souris déplace la fourche comme une
    // main ; on la PIQUE dans le tas pour la charger, puis on la porte au-dessus
    // du réceptacle (brouette, benne) et un CLIC GAUCHE la retourne : le foin
    // tombe dedans. Ailleurs, la fourche refuse (elle secoue « non », le foin
    // reste dessus) : on ne peut pas en perdre. [E] fait repartir.
    // Chaque lieu décide seulement d'où vient le foin et où il va.
    // Repère : le tas est vers -Z, le réceptacle vers +Z, la caméra regarde depuis -X.
    [DefaultExecutionOrder(50)]
    public abstract class MiniJeuFourche : MiniJeu
    {
        [Header("Fourche")]
        [SerializeField] Transform fourche;
        [Tooltip("Foin visible sur les dents, à la taille de la charge.")]
        [SerializeField] Transform fourchee;
        [SerializeField] protected ParticleSystem brins;
        [Tooltip("Longueur des dents, de la tête de la fourche à leur bout.")]
        [SerializeField] float longueurDents = 0.45f;
        [Tooltip("Rapidité avec laquelle la fourche suit la souris (plus bas = plus lourde).")]
        [SerializeField] float lissage = 14f;
        [SerializeField] float dureeOutil = 0.3f;
        [Tooltip("Durée du retournement de la fourche quand on lâche le foin (aller-retour).")]
        [SerializeField] float dureeRetournement = 0.45f;
        [Tooltip("Clic hors du réceptacle : durée et amplitude (degrés) du « non » de la fourche.")]
        [SerializeField] float dureeRefus = 0.4f;
        [SerializeField] float angleRefus = 18f;

        [Header("Tas (repère local)")]
        [SerializeField] float hauteurTas = 0.9f;
        [Tooltip("Bord du tas côté fourche (Z local).")]
        [SerializeField] float bordTas = 0.8f;

        [Header("Ramassage")]
        [Tooltip("Unités de foin par seconde quand les dents sont piquées dans le tas.")]
        [SerializeField] float vitesseRamassage = 40f;

        [Header("Son")]
        [SerializeField] AudioSource sonFoin;

        Vector3 positionRepos, cibleOutil, positionLissee;
        Quaternion rotationRepos, rotationTravail;
        Vector3 echelleFourchee;
        readonly Lot fourcheeLot = new Lot();
        float poidsOutil, accumulateurBrins, finBruit;
        float refus = -1f;          // < 0 : pas de refus en cours ; sinon progression 0 → 1
        float retournement = -1f;   // < 0 : pas de retournement en cours ; sinon progression 0 → 1

        protected override bool DeplacementHorizontal => true;
        protected override bool InclinaisonActive => false;

        float CapacitePlace => reglages.capaciteFourche;

        // ── Ce que chaque lieu fournit ──
        // Le lot où l'on pique, et sa place (pour y rendre ce qui reste sur la fourche).
        protected abstract Lot Source { get; }
        protected abstract float CapaciteSource { get; }
        // Réceptacle utilisable maintenant (null s'il n'est pas garé ici).
        protected abstract IReceptacleFoin Receptacle { get; }

        protected virtual void Awake()
        {
            // Gardées dans le repère du lieu : la fourche se range au bon endroit même si on le déplace.
            positionRepos = Repere.InverseTransformPoint(fourche.position);
            rotationRepos = Quaternion.Inverse(Repere.rotation) * fourche.rotation;
            cibleOutil = positionLissee = fourche.position;
            // Dents à l'horizontale, pointées vers le tas.
            rotationTravail = Quaternion.LookRotation(Vector3.back, Vector3.up);
            echelleFourchee = fourchee.localScale;
        }

        protected virtual void Start()
        {
            sonFoin.clip = SonsFoin.Froissement;
            sonFoin.loop = true;
            sonFoin.volume = 0f;
            sonFoin.Play();
        }

        protected override string TexteConsigne() =>
            "Souris : déplacer la fourche    Piquer le tas : charger    Clic gauche : lâcher    [E] Repartir";

        protected override void Commencer()
        {
            fourcheeLot.quantite = 0f;
            positionLissee = fourche.position;
        }

        protected override void PlacerOutil()
        {
            cibleOutil = Repere.TransformPoint(0f, hauteur, distance);
        }

        // Ce qui reste sur la fourche retourne au tas.
        protected override void Terminer()
        {
            Source.Ajouter(fourcheeLot.nourriture, fourcheeLot.quantite, fourcheeLot.age, CapaciteSource);
            fourcheeLot.quantite = 0f;
            retournement = -1f;
            refus = -1f;
        }

        // ───── Un employé s'en sert : la même fourche, le même foin, les mêmes gestes (voir MiniJeu) ─────

        enum GesteEmploye { VersLeTas, Charger, Lever, VersReceptacle, Retourner }

        // Vitesse de sa main (m/s) : la fourche la suit avec son poids, comme pour la souris.
        const float VitesseMainEmploye = 2f;

        GesteEmploye geste;
        float debutGeste;
        // La fourche a pris du foin à l'image précédente.
        bool chargeCetteImage;
        // Vrai quand il n'a plus rien à faire ici : réceptacle plein ou tas vide (sa fourche est vide).
        public bool GesteFini { get; private set; }

        public bool Utiliser(Employe employe)
        {
            if (!Libre || Receptacle == null) return false;
            utilisateur = employe;
            hauteur = hauteurDepart;
            distance = distanceOutil;
            fourcheeLot.quantite = 0f;
            positionLissee = fourche.position;
            GesteFini = false;
            Passer(GesteEmploye.VersLeTas);
            return true;
        }

        // Ce qui reste sur la fourche retourne au tas.
        public void Liberer(Employe employe)
        {
            if (utilisateur != employe) return;
            Terminer();
            utilisateur = null;
        }

        void Passer(GesteEmploye suivant)
        {
            geste = suivant;
            debutGeste = Time.time;
        }

        protected override void Update()
        {
            if (utilisateur)
            {
                PiloterEmploye();
                PlacerOutil();
            }
            base.Update();
        }

        // Comme un joueur : par au-dessus jusqu'au tas, piquer jusqu'à ce que la fourche soit chargée, lever, porter
        // au-dessus du réceptacle, retourner ; et ainsi de suite jusqu'à ce qu'il soit plein ou le tas vide.
        void PiloterEmploye()
        {
            var receptacle = Receptacle;
            Vector2 tas = new Vector2(bordTas + longueurDents - 0.3f, hauteurTas * 0.5f);
            float haut = hauteurTas + 0.35f;
            Vector3 cible = receptacle != null ? Repere.InverseTransformPoint(receptacle.CentreOuverture) : Vector3.zero;
            if (receptacle != null) haut = Mathf.Max(haut, cible.y + 0.45f);
            switch (geste)
            {
                case GesteEmploye.VersLeTas:
                    if (receptacle == null || Source.Vide || !receptacle.Contenu.Accepte(Source.nourriture)
                        || receptacle.Contenu.QuantiteMax(Source.nourriture, receptacle.CapacitePlace) <= 0.5f)
                    {
                        GesteFini = true;
                        break;
                    }
                    if (Aller(new Vector2(tas.x, haut))) Passer(GesteEmploye.Charger);
                    break;
                case GesteEmploye.Charger:
                    Aller(tas);
                    // Chargée (pleine, ou plus rien à prendre) : il lève ; rien pris du tout : il abandonne.
                    if (!fourcheeLot.Vide && !chargeCetteImage) Passer(GesteEmploye.Lever);
                    else if (fourcheeLot.Vide && Time.time - debutGeste > 2.5f) GesteFini = true;
                    break;
                case GesteEmploye.Lever:
                    if (Aller(new Vector2(distance, haut))) Passer(GesteEmploye.VersReceptacle);
                    break;
                case GesteEmploye.VersReceptacle:
                    // La tête de la fourche placée pour que le foin (sur les dents) soit au-dessus du centre.
                    float decalage = Repere.InverseTransformPoint(fourche.position).z - Repere.InverseTransformPoint(fourchee.position).z;
                    if (receptacle == null) GesteFini = true;
                    else if (Aller(new Vector2(cible.z + decalage, haut)))
                    {
                        if (AuDessusDuReceptacle)
                        {
                            retournement = 0f;
                            Passer(GesteEmploye.Retourner);
                        }
                        else GesteFini = true;
                    }
                    break;
                case GesteEmploye.Retourner:
                    if (retournement >= 0f) break;
                    if (fourcheeLot.Vide) Passer(GesteEmploye.VersLeTas);
                    else GesteFini = true;
                    break;
            }
            distance = Mathf.Clamp(distance, limitesDistance.x, limitesDistance.y);
            hauteur = Mathf.Clamp(hauteur, limitesHauteur.x, limitesHauteur.y);
        }

        // Sa main va vers ce point du plan (Z, hauteur), gardé dans les limites du mini-jeu (comme la souris) ; vrai
        // quand la fourche y est arrivée.
        bool Aller(Vector2 point)
        {
            point.x = Mathf.Clamp(point.x, limitesDistance.x, limitesDistance.y);
            point.y = Mathf.Clamp(point.y, limitesHauteur.x, limitesHauteur.y);
            Vector2 main = Vector2.MoveTowards(new Vector2(distance, hauteur), point, VitesseMainEmploye * Time.deltaTime);
            distance = main.x;
            hauteur = main.y;
            Vector3 tete = Repere.InverseTransformPoint(fourche.position);
            return main == point && (new Vector2(tete.z, tete.y) - point).sqrMagnitude < 0.08f * 0.08f;
        }

        protected override void MettreAJour()
        {
            // La fourche suit la souris en douceur (elle a du poids), quitte sa place
            // contre le tas pendant le mini-jeu, puis y revient.
            positionLissee = Vector3.Lerp(positionLissee, cibleOutil, 1f - Mathf.Exp(-lissage * Time.deltaTime));
            poidsOutil = Mathf.MoveTowards(poidsOutil, EnCours ? 1f : 0f, Time.deltaTime / Mathf.Max(dureeOutil, 0.0001f));
            chargeCetteImage = false;
            float s = Mathf.SmoothStep(0f, 1f, poidsOutil);
            // Retournement : la fourche fait un demi-tour sur elle-même et revient ; le foin tombe à mi-course.
            Quaternion rotation = Repere.rotation * rotationTravail;
            if (retournement >= 0f)
            {
                retournement += Time.deltaTime / Mathf.Max(dureeRetournement, 0.0001f);
                if (retournement >= 0.5f && !fourcheeLot.Vide) LacherLeFoin();
                if (retournement >= 1f) retournement = -1f;
                else rotation *= Quaternion.Euler(0f, 0f, Mathf.Sin(retournement * Mathf.PI) * 180f);
            }
            // Refus : la fourche secoue « non » (gauche-droite, de moins en moins fort).
            if (refus >= 0f)
            {
                refus += Time.deltaTime / Mathf.Max(dureeRefus, 0.0001f);
                if (refus >= 1f) refus = -1f;
                else rotation *= Quaternion.Euler(0f, Mathf.Sin(refus * Mathf.PI * 4f) * angleRefus * (1f - refus), 0f);
            }
            fourche.SetPositionAndRotation(Vector3.Lerp(Repere.TransformPoint(positionRepos), positionLissee, s),
                Quaternion.Slerp(Repere.rotation * rotationRepos, rotation, s));

            if (EnCours && poidsOutil >= 1f)
            {
                // Piquer : le bout des dents enfoncé dans le tas charge la fourche.
                Vector3 boutMonde = fourche.position + fourche.forward * longueurDents;
                Vector3 bout = Repere.InverseTransformPoint(boutMonde);
                bool dansLeTas = bout.z < bordTas && bout.y < hauteurTas && bout.y > 0.05f;
                var source = Source;
                float place = source.Vide ? 0f : fourcheeLot.QuantiteMax(source.nourriture, CapacitePlace);
                // On ne charge pas plus que ce qui tient encore dans le réceptacle : aucun foin perdu.
                var receptacle = Receptacle;
                bool receptaclePlein = false;
                if (receptacle != null && !source.Vide)
                {
                    float resteReceptacle = receptacle.Contenu.QuantiteMax(source.nourriture, receptacle.CapacitePlace) - fourcheeLot.quantite;
                    place = Mathf.Min(place, Mathf.Max(0f, resteReceptacle));
                    receptaclePlein = resteReceptacle <= 0.01f;
                }
                if (actif)
                    mains.Consigne = receptaclePlein && fourcheeLot.Vide
                        ? $"{(receptacle is Brouette ? "Brouette pleine" : "Benne pleine")}    [E] Repartir"
                        : TexteConsigne();
                if (dansLeTas && place > 0.01f && !source.Vide && fourcheeLot.Accepte(source.nourriture) && retournement < 0f)
                {
                    float pris = source.Retirer(Mathf.Min(place, vitesseRamassage * Time.deltaTime));
                    fourcheeLot.Ajouter(source.nourriture, pris, source.age, CapacitePlace);
                    Emettre(brins, boutMonde, 25f, ref accumulateurBrins);
                    finBruit = Time.time + 0.1f;
                    chargeCetteImage = pris > 0f;
                }

                // Clic gauche (le joueur) : au-dessus du réceptacle, la fourche se retourne et le foin tombe (voir
                // LacherLeFoin) ; ailleurs, elle refuse.
                var souris = Mouse.current;
                if (actif && !fourcheeLot.Vide && !dansLeTas && retournement < 0f && refus < 0f && souris != null && souris.leftButton.wasPressedThisFrame)
                {
                    if (AuDessusDuReceptacle) retournement = 0f;
                    else refus = 0f;
                }
            }
            sonFoin.volume = Mathf.MoveTowards(sonFoin.volume, Time.time < finBruit ? 0.6f : 0f, Time.deltaTime * 4f);

            fourcheeLot.Teinter(fourchee);
            fourchee.gameObject.SetActive(!fourcheeLot.Vide);
            if (!fourcheeLot.Vide)
                fourchee.localScale = echelleFourchee * Mathf.Lerp(0.3f, 1f, fourcheeLot.quantite * fourcheeLot.nourriture.encombrement / CapacitePlace);
        }

        bool AuDessusDuReceptacle => Receptacle is { } receptacle && receptacle.EstAuDessus(fourchee.position);

        // Le foin tombe dans le réceptacle. Si la fourche en est sortie pendant le retournement, elle garde son foin
        // et refuse.
        void LacherLeFoin()
        {
            if (!AuDessusDuReceptacle)
            {
                retournement = -1f;
                refus = 0f;
                return;
            }
            Receptacle.Recevoir(fourcheeLot.nourriture, fourcheeLot.quantite, fourcheeLot.age);
            brins.transform.SetPositionAndRotation(fourchee.position, Quaternion.LookRotation(Vector3.up, Vector3.forward));
            brins.Emit(30);
            fourcheeLot.quantite = 0f;
            finBruit = Time.time + 0.3f;
        }
    }
}
