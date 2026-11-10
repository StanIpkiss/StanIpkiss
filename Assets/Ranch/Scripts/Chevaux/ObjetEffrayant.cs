using UnityEngine;

namespace Ranch
{
    // Un objet qui fait peur au cheval, posé dans la carrière le temps d'une séance de désensibilisation (SeanceDesensibilisation) : il bouge un peu, et celui à atteindre est
    // cerné de jaune (règle des mini-jeux : l'endroit où aller est signalé). Pas de collider : le cheval doit pouvoir marcher dessus.
    // Un prefab par objet (2026-11-08, l'exercice est gardé) : Prefabs/Chevaux/Resources/SeancesCheval/ObjetEffrayantBache, …Drapeau, …Bidon, créés par la migration
    // « Ranch > Migrations > Chevaux : prefabs des objets des séances », avec la forme qu'avait le code (Construire) ; Benjamin les règle là. Tant qu'un prefab manque, la forme
    // est faite par code, comme avant. Le cerne reste tracé par code : son rayon est `distanceContact` de la séance, réglé sur le cheval.
    public class ObjetEffrayant : MonoBehaviour
    {
        public enum Genre { Bache, Drapeau, Bidon }

        const float HauteurSol = 0.08f, HauteurMat = 2.4f, RayonBidon = 0.3f;
        static readonly Color Jaune = new Color(1f, 0.85f, 0.1f);
        // Le dossier des prefabs des séances, sous un dossier Resources (chargés par leur nom).
        public const string DossierModeles = "SeancesCheval/";

        [Tooltip("Ce qu'il est : le texte de l'objectif et ce qui bouge en dépendent.")]
        [SerializeField] Genre genre;
        [Tooltip("Ce qui bouge un peu : la bâche, le pivot de la toile du drapeau (le bidon ne bouge pas).")]
        [SerializeField] Transform mobile;
        LineRenderer cerne;

        // La fin de l'objectif : « Amener le cheval … ».
        public string Cible => genre == Genre.Bache ? "à la bâche" : genre == Genre.Drapeau ? "au drapeau" : "au bidon";

        // Le nom du prefab de cet objet (dans DossierModeles).
        public static string NomModele(Genre genre) => "ObjetEffrayant" + genre;

        public static ObjetEffrayant Creer(Genre genre, Transform carriere, Vector3 place, float rayonCerne)
        {
            var modele = Resources.Load<ObjetEffrayant>(DossierModeles + NomModele(genre));
            var objet = modele ? Instantiate(modele, carriere, false) : Construire(genre);
            objet.name = $"Objet effrayant ({genre})";
            objet.transform.SetParent(carriere, false);
            objet.transform.localPosition = place + Vector3.up * HauteurSol;
            objet.genre = genre;
            objet.cerne = TracerCerne(objet.transform, rayonCerne);
            return objet;
        }

        // La forme provisoire de cet objet, au point zéro, sans parent (`materiau` : la matière de chaque couleur ; rien : MateriauxPartages). Sert aussi à la migration qui
        // en fait le prefab : la même forme, avec des matériaux en assets.
        public static ObjetEffrayant Construire(Genre genre, System.Func<Color, Material> materiau = null)
        {
            var objet = new GameObject($"Objet effrayant ({genre})").AddComponent<ObjetEffrayant>();
            objet.genre = genre;
            var racine = objet.transform;
            if (genre == Genre.Bache)
                objet.mobile = Forme(PrimitiveType.Cube, "Bache", racine, new Vector3(0f, 0.03f, 0f), new Vector3(3f, 0.05f, 3f), new Color(0.1f, 0.3f, 0.75f), materiau);
            else if (genre == Genre.Drapeau)
            {
                Forme(PrimitiveType.Cylinder, "Mat", racine, Vector3.up * HauteurMat / 2f, new Vector3(0.08f, HauteurMat / 2f, 0.08f), new Color(0.6f, 0.6f, 0.6f), materiau);
                objet.mobile = new GameObject("Pivot").transform;
                objet.mobile.SetParent(racine, false);
                objet.mobile.localPosition = Vector3.up * (HauteurMat - 0.45f);
                Forme(PrimitiveType.Cube, "Toile", objet.mobile, new Vector3(0.7f, 0f, 0f), new Vector3(1.4f, 0.9f, 0.03f), new Color(0.85f, 0.12f, 0.1f), materiau);
            }
            else
            {
                objet.mobile = Forme(PrimitiveType.Cylinder, "Bidon", racine, Vector3.up * RayonBidon, new Vector3(RayonBidon * 2f, 0.45f, RayonBidon * 2f), new Color(0.9f, 0.55f, 0.1f), materiau);
                objet.mobile.localRotation = Quaternion.Euler(0f, 0f, 90f);
            }
            return objet;
        }

