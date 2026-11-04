using UnityEngine;
using UnityEngine.InputSystem;

namespace Ranch
{
    // Le rodéo (Benjamin, 2026-11-04) : le cheval calmé à l'approche (ApprocheSauvage) se monte à cru, et il essaie de faire tomber le joueur. Il GALOPE dans tous les sens
    // (Cheval le mène, `Direction`) et se débat par coups, violents et lisibles (« il faut vraiment que ça cabre ») : il casse son élan, part d'un coup vers l'arrière (cabré,
    // le joueur voit le ciel) ou vers l'avant (ruade, il voit le sol), y reste un moment, puis retombe lourdement et repart. Le joueur suit le mouvement à temps (`compenser` décoché) : [Z] quand
    // il part vers l'avant, [S] quand il part vers l'arrière. La bascule dit lequel : aucun texte. `reussitesATenir` réussites : il est débourré ; une erreur
    // (mauvaise touche ou trop tard) retire une réussite, et `erreursPourTomber` erreurs éjectent le joueur (Cheval.Ejecter), qui peut remonter. Cheval le mène depuis son Update.
    [System.Serializable]
    public class RodeoCheval
    {
        public enum Issue { Continue, Tenu, Tombe }

        [Tooltip("Réussites pour le débourrer : un point de l'objectif par réussite ; une erreur en retire une.")]
        [Min(1)] public int reussitesATenir = 3;
        [Tooltip("Erreurs (mauvaise touche ou trop tard) avant d'être éjecté.")]
        [Min(1)] public int erreursPourTomber = 2;
        [Tooltip("Coché : on compense, à l'opposé du cheval (il part vers l'avant : [S] ; vers l'arrière : [Z]). Décoché : dans son sens (vers l'avant : [Z] ; vers l'arrière : [S]). " +
                 "Se change en Play.")]
        public bool compenser;
        [Tooltip("Secondes de galop entre deux coups (au hasard entre les deux).")]
        public Vector2 galopEntreCoups = new Vector2(0.6f, 1.2f);
        [Tooltip("Secondes entre deux changements de direction de son galop (au hasard entre les deux).")]
        public Vector2 dureeDirection = new Vector2(0.5f, 1.2f);

        [Header("Un coup")]
        [Tooltip("Degrés dont il bascule : cabré, et vers l'avant.")]
        [Min(0f)] public float angleCabre = 30f, angleAvant = 26f;
        [Tooltip("Secondes pour basculer : c'est un coup, d'un seul élan.")]
        [Min(0.05f)] public float montee = 0.22f;
        [Tooltip("Secondes au plus qu'il reste basculé : le bon geste le fait retomber tout de suite.")]
        [Min(0f)] public float tenueMax = 1.3f;
        [Tooltip("Secondes pour retomber.")]
        [Min(0.05f)] public float retombee = 0.3f;
        [Tooltip("Secondes pour répondre, depuis le début du coup.")]
        [Min(0.1f)] public float tempsPourRepondre = 1.5f;
        [Tooltip("Vitesse (m/s) à laquelle il casse son élan pendant un coup.")]
        [Min(0f)] public float vitesseEnCoup = 3f;

        [Header("Secousses de l'écran (degrés)")]
        [Tooltip("En permanence pendant le rodéo.")]
        [Min(0f)] public float secousseGalop = 0.5f;
        [Tooltip("Quand il retombe.")]
        [Min(0f)] public float secousseRetombee = 1.8f;
        [Tooltip("Quand le joueur se trompe.")]
        [Min(0f)] public float secousseErreur = 3f;

        public bool EnCours { get; private set; }
        public bool EnCoup => EnCours && enCoup;
        // En degrés : positive, il part vers l'avant (le nez plonge) ; négative, il se cabre.
        public float Bascule { get; private set; }
        public int Reussites { get; private set; }
        public int Erreurs { get; private set; }
        // Où son galop tire : -1 à gauche, 1 à droite.
        public float Direction { get; private set; }

        public Vector2 Secousse
        {
            get
            {
                // Pendant un coup, il tremble à peine : le joueur doit lire sa bascule.
                float force = !EnCours ? 0f : Time.time < finErreur ? secousseErreur : Time.time < finImpact ? secousseRetombee : EnCoup ? secousseGalop * 0.3f : secousseGalop;
                return new Vector2(Mathf.Sin(Time.time * 31f), Mathf.Sin(Time.time * 23f + 1f)) * force;
            }
        }

        const float DureeSecousse = 0.25f, GraceCoup = 0.25f;
        bool AttendZ => (sens > 0f) != compenser;
        float prochainCoup, debutCoup, sens, finErreur, finImpact, prochaineDirection;
        bool enCoup, repondu, reussi;

        public void Demarrer(float attente)
        {
            EnCours = true;
            enCoup = false;
            Bascule = 0f;
            Reussites = Erreurs = numeroCoup = 0;
            finErreur = finImpact = prochaineDirection = -1f;
            prochainCoup = Time.time + attente;
        }

