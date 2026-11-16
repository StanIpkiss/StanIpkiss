using UnityEngine;

namespace Ranch
{
    // Le mini-jeu « mettre le licol » (Licol, colonne des actions du cheval ; Docs/Elevage.md), sur la base MiniJeuMousqueton. La base du licol (muserolle, montants,
    // anneaux) est enfilée d'office ; la têtière pend OUVERTE, dessinée par le jeu : deux rubans de cuir de la nuque (derrière les oreilles) à chaque mousqueton.
    // On branche le mousqueton de son côté sur l'anneau de joue, puis la caméra passe de l'autre côté pour le second. Les deux branchés : la vraie têtière
    // apparaît, le licol est porté par le cheval et quitte l'inventaire. [E] abandonne : le licol est retiré du cheval et revient en main.
    public class MiniJeuLicol : MiniJeuMousqueton
    {
        const string NomPiece = "Licol_Simple";

        Licol licol;
        EquipementCheval equipement;
        Transform clipG, clipD;
        Renderer tetiereFinie;
        // La nuque (le haut de la têtière), dans le repère de l'os de la tête.
        Vector3 nuqueLocale;
        // Chaque moitié ouverte : un ruban de cuir (maillage refait à chaque image).
        const int PointsParSangle = 16;
        readonly MeshFilter[] sangles = new MeshFilter[2];
        readonly Vector3[][] points = { new Vector3[PointsParSangle], new Vector3[PointsParSangle] };
        readonly Vector3[][] normales = { new Vector3[PointsParSangle], new Vector3[PointsParSangle] };

        // Les points de la moitié ouverte de ce côté (pour le banc). Bouts : 0 gauche, 1 droite.
        public Vector3[] PointsSangle(int i) => points[i];
        public override Vector3 Anneau(int i) => (i == 0 ? clipG : clipD).position;
        protected override int NombreBouts => 2;
        protected override Vector3 HautDuCadrage => Nuque;

        Vector3 Nuque => tete.TransformPoint(nuqueLocale);

