using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // TOUTE LA CARTE JOUÉE (Benjamin, 2026-12-02 : « la carte, c'est TOUT : la colline en haut à gauche, le désert ») : un seul calcul pour
    // la carte du téléphone (CarteTelephone), la carte illustrée (DessinCarteIllustree) et la photo vue du ciel (PhotoCarteVueDuCiel) (audit
    // 2026-12-02 : il était recopié trois fois). L'union, objets cachés compris : les lieux nommés (RepereCarte) et les territoires des clans
    // plus `margeReperes`, chaque terrain à vendre et chaque propriété plus 80 m, la zone de l'agence des Fox, et les points donnés plus
    // `margePoints`. Faux : rien de tout ça dans la scène.
    public static class ZoneDuMonde
    {
        public const float MargeTerrains = 80f;

        // zonesCachees : les propriétés cachées comptent aussi (faux : seulement celles en jeu, ZoneRanch.Toutes).
        public static bool Calculer(float margeReperes, bool zonesCachees, out Rect zone, IEnumerable<Vector3> points = null, float margePoints = 0f)
        {
            bool premier = true;
            Rect b = default;
            void Inclure(float x, float z)
            {
                if (premier) { b = new Rect(x, z, 0f, 0f); premier = false; return; }
                b.xMin = Mathf.Min(b.xMin, x); b.xMax = Mathf.Max(b.xMax, x);
                b.yMin = Mathf.Min(b.yMin, z); b.yMax = Mathf.Max(b.yMax, z);
            }
            void Autour(Vector3 p, float marge) { Inclure(p.x - marge, p.z - marge); Inclure(p.x + marge, p.z + marge); }

            foreach (var r in Object.FindObjectsByType<RepereCarte>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Autour(r.transform.position, margeReperes);
            foreach (var t in Object.FindObjectsByType<TerritoireClan>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                for (int i = 0; i < t.points.Count; i++) Autour(t.Monde(i), margeReperes);
            foreach (var a in Object.FindObjectsByType<MenuAgenceFox>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var z = a.ZoneCarte();
                Inclure(z.xMin, z.yMin);
                Inclure(z.xMax, z.yMax);
            }
            foreach (var t in Object.FindObjectsByType<TerrainAVendre>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                Autour(t.Centre, Mathf.Max(t.taille.x, t.taille.y) / 2f + MargeTerrains);
            if (zonesCachees)
            {
                foreach (var z in Object.FindObjectsByType<ZoneRanch>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    Autour(z.transform.position, Mathf.Max(z.Taille.x, z.Taille.y) / 2f + MargeTerrains);
            }
            else
                foreach (var z in ZoneRanch.Toutes) if (z) Autour(z.transform.position, Mathf.Max(z.Taille.x, z.Taille.y) / 2f + MargeTerrains);
            if (points != null) foreach (var p in points) Autour(p, margePoints);
            zone = b;
            return !premier;
        }

        // Les terrains Unity de la scène (quand il n'y a aucun lieu) ; faux : aucun.
        public static bool Terrains(out Rect zone)
        {
            zone = default;
            bool premier = true;
            foreach (var t in Terrain.activeTerrains)
            {
                var o = t.GetPosition();
                var r = new Rect(o.x, o.z, t.terrainData.size.x, t.terrainData.size.z);
                if (premier) { zone = r; premier = false; }
                else zone = Rect.MinMaxRect(Mathf.Min(zone.xMin, r.xMin), Mathf.Min(zone.yMin, r.yMin), Mathf.Max(zone.xMax, r.xMax), Mathf.Max(zone.yMax, r.yMax));
            }
            return !premier;
        }
    }
}
