using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // DU SANG SUR SES HABITS (2026-12-27, 19e essai de Benjamin : « il a du sang sur lui », « on voit qu'il est vraiment touché » ; 20e : « y a aucun feedback
    // quand il est touché, on ne voit rien » : la tache était sur le ventre, cachée par son bras). Des taches aux bords irréguliers, découpées dans le
    // maillage de ses habits et de sa peau : elles suivent le tissu et ses mouvements. PLACÉES POUR ÊTRE VUES DU VOLANT : son côté gauche.
    //  1 : le haut du bras gauche ; 2 : la poitrine, de trois quarts ; 3 (grave) : le ventre, le flanc, la cuisse, la tempe et la joue, les mains.
    // Tout est calculé sur son corps AU REPOS (les repères de liaison du maillage) : pareil quoi qu'il soit en train de faire.
    public class TacheDeSang : MonoBehaviour
    {
        const float Decolle = 0.003f;   // m : au-dessus du tissu
        const float BassinAuCou = 0.59f;   // m, sur le modèle : donne l'échelle
        static readonly Color Milieu = new Color(0.36f, 0.012f, 0.018f), Bord = new Color(0.46f, 0.02f, 0.024f);
        static Material matiere;

        Mesh maillage;
        void OnDestroy() { if (maillage) Destroy(maillage); }

        // Une forme fermée autour de son milieu (m ; x : vers la droite, y : vers le haut).
        struct Forme { public Vector2 milieu; public Vector2[] bord; }

        // Où elle se pose : un plan devant le corps, et les os dont la peau la reçoit.
        class Zone
        {
            public Vector3 centre, droite, haut, devant;
            public System.Predicate<Transform> os;
            public float profondeur;
            public List<Forme> formes = new List<Forme>();

            public Zone(Vector3 centre, Vector3 haut, Vector3 devant, System.Predicate<Transform> os, float profondeur = 0f)
            {
                this.centre = centre;
                this.haut = haut.normalized;
                this.devant = Vector3.ProjectOnPlane(devant, this.haut).normalized;
                droite = Vector3.Cross(this.haut, this.devant);
                this.os = os;
                this.profondeur = profondeur;
            }

            public Zone Tache(float x, float y, float rayon, float coule, int cotes = 13)
            {
                var bord = new Vector2[cotes];
                for (int i = 0; i < cotes; i++)
                {
                    float a = i * Mathf.PI * 2f / cotes, r = rayon * Random.Range(0.72f, 1.12f);
                    bord[i] = new Vector2(x + Mathf.Cos(a) * r, y + Mathf.Sin(a) * r * (Mathf.Sin(a) < 0f ? coule : 1f));
                }
                formes.Add(new Forme { milieu = new Vector2(x, y), bord = bord });
                return this;
            }

            public Zone Gouttes(int n, float large, float bas, float haut_)
            {
                for (int i = 0; i < n; i++) Tache(Random.Range(-large, large), Random.Range(bas, haut_), Random.Range(0.01f, 0.022f), 1.7f, 7);
                return this;
            }
        }

        // « etape » : 1, 2 ou 3 ; à poser une seule fois chacune.
        public static void Poser(Transform homme, int etape)
        {
            var anim = homme.GetComponentInChildren<Animator>();
            if (!anim || !anim.isHuman) return;
            if (!matiere)
            {
                var shader = Shader.Find("Ranch/CouleurSommets");
                if (!shader) return;
                matiere = new Material(shader) { name = "Sang" };
                matiere.SetFloat("_Lissage", 0.4f);
            }
            var rendus = new List<SkinnedMeshRenderer>();
            foreach (var r in homme.GetComponentsInChildren<SkinnedMeshRenderer>())
                if (r.enabled && r.sharedMesh && r.sharedMesh.isReadable && !r.GetComponent<TacheDeSang>()) rendus.Add(r);

            // où sont ses os au repos, dans le repère du modèle
            var repos = new Dictionary<Transform, Vector3>();
            foreach (var r in rendus)
            {
                var versModele = VersModele(r);
                var liaisons = r.sharedMesh.bindposes;
                var os = r.bones;
                for (int i = 0; i < os.Length && i < liaisons.Length; i++)
                    if (os[i] && !repos.ContainsKey(os[i])) repos[os[i]] = (versModele * liaisons[i].inverse).GetColumn(3);
            }
            Transform Os(HumanBodyBones b) => anim.GetBoneTransform(b);
            Transform bassin = Os(HumanBodyBones.Hips), cou = Os(HumanBodyBones.Neck), tete = Os(HumanBodyBones.Head), cuisseG = Os(HumanBodyBones.LeftUpperLeg), cuisseD = Os(HumanBodyBones.RightUpperLeg);
            Transform genou = Os(HumanBodyBones.LeftLowerLeg), brasG = Os(HumanBodyBones.LeftUpperArm), brasD = Os(HumanBodyBones.RightUpperArm), coude = Os(HumanBodyBones.LeftLowerArm), mainG = Os(HumanBodyBones.LeftHand);
            Transform mainD = Os(HumanBodyBones.RightHand), coudeD = Os(HumanBodyBones.RightLowerArm);
            foreach (var o in new[] { bassin, cou, tete, cuisseG, cuisseD, genou, brasG, brasD, coude, mainG, mainD, coudeD }) if (!o || !repos.ContainsKey(o)) return;
            float metre = (repos[cou] - repos[bassin]).magnitude / BassinAuCou;
            if (metre < 1e-6f) return;
            Vector3 P(Transform o) => repos[o] / metre;

            Vector3 droite = (P(cuisseD) - P(cuisseG)).normalized, haut = Vector3.ProjectOnPlane(P(cou) - P(bassin), droite).normalized, devant = Vector3.Cross(droite, haut);
            var epaule = brasG.parent;   // (la clavicule : le tissu de l'épaule la suit)
            bool Bras(Transform o) => (o.IsChildOf(epaule) && !o.IsChildOf(mainG)) || o == epaule.parent;
            bool Tronc(Transform o) => o.IsChildOf(bassin) && !o.IsChildOf(cuisseG) && !o.IsChildOf(cuisseD) && !o.IsChildOf(brasG) && !o.IsChildOf(brasD) && !o.IsChildOf(cou);

            var zones = new List<Zone>();
            if (etape == 1)
                zones.Add(new Zone(Vector3.Lerp(P(brasG), P(coude), 0.3f), P(brasG) - P(coude), -droite, Bras).Tache(0.012f, 0f, 0.046f, 1.9f).Gouttes(3, 0.05f, -0.2f, -0.08f));
            else if (etape == 2)
                zones.Add(new Zone(Vector3.Lerp(P(bassin), P(cou), 0.8f) - droite * 0.13f, haut, devant * 0.8f - droite * 0.6f, o => Tronc(o) || Bras(o) || o == cou, -0.02f).Tache(0f, 0f, 0.05f, 1.8f).Gouttes(3, 0.09f, -0.22f, 0.03f));
            else
            {
                Vector3 ventre = Vector3.Lerp(P(bassin), P(cou), 0.4f);
                zones.Add(new Zone(ventre, haut, devant, Tronc).Tache(-0.02f, 0f, 0.105f, 1.35f, 15).Gouttes(3, 0.15f, -0.17f, 0.17f));
                zones.Add(new Zone(ventre, haut, -droite, Tronc).Tache(0.05f, 0f, 0.085f, 1.3f, 15).Gouttes(2, 0.1f, -0.15f, 0.1f));
                zones.Add(new Zone(Vector3.Lerp(P(cuisseG), P(genou), 0.3f), P(cuisseG) - P(genou), devant - droite * 0.5f, o => o == bassin || (o.IsChildOf(cuisseG) && !o.IsChildOf(genou))).Tache(0f, 0.02f, 0.05f, 1.7f).Gouttes(3, 0.06f, -0.2f, -0.05f));
                zones.Add(new Zone(P(tete) + haut * 0.145f + devant * 0.03f, haut, devant * 0.35f - droite, o => o.IsChildOf(tete)).Tache(0f, 0f, 0.017f, 1.2f, 10).Tache(0.004f, -0.02f, 0.008f, 8.5f, 10));
                foreach (var (main, avant) in new[] { (mainG, coude), (mainD, coudeD) })
                {
                    Vector3 axe = (P(avant) - P(main)).normalized, face = Vector3.ProjectOnPlane(devant, axe).normalized, cote = Vector3.Cross(axe, face);
                    foreach (var d in new[] { face, -face, cote, -cote })
                        zones.Add(new Zone(P(main) - axe * 0.07f, axe, d, o => o.IsChildOf(main), -0.05f).Tache(0f, 0.01f, 0.036f, 1.2f, 9));
                }
            }
            foreach (var r in rendus) Decouper(r, metre, zones);
        }

        static Matrix4x4 VersModele(SkinnedMeshRenderer r) => Matrix4x4.TRS(r.transform.localPosition, r.transform.localRotation, r.transform.localScale);

        // Un coin d'un morceau de tissu découpé : sa part de chacun des trois sommets du triangle, et où il est dans le dessin.
        struct Coin { public Vector3 parts; public Vector2 ici; }

        static void Decouper(SkinnedMeshRenderer r, float metre, List<Zone> zones)
        {
            var m = r.sharedMesh;
            Vector3[] sommets = m.vertices, normales = m.normals;
            var poids = m.boneWeights;
            var os = r.bones;
            var triangles = m.triangles;
            if (poids.Length != sommets.Length || normales.Length != sommets.Length || os.Length == 0) return;

            var versModele = VersModele(r);
            var lieux = new Vector3[sommets.Length];
            for (int i = 0; i < sommets.Length; i++) lieux[i] = versModele.MultiplyPoint3x4(sommets[i]) / metre;
            float decolle = Decolle * metre / Mathf.Max(1e-9f, Mathf.Abs(versModele.lossyScale.x));
            // (à facettes : au même endroit, plusieurs sommets et plusieurs normales ; décollée le long de leur moyenne, la tache ne se fend pas)
            var lisses = new Dictionary<Vector3, Vector3>();
            for (int i = 0; i < sommets.Length; i++) lisses[sommets[i]] = (lisses.TryGetValue(sommets[i], out var n) ? n : Vector3.zero) + normales[i];

            var nSommets = new List<Vector3>();
            var nNormales = new List<Vector3>();
            var nCouleurs = new List<Color>();
            var nPoids = new List<BoneWeight>();
            var nTriangles = new List<int>();
            Color milieu = Milieu.linear, bord = Bord.linear;
            List<Coin> morceau = new List<Coin>(), suite = new List<Coin>();
            var recoit = new bool[os.Length];
            foreach (var z in zones)
            {
                bool un = false;
                for (int i = 0; i < os.Length; i++) un |= recoit[i] = os[i] && z.os(os[i]);
                if (!un) continue;
                for (int k = 0; k < triangles.Length; k += 3)
                {
                    int a = triangles[k], b = triangles[k + 1], c = triangles[k + 2];
                    if (!recoit[poids[a].boneIndex0] || !recoit[poids[b].boneIndex0] || !recoit[poids[c].boneIndex0]) continue;
                    Vector3 pa = lieux[a] - z.centre, pb = lieux[b] - z.centre, pc = lieux[c] - z.centre;
                    if (Vector3.Dot(pa + pb + pc, z.devant) < z.profondeur * 3f || Vector3.Dot(Vector3.Cross(pb - pa, pc - pa).normalized, z.devant) < 0.12f) continue;   // (seulement le devant)
                    Vector2 Vu(Vector3 p) => new Vector2(Vector3.Dot(p, z.droite), Vector3.Dot(p, z.haut));
                    Vector2 qa = Vu(pa), qb = Vu(pb), qc = Vu(pc);
                    foreach (var f in z.formes)
                        for (int i = 0; i < f.bord.Length; i++)
                        {
                            Vector2 u = f.bord[i], v = f.bord[(i + 1) % f.bord.Length];
                            morceau.Clear();
                            morceau.Add(new Coin { parts = new Vector3(1f, 0f, 0f), ici = qa });
                            morceau.Add(new Coin { parts = new Vector3(0f, 1f, 0f), ici = qb });
                            morceau.Add(new Coin { parts = new Vector3(0f, 0f, 1f), ici = qc });
                            Couper(ref morceau, ref suite, f.milieu, u);
                            Couper(ref morceau, ref suite, u, v);
                            Couper(ref morceau, ref suite, v, f.milieu);
                            if (morceau.Count < 3) continue;
                            int premier = nSommets.Count;
                            foreach (var q in morceau)
                            {
                                nSommets.Add((sommets[a] + lisses[sommets[a]].normalized * decolle) * q.parts.x + (sommets[b] + lisses[sommets[b]].normalized * decolle) * q.parts.y + (sommets[c] + lisses[sommets[c]].normalized * decolle) * q.parts.z);
                                nNormales.Add((normales[a] * q.parts.x + normales[b] * q.parts.y + normales[c] * q.parts.z).normalized);
                                nPoids.Add(Meler(poids[a], poids[b], poids[c], q.parts));
                                nCouleurs.Add(Color.Lerp(milieu, bord, (q.ici - f.milieu).magnitude / Mathf.Max(0.001f, (u - f.milieu).magnitude)));
                            }
                            for (int j = 2; j < morceau.Count; j++) { nTriangles.Add(premier); nTriangles.Add(premier + j - 1); nTriangles.Add(premier + j); }
                        }
                }
            }
            if (nTriangles.Count == 0) return;

            var tache = new Mesh { name = "Sang" };
            tache.SetVertices(nSommets);
            tache.SetNormals(nNormales);
            tache.SetColors(nCouleurs);
            tache.boneWeights = nPoids.ToArray();
            tache.bindposes = m.bindposes;
            tache.SetTriangles(nTriangles, 0);
            var objet = new GameObject("Sang");
            objet.layer = r.gameObject.layer;
            objet.transform.SetParent(r.transform.parent, false);
            objet.transform.SetLocalPositionAndRotation(r.transform.localPosition, r.transform.localRotation);
            objet.transform.localScale = r.transform.localScale;
            var rendu = objet.AddComponent<SkinnedMeshRenderer>();
            rendu.sharedMesh = tache;
            rendu.bones = os;
            rendu.rootBone = r.rootBone;
            rendu.localBounds = r.localBounds;
            rendu.sharedMaterial = matiere;
            rendu.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            objet.AddComponent<TacheDeSang>().maillage = tache;
        }

        // Ne garde que ce qui est à gauche de la ligne de « de » à « a » (les formes tournent dans ce sens).
        static void Couper(ref List<Coin> morceau, ref List<Coin> suite, Vector2 de, Vector2 a)
        {
            suite.Clear();
            Vector2 d = a - de;
            float Cote(Vector2 p) => d.x * (p.y - de.y) - d.y * (p.x - de.x);
            for (int i = 0; i < morceau.Count; i++)
            {
                Coin p = morceau[i], q = morceau[(i + 1) % morceau.Count];
                float sp = Cote(p.ici), sq = Cote(q.ici);
                if (sp >= 0f) suite.Add(p);
                if ((sp > 0f && sq < 0f) || (sp < 0f && sq > 0f))
                {
                    float t = sp / (sp - sq);
                    suite.Add(new Coin { parts = Vector3.Lerp(p.parts, q.parts, t), ici = Vector2.Lerp(p.ici, q.ici, t) });
                }
            }
            (morceau, suite) = (suite, morceau);
        }

        static readonly Dictionary<int, float> somme = new Dictionary<int, float>();

        // Les os qui tiennent un point entre trois sommets : les quatre qui comptent le plus.
        static BoneWeight Meler(in BoneWeight a, in BoneWeight b, in BoneWeight c, Vector3 parts)
        {
            somme.Clear();
            void Un(int os, float w) { if (w > 0f) somme[os] = (somme.TryGetValue(os, out float deja) ? deja : 0f) + w; }
            void Tous(BoneWeight w, float k) { Un(w.boneIndex0, w.weight0 * k); Un(w.boneIndex1, w.weight1 * k); Un(w.boneIndex2, w.weight2 * k); Un(w.boneIndex3, w.weight3 * k); }
            Tous(a, parts.x);
            Tous(b, parts.y);
            Tous(c, parts.z);
            var r = new BoneWeight();
            float total = 0f;
            for (int i = 0; i < 4 && somme.Count > 0; i++)
            {
                int os = 0;
                float w = -1f;
                foreach (var s in somme) if (s.Value > w) { w = s.Value; os = s.Key; }
                somme.Remove(os);
                total += w;
                if (i == 0) { r.boneIndex0 = os; r.weight0 = w; }
                else if (i == 1) { r.boneIndex1 = os; r.weight1 = w; }
                else if (i == 2) { r.boneIndex2 = os; r.weight2 = w; }
                else { r.boneIndex3 = os; r.weight3 = w; }
            }
            if (total > 0f) { r.weight0 /= total; r.weight1 /= total; r.weight2 /= total; r.weight3 /= total; }
            return r;
        }
    }
}
