using UnityEngine;

namespace Ranch
{
    // L'aperçu d'un objet qu'on va poser : une copie visuelle seule (formes et matériaux, sans collisions
    // ni comportement), qui suit le regard ou la souris. Le contour au sol (vert / rouge) reste à part.
    public class Fantome
    {
        GameObject racine;
        GameObject modele;

        // Montre l'aperçu de « source » à cette place (le reconstruit si l'objet change).
        public void Montrer(GameObject source, Vector3 position, Quaternion rotation)
        {
            if (!source) return;
            if (source != modele || !racine) Construire(source);
            racine.SetActive(true);
            racine.transform.SetPositionAndRotation(position, rotation);
        }

        public void Cacher()
        {
            if (racine) racine.SetActive(false);
        }

        void Construire(GameObject source)
        {
            if (racine) Object.Destroy(racine);
            modele = source;
            racine = Copier(source, null);
        }

        // Une copie de chaque forme visible de l'objet, placée comme dans l'objet (même s'il est caché, au stock). « pieces » : la liste des copies
        // (null : inutile ; Chantier les montre une à une).
        public static GameObject Copier(GameObject source, System.Collections.Generic.List<MeshRenderer> pieces)
        {
            var racine = new GameObject("Apercu");
            var origine = source.transform;
            // À l'échelle de l'objet (un grand coffre est agrandi : l'aperçu doit avoir la taille de ce qu'on posera).
            racine.transform.localScale = origine.lossyScale;
            // (les versions allégées, vues de loin, ne s'ajoutent pas à celle de près)
            var deLoin = new System.Collections.Generic.HashSet<Renderer>();
            foreach (var groupe in source.GetComponentsInChildren<LODGroup>(true))
            {
                var niveaux = groupe.GetLODs();
                for (int i = 1; i < niveaux.Length; i++) deLoin.UnionWith(niveaux[i].renderers);
                if (niveaux.Length > 0) deLoin.ExceptWith(niveaux[0].renderers);
            }
            foreach (var rendu in source.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (deLoin.Contains(rendu)) continue;
                if (!rendu.enabled || !Visible(rendu.transform, origine)) continue;
                var filtre = rendu.GetComponent<MeshFilter>();
                if (!filtre || !filtre.sharedMesh) continue;
                var piece = new GameObject(rendu.name);
                piece.layer = 2; // Ignore Raycast
                piece.transform.SetParent(racine.transform, false);
                piece.transform.localPosition = origine.InverseTransformPoint(rendu.transform.position);
                piece.transform.localRotation = Quaternion.Inverse(origine.rotation) * rendu.transform.rotation;
                Vector3 echelleRacine = origine.lossyScale, echelle = rendu.transform.lossyScale;
                piece.transform.localScale = new Vector3(echelle.x / echelleRacine.x, echelle.y / echelleRacine.y, echelle.z / echelleRacine.z);
                piece.AddComponent<MeshFilter>().sharedMesh = filtre.sharedMesh;
                var copie = piece.AddComponent<MeshRenderer>();
                copie.sharedMaterials = rendu.sharedMaterials;
                copie.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                pieces?.Add(copie);
            }
            return racine;
        }

        // Visible dans l'objet : aucun parent caché entre lui et la racine (la racine peut l'être, au stock).
        static bool Visible(Transform t, Transform origine)
        {
            for (; t && t != origine; t = t.parent)
                if (!t.gameObject.activeSelf) return false;
            return true;
        }
    }
}
