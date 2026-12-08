using UnityEngine;

namespace Ranch
{
    // LE COFFRE D'UN VÉHICULE (2026-11-28, Benjamin : « utilise le système de stock et mets-le pour les véhicules avec un coffre ; quand j'ai
    // quelque chose dans la main et que je veux le mettre dans le coffre, l'UI du stock s'affiche avec le nombre de cases et le met dedans ;
    // ensuite l'objet est dans le coffre ») : un RANGEMENT comme les autres (Stockage : nom, nombre de cases, menu glisser-déposer
    // MenuStockage), porté par le véhicule. Le nombre de cases se règle sur le prefab de chaque véhicule (le pick-up : 6) ; sur un véhicule
    // sans ce composant mais avec une boîte « Benne » (le pick-up 4x4), il est posé tout seul au premier besoin (6 cases, « Benne »).
    //  - « Ouvrir : Benne (2/6) » ouvre son menu ; rien n'y va tout seul (on glisse l'objet : depuis la barre, ou depuis la case « dans les
    //    mains » pour un carton porté). Seulement en visant le coffre (la benne) ou sa porte (le hayon), jamais depuis une portière.
    //  - Ce qui est rangé se VOIT à sa case (ci-dessous). Pas pendant qu'on conduit.
    // Les objets n'en tombent pas (Benjamin, 2026-11-28 : « non, les objets ne tombent pas »).
    // LES POULES (2026-12-08, Benjamin : « les poules ne prennent pas la place des slots ; reprends le système des slots : on la met dans
    // le slot et après elle va dans le coffre ») : une poule prend une case comme un objet (Poule est un IObjetInventaire). Poule dans les
    // bras, viser la benne ouvre ce menu : elle est dans la case « dans les mains », on la glisse dans une case ; elle se pose dans la
    // benne avec le reste (Disposer), immobile, et suit le véhicule (ITransportePoules). On la reprend en la glissant vers « dans les
    // mains » (ou en cliquant sa case), ou en la visant. Lâchée [G] sur le pick-up : la première case libre (BennePoules). Plein : refusée.
    public class CoffreVehicule : Stockage, ITransportePoules
    {
        // ON VOIT CE QU'IL Y A DANS LE COFFRE (2026-11-28, Benjamin : « faut qu'on voie les objets dans le coffre ») ; RANGÉS SANS DÉPASSER, ET
        // EN PILE (Benjamin, même jour, captures : la commode sortait par le hayon, le fauteuil par le côté : « fais attention à
        // l'organisation des objets, faut pas que ça dépasse ; mets-les en pile dans le coffre ») :
        //  - la place réelle est mesurée dans le repère du véhicule : le plancher (la boîte qui porte le coffre, « Benne ») ENTRE les ridelles
        //    (« BenneGauche », « BenneDroite ») et la ridelle avant (« BenneAvant ») jusqu'au bord arrière du plancher (le hayon) ;
        //  - chaque objet (dans l'ordre des cases) prend la place, à sa VRAIE taille (tourné d'un quart de tour si ça l'arrange), où il se
        //    pose LE PLUS BAS : au sol s'il y a de la place, sinon SUR ce qui est déjà là (une carte des hauteurs, mailles de 5 cm) ; à hauteur
        //    égale, le plus à l'avant puis le plus à gauche. Jamais au-delà des ridelles ni du hayon ; pas plus haut que les ridelles +
        //    `pileMax` ;
        //  - refait à chaque changement de contenu ; la console dit la place mesurée et où va chaque objet.
        // L'objet suit le véhicule ; on ne peut pas le viser (on vise le coffre). Les objets sans corps (à poser, terrains) restent invisibles.
        [Tooltip("Hauteur (m) de la pile au-dessus des ridelles, au plus.")]
        [SerializeField, Min(0f)] float pileMax = 0.7f;
        [Tooltip("Jeu (m) entre deux objets et contre les ridelles.")]
        [SerializeField, Min(0f)] float jeu = 0.02f;

        const float Maille = 0.05f;

