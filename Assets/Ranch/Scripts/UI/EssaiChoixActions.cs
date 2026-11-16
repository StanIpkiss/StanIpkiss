using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Ranch
{
    // L'essai du CHOIX DES ACTIONS (scène « Ranch > Essais > Scène d'essai du choix des actions », 2026-11-14) : la souris tourne la vue ;
    // seul le CUBE en face (« Objet visé (essai) ») a des actions (Benjamin : « prendre le cas du cube ; là je peux appuyer n'importe où »).
    // En le visant : [E] ouvre la colonne, molette = choisir, 2e [E] = valider (la Console dit laquelle) ; « Retour » ou Échap = refermer ;
    // regarder ailleurs = la colonne disparaît. [1] trois actions (un véhicule), [2] cinq dont une grisée (un PNJ), [3] deux (une remorque).
    public class EssaiChoixActions : MonoBehaviour
    {
        static readonly string[][] Listes =
        {
            new[] { "Monter dans la voiture citerne", "Remplir la cuve", "Vider dans l'abreuvoir" },
            new[] { "Parler à Walt", "Lui vendre Gaston", "Montrer le lasso", "Demander du travail", "Le menacer" },
            new[] { "Accrocher la remorque", "Faire monter Gaston" },
        };
        static readonly bool[][] Possibles =
        {
            new[] { true, true, true },
            new[] { true, false, true, true, true },
            new[] { true, true },
        };

        [Tooltip("Les réglages du jeu (relié par la scène d'essai) : sans eux, les sons de l'interface sont muets.")]
        [SerializeField] ReglagesRanch reglages;
        [Tooltip("L'objet qui a des actions (vide : celui nommé « Objet visé (essai) »).")]
        [SerializeField] Collider cible;
        [Tooltip("Degrés par pixel de souris.")]
        [SerializeField] float sensibilite = 0.12f;
        [Tooltip("Jusqu'où on peut viser (m).")]
        [SerializeField] float portee = 8f;

        int liste;
        Camera vue;
        float lacet, tangage;

        void Start()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            vue = Camera.main;
            if (vue)
            {
                var e = vue.transform.eulerAngles;
                lacet = e.y;
                tangage = Mathf.DeltaAngle(0f, e.x);
            }
            if (!cible)
            {
                var objet = GameObject.Find("Objet visé (essai)");
                if (objet) cible = objet.GetComponent<Collider>();
            }
            Viseur();
        }

        void Update()
        {
            var clavier = Keyboard.current;
            var souris = Mouse.current;
            if (clavier != null)
            {
                if (clavier.digit1Key.wasPressedThisFrame) liste = 0;
                if (clavier.digit2Key.wasPressedThisFrame) liste = 1;
                if (clavier.digit3Key.wasPressedThisFrame) liste = 2;
            }

            // la vue suit la souris
            if (vue && souris != null)
            {
                var d = souris.delta.ReadValue() * sensibilite;
                lacet += d.x;
                tangage = Mathf.Clamp(tangage - d.y, -80f, 80f);
                vue.transform.rotation = Quaternion.Euler(tangage, lacet, 0f);
            }

            // vise-t-il le cube ? oui : ses actions sont là (E les ouvrira) ; non : la colonne disparaît
            bool surLeCube = vue && cible && Physics.Raycast(vue.transform.position, vue.transform.forward, out var impact, portee) && impact.collider == cible;
            if (surLeCube) ChoixActions.Montrer(Listes[liste], Possibles[liste]);
            else ChoixActions.Cacher();

            // la molette : vers le haut = la précédente, vers le bas = la suivante
            if (souris != null)
            {
                float molette = souris.scroll.ReadValue().y;
                if (molette > 0.01f) ChoixActions.Defiler(-1);
                else if (molette < -0.01f) ChoixActions.Defiler(1);
            }
            // [E] ouvre la colonne (sur le cube seulement) ; un 2e [E] fait l'action choisie (ou « Retour ») ; Échap la referme
            if (clavier != null && clavier.eKey.wasPressedThisFrame)
            {
                if (!ChoixActions.Visible) ChoixActions.Ouvrir();
                else
                {
                    int choix = ChoixActions.Choisi;
                    bool retour = ChoixActions.SurRetour;
                    bool fait = ChoixActions.Valider();
                    Debug.Log(retour ? "[Choix des actions] retour" : $"[Choix des actions] {(fait ? "fait" : "impossible")} : {Listes[liste][choix]}");
                }
            }
            if (clavier != null && clavier.escapeKey.wasPressedThisFrame) ChoixActions.Fermer();
        }

        // Le viseur du jeu, au centre : un point blanc dans un petit cercle.
        static void Viseur()
        {
            var o = new GameObject("Viseur (essai)", typeof(Canvas), typeof(CanvasScaler));
            var canvas = o.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 40;
            var mise = o.GetComponent<CanvasScaler>();
            mise.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            mise.referenceResolution = new Vector2(1920f, 1080f);
            mise.matchWidthOrHeight = 0.5f;
            var cercle = StyleRanch.Filet(o.transform, "Cercle", new Color(1f, 1f, 1f, 0.85f), 1f);
            var rc = cercle.rectTransform;
            rc.anchorMin = rc.anchorMax = rc.pivot = new Vector2(0.5f, 0.5f);
            rc.sizeDelta = new Vector2(22f, 22f);
            var point = FabriqueUI.Panneau(o.transform, "Point", Color.white);
            point.sprite = IconesDessinees.Cercle();
            var rp = point.rectTransform;
            rp.anchorMin = rp.anchorMax = rp.pivot = new Vector2(0.5f, 0.5f);
            rp.sizeDelta = new Vector2(5f, 5f);
        }
    }
}
