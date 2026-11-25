#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using UnityEngine;

namespace Ranch.Tests
{
    // Portes et fenêtres des maisons (Docs/Maisons.md), dans la vitrine : chaque PorteMaison et FenetreGuillotine reçoit [E] (Interagir) ;
    // une porte tourne de 90° vers l'INTÉRIEUR de sa maison (son milieu se rapproche du centre de la maison), une fenêtre monte de 0,481 m ;
    // un deuxième [E] referme tout à la position de départ.
    public class MaisonsOuvertures : Scenario
    {
        public override string Description => "portes et fenêtres des maisons : [E] ouvre (vers l'intérieur, fenêtre qui monte) puis referme";
        public override float DureeMax => 20f;

        static Vector3 Milieu(Component c)
        {
            var r = c.GetComponentsInChildren<Renderer>().Where(x => x.name.EndsWith("LOD0")).ToList();
            if (r.Count == 0) return c.transform.position;
            var b = r[0].bounds;
            foreach (var x in r) b.Encapsulate(x.bounds);
            return b.center;
        }

        public override IEnumerator Jouer(Banc banc)
        {
            yield return banc.ChargerScene("Assets/Ranch/Scenes/Vitrines/VitrineMaisons.unity");
            var portes = Object.FindObjectsByType<PorteMaison>(FindObjectsSortMode.None);
            var fenetres = Object.FindObjectsByType<FenetreGuillotine>(FindObjectsSortMode.None);
            banc.Note($"{portes.Length} portes, {fenetres.Length} fenêtres");
            banc.Verifier(portes.Length >= 4 && fenetres.Length >= 10, $"portes et fenêtres équipées ({portes.Length}, {fenetres.Length})");

            var depart = portes.ToDictionary(p => p, p => (rot: p.transform.rotation, milieu: Milieu(p)));
            var departF = fenetres.ToDictionary(f => f, f => f.transform.position);
            foreach (var p in portes) p.Interagir(null);
            foreach (var f in fenetres) f.Interagir(null);
            yield return banc.Attendre(1.2f);
            foreach (var p in portes)
            {
                // centre de la maison : le parent « PetiteMaison » / « GrandeMaison » (origine au coin avant gauche) + le milieu de ses murs
                var maison = p.transform.parent;
                var murs = maison ? maison.GetComponentsInChildren<Renderer>().Where(r => r.name.StartsWith("Plancher") || r.name.StartsWith("Sol_")).ToList() : null;
                Vector3 centre = murs != null && murs.Count > 0 ? murs.Aggregate(murs[0].bounds, (b, r) => { b.Encapsulate(r.bounds); return b; }).center : Vector3.zero;
                float angle = Quaternion.Angle(depart[p].rot, p.transform.rotation);
                float avant = Vector2.Distance(new Vector2(depart[p].milieu.x, depart[p].milieu.z), new Vector2(centre.x, centre.z));
                float apres = Vector2.Distance(new Vector2(Milieu(p).x, Milieu(p).z), new Vector2(centre.x, centre.z));
                banc.Note($"{p.name} ({(maison ? maison.name : "-")}) : {angle:F0}°, distance au centre {avant:F2} -> {apres:F2} m");
                banc.Verifier(Mathf.Abs(angle - 90f) < 2f && p.Ouverte, $"{p.name} ouverte de 90° ({angle:F0}°)");
                if (p.name == "Porte_Interieure")   // vers la chambre ou la salle de bain (comme dans Blender) : s'éloigne du séjour, donc du centre
                    banc.Verifier(apres > avant, $"{p.name} s'ouvre vers la chambre / la salle de bain ({avant:F2} -> {apres:F2} m du centre)");
                else
                    banc.Verifier(apres < avant, $"{p.name} s'ouvre vers l'intérieur ({avant:F2} -> {apres:F2} m du centre)");
            }
            float montee = fenetres.Length > 0 ? fenetres.Min(f => f.transform.position.y - departF[f].y) : 0f;
            banc.Verifier(Mathf.Abs(montee - 0.481f) < 0.01f, $"les fenêtres montent de 0,481 m (la moins haute : {montee:F3})");
            banc.Camera("porte", new Vector3(-17.1f, 1.6f, -3.8f), new Vector3(-16.8f, 1.1f, -6.6f), 60f);
            banc.Capturer("ouvertes", 640, 360);

            foreach (var p in portes) p.Interagir(null);
            foreach (var f in fenetres) f.Interagir(null);
            yield return banc.Attendre(1.2f);
            banc.Verifier(portes.All(p => Quaternion.Angle(depart[p].rot, p.transform.rotation) < 0.5f), "les portes se referment à leur place");
            banc.Verifier(fenetres.All(f => Vector3.Distance(departF[f], f.transform.position) < 0.002f), "les fenêtres se referment à leur place");
            banc.Capturer("fermees", 640, 360);
        }
    }
}
#endif
