using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Un enclos posé qui ÉPOUSE LE RELIEF (2026-12-10, Benjamin : « les pâturages sont complètement droits, ils prennent pas la forme du
    // terrain » ; « aussi les poulaillers » ; « il suit, toujours », aucune pente refusée). Le pâturage et le poulailler sont posés au plus
    // haut du sol sous eux (PosteDeGestion.HauteurDePose) : sans ça, sur une pente, leur côté bas flottait. Appelé à leur Start et après
    // chaque déplacement (Deplacable.Poser). Rien n'est changé dans les prefabs ni la scène : tout est refait en jeu, depuis le sol
    // (TerrainJeu.Sol, le relief de la carte ; sans relief, rien ne bouge). Rien à sauvegarder : c'est recalculé au chargement.
    public interface ISuitLeRelief
    {
        void SuivreLeRelief();
    }

    // Les outils communs : chaque morceau modifié garde sa place d'origine (retenue la première fois), remise avant chaque nouveau calage,
    // donc on peut recaler autant de fois qu'on veut.
    public class SuiviRelief
    {
        readonly Transform racine;
        readonly Dictionary<Transform, (Vector3 position, Vector3 echelle, bool actif)> origines = new Dictionary<Transform, (Vector3, Vector3, bool)>();
        readonly Dictionary<BoxCollider, (Vector3 centre, Vector3 taille)> boites = new Dictionary<BoxCollider, (Vector3, Vector3)>();
        readonly List<GameObject> crees = new List<GameObject>();
        Mesh maillageSol;

        // Pour le journal : l'écart de hauteur du sol sous l'enclos, et ce qui a été calé.
        public float SolBas { get; private set; }
        public float SolHaut { get; private set; }
        public int Morceaux { get; private set; }

        public SuiviRelief(Transform racine) => this.racine = racine;

        // Tout remet à sa place d'origine (avant un nouveau calage).
        public void Remettre()
        {
            foreach (var objet in crees) if (objet) Object.Destroy(objet);
            crees.Clear();
            foreach (var paire in origines)
            {
                if (!paire.Key) continue;
                paire.Key.localPosition = paire.Value.position;
                paire.Key.localScale = paire.Value.echelle;
                paire.Key.gameObject.SetActive(paire.Value.actif);
            }
            foreach (var paire in boites)
            {
                if (!paire.Key) continue;
                paire.Key.center = paire.Value.centre;
                paire.Key.size = paire.Value.taille;
            }
            SolBas = float.MaxValue;
            SolHaut = float.MinValue;
            Morceaux = 0;
        }

        void Retenir(Transform t)
        {
            if (!origines.ContainsKey(t)) origines[t] = (t.localPosition, t.localScale, t.gameObject.activeSelf);
        }

        public float Sol(Vector3 monde)
        {
            float h = TerrainJeu.Sol(monde, racine.position.y);
            SolBas = Mathf.Min(SolBas, h);
            SolHaut = Mathf.Max(SolHaut, h);
            return h;
        }

        // Un objet posé à sa place : sa hauteur au-dessus de « base » (la base de l'enclos) devient sa hauteur au-dessus du sol sous lui.
        public void AuSol(Transform t, float base_)
        {
            if (!t) return;
            Retenir(t);
            Vector3 p = t.position;
            p.y = Sol(p) + (t.position.y - base_);
            t.position = p;
            Morceaux++;
        }

        public void AuSol(Transform t) => AuSol(t, racine.position.y);

        // Décale un objet (et ses enfants) en hauteur.
        public void Monter(Transform t, float dy)
        {
            if (!t || Mathf.Abs(dy) < 1e-4f) return;
            Retenir(t);
            t.position += Vector3.up * dy;
        }

        // Un poteau (cube debout) : son haut reste à la même hauteur au-dessus du sol sous lui, son pied s'enfonce de « enfonce » dans le sol
        // (sur une pente, il ne flotte jamais).
        public void Poteau(Transform t, float enfonce)
        {
            if (!t) return;
            Retenir(t);
            float hauteur = t.localScale.y;
            float dessus = t.position.y + hauteur / 2f - racine.position.y;
            float sol = Sol(t.position);
            float bas = sol - enfonce, haut = sol + dessus;
            var p = t.position;
            p.y = (bas + haut) / 2f;
            t.position = p;
            var e = t.localScale;
            e.y = haut - bas;
            t.localScale = e;
            Morceaux++;
        }

        // Une lisse (ou un fil) droite, de longueur localScale.z le long de son Z : remplacée par des morceaux, d'un poteau à l'autre
        // (« parties » morceaux), chacun à sa hauteur au-dessus du sol sous ses deux bouts. Les morceaux sont des copies (même matériau,
        // même collider : la clôture bloque toujours).
        public void Lisse(Transform t, int parties)
        {
            if (!t || !t.gameObject.activeSelf) return;
            Retenir(t);
            float longueur = t.localScale.z;
            if (longueur < 0.05f) return;
            Vector3 sens = t.forward;
            Vector3 a = t.position - sens * longueur / 2f, b = t.position + sens * longueur / 2f;
            float hauteur = t.position.y - racine.position.y;
            parties = Mathf.Max(1, parties);
            for (int i = 0; i < parties; i++)
            {
                Vector3 p0 = Vector3.Lerp(a, b, i / (float)parties), p1 = Vector3.Lerp(a, b, (i + 1) / (float)parties);
                p0.y = Sol(p0) + hauteur;
                p1.y = Sol(p1) + hauteur;
                Vector3 d = p1 - p0;
                var morceau = Object.Instantiate(t.gameObject, t.parent);
                morceau.name = t.name + " (relief)";
                morceau.transform.SetPositionAndRotation((p0 + p1) / 2f, Quaternion.LookRotation(d.normalized, Vector3.up));
                var e = t.localScale;
                e.z = d.magnitude + 0.04f;   // un peu plus long : pas de jour au poteau
                morceau.transform.localScale = e;
                crees.Add(morceau);
                Morceaux++;
            }
            t.gameObject.SetActive(false);
        }

        // Un mur invisible (BoxCollider debout) : du sol le plus bas sous lui jusqu'à sa hauteur au-dessus du sol le plus haut.
        public void Mur(BoxCollider mur, float pas)
        {
            if (!mur) return;
            var t = mur.transform;
            Retenir(t);
            if (!boites.ContainsKey(mur)) boites[mur] = (mur.center, mur.size);
            float longueur = mur.size.z * t.lossyScale.z;
            float bas = float.MaxValue, haut = float.MinValue;
            int n = Mathf.Max(1, Mathf.CeilToInt(longueur / pas));
            Vector3 centre = t.TransformPoint(mur.center);
            for (int i = 0; i <= n; i++)
            {
                float h = Sol(centre + t.forward * Mathf.Lerp(-longueur / 2f, longueur / 2f, i / (float)n));
                bas = Mathf.Min(bas, h);
                haut = Mathf.Max(haut, h);
            }
            float basOrigine = centre.y - mur.size.y * t.lossyScale.y / 2f;
            float dessus = centre.y + mur.size.y * t.lossyScale.y / 2f - racine.position.y;
            float y0 = Mathf.Min(bas, basOrigine), y1 = haut + dessus;
            var taille = mur.size;
            taille.y = (y1 - y0) / Mathf.Max(1e-4f, t.lossyScale.y);
            mur.size = taille;
            var c = mur.center;
            c.y += ((y0 + y1) / 2f - centre.y) / Mathf.Max(1e-4f, t.lossyScale.y);
            mur.center = c;
            Morceaux++;
        }

        // Un mur visible (cube debout) qui doit toucher le sol : son pied descend jusqu'au sol le plus bas sous lui (son haut ne bouge pas).
        public void PiedAuSol(Transform t, float enfonce)
        {
            if (!t) return;
            Retenir(t);
            Vector3 demi = new Vector3(t.lossyScale.x / 2f, 0f, t.lossyScale.z / 2f);
            float bas = float.MaxValue;
            foreach (var (x, z) in new[] { (-1f, -1f), (-1f, 1f), (1f, -1f), (1f, 1f), (0f, 0f) })
                bas = Mathf.Min(bas, Sol(t.position + t.right * demi.x * x + t.forward * demi.z * z));
            float haut = t.position.y + t.lossyScale.y / 2f, pied = t.position.y - t.lossyScale.y / 2f;
            float nouveauPied = Mathf.Min(pied, bas - enfonce);
            if (nouveauPied >= pied - 1e-3f) return;
            var p = t.position;
            p.y = (haut + nouveauPied) / 2f;
            t.position = p;
            var e = t.localScale;
            e.y = (haut - nouveauPied) / Mathf.Max(1e-4f, t.parent ? t.parent.lossyScale.y : 1f);
            t.localScale = e;
            Morceaux++;
        }

        // Une barrière (gonds sur « emplacement ») : à la hauteur moyenne du sol entre ses deux bouts. Elle reste droite.
        public void BarriereAuSol(Transform emplacement, Ranch.Barriere barriere)
        {
            if (!emplacement) return;
            Retenir(emplacement);
            Vector3 gonds = emplacement.position;
            Vector3 bout = barriere ? 2f * barriere.Milieu - barriere.transform.position : gonds;
            float decalage = emplacement.position.y - racine.position.y;
            float sol = (Sol(gonds) + Sol(new Vector3(bout.x, gonds.y, bout.z))) / 2f;
            var p = emplacement.position;
            p.y = sol + decalage;
            emplacement.position = p;
            Morceaux++;
        }

        // Le sol d'herbe (un plan Unity de 10 × 10 m, mis à l'échelle) : remplacé par une grille d'environ « pas » m qui suit le relief,
        // « dessus » m au-dessus du sol.
        public void SolHerbe(MeshFilter filtre, float pas, float dessus)
        {
            if (!filtre) return;
            var t = filtre.transform;
            Retenir(t);
            Vector3 echelle = t.lossyScale;
            float largeur = 10f * Mathf.Abs(echelle.x), profondeur = 10f * Mathf.Abs(echelle.z);
            int nx = Mathf.Clamp(Mathf.CeilToInt(largeur / pas), 1, 120), nz = Mathf.Clamp(Mathf.CeilToInt(profondeur / pas), 1, 120);
            var sommets = new Vector3[(nx + 1) * (nz + 1)];
            var uv = new Vector2[sommets.Length];
            for (int iz = 0; iz <= nz; iz++)
                for (int ix = 0; ix <= nx; ix++)
                {
                    float u = ix / (float)nx, v = iz / (float)nz;
                    var local = new Vector3(Mathf.Lerp(-5f, 5f, u), 0f, Mathf.Lerp(-5f, 5f, v));
                    Vector3 monde = t.TransformPoint(local);
                    monde.y = Sol(monde) + dessus;
                    local.y = t.InverseTransformPoint(monde).y;
                    int k = iz * (nx + 1) + ix;
                    sommets[k] = local;
                    // (le plan Unity a ses UV retournés : 1 - u, 1 - v)
                    uv[k] = new Vector2(1f - u, 1f - v);
                }
            var triangles = new int[nx * nz * 6];
            int n = 0;
            for (int iz = 0; iz < nz; iz++)
                for (int ix = 0; ix < nx; ix++)
                {
                    int k00 = iz * (nx + 1) + ix, k10 = k00 + 1, k01 = k00 + nx + 1, k11 = k01 + 1;
                    // vus du dessus, dans le sens des aiguilles d'une montre : la face regarde vers le haut
                    triangles[n++] = k00; triangles[n++] = k01; triangles[n++] = k11;
                    triangles[n++] = k00; triangles[n++] = k11; triangles[n++] = k10;
                }
            if (!maillageSol) maillageSol = new Mesh { name = "Herbe (relief)" };
            maillageSol.Clear();
            maillageSol.indexFormat = sommets.Length > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            maillageSol.vertices = sommets;
            maillageSol.uv = uv;
            maillageSol.triangles = triangles;
            maillageSol.RecalculateNormals();
            maillageSol.RecalculateBounds();
            filtre.sharedMesh = maillageSol;
            Morceaux++;
        }

        public void Journal(string quoi)
        {
            if (SolBas == float.MaxValue) return;
            Debug.Log($"Ranch : relief : {quoi} « {racine.name} » calé sur le sol : sol de {SolBas:0.00} à {SolHaut:0.00} m (écart " +
                      $"{SolHaut - SolBas:0.00} m) ; base {racine.position.y:0.00} m ; {Morceaux} morceaux calés.", racine);
        }
    }
}
