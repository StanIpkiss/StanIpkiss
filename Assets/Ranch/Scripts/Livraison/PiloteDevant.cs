using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // UNE VOITURE À JOHN QUI ROULE DEVANT LUI (2026-12-28, Benjamin : « mettre une voiture devant, une voiture derrière, ou alors qu'une voiture devant » ;
    // Docs/LivraisonProtegee.md, « Une escorte »). La suite de PiloteTraqueHill.Escorter. Elle ne sait pas où il va tourner :
    //  - elle prend le plus court chemin vers l'abattoir (CarteLivraison.RouteVersLAbattoir), à une quinzaine de mètres devant lui, plus loin quand il va vite ;
    //  - avant un carrefour elle l'attend un peu : il file, il va tout droit ; il ralentit, il va tourner ; puis elle regarde son capot (OuIlTourne) ;
    //  - il est parti ailleurs quand même : elle fait demi-tour au frein à main, le rattrape et repasse devant, jamais juste avant un virage ;
    //  - il rentre au ranch, ou il n'est pas sur une route : elle suit derrière ;
    //  - à l'entrée de la ville, elle se range à droite et le laisse passer.
    public partial class PiloteTraqueHill
    {
        const float DevantLui = 15f, AuCarrefour = 11f, EnPlusParVitesse = 0.3f;   // m, de milieu à milieu ; + tant de fois sa vitesse (m/s)
        const float SaVoie = 1.8f, AuBord = 3.4f, AvantLaVille = 14f;   // m : à droite du milieu de la route ; rangée ; avant le bout de la route

        public static float MoteurDevant = 2.2f, Double = 14f, PlaceDouble = 2.4f;   // son moteur : elle repasse devant vite ; m/s de plus que lui ; s de route droite qu'il faut

        // Elle roule devant John, pas derrière.
        public bool Devant { get; set; }
        public CarteLivraison Carte { get; set; }

        readonly List<int> carrefours = new List<int>();   // la route de John, de celui d'où il vient jusqu'à l'abattoir
        readonly List<Vector3> route = new List<Vector3>();
        readonly List<float> cumul = new List<float>();    // m depuis le début
        int troncon;                                       // celui où est John
        bool aSaRoute, gare;
        float prochaineLecture, prochainRetour, allureAvant;
        int devineA = -1, devineDroit;                     // le carrefour où elle a déjà deviné ; ce qu'elle a deviné

        // Elle roule devant lui, ou derrière ; « rentre » : de l'abattoir au ranch. Tout est relu.
        bool retour;
        public void OuvrirLaRoute(bool devant, bool rentre)
        {
            if (Devant == devant && retour == rentre) return;
            Devant = devant;
            retour = rentre;
            aSaRoute = gare = false;
            prochaineLecture = 0f;
            devineA = -1;
            trajet.Clear();
        }

        // Sur quelle route est John, et par où elle mène à l'abattoir. Faux : on ne sait pas, ou il rentre chez lui.
        bool LireSaRoute()
        {
            if (!Carte || Time.time < prochaineLecture) return aSaRoute;
            prochaineLecture = Time.time + 0.1f;
            var p = Proie.transform;
            Vector3 f = Plat(p.forward).normalized;
            if (!Carte.SurQuelleRoute(p.position, f, out int de, out int vers))
            {
                if (!aSaRoute)
                {
                    if (Carte.SortDuRanch(p.position, f, out de, out vers, retour)) Tracer(de, vers, 0);
                    return aSaRoute;
                }
                // au carrefour : son capot dit où il va ; pas encore tourné, comme avant
                if (troncon + 2 >= carrefours.Count) return true;
                de = carrefours[troncon + 1];
                if (!Carte.OuIlTourne(p.position, f, carrefours[troncon], de, out vers)) return true;
            }
            for (int i = 0; aSaRoute && i + 1 < carrefours.Count; i++)
                if (carrefours[i] == de && carrefours[i + 1] == vers) { troncon = i; Deviner(); return true; }
            Tracer(de, vers, 0);
            gare = false;
            return aSaRoute;
        }

        void Tracer(int de, int vers, int droit)
        {
            aSaRoute = Carte.RouteVersLAbattoir(de, vers, carrefours, route, droit, retour);
            troncon = 0;
            cumul.Clear();
            for (int i = 0; i < route.Count; i++) cumul.Add(i == 0 ? 0f : cumul[i - 1] + Plat(route[i] - route[i - 1]).magnitude);
        }

        // Un peu avant le carrefour : son allure dit s'il va tourner.
        void Deviner()
        {
            float v = Mathf.Max(0f, Proie.Vitesse), change = v - allureAvant;
            allureAvant = Mathf.Lerp(allureAvant, v, 0.15f);   // (son allure d'il y a une demi-seconde)
            if (troncon + 2 >= carrefours.Count) return;
            if (devineA != carrefours[troncon + 1]) devineDroit = 0;
            float reste = cumul[troncon + 1] - LeLong(Proie.transform.position, 1, out _);
            if (reste > 24f) return;
            float enTournant = Mathf.Sqrt(130f + 12f * Mathf.Max(0f, reste - 9f));
            int droit = v > enTournant ? (reste < 20f ? 1 : 0) : change < -0.8f ? -1 : 0;
            if (droit == 0 || droit == devineDroit) return;
            devineDroit = droit;
            devineA = carrefours[troncon + 1];
            Tracer(carrefours[troncon], devineA, droit);
        }

        // Où est ce point le long de la route (m depuis son début) ; « ecart » : à combien d'elle. Sur « combien » tronçons à partir de celui de John.
        float LeLong(Vector3 q, int combien, out float ecart)
        {
            float mieux = 0f;
            ecart = float.MaxValue;
            for (int i = troncon; i + 1 < route.Count && i < troncon + combien; i++)
            {
                Vector3 bout = Plat(route[i + 1] - route[i]);
                float part = Mathf.Clamp01(Vector3.Dot(Plat(q - route[i]), bout) / Mathf.Max(0.01f, bout.sqrMagnitude)), d = Plat(q - route[i] - bout * part).magnitude;
                if (d >= ecart) continue;
                ecart = d;
                mieux = cumul[i] + bout.magnitude * part;
            }
            return mieux;
        }

        Vector3 PointA(float m, out Vector3 sens)
        {
            int i = 0;
            while (i + 2 < route.Count && cumul[i + 1] < m) i++;
            sens = Plat(route[i + 1] - route[i]).normalized;
            return route[i] + sens * (Mathf.Min(m, cumul[cumul.Count - 1]) - cumul[i]);
        }

        // Le prochain vrai virage après « m » : dans combien de mètres.
        float ProchainVirage(float m)
        {
            for (int i = 1; i + 1 < route.Count; i++)
                if (cumul[i] > m && Vector3.Angle(Plat(route[i] - route[i - 1]), Plat(route[i + 1] - route[i])) > 30f) return cumul[i] - m;
            return 999f;
        }

        // Le long de ces points, sans couper les coins.
        static void Longer(List<Vector3> points, VehiculeAMoteur v, out Vector3 vise, out float allure)
        {
            Vector3 la = v.transform.position;
            int ou = 0;
            float mieux = float.MaxValue, part = 0f;
            for (int i = 0; i + 1 < points.Count; i++)
            {
                Vector3 bout = Plat(points[i + 1] - points[i]);
                float k = Mathf.Clamp01(Vector3.Dot(Plat(la - points[i]), bout) / Mathf.Max(0.01f, bout.sqrMagnitude)), d = Plat(la - points[i] - bout * k).magnitude;
                if (d >= mieux) continue;
                mieux = d;
                ou = i;
                part = k;
            }
            Vector3 sens = Plat(points[ou + 1] - points[ou]);
            float reste = sens.magnitude * (1f - part), loin = 7f + Mathf.Max(0f, v.Vitesse) * 0.4f;
            bool tourne = ou + 2 < points.Count && Vector3.Angle(sens, Plat(points[ou + 2] - points[ou + 1])) > 30f;
            allure = tourne ? Mathf.Min(VitesseMax, Mathf.Sqrt(121f + 14f * Mathf.Max(0f, reste - 10f))) : VitesseMax;
            if (tourne && reste > 8f) loin = Mathf.Min(loin, reste);
            if (loin <= reste || ou + 2 >= points.Count) vise = points[ou] + sens * part + sens.normalized * loin;
            else vise = points[ou + 1] + Plat(points[ou + 2] - points[ou + 1]).normalized * (loin - reste);
        }

        // À quelle distance devant lui : plus près avant un carrefour, le temps de voir où il va.
        float Voulu(float lui, float vp)
        {
            float loin = DevantLui + EnPlusParVitesse * vp, carrefour = cumul[troncon + 1] - lui;
            return troncon + 2 < route.Count && carrefour < 45f ? Mathf.Min(loin, AuCarrefour) : loin;
        }

        // Le capot à l'opposé : elle ne fait pas la manœuvre, l'arrière part au frein à main (comme les Hill qui se mettent en travers).
        void FreinAMainVers(VehiculeAMoteur v, float braque, ref float allure)
        {
            if (Mathf.Abs(braque) > 75f) allure = Mathf.Min(allure, 6f);
            pivote = Mathf.Abs(braque) > (tourneAuFrein ? 20f : 75f) && v.Vitesse < 9f && v.Vitesse > 0.6f && Plat(Proie.transform.position - v.transform.position).magnitude > 6f;
            tourneAuFrein = pivote;
            if (pivote) v.transform.Rotate(0f, Mathf.Sign(braque) * Derapage * Time.deltaTime, 0f);
        }
        bool tourneAuFrein;

        void RoulerDevant(VehiculeAMoteur v, float z, float x, float vp, out Vector3 vise, out float allure, out bool enArriere)
        {
            enArriere = false;
            var t = v.transform;
            var p = Proie.transform;
            Vector3 f = Plat(p.forward).normalized, r = Plat(p.right).normalized, ici = p.position;
            if (!LireSaRoute()) { SuivreDerriere(v, z, x, vp, out vise, out allure); return; }
            float lui = LeLong(ici, 2, out float ecartLui), moi = LeLong(t.position, 4, out float ecartMoi), devance = moi - lui;
            if (gare)
            {
                Etat = "rangée à l'entrée de la ville";
                vise = t.position + t.forward * 8f;
                allure = 0f;
                return;
            }
            if (ecartLui > 20f) { SuivreDerriere(v, z, x, vp, out vise, out allure); return; }

            if (ecartMoi < 11f && devance > 3f)
            {
                Etat = "roule devant toi";
                float voulu = Voulu(lui, vp), virage = ProchainVirage(moi), reste = cumul[cumul.Count - 1] - AvantLaVille - moi;
                float loin = 7f + Mathf.Max(0f, v.Vitesse) * 0.4f;
                if (virage > 8f) loin = Mathf.Min(loin, virage);   // (elle ne coupe pas le coin)
                vise = PointA(moi + loin, out var sens);
                vise += new Vector3(sens.z, 0f, -sens.x) * Mathf.Lerp(AuBord, SaVoie, (reste - 8f) / 30f);
                allure = Mathf.Clamp(vp + (voulu - devance) * 0.7f, 0f, VitesseMax);
                allure = Mathf.Min(allure, Mathf.Sqrt(121f + 14f * Mathf.Max(0f, virage - 10f)));
                allure = Mathf.Min(allure, Mathf.Sqrt(8f * Mathf.Max(0f, reste)));
                if (reste < 1.5f) gare = true;
                // on ne sait pas encore où il va : elle ne dépasse pas le carrefour
                float auCarrefour = cumul[troncon + 1];
                if (troncon + 2 < route.Count && devineA != carrefours[troncon + 1] && auCarrefour - lui > 7f && moi < auCarrefour + 5f)
                    allure = Mathf.Min(allure, Mathf.Sqrt(14f * Mathf.Max(0f, auCarrefour + 3f - moi)));
                // John s'est arrêté : elle recule jusqu'à lui, si elle est encore dans sa rue
                bool saRue = moi < cumul[troncon + 1] - 6f && Vector3.Dot(Plat(t.forward).normalized, sens) > 0.9f;
                enArriere = vp < 0.8f && saRue && devance > voulu + (v.Vitesse < -0.3f ? 3f : 9f) && v.Vitesse < 1f;
                return;
            }
            Vector3 carrefour = Plat(route[troncon] - t.position);
            float dansSaRue = LeLong(t.position, 1, out float ecartRue);
            // déjà dans l'axe de sa rue (ils vont tout droit) : elle n'a pas à tourner. Elle freinait à 42 km/h à chaque carrefour (journal du 29/12)
            Vector3 rue = Plat(route[troncon + 1] - route[troncon]).normalized;
            bool dansLAxe = Vector3.Angle(Plat(t.forward), rue) < 30f && Mathf.Abs(Vector3.Dot(carrefour, new Vector3(rue.z, 0f, -rue.x))) < 7.5f;
            // il vient de tourner, elle est encore au carrefour : elle prend sa rue
            if (carrefour.magnitude < 24f && ecartRue > 4f && !dansLAxe)
            {
                vise = PointA(Plat(ici - route[troncon]).magnitude < 24f ? lui + 14f : dansSaRue + 11f, out var sens);
                vise += new Vector3(sens.z, 0f, -sens.x) * SaVoie;
                // (elle le laisse passer, puis elle braque à fond)
                float braque = Vector3.SignedAngle(Plat(t.forward), Plat(vise - t.position), Vector3.up);
                allure = Mathf.Abs(braque) > 45f ? Plat(ici - t.position).magnitude < 14f ? 3f : 6.5f : Mathf.Clamp(vp + 3f, 6f, 12f);
                Etat = "tourne comme toi";
                FreinAMainVers(v, braque, ref allure);
                return;
            }
            bool saRoute = z <= 8f && z > -(LongueurConvoi + 38f) && Mathf.Abs(x) < 9f;
            if (saRoute)
            {
                // derrière lui, ou à côté : elle le double, s'il reste assez de route droite
                if (z < -LongueurConvoi * 0.5f && ProchainVirage(lui) < 12f + PlaceDouble * vp) { SuivreDerriere(v, z, x, vp, out vise, out allure); return; }
                if (z < 1f - LongueurConvoi || cote == 0f) ChoisirCote(p, r);
                vise = ici + f * (z + 11f) + r * (cote * ecartDouble);
                allure = Mathf.Max(vp + Double, 9f);
                Etat = "repasse devant toi";
                SansToucher(v, z, x, vp, ref vise, ref allure);
                return;
            }
            // loin derrière, mais dans sa rue : ses traces
            if (z < 0f && (dansLAxe || (dansSaRue < lui && ecartRue < 5.5f))) { SuivreDerriere(v, z, x, vp, out vise, out allure); return; }
            // il a tourné ailleurs : par les routes, jusqu'au carrefour d'où il vient, puis vers lui
            if (Time.time >= prochainRetour || trajet.Count == 0)
            {
                prochainRetour = Time.time + 1f;
                trajet.Clear();
                trajet.Add(t.position);
                foreach (var q in Carte.Itineraire(t.position, route[troncon])) if (Plat(q - trajet[trajet.Count - 1]).magnitude > 1f) trajet.Add(q);
                trajet.Add(ici);
            }
            Longer(trajet, v, out vise, out allure);
            Etat = "revient vers toi";
            FreinAMainVers(v, Vector3.SignedAngle(Plat(t.forward), Plat(vise - t.position), Vector3.up), ref allure);
        }
    }
}
