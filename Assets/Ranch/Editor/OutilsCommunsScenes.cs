using UnityEngine;

namespace Ranch.Editeur
{
    // Petits outils communs aux générateurs et aux migrations qui travaillent sur la scène ouverte. Ce qui sert à plusieurs fichiers vient ici
    // plutôt que dans une migration (qu'on peut ranger, Docs/Outils.md « Ranger les migrations jouées »). Créé le 2026-11-17 (audit).
    public static partial class ConstructeurScene
    {
        // L'objet de ce nom le plus proche de ce point (actifs et inactifs, distance à plat), dans la scène ouverte. Sorti de
        // Migrations/DeplacementSherif.cs ; sert aussi à DeplacementRanchReed et AjoutAgenceFoxTerrains.
        static Transform TrouverLePlusProche(string nom, Vector3 pres)
        {
            Transform meilleur = null;
            float distance = float.MaxValue;
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (t.name != nom) continue;
                float d = new Vector2(t.position.x - pres.x, t.position.z - pres.z).sqrMagnitude;
                if (d < distance) { distance = d; meilleur = t; }
            }
            return meilleur;
        }
    }
}
