using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Les icônes du menu du boucher (2026-11-10, Benjamin : « fais juste les icônes toi-même ») : dessinées par code, simples et
    // plates, BLANCHES (elles se teintent : Image.color), comme IconesDessinees. Chacune est une forme décrite
    // par sa distance au bord (positive dehors), dans un carré de 128 unités (y vers le haut), lissée au bord ; faite une fois.
    public static class IconesBoucher
    {
        const int T = 128;
        static readonly Dictionary<string, Sprite> faites = new Dictionary<string, Sprite>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() => faites.Clear();

        // La hache de Benjamin (2026-11-10, son dessin : Resources/Commerces/Hache.png, pleine) ; sans l'image, les couperets dessinés.
        public static Sprite Couperets() => DeBenjamin("Hache") ?? Faire("couperets", p => Mathf.Min(Couperet(Tourner(p, 40f)), Couperet(Miroir(Tourner(Miroir(p), 40f)))));

        // Les dessins de Benjamin, convertis en blanc sur transparent (Resources/Commerces : Vache_Decoupe, Hache, Hache_Contour) ; null s'ils manquent.
        public static Sprite DeBenjamin(string nom)
        {
            string cle = "benjamin" + nom;
            if (faites.TryGetValue(cle, out var deja) && deja) return deja;
            var texture = Resources.Load<Texture2D>("Commerces/" + nom);
            if (!texture) return null;
            return faites[cle] = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }
        public static Sprite Coeur() => Faire("coeur", p =>
            Mathf.Min(Mathf.Min(Cercle(p, new Vector2(46f, 78f), 26f), Cercle(p, new Vector2(82f, 78f), 26f)),
                Polygone(p, new Vector2(24f, 70f), new Vector2(64f, 18f), new Vector2(104f, 70f), new Vector2(64f, 86f))));
        public static Sprite Poids() => Faire("poids", p =>
            Mathf.Min(Boite(p, new Vector2(64f, 48f), new Vector2(40f, 34f), 16f),
                Mathf.Abs(Cercle(p, new Vector2(64f, 90f), 20f)) - 7f));
        // ───── les caractéristiques des objets en boutique (MenuCommerce, 2026-11-11 : « plus lisible, avec des icônes ») ─────
        // l'eau (litres)
        public static Sprite Goutte() => Faire("goutte", p =>
            Mathf.Min(Cercle(p, new Vector2(64f, 50f), 34f), Polygone(p, new Vector2(64f, 116f), new Vector2(33f, 58f), new Vector2(95f, 58f))));
        // les œufs
        public static Sprite Oeuf() => Faire("oeuf", p => Ellipse(p, new Vector2(64f, 60f), new Vector2(36f, 48f)));
        // le foin : une botte, ses deux ficelles
        public static Sprite Foin() => Faire("foin", p =>
            Mathf.Max(Boite(p, new Vector2(64f, 62f), new Vector2(52f, 34f), 10f),
                -Mathf.Min(Boite(p, new Vector2(44f, 62f), new Vector2(3f, 40f), 1f), Boite(p, new Vector2(84f, 62f), new Vector2(3f, 40f), 1f))));
        // une corde (lasso) : la boucle et le bout
        public static Sprite Corde() => Faire("corde", p =>
            Mathf.Min(Mathf.Abs(Ellipse(p, new Vector2(66f, 74f), new Vector2(42f, 30f))) - 6f, Segment(p, new Vector2(38f, 52f), new Vector2(24f, 12f), 6f)));
        // le STOCK (ce qu'un objet peut contenir) : une caisse, son couvercle et ses planches (2026-11-11, Benjamin : « une icône plus
        // générale, comme le stock », pas l'objet lui-même)
        public static Sprite Stock() => Faire("stock", p =>
            Mathf.Max(Mathf.Min(Boite(p, new Vector2(64f, 52f), new Vector2(46f, 34f), 6f), Boite(p, new Vector2(64f, 96f), new Vector2(52f, 9f), 4f)),
                -Mathf.Min(Boite(p, new Vector2(64f, 52f), new Vector2(36f, 2.5f), 1f), Boite(p, new Vector2(64f, 52f), new Vector2(2.5f, 26f), 1f))));
        // la LONGUEUR : une règle et ses graduations
        public static Sprite Regle() => Faire("regle", p =>
        {
            var q = Tourner(p, -30f);
            float regle = Boite(q, new Vector2(64f, 64f), new Vector2(54f, 16f), 4f);
            float traits = float.MaxValue;
            for (int i = 0; i < 6; i++) traits = Mathf.Min(traits, Boite(q, new Vector2(24f + i * 16f, 74f), new Vector2(2.5f, i % 2 == 0 ? 10f : 6f), 1f));
            return Mathf.Max(regle, -traits);
        });
        // ───── la cabine d'essayage (2026-11-11, maquette de Benjamin) : les onglets, la caisse ─────
        public static Sprite Lunettes() => Faire("lunettes", p =>
            Mathf.Min(Mathf.Min(Mathf.Abs(Cercle(p, new Vector2(40f, 60f), 21f)) - 6f, Mathf.Abs(Cercle(p, new Vector2(88f, 60f), 21f)) - 6f),
                Mathf.Min(Segment(p, new Vector2(58f, 66f), new Vector2(70f, 66f), 5f),
                    Mathf.Min(Segment(p, new Vector2(20f, 68f), new Vector2(8f, 78f), 5f), Segment(p, new Vector2(108f, 68f), new Vector2(120f, 78f), 5f)))));
        public static Sprite Chapeau() => Faire("chapeau", p =>
            Mathf.Min(Ellipse(p, new Vector2(64f, 44f), new Vector2(58f, 12f)), Boite(p, new Vector2(64f, 70f), new Vector2(28f, 24f), 10f)));
        public static Sprite Haut() => Faire("haut", p =>
            Mathf.Min(Mathf.Min(Boite(p, new Vector2(64f, 56f), new Vector2(28f, 42f), 4f), Boite(p, new Vector2(64f, 94f), new Vector2(34f, 10f), 5f)),
                Mathf.Min(Polygone(p, new Vector2(34f, 104f), new Vector2(8f, 78f), new Vector2(22f, 64f), new Vector2(40f, 80f)),
                    Polygone(p, new Vector2(94f, 104f), new Vector2(88f, 80f), new Vector2(106f, 64f), new Vector2(120f, 78f)))));
        public static Sprite Pantalon() => Faire("pantalon", p =>
            Mathf.Min(Boite(p, new Vector2(64f, 104f), new Vector2(30f, 8f), 3f),
                Mathf.Min(Polygone(p, new Vector2(34f, 100f), new Vector2(64f, 100f), new Vector2(60f, 12f), new Vector2(38f, 12f)),
                    Polygone(p, new Vector2(64f, 100f), new Vector2(94f, 100f), new Vector2(90f, 12f), new Vector2(68f, 12f)))));
        public static Sprite Botte() => Faire("botte", p =>
            Polygone(p, new Vector2(30f, 112f), new Vector2(64f, 112f), new Vector2(64f, 46f), new Vector2(104f, 38f), new Vector2(110f, 16f), new Vector2(30f, 16f)));
        public static Sprite Sac() => Faire("sac", p =>
            Mathf.Min(Boite(p, new Vector2(64f, 50f), new Vector2(42f, 38f), 8f),
                Mathf.Max(Mathf.Abs(Ellipse(p, new Vector2(64f, 88f), new Vector2(20f, 24f))) - 5f, 86f - p.y)));
        public static Sprite Pieces() => Faire("pieces", p =>
            Mathf.Min(Boite(p, new Vector2(64f, 34f), new Vector2(42f, 10f), 10f),
                Mathf.Min(Boite(p, new Vector2(64f, 62f), new Vector2(42f, 10f), 10f), Boite(p, new Vector2(64f, 90f), new Vector2(42f, 10f), 10f))));
        public static Sprite Etiquette() => Faire("etiquette", p =>
            Mathf.Max(Polygone(p, new Vector2(18f, 64f), new Vector2(48f, 98f), new Vector2(110f, 98f), new Vector2(110f, 30f), new Vector2(48f, 30f)),
                -Cercle(p, new Vector2(44f, 64f), 8f)));

        // des cases (un coffre)
        public static Sprite Cases() => Faire("cases", p =>
        {
            float cases = float.MaxValue;
            for (int j = 0; j < 2; j++)
                for (int i = 0; i < 2; i++) cases = Mathf.Min(cases, Boite(p, new Vector2(42f + i * 44f, 42f + j * 44f), new Vector2(18f, 18f), 5f));
            return cases;
        });

        public static Sprite Calendrier() => Faire("calendrier", p =>
        {
            float cadre = Mathf.Max(Boite(p, new Vector2(64f, 56f), new Vector2(46f, 42f), 10f), -Boite(p, new Vector2(64f, 48f), new Vector2(36f, 26f), 3f));
            float anneaux = Mathf.Min(Boite(p, new Vector2(42f, 104f), new Vector2(5f, 12f), 4f), Boite(p, new Vector2(86f, 104f), new Vector2(5f, 12f), 4f));
            float cases = float.MaxValue;
            for (int j = 0; j < 2; j++)
                for (int i = 0; i < 3; i++) cases = Mathf.Min(cases, Boite(p, new Vector2(44f + i * 20f, 58f - j * 20f), new Vector2(6f, 6f), 2f));
            return Mathf.Min(Mathf.Min(cadre, anneaux), cases);
        });
        public static Sprite Etoile() => Faire("etoile", p => Polygone(p, PointsEtoile(new Vector2(64f, 62f), 54f, 23f)));
        public static Sprite Steak() => Faire("steak", p =>
        {
            float morceau = Ellipse(Tourner(p, -12f), new Vector2(64f, 62f), new Vector2(54f, 38f));
            float gras = Mathf.Abs(Ellipse(Tourner(p, -12f), new Vector2(64f, 62f), new Vector2(44f, 28f))) - 2.5f;   // le liseré de gras
            float os = Cercle(p, new Vector2(46f, 66f), 9f);
            return Mathf.Max(Mathf.Max(morceau, -gras), -os);
        });
        public static Sprite Medaille() => Faire("medaille", p =>
        {
            float ruban = Mathf.Min(Polygone(p, new Vector2(40f, 20f), new Vector2(54f, 8f), new Vector2(64f, 46f), new Vector2(50f, 52f)),
                Polygone(p, new Vector2(74f, 8f), new Vector2(88f, 20f), new Vector2(78f, 52f), new Vector2(64f, 46f)));
            float disque = Mathf.Max(Cercle(p, new Vector2(64f, 76f), 38f), -Polygone(p, PointsEtoile(new Vector2(64f, 75f), 24f, 10f)));
            return Mathf.Min(ruban, disque);
        });
        public static Sprite Couronne() => Faire("couronne", p =>
            Mathf.Min(Polygone(p, new Vector2(18f, 40f), new Vector2(14f, 96f), new Vector2(40f, 70f), new Vector2(64f, 108f),
                    new Vector2(88f, 70f), new Vector2(114f, 96f), new Vector2(110f, 40f)),
                Boite(p, new Vector2(64f, 28f), new Vector2(46f, 8f), 3f)));
        public static Sprite Balance() => Faire("balance", p =>
        {
            float pied = Mathf.Min(Boite(p, new Vector2(64f, 62f), new Vector2(4f, 44f), 2f), Boite(p, new Vector2(64f, 18f), new Vector2(26f, 5f), 3f));
            float flechis = Boite(p, new Vector2(64f, 100f), new Vector2(50f, 4f), 2f);
            float fils = Mathf.Min(Mathf.Min(Segment(p, new Vector2(18f, 100f), new Vector2(8f, 64f), 2f), Segment(p, new Vector2(18f, 100f), new Vector2(28f, 64f), 2f)),
                Mathf.Min(Segment(p, new Vector2(110f, 100f), new Vector2(100f, 64f), 2f), Segment(p, new Vector2(110f, 100f), new Vector2(120f, 64f), 2f)));
            float plateaux = Mathf.Min(Mathf.Max(Cercle(p, new Vector2(18f, 64f), 14f), p.y - 64f), Mathf.Max(Cercle(p, new Vector2(110f, 64f), 14f), p.y - 64f));
            return Mathf.Min(Mathf.Min(pied, flechis), Mathf.Min(fils, plateaux));
        });
        public static Sprite FlecheGauche() => Faire("flecheG", p => Mathf.Min(Segment(p, new Vector2(80f, 104f), new Vector2(42f, 64f), 9f), Segment(p, new Vector2(42f, 64f), new Vector2(80f, 24f), 9f)));
        public static Sprite FlecheDroite() => Faire("flecheD", p => Mathf.Min(Segment(p, new Vector2(48f, 104f), new Vector2(86f, 64f), 9f), Segment(p, new Vector2(86f, 64f), new Vector2(48f, 24f), 9f)));
        public static Sprite Croix() => Faire("croix", p => Mathf.Min(Segment(p, new Vector2(30f, 30f), new Vector2(98f, 98f), 10f), Segment(p, new Vector2(30f, 98f), new Vector2(98f, 30f), 10f)));
        public static Sprite Coche() => Faire("coche", p => Mathf.Min(Segment(p, new Vector2(22f, 66f), new Vector2(52f, 34f), 10f), Segment(p, new Vector2(52f, 34f), new Vector2(108f, 96f), 10f)));
        public static Sprite Bovin() => Faire("bovin", p =>
        {
            // une tête de bœuf de face : le museau, le front, les cornes, les oreilles
            float tete = Polygone(p, new Vector2(40f, 92f), new Vector2(88f, 92f), new Vector2(80f, 40f), new Vector2(48f, 40f));
            float museau = Boite(p, new Vector2(64f, 30f), new Vector2(20f, 14f), 12f);
            float cornes = Mathf.Min(Segment(p, new Vector2(42f, 92f), new Vector2(16f, 112f), 6f), Segment(p, new Vector2(86f, 92f), new Vector2(112f, 112f), 6f));
            float oreilles = Mathf.Min(Ellipse(p, new Vector2(28f, 78f), new Vector2(14f, 7f)), Ellipse(p, new Vector2(100f, 78f), new Vector2(14f, 7f)));
            float naseaux = Mathf.Min(Cercle(p, new Vector2(56f, 28f), 4f), Cercle(p, new Vector2(72f, 28f), 4f));
            return Mathf.Max(Mathf.Min(Mathf.Min(tete, museau), Mathf.Min(cornes, oreilles)), -naseaux);
        });

        // Le schéma des morceaux d'un bœuf (le filigrane de l'en-tête du boucher, 2026-11-10) : sa silhouette de profil, tête à gauche, en
        // contour, et les traits des morceaux (collier, côtes, faux-filet, aloyau, cuisse ; la ligne du ventre). Dessiné en 300 × 170 (×2).
        // Redessiné le 2026-11-10 (Benjamin : « on ne sait pas trop ce que c'est ») : un vrai bœuf de profil (museau, corne, oreille, dos
        // droit, queue qui pend, quatre pattes, fanon), le corps à peine teinté, le contour et les traits des morceaux nets.
        public static Sprite Decoupe()
        {
            // d'abord la vache de Benjamin (son dessin, les morceaux tracés dedans) ; ce dessin-ci seulement si l'image manque
            var image = DeBenjamin("Vache_Decoupe");
            if (image) return image;
            const string cle = "decoupe3";
            if (faites.TryGetValue(cle, out var deja) && deja) return deja;
            const float l = 300f, h = 170f, echelle = 2f;
            // Refait une 3e fois (Benjamin : « la bête est encore mal faite ») sur le modèle des affiches de boucher : un grand corps carré,
            // la tête basse en avant (museau, front), une petite corne, l'oreille à l'horizontale, le fanon sous le cou, deux pattes
            // épaisses (le côté qu'on voit) avec leurs sabots, la queue qui pend jusqu'au jarret avec sa touffe, l'œil.
            var corps = new[]
            {
                new Vector2(6f, 92f), new Vector2(10f, 104f), new Vector2(18f, 116f), new Vector2(28f, 124f), new Vector2(38f, 128f),
                new Vector2(48f, 128f), new Vector2(62f, 126f), new Vector2(80f, 132f), new Vector2(96f, 136f), new Vector2(140f, 136f),
                new Vector2(200f, 134f), new Vector2(246f, 134f), new Vector2(266f, 132f), new Vector2(278f, 124f), new Vector2(284f, 108f),
                new Vector2(282f, 88f), new Vector2(276f, 72f), new Vector2(270f, 56f), new Vector2(270f, 12f), new Vector2(266f, 6f),
                new Vector2(250f, 6f), new Vector2(248f, 12f), new Vector2(248f, 46f), new Vector2(240f, 56f), new Vector2(200f, 54f),
                new Vector2(150f, 52f), new Vector2(122f, 54f), new Vector2(118f, 46f), new Vector2(118f, 12f), new Vector2(114f, 6f),
                new Vector2(98f, 6f), new Vector2(96f, 12f), new Vector2(96f, 48f), new Vector2(88f, 54f), new Vector2(74f, 58f),
                new Vector2(60f, 62f), new Vector2(46f, 68f), new Vector2(36f, 74f), new Vector2(24f, 76f), new Vector2(14f, 78f), new Vector2(8f, 84f),
            };
            var corne = new[] { new Vector2(38f, 126f), new Vector2(34f, 136f), new Vector2(28f, 144f), new Vector2(33f, 146f), new Vector2(41f, 137f), new Vector2(46f, 127f) };
            var oreille = new[] { new Vector2(48f, 124f), new Vector2(66f, 128f), new Vector2(74f, 122f), new Vector2(60f, 116f) };
            (Vector2, Vector2)[] traits =
            {
                (new Vector2(78f, 58f), new Vector2(88f, 134f)),     // le collier
                (new Vector2(130f, 53f), new Vector2(130f, 136f)),   // les côtes
                (new Vector2(172f, 53f), new Vector2(172f, 135f)),   // le faux-filet
                (new Vector2(212f, 54f), new Vector2(214f, 134f)),   // l'aloyau
                (new Vector2(242f, 56f), new Vector2(258f, 133f)),   // la cuisse
                (new Vector2(78f, 92f), new Vector2(214f, 92f)),     // la poitrine, le flanc
                (new Vector2(96f, 48f), new Vector2(118f, 48f)),     // le jarret avant
                (new Vector2(248f, 46f), new Vector2(270f, 46f)),    // le jarret arrière
            };
            (Vector2, Vector2)[] sabots = { (new Vector2(97f, 15f), new Vector2(117f, 15f)), (new Vector2(249f, 15f), new Vector2(269f, 15f)) };
            int lp = Mathf.CeilToInt(l * echelle), hp = Mathf.CeilToInt(h * echelle);
            var pixels = new Color32[lp * hp];
            for (int y = 0; y < hp; y++)
                for (int x = 0; x < lp; x++)
                {
                    var p = new Vector2((x + 0.5f) / echelle, (y + 0.5f) / echelle);
                    float bete = Polygone(p, corps);
                    float queue = Mathf.Min(Segment(p, new Vector2(280f, 118f), new Vector2(291f, 62f), 1.6f), Ellipse(p, new Vector2(292f, 54f), new Vector2(5f, 9f)));
                    float silhouette = Mathf.Min(Mathf.Min(bete, queue), Mathf.Min(Polygone(p, corne), Polygone(p, oreille)));
                    float trait = Mathf.Abs(silhouette) - 1.8f;
                    foreach (var (a, b) in traits) trait = Mathf.Min(trait, Mathf.Max(Segment(p, a, b, 1.1f), bete));
                    foreach (var (a, b) in sabots) trait = Mathf.Min(trait, Mathf.Max(Segment(p, a, b, 1.1f), bete));
                    trait = Mathf.Min(trait, Cercle(p, new Vector2(30f, 112f), 2.6f));   // l'œil
                    float ligne = Mathf.Clamp01(0.5f - trait * echelle);
                    float dedans = Mathf.Clamp01(0.5f - silhouette * echelle) * 0.22f;
                    pixels[y * lp + x] = new Color(1f, 1f, 1f, Mathf.Max(ligne, dedans));
                }
            var texture = new Texture2D(lp, hp, TextureFormat.RGBA32, true) { filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, name = "Icône " + cle };
            texture.SetPixels32(pixels);
            texture.Apply(true);
            return faites[cle] = Sprite.Create(texture, new Rect(0f, 0f, lp, hp), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }

        static Sprite FaireGrand(string cle, float largeur, float hauteur, float echelle, System.Func<Vector2, float> distance)
        {
            if (faites.TryGetValue(cle, out var deja) && deja) return deja;
            int l = Mathf.CeilToInt(largeur * echelle), h = Mathf.CeilToInt(hauteur * echelle);
            var pixels = new Color32[l * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < l; x++)
                {
                    float d = distance(new Vector2((x + 0.5f) / echelle, (y + 0.5f) / echelle)) * echelle;
                    pixels[y * l + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - d));
                }
            var texture = new Texture2D(l, h, TextureFormat.RGBA32, true) { filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, name = "Icône " + cle };
            texture.SetPixels32(pixels);
            texture.Apply(true);
            return faites[cle] = Sprite.Create(texture, new Rect(0f, 0f, l, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }

        // Un couperet, lame vers le haut à droite : la lame (arrondie devant, un trou pour le pendre) et le manche.
        static float Couperet(Vector2 p)
        {
            float lame = Mathf.Max(Boite(p, new Vector2(70f, 82f), new Vector2(26f, 20f), 5f), -Cercle(p, new Vector2(84f, 92f), 5f));
            float manche = Boite(p, new Vector2(56f, 40f), new Vector2(7f, 26f), 6f);
            return Mathf.Min(lame, manche);
        }

        // Un TÉLÉPHONE QUI SONNE (2026-11-14, Benjamin : « une icône de téléphone qui appelle au-dessus de sa tête », le témoin) : le
        // combiné (la barre, l'écouteur et le micro qui pendent) et deux ondes au-dessus.
        public static Sprite Telephone() => Faire("telephone", p =>
        {
            float combine = Mathf.Min(Segment(p, new Vector2(36f, 56f), new Vector2(92f, 56f), 9f),
                Mathf.Min(Boite(p, new Vector2(32f, 42f), new Vector2(14f, 15f), 7f), Boite(p, new Vector2(96f, 42f), new Vector2(14f, 15f), 7f)));
            float ondes = Mathf.Min(Arc(p, new Vector2(64f, 56f), 32f, 50f, 130f, 5f), Arc(p, new Vector2(64f, 56f), 48f, 55f, 125f, 5f));
            return Mathf.Min(combine, ondes);
        });

        // Un POINT D'EXCLAMATION (2026-11-14 : un témoin vient de voir quelque chose) : la barre et le point.
        public static Sprite Exclamation() => Faire("exclamation", p =>
            Mathf.Min(Segment(p, new Vector2(64f, 104f), new Vector2(64f, 52f), 11f), Cercle(p, new Vector2(64f, 26f), 11f)));

        // ───── LA CARTE DU TÉLÉPHONE (2026-12-02, Benjamin : « les icônes, on n'arrive pas à comprendre ce que c'est ») : un pictogramme
        // par sorte de commerce (CarteTelephone) ─────

        // le boucher : une cuisse (la viande ronde, l'os et ses deux bosses), penchée (le « steak » se lisait comme un œil)
        public static Sprite Cuisse() => Faire("cuisse", p =>
        {
            var q = Tourner(p, -45f);
            float viande = Ellipse(q, new Vector2(64f, 82f), new Vector2(30f, 38f));
            float os = Boite(q, new Vector2(64f, 34f), new Vector2(7f, 22f), 4f);
            float bosses = Mathf.Min(Cercle(q, new Vector2(55f, 14f), 9f), Cercle(q, new Vector2(73f, 14f), 9f));
            return Mathf.Min(Mathf.Min(viande, os), bosses);
        });

        // la nourriture : un sac de grain fermé (le corps rond, le col noué, le haut qui s'évase)
        public static Sprite SacGrain() => Faire("sacgrain", p =>
        {
            float corps = Boite(p, new Vector2(64f, 46f), new Vector2(40f, 36f), 22f);
            float col = Boite(p, new Vector2(64f, 86f), new Vector2(13f, 8f), 3f);
            float lien = Boite(p, new Vector2(64f, 80f), new Vector2(20f, 4f), 2f);
            float haut = Polygone(p, new Vector2(40f, 112f), new Vector2(88f, 112f), new Vector2(74f, 90f), new Vector2(54f, 90f));
            return Mathf.Max(Mathf.Min(Mathf.Min(corps, col), Mathf.Min(lien, haut)), -Boite(p, new Vector2(64f, 80f), new Vector2(22f, 1.2f), 0.5f));
        });

        // la quincaillerie : un marteau penché (tête et manche)
        public static Sprite Marteau() => Faire("marteau", p =>
        {
            var q = Tourner(p, 40f);
            float tete = Mathf.Min(Boite(q, new Vector2(64f, 96f), new Vector2(34f, 13f), 4f), Boite(q, new Vector2(34f, 96f), new Vector2(8f, 17f), 3f));
            float manche = Boite(q, new Vector2(64f, 50f), new Vector2(8f, 40f), 6f);
            return Mathf.Min(tete, manche);
        });

        // la sellerie : un fer à cheval (ouvert en bas) et ses trous de clous
        public static Sprite FerACheval() => Faire("feracheval", p =>
        {
            var c = new Vector2(64f, 70f);
            float anneau = Mathf.Abs(Vector2.Distance(p, c) - 36f) - 12f;
            float ouvert = Mathf.Max(anneau, (c.y - 34f) - p.y);
            float pattes = Mathf.Min(Boite(p, new Vector2(34f, 30f), new Vector2(12f, 10f), 4f), Boite(p, new Vector2(94f, 30f), new Vector2(12f, 10f), 4f));
            float forme = Mathf.Min(ouvert, pattes);
            float trous = float.MaxValue;
            for (int i = 0; i < 6; i++)
            {
                float a = (200f - i * 44f) * Mathf.Deg2Rad;
                trous = Mathf.Min(trous, Cercle(p, c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 36f, 3.6f));
            }
            return Mathf.Max(forme, -trous);
        });

        // le matériel agricole : un seau et son anse
        public static Sprite Seau() => Faire("seau", p =>
        {
            float corps = Polygone(p, new Vector2(30f, 88f), new Vector2(98f, 88f), new Vector2(86f, 18f), new Vector2(42f, 18f));
            float bord = Boite(p, new Vector2(64f, 90f), new Vector2(38f, 6f), 3f);
            float anse = Mathf.Max(Mathf.Abs(Cercle(p, new Vector2(64f, 90f), 30f)) - 4.5f, 92f - p.y);
            float cercle = Boite(p, new Vector2(64f, 52f), new Vector2(40f, 2.5f), 1f);
            return Mathf.Max(Mathf.Min(Mathf.Min(corps, bord), anse), -cercle);
        });

        // les pâturages : une clôture (trois piquets pointus, deux lisses)
        public static Sprite Cloture() => Faire("cloture", p =>
        {
            float piquets = float.MaxValue;
            for (int i = 0; i < 3; i++)
            {
                float x = 28f + i * 36f;
                piquets = Mathf.Min(piquets, Mathf.Min(Boite(p, new Vector2(x, 54f), new Vector2(9f, 40f), 2f),
                    Polygone(p, new Vector2(x - 9f, 92f), new Vector2(x + 9f, 92f), new Vector2(x, 110f))));
            }
            float lisses = Mathf.Min(Boite(p, new Vector2(64f, 78f), new Vector2(56f, 6f), 2f), Boite(p, new Vector2(64f, 44f), new Vector2(56f, 6f), 2f));
            return Mathf.Min(piquets, lisses);
        });

        // un commerce : une boutique (l'auvent rayé, la vitrine, la porte)
        public static Sprite Boutique() => Faire("boutique", p =>
        {
            float auvent = Polygone(p, new Vector2(14f, 80f), new Vector2(114f, 80f), new Vector2(102f, 108f), new Vector2(26f, 108f));
            float festons = float.MaxValue;
            for (int i = 0; i < 4; i++) festons = Mathf.Min(festons, Cercle(p, new Vector2(26f + i * 25.3f, 80f), 12.6f));
            float raies = float.MaxValue;
            for (int i = 0; i < 3; i++) raies = Mathf.Min(raies, Boite(p, new Vector2(39f + i * 25.3f, 94f), new Vector2(2.5f, 16f), 1f));
            float haut = Mathf.Max(Mathf.Min(auvent, festons), -raies);
            float corps = Boite(p, new Vector2(64f, 40f), new Vector2(44f, 30f), 3f);
            float porte = Boite(p, new Vector2(80f, 32f), new Vector2(11f, 22f), 2f);
            float vitrine = Boite(p, new Vector2(42f, 44f), new Vector2(14f, 12f), 2f);
            return Mathf.Min(haut, Mathf.Max(Mathf.Max(corps, -porte), -vitrine));
        });

        // un clan : un drapeau sur son mât
        public static Sprite Drapeau() => Faire("drapeau", p =>
        {
            float mat = Boite(p, new Vector2(32f, 64f), new Vector2(5f, 52f), 3f);
            float pied = Boite(p, new Vector2(32f, 14f), new Vector2(18f, 5f), 3f);
            float toile = Polygone(p, new Vector2(37f, 114f), new Vector2(72f, 106f), new Vector2(110f, 112f), new Vector2(110f, 66f),
                new Vector2(72f, 60f), new Vector2(37f, 68f));
            return Mathf.Min(Mathf.Min(mat, pied), toile);
        });

        // John sur la carte : une flèche (là où il regarde)
        public static Sprite Fleche() => Faire("fleche", p =>
            Polygone(p, new Vector2(64f, 118f), new Vector2(106f, 16f), new Vector2(64f, 40f), new Vector2(22f, 16f)));

        // Un arc de cercle (centre, rayon, de a0 à a1 degrés, épaisseur), bouts arrondis.
        static float Arc(Vector2 p, Vector2 c, float r, float a0, float a1, float epaisseur)
        {
            var v = p - c;
            float angle = Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg;
            if (angle < 0f) angle += 360f;
            if (angle >= a0 && angle <= a1) return Mathf.Abs(v.magnitude - r) - epaisseur;
            Vector2 b0 = c + new Vector2(Mathf.Cos(a0 * Mathf.Deg2Rad), Mathf.Sin(a0 * Mathf.Deg2Rad)) * r;
            Vector2 b1 = c + new Vector2(Mathf.Cos(a1 * Mathf.Deg2Rad), Mathf.Sin(a1 * Mathf.Deg2Rad)) * r;
            return Mathf.Min(Vector2.Distance(p, b0), Vector2.Distance(p, b1)) - epaisseur;
        }

        // ───── le dessin ─────

        static Sprite Faire(string cle, System.Func<Vector2, float> distance)
        {
            if (faites.TryGetValue(cle, out var deja) && deja) return deja;
            var pixels = new Color32[T * T];
            for (int y = 0; y < T; y++)
                for (int x = 0; x < T; x++)
                {
                    float d = distance(new Vector2(x + 0.5f, y + 0.5f));
                    pixels[y * T + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - d));
                }
            var texture = new Texture2D(T, T, TextureFormat.RGBA32, true) { filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, name = "Icône " + cle };
            texture.SetPixels32(pixels);
            texture.Apply(true);
            return faites[cle] = Sprite.Create(texture, new Rect(0f, 0f, T, T), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }

        static readonly Vector2 Centre = new Vector2(T / 2f, T / 2f);

        static Vector2 Tourner(Vector2 p, float degres)
        {
            float a = -degres * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
            Vector2 q = p - Centre;
            return Centre + new Vector2(q.x * c - q.y * s, q.x * s + q.y * c);
        }

        static Vector2 Miroir(Vector2 p) => new Vector2(T - p.x, p.y);

        public static float Cercle(Vector2 p, Vector2 c, float r) => Vector2.Distance(p, c) - r;

        public static float Ellipse(Vector2 p, Vector2 c, Vector2 r)
        {
            Vector2 q = new Vector2((p.x - c.x) / r.x, (p.y - c.y) / r.y);
            return (q.magnitude - 1f) * Mathf.Min(r.x, r.y);   // approchée : assez pour un bord lisse
        }

        public static float Boite(Vector2 p, Vector2 c, Vector2 demi, float r)
        {
            Vector2 q = new Vector2(Mathf.Abs(p.x - c.x), Mathf.Abs(p.y - c.y)) - demi + new Vector2(r, r);
            return new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - r;
        }

        public static float Segment(Vector2 p, Vector2 a, Vector2 b, float epaisseur)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector2.Distance(p, a + ab * t) - epaisseur;
        }

        // Distance signée à un polygone (sommets dans l'ordre).
        public static float Polygone(Vector2 p, params Vector2[] v)
        {
            float d = Vector2.SqrMagnitude(p - v[0]);
            float signe = 1f;
            for (int i = 0, j = v.Length - 1; i < v.Length; j = i, i++)
            {
                Vector2 e = v[j] - v[i], w = p - v[i];
                Vector2 b = w - e * Mathf.Clamp01(Vector2.Dot(w, e) / Vector2.Dot(e, e));
                d = Mathf.Min(d, b.sqrMagnitude);
                bool c1 = p.y >= v[i].y, c2 = p.y < v[j].y, c3 = e.x * w.y > e.y * w.x;
                if ((c1 && c2 && c3) || (!c1 && !c2 && !c3)) signe = -signe;
            }
            return signe * Mathf.Sqrt(d);
        }

        static Vector2[] PointsEtoile(Vector2 c, float grand, float petit)
        {
            var pts = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float a = Mathf.PI / 2f + i * Mathf.PI / 5f;
                float r = i % 2 == 0 ? grand : petit;
                pts[i] = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
            }
            return pts;
        }
    }
}
