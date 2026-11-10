using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Écrit le fichier Yarn d'un dialogue dessiné (GrapheDialogue) : Dialogues/<titre>.yarn, réécrit à chaque modification.
    // Une carte = un nœud Yarn « <titre>_<id> » ; le Début = le nœud « <titre> » (celui que le PNJ lance) ; un lien = <<jump …>>.
    //   Réplique : « Nom: texte » (#auto si coché), puis ses choix (-> texte / <<jump>>) ou sa suite (<<jump>>) ; rien relié = fin.
    //   Si… : <<if a() and b("x")>> <<jump Oui>> <<else>> <<jump Non>> <<endif>>.  Faire… : <<action …>> par ligne, puis la suite.
    //   Fin : <<stop>>.  (Ancienne carte Cabine d'essayage : <<essayage>> puis <<stop>>.)
    public static class ExportYarn
    {
        public static string Chemin(GrapheDialogue g) => $"{PreparerDialogues.Dossier}/{NomFichier(g.titre)}.yarn";

        public static void Ecrire(GrapheDialogue g)
        {
            if (!g || string.IsNullOrWhiteSpace(g.titre)) return;
            var sb = new StringBuilder();
            sb.AppendLine("// FICHIER ÉCRIT PAR L'ÉDITEUR DE DIALOGUES (Ranch > Dialogues) : ne pas le modifier à la main,");
            sb.AppendLine($"// il est réécrit à chaque changement de « {AssetDatabase.GetAssetPath(g)} ».");
            string titre = Titre(g.titre);

            var debut = g.Debut;
            Noeud(sb, titre, () => Saut(sb, g, debut.suivante, ""));
            foreach (var c in g.cartes)
            {
                if (c.type == GrapheDialogue.TypeCarte.Debut) continue;
                Noeud(sb, $"{titre}_{c.id}", () =>
                {
                    switch (c.type)
                    {
                        case GrapheDialogue.TypeCarte.Fin:
                            sb.AppendLine("<<stop>>");
                            break;
                        case GrapheDialogue.TypeCarte.Essayage:
                            sb.AppendLine("<<essayage>>");
                            sb.AppendLine("<<stop>>");
                            break;
                        case GrapheDialogue.TypeCarte.Si:
                            {
                                // toutes les conditions vraies → Oui ; sinon → Non ; une sortie libre = fin
                                var tests = new System.Collections.Generic.List<string>();
                                foreach (var l in c.lignes)
                                {
                                    var e = CatalogueDialogue.Trouver(true, l.fonction);
                                    if (e == null) { Debug.LogWarning($"Dialogue « {g.titre} » : condition inconnue « {l.fonction} » (retirée du code ?) : comptée fausse.", g); tests.Add("false"); }
                                    else tests.Add(e.fonction + CatalogueDialogue.Arguments(e, l, true));
                                }
                                sb.AppendLine($"<<if {(tests.Count > 0 ? string.Join(" and ", tests) : "true")}>>");
                                if (!Saut(sb, g, c.suivante, "    ")) sb.AppendLine("    <<stop>>");
                                sb.AppendLine("<<else>>");
                                if (!Saut(sb, g, c.sinon, "    ")) sb.AppendLine("    <<stop>>");
                                sb.AppendLine("<<endif>>");
                                break;
                            }
                        case GrapheDialogue.TypeCarte.Faire:
                            {
                                bool termine = false;
                                foreach (var l in c.lignes)
                                {
                                    var e = CatalogueDialogue.Trouver(false, l.fonction);
                                    if (e == null) { Debug.LogWarning($"Dialogue « {g.titre} » : action inconnue « {l.fonction} » (retirée du code ?) : sautée.", g); continue; }
                                    sb.AppendLine($"<<{e.fonction}{CatalogueDialogue.Arguments(e, l, false)}>>");
                                    if (e.termine) { termine = true; break; }
                                }
                                if (termine) sb.AppendLine("<<stop>>");
                                else Saut(sb, g, c.suivante, "");
                                break;
                            }
                        case GrapheDialogue.TypeCarte.Replique:
                            // toujours un nom devant (sinon un « : » dans le texte serait pris pour un nom) ; « PNJ » = le PNJ à qui l'on parle
                            var qui = c.qui ? c.qui : g.personnage;
                            string ligne = (qui ? Echapper(qui.nom).Replace(":", "") : PresentateurDialogueRanch.NomDuPnj) + ": " + AvecTrous(c.texte);
                            // la fiche de qui parle : le jeu y lit son nom du moment (un personnage renommé l'est aussi ici)
                            if (qui) ligne += $" #{PresentateurDialogueRanch.EtiquetteQui}{qui.Identifiant}";
                            sb.AppendLine(ligne + (c.auto ? " #auto" : ""));
                            if (c.choix.Count > 0)
                                foreach (var ch in c.choix)
                                {
                                    sb.AppendLine("-> " + AvecTrous(string.IsNullOrWhiteSpace(ch.texte) ? "…" : ch.texte, true));
                                    if (!Saut(sb, g, ch.suivante, "    ")) sb.AppendLine("    <<stop>>");
                                }
                            else Saut(sb, g, c.suivante, "");
                            break;
                    }
                });
            }

            Directory.CreateDirectory(PreparerDialogues.Dossier);
            string chemin = Chemin(g);
            if (File.Exists(chemin) && File.ReadAllText(chemin) == sb.ToString()) return;
            File.WriteAllText(chemin, sb.ToString(), new UTF8Encoding(false));
            AssetDatabase.ImportAsset(chemin);
        }

        // Réécrit les dialogues où parle l'une de ces fiches (après un renommage : le nom de secours du .yarn suit).
        public static void ReecrireCeuxDe(System.Collections.Generic.ICollection<ProfilPnj> fiches)
        {
            if (fiches.Count == 0) return;
            foreach (var guid in AssetDatabase.FindAssets("t:GrapheDialogue"))
            {
                var g = AssetDatabase.LoadAssetAtPath<GrapheDialogue>(AssetDatabase.GUIDToAssetPath(guid));
                if (g && (fiches.Contains(g.personnage) || g.cartes.Exists(c => c.qui && fiches.Contains(c.qui)))) Ecrire(g);
            }
        }

        static void Noeud(StringBuilder sb, string titre, System.Action contenu)
        {
            sb.AppendLine($"title: {titre}");
            sb.AppendLine("---");
            contenu();
            sb.AppendLine("===");
        }

        // <<jump>> vers la carte reliée ; faux si rien n'est relié (ou une carte disparue).
        static bool Saut(StringBuilder sb, GrapheDialogue g, string id, string retrait)
        {
            var cible = g.Trouver(id);
            if (cible == null || cible.type == GrapheDialogue.TypeCarte.Debut) return false;
            sb.AppendLine($"{retrait}<<jump {Titre(g.titre)}_{cible.id}>>");
            return true;
        }

        // Un titre de nœud Yarn : lettres, chiffres, _ (pas d'espace ni d'accent) ; la même règle que GrapheDialogue.Titre.
        public static string Titre(string nom)
        {
            var g = ScriptableObject.CreateInstance<GrapheDialogue>();
            g.titre = nom;
            string t = g.Titre;
            Object.DestroyImmediate(g);
            return t;
        }

        static string NomFichier(string nom) => Titre(nom);

        // Les mots du jeu dans une réplique ou un choix (2026-11-09, idée de Benjamin) : @NomJoueur, @NomPnj… (CatalogueDialogue.Mots ;
        // taper @ dans l'éditeur ouvre leur liste). Chacun devient l'appel qui le remplit en jeu ({nom_joueur()}). Un @mot inconnu
        // reste du texte (avertissement). Anciennes écritures du nom du joueur encore comprises : JOUEUR, {joueur}.
        static readonly System.Text.RegularExpressions.Regex Trou =
            new System.Text.RegularExpressions.Regex(@"@([\p{L}\p{N}_]+)|\{joueur\}|(?<![\p{L}\p{N}_])JOUEUR(?![\p{L}\p{N}_])");

        // joueurParle : un choix du joueur — il connaît son propre nom, @NomJoueur y est toujours le vrai.
        static string AvecTrous(string texte, bool joueurParle = false)
        {
            if (string.IsNullOrEmpty(texte) || !Trou.IsMatch(texte)) return Echapper(texte);
            texte = texte.Replace("\r", "").Replace("\n", " ");
            var sb = new StringBuilder();
            int fin = 0;
            foreach (System.Text.RegularExpressions.Match m in Trou.Matches(texte))
            {
                string fonction = m.Groups[1].Success ? CatalogueDialogue.TrouverMot(m.Groups[1].Value)?.fonction : "nom_joueur";
                if (fonction == null)
                {
                    Debug.LogWarning($"Dialogues : mot inconnu « {m.Value} » dans « {texte} » (taper @ pour voir la liste) : laissé tel quel.");
                    continue;
                }
                if (joueurParle && fonction == "nom_joueur") fonction = PontYarn.FonctionVraiNom;
                sb.Append(EchapperSansCouper(texte.Substring(fin, m.Index - fin)));
                sb.Append("{").Append(fonction).Append("()}");
                fin = m.Index + m.Length;
            }
            sb.Append(EchapperSansCouper(texte.Substring(fin)));
            return sb.ToString().Trim();
        }

        // Les caractères qui ont un sens pour Yarn sont protégés ; les retours à la ligne deviennent des espaces.
        static string Echapper(string texte)
        {
            if (string.IsNullOrEmpty(texte)) return "…";
            return EchapperSansCouper(texte.Replace("\r", "").Replace("\n", " ")).Trim();
        }

        static string EchapperSansCouper(string texte)
        {
            var sb = new StringBuilder();
            foreach (char ch in texte.Replace("//", "/ /"))
            {
                if (ch == '#' || ch == '{' || ch == '}' || ch == '[' || ch == ']' || ch == '<' || ch == '>' || ch == '\\') sb.Append('\\');
                sb.Append(ch);
            }
            return sb.ToString();
        }
    }
}
