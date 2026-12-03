using UnityEngine;

namespace Ranch
{
    // L'AGENCE DES FOX (2026-11-12, Benjamin : « les terres passent par les Fox », « prix selon la notoriété ») : à la porte de l'agence près
    // de leur villa (VendeurMenu sur « Accueil de l'agence »), [E] ouvre la CARTE de l'agence (CarteAgenceFox) : les terrains à vendre de la
    // carte (TerrainAVendre) dessinés sur une vue du ciel ; un clic en choisit un : sa taille et son prix, « Acheter ».
    // Prix = ReglagesRanch.PrixTerrainFox (statut chez les Fox : ennemi, ils refusent ; mal vu ×1,5 ; inconnu ×1 ; apprécié -15 % ; allié
    // -30 % ; prix FICTIFS). L'achat ne change PAS le statut (choix de Benjamin, 2026-11-12 : la notoriété se gagne par des choix).
    public class MenuAgenceFox : MenuPnj
    {
        // (nouveau nom le 2026-11-12 : l'ancien « zoneCarte », enregistré sur l'accueil avec -420 à 420, coupait le haut de la carte — les
        // collines du nord ; Benjamin : « il y a un bout de la carte qui est coupé, en haut de la colline »)
        [Tooltip("La zone de la carte montrée (x, z du coin sud-ouest, largeur, profondeur, en m) : TOUTE la carte jouable, collines du nord et désert compris ; agrandie toute seule pour contenir tous les terrains à vendre (plus 40 m). Carrée.")]
        [SerializeField] Rect zoneVisible = new Rect(-725f, -790f, 1270f, 1290f);
        [Tooltip("Marge (m) dessinée tout autour de la zone visible : on peut y naviguer (montagnes, bords de la carte).")]
        [SerializeField, Min(0f)] float margeNavigation = 250f;

        // La carte DESSINÉE D'AVANCE dans l'éditeur (2026-11-12, Benjamin : « optimise, quand on l'ouvre tout charge ») : « Ranch > Carte >
        // Dessiner la carte de l'agence (carte ouverte) » l'enregistre dans Genere/Carte et la relie ici ; l'ouvrir est alors instantané.
        // Vide : la carte est dessinée en jeu à la première ouverture (plus lent).
        [Tooltip("La carte dessinée d'avance (Ranch > Carte > Dessiner la carte de l'agence). Vide : dessinée en jeu à la première ouverture.")]
        [SerializeField] Texture2D carteDessinee;
        [Tooltip("La zone (m) que couvre la carte dessinée d'avance (posée par la commande).")]
        [SerializeField] Rect zoneDessinee;

        public Texture2D CarteDAvance => carteDessinee;
        public Rect ZoneDAvance => zoneDessinee;

        public void Relier(Texture2D carte, Rect zone)
        {
            carteDessinee = carte;
            zoneDessinee = zone;
        }

        // Toute la zone à dessiner : la zone visible (ZoneCarte) et la marge de navigation, carrée.
        public Rect ZoneComplete()
        {
            var z = ZoneCarte();
            return new Rect(z.xMin - margeNavigation, z.yMin - margeNavigation, z.width + 2f * margeNavigation, z.height + 2f * margeNavigation);
        }

        ReglagesRanch R => reglages ? reglages : ReglagesRanch.Charges;

        // Ouvre la carte de l'agence la plus proche de ce point (la secrétaire des Fox, une carte de dialogue). Faux : aucune agence.
        public static bool OuvrirLaPlusProche(Vector3 ici, Mains mains)
        {
            if (!mains) return false;
            MenuAgenceFox agence = null;
            float meilleure = float.MaxValue;
            foreach (var a in FindObjectsByType<MenuAgenceFox>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                float d = (a.transform.position - ici).sqrMagnitude;
                if (d < meilleure) { meilleure = d; agence = a; }
            }
            if (!agence)
            {
                Debug.LogWarning("Ranch : aucune agence des Fox dans la scène (lancer « Agence des Fox : terrains à vendre »).");
                return false;
            }
            agence.Ouvrir(mains);
            return true;
        }

        protected override bool OuvrirAilleurs(HorairesOuverture horairesDuCommerce)
        {
            CarteAgenceFox.Ouvrir(this, mains);
            return true;
        }

        protected override bool Rafraichir() => false;   // (tout se passe dans la carte)

        // La zone montrée : celle réglée, agrandie pour contenir chaque terrain à vendre, puis rendue carrée (même centre).
        public Rect ZoneCarte()
        {
            float xMin = zoneVisible.xMin, xMax = zoneVisible.xMax, zMin = zoneVisible.yMin, zMax = zoneVisible.yMax;
            // tout ce qui a un repère de la carte (domaines des clans en haut des collines…) est dedans, avec 80 m de marge
            foreach (var r in FindObjectsByType<RepereCarte>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                var p = r.transform.position;
                xMin = Mathf.Min(xMin, p.x - 80f); xMax = Mathf.Max(xMax, p.x + 80f);
                zMin = Mathf.Min(zMin, p.z - 80f); zMax = Mathf.Max(zMax, p.z + 80f);
            }
            foreach (var t in TerrainAVendre.Tous)
            {
                if (!t) continue;
                var c = t.Centre;
                xMin = Mathf.Min(xMin, c.x - t.taille.x / 2f - 40f);
                xMax = Mathf.Max(xMax, c.x + t.taille.x / 2f + 40f);
                zMin = Mathf.Min(zMin, c.z - t.taille.y / 2f - 40f);
                zMax = Mathf.Max(zMax, c.z + t.taille.y / 2f + 40f);
            }
            float cote = Mathf.Max(xMax - xMin, zMax - zMin);
            var centre = new Vector2((xMin + xMax) / 2f, (zMin + zMax) / 2f);
            return new Rect(centre.x - cote / 2f, centre.y - cote / 2f, cote, cote);
        }

        public static System.Func<TerrainAVendre, float> FacteurPrix;

        // Le prix de ce terrain pour ce joueur (statut chez les Fox) ; -1 : les Fox refusent de vendre.
        public int Prix(TerrainAVendre terrain, Mains joueur)
        {
            if (!terrain) return -1;
            float statut = StatutSocial.ValeurDe(joueur, Clan.Fox);
            int prix = R ? R.PrixTerrainFox(terrain.PrixDeBase(R), statut) : terrain.PrixDeBase(null);
            // (2026-12-03, boucle des clans : BoucleClans) un terrain que les Fox ont acheté se rachète plus cher
            if (prix > 0 && FacteurPrix != null) prix = Mathf.RoundToInt(prix * FacteurPrix(terrain) / 100f) * 100;
            return prix;
        }

        // Achète ce terrain : faux si les Fox refusent, s'il est déjà vendu ou si l'argent manque.
        public bool Acheter(TerrainAVendre terrain, Mains joueur, out int paye)
        {
            paye = Prix(terrain, joueur);
            if (!terrain || terrain.Achete || paye < 0 || !Argent.Depenser(paye)) return false;
            terrain.Acheter();
            PlaytestTracker.NoterAchat(terrain.nomTerrain, 1, paye);
            // (plus de statut à l'achat depuis le 2026-11-12, Benjamin : « il faut que ça soit un choix du joueur, pas un truc automatique » :
            // toutes les terres passent par les Fox, acheter n'est pas les aider ; la notoriété chez eux se gagne par des choix, les faveurs)
            return true;
        }
    }
}