        Transform ancre;
        // L'intérieur dans le repère du véhicule : coins bas (min) et haut (max, hauteur des ridelles).
        Vector3 interieurMin, interieurMax;
        bool interieurMesure;
        readonly System.Collections.Generic.Dictionary<Component, (Vector3 position, Quaternion rotation)> disposition = new();
        readonly System.Collections.Generic.Dictionary<Component, Bounds> boitesLocales = new();
        int[] signature;

        protected override void Update()
        {
            base.Update();
            // le contenu a changé : on refait la disposition
            if (signature == null || signature.Length != NombreCases) signature = new int[NombreCases];
            bool change = false;
            for (int i = 0; i < NombreCases; i++)
            {
                int id = Case(i) is Component o && o ? o.GetInstanceID() : 0;
                if (signature[i] != id) { signature[i] = id; change = true; }
            }
            if (change) Disposer();
            // chaque objet à sa place (une case qui le range le cache : il revient aussitôt)
            for (int i = 0; i < NombreCases; i++)
            {
                if (Case(i) is not Component objet || !objet || !disposition.TryGetValue(objet, out var place)) continue;
                if (objet.transform.parent != ancre || !objet.gameObject.activeSelf) Montrer(objet, place.position, place.rotation);
            }
        }

        void Montrer(Component objet, Vector3 position, Quaternion rotation)
        {
            if (objet is ObjetTransportable affaire) affaire.MontrerDans(ancre);
            else if (objet is ObjetTenu tenu) tenu.Porter(ancre);
            else if (objet is Recipient recipient) recipient.Porter(ancre);
            else if (objet is Poule poule) poule.MonterDans(this, ancre, position);
            else return;
            objet.transform.SetLocalPositionAndRotation(position, rotation);
        }

        // ───── ITransportePoules : la poule rangée dans une case ─────

        public Collider CorpsDuVehicule => Vehicule ? Vehicule.Corps : null;

        // Tous les colliders du véhicule (châssis, cabine, ridelles…) : la poule rangée n'en touche aucun.
        public Collider[] CollidersDuVehicule =>
            Vehicule ? Vehicule.GetComponentsInChildren<Collider>() : GetComponentsInParent<Collider>();

        // Reprise dans les bras (ou détruite) : sa case se libère.
        public void RetirerPoule(Poule poule)
        {
            int i = CaseDe(poule);
            if (i >= 0) Remplacer(i, null);
        }

        // Range cet objet (une poule) dans la case i et le pose tout de suite à sa place (au chargement : avant que la poule ne démarre).
        public void Ranger(int i, IObjetInventaire objet)
        {
            Remplacer(i, objet);
            Disposer();
        }

        // La boîte de l'objet dans son propre repère (ses maillages), gardée.
        Bounds BoiteLocale(Component objet)
        {
            if (boitesLocales.TryGetValue(objet, out var b)) return b;
            bool premiere = true;
            var t = objet.transform;
            foreach (var r in objet.GetComponentsInChildren<Renderer>(true))
            {
                Bounds m;
                if (r is SkinnedMeshRenderer sk) m = sk.localBounds;
                else if (r.TryGetComponent(out MeshFilter f) && f.sharedMesh) m = f.sharedMesh.bounds;
                else continue;
                for (int k = 0; k < 8; k++)
                {
                    var coin = new Vector3((k & 1) == 0 ? m.min.x : m.max.x, (k & 2) == 0 ? m.min.y : m.max.y, (k & 4) == 0 ? m.min.z : m.max.z);
                    var p = t.InverseTransformPoint(r.transform.TransformPoint(coin));
                    if (premiere) { b = new Bounds(p, Vector3.zero); premiere = false; }
                    else b.Encapsulate(p);
                }
            }
            if (premiere) b = new Bounds(Vector3.up * 0.15f, Vector3.one * 0.3f);
            boitesLocales[objet] = b;
            return b;
        }

        // La boîte d'un collider dans le repère du véhicule.
        static Bounds BoiteDans(Transform repere, BoxCollider c)
        {
            var b = new Bounds();
            for (int k = 0; k < 8; k++)
            {
                var coin = c.center + Vector3.Scale(c.size * 0.5f, new Vector3((k & 1) == 0 ? -1 : 1, (k & 2) == 0 ? -1 : 1, (k & 4) == 0 ? -1 : 1));
                var p = repere.InverseTransformPoint(c.transform.TransformPoint(coin));
                if (k == 0) b = new Bounds(p, Vector3.zero);
                else b.Encapsulate(p);
            }
            return b;
        }