        public void Lancer(Cheval c, Mains mainsDuJoueur, Licol l)
        {
            if (actif || !c || !l || !l.PieceSurLeCheval || mainsDuJoueur.Occupe) return;
            licol = l;
            if (!PrendreLeCheval(c, l))
            {
                Debug.LogWarning("Ranch : le cheval n'a pas d'os « head » : mini-jeu du licol annulé.", this);
                return;
            }
            equipement = c.GetComponent<EquipementCheval>();
            if (equipement.Porte(NomPiece)) return;
            var piece = equipement.Equiper(l.PieceSurLeCheval);
            clipG = equipement.Attache("Attache_Clip_G");
            clipD = equipement.Attache("Attache_Clip_D");
            if (!piece || !clipG || !clipD)
            {
                Debug.LogWarning("Ranch : le licol n'a pas ses anneaux de joue (Attache_Clip_G / _D) : mini-jeu annulé.", this);
                equipement.Retirer(NomPiece);
                return;
            }
            // La têtière finie (le maillage de Blender) est cachée pendant le mini-jeu.
            foreach (var r in piece.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (r.name == "Licol_Tetiere") tetiereFinie = r;
            ReleverCoque();
            nuqueLocale = NuqueAuRepos();
            if (tetiereFinie) tetiereFinie.enabled = false;
            base.Interagir(mainsDuJoueur);
        }

        // La nuque (le haut des deux moitiés ouvertes), dans le repère de l'os de la tête : derrière la base des deux oreilles (os « ear… » enfants directs de
        // la tête, posés sur la peau de la nuque ; `reculNuque` en arrière), poussée juste au-dessus de la peau. Essais du 2026-10-29 (banc LicolCheval) : le
        // sommet de la têtière « le plus loin des mousquetons » tombait sur un sommet égaré (31 cm derrière la tête) ; « le plus haut de la peau » dépendait de la
        // tête baissée ou levée.
        Vector3 NuqueAuRepos()
        {
            Vector3 somme = Vector3.zero;
            int oreilles = 0;
            foreach (Transform enfant in tete)
                if (enfant.name.ToLowerInvariant().StartsWith("ear"))
                {
                    somme += enfant.position;
                    oreilles++;
                }
            // Derrière les oreilles (là où passe la têtière), pas entre elles.
            Vector3 nuque = oreilles > 0 ? somme / oreilles - cheval.transform.forward * licol.ReculNuque : NuqueDepuisLaPeau();
            return tete.InverseTransformPoint(HorsDeLaTete(nuque, out _));
        }

        // Secours (pas d'os d'oreille) : le sommet de la peau le plus haut sur la ligne du milieu de la tête (à moins de 3 cm d'elle, entre les deux anneaux), à
        // 10 cm au plus de l'os de la tête dans le sens de la longueur, un peu au-dessus de la peau.
        Vector3 NuqueDepuisLaPeau()
        {
            Vector3 milieu = (clipG.position + clipD.position) / 2f, travers = (clipG.position - clipD.position).normalized;
            Vector3 meilleur = tete.position + Vector3.up * 0.15f;
            float haut = float.MinValue;
            if (ACoque)
                foreach (var local in Coque)
                {
                    Vector3 p = tete.TransformPoint(local);
                    if (Mathf.Abs(Vector3.Dot(p - milieu, travers)) > 0.03f) continue;
                    if (Mathf.Abs(Vector3.Dot(p - tete.position, cheval.transform.forward)) > 0.1f) continue;
                    if (p.y > haut) { haut = p.y; meilleur = p; }
                }
            return meilleur + Vector3.up * licol.MargeTete;
        }

        protected override void Preparer()
        {
            licol.gameObject.SetActive(false);
            for (int i = 0; i < 2; i++) sangles[i] = CreerSangle(i);
            // On commence du côté où se tient le joueur.
            Vector3 versJoueur = mains.Joueur.transform.position - tete.position;
            cote = Vector3.Dot(versJoueur, clipG.position - clipD.position) >= 0f ? 0 : 1;
        }

        protected override void Finir(bool fini)
        {
            for (int i = 0; i < 2; i++)
                if (sangles[i])
                {
                    Destroy(sangles[i].sharedMesh);
                    Destroy(sangles[i].gameObject);
                }
            if (fini)
            {
                if (tetiereFinie) tetiereFinie.enabled = true;
                // Le licol est sur le cheval : il quitte l'inventaire (l'objet tenu reste caché, il ne sert plus).
                if (licol) licol.Ranger();
                if (mains.Inventaire && mains.Inventaire.Contient(licol)) mains.Inventaire.Retirer(licol);
            }
            else
            {
                // Abandon : le licol est retiré du cheval et revient en main.
                if (equipement) equipement.Retirer(NomPiece);
                if (licol && licol.EnMain) licol.gameObject.SetActive(true);
            }
        }

        // Un bout pas encore branché : il pend sous la joue, un peu en arrière de l'anneau, hors de la tête.
        protected override Vector3 PositionPendante(int i) => HorsDeLaTete(Vector3.Lerp(Nuque, Anneau(i), 0.85f) - Vector3.up * licol.Pendant, out _);

        // ───── Le dessin : chaque moitié de têtière, une sangle souple de la nuque au bout ─────

        // Un ruban de cuir : le matériau du licol (couleurs de sommets), refait à chaque image.
        MeshFilter CreerSangle(int i)
        {
            var o = new GameObject(i == 0 ? "TetiereOuverte_G" : "TetiereOuverte_D");
            o.transform.SetParent(transform, false);
            var filtre = o.AddComponent<MeshFilter>();
            filtre.sharedMesh = new Mesh { name = o.name };
            filtre.sharedMesh.MarkDynamic();
            var rendu = o.AddComponent<MeshRenderer>();
            if (tetiereFinie) rendu.sharedMaterial = tetiereFinie.sharedMaterial;
            rendu.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return filtre;
        }

        protected override void DessinerBout(int i)
        {
            if (!sangles[i]) return;
            Vector3 a = Nuque, d = bouts[i];
            // Une courbe à deux points de contrôle : de la nuque vers ce côté-ci, le long de la joue au-dessus de l'anneau, jusqu'au bout ; puis chaque point est
            // repoussé hors de la tête (la coque), lissé, et repoussé encore : elle se couche sur la tête sans jamais y entrer.
            Vector3 dehors = Vector3.ProjectOnPlane(Anneau(i) - tete.position, cheval.transform.forward).normalized;
            // Le premier point de contrôle part de côté ET en arrière : la têtière contourne la base de l'oreille par derrière, comme une vraie.
            Vector3 b = a + dehors * licol.EcartTete * 1.5f - cheval.transform.forward * licol.ReculNuque;
            Vector3 c = Anneau(i) + dehors * licol.EcartTete + Vector3.up * 0.08f;
            var pts = points[i];
            var ns = normales[i];
            int n = pts.Length;
            for (int k = 0; k < n; k++)
            {
                float t = k / (n - 1f), u = 1f - t;
                pts[k] = u * u * u * a + 3f * u * u * t * b + 3f * u * t * t * c + t * t * t * d;
            }
            for (int passe = 0; passe < 2; passe++)
            {
                for (int k = 0; k < n; k++)
                {
                    pts[k] = HorsDeLaTete(pts[k], out Vector3 normale);
                    ns[k] = normale.sqrMagnitude > 0f ? normale : dehors;
                }
                if (passe == 0)
                    for (int k = 1; k < n - 1; k++) pts[k] = Vector3.Lerp(pts[k], (pts[k - 1] + pts[k + 1]) / 2f, 0.5f);
            }
            pts[n - 1] = d;
            Ruban(sangles[i].sharedMesh, pts, ns);
        }

        // Le ruban : à plat sur la tête (sa largeur en travers de la courbe, couché selon la normale de la peau), une face dessus, une dessous, la couleur du cuir.
        readonly System.Collections.Generic.List<Vector3> sommetsRuban = new System.Collections.Generic.List<Vector3>();
        readonly System.Collections.Generic.List<Vector3> normalesRuban = new System.Collections.Generic.List<Vector3>();
        readonly System.Collections.Generic.List<Color> couleursRuban = new System.Collections.Generic.List<Color>();
        readonly System.Collections.Generic.List<int> trianglesRuban = new System.Collections.Generic.List<int>();
        static readonly Color Cuir = new Color(0.12f, 0.045f, 0.018f);

        void Ruban(Mesh mesh, Vector3[] pts, Vector3[] ns)
        {
            sommetsRuban.Clear(); normalesRuban.Clear(); couleursRuban.Clear(); trianglesRuban.Clear();
            int n = pts.Length;
            float demi = licol.LargeurSangle / 2f, epaisseur = 0.004f;
            for (int k = 0; k < n; k++)
            {
                Vector3 tangente = (pts[Mathf.Min(n - 1, k + 1)] - pts[Mathf.Max(0, k - 1)]).normalized;
                Vector3 normale = Vector3.ProjectOnPlane(ns[k], tangente).normalized;
                if (normale.sqrMagnitude < 1e-6f) normale = ns[k];
                Vector3 travers = Vector3.Cross(tangente, normale).normalized * demi;
                Vector3 p = transform.InverseTransformPoint(pts[k]);
                Vector3 nl = transform.InverseTransformDirection(normale), cl = transform.InverseTransformDirection(travers);
                // Dessus (0, 1) puis dessous (2, 3).
                sommetsRuban.Add(p - cl); sommetsRuban.Add(p + cl);
                sommetsRuban.Add(p - cl - nl * epaisseur); sommetsRuban.Add(p + cl - nl * epaisseur);
                normalesRuban.Add(nl); normalesRuban.Add(nl); normalesRuban.Add(-nl); normalesRuban.Add(-nl);
                for (int c = 0; c < 4; c++) couleursRuban.Add(Cuir);
                if (k == 0) continue;
                int a0 = (k - 1) * 4, b0 = k * 4;
                // Ordre des sommets : la face de dessus regarde du côté de la normale (Cross(b − a, c − a) = +normale), celle du dessous à l'opposé.
                trianglesRuban.AddRange(new[] { a0, a0 + 1, b0, a0 + 1, b0 + 1, b0 });
                trianglesRuban.AddRange(new[] { a0 + 2, b0 + 2, a0 + 3, a0 + 3, b0 + 2, b0 + 3 });
            }
            mesh.Clear();
            mesh.SetVertices(sommetsRuban);
            mesh.SetNormals(normalesRuban);
            mesh.SetColors(couleursRuban);
            mesh.SetTriangles(trianglesRuban, 0);
            mesh.RecalculateBounds();
        }
    }
}
