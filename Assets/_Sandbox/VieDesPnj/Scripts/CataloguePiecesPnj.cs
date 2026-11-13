using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Les pièces d'habillage des PNJ (pack Modular Man : même squelette que le joueur) et les chances de chacune.
    // Un catalogue = un style ; plus tard, un catalogue par région de la carte (Docs/Pnj.md).
    // Rempli par « Ranch > PNJ > Préparer l'essai des apparences » (seulement les listes vides : ce qu'on y règle à la main est gardé).
    [CreateAssetMenu(menuName = "Ranch/PNJ/Catalogue de pièces", fileName = "CataloguePiecesPnj")]
    public class CataloguePiecesPnj : ScriptableObject
    {
        [Tooltip("Le personnage modulable (prefab PnjModulaire) : pour la cabine d'essayage.")]
        public GameObject prefabPersonnage;
        [Tooltip("La tenue de départ du joueur dans la cabine d'essayage (vide : une tenue au hasard).")]
        public ProfilPnj ficheJoueur;

        [Header("Toujours portés")]
        public GameObject[] tetes;
        public GameObject[] hauts;
        public GameObject[] pantalons;
        public GameObject[] chaussures;

        [Header("Selon les chances")]
        public GameObject[] chapeaux;
        public GameObject[] cheveux;
        public GameObject[] barbes;
        public GameObject[] lunettes;

        [Tooltip("Les chapeaux de cowboy de Benjamin (HatsCowBoy.blend, export_chapeaux_pnj.py) : couleurs propres, gardées telles quelles.")]
        public GameObject[] chapeauxCowboy;

        [Header("Chances (0 à 1)")]
        [Tooltip("Un chapeau du pack contient déjà des cheveux, et les cheveux du pack traversent les chapeaux de cowboy : avec un chapeau, pas de pièce « cheveux ».")]
        [Range(0f, 1f)] public float chanceChapeau = 0.35f;
        [Tooltip("Parmi les PNJ à chapeau : part de chapeaux de cowboy (le reste : chapeaux du pack).")]
        [Range(0f, 1f)] public float partCowboy = 0.5f;
        [Tooltip("Sans chapeau : chance d'être chauve.")]
        [Range(0f, 1f)] public float chanceChauve = 0.1f;
        [Range(0f, 1f)] public float chanceBarbe = 0.5f;
        [Range(0f, 1f)] public float chanceLunettes = 0.15f;

        [Header("Couleurs (tirées au hasard pour chaque PNJ)")]
        [Tooltip("Copie lisible de la palette du pack (Joueur_Couleurs.png) : chaque sommet y lit sa couleur d'origine.")]
        public Texture2D palette;
        [Tooltip("Matériau à couleurs de sommets (shader Ranch/CouleurSommets).")]
        public Material materiauCouleurs;
        public Color[] peaux;
        [Tooltip("Cheveux, barbe, sourcils et cheveux sous le chapeau.")]
        public Color[] couleursCheveux;
        [Tooltip("À partir de cette teinte de peau (n° dans « peaux », 0 = la première), les cheveux sont tirés dans la liste « peau foncée ».")]
        public int peauFonceeDes = 4;
        [Tooltip("Cheveux des peaux foncées : noir, bruns, gris, blanc.")]
        public Color[] couleursCheveuxPeauFoncee;
        [Tooltip("Couleur principale d'un haut (les détails gardent la leur).")]
        public Color[] couleursHauts;
        public Color[] couleursPantalons;
        public Color[] couleursChaussures;
        public Color[] couleursChapeaux;
        // Un coloris de chapeau de cowboy (2026-11-12, Benjamin : « la couleur du chapeau et la couleur des éléments décoratifs : dans la
        // boutique ça doit prendre en compte les deux ») : le feutre + les ornements. Pastille coupée en deux dans la boutique.
        [System.Serializable]
        public struct ColorisCowboy
        {
            [Tooltip("Le feutre (calotte + bord). Il sert aussi à reconnaître le coloris (sauvegarde, garde-robe) : deux coloris n'ont jamais le même feutre.")]
            public Color feutre;
            [Tooltip("Les ornements : ruban, tresse, cuir, cordon, concho (le métal garde le sien). Leurs nuances (brins clairs et foncés, tranches) suivent.")]
            public Color ornement;
            public ColorisCowboy(Color32 f, Color32 o) { feutre = f; ornement = o; }
        }

        [Tooltip("Les coloris des chapeaux de cowboy : feutre + ornements. Départ : les coloris de Blender (Sable, Marron clair, Marron foncé, Noir) + gris fumée, crème, bordeaux.")]
        public ColorisCowboy[] colorisCowboy =
        {
            new ColorisCowboy(new Color32(0xC8, 0xA2, 0x6E, 0xFF), new Color32(0x5E, 0x3B, 0x22, 0xFF)),   // sable, ruban brun
            new ColorisCowboy(new Color32(0xCC, 0x9A, 0x66, 0xFF), new Color32(0x8A, 0x5A, 0x2B, 0xFF)),   // marron clair, ambre
            new ColorisCowboy(new Color32(0x7E, 0x45, 0x28, 0xFF), new Color32(0x24, 0x1C, 0x17, 0xFF)),   // marron foncé, presque noir
            new ColorisCowboy(new Color32(0x2E, 0x29, 0x25, 0xFF), new Color32(0x5A, 0x3A, 0x24, 0xFF)),   // noir, brun
            new ColorisCowboy(new Color32(0x6E, 0x6A, 0x66, 0xFF), new Color32(0x23, 0x20, 0x1E, 0xFF)),   // gris fumée, noir
            new ColorisCowboy(new Color32(0xE6, 0xD6, 0xB8, 0xFF), new Color32(0x6B, 0x41, 0x28, 0xFF)),   // crème, brun
            new ColorisCowboy(new Color32(0x6A, 0x2A, 0x2A, 0xFF), new Color32(0x1E, 0x1A, 0x18, 0xFF)),   // bordeaux, noir
        };

        // L'ornement qui va avec ce feutre (Color.clear : pas un coloris du catalogue, les ornements gardent leur couleur).
        public Color OrnementCowboy(Color feutre)
        {
            if (feutre.a <= 0f || colorisCowboy == null) return Color.clear;
            foreach (var c in colorisCowboy)
                if (Mathf.Abs(c.feutre.r - feutre.r) + Mathf.Abs(c.feutre.g - feutre.g) + Mathf.Abs(c.feutre.b - feutre.b) < 0.01f)
                    return c.ornement.a > 0f ? c.ornement : Color.clear;
            return Color.clear;
        }

        // La peau et les cheveux d'origine du pack, MESURÉS dans la palette par le menu (la plus fréquente d'une tête, d'une pièce de
        // cheveux) : notées à la main, elles ne tombaient pas juste et la peau n'était pas reconnue (visage foncé, bras couleur
        // de vêtement, 2026-11-09).
        [HideInInspector] public Color peauDuPack;
        [HideInInspector] public Color cheveuxDuPack;

        // Un métal des chapeaux de cowboy : reconnu à la couleur de ses sommets, dessiné avec son vrai matériau (reflet).
        [System.Serializable]
        public struct Metal
        {
            public string nom;
            [Tooltip("Couleur du matériau dans Blender (celle cuite dans les sommets).")]
            public Color couleur;
            [Tooltip("Matériau métal (URP Lit), créé par le menu.")]
            public Material materiau;
        }

        [Header("Métaux des chapeaux de cowboy")]
        [Tooltip("Valeurs de HatsCowBoy.blend (CHAPEAUX.md) : argent vif, argent, argent sombre, or.")]
        public Metal[] metauxChapeaux;

        public Material MateriauMetal(Color couleurSommetLineaire)
        {
            if (metauxChapeaux == null) return null;
            foreach (var m in metauxChapeaux)
            {
                var c = m.couleur.linear;
                if (m.materiau && Mathf.Abs(c.r - couleurSommetLineaire.r) + Mathf.Abs(c.g - couleurSommetLineaire.g) + Mathf.Abs(c.b - couleurSommetLineaire.b) < 0.03f)
                    return m.materiau;
            }
            return null;
        }

        [Header("Ombres")]
        [Tooltip("Décoché : cheveux, barbes et chapeaux ne projettent pas d'ombre (leur ombre en blocs tombait sur la joue et la mâchoire, 2026-11-09).")]
        public bool ombreCheveuxBarbesChapeaux;

        public bool EstTete(GameObject piece) => Contient(tetes, piece);

        // L'image de chaque pièce (menu de création, plus tard la boutique de vêtements), faite par « Ranch > PNJ > Faire les vignettes des pièces ».
        [System.Serializable]
        public struct Vignette
        {
            public GameObject piece;
            public Sprite image;
        }
        [HideInInspector] public Vignette[] vignettes;

        public Sprite VignetteDe(GameObject piece)
        {
            if (vignettes != null)
                foreach (var v in vignettes)
                    if (v.piece == piece) return v.image;
            return null;
        }

        public enum Emplacement { Aucun, Tete, Haut, Pantalon, Chaussures, Chapeau, Cheveux, Barbe, Lunettes }

        public Emplacement EmplacementDe(GameObject piece)
        {
            if (Contient(tetes, piece)) return Emplacement.Tete;
            if (Contient(hauts, piece)) return Emplacement.Haut;
            if (Contient(pantalons, piece)) return Emplacement.Pantalon;
            if (Contient(chaussures, piece)) return Emplacement.Chaussures;
            if (Contient(chapeaux, piece) || Contient(chapeauxCowboy, piece)) return Emplacement.Chapeau;
            if (Contient(cheveux, piece)) return Emplacement.Cheveux;
            if (Contient(barbes, piece)) return Emplacement.Barbe;
            if (Contient(lunettes, piece)) return Emplacement.Lunettes;
            return Emplacement.Aucun;
        }

        // Les pièces d'un emplacement (les chapeaux : ceux du pack puis ceux de cowboy).
        public GameObject[] PiecesDe(Emplacement e)
        {
            switch (e)
            {
                case Emplacement.Tete: return tetes;
                case Emplacement.Haut: return hauts;
                case Emplacement.Pantalon: return pantalons;
                case Emplacement.Chaussures: return chaussures;
                case Emplacement.Cheveux: return cheveux;
                case Emplacement.Barbe: return barbes;
                case Emplacement.Lunettes: return lunettes;
                case Emplacement.Chapeau:
                    var tous = new System.Collections.Generic.List<GameObject>();
                    if (chapeaux != null) tous.AddRange(chapeaux);
                    if (chapeauxCowboy != null) tous.AddRange(chapeauxCowboy);
                    return tous.ToArray();
            }
            return new GameObject[0];
        }

        // Cheveux, barbes, chapeaux : leur ombre tombe sur le visage.
        public bool SurLeVisage(GameObject piece) => Contient(cheveux, piece) || Contient(barbes, piece) || Contient(chapeaux, piece) || EstCowboy(piece);

        // Pièce à couleurs propres (dans ses sommets), pas dans la palette du pack : gardées telles quelles.
        public bool EstCowboy(GameObject piece) => Contient(chapeauxCowboy, piece);

        // Les cheveux qui vont avec cette teinte de peau (n° dans « peaux »).
        public Color[] CheveuxPourPeau(int peau) =>
            peau >= peauFonceeDes && couleursCheveuxPeauFoncee != null && couleursCheveuxPeauFoncee.Length > 0 ? couleursCheveuxPeauFoncee : couleursCheveux;

        // La liste de couleurs du vêtement (null : la pièce garde ses couleurs, comme les lunettes).
        public Color[] CouleursPour(GameObject piece)
        {
            if (Contient(hauts, piece)) return couleursHauts;
            if (Contient(pantalons, piece)) return couleursPantalons;
            if (Contient(chaussures, piece)) return couleursChaussures;
            if (Contient(chapeaux, piece)) return couleursChapeaux;
            return null;
        }

        public static Color Une(Color[] liste, System.Random hasard, Color sinon) =>
            liste == null || liste.Length == 0 ? sinon : liste[hasard.Next(liste.Length)];

        static bool Contient(GameObject[] liste, GameObject piece) => liste != null && System.Array.IndexOf(liste, piece) >= 0;

        // La VRAIE pose de repos du squelette du PNJ (Joueur.fbx), par os, dans le repère du modèle. Calculée par le menu depuis les
        // maillages du joueur : la pose de départ du modèle n'est pas le repos (le FBX a été exporté sur la 1re image d'Idle), et coller
        // les pièces sur cette pose donnait une marche accroupie et des mains déformées (2026-11-09).
        [HideInInspector] public string[] osAuRepos;
        [HideInInspector] public Matrix4x4[] reposDesOs;

        public bool ReposDe(string os, out Matrix4x4 repos)
        {
            repos = Matrix4x4.identity;
            if (osAuRepos == null || reposDesOs == null) return false;
            int i = System.Array.IndexOf(osAuRepos, os);
            if (i < 0 || i >= reposDesOs.Length) return false;
            repos = reposDesOs[i];
            return true;
        }

        // Une tenue complète tirée avec ce hasard (les pièces absentes du catalogue sont sautées).
        public List<GameObject> Tirer(System.Random hasard)
        {
            var tenue = new List<GameObject>();
            Ajouter(tenue, Une(tetes, hasard));
            Ajouter(tenue, Une(hauts, hasard));
            Ajouter(tenue, Une(pantalons, hasard));
            Ajouter(tenue, Une(chaussures, hasard));
            if (hasard.NextDouble() < chanceChapeau)
            {
                bool cowboy = chapeauxCowboy != null && chapeauxCowboy.Length > 0 && hasard.NextDouble() < partCowboy;
                Ajouter(tenue, Une(cowboy ? chapeauxCowboy : chapeaux, hasard));
            }
            else if (hasard.NextDouble() >= chanceChauve) Ajouter(tenue, Une(cheveux, hasard));
            if (hasard.NextDouble() < chanceBarbe) Ajouter(tenue, Une(barbes, hasard));
            if (hasard.NextDouble() < chanceLunettes) Ajouter(tenue, Une(lunettes, hasard));
            return tenue;
        }

        static GameObject Une(GameObject[] liste, System.Random hasard) =>
            liste == null || liste.Length == 0 ? null : liste[hasard.Next(liste.Length)];

        static void Ajouter(List<GameObject> tenue, GameObject piece)
        {
            if (piece) tenue.Add(piece);
        }
    }
}
