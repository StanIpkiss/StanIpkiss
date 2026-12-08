using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Ranch
{
    // Un terrain à vendre de la carte (piquets blancs, pancarte « À VENDRE ») : il s'achète à l'AGENCE DES FOX (sur la carte de l'agence,
    // CarteAgenceFox), pas à la pancarte (2026-11-12, Benjamin : « pour avoir des terres, il faut passer par eux »). Posé sur la pancarte par la migration « Agence des
    // Fox : terrains à vendre (carte ouverte) ».
    // À l'achat, la pancarte disparaît, le terrain est au joueur et sa petite maison (lit + PC qui gère ce terrain) est livrée (2026-12-02,
    // LivrerMaison). Pas encore : la clôture.
    // Sauvegardé (2026-11-17, audit) : la Sauvegarde garde le nom (GameObject) des terrains achetés et les remet achetés au chargement
    // (Acheter, qui ne débite rien : le prix est payé par MenuAgenceFox.Acheter) ; ProprietesJoueur les retrouve alors comme lieu de livraison.
    public class TerrainAVendre : MonoBehaviour
    {
        [Tooltip("Le nom du terrain (dans le menu de l'agence).")]
        public string nomTerrain = "Terrain";
        [Tooltip("Sa taille (m), largeur × profondeur.")]
        public Vector2 taille = new Vector2(60f, 50f);
        [Tooltip("Son prix de base (€), avant le statut chez les Fox. 0 : surface × « Prix Terrain Fox Par M2 » (ReglagesRanch > Agence des Fox).")]
        [Min(0)] public int prixDeBase;
        [Tooltip("(2026-12-04) Le plafond de renommée qu'il ajoute au joueur qui l'a acheté. 0 : la valeur des réglages (Plafond Propriete).")]
        [Min(0f)] public float plafondRenommee;
        [Tooltip("Le centre du terrain dans la scène (pour la carte de l'agence) ; posé par la migration. (0, 0, 0) : la place de la pancarte.")]
        public Vector3 centre;

        public Vector3 Centre => centre != Vector3.zero ? centre : transform.position;

        [Tooltip("La photo du terrain (fiche de l'agence des Fox), prise par « Ranch > Carte > Dessiner la carte de l'agence » ou « Photographier les terrains à vendre ».")]
        public Texture2D photo;

        public bool Achete { get; private set; }

        // Tous les terrains à vendre de la scène, même déjà achetés (leur pancarte est alors cachée).
        public static readonly List<TerrainAVendre> Tous = new List<TerrainAVendre>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() => Tous.Clear();

        void Awake() { if (!Tous.Contains(this)) Tous.Add(this); }
        void OnDestroy() => Tous.Remove(this);

        public int PrixDeBase(ReglagesRanch r) =>
            prixDeBase > 0 ? prixDeBase : Mathf.Max(100, Mathf.RoundToInt(taille.x * taille.y * (r ? r.prixTerrainFoxParM2 : 1f) / 100f) * 100);

        // Le terrain passe au joueur (sans rien débiter : l'agence paie avant, la sauvegarde le remet tel quel au chargement).
        public void Acheter()
        {
            if (Achete) return;
            Achete = true;
            LivrerMaison();
            gameObject.SetActive(false);
        }

        // ───── LA MAISON LIVRÉE AVEC LE TERRAIN (2026-12-02, Benjamin : « quand j'achète un terrain j'ai aucun lit avec le PC et la petite
        // cabane ») : tout terrain acheté a OBLIGATOIREMENT sa petite maison (lit + PC). Créée EN JEU à l'achat, et recréée au chargement
        // (la Sauvegarde rachète le terrain avant de remettre la disposition : la maison déplacée au PC retrouve sa place) :
        //  - sa propriété (ZoneRanch « Zone (terrain) », le rectangle de ses piquets, tourné comme eux) : ce que le PC organise ;
        //  - la maison (ReglagesRanch.modeleMaisonTerrain = prefab MaisonDepart) sur la place la plus plate et libre près de l'entrée
        //    (côté pancarte, vers « reculMaisonTerrain » m du bord : ChoisirPlace), alignée sur le terrain, la porte vers la route ;
        //    déplaçable au PC ; sur une pente, son socle comble le côté bas (Deplacable) ;
        //  (2026-12-02, 2e version, Benjamin : « la maison n'est pas du tout en accord avec le terrain » : elle était posée sans regarder la
        //  pente ni ce qu'il y avait là, alignée sur la carte et pas sur le terrain, sur le relief lu parfois sur un terrain de décor)
        //  - son PC branché sur cette propriété ; le lit trouve tout seul l'horloge et l'écran du bilan.
        // Une zone de la scène qui couvre déjà le terrain AVEC un PC : rien n'est ajouté.
        GameObject maison;
        public GameObject Maison => maison;

        void LivrerMaison()
        {
            if (maison) return;
            var r = ReglagesRanch.Charges;
            var modele = r ? r.modeleMaisonTerrain : null;
            if (!modele)
            {
                Debug.LogWarning($"Ranch : terrain « {nomTerrain} » acheté sans maison : ReglagesRanch.modeleMaisonTerrain est vide (prefab Prefabs/Ferme/MaisonDepart).", this);
                return;
            }
            // Le rectangle du terrain : celui de ses piquets (il peut être tourné), sinon centre et taille, alignés sur la carte.
            Rectangle(out Vector3 c, out Vector3 droite, out Vector3 fond, out Vector2 demi);

            // Une propriété de la scène qui couvre déjà ce terrain (pas « Ton terrain ») : gardée ; si elle a déjà un PC, il n'y a rien à livrer.
            ZoneRanch zone = null;
            var tonTerrain = ZoneRanch.Principale("Zone de ton terrain");
            foreach (var z in ZoneRanch.Toutes)
                if (z && z != tonTerrain && z.Contient(c)) { zone = z; break; }
            TMP_Text etiquette = null;
            foreach (var poste in FindObjectsByType<PosteDeGestion>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!poste) continue;
                if (zone && poste.Zone == zone && poste.gameObject.activeInHierarchy) return;
                if (!etiquette && poste.Etiquette) etiquette = poste.Etiquette;
            }
            if (!zone) zone = ZoneRanch.Creer($"Zone ({nomTerrain})", nomTerrain, new Vector3(c.x, HauteurSol(c), c.z),
                new Vector2(demi.x * 2f, demi.y * 2f), Quaternion.LookRotation(fond));
            if (!etiquette) etiquette = CreerEtiquette();

            // Le devant du terrain : celui de ses quatre côtés qui regarde la pancarte (au bord de la route). « avant » va du devant vers le fond.
            Vector3 versPancarte = transform.position - c;
            versPancarte.y = 0f;
            Vector3 avant = fond;
            float demiProfondeur = demi.y, demiLargeur = demi.x;
            float meilleur = float.MinValue;
            foreach (var (axe, profondeur, largeur) in new[] { (fond, demi.y, demi.x), (-fond, demi.y, demi.x), (droite, demi.x, demi.y), (-droite, demi.x, demi.y) })
            {
                // (le côté de la pancarte : -avant est vers elle)
                float d = Vector3.Dot(versPancarte, -axe) / Mathf.Max(1f, profondeur);
                if (d > meilleur) { meilleur = d; avant = axe; demiProfondeur = profondeur; demiLargeur = largeur; }
            }
            Vector3 cote = Vector3.Cross(Vector3.up, avant);
            var rotation = Quaternion.LookRotation(-avant);   // la porte (+Z de la maison) vers la route
            Vector3 place = ChoisirPlace(c, avant, cote, demiProfondeur, demiLargeur, rotation, r, out float ecart, out int essais);

            // Instanciée sous un parent inactif : le PC est branché AVANT son Awake (sinon il se croit sans propriété).
            var attente = new GameObject("(maison en préparation)");
            attente.SetActive(false);
            maison = Instantiate(modele, place, rotation, attente.transform);
            // (« Maison du terrain … » depuis la 2e version : la place sauvée de l'ancienne maison, mal posée, ne lui est pas remise ; un
            // déplacement au PC est sauvé sous ce nom)
            maison.name = $"Maison du terrain {nomTerrain}";
            foreach (var poste in maison.GetComponentsInChildren<PosteDeGestion>(true)) poste.Brancher(zone, etiquette);
            if (!maison.GetComponent<Deplacable>())
            {
                Deplacable.EmpriseDe(maison, out var centreEmprise, out var tailleEmprise);
                maison.AddComponent<Deplacable>().Configurer("la maison", centreEmprise, tailleEmprise, null,
                    "Ta maison, avec son lit et le PC pour organiser ton terrain.");
            }
            maison.transform.SetParent(null, true);
            Destroy(attente);   // (l'herbe est dégagée sous la maison par Deplacable, à son apparition)
            ProprietesJoueur.Invalider();
            Debug.Log($"Ranch : terrain « {nomTerrain} » : maison livrée (lit + PC) à ({place.x:0.0}, {place.y:0.00}, {place.z:0.0}), " +
                      $"sol sous elle : {ecart:0.00} m d'écart ({essais} places essayées) ; propriété « {zone.name} » ({demi.x * 2f:0} × {demi.y * 2f:0} m).", maison);
        }

        static float HauteurSol(Vector3 p) => TerrainJeu.Sol(p, p.y);

        // Le rectangle du terrain tel qu'on le voit : ses piquets (« Piquets <nom> », mesurés au pied de leur bois, dans le sens du groupe),
        // sinon « centre » et « taille » alignés sur la carte. « fond » : l'axe Z du rectangle ; demi : demi-largeur (droite), demi-profondeur (fond).
        void Rectangle(out Vector3 centreVu, out Vector3 droite, out Vector3 fond, out Vector2 demi)
        {
            centreVu = Centre;
            fond = Vector3.forward;
            droite = Vector3.right;
            demi = taille / 2f;
            var piquets = GameObject.Find("Piquets " + nomTerrain);
            if (!piquets) return;
            Vector3 axe = piquets.transform.forward;
            axe.y = 0f;
            if (axe.sqrMagnitude < 0.01f) return;
            Vector3 f = axe.normalized, d = Vector3.Cross(Vector3.up, f);
            float minX = float.MaxValue, maxX = float.MinValue, minZ = float.MaxValue, maxZ = float.MinValue;
            int n = 0;
            foreach (var piquet in piquets.GetComponentsInChildren<Transform>(true))
            {
                if (piquet.name != "Piquet") continue;
                var bois = piquet.Find("Bois");
                Vector3 ecart = (bois ? bois.position : piquet.position) - piquets.transform.position;
                float x = Vector3.Dot(ecart, d), z = Vector3.Dot(ecart, f);
                minX = Mathf.Min(minX, x); maxX = Mathf.Max(maxX, x);
                minZ = Mathf.Min(minZ, z); maxZ = Mathf.Max(maxZ, z);
                n++;
            }
            if (n < 3 || maxX - minX < 5f || maxZ - minZ < 5f) return;
            centreVu = piquets.transform.position + d * ((minX + maxX) / 2f) + f * ((minZ + maxZ) / 2f);
            fond = f;
            droite = d;
            demi = new Vector2(maxX - minX, maxZ - minZ) / 2f;
        }

        // La place de la maison : la plus PLATE et LIBRE (pas de rocher, d'arbre, de clôture ni de bâtiment sous elle) près de l'entrée,
        // parmi une grille de places dans le terrain (tous les 3 m, à 4 m au moins des bords). Le plancher au plus haut du sol sous
        // ses coins (rien ne s'enfonce ; le socle comble le côté bas : Deplacable). « ecart » : la pente sous elle (m).
        static readonly Collider[] gene = new Collider[16];

        static Vector3 ChoisirPlace(Vector3 c, Vector3 avant, Vector3 cote, float demiProfondeur, float demiLargeur, Quaternion rotation,
                                   ReglagesRanch r, out float ecart, out int essais)
        {
            const float demiL = 3.6f, demiP = 3.1f;   // la maison (6 × 5 m) et son armoire, avec une marge
            Vector3 devant = c - avant * demiProfondeur;
            float lateralVoulu = 0f;
            Vector3 meilleure = devant + avant * Mathf.Min(r.reculMaisonTerrain, demiProfondeur);
            float meilleurScore = float.MaxValue;
            ecart = 0f;
            essais = 0;
            // les arbres du relief dans le terrain (et un peu autour)
            var arbres = new List<Vector3>();
            var relief = TerrainJeu.Principal;
            if (relief && relief.terrainData)
            {
                float rayon = Mathf.Max(demiProfondeur, demiLargeur) * 1.5f + 5f;
                Vector3 taille = relief.terrainData.size, origine = relief.transform.position;
                foreach (var t in relief.terrainData.treeInstances)
                {
                    Vector3 monde = origine + Vector3.Scale(t.position, taille);
                    if ((new Vector2(monde.x - c.x, monde.z - c.z)).sqrMagnitude <= rayon * rayon) arbres.Add(monde);
                }
                // (2026-12-08) les arbres dessinés en série (sortis du terrain)
                foreach (var monde in ForetDesCollines.Pieds())
                    if ((new Vector2(monde.x - c.x, monde.z - c.z)).sqrMagnitude <= rayon * rayon) arbres.Add(monde);
            }
            for (float p = 4f + demiP; p <= Mathf.Min(demiProfondeur * 2f - 4f - demiP, 60f); p += 3f)
                for (float l = -demiLargeur + 4f + demiL; l <= demiLargeur - 4f - demiL; l += 3f)
                {
                    essais++;
                    Vector3 place = devant + avant * p + cote * l;
                    float haut = float.MinValue, bas = float.MaxValue;
                    foreach (var (x, z) in new[] { (-demiL, -demiP), (demiL, -demiP), (demiL, demiP), (-demiL, demiP), (0f, 0f) })
                    {
                        float h = HauteurSol(place + rotation * new Vector3(x, 0f, z));
                        haut = Mathf.Max(haut, h);
                        bas = Mathf.Min(bas, h);
                    }
                    // quelque chose est déjà là (hors le sol), du bas de la pente jusqu'au-dessus du toit : pas ici
                    float demiHaut = (haut + 3.2f - bas) / 2f;
                    int n = Physics.OverlapBoxNonAlloc(new Vector3(place.x, bas + 0.15f + demiHaut, place.z), new Vector3(demiL, demiHaut, demiP), gene, rotation, ~0,
                        QueryTriggerInteraction.Ignore);
                    bool libre = true;
                    for (int i = 0; i < n; i++) if (!(gene[i] is TerrainCollider)) { libre = false; break; }
                    // les arbres du relief (dans sa collision : invisibles pour OverlapBox)
                    foreach (var arbre in arbres)
                        if (Mathf.Abs(Vector3.Dot(arbre - place, cote)) < demiL + 1f && Mathf.Abs(Vector3.Dot(arbre - place, avant)) < demiP + 1f) { libre = false; break; }
                    if (!libre) continue;
                    // la pente compte le plus ; puis être près de l'entrée (le recul voulu) et au milieu
                    float score = (haut - bas) * 10f + Mathf.Abs(p - r.reculMaisonTerrain) * 0.15f + Mathf.Abs(l - lateralVoulu) * 0.05f;
                    if (score >= meilleurScore) continue;
                    meilleurScore = score;
                    meilleure = new Vector3(place.x, haut, place.z);
                    ecart = haut - bas;
                }
            if (meilleurScore == float.MaxValue) meilleure.y = HauteurSol(meilleure);
            return meilleure;
        }

        // Sans aucun autre PC dans la scène : l'étiquette de survol du PC, sur l'interface du joueur.
        static TMP_Text CreerEtiquette()
        {
            var interfaceJeu = FindAnyObjectByType<InterfaceJeu>(FindObjectsInactive.Include);
            var canvas = interfaceJeu ? interfaceJeu.GetComponentInParent<Canvas>(true) : FindAnyObjectByType<Canvas>();
            if (!canvas) return null;
            var etiquette = FabriqueUI.Texte(canvas.rootCanvas.transform, "EtiquetteSurvol", "", 24, TextAnchor.UpperLeft, Color.white);
            etiquette.rectTransform.pivot = new Vector2(0f, 1f);
            etiquette.rectTransform.sizeDelta = new Vector2(400f, 34f);
            etiquette.textWrappingMode = TextWrappingModes.NoWrap;
            etiquette.fontStyle = FontStyles.Bold;
            FabriqueUI.Contourer(etiquette, new Color(0f, 0f, 0f, 0.9f));
            etiquette.gameObject.SetActive(false);
            return etiquette;
        }
    }
}
