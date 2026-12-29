using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Un élément du ranch qu'on peut déplacer depuis le PC (pâturage, maison, grange, niche, source).
    // Son emprise au sol (rectangle, en local) sert à vérifier qu'il tient dans la propriété sans
    // chevaucher les autres. Déplacé, il emmène ce qu'il contient : les bêtes d'un pâturage, le joueur
    // s'il est dedans, la brouette et les véhicules garés à ses places.
    // Un rectangle au sol (X, Z) tourné d'un angle autour de son centre (rotation Y d'Unity, en degrés).
    public readonly struct EmpriseOrientee
    {
        public readonly Vector2 centre, demi;
        readonly Vector2 axeX, axeZ;

        public EmpriseOrientee(Vector2 centre, Vector2 demi, float rotationY)
        {
            this.centre = centre;
            this.demi = demi;
            float a = rotationY * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
            // Où vont les axes locaux X et Z de l'objet une fois tourné de « rotationY » autour de Y.
            axeX = new Vector2(c, -s);
            axeZ = new Vector2(s, c);
        }

        EmpriseOrientee(Vector2 centre, Vector2 demi, Vector2 axeX, Vector2 axeZ) { this.centre = centre; this.demi = demi; this.axeX = axeX; this.axeZ = axeZ; }
        // La même, plus large de « marge » mètres de chaque côté.
        public EmpriseOrientee Agrandie(float marge) => new EmpriseOrientee(centre, demi + Vector2.one * marge, axeX, axeZ);

        public float Surface => 4f * demi.x * demi.y;

        public Vector2 Coin(int i)
        {
            float sx = (i == 1 || i == 2) ? 1f : -1f, sz = i >= 2 ? 1f : -1f;
            return centre + axeX * (sx * demi.x) + axeZ * (sz * demi.y);
        }

        public bool Contient(Vector2 point)
        {
            Vector2 d = point - centre;
            return Mathf.Abs(Vector2.Dot(d, axeX)) <= demi.x && Mathf.Abs(Vector2.Dot(d, axeZ)) <= demi.y;
        }

        // Se chevauchent-ils de plus de « tolerance » mètres (se toucher, ou presque, est permis) ? Axes séparateurs.
        public bool Chevauche(EmpriseOrientee autre, float tolerance)
        {
            foreach (var axe in new[] { axeX, axeZ, autre.axeX, autre.axeZ })
            {
                float rayonA = demi.x * Mathf.Abs(Vector2.Dot(axeX, axe)) + demi.y * Mathf.Abs(Vector2.Dot(axeZ, axe));
                float rayonB = autre.demi.x * Mathf.Abs(Vector2.Dot(autre.axeX, axe)) + autre.demi.y * Mathf.Abs(Vector2.Dot(autre.axeZ, axe));
                if (Mathf.Abs(Vector2.Dot(autre.centre - centre, axe)) >= rayonA + rayonB - tolerance) return false;
            }
            return true;
        }
    }

    public class Deplacable : MonoBehaviour
    {
        static readonly List<Deplacable> tous = new List<Deplacable>();
        public static IReadOnlyList<Deplacable> Tous => tous;

        [SerializeField] string nom = "l'élément";
        [Tooltip("Centre de l'emprise au sol, dans le repère de l'objet (X, Z).")]
        [SerializeField] Vector2 centreEmprise;
        [Tooltip("Taille de l'emprise au sol (X, Z), rotation nulle.")]
        [SerializeField] Vector2 emprise = new Vector2(4f, 4f);
        [Header("Au PC (panneau des éléments du joueur)")]
        [SerializeField] Sprite image;
        [SerializeField, TextArea] string description;

        // Un élément créé par le code (un coffre acheté et posé) : ses réglages d'organisation au PC.
        public void Configurer(string nomElement, Vector2 centre, Vector2 tailleEmprise, Sprite imageElement, string texte)
        {
            nom = nomElement;
            centreEmprise = centre;
            emprise = tailleEmprise;
            image = imageElement;
            description = texte;
        }

        public string Nom => nom;
        public Sprite Image => image;
        public string Description => description;
        public Vector2 Emprise => emprise;
        public Vector2 CentreEmprise => centreEmprise;

        // Quel que soit le prefab : à son apparition, l'herbe du terrain ne traverse pas ses meshes (HerbeTerrain).
        void OnEnable()
        {
            tous.Add(this);
            if (!GetComponent<Paturage>()) HerbeTerrain.DegagerSous(transform);
        }
        void OnDisable() => tous.Remove(this);

        // Le rectangle occupé au sol (X, Z) pour une position et une rotation (multiple de 90°) données.
        public static Rect Rectangle(Vector3 position, float rotationY, Vector2 centreLocal, Vector2 taille)
        {
            var rotation = Quaternion.Euler(0f, rotationY, 0f);
            Vector3 centre = position + rotation * new Vector3(centreLocal.x, 0f, centreLocal.y);
            bool tourne = Mathf.RoundToInt(rotationY / 90f) % 2 != 0;
            Vector2 t = tourne ? new Vector2(taille.y, taille.x) : taille;
            return new Rect(centre.x - t.x / 2f, centre.z - t.y / 2f, t.x, t.y);
        }

        public Rect RectangleActuel => Rectangle(transform.position, transform.eulerAngles.y, centreEmprise, emprise);

        // L'emprise au sol ORIENTÉE (pour n'importe quel angle) : dans une propriété tournée (alignée sur la route), les éléments se placent
        // dans l'axe de la propriété, pas dans celui de la carte.
        public static EmpriseOrientee EmpriseDe(Vector3 position, float rotationY, Vector2 centreLocal, Vector2 taille)
        {
            Vector3 centre = position + Quaternion.Euler(0f, rotationY, 0f) * new Vector3(centreLocal.x, 0f, centreLocal.y);
            return new EmpriseOrientee(new Vector2(centre.x, centre.z), taille / 2f, rotationY);
        }

        public EmpriseOrientee EmpriseActuelle => EmpriseDe(transform.position, transform.eulerAngles.y, centreEmprise, emprise);

        // L'emprise au sol d'un modèle (dans son repère, en X et Z) : la boîte de ses maillages, plus 0,5 m tout autour ; sans maillage,
        // 6 × 6 m. Pour un bâtiment créé en jeu, dont le prefab n'a pas d'emprise (bâtiments achetés, maison d'un terrain acheté) ; avant
        // l'audit du 2026-12-02 : Grange.EmpriseDe.
        public static void EmpriseDe(GameObject modele, out Vector2 centre, out Vector2 taille)
        {
            var racine = modele.transform.worldToLocalMatrix;
            bool vide = true;
            var boite = new Bounds();
            foreach (var filtre in modele.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!filtre.sharedMesh) continue;
                var b = filtre.sharedMesh.bounds;
                var m = racine * filtre.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    var coin = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var p = m.MultiplyPoint3x4(coin);
                    if (vide) { boite = new Bounds(p, Vector3.zero); vide = false; }
                    else boite.Encapsulate(p);
                }
            }
            if (vide) { centre = Vector2.zero; taille = new Vector2(6f, 6f); return; }
            centre = new Vector2(boite.center.x, boite.center.z);
            taille = new Vector2(boite.size.x + 1f, boite.size.z + 1f);
        }

        // Pose l'élément ailleurs ; ce qu'il contient suit le même déplacement.
        public void Poser(Vector3 position, float rotationY)
        {
            Vector3 pivot = transform.position;
            Quaternion tour = Quaternion.Euler(0f, rotationY, 0f) * Quaternion.Inverse(transform.rotation);
            Vector3 Suivre(Vector3 p) => position + tour * (p - pivot);
            var avant = EmpriseActuelle;
            // (2026-12-22) à la clôture : la fourche rangée sur ses chevilles suit le pâturage
            var enclos = GetComponent<PaturageCloture>();
            var fourche = enclos ? enclos.FourcheRangee : null;

            var paturage = GetComponent<Paturage>();
            if (paturage)
                foreach (var bete in Bovin.Toutes)
                    if (bete.Paturage == paturage && !bete.AvecLeJoueur) bete.Teleporter(Suivre(bete.transform.position), tour * bete.transform.rotation);
            var poulailler = GetComponent<Poulailler>();
            if (poulailler) poulailler.SuivreDeplacement(Suivre, tour);
            // un bâtiment acheté emmène ce qu'il contient (une écurie : les chevaux de ses box ; BatimentAchete.SuivreDeplacement)
            var batiment = GetComponent<BatimentAchete>();
            if (batiment) batiment.SuivreDeplacement(Suivre, tour);
            var joueur = FindAnyObjectByType<Joueur>();
            CharacterController corpsJoueur = null;
            if (joueur && avant.Contient(new Vector2(joueur.transform.position.x, joueur.transform.position.z)))
            {
                corpsJoueur = joueur.GetComponent<CharacterController>();
                corpsJoueur.enabled = false;
                joueur.transform.SetPositionAndRotation(Suivre(joueur.transform.position), tour * joueur.transform.rotation);
            }

            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, rotationY, 0f));
            Physics.SyncTransforms();
            foreach (var brouette in FindObjectsByType<Brouette>(FindObjectsSortMode.None)) brouette.Recaler();
            foreach (var vehicule in FindObjectsByType<Vehicule>(FindObjectsSortMode.None)) vehicule.SuivrePlace();
            // Un bâtiment posé ici : l'herbe ne traverse pas ses meshes (un pâturage, lui, garde son herbe).
            if (!paturage) HerbeTerrain.DegagerSous(transform);
            AjusterSocle();
            // (2026-12-10) un pâturage ou un poulailler épouse le relief de sa nouvelle place (SuiviRelief)
            if (TryGetComponent<ISuitLeRelief>(out var relief)) relief.SuivreLeRelief();
            if (enclos) enclos.Installer(fourche);
            // (2026-12-08, Benjamin : « si je suis à l'intérieur et que je déplace la cabane, je reste freeze ») : le corps n'est remis
            // qu'une fois la maison arrivée et son socle refait, posé sur ce qu'il y a sous ses pieds ici, écarté de ce qui le coince.
            if (corpsJoueur)
            {
                Physics.SyncTransforms();
                DegagerJoueur(joueur, corpsJoueur);
                corpsJoueur.enabled = true;
            }
        }

        // Le joueur emmené avec l'élément : ses pieds sur ce qu'il y a sous lui (plancher, socle, sol : la pente n'est pas la même ici),
        // puis écarté de ce qui le chevauche (mur, meuble, employé). Tout est écrit dans la console : si ça coince encore, les chiffres sont là.
        void DegagerJoueur(Joueur joueur, CharacterController corps)
        {
            var t = joueur.transform;
            float demiHauteur = Mathf.Max(corps.height / 2f, corps.radius);
            float Pieds() => t.position.y + corps.center.y - demiHauteur;
            bool AuJoueur(Collider c) => c.transform.IsChildOf(t) || c.isTrigger;
            float piedsAvant = Pieds();

            // 1. Le sol sous ses pieds : un rayon partant de sa taille (dans son propre volume, donc libre) vers le bas.
            Vector3 depart = new Vector3(t.position.x, piedsAvant + 1f, t.position.z);
            float solTrouve = float.NaN;
            string surQuoi = "rien";
            float meilleur = float.MaxValue;
            foreach (var h in Physics.RaycastAll(depart, Vector3.down, 6f, ~0, QueryTriggerInteraction.Ignore))
                if (!AuJoueur(h.collider) && h.distance < meilleur) { meilleur = h.distance; solTrouve = h.point.y; surQuoi = h.collider.name; }
            if (!float.IsNaN(solTrouve)) t.position += Vector3.up * (solTrouve + 0.02f - piedsAvant);

            // 2. Ce qui chevauche son corps : il est poussé à l'horizontale hors de chaque collider (4 passes au plus).
            var coincePar = new List<string>();
            for (int passe = 0; passe < 4; passe++)
            {
                Vector3 centre = t.position + corps.center;
                Vector3 bas = centre + Vector3.down * (demiHauteur - corps.radius) + Vector3.up * 0.05f;
                Vector3 haut = centre + Vector3.up * (demiHauteur - corps.radius);
                bool pousse = false;
                foreach (var c in Physics.OverlapCapsule(bas, haut, corps.radius, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (AuJoueur(c) || c is TerrainCollider || (c is MeshCollider m && !m.convex)) continue;
                    if (passe == 0) coincePar.Add(c.name);
                    Vector3 axe = new Vector3(t.position.x, Mathf.Clamp(c.bounds.center.y, bas.y, haut.y), t.position.z);
                    Vector3 proche = c.ClosestPoint(axe);
                    Vector3 ecart = axe - proche;
                    ecart.y = 0f;
                    if (ecart.sqrMagnitude < 1e-6f) ecart = new Vector3(axe.x - c.bounds.center.x, 0f, axe.z - c.bounds.center.z);
                    if (ecart.sqrMagnitude < 1e-6f) continue;
                    float manque = corps.radius + 0.03f - ecart.magnitude;
                    if (manque <= 0f) continue;
                    t.position += ecart.normalized * manque;
                    pousse = true;
                }
                if (!pousse) break;
                Physics.SyncTransforms();
            }
            Debug.Log($"Ranch : {nom} déplacé avec le joueur dedans : pieds {piedsAvant:0.00} → {Pieds():0.00} (sous lui : {surQuoi} à " +
                      $"{(float.IsNaN(solTrouve) ? "—" : solTrouve.ToString("0.00"))}) ; chevauchait : " +
                      $"{(coincePar.Count == 0 ? "rien" : string.Join(", ", coincePar))} ; position {t.position:F2}.", joueur);
        }

        // ───── Le socle (2026-12-02, Benjamin : « mon terrain est sur une pente », « la maison n'est pas en accord avec le terrain ») ─────
        // Un bâtiment est posé au plus HAUT du sol sous lui (rien ne s'enfonce) : sur une pente, son côté bas flotterait. Un socle de béton
        // (ReglagesRanch.couleurSocle), sous son emprise, descend jusqu'au sol le plus bas : il est posé, pas suspendu. Pas pour un pâturage
        // (ses clôtures). Refait à chaque pose ; rien sous 12 cm. Seulement en jeu (rien n'est ajouté à la scène).
        Transform socle;
        static Material materiauSocle;

        void Start() => AjusterSocle();

        public void AjusterSocle()
        {
            // (2026-12-10) ni un poulailler : il épouse le relief comme le pâturage (SuiviRelief), plus de dalle sous tout l'enclos
            if (!Application.isPlaying || GetComponent<Paturage>() || TryGetComponent<ISuitLeRelief>(out _))
            {
                if (socle) socle.gameObject.SetActive(false);
                return;
            }
            var e = EmpriseActuelle;
            float bas = float.MaxValue;
            for (int i = 0; i < 4; i++)
            {
                Vector2 coin = e.Coin(i);
                // un peu à l'intérieur : le socle est un peu plus petit que l'emprise (qui a une marge)
                Vector2 dedans = Vector2.Lerp(coin, e.centre, 0.12f);
                bas = Mathf.Min(bas, TerrainJeu.Sol(new Vector3(dedans.x, transform.position.y, dedans.y), transform.position.y));
            }
            bas = Mathf.Min(bas, TerrainJeu.Sol(new Vector3(e.centre.x, transform.position.y, e.centre.y), transform.position.y));
            float profondeur = transform.position.y - bas;
            if (profondeur < 0.12f)
            {
                if (socle) socle.gameObject.SetActive(false);
                return;
            }
            if (!socle)
            {
                var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cube.name = "Socle";
                socle = cube.transform;
                socle.SetParent(transform, false);
                if (!materiauSocle)
                {
                    var r = ReglagesRanch.Charges;
                    var shader = Shader.Find("Universal Render Pipeline/Lit");
                    materiauSocle = shader ? new Material(shader) : new Material(cube.GetComponent<Renderer>().sharedMaterial);
                    materiauSocle.color = r ? r.couleurSocle : new Color(0.55f, 0.53f, 0.5f);
                }
                cube.GetComponent<Renderer>().sharedMaterial = materiauSocle;
            }
            socle.gameObject.SetActive(true);
            // dans le repère de l'objet (son échelle compensée) : sous l'emprise un peu réduite, du plancher (2 cm sous l'origine) au sol + 10 cm dedans
            Vector3 echelle = transform.lossyScale;
            Vector2 taille = emprise * 0.88f;
            float hauteur = profondeur + 0.1f;
            socle.localRotation = Quaternion.identity;
            socle.localPosition = new Vector3(centreEmprise.x / echelle.x, (-0.02f - hauteur / 2f) / echelle.y, centreEmprise.y / echelle.z);
            socle.localScale = new Vector3(taille.x / echelle.x, hauteur / echelle.y, taille.y / echelle.z);
        }
    }
}
