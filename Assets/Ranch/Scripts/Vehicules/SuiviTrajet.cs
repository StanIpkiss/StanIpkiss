using System;
using System.Collections.Generic;

namespace Ranch
{
    // SUIVRE UN TRAJET SANS JAMAIS TOURNER EN ROND (2026-12-22, Benjamin : « il tournait en rond devant la boucherie et il savait plus quoi faire » ; « un système
    // solide et intelligent, qu'il soit autonome »). Avant, le conducteur visait des étapes une par une : une étape manquée le faisait revenir en arrière,
    // toujours. Maintenant le trajet est une LIGNE, et il retient jusqu'où il l'a parcourue (`Fait`, en mètres) : ça ne recule jamais. Il vise un point de la ligne
    // un peu devant ce qu'il a fait. Et il SAIT quand il est perdu (`Perdu`) : il a tourné presque un tour, ou roulé longtemps, sans avancer sur sa ligne ; à celui
    // qui conduit de chercher alors une vraie manœuvre (DetourVehicule).
    // Que du calcul (pas d'Unity) : x vers l'est, z vers le nord, cap en radians depuis le nord vers l'est.
    public class SuiviTrajet
    {
        const float Fenetre = 8f;         // jusqu'où devant il se cherche sur sa ligne (m) : une boucle qui repasse près de lui ne le trompe pas
        const float Avancee = 2f;         // de combien il doit avancer pour ne pas être perdu (m)
        const float TourDePerdu = 4.4f;   // tourné de tant (radians, 250°) sans avancer : perdu
        const float RouteDePerdu = 30f;   // ou roulé de tant (m)

        readonly List<(float x, float z)> p = new List<(float, float)>();
        readonly List<float> cumul = new List<float>();
        float repere, tourne, roule, capAvant;
        bool capLu;

        public float Fait { get; private set; }
        public float Total => cumul[cumul.Count - 1];
        public float Reste => Total - Fait;
        public bool Perdu => tourne > TourDePerdu || tourne < -TourDePerdu || roule > RouteDePerdu;

        // La ligne part de là où il est, puis passe par ses étapes.
        public SuiviTrajet(float x, float z, IEnumerable<(float x, float z)> etapes)
        {
            p.Add((x, z));
            cumul.Add(0f);
            foreach (var e in etapes)
            {
                float d = Loin(e, p[p.Count - 1]);
                if (d < 0.05f) continue;
                p.Add(e);
                cumul.Add(cumul[cumul.Count - 1] + d);
            }
        }

        static float Loin((float x, float z) a, (float x, float z) b) => MathF.Sqrt((a.x - b.x) * (a.x - b.x) + (a.z - b.z) * (a.z - b.z));

        int Morceau(float s)
        {
            int i = 0;
            while (i < p.Count - 2 && cumul[i + 1] <= s) i++;
            return i;
        }

        // Le point à « s » mètres du départ ; après la fin : tout droit, dans l'axe d'arrivée.
        public (float x, float z) A(float s)
        {
            if (p.Count < 2) return p[0];
            int i = Morceau(s);
            float l = cumul[i + 1] - cumul[i], t = (s - cumul[i]) / l;
            return (p[i].x + (p[i + 1].x - p[i].x) * t, p[i].z + (p[i + 1].z - p[i].z) * t);
        }

        // La direction de la ligne à cet endroit (cap).
        public float Cap(float s)
        {
            if (p.Count < 2) return 0f;
            int i = Morceau(s);
            return MathF.Atan2(p[i + 1].x - p[i].x, p[i + 1].z - p[i].z);
        }

        // Les étapes qui restent après « s » ; et : est-il sur la dernière ligne droite ?
        public IEnumerable<(float x, float z)> Suite(float s)
        {
            for (int i = 1; i < p.Count; i++) if (cumul[i] > s) yield return p[i];
        }
        public bool DernierMorceau => p.Count < 3 || Fait >= cumul[cumul.Count - 2];

        // Jusqu'où il en est, vu d'ici, en partant de « s » : le point le plus proche un peu devant, jamais derrière.
        public float Avancer(float x, float z, float s)
        {
            if (p.Count < 2) return s;
            float mieux = s, dMin = Loin((x, z), A(s)), fin = MathF.Min(Total, s + Fenetre);
            for (int i = Morceau(s); i < p.Count - 1 && cumul[i] < fin; i++)
            {
                float dx = p[i + 1].x - p[i].x, dz = p[i + 1].z - p[i].z, l = cumul[i + 1] - cumul[i];
                float ici = cumul[i] + ((x - p[i].x) * dx + (z - p[i].z) * dz) / l;
                ici = MathF.Max(MathF.Max(cumul[i], s), MathF.Min(ici, MathF.Min(cumul[i + 1], fin)));
                float d = Loin((x, z), A(ici));
                if (d < dMin - 0.001f) { dMin = d; mieux = ici; }
            }
            return mieux;
        }

        // Ses roues (degrés, à droite positif) pour rejoindre et suivre la ligne depuis cette place.
        public float Roues(float x, float z, float cap, float s, float vitesse, float empattement, out float angle)
        {
            float regard = MathF.Max(4f, MathF.Min(8f, 3f + MathF.Abs(vitesse) * 0.6f));
            var vise = A(s + regard);
            float dx = vise.x - x, dz = vise.z - z, d = MathF.Max(1f, MathF.Sqrt(dx * dx + dz * dz));
            angle = Ecart(MathF.Atan2(dx, dz), cap);
            // (derrière lui : à fond de ce côté)
            float cote = MathF.Abs(angle) > MathF.PI / 2f ? MathF.Sign(angle) : MathF.Sin(angle);
            return MathF.Atan(2f * empattement * cote / MathF.Min(d, regard * 1.5f)) * 180f / MathF.PI;
        }

        // De combien la ligne tourne dans les « devant » mètres à venir (radians) : il ralentit avant, pas dedans.
        public float Virage(float s, float devant)
        {
            float cap = Cap(s), max = 0f;
            for (float d = 2f; d <= devant && s + d < Total; d += 2f) max = MathF.Max(max, MathF.Abs(Ecart(Cap(s + d), cap)));
            return max;
        }

        // À chaque image où il roule.
        public void Noter(float x, float z, float cap, float metres)
        {
            Fait = Avancer(x, z, Fait);
            if (capLu) tourne += Ecart(cap, capAvant);
            capAvant = cap;
            capLu = true;
            roule += MathF.Abs(metres);
            if (Fait >= repere + Avancee || Reste < 0.5f) NouveauDepart();
        }

        // Il reprend sa ligne plus loin (après une manœuvre) ; ou il repart d'un bon pied.
        public void Reprendre(float s) { Fait = MathF.Max(Fait, MathF.Min(s, Total)); NouveauDepart(); }
        public void NouveauDepart() { repere = Fait; tourne = roule = 0f; capLu = false; }

        static float Ecart(float a, float b) => DetourVehicule.Ecart(a, b);
    }
}
