using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Ranch
{
    // Le remplissage de la mangeoire (sur la mangeoire) : sac de graines en main, [E]. La caméra se place sur
    // le côté de la mangeoire et le sac vient au-dessus du bac.
    // 1) Couper : une ligne en pointillés en haut du sac ; clic gauche maintenu sur un bout de la ligne (l'un ou
    //    l'autre), puis la suivre jusqu'à l'autre bout (la fente se dessine). S'écarter de la ligne arrête la coupe : on reprend là où on
    //    s'était arrêté. Au bout, le haut du sac tombe (le sac reste ouvert : pas besoin de le recouper).
    // 2) Verser : la souris penche le sac (gauche/droite) et le monte ou le descend (haut/bas), comme le seau.
    //    Plus il penche, plus les graines coulent ; au-dessus du bac elles remplissent la mangeoire, à côté elles
    //    sont perdues. [E] : repartir (le sac revient en main avec ce qui reste ; vide, il disparaît).
    // Repère : X vers la caméra (de -X), le sac penche dans le plan YZ ; Z le long de la mangeoire.
    public class RemplissageMangeoire : MiniJeu
    {
        [Header("Coupe du sac")]
        [Tooltip("Distance (pixels, sur un écran de 1080 de haut) à laquelle le curseur peut s'écarter de la ligne.")]
        [SerializeField] float toleranceCoupe = 28f;
        [Tooltip("Nombre de traits de la ligne en pointillés.")]
        [SerializeField, Min(2)] int traits = 12;
        [Tooltip("Matériau de la ligne et de la fente.")]
        [SerializeField] Material materiauTrait;

        [Header("Son de la coupe")]
        [Tooltip("Le son de la déchirure, joué en boucle pendant qu'on suit la ligne (vide : pas de son).")]
        [SerializeField] AudioClip sonDechirure;
        [Tooltip("Le son joué une fois quand le haut du sac se détache (vide : pas de son).")]
        [SerializeField] AudioClip sonArrachement;
        [Tooltip("Volume de la déchirure quand on coupe vite (plus doux en coupant lentement, muet à l'arrêt).")]
        [SerializeField, Range(0f, 1f)] float volumeDechirure = 0.8f;
        [Tooltip("Vitesse de coupe (longueur de la ligne par seconde) à laquelle la déchirure est au plus fort.")]
        [SerializeField, Min(0.1f)] float vitesseCoupeSonore = 1.5f;
        [Tooltip("Volume du « rrrip » final quand le haut du sac se détache.")]
        [SerializeField, Range(0f, 1f)] float volumeArrachement = 1f;
        [Tooltip("Amplifie les deux sons de la coupe au-delà du volume maximal de Unity (1 = tel quel, 2 = deux fois plus fort). " +
                 "Trop haut, le son peut saturer.")]
        [SerializeField, Range(1f, 4f)] float amplification = 2f;

        [Header("Versement")]
        [Tooltip("Inclinaison (degrés) à partir de laquelle les graines commencent à couler.")]
        [SerializeField] float inclinaisonDebut = 65f;
        [Tooltip("Inclinaison (degrés) à laquelle elles coulent au plus fort.")]
        [SerializeField] float inclinaisonPlein = 130f;
        [Tooltip("Graines qui coulent au plus fort (kg par seconde).")]
        [SerializeField, Min(0.01f)] float debitMax = 1.5f;
        [Tooltip("Matériau des graines qui tombent.")]
        [SerializeField] Material materiauGraines;
        [Tooltip("Secondes pour que le sac passe de la main à sa place au-dessus du bac.")]
        [SerializeField] float dureeOutil = 0.3f;

        enum Etape { Couper, Verser }

        Mangeoire mangeoire;
        SacGraines sac;
        Camera vue;
        Etape etape;
        // Coupe : où en est la fente (0 → 1 depuis le bout où l'on a commencé), si le bouton est tenu sur la ligne,
        // et le sens (+1 : depuis le bout -X du sac, -1 : depuis le bout +X, 0 : pas encore commencé).
        float progression;
        bool coupeEnCours;
        int sens;
        readonly List<GameObject> pointilles = new List<GameObject>();
        Transform fente;
        // Versement.
        ParticleSystem jet;
        float accumulateurJet, perdues, finVersement = -1f;
        // Les graines en train de tomber : quand elles arrivent, combien, et si elles tombent dans le bac.
        readonly List<(float arrivee, float kg, bool dansLeBac)> enChute = new List<(float, float, bool)>();
        // Le sac quitte la main pour venir au-dessus du bac.
        Vector3 positionDepart;
        Quaternion rotationDepart;
        float poidsOutil, hauteurCoupe;
        // Le son de la coupe (déchirure en boucle, arrachement à la fin).
        AudioSource son;
        string message;
        float finMessage;

        protected override bool InclinaisonActive => etape == Etape.Verser;
        Vector2 Curseur => Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
        float Tolerance => toleranceCoupe * Screen.height / 1080f;

        void Awake()
        {
            mangeoire = GetComponent<Mangeoire>();
            if (!mangeoire) Debug.LogError("Ranch : le remplissage doit être sur une mangeoire.", this);
            jet = CreerJet();
            son = gameObject.AddComponent<AudioSource>();
            son.playOnAwake = false;
            son.loop = true;
            son.clip = sonDechirure;
            son.volume = 0f;
            son.spatialBlend = 0f;
        }

        // ───── Invite et consignes ─────

        public override string Decrire(Mains mainsDuJoueur, out bool peutAgir)
        {
            peutAgir = false;
            if (!mangeoire) return "";
            string etat = mangeoire.Etat;
            if (mainsDuJoueur.Inventaire.EnMain is not SacGraines sacEnMain) return etat;
            if (sacEnMain.Vide) return "Le sac est vide";
            if (!mangeoire.Accepte(sacEnMain.Graines)) return $"{etat} : d'autres graines, attends qu'elle soit vide";
            if (mangeoire.Pleine(sacEnMain.Graines)) return "Mangeoire pleine";
            peutAgir = true;
            return $"Remplir la mangeoire ({sacEnMain.Quantite:0.#} kg dans le sac) · {etat}";
        }

        protected override string TexteConsigne()
        {
            string consigne = etape == Etape.Couper
                ? "Clic gauche maintenu : suis la ligne pour couper le haut du sac"
                : reglages.modeInclinaison == ModeInclinaison.Souris
                    ? "Souris gauche/droite : pencher le sac    haut/bas : le monter ou le descendre"
                    : $"[{reglages.toucheInclinaison}] maintenu + souris : pencher le sac    souris haut/bas : le monter ou le descendre";
            string etat = sac && etape == Etape.Verser ? $"Sac {sac.Quantite:0.0} kg · {mangeoire.Etat}    " : "";
            if (Time.time < finMessage) etat = message + "    " + etat;
            return etat + consigne + "    [E] Repartir";
        }

        // ───── Début et fin ─────

        protected override void Commencer()
        {
            sac = mains.Inventaire.EnMain as SacGraines;
            vue = mains.CameraJoueur.GetComponent<Camera>();
            hauteurCoupe = hauteur;
            progression = 0f;
            coupeEnCours = false;
            sens = 0;
            perdues = 0f;
            finVersement = -1f;
            message = null;
            poidsOutil = 0f;
            if (sac)
            {
                // Le sac quitte la main : c'est le mini-jeu qui le tient au-dessus du bac.
                sac.transform.SetParent(null, true);
                positionDepart = sac.transform.position;
                rotationDepart = sac.transform.rotation;
            }
            if (sac && !sac.Ouvert)
            {
                etape = Etape.Couper;
                TracerLigne();
                son.volume = 0f;
                son.clip = sonDechirure;
                if (sonDechirure) son.Play();
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            else etape = Etape.Verser;
        }

        // Le sac revient en main avec ce qui reste ; vide, il disparaît.
        protected override void Terminer()
        {
            // Les graines encore en l'air finissent leur chute tout de suite.
            Atterrir(float.MaxValue);
            EffacerLigne();
            son.Stop();
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            if (!sac) return;
            if (perdues > 0.01f) mains.Inventaire.Annoncer($"{perdues:0.##} kg de graines tombées à côté");
            if (sac.Vide)
            {
                mains.Inventaire.Retirer(sac);
                if (perdues <= 0.01f) mains.Inventaire.Annoncer("Sac vide");
                Destroy(sac.gameObject);
            }
            else sac.Sortir(mains);
            sac = null;
        }

        // Le sac au-dessus du bac : à la hauteur voulue, penché dans le plan du repère, la face vers la caméra.
        // Pendant la coupe, il reste droit et immobile.
        protected override void PlacerOutil()
        {
            if (!sac) return;
            if (etape == Etape.Couper)
            {
                hauteur = hauteurCoupe;
                inclinaison = 0f;
            }
            // Signe inversé : souris vers la droite, le sac penche vers la droite de l'écran (vue depuis -X).
            Quaternion rotation = Repere.rotation * Quaternion.AngleAxis(-inclinaison, Vector3.right) * Quaternion.Euler(0f, -90f, 0f);
            // Il pivote autour de son milieu (tenu à deux mains) : l'ouverture reste au-dessus du bac, même pour un
            // grand sac. « hauteur » reste celle de son fond quand il est droit.
            float milieu = sac.Taille.y / 2f;
            Vector3 position = Repere.TransformPoint(0f, hauteur + milieu, distance) - rotation * Vector3.up * milieu;
            poidsOutil = Mathf.MoveTowards(poidsOutil, 1f, Time.deltaTime / Mathf.Max(dureeOutil, 0.0001f));
            float s = Mathf.SmoothStep(0f, 1f, poidsOutil);
            sac.transform.SetPositionAndRotation(Vector3.Lerp(positionDepart, position, s), Quaternion.Slerp(rotationDepart, rotation, s));
        }

        protected override void MettreAJour()
        {
            if (!actif || !sac) return;
            if (etape == Etape.Couper) Couper();
            else Verser();
            mains.Consigne = TexteConsigne();
        }

        // ───── Couper ─────

        // Les deux bouts de la ligne, en haut de la face du sac tournée vers la caméra.
        void BoutsDeLaLigne(out Vector3 debut, out Vector3 fin)
        {
            var taille = sac.Taille;
            float y = taille.y * 0.78f, z = taille.z / 2f + 0.003f;
            debut = sac.transform.TransformPoint(-taille.x * 0.45f, y, z);
            fin = sac.transform.TransformPoint(taille.x * 0.45f, y, z);
        }

        // La ligne en pointillés (des petits traits) et la fente (vide au départ), posées sur le sac.
        void TracerLigne()
        {
            EffacerLigne();
            var taille = sac.Taille;
            float y = taille.y * 0.78f, z = taille.z / 2f + 0.003f, largeur = taille.x * 0.9f;
            for (int i = 0; i < traits; i++)
            {
                float x = -largeur / 2f + largeur * i / (traits - 1);
                pointilles.Add(Trait("Pointille", new Vector3(x, y, z), new Vector3(largeur / traits * 0.5f, 0.004f, 0.002f)).gameObject);
            }
            fente = Trait("Fente", new Vector3(-largeur / 2f, y, z), new Vector3(0.0001f, 0.006f, 0.003f));
        }

        Transform Trait(string nom, Vector3 position, Vector3 echelle)
        {
            var trait = GameObject.CreatePrimitive(PrimitiveType.Cube);
            trait.name = nom;
            Destroy(trait.GetComponent<Collider>());
            if (materiauTrait) trait.GetComponent<Renderer>().sharedMaterial = materiauTrait;
            trait.transform.SetParent(sac.transform, false);
            trait.transform.localPosition = position;
            trait.transform.localScale = echelle;
            return trait.transform;
        }

        void EffacerLigne()
        {
            foreach (var trait in pointilles) if (trait) Destroy(trait);
            pointilles.Clear();
            if (fente) Destroy(fente.gameObject);
            fente = null;
        }

        void Couper()
        {
            BoutsDeLaLigne(out Vector3 boutMoins, out Vector3 boutPlus);
            Vector2 moins = vue.WorldToScreenPoint(boutMoins), plus = vue.WorldToScreenPoint(boutPlus);
            Vector2 curseur = Curseur;
            var bouton = Mouse.current?.leftButton;
            if (bouton == null) return;

            if (bouton.wasPressedThisFrame)
            {
                // Pas encore commencé : on part du bout le plus proche du curseur (l'un ou l'autre).
                if (sens == 0)
                {
                    float versMoins = Vector2.Distance(curseur, moins), versPlus = Vector2.Distance(curseur, plus);
                    if (Mathf.Min(versMoins, versPlus) <= Tolerance * 1.5f) sens = versMoins <= versPlus ? 1 : -1;
                }
                // On commence (ou on reprend) là où la fente s'est arrêtée.
                coupeEnCours = sens != 0 && Vector2.Distance(curseur, PointDeLaFente(moins, plus)) <= Tolerance * 1.5f;
                if (!coupeEnCours) Annoncer(sens == 0 ? "Appuie sur un bout de la ligne pour commencer" : "Reprends là où la fente s'arrête");
            }
            // De là où on a commencé vers l'autre bout.
            Vector2 a = sens >= 0 ? moins : plus, b = sens >= 0 ? plus : moins;
            if (bouton.wasReleasedThisFrame) coupeEnCours = false;

            float avant = progression;
            if (coupeEnCours && bouton.isPressed)
            {
                Vector2 ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(curseur - a, ab) / Mathf.Max(1f, ab.sqrMagnitude));
                if (Vector2.Distance(curseur, a + ab * t) > Tolerance)
                {
                    coupeEnCours = false;
                    Annoncer("Tu t'es écarté de la ligne : reprends là où la fente s'arrête");
                }
                // La fente avance avec le curseur, sans sauter de morceau.
                else if (t > progression) progression = Mathf.Min(t, progression + 0.25f);
            }

            // La fente remplace les pointillés au fur et à mesure, depuis le bout où l'on a commencé.
            for (int i = 0; i < pointilles.Count; i++)
            {
                float t = (float)i / (pointilles.Count - 1);
                pointilles[i].SetActive((sens >= 0 ? t : 1f - t) > progression);
            }
            if (fente)
            {
                float largeur = sac.Taille.x * 0.9f;
                float depart = sens >= 0 ? -largeur / 2f : largeur / 2f;
                var position = fente.localPosition;
                fente.localPosition = new Vector3(depart + (sens >= 0 ? 1f : -1f) * largeur * progression / 2f, position.y, position.z);
                fente.localScale = new Vector3(Mathf.Max(0.0001f, largeur * progression), fente.localScale.y, fente.localScale.z);
            }

            // La toile se déchire au rythme de la coupe : au moins 70 % du volume dès que la fente avance, tout le
            // volume (et un peu plus aigu) quand on va vite ; muette à l'arrêt.
            float allure = Mathf.Clamp01((progression - avant) / Mathf.Max(Time.deltaTime, 0.0001f) / vitesseCoupeSonore);
            float voulu = coupeEnCours && progression > avant ? Mathf.Lerp(0.7f, 1f, allure) * volumeDechirure : 0f;
            son.volume = Mathf.MoveTowards(son.volume, voulu, Time.deltaTime * (voulu > son.volume ? 12f : 5f));
            son.pitch = Mathf.Lerp(0.9f, 1.2f, allure);

            if (progression >= 0.97f) Ouvrir();
        }

        // Là où la fente s'arrête, à l'écran.
        Vector2 PointDeLaFente(Vector2 moins, Vector2 plus) =>
            sens >= 0 ? Vector2.Lerp(moins, plus, progression) : Vector2.Lerp(plus, moins, progression);

        // Coupé : le haut du sac tombe, on passe au versement (la souris reprend le sac).
        void Ouvrir()
        {
            EffacerLigne();
            son.Stop();
            son.pitch = 1f;
            if (sonArrachement) son.PlayOneShot(sonArrachement, volumeArrachement);
            var haut = sac.Ouvrir();
            if (haut) StartCoroutine(Tomber(haut));
            etape = Etape.Verser;
            coupeEnCours = false;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            Annoncer("Sac ouvert !");
        }

        // Le morceau coupé tombe en tournant, puis disparaît.
        IEnumerator Tomber(Transform morceau)
        {
            Vector3 vitesse = new Vector3(Random.Range(-0.3f, 0.3f), 0.6f, Random.Range(-0.3f, 0.3f));
            Vector3 rotation = Random.insideUnitSphere * 360f;
            for (float t = 0f; t < 0.9f; t += Time.deltaTime)
            {
                vitesse += Physics.gravity * Time.deltaTime;
                morceau.position += vitesse * Time.deltaTime;
                morceau.Rotate(rotation * Time.deltaTime, Space.World);
                yield return null;
            }
            Destroy(morceau.gameObject);
        }

        // ───── Verser ─────

        float prochainRefus;

        void Verser()
        {
            Atterrir(Time.time);
            if (finVersement >= 0f)
            {
                // Sac vide : on attend que les dernières graines soient tombées, puis on repart.
                if (Time.time >= finVersement && enChute.Count == 0) Quitter();
                return;
            }
            float ouverture = Mathf.InverseLerp(inclinaisonDebut, inclinaisonPlein, Mathf.Abs(inclinaison));
            if (ouverture <= 0f || sac.Vide || poidsOutil < 1f) return;

            // Elles quittent le sac maintenant, et n'arrivent qu'après leur chute : dans le bac (à la surface des
            // graines déjà là) ou par terre.
            Vector3 bec = sac.Ouverture;
            bool dansLeBac = mangeoire.AuDessusDuBac(bec);
            float debit = debitMax * ouverture * Time.deltaTime;
            if (dansLeBac)
            {
                // Au-dessus du bac : le sac ne verse que ce qui peut encore y entrer (en comptant les graines déjà en chute).
                // Mangeoire pleine (ou graines d'une autre sorte) : il ne coule plus rien, le sac garde ce qu'il contient.
                float enRoute = 0f;
                foreach (var (_, quantite, dedans) in enChute) if (dedans) enRoute += quantite;
                float place = mangeoire.Place(sac.Graines) - enRoute;
                if (place <= 0.0005f)
                {
                    if (Time.time >= prochainRefus) { Annoncer(mangeoire.Accepte(sac.Graines) ? "Mangeoire pleine : les graines restent dans le sac" : "Cette mangeoire contient d'autres graines"); prochainRefus = Time.time + 2f; }
                    return;
                }
                debit = Mathf.Min(debit, place);
            }
            float kg = sac.Retirer(debit);
            float chute = TempsDeChute(bec.y - (dansLeBac ? mangeoire.HauteurSurface : mangeoire.transform.position.y));
            enChute.Add((Time.time + chute, kg, dansLeBac));
            EmettreGraines(bec, 150f * ouverture, chute);
            if (sac.Vide) finVersement = Time.time + 0.3f;
        }

        // Les graines arrivées (avant « maintenant ») entrent dans la mangeoire, ou sont perdues.
        void Atterrir(float maintenant)
        {
            for (int i = 0; i < enChute.Count; i++)
            {
                var (arrivee, kg, dansLeBac) = enChute[i];
                if (arrivee > maintenant) continue;
                enChute.RemoveAt(i--);
                float entre = dansLeBac && sac && mangeoire.Accepte(sac.Graines) ? mangeoire.Ajouter(sac.Graines, kg) : 0f;
                if (kg - entre <= 0.0001f) continue;
                perdues += kg - entre;
                if (maintenant < float.MaxValue) Annoncer(dansLeBac ? "La mangeoire déborde !" : "Les graines tombent à côté !");
            }
        }

        // Le temps de tomber de cette hauteur (m), sous la gravité.
        static float TempsDeChute(float hauteur) => Mathf.Sqrt(2f * Mathf.Max(0.01f, hauteur) / Mathf.Abs(Physics.gravity.y));

        // Le filet visible : des graines qui tombent du bec et disparaissent en touchant la surface (leur durée de
        // vie est le temps de chute).
        void EmettreGraines(Vector3 bec, float parSeconde, float chute)
        {
            accumulateurJet += parSeconde * Time.deltaTime;
            int nombre = (int)accumulateurJet;
            accumulateurJet -= nombre;
            var parametres = new ParticleSystem.EmitParams { startLifetime = chute };
            for (int i = 0; i < nombre; i++)
            {
                Vector2 ecart = Random.insideUnitCircle * 0.015f;
                parametres.position = bec + new Vector3(ecart.x, 0f, ecart.y);
                parametres.velocity = new Vector3(Random.Range(-0.03f, 0.03f), 0f, Random.Range(-0.03f, 0.03f));
                jet.Emit(parametres, 1);
            }
        }

        // Le filet de graines : de petites particules qui tombent sous la gravité.
        ParticleSystem CreerJet()
        {
            var objet = new GameObject("JetGraines");
            objet.transform.SetParent(transform, false);
            var systeme = objet.AddComponent<ParticleSystem>();
            systeme.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var principal = systeme.main;
            principal.playOnAwake = false;
            principal.loop = false;
            principal.startLifetime = 0.8f;
            principal.startSpeed = 0.15f;
            principal.startSize = 0.012f;
            principal.gravityModifier = 1f;
            principal.simulationSpace = ParticleSystemSimulationSpace.World;
            principal.maxParticles = 600;
            principal.startColor = new Color(0.85f, 0.7f, 0.3f);
            var emission = systeme.emission;
            emission.enabled = false;
            var forme = systeme.shape;
            forme.shapeType = ParticleSystemShapeType.Cone;
            forme.angle = 20f;
            forme.radius = 0.02f;
            if (materiauGraines) objet.GetComponent<ParticleSystemRenderer>().sharedMaterial = materiauGraines;
            return systeme;
        }

        void Annoncer(string texte)
        {
            message = texte;
            finMessage = Time.time + 1.5f;
        }

        // L'amplification des sons de la coupe (la source audio est sur cet objet) : appliquée au son lui-même,
        // elle dépasse le volume maximal (1) d'une source. Appelé par Unity sur le fil audio.
        float gainAudio = 2f;
        void OnValidate() => gainAudio = amplification;
        void OnEnable() => gainAudio = amplification;

        void OnAudioFilterRead(float[] donnees, int canaux)
        {
            float gain = gainAudio;
            for (int i = 0; i < donnees.Length; i++) donnees[i] = Mathf.Clamp(donnees[i] * gain, -1f, 1f);
        }
    }
}
