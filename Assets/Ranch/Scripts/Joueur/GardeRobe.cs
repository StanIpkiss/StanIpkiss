using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Ranch
{
    // La GARDE-ROBE du joueur (2026-11-11, Benjamin : « quand le joueur achète une tenue, son ancienne tenue ne disparaît pas : il faut
    // que ça sauvegarde ; toutes les tenues achetées, récupérées, gagnées seront visibles dans une armoire, où il pourra s'habiller »).
    //  - les vêtements qu'il POSSÈDE (chapeaux, hauts, pantalons, chaussures, lunettes ; reconnus par leur emplacement et leur nom dans le
    //    catalogue des pièces) ;
    //  - la TENUE qu'il porte (ces cinq emplacements et leurs couleurs ; la tête, les cheveux, la peau… restent ceux de sa fiche de base).
    // Écrite tout de suite à chaque changement dans Application.persistentDataPath/garde_robe.json (la carte principale n'a pas encore
    // de sauvegarde de partie : celle-ci marche partout) ; relue au premier besoin de chaque Play. DANS L'ÉDITEUR : rien sur le disque
    // (essais) sauf si ReglagesRanch.sauverGardeRobeDansEditeur est coché ; sauvegardeActive décoché : rien n'est lu ni écrit. Au tout début : il possède ce que porte sa fiche de base (catalogue.ficheJoueur).
    // Pour plus tard : un vêtement gagné ou récupéré → GardeRobe.Donner(piece).
    public static class GardeRobe
    {
        public static readonly CataloguePiecesPnj.Emplacement[] Vetements =
        {
            CataloguePiecesPnj.Emplacement.Chapeau, CataloguePiecesPnj.Emplacement.Haut, CataloguePiecesPnj.Emplacement.Pantalon,
            CataloguePiecesPnj.Emplacement.Chaussures, CataloguePiecesPnj.Emplacement.Lunettes,
        };

        [Serializable]
        class Porte
        {
            public string emplacement, piece;   // piece vide : rien à cet emplacement
            public Color couleur;
        }

        [Serializable]
        class Donnees
        {
            public int version = 2;   // 2 : chaque vêtement possédé avec sa couleur
            public List<string> possedes = new List<string>();   // « Emplacement/nom »
            public List<Porte> tenue = new List<Porte>();
            public bool tenueSauvee;
        }

        static Donnees donnees;
        static ProfilPnj tenue;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() { donnees = null; tenue = null; }

        static string Fichier => Path.Combine(Application.persistentDataPath, "garde_robe.json");
        // Sur le disque : dans le jeu (build) ; dans l'éditeur, seulement si « Sauver la garde-robe dans l'éditeur » est coché (2026-11-11,
        // Benjamin : « je suis en mode debug, je teste, j'achète : il ne faut pas que ça me fasse des fichiers ») ; jamais si la
        // sauvegarde est coupée (sauvegardeActive).
        static bool Active
        {
            get
            {
                var r = ReglagesRanch.Charges;
                if (r && !r.sauvegardeActive) return false;
                return !Application.isEditor || (r && r.sauverGardeRobeDansEditeur);
            }
        }

        // Un vêtement possédé = une pièce DANS UNE COULEUR (2026-11-11, Benjamin : « il peut acheter un haut vert, et le même haut d'une autre
        // couleur, mais pas deux fois la même couleur ») : « Emplacement/nom/couleur » ; « origine » = sa couleur d'origine (aussi les
        // lunettes et les chapeaux de cowboy, qui n'ont pas de couleur à choisir).
        static string Cle(CataloguePiecesPnj.Emplacement e, GameObject piece, string teinte) => $"{e}/{piece.name}/{teinte}";
        static string Prefixe(CataloguePiecesPnj.Emplacement e, GameObject piece) => $"{e}/{piece.name}/";

        public static string Teinte(CataloguePiecesPnj cat, CataloguePiecesPnj.Emplacement e, GameObject piece, Color couleur) =>
            couleur.a <= 0f || e == CataloguePiecesPnj.Emplacement.Lunettes ? "origine" : ColorUtility.ToHtmlStringRGB(couleur);   // (cowboy : par couleur aussi, 2026-11-12)

        static Donnees Lire()
        {
            if (donnees != null) return donnees;
            donnees = new Donnees();
            if (!Active || !File.Exists(Fichier)) return donnees;
            try { donnees = JsonUtility.FromJson<Donnees>(File.ReadAllText(Fichier)) ?? new Donnees(); }
            catch (Exception e)
            {
                Debug.LogError($"Ranch : garde-robe illisible ({Fichier}) : {e.Message}. Gardée en .illisible, la garde-robe repart de zéro.");
                try { File.Copy(Fichier, Fichier + ".illisible", true); } catch (Exception) { }
                donnees = new Donnees();
            }
            return donnees;
        }

        static void Ecrire()
        {
            if (!Active || donnees == null) return;
            try
            {
                string temporaire = Fichier + ".tmp";
                File.WriteAllText(temporaire, JsonUtility.ToJson(donnees, true));
                if (File.Exists(Fichier)) File.Replace(temporaire, Fichier, Fichier + ".bak");
                else File.Move(temporaire, Fichier);
            }
            catch (Exception e) { Debug.LogError($"Ranch : la garde-robe n'a pas pu être sauvegardée ({Fichier}) : {e.Message}"); }
        }

        // L'emplacement d'une pièce dans le catalogue (Aucun : ce n'est pas un vêtement vendu).
        public static CataloguePiecesPnj.Emplacement EmplacementDe(CataloguePiecesPnj cat, GameObject piece)
        {
            if (!cat || !piece) return CataloguePiecesPnj.Emplacement.Aucun;
            foreach (var e in Vetements)
            {
                var pieces = cat.PiecesDe(e);
                if (pieces != null && Array.IndexOf(pieces, piece) >= 0) return e;
            }
            return CataloguePiecesPnj.Emplacement.Aucun;
        }

        // Possède-t-il ce vêtement DANS CETTE COULEUR ? (« Aucun » : toujours.)
        public static bool Possede(CataloguePiecesPnj cat, GameObject piece, Color couleur)
        {
            if (!piece) return true;
            var e = EmplacementDe(cat, piece);
            return e != CataloguePiecesPnj.Emplacement.Aucun && Lire().possedes.Contains(Cle(e, piece, Teinte(cat, e, piece, couleur)));
        }

        // Le possède-t-il dans au moins une couleur ?
        public static bool PossedeUneCouleur(CataloguePiecesPnj cat, GameObject piece)
        {
            if (!piece) return true;
            var e = EmplacementDe(cat, piece);
            if (e == CataloguePiecesPnj.Emplacement.Aucun) return false;
            string debut = Prefixe(e, piece);
            foreach (var cle in Lire().possedes) if (cle.StartsWith(debut)) return true;
            return false;
        }

        // Les couleurs dans lesquelles il possède ce vêtement (Color.clear : sa couleur d'origine).
        public static List<Color> CouleursPossedees(CataloguePiecesPnj cat, GameObject piece)
        {
            var liste = new List<Color>();
            var e = EmplacementDe(cat, piece);
            if (e == CataloguePiecesPnj.Emplacement.Aucun) return liste;
            string debut = Prefixe(e, piece);
            foreach (var cle in Lire().possedes)
            {
                if (!cle.StartsWith(debut)) continue;
                string teinte = cle.Substring(debut.Length);
                if (teinte == "origine") liste.Add(Color.clear);
                else if (ColorUtility.TryParseHtmlString("#" + teinte, out var c)) liste.Add(new Color(c.r, c.g, c.b, 1f));
            }
            return liste;
        }

        // Un vêtement de plus, dans cette couleur (acheté, gagné, récupéré) : sauvegardé tout de suite.
        public static void Donner(CataloguePiecesPnj cat, GameObject piece, Color couleur)
        {
            var e = EmplacementDe(cat, piece);
            if (e == CataloguePiecesPnj.Emplacement.Aucun) return;
            var d = Lire();
            string cle = Cle(e, piece, Teinte(cat, e, piece, couleur));
            if (d.possedes.Contains(cle)) return;
            d.possedes.Add(cle);
            Ecrire();
        }

        // Les vêtements qu'il possède à cet emplacement, dans au moins une couleur (dans l'ordre du catalogue) : ce que montre l'armoire.
        public static List<GameObject> Possedes(CataloguePiecesPnj cat, CataloguePiecesPnj.Emplacement e)
        {
            var liste = new List<GameObject>();
            foreach (var piece in cat ? cat.PiecesDe(e) ?? new GameObject[0] : new GameObject[0])
                if (piece && PossedeUneCouleur(cat, piece)) liste.Add(piece);
            return liste;
        }

        // La tenue qu'il porte : sa fiche de base (tête, cheveux, peau…), habillée de sa tenue sauvegardée. Faite une fois par Play.
        public static ProfilPnj Tenue(CataloguePiecesPnj cat)
        {
            if (tenue) return tenue;
            if (!cat) return null;
            tenue = cat.ficheJoueur ? UnityEngine.Object.Instantiate(cat.ficheJoueur) : ScriptableObject.CreateInstance<ProfilPnj>();
            tenue.name = "Tenue du joueur";
            tenue.catalogue = cat;
            if (!cat.ficheJoueur) tenue.TirerAuHasard(UnityEngine.Random.Range(1, int.MaxValue));
            var d = Lire();
            if (d.tenueSauvee)
            {
                foreach (var porte in d.tenue)
                {
                    if (!Enum.TryParse(porte.emplacement, out CataloguePiecesPnj.Emplacement e)) continue;
                    GameObject piece = null;
                    if (!string.IsNullOrEmpty(porte.piece))
                        foreach (var p in cat.PiecesDe(e) ?? new GameObject[0])
                            if (p && p.name == porte.piece) { piece = p; break; }
                    if (!string.IsNullOrEmpty(porte.piece) && !piece) continue;   // une pièce qui n'existe plus : on garde celle de base
                    tenue.Mettre(e, piece);
                    if (e != CataloguePiecesPnj.Emplacement.Lunettes) tenue.MettreCouleurVetement(e, porte.couleur);
                }
            }
            else
            {
                // tout début : ce que porte sa fiche de base est à lui, dans ses couleurs
                bool change = false;
                foreach (var e in Vetements)
                {
                    var piece = tenue.PieceDe(e);
                    if (!piece) continue;
                    var couleur = e == CataloguePiecesPnj.Emplacement.Lunettes ? Color.clear : tenue.CouleurVetement(e);
                    string cle = Cle(e, piece, Teinte(cat, e, piece, couleur));
                    if (!d.possedes.Contains(cle)) { d.possedes.Add(cle); change = true; }
                }
                if (change) Ecrire();
            }
            return tenue;
        }

        // Il garde cette tenue (achat, armoire) : sauvegardée tout de suite.
        public static void Porter(ProfilPnj nouvelle)
        {
            if (!nouvelle) return;
            if (tenue && tenue != nouvelle) UnityEngine.Object.Destroy(tenue);
            tenue = nouvelle;
            var d = Lire();
            d.tenue.Clear();
            foreach (var e in Vetements)
            {
                var piece = nouvelle.PieceDe(e);
                d.tenue.Add(new Porte
                {
                    emplacement = e.ToString(),
                    piece = piece ? piece.name : "",
                    couleur = e == CataloguePiecesPnj.Emplacement.Lunettes ? Color.clear : nouvelle.CouleurVetement(e),
                });
            }
            d.tenueSauvee = true;
            Ecrire();
        }

#if UNITY_EDITOR
        [UnityEditor.MenuItem("Ranch/Effacer la garde-robe du joueur (vêtements possédés et tenue)")]
        static void Effacer()
        {
            if (File.Exists(Fichier)) File.Delete(Fichier);
            donnees = null;
            tenue = null;
            Debug.Log($"Ranch : garde-robe effacée ({Fichier}).");
        }
#endif
    }
}
