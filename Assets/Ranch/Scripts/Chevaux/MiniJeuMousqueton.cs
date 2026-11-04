using UnityEngine;
using UnityEngine.InputSystem;

namespace Ranch
{
    // Base des mini-jeux où l'on accroche quelque chose à la tête du cheval par un mousqueton, à la souris (le licol : MiniJeuLicol ; la longe : MiniJeuLonge ;
    // Docs/Elevage.md). La caméra se cadre sur le côté de la tête où se trouve l'anneau à brancher, souris libre. Chaque bout à brancher pend, avec une boule de
    // métal (le mousqueton) et un cerne jaune discret (plus net sous la souris ou tenu). On clique dessus, on le tient, on l'amène sur son anneau et on le lâche :
    // il se clipse (un petit clic métallique) ; lâché ailleurs, il retombe. Un bout branché suit son anneau ; s'il en reste un de l'autre côté, la caméra y passe.
    // Tous branchés : fini. [E] abandonne. Aucun texte à l'écran. Le cheval reste en place (Cheval.EnSoin).
    // Rien de ce qui est dessiné ou tenu n'entre dans la tête : une « coque » de la peau autour de la tête (HorsDeLaTete).
    // Chaque mini-jeu dit ses bouts (NombreBouts), leurs anneaux (Anneau), où ils pendent (PositionPendante) et ce qu'il dessine jusqu'à eux (DessinerBout).
    public abstract class MiniJeuMousqueton : MiniJeu
    {
        protected enum Etat { Pendant, Tenu, Branche }

        protected Cheval cheval;
        protected Transform tete;
        protected Camera vue;
        protected IObjetAMousqueton objet;
        protected Etat[] etats;
        protected Vector3[] bouts;
        Transform[] mousquetons;
        // Le cerne jaune de chaque bout (ce qu'on attrape) et celui de son anneau (où le mettre : il montre la zone où le lâcher).
        LineRenderer[] cernes, cibles;
        protected int tenu = -1, survole = -1, cote;
        float coteLisse, finDans = -1f;
        Vector3 pointTenu;
        AudioSource son;
        static AudioClip clic;

        public bool Fini { get; private set; }
        public bool EnCoursDeJeu => actif;
        public bool Branche(int i) => etats != null && etats[i] == Etat.Branche;
        public Vector3 Bout(int i) => bouts[i];
        public int Cote => cote;
        public abstract Vector3 Anneau(int i);

        protected abstract int NombreBouts { get; }
        // Où pend ce bout tant qu'il n'est pas branché.
        protected abstract Vector3 PositionPendante(int i);
        // Ce qui mène au bout (la têtière ouverte, la corde) ; le mousqueton et son cerne sont dessinés ensuite par la base.
        protected abstract void DessinerBout(int i);
        // Le haut du cadrage : la caméra vise entre ce point et l'anneau à brancher.
        protected abstract Vector3 HautDuCadrage { get; }
        // Au début (après la base) et à la fin (« fini » : tous branchés ; sinon abandon).
        protected virtual void Preparer() { }
        protected abstract void Finir(bool fini);
        // Ce que suit le repère du mini-jeu (et la caméra) : la tête par défaut ; la selle, le dos (MiniJeuSelle).
        protected virtual Transform Centre => tete;
        // Le point tenu, gardé hors du corps : hors de la tête par défaut.
        protected virtual Vector3 Garder(Vector3 point) => HorsDeLaTete(point, out _);
        // Ce bout peut-il être pris maintenant (la selle : dans l'ordre couverture, selle, sangle) ; a-t-il une boule de mousqueton.
        protected virtual bool PeutSaisir(int i) => true;
        protected virtual bool AvecMousqueton(int i) => true;
        // Chaque image, après la base (la selle : il s'agite).
        protected virtual void Suivre() { }
        // Le mini-jeu s'arrête, raté (la selle : il a tout fait tomber).
        protected void Rater()
        {
            tenu = -1;
            Fini = false;
            Quitter();
        }
        protected bool EnTrainDeTenir => tenu >= 0;
        protected Vector3 PointTenu => pointTenu;
        // Tous branchés, le mini-jeu ne finit que quand ceci est vrai (la selle : la sangle serrée en plusieurs fois).
        protected virtual bool PeutFinir => true;
        // Un bout branché qui se décroche (la selle : un coup de dos fait glisser la pièce) : il retombe et pend.
        protected void Decrocher(int i)
        {
            if (etats[i] == Etat.Branche) etats[i] = Etat.Pendant;
        }
        // Le petit clic métallique, ici (la selle : un cran de sangle).
        protected void FaireClic(Vector3 ou) => Cliquer(ou);

