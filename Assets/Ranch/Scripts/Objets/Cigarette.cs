using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Ranch
{
    // Une cigarette allumée : un objet du joueur (inventaire). En main, rester appuyé sur le clic gauche la porte à
    // la bouche : elle se consume, la braise s'attise (elle éclaire) et la fumée monte plus fort. Au relâché, elle
    // revient en main et le joueur recrache la fumée, d'autant plus qu'il a tiré longtemps. Finie, elle quitte
    // l'inventaire et disparaît une fois la dernière bouffée recrachée.
    // Le modèle (prefab Objets/Cigarette) : pivot côté filtre, la cigarette suit son axe Z.
    public class Cigarette : ObjetTenu
    {
        [Header("Modèle")]
        [Tooltip("Le tabac (pivot au bout du filtre) : raccourci le long de son axe Z à mesure qu'elle se consume.")]
        [SerializeField] Transform tabac;
        [Tooltip("Le bout incandescent, placé au bout du tabac.")]
        [SerializeField] Transform bout;
        [Tooltip("La braise (matériau émissif, attisé quand on tire).")]
        [SerializeField] Renderer braise;
        [Tooltip("La petite lumière de la braise.")]
        [SerializeField] Light lueur;
        [Tooltip("La fumée qui monte du bout.")]
        [SerializeField] ParticleSystem fumeeBout;
        [Tooltip("La fumée recrachée (émise devant la bouche).")]
        [SerializeField] ParticleSystem fumeeCrachee;
        [Tooltip("Longueur du tabac neuf (m), et part qui reste quand elle est finie (le mégot).")]
        [SerializeField, Min(0.001f)] float longueurTabac = 0.062f;
        [SerializeField, Range(0f, 1f)] float partMegot = 0.12f;

        [Header("Geste")]
        [Tooltip("Rotation en main (degrés), par rapport à la caméra.")]
        [SerializeField] Vector3 rotationEnMain = new Vector3(-12f, -38f, 4f);
        [Tooltip("Position à la bouche (le filtre aux lèvres), par rapport à la caméra.")]
        [SerializeField] Vector3 positionBouche = new Vector3(0.004f, -0.05f, 0.055f);
        [Tooltip("Rotation à la bouche (degrés), par rapport à la caméra.")]
        [SerializeField] Vector3 rotationBouche = new Vector3(12f, -6f, 0f);
        [Tooltip("Secondes pour porter la cigarette à la bouche (ou la ramener).")]
        [SerializeField, Min(0.05f)] float dureeGeste = 0.35f;
        [Tooltip("Hauteur (m) de l'arc décrit pendant le geste.")]
        [SerializeField] float arcGeste = 0.03f;
        [Tooltip("Pendant qu'on tire, la cigarette est aspirée un peu vers les lèvres (m).")]
        [SerializeField] float aspiration = 0.004f;

        [Header("Consumation")]
        [Tooltip("Secondes de tirage pour finir une cigarette entière.")]
        [SerializeField, Min(0.5f)] float dureeTotale = 15f;
        [Tooltip("Secondes de tirage qui remplissent les poumons : au-delà, la bouffée ne grossit plus.")]
        [SerializeField, Min(0.1f)] float poumons = 2.5f;

        [Header("Braise")]
        [SerializeField, ColorUsage(false, true)] Color couleurBraise = new Color(4f, 0.9f, 0.15f);
        [Tooltip("Éclat de la braise au repos et quand on tire (multiplie sa couleur).")]
        [SerializeField] Vector2 eclatBraise = new Vector2(0.15f, 1f);
        [Tooltip("Intensité de la lumière au repos et quand on tire.")]
        [SerializeField] Vector2 intensiteLueur = new Vector2(0.05f, 0.8f);
        [Tooltip("Secondes pour que la braise s'attise ou retombe.")]
        [SerializeField, Min(0.01f)] float reactiviteBraise = 0.3f;
        [Tooltip("Scintillement de la braise (0 = fixe).")]
        [SerializeField, Range(0f, 1f)] float scintillement = 0.3f;

        [Header("Fumée")]
        [Tooltip("Particules par seconde qui montent du bout, au repos et quand on tire.")]
        [SerializeField] Vector2 debitBout = new Vector2(10f, 30f);
        [Tooltip("Secondes entre le relâché et le début du crachat (le temps de retirer la cigarette).")]
        [SerializeField, Min(0f)] float delaiCrachat = 0.2f;
        [Tooltip("Durée du crachat (s), poumons pleins.")]
        [SerializeField, Min(0.1f)] float dureeCrachat = 1.4f;
        [Tooltip("Particules par seconde au début du crachat, poumons pleins.")]
        [SerializeField, Min(0f)] float debitCrachat = 110f;
        [Tooltip("Vitesse de la fumée recrachée (m/s), poumons pleins : elle est vite freinée par l'air.")]
        [SerializeField, Min(0f)] float vitesseCrachat = 1.6f;
        [Tooltip("La fumée part un peu vers le bas (0 = droit devant, 1 = 45°).")]
        [SerializeField, Range(-1f, 1f)] float penteCrachat = 0.1f;
        [Tooltip("Ouverture du jet recraché (0 = un filet droit, 1 = dans tous les sens).")]
        [SerializeField, Range(0f, 1f)] float dispersionCrachat = 0.15f;

        // Toutes les cigarettes (en main, rangées ou posées).
        static readonly List<Cigarette> toutes = new List<Cigarette>();
        public static IReadOnlyList<Cigarette> Toutes => toutes;

        public override TypeObjet Type => TypeObjet.Cigarette;
        public override string Nom => "la cigarette";
        // Ce qui reste à fumer (1 = neuve, 0 = finie).
        public float Reste { get; private set; } = 1f;

        Mains mains;
        Material materiauBraise;
        float poidsBouche, eclat, bouffee;
        bool tire, finie;
        // Le crachat en cours : sa force (0 à 1, poumons pleins), son avancée (s, négative pendant le délai), sa durée.
        float forceCrachat, tempsCrachat, dureeCrachatEnCours, accumulateurCrachat;
        bool crache;

        protected override void Awake()
        {
            base.Awake();
            toutes.Add(this);
            if (braise)
            {
                // Sa copie du matériau : l'éclat change à chaque image.
                materiauBraise = braise.material;
                materiauBraise.EnableKeyword("_EMISSION");
            }
            eclat = eclatBraise.x;
            Afficher();
        }

        void OnDestroy()
        {
            toutes.Remove(this);
            if (materiauBraise) Destroy(materiauBraise);
        }

        // Une cigarette neuve, rangée : une copie de celle-ci.
        public Cigarette Copier()
        {
            var copie = Instantiate(this);
            copie.name = "Cigarette";
            copie.RestaurerReste(1f);
            copie.Ranger();
            return copie;
        }

        // Sauvegarde : ce qui restait à fumer.
        public void RestaurerReste(float reste)
        {
            Reste = Mathf.Clamp01(reste);
            Afficher();
        }

        // Le tabac raccourcit, la braise le suit.
        void Afficher()
        {
            float part = Mathf.Lerp(partMegot, 1f, Reste);
            if (tabac) tabac.localScale = new Vector3(1f, 1f, part);
            if (bout && tabac) bout.localPosition = tabac.localPosition + Vector3.forward * longueurTabac * part;
        }

        public override string Decrire(Mains mains, out bool peutAgir)
        {
            string texte = base.Decrire(mains, out peutAgir);
            return peutAgir && Reste < 0.99f ? $"{texte} (entamée)" : texte;
        }

        // ───── En main ─────

        public override void Sortir(Mains mains)
        {
            this.mains = mains;
            poidsBouche = bouffee = 0f;
            tire = crache = false;
            base.Sortir(mains);
        }

        void Update()
        {
            if (!EnMain || !mains || finie) return;
            bool appui = PeutTirer() && Mouse.current != null && Mouse.current.leftButton.isPressed;
            poidsBouche = Mathf.MoveTowards(poidsBouche, appui ? 1f : 0f, Time.deltaTime / dureeGeste);

            // Aux lèvres, on tire : la cigarette se consume, les poumons se remplissent.
            bool tirait = tire;
            tire = appui && poidsBouche >= 0.95f;
            if (tire)
            {
                Reste = Mathf.Max(0f, Reste - Time.deltaTime / dureeTotale);
                bouffee = Mathf.Min(poumons, bouffee + Time.deltaTime);
                Afficher();
                if (Reste <= 0f) Finir();
            }
            if (tirait && !tire) Cracher();
        }

        // Pas pendant un geste, un menu, au volant, ni curseur libre (le clic sert alors à l'interface).
        bool PeutTirer() => Cursor.lockState == CursorLockMode.Locked && !mains.Occupe && !mains.MenuOuvert && !mains.Vehicule
                            && ReferenceEquals(mains.Inventaire.EnMain, this);

        // La dernière bouffée : elle quitte l'inventaire (la case se libère) et disparaîtra une fois la fumée recrachée.
        void Finir()
        {
            finie = true;
            tire = false;
            Cracher();
            mains.Inventaire.Retirer(this);
            // Elle ne sert plus de modèle aux cigarettes neuves (ni n'est sauvegardée).
            toutes.Remove(this);
        }

        void Cracher()
        {
            if (bouffee <= 0.05f) { bouffee = 0f; return; }
            forceCrachat = bouffee / poumons;
            dureeCrachatEnCours = dureeCrachat * Mathf.Lerp(0.4f, 1f, forceCrachat);
            tempsCrachat = -delaiCrachat;
            accumulateurCrachat = 0f;
            crache = true;
            bouffee = 0f;
        }

        void LateUpdate()
        {
            if (!EnMain) return;
            float dt = Time.deltaTime;
            if (finie) poidsBouche = Mathf.MoveTowards(poidsBouche, 0f, dt / dureeGeste);
            PlacerEnMain();
            Attiser(dt);
            Recracher(dt);

            // Finie et revenue en main : le mégot disparaît, puis la cigarette quand le crachat est fini.
            if (finie && poidsBouche <= 0f)
            {
                foreach (var rendu in GetComponentsInChildren<MeshRenderer>()) rendu.enabled = false;
                if (lueur) lueur.enabled = false;
                if (fumeeBout) { var emission = fumeeBout.emission; emission.enabled = false; }
                if (!crache) Destroy(gameObject);
            }
        }

        // De la main à la bouche, en arc, de plus en plus lentement en arrivant.
        protected override void PlacerEnMain()
        {
            float s = Mathf.SmoothStep(0f, 1f, poidsBouche);
            Vector3 position = Vector3.Lerp(positionEnMain, positionBouche, s) + Vector3.up * arcGeste * Mathf.Sin(s * Mathf.PI);
            if (tire) position += Vector3.back * aspiration * (0.6f + 0.4f * Mathf.Sin(Time.time * 6f));
            transform.localPosition = position;
            transform.localRotation = Quaternion.Slerp(Quaternion.Euler(rotationEnMain), Quaternion.Euler(rotationBouche), s);
        }

        // La braise s'attise quand on tire (couleur, lumière, fumée du bout), et scintille.
        void Attiser(float dt)
        {
            eclat = Mathf.Lerp(eclat, tire ? eclatBraise.y : eclatBraise.x, 1f - Mathf.Exp(-dt / reactiviteBraise));
            float vif = Mathf.InverseLerp(eclatBraise.x, eclatBraise.y, eclat);
            float scintille = 1f + scintillement * (Mathf.PerlinNoise(Time.time * 9f, 0.37f) - 0.5f) * 2f;
            if (materiauBraise) materiauBraise.SetColor("_EmissionColor", couleurBraise * eclat * scintille);
            if (lueur) lueur.intensity = Mathf.Lerp(intensiteLueur.x, intensiteLueur.y, vif) * scintille;
            if (fumeeBout && !finie)
            {
                var emission = fumeeBout.emission;
                emission.rateOverTime = Mathf.Lerp(debitBout.x, debitBout.y, vif);
            }
        }

        // La fumée recrachée : un souffle fort au début, qui faiblit ; elle sort de la bouche, droit devant.
        void Recracher(float dt)
        {
            if (!crache || !fumeeCrachee || !mains) { crache = false; return; }
            tempsCrachat += dt;
            if (tempsCrachat < 0f) return;
            float avancee = tempsCrachat / dureeCrachatEnCours;
            if (avancee >= 1f) { crache = false; return; }

            float souffle = 1f - avancee;
            accumulateurCrachat += debitCrachat * forceCrachat * souffle * dt;
            int nombre = (int)accumulateurCrachat;
            accumulateurCrachat -= nombre;
            var camera = mains.CameraJoueur;
            Vector3 bouche = camera.TransformPoint(positionBouche);
            Vector3 direction = (camera.forward - camera.up * penteCrachat).normalized;
            float vitesse = vitesseCrachat * Mathf.Lerp(0.5f, 1f, forceCrachat) * Mathf.Lerp(0.4f, 1f, souffle);
            for (int i = 0; i < nombre; i++)
            {
                var parametres = new ParticleSystem.EmitParams
                {
                    position = bouche + Random.insideUnitSphere * 0.005f,
                    velocity = (direction + Random.insideUnitSphere * dispersionCrachat) * vitesse * Random.Range(0.8f, 1.1f),
                    applyShapeToPosition = false,
                };
                fumeeCrachee.Emit(parametres, 1);
            }
        }

        // ───── Rangée, posée ─────

        public override void Ranger()
        {
            tire = crache = false;
            bouffee = poidsBouche = 0f;
            base.Ranger();
        }

        public override void PoserA(Vector3 position, float rotationY)
        {
            tire = crache = false;
            bouffee = poidsBouche = 0f;
            base.PoserA(position, rotationY);
        }
    }
}
