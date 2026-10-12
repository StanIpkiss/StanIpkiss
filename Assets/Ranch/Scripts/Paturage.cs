using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // La ressource « terrain » : une réserve d'herbe commune qui repousse
    // lentement. Chaque bête qui broute y puise, donc plus le troupeau est
    // grand, plus elle s'épuise vite : c'est ce qui fait sentir la limite.
    // Le pâturage est aussi la « maison » des bêtes qui y vivent : il leur donne
    // l'accès à son abreuvoir, son râtelier et à l'horloge. Il y en a plusieurs ;
    // l'herbe ne repousse que dans celui où il n'y a pas de bêtes (il faut alterner).
    public class Paturage : MonoBehaviour
    {
        [SerializeField] ReglagesRanch reglages;
        [SerializeField] Temps temps;
        [SerializeField] Abreuvoir abreuvoir;
        [SerializeField] Ratelier ratelier;
        [Tooltip("Fiche de l'herbe de ce pâturage (valeur nutritive, gain de poids, effet sur la santé).")]
        [SerializeField] Nourriture herbe;
        [Tooltip("Nom affiché au joueur (ordres au chien).")]
        [SerializeField] string nomAffiche = "le pâturage";
        [Tooltip("Barrière par laquelle le troupeau entre et sort (Z local tourné vers l'intérieur).")]
        [SerializeField] Transform porte;
        [Tooltip("Sol du pâturage, coloré du vert au jaune selon la réserve.")]
        [SerializeField] Renderer sol;
        [Tooltip("Dimensions de la zone (X, Z) centrée sur cet objet.")]
        [SerializeField] Vector2 taille = new Vector2(30f, 24f);
        [Tooltip("Niveau du terrain (selon sa taille, voir ReglagesRanch) : il fixe le nombre max de bêtes.")]
        [SerializeField, Min(1)] int niveau = 1;
        [Tooltip("Distance gardée avec la clôture quand les bêtes errent.")]
        [SerializeField] float marge = 2f;

        static readonly List<Paturage> tous = new List<Paturage>();
        static int prochainNumero;
        Material materiauSol;

        public float Herbe { get; private set; }
        // Les minutes de cette frame, pour ce pâturage et ses bêtes (0 sans horloge : signalé au lancement).
        public float DeltaMinutes => temps ? temps.DeltaMinutes : 0f;
        // L'abreuvoir d'origine du pâturage (sauvegarde, tutoriel)…
        public Abreuvoir Abreuvoir => abreuvoir;

        // … et tous ses abreuvoirs : tous ceux qui se trouvent dans sa zone (celui d'origine, ceux qu'on a posés).
        // Les bêtes boivent au plus proche qui a de l'eau.
        readonly List<Abreuvoir> abreuvoirs = new List<Abreuvoir>();
        public IReadOnlyList<Abreuvoir> Abreuvoirs
        {
            get
            {
                abreuvoirs.Clear();
                foreach (var a in Abreuvoir.Tous) if (a && Contient(a.transform.position)) abreuvoirs.Add(a);
                return abreuvoirs;
            }
        }
        // De l'eau vient d'être versée dans l'un d'eux : les bêtes qui ont un peu soif accourent.
        public event System.Action EauVersee;
        public void SignalerEau() => EauVersee?.Invoke();

        public bool EauDisponible
        {
            get
            {
                foreach (var a in Abreuvoirs) if (a.Eau > 0.5f) return true;
                return false;
            }
        }

        // L'abreuvoir où aller boire depuis cette position : le plus proche qui a de l'eau, sinon le plus proche.
        public Abreuvoir AbreuvoirPour(Vector3 position) => PlusProche((List<Abreuvoir>)Abreuvoirs, position, a => a.Eau > 0.5f);

        // Pareil pour la nourriture : ses râteliers (celui d'origine et ceux qu'on ajouterait).
        readonly List<Ratelier> rateliers = new List<Ratelier>();
        public IReadOnlyList<Ratelier> Rateliers => rateliers;
        // Du foin vient d'être déposé dans l'un d'eux : les bêtes qui ont un peu faim accourent.
        public event System.Action FoinDepose;

        public void AjouterRatelier(Ratelier nouveau)
        {
            if (!nouveau || rateliers.Contains(nouveau)) return;
            rateliers.Add(nouveau);
            nouveau.FoinDepose += () => FoinDepose?.Invoke();
        }

        public bool FoinDisponible
        {
            get
            {
                foreach (var r in rateliers) if (r && r.Contenu.quantite >= 1f) return true;
                return false;
            }
        }

        // Le râtelier où aller manger : le plus proche qui a du foin, sinon le plus proche.
        public Ratelier RatelierPour(Vector3 position) => PlusProche(rateliers, position, r => r.Contenu.quantite >= 1f);

        // Le plus proche des points « remplis » ; s'il n'y en a aucun, le plus proche de tous (null si aucun).
        static T PlusProche<T>(List<T> points, Vector3 position, System.Func<T, bool> rempli) where T : Component
        {
            T meilleur = null;
            float meilleureDistance = float.MaxValue;
            bool meilleurRempli = false;
            foreach (var point in points)
            {
                if (!point) continue;
                bool estRempli = rempli(point);
                float distance = (point.transform.position - position).sqrMagnitude;
                if ((estRempli && !meilleurRempli) || (estRempli == meilleurRempli && distance < meilleureDistance))
                {
                    meilleur = point;
                    meilleureDistance = distance;
                    meilleurRempli = estRempli;
                }
            }
            return meilleur;
        }
        // ───── Barrières ─────
        // Les barrières de ses ouvertures (fermées au départ). Ouvertes, les bêtes peuvent s'échapper par là ;
        // le chien ouvre et referme celle de la porte du troupeau quand il le mène ailleurs.

        Barriere[] barrieres = new Barriere[0];
        public IReadOnlyList<Barriere> Barrieres => barrieres;

        // Une barrière ouverte au hasard (null : toutes fermées).
        public Barriere BarriereOuverte()
        {
            int ouvertes = 0;
            foreach (var b in barrieres) if (b && b.Ouverte) ouvertes++;
            if (ouvertes == 0) return null;
            int choisie = Random.Range(0, ouvertes);
            foreach (var b in barrieres)
                if (b && b.Ouverte && choisie-- == 0) return b;
            return null;
        }

        // La barrière de la porte du troupeau (celle par où passe le chien) : la plus proche de la porte.
        public Barriere BarriereDeLaPorte
        {
            get
            {
                Barriere meilleure = null;
                float meilleure2 = float.MaxValue;
                foreach (var b in barrieres)
                {
                    if (!b) continue;
                    float d = (b.Milieu - porte.position).sqrMagnitude;
                    if (d < meilleure2) { meilleure2 = d; meilleure = b; }
                }
                return meilleure;
            }
        }

        // Juste devant une barrière, dans le pâturage, et juste derrière, dehors (« recul » mètres).
        public Vector3 DevantLaBarriere(Barriere b, float recul = 2f) => b.Milieu - b.VersLExterieur(transform.position) * recul;
        public Vector3 DerriereLaBarriere(Barriere b, float recul = 2.5f) => b.Milieu + b.VersLExterieur(transform.position) * recul;

        public Ratelier Ratelier => ratelier;
        public Nourriture NourritureHerbe => herbe;
        public Transform Porte => porte;
        public string NomAffiche => nomAffiche;
        public static IReadOnlyList<Paturage> Tous => tous;

        public int Niveau => niveau;
        // Un terrain acheté à l'agence et posé (pas un pâturage de départ de la scène) : sauvé par son niveau,
        // et rangé au stock, il redevient un terrain à installer.
        public bool Achete { get; private set; }
        public void MarquerAchete() => Achete = true;
        public Vector2 Taille => taille;
        // Nombre max de bêtes, selon le niveau du terrain.
        public int CapaciteBetes => reglages.Niveau(niveau).maxBetes;
        public bool Plein => Occupants >= CapaciteBetes;

        // Nombre de bêtes qui vivent ici (celles en route vers un autre pâturage comptent encore pour celui-ci).
        public int Occupants { get; private set; }

        void OnEnable() => tous.Add(this);
        void OnDisable() => tous.Remove(this);

        // Remis à zéro à chaque lancement (sinon les noms continueraient d'une partie à l'autre).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reinitialiser() => prochainNumero = 0;

        public static Paturage Contenant(Vector3 position)
        {
            foreach (var paturage in tous)
                if (paturage.Contient(position)) return paturage;
            return null;
        }

        // Dans la zone (à « marge » au moins de la clôture si on en donne une).
        public bool Contient(Vector3 position, float marge = 0f)
        {
            Vector3 local = transform.InverseTransformPoint(position);
            return Mathf.Abs(local.x) <= taille.x * 0.5f - marge && Mathf.Abs(local.z) <= taille.y * 0.5f - marge;
        }

        // Chemin d'ici à un autre pâturage : devant notre barrière, la barrière, la sienne,
        // puis l'intérieur. En lignes droites : chaque pâturage est convexe et les barrières se font face.
        public Vector3[] CheminVers(Paturage autre)
        {
            return new[]
            {
                porte.position + porte.forward * 3f,
                porte.position,
                autre.porte.position,
                autre.porte.position + autre.porte.forward * 3f,
                autre.PointAleatoire(),
            };
        }

        // Chemin d'une bête échappée (dehors) pour rentrer ici : devant la porte du troupeau côté dehors, la porte,
        // puis l'intérieur.
        public Vector3[] CheminDepuisDehors()
        {
            return new[]
            {
                porte.position - porte.forward * 4f,
                porte.position,
                porte.position + porte.forward * 3f,
                PointAleatoire(),
            };
        }

        public void Arrivee() => Occupants++;
        public void Depart() => Occupants--;

        void Awake()
        {
            if (!temps) temps = FindAnyObjectByType<Temps>();
            if (!temps) Debug.LogError($"Ranch : pas d'horloge (Temps) dans la scène : l'herbe et les bêtes de {name} restent figées.", this);
            AjouterRatelier(ratelier);
            barrieres = GetComponentsInChildren<Barriere>(true);
            Herbe =Mathf.Clamp(reglages.herbeDepart, 0f, reglages.herbeMax);
            if (sol) materiauSol = sol.material;
        }

        void Update()
        {
            // L'herbe s'use au fil du temps selon le nombre de bêtes présentes ; elle repousse sans elles.
            Herbe -= Occupants * reglages.ConsommationHerbeParBeteParMinute * DeltaMinutes;
            if (!reglages.repousseSeulementSansBetes || Occupants == 0)
                Herbe += reglages.RepousseHerbeParMinute * DeltaMinutes;
            Herbe = Mathf.Clamp(Herbe, 0f, reglages.herbeMax);
            if (materiauSol) materiauSol.color = CouleurSol(reglages.herbeMax > 0f ? Herbe / reglages.herbeMax : 0f);
        }

        // Feedback d'un coup d'œil : vert tant qu'il reste plus de la moitié de l'herbe,
        // puis orange-marron quand elle s'abîme, puis terre nue quand il n'y a plus rien.
        Color CouleurSol(float niveau)
        {
            if (niveau >= 0.5f) return reglages.couleurHerbeRiche;
            if (niveau >= 0.15f) return Color.Lerp(reglages.couleurHerbeAbimee, reglages.couleurHerbeRiche, (niveau - 0.15f) / 0.35f);
            return Color.Lerp(reglages.couleurSolNu, reglages.couleurHerbeAbimee, niveau / 0.15f);
        }

        // Numéro d'arrivée (commun à tous les pâturages), utilisé par la bête pour choisir son nom et sa robe.
        public static int AttribuerNumero()
        {
            return prochainNumero++;
        }

        // Après un rechargement : les prochaines bêtes reprennent la numérotation après les bêtes sauvées.
        public static void ReprendreNumeros(int prochain) => prochainNumero = Mathf.Max(prochainNumero, prochain);

        public void RestaurerHerbe(float herbe) => Herbe = Mathf.Clamp(herbe, 0f, reglages.herbeMax);

        public Vector3 PointAleatoire()
        {
            float x = Random.Range(-taille.x * 0.5f + marge, taille.x * 0.5f - marge);
            float z = Random.Range(-taille.y * 0.5f + marge, taille.y * 0.5f - marge);
            return transform.TransformPoint(new Vector3(x, 0f, z));
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.green;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(Vector3.zero, new Vector3(taille.x, 0.1f, taille.y));
        }
    }
}
