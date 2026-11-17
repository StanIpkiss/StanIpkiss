using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // Menu « Ranch > Migrations > Ton terrain : la maison de départ (carte ouverte) » (relançable : ce qui existe est laissé tel quel) :
    // un terrain acheté a OBLIGATOIREMENT une petite maison, avec un lit et un PC. Un seul modèle pour l'instant (prefab MaisonDepart :
    // la petite maison du ranch, 6 × 5 m, avec son lit) ; les autres types viendront plus tard (voir MaisonDuTerrain).
    // - le repère « Emplacement de la maison » (composant MaisonDuTerrain) au fond de la propriété, la porte vers la route :
    //   déplace-le à la main si tu veux, une relance ne le bouge pas ;
    // - une instance du prefab, CACHÉE, à ce repère : elle se construit à l'achat du terrain (PanneauTerrain) ;
    // - la propriété pour son PC (ZoneRanch « Zone de ton terrain », 24 × 20 m, sans nouveaux piquets) et le panneau du stock du PC.
    public static partial class ConstructeurScene
    {
        const string NomMaisonDepart = "MaisonDepart", NomEmplacementMaison = "Emplacement de la maison", NomMaisonTonTerrain = "Maison de ton terrain";
        const float LargeurMaisonDepart = 6f, ProfondeurMaisonDepart = 5f;

        // La petite maison du ranch (le PC, l'armoire dehors) avec son lit contre le mur du fond, à gauche de la porte, le bureau à droite.
        static Transform ConstruireModeleMaisonDepart(Materiaux m, ReglagesRanch reglages)
        {
            var maison = ConstruireModeleMaison(m, reglages, NomMaisonDepart, LargeurMaisonDepart, ProfondeurMaisonDepart, false);
            var lit = ConstruireModeleLit(m);
            lit.SetParent(maison, false);
            lit.localPosition = new Vector3(-1.8f, 0f, -1.4f);
            return maison;
        }

        // Le rectangle de la propriété tel qu'on le VOIT : les piquets, mesurés au pied de leur bois, dans le repère du groupe « Piquets ». L'origine du
        // groupe et de ses objets « Piquet » n'est pas forcément au centre de ce qu'on voit (le bois peut avoir été décalé) : se fier à elle
        // posait la maison hors du terrain.
        static void RectangleVisibleDesPiquets(Transform piquets, out Vector3 centre, out Vector3 avant, out Vector2 demi)
        {
            avant = Horizontal(piquets.forward).normalized;
            Vector3 droite = Vector3.Cross(Vector3.up, avant);
            float minX = float.MaxValue, maxX = float.MinValue, minZ = float.MaxValue, maxZ = float.MinValue, y = 0f;
            int nombre = 0;
            foreach (Transform piquet in piquets)
            {
                if (piquet.name != "Piquet") continue;
                var bois = piquet.Find("Bois");
                Vector3 p = bois ? bois.position : piquet.position;
                Vector3 d = p - piquets.position;
                float x = Vector3.Dot(d, droite), z = Vector3.Dot(d, avant);
                minX = Mathf.Min(minX, x);
                maxX = Mathf.Max(maxX, x);
                minZ = Mathf.Min(minZ, z);
                maxZ = Mathf.Max(maxZ, z);
                y += p.y;
                nombre++;
            }
            if (nombre == 0)
            {
                centre = piquets.position;
                demi = new Vector2(LargeurPetiteProprio, ProfondeurPetiteProprio) / 2f;
                return;
            }
            centre = piquets.position + droite * ((minX + maxX) / 2f) + avant * ((minZ + maxZ) / 2f);
            centre.y = y / nombre;
            demi = new Vector2(maxX - minX, maxZ - minZ) / 2f;
        }

        // Ajoute le composant Deplacable (emprise mesurée sur les meshes, photo pour la liste du PC) s'il manque ; l'objet est activé un instant.
        static void RendreDeplacableSiBesoin(GameObject objet, string nom, string description)
        {
            bool etaitActif = objet.activeSelf;
            objet.SetActive(true);
            var existant = objet.GetComponent<Deplacable>();
            if (!existant) RendreDeplacable(objet, nom, description);
            else
            {
                // Déjà déplaçable : seule son emprise (mesurée, pas un réglage à toi) est remesurée sur les meshes de l'objet.
                MesurerEmprise(objet, out var centreEmprise, out var tailleEmprise);
                Regler(existant, "centreEmprise", p => p.vector2Value = centreEmprise);
                Regler(existant, "emprise", p => p.vector2Value = tailleEmprise);
            }
            objet.SetActive(etaitActif);
        }

        // Dégage l'herbe du terrain sous tout ce qui est posé sur la propriété (la maison, la source, le poulailler, le chemin…), comme à la
        // construction de la carte (DegagerHerbeDans) : la maison cachée est activée un instant pour compter. Tout ce qui est posé plus tard
        // (déplacé au PC) est dégagé en jeu par HerbeTerrain.
        static void DegagerHerbeDeLaPropriete(GameObject maison, Vector3 centre, Vector3 droite, Vector3 avant, Vector2 demi)
        {
            var terrain = TerrainJeu.Principal;
            if (!terrain) return;
            bool etaitActive = maison.activeSelf;
            maison.SetActive(true);
            Physics.SyncTransforms();
            // Le rectangle (aligné sur les axes) qui contient la propriété tournée, avec 2 m de plus.
            float minX = float.MaxValue, maxX = float.MinValue, minZ = float.MaxValue, maxZ = float.MinValue;
            foreach (var (sx, sz) in new[] { (-1f, -1f), (1f, -1f), (1f, 1f), (-1f, 1f) })
            {
                Vector3 coin = centre + droite * (sx * demi.x) + avant * (sz * demi.y);
                minX = Mathf.Min(minX, coin.x);
                maxX = Mathf.Max(maxX, coin.x);
                minZ = Mathf.Min(minZ, coin.z);
                maxZ = Mathf.Max(maxZ, coin.z);
            }
            DegagerHerbeDans(terrain, new Rect(minX - 2f, minZ - 2f, maxX - minX + 4f, maxZ - minZ + 4f),
                GameObject.Find("Paysage")?.transform, GameObject.Find("Routes")?.transform);
            maison.SetActive(etaitActive);
        }

        // Montre la petite maison de Ton terrain (avec son lit et son PC) sur la carte ouverte : elle était posée cachée jusqu'à l'achat.
        [OutilRanch("Ranch/Carte/Ton terrain : la petite maison sur la carte (carte ouverte)")]
        static void MontrerMaisonDuTerrain()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("Ranch : quitte le Play d'abord."); return; }
            var emplacement = Object.FindAnyObjectByType<MaisonDuTerrain>(FindObjectsInactive.Include);
            var maison = emplacement ? new SerializedObject(emplacement).FindProperty("maison").objectReferenceValue as GameObject : null;
            if (!maison)
            {
                Debug.Log("Ranch : pas de maison du terrain dans la scène ouverte : elle est posée maintenant.");
                PoserMaisonDuTerrain();
                return;
            }
            if (maison.activeSelf) { Debug.Log("Ranch : la petite maison du terrain est déjà visible.", maison); return; }
            Undo.RecordObject(maison, "Ton terrain : la maison sur la carte");
            maison.SetActive(true);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Selection.activeGameObject = maison;
            Debug.Log("Ranch : la petite maison de Ton terrain (lit, PC) est visible sur la carte. Enregistre la scène (Ctrl+S), puis « Construire le tutoriel ».", maison);
        }

        public static void PoserMaisonDuTerrain()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Ranch : quitte le mode Play avant cette migration.");
                return;
            }
            var piquets = GameObject.Find("Piquets " + TonTerrainCarte.nom);
            var panneauTerrain = Object.FindAnyObjectByType<PanneauTerrain>(FindObjectsInactive.Include);
            var interfaceJeu = Object.FindAnyObjectByType<InterfaceJeu>(FindObjectsInactive.Include);
            if (!piquets || !panneauTerrain || !interfaceJeu)
            {
                Debug.LogWarning($"Ranch : la maison du terrain n'est pas posée. Scène ouverte : « {EditorSceneManager.GetActiveScene().name} » (il faut CartePrincipale). " +
                                 $"Il manque : {(!piquets ? "les piquets de « Ton terrain » " : "")}{(!panneauTerrain ? "la pancarte du terrain (lance « Tutoriel : la suite dans la carte principale ») " : "")}" +
                                 $"{(!interfaceJeu ? "l'interface du jeu" : "")}.");
                return;
            }
            var reglages = ChargerOuCreerReglages();
            var m = CreerMateriaux();
            // Le centre et le sens de la propriété tels qu'on les voit (le devant, côté route, est vers -avant).
            RectangleVisibleDesPiquets(piquets.transform, out Vector3 centre, out Vector3 avant, out Vector2 demi);
            Vector3 droite = Vector3.Cross(Vector3.up, avant);
            Transform parent = piquets.transform.parent;
            // La maison au fond de la propriété, à 1,5 m du bord, sur l'axe du chemin.
            Vector3 placeMaison = AuSol(centre + avant * (demi.y - 1.5f - ProfondeurMaisonDepart / 2f));

            // Le repère, au fond de la propriété, la porte (+Z de la maison) vers la route.
            var repereObjet = GameObject.Find(NomEmplacementMaison);
            MaisonDuTerrain emplacement;
            string deplacement = "";
            if (repereObjet)
            {
                emplacement = repereObjet.GetComponent<MaisonDuTerrain>();
                if (!emplacement) emplacement = Undo.AddComponent<MaisonDuTerrain>(repereObjet);
                // Un repère que tu as placé dans le terrain n'est pas touché ; hors du terrain (ou à moins de 2 m du bord), il est ramené au fond.
                Vector3 d = repereObjet.transform.position - centre;
                bool dedans = Mathf.Abs(Vector3.Dot(d, droite)) <= demi.x - 2f && Mathf.Abs(Vector3.Dot(d, avant)) <= demi.y - 2f;
                if (!dedans)
                {
                    var ancienne = repereObjet.transform.position;
                    Undo.RecordObject(repereObjet.transform, "Ton terrain : emplacement de la maison");
                    repereObjet.transform.SetPositionAndRotation(placeMaison, Quaternion.LookRotation(-avant));
                    // La maison cachée suit son repère (si elle y était).
                    var maisonExistante = GameObject.Find(NomMaisonTonTerrain);
                    if (maisonExistante && Vector3.Distance(Horizontal(maisonExistante.transform.position), Horizontal(ancienne)) < 0.5f)
                    {
                        Undo.RecordObject(maisonExistante.transform, "Ton terrain : maison");
                        maisonExistante.transform.SetPositionAndRotation(placeMaison, repereObjet.transform.rotation);
                    }
                    deplacement = " Le repère était hors du terrain : il est ramené au fond.";
                }
            }
            else
            {
                repereObjet = new GameObject(NomEmplacementMaison);
                Undo.RegisterCreatedObjectUndo(repereObjet, "Ton terrain : emplacement de la maison");
                if (parent) repereObjet.transform.SetParent(parent, false);
                repereObjet.transform.SetPositionAndRotation(placeMaison, Quaternion.LookRotation(-avant));
                emplacement = repereObjet.AddComponent<MaisonDuTerrain>();
            }

            // Le modèle (un seul type pour l'instant) et son instance cachée à l'emplacement.
            var prefab = PrefabModele(NomMaisonDepart, () => ConstruireModeleMaisonDepart(m, reglages), DossierFerme);
            if (!emplacement.Modele) Lier(emplacement, "modele", prefab);
            var modele = emplacement.Modele ? emplacement.Modele : prefab;
            var maisonObjet = GameObject.Find(NomMaisonTonTerrain);
            bool nouvelle = !maisonObjet;
            if (nouvelle)
            {
                maisonObjet = (GameObject)PrefabUtility.InstantiatePrefab(modele);
                Undo.RegisterCreatedObjectUndo(maisonObjet, "Ton terrain : maison");
                maisonObjet.name = NomMaisonTonTerrain;
                if (parent) maisonObjet.transform.SetParent(parent, true);
                maisonObjet.transform.SetPositionAndRotation(repereObjet.transform.position, repereObjet.transform.rotation);
            }
            Lier(emplacement, "maison", maisonObjet);

            // Son PC : la propriété qu'il organise (24 × 20, sans nouveaux piquets) et son panneau de stock (créés une seule fois).
            // La zone du PC : sur le terrain tel qu'on le voit (une zone déjà posée à côté y est ramenée).
            // Elle a la même orientation que la propriété (alignée sur la route) : le trait jaune du PC suit alors les barrières blanches.
            var sens = Quaternion.LookRotation(avant);
            var zoneExistante = GameObject.Find("Zone de ton terrain");
            if (zoneExistante)
            {
                bool decalee = Vector3.Distance(Horizontal(zoneExistante.transform.position), Horizontal(centre)) > 0.5f;
                bool tournee = Quaternion.Angle(zoneExistante.transform.rotation, sens) > 0.5f;
                var tailleZone = new SerializedObject(zoneExistante.GetComponent<ZoneRanch>()).FindProperty("taille").vector2Value;
                bool autreTaille = Vector2.Distance(tailleZone, demi * 2f) > 0.1f;
                if (decalee || tournee || autreTaille)
                {
                    Undo.RecordObject(zoneExistante.transform, "Ton terrain : zone");
                    zoneExistante.transform.SetPositionAndRotation(centre, sens);
                    Regler(zoneExistante.GetComponent<ZoneRanch>(), "taille", p => p.vector2Value = demi * 2f);
                    deplacement += " La zone du PC est recentrée, tournée et ajustée aux barrières.";
                }
            }
            var poste = maisonObjet.GetComponentInChildren<PosteDeGestion>(true);
            if (poste && !new SerializedObject(poste).FindProperty("zone").objectReferenceValue)
            {
                var zone = ConstruireZoneRanch(m, centre, demi * 2f, false, "Zone de ton terrain");
                Undo.RegisterCreatedObjectUndo(zone.gameObject, "Ton terrain : zone");
                zone.transform.rotation = sens;
                if (parent) zone.transform.SetParent(parent, true);
                Regler(zone, "nom", p => p.stringValue = "Ton terrain");
                Lier(poste, "zone", zone);
                var canvas = interfaceJeu.GetComponentInParent<Canvas>(true).rootCanvas;
                ConstruireInventairePC(new Carte { canvas = canvas.transform, poste = poste });
                // La maison est cachée : le panneau du stock et l'étiquette ne doivent pas rester à l'écran (le PC les cache lui-même quand il démarre).
                foreach (var champ in new[] { "panneauInventaire", "etiquette" })
                {
                    var objet = new SerializedObject(poste).FindProperty(champ).objectReferenceValue;
                    if (objet is GameObject go) go.SetActive(false);
                    else if (objet is Component composant) composant.gameObject.SetActive(false);
                }
            }
            // La maison et la source se déplacent au PC (éléments déplaçables).
            RendreDeplacableSiBesoin(maisonObjet, "la maison", "Ta maison, avec son lit et le PC pour organiser ton terrain.");
            var sourceDuTerrain = TrouverSourceDeLaPropriete(GameObject.Find(NomPoulaillerTonTerrain), centre);
            if (sourceDuTerrain) RendreDeplacableSiBesoin(sourceDuTerrain, "la source", "L'eau du terrain : remplis-y tes seaux.");
            // L'herbe ne doit traverser ni le plancher de la maison, ni la source, ni le poulailler (même dégagement que la construction de la carte).
            DegagerHerbeDeLaPropriete(maisonObjet, centre, droite, avant, demi);
            // (2026-11-17, Benjamin : « mets la petite maison sur la carte ») : elle reste visible ; avant, posée cachée jusqu'à l'achat.
            Lier(panneauTerrain, "maison", emplacement);
            // L'étape « regarder le PC » du tutoriel : le PC de cette maison.
            var etapePC = Object.FindAnyObjectByType<EtapeRegarderPC>(FindObjectsInactive.Include);
            if (etapePC && poste) Lier(etapePC, "poste", poste);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log(nouvelle
                ? $"Ranch : maison de départ posée (cachée) à « {NomEmplacementMaison} » : elle se construit à l'achat du terrain, avec son lit et son PC. (Enregistre la scène.)"
                : "Ranch : la maison du terrain existe déjà, elle est seulement reliée à la pancarte." + deplacement + " (Enregistre la scène.)", repereObjet);
        }
    }
}
