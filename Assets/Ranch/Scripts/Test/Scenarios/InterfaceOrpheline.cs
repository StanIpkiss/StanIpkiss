#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using UnityEngine;

namespace Ranch.Tests
{
    // Les grands panneaux d'interface affichés au lancement de la scène ouverte (plus de 20 % de l'écran), et s'ils appartiennent à un menu (MenuPnj) qui
    // les gère : un panneau de menu resté dans le Canvas sans son commerçant (supprimé avec son bâtiment) n'est plus caché par personne.
    public class InterfaceOrpheline : Scenario
    {
        public override string Description => "aucun grand panneau d'interface affiché au lancement sans menu pour le gérer";
        public override float DureeMax => 10f;

        public override IEnumerator Jouer(Banc banc)
        {
            yield return banc.Attendre(1f);
            var f = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var champ = typeof(MenuPnj).GetField("panneau", f);
            var menus = Object.FindObjectsByType<MenuPnj>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var geres = menus.Select(m => champ?.GetValue(m) as GameObject).Where(p => p).ToList();
            banc.Note($"menus de PNJ dans la scène : {menus.Length} ({string.Join(", ", menus.Select(m => $"{m.GetType().Name} sur « {m.name} »"))})");
            int orphelins = 0;
            foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c => c.isRootCanvas))
                foreach (var rt in canvas.GetComponentsInChildren<RectTransform>(false))
                {
                    if (rt == canvas.transform || !rt.gameObject.activeInHierarchy) continue;
                    var r = rt.rect;
                    var echelle = canvas.scaleFactor > 0f ? canvas.scaleFactor : 1f;
                    float part = r.width * r.height * echelle * echelle / (Screen.width * (float)Screen.height);
                    if (part < 0.2f || rt.parent != canvas.transform) continue;
                    bool gere = geres.Contains(rt.gameObject);
                    if (!gere) orphelins++;
                    string chemin = rt.name;
                    banc.Note($"panneau affiché « {chemin} » (Canvas « {canvas.name} », {part * 100f:F0} % de l'écran) : {(gere ? "géré par un menu" : "AUCUN MENU NE LE GÈRE")}");
                }
            banc.Verifier(orphelins == 0, $"aucun grand panneau affiché sans menu ({orphelins})");
        }
    }
}
#endif
