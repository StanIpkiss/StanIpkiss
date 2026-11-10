using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using UnityEditor;
using Yarn.Unity;

namespace Ranch.Editeur
{
    // La liste des conditions (cartes Si…) et des actions (cartes Faire…) de l'éditeur de dialogues : toutes les fonctions du jeu
    // marquées ConditionDialogue / ActionDialogue (EtiquettesDialogue.cs), lues toutes seules. Rien à écrire ici pour en ajouter une.
    public static class CatalogueDialogue
    {
        public enum Genre { Nombre, Texte, Souvenir }

        public class Reglage
        {
            public string nom;
            public Genre genre;
            public string defaut;
        }

        public class Entree
        {
            public string fonction;   // son nom dans Yarn
            public string libelle;
            public Reglage[] reglages;
            public bool termine;      // action qui ferme la conversation
        }

        // Les mots @… (MotDialogueAttribute) : @NomJoueur → {nom_joueur()} en jeu.
        public class Mot
        {
            public string mot, fonction, description;
        }

        static List<Mot> mots;
        public static List<Mot> Mots => mots ??= TypeCache.GetMethodsWithAttribute<MotDialogueAttribute>()
            .OrderBy(m => m.DeclaringType.FullName).ThenBy(m => m.MetadataToken)
            .Select(m =>
            {
                var a = m.GetCustomAttribute<MotDialogueAttribute>();
                var nomYarn = m.GetCustomAttribute<YarnFunctionAttribute>()?.Name;
                return new Mot { mot = a.mot, description = a.description, fonction = string.IsNullOrEmpty(nomYarn) ? m.Name : nomYarn };
            }).ToList();

        public static Mot TrouverMot(string mot) => Mots.FirstOrDefault(m => string.Equals(m.mot, mot, System.StringComparison.OrdinalIgnoreCase));

        static List<Entree> conditions, actions;
        public static List<Entree> Conditions => conditions ??= Lire(true);
        public static List<Entree> Actions => actions ??= Lire(false);

        public static Entree Trouver(bool condition, string fonction) =>
            (condition ? Conditions : Actions).FirstOrDefault(e => e.fonction == fonction);

        static List<Entree> Lire(bool condition)
        {
            var methodes = condition ? TypeCache.GetMethodsWithAttribute<ConditionDialogueAttribute>() : TypeCache.GetMethodsWithAttribute<ActionDialogueAttribute>();
            var liste = new List<Entree>();
            foreach (var m in methodes.OrderBy(m => m.DeclaringType.FullName).ThenBy(m => m.MetadataToken))
            {
                string libelle; string[] champs; bool termine = false; string nomYarn;
                if (condition)
                {
                    var a = m.GetCustomAttribute<ConditionDialogueAttribute>();
                    libelle = a.libelle; champs = a.champs;
                    nomYarn = m.GetCustomAttribute<YarnFunctionAttribute>()?.Name;
                }
                else
                {
                    var a = m.GetCustomAttribute<ActionDialogueAttribute>();
                    libelle = a.libelle; champs = a.champs; termine = a.Termine;
                    nomYarn = m.GetCustomAttribute<YarnCommandAttribute>()?.Name;
                }
                var ps = m.GetParameters();
                liste.Add(new Entree
                {
                    fonction = string.IsNullOrEmpty(nomYarn) ? m.Name : nomYarn,
                    libelle = libelle,
                    termine = termine,
                    reglages = ps.Select((p, i) => new Reglage
                    {
                        nom = champs != null && i < champs.Length && !string.IsNullOrEmpty(champs[i]) ? champs[i] : p.Name,
                        genre = p.ParameterType == typeof(string) ? (p.Name == "souvenir" ? Genre.Souvenir : Genre.Texte) : Genre.Nombre,
                        defaut = p.HasDefaultValue && p.DefaultValue != null ? System.Convert.ToString(p.DefaultValue, CultureInfo.InvariantCulture)
                               : p.ParameterType == typeof(string) ? "" : "0",
                    }).ToArray(),
                });
            }
            return liste;
        }

        // Une ligne neuve pour cette fonction (réglages par défaut).
        public static GrapheDialogue.Ligne Nouvelle(Entree e) =>
            new GrapheDialogue.Ligne { fonction = e.fonction, valeurs = e.reglages.Select(r => r.defaut).ToList() };

        // Les souvenirs déjà employés dans tous les dialogues (pour les choisir au lieu de les retaper).
        public static List<string> SouvenirsConnus()
        {
            var connus = new SortedSet<string> { PontYarn.Rencontre };
            foreach (var guid in AssetDatabase.FindAssets("t:GrapheDialogue"))
            {
                var g = AssetDatabase.LoadAssetAtPath<GrapheDialogue>(AssetDatabase.GUIDToAssetPath(guid));
                if (!g) continue;
                foreach (var c in g.cartes)
                {
                    if (c.lignes == null || (c.type != GrapheDialogue.TypeCarte.Si && c.type != GrapheDialogue.TypeCarte.Faire)) continue;
                    foreach (var l in c.lignes)
                    {
                        var e = Trouver(c.type == GrapheDialogue.TypeCarte.Si, l.fonction);
                        if (e == null) continue;
                        for (int i = 0; i < e.reglages.Length && i < l.valeurs.Count; i++)
                            if (e.reglages[i].genre == Genre.Souvenir && !string.IsNullOrWhiteSpace(l.valeurs[i])) connus.Add(l.valeurs[i].Trim());
                    }
                }
            }
            return connus.ToList();
        }

        // L'appel écrit dans Yarn : nombres à point, textes entre guillemets.
        public static string Arguments(Entree e, GrapheDialogue.Ligne l, bool parentheses)
        {
            var args = new List<string>();
            for (int i = 0; i < e.reglages.Length; i++)
            {
                string v = i < l.valeurs.Count ? l.valeurs[i] : e.reglages[i].defaut;
                if (e.reglages[i].genre == Genre.Nombre)
                {
                    float.TryParse((v ?? "0").Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out float f);
                    args.Add(f.ToString(CultureInfo.InvariantCulture));
                }
                else args.Add("\"" + (v ?? "").Trim().Replace("\\", "").Replace("\"", "'") + "\"");
            }
            return parentheses ? "(" + string.Join(", ", args) + ")" : (args.Count > 0 ? " " + string.Join(" ", args) : "");
        }
    }
}
