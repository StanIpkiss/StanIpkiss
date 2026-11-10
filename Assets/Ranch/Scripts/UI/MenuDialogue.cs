using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Ranch
{
    // Une conversation avec un personnage : un rectangle en bas de l'écran, avec son nom, sa réplique et les réponses
    // du joueur (un clic, ou la touche de son numéro). Une réponse donne la réplique suivante du personnage puis
    // disparaît de la liste ; une réponse sans suite (« Au revoir ») referme la conversation, comme [E] ou Échap.
    public class MenuDialogue : MenuFlottant
    {
        const float Largeur = 720f;
        static readonly Color Or = new Color(1f, 0.82f, 0.4f);

        static MenuDialogue instance;

        TMP_Text nom, replique;
        RectTransform reponses;
        readonly List<(string texte, Func<string> suite)> choix = new List<(string, Func<string>)>();
        readonly List<Button> boutons = new List<Button>();

        // La scène reste nette : on voit à qui l'on parle.
        protected override bool Flouter => false;

        // « suite » : ce que le personnage répond à cette réponse (null : la conversation se termine).
        public static void Ouvrir(Mains mains, string qui, string texte, params (string texte, Func<string> suite)[] reponses)
        {
            var menu = Obtenir(ref instance);
            if (menu) menu.Montrer(mains, qui, texte, reponses);
        }

        // La conversation se referme d'elle-même dans « secondes » (2026-11-09, PNJ : « Au revoir ! » reste 2 s puis disparaît, le
        // joueur reprend la main) ; les réponses restantes disparaissent tout de suite. À appeler depuis la « suite » d'une réponse.
        public static void FermerDans(float secondes)
        {
            if (!instance) return;
            instance.fermetureDans = secondes;
            instance.choix.Clear();
            instance.RefaireReponses();
        }

        // Ferme la conversation tout de suite (une réponse qui ouvre autre chose : un menu, un essayage…).
        public static void FermerMaintenant()
        {
            if (instance && instance.EstOuvert) instance.Fermer();
        }

        float fermetureDans = -1f;

        // Pour un dialogue piloté par un autre système (Yarn Spinner, PNJ) : la réplique et les choix sont remplacés à chaque appel ;
        // un choix appelle quandChoisi(son numéro) sans rien fermer (c'est le pilote qui décide la suite). Sans choix : la réplique seule.
        public static void Afficher(Mains mains, string qui, string texte, string[] lesChoix, Action<int> quandChoisi)
        {
            var menu = Obtenir(ref instance);
            if (!menu) return;
            var liste = new (string, Func<string>)[lesChoix?.Length ?? 0];
            for (int i = 0; i < liste.Length; i++) liste[i] = (lesChoix[i], null);
            if (menu.EstOuvert)
            {
                menu.nom.text = Langue.T(qui);
                menu.replique.text = Langue.T(texte);
                menu.fermetureDans = -1f;
                menu.choix.Clear();
                menu.choix.AddRange(liste);
                menu.RefaireReponses();
            }
            else menu.Montrer(mains, qui, texte, liste);
            menu.choisiAilleurs = quandChoisi;
        }

        // La conversation est-elle à l'écran ? (fermée par [E] ou Échap : le pilote doit s'arrêter)
        public static bool Ouverte => instance && instance.EstOuvert;

        Action<int> choisiAilleurs;

        protected override void Construire(RectTransform racine)
        {
            FabriqueUI.Placer(Panneau, new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(Largeur, 0f));
            var pile = Panneau.gameObject.AddComponent<VerticalLayoutGroup>();
            pile.padding = new RectOffset(20, 20, 14, 16);
            pile.spacing = 6f;
            pile.childControlWidth = pile.childControlHeight = true;
            pile.childForceExpandWidth = true;
            pile.childForceExpandHeight = false;
            Panneau.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            nom = FabriqueUI.Texte(Panneau, "Nom", "", 20, TextAnchor.MiddleLeft, Or);
            nom.fontStyle = FontStyles.Bold;
            replique = FabriqueUI.Texte(Panneau, "Replique", "", 20, TextAnchor.UpperLeft, Color.white);

            reponses = FabriqueUI.Rect("Reponses", Panneau);
            var liste = reponses.gameObject.AddComponent<VerticalLayoutGroup>();
            liste.padding = new RectOffset(0, 0, 8, 0);
            liste.spacing = 4f;
            liste.childControlWidth = liste.childControlHeight = true;
            liste.childForceExpandWidth = true;
            liste.childForceExpandHeight = false;
        }

        void Montrer(Mains mains, string qui, string texte, (string, Func<string>)[] liste)
        {
            nom.text = Langue.T(qui);
            replique.text = Langue.T(texte);
            fermetureDans = -1f;
            choisiAilleurs = null;   // un dialogue ordinaire (Ouvrir) ; Afficher le remet juste après
            choix.Clear();
            choix.AddRange(liste);
            RefaireReponses();
            OuvrirPour(mains);
        }

        // Une ligne par réponse : son numéro, puis son texte ; elle s'éclaire sous la souris.
        void RefaireReponses()
        {
            foreach (var b in boutons) Destroy(b.gameObject);
            boutons.Clear();
            for (int i = 0; i < choix.Count; i++)
            {
                int index = i;
                var bouton = FabriqueUI.Bouton(reponses, $"Reponse{i + 1}", "", 18, Color.white);
                bouton.colors = new ColorBlock
                {
                    normalColor = new Color(1f, 1f, 1f, 0.07f),
                    highlightedColor = new Color(1f, 1f, 1f, 0.2f),
                    pressedColor = new Color(1f, 1f, 1f, 0.3f),
                    selectedColor = new Color(1f, 1f, 1f, 0.07f),
                    disabledColor = new Color(1f, 1f, 1f, 0.03f),
                    colorMultiplier = 1f,
                    fadeDuration = 0.08f,
                };
                bouton.gameObject.AddComponent<LayoutElement>().minHeight = 36f;
                var libelle = bouton.GetComponentInChildren<TMP_Text>();
                libelle.alignment = TextAlignmentOptions.Left;
                libelle.margin = new Vector4(12f, 0f, 12f, 0f);
                libelle.text = Langue.T($"<color=#FFD070>{i + 1}.</color>  {choix[i].texte}");
                bouton.onClick.AddListener(() => Choisir(index));
                boutons.Add(bouton);
            }
        }

        void Choisir(int index)
        {
            if (index < 0 || index >= choix.Count) return;
            if (choisiAilleurs != null) { choisiAilleurs(index); return; }   // piloté ailleurs (Yarn Spinner)
            var suite = choix[index].suite;
            if (suite == null)
            {
                Fermer();
                return;
            }
            replique.text = Langue.T(suite());
            choix.RemoveAt(index);
            RefaireReponses();
        }

        protected override bool Rafraichir()
        {
            if (fermetureDans >= 0f)
            {
                fermetureDans -= Time.unscaledDeltaTime;
                if (fermetureDans < 0f) return false;   // faux : MenuFlottant referme la conversation
            }
            var clavier = Keyboard.current;
            if (clavier == null) return true;
            for (int i = 0; i < choix.Count && i < 9; i++)
                if (clavier[Key.Digit1 + i].wasPressedThisFrame || clavier[Key.Numpad1 + i].wasPressedThisFrame)
                {
                    Choisir(i);
                    break;
                }
            return true;
        }
    }
}