        protected override bool OutilALaSouris => false;
        protected override bool InclinaisonActive => false;
        public override string Decrire(Mains mainsDuJoueur, out bool peutAgir) { peutAgir = false; return ""; }
        protected override void PlacerOutil() { }

        // La caméra : sur le côté de la tête où se trouve l'anneau à brancher (« coteLisse » : -1 / +1 dans le repère du mini-jeu, en glissant de l'un à l'autre).
        protected override Vector3 PositionCadrage => new Vector3(coteLisse * objet.DistanceCamera, 0.05f, 0.05f);
        protected override Vector3 PointVise => transform.InverseTransformPoint(Vector3.Lerp(HautDuCadrage, Anneau(cote), 0.6f));
        float CoteVoulu => transform.InverseTransformPoint(Anneau(cote)).x >= 0f ? 1f : -1f;

        // Prépare le cheval (l'os de la tête) ; faux s'il n'en a pas. Les anneaux doivent être connus avant ReleverCoque.
        protected bool PrendreLeCheval(Cheval c, IObjetAMousqueton o)
        {
            cheval = c;
            objet = o;
            var equipement = c.GetComponent<EquipementCheval>();
            if (!equipement) equipement = c.gameObject.AddComponent<EquipementCheval>();
            tete = equipement.Os("head");
            return tete;
        }

