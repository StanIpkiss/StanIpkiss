using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // TOUT LANCER : LES MISSIONS DE CHEVAUX (carte de debug, 2026-12-09, Benjamin : « dans la carte de debug, un terrain avec des chevaux,
    // et que je puisse tout simplement tester la mission pour les chevaux avec une remorque faite pour » ; puis : « un terrain un peu plus
    // grand, où j'ai tout ce qu'il faut pour élever les chevaux » : écurie avec ses box, carrière, grange avec du foin). Ouvre la carte de
    // debug (s'il faut), lance le Play, attend que la partie soit relue, puis :
    //  - 8 h si on est hors des heures des commandes ; la renommée à 40 au moins et le « Permis pour les chevaux » (s'il manque) ;
    //  - LE TERRAIN DES CHEVAUX : le terrain à vendre `NomTerrain` acheté (sans le payer : sa maison, son lit et son PC arrivent comme à
    //    l'agence), et dessus, posés comme au PC (de vrais bâtiments achetés : déplaçables au PC, sauvés à [F5]) : l'écurie, la carrière et
    //    la grange, chacun sur la place la plus plate et libre du terrain. La grange pleine de foin, les râteliers et les bacs des box
    //    pleins. Ce qui y est déjà (une partie de debug relue) n'est pas reposé ;
    //  - les chevaux d'essai dans les box (le reste dans la carrière), le licol mis : un Mustang sans compétence (refusé partout), un
    //    Quarter Horse avec le saut, un Paint avec la désensibilisation, et, s'il n'y en a pas déjà un qui convient, un cheval pour l'offre
    //    2★ et un pour l'offre 3★ (sa race, toute la spécialité, en pleine forme). Ceux d'une partie relue ne sont pas refaits ;
    //  - le pick-up de John et le van accroché, garés au bord de la route la plus proche du terrain, porte ouverte ; John à côté, une
    //    longe en main ;
    //  - une offre de chaque niveau (1★, 2★, 3★) dans l'appli « Commandes » du téléphone, chacune d'un client.
    // Journal : Logs/Tests/commandes_chevaux.txt (le jeu : clients, offres, ventes ; l'essai : ses lignes « [essai] » et, chaque seconde,
    // où sont John, le van et chaque cheval d'essai). [F8] > Vendre > Missions : les commandes de chevaux, en bas.
    [InitializeOnLoad]
    public static class EssaiCommandesChevaux
    {
        const string CleEnAttente = "Ranch.EssaiCommandesChevaux.EnAttente";
        const string Journal = "Logs/Tests/commandes_chevaux.txt";
        const float AttenteApresReprise = 2f;
        const string Permis = "Permis pour les chevaux";
        // (2026-12-09) le terrain des chevaux : 135 × 130 m, à ~190 m de ton ranch (les autres terrains proches font 60 à 85 m)
        const string NomTerrain = "Ranch de la prairie";
        const string Suffixe = "(essai)";

        static double pretA = -1;
        static readonly List<Cheval> chevaux = new List<Cheval>();
        static double prochaineMesure;
        static Remorque van;

        static EssaiCommandesChevaux()
        {
            EditorApplication.playModeStateChanged += etat =>
            {
                if (etat == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(CleEnAttente, false))
                {
                    SessionState.SetBool(CleEnAttente, false);
                    pretA = -1;
                    EditorApplication.update += Attendre;
                }
                if (etat == PlayModeStateChange.ExitingPlayMode) Arreter();
            };
        }

        [OutilRanch("Ranch/Essais/TOUT LANCER : les missions de chevaux (carte de debug)")]
        public static void ToutLancer()
        {
            var reglages = AssetDatabase.LoadAssetAtPath<ReglagesRanch>("Assets/Ranch/ReglagesRanch.asset");
            if (reglages && (!reglages.enclosLivraisonBetes || !reglages.modeleCheval || !reglages.modeleEcurie || !reglages.modeleCarriere || !reglages.modeleGrange))
            {
                reglages.RemplirModelesPoulailler();
                AssetDatabase.SaveAssetIfDirty(reglages);
            }
            if (Application.isPlaying)
            {
                if (EditorSceneManager.GetActiveScene().name != ScenesRanch.CarteDebug) { Debug.LogError("Missions de chevaux : arrête le Play, puis relance (il ouvre la carte de debug)."); return; }
                pretA = EditorApplication.timeSinceStartup;
                EditorApplication.update -= Attendre;
                EditorApplication.update += Attendre;
                return;
            }
            if (!File.Exists(ScenesRanch.CheminCarteDebug))
            {
                Debug.LogError("Missions de chevaux : pas de carte de debug. Lance d'abord « Carte de debug : la refaire depuis la carte principale ».");
                return;
            }
            if (EditorSceneManager.GetActiveScene().path != ScenesRanch.CheminCarteDebug)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                EditorSceneManager.OpenScene(ScenesRanch.CheminCarteDebug);
            }
            SessionState.SetBool(CleEnAttente, true);
            Debug.Log("[Missions de chevaux] Play lancé sur la carte de debug : le terrain des chevaux, le van et les offres arrivent une fois la partie relue.");
            EditorApplication.isPlaying = true;
        }

        static void Attendre()
        {
            if (!Application.isPlaying) { EditorApplication.update -= Attendre; return; }
            if (Sauvegarde.Reprise) { pretA = -1; return; }
            if (pretA < 0) { pretA = EditorApplication.timeSinceStartup + AttenteApresReprise; return; }
            if (EditorApplication.timeSinceStartup < pretA) return;
            EditorApplication.update -= Attendre;
            MettreEnPlace();
        }

        static void MettreEnPlace()
        {
            var mains = Object.FindAnyObjectByType<Mains>();
            van = Object.FindObjectsByType<Remorque>(FindObjectsSortMode.None).FirstOrDefault(x => x.EstUnVan);
            var pickUpObjet = GameObject.Find("Pick-up du joueur");
            var pickUp = pickUpObjet ? pickUpObjet.GetComponent<Vehicule>() : null;
            var r = ReglagesRanch.Charges;
            var reseau = ReseauRoutier.Charge;
            var terrain = TerrainAVendre.Tous.FirstOrDefault(t => t && t.nomTerrain == NomTerrain);
            var manque = new List<string>();
            if (!mains) manque.Add("John");
            if (!van) manque.Add("le van (la remorque avec sa porte)");
            if (!pickUp) manque.Add("le « Pick-up du joueur »");
            if (!r) manque.Add("les réglages");
            else if (!r.modeleCheval) manque.Add("le modèle de cheval (Réglages > Modele Cheval)");
            if (!CommandesChevaux.Instance) manque.Add("les commandes de chevaux (pas posées dans cette scène)");
            if (!reseau) manque.Add("le réseau routier");
            if (!terrain) manque.Add($"le terrain à vendre « {NomTerrain} »");
            if (manque.Count > 0) { Debug.LogError($"[Missions de chevaux] il manque : {string.Join(", ", manque)}. Rien n'est fait."); return; }
            if (mains.Vehicule) mains.Vehicule.Descendre();

            // l'heure des commandes
            var temps = Object.FindAnyObjectByType<Temps>();
            if (temps && (temps.Heure < r.heuresCommandes.x || temps.Heure >= r.heuresCommandes.y - 2f))
            {
                temps.Restaurer(temps.Jour + (temps.Heure >= r.heuresCommandes.y - 2f ? 1 : 0), 8f);
                Noter("hors des heures des commandes : 8 h");
            }

            // la renommée du permis, puis le permis
            var permis = BureauDuComte.Regle(Permis);
            float renommee = Renommee.ValeurDe(null);
            float voulue = permis != null ? permis.renommeeRequise : 40f;
            if (renommee < voulue)
            {
                var ren = Renommee.De(Joueur.Actuel);
                if (ren)
                {
                    Renommee.IgnorerPlafond = true;
                    ren.Poser(voulue);
                    Noter($"renommée {renommee:0} → {Renommee.ValeurDe(null):0} (celle du permis ; le plafond ignoré)");
                }
            }
            if (permis == null) Noter($"PAS DE « {Permis} » dans les réglages (Réglages > Permis Vente)");
            else if (!BureauDuComte.A(Permis)) Noter(BureauDuComte.Delivrer(Permis) ? $"« {Permis} » donné (sans le payer)" : $"« {Permis} » REFUSÉ : {BureauDuComte.Refus(permis)}");

            // ───── le terrain des chevaux ─────
            if (!terrain.Achete)
            {
                terrain.Acheter();
                Noter($"terrain « {NomTerrain} » acheté (sans le payer) : sa maison, son lit et son PC sont livrés");
            }
            else Noter($"terrain « {NomTerrain} » : déjà à toi (partie relue)");
            var zone = ZoneDu(terrain);
            if (!zone) { Noter($"PAS DE PROPRIÉTÉ pour « {NomTerrain} » : rien n'est posé"); return; }
            Noter($"propriété « {zone.name} » : {zone.Taille.x:0} × {zone.Taille.y:0} m, centre ({zone.transform.position.x:0},{zone.transform.position.z:0})");
            var ecurie = Batiment(TypeBatiment.Ecurie, zone, r);
            var carriere = Batiment(TypeBatiment.Carriere, zone, r);
            var grange = Batiment(TypeBatiment.Grange, zone, r);
            Remplir(ecurie, grange, r);

            // ───── le van et John, au bord de la route la plus proche du terrain ─────
            Vector3 depuis = zone.transform.position;
            Vector3 pied = mains.transform.position;
            Vector3 long_ = Vector3.right, versTerrain = Vector3.forward;
            if (reseau.PlusProche(depuis, out int troncon, out float d, out _, out Vector3 axe))
            {
                float demi = reseau.troncons[troncon].demiChaussee;
                versTerrain = Plat(depuis - axe);
                if (versTerrain.sqrMagnitude < 1f) versTerrain = Vector3.forward;
                versTerrain.Normalize();
                long_ = Vector3.Cross(Vector3.up, versTerrain).normalized;
                if (!van.Accrochee && !van.AccrocherA(pickUp)) Noter("le van n'a pas pu s'accrocher au pick-up : on le place seul");
                bool attele = van.Accrochee && van.transform.parent == pickUp.transform;
                Transform aBouger = attele ? pickUp.transform : van.transform;
                var rotation = Quaternion.LookRotation(long_);
                Vector3 p = axe + versTerrain * (demi + 3.5f);
                p.y = TerrainJeu.Sol(p, p.y) + (attele ? 0.4f : 0.05f);
                var rb = aBouger.GetComponent<Rigidbody>();
                aBouger.SetPositionAndRotation(p, rotation);
                if (rb) { rb.position = p; rb.rotation = rotation; rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; }
                Physics.SyncTransforms();
                van.OuvrirPorteMaintenant();
                pied = van.PiedDeRampe;
                Noter($"route à {d:0} m du centre du terrain ; van {(attele ? "accroché au pick-up" : "seul")}, pied de la rampe en ({pied.x:0},{pied.z:0})");
            }
            else Noter("PAS DE ROUTE près du terrain : le van n'est pas déplacé");
            Vector3 john = pied - long_ * 2f + versTerrain * 2.5f;
            john.y = TerrainJeu.Sol(john, john.y);
            PoserJoueur(mains, john, zone.transform.position - john);
            DonnerLonge(mains);

            // ───── les offres d'abord (les chevaux qui conviennent sont faits d'après elles) ─────
            Noter($"offres : {CommandesChevaux.OffresDeChaqueNiveau()}");
            var offres = CommandesChevaux.Commandes.Where(c => !c.acceptee).ToList();
            var offre2 = offres.FirstOrDefault(c => c.Etoiles == 2);
            var offre3 = offres.FirstOrDefault(c => c.Etoiles == 3);
            foreach (var c in r.clientsChevaux)
                if (c != null) Noter($"{c.nom} : {(CommandesChevaux.PeutAcheter(c) ? "quelqu'un achète" : "PERSONNE POUR ACHETER")} ({c.lieu})");

            // ───── les chevaux d'essai (ceux d'une partie relue sont gardés) ─────
            chevaux.Clear();
            foreach (var ch in Cheval.Tous) if (ch && ch.name.EndsWith(Suffixe)) chevaux.Add(ch);
            var aCreer = new List<(string nom, RaceCheval race, System.Action<Cheval> regler)>
            {
                ($"Mustang sans compétence {Suffixe}", RaceCheval.Mustang, ch => { }),
                ($"Quarter Horse, saut {Suffixe}", RaceCheval.QuarterHorse, ch => Competence(ch, 0)),
                ($"Paint, désensibilisation {Suffixe}", RaceCheval.Paint, ch => Competence(ch, 3)),
            };
            if (offre2 != null && !chevaux.Any(ch => ch && CommandesChevaux.Refus(ch, offre2) == null))
            {
                var race = offre2.race >= 0 ? (RaceCheval)offre2.race : RaceCheval.Appaloosa;
                int k = offre2.competence >= 0 ? offre2.competence : (offre2.specialite == (int)AcheteurChevaux.Profil.Competition ? 2 : 4);
                aCreer.Add(($"Pour la 2★ : {EleveurChevaux.NomRace(race)}, {CommandesChevaux.NomCompetence(k).ToLowerInvariant()} {Suffixe}", race, ch => Competence(ch, k)));
            }
            if (offre3 != null && !chevaux.Any(ch => ch && CommandesChevaux.Refus(ch, offre3) == null))
            {
                var race = offre3.race >= 0 ? (RaceCheval)offre3.race : RaceCheval.Shire;
                int de = offre3.specialite == (int)AcheteurChevaux.Profil.Competition ? 0 : 3;
                aCreer.Add(($"Pour la 3★ : {EleveurChevaux.NomRace(race)} complet {Suffixe}", race, ch =>
                {
                    for (int k = de; k < de + 3; k++) Competence(ch, k);
                    PleineForme(ch);
                }));
            }
            aCreer.RemoveAll(x => chevaux.Any(ch => ch && ch.name == x.nom));
            var piece = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Ranch/Prefabs/Chevaux/Equipements/Licol_Simple.prefab");
            var nouveaux = new List<(Cheval ch, System.Action<Cheval> regler)>();
            int dansLaCarriere = 0;
            foreach (var (nom, race, regler) in aCreer)
            {
                // dans un box libre de l'écurie, sinon dans la carrière (en ligne), sinon à côté du van
                var box = ecurie is EcurieAchetee ecurieAchetee ? ecurieAchetee.BoxLibre() : null;
                Vector3 place;
                Quaternion regard;
                string ou;
                if (box)
                {
                    place = box.PointAuHasard(1.2f);
                    regard = Quaternion.LookRotation(Plat(box.transform.forward).sqrMagnitude > 0.01f ? Plat(box.transform.forward) : Vector3.forward);
                    ou = $"box {box.name}";
                }
                else if (carriere)
                {
                    var t = carriere.transform;
                    place = t.position + t.right * (-10f + dansLaCarriere * 5f) + t.forward * (dansLaCarriere % 2 == 0 ? -3f : 3f);
                    dansLaCarriere++;
                    regard = Quaternion.LookRotation(t.forward);
                    ou = "carrière";
                }
                else
                {
                    place = pied - long_ * (6f + nouveaux.Count * 3.5f) + versTerrain * 4f;
                    regard = Quaternion.LookRotation(versTerrain);
                    ou = "à côté du van";
                }
                place.y = TerrainJeu.Sol(place, place.y + 1f) + 0.05f;
                var ch = Object.Instantiate(r.modeleCheval, place, regard);
                ch.name = nom;
                ch.MarquerAchete(race);
                var sauvage = ch.GetComponent<BeteSauvage>();
                if (sauvage) sauvage.PoserSauvage(false);
                chevaux.Add(ch);
                nouveaux.Add((ch, regler));
                Noter($"« {nom} » créé : {ou}");
            }
            // (leur Start pose leurs valeurs de départ : on règle quelques images après)
            int attente = 5;
            void Suite()
            {
                if (!Application.isPlaying) { EditorApplication.update -= Suite; return; }
                if (--attente > 0) return;
                EditorApplication.update -= Suite;
                foreach (var (ch, regler) in nouveaux)
                {
                    if (!ch) continue;
                    regler(ch);
                    if (piece)
                    {
                        var equipement = ch.GetComponent<EquipementCheval>();
                        if (!equipement) equipement = ch.gameObject.AddComponent<EquipementCheval>();
                        equipement.Equiper(piece);
                    }
                }
                foreach (var ch in chevaux)
                {
                    if (!ch) continue;
                    var raisons = offres.Select(c => $"{c.Etoiles}★ {c.client} : {CommandesChevaux.Refus(ch, c) ?? "CONVIENT"}");
                    Noter($"« {ch.name} » : {CommandesChevaux.Acquises(ch)} compétence(s), état {AcheteurChevaux.Etat(ch) * 100f:0} % — {string.Join(" | ", raisons)}");
                }
                prochaineMesure = 0;
                EditorApplication.update -= Suivre;
                EditorApplication.update += Suivre;
                Noter("prêt : téléphone, appli « Commandes » ; accepte une commande de cheval ; attache la longe au licol du bon cheval, fais-le monter dans le van, " +
                      "conduis jusqu'au client (l'objectif le montre), parle-lui : sa boutique, colonne « Commande ».");
            }
            EditorApplication.update += Suite;
        }

        // La propriété du terrain acheté : « Zone (nom) », sinon une propriété qui couvre son centre (pas « Ton terrain »).
        static ZoneRanch ZoneDu(TerrainAVendre terrain)
        {
            var tonTerrain = ZoneRanch.Principale("Zone de ton terrain");
            foreach (var z in ZoneRanch.Toutes) if (z && z.name == $"Zone ({terrain.nomTerrain})") return z;
            foreach (var z in ZoneRanch.Toutes) if (z && z != tonTerrain && z.Contient(terrain.Centre)) return z;
            return null;
        }

        // Le bâtiment de ce type sur la propriété : celui qui y est déjà, sinon un neuf posé comme au PC (BatimentAchete.Creer) sur la place la
        // plus plate et libre. Null : pas de modèle, ou pas de place.
        static BatimentAchete Batiment(TypeBatiment type, ZoneRanch zone, ReglagesRanch r)
        {
            foreach (var b in BatimentAchete.Tous)
                if (b && b.Type == type && zone.Contient(b.transform.position)) { Noter($"{type} : déjà là ({b.name})"); return b; }
            var fiche = BatimentAchete.FicheDe(type);
            var modele = fiche?.Modele(r);
            if (!modele) { Noter($"{type} : PAS DE MODÈLE dans les réglages"); return null; }
            Deplacable.EmpriseDe(modele, out var centreLocal, out var taille);
            if (!PlaceBatiment(zone, centreLocal, taille, out Vector3 position, out float angle, out float ecart, out int essais))
            {
                Noter($"{type} : AUCUNE PLACE libre sur le terrain ({essais} essayées, emprise {taille.x:0} × {taille.y:0} m)");
                return null;
            }
            var batiment = BatimentAchete.Creer(type, r, position, Quaternion.Euler(0f, angle, 0f), NomLibre(fiche.nom));
            Noter($"{type} posé : « {(batiment ? batiment.name : "?")} » en ({position.x:0},{position.y:0.0},{position.z:0}), {angle:0}°, " +
                  $"emprise {taille.x:0} × {taille.y:0} m, {ecart:0.00} m de pente sous lui ({essais} places essayées)");
            return batiment;
        }

        // Une grille sur la propriété (tous les 4 m, dans les deux sens du terrain) : l'emprise dans la propriété (à 2 m des bords), sans
        // chevaucher un élément posé (maison, autre bâtiment : 3 m d'allée), sans collider autre que le sol ni arbre du relief dessous.
        // La moins pentue ; à pente égale, la plus près du centre. Hauteur : le sol le plus haut sous ses coins (comme le PC).
        static readonly Collider[] gene = new Collider[16];

        static bool PlaceBatiment(ZoneRanch zone, Vector2 centreLocal, Vector2 taille, out Vector3 position, out float angle, out float ecart, out int essais)
        {
            position = zone.transform.position;
            angle = zone.transform.eulerAngles.y;
            ecart = 0f;
            essais = 0;
            var arbres = ArbresAutour(zone.transform.position, Mathf.Max(zone.Taille.x, zone.Taille.y));
            float meilleur = float.MaxValue;
            bool trouve = false;
            foreach (float tour in new[] { 0f, 90f })
            {
                float a = zone.transform.eulerAngles.y + tour;
                var rot = Quaternion.Euler(0f, a, 0f);
                for (float x = -zone.Taille.x / 2f; x <= zone.Taille.x / 2f; x += 4f)
                    for (float z = -zone.Taille.y / 2f; z <= zone.Taille.y / 2f; z += 4f)
                    {
                        Vector3 centre = zone.transform.TransformPoint(new Vector3(x, 0f, z));
                        // la position de l'objet pour que son emprise soit centrée ici
                        Vector3 p = centre - rot * new Vector3(centreLocal.x, 0f, centreLocal.y);
                        var rect = Deplacable.EmpriseDe(p, a, centreLocal, taille + new Vector2(4f, 4f));   // 2 m de marge
                        bool ok = true;
                        for (int i = 0; i < 4 && ok; i++)
                        {
                            Vector2 coin = rect.Coin(i);
                            if (!zone.Contient(new Vector3(coin.x, 0f, coin.y))) ok = false;
                        }
                        if (!ok) continue;
                        essais++;
                        var allee = Deplacable.EmpriseDe(p, a, centreLocal, taille + new Vector2(6f, 6f));   // 3 m d'allée
                        foreach (var autre in Deplacable.Tous)
                            if (autre && autre.EmpriseActuelle.Chevauche(allee, 0.1f)) { ok = false; break; }
                        if (!ok) continue;
                        var exacte = Deplacable.EmpriseDe(p, a, centreLocal, taille);
                        float haut = TerrainJeu.Sol(centre, centre.y + 50f), bas = haut;
                        for (int i = 0; i < 4; i++)
                        {
                            Vector2 coin = exacte.Coin(i);
                            float h = TerrainJeu.Sol(new Vector3(coin.x, centre.y + 50f, coin.y), centre.y + 50f);
                            haut = Mathf.Max(haut, h);
                            bas = Mathf.Min(bas, h);
                        }
                        float pente = haut - bas;
                        if (pente * 10f >= meilleur) continue;
                        // rien de solide (rochers, clôtures…) dans son volume
                        float demiHaut = (haut + 4f - bas) / 2f;
                        int n = Physics.OverlapBoxNonAlloc(new Vector3(centre.x, bas + 0.3f + demiHaut, centre.z), new Vector3(taille.x / 2f, demiHaut, taille.y / 2f),
                            gene, rot, ~0, QueryTriggerInteraction.Ignore);
                        for (int i = 0; i < n && ok; i++)
                            if (!(gene[i] is TerrainCollider) && !gene[i].GetComponentInParent<Animal>() && !gene[i].GetComponentInParent<Joueur>()) ok = false;
                        if (!ok) continue;
                        foreach (var arbre in arbres)
                        {
                            Vector3 local = Quaternion.Inverse(rot) * (arbre - centre);
                            if (Mathf.Abs(local.x) < taille.x / 2f + 1f && Mathf.Abs(local.z) < taille.y / 2f + 1f) { ok = false; break; }
                        }
                        if (!ok) continue;
                        float score = pente * 10f + Plat(centre - zone.transform.position).magnitude * 0.01f;
                        if (score >= meilleur) continue;
                        meilleur = score;
                        trouve = true;
                        position = new Vector3(p.x, haut, p.z);
                        angle = a;
                        ecart = pente;
                    }
            }
            return trouve;
        }

        // Les arbres du relief et ceux dessinés en série autour d'un point (dans la collision du terrain : invisibles pour OverlapBox).
        static List<Vector3> ArbresAutour(Vector3 c, float taille)
        {
            var arbres = new List<Vector3>();
            float rayon = taille + 10f;
            var relief = TerrainJeu.Principal;
            if (relief && relief.terrainData)
            {
                Vector3 t = relief.terrainData.size, origine = relief.transform.position;
                foreach (var a in relief.terrainData.treeInstances)
                {
                    Vector3 monde = origine + Vector3.Scale(a.position, t);
                    if (Plat(monde - c).sqrMagnitude <= rayon * rayon) arbres.Add(monde);
                }
            }
            foreach (var monde in ForetDesCollines.Pieds())
                if (Plat(monde - c).sqrMagnitude <= rayon * rayon) arbres.Add(monde);
            return arbres;
        }

        static string NomLibre(string base_)
        {
            int numero = 1;
            while (GameObject.Find(base_ + numero)) numero++;
            return base_ + numero;
        }

        // La grange pleine de foin ; dans chaque box de l'écurie, le râtelier plein et le bac plein.
        static void Remplir(BatimentAchete ecurie, BatimentAchete grangeAchetee, ReglagesRanch r)
        {
            var foin = r.foinVendu;
            if (!foin) { Noter("pas de foin dans les réglages (Foin Vendu) : grange et râteliers vides"); }
            var grange = grangeAchetee ? grangeAchetee.GetComponentInChildren<Grange>(true) : null;
            if (grange && foin)
            {
                float mis = grange.AjouterAuStock(foin, grange.CapacitePlace, 0f);
                Noter($"grange : +{mis:0} de foin ({grange.Contenu.quantite:0} / {grange.CapacitePlace:0})");
            }
            if (!ecurie) return;
            int boxes = 0;
            foreach (var box in ecurie.GetComponentsInChildren<BoxCheval>(true))
            {
                boxes++;
                if (box.Manger && foin) box.Manger.Deposer(foin, 1000f, 0f);
                if (box.Bac) box.Bac.Ajouter(box.Bac.Capacite);
            }
            Noter($"écurie : {boxes} box, râteliers et bacs remplis");
        }

        // Une compétence acquise (0-2 compétition, 3-5 particulier).
        static void Competence(Cheval ch, int k)
        {
            var e = ch.GetComponent<EducationCheval>();
            if (!e) return;
            switch (k)
            {
                case 0: e.PoserNiveau(CompetenceCompetition.Saut, 100f); break;
                case 1: e.PoserNiveau(CompetenceCompetition.ArretGlisse, 100f); break;
                case 2: e.PoserNiveau(CompetenceCompetition.Sprint, 100f); break;
                case 3: e.PoserDesensibilisation(100f); break;
                case 4: e.PoserCorde(100f); break;
                default: e.PoserTroupeau(100f); break;
            }
        }

        // Propre et brossé (ses jauges de départ sont pleines).
        static void PleineForme(Cheval ch)
        {
            var salissure = ch.GetComponent<Salissure>();
            if (salissure) salissure.Laver();
            var pelage = ch.GetComponent<Pelage>();
            if (pelage) for (int z = 0; z < Pelage.Zones; z++) pelage.Fixer(z, 0f);
        }

        // Une longe dans les mains de John, s'il n'en a pas déjà une.
        static void DonnerLonge(Mains mains)
        {
            if (mains.Inventaire.EnMain is Longe) return;
            var modele = AssetDatabase.LoadAssetAtPath<Longe>("Assets/Ranch/Prefabs/Objets/Longe.prefab");
            if (!modele) { Noter("PAS DE LONGE (Prefabs/Objets/Longe)"); return; }
            var longe = Object.Instantiate(modele, mains.transform.position, Quaternion.identity);
            longe.name = "Longe (essai)";
            Noter(mains.Inventaire.Prendre(longe) ? "une longe dans les mains de John" : "la longe n'a pas pu aller dans l'inventaire (plein ?) : elle est posée à ses pieds");
        }

        static void PoserJoueur(Mains mains, Vector3 position, Vector3 regard)
        {
            if (!mains.Joueur) return;
            var corps = mains.Joueur.GetComponent<CharacterController>();
            if (corps) corps.enabled = false;
            mains.Joueur.transform.position = position + Vector3.up * 0.05f;
            regard = Vector3.ProjectOnPlane(regard, Vector3.up);
            if (regard.sqrMagnitude > 0.001f) mains.Joueur.transform.rotation = Quaternion.LookRotation(regard);
            if (corps) corps.enabled = true;
        }

        static Vector3 Plat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        // Une mesure par seconde : John, le van, chaque cheval d'essai (où, mené ou dans le van).
        static void Suivre()
        {
            if (!Application.isPlaying) { Arreter(); return; }
            if (EditorApplication.timeSinceStartup < prochaineMesure) return;
            prochaineMesure = EditorApplication.timeSinceStartup + 1.0;
            var joueur = Joueur.Actuel;
            string ligne = $"(mesure) argent {Argent.Solde} $, renommée {Renommee.ValeurDe(null):0}";
            if (joueur) ligne += $" ; John ({joueur.transform.position.x:0.0}, {joueur.transform.position.z:0.0})";
            if (van) ligne += $" ; van ({van.transform.position.x:0.0}, {van.transform.position.z:0.0}) porte {(van.PorteOuverte ? "ouverte" : "fermée")}";
            foreach (var ch in chevaux)
            {
                if (!ch) { ligne += " | (vendu)"; continue; }
                var pos = ch.transform.position;
                string ou = ch.EnSelle ? "monté" : ch.Longe ? "à la longe" : van && ch.transform.IsChildOf(van.transform) ? "dans le van" : "libre";
                ligne += $" | {ch.name} : {ou} ({pos.x:0.0}, {pos.z:0.0})";
            }
            Noter(ligne);
        }

        static void Arreter()
        {
            EditorApplication.update -= Suivre;
            EditorApplication.update -= Attendre;
        }

        // Dans le journal du jeu (CommandesChevaux : il l'ouvre et le vide au début du Play) ; les mesures, sans la console.
        static void Noter(string quoi)
        {
            if (!quoi.StartsWith("(")) { CommandesChevaux.NoterJournal("[essai] " + quoi); return; }
            try { File.AppendAllText(Journal, $"[{Time.timeSinceLevelLoad:0.0} s] [essai] {quoi}\n"); } catch (System.Exception) { }
        }
    }
}