        // L'intérieur du coffre, mesuré une fois (repère du véhicule).
        void MesurerInterieur()
        {
            interieurMesure = true;
            var repere = Vehicule ? Vehicule.transform : transform;
            var plancher = transform.parent ? transform.parent.GetComponent<BoxCollider>() : null;
            if (!plancher)
            {
                interieurMin = new Vector3(-0.7f, 0.9f, -2.5f);
                interieurMax = new Vector3(0.7f, 1.4f, -0.8f);
                Debug.LogWarning($"Ranch : coffre « {Nom} » : pas de boîte de plancher, intérieur pris par défaut.", this);
                return;
            }
            var sol = BoiteDans(repere, plancher);
            float xMin = sol.min.x, xMax = sol.max.x, zMin = sol.min.z, zMax = sol.max.z, haut = sol.max.y + 0.5f;
            bool ridelle = false;
            foreach (var c in repere.GetComponentsInChildren<BoxCollider>(true))
            {
                var b = BoiteDans(repere, c);
                if (c.name == "BenneGauche" || c.name == "BenneDroite")
                {
                    if (b.center.x < sol.center.x) xMin = Mathf.Max(xMin, b.max.x);
                    else xMax = Mathf.Min(xMax, b.min.x);
                    haut = ridelle ? Mathf.Max(haut, b.max.y) : b.max.y;
                    ridelle = true;
                }
                else if (c.name == "BenneAvant")
                {
                    if (b.center.z > sol.center.z) zMax = Mathf.Min(zMax, b.min.z);
                    else zMin = Mathf.Max(zMin, b.max.z);
                }
            }
            interieurMin = new Vector3(xMin + jeu, sol.max.y, zMin + jeu);
            interieurMax = new Vector3(xMax - jeu, haut, zMax - jeu);
            Debug.Log($"Ranch : coffre « {Nom} » : boîtes de collision : {interieurMax.x - interieurMin.x:0.00} × {interieurMax.z - interieurMin.z:0.00} m, " +
                      $"ridelles à {haut - sol.max.y:0.00} m du plancher{(ridelle ? "" : " (pas de ridelle trouvée : 0,5 m)")}.", this);
            MesurerForme(repere);
        }

        // LA VRAIE FORME (2026-11-28, mesure de l'essai : les boîtes de collision donnaient 1,88 m de large, la benne VISIBLE est plus
        // étroite — ridelles épaisses, passages de roue — : la commode rentrait dans la ridelle) : les triangles du véhicule (hayon fermé,
        // mesuré au démarrage) qui dépassent du plancher dans l'intérieur sont reportés sur la carte des hauteurs, maille par maille :
        // ce qui monte à plus de 75 % des ridelles est INTERDIT (ridelles, hayon) ; plus bas (passages de roue), c'est un APPUI : on se pose
        // dessus, jamais dedans. Carte écrite dans Logs/Tests/coffre.txt (éditeur).
        float[,] obstacles;

