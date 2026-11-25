#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using UnityEngine;

namespace Ranch.Tests
{
    // Les pancartes de la scène ouverte (pâturages, poulaillers, fiches des box) : ce que chacune répond au joueur tel qu'il est (Decrire), si le regard
    // posé dessus la vise vraiment (le rayon d'Interaction, et le cheval du box qui pourrait passer devant : Cheval.Regarde), puis la prendre et la
    // raccrocher. Ne déplace rien : c'est l'état de la partie de Benjamin qui est lu.
    public class PancartesScene : Scenario
    {
        public override string Description => "pancartes de la scène : réponse, visée (le cheval ne passe pas devant), prise et remise";
        public override float DureeMax => 30f;

        public override IEnumerator Jouer(Banc banc)
        {
            yield return banc.ChargerScene("Assets/Ranch/Scenes/BacASable.unity");
            yield return banc.Attendre(0.5f);
            var mains = Object.FindAnyObjectByType<Mains>();
            banc.Verifier(mains, "un joueur dans la scène");
            if (!mains) yield break;
            banc.Note($"mains du joueur : seau en main {(mains.Recipient && mains.Recipient.EnMain)}, brouette {(bool)mains.Brouette}, bête menée {(bool)mains.BeteMenee}, objet en main {mains.Inventaire?.EnMain?.GetType().Name ?? "rien"}");

            var pancartes = Object.FindObjectsByType<Pancarte>(FindObjectsSortMode.None);
            banc.Verifier(pancartes.Length > 0, $"{pancartes.Length} pancarte(s) dans la scène");
            var impacts = new RaycastHit[16];
            foreach (var p in pancartes)
            {
                string nom = $"{p.GetType().Name} « {p.name} » ({p.transform.parent?.name})";
                string texte = p.Decrire(mains, out bool peutAgir);
                banc.Note($"{nom} : « {texte} », peut agir {peutAgir}");

                // La visée : depuis 1,5 m devant la pancarte, à hauteur d'yeux, vers son centre ; le plus proche des impacts doit être elle, et le cheval ne doit pas être plus près.
                var collider = p.GetComponentInChildren<Collider>();
                if (!collider)
                {
                    banc.Verifier(false, $"{nom} : aucun collider, on ne peut pas la viser");
                    continue;
                }
                Vector3 centre = collider.bounds.center;
                bool visee = false;
                string detail = "";
                foreach (var cote in new[] { p.transform.forward, -p.transform.forward, p.transform.right, -p.transform.right })
                {
                    var depart = centre + new Vector3(cote.x, 0f, cote.z).normalized * 1.5f;
                    var rayon = new Ray(depart, (centre - depart).normalized);
                    int n = Physics.RaycastNonAlloc(rayon, impacts, 3f, ~0, QueryTriggerInteraction.Ignore);
                    if (n == 0) continue;
                    var proche = impacts.Take(n).OrderBy(h => h.distance).First();
                    var cible = proche.collider.GetComponentInParent<IInteractif>();
                    var cheval = Cheval.Regarde(rayon, 3f, out float dCheval);
                    bool chevalDevant = cheval && dCheval < proche.distance;
                    detail += $" [côté {cote:F1} : touche {proche.collider.name} à {proche.distance:F2} m{(chevalDevant ? $", le cheval passe devant à {dCheval:F2} m" : "")}]";
                    if (ReferenceEquals(cible, p) && !chevalDevant) { visee = true; break; }
                }
                banc.Verifier(visee, $"{nom} : le regard la vise{(visee ? "" : " PAS")} :{detail}");

                if (!peutAgir) continue;
                p.Interagir(mains);
                yield return banc.Attendre(0.3f);
                banc.Verifier(mains.Pancarte == p, $"{nom} : prise en main");
                p.Remettre();
                yield return banc.Attendre(0.6f);
                banc.Verifier(!mains.Pancarte, $"{nom} : raccrochée");
            }
        }
    }
}
#endif
