using UnityEngine;

namespace Ranch
{
    // UN TAS QUI SE REMPLIT PAR LE DESSUS (2026-12-22, Benjamin : « au moment où il verse, le bas, il monte… le fond, il monte ») : le foin sous la surface ne bouge
    // jamais. Seul ce qui serait au-dessus est couché à la surface, et passe à sa vraie place quand elle le dépasse. Un brin garde sa taille. Calcul seul.
    public class TasFoin
    {
        const float PasX = 0.08f, PasZ = 0.03f;
        const int Autour = 2;

        readonly Vector3[] pleine;
        readonly float[] bas, dessus;   // la hauteur du corps sous chaque point, et celle du tas plein à cet endroit
        readonly int[] debuts;
        readonly int corps;
        readonly bool[] debout;         // un brin du côté : il se déplace d'un bloc
        public readonly Vector3[] points;

        public TasFoin(Vector3[] pleine, float[] bas, MouvementPaille.Brins b)
        {
            this.pleine = pleine; this.bas = bas; debuts = b.debuts; corps = b.corps;
            points = (Vector3[])pleine.Clone();
            float x0 = float.MaxValue, z0 = float.MaxValue, x1 = float.MinValue, z1 = float.MinValue;
            foreach (var p in pleine) { x0 = Mathf.Min(x0, p.x); x1 = Mathf.Max(x1, p.x); z0 = Mathf.Min(z0, p.z); z1 = Mathf.Max(z1, p.z); }
            int nx = (int)((x1 - x0) / PasX) + 1, nz = (int)((z1 - z0) / PasZ) + 1;
            var haut = new float[nx, nz];
            for (int i = 0; i < pleine.Length; i++)
            {
                int x = (int)((pleine[i].x - x0) / PasX), z = (int)((pleine[i].z - z0) / PasZ);
                haut[x, z] = Mathf.Max(haut[x, z], bas[i]);
            }
            var large = new float[nx, nz];
            for (int x = 0; x < nx; x++)
                for (int z = 0; z < nz; z++)
                    for (int i = Mathf.Max(0, x - Autour); i <= Mathf.Min(nx - 1, x + Autour); i++)
                        for (int j = Mathf.Max(0, z - Autour); j <= Mathf.Min(nz - 1, z + Autour); j++) large[x, z] = Mathf.Max(large[x, z], haut[i, j]);
            dessus = new float[pleine.Length];
            for (int i = 0; i < pleine.Length; i++) dessus[i] = large[(int)((pleine[i].x - x0) / PasX), (int)((pleine[i].z - z0) / PasZ)];
            debout = new bool[debuts.Length - 1];
            for (int k = 0; k < debout.Length; k++)
            {
                float mini = float.MaxValue, maxi = 0f;
                for (int i = debuts[k]; i < debuts[k + 1]; i++) { mini = Mathf.Min(mini, bas[i]); maxi = Mathf.Max(maxi, bas[i]); }
                debout[k] = maxi - mini > 0.05f;
            }
        }

        float Surface(float part, int i) => Mathf.Max(0.03f, part) * dessus[i];

        // part : de 0 à 1.
        public void Calculer(float part)
        {
            for (int i = 0; i < corps; i++) points[i].y = pleine[i].y + Mathf.Min(0f, Surface(part, i) - bas[i]);
            for (int k = 0; k < debout.Length; k++)
            {
                int a = debuts[k], z = debuts[k + 1];
                if (!debout[k])
                {
                    for (int i = a; i < z; i++) points[i].y = pleine[i].y + Mathf.Min(0f, Surface(part, i) - bas[i]);
                    continue;
                }
                float descend = 0f, mini = float.MaxValue;
                for (int i = a; i < z; i++) { descend = Mathf.Min(descend, Surface(part, i) - bas[i]); mini = Mathf.Min(mini, bas[i]); }
                descend = Mathf.Max(descend, -mini);
                for (int i = a; i < z; i++) points[i].y = pleine[i].y + descend;
            }
        }
    }
}
