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
    public class Paturage : MonoBehaviour, ISuitLeRelief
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
        [Tooltip("Nombre max de bêtes de cet enclos ; 0 : celui de son niveau. (L'enclos des croisements.)")]
        [SerializeField, Min(0)] int capacitePropre;
        [Tooltip("Distance gardée avec la clôture quand les bêtes errent.")]
        [SerializeField] float marge = 2f;

        static readonly List<Paturage> tous = new List<Paturage>();
        static int prochainNumero;
        Material materiauSol;
        // L'herbe en brins, par endroits (prototype du fumier) ; null : seulement la couleur du sol.
        public HerbePaturage HerbeLocale { get; private set; }
        public Renderer Sol => sol;
        public Material MateriauSol => materiauSol;
        public float HerbeMax => reglages.herbeMax;

        public float Herbe { get; private set; }
        // Les minutes de cette frame, pour ce pâturage et ses bêtes (0 sans horloge : signalé au lancement).
        public float DeltaMinutes => temps ? temps.DeltaMinutes : 0f;
        // L'abreuvoir d'origine du pâturage (sauvegarde, tutoriel)…
        public Abreuvoir Abreuvoir => abreuvoir;

        // … et tous ses abreuvoirs : tous ceux qui se trouvent dans sa zone (celui d'origine, ceux qu'on a posés).
        // Les bêtes boivent au plus proche qui a de l'eau.
        // La liste est refaite une fois par image au plus (chaque bête la lit à chaque image) : pendant une image, elle ne change pas,
        // donc deux boucles imbriquées dessus ne se gênent pas.
        readonly List<Abreuvoir> abreuvoirs = new List<Abreuvoir>();
        int imageDesAbreuvoirs = -1;
        public IReadOnlyList<Abreuvoir> Abreuvoirs
        {
            get
            {
                if (imageDesAbreuvoirs == Time.frameCount) return abreuvoirs;
                imageDesAbreuvoirs = Time.frameCount;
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
            nouveau.FoinDepose += SignalerFoin;
        }

        void SignalerFoin() => FoinDepose?.Invoke();

        public bool FoinDisponible
        {
            get
            {
                foreach (var r in rateliers) if (r && r.Contenu.quantite >= 1f) return true;
                return false;
            }
        }

        // Le râtelier où aller manger : le plus proche qui a du foin, sinon le plus proche.
        // (2026-12-17) un râtelier garni de mieux que l'herbe (foin de qualité) : les bêtes le mangent d'abord.
        public bool MeilleurQueLHerbe
        {
            get
            {
                foreach (var r in rateliers) if (r && BonRatelier(r)) return true;
                return false;
            }
        }

        bool BonRatelier(Ratelier r) => r.Contenu.quantite >= 1f && r.Contenu.nourriture && herbe
            && r.Contenu.nourriture.gainPoids * herbe.valeurNutritive > herbe.gainPoids * r.Contenu.nourriture.valeurNutritive * 1.01f;

        public Ratelier RatelierPour(Vector3 position)
        {
            bool bon = MeilleurQueLHerbe;
            return PlusProche(rateliers, position, r => bon ? BonRatelier(r) : r.Contenu.quantite >= 1f);
        }

        // Pareil, mais seulement là où il reste une place au bord pour elle (null sinon). De l'eau quelque part : jamais un bac vide.
        public Abreuvoir AbreuvoirLibrePour(Bovin bete)
        {
            var bac = PlusProche((List<Abreuvoir>)Abreuvoirs, bete.transform.position, a => a.Eau > 0.5f, a => a.PlaceLibrePour(bete));
            return bac && bac.Eau <= 0.5f && EauDisponible ? null : bac;
        }

        public Ratelier RatelierLibrePour(Bovin bete)
        {
            bool bon = MeilleurQueLHerbe;
            var r = PlusProche(rateliers, bete.transform.position, x => bon ? BonRatelier(x) : x.Contenu.quantite >= 1f, x => x.PlaceLibrePour(bete));
            return r && r.Contenu.quantite >= 1f ? r : null;
        }

        // Le plus proche des points « remplis » ; s'il n'y en a aucun, le plus proche de tous (null si aucun).
        static T PlusProche<T>(List<T> points, Vector3 position, System.Func<T, bool> rempli, System.Func<T, bool> possible = null) where T : Component
        {
            T meilleur = null;
            float meilleureDistance = float.MaxValue;
            bool meilleurRempli = false;
            foreach (var point in points)
            {
                if (!point || (possible != null && !possible(point))) continue;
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
            foreach (var b in barrieres) if (b && b.OuvertePourLesBetes) ouvertes++;   // (2026-12-04 : pas celles qu'un salarié ouvre)
            if (ouvertes == 0) return null;
            int choisie = Random.Range(0, ouvertes);
            foreach (var b in barrieres)
                if (b && b.OuvertePourLesBetes && choisie-- == 0) return b;
            return null;
        }

        // La barrière ouverte la plus proche de ce point (null : toutes fermées).
        public Barriere BarriereOuverteLaPlusProche(Vector3 point)
        {
            Barriere meilleure = null;
            float meilleure2 = float.MaxValue;
            foreach (var b in barrieres)
            {
                if (!b || !b.OuvertePourLesBetes) continue;
                float d = (b.Milieu - point).sqrMagnitude;
                if (d < meilleure2) { meilleure2 = d; meilleure = b; }
            }
            return meilleure;
        }

        // Le pâturage (autre que celui-ci) qui a de la place et dont la porte est la plus proche de ce point (null : aucun).
        public Paturage AutrePaturageAccueillant(Vector3 point)
        {
            Paturage meilleur = null;
            float meilleur2 = float.MaxValue;
            foreach (var autre in tous)
            {
                if (autre == this || autre.Plein || !autre.porte) continue;
                float d = (autre.porte.position - point).sqrMagnitude;
                if (d < meilleur2) { meilleur2 = d; meilleur = autre; }
            }
            return meilleur;
        }

        // La barrière de la porte du troupeau (celle par où passe le chien) : la plus proche de la porte.
        public Barriere BarriereDeLaPorte
        {
            get
            {
                // Sans porte (pas encore posée, ou retirée) : pas de barrière de porte. Les appelants testent null.
                if (!porte || barrieres == null) return null;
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
        public int CapaciteBetes => capacitePropre > 0 ? capacitePropre : reglages.Niveau(niveau).maxBetes;
        public bool Plein => Occupants >= CapaciteBetes;

        // Nombre de bêtes qui vivent ici (celles en route vers un autre pâturage comptent encore pour celui-ci).
        public int Occupants { get; private set; }

        void OnEnable() => tous.Add(this);
        void OnDisable() => tous.Remove(this);

        // Les râteliers ne doivent plus appeler ce pâturage une fois détruit.
        void OnDestroy()
        {
            foreach (var r in rateliers)
                if (r) r.FoinDepose -= SignalerFoin;
            // La copie du matériau du sol (sol.material, Awake : sa couleur suit l'herbe) est à ce pâturage seul : elle part avec lui.
            if (materiauSol) Destroy(materiauSol);
        }

        // Remis à zéro à chaque lancement (sinon les noms continueraient d'une partie à l'autre).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reinitialiser() => prochainNumero = 0;

        public static Paturage Contenant(Vector3 position)
        {
            foreach (var paturage in tous)
                if (paturage.Contient(position)) return paturage;
            return null;
        }

        // ───── Coffres accrochés à la clôture (dehors) ─────

        // Seulement sur la clôture du devant (côté -Z, celui de l'entrée), sur les deux parties blanches de part et d'autre de la
        // barrière (4 m de large, au milieu) : le coffre s'accroche à hauteur de main, entre les deux lisses (comme celui qui est
        // offert avec le pâturage), le dos contre la clôture, ouvert vers l'extérieur. Chaque partie entre deux poteaux (tous les
        // 3 m environ) a deux places, au quart et aux trois quarts, jamais à cheval sur un poteau.
        public const float LargeurEntree = 4f, HauteurCoffre = 0.55f;

        public bool Amarrer(Ray regard, Vector2 tailleCoffre, float portee, out Vector3 centre, out Vector3 versDehors, out string refus)
        {
            centre = default;
            versDehors = -transform.forward;
            refus = null;
            // Le côté de l'entrée (celui de la barrière ; sinon le devant, -Z) : sa normale locale vers dehors.
            Vector2 cote = new Vector2(0f, -1f);
            bool entree = false;
            Vector3 barriereLocale = default;
            var porte = BarriereDeLaPorte;
            if (porte)
            {
                barriereLocale = transform.InverseTransformPoint(porte.Milieu);
                cote = Mathf.Abs(barriereLocale.x) / Mathf.Max(0.01f, taille.x) > Mathf.Abs(barriereLocale.z) / Mathf.Max(0.01f, taille.y)
                    ? new Vector2(Mathf.Sign(barriereLocale.x), 0f) : new Vector2(0f, Mathf.Sign(barriereLocale.z));
                entree = true;
            }
            bool lateral = Mathf.Abs(cote.x) > 0.5f;
            float signe = lateral ? cote.x : cote.y;
            float ligne = signe * (lateral ? taille.x : taille.y) * 0.5f;
            float longueurCote = lateral ? taille.y : taille.x;
            // Le point visé est celui où le regard coupe le plan vertical de la clôture de ce côté : le rayon passe entre les lisses
            // (et atteint le sol du pâturage, un abreuvoir, une bête), son impact ne dit donc rien de l'endroit visé.
            Vector3 origine = transform.InverseTransformPoint(regard.origin), sens = transform.InverseTransformDirection(regard.direction);
            float origPerp = lateral ? origine.x : origine.z, sensPerp = lateral ? sens.x : sens.z;
            if (Mathf.Abs(sensPerp) < 1e-4f) return false;
            float t = (ligne - origPerp) / sensPerp;
            if (t < 0f || t > portee) return false;
            Vector3 local = origine + sens * t;
            float along = lateral ? local.z : local.x;
            if (Mathf.Abs(along) > longueurCote * 0.5f + 0.5f) return false;

            // Les deux parties blanches : de chaque angle au bord de l'entrée.
            float milieu = entree ? (lateral ? barriereLocale.z : barriereLocale.x) : 0f;
            var troncons = entree
                ? new[] { (-longueurCote * 0.5f, milieu - LargeurEntree * 0.5f), (milieu + LargeurEntree * 0.5f, longueurCote * 0.5f) }
                : new[] { (-longueurCote * 0.5f, longueurCote * 0.5f) };

            float meilleur = float.MaxValue, place = 0f;
            foreach (var (debut, fin) in troncons)
            {
                float longueur = fin - debut;
                if (longueur < 0.3f) continue;
                int parties = Mathf.Max(1, Mathf.RoundToInt(longueur / 3f));
                float partie = longueur / parties;
                for (int k = 0; k < parties; k++)
                    foreach (float fraction in new[] { 0.25f, 0.75f })
                    {
                        float x = debut + (k + fraction) * partie;
                        if (Mathf.Abs(x - along) < meilleur) { meilleur = Mathf.Abs(x - along); place = x; }
                    }
            }
            if (meilleur == float.MaxValue) return false;

            // Le dos à 10 cm de la clôture (les poteaux font 15 cm), la profondeur vers l'extérieur, à hauteur de main.
            float dehors = ligne + signe * (0.1f + tailleCoffre.y * 0.5f);
            Vector3 centreLocal = lateral ? new Vector3(dehors, 0f, place) : new Vector3(place, 0f, dehors);
            centre = transform.TransformPoint(centreLocal);
            // (2026-12-10) au-dessus du sol sous lui : le pâturage suit le relief (SuiviRelief)
            centre.y = TerrainJeu.Sol(centre, transform.position.y) + HauteurCoffre;
            versDehors = transform.TransformDirection(new Vector3(cote.x, 0f, cote.y));
            versDehors.y = 0f;
            return true;
        }

        // Le pâturage et la place où ce coffre s'accrocherait (le plus proche du regard), ou null.
        public static Paturage Amarre(Ray regard, Vector2 tailleCoffre, float portee, out Vector3 centre, out Vector3 versDehors)
        {
            centre = default;
            versDehors = Vector3.back;
            Paturage meilleur = null;
            float distance = portee;
            foreach (var p in tous)
            {
                if (!p.Amarrer(regard, tailleCoffre, portee, out var c, out var v, out _)) continue;
                float d = Vector3.Cross(regard.direction, c - regard.origin).magnitude;
                if (d < distance) { distance = d; meilleur = p; centre = c; versDehors = v; }
            }
            return meilleur;
        }

        // Mètres avant d'arriver à « marge » de la clôture en allant par là (0 : déjà trop près) ; une barrière ouverte compte comme la clôture.
        public float AvantLaCloture(Vector3 position, Vector3 direction, float marge)
        {
            Vector3 p = transform.InverseTransformPoint(position), d = transform.InverseTransformDirection(direction);
            float mieux = 100f;
            if (Mathf.Abs(d.x) > 0.01f) mieux = Mathf.Min(mieux, (Mathf.Sign(d.x) * (taille.x * 0.5f - marge) - p.x) / d.x);
            if (Mathf.Abs(d.z) > 0.01f) mieux = Mathf.Min(mieux, (Mathf.Sign(d.z) * (taille.y * 0.5f - marge) - p.z) / d.z);
            return Mathf.Max(0f, mieux);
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

        // Une bête qui n'habite pas le pâturage (un cheval) y broute cette image : l'herbe s'use comme pour un occupant de plus. Une fois par image.
        public void Brouter() => Herbe = Mathf.Max(0f, Herbe - reglages.ConsommationHerbeParBeteParMinute * DeltaMinutes);

        void Awake()
        {
            if (!temps) temps = FindAnyObjectByType<Temps>();
            if (!temps) Debug.LogError($"Ranch : pas d'horloge (Temps) dans la scène : l'herbe et les bêtes de {name} restent figées.", this);
            AjouterRatelier(ratelier);
            barrieres = GetComponentsInChildren<Barriere>(true);
            Herbe =Mathf.Clamp(reglages.herbeDepart, 0f, reglages.herbeMax);
            if (sol) materiauSol = sol.material;
            HerbeLocale = GetComponent<HerbePaturage>();
        }

        void Start() => SuivreLeRelief();

        // ───── Le relief (2026-12-10, Benjamin : « les pâturages sont complètement droits, ils prennent pas la forme du terrain ») ─────
        // Seulement un pâturage qu'on pose (Deplacable : ceux du joueur) : l'herbe suit le sol, chaque poteau s'y plante, les lisses vont
        // d'un poteau à l'autre en suivant la pente, la barrière se met à la hauteur moyenne de ses deux bouts, l'abreuvoir, le râtelier,
        // le coffre et la pancarte se posent au sol. Voir SuiviRelief.
        SuiviRelief relief;

        public void SuivreLeRelief()
        {
            if (!Application.isPlaying || !GetComponent<Deplacable>()) return;
            relief ??= new SuiviRelief(transform);
            relief.Remettre();
            float base_ = transform.position.y;
            foreach (Transform enfant in Enfants(transform))
            {
                if (sol && enfant == sol.transform) continue;
                if (enfant.name == "Cloture")
                {
                    foreach (Transform morceau in Enfants(enfant))
                    {
                        if (morceau.name == "Poteau" || morceau.name == "Barriere") relief.Poteau(morceau, 0.25f);
                        else if (morceau.name == "Lisse") relief.Lisse(morceau, Mathf.Max(1, Mathf.RoundToInt(morceau.localScale.z / 3f)));
                        else if (morceau.name == "EmplacementBarriere") relief.BarriereAuSol(morceau, morceau.GetComponentInChildren<Barriere>(true));
                    }
                    continue;
                }
                relief.AuSol(enfant, base_);
            }
            if (sol) relief.SolHerbe(sol.GetComponent<MeshFilter>(), 1f, 0.04f);
            Physics.SyncTransforms();
            relief.Journal("pâturage");
            PaturageCloture.Demander();   // (la clôture commune avec ses voisins)
        }

        // Les enfants d'un objet, copiés (les lisses ajoutent des morceaux pendant qu'on les parcourt).
        static List<Transform> Enfants(Transform t)
        {
            var liste = new List<Transform>(t.childCount);
            foreach (Transform enfant in t) liste.Add(enfant);
            return liste;
        }

        void Update()
        {
            // L'herbe s'use au fil du temps selon le nombre de bêtes présentes ; elle repousse sans elles.
            Herbe -= Occupants * reglages.ConsommationHerbeParBeteParMinute * (HerbeLocale ? HerbeLocale.PartConsommee : 1f) * DeltaMinutes;
            if (!reglages.repousseSeulementSansBetes || Occupants == 0)
                Herbe += reglages.RepousseHerbeParMinute * DeltaMinutes;
            Herbe = Mathf.Clamp(Herbe, 0f, reglages.herbeMax);
            if (materiauSol && !HerbeLocale)   // (HerbeLocale colore le sol case par case)
            {
                // (écrite seulement si elle change : l'herbe bouge lentement, et chaque écriture passe par le matériau)
                var couleur = CouleurSol(reglages.herbeMax > 0f ? Herbe / reglages.herbeMax : 0f);
                if (!couleurSolPosee || !couleur.Equals(derniereCouleurSol))
                {
                    materiauSol.color = couleur;
                    derniereCouleurSol = couleur;
                    couleurSolPosee = true;
                }
            }
        }

        Color derniereCouleurSol;
        bool couleurSolPosee;

        // Feedback d'un coup d'œil : vert tant qu'il reste plus de la moitié de l'herbe,
        // puis orange-marron quand elle s'abîme, puis terre nue quand il n'y a plus rien.
        Color CouleurSol(float niveau)
        {
            if (niveau >= 0.5f) return reglages.couleurHerbeRiche;
            if (niveau >= 0.15f) return Color.Lerp(reglages.couleurHerbeAbimee, reglages.couleurHerbeRiche, (niveau - 0.15f) / 0.35f);
            return Color.Lerp(reglages.couleurSolNu, reglages.couleurHerbeAbimee, niveau / 0.15f);
        }

        // Sous les brins (HerbePaturage) : de la terre nue au vert, sans l'orange (il se lisait comme du sable, pas comme une herbe usée).
        public Color CouleurSousLesBrins(float part) => Color.Lerp(reglages.couleurSolNu, reglages.couleurHerbeRiche * 0.8f, Mathf.Sqrt(Mathf.Clamp01(part)));

        // Numéro d'arrivée (commun à tous les pâturages), utilisé par la bête pour choisir son nom et sa robe.
        public static int AttribuerNumero()
        {
            return prochainNumero++;
        }

        // Après un rechargement : les prochaines bêtes reprennent la numérotation après les bêtes sauvées.
        public static void ReprendreNumeros(int prochain) => prochainNumero = Mathf.Max(prochainNumero, prochain);

        // L'herbe qui repousse grâce au fumier épandu, même avec des bêtes (HerbePaturage).
        public void PousserHerbe(float points) => Herbe = Mathf.Clamp(Herbe + points, 0f, reglages.herbeMax);

        public void RestaurerHerbe(float herbe) => Herbe = Mathf.Clamp(herbe, 0f, reglages.herbeMax);

        // Y a-t-il de quoi brouter ici ? (Sans herbe par endroits : partout pareil.)
        public bool HerbeSous(Vector3 position) => !HerbeLocale || HerbeLocale.Appetissante(position) >= 0.15f;

        // La surface (m²) où les bêtes peuvent se poser (PointAleatoire).
        public float SurfaceUtile => Mathf.Max(1f, (taille.x - 2f * marge) * (taille.y - 2f * marge));

        // Un point au hasard, jamais sur un abreuvoir, un râtelier ou un autre objet (2026-12-19 : une bête créée dans le bac y restait coincée).
        // Le coin où flâner, c'est la bête qui le choisit (Bovin.PointDErrance).
        public Vector3 PointAleatoire()
        {
            Vector3 point = PointAuHasard();
            if (Application.isPlaying)
                for (int essai = 0; essai < 12 && !CheminTroupeau.Libre(point); essai++) point = PointAuHasard();
            return point;
        }

        Vector3 PointAuHasard()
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
