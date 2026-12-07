using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // La carte principale (CartePrincipale.unity) : toute la carte du jeu, dont le tutoriel n'ouvrira qu'une partie.
    // Environ 800 m de côté, plan « deux vallons et un col ». À l'ouest, le vallon rural : la ferme de Stanley (où
    // commence John), ton terrain, un voisin, des terrains à vendre. Au milieu, une ligne de collines et le col. À l'est,
    // la ville : la route commerciale à l'entrée, le centre-ville de Beckwood, le quartier résidentiel au nord, les
    // équipements à l'est, la zone agricole et industrielle au sud avec la voie ferrée. Le domaine des Hill sur sa
    // colline au nord-est, un autre clan au sud-est. Au nord la forêt ; au sud, derrière la voie ferrée, la vallée d'un
    // fleuve dans une forêt de pins (ConstructeurFleuve), un reste de désert au sud-ouest ; tout autour, des montagnes.
    // La ferme de Stanley est faite des vrais prefabs du jeu ; Beckwood (ConstructeurBeckwood) et les quartiers
    // (ConstructeurQuartiers) ont leurs générateurs ; le reste est une maquette (des bâtiments simples, des piquets).
    public static partial class ConstructeurScene
    {
        const string CheminCartePrincipale = "Assets/Ranch/Scenes/CartePrincipale.unity";
        static string CleVersionCartePrincipale => "Ranch.VersionCartePrincipale." + Application.dataPath;

        // ───── Le plan ─────
        // Tout est donné en coordonnées du plan : en mètres, x vers l'est, y vers le sud, une carte de 800 × 800 dont le
        // centre est l'origine de la scène.
        const float DemiPlan = 400f;

        static Vector3 Plan(float px, float py, float hauteur = 0f) => new Vector3(px - DemiPlan, hauteur, DemiPlan - py);
        static Vector2 PlanVersScene(Vector2 p) => new Vector2(p.x - DemiPlan, DemiPlan - p.y);

        // Un lieu de la carte : son rectangle sur le plan et la hauteur du replat où il est posé (au-dessus du fond de
        // la vallée). Autour, le sol rejoint le relief sur « raccord » mètres (ReliefCarte).
        class LieuCarte
        {
            public readonly string nom;
            public readonly float hauteur, raccord;
            readonly float x, y, largeur, profondeur;

            public LieuCarte(string nom, float x, float y, float largeur, float profondeur, float hauteur = 0f, float raccord = 20f)
            {
                this.nom = nom;
                this.x = x;
                this.y = y;
                this.largeur = largeur;
                this.profondeur = profondeur;
                this.hauteur = hauteur;
                this.raccord = raccord;
            }

            public Vector3 Centre => Plan(x + largeur / 2f, y + profondeur / 2f, hauteur);
            public Vector2 CentrePlan => new Vector2(x + largeur / 2f, y + profondeur / 2f);
            public Vector2 Taille => new Vector2(largeur, profondeur);

            // La distance à plat entre ce point de la scène et le rectangle (0 dedans).
            public float Distance(float sx, float sz)
            {
                Vector3 c = Centre;
                float dx = Mathf.Max(Mathf.Abs(sx - c.x) - largeur / 2f, 0f), dz = Mathf.Max(Mathf.Abs(sz - c.z) - profondeur / 2f, 0f);
                return Mathf.Sqrt(dx * dx + dz * dz);
            }
        }

        // La ferme de Stanley et ton terrain, entre la ligne de collines et la ville : à moins de 200 m de Main Street.
        // La ferme est au pied de la forêt du nord (avancée de 20 m à l'ouest et 35 m au nord le 2026-10-16).
        static readonly LieuCarte FermeStanleyCarte = new LieuCarte("Ferme de Stanley", 370, 193, 40, 34);
        // Les champs de Stanley (2026-10-16, plan de Benjamin : une grande ferme au coin nord-ouest de la ville) : juste au
        // nord de sa cour, un enclos avec un champ labouré, une grange, un silo et une remise (ConstruireChampsStanley).
        static readonly LieuCarte ChampsStanleyCarte = new LieuCarte("Champs de Stanley", 352, 130, 70, 55);
        // La route de Stanley : de la barrière de sa ferme (au milieu du côté sud) jusqu'à Main Street. Le tutoriel s'en
        // sert aussi (zone permise en camionnette).
        static readonly Vector2[] RouteStanleyCarte =
        {
            new Vector2(390, 225), new Vector2(391, 268), new Vector2(398, 276), new Vector2(449, 280), new Vector2(449, 420),
        };
        // Arriver devant la barrière de la ferme par la route de Stanley, depuis Main Street (la voiture qui dépose John,
        // celle des Hill) : on s'arrête tourné vers le nord, la barrière droit devant.
        static readonly Vector2[] ArriveeFermeCarte =
        {
            new Vector2(449, 292), new Vector2(442, 280), new Vector2(420, 277.5f), new Vector2(400, 276), new Vector2(392, 266),
            new Vector2(390.8f, 245), new Vector2(390.5f, 233),
        };
        // Repartir de cet arrêt : demi-tour par la gauche (côté chauffeur), puis la route jusqu'à Main Street.
        static readonly Vector2[] DemiTourFermeCarte =
        {
            new Vector2(386.5f, 228.5f), new Vector2(381.5f, 233.5f), new Vector2(384, 242), new Vector2(389.5f, 252), new Vector2(391, 266),
            new Vector2(398, 276), new Vector2(420, 277.5f), new Vector2(440, 279), new Vector2(449, 292),
        };

        static Vector2[] Joindre(params Vector2[][] morceaux)
        {
            var points = new System.Collections.Generic.List<Vector2>();
            foreach (var morceau in morceaux) points.AddRange(morceau);
            return points.ToArray();
        }
        static readonly LieuCarte TonTerrainCarte = new LieuCarte("Ton terrain", 368, 288, 68, 60);
        // Le vallon de l'ouest : la campagne, un voisin, une maison au col. (Le voisin est descendu au pied de la colline
        // des Fox le 2026-10-16 : leur domaine le touchait, sa maison était sur la pente de leur plateau.)
        static readonly LieuCarte VoisinCarte = new LieuCarte("Maison du voisin", 215, 205, 24, 20);
        static readonly LieuCarte MaisonColCarte = new LieuCarte("Maison du col", 290, 450, 20, 18);
        // La ville. Le centre-ville est le quadrillage de ConstructeurBeckwood (de x 52 à 210, de z 8 à -100 dans la
        // scène) ; les quartiers sont construits par ConstructeurQuartiers.
        static readonly LieuCarte BeckwoodCarte = new LieuCarte("Beckwood", 452, 392, 158, 108);
        static readonly LieuCarte RouteCommercialeCarte = new LieuCarte("Route commerciale", 342, 372, 108, 96);
        // (Le quartier résidentiel s'étend au nord jusqu'à Oak Street depuis le 2026-10-16 : une ville serrée, comme sur le
        // plan de Benjamin.)
        static readonly LieuCarte ResidentielCarte = new LieuCarte("Quartier résidentiel", 452, 215, 190, 175);
        // (Les équipements descendent jusqu'à 578 depuis le 2026-10-16 : le terrain de baseball, sous l'arène.)
        static readonly LieuCarte EquipementsCarte = new LieuCarte("Équipements", 642, 262, 108, 316);
        static readonly LieuCarte IndustrielCarte = new LieuCarte("Zone agricole et industrielle", 452, 504, 188, 78);
        // La voie ferrée et la casse (2026-10-16) : descendues de 17 m pour que la route du tour passe entre la zone
        // industrielle et la voie, comme sur le plan de Benjamin.
        static readonly LieuCarte VoieFerreeCarte = new LieuCarte("Voie ferrée", 342, 600, 408, 14);
        static readonly LieuCarte CasseCarte = new LieuCarte("Casse auto", 505, 622, 55, 32);
        // Les clans (voir la mémoire du projet) : les Hill, qui dirigent la ville, dans un grand domaine sur la colline qui
        // domine Beckwood au nord-est ; les Fox, les étrangers de l'immobilier, loin d'eux, dans leur villa moderne sur
        // une colline au nord-ouest, au milieu des ranchs qu'ils veulent racheter ; les Reed, le plus vieux ranch de la
        // vallée, fatigué, au sud-est, au bord de la forêt du fleuve. Une maison isolée dans le désert.
        // (2026-10-16 : le domaine des Hill est à 5 m au lieu de 14, sur une butte douce (son sol rejoint le relief sur
        // 40 m) : plus de marche au bord du plateau ; presque à plat comme sur le plan de Benjamin, et sa route, plus
        // courte, monte à 17 % au plus.)
        static readonly LieuCarte DomaineHillCarte = new LieuCarte("Domaine des Hill", 612, 105, 125, 90, 5f, 40f);
        // La route des Hill (plan de Benjamin, 2026-10-16) : du haut de la rue des équipements, au coin d'Oak Street, elle
        // monte en courbe à l'entrée de leur domaine. Le tutoriel s'en sert (la voiture des Hill).
        static readonly Vector2[] RouteHillCarte =
        {
            new Vector2(645, 245), new Vector2(668, 238), new Vector2(680, 218), new Vector2(670, 195),
        };
        // (Les Fox sont descendus de 45 m le 2026-10-16 : la route du tour passe au nord et à l'ouest de leur colline. Le
        // même jour, leur domaine est monté à 14 m, en haut de leur colline de granit (MassifsCarte) : il la rejoint sur
        // 12 m seulement, et au sud elle tombe en falaise sous la villa, comme sur le plan de Benjamin.)
        static readonly LieuCarte DomaineFoxCarte = new LieuCarte("Domaine des Fox", 105, 95, 90, 55, 14f, 12f);
        static readonly LieuCarte DomaineReedCarte = new LieuCarte("Domaine des Reed", 600, 640, 110, 75);
        static readonly LieuCarte MaisonIsoleeCarte = new LieuCarte("Maison isolée", 260, 820, 20, 18);
        // La vallée du fleuve (ConstructeurFleuve) : un petit ranch sur l'autre rive, au bout de la route du pont, au sud
        // de la zone industrielle, dans la forêt.
        static readonly LieuCarte RanchFleuveCarte = new LieuCarte("Ranch du fleuve", 490, 800, 70, 50);
        // Les deux bouts de chaque pont (plan) : la route s'arrête de chaque côté, le pont les relie. Celui de la route du
        // ranch (sous la zone industrielle), celui de la route du désert (au bout de la route de l'ouest).
        static readonly Vector2 PontFleuveNord = new Vector2(492f, 701.2f), PontFleuveSud = new Vector2(492f, 739.2f);
        static readonly Vector2 PontDesertNord = new Vector2(235.6f, 572.5f), PontDesertSud = new Vector2(203.4f, 592.5f);
        // Les terrains à vendre : trois dans le vallon de l'ouest, deux en lisière de la forêt au nord, un au bord de la
        // forêt du fleuve, deux dans le désert. Le terrain E reste à 37 m du domaine des Hill : son replat (au fond de la
        // vallée) ne doit pas creuser le plateau du domaine (à 14 m), la pente qui les relie passe hors de la clôture.
        // B, D et F ont bougé le 2026-10-16 (le fleuve passe sur leurs anciennes places).
        static readonly LieuCarte[] TerrainsAVendreCarte =
        {
            // (Le Terrain A, à côté des Fox, est devenu leur agence immobilière le 2026-11-07 : AgenceFoxCarte.)
            new LieuCarte("Terrain B", 250, 700, 85, 58),
            new LieuCarte("Terrain C", 430, 150, 72, 56), new LieuCarte("Terrain D", 395, 790, 70, 56),
            new LieuCarte("Terrain E", 515, 130, 60, 56), new LieuCarte("Terrain F", 60, 600, 70, 56),
            new LieuCarte("Terrain G", 150, 330, 70, 55),
        };
        // Les maisons de la prairie de l'ouest (d'après le plan de Benjamin), reliées par des chemins de terre.
        static readonly LieuCarte[] MaisonsOuestCarte =
        {
            new LieuCarte("Maison de la prairie", 92, 262, 20, 18), new LieuCarte("Ferme de l'ouest", 178, 250, 20, 18),
            new LieuCarte("Cabane de l'ouest", 100, 330, 20, 18),
        };

        // Les zones de la carte (nom et rectangle dans la scène, x et z), en lecture seule : la carte des PNJ de l'éditeur de dialogues
        // (2026-11-09) les dessine. Ne change rien à la carte.
        public static System.Collections.Generic.IEnumerable<(string nom, Rect zone)> ZonesDeLaCarte()
        {
            foreach (var lieu in TousLesLieux)
            {
                Vector3 c = lieu.Centre;
                Vector2 t = lieu.Taille;
                yield return (lieu.nom, new Rect(c.x - t.x / 2f, c.z - t.y / 2f, t.x, t.y));
            }
        }

        // Tous les lieux (gardés une fois faits : le relief les parcourt pour chacun de ses millions de points).
        static LieuCarte[] tousLesLieux;
        static LieuCarte[] TousLesLieux
        {
            get
            {
                if (tousLesLieux != null) return tousLesLieux;
                // Les domaines perchés d'abord : le replat d'un lieu passe après eux, ses voisins au fond de la vallée (le
                // quartier résidentiel sous les Hill) gardent leur sol plat.
                var lieux = new System.Collections.Generic.List<LieuCarte>
                {
                    DomaineHillCarte, DomaineFoxCarte, FermeStanleyCarte, ChampsStanleyCarte, VoisinCarte, TonTerrainCarte, MaisonColCarte, BeckwoodCarte,
                    RouteCommercialeCarte, ResidentielCarte, EquipementsCarte, IndustrielCarte, VoieFerreeCarte, CasseCarte,
                    DomaineReedCarte, MaisonIsoleeCarte, RanchFleuveCarte, AgenceFoxCarte,
                };
                lieux.AddRange(TerrainsAVendreCarte);
                lieux.AddRange(MaisonsOuestCarte);
                return tousLesLieux = lieux.ToArray();
            }
        }

        // Les routes (asphalte). La route de Stanley descend de sa ferme, longe ton terrain et arrive au bout ouest de
        // Main Street (les rues du quartier résidentiel s'y branchent). La route de l'ouest part de la route commerciale,
        // passe le col et dessert le vallon (le voisin, les terrains A, B, F, G). Depuis le centre-ville, les avenues
        // continuent : au nord dans le quartier résidentiel, jusqu'aux terrains C et E, au domaine des Fox et à celui des
        // Hill ; au sud vers la zone industrielle, le terrain D et le domaine des Reed. Main Street continue à l'est
        // jusqu'à la rue des équipements. Dans le centre-ville, les rues sont posées à part (ConstructeurBeckwood).
        static readonly Vector2[][] RoutesCarte =
        {
            RouteStanleyCarte,
            // La rue de la route commerciale (le motel et le supermarché au nord, le fast-food et le concessionnaire au sud).
            // Elle s'arrête au bout ouest du quartier : comme sur le plan de Benjamin (2026-10-16), aucune route ne
            // traverse les collines vers la prairie de l'ouest, on y va par la route du tour.
            new[] { new Vector2(450, 420), new Vector2(338, 420) },
            // La route du désert : de la route du tour, elle passe le fleuve sur le pont du désert et file vers le terrain F.
            new[] { new Vector2(250, 530), new Vector2(248.3f, 564.6f), PontDesertNord },
            new[] { PontDesertSud, new Vector2(190.7f, 600.4f), new Vector2(160, 620), new Vector2(130, 628) },
            // 1st Avenue monte au nord et tourne en arc pour rejoindre 2nd Avenue (plan de Benjamin, 2026-10-16 : plus
            // d'impasse au terrain C).
            new[]
            {
                new Vector2(492, 392), new Vector2(492, 232), new Vector2(497, 213), new Vector2(510, 202), new Vector2(532, 197),
                new Vector2(556, 197), new Vector2(574, 200),
            },
            // 2nd Avenue monte au nord, longe le terrain E et rejoint la route du tour entre la ferme de Stanley et les Hill.
            new[] { new Vector2(570, 392), new Vector2(570, 232), new Vector2(574, 200), new Vector2(590, 172), new Vector2(597, 110), new Vector2(600, 58) },
            RouteHillCarte,
            // L'avenue de l'ouest (celle de la route de Stanley) va d'Oak Street à la rue industrielle ; 2nd Street la
            // rejoint à l'ouest et va jusqu'à la rue des équipements à l'est (toutes les rues se rejoignent, 2026-10-16).
            new[] { new Vector2(449, 280), new Vector2(449, 245) },
            new[] { new Vector2(449, 420), new Vector2(449, 512) },
            new[] { new Vector2(449, 474.5f), new Vector2(458, 474.5f) },
            new[] { new Vector2(604, 474.5f), new Vector2(645, 474.5f) },
            // (L'allée des Fox n'est plus une route : un chemin de terre, CheminsOuest, depuis le 2026-11-08.)
            new[] { new Vector2(614, 420), new Vector2(645, 420) },
            // La rue des équipements, qui descend jusqu'à la route du tour.
            new[] { new Vector2(645, 245), new Vector2(645, 525), new Vector2(645, 590) },
            // La route du fleuve : de la zone industrielle, elle passe à côté de la casse et descend au pont ; de l'autre
            // côté, elle monte au ranch du fleuve.
            new[] { new Vector2(492, 500), new Vector2(492, 598), new Vector2(495, 640), PontFleuveNord },
            new[] { PontFleuveSud, new Vector2(498, 770), new Vector2(510, 800) },
            // (2026-12-07 : elle s'arrête à la route du tour. Son vieux bout en impasse, (570, 598) → (640, 640), n'était plus dans la
            // scène et traversait le parc de vente des bêtes en diagonale ; en face, l'entrée du parc la prolonge : ConstructeurParcVente.)
            new[] { new Vector2(570, 500), new Vector2(570, 590) },
            new[] { new Vector2(449, 512), new Vector2(640, 512) },
            // La route du tour de la carte (d'après le plan de Benjamin, 2026-10-16), une boucle le long des bords : du
            // bord ouest, elle monte au nord et passe au-dessus des Fox, longe la lisière jusqu'au coin des Hill, descend
            // le bord est, revient vers l'ouest entre la zone industrielle et la voie ferrée, passe au pied de la colline
            // du sud et rejoint la route du pont du désert ; de là, l'autre moitié longe le fleuve puis le bord ouest.
            new[]
            {
                // (2026-11-06 : elle fait le tour de la grande vallée de l'ouest, voir Migrations/ValleeOuest.)
                // (2026-11-08 : la vallée est un haut plateau ; la route descend son flanc en deux branches et un virage en épingle ; le sol est taillé sous elle par TaillerMontee, ValleeOuest.cs.)
                new Vector2(-545, 110), new Vector2(-548, -60), new Vector2(-490, -205), new Vector2(-330, -235), new Vector2(-150, -236),
                new Vector2(-60, -40), new Vector2(-48, -12), new Vector2(-30, -5), new Vector2(-15, -15), new Vector2(-5, -40), new Vector2(60, -215),
                new Vector2(100, -215), new Vector2(150, -170), new Vector2(178, -60), new Vector2(205, 10), new Vector2(260, 52), new Vector2(330, 58), new Vector2(420, 58), new Vector2(515, 52),
                new Vector2(600, 58), new Vector2(690, 62), new Vector2(745, 82), new Vector2(754, 160), new Vector2(755, 260),
                new Vector2(755, 520), new Vector2(755, 565), new Vector2(740, 590), new Vector2(645, 590), new Vector2(480, 590),
                new Vector2(350, 590), new Vector2(318, 596), new Vector2(290, 582), new Vector2(264, 550), new Vector2(250, 530),
            },
            new[]
            {
                // (2026-11-08 : la montée du sud du haut plateau, deux branches et un virage en épingle ; voir TaillerMontee, ValleeOuest.cs.)
                new Vector2(-545, 110), new Vector2(-530, 215), new Vector2(-440, 268), new Vector2(-250, 280), new Vector2(-150, 278),
                new Vector2(-60, 90), new Vector2(-48, 62), new Vector2(-30, 55), new Vector2(-15, 65), new Vector2(-5, 90), new Vector2(45, 262),
                new Vector2(60, 300), new Vector2(75, 355), new Vector2(115, 400), new Vector2(150, 450),
                new Vector2(195, 495), new Vector2(232, 520), new Vector2(250, 530),
            },
            // Les trois rues du quartier résidentiel (Oak Street, Elm Street et Pine Street), branchées sur la route de Stanley.
            new[] { new Vector2(449, 245), new Vector2(645, 245) },
            new[] { new Vector2(449, 295), new Vector2(645, 295) },
            new[] { new Vector2(449, 345), new Vector2(645, 345) },
        };

        // Les pistes (terre) : vers les terrains A et G, la maison du col, la casse auto ; et le réseau du désert, qui part
        // de la route du pont : vers la maison isolée, le terrain B, l'ouest et le sud (elles montent dans les contreforts,
        // jusqu'aux murs invisibles), entre les mesas.
        static readonly Vector2[][] PistesCarte =
        {
            new[] { new Vector2(494, 638), new Vector2(505, 638) },
            // Des chemins comme sur le plan de Benjamin : du terrain C à la route du tour, à travers la forêt du nord ; du
            // bout de la rue de la route commerciale à la maison du col, par le col.
            new[] { new Vector2(466, 150), new Vector2(462, 100), new Vector2(470, 55) },
            new[] { new Vector2(338, 420), new Vector2(322, 436), new Vector2(310, 452) },
            // Les chemins des champs de Stanley : depuis la route de Stanley, le long de sa cour ; depuis le coin d'Oak Street.
            // (lot 2b du 2026-11-08 : elle partait à 6 m de la route de Stanley sans la toucher, avec un virage de 6,7 m ; elle part de la route)
            new[] { new Vector2(390, 229), new Vector2(366, 226), new Vector2(362, 200), new Vector2(366, 185) },
            new[] { new Vector2(449, 245), new Vector2(436, 222), new Vector2(420, 198), new Vector2(414, 185) },
            // De la ferme de l'ouest au voisin. (Lot 2b du 2026-11-08 : elle était isolée, à 11-15 m des chemins de la vallée qu'elle longeait ; un court
            // raccord depuis leur jonction. Le chemin de la route du tour à la maison du col est retiré : elle est desservie par la piste du col et par
            // le chemin du sud de la vallée, et il faisait une deuxième jonction à 24 m de la fourche de la route du désert.)
            new[] { new Vector2(208, 232), new Vector2(218, 226) },
            // (Les 6 chemins de la prairie de l'ouest de la première carte sont retirés le 2026-11-08 : la vallée de l'ouest a ses chemins à elle,
            // CheminsOuest ; ceux-ci restaient peints en étoile autour des maisons et dans le Ranch de la prairie.)
            // (Lot 2b du 2026-11-08, autour du hameau : départ de la première décalé (ses départs et celui de la suivante étaient à 18 m l'un de
            // l'autre) ; la suivante ne longe plus la piste de la boucle sur ses 40 derniers mètres ; la piste qui finissait contre la grande mesa est
            // retirée (la maison isolée a déjà la sienne) ; celle qui finissait à 88 m de toute voie rejoint la piste de l'ouest.)
            new[] { new Vector2(188, 602), new Vector2(200, 700), new Vector2(228, 780), new Vector2(262, 818) },
            new[] { new Vector2(160, 620), new Vector2(140, 672), new Vector2(55, 690) },
            new[] { new Vector2(228, 780), new Vector2(290, 792), new Vector2(345, 800) },
            new[] { new Vector2(55, 690), new Vector2(32, 770), new Vector2(38, 860), new Vector2(110, 900) },
            new[] { new Vector2(200, 700), new Vector2(170, 760), new Vector2(130, 772), new Vector2(80, 776), new Vector2(32, 770) },
        };

        // Les collines douces (sur le plan : centre, demi-largeur, demi-profondeur, hauteur en m) : celle du domaine des
        // Hill et celle au nord de la ville. (2026-10-16 : la ligne de collines du milieu et la colline des Fox sont
        // devenues des massifs, plus bas ; les petites bosses de la prairie de l'ouest sont enlevées.)
        static readonly (float x, float y, float rx, float ry, float hauteur)[] CollinesCarte =
        {
            (675, 150, 90, 65, 22), (515, 78, 60, 32, 16),
        };

        // Les massifs (2026-10-16, d'après le plan de Benjamin) : des collines de granit, données par leur ligne de crête
        // (sur le plan : x, y, demi-largeur et hauteur en m de chaque point ; entre deux points, tout est interpolé) et par
        // leur flanc raide (sa direction sur le plan en degrés, 0 vers l'est, 90 vers le sud, et combien il est
        // raccourci). Sur leurs hauts, des chaos de granit (des dômes de roche nue) ; des pins serrés entre eux
        // (PlanterPaysage). Une seule ligne de collines au milieu, entre la prairie de l'ouest et la ville, du bois au
        // nord-ouest de la ferme de Stanley jusqu'à la route du tour au sud, son flanc raide face à la ville ; elle
        // descend presque au fond de la vallée au col, où est la maison du col. Et la colline des Fox, qui tombe en
        // falaise au sud, sous leur villa.
        static readonly (float cote, float raide, (float x, float y, float demiLargeur, float hauteur)[] crete)[] MassifsCarte =
        {
            (0f, 1.15f, new[]
            {
                (292f, 118f, 45f, 20f), (300f, 175f, 55f, 26f), (312f, 245f, 55f, 32f), (298f, 320f, 58f, 36f), (290f, 390f, 48f, 26f),
                (300f, 459f, 30f, 3f), (318f, 505f, 50f, 30f), (322f, 555f, 32f, 14f),
            }),
            (90f, 1.6f, new[] { (120f, 112f, 58f, 20f), (180f, 112f, 58f, 20f) }),
        };

        // Les mesas du désert, au sud : des collines au sommet plat et aux flancs raides (même format que les collines).
        static readonly (float x, float y, float rx, float ry, float hauteur)[] MesasCarte =
        {
            // (2026-10-16 : le désert est au sud-ouest du fleuve, ses mesas y sont. Celle de l'est, près des Reed, coupée
            // par la voie ferrée et la route du tour, est enlevée.)
            (120, 720, 40, 24, 14), (80, 800, 35, 22, 16), (170, 852, 40, 18, 13), (320, 872, 26, 15, 12),
        };

        // ───── La construction ─────

        [OutilRanch("Ranch/Construire la carte principale")]
        public static void ConstruireCartePrincipale()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Ranch : quitte le mode Play avant de construire la carte principale.");
                return;
            }
            // Le relief existe déjà : il va être refait (2026-11-17, audit : sculptures, passes, sol et herbe peints partaient sans copie
            // ni avertissement). Un seul dialogue, qui dit tout ; puis la copie, et rien n'est fait si elle échoue.
            string cheminRelief = DossierCarte + "/Relief.asset";
            bool reliefExiste = File.Exists(cheminRelief);
            if (reliefExiste ? !ConfirmerReliefRefait() : !ConfirmerReconstruction(CheminCartePrincipale)) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string copie = null;
            if (reliefExiste)
            {
                copie = CopierAvantReconstruction(cheminRelief);
                if (copie == null)
                {
                    if (!Application.isBatchMode)
                        EditorUtility.DisplayDialog("Carte non reconstruite", "La copie de la scène et du relief n'a pas pu se faire (voir la console) : rien n'est fait.", "OK");
                    return;
                }
            }
            else if (File.Exists(CheminCartePrincipale))
            {
                // Pas de relief, mais une scène (2026-11-17, relecture) : elle est remplacée aussi, donc copiée avant ; rien n'est fait si la copie échoue.
                string copieScene = null;
                try { copieScene = SauvegardeAvant.Faire("reconstruction-carte", CheminCartePrincipale); }
                catch (System.Exception e) { Debug.LogException(e); }
                if (copieScene == null)
                {
                    Debug.LogError($"Ranch : la copie de {CheminCartePrincipale} avant la reconstruction n'a pas pu se faire : rien n'est fait.");
                    if (!Application.isBatchMode)
                        EditorUtility.DisplayDialog("Carte non reconstruite", "La copie de la scène n'a pas pu se faire (voir la console) : rien n'est fait.", "OK");
                    return;
                }
            }

            bool retouchesRemises = false;
            try
            {
                ConstruireCartePrincipaleApresCopie(copie, ref retouchesRemises);
            }
            catch (System.Exception e)
            {
                // 2026-11-17 (relecture) : les fichiers d'état des passes sont déjà partis dans la copie ; on dit où, et on tente de remettre
                // les sculptures sur le terrain tel qu'il est (sinon la référence manque et elles ne seraient plus gardées).
                Debug.LogException(e);
                if (copie == null)
                {
                    Debug.LogError("Ranch : la construction de la carte principale s'est arrêtée sur une erreur (voir au-dessus).");
                    return;
                }
                Debug.LogError($"Ranch : la construction de la carte principale s'est arrêtée sur une erreur (voir au-dessus). Copie d'avant (scène, relief, " +
                               $"terrains du fond, fichiers des passes) : {copie}. Pour revenir en arrière : remettre ces fichiers à leur place.");
                // (Pas si l'erreur est venue pendant ou après RemettreRetouches : elles seraient ajoutées deux fois.)
                if (!retouchesRemises)
                    try { if (TerrainDeLaCarte()) RemettreRetouches(); }
                    catch (System.Exception e2) { Debug.LogException(e2); }
            }
        }

        // La construction elle-même, une fois la copie faite (« copie » : son dossier, ou null s'il n'y avait pas de relief à garder).
        // « retouchesRemises » passe à vrai juste avant RemettreRetouches (lu par l'appelant si une erreur arrive).
        static void ConstruireCartePrincipaleApresCopie(string copie, ref bool retouchesRemises)
        {
            CreerDossier("Assets", "Ranch");
            CreerDossier(DossierRanch, "Genere");
            CreerDossier(DossierGenere, "Materiaux");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Chargés APRÈS NewScene (voir Construire).
            var reglages = ChargerOuCreerReglages();
            var m = CreerMateriaux();

            ConstruireEnvironnement(m, m.prairie, solEtLimites: false);
            var temps = new GameObject("Temps").AddComponent<Temps>();
            Lier(temps, "reglages", reglages);
            ConstruireJourNuit(reglages, temps);
            AjouterAmbiance();
            AmbianceContrastee();
            AjouterNuages();

            var terrain = ConstruireRelief(out var relief);
            ConstruireLimitesCarte();

            // John, à la ferme de son père, et son interface.
            Vector3 centreFerme = FermeStanleyCarte.Centre;
            ConstruireJoueur(m, reglages, DepartJohn(centreFerme), out var cameraJoueur, out var mains, out var interaction);
            // La carte est grande : la caméra voit jusqu'aux montagnes.
            if (cameraJoueur) cameraJoueur.farClipPlane = 1800f;
            var interfaceJeu = ConstruireInterface(reglages, out var canvas);
            // Pour cliquer dans les menus (coffres, PNJ, PC).
            FabriqueUI.AssurerClics(canvas.GetComponent<Canvas>());
            ConstruireInventaireJoueur(m, reglages, canvas, mains, interfaceJeu);
            ConstruirePoseObjets(m, reglages, mains, interfaceJeu, interaction);
            Lier(interaction, "interfaceJeu", interfaceJeu);
            ConstruireAffichageHeure(temps);

            ConstruireFermeStanley(m, reglages, temps, canvas, centreFerme);

            var lieux = new GameObject("Lieux").transform;
            Piquets(lieux, TonTerrainCarte, MateriauExistant("PiquetJaune", new Color(0.95f, 0.75f, 0.12f)));
            ConstruireChampsStanley(lieux);
            foreach (var terrainAVendre in TerrainsAVendreCarte) TerrainAVendre(m, lieux, terrainAVendre);
            foreach (var habitant in new[] { VoisinCarte, MaisonColCarte, MaisonIsoleeCarte }) MaisonHabitant(lieux, habitant);
            foreach (var habitant in MaisonsOuestCarte) MaisonHabitant(lieux, habitant);
            ConstruireDomaineHill(lieux);
            ConstruireDomaineReed(m, lieux);
            ConstruireDomaineFox(m, lieux);
            ConstruireAgenceFox(lieux);
            ConstruirePanneauFox(lieux);
            ConstruireBeckwood(m, lieux);
            AjouterOuvrierEnVille(reglages);
            ConstruireRouteCommerciale(lieux);
            ConstruireQuartierResidentiel(m, lieux);
            ConstruireEquipements(m, lieux);
            ConstruireZoneIndustrielle(lieux);
            ConstruireRanchFleuve(lieux);
            PlanterPaysage(m, terrain, relief);
            var routes = PoserRoutes(terrain);
            PoserFleuve(terrain);
            PoserFaune(terrain);
            AjouterPoussiere(m.particules, terrain);
            // En dernier : l'herbe ne doit pas traverser ce qui vient d'être posé.
            DegagerHerbe(terrain, GameObject.Find("Paysage")?.transform, routes);
            // Le chantier du tutoriel (départ de John, petite propriété, suite et magasins) : il se pose sur la carte construite.
            Etape("Ton terrain et la suite du tutoriel", PoserTonTerrainEtLaSuite);
            PasserALaNature(scene);
            // Les sculptures gardées avant (CopierAvantReconstruction) : le terrain construit devient la référence, elles sont remises dessus.
            if (copie != null)
            {
                retouchesRemises = true;   // dès ici : ne pas les remettre une deuxième fois si la suite échoue
                RemettreRetouches();
            }

            EditorSceneManager.SaveScene(scene, CheminCartePrincipale);
            AssetDatabase.SaveAssets();
            EditorPrefs.SetInt(CleVersionCartePrincipale, VersionGenerateur);
            Debug.Log($"Ranch : carte principale générée ({CheminCartePrincipale}). Appuie sur Play : John commence chez Stanley.");
            if (copie != null)
                Debug.Log($"Ranch : copie d'avant la reconstruction (scène, relief, fichiers des passes) : {copie}. Les passes du relief ne sont pas posées : " +
                          "fenêtre « Relief de la carte » > « Tout refaire ».");
        }

        // Le dialogue de la reconstruction quand le relief existe déjà (il remplace ConfirmerReconstruction, qui ne parle que de la scène).
        static bool ConfirmerReliefRefait()
        {
            if (Application.isBatchMode) return true;
            return EditorUtility.DisplayDialog("Reconstruire la carte principale ?",
                $"La scène {CheminCartePrincipale} est remplacée entièrement : ce que tu y as réglé à la main est perdu (les prefabs et ReglagesRanch " +
                "ne sont pas touchés).\n\n" +
                "Le relief (Genere/Carte/Relief.asset, partagé avec le tutoriel) est REFAIT depuis le générateur : la gorge, le désert agrandi, la vallée " +
                "de l'ouest et les montagnes disparaissent (à reposer ensuite : fenêtre « Relief de la carte » > « Tout refaire »), ainsi que la peinture " +
                "du sol et l'herbe peintes à la main.\n\n" +
                "Tes sculptures du relief sont gardées et remises (celles faites depuis la dernière passe de la fenêtre).\n\n" +
                "Avant tout : copie de la scène, du relief et des fichiers des passes dans Sauvegardes/Avant-reconstruction-carte_<date>/. " +
                "Si la copie échoue, rien n'est fait.",
                "Reconstruire", "Annuler");
        }

        // Les fichiers d'état des passes du relief (Sauvegardes/) : chacun décrit le relief d'AVANT une passe ; après une reconstruction ils
        // décrivent l'ancien terrain, et « Refaire les montagnes » / « Tout refaire » remettraient cet ancien état. Ils partent dans la copie.
        // (Gardés : Relief-retouches.bin et Relief-avant-derniere-passe.bin, réécrits juste avant ; Relief-avant-routes.asset ; Routes-surfaces.bin.)
        static readonly string[] FichiersEtatPasses =
        {
            BaseReliefSud, AncienneBaseSud, CopieReliefSud,
            BaseReliefDesert, BaseSolDesert, BaseSolEstDesert, BaseHerbeDesert,
            BaseReliefTunnel,
            BaseReliefFinition, BaseSolFinition, BaseSolMontagnes, BaseSolPrairie,
            BaseSolAffleurements,
            FichierSansRetouches, FichierHerbeSansRetouches,
        };

        // Avant d'écrire quoi que ce soit : la copie (scène, relief, terrains du fond), les sculptures gardées (GarderRetouches, sur le relief
        // actuel), puis les fichiers d'état des passes déplacés dans la copie. Rend le dossier de la copie, ou null : la reconstruction ne se fait pas.
        static string CopierAvantReconstruction(string cheminRelief)
        {
            var chemins = new System.Collections.Generic.List<string> { CheminCartePrincipale, cheminRelief };
            for (int k = 0; k < 8; k++) chemins.Add($"{DossierCarte}/Fond{k}.asset");
            string dossier;
            try
            {
                dossier = SauvegardeAvant.Faire("reconstruction-carte", chemins.ToArray());
                if (dossier == null || !File.Exists(Path.Combine(dossier, Path.GetFileName(cheminRelief))))
                {
                    Debug.LogError("Ranch : la copie du relief avant la reconstruction n'a pas pu se faire : rien n'est fait.");
                    return null;
                }
                var donnees = AssetDatabase.LoadAssetAtPath<TerrainData>(cheminRelief);
                if (donnees) GarderRetouches(donnees);
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                Debug.LogError("Ranch : la copie avant la reconstruction a échoué : rien n'est fait.");
                return null;
            }
            int deplaces = 0;
            foreach (string fichier in FichiersEtatPasses)
            {
                string source = CheminSauvegardeSud(fichier);
                if (!File.Exists(source)) continue;
                try
                {
                    File.Move(source, Path.Combine(dossier, fichier));
                    deplaces++;
                }
                catch (System.Exception e)
                {
                    // Un fichier qui ne part pas : on s'arrête avant de toucher au relief (ceux déjà déplacés sont dans la copie, à remettre à la main).
                    Debug.LogException(e);
                    Debug.LogError($"Ranch : {fichier} n'a pas pu être déplacé dans {dossier} : rien n'est reconstruit. Les {deplaces} fichiers déjà déplacés " +
                                   "y sont : les remettre dans Sauvegardes/ pour revenir à l'état d'avant.");
                    return null;
                }
            }
            Debug.Log($"Ranch : {deplaces} fichiers d'état des passes du relief déplacés dans {dossier}.");
            return dossier;
        }

        // Des murs invisibles un peu à l'intérieur de la pente du bord : on ne grimpe pas aux montagnes. Au sud, la vallée
        // du fleuve recule les murs : celui de la bande du sud-ouest, puis celui du coin du sud-est, plus bas (un mur entre
        // les deux, à l'ouest du coin) ; les murs de l'ouest et de l'est descendent jusqu'à eux.
        static void ConstruireLimitesCarte()
        {
            var limites = new GameObject("Limites").transform;
            const float bord = DemiZoneJouable + 18f, hauteur = 140f;
            float ouestCoin = CentreCoinSudEst.x - DemiCoinSudEst.x - 18f, sudCoin = CentreCoinSudEst.y - DemiCoinSudEst.y - 18f;
            float sudBande = CentreCoinSudOuest.y - DemiCoinSudOuest.y - 18f;
            void Mur(float x0, float z0, float x1, float z1) =>
                MurInvisible(limites, new Vector3((x0 + x1) / 2f, 40f, (z0 + z1) / 2f), new Vector3(Mathf.Max(1f, x1 - x0), hauteur, Mathf.Max(1f, z1 - z0)));
            Mur(-bord, bord, bord, bord);
            Mur(-bord, sudBande, -bord, bord);
            Mur(bord, sudCoin, bord, bord);
            Mur(-bord, sudBande, ouestCoin, sudBande);
            Mur(ouestCoin, sudCoin, ouestCoin, sudBande);
            Mur(ouestCoin, sudCoin, bord, sudCoin);
        }

        // ───── Les lieux (maquette) ─────

        // Des piquets autour d'un lieu, tous les 6 m environ, la tête de la couleur donnée.
        static void Piquets(Transform parent, LieuCarte lieu, Material tete)
        {
            var racine = new GameObject("Piquets " + lieu.nom).transform;
            racine.SetParent(parent, false);
            racine.position = lieu.Centre;
            var bois = MateriauExistant("BoisRatelier", new Color(0.55f, 0.38f, 0.22f));
            float x = lieu.Taille.x / 2f, z = lieu.Taille.y / 2f;
            var coins = new[] { new Vector3(-x, 0f, -z), new Vector3(x, 0f, -z), new Vector3(x, 0f, z), new Vector3(-x, 0f, z) };
            for (int c = 0; c < 4; c++)
            {
                Vector3 a = coins[c], b = coins[(c + 1) % 4];
                int nombre = Mathf.Max(1, Mathf.RoundToInt(Vector3.Distance(a, b) / 6f));
                for (int i = 0; i < nombre; i++)
                {
                    // Pas de piquet sur une route (ni sur son trottoir).
                    Vector3 monde = racine.TransformPoint(Vector3.Lerp(a, b, i / (float)nombre));
                    if (SurUneRouteKit(monde)) continue;
                    // Posé sur le sol (sans ça, il est à la hauteur du lieu : enterré sur une pente, en l'air dans un creux).
                    PoserPiquet(racine, monde, bois, tete, true);
                }
            }
        }

        // Un terrain à vendre : ses piquets à tête blanche et un panneau « À VENDRE » au bord, côté route.
        static void TerrainAVendre(Materiaux m, Transform parent, LieuCarte lieu)
        {
            Piquets(parent, lieu, MateriauExistant("PiquetBlanc", new Color(0.95f, 0.95f, 0.93f)));
            Vector3 route = PointDeVoieLePlusProche(lieu.Centre);
            Vector3 bord = PointDuBord(lieu, route, 1.5f);
            Vector3 face = route - bord;
            face.y = 0f;
            var panneau = ConstruirePanneauTexte(m, "AVendre", bord, face.sqrMagnitude > 0.01f ? face.normalized : Vector3.back, "À VENDRE");
            panneau.name = "À vendre " + lieu.nom;
            panneau.transform.SetParent(parent, true);
        }

        // La maison d'un habitant (prefab MaisonHabitant), au milieu de son lieu, la porte vers la voie la plus proche.
        static void MaisonHabitant(Transform parent, LieuCarte lieu)
        {
            Vector3 face = PointDeVoieLePlusProche(lieu.Centre) - lieu.Centre;
            face.y = 0f;
            var maison = InstancierPrefab("MaisonHabitant", ConstruireModeleMaisonHabitant,
                lieu.Centre, Quaternion.LookRotation(face.sqrMagnitude > 0.01f ? face.normalized : Vector3.back), DossierVille);
            maison.name = lieu.nom;
            maison.SetParent(parent, true);
        }

        static Transform ConstruireModeleMaisonHabitant() => ConstruireModeleMaisonSimple("MaisonHabitant", new Vector3(8f, 3.2f, 7f),
            MateriauExistant("MurBardage", new Color(0.88f, 0.86f, 0.8f)), MateriauExistant("ToitArdoise", new Color(0.3f, 0.3f, 0.33f)));

        // Une maison simple de maquette, la porte vers +Z : des murs, un toit à deux pans (« pente » en degrés).
        static Transform ConstruireModeleMaisonSimple(string nom, Vector3 taille, Material murs, Material toit, float pente = 30f)
        {
            var racine = new GameObject(nom).transform;
            Bloc(PrimitiveType.Cube, "Murs", racine, new Vector3(0f, taille.y / 2f, 0f), taille, murs);
            float demi = taille.z / 2f, angle = pente * Mathf.Deg2Rad;
            float montee = demi * Mathf.Tan(angle), longueur = demi / Mathf.Cos(angle) + 0.4f;
            foreach (float cote in new[] { 1f, -1f })
            {
                var pan = Bloc(PrimitiveType.Cube, "Toit", racine, new Vector3(0f, taille.y + montee / 2f, cote * demi / 2f),
                    new Vector3(taille.x + 0.6f, 0.2f, longueur), toit);
                pan.transform.localRotation = Quaternion.Euler(cote * pente, 0f, 0f);
            }
            var sombre = MateriauExistant("Vitrine", new Color(0.15f, 0.18f, 0.22f));
            Bloc(PrimitiveType.Cube, "Porte", racine, new Vector3(0f, 1.05f, demi + 0.02f), new Vector3(Mathf.Min(1.2f, taille.x * 0.2f) * (taille.y > 6f ? 2.5f : 1f), 2.1f, 0.05f), sombre, false);
            return racine;
        }

        // ───── Outils du plan ─────

        // Le point des routes et des pistes le plus proche (en y = hauteur du point donné).
        static Vector3 PointDeVoieLePlusProche(Vector3 point)
        {
            var p = new Vector2(point.x, point.z);
            Vector2 meilleur = p;
            float distance = float.MaxValue;
            foreach (var voies in new[] { RoutesCarte, PistesCarte })
                foreach (var trace in voies)
                    for (int k = 0; k < trace.Length - 1; k++)
                    {
                        Vector2 a = PlanVersScene(trace[k]), b = PlanVersScene(trace[k + 1]), ab = b - a;
                        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-6f));
                        Vector2 q = a + ab * t;
                        float d = (q - p).sqrMagnitude;
                        if (d < distance)
                        {
                            distance = d;
                            meilleur = q;
                        }
                    }
            return new Vector3(meilleur.x, point.y, meilleur.y);
        }

        // Le point du bord d'un lieu le plus proche de « vers », rentré de « retrait » mètres.
        static Vector3 PointDuBord(LieuCarte lieu, Vector3 vers, float retrait)
        {
            Vector3 c = lieu.Centre;
            float x = lieu.Taille.x / 2f - retrait, z = lieu.Taille.y / 2f - retrait;
            float px = Mathf.Clamp(vers.x - c.x, -x, x), pz = Mathf.Clamp(vers.z - c.z, -z, z);
            // Dedans : poussé jusqu'au côté le plus proche.
            if (Mathf.Abs(px) < x && Mathf.Abs(pz) < z)
            {
                if (x - Mathf.Abs(px) < z - Mathf.Abs(pz)) px = Mathf.Sign(px) * x;
                else pz = Mathf.Sign(pz) * z;
            }
            return new Vector3(c.x + px, lieu.hauteur, c.z + pz);
        }

        // ───── Le paysage : la végétation et les rochers ─────
        // Le Montana : au nord une forêt de conifères (prefab Decor/Sapin) qui monte dans les montagnes ; au milieu la
        // prairie sèche, des pins serrés et des blocs de granit (Decor/Rocher) sur les massifs, quelques arbres ronds
        // (Decor/Arbre) sur les collines douces et de l'armoise (Decor/Armoise) çà et là ;
        // au sud, la forêt du fleuve (des pins jusque dans les prés près de la ville, des rochers sur les rives) ; au
        // sud-ouest, un reste de désert : de l'armoise, des rochers (Decor/Rocher), une mesa. Jamais sur un lieu, une route
        // ou une pente trop raide.

        // La forêt du nord commence vers z = 230 dans la scène.
        const float ZForet = 230f;

        // De 0 (prairie) à 1 (forêt) vers le nord, et vers le sud derrière la voie ferrée (la forêt du fleuve,
        // PartForetFleuve) ; le désert ne reste qu'au sud-ouest, à l'ouest de x -300 (2026-10-16).
        // Le désert (PartDesert) est dans ConstructeurFleuve : au sud-ouest du fleuve.
        static float PartForet(float x, float z) => Mathf.Max(Lisse((z - ZForet + 40f) / 80f), PartForetFleuve(x, z));

        static void PlanterPaysage(Materiaux m, Terrain terrain, ReliefCarte relief)
        {
            var arbre = PrefabModele("Arbre", () => ConstruireModeleArbre(m), "Decor");
            var sapin = PrefabModele("Sapin", ConstruireModeleSapin, "Decor");
            var armoise = PrefabModele("Armoise", ConstruireModeleArmoise, "Decor");
            var rocher = PrefabModele("Rocher", ConstruireModeleRocher, "Decor");
            var parent = new GameObject("Paysage").transform;
            var hasard = new System.Random(42);
            float Hasard() => (float)hasard.NextDouble();
            float Aleatoire(float demi) => (Hasard() * 2f - 1f) * demi;
            var donnees = terrain.terrainData;
            Vector3 origine = terrain.transform.position;

            void Planter(GameObject modele, float x, float z, float echelle, float penteMax, float marge, bool penche = false, bool surLaRive = false)
            {
                foreach (var lieu in TousLesLieux) if (lieu.Distance(x, z) < marge) return;
                if (relief.DistanceRoute(x, z) < 6f || relief.DistancePiste(x, z) < 3.5f) return;
                // Rien dans l'eau ; seuls les rochers vont sur les rives. Les clairières restent dégagées.
                if (!surLaRive && relief.DistanceFleuve(x, z) < DemiLargeurFleuve + 5f) return;
                if (!surLaRive && DansUneClairiere(x, z)) return;
                float u = (x - origine.x) / TailleRelief, v = (z - origine.z) / TailleRelief;
                if (u < 0f || v < 0f || u > 1f || v > 1f || donnees.GetSteepness(u, v) > penteMax) return;
                var position = new Vector3(x, 0f, z);
                position.y = terrain.SampleHeight(position) + origine.y - 0.1f;
                var objet = (GameObject)PrefabUtility.InstantiatePrefab(modele, parent);
                var rotation = penche
                    ? Quaternion.Euler(Hasard() * 30f - 15f, Hasard() * 360f, Hasard() * 30f - 15f)
                    : Quaternion.Euler(0f, Hasard() * 360f, 0f);
                objet.transform.SetPositionAndRotation(position, rotation);
                objet.transform.localScale = Vector3.one * echelle;
            }

            // La forêt du nord, dans la zone jouable et sur la pente du bord.
            float zone = DemiZoneJouable + LargeurBord;
            for (int k = 0; k < 3000; k++)
            {
                float x = Aleatoire(zone), z = ZForet - 60f + Hasard() * (zone - ZForet + 60f);
                if (Hasard() < PartForet(x, z)) Planter(sapin, x, z, 0.8f + Hasard() * 0.7f, 40f, 6f);
            }
            // Les bois autour de la ville (plan de Benjamin, 2026-10-16) : pas de champs vides entre les quartiers, les
            // terrains et les domaines, mais une forêt de pins serrés, avec quelques clairières ; de la ligne de collines au
            // bord est, de la forêt du nord à la voie ferrée. Jusqu'à 6 m des lieux, jamais sur une voie.
            for (int k = 0; k < 16000; k++)
            {
                float x = -60f + Hasard() * 420f, z = 340f - Hasard() * 540f;
                float bois = Lisse((Mathf.PerlinNoise(x * 0.012f + 5f, z * 0.012f + 77f) - 0.25f) / 0.2f);
                if (Hasard() < 0.75f * bois) Planter(sapin, x, z, 0.8f + Hasard() * 0.7f, 35f, 6f);
            }
            // La forêt du fleuve, dans toute la vallée du sud et sur sa pente du bord : par bosquets serrés, avec des trouées
            // et les clairières des bêtes sauvages ; des buissons dessous.
            var buissonForet = PrefabModele("Buisson", ConstruireModeleBuisson, "Decor");
            float estCoin = CentreCoinSudEst.x + DemiCoinSudEst.x + LargeurBord, sudCoin = CentreCoinSudEst.y - DemiCoinSudEst.y - LargeurBord;
            for (int k = 0; k < 8000; k++)
            {
                float x = -zone + Hasard() * (estCoin + zone), z = -190f + Hasard() * (sudCoin + 190f);
                if (HorsZone(x, z) > LargeurBord) continue;
                float bosquets = Lisse((Mathf.PerlinNoise(x * 0.02f + 3f, z * 0.02f + 11f) - 0.28f) / 0.25f);
                if (Hasard() < PartForetFleuve(x, z) * bosquets) Planter(sapin, x, z, 0.8f + Hasard() * 0.8f, 40f, 6f);
                else if (Hasard() < 0.15f * PartForetFleuve(x, z)) Planter(buissonForet, x, z, 0.6f + Hasard() * 0.8f, 35f, 4f);
            }
            // Le désert, partout où il y en a (jusque sur la pente du bord) : des saguaros, de l'armoise, des rochers rouges.
            var cactus = PrefabModele("Cactus", ConstruireModeleCactus, "Decor");
            var rocherRouge = PrefabModele("RocherRouge", ConstruireModeleRocherRouge, "Decor");
            for (int k = 0; k < 6000; k++)
            {
                float x = -zone + Hasard() * 2f * zone, z = -760f + Hasard() * (zone + 760f);
                if (HorsZone(x, z) > LargeurPenteBord * 0.6f) continue;
                float desert = PartDesert(x, z);
                if (desert < 0.05f) continue;
                float tirage = Hasard();
                if (tirage < 0.05f * desert) Planter(cactus, x, z, 0.7f + Hasard() * 0.6f, 30f, 4f);
                else if (tirage < 0.17f * desert) Planter(armoise, x, z, 0.6f + Hasard() * 0.8f, 35f, 3f);
                else if (tirage < 0.21f * desert) Planter(rocherRouge, x, z, 0.5f + Hasard() * Hasard() * 3f, 50f, 4f, true);
            }
            // Des pins épars dans les prés entre la ville et la forêt du fleuve, de plus en plus serrés vers elle : la forêt
            // déborde jusqu'aux bâtiments (pas sur les lieux ni les routes).
            for (int k = 0; k < 1200; k++)
            {
                float x = Aleatoire(DemiZoneJouable), z = -10f - Hasard() * 200f;
                float lisiere = Lisse((-z - 10f) / 190f);
                if (Hasard() < 0.5f * lisiere * (1f - PartDesert(x, z))) Planter(sapin, x, z, 0.7f + Hasard() * 0.7f, 35f, 8f);
            }
            // Des rochers et des galets sur les rives du fleuve.
            var axeFleuve = AxeFleuve();
            for (int k = 0; k < 750; k++)
            {
                var (point, _) = axeFleuve[hasard.Next(axeFleuve.Count)];
                float angle = Hasard() * Mathf.PI * 2f, ecart = DemiLargeurFleuve + 0.5f + Hasard() * 5f;
                float x = point.x + Mathf.Cos(angle) * ecart, z = point.y + Mathf.Sin(angle) * ecart;
                if (HorsZone(x, z) > LargeurBord + 30f) continue;
                Planter(rocher, x, z, 0.5f + Hasard() * Hasard() * 2.2f, 60f, 4f, true, true);
            }
            // Les massifs, comme sur le plan de Benjamin : des pins serrés partout où la pente le permet, sauf sur la roche nue
            // de leurs chaos de granit (un tirage tous les 20 m² environ). (Les gros blocs posés dessus le 2026-10-16 sont
            // enlevés : des sphères grises, trop laides.)
            var emprise = EmpriseMassifs();
            int essais = Mathf.RoundToInt(emprise.width * emprise.height / 20f);
            for (int k = 0; k < essais; k++)
            {
                float x = emprise.xMin + Hasard() * emprise.width, z = emprise.yMin + Hasard() * emprise.height;
                if (HauteurMassifs(x, z, out _) < 1.5f) continue;
                float chaos = relief.RocheMassifs(x, z);
                if (chaos <= 0.4f && Hasard() < 0.65f * (1f - chaos)) Planter(sapin, x, z, 0.8f + Hasard() * 0.7f, 40f, 6f);
            }
            // Quelques arbres ronds sur les collines douces (des conifères près de la forêt, rien dans le désert).
            foreach (var (px, py, rx, ry, _) in CollinesCarte)
            {
                Vector2 c = PlanVersScene(new Vector2(px, py));
                int nombre = Mathf.RoundToInt(rx * ry / 260f);
                for (int k = 0; k < nombre; k++)
                {
                    float angle = Hasard() * Mathf.PI * 2f, r = Mathf.Sqrt(Hasard()) * 0.85f;
                    float x = c.x + Mathf.Cos(angle) * rx * r, z = c.y + Mathf.Sin(angle) * ry * r;
                    if (Hasard() < PartDesert(x, z)) continue;
                    Planter(PartForet(x, z) > 0.5f ? sapin : arbre, x, z, 0.8f + Hasard() * 0.6f, 32f, 6f);
                }
            }
            // Des bosquets d'arbres ronds dans la prairie (ni dans le désert, ni dans la forêt), et des buissons verts.
            var buisson = PrefabModele("Buisson", ConstruireModeleBuisson, "Decor");
            for (int g = 0; g < 45; g++)
            {
                float cx = Aleatoire(DemiZoneJouable - 20f), cz = Aleatoire(DemiZoneJouable - 20f);
                if (Hasard() < PartDesert(cx, cz) || Hasard() < PartForet(cx, cz)) continue;
                int nombre = 3 + hasard.Next(5);
                // Dans la prairie de l'ouest (à l'ouest de la ligne de collines), des pins, comme sur le plan.
                var modeleBosquet = cx < -70f ? sapin : arbre;
                for (int k = 0; k < nombre; k++)
                    Planter(modeleBosquet, cx + Aleatoire(12f), cz + Aleatoire(12f), 0.7f + Hasard() * 0.7f, 30f, 8f);
            }
            // La prairie de l'ouest, d'après le plan : des bosquets de pins plus serrés et des affleurements de granit
            // (des groupes de gros rochers gris) entre les maisons et les chemins.
            for (int g = 0; g < 30; g++)
            {
                float cx = -345f + Hasard() * 270f, cz = -30f + Hasard() * 270f;
                int nombre = 6 + hasard.Next(9);
                for (int k = 0; k < nombre; k++)
                    Planter(sapin, cx + Aleatoire(15f), cz + Aleatoire(15f), 0.7f + Hasard() * 0.7f, 35f, 8f);
            }
            for (int g = 0; g < 14; g++)
            {
                float cx = -345f + Hasard() * 270f, cz = -30f + Hasard() * 270f;
                int nombre = 3 + hasard.Next(4);
                for (int k = 0; k < nombre; k++)
                    Planter(rocher, cx + Aleatoire(6f), cz + Aleatoire(6f), 1.5f + Hasard() * 2.5f, 45f, 6f, true);
            }
            for (int k = 0; k < 900; k++)
            {
                float x = Aleatoire(DemiZoneJouable), z = Aleatoire(DemiZoneJouable);
                if (Hasard() < 0.6f * (1f - 0.9f * PartDesert(x, z))) Planter(buisson, x, z, 0.6f + Hasard() * 0.8f, 35f, 4f);
            }
            // L'armoise : partout dans la prairie sèche, de plus en plus serrée vers le sud, absente de la forêt.
            for (int k = 0; k < 3000; k++)
            {
                float x = Aleatoire(DemiZoneJouable), z = Aleatoire(DemiZoneJouable);
                if (Hasard() < 0.12f + 0.88f * PartDesert(x, z) - PartForet(x, z)) Planter(armoise, x, z, 0.6f + Hasard() * 0.8f, 35f, 3f);
            }
            // Les rochers : dans le désert surtout, quelques-uns ailleurs.
            for (int k = 0; k < 900; k++)
            {
                float x = Aleatoire(zone), z = Aleatoire(zone);
                if (Hasard() < 0.04f + 0.5f * PartDesert(x, z)) Planter(rocher, x, z, 0.5f + Hasard() * Hasard() * 2.5f, 50f, 4f, true);
            }
            // La pente du bord (une forêt dense au pied des montagnes, juste derrière la route du tour, comme sur le plan)
            // et les montagnes : des conifères (plus bas que la neige), ou des rochers côté désert. Le bord est cherché
            // autour de toute la zone, agrandissements du sud compris.
            float loin = TailleRelief / 2f - 50f;
            for (int k = 0; k < 5600; k++)
            {
                bool bord = k < 4000;
                float x = bord ? -460f + Hasard() * 920f : Aleatoire(loin), z = bord ? -760f + Hasard() * 1220f : Aleatoire(loin);
                float dehors = HorsZone(x, z);
                if (dehors < -8f || dehors > 480f || (bord && dehors > LargeurPenteBord + 10f)) continue;
                if (Hasard() < PartDesert(x, z))
                {
                    if (Hasard() < 0.3f) Planter(rocher, x, z, 1.5f + Hasard() * 3f, 60f, 0f, true);
                }
                else if (Echantillon(relief.hauteurs, new Vector2(x, z)) < 150f) Planter(sapin, x, z, 1.1f + Hasard() * 0.9f, 42f, 0f);
            }
        }

        // Un conifère : un tronc, une ramure en fuseau et sa cime.
        static Transform ConstruireModeleSapin()
        {
            var racine = new GameObject("Sapin").transform;
            var aiguilles = MateriauExistant("AiguillesSapin", new Color(0.13f, 0.3f, 0.17f));
            Bloc(PrimitiveType.Cylinder, "Tronc", racine, new Vector3(0f, 1f, 0f), new Vector3(0.35f, 1f, 0.35f), MateriauExistant("BoisSombre", new Color(0.33f, 0.21f, 0.12f)));
            Bloc(PrimitiveType.Sphere, "Ramure", racine, new Vector3(0f, 4.2f, 0f), new Vector3(2.8f, 6f, 2.8f), aiguilles, false);
            Bloc(PrimitiveType.Sphere, "Cime", racine, new Vector3(0f, 7.6f, 0f), new Vector3(1.2f, 2.6f, 1.2f), aiguilles, false);
            return racine;
        }

        // Un buisson vert, bas et touffu (on passe au travers).
        static Transform ConstruireModeleBuisson()
        {
            var racine = new GameObject("Buisson").transform;
            var feuillage = MateriauExistant("FeuillageBuisson", new Color(0.24f, 0.38f, 0.17f));
            Bloc(PrimitiveType.Sphere, "Touffe", racine, new Vector3(0f, 0.45f, 0f), new Vector3(1.4f, 1f, 1.3f), feuillage, false);
            Bloc(PrimitiveType.Sphere, "Touffe", racine, new Vector3(0.6f, 0.35f, 0.3f), new Vector3(0.9f, 0.75f, 0.9f), feuillage, false);
            Bloc(PrimitiveType.Sphere, "Touffe", racine, new Vector3(-0.5f, 0.3f, -0.3f), new Vector3(0.8f, 0.6f, 0.8f), feuillage, false);
            return racine;
        }

        // Une touffe d'armoise, gris-vert, basse (on passe au travers).
        static Transform ConstruireModeleArmoise()
        {
            var racine = new GameObject("Armoise").transform;
            var feuillage = MateriauExistant("FeuillageArmoise", new Color(0.5f, 0.55f, 0.43f));
            Bloc(PrimitiveType.Sphere, "Touffe", racine, new Vector3(0f, 0.3f, 0f), new Vector3(1.1f, 0.65f, 0.95f), feuillage, false);
            Bloc(PrimitiveType.Sphere, "Touffe", racine, new Vector3(0.4f, 0.25f, 0.2f), new Vector3(0.7f, 0.5f, 0.6f), feuillage, false);
            return racine;
        }

        // Un rocher : un bloc arrondi et un éclat posé contre lui (gris, ou rouge dans le désert).
        static Transform ConstruireModeleRocher() => ConstruireModeleRocher("Rocher", MateriauExistant("RocheGrise", new Color(0.5f, 0.46f, 0.42f)));
        static Transform ConstruireModeleRocherRouge() => ConstruireModeleRocher("RocherRouge", MateriauExistant("RocheRougeDesert", new Color(0.62f, 0.33f, 0.2f)));

        static Transform ConstruireModeleRocher(string nom, Material roche)
        {
            var racine = new GameObject(nom).transform;
            Bloc(PrimitiveType.Sphere, "Bloc", racine, new Vector3(0f, 0.35f, 0f), new Vector3(1.6f, 1f, 1.3f), roche);
            Bloc(PrimitiveType.Sphere, "Eclat", racine, new Vector3(0.6f, 0.2f, -0.3f), new Vector3(0.9f, 0.6f, 0.8f), roche, false);
            return racine;
        }

        // Un saguaro : un tronc et deux bras qui se relèvent, d'environ 3,5 m.
        static Transform ConstruireModeleCactus()
        {
            var racine = new GameObject("Cactus").transform;
            var vert = MateriauExistant("Cactus", new Color(0.27f, 0.42f, 0.22f));
            Bloc(PrimitiveType.Cylinder, "Tronc", racine, new Vector3(0f, 1.75f, 0f), new Vector3(0.38f, 1.75f, 0.38f), vert);
            Bloc(PrimitiveType.Sphere, "Sommet", racine, new Vector3(0f, 3.5f, 0f), new Vector3(0.38f, 0.3f, 0.38f), vert, false);
            foreach (var (cote, hauteur, longueur) in new[] { (1f, 1.6f, 0.9f), (-1f, 2.1f, 0.7f) })
            {
                var coude = Bloc(PrimitiveType.Cylinder, "Coude", racine, new Vector3(cote * 0.38f, hauteur, 0f), new Vector3(0.26f, 0.22f, 0.26f), vert, false);
                coude.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                Bloc(PrimitiveType.Cylinder, "Bras", racine, new Vector3(cote * 0.58f, hauteur + longueur / 2f, 0f), new Vector3(0.26f, longueur / 2f + 0.1f, 0.26f), vert, false);
                Bloc(PrimitiveType.Sphere, "Bout", racine, new Vector3(cote * 0.58f, hauteur + longueur + 0.1f, 0f), new Vector3(0.26f, 0.2f, 0.26f), vert, false);
            }
            return racine;
        }
    }
}
