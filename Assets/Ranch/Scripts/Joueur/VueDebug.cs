#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine;
using UnityEngine.InputSystem;

namespace Ranch
{
    // Une vue à la troisième personne, POUR LE DÉBOGAGE seulement (éditeur et builds de développement : le code n'existe pas dans le jeu final).
    // [F3] l'allume et l'éteint. La caméra se place derrière ce qu'on suit, dans le sens où le joueur regarde : en tournant la souris,
    // on fait le tour (du cheval qu'on monte, sinon du cheval le plus proche à moins de 15 m, sinon du joueur). Molette : s'éloigner / se
    // rapprocher. La caméra du joueur continue de tourner et le jeu de tourner normalement : seul ce qu'on voit change. Elle ne passe pas à
    // travers le décor (elle se rapproche). Se met en place toute seule au lancement de chaque partie : rien à poser dans les scènes.
    [DefaultExecutionOrder(1000)]
    public class VueDebug : MonoBehaviour
    {
        const float DistanceMin = 1.5f, DistanceMax = 25f;
        const float DistanceChevaux = 15f;

        Camera vueDebug;
        bool active;
        float distance = 5f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Creer()
        {
            if (FindAnyObjectByType<VueDebug>()) return;
            var objet = new GameObject("VueDebug (F3)");
            objet.AddComponent<VueDebug>();
            DontDestroyOnLoad(objet);
        }

        void Update()
        {
            var clavier = Keyboard.current;
            if (clavier != null && clavier.f3Key.wasPressedThisFrame) Basculer();
            if (active && Mouse.current != null)
            {
                float molette = Mouse.current.scroll.ReadValue().y;
                if (molette != 0f) distance = Mathf.Clamp(distance * Mathf.Exp(-molette * 0.002f), DistanceMin, DistanceMax);
            }
        }

        void Basculer()
        {
            active = !active;
            if (active)
            {
                if (!vueDebug)
                {
                    var objet = new GameObject("Camera debug");
                    objet.transform.SetParent(transform, false);
                    vueDebug = objet.AddComponent<Camera>();
                }
                var principale = Camera.main;
                if (principale) vueDebug.CopyFrom(principale);
                vueDebug.depth = (principale ? principale.depth : 0f) + 10f;
                vueDebug.targetTexture = null;
                vueDebug.rect = new Rect(0f, 0f, 1f, 1f);
            }
            if (vueDebug) vueDebug.gameObject.SetActive(active);
        }

        void LateUpdate()
        {
            if (!active || !vueDebug) return;
            var principale = Camera.main;
            var joueur = Joueur.Actuel;
            Transform regard = principale ? principale.transform : joueur ? joueur.transform : null;
            Transform suivi = Suivi(joueur);
            if (!regard || !suivi) return;

            Vector3 foyer = suivi.position + Vector3.up * (suivi.GetComponent<Cheval>() ? 1.4f : 1.0f);
            Vector3 voulue = foyer - regard.forward * distance;
            // Le décor : si quelque chose se met entre le foyer et la caméra, elle se rapproche.
            Vector3 versCamera = voulue - foyer;
            if (Physics.SphereCast(foyer, 0.2f, versCamera.normalized, out var impact, versCamera.magnitude, ~0, QueryTriggerInteraction.Ignore))
                voulue = foyer + versCamera.normalized * Mathf.Max(0.3f, impact.distance);
            vueDebug.transform.position = voulue;
            vueDebug.transform.rotation = Quaternion.LookRotation(foyer - voulue, Vector3.up);
        }

        // Le cheval monté ; sinon le plus proche à moins de 15 m ; sinon le joueur.
        static Transform Suivi(Joueur joueur)
        {
            Cheval proche = null;
            float meilleure = DistanceChevaux;
            foreach (var cheval in Cheval.Tous)
            {
                if (!cheval) continue;
                if (cheval.EnSelle) return cheval.transform;
                if (!joueur) continue;
                float d = Vector3.Distance(cheval.transform.position, joueur.transform.position);
                if (d < meilleure) { meilleure = d; proche = cheval; }
            }
            return proche ? proche.transform : joueur ? joueur.transform : null;
        }
    }
}
#endif
