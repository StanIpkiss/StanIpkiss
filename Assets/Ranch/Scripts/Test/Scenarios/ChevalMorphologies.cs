#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Ranch.Tests
{
    // Les morphologies (MorphologieCheval, blend shapes « Athletique » / « Robuste ») sur les trois chevaux posés dans la carrière du bac à sable
    // (migration « Chevaux : trois morphologies à essayer ») : chaque maillage a ses blend shapes, leurs poids sont ceux du composant, et le
    // corps déformé est vraiment plus large (Robuste) ou plus étroit (Athlétique) que l'Équilibré. Joue dans la scène ouverte (le bac à sable).
    public class ChevalMorphologies : Scenario
    {
        public override string Description => "les trois chevaux des morphologies ont des corps différents (blend shapes appliquées)";
        public override float DureeMax => 20f;

        static readonly string[] Noms = { "Cheval Athlétique", "Cheval Équilibré", "Cheval Robuste" };

        public override IEnumerator Jouer(Banc banc)
        {
            yield return banc.Attendre(1f);   // quelques images animées
            yield return new WaitForEndOfFrame();   // après l'Animator et les LateUpdate : les poids tels qu'ils sont rendus
            var largeurs = new float[Noms.Length];
            for (int i = 0; i < Noms.Length; i++)
            {
                var objet = GameObject.Find(Noms[i]);
                banc.Verifier(objet, $"« {Noms[i]} » est dans la scène");
                if (!objet) continue;
                var morpho = objet.GetComponent<MorphologieCheval>();
                // Les clips qui animent des poids de blend shapes (ils écraseraient ceux de MorphologieCheval sans son LateUpdate).
                var animateur = objet.GetComponentInChildren<Animator>();
                if (i == 0 && animateur && animateur.runtimeAnimatorController)
                {
                    var clips = animateur.runtimeAnimatorController.animationClips.Distinct()
                        .Where(c => AnimationUtility.GetCurveBindings(c).Any(b => b.propertyName.StartsWith("blendShape."))).Select(c => c.name).ToList();
                    banc.Note($"clips qui animent des blend shapes : {(clips.Count > 0 ? string.Join(", ", clips) : "aucun")}");
                }
                banc.Note($"{Noms[i]} : MorphologieCheval {(morpho ? $"athlétique {morpho.PoidsAthletique:F2}, robuste {morpho.PoidsRobuste:F2}" : "ABSENT")}");
                foreach (var r in objet.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    var m = r.sharedMesh;
                    string formes = m ? string.Join(", ", Enumerable.Range(0, m.blendShapeCount).Select(f => $"{m.GetBlendShapeName(f)}={r.GetBlendShapeWeight(f):F0}")) : "-";
                    banc.Note($"   {r.name} : actif {r.gameObject.activeInHierarchy}/{r.enabled}, visible {r.isVisible}, maillage « {(m ? m.name : "aucun")} » " +
                              $"({(m ? AssetDatabase.GetAssetPath(m) : "")}), {(m ? m.blendShapeCount : 0)} blend shapes [{formes}]");
                }
                var corps = objet.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(r => r.name == "Corps");
                if (!corps) continue;
                // La largeur du tronc déformé (blend shapes + os), dans le repère du cheval : la peau calculée depuis les os (PeauCorps), jamais
                // BakeMesh (son échelle dépend des parents).
                var peau = PeauCorps.De(corps);
                if (peau == null) { banc.Note("   corps non lisible : pas de mesure"); continue; }
                var pts = peau.Sommets.Select(v => objet.transform.InverseTransformPoint(v)).ToArray();
                float hauteur = pts.Max(p => p.y);
                // Le milieu du tronc seulement (20 % de la longueur autour du centre, au-dessus du ventre) : la tête qui tourne n'y entre pas.
                float zMin = pts.Min(p => p.z), zMax = pts.Max(p => p.z), zMilieu = (zMin + zMax) / 2f, demi = (zMax - zMin) * 0.1f;
                largeurs[i] = pts.Where(p => Mathf.Abs(p.z - zMilieu) < demi && p.y > hauteur * 0.45f).Select(p => Mathf.Abs(p.x)).DefaultIfEmpty(0f).Max() * 2f;
                banc.Mesurer($"largeur_tronc_{i}", largeurs[i]);
                banc.Note($"   largeur du tronc déformé : {largeurs[i]:F3} m (hauteur {hauteur:F2} m)");
            }
            banc.Verifier(largeurs[0] < largeurs[1] * 0.97f, $"l'Athlétique est plus étroit que l'Équilibré ({largeurs[0]:F3} contre {largeurs[1]:F3} m)");
            banc.Verifier(largeurs[2] > largeurs[1] * 1.05f, $"le Robuste est plus large que l'Équilibré ({largeurs[2]:F3} contre {largeurs[1]:F3} m)");
        }
    }
}
#endif
