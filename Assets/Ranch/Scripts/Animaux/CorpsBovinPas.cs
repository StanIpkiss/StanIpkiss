using UnityEngine;

namespace Ranch
{
    // ELLE FAIT DE VRAIS PAS PENDANT LA LUTTE (2026-12-21, Benjamin : « attention au décalage des pattes, faut qu'on voie qu'elle se déplace réellement et non
    // qu'elle bouge dans le vide »). La marche de l'animation ne va que tout droit ; au bout du lasso, elle recule et file de côté. Ici, un sabot posé
    // ne bouge plus du sol ; dès que le corps l'a trop laissé derrière, il se lève et se repose là où elle va, deux pattes en diagonale à la fois, plus
    // vite quand elle s'élance. Le reste du corps : CorpsBovinLutte. Simulé : 3 pas par seconde, un sabot à moins de 35 cm de sa place 95 % du temps.
    public partial class CorpsBovin
    {
        const float PasCourt = 0.12f, PasLong = 0.24f;
        static readonly int[][] diagonales = { new[] { 0, 3 }, new[] { 1, 2 } };   // (AV.L et AR.R, puis AV.R et AR.L)
        bool pasDeLutte;
        int derniereDiagonale = -1;

        bool EnLutte => lutte > 0.03f;

        // Vrai : les sabots sont posés pour cette image.
        bool PasDeLutte(float dt, Vector3 haut, float taille)
        {
            if (!EnLutte)
            {
                if (!pasDeLutte) return false;
                // la lutte est finie : chaque sabot rejoint l'animation par un dernier pas
                pasDeLutte = false;
                foreach (var p in pieds)
                {
                    p.tenu = false;
                    p.depart = p.decalage = p.monde - transform.TransformPoint(p.anime);
                    p.leve = p.depart.magnitude > 0.03f ? 0f : -1f;
                }
                return false;
            }

            // (elle balance la croupe : ses pattes arrière la suivent par de vrais pas, l'avant ne bouge pas)
            Vector3 croupe = -transform.right * (pose.croupe * 0.3f * taille);
            bool surPlace = SurPlace;
            for (int i = 0; i < 4; i++)
            {
                var p = pieds[i];
                Vector3 maison = transform.TransformPoint(p.repos) + (i >= 2 ? croupe : Vector3.zero);
                if (!pasDeLutte)
                {
                    p.sol = (p.monde - maison).magnitude < 0.6f * taille ? p.monde : maison;
                    p.maisonAvant = maison;
                    p.allure = Vector3.zero;
                    p.pas = -1f;
                    // (il était en l'air, au milieu d'une foulée : il finit son pas)
                    if (Vector3.Dot(p.sol - maison, haut) > 0.03f * taille) { p.pas = 0f; p.departPas = p.sol; p.dureePas = PasLong; }
                }
                if (dt > 0f) p.allure = Vector3.Lerp(p.allure, Vector3.ProjectOnPlane((maison - p.maisonAvant) / dt, haut), 1f - Mathf.Exp(-15f * dt));
                p.maisonAvant = maison;
                Vector3 ecart = p.sol - maison;
                if (ecart.magnitude > 1.2f * taille) { p.sol = maison; p.pas = -1f; p.allure = Vector3.zero; }   // (téléportée)
            }
            pasDeLutte = true;

            // qui part ? la diagonale la plus en retard, si l'autre est posée ; chacune son tour
            for (int g = 0; g < 2; g++)
            {
                var a = diagonales[g];
                var b = diagonales[1 - g];
                if (pieds[a[0]].pas >= 0f || pieds[a[1]].pas >= 0f || pieds[b[0]].pas >= 0f || pieds[b[1]].pas >= 0f) continue;
                float retard = Mathf.Max(Retard(pieds[a[0]], haut, taille), Retard(pieds[a[1]], haut, taille)), autre = Mathf.Max(Retard(pieds[b[0]], haut, taille), Retard(pieds[b[1]], haut, taille));
                if (retard < 0.07f * taille || retard < autre * (g == derniereDiagonale ? 1.01f : 0.6f)) continue;
                derniereDiagonale = g;
                foreach (int i in a)
                    if ((!surPlace || (geste == Geste.BalanceLaCroupe && i >= 2)) && Retard(pieds[i], haut, taille) > 0.025f * taille) { pieds[i].pas = 0f; pieds[i].departPas = pieds[i].sol; pieds[i].dureePas = PasLong; }
            }

            for (int i = 0; i < 4; i++)
            {
                var p = pieds[i];
                Vector3 maison = transform.TransformPoint(p.repos) + (i >= 2 ? croupe : Vector3.zero), enLair = SabotLeve(i, taille);
                float vite = p.allure.magnitude, pointe = 0f;
                if (enLair.magnitude > 0.02f)
                {
                    // elle rue, se dresse ou bondit : le sabot en l'air part avec elle, il se reposera sous elle
                    p.pas = -1f;
                    p.sol = Vector3.Lerp(p.sol, maison + Vector3.ClampMagnitude(p.allure * 0.1f, 0.2f * taille), 1f - Mathf.Exp(-25f * dt));
                    p.monde = p.sol + enLair;
                }
                else if (p.pas >= 0f)
                {
                    p.dureePas = Mathf.Min(p.dureePas, Mathf.Max(PasCourt, PasLong - 0.055f * vite));
                    p.pas = Mathf.Min(1f, p.pas + dt / p.dureePas);
                    Vector3 but = maison + p.allure * ((1f - p.pas) * p.dureePas) + Vector3.ClampMagnitude(p.allure * (p.dureePas * 0.5f), 0.2f * taille);
                    float k = p.pas * p.pas * (3f - 2f * p.pas), arc = Mathf.Sin(p.pas * Mathf.PI);
                    p.monde = Vector3.Lerp(p.departPas, but, k) + haut * (arc * Mathf.Lerp(0.05f, 0.1f, vite / 2.5f) * taille);
                    pointe = 22f * arc;
                    if (p.pas >= 1f)
                    {
                        p.pas = -1f;
                        p.sol = but;
                        if (vite > 1f) PoussiereTroupeau.Lever(but, 2, 0.4f, 0.6f);
                    }
                }
                else
                {
                    // posé : il ne bouge plus (hors de portée de sa patte, il glisse juste ce qu'il faut)
                    p.sol = maison + Vector3.ClampMagnitude(Vector3.ProjectOnPlane(p.sol - maison, haut), 0.32f * taille);
                    p.monde = p.sol;
                }
                p.tenu = false;
                p.leve = -1f;
                PlierLaPatte(p.patte, i >= 2);
                p.patte.Resoudre(p.monde);
                p.sabot.rotation = Quaternion.AngleAxis(pointe, transform.right) * p.sens;
            }
            return true;
        }

        // De combien ce sabot est loin de là où il devrait être posé (m).
        static float Retard(Pied p, Vector3 haut, float taille)
            => Vector3.ProjectOnPlane(p.sol - p.maisonAvant - Vector3.ClampMagnitude(p.allure * 0.1f, 0.2f * taille), haut).magnitude;
    }
}