        protected override void Commencer()
        {
            cheval.EnSoin = true;
            vue = mains.CameraJoueur.GetComponent<Camera>();
            Fini = false;
            finDans = -1f;
            tenu = survole = -1;
            int n = NombreBouts;
            etats = new Etat[n];
            bouts = new Vector3[n];
            mousquetons = new Transform[n];
            cernes = new LineRenderer[n];
            cibles = new LineRenderer[n];
            Preparer();
            for (int i = 0; i < n; i++)
            {
                etats[i] = Etat.Pendant;
                bouts[i] = PositionPendante(i);
                mousquetons[i] = CreerMousqueton(i);
                cernes[i] = CreerCerne($"Cerne_{i}");
                cibles[i] = CreerCerne($"Cible_{i}");
            }
            Placer();
            coteLisse = CoteVoulu;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        protected override void Terminer()
        {
            if (cheval) cheval.EnSoin = false;
            for (int i = 0; mousquetons != null && i < mousquetons.Length; i++)
            {
                if (mousquetons[i]) Destroy(mousquetons[i].gameObject);
                if (cernes[i]) Destroy(cernes[i].gameObject);
                if (cibles[i]) Destroy(cibles[i].gameObject);
            }
            Finir(Fini);
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        // Le repère du mini-jeu suit la tête (sa position) et le cheval (son cap) : la caméra reste sur le côté de la tête même s'il la baisse.
        void Placer()
        {
            if (!Centre) return;
            Vector3 avant = Vector3.ProjectOnPlane(cheval.transform.forward, Vector3.up);
            transform.SetPositionAndRotation(Centre.position, Quaternion.LookRotation(avant.sqrMagnitude > 1e-4f ? avant : Vector3.forward, Vector3.up));
        }

        protected override void MettreAJour()
        {
            if (!actif || !Centre) return;
            Placer();
            coteLisse = Mathf.MoveTowards(coteLisse, CoteVoulu, 2f * Time.deltaTime / Mathf.Max(0.05f, objet.DureeChangementCote));

            var souris = Mouse.current;
            if (souris != null && finDans < 0f)
            {
                Vector2 ecran = souris.position.ReadValue();
                int sous = BoutSousLaSouris(ecran);
                if (souris.leftButton.wasPressedThisFrame && sous >= 0) Saisir(sous);
                if (tenu >= 0 && souris.leftButton.isPressed) Tenir(PointSurLePlan(ecran, Anneau(tenu)));
                if (tenu >= 0 && souris.leftButton.wasReleasedThisFrame) Lacher();
                survole = sous;
            }

            // Les bouts : branchés, ils suivent l'anneau ; tenus, la souris ; sinon ils pendent (ils y retombent en douceur).
            bool tous = true;
            for (int i = 0; i < etats.Length; i++)
            {
                Vector3 voulu = etats[i] == Etat.Branche ? Anneau(i) : etats[i] == Etat.Tenu ? pointTenu : PositionPendante(i);
                bouts[i] = etats[i] == Etat.Pendant ? Vector3.Lerp(bouts[i], voulu, 1f - Mathf.Exp(-8f * Time.deltaTime)) : voulu;
                DessinerBout(i);
                DessinerMousqueton(i);
                tous &= etats[i] == Etat.Branche;
            }

            if (finDans < 0f && tous && PeutFinir) finDans = Time.time + 0.5f;
            if (finDans > 0f && Time.time >= finDans)
            {
                Fini = true;
                Quitter();
                return;
            }
            Suivre();
        }

        // ───── Les gestes (la souris ; le banc d'essai les appelle aussi) ─────

        public void Saisir(int i)
        {
            if (etats[i] == Etat.Branche || !PeutSaisir(i)) return;
            tenu = i;
            etats[i] = Etat.Tenu;
            pointTenu = bouts[i];
        }

        // Le bout tenu suit la main, mais jamais dans la tête (ou le corps : Garder).
        public void Tenir(Vector3 point) => pointTenu = Garder(point);

        // Lâché près de son anneau : il se clipse ; sinon il retombe et pend.
        public void Lacher()
        {
            if (tenu < 0) return;
            int i = tenu;
            tenu = -1;
            // Et seulement dans l'ordre (la selle : pas sur le dos si la couverture vient de tomber pendant qu'on la tenait).
            if (Vector3.Distance(pointTenu, Anneau(i)) <= objet.RayonClip && PeutSaisir(i))
            {
                etats[i] = Etat.Branche;
                Cliquer(Anneau(i));
                // Un autre bout reste à faire : la caméra passe de son côté.
                for (int j = 0; j < etats.Length; j++)
                    if (etats[j] != Etat.Branche) { cote = j; break; }
            }
            else etats[i] = Etat.Pendant;
        }

        int BoutSousLaSouris(Vector2 ecran)
        {
            if (!vue) return -1;
            float rayon = objet.RayonSaisie * Screen.height / 1080f, meilleur = rayon;
            int trouve = -1;
            for (int i = 0; i < etats.Length; i++)
            {
                if (etats[i] == Etat.Branche || !PeutSaisir(i)) continue;
                Vector3 p = vue.WorldToScreenPoint(bouts[i]);
                if (p.z <= 0f) continue;
                float d = Vector2.Distance(ecran, p);
                if (d < meilleur) { meilleur = d; trouve = i; }
            }
            return trouve;
        }

        // Le point sous la souris, sur le plan face à la caméra qui passe par l'anneau visé.
        Vector3 PointSurLePlan(Vector2 ecran, Vector3 parLa)
        {
            var rayon = vue.ScreenPointToRay(ecran);
            var plan = new Plane(-vue.transform.forward, parLa);
            return plan.Raycast(rayon, out float d) ? rayon.GetPoint(d) : pointTenu;
        }

        // ───── La coque de la tête ─────

        Vector3[] coque, normalesCoque;
        int[] trianglesCoque;

        protected bool ACoque => coque != null && coque.Length > 0;
        protected Vector3[] Coque => coque;

        // La peau calculée depuis les os (PeauAnimee, pas BakeMesh : son échelle dépend des parents), autour de la tête : la tête et le haut de l'encolure
        // (juste derrière les oreilles, c'est elle qui porte la peau de la nuque). Sans les oreilles : fines comme des feuilles, leur normale part sur le côté
        // et poussait la têtière dans le crâne au lieu de la sortir (la têtière passe derrière elles). Relevée une fois, dans le repère de l'os de la tête.
        protected void ReleverCoque()
        {
            coque = normalesCoque = null;
            trianglesCoque = null;
            SkinnedMeshRenderer peau = null;
            foreach (var r in cheval.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (r.name == "Corps" && r.sharedMesh) { peau = r; break; }
            if (!peau) return;
            var sommets = new System.Collections.Generic.List<Vector3>();
            var ns = new System.Collections.Generic.List<Vector3>();
            var indices = new System.Collections.Generic.List<int>();
            PeauAnimee.Sommets(peau, sommets, ns, os => !os.name.ToLowerInvariant().StartsWith("ear"), indices);
            var garde = new System.Collections.Generic.List<Vector3>();
            var gardeN = new System.Collections.Generic.List<Vector3>();
            // Indice dans le maillage → indice dans la coque (-1 : pas gardé).
            var versCoque = new int[peau.sharedMesh.vertexCount];
            for (int k = 0; k < versCoque.Length; k++) versCoque[k] = -1;
            float rayon = Vector3.Distance(tete.position, Anneau(0)) * 3f;
            for (int k = 0; k < sommets.Count; k++)
            {
                if ((sommets[k] - tete.position).sqrMagnitude > rayon * rayon) continue;
                versCoque[indices[k]] = garde.Count;
                garde.Add(tete.InverseTransformPoint(sommets[k]));
                gardeN.Add(tete.InverseTransformDirection(ns[k]).normalized);
            }
            coque = garde.ToArray();
            normalesCoque = gardeN.ToArray();
            // Les triangles dont les trois sommets sont gardés : la surface où l'on pose ce qu'on dessine.
            var tri = peau.sharedMesh.triangles;
            var gardeT = new System.Collections.Generic.List<int>();
            for (int i = 0; i + 2 < tri.Length; i += 3)
            {
                int a = versCoque[tri[i]], b = versCoque[tri[i + 1]], c = versCoque[tri[i + 2]];
                if (a < 0 || b < 0 || c < 0) continue;
                gardeT.Add(a); gardeT.Add(b); gardeT.Add(c);
            }
            trianglesCoque = gardeT.ToArray();
        }

        // Ce point, repoussé hors de la tête s'il y entre (ou s'il en est à moins de la marge). Le « dehors » : la moyenne des normales de la peau à moins de 4 cm
        // (une seule normale de sommet part de travers sur les grandes facettes) ; la surface : un rayon lancé de loin dehors, le long de ce dehors, sur les
        // vrais triangles de la coque (le plan du sommet le plus proche se trompait de 1 à 3 cm sur une facette). « normale » : ce dehors, ou zéro loin de la tête.
        protected Vector3 HorsDeLaTete(Vector3 point, out Vector3 normale)
        {
            normale = Vector3.zero;
            if (!ACoque || !tete) return point;
            float echelle = Mathf.Max(1e-4f, tete.lossyScale.x);
            float marge = objet.MargeTete / echelle, loin = 0.15f / echelle, voisins = 0.04f / echelle;
            Vector3 p = tete.InverseTransformPoint(point);
            int proche = -1;
            float mieux = loin * loin;
            Vector3 dehors = Vector3.zero;
            for (int k = 0; k < coque.Length; k++)
            {
                float d = (coque[k] - p).sqrMagnitude;
                if (d < mieux) { mieux = d; proche = k; }
                if (d < voisins * voisins) dehors += normalesCoque[k];
            }
            if (proche < 0) return point;
            dehors = dehors.sqrMagnitude > 1e-8f ? dehors.normalized : normalesCoque[proche];
            normale = tete.TransformDirection(dehors).normalized;

            // La peau le long de ce dehors : le premier triangle touché par un rayon venu de 30 cm dehors.
            float recul = 0.3f / echelle;
            Vector3 o = p + dehors * recul, dir = -dehors;
            float premier = float.MaxValue;
            var tri = trianglesCoque;
            for (int i = 0; tri != null && i + 2 < tri.Length; i += 3)
            {
                Vector3 a = coque[tri[i]], e1 = coque[tri[i + 1]] - a, e2 = coque[tri[i + 2]] - a, q = Vector3.Cross(dir, e2);
                float det = Vector3.Dot(e1, q);
                if (det > -1e-12f && det < 1e-12f) continue;
                float inv = 1f / det;
                Vector3 w = o - a;
                float u = Vector3.Dot(w, q) * inv;
                if (u < 0f || u > 1f) continue;
                Vector3 r = Vector3.Cross(w, e1);
                float v = Vector3.Dot(dir, r) * inv;
                if (v < 0f || u + v > 1f) continue;
                float dist = Vector3.Dot(e2, r) * inv;
                if (dist > 0f && dist < premier) premier = dist;
            }
            // Le point est à « recul » de l'origine du rayon, la peau à « premier » : dehors, la peau est plus loin que lui.
            float hauteur = premier < float.MaxValue ? premier - recul : Vector3.Dot(p - coque[proche], normalesCoque[proche]);
            if (hauteur < marge) p += dehors * (marge - hauteur);
            return tete.TransformPoint(p);
        }

        // ───── Le mousqueton et son cerne ─────

        Transform CreerMousqueton(int i)
        {
            var o = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            o.name = $"Mousqueton_{i}";
            Destroy(o.GetComponent<Collider>());
            o.transform.SetParent(transform, false);
            o.transform.localScale = Vector3.one * objet.LargeurSangle * 1.3f;
            var rendu = o.GetComponent<Renderer>();
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit)
            {
                rendu.material = new Material(lit) { color = new Color(0.62f, 0.62f, 0.6f) };
                rendu.material.SetFloat("_Metallic", 0.8f);
                rendu.material.SetFloat("_Smoothness", 0.6f);
            }
            return o.transform;
        }

        // Le cerne jaune autour du bout qu'on peut attraper : un cercle fin face à la caméra, discret, plus net sous la souris ou tenu.
        LineRenderer CreerCerne(string nom)
        {
            var o = new GameObject(nom);
            o.transform.SetParent(transform, false);
            var ligne = o.AddComponent<LineRenderer>();
            ligne.positionCount = 24;
            ligne.loop = true;
            ligne.useWorldSpace = true;
            ligne.alignment = LineAlignment.View;
            ligne.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var shader = Shader.Find("Sprites/Default");
            if (shader) ligne.material = new Material(shader);
            return ligne;
        }

        void DessinerMousqueton(int i)
        {
            if (mousquetons[i])
            {
                mousquetons[i].position = bouts[i];
                mousquetons[i].gameObject.SetActive(AvecMousqueton(i));
            }
            // Seulement ce qu'on peut prendre maintenant (la selle : une pièce après l'autre).
            bool libre = etats[i] != Etat.Branche && PeutSaisir(i);
            bool fort = i == survole || i == tenu;
            // Le bout : plus net sous la souris ou tenu.
            Cercle(cernes[i], libre, bouts[i], objet.LargeurSangle * (fort ? 1.6f : 1.3f), fort ? 0.9f : 0.45f, objet.LargeurSangle * (fort ? 0.22f : 0.15f));
            // Son anneau : il pulse doucement, et devient net quand on tient son bout (c'est là qu'il faut le lâcher ; sa taille est la zone du clic).
            float pouls = 0.35f + 0.2f * Mathf.Sin(Time.time * 4f);
            Cercle(cibles[i], libre, Anneau(i), objet.RayonClip * 0.8f, i == tenu ? 0.95f : pouls, objet.LargeurSangle * (i == tenu ? 0.22f : 0.15f));
        }

        // Un cercle jaune face à la caméra.
        void Cercle(LineRenderer ligne, bool visible, Vector3 centre, float rayon, float opacite, float epaisseur)
        {
            if (!ligne) return;
            ligne.enabled = visible && vue;
            if (!ligne.enabled) return;
            ligne.startColor = ligne.endColor = new Color(1f, 0.85f, 0.3f, opacite);
            ligne.widthMultiplier = epaisseur;
            Vector3 droite = vue.transform.right, haut = vue.transform.up;
            for (int k = 0; k < ligne.positionCount; k++)
            {
                float angle = k * 2f * Mathf.PI / ligne.positionCount;
                ligne.SetPosition(k, centre + (droite * Mathf.Cos(angle) + haut * Mathf.Sin(angle)) * rayon);
            }
        }

        // ───── Le clic ─────

        void Cliquer(Vector3 ou)
        {
            if (!son)
            {
                son = gameObject.AddComponent<AudioSource>();
                son.playOnAwake = false;
                son.spatialBlend = 0.6f;
            }
            son.transform.position = ou;
            son.PlayOneShot(Clic(), objet.VolumeClip);
        }

        // Un clic de mousqueton provisoire (fabriqué par le jeu) : deux petits chocs métalliques très courts.
        static AudioClip Clic()
        {
            if (clic) return clic;
            const int f = 44100;
            int n = (int)(0.09f * f);
            var donnees = new float[n];
            var hasard = new System.Random(5);
            foreach (var (debut, force) in new[] { (0f, 1f), (0.035f, 0.6f) })
            {
                int d = (int)(debut * f);
                for (int i = d; i < n; i++)
                {
                    float t = (i - d) / (float)f;
                    float enveloppe = Mathf.Exp(-t * 180f) * force;
                    donnees[i] += enveloppe * (0.6f * Mathf.Sin(2f * Mathf.PI * 3400f * t) + 0.4f * Mathf.Sin(2f * Mathf.PI * 5200f * t) + 0.3f * (float)(hasard.NextDouble() * 2 - 1));
                }
            }
            clic = AudioClip.Create("Clic mousqueton", n, 1, f, false);
            clic.SetData(donnees, 0);
            return clic;
        }
    }
}