        void MesurerForme(Transform repere)
        {
            int nx = Mathf.Max(1, Mathf.FloorToInt((interieurMax.x - interieurMin.x) / Maille));
            int nz = Mathf.Max(1, Mathf.FloorToInt((interieurMax.z - interieurMin.z) / Maille));
            obstacles = new float[nx, nz];
            float ridelles = interieurMax.y - interieurMin.y, plafond = ridelles + pileMax;
            float seuilInterdit = ridelles * 0.75f;
            int triangles = 0, illisibles = 0;
            foreach (var filtre in repere.GetComponentsInChildren<MeshFilter>(true))
            {
                var mesh = filtre.sharedMesh;
                if (!mesh || filtre.GetComponentInParent<ObjetTransportable>() || (ancre && filtre.transform.IsChildOf(ancre))) continue;
                Vector3[] sommets;
                int[] tris;
                try { sommets = mesh.vertices; tris = mesh.triangles; }
                catch (System.Exception) { illisibles++; continue; }
                if (sommets.Length == 0) { illisibles++; continue; }
                var versVehicule = repere.worldToLocalMatrix * filtre.transform.localToWorldMatrix;
                for (int t = 0; t + 2 < tris.Length; t += 3)
                {
                    Vector3 a = versVehicule.MultiplyPoint3x4(sommets[tris[t]]), b = versVehicule.MultiplyPoint3x4(sommets[tris[t + 1]]),
                            c = versVehicule.MultiplyPoint3x4(sommets[tris[t + 2]]);
                    // hors de l'intérieur : ignoré
                    if (Mathf.Max(a.x, b.x, c.x) < interieurMin.x || Mathf.Min(a.x, b.x, c.x) > interieurMax.x) continue;
                    if (Mathf.Max(a.z, b.z, c.z) < interieurMin.z || Mathf.Min(a.z, b.z, c.z) > interieurMax.z) continue;
                    if (Mathf.Max(a.y, b.y, c.y) < interieurMin.y + 0.03f || Mathf.Min(a.y, b.y, c.y) > interieurMin.y + plafond) continue;
                    triangles++;
                    // échantillonné tous les 2,5 cm
                    float cote = Mathf.Max((a - b).magnitude, (b - c).magnitude, (c - a).magnitude);
                    int n = Mathf.Clamp(Mathf.CeilToInt(cote / 0.025f), 1, 200);
                    for (int i = 0; i <= n; i++)
                        for (int j = 0; j <= n - i; j++)
                        {
                            Vector3 p = a + (b - a) * (i / (float)n) + (c - a) * (j / (float)n);
                            float h = p.y - interieurMin.y;
                            if (h < 0.03f || h > plafond) continue;
                            int cx = Mathf.FloorToInt((p.x - interieurMin.x) / Maille), cz = Mathf.FloorToInt((p.z - interieurMin.z) / Maille);
                            if (cx < 0 || cz < 0 || cx >= nx || cz >= nz) continue;
                            if (h > obstacles[cx, cz]) obstacles[cx, cz] = h;
                        }
                }
            }
            int interdites = 0, appuis = 0;
            for (int x = 0; x < nx; x++)
                for (int z = 0; z < nz; z++)
                {
                    if (obstacles[x, z] >= seuilInterdit) { obstacles[x, z] = float.PositiveInfinity; interdites++; }
                    else if (obstacles[x, z] > 0f) appuis++;
                }
            // la largeur libre au milieu de la benne (pour la console)
            int libresMilieu = 0;
            for (int x = 0; x < nx; x++) if (!float.IsInfinity(obstacles[x, nz / 2])) libresMilieu++;
            Debug.Log($"Ranch : coffre « {Nom} » : forme mesurée sur {triangles} triangles{(illisibles > 0 ? $" ({illisibles} maillage(s) illisible(s))" : "")} : " +
                      $"{interdites} mailles interdites, {appuis} d'appui (passages de roue…) ; au milieu, {libresMilieu * Maille:0.00} m libres de large.", this);
#if UNITY_EDITOR
            try
            {
                // vue de dessus, l'avant en haut : « # » interdit, « + » appui, « . » libre (une lettre = 10 cm)
                var carte = new System.Text.StringBuilder();
                carte.AppendLine($"Coffre « {Nom} » — {System.DateTime.Now:yyyy-MM-dd HH:mm:ss}");
                carte.AppendLine($"intérieur (boîtes) {interieurMax.x - interieurMin.x:0.00} x {interieurMax.z - interieurMin.z:0.00} m, ridelles {ridelles:0.00} m ; {triangles} triangles ; # interdit, + appui, . libre ; l'avant en haut");
                for (int z = nz - 1; z >= 0; z -= 2)
                {
                    for (int x = 0; x < nx; x += 2)
                    {
                        float h = obstacles[x, z];
                        carte.Append(float.IsInfinity(h) ? '#' : h > 0f ? '+' : '.');
                    }
                    carte.AppendLine();
                }
                System.IO.Directory.CreateDirectory("Logs/Tests");
                System.IO.File.WriteAllText("Logs/Tests/coffre.txt", carte.ToString());
            }
            catch (System.Exception) { }
#endif
        }

