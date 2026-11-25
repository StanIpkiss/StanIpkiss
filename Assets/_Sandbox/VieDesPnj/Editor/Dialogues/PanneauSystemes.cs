using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Ranch.Editeur
{
    // La colonne de gauche des dialogues (2026-11-25, Benjamin : « pour choisir les systèmes, c'est illisible ; quelque chose de lisible et
    // propre ») : deux gros onglets, PERSONNAGES et SYSTÈMES (avant : les systèmes étaient tout en bas, sous les personnages, avec leur nom de
    // fichier). Un système = une carte : son nom en clair, à quoi il sert, combien de répliques ; rangées par rubrique, chacune sa couleur.
    // Nom, phrase et rubrique d'un système : réglés sur son dialogue (accueil du dialogue, « Dans la liste »), sinon la table ci-dessous.
    // Son titre (le nœud que le jeu lance) n'est jamais changé.
    public partial class FenetreDialogues
    {
        const string CleListe = "Ranch.Dialogues.ListeSystemes";
        Button ongletPersonnages, ongletSystemes;
        bool listeDesSystemes;

        static readonly Color OngletActif = new Color(0.45f, 0.29f, 0.18f), OngletInactif = new Color(0.26f, 0.25f, 0.24f);

        // (titre du dialogue → rubrique, nom, à quoi il sert)
        static readonly Dictionary<string, (string rubrique, string nom, string aide)> FichesSystemes = new Dictionary<string, (string, string, string)>
        {
            { "CandidatEmploye", ("Le ranch", "Embaucher un employé", "Le salaire, la négociation, puis les primes et le terrain.") },
            { "VolHill", ("Les Hill", "Le vol de bêtes", "Les hommes des Hill surpris la nuit : se battre, payer, laisser faire.") },
            { "StanleyTonTerrain", ("Stanley", "Il donne Ton terrain", "Le tutoriel, quand John revient de chez les Hill.") },
            { "StanleyMessage", ("Téléphone", "Message du lendemain", "Stanley écrit le premier matin : comment payer la banque.") },
            { "StanleyRecrutement", ("Téléphone", "Message du recrutement", "Stanley écrit au 2e poulailler acheté : on peut embaucher.") },
            { "StanleyAppel", ("Plus utilisés", "Ancien appel de Stanley", "Remplacé par le message du lendemain.") },
            { "Dialogue", ("Brouillons", "Dialogue sans nom", "Un essai vide.") },
        };

        // L'ordre des rubriques et leur couleur ; une rubrique inconnue va avant « Brouillons ».
        static readonly (string nom, Color couleur)[] Rubriques =
        {
            ("Le ranch", new Color(0.45f, 0.66f, 0.35f)),
            ("Les Hill", new Color(0.82f, 0.36f, 0.30f)),
            ("Stanley", new Color(0.85f, 0.66f, 0.3f)),
            ("Téléphone", new Color(0.38f, 0.6f, 0.82f)),
            ("Autres", new Color(0.65f, 0.55f, 0.8f)),
            ("Brouillons", new Color(0.5f, 0.49f, 0.47f)),
            ("Plus utilisés", new Color(0.4f, 0.39f, 0.38f)),
        };

        static Color CouleurRubrique(string nom)
        {
            foreach (var r in Rubriques) if (r.nom == nom) return r.couleur;
            return new Color(0.65f, 0.55f, 0.8f);
        }

        static int OrdreRubrique(string nom)
        {
            for (int i = 0; i < Rubriques.Length; i++) if (Rubriques[i].nom == nom) return i * 10;
            return 45;   // après « Autres »
        }

        static (string rubrique, string nom, string aide) FicheSysteme(GrapheDialogue g)
        {
            FichesSystemes.TryGetValue(g.Titre, out var f);
            string Choisi(string sien, string deLaTable, string sinon) => !string.IsNullOrWhiteSpace(sien) ? sien : !string.IsNullOrEmpty(deLaTable) ? deLaTable : sinon;
            return (Choisi(g.rubriqueListe, f.rubrique, "Autres"), Choisi(g.nomListe, f.nom, string.IsNullOrWhiteSpace(g.titre) ? g.name : g.titre), Choisi(g.aideListe, f.aide, ""));
        }

        // Le nom d'un dialogue des Systèmes, en clair.
        static string NomSysteme(GrapheDialogue g) => g ? FicheSysteme(g).nom : "";

        // ───── Les deux onglets ─────

        VisualElement ConstruireOngletsListe()
        {
            var rangee = new VisualElement { style = { flexDirection = FlexDirection.Row, marginLeft = 6, marginRight = 6, marginTop = 8, marginBottom = 6 } };
            Button Onglet(bool systemes)
            {
                var b = new Button(() => ChoisirListe(systemes)) { style = { flexGrow = 1, flexBasis = 0, height = 32, fontSize = 13, unityFontStyleAndWeight = FontStyle.Bold, marginLeft = 0, marginRight = 0 } };
                rangee.Add(b);
                return b;
            }
            ongletPersonnages = Onglet(false);
            ongletSystemes = Onglet(true);
            listeDesSystemes = EditorPrefs.GetBool(CleListe, false);
            return rangee;
        }

        void ChoisirListe(bool systemes)
        {
            if (listeDesSystemes == systemes) return;
            listeDesSystemes = systemes;
            EditorPrefs.SetBool(CleListe, systemes);
            RemplirListe();
        }

        void MarquerOnglets(int personnages, int systemes)
        {
            ongletPersonnages.text = $"Personnages ({personnages})";
            ongletSystemes.text = $"Systèmes ({systemes})";
            ongletPersonnages.style.backgroundColor = listeDesSystemes ? OngletInactif : OngletActif;
            ongletSystemes.style.backgroundColor = listeDesSystemes ? OngletActif : OngletInactif;
        }

        // ───── Les systèmes ─────

        // Les dialogues qui ne sont celui d'aucun personnage.
        static List<GrapheDialogue> DialoguesSystemes()
        {
            var dialoguesDePersonnages = new HashSet<GrapheDialogue>(AssetDatabase.FindAssets("t:ProfilPnj")
                .Select(guid => AssetDatabase.LoadAssetAtPath<ProfilPnj>(AssetDatabase.GUIDToAssetPath(guid)))
                .Where(f => f && f.dialogue).Select(f => f.dialogue));
            return AssetDatabase.FindAssets("t:GrapheDialogue")
                .Select(guid => AssetDatabase.LoadAssetAtPath<GrapheDialogue>(AssetDatabase.GUIDToAssetPath(guid)))
                .Where(g => g && !g.personnage && !dialoguesDePersonnages.Contains(g))
                .ToList();
        }

        void RemplirSystemes(List<GrapheDialogue> systemes, string filtre)
        {
            var visibles = systemes
                .Select(g => (g, fiche: FicheSysteme(g)))
                .Where(s => filtre.Length == 0 || $"{s.fiche.nom} {s.fiche.aide} {s.fiche.rubrique} {s.g.titre}".ToLowerInvariant().Contains(filtre))
                .OrderBy(s => OrdreRubrique(s.fiche.rubrique)).ThenBy(s => s.fiche.rubrique).ThenBy(s => s.fiche.nom)
                .ToList();
            if (visibles.Count == 0)
                liste.Add(new Label(filtre.Length == 0 ? "Aucun dialogue de système." : "Rien ne correspond.") { style = { color = TexteDoux, marginLeft = 10, marginTop = 10 } });

            string rubrique = null;
            foreach (var (g, fiche) in visibles)
            {
                var couleur = CouleurRubrique(fiche.rubrique);
                if (fiche.rubrique != rubrique)
                {
                    rubrique = fiche.rubrique;
                    liste.Add(new Label(rubrique) { style = { color = couleur, fontSize = 12, unityFontStyleAndWeight = FontStyle.Bold, marginLeft = 8, marginTop = 12, marginBottom = 3 } });
                }
                var carte = new VisualElement { style = { flexDirection = FlexDirection.Row, marginLeft = 6, marginRight = 6, marginBottom = 6, backgroundColor = FondBloc } };
                carte.style.borderTopLeftRadius = carte.style.borderTopRightRadius = carte.style.borderBottomLeftRadius = carte.style.borderBottomRightRadius = 5;
                carte.style.borderLeftWidth = carte.style.borderRightWidth = carte.style.borderTopWidth = carte.style.borderBottomWidth = 1;
                carte.style.overflow = Overflow.Hidden;
                // la bande de couleur de sa rubrique
                carte.Add(new VisualElement { style = { width = 5, backgroundColor = couleur } });
                var corps = new VisualElement { style = { flexGrow = 1, flexShrink = 1, paddingLeft = 9, paddingRight = 8, paddingTop = 7, paddingBottom = 7 } };
                corps.Add(new Label(fiche.nom) { style = { fontSize = 13, unityFontStyleAndWeight = FontStyle.Bold, whiteSpace = WhiteSpace.Normal, color = Color.white } });
                if (!string.IsNullOrEmpty(fiche.aide))
                    corps.Add(new Label(fiche.aide) { style = { fontSize = 11, whiteSpace = WhiteSpace.Normal, color = TexteDoux, marginTop = 2 } });
                int repliques = g.cartes.Count(c => c.type == GrapheDialogue.TypeCarte.Replique);
                corps.Add(new Label(repliques <= 1 ? $"{repliques} réplique" : $"{repliques} répliques") { style = { fontSize = 10, color = new Color(0.6f, 0.58f, 0.55f), marginTop = 3 } });
                carte.Add(corps);
                carte.tooltip = $"Le nom que le jeu utilise : {g.Titre}";
                var cible = g;
                carte.RegisterCallback<MouseDownEvent>(_ => Charger(cible));
                carte.RegisterCallback<MouseEnterEvent>(_ => Bord(carte, BordSurvol));
                carte.RegisterCallback<MouseLeaveEvent>(_ => MarquerListe());
                liste.Add(carte);
                lignesSystemes.Add((carte, g));
            }
        }

        static void Bord(VisualElement v, Color c) => v.style.borderLeftColor = v.style.borderRightColor = v.style.borderTopColor = v.style.borderBottomColor = c;

        void MarquerSystemes()
        {
            foreach (var (carte, g) in lignesSystemes)
            {
                bool choisie = g && g == graphe && !personnageChoisi;
                carte.style.backgroundColor = choisie ? OngletActif : FondBloc;
                Bord(carte, choisie ? BordSurvol : BordBloc);
            }
        }

        // ───── À l'accueil d'un système : comment il se présente dans la liste ─────

        VisualElement BlocDansLaListe()
        {
            var fiche = FicheSysteme(graphe);
            var bloc = new VisualElement { style = { maxWidth = 620, marginBottom = 6 } };
            void Champ(string etiquette, string valeur, System.Action<string> poser)
            {
                var champ = new TextField(etiquette) { value = valeur, isDelayed = true };
                champ.RegisterValueChangedCallback(e =>
                {
                    if (!graphe) return;
                    Undo.RecordObject(graphe, "Dans la liste des systèmes");
                    poser(e.newValue.Trim());
                    Modifie();
                    RemplirListe();
                });
                bloc.Add(champ);
            }
            Champ("Nom", fiche.nom, v => graphe.nomListe = v);
            Champ("À quoi il sert", fiche.aide, v => graphe.aideListe = v);
            Champ("Rubrique", fiche.rubrique, v => graphe.rubriqueListe = v);
            return bloc;
        }
    }
}
