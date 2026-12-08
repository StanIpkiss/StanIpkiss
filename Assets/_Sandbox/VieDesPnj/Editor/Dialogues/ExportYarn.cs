using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Écrit le fichier Yarn d'un dialogue dessiné (GrapheDialogue) : Dialogues/<titre>.yarn, réécrit à chaque modification.
    // Une carte = un nœud Yarn « <titre>_<id> » ; le Début = le nœud « <titre> » (celui que le PNJ lance) ; un lien = <<jump …>>.
    //   Réplique : « Nom: texte » (#duree:<s> si une durée est réglée), puis ses choix (-> texte / <<jump>>) ou sa suite (<<jump>>) ; rien relié = fin.
    //   Si… : <<if a() and b("x")>> <<jump Oui>> <<else>> <<jump Non>> <<endif>>.  Faire… : <<action …>> par ligne, puis la suite.
    //   Fin : <<stop>>.  Retour : <<jump {carte_precedente("<titre>")}>> (les répliques à choix sont retenues par <<retenir_carte>>).
    //   (Ancienne carte Cabine d'essayage : <<essayage>> puis <<stop>>.)
    public static class ExportYarn
    {
        const string NoeudFin = "__fin";
        // À augmenter quand les règles d'écriture changent : tous les dialogues sont réécrits (ExportAutomatique).
        // 3 (2026-11-14) : retour aux règles d'avant l'essai d'écran en jeu (retiré à la demande de Benjamin).
        // 4 (2026-11-17) : l'essayage a sa condition (commercant_en_service) : le choix est grisé quand il ne tient pas sa boutique.
        // 5 (2026-11-27) : « Choix tout de suite » aussi sur une réplique suivie d'une action qui propose ses choix (le choix du terrain).
        public const int Version = 5;

        public static string Chemin(GrapheDialogue g) => $"{PreparerDialogues.Dossier}/{NomFichier(g.titre)}.yarn";

        public static void Ecrire(GrapheDialogue g)
        {
            if (!g || string.IsNullOrWhiteSpace(g.titre)) return;
            if (!g.projet)
            {
                g.projet = AssetDatabase.LoadAssetAtPath<Yarn.Unity.YarnProject>(PreparerDialogues.CheminProjet);
                if (g.projet) { EditorUtility.SetDirty(g); AssetDatabase.SaveAssetIfDirty(g); }
            }
            var sb = new StringBuilder();
            sb.AppendLine("// FICHIER ÉCRIT PAR L'ÉDITEUR DE DIALOGUES (Ranch > Dialogues) : ne pas le modifier à la main,");
            sb.AppendLine($"// il est réécrit à chaque changement de « {AssetDatabase.GetAssetPath(g)} ».");
            string titre = Titre(g.titre);

            var debut = g.Debut;
            // une nouvelle conversation : les cartes « Retour » repartent de zéro ; puis l'étape d'une MISSION qui passe en premier (la
            // situation du moment, Docs/Missions.md), sinon le dialogue normal
            Noeud(sb, titre, () =>
            {
                sb.AppendLine($"<<{PontYarn.OublierCartes}>>");
                foreach (var m in g.missions)
                {
                    if (string.IsNullOrEmpty(m.selon)) continue;
                    foreach (var e in m.etapes)
                    {
                        if (e.moment != GrapheDialogue.Moment.EnPremier || g.TrouverGroupe(e.groupe) == null) continue;
                        sb.AppendLine($"<<if {m.selon}() == \"{(e.valeur ?? "").Replace("\"", "")}\">>");
                        EntrerEtape(sb, g, titre, e, titre + NoeudNormal, "    ");
                        sb.AppendLine("<<endif>>");
                    }
                }
                sb.AppendLine($"<<jump {titre}{NoeudNormal}>>");
            });
            Noeud(sb, titre + NoeudNormal, () => { if (!Saut(sb, g, debut.suivante, "")) sb.AppendLine("<<stop>>"); });
            foreach (var c in g.cartes)
            {
                if (c.type == GrapheDialogue.TypeCarte.Debut || c.type == GrapheDialogue.TypeCarte.Relais) continue;   // un relais n'est qu'un passage
                Noeud(sb, $"{titre}_{c.id}", () =>
                {
                    switch (c.type)
                    {
                        case GrapheDialogue.TypeCarte.Fin:
                            sb.AppendLine("<<stop>>");
                            break;
                        case GrapheDialogue.TypeCarte.SousDialogue:
                            {
                                // on entre : chaque sortie du sous-dialogue est reliée à la carte où va son fil dehors (rien : la fin)
                                if (g.TrouverGroupe(c.appel) == null) { sb.AppendLine("<<stop>>"); break; }
                                sb.AppendLine($"<<{PontYarn.EntrerSousDialogue}>>");
                                foreach (var ch in c.choix)
                                {
                                    var cible = g.Destination(ch.suivante);
                                    string noeud = cible != null && cible.type != GrapheDialogue.TypeCarte.Debut ? $"{titre}_{cible.id}" : $"{titre}{NoeudFin}";
                                    sb.AppendLine($"<<{PontYarn.LierSortie} \"{(ch.texte ?? "").Replace("\"", "'")}\" \"{noeud}\">>");
                                }
                                sb.AppendLine($"<<jump {titre}_{g.EntreeDe(c.appel).id}>>");
                                break;
                            }
                        case GrapheDialogue.TypeCarte.Entree:
                            if (!Saut(sb, g, c.suivante, "")) sb.AppendLine("<<stop>>");
                            break;
                        case GrapheDialogue.TypeCarte.Sortie:
                            {
                                // on ressort par le fil de ce nom de la carte qui a ouvert le sous-dialogue
                                string nom = string.IsNullOrWhiteSpace(c.texte) ? "Sortie" : c.texte.Trim().Replace("\"", "'");
                                sb.AppendLine($"<<jump {{{PontYarn.SortieVers}(\"{nom}\", \"{titre}{NoeudFin}\")}}>>");
                                break;
                            }
                        case GrapheDialogue.TypeCarte.Selon:
                            {
                                // une sortie par situation : <<if f() == "a">> <<jump …>> <<elseif f() == "b">> … <<endif>> ; une situation non
                                // reliée (ou inconnue) : « Autre cas » (c.sinon) ; rien non plus : fin
                                if (string.IsNullOrEmpty(c.selon) || c.choix.Count == 0)
                                {
                                    if (!Saut(sb, g, c.sinon, "")) sb.AppendLine("<<stop>>");
                                    break;
                                }
                                bool premier = true;
                                foreach (var ch in c.choix)
                                {
                                    string valeur = (ch.texte ?? "").Replace("\"", "");
                                    sb.AppendLine($"<<{(premier ? "if" : "elseif")} {c.selon}() == \"{valeur}\">>");
                                    if (!Saut(sb, g, ch.suivante, "    ") && !Saut(sb, g, c.sinon, "    ")) sb.AppendLine("    <<stop>>");
                                    premier = false;
                                }
                                sb.AppendLine("<<else>>");
                                if (!Saut(sb, g, c.sinon, "    ")) sb.AppendLine("    <<stop>>");
                                sb.AppendLine("<<endif>>");
                                break;
                            }
                        case GrapheDialogue.TypeCarte.Retour:
                            // la réplique choisie dans la carte ; sinon la réplique à choix d'avant (retenue en jeu) ; aucune : le début
                            if (!Saut(sb, g, c.suivante, ""))
                                sb.AppendLine($"<<jump {{{PontYarn.CartePrecedente}(\"{titre}\")}}>>");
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
                            // une réplique à choix est retenue : une carte Retour y ramène (son menu : les missions y ajoutent leurs choix)
                            var etapesAuMenu = c.menu ? EtapesAuMenu(g) : new System.Collections.Generic.List<(GrapheDialogue.Mission, GrapheDialogue.Etape)>();
                            if (c.choix.Count > 0 || etapesAuMenu.Count > 0) sb.AppendLine($"<<{PontYarn.RetenirCarte} \"{titre}_{c.id}\">>");
                            // toujours un nom devant (sinon un « : » dans le texte serait pris pour un nom) ; « PNJ » = le PNJ à qui l'on parle
                            var qui = c.qui ? c.qui : g.personnage;
                            string ligne = (qui ? Echapper(qui.nom).Replace(":", "") : PresentateurDialogueRanch.NomDuPnj) + ": " + AvecTrous(string.IsNullOrWhiteSpace(c.texte) ? "" : c.texte);
                            // la fiche de qui parle : le jeu y lit son nom du moment (un personnage renommé l'est aussi ici)
                            if (qui) ligne += $" #{PresentateurDialogueRanch.EtiquetteQui}{qui.Identifiant}";
                            float duree = c.duree > 0f ? c.duree : c.auto ? 2f : 0f;   // une carte pas encore convertie (ancien « 2 s ») : 2 s
                            if (duree > 0f) ligne += $" #{PresentateurDialogueRanch.EtiquetteDuree}{duree.ToString(System.Globalization.CultureInfo.InvariantCulture)}";
                            // « Choix tout de suite » : les choix avec la phrase ; sans texte : les choix seuls (pas de « … »)
                            // (2026-11-27 : aussi une réplique sans choix suivie d'une action Faire… qui propose ses propres choix, comme
                            // « Lui dire sur quel terrain travailler » : ses choix arrivent sous la phrase, sans « … » d'abord)
                            bool suivieDUneAction = c.choix.Count == 0 && g.Trouver(c.suivante) is { type: GrapheDialogue.TypeCarte.Faire };
                            if (c.choixDirects && (c.choix.Count > 0 || etapesAuMenu.Count > 0 || suivieDUneAction))
                                ligne += $" #{PresentateurDialogueRanch.EtiquetteDirect}" + (string.IsNullOrWhiteSpace(c.texte) ? $" #{PresentateurDialogueRanch.EtiquetteSansTexte}" : "");
                            sb.AppendLine(ligne);
                            if (c.choix.Count > 0 || etapesAuMenu.Count > 0)
                            {
                                // les choix des missions d'abord (montrés seulement quand la mission en est à cette étape)
                                foreach (var (m, e) in etapesAuMenu)
                                {
                                    sb.AppendLine("-> " + AvecTrous(string.IsNullOrWhiteSpace(e.choix) ? "…" : e.choix, true) +
                                                  $" #{PresentateurDialogueRanch.EtiquetteVisible}{m.selon}={(e.valeur ?? "").Replace("\"", "")}");
                                    EntrerEtape(sb, g, titre, e, $"{titre}_{c.id}", "    ");
                                }
                                foreach (var ch in c.choix)
                                {
                                    sb.AppendLine("-> " + AvecTrous(string.IsNullOrWhiteSpace(ch.texte) ? "…" : ch.texte, true) + Possible(g, ch.suivante) + Visible(g, ch.suivante));
                                    if (!Saut(sb, g, ch.suivante, "    ")) sb.AppendLine("    <<stop>>");
                                }
                            }
                            else Saut(sb, g, c.suivante, "");
                            break;
                    }
                });
            }

            // la fin commune (une sortie de sous-dialogue reliée à rien)
            Noeud(sb, titre + NoeudFin, () => sb.AppendLine("<<stop>>"));

            Directory.CreateDirectory(PreparerDialogues.Dossier);
            string chemin = Chemin(g);
            if (File.Exists(chemin) && File.ReadAllText(chemin) == sb.ToString()) return;
            bool nouveau = !File.Exists(chemin);
            File.WriteAllText(chemin, sb.ToString(), new UTF8Encoding(false));
            AssetDatabase.ImportAsset(chemin);
            // (2026-12-07) un NOUVEAU fichier : le projet de dialogues ne le voit qu'une fois recompilé (sinon « le dialogue … n'est pas dans
            // le projet de dialogues » : les éleveurs créés par code restaient muets)
            if (nouveau) AssetDatabase.ImportAsset(PreparerDialogues.CheminProjet, ImportAssetOptions.ForceUpdate);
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

        // Le dialogue habituel du PNJ (après les étapes de mission qui passent en premier).
        const string NoeudNormal = "__normal";

        // Les étapes de mission qui sont un choix du menu (dans l'ordre des missions).
        static System.Collections.Generic.List<(GrapheDialogue.Mission, GrapheDialogue.Etape)> EtapesAuMenu(GrapheDialogue g)
        {
            var l = new System.Collections.Generic.List<(GrapheDialogue.Mission, GrapheDialogue.Etape)>();
            foreach (var m in g.missions)
            {
                if (string.IsNullOrEmpty(m.selon)) continue;
                foreach (var e in m.etapes)
                    if (e.moment == GrapheDialogue.Moment.AuMenu && g.TrouverGroupe(e.groupe) != null) l.Add((m, e));
            }
            return l;
        }

        // On entre dans le graphe d'une étape (comme un sous-dialogue) : sa sortie « Dialogue normal » ramène à « retour » ; les autres
        // finissent la conversation.
        static void EntrerEtape(StringBuilder sb, GrapheDialogue g, string titre, GrapheDialogue.Etape e, string retour, string retrait)
        {
            sb.AppendLine($"{retrait}<<{PontYarn.EntrerSousDialogue}>>");
            sb.AppendLine($"{retrait}<<{PontYarn.LierSortie} \"{GrapheDialogue.SortieDialogueNormal}\" \"{retour}\">>");
            sb.AppendLine($"{retrait}<<jump {titre}_{g.EntreeDe(e.groupe).id}>>");
        }

        static void Noeud(StringBuilder sb, string titre, System.Action contenu)
        {
            sb.AppendLine($"title: {titre}");
            sb.AppendLine("---");
            contenu();
            sb.AppendLine("===");
        }

        // Un choix relié DIRECTEMENT à une carte Faire… : « <<if …>> » avec ce qui rend ses actions possibles (ActionDialogue.Possible) ;
        // faux en jeu = le choix est grisé (PresentateurDialogueRanch). Rien si aucune de ses actions n'a de condition.
        static string Possible(GrapheDialogue g, string id)
        {
            var cible = g.Destination(id);
            if (cible == null || cible.type != GrapheDialogue.TypeCarte.Faire || cible.lignes == null) return "";
            var tests = new System.Collections.Generic.List<string>();
            foreach (var l in cible.lignes)
            {
                var e = CatalogueDialogue.Trouver(false, l.fonction);
                if (e == null || string.IsNullOrEmpty(e.possible)) continue;
                tests.Add(e.possible + CatalogueDialogue.Arguments(e, l, true));
            }
            return tests.Count > 0 ? $" <<if {string.Join(" and ", tests)}>>" : "";
        }

        // Un choix relié directement à une carte Faire… : « #visible:f,g » avec ce qui donne un SENS à ses actions (ActionDialogue.Visible) ;
        // une de ces fonctions fausse en jeu = le choix est CACHÉ (PresentateurDialogueRanch). Rien si aucune n'en a.
        static string Visible(GrapheDialogue g, string id)
        {
            var cible = g.Destination(id);
            if (cible == null || cible.type != GrapheDialogue.TypeCarte.Faire || cible.lignes == null) return "";
            var fonctions = new System.Collections.Generic.List<string>();
            foreach (var l in cible.lignes)
            {
                var e = CatalogueDialogue.Trouver(false, l.fonction);
                if (e != null && !string.IsNullOrEmpty(e.visible) && !fonctions.Contains(e.visible)) fonctions.Add(e.visible);
            }
            return fonctions.Count > 0 ? $" #{PresentateurDialogueRanch.EtiquetteVisible}{string.Join(",", fonctions)}" : "";
        }

        // <<jump>> vers la carte reliée ; faux si rien n'est relié (ou une carte disparue).
        static bool Saut(StringBuilder sb, GrapheDialogue g, string id, string retrait)
        {
            var cible = g.Destination(id);   // à travers les relais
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