        public void Arreter()
        {
            EnCours = enCoup = false;
            Bascule = 0f;
        }

        // Une image, le cavalier en selle.
        public Issue Suivre(Cheval cheval)
        {
            NoterTouches();
            if (Time.time >= prochaineDirection)
            {
                Direction = Random.Range(-1f, 1f);
                prochaineDirection = Time.time + Random.Range(dureeDirection.x, dureeDirection.y);
            }
            if (!enCoup)
            {
                Bascule = 0f;
                if (Reussites >= reussitesATenir) return Terminer(Issue.Tenu);
                if (Erreurs >= erreursPourTomber) return Terminer(Issue.Tombe);
                if (Time.time < prochainCoup) return Issue.Continue;
                enCoup = true;
                numeroCoup++;
                repondu = false;
                debutCoup = Time.time;
                sens = Random.value < 0.5f ? -1f : 1f;
                reussi = false;
            }
            float passe = Time.time - debutCoup;
            if (!repondu)
            {
                // La touche attendue : voir `compenser`. Une touche déjà enfoncée compte (banc ChevalRodeo : celle gardée d'un coup au suivant prenait « trop tard »). Un nouvel
                // appui sur la bonne compte toujours, même si l'autre n'est pas encore relâchée. La mauvaise ne compte que si on l'enfonce sans la bonne, et pas dans les
                // premiers instants du coup : on ne réagit pas si vite, c'est que le joueur appuyait déjà pour autre chose.
                var clavier = Keyboard.current;
                var bonne = clavier == null ? null : AttendZ ? clavier.wKey : clavier.sKey;
                var mauvaise = clavier == null ? null : AttendZ ? clavier.sKey : clavier.wKey;
                if (bonne != null && (bonne.wasPressedThisFrame || (bonne.isPressed && !mauvaise.isPressed)))
                {
                    repondu = reussi = true;
                    Reussites++;
                    Tracer("réussi", passe);
                }
                else if ((mauvaise != null && mauvaise.wasPressedThisFrame && !bonne.isPressed && passe >= GraceCoup) || passe >= tempsPourRepondre)
                {
                    repondu = true;
                    Erreur(cheval);
                    Tracer(passe >= tempsPourRepondre ? "trop tard" : "mauvaise touche", passe);
                }
            }
            if (Erreurs >= erreursPourTomber) return Terminer(Issue.Tombe);
            // Le bon geste se voit : il renonce à son coup et retombe aussitôt.
            if (reussi && passe >= montee && passe < montee + tenueMax)
            {
                debutCoup = Time.time - montee - tenueMax;
                passe = montee + tenueMax;
            }
            Bascule = sens * (sens < 0f ? angleCabre : angleAvant) * Forme(passe);
            if (passe >= montee + tenueMax + retombee)
            {
                enCoup = false;
                Bascule = 0f;
                finImpact = Time.time + DureeSecousse;
                prochainCoup = Time.time + Random.Range(galopEntreCoups.x, galopEntreCoups.y);
            }
            return Issue.Continue;
        }

        // Le journal de chaque coup, dans la console (Benjamin, 2026-11-04 : « j'appuie sur les bonnes touches et il m'éjecte ») : ce que le jeu a reçu, et quand.
        int numeroCoup;
        float dernierZ = -100f, dernierS = -100f;

        void NoterTouches()
        {
            var clavier = Keyboard.current;
            if (clavier == null) return;
            if (clavier.wKey.isPressed) dernierZ = Time.time;
            if (clavier.sKey.isPressed) dernierS = Time.time;
        }

        void Tracer(string verdict, float passe)
        {
            Debug.Log($"Ranch : rodéo : coup {numeroCoup} vers l'{(sens < 0f ? "arrière" : "avant")} (il attend {(AttendZ ? "Z" : "S")}) : {verdict} à {passe:0.00} s. " +
                      $"Z tenue il y a {Time.time - dernierZ:0.00} s, S il y a {Time.time - dernierS:0.00} s. {Reussites} réussites, {Erreurs} erreurs.");
        }

        // 0 à 1 : d'un coup vers le haut, tenu (il tremble un peu là-haut), puis il retombe en accélérant.
        float Forme(float t)
        {
            if (t < montee) return 1f - Mathf.Pow(1f - t / montee, 3f);
            if (t < montee + tenueMax) return 1f - 0.06f * (0.5f + 0.5f * Mathf.Sin(t * 22f));
            float r = Mathf.Clamp01((t - montee - tenueMax) / retombee);
            return 1f - r * r;
        }

        void Erreur(Cheval cheval)
        {
            Erreurs++;
            Reussites = Mathf.Max(0, Reussites - 1);
            finErreur = Time.time + DureeSecousse * 1.5f;
            cheval.Raler(true, 1.5f);
        }

        Issue Terminer(Issue issue)
        {
            Arreter();
            return issue;
        }
    }
}
