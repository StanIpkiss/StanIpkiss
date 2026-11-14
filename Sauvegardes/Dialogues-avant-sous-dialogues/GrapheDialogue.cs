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
        // Retour (2026-11-13, Benjamin) : revient à la réplique à choix d'avant (toujours à la FIN : enum sérialisé).
        // Selon (2026-11-13) : une sortie par situation (SelonDialogue) ; ses sorties sont dans « choix » (texte = valeur du cas).
        // Relais (2026-11-13, Benjamin : « bouger les fils à la Unreal ») : un point par où passe un fil, sans effet (l'export va droit à
        // la carte d'après).
        public enum TypeCarte { Debut, Replique, Fin, Essayage, Si, Faire, Retour, Selon, Relais }

        // La vraie carte au bout d'un lien : les relais sont traversés (une boucle de relais : rien).
        public Carte Destination(string id)
        {
            var c = Trouver(id);
            for (int i = 0; c != null && c.type == TypeCarte.Relais && i < 64; i++) c = Trouver(c.suivante);
            return c != null && c.type == TypeCarte.Relais ? null : c;
        }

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
            // ANCIEN « 2 s puis la suite » (retiré le 2026-11-13, Benjamin) : gardé seulement pour être converti en durée 2 s
            // (ConvertirAnciennesCartes).
            [HideInInspector] public bool auto;
            // (2026-11-13, Benjamin) 0 = aucune : le temps de base. Sinon : la réplique reste seule ce nombre de secondes, puis les choix
            // (s'il y en a) ou la suite, même chez un commerçant.
            [Tooltip("Durée (s) de la réplique seule à l'écran, avant les choix ou la suite. 0 : le temps de base.")]
            [Min(0f)] public float duree;
            public string selon;      // Selon… : la fonction Yarn de la situation (etat_dette…)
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
        [Tooltip("Le projet Yarn qui le joue (posé tout seul par l'éditeur) : un PNJ peut parler sans qu'on le règle sur lui.")]
        public Yarn.Unity.YarnProject projet;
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
                // l'ancien « 2 s puis la suite » devient une durée de 2 s (2026-11-13)
                if (c.auto)
                {
                    if (c.duree <= 0f) c.duree = 2f;
                    c.auto = false;
                    change = true;
                }
                // « Ouvrir son menu de vente des bêtes » (vente) et « Ouvrir sa boutique » (boutique) ne font plus qu'une action
                // (2026-11-11, Benjamin : « juste ouvrir sa boutique ») : celle du PNJ, quel qu'il soit
                if (c.type == TypeCarte.Faire && c.lignes != null)
                    foreach (var l in c.lignes)
                        if (l.fonction == "vente") { l.fonction = "boutique"; change = true; }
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
