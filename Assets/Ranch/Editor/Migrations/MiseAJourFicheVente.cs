using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Migration : remplace la fiche de vente (abattoir, boucher) des scènes générées par celle du générateur,
    // sans reconstruire les scènes. L'ancien panneau est caché et renommé « (ancienne version) », le nouveau
    // est rebranché sur le même MenuVente.
    public static partial class ConstructeurScene
    {
        [MenuItem("Ranch/Migrations/Mettre à jour la fiche de vente")]
        public static void MettreAJourFicheVente() =>
            ModifierScenesGenerees("fiche de vente", _ =>
            {
                var faits = new List<string>();
                var menu = Object.FindAnyObjectByType<MenuVente>(FindObjectsInactive.Include);
                var ancien = menu ? new SerializedObject(menu).FindProperty("panneau").objectReferenceValue as GameObject : null;
                if (!ancien) return faits;
                var canvas = ancien.transform.parent;
                MettreDeCote(ancien);
                ConstruireFicheVente(canvas, menu);
                faits.Add("fiche mise à jour (l'ancienne est cachée)");
                return faits;
            });
    }
}
