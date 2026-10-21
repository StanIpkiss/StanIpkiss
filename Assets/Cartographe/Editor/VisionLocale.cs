using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace Cartographe.Editeur
{
    // Lit une image de référence avec un modèle de vision qui tourne sur la machine (Ollama, gratuit, privé) et en
    // tire le croquis de la ville (GenerateurVille). Deux questions au modèle, sortie JSON contrainte par schéma :
    // 1) l'image quadrillée (cases repérées « rangée-colonne ») → la catégorie de chaque case ;
    // 2) l'image seule → les points où les routes principales sortent de la carte (→ X sur les bords).
    // Puis l'eau et la forêt sont corrigées d'après les couleurs, plus fiables que le modèle pour ça.
    // Aucun token, aucune clé. Testé avec qwen3-vl:4b-instruct (la variante « thinking » part dans des monologues et
    // rend du vide : la variante instruct est indispensable).
    public static class VisionLocale
    {
        public const string CleUrl = "Cartographe.Ollama.Url", CleModele = "Cartographe.Ollama.Modele";
        public const string UrlParDefaut = "http://localhost:11434", ModeleParDefaut = "qwen3-vl:4b-instruct";

        public static string Url => EditorPrefs.GetString(CleUrl, UrlParDefaut).TrimEnd('/');
        public static string Modele => EditorPrefs.GetString(CleModele, ModeleParDefaut);

        // Les catégories : le mot que le modèle choisit, la lettre du croquis, le sens donné au modèle.
        static readonly (string mot, char lettre, string sens)[] Categories =
        {
            ("downtown", 'D', "dense main street: shops, bigger buildings, church, town hall"),
            ("houses", 'H', "residential: houses with gardens, suburban streets"),
            ("commercial", 'C', "supermarket, big parking lots, motel, warehouses, industrial"),
            ("highway_services", 'S', "gas station, diner, roadside shops at the town entrance"),
            ("farm", 'R', "ranch or farm: barns, silos, pastures, fields"),
            ("forest", 'F', "dense trees"),
            ("park", 'P', "park, sports field, cemetery, lawn"),
            ("lake", 'L', "lake or pond"),
            ("river", '~', "a river crosses this cell"),
            ("other", '.', "bare land, rocks, grass, mountains, nothing built, and any title, legend or text panel"),
        };

        [Serializable] class ReponseChat { public MessageChat message; public string error; public string done_reason; }
        [Serializable] class MessageChat { public string content; }
        [Serializable] class ReponseTags { public ModeleTag[] models; }
        [Serializable] class ModeleTag { public string name; }

        // Les modèles disponibles sur le serveur local, ou une explication si on ne le joint pas.
        public static bool Modeles(out string[] noms, out string probleme)
        {
            noms = new string[0];
            probleme = "";
            try
            {
                using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
                string json = client.GetStringAsync(Url + "/api/tags").GetAwaiter().GetResult();
                var tags = JsonUtility.FromJson<ReponseTags>(json);
                var liste = new List<string>();
                if (tags?.models != null) foreach (var m in tags.models) liste.Add(m.name);
                noms = liste.ToArray();
                return true;
            }
            catch (Exception e)
            {
                probleme = $"Ollama ne répond pas sur {Url} ({e.GetBaseException().Message}). Installe-le (ollama.com), lance-le, puis « ollama pull {Modele} ».";
                return false;
            }
        }

        // Le croquis lu sur l'image. « progression » reçoit un message et une fraction entre chaque étape. Lève une
        // exception si le modèle ne répond pas ou ne donne rien d'exploitable (sa réponse brute est dans le message).
        public static CroquisJson Lire(Texture2D image, int colonnes, int lignes, Action<string, float> progression, out string compteRendu)
        {
            var croquis = GenerateurVille.Vide(colonnes, lignes);
            var bilan = new StringBuilder();

            // 1) La grille.
            progression?.Invoke("Le modèle lit les quartiers (10 à 30 s)…", 0.15f);
            var quadrillee = AvecGrille(image, colonnes, lignes, 1024);
            byte[] png = quadrillee.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(quadrillee);
            var cases = new List<string>();
            for (int j = 0; j < lignes; j++) for (int i = 0; i < colonnes; i++) cases.Add($"{j + 1}-{i + 1}");
            var mots = new List<string>();
            foreach (var c in Categories) mots.Add(c.mot);
            var schema = new StringBuilder("{\"type\":\"object\",\"properties\":{");
            for (int k = 0; k < cases.Count; k++)
                schema.Append(k > 0 ? "," : "").Append(Guillemets(cases[k])).Append(":{\"type\":\"string\",\"enum\":").Append(Liste(mots)).Append('}');
            schema.Append("},\"required\":").Append(Liste(cases)).Append('}');
            var legende = new StringBuilder();
            foreach (var c in Categories) legende.Append(c.mot).Append(" = ").Append(c.sens).Append('\n');
            string prompt =
                $"This is a top-down map of a small town. A white grid divides it into {lignes} rows and {colonnes} columns; each cell carries its label " +
                $"'row-column' in its top-left corner, from 1-1 (top-left) to {lignes}-{colonnes} (bottom-right). For EACH cell pick the ONE category " +
                "that covers most of the cell:\n" + legende + "Answer as a JSON object mapping every cell label to its category.";
            string reponse = Chat(prompt, png, schema.ToString(), 1500);
            bilan.AppendLine("Réponse du modèle (quartiers) : " + reponse);
            int lues = 0;
            foreach (Match m in Regex.Matches(reponse, "\"(\\d+)-(\\d+)\"\\s*:\\s*\"([a-z_]+)\""))
            {
                int j = int.Parse(m.Groups[1].Value) - 1, i = int.Parse(m.Groups[2].Value) - 1;
                char lettre = Lettre(m.Groups[3].Value);
                if (i < 0 || j < 0 || i >= colonnes || j >= lignes) continue;
                GenerateurVille.Poser(croquis, i, j, lettre);
                lues++;
            }
            if (lues < cases.Count / 2) throw new Exception("Le modèle n'a pas décrit la grille. Sa réponse : " + reponse);

            // 2) L'eau et la forêt d'après les couleurs.
            progression?.Invoke("Eau et forêt d'après les couleurs…", 0.55f);
            CorrigerParCouleurs(croquis, image);

            // 3) Les sorties de route.
            progression?.Invoke("Le modèle cherche les routes qui sortent de la carte…", 0.65f);
            var carree = EnCarre(image, 1000, out int largeurUtile, out int hauteurUtile);
            png = carree.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(carree);
            string schemaPoints = "{\"type\":\"array\",\"items\":{\"type\":\"object\",\"properties\":{\"label\":{\"type\":\"string\",\"enum\":[\"road_exit\"]}," +
                                  "\"point_2d\":{\"type\":\"array\",\"items\":{\"type\":\"integer\"},\"minItems\":2,\"maxItems\":2}},\"required\":[\"label\",\"point_2d\"]}}";
            string reponsePoints = "";
            try
            {
                reponsePoints = Chat("This is a top-down map of a small town (the dark grey band is outside the map). Mark the points where the MAIN roads leave the map " +
                                     "through its edges. Output a JSON array of objects {\"label\": \"road_exit\", \"point_2d\": [x, y]}, one per road crossing the edge of the map.",
                    png, schemaPoints, 400);
            }
            catch (Exception e)
            {
                bilan.AppendLine("Sorties de route non lues : " + e.Message);
            }
            bilan.AppendLine("Réponse du modèle (sorties) : " + reponsePoints);
            int sorties = 0;
            foreach (Match m in Regex.Matches(reponsePoints, "\"point_2d\"\\s*:\\s*\\[\\s*(\\d+)\\s*,\\s*(\\d+)\\s*\\]"))
            {
                float x = int.Parse(m.Groups[1].Value), y = int.Parse(m.Groups[2].Value);
                int i = Mathf.Clamp(Mathf.FloorToInt(x / largeurUtile * colonnes), 0, colonnes - 1);
                int j = Mathf.Clamp(Mathf.FloorToInt(y / hauteurUtile * lignes), 0, lignes - 1);
                // Un point pas tout à fait au bord est poussé sur le bord le plus proche.
                int gauche = i, droite = colonnes - 1 - i, haut = j, bas = lignes - 1 - j;
                int plusProche = Mathf.Min(Mathf.Min(gauche, droite), Mathf.Min(haut, bas));
                if (plusProche == gauche) i = 0;
                else if (plusProche == droite) i = colonnes - 1;
                else if (plusProche == haut) j = 0;
                else j = lignes - 1;
                GenerateurVille.Poser(croquis, i, j, 'X');
                sorties++;
            }
            if (sorties == 0)
            {
                // Une ville a toujours un accès : à défaut, une route par le milieu du bord haut et du bord bas.
                GenerateurVille.Poser(croquis, colonnes / 2, 0, 'X');
                GenerateurVille.Poser(croquis, colonnes / 2, lignes - 1, 'X');
                bilan.AppendLine("Aucune sortie de route trouvée : deux entrées posées par défaut (haut et bas).");
            }
            progression?.Invoke("Croquis prêt.", 0.8f);
            compteRendu = bilan.ToString();
            return croquis;
        }

        // Une question au modèle (API chat, sans réflexion, sortie contrainte par « schema ») : le texte rendu.
        static string Chat(string prompt, byte[] png, string schema, int maxJetons)
        {
            string requete = "{\"model\":" + Guillemets(Modele) + ",\"messages\":[{\"role\":\"user\",\"content\":" + Guillemets(prompt) +
                             ",\"images\":[\"" + Convert.ToBase64String(png) + "\"]}],\"stream\":false,\"think\":false,\"format\":" + schema +
                             ",\"options\":{\"temperature\":0,\"num_ctx\":8192,\"num_predict\":" + maxJetons + "}}";
            using var client = new HttpClient { Timeout = TimeSpan.FromMinutes(10) };
            var contenu = new StringContent(requete, Encoding.UTF8, "application/json");
            var http = client.PostAsync(Url + "/api/chat", contenu).GetAwaiter().GetResult();
            string json = http.Content.ReadAsStringAsync().GetAwaiter().GetResult();
            if (!http.IsSuccessStatusCode) throw new Exception($"Ollama a répondu {(int)http.StatusCode} : {json}");
            var reponse = JsonUtility.FromJson<ReponseChat>(json);
            if (!string.IsNullOrEmpty(reponse?.error)) throw new Exception("Ollama : " + reponse.error);
            return reponse?.message?.content ?? "";
        }

        static string Guillemets(string s) => "\"" + s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n").Replace("\r", "") + "\"";

        static string Liste(List<string> mots)
        {
            var sb = new StringBuilder("[");
            for (int k = 0; k < mots.Count; k++) sb.Append(k > 0 ? "," : "").Append(Guillemets(mots[k]));
            return sb.Append(']').ToString();
        }

        static char Lettre(string mot)
        {
            foreach (var c in Categories) if (c.mot == mot) return c.lettre;
            return '.';
        }

        // L'eau et la forêt d'après les couleurs (calibrées sur les plans rendus par IA : eau bleu-vert, forêt sombre) :
        // une case surtout en eau devient eau même si le modèle y a vu autre chose ; une case que le modèle dit en eau
        // sans une goutte dedans redevient « rien » ; une case très sombre devient forêt. Puis l'eau est partagée en
        // rivières (un ruban qui touche deux bords) et lacs (le reste).
        public static void CorrigerParCouleurs(CroquisJson croquis, Texture2D image)
        {
            var pixels = image.GetPixels32();
            int W = image.width, H = image.height, cols = croquis.colonnes, rows = croquis.lignes;
            var eau = new float[cols, rows];
            for (int j = 0; j < rows; j++)
                for (int i = 0; i < cols; i++)
                {
                    int x0 = i * W / cols, x1 = (i + 1) * W / cols, y0 = j * H / rows, y1 = (j + 1) * H / rows;
                    int total = 0, bleu = 0, sombre = 0;
                    for (int y = y0; y < y1; y += 2)
                        for (int x = x0; x < x1; x += 2)
                        {
                            var c = pixels[x + (H - 1 - y) * W];
                            total++;
                            if (c.b > 55 && c.b < 170 && c.b > c.r + 15 && c.b >= c.g - 8 && c.b < c.g + 60) bleu++;
                            else if (Mathf.Max(c.r, Mathf.Max(c.g, c.b)) < 75 && c.g >= c.r - 2 && c.g >= c.b - 10) sombre++;
                        }
                    if (total == 0) continue;
                    eau[i, j] = bleu / (float)total;
                    char actuel = GenerateurVille.Case(croquis, i, j);
                    bool ditEau = actuel == '~' || actuel == 'L';
                    if (eau[i, j] >= 0.3f) GenerateurVille.Poser(croquis, i, j, '~');
                    else if (ditEau && eau[i, j] < 0.05f) GenerateurVille.Poser(croquis, i, j, '.');
                    else if (sombre >= total * 0.5f || (sombre >= total * 0.3f && actuel == '.')) GenerateurVille.Poser(croquis, i, j, 'F');
                }

            // Rivière ou lac : composante d'eau (4 voisins) qui touche deux bords différents → rivière, sinon lac.
            var vue = new bool[cols, rows];
            for (int j = 0; j < rows; j++)
                for (int i = 0; i < cols; i++)
                {
                    char c = GenerateurVille.Case(croquis, i, j);
                    if (vue[i, j] || (c != '~' && c != 'L')) continue;
                    var composante = new List<(int i, int j)>();
                    var pile = new Stack<(int i, int j)>();
                    pile.Push((i, j));
                    vue[i, j] = true;
                    bool nord = false, sud = false, ouest = false, est = false;
                    while (pile.Count > 0)
                    {
                        var p = pile.Pop();
                        composante.Add(p);
                        nord |= p.j == 0; sud |= p.j == rows - 1; ouest |= p.i == 0; est |= p.i == cols - 1;
                        foreach (var (di, dj) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                        {
                            int ni = p.i + di, nj = p.j + dj;
                            if (ni < 0 || nj < 0 || ni >= cols || nj >= rows || vue[ni, nj]) continue;
                            char v = GenerateurVille.Case(croquis, ni, nj);
                            if (v != '~' && v != 'L') continue;
                            vue[ni, nj] = true;
                            pile.Push((ni, nj));
                        }
                    }
                    int bords = (nord ? 1 : 0) + (sud ? 1 : 0) + (ouest ? 1 : 0) + (est ? 1 : 0);
                    char lettre = bords >= 2 ? '~' : 'L';
                    foreach (var p in composante) GenerateurVille.Poser(croquis, p.i, p.j, lettre);
                }
        }

        // L'image réduite à « largeurMax » px, avec la grille et le repère « rangée-colonne » de chaque case.
        static Texture2D AvecGrille(Texture2D source, int colonnes, int lignes, int largeurMax)
        {
            int W = Mathf.Min(source.width, largeurMax), H = Mathf.RoundToInt(source.height * (W / (float)source.width));
            var src = source.GetPixels32();
            var dst = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                    dst[x + y * W] = src[x * source.width / W + (y * source.height / H) * source.width];
            var blanc = new Color32(255, 255, 255, 255);
            var noir = new Color32(0, 0, 0, 255);
            void Point(int x, int y, Color32 c) { if (x >= 0 && y >= 0 && x < W && y < H) dst[x + y * W] = c; }
            for (int i = 1; i < colonnes; i++)
            {
                int x = i * W / colonnes;
                for (int y = 0; y < H; y++) { Point(x, y, blanc); Point(x + 1, y, blanc); }
            }
            for (int j = 1; j < lignes; j++)
            {
                int y = j * H / lignes;
                for (int x = 0; x < W; x++) { Point(x, y, blanc); Point(x, y + 1, blanc); }
            }
            // Le repère en haut à gauche de chaque case (les lignes de texture partent du bas : la rangée 1 est en y élevé).
            int echelle = Mathf.Max(2, W / 400);
            for (int j = 0; j < lignes; j++)
                for (int i = 0; i < colonnes; i++)
                    Texte($"{j + 1}-{i + 1}", i * W / colonnes + 4, H - 1 - j * H / lignes - 4 - 5 * echelle, echelle, Point, blanc, noir);
            var texture = new Texture2D(W, H, TextureFormat.RGBA32, false);
            texture.SetPixels32(dst);
            texture.Apply();
            return texture;
        }

        // L'image dans un carré de « taille » px, collée en haut à gauche sur fond gris sombre : les coordonnées que
        // rend le modèle (0 à 1000) valent alors des pixels. « largeurUtile » / « hauteurUtile » = la part occupée.
        static Texture2D EnCarre(Texture2D source, int taille, out int largeurUtile, out int hauteurUtile)
        {
            float s = taille / (float)Mathf.Max(source.width, source.height);
            largeurUtile = Mathf.RoundToInt(source.width * s);
            hauteurUtile = Mathf.RoundToInt(source.height * s);
            var src = source.GetPixels32();
            var dst = new Color32[taille * taille];
            var gris = new Color32(40, 40, 40, 255);
            for (int k = 0; k < dst.Length; k++) dst[k] = gris;
            for (int y = 0; y < hauteurUtile; y++)
                for (int x = 0; x < largeurUtile; x++)
                    dst[x + (taille - 1 - y) * taille] = src[x * source.width / largeurUtile + (source.height - 1 - y * source.height / hauteurUtile) * source.width];
            var texture = new Texture2D(taille, taille, TextureFormat.RGBA32, false);
            texture.SetPixels32(dst);
            texture.Apply();
            return texture;
        }

        // Une police de 3 × 5 points (chiffres et tiret), dessinée en gros sur fond noir.
        static readonly Dictionary<char, string[]> Police = new Dictionary<char, string[]>
        {
            ['0'] = new[] { "111", "101", "101", "101", "111" }, ['1'] = new[] { "010", "110", "010", "010", "111" }, ['2'] = new[] { "111", "001", "111", "100", "111" },
            ['3'] = new[] { "111", "001", "111", "001", "111" }, ['4'] = new[] { "101", "101", "111", "001", "001" }, ['5'] = new[] { "111", "100", "111", "001", "111" },
            ['6'] = new[] { "111", "100", "111", "101", "111" }, ['7'] = new[] { "111", "001", "010", "010", "010" }, ['8'] = new[] { "111", "101", "111", "101", "111" },
            ['9'] = new[] { "111", "101", "111", "001", "111" }, ['-'] = new[] { "000", "000", "111", "000", "000" },
        };

        static void Texte(string texte, int x, int yBas, int echelle, Action<int, int, Color32> point, Color32 encre, Color32 fond)
        {
            int largeur = texte.Length * 4 * echelle + 2 * echelle, hauteur = 5 * echelle + 2 * echelle;
            for (int dy = -echelle; dy < hauteur - echelle; dy++) for (int dx = -echelle; dx < largeur - echelle; dx++) point(x + dx, yBas + dy, fond);
            for (int k = 0; k < texte.Length; k++)
            {
                if (!Police.TryGetValue(texte[k], out var glyphe)) continue;
                for (int ligne = 0; ligne < 5; ligne++)
                    for (int colonne = 0; colonne < 3; colonne++)
                        if (glyphe[ligne][colonne] == '1')
                            for (int sy = 0; sy < echelle; sy++)
                                for (int sx = 0; sx < echelle; sx++)
                                    point(x + (k * 4 + colonne) * echelle + sx, yBas + (4 - ligne) * echelle + sy, encre);
            }
        }
    }
}