        // Une primitive sans collider, de cette couleur : le matériau partagé de la couleur (MateriauxPartages, jamais modifié par une forme), ou celui que donne `materiau`.
        public static Transform Forme(PrimitiveType type, string nom, Transform parent, Vector3 position, Vector3 echelle, Color couleur,
                                      System.Func<Color, Material> materiau = null)
        {
            var o = GameObject.CreatePrimitive(type);
            o.name = nom;
            // Hors du jeu (la migration qui fait le prefab), Destroy n'est pas permis.
            if (Application.isPlaying) Destroy(o.GetComponent<Collider>());
            else DestroyImmediate(o.GetComponent<Collider>());
            o.transform.SetParent(parent, false);
            o.transform.localPosition = position;
            o.transform.localScale = echelle;
            o.GetComponent<Renderer>().sharedMaterial = materiau != null ? materiau(couleur) : MateriauxPartages.Lit(couleur);
            return o.transform;
        }

        // Un rectangle de traits couchés sur le sable, le centre vide (la zone de lancer, l'enclos du troupeau).
        internal static LineRenderer TracerRectangle(string nom, Transform carriere, Vector3 centre, Vector2 taille, float trait)
        {
            var o = new GameObject(nom);
            o.transform.SetParent(carriere, false);
            o.transform.SetLocalPositionAndRotation(centre, Quaternion.Euler(90f, 0f, 0f));
            var ligne = o.AddComponent<LineRenderer>();
            ligne.sharedMaterial = MateriauxPartages.Trait();
            ligne.alignment = LineAlignment.TransformZ;
            ligne.useWorldSpace = false;
            ligne.loop = true;
            ligne.widthMultiplier = trait;
            ligne.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            float x = taille.x / 2f, y = taille.y / 2f;
            ligne.positionCount = 4;
            ligne.SetPositions(new[] { new Vector3(-x, -y), new Vector3(x, -y), new Vector3(x, y), new Vector3(-x, y) });
            return ligne;
        }

        // Un cerne jaune au sol, caché au départ.
        internal static LineRenderer TracerCerne(Transform parent, float rayon)
        {
            const int Points = 48;
            var o = new GameObject("Cerne");
            o.transform.SetParent(parent, false);
            o.transform.localPosition = Vector3.up * 0.02f;
            var cerne = o.AddComponent<LineRenderer>();
            cerne.sharedMaterial = MateriauxPartages.Trait();
            cerne.startColor = cerne.endColor = Jaune;
            cerne.useWorldSpace = false;
            cerne.loop = true;
            cerne.widthMultiplier = 0.12f;
            cerne.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            cerne.positionCount = Points;
            for (int i = 0; i < Points; i++)
            {
                float a = i * Mathf.PI * 2f / Points;
                cerne.SetPosition(i, new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * rayon);
            }
            cerne.enabled = false;
            return cerne;
        }

        // Celui à atteindre : cerné de jaune.
        public void Signaler(bool signale) => cerne.enabled = signale;

        void Update()
        {
            // Un prefab dont on a retiré la pièce qui bouge : il reste immobile.
            if (!mobile) return;
            float t = Time.time;
            if (genre == Genre.Bache)
                mobile.localRotation = Quaternion.Euler(Mathf.Sin(t * 3.1f) * 1.2f, 0f, Mathf.Sin(t * 2.3f) * 1.2f);
            else if (genre == Genre.Drapeau)
                mobile.localRotation = Quaternion.Euler(0f, Mathf.Sin(t * 7f) * 22f + Mathf.Sin(t * 13f) * 10f, 0f);
            // Le bidon ne bouge pas (Benjamin, 2026-11-05).
        }
    }
}
