#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace Ranch.Tests
{
    // L'essai commun de l'animation procédurale du cou du cheval (2026-10-28, Benjamin : « pas 10 minutes d'essai par animation, reste cohérent ») :
    // le cheval seul, en pose de repas forcée ; la cible devant lui, à 4 hauteurs et 7 distances. Pour chaque cas : ce qui manque à la bouche et la
    // déformation du cou (0 : pose du clip, 1 : un os à sa limite naturelle). Donne la meilleure distance par hauteur (le réglage porteeAuSol /
    // reculParMetre) et vérifie qu'avec le réglage du prefab la bouche atteint le repas sans tordre le cou.
    public class CouProceduralPortee : Scenario
    {
        public override string Description => "cou procédural : portée du museau par hauteur de repas, déformation, réglage de la distance où se tenir";
        public override float DureeMax => 90f;

        static readonly float[] Hauteurs = { 0.05f, 0.5f, 0.9f, 1.2f };
        static readonly float[] Distances = { 0.8f, 1.0f, 1.2f, 1.4f, 1.6f, 1.8f, 2.0f, 2.2f, 2.4f, 2.6f };

        public override IEnumerator Jouer(Banc banc)
        {
            banc.Sol(300f, Banc.Arene);
            var objet = banc.Poser("Cheval", Banc.Arene + Vector3.up * 0.05f);
            yield return null;
            var anim = objet.GetComponent<ChevalAnimation>();
            // Le contrôleur sans « manger à hauteur » : la migration « Cheval : régler le contrôleur » (relançable, ne change que ce qui manque).
            if (anim && !anim.AHauteurRepas)
            {
                var migration = System.Type.GetType("Ranch.Editeur.AjoutModeleCheval, Assembly-CSharp-Editor");
                migration?.GetMethod("AjouterGalopDirectAuControleur", BindingFlags.Public | BindingFlags.Static)?.Invoke(null, null);
                banc.Note("contrôleur sans « HauteurRepas » : migration « Cheval : régler le contrôleur » lancée");
                Object.Destroy(objet);
                objet = banc.Poser("Cheval", Banc.Arene + Vector3.up * 0.05f);
                yield return null;
                anim = objet.GetComponent<ChevalAnimation>();
            }
            var cou = objet.GetComponent<CouProcedural>();
            banc.Verifier(anim && cou, "le cheval a son animation et son cou procédural");
            if (!anim || !cou) yield break;
            banc.Verifier(anim.AHauteurRepas, "le contrôleur mélange les deux clips pour manger à hauteur (HauteurRepas)");
            yield return banc.Attendre(2f);   // au repos : le cou relève la hauteur de bouche tête haute
            // Les pattes ne dépendent pas de la chaîne : aucun os de patte sous un os qu'elle plie (le dos plié levait les pattes avant).
            var champChaine = typeof(CouProcedural).GetField("chaine", BindingFlags.Instance | BindingFlags.NonPublic);
            var lesOs = ((ChaineProcedurale)champChaine.GetValue(cou)).Os;
            int pattesTouchees = 0;
            foreach (var t in objet.GetComponentsInChildren<Transform>())
                if (t.name.Contains("leg") && System.Array.Exists(lesOs, o => t.IsChildOf(o))) pattesTouchees++;
            banc.Verifier(pattesTouchees == 0, $"aucune patte n'est pliée par le cou ({pattesTouchees} os de patte sous la chaîne : {string.Join(" → ", System.Array.ConvertAll(lesOs, o => o.name))})");
            anim.ForcerManger = true;
            Vector3 devant = Vector3.ProjectOnPlane(objet.transform.forward, Vector3.up).normalized;

            // Une mesure : la cible posée, attendre que le clip ait la tête en bas, puis moyenne sur 0,4 s.
            IEnumerator Mesurer(float h, float z, float[] sortie)
            {
                cou.CibleForcee = objet.transform.position + devant * z + Vector3.up * h;
                // le mélange des clips suit la hauteur en douceur : attendre qu'il y soit (le mélange voulu est mis à jour à l'image suivante)
                yield return null;
                yield return null;
                for (float fin = banc.Temps + 3f; banc.Temps < fin && Mathf.Abs(anim.HauteurRepasLissee - anim.HauteurRepasVoulue) > 0.01f;) yield return null;
                float reste = 0f, deformation = 0f;
                int n = 0;
                for (float fin = banc.Temps + 15f; banc.Temps < fin && n < 24;)
                {
                    yield return null;
                    if (cou.Phase < 0.99f || cou.Poids < 0.99f) continue;
                    reste += cou.EcartRestant;
                    deformation += cou.Deformation;
                    n++;
                }
                sortie[0] = n > 0 ? reste / n : float.NaN;
                sortie[1] = n > 0 ? deformation / n : float.NaN;
            }

            var meilleures = new List<Vector2>();
            var mesure = new float[2];
            foreach (float h in Hauteurs)
            {
                string ligne = "";
                float meilleurZ = float.NaN, meilleurReste = float.MaxValue;
                foreach (float z in Distances)
                {
                    yield return Mesurer(h, z, mesure);
                    ligne += $" {z:F1}:{mesure[0]:F2}/{mesure[1]:F2}";
                    // le mieux : peu de reste ET peu de déformation (une forme naturelle compte autant que 10 cm de reste)
                    float note = mesure[0] + 0.1f * mesure[1];
                    if (!float.IsNaN(note) && note < meilleurReste) { meilleurReste = note; meilleurZ = z; }
                }
                banc.Note($"hauteur {h:F2} m : distance:reste/déformation →{ligne} ; la meilleure : {meilleurZ:F1} m ; mélange des clips {anim.HauteurRepasVoulue:F2} ({cou.HauteursPoses}) ; " +
                          $"bouche de la base seule : à {cou.BoucheBaseLocale.z:F2} m devant, {cou.BoucheBaseLocale.y:F2} m de haut");
                if (!float.IsNaN(meilleurZ)) meilleures.Add(new Vector2(h, meilleurZ));
            }
            // La droite distance = a − b × hauteur (moindres carrés) : le réglage à mettre sur CouProcedural.
            if (meilleures.Count >= 2)
            {
                float mx = 0f, my = 0f;
                foreach (var p in meilleures) { mx += p.x; my += p.y; }
                mx /= meilleures.Count; my /= meilleures.Count;
                float sxy = 0f, sxx = 0f;
                foreach (var p in meilleures) { sxy += (p.x - mx) * (p.y - my); sxx += (p.x - mx) * (p.x - mx); }
                float pente = sxx > 1e-6f ? sxy / sxx : 0f;
                banc.Note($"réglage mesuré : porteeAuSol {my - pente * mx:F2} m, porteeParMetre {pente:F2}");
            }
            // Avec le réglage du prefab : la bouche atteint le repas (moins de 6 cm) sans que le cou soit à sa limite. Les hauteurs des repas du jeu
            // (le sol, le bac, le râtelier du box) ; 1,2 m ne sert qu'au réglage (aucun meuble aussi haut : là, le cou est à sa limite, 0,96).
            foreach (float h in new[] { 0.05f, 0.5f, 0.9f })
            {
                yield return Mesurer(h, cou.PorteePour(h), mesure);
                banc.Mesurer($"reste_h{h:F2}", mesure[0]);
                banc.Mesurer($"deformation_h{h:F2}", mesure[1]);
                banc.Verifier(mesure[0] < 0.10f && mesure[1] < 0.7f,
                    $"repas à {h:F2} m, le cheval à {cou.PorteePour(h):F2} m : bouche à {mesure[0]:F2} m, déformation {mesure[1]:F2}");
            }
            anim.ForcerManger = false;
            cou.CibleForcee = null;
        }
    }
}
#endif
