using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Ranch
{
    // LA CAMÉRA ET LE RADAR DE RECUL (2026-12-17, Benjamin : « on ne voit rien quand on recule, pourquoi pas mettre un radar de recul avec une
    // caméra »). Le joueur passe en marche arrière au volant d'un véhicule à moteur : l'image de l'arrière (de la remorque si elle est
    // accrochée) apparaît en bas de l'écran ; il repart en avant ou descend : elle disparaît.
    //  - En miroir, comme dans une vraie voiture : ce qui est à droite sur l'image est du côté droit du volant.
    //  - Les lignes au sol : la largeur de l'arrière, et 1 m (rouge), 3 m (orange), 6 m (vert).
    //  - Le radar : des bips de plus en plus rapprochés et des barres qui s'allument. Devant un quai, il mesure la distance du QUAI ; à quai,
    //    le cadre passe au vert et deux notes sonnent : on peut s'arrêter.
    // Créé tout seul par VehiculeAMoteur (cameraDeRecul, volumeRadar : sur son prefab). Les bips restent dans la cabine : aucune bête n'en a peur.
    public class CameraRecul : MonoBehaviour
    {
        const float Portee = 8f, PresDuBut = 0.6f;       // le radar (m)
        const float Largeur = 560f, Hauteur = 300f, Bas = 34f;
        const int Barres = 8;
        const float ImagesParSeconde = 30f;

        static CameraRecul instance;
        static readonly RaycastHit[] touches = new RaycastHit[32];

        static readonly Color Vert = new Color(0.3f, 0.9f, 0.35f), Orange = new Color(1f, 0.65f, 0.15f), Rouge = new Color(1f, 0.22f, 0.16f);
        static readonly Color Cadre = new Color(0.06f, 0.06f, 0.07f, 0.96f), Eteinte = new Color(1f, 1f, 1f, 0.14f);

        VehiculeAMoteur vehicule;
        Remorque remorque;
        Camera vue;
        RenderTexture image;
        Canvas canvas;
        Image cadre;
        LignesRecul lignes;
        readonly List<Image> barres = new List<Image>();
        AudioSource son;
        AudioClip bip, aQuaiSon;
        float prochaineImage, prochainBip, prochainRadar, distance;
        bool aQuai;

        // À appeler chaque image par le véhicule que le joueur conduit.
        public static void Suivre(VehiculeAMoteur v, bool arriere, float volume)
        {
            if (arriere)
            {
                if (!instance) instance = new GameObject("Caméra de recul").AddComponent<CameraRecul>();
                if (instance.vehicule != v || !instance.canvas.enabled) instance.Allumer(v);
                instance.son.volume = volume;
            }
            else if (instance && instance.vehicule == v) instance.Eteindre();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() => instance = null;

        void Awake()
        {
            image = new RenderTexture(640, 344, 24) { name = "Caméra de recul" };
            vue = new GameObject("Vue arrière").AddComponent<Camera>();
            vue.transform.SetParent(transform, false);
            vue.enabled = false;

            var o = new GameObject("Écran", typeof(Canvas), typeof(CanvasScaler));
            o.transform.SetParent(transform, false);
            canvas = o.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 30;   // (sous les menus et les jauges)
            canvas.enabled = false;
            var mise = o.GetComponent<CanvasScaler>();
            mise.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            mise.referenceResolution = new Vector2(1920f, 1080f);
            mise.matchWidthOrHeight = 0.5f;

            cadre = StyleRanch.Arrondi(o.transform, "Cadre", Cadre, 2f);
            FabriqueUI.Placer(cadre.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, Bas), new Vector2(Largeur + 16f, Hauteur + 34f));
            cadre.raycastTarget = false;

            var ecran = FabriqueUI.Rect("Image", cadre.transform);
            FabriqueUI.Placer(ecran, new Vector2(0.5f, 1f), new Vector2(0f, -8f), new Vector2(Largeur, Hauteur));
            ecran.gameObject.AddComponent<RectMask2D>();
            var brute = new GameObject("Vue", typeof(RectTransform)).AddComponent<RawImage>();
            brute.transform.SetParent(ecran, false);
            FabriqueUI.Etirer(brute.rectTransform);
            brute.texture = image;
            brute.uvRect = new Rect(1f, 0f, -1f, 1f);   // en miroir
            brute.raycastTarget = false;
            lignes = new GameObject("Lignes", typeof(RectTransform)).AddComponent<LignesRecul>();
            lignes.transform.SetParent(ecran, false);
            FabriqueUI.Etirer(lignes.rectTransform);
            lignes.raycastTarget = false;

            // les barres du radar, sous l'image : elles s'allument à mesure qu'on approche
            float pas = Largeur / Barres;
            for (int i = 0; i < Barres; i++)
            {
                var b = FabriqueUI.Panneau(cadre.transform, "Barre", Eteinte);
                FabriqueUI.Placer(b.rectTransform, new Vector2(0.5f, 0f), new Vector2((i - (Barres - 1) / 2f) * pas, 9f), new Vector2(pas - 6f, 8f));
                b.raycastTarget = false;
                barres.Add(b);
            }

            son = gameObject.AddComponent<AudioSource>();
            son.playOnAwake = false;
            son.spatialBlend = 0f;
            bip = Note("Bip de recul", 0.07f, 1150f, 1150f);
            aQuaiSon = Note("À quai", 0.36f, 780f, 1170f);
        }

        void OnDestroy()
        {
            if (image) image.Release();
        }

        // Deux moitiés, deux notes ; le début et la fin de chacune en douceur.
        static AudioClip Note(string nom, float duree, float un, float deux)
        {
            const int f = 44100;
            int n = (int)(duree * f), moitie = n / 2;
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                bool meme = un == deux;
                int debut = meme || i < moitie ? 0 : moitie, long1 = meme ? n : moitie;
                float bord = Mathf.Min(i - debut, long1 - (i - debut)) / (0.008f * f);
                d[i] = 0.6f * Mathf.Clamp01(bord) * Mathf.Sin(2f * Mathf.PI * (i < moitie ? un : deux) * i / f);
            }
            var clip = AudioClip.Create(nom, n, 1, f, false);
            clip.SetData(d, 0);
            return clip;
        }

        // ───── Allumer, éteindre ─────

        void Allumer(VehiculeAMoteur v)
        {
            vehicule = v;
            remorque = v.GetComponentInChildren<Remorque>();
            var principale = Camera.main;
            if (principale)
            {
                vue.CopyFrom(principale);
                var donnees = vue.GetUniversalAdditionalCameraData();
                donnees.renderPostProcessing = false;
                donnees.renderShadows = false;
                donnees.requiresDepthTexture = donnees.requiresColorTexture = false;
            }
            vue.targetTexture = image;
            vue.rect = new Rect(0f, 0f, 1f, 1f);
            vue.nearClipPlane = 0.05f;
            vue.farClipPlane = 90f;
            vue.fieldOfView = 78f;
            vue.aspect = Largeur / Hauteur;
            vue.depth = -50f;
            vue.enabled = false;
            aQuai = false;
            prochaineImage = prochainRadar = 0f;
            distance = float.MaxValue;
            canvas.enabled = true;
            CalerArriere();
            Placer();
        }

        void Eteindre()
        {
            canvas.enabled = false;
            vue.enabled = false;
        }

        // ───── L'arrière ─────

        Transform porteur;
        Vector3 arriere;      // le bord arrière, au milieu, au niveau du sol (repère du porteur)
        float demi, hauteurVue;

        // Le van, le camion : sa porte ; sinon l'arrière de ce qui se voit (mesuré une fois, à l'allumage).
        void CalerArriere()
        {
            porteur = remorque ? remorque.transform : vehicule.transform;
            float sol = porteur.InverseTransformPoint(vehicule.transform.position).y;
            var boite = new Bounds();
            bool vide = true;
            foreach (var r in porteur.GetComponentsInChildren<MeshRenderer>())
            {
                if (!r.enabled || r.GetComponentInParent<Animal>()) continue;
                var b = r.localBounds;
                for (int i = 0; i < 8; i++)
                {
                    var coin = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
                    coin = porteur.InverseTransformPoint(r.transform.TransformPoint(coin));
                    if (vide) { boite = new Bounds(coin, Vector3.zero); vide = false; }
                    else boite.Encapsulate(coin);
                }
            }
            demi = Mathf.Clamp(boite.extents.x, 0.8f, 1.4f);
            float z = remorque && remorque.EstUnVan ? porteur.InverseTransformPoint(remorque.PointArriere).z : boite.min.z;
            arriere = new Vector3(0f, sol, z);
            hauteurVue = Mathf.Clamp(boite.max.y - sol - 0.3f, 1.1f, 2.4f);
        }

        void Placer()
        {
            Vector3 p = porteur.TransformPoint(arriere + new Vector3(0f, hauteurVue, -0.2f));
            vue.transform.SetPositionAndRotation(p, porteur.rotation * Quaternion.Euler(0f, 180f, 0f) * Quaternion.Euler(36f, 0f, 0f));
        }

        // ───── Chaque image ─────

        void LateUpdate()
        {
            if (!canvas.enabled) return;
            if (!vehicule || !vehicule.EstConduite) { Eteindre(); return; }
            bool cache = InterfaceJeu.EstMasquee || Time.timeScale <= 0f;
            cadre.gameObject.SetActive(!cache);
            if (cache) { vue.enabled = false; return; }
            Placer();
            // (30 images par seconde suffisent : une 2e vue du monde coûte cher)
            vue.enabled = Time.unscaledTime >= prochaineImage;
            if (vue.enabled) prochaineImage = Time.unscaledTime + 1f / ImagesParSeconde;
            lignes.Tracer(vue, porteur, arriere, demi);
            if (Time.time >= prochainRadar)
            {
                prochainRadar = Time.time + 0.08f;
                Mesurer();
            }
            Biper();
        }

        void Mesurer()
        {
            bool avant = aQuai;
            float d = Obstacle();
            aQuai = false;
            // un quai devant l'arrière : c'est lui qu'on vise (sauf si quelque chose est encore plus près)
            if (remorque && QuaiLivraison.Vise(remorque, out float q, out bool y)) { d = y ? q : Mathf.Min(d, q); aQuai = y; }
            distance = d;
            if (aQuai && !avant) son.PlayOneShot(aQuaiSon);

            float part = aQuai ? 1f : distance > Portee ? 0f : 1f - Mathf.Clamp01((distance - PresDuBut) / (Portee - PresDuBut));
            int allumees = part <= 0f ? 0 : Mathf.Clamp(Mathf.CeilToInt(part * Barres), 1, Barres);
            for (int i = 0; i < Barres; i++)
                barres[i].color = i >= allumees ? Eteinte : aQuai ? Vert : i < Barres * 0.4f ? Vert : i < Barres * 0.75f ? Orange : Rouge;
            cadre.color = aQuai ? new Color(0.14f, 0.5f, 0.2f, 0.98f) : Cadre;
        }

        // Le plus proche obstacle derrière (m), à hauteur de pare-chocs ; ni le véhicule, ni sa remorque, ni ce qu'elle transporte, ni le sol.
        float Obstacle()
        {
            Vector3 derriere = -porteur.forward, p = porteur.TransformPoint(arriere + Vector3.up * 0.85f);
            int n = Physics.BoxCastNonAlloc(p + porteur.forward * 0.3f, new Vector3(demi, 0.4f, 0.05f), derriere, touches, porteur.rotation, Portee + 0.3f, ~0, QueryTriggerInteraction.Ignore);
            float plusPres = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                var t = touches[i];
                if (t.collider.transform.IsChildOf(vehicule.transform) || t.normal.y > 0.7f) continue;
                if (Joueur.Actuel && t.collider.transform.IsChildOf(Joueur.Actuel.transform)) continue;
                plusPres = Mathf.Min(plusPres, Mathf.Max(0f, t.distance - 0.3f));
            }
            return plusPres;
        }

        void Biper()
        {
            // à l'arrêt, il se tait
            if (aQuai || distance > Portee || Mathf.Abs(vehicule.Vitesse) < 0.05f || Time.time < prochainBip) return;
            son.PlayOneShot(bip);
            prochainBip = Time.time + Mathf.Lerp(0.11f, 0.9f, Mathf.Clamp01((distance - PresDuBut) / (Portee - PresDuBut)));
        }
    }
}
