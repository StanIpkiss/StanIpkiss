using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Ranch
{
    // LES RÉTROVISEURS (2026-12-27, Benjamin : « les rétros gauche et droite et le rétroviseur central », « un truc propre »). Le modèle du pick-up a déjà les
    // trois coques, avec une vitre grise : on pose dessus l'image de ce qu'il y a derrière. Retroviseurs.De(vehicule) ; pour l'instant, le pick-up de la
    // livraison à protéger ; ensuite, tous ceux qui ont ce modèle.
    //  - En miroir : ce qui est à gauche derrière lui est à gauche dans le rétro.
    //  - Les images ne sont pas de vrais reflets : à cette taille, on n'y verrait que sa benne. Chacune est prise un peu en dehors, large, comme un rétro bombé.
    //  - AVEC UNE REMORQUE : les deux du dehors regardent le long d'elle (comme des rétros de remorquage) ; celui du milieu n'y verrait que sa paroi, il montre
    //    donc ce qu'il y a derrière elle (les vrais pick-up ont ça : une caméra à l'arrière de la remorque).
    //  - Une deuxième vue du monde coûte cher : un seul rétro par image, chacun 30 fois par seconde au plus, seulement ceux qu'il a sous les yeux, sans ombres.
    //    Personne au volant : tout est éteint, la vitre grise du modèle revient.
    // (après tout ce qui bouge le véhicule, la remorque et sa tête)
    [DefaultExecutionOrder(2000)]
    public class Retroviseurs : MonoBehaviour
    {
        const float ImagesParSeconde = 30f, Loin = 160f;   // Loin : m
        const float Devant = 0.002f;                       // m : la vitre, juste devant celle du modèle

        class Miroir
        {
            public string piece;            // l'objet du modèle qui le porte (la portière l'emmène quand elle s'ouvre)
            public Vector3 origine;         // l'origine de cet objet, dans le repère du modèle
            public Vector3[] coins;         // vus par le conducteur : bas gauche, haut gauche, haut droite, bas droite (repère du modèle)
            public int largeur, hauteur;
            public Vector3 place, placeRemorque;            // d'où la vue est prise (repère du modèle)
            public Vector2 angle, angleRemorque;            // vers la droite du véhicule, vers le bas (degrés)
            public float champ;                             // en hauteur (degrés)
            public bool derriereElle;                       // avec une remorque : la vue est prise à l'arrière de celle-ci
            public Renderer vitre;
            public RenderTexture image;
            public float prochaine;
        }

        readonly Miroir[] miroirs =
        {
            new Miroir { piece = "Door_L", origine = new Vector3(-0.825f, 0.7f, 0.8906f), largeur = 320, hauteur = 320,
                coins = new[] { new Vector3(-1.083f, 1.5964f, 0.7023f), new Vector3(-1.0811f, 1.7572f, 0.7023f), new Vector3(-0.9344f, 1.7572f, 0.776f), new Vector3(-0.9344f, 1.5964f, 0.776f) },
                place = new Vector3(-1.15f, 1.7f, 0.5f), angle = new Vector2(-9f, 3f), placeRemorque = new Vector3(-1.75f, 1.85f, 0.2f), angleRemorque = new Vector2(-8f, 3f), champ = 26f },
            new Miroir { piece = "Door_R", origine = new Vector3(0.825f, 0.7f, 0.8906f), largeur = 320, hauteur = 320,
                coins = new[] { new Vector3(0.9344f, 1.5964f, 0.776f), new Vector3(0.9344f, 1.7572f, 0.776f), new Vector3(1.0811f, 1.7572f, 0.7023f), new Vector3(1.083f, 1.5964f, 0.7023f) },
                place = new Vector3(1.15f, 1.7f, 0.5f), angle = new Vector2(9f, 3f), placeRemorque = new Vector3(1.75f, 1.85f, 0.2f), angleRemorque = new Vector2(8f, 3f), champ = 26f },
            new Miroir { piece = "Interior", origine = new Vector3(0f, -0.18f, 0f), largeur = 640, hauteur = 172,
                coins = new[] { new Vector3(-0.119f, 1.822f, 0.7355f), new Vector3(-0.114f, 1.884f, 0.7355f), new Vector3(0.114f, 1.884f, 0.7355f), new Vector3(0.119f, 1.822f, 0.7355f) },
                place = new Vector3(0f, 1.86f, -0.3f), angle = new Vector2(0f, 4f), angleRemorque = new Vector2(0f, 5f), champ = 16f, derriereElle = true }
        };

        VehiculeAMoteur vehicule;
        Transform modele;
        Camera vue;
        bool allumes;
        int dernier;
        Remorque mesuree;
        Vector3 arriere;   // de la remorque, dans son repère
        static readonly Plane[] plans = new Plane[6];

        public static Retroviseurs De(VehiculeAMoteur v)
        {
            if (v.TryGetComponent(out Retroviseurs deja)) return deja;
            var r = v.gameObject.AddComponent<Retroviseurs>();
            r.vehicule = v;
            r.Monter();
            return r;
        }

        void Monter()
        {
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            var morceaux = new Dictionary<string, Transform>();
            foreach (var t in vehicule.GetComponentsInChildren<Transform>(true)) if (!morceaux.ContainsKey(t.name)) morceaux[t.name] = t;
            foreach (var m in miroirs)
            {
                if (!shader || !morceaux.TryGetValue(m.piece, out var porteur)) continue;   // (un autre modèle : il garde ses vitres grises)
                modele = porteur.parent;
                m.image = new RenderTexture(m.largeur, m.hauteur, 24, RenderTextureFormat.DefaultHDR) { name = "Rétro " + m.piece, antiAliasing = 2 };
                var matiere = new Material(shader) { name = "Rétro " + m.piece, mainTexture = m.image };
                matiere.SetColor("_BaseColor", new Color(0.93f, 0.95f, 0.96f));   // (un verre, un peu plus sombre que dehors)
                var o = new GameObject("Rétro " + m.piece, typeof(MeshFilter), typeof(MeshRenderer));
                o.layer = porteur.gameObject.layer;
                o.transform.SetParent(porteur, false);
                o.GetComponent<MeshFilter>().sharedMesh = Vitre(m);
                m.vitre = o.GetComponent<MeshRenderer>();
                m.vitre.sharedMaterial = matiere;
                m.vitre.shadowCastingMode = ShadowCastingMode.Off;
                m.vitre.receiveShadows = false;
                m.vitre.enabled = false;
            }
        }

        // Un rectangle ; l'image est retournée, gauche et droite : c'est un miroir.
        static Mesh Vitre(Miroir m)
        {
            Vector3 n = Vector3.Cross(m.coins[1] - m.coins[0], m.coins[3] - m.coins[0]).normalized;
            var points = new Vector3[4];
            for (int i = 0; i < 4; i++) points[i] = m.coins[i] - m.origine + n * Devant;
            var maille = new Mesh { name = "Vitre du rétro" };
            maille.vertices = points;
            maille.uv = new[] { new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(0f, 0f) };
            maille.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            maille.RecalculateNormals();
            maille.RecalculateBounds();
            return maille;
        }

        void OnDestroy()
        {
            if (vue) Destroy(vue.gameObject);
            foreach (var m in miroirs)
            {
                if (m.image) { m.image.Release(); Destroy(m.image); }
                if (m.vitre) Destroy(m.vitre.sharedMaterial);
            }
        }

        void OnDisable() => Allumer(false);

        void Allumer(bool oui)
        {
            if (allumes == oui) return;
            allumes = oui;
            foreach (var m in miroirs) if (m.vitre) { m.vitre.enabled = false; m.prochaine = 0f; }   // (montrée dès sa première image)
            if (vue) vue.enabled = false;
            if (!oui) return;
            var principale = Camera.main;
            if (!vue)
            {
                vue = new GameObject("Vue des rétroviseurs").AddComponent<Camera>();
                vue.enabled = false;
            }
            if (principale) vue.CopyFrom(principale);
            var donnees = vue.GetUniversalAdditionalCameraData();
            donnees.renderPostProcessing = false;   // (la vitre passe déjà par ceux de l'écran)
            donnees.renderShadows = false;
            donnees.requiresDepthTexture = donnees.requiresColorTexture = false;
            vue.rect = new Rect(0f, 0f, 1f, 1f);
            vue.nearClipPlane = 0.1f;
            vue.farClipPlane = Loin;
            vue.depth = -60f;
            vue.enabled = false;
        }

        void LateUpdate()
        {
            var oeil = Camera.main;
            bool voulu = modele && oeil && vehicule.EstConduite;
            Allumer(voulu);
            if (!voulu) return;
            vue.enabled = false;
            if (Time.timeScale <= 0f) return;
            GeometryUtility.CalculateFrustumPlanes(oeil, plans);
            for (int i = 1; i <= miroirs.Length; i++)
            {
                int k = (dernier + i) % miroirs.Length;
                var m = miroirs[k];
                if (!m.vitre || Time.unscaledTime < m.prochaine || !GeometryUtility.TestPlanesAABB(plans, m.vitre.bounds)) continue;
                m.prochaine = Time.unscaledTime + 1f / ImagesParSeconde;
                dernier = k;
                Viser(m);
                vue.enabled = true;
                m.vitre.enabled = true;
                break;
            }
        }

        void Viser(Miroir m)
        {
            var r = vehicule.RemorqueTiree;
            Transform repere = modele;
            Vector3 place = r ? m.placeRemorque : m.place;
            Vector2 angle = r ? m.angleRemorque : m.angle;
            if (r && m.derriereElle)
            {
                if (r != mesuree) Mesurer(r);
                repere = r.transform;
                place = arriere;
            }
            vue.targetTexture = m.image;
            vue.fieldOfView = m.champ;
            vue.aspect = m.largeur / (float)m.hauteur;
            // (dos à la route : sa droite est la gauche du véhicule)
            vue.transform.SetPositionAndRotation(repere.TransformPoint(place), repere.rotation * Quaternion.Euler(angle.y, 180f - angle.x, 0f));
        }

        // Le haut de son arrière, mesuré une fois ; sans les bêtes qu'elle transporte.
        void Mesurer(Remorque r)
        {
            mesuree = r;
            float fond = 0f, haut = 1.5f;
            foreach (var rendu in r.GetComponentsInChildren<MeshRenderer>())
            {
                if (!rendu.enabled || rendu.GetComponentInParent<Animal>()) continue;
                var b = rendu.localBounds;
                for (int i = 0; i < 8; i++)
                {
                    var coin = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
                    coin = r.transform.InverseTransformPoint(rendu.transform.TransformPoint(coin));
                    fond = Mathf.Min(fond, coin.z);
                    haut = Mathf.Max(haut, coin.y);
                }
            }
            arriere = new Vector3(0f, haut - 0.4f, fond - 0.15f);
        }
    }
}