        // Mesuré au démarrage : le hayon est fermé.
        protected override void Start()
        {
            base.Start();
            if (!interieurMesure) MesurerInterieur();
        }

        // La disposition de tout le contenu : chaque objet, dans l'ordre des cases, là où il se pose le plus bas.
        void Disposer()
        {
            if (!interieurMesure) MesurerInterieur();
            if (!ancre)
            {
                ancre = new GameObject("Contenu du coffre").transform;
                ancre.SetParent(Vehicule ? Vehicule.transform : transform, false);
            }
            disposition.Clear();
            int nx = Mathf.Max(1, Mathf.FloorToInt((interieurMax.x - interieurMin.x) / Maille));
            int nz = Mathf.Max(1, Mathf.FloorToInt((interieurMax.z - interieurMin.z) / Maille));
            var hauteurs = new float[nx, nz];
            if (obstacles != null && obstacles.GetLength(0) == nx && obstacles.GetLength(1) == nz) System.Array.Copy(obstacles, hauteurs, obstacles.Length);
            float plafond = interieurMax.y - interieurMin.y + pileMax;
            var journal = new System.Text.StringBuilder();
            for (int i = 0; i < NombreCases; i++)
            {
                if (Case(i) is not Component objet || !objet) continue;
                if (objet is not (ObjetTransportable or ObjetTenu or Recipient or Poule)) continue;
                var b = BoiteLocale(objet);
                bool trouve = false;
                float meilleurY = float.MaxValue;
                int bx = 0, bz = 0, bfx = 1, bfz = 1;
                bool bTourne = false;
                foreach (bool tourne in new[] { false, true })
                {
                    float lx = (tourne ? b.size.z : b.size.x) + jeu, lz = (tourne ? b.size.x : b.size.z) + jeu;
                    int fx = Mathf.CeilToInt(lx / Maille), fz = Mathf.CeilToInt(lz / Maille);
                    if (fx > nx || fz > nz) continue;   // trop grand dans ce sens
                    // de l'avant (z haut) vers l'arrière, de gauche à droite
                    for (int z = nz - fz; z >= 0; z--)
                        for (int x = 0; x + fx <= nx; x++)
                        {
                            float y = 0f;
                            for (int a = x; a < x + fx; a++)
                                for (int c = z; c < z + fz; c++)
                                    if (hauteurs[a, c] > y) y = hauteurs[a, c];
                            if (y + b.size.y > plafond) continue;
                            if (y < meilleurY - 0.001f)
                            {
                                meilleurY = y; bx = x; bz = z; bfx = fx; bfz = fz; bTourne = tourne; trouve = true;
                            }
                        }
                }
                if (!trouve)
                {
                    // aucune place sous le plafond : au milieu, sur le plus haut (rare : un objet plus grand que la benne)
                    bfx = Mathf.Min(nx, Mathf.CeilToInt(b.size.x / Maille)); bfz = Mathf.Min(nz, Mathf.CeilToInt(b.size.z / Maille));
                    bx = (nx - bfx) / 2; bz = (nz - bfz) / 2; bTourne = false; meilleurY = 0f;
                    for (int a = bx; a < bx + bfx; a++)
                        for (int c = bz; c < bz + bfz; c++)
                            if (!float.IsInfinity(hauteurs[a, c])) meilleurY = Mathf.Max(meilleurY, hauteurs[a, c]);
                }
                for (int a = bx; a < bx + bfx; a++)
                    for (int c = bz; c < bz + bfz; c++)
                        if (!float.IsInfinity(hauteurs[a, c])) hauteurs[a, c] = meilleurY + b.size.y;
                var rotation = bTourne ? Quaternion.Euler(0f, 90f, 0f) : Quaternion.identity;
                // le coin bas de son emprise → la position de son pivot
                Vector3 coin = new Vector3(interieurMin.x + bx * Maille, interieurMin.y + meilleurY + 0.005f, interieurMin.z + bz * Maille);
                Vector3 demi = new Vector3(bfx * Maille * 0.5f, b.size.y * 0.5f, bfz * Maille * 0.5f);
                Vector3 position = coin + demi - rotation * b.center;
                disposition[objet] = (position, rotation);
                Montrer(objet, position, rotation);
                journal.Append($"\n  case {i + 1} : {objet.name} {b.size.x:0.00}×{b.size.z:0.00}×{b.size.y:0.00} m{(bTourne ? " tourné" : "")} → {(meilleurY > 0.01f ? $"EN PILE à {meilleurY:0.00} m" : "au sol")}, " +
                               $"x {coin.x - interieurMin.x:0.00}, depuis l'avant {interieurMax.z - (coin.z + bfz * Maille):0.00} m{(trouve ? "" : " (PAS DE PLACE : au milieu)")}");
            }
            if (journal.Length > 0) Debug.Log($"Ranch : coffre « {Nom} » : disposition{journal}", this);
        }

