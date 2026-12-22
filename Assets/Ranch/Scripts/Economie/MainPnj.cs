using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // CE QU'UN PNJ TIENT ET OÙ IL VA (2026-12-11, prototype économique du Studio, DEC-002 / DEC-003, Docs/EconomieBoucherie.md) : les petites
    // briques communes à l'habitant, à l'éleveur et au boucher.
    //  - Tenir : un objet simple (un morceau de viande, une caisse, un billet) accroché à l'os de SA MAIN DROITE (il suit le bras) ;
    //  - Marcher : il suit un chemin (CorpsPnj) jusqu'au bout ; garde-fou : `limite` secondes.
    public static class MainPnj
    {
        // L'os de la main droite (sans squelette humanoïde : le PNJ lui-même).
        public static Transform Main(Transform pnj)
        {
            if (!pnj) return null;
            var animator = pnj.GetComponentInChildren<Animator>();
            var os = animator && animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.RightHand) : null;
            return os ? os : pnj;
        }

        // Un pavé de cette taille (m, dans le monde) dans sa main : avec ce matériau, sinon de cette couleur. Sans collider.
        public static GameObject Tenir(Transform pnj, string nom, Vector3 taille, Material materiau, Color couleur)
        {
            var main = Main(pnj);
            if (!main) return null;
            var o = GameObject.CreatePrimitive(PrimitiveType.Cube);
            o.name = nom;
            Object.Destroy(o.GetComponent<Collider>());
            o.transform.SetParent(main, false);
            // (au creux de la main, un peu vers les doigts)
            var echelle = main.lossyScale;
            float ex = Mathf.Max(0.0001f, Mathf.Abs(echelle.x)), ey = Mathf.Max(0.0001f, Mathf.Abs(echelle.y)), ez = Mathf.Max(0.0001f, Mathf.Abs(echelle.z));
            o.transform.localPosition = new Vector3(0f, 0.07f / ey, 0.03f / ez);
            o.transform.localScale = new Vector3(taille.x / ex, taille.y / ey, taille.z / ez);
            var rendu = o.GetComponent<Renderer>();
            if (materiau) rendu.sharedMaterial = materiau;
            else rendu.material.color = couleur;
            return o;
        }

        // Un gros objet (une caisse) : à deux mains, devant lui.
        public static GameObject TenirADeuxMains(Transform pnj, string nom, Vector3 taille, Material materiau, Color couleur)
        {
            var o = GameObject.CreatePrimitive(PrimitiveType.Cube);
            o.name = nom;
            Object.Destroy(o.GetComponent<Collider>());
            o.transform.localScale = taille;
            var rendu = o.GetComponent<Renderer>();
            if (materiau) rendu.sharedMaterial = materiau;
            else rendu.material.color = couleur;
            DeuxMainsPnj.Porter(pnj, o, taille);
            return o;
        }

        // Le sol sous ce point, à une marche près de « y » (les personnes et les bêtes ne comptent pas) ; rien : « y ».
        static readonly RaycastHit[] sols = new RaycastHit[8];
        public static float Sol(Vector3 p, float y)
        {
            int n = Physics.RaycastNonAlloc(new Vector3(p.x, y + 0.35f, p.z), Vector3.down, sols, 0.7f, ~0, QueryTriggerInteraction.Ignore);
            float haut = float.MinValue;
            for (int i = 0; i < n; i++)
                if (!(sols[i].collider is CharacterController) && !sols[i].collider.GetComponentInParent<CorpsPnj>() && !sols[i].collider.GetComponentInParent<Animal>())
                    haut = Mathf.Max(haut, sols[i].point.y);
            return haut > float.MinValue ? haut : y;
        }

        // Il recule tout droit jusque-là, le dos vers le but, puis se tourne vers « face ».
        public static IEnumerator Reculer(Transform pnj, Vector3 but, Vector3 face, float vitesse = 1.1f)
        {
            var corps = CorpsPnj.De(pnj);
            var t = corps.transform;
            var animator = t.GetComponentInChildren<Animator>();
            while (Pris(pnj)) yield return new WaitForSeconds(0.3f);
            corps.Arreter();
            corps.enabled = false;
            yield return Tourner(t, animator, t.position - but);
            while (Vector3.ProjectOnPlane(but - t.position, Vector3.up).magnitude > 0.02f)
            {
                Vector3 p = Vector3.MoveTowards(t.position, new Vector3(but.x, t.position.y, but.z), vitesse * Time.deltaTime);
                p.y = Sol(p, p.y);
                t.position = p;
                MarchePnj.Reculer(animator, vitesse);
                yield return null;
            }
            MarchePnj.Regler(animator, 0f);
            yield return Tourner(t, animator, face);
            corps.enabled = true;
        }

        public static IEnumerator Tourner(Transform t, Animator animator, Vector3 vers)
        {
            var but = OrientationPnj.PourRegarder(t, animator, vers, OrientationPnj.BiaisGarde(t, animator));
            while (Quaternion.Angle(t.rotation, but) > 0.5f)
            {
                t.rotation = Quaternion.RotateTowards(t.rotation, but, 220f * Time.deltaTime);
                yield return null;
            }
        }

        public static void Lacher(ref GameObject tenu)
        {
            if (tenu) Object.Destroy(tenu);
            tenu = null;
        }

        // Il suit ce chemin jusqu'au bout (et se tourne vers « face ») ; faux s'il n'est pas arrivé avant la limite.
        public static IEnumerator Marcher(CorpsPnj corps, IList<Vector3> chemin, Vector3? face, float limite = 90f)
        {
            if (!corps || chemin == null || chemin.Count == 0) yield break;
            corps.SuivreChemin(chemin, face);
            float fin = Time.time + limite;
            yield return null;
            while (corps && !corps.Arrive && Time.time < fin) yield return new WaitForSeconds(0.2f);
        }

        // Le joueur le tient : il lui parle, négocie, ou se fait payer.
        public static bool Pris(Transform pnj) => DialoguePnj.Parle(pnj) || (pnj.TryGetComponent(out RemiseArgent r) && r.EnCours);

        // Il y va par ces étapes, sans s'arrêter entre elles, en contournant ce qui gêne ; le joueur le prend en route : il attend, puis repart.
        static readonly List<Vector3> morceau = new List<Vector3>();
        public static IEnumerator Aller(Transform pnj, Vector3 face, params Vector3[] etapes)
        {
            var corps = CorpsPnj.De(pnj);
            if (!corps) yield break;
            corps.Courir(false);
            face.y = 0f;
            int suivante = 0;
            for (int essais = 0; essais < 6; essais++)
            {
                while (Pris(pnj)) yield return new WaitForSeconds(0.3f);
                var chemin = new List<Vector3>();
                Vector3 depuis = corps.transform.position;
                for (int i = suivante; i < etapes.Length; i++)
                {
                    if (Ranch.Chemin.Trouver(depuis, etapes[i], 0.3f, new[] { corps.transform }, morceau)) chemin.AddRange(morceau);
                    else chemin.Add(etapes[i]);
                    depuis = etapes[i];
                }
                NoterDetour(pnj, corps.transform.position, chemin, etapes, suivante);
                corps.SuivreChemin(chemin, face);
                yield return null;
                // (2026-12-22, « qu'il soit autonome ») planté 4 s sans raison (ni geste, ni conversation, ni arrivé) : il recalcule son chemin d'où il est
                Vector3 ou = corps.transform.position;
                float bouge = Time.time;
                for (float limite = Time.time + 60f; Time.time < limite && !corps.Arrive && !Pris(pnj);)
                {
                    if (Loin(corps, ou) > 0.25f || corps.Suspendu || corps.CheminFini) { ou = corps.transform.position; bouge = Time.time; }
                    if (Time.time - bouge > 4f)
                    {
                        NegociationCommercant.Noter($"{pnj.name} n'avance plus en ({ou.x:0.0};{ou.z:0.0}) : il cherche un autre chemin");
                        break;
                    }
                    if (suivante < etapes.Length - 1 && Loin(corps, etapes[suivante]) < 1.5f) suivante++;
                    yield return new WaitForSeconds(0.1f);
                }
                if (Loin(corps, etapes[etapes.Length - 1]) < 0.8f && !Pris(pnj)) yield break;
            }
            NegociationCommercant.Noter($"{pnj.name} n'a pas pu aller au bout ({Loin(corps, etapes[etapes.Length - 1]):0.0} m)");
        }

        // Un chemin bien plus long que tout droit (par ses étapes) : écrit dans le journal, avec ses points (2026-12-21, « il prend des détours trop énormes »).
        static void NoterDetour(Transform pnj, Vector3 depuis, List<Vector3> chemin, Vector3[] etapes, int suivante)
        {
            float Longueur(IList<Vector3> points, int de)
            {
                float l = 0f;
                Vector3 p = depuis;
                for (int i = de; i < points.Count; i++) { l += Vector3.ProjectOnPlane(points[i] - p, Vector3.up).magnitude; p = points[i]; }
                return l;
            }
            float fait = Longueur(chemin, 0), droit = Longueur(new[] { etapes[etapes.Length - 1] }, 0), voulu = Longueur(etapes, suivante);
            if (fait < droit * 1.4f || fait < droit + 4f) return;
            var texte = new System.Text.StringBuilder($"DÉTOUR de {pnj.name} : {fait:0} m au lieu de {droit:0} m tout droit ({voulu:0} m par ses étapes) : ({depuis.x:0.0};{depuis.z:0.0})");
            foreach (var p in chemin) texte.Append($" → ({p.x:0.0};{p.z:0.0})");
            NegociationCommercant.Noter(texte.ToString());
        }

        static float Loin(CorpsPnj corps, Vector3 p) => Vector3.ProjectOnPlane(corps.transform.position - p, Vector3.up).magnitude;

        // Un chemin fait de morceaux (les points de chacun, à la suite).
        public static List<Vector3> Chemin(params IEnumerable<Vector3>[] morceaux)
        {
            var points = new List<Vector3>();
            foreach (var m in morceaux) if (m != null) points.AddRange(m);
            return points;
        }
    }
}
