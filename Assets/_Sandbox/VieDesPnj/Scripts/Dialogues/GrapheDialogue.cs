using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Un dialogue dessiné dans l'éditeur visuel (« Ranch > Dialogues », 2026-11-09, demande de Benjamin : des cartes avec le
    // personnage qui parle, des choix reliés à la souris). C'est la SOURCE du dialogue : à chaque modification, l'éditeur réécrit le
    // fichier Yarn (Dialogues/<titre>.yarn) que le jeu joue (Yarn Spinner, moteur caché). On ne touche jamais au .yarn à la main.
    //   Début  : le point d'entrée (son titre = le nœud que le PNJ lance, DialoguePnj.noeud) ;
    //   Réplique : un personnage (sa fiche) dit un texte ; puis soit une suite, soit des choix du joueur (chacun relié à une carte) ;
    //   Si… : une ou plusieurs conditions (toutes vraies) → sortie Oui (suivante) ou Non (sinon) ;
    //   Faire… : une ou plusieurs actions, puis la suite ;
    //   Fin.
    // Les conditions et actions possibles = les fonctions marquées ConditionDialogue / ActionDialogue (EtiquettesDialogue.cs).
    // (Essayage : ancienne carte, devenue l'action « Ouvrir la cabine d'essayage » d'une carte Faire… ; changée à l'ouverture.)
    [CreateAssetMenu(menuName = "Ranch/PNJ/Dialogue", fileName = "Dialogue")]
    public class GrapheDialogue : ScriptableObject
    {
        public enum TypeCarte { Debut, Replique, Fin, Essayage, Si, Faire }

        [Serializable]
        public class Choix
        {
            public string texte = "…";
            public string suivante;   // id de la carte reliée (vide : la conversation s'arrête)
        }

        // Une ligne d'une carte Si… ou Faire… : la fonction (son nom Yarn) et ses réglages, dans l'ordre de ses paramètres.
        [Serializable]
        public class Ligne
        {
            public string fonction;
            public List<string> valeurs = new List<string>();
        }

        [Serializable]
        public class Carte
        {
            public string id;
            public TypeCarte type;
            public Vector2 position;
            [Tooltip("Qui parle (vide : le personnage du dialogue).")]
            public ProfilPnj qui;
            [TextArea] public string texte = "";
            [Tooltip("La réplique reste 2 s puis la suite vient seule (ex. « Au revoir ! »).")]
            public bool auto;
            public string suivante;   // sans choix : la carte suivante (Si… : la sortie Oui)
            public List<Choix> choix = new List<Choix>();
            public string sinon;      // Si… : la sortie Non
            public List<Ligne> lignes = new List<Ligne>();   // Si… : les conditions ; Faire… : les actions
        }

        [Tooltip("Le nom du dialogue : le nœud Yarn que le PNJ lance (DialoguePnj.noeud) et le nom du fichier .yarn.")]
        public string titre = "Dialogue";
        [Tooltip("Le personnage qui parle quand une carte n'en précise pas.")]
        public ProfilPnj personnage;
        public List<Carte> cartes = new List<Carte>();
        [SerializeField] int prochainId = 1;

        // Le nom du nœud Yarn (lettres, chiffres, _), le même que celui écrit par l'éditeur (ExportYarn.Titre).
        public string Titre
        {
            get
            {
                var sb = new System.Text.StringBuilder();
                foreach (char ch in (titre ?? "").Normalize(System.Text.NormalizationForm.FormD))
                {
                    if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(ch) == System.Globalization.UnicodeCategory.NonSpacingMark) continue;
                    sb.Append(char.IsLetterOrDigit(ch) && ch < 128 ? ch : '_');
                }
                var t = sb.ToString().Trim('_');
                return string.IsNullOrEmpty(t) ? "Dialogue" : char.IsDigit(t[0]) ? "D_" + t : t;
            }
        }

        public Carte Trouver(string id) => string.IsNullOrEmpty(id) ? null : cartes.Find(c => c.id == id);

        // Un identifiant de carte jamais employé dans ce dialogue (copier-coller).
        public string NouvelId() => "c" + prochainId++;

        public Carte Ajouter(TypeCarte type, Vector2 position)
        {
            var carte = new Carte { id = "c" + prochainId++, type = type, position = position };
            if (type == TypeCarte.Replique) carte.texte = "…";
            cartes.Add(carte);
            return carte;
        }

        // L'ancienne carte « Cabine d'essayage » devient une carte Faire… avec l'action « Ouvrir la cabine d'essayage ». Vrai si changé.
        public bool ConvertirAnciennesCartes()
        {
            bool change = false;
            foreach (var c in cartes)
            {
                if (c.type != TypeCarte.Essayage) continue;
                c.type = TypeCarte.Faire;
                c.lignes = new List<Ligne> { new Ligne { fonction = "essayage" } };
                change = true;
            }
            return change;
        }

        public Carte Debut
        {
            get
            {
                var d = cartes.Find(c => c.type == TypeCarte.Debut);
                return d ?? Ajouter(TypeCarte.Debut, new Vector2(40f, 200f));
            }
        }
    }
}
