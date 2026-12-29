using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Les photos du PC (PageLivraison) : le visage de ses hommes. Chacun est posé un instant très haut au-dessus de la carte, photographié, puis enlevé.
    // On garde aussi la DOUBLURE de chaque homme (CopieVisuelle, habillé) : c'est elle qu'on voit, assise dans sa voiture, dans la vue 3D
    // (SceneConvoi). Pendant l'écran noir du début ; un nouveau : à l'arrivée au ranch.
    public static class PhotosHommes
    {
        const int Taille = 192;
        static GameObject studio;
        static Transform reserve;
        static readonly Vector3 Studio = new Vector3(0f, 400f, 0f);
        static readonly Color Fond = new Color(0.78f, 0.7f, 0.58f);

        // La doublure n'est plus dans la vue.
        public static void Ranger(Transform doublure)
        {
            if (!reserve)
            {
                reserve = new GameObject("Doublures de ses hommes").transform;
                reserve.gameObject.SetActive(false);
            }
            doublure.SetParent(reserve, false);
        }

        public static IEnumerator Prendre(GuetHill modele, IReadOnlyList<EquipeLivraison.Homme> hommes)
        {
            var liste = new List<EquipeLivraison.Homme>();
            foreach (var h in hommes) if (!h.photo || !h.doublure) liste.Add(h);
            if (liste.Count == 0) yield break;

            if (studio) Object.Destroy(studio);   // (une prise coupée par « Recommencer »)
            studio = new GameObject("Photos pour le PC");
            studio.transform.position = Studio;
            var camera = new GameObject("Camera").AddComponent<Camera>();
            camera.transform.SetParent(studio.transform, false);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.cullingMask = 1 << PortraitCheval.Couche;
            camera.nearClipPlane = 0.05f;
            camera.depth = -10f;
            var lampe = new GameObject("Lampe").AddComponent<Light>();
            lampe.transform.SetParent(studio.transform, false);
            lampe.type = LightType.Point;

            var cible = Cible(camera);
            camera.backgroundColor = Fond;
            camera.fieldOfView = 22f;
            camera.farClipPlane = 6f;
            lampe.transform.localPosition = new Vector3(0.8f, 2.6f, 2f);
            lampe.range = 6f;
            lampe.intensity = 2f;
            foreach (var h in liste)
            {
                var coulisse = new GameObject("Coulisse");
                coulisse.SetActive(false);
                coulisse.transform.SetParent(studio.transform, false);
                var corps = Object.Instantiate(modele.Hommes[1], coulisse.transform);
                corps.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                // rien ne vit : ni marche, ni combat, ni chute
                foreach (var b in corps.GetComponentsInChildren<MonoBehaviour>(true)) if (b && !(b is ApparencePnj) && !(b is MorphologiePnj)) b.enabled = false;
                foreach (var c in corps.GetComponentsInChildren<Collider>(true)) c.enabled = false;
                corps.gameObject.SetActive(true);
                coulisse.SetActive(true);
                var apparence = corps.GetComponentInChildren<ApparencePnj>();
                h.Habiller(apparence);
                yield return null;
                Transform tete = null;
                foreach (var t in corps.GetComponentsInChildren<Transform>(true))
                {
                    t.gameObject.layer = PortraitCheval.Couche;
                    if (t.name == "head") tete = t;
                }
                yield return null;
                Vector3 centre = tete ? tete.position + Vector3.up * 0.09f : corps.transform.position + Vector3.up * 1.65f;
                camera.transform.position = centre + (corps.transform.forward + corps.transform.right * 0.25f + Vector3.up * 0.05f).normalized * 1.05f;
                camera.transform.LookAt(centre);
                yield return null;
                yield return new WaitForEndOfFrame();
                h.photo = Lire(cible, h.nom);
                if (h.doublure) Object.Destroy(h.doublure.gameObject);
                h.doublure = CopieVisuelle.De(corps.transform, studio.transform);
                h.doublure.name = h.nom;
                h.doublure.gameObject.AddComponent<FormesASoi>().Prendre();
                Ranger(h.doublure);
                Object.Destroy(coulisse);
            }
            Finir(camera, cible);
            Object.Destroy(studio);
        }

        static RenderTexture Cible(Camera camera)
        {
            var cible = new RenderTexture(Taille, Taille, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            camera.targetTexture = cible;
            return cible;
        }

        static void Finir(Camera camera, RenderTexture cible)
        {
            camera.targetTexture = null;
            cible.Release();
            Object.Destroy(cible);
        }

        static Sprite Lire(RenderTexture cible, string nom)
        {
            int l = cible.width, h = cible.height;
            var avant = RenderTexture.active;
            RenderTexture.active = cible;
            var t = new Texture2D(l, h, TextureFormat.RGBA32, false) { name = "Photo de " + nom, wrapMode = TextureWrapMode.Clamp };
            t.ReadPixels(new Rect(0f, 0f, l, h), 0, 0, false);
            RenderTexture.active = avant;
            var pixels = t.GetPixels32();
            float rayon = l / 2f;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < l; x++)
                {
                    float d = new Vector2(x + 0.5f - rayon, y + 0.5f - rayon).magnitude;
                    pixels[y * l + x].a = (byte)(255f * Mathf.Clamp01(rayon - d));
                }
            t.SetPixels32(pixels);
            t.Apply();
            return Sprite.Create(t, new Rect(0f, 0f, l, h), new Vector2(0.5f, 0.5f), 100f);
        }
    }

    // Les formes d'un PNJ habillé (ApparencePnj) sont détruites avec lui : la doublure garde les siennes (2026-12-28 : les hommes étaient invisibles sur le PC).
    public class FormesASoi : MonoBehaviour
    {
        readonly List<Mesh> formes = new List<Mesh>();

        public void Prendre()
        {
            foreach (var peau in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (!peau.sharedMesh) continue;
                peau.sharedMesh = Instantiate(peau.sharedMesh);
                formes.Add(peau.sharedMesh);
            }
        }

        void OnDestroy() { foreach (var f in formes) if (f) Destroy(f); }
    }
}