        Vehicule vehicule;

        public Vehicule Vehicule => vehicule ? vehicule : vehicule = GetComponentInParent<Vehicule>();

        // Le coffre de ce véhicule (null : il n'en a pas).
        public static CoffreVehicule De(Vehicule v)
        {
            if (!v) return null;
            var c = v.GetComponentInChildren<CoffreVehicule>(true);
            if (c) return c;
            // le pick-up : sa benne (posé tout seul ; à mettre sur le prefab pour régler son nombre de cases)
            foreach (var b in v.GetComponentsInChildren<BoxCollider>(true))
                if (b.name == "Benne")
                {
                    // la benne visée doit répondre (c'est elle qui ouvre le coffre) : sa BennePoules, si le prefab ne l'a pas encore
                    if (!b.GetComponent<BennePoules>()) b.gameObject.AddComponent<BennePoules>();
                    var objet = new GameObject("Coffre (benne)");
                    objet.transform.SetParent(b.transform, false);
                    c = objet.AddComponent<CoffreVehicule>();
                    c.Configurer("Benne", 6, 6);
                    return c;
                }
            return null;
        }

        // LE COFFRE VISÉ (et lui seulement : jamais depuis une portière, Benjamin 2026-11-28) : « Ouvrir : Benne (2/6) » ouvre son menu.
        // RIEN N'Y VA TOUT SEUL (Benjamin, 2026-11-28 : « ne mets pas automatiquement l'objet que tient le joueur dans le coffre ») : le
        // joueur glisse l'objet lui-même, depuis sa barre, ou depuis la case « dans les mains » du menu pour ce qu'il porte à deux mains.
        // Pas pendant qu'on conduit.
        public override string Decrire(Mains mains, out bool peutAgir)
        {
            if (Vehicule && Vehicule.EstConduite) { peutAgir = false; return ""; }
            return base.Decrire(mains, out peutAgir);
        }

        public override void Interagir(Mains mains)
        {
            if (Vehicule && Vehicule.EstConduite) return;
            base.Interagir(mains);
        }

        // Depuis la porte du coffre (le hayon, Benjamin 2026-11-28 : « laisse le choix : ouvrir le hayon, ou le coffre en ouvrant le
        // hayon ») : l'action de plus de la colonne ; elle ouvre le hayon, puis le menu du coffre.
        public ActionColonne ActionPar(Mains mains, PieceOuvrante hayon)
        {
            string texte = Decrire(mains, out bool ok);
            return new ActionColonne
            {
                nom = texte,
                possible = ok,
                agir = () =>
                {
                    if (hayon) hayon.Ouvrir();
                    Interagir(mains);
                },
            };
        }

        // Le coffre de CE QU'ON VISE, seulement si c'est le coffre (son objet, ce qui le porte — la benne du pick-up — ou ce qu'il porte) ;
        // null : on vise une portière, la cabine…, ou un véhicule sans coffre.
        public static CoffreVehicule Vise(Collider collider)
        {
            if (!collider) return null;
            var c = collider.GetComponentInParent<CoffreVehicule>();
            if (c) return c;
            bool estLaBenne = collider.GetComponentInParent<BennePoules>() || collider.name == "Benne";
            var v = estLaBenne ? collider.GetComponentInParent<Vehicule>() : null;
            return v ? De(v) : null;
        }
    }
}
