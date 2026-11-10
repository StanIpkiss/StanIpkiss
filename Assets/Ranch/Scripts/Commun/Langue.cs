using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ranch
{
    public enum CodeLangue { Francais, Anglais }

    // La langue du jeu. Le jeu s'écrit en français partout (code, scènes, prefabs) : on traduit au moment d'afficher, avec Langue.T(texte), et jamais
    // à la source. Les textes qui servent à la logique (Recipient.Feminin, motDeLaBagarre…) restent donc en français, et une réplique retouchée dans
    // une scène reste la clé de sa traduction.
    // La table est Resources/Traductions/anglais.txt : « français => anglais », un modèle par ligne ; {0}, {1}… sont les parties variables d'un texte
    // composé, elles-mêmes traduites si elles sont dans la table (« {0} posé » + « Seau » = « Bucket placed »). Un texte absent reste en français et,
    // dans l'éditeur, s'écrit dans Logs/Verification/traductions_manquantes.txt. Voir Docs/Langue.md.
    public static class Langue
    {
        const string ClePreference = "Ranch.Langue";
        const string RessourceAnglais = "Traductions/anglais";
        const string FichierManquants = "Logs/Verification/traductions_manquantes.txt";
        const int ProfondeurMax = 4;
        const int FixePrecis = 5;

        static bool lue;
        static CodeLangue actuelle;
        static Table versAnglais, versFrancais;
        static HashSet<string> manquants;

        public static event Action Changee;

        public static CodeLangue Actuelle
        {
            get
            {
                if (!lue)
                {
                    actuelle = (CodeLangue)PlayerPrefs.GetInt(ClePreference, (int)CodeLangue.Francais);
                    lue = true;
                }
                return actuelle;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Abonner()
        {
            SceneManager.sceneLoaded -= SceneChargee;
            SceneManager.sceneLoaded += SceneChargee;
        }

        // Les textes écrits dans la scène (enseignes, boutons, panneaux) ne passent par aucun script.
        static void SceneChargee(Scene scene, LoadSceneMode mode)
        {
            if (Actuelle != CodeLangue.Francais) RetraduireTextes();
        }

        public static void Changer(CodeLangue langue)
        {
            if (langue == Actuelle) return;
            actuelle = langue;
            PlayerPrefs.SetInt(ClePreference, (int)langue);
            PlayerPrefs.Save();
            RetraduireTextes();
            Changee?.Invoke();
        }

        // Le texte français dans la langue du jeu.
        public static string T(string francais)
        {
            if (Actuelle == CodeLangue.Francais || string.IsNullOrEmpty(francais)) return francais;
            Charger();
            return versFrancais.Connait(francais) ? francais : versAnglais.Traduire(francais, NoterManquant);
        }

        // Ce qui est déjà affiché passe dans la langue choisie : on repart du français (un texte posé une seule fois ne serait jamais réécrit).
        static void RetraduireTextes()
        {
            Charger();
            foreach (var texte in UnityEngine.Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                string affiche = texte.text;
                if (string.IsNullOrEmpty(affiche)) continue;
                string francais = versFrancais.Traduire(affiche, null);
                string voulu = Actuelle == CodeLangue.Francais ? francais : versAnglais.Traduire(francais, null);
                if (voulu != affiche) texte.text = voulu;
            }
        }

        static void Charger()
        {
            if (versAnglais != null) return;
            versAnglais = new Table();
            versFrancais = new Table();
            var fichier = Resources.Load<TextAsset>(RessourceAnglais);
            if (!fichier)
            {
                Debug.LogWarning($"Ranch : table de traduction introuvable (Resources/{RessourceAnglais}.txt) : le jeu reste en français.");
                return;
            }
            foreach (var ligne in fichier.text.Split('\n'))
            {
                string propre = ligne.Trim();
                if (propre.Length == 0 || propre[0] == '#') continue;
                int fleche = propre.IndexOf(" => ", StringComparison.Ordinal);
                if (fleche <= 0) continue;
                string francais = propre.Substring(0, fleche).Trim().Replace("\\n", "\n");
                string anglais = propre.Substring(fleche + 4).Trim().Replace("\\n", "\n");
                versAnglais.Ajouter(francais, anglais);
                // Vers le français, un modèle très court (« {0}: {1} ») prendrait pour de l'anglais un texte déjà français.
                if (!anglais.Contains("{0}") || new Modele(anglais, francais).Fixe >= FixePrecis) versFrancais.Ajouter(anglais, francais);
            }
            versAnglais.Terminer();
            versFrancais.Terminer();
        }

        static void NoterManquant(string texte)
        {
#if UNITY_EDITOR
            if (manquants == null)
            {
                manquants = new HashSet<string>();
                if (System.IO.File.Exists(FichierManquants)) manquants.UnionWith(System.IO.File.ReadAllLines(FichierManquants));
            }
            string ligne = texte.Replace("\n", "\\n");
            if (!manquants.Add(ligne)) return;
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(FichierManquants));
            System.IO.File.AppendAllText(FichierManquants, ligne + "\n");
#endif
        }

        // Un sens de traduction : les textes exacts, les modèles à trous, et ce qui a déjà été traduit (la plupart des textes sont réécrits à chaque image).
        sealed class Table
        {
            const int TailleCache = 4096;

            readonly Dictionary<string, string> exacts = new Dictionary<string, string>();
            readonly List<Modele> modeles = new List<Modele>();
            readonly Dictionary<string, string> cache = new Dictionary<string, string>();

            public bool Connait(string texte) => exacts.ContainsKey(texte);

            public void Ajouter(string source, string cible)
            {
                if (source.Contains("{0}")) modeles.Add(new Modele(source, cible));
                else exacts[source] = cible;
            }

            // Le modèle le plus précis d'abord : « Vider {0} dans le râtelier » avant « Vider {0} ».
            public void Terminer() => modeles.Sort((a, b) => b.Fixe.CompareTo(a.Fixe));

            public string Traduire(string texte, Action<string> manquant)
            {
                if (cache.TryGetValue(texte, out string connu)) return connu;
                string traduit = Chercher(texte, 0, manquant);
                if (cache.Count >= TailleCache) cache.Clear();
                cache[texte] = traduit;
                return traduit;
            }

            string Chercher(string texte, int profondeur, Action<string> manquant)
            {
                // Les espaces autour (les morceaux d'une phrase composée) ne font pas partie de la clé.
                string coeur = texte.Trim();
                if (coeur.Length != texte.Length)
                {
                    if (coeur.Length == 0) return texte;
                    int debut = texte.IndexOf(coeur, StringComparison.Ordinal);
                    return texte.Substring(0, debut) + Chercher(coeur, profondeur, manquant) + texte.Substring(debut + coeur.Length);
                }
                if (!ALettre(texte)) return texte;
                if (exacts.TryGetValue(texte, out string exact)) return exact;
                if (ParModele(texte, precis: true, profondeur, out string compose)) return compose;
                if (profondeur < ProfondeurMax)
                {
                    if (texte.IndexOf('\n') >= 0) return Assembler(texte.Split('\n'), "\n", profondeur, manquant);
                    if (texte.IndexOf('<') >= 0) return HorsBalises(texte, profondeur, manquant);
                    if (texte.Contains(" · ")) return Assembler(texte.Split(new[] { " · " }, StringSplitOptions.None), " · ", profondeur, manquant);
                    if (texte.Contains("    ")) return Assembler(texte.Split(new[] { "    " }, StringSplitOptions.None), "    ", profondeur, manquant);
                    // « Le cheval » : une table n'a que « le cheval ».
                    if (char.IsUpper(texte[0]))
                    {
                        string minuscule = char.ToLowerInvariant(texte[0]) + texte.Substring(1);
                        string traduit = Chercher(minuscule, ProfondeurMax, null);
                        if (traduit != minuscule) return char.ToUpperInvariant(traduit[0]) + traduit.Substring(1);
                    }
                }
                // Les modèles très courts (« {0} : {1} ») en dernier : ils prendraient tout ce qui a un deux-points avant qu'on le découpe.
                if (ParModele(texte, precis: false, profondeur, out compose)) return compose;
                manquant?.Invoke(texte);
                return texte;
            }

            bool ParModele(string texte, bool precis, int profondeur, out string compose)
            {
                compose = null;
                foreach (var modele in modeles)
                {
                    if (modele.Fixe >= FixePrecis != precis || !modele.Essayer(texte, out string[] trous)) continue;
                    // Une partie variable peut être un nom propre : elle n'est jamais « manquante ».
                    for (int i = 0; i < trous.Length; i++) if (profondeur < ProfondeurMax) trous[i] = Chercher(trous[i], profondeur + 1, null);
                    compose = modele.Ecrire(trous);
                    return true;
                }
                return false;
            }

            string Assembler(string[] morceaux, string separateur, int profondeur, Action<string> manquant)
            {
                for (int i = 0; i < morceaux.Length; i++) morceaux[i] = Chercher(morceaux[i], profondeur + 1, manquant);
                return string.Join(separateur, morceaux);
            }

            // Le texte enrichi : les balises restent, on traduit ce qu'il y a entre elles.
            string HorsBalises(string texte, int profondeur, Action<string> manquant)
            {
                var resultat = new StringBuilder(texte.Length);
                int position = 0;
                while (position < texte.Length)
                {
                    int ouverture = texte.IndexOf('<', position);
                    if (ouverture < 0) ouverture = texte.Length;
                    if (ouverture > position) resultat.Append(Chercher(texte.Substring(position, ouverture - position), profondeur + 1, manquant));
                    if (ouverture == texte.Length) break;
                    int fermeture = texte.IndexOf('>', ouverture);
                    if (fermeture < 0) fermeture = texte.Length - 1;
                    resultat.Append(texte, ouverture, fermeture - ouverture + 1);
                    position = fermeture + 1;
                }
                return resultat.ToString();
            }

            static bool ALettre(string texte)
            {
                foreach (char c in texte) if (char.IsLetter(c)) return true;
                return false;
            }
        }

        // « Vendre {0} à {1} » : les morceaux fixes, et le numéro du trou qui suit chacun (l'anglais peut les ranger autrement).
        sealed class Modele
        {
            readonly List<string> morceaux = new List<string>();
            readonly List<int> numeros = new List<int>();
            readonly string cible;

            public int Fixe { get; }

            public Modele(string source, string cible)
            {
                this.cible = cible;
                int position = 0;
                while (true)
                {
                    int ouverture = source.IndexOf('{', position);
                    int fermeture = ouverture < 0 ? -1 : source.IndexOf('}', ouverture);
                    if (fermeture < 0 || !int.TryParse(source.Substring(ouverture + 1, fermeture - ouverture - 1), out int numero)) break;
                    morceaux.Add(source.Substring(position, ouverture - position));
                    numeros.Add(numero);
                    position = fermeture + 1;
                }
                morceaux.Add(source.Substring(position));
                foreach (var morceau in morceaux) Fixe += morceau.Length;
            }

            // Pas d'expression régulière : ces essais tournent pour chaque texte nouveau (une durée change chaque seconde).
            public bool Essayer(string texte, out string[] trous)
            {
                trous = null;
                string debut = morceaux[0], fin = morceaux[morceaux.Count - 1];
                if (texte.Length < debut.Length + fin.Length || !texte.StartsWith(debut, StringComparison.Ordinal) || !texte.EndsWith(fin, StringComparison.Ordinal)) return false;
                int limite = texte.Length - fin.Length, position = debut.Length;
                var valeurs = new string[numeros.Count];
                for (int i = 1; i < morceaux.Count - 1; i++)
                {
                    int suite = texte.IndexOf(morceaux[i], position, StringComparison.Ordinal);
                    if (suite < 0 || suite > limite) return false;
                    valeurs[i - 1] = texte.Substring(position, suite - position);
                    position = suite + morceaux[i].Length;
                }
                if (position > limite) return false;
                valeurs[valeurs.Length - 1] = texte.Substring(position, limite - position);
                trous = new string[numeros.Count];
                for (int i = 0; i < valeurs.Length; i++) trous[Mathf.Clamp(numeros[i], 0, trous.Length - 1)] = valeurs[i];
                return true;
            }

            public string Ecrire(string[] trous)
            {
                string texte = cible;
                for (int i = 0; i < trous.Length; i++) texte = texte.Replace("{" + i + "}", trous[i]);
                return texte;
            }
        }
    }
}
