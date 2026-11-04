#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Ranch.Tests
{
    // La piste d'essai des sols de la scène ouverte (migration « Chevaux : piste d'essai des sols ») : sur chaque bande, un rayon depuis le dessus (ce qu'il
    // touche, le sol lu), puis un cheval posé au début de la bande qui marche 4 s dessus : le sol de chacun de ses appuis (SabotsCheval.Appui). Chaque bande
    // doit sonner comme son SolSonore.
    public class PisteSols : Scenario
    {
        public override string Description => "chaque bande de la piste d'essai des sols est reconnue sous les sabots";
        public override float DureeMax => 80f;

        public override IEnumerator Jouer(Banc banc)
        {
            var piste = GameObject.Find("Piste d'essai des sols (sabots)");
            banc.Verifier(piste, "la piste d'essai des sols est dans la scène");
            if (!piste) yield break;
            // On écoute près du cheval (sinon SabotsCheval ne calcule pas les appuis).
            var coupees = Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Where(l => l.enabled).ToList();
            foreach (var l in coupees) l.enabled = false;
            var oreille = new GameObject("Oreille de test").AddComponent<AudioListener>();

            foreach (var bande in piste.GetComponentsInChildren<SolSonore>())
            {
                var t = bande.transform;
                Vector3 haut = t.position + Vector3.up * 2f;
                string touche = Physics.Raycast(haut, Vector3.down, out var h, 5f, ~0, QueryTriggerInteraction.Ignore)
                    ? $"{h.collider.name} -> {SolSonore.Lire(h.collider, h.point)}" : "rien";
                // Un cheval au début de la bande, tourné le long d'elle.
                Vector3 debut = t.position - t.forward * (t.lossyScale.z / 2f - 3f) + Vector3.up * 0.1f;
                var objet = banc.Poser("Cheval", debut, Quaternion.LookRotation(t.forward).eulerAngles.y);
                var cheval = objet.GetComponent<Cheval>();
                var sabots = objet.GetComponentInChildren<SabotsCheval>();
                var sols = new List<TypeSol>();
                if (sabots) sabots.Appui += (i, sol, allure) => sols.Add(sol);
                oreille.transform.position = debut + Vector3.up * 2f;
                cheval.Pilote = true;
                cheval.PiloteAllure = 0;
                cheval.PiloteAvance = true;
                yield return banc.Attendre(4f);
                int bons = sols.Count(s => s == bande.Type);
                string compte = string.Join(", ", sols.GroupBy(s => s).Select(g => $"{g.Key} ×{g.Count()}"));
                banc.Note($"bande « {t.name} » ({bande.Type}) : rayon du dessus : {touche} ; appuis : {compte}");
                banc.Verifier(sols.Count > 0 && bons == sols.Count, $"« {t.name} » : {bons}/{sols.Count} appuis en {bande.Type}");
                Object.Destroy(objet);
                yield return null;
            }
            Object.Destroy(oreille.gameObject);
            foreach (var l in coupees) if (l) l.enabled = true;
        }
    }
}
#endif
