using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Un cerf, une biche ou un wapiti de la forêt du fleuve (prefabs Animaux/Cerf, Biche, Wapiti). Il vit en harde autour
    // de sa clairière : il broute, fait quelques pas, broute encore. Quand le joueur approche (de plus loin s'il est à
    // cheval ou en véhicule), il s'enfuit au galop, et les bêtes de sa harde près de lui aussi ; une fois le joueur loin,
    // il se calme et revient vers sa clairière. On ne peut pas l'attraper.
    // Pas de corps physique : il suit le sol du terrain et refuse les pentes trop raides (rives du fleuve, bord de la
    // carte), il passe à travers les arbres. Loin du joueur, il ne fait rien (pas de calcul).
    public class Cervide : MonoBehaviour
    {
        [Header("Harde")]
        [Tooltip("Les bêtes du même numéro forment une harde : quand l'une fuit, celles qui sont près d'elle fuient aussi.")]
        [SerializeField] int harde;
        [Tooltip("Le milieu de sa clairière (à zéro : là où elle est posée).")]
        [SerializeField] Vector3 centre;
        [Tooltip("Elle flâne à moins de tant (m) du milieu de sa clairière.")]
        [SerializeField, Min(2f)] float rayon = 20f;

        [Header("Flâner")]
        [SerializeField, Min(0.1f)] float vitesseMarche = 1.1f;
        [Tooltip("Secondes passées à brouter entre deux déplacements (au hasard entre les deux valeurs).")]
        [SerializeField] Vector2 pauseBroute = new Vector2(3f, 9f);

        [Header("Fuir")]
        [Tooltip("Elle fuit quand le joueur, à pied, s'approche à moins de tant (m).")]
        [SerializeField, Min(0f)] float distanceFuite = 28f;
        [Tooltip("Pareil quand il est à cheval ou en véhicule : elle l'entend de plus loin.")]
        [SerializeField, Min(0f)] float distanceFuiteMonte = 45f;
        [SerializeField, Min(0.1f)] float vitesseFuite = 9f;
        [Tooltip("Elle se calme quand le joueur est à plus de tant (m).")]
        [SerializeField, Min(1f)] float distanceCalme = 75f;
        [Tooltip("Les bêtes de sa harde à moins de tant (m) fuient avec elle.")]
        [SerializeField, Min(0f)] float alerte = 35f;
        [Tooltip("Pente (degrés) au-delà de laquelle elle ne passe pas.")]
        [SerializeField, Range(10f, 60f)] float penteMax = 35f;

        [Header("Allure")]
        [Tooltip("Le pivot du cou : il se baisse pour brouter.")]
        [SerializeField] Transform tete;
        [Tooltip("Angle (degrés) dont le cou se baisse pour brouter.")]
        [SerializeField, Range(0f, 150f)] float angleBroute = 110f;
        [Tooltip("Tout le modèle : il bondit au galop.")]
        [SerializeField] Transform corps;
        [SerializeField, Min(0f)] float hauteurBond = 0.25f;
        [SerializeField, Min(0.1f)] float bondsParSeconde = 2.2f;

        enum Etat { Broute, Marche, Fuit }

        // Au-delà de cette distance du joueur, elle reste figée (personne ne la voit bouger).
        const float DistanceActive = 400f;

        static readonly List<Cervide> tous = new List<Cervide>();
        // Les directions essayées, dans l'ordre, quand le chemin droit est trop raide.
        static readonly float[] Detours = { 0f, 30f, -30f, 60f, -60f, 90f, -90f };

        Etat etat;
        Vector3 but;
        float finPause, vitesse, phaseBond;
        // Le joueur actuel (Joueur.Actuel), relu à chaque image : un joueur recréé (chargement, nouvelle partie) ou arrivé après le Start est suivi.
        // Ses mains ne sont recherchées que quand il change.
        Joueur joueurConnu;
        Transform joueur;
        Mains mains;

        void SuivreJoueurActuel()
        {
            var actuel = Joueur.Actuel;
            if (ReferenceEquals(actuel, joueurConnu)) return;
            joueurConnu = actuel;
            joueur = actuel ? actuel.transform : null;
            mains = actuel ? actuel.GetComponent<Mains>() : null;
        }
        Terrain terrain;
        Quaternion teteDroite;

        void OnEnable() => tous.Add(this);
        void OnDisable() => tous.Remove(this);

        void Start()
        {
            if (centre == Vector3.zero) centre = transform.position;
            terrain = TerrainJeu.Principal;
            if (tete) teteDroite = tete.localRotation;
            finPause = Time.time + Random.Range(0f, pauseBroute.y);
            transform.position = AuSol(transform.position);
        }

        void Update()
        {
            SuivreJoueurActuel();
            // Distance au carré (simples comparaisons : pas de racine carrée chaque image).
            float distance2 = joueur ? APlat(transform.position - joueur.position).sqrMagnitude : float.MaxValue;
            if (distance2 > DistanceActive * DistanceActive) return;
            float dt = Time.deltaTime;
            bool monte = mains && (mains.Monture || mains.Vehicule);
            float seuilFuite = monte ? distanceFuiteMonte : distanceFuite;
            if (etat != Etat.Fuit && distance2 < seuilFuite * seuilFuite) Alerter();

            float voulue = 0f;
            switch (etat)
            {
                case Etat.Broute:
                    if (Time.time >= finPause)
                    {
                        but = PointDeLaClairiere();
                        etat = Etat.Marche;
                    }
                    break;
                case Etat.Marche:
                    voulue = vitesseMarche;
                    if (!Avancer(but - transform.position, dt) || APlat(but - transform.position).magnitude < 0.6f)
                    {
                        etat = Etat.Broute;
                        finPause = Time.time + Random.Range(pauseBroute.x, pauseBroute.y);
                    }
                    break;
                case Etat.Fuit:
                    voulue = vitesseFuite;
                    // Loin du joueur ; trop loin de sa clairière, elle y revient en arc plutôt que de partir n'importe où.
                    Vector3 fuite = APlat(transform.position - joueur.position).normalized;
                    Vector3 versCentre = APlat(centre - transform.position);
                    float eloignement = Mathf.Clamp01(versCentre.magnitude / (rayon * 4f) - 0.5f);
                    Avancer(fuite + versCentre.normalized * eloignement, dt);
                    if (distance2 > distanceCalme * distanceCalme)
                    {
                        etat = Etat.Marche;
                        but = PointDeLaClairiere();
                    }
                    break;
            }
            vitesse = Mathf.MoveTowards(vitesse, voulue, (voulue > vitesse ? 12f : 6f) * dt);
            Animer(dt);
        }

        // Elle et les bêtes de sa harde proches d'elle partent au galop.
        void Alerter()
        {
            foreach (var autre in tous)
                if (autre.harde == harde && APlat(autre.transform.position - transform.position).magnitude <= alerte)
                    autre.etat = Etat.Fuit;
        }

        // Un pas dans cette direction (à la vitesse du moment). Une pente trop raide devant : elle essaie de biais, de
        // plus en plus ; faux si aucune direction ne passe.
        bool Avancer(Vector3 direction, float dt)
        {
            direction = APlat(direction);
            if (direction.sqrMagnitude < 0.0001f) return false;
            direction.Normalize();
            float pas = Mathf.Max(vitesse, 0.5f) * dt;
            foreach (float angle in Detours)
            {
                Vector3 essai = Quaternion.Euler(0f, angle, 0f) * direction;
                if (!Praticable(transform.position, essai)) continue;
                Vector3 position = AuSol(transform.position + essai * pas);
                transform.position = position;
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(essai), (etat == Etat.Fuit ? 360f : 150f) * dt);
                return true;
            }
            return false;
        }

        // La pente sur les 2 m devant est-elle assez douce ?
        bool Praticable(Vector3 depuis, Vector3 direction)
        {
            const float sonde = 2f;
            float ici = AuSol(depuis).y, devant = AuSol(depuis + direction * sonde).y;
            return Mathf.Abs(devant - ici) / sonde <= Mathf.Tan(penteMax * Mathf.Deg2Rad);
        }

        Vector3 PointDeLaClairiere()
        {
            var cercle = Random.insideUnitCircle * rayon;
            return AuSol(centre + new Vector3(cercle.x, 0f, cercle.y));
        }

        // Le cou se baisse pour brouter ; au galop, le corps bondit.
        void Animer(float dt)
        {
            if (tete)
            {
                var voulue = etat == Etat.Broute ? teteDroite * Quaternion.Euler(angleBroute, 0f, 0f) : teteDroite;
                tete.localRotation = Quaternion.RotateTowards(tete.localRotation, voulue, 120f * dt);
            }
            if (corps)
            {
                float galop = Mathf.Clamp01((vitesse - vitesseMarche * 2f) / Mathf.Max(0.1f, vitesseFuite - vitesseMarche * 2f));
                phaseBond += dt * bondsParSeconde * Mathf.PI;
                float y = galop > 0f ? Mathf.Abs(Mathf.Sin(phaseBond)) * hauteurBond * galop : 0f;
                corps.localPosition = new Vector3(0f, Mathf.MoveTowards(corps.localPosition.y, y, 3f * dt), 0f);
            }
        }

        Vector3 AuSol(Vector3 p)
        {
            if (terrain) p.y = terrain.SampleHeight(p) + terrain.transform.position.y;
            return p;
        }

        static Vector3 APlat(Vector3 v)
        {
            v.y = 0f;
            return v;
        }
    }
}
