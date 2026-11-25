using System;
using System.Collections.Generic;
using System.Linq;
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
        // SousDialogue, Entree, Sortie (2026-11-13, Benjamin : « une réplique qui ouvre une autre fenêtre visuelle, plus lisible ») : une
        // carte SousDialogue (appel = le sous-dialogue) s'ouvre par double-clic ; dedans, une Entrée et des Sorties nommées (texte), qui
        // deviennent les fils de la carte dehors (dans « choix » : texte = nom de la sortie). Réutilisable : plusieurs cartes, un contenu.
        public enum TypeCarte { Debut, Replique, Fin, Essayage, Si, Faire, Retour, Selon, Relais, SousDialogue, Entree, Sortie }

        // Un sous-dialogue : son nom ; ses cartes sont celles dont « groupe » = son id.
        [Serializable]
        public class Groupe
        {
            public string id;
            public string nom = "Sous-dialogue";
        }

        public List<Groupe> groupes = new List<Groupe>();

        // ───── les MISSIONS de ce PNJ (Docs/Missions.md ; 2026-11-14, Benjamin : « si tu veux faire une mission, tu as un bloc, et après
        // tu as les graphes ; sinon tout est mélangé, c'est impossible ») ─────
        // Une mission = un BLOC : son nom, la fonction qui dit où elle en est (une carte « Selon… » : etat_vol_reed…), et pour chaque
        // situation qui a quelque chose à dire, une ÉTAPE : son propre graphe (un sous-dialogue), qui soit PASSE EN PREMIER tout seul quand
        // on parle au PNJ, soit devient un CHOIX dans son menu de sujets (la réplique marquée « menu »). Une sortie « Dialogue normal »
        // de l'étape ramène à son dialogue habituel (son menu) ; toute autre sortie finit la conversation.
        public enum Moment { Rien, EnPremier, AuMenu }

        [Serializable]
        public class Etape
        {
            public string valeur;               // la situation (une valeur de la fonction « selon »)
            public Moment moment;
            public string choix = "Tu as du travail pour moi ?";   // AuMenu : ce que le joueur dit dans le menu
            public string groupe;               // son graphe (un sous-dialogue)
        }

        [Serializable]
        public class Mission
        {
            public string id;
            public string nom = "Mission";
            public string selon;                // la fonction qui dit où en est la mission
            public List<Etape> etapes = new List<Etape>();

            public Etape EtapeDe(string valeur) => etapes.Find(e => e.valeur == valeur);
        }

        public List<Mission> missions = new List<Mission>();

        public const string SortieDialogueNormal = "Dialogue normal";

        public Mission NouvelleMission(string nom)
        {
            var m = new Mission { id = "m" + prochainId++, nom = nom };
            missions.Add(m);
            return m;
        }

        // Le graphe d'une étape (créé avec son Entrée et une Sortie « Dialogue normal » s'il manque).
        public Groupe GroupeDe(Mission m, Etape e)
        {
            var g = TrouverGroupe(e.groupe);
            if (g != null) return g;
            g = NouveauGroupe($"{m.nom} · {e.valeur}");
            e.groupe = g.id;
            var sortie = Ajouter(TypeCarte.Sortie, new Vector2(700f, 200f));
            sortie.groupe = g.id;
            sortie.texte = SortieDialogueNormal;
            var entree = EntreeDe(g.id);
            var replique = Ajouter(TypeCarte.Replique, new Vector2(300f, 200f));
            replique.groupe = g.id;
            entree.suivante = replique.id;
            replique.suivante = sortie.id;
            return g;
        }

        public Groupe TrouverGroupe(string id) => string.IsNullOrEmpty(id) ? null : groupes.Find(x => x.id == id);

        // La carte est-elle dans ce sous-dialogue (vide ou null : le dialogue principal) ?
        public static bool Dans(Carte c, string groupe) => (c.groupe ?? "") == (groupe ?? "");

        // L'Entrée d'un sous-dialogue (créée si elle manque).
        public Carte EntreeDe(string groupe)
        {
            var e = cartes.Find(c => c.type == TypeCarte.Entree && Dans(c, groupe));
            if (e != null) return e;
            e = Ajouter(TypeCarte.Entree, new Vector2(40f, 200f));
            e.groupe = groupe;
            return e;
        }

        // Les noms de ses sorties, de haut en bas (une sortie de même nom posée deux fois = un seul fil dehors).
        public List<string> SortiesDe(string groupe)
        {
            var noms = new List<string>();
            foreach (var c in cartes.FindAll(x => x.type == TypeCarte.Sortie && Dans(x, groupe)).OrderBy(x => x.position.y))
            {
                string n = string.IsNullOrWhiteSpace(c.texte) ? "Sortie" : c.texte.Trim();
                if (!noms.Contains(n)) noms.Add(n);
            }
            return noms;
        }

        public Groupe NouveauGroupe(string nom)
        {
            var g = new Groupe { id = "g" + prochainId++, nom = nom };
            groupes.Add(g);
            EntreeDe(g.id);
            return g;
        }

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
            public string groupe;     // le sous-dialogue où est la carte (vide : le dialogue principal)
            public string appel;      // SousDialogue : le sous-dialogue qu'elle ouvre
            public string suivante;   // sans choix : la carte suivante (Si… : la sortie Oui)
            public List<Choix> choix = new List<Choix>();
            public string sinon;      // Si… : la sortie Non
            public List<Ligne> lignes = new List<Ligne>();   // Si… : les conditions ; Faire… : les actions
            // Réplique : c'est son MENU de sujets : les missions y ajoutent leurs choix (Docs/Missions.md)
            public bool menu;
            // Réplique à choix : ses choix s'affichent tout de suite, avec la phrase (2026-11-25, Benjamin) ; sans texte : les choix seuls
            public bool choixDirects;
        }

        [Tooltip("Le nom du dialogue : le nœud Yarn que le PNJ lance (DialoguePnj.noeud) et le nom du fichier .yarn.")]
        public string titre = "Dialogue";
        [Tooltip("Le personnage qui parle quand une carte n'en précise pas.")]
        public ProfilPnj personnage;
        // Un dialogue de système (sans personnage) : comment il se présente dans la liste de l'éditeur (son nom en clair, à quoi il sert, sa
        // rubrique). Vide : la table de PanneauSystemes. Le jeu ne s'en sert pas.
        [HideInInspector] public string nomListe, aideListe, rubriqueListe;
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
                var d = cartes.Find(c => c.type == TypeCarte.Debut && Dans(c, null));
                return d ?? Ajouter(TypeCarte.Debut, new Vector2(40f, 200f));
            }
        }
    }
}
