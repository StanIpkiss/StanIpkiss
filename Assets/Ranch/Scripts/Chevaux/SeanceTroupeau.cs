using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // La séance « Diriger le troupeau », troisième compétence du cheval de particulier (Benjamin, 2026-11-05 : essai avec des ballons : pas de bêtes prêtées, ni d'animaux qui
    // apparaissent). Les ballons (BallonTroupeau) et l'enclos, tracé au sol, sont dans la carrière dès le lancement et disparaissent à la fin. Monté, le joueur pousse tous les ballons
    // dans l'enclos avant la fin du temps, qui part une fois dans la carrière. Un ballon ne bouge que si le cheval le touche : au galop, il part loin et se contrôle mal. 2 séances réussies = 100 % ; acquise, le cheval pousse les vraies bêtes de
    // plus loin (`bonusRabattage`, TroupeauChoisi). Chaque séance réussie durcit la suivante : plus de ballons, moins de temps. Cheval le mène depuis son Update.
    [System.Serializable]
    public class SeanceTroupeau
    {
        [Tooltip("Nombre de ballons : 1re, 2e séance (2 séances suffisent pour cette compétence).")]
        public Vector2Int nombresBallons = new Vector2Int(3, 4);
        [Tooltip("Secondes pour les rentrer tous : 1re, 2e séance. Valeurs de départ, à régler en jouant.")]
        public Vector2 durees = new Vector2(70f, 65f);
        [Tooltip("Taille de l'enclos tracé au sol (m).")]
        public Vector2 tailleEnclos = new Vector2(7f, 5f);
        [Tooltip("Épaisseur du trait de l'enclos (m).")]
        [Min(0.02f)] public float traitEnclos = 0.2f;

        [Header("Comment les ballons roulent")]
        [Tooltip("Touché, un ballon part à la vitesse du cheval multipliée par ce chiffre : au pas il roule un peu, au galop il part loin.")]
        [Min(0f)] public float poussee = 1.2f;
        [Tooltip("Vitesse la plus forte d'un ballon (m/s).")]
        [Min(0.1f)] public float vitesseMaxBallon = 8f;
        [Tooltip("Ce que le sable lui fait perdre (m/s²) : plus c'est haut, moins il roule loin.")]
        [Min(0f)] public float freinageSable = 1.6f;
        [Tooltip("Pareil dans l'enclos : il s'y arrête vite.")]
        [Min(0f)] public float freinageEnclos = 8f;
        [Tooltip("Vitesse gardée quand il rebondit sur la lice ou un obstacle (0 à 1).")]
        [Range(0f, 1f)] public float rebond = 0.7f;
        [Tooltip("Largeur (m) de la pente de sable le long de la lice : il y redescend vers le milieu, pour ne pas s'y coincer. À 3,5 m, il s'arrête à environ 2 m de la lice : le cheval passe encore derrière lui.")]
        [Min(0.1f)] public float margeLice = 3.5f;
        [Tooltip("Force de cette pente (m/s²) tout contre la lice. Elle doit dépasser le freinage du sable pour qu'il en redescende.")]
        [Min(0f)] public float penteLice = 3f;

        [Header("Une fois acquise, sur les vraies bêtes")]
        [Tooltip("La distance d'où le cheval pousse les bêtes choisies (TroupeauChoisi) est multipliée par ce chiffre.")]
        [Min(1f)] public float bonusRabattage = 1.4f;

        // Où peut tomber l'enclos (x) et sa profondeur (z), dans la carrière ; où partent les ballons : entre les deux obstacles.
        const float EnclosX = 4f, EnclosZ = 5.5f, HauteurTrait = 0.09f;
        static readonly Vector2 BallonsX = new Vector2(-5f, 5f), BallonsZ = new Vector2(-7f, -3.5f);
        const string ObjLieu = "seance.troupeau.lieu", ObjSeance = "seance.troupeau";

        public bool EnCours { get; private set; }

        readonly List<BallonTroupeau> ballons = new List<BallonTroupeau>();
        Cheval cheval;
        Carriere carriere;
        LineRenderer enclos;
        Vector3 centreEnclos;
        bool surPlace;
        float restant, duree;
        int rentres;
        string dernierObjectif;
        // Ce dont le texte de l'objectif dépend (ballons rentrés, ballons en tout) : tant que rien ne change, il n'est pas reconstruit.
        int cleRentres = -1, cleTotal = -1;

        // La sauvegarde : ballons rentrés, temps qui restait ; reprise juste après Commencer (les ballons déjà rentrés sont remis dans l'enclos).
        public (int, float) Avancee => (rentres, restant);
        public void Reprendre(int dejaRentres, float tempsRestant)
        {
            int n = Mathf.Clamp(dejaRentres, 0, Mathf.Max(0, ballons.Count - 1));
            for (int i = 0; i < n; i++)
            {
                ballons[i].transform.position = carriere.transform.TransformPoint(centreEnclos + new Vector3((i - n / 2f) * 0.6f, 0f, 0f));
                ballons[i].Rentrer();
            }
            rentres = n;
            if (tempsRestant > 0f) restant = Mathf.Min(tempsRestant, duree);
        }

        public void Commencer(Cheval leCheval, Carriere laCarriere, int palier)
        {
            cheval = leCheval;
            carriere = laCarriere;
            int rang = Mathf.Clamp(palier, 0, 1);
            EnCours = true;
            surPlace = false;
            rentres = 0;
            dernierObjectif = null;
            cleRentres = cleTotal = -1;
            duree = restant = durees[rang];
            centreEnclos = new Vector3(Random.Range(-EnclosX, EnclosX), 0.05f, EnclosZ);
            enclos = ObjetEffrayant.TracerRectangle("Enclos", carriere.transform, centreEnclos + Vector3.up * HauteurTrait, tailleEnclos, traitEnclos);
            enclos.startColor = enclos.endColor = new Color(1f, 0.85f, 0.1f);
            for (int i = 0; i < nombresBallons[rang]; i++)
                ballons.Add(BallonTroupeau.Creer(carriere, new Vector3(Random.Range(BallonsX.x, BallonsX.y), 0.05f, Random.Range(BallonsZ.x, BallonsZ.y))));
            Objectifs.Ajouter(ObjLieu, "Aller à la carrière");
        }

        // Une image, la séance en cours.
        public void Suivre(float dt)
        {
            foreach (var ballon in ballons) ballon.Avancer(cheval, this, ballons, dt);
            if (!surPlace)
            {
                if (!cheval.EnSelle || !carriere.Contient(cheval.transform.position)) return;
                surPlace = true;
                Objectifs.Cocher(ObjLieu);
            }
            foreach (var ballon in ballons)
            {
                if (ballon.EstRentre || !DansEnclos(ballon)) continue;
                ballon.Rentrer();
                rentres++;
                Debug.Log($"Ranch : troupeau : ballon {rentres}/{ballons.Count} rentré, {duree - restant:0.0} s sur {duree:0.0}.", cheval);
            }
            EcrireObjectif();
            if (rentres >= ballons.Count)
            {
                Objectifs.Cocher(ObjSeance);
                Finir(true);
                return;
            }
            restant -= dt;
            RepereCalme.Montrer(Mathf.Clamp01(restant / duree), false);
            if (restant > 0f) return;
            Debug.Log($"Ranch : troupeau : temps écoulé, {rentres}/{ballons.Count} rentrés.", cheval);
            Objectifs.Echouer(ObjSeance, $"{rentres} / {ballons.Count}");
            Finir(false);
        }

        bool DansEnclos(BallonTroupeau ballon)
        {
            Vector3 ecart = carriere.transform.InverseTransformPoint(ballon.transform.position) - centreEnclos;
            return Mathf.Abs(ecart.x) <= tailleEnclos.x / 2f && Mathf.Abs(ecart.z) <= tailleEnclos.y / 2f;
        }

        // L'objectif, avec un point par ballon (vert rentré, blanc sinon).
        void EcrireObjectif()
        {
            // Appelée chaque image : le texte ne dépend que de ces deux nombres.
            if (rentres == cleRentres && ballons.Count == cleTotal) return;
            cleRentres = rentres;
            cleTotal = ballons.Count;
            var texte = new System.Text.StringBuilder("Pousser les ballons dans l'enclos");
            for (int i = 0; i < ballons.Count; i++)
                texte.Append($" <color={(i < rentres ? "#5DF05D" : "#FFFFFF")}><size=180%><voffset=-0.12em>•</voffset></size></color>");
            string complet = texte.ToString();
            if (complet == dernierObjectif) return;
            dernierObjectif = complet;
            Objectifs.Ajouter(ObjSeance, complet);
        }

        void Finir(bool reussie)
        {
            int faits = rentres, total = ballons.Count;
            Nettoyer();
            cheval.Education.TerminerTroupeau(reussie, faits, total);
        }

        // Abandon : rien n'est gagné, rien n'est perdu.
        public void Arreter()
        {
            if (!EnCours) return;
            Objectifs.Retirer(ObjLieu);
            Objectifs.Retirer(ObjSeance);
            Nettoyer();
        }

        // Les ballons et l'enclos disparaissent avec la séance.
        void Nettoyer()
        {
            EnCours = false;
            foreach (var ballon in ballons)
                if (ballon) Object.Destroy(ballon.gameObject);
            ballons.Clear();
            if (enclos) Object.Destroy(enclos.gameObject);
        }
    }
}
