using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // TOUT LANCER : LES COMMANDES DE BÊTES (carte principale, 2026-12-07, Benjamin : « j'aimerais pouvoir tester la vente des bêtes, comme
    // le système des œufs avec les missions »). Ouvre CartePrincipale (s'il faut), lance le Play, attend que la partie soit relue, puis :
    //  - 8 h si on est hors des heures des commandes ;
    //  - le pick-up de John et le van accroché, garés au bord de la route la plus proche de son ranch, porte ouverte ;
    //  - derrière le van, une bête de chaque sorte demandée (2 veaux sevrés, une vache, 2 génisses de qualité, un taureau d'élite, une bête
    //    pour le boucher), à John comme des bêtes achetées, laissées là (elles n'en bougent pas) ; John à côté ;
    //  - l'enclos de livraison de chaque client posé tout de suite (pour voir où ils tombent) ;
    //  - une offre de chaque niveau (1★, 2★, 3★) dans l'appli « Commandes » du téléphone.
    // Journal : Logs/Tests/commandes_betes.txt (le jeu : clients, enclos, offres, chaque bête livrée ou refusée et pourquoi) ; l'essai y
    // ajoute ses lignes « [essai] » et, chaque seconde, où sont John, le van et chaque bête d'essai. [F8] > Commandes : tout, en bas.
    [InitializeOnLoad]
    public static class EssaiCommandesBetes
    {
        const string CleEnAttente = "Ranch.EssaiCommandesBetes.EnAttente";
        const string Journal = "Logs/Tests/commandes_betes.txt";
        const float AttenteApresReprise = 2f;

        static double pretA = -1;
        static readonly List<Bovin> betes = new List<Bovin>();
        static double prochaineMesure;
        static Remorque van;

        static EssaiCommandesBetes()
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

        [OutilRanch("Ranch/Essais/TOUT LANCER : les commandes de bêtes (carte principale)")]
        public static void ToutLancer()
        {
            var reglages = AssetDatabase.LoadAssetAtPath<ReglagesRanch>("Assets/Ranch/ReglagesRanch.asset");
            if (reglages && !reglages.enclosLivraisonBetes)
            {
                reglages.RemplirModelesPoulailler();
                AssetDatabase.SaveAssetIfDirty(reglages);
            }
            if (Application.isPlaying)
            {
                if (EditorSceneManager.GetActiveScene().name != "CartePrincipale") { Debug.LogError("Commandes de bêtes : arrête le Play, puis relance (il ouvre la carte principale)."); return; }
                pretA = EditorApplication.timeSinceStartup;
                EditorApplication.update -= Attendre;
                EditorApplication.update += Attendre;
                return;
            }
            if (EditorSceneManager.GetActiveScene().name != "CartePrincipale")
            {
                string chemin = AssetDatabase.FindAssets("CartePrincipale t:Scene").Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(p => Path.GetFileNameWithoutExtension(p) == "CartePrincipale");
                if (chemin == null) { Debug.LogError("Commandes de bêtes : scène CartePrincipale introuvable."); return; }
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                EditorSceneManager.OpenScene(chemin);
            }
            SessionState.SetBool(CleEnAttente, true);
            Debug.Log("[Commandes de bêtes] Play lancé : le van, les bêtes et les offres arrivent une fois la partie relue.");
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
            van = Object.FindObjectsByType<Remorque>(FindObjectsSortMode.None).FirstOrDefault(r => r.EstUnVan);
            var pickUpObjet = GameObject.Find("Pick-up du joueur");
            var pickUp = pickUpObjet ? pickUpObjet.GetComponent<Vehicule>() : null;
            var r = ReglagesRanch.Charges;
            var reseau = ReseauRoutier.Charge;
            var manque = new List<string>();
            if (!mains) manque.Add("John");
            if (!van) manque.Add("le van (la remorque à bétail avec sa porte)");
            if (!pickUp) manque.Add("le « Pick-up du joueur »");
            if (!r) manque.Add("les réglages");
            if (!CommandesBetes.Instance) manque.Add("les commandes de bêtes (pas posées dans cette scène)");
            if (!reseau) manque.Add("le réseau routier");
            if (manque.Count > 0) { Debug.LogError($"[Commandes de bêtes] il manque : {string.Join(", ", manque)}. Rien n'est fait."); return; }
            if (mains.BeteMenee) { Debug.LogError("[Commandes de bêtes] John mène déjà une bête : relance après l'avoir lâchée."); return; }
            if (mains.Vehicule) mains.Vehicule.Descendre();

            // l'heure des commandes
            var temps = Object.FindAnyObjectByType<Temps>();
            if (temps && (temps.Heure < r.heuresCommandes.x || temps.Heure >= r.heuresCommandes.y - 2f))
            {
                temps.Restaurer(temps.Jour + (temps.Heure >= r.heuresCommandes.y - 2f ? 1 : 0), 8f);
                Noter("hors des heures des commandes : 8 h");
            }

            // le bord de la route la plus proche du ranch de John
            var ranch = ZoneRanch.DuJoueur();
            Vector3 depuis = ranch ? ranch.transform.position : mains.transform.position;
            if (!reseau.PlusProche(depuis, out int troncon, out float d, out _, out Vector3 axe)) { Noter("PAS DE ROUTE trouvée près du ranch : rien n'est fait"); return; }
            float demi = reseau.troncons[troncon].demiChaussee;
            Vector3 versRanch = Plat(depuis - axe);
            if (versRanch.sqrMagnitude < 1f) versRanch = Vector3.forward;
            versRanch.Normalize();
            Vector3 long_ = Vector3.Cross(Vector3.up, versRanch).normalized;

            // le pick-up et le van, sur le bas-côté, parallèles à la route
            if (!van.Accrochee && !van.AccrocherA(pickUp)) Noter("le van n'a pas pu s'accrocher au pick-up : on le place seul");
            bool attele = van.Accrochee && van.transform.parent == pickUp.transform;
            Transform aBouger = attele ? pickUp.transform : van.transform;
            var rotation = Quaternion.LookRotation(long_);
            Vector3 p = axe + versRanch * (demi + 3.5f);
            p.y = TerrainJeu.Sol(p, p.y) + (attele ? 0.4f : 0.05f);
            var rb = aBouger.GetComponent<Rigidbody>();
            aBouger.SetPositionAndRotation(p, rotation);
            if (rb) { rb.position = p; rb.rotation = rotation; rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; }
            Physics.SyncTransforms();
            van.OuvrirPorteMaintenant();
            Vector3 pied = van.PiedDeRampe;

            // John à côté de la rampe
            Vector3 john = pied - long_ * 2f + versRanch * 2.5f;
            john.y = TerrainJeu.Sol(john, john.y);
            PoserJoueur(mains, john, pied - john);
            Noter($"ranch de John en ({depuis.x:0},{depuis.z:0}) ; route à {d:0} m (demi-chaussée {demi:0.#} m) ; van {(attele ? "accroché au pick-up" : "seul")}, pied de la rampe en ({pied.x:0},{pied.z:0})");

            // l'enclos de chaque client, tout de suite (pour voir où ils tombent)
            foreach (var c in r.clientsBetes)
            {
                if (c == null) continue;
                var e = CommandesBetes.EnclosDe(c, out string comment);
                float dist = CommandesBetes.DistanceDuRanch(c);
                Noter(e ? $"{c.nom} : enclos « {e.name} » en ({e.transform.position.x:0},{e.transform.position.z:0}), {dist:0} m du ranch ({comment})"
                        : $"{c.nom} : PAS D'ENCLOS ({comment})");
            }

            // les bêtes d'essai, une de chaque sorte demandée (sexe, mois, santé, poids, qualité) ; PreparerAchat les met au licol de John, puis
            // elles sont réglées et lâchées derrière le van (hors pâturage, elles restent là)
            betes.Clear();
            var aCreer = new Queue<(string prefab, Bovin.Sexe sexe, string nom, (float sante, float poids, float mois, float qualite) reglage)>();
            aCreer.Enqueue((EssaiMenuBoucher.PrefabTaureau, Bovin.Sexe.Taureau, "Veau sevré mâle (essai)", (85f, 260f, 7f, 60f)));
            aCreer.Enqueue((EssaiMenuBoucher.PrefabVache, Bovin.Sexe.Vache, "Veau sevré femelle (essai)", (85f, 240f, 7f, 60f)));
            aCreer.Enqueue((EssaiMenuBoucher.PrefabVache, Bovin.Sexe.Vache, "Vache (essai)", (75f, 520f, 30f, 60f)));
            aCreer.Enqueue((EssaiMenuBoucher.PrefabVache, Bovin.Sexe.Vache, "Génisse de qualité 1 (essai)", (85f, 420f, 16f, 78f)));
            aCreer.Enqueue((EssaiMenuBoucher.PrefabVache, Bovin.Sexe.Vache, "Génisse de qualité 2 (essai)", (85f, 430f, 17f, 78f)));
            aCreer.Enqueue((EssaiMenuBoucher.PrefabTaureau, Bovin.Sexe.Taureau, "Taureau d'élite (essai)", (95f, 600f, 30f, 93f)));
            aCreer.Enqueue((EssaiMenuBoucher.PrefabTaureau, Bovin.Sexe.Taureau, "Bête d'exception, boucher (essai)", (95f, 590f, 21f, 93f)));
            int rang = 0;
            Bovin enCours = null;
            (float, float, float, float) reglageEnCours = default;
            int attente = 0;
            void Suite()
            {
                if (!Application.isPlaying || !mains) { EditorApplication.update -= Suite; return; }
                if (enCours)
                {
                    if (--attente > 0) return;
                    EssaiMenuBoucher.Regler(enCours, reglageEnCours, r);
                    if (mains.BeteMenee == enCours) enCours.Lacher();
                    betes.Add(enCours);
                    enCours = null;
                }
                if (aCreer.Count == 0)
                {
                    EditorApplication.update -= Suite;
                    Noter($"bêtes d'essai : {string.Join(", ", betes.Select(b => $"{b.name} « {b.Nom} »"))}");
                    Noter($"offres : {CommandesBetes.OffresDeChaqueNiveau()}");
                    prochaineMesure = 0;
                    EditorApplication.update -= Suivre;
                    EditorApplication.update += Suivre;
                    Noter("prêt : ouvre le téléphone, appli « Commandes » ; accepte une commande de bêtes, charge les bonnes bêtes dans le van et lâche-les dans l'enclos du client.");
                    return;
                }
                var (prefab, sexe, nom, reglage) = aCreer.Dequeue();
                var modele = AssetDatabase.LoadAssetAtPath<GameObject>(prefab);
                if (!modele) { Noter($"prefab introuvable : {prefab}"); return; }
                Vector3 place = pied - long_ * (5f + rang * 3.2f) + versRanch * 3f;
                rang++;
                place.y = TerrainJeu.Sol(place, place.y) + 0.05f;
                enCours = Object.Instantiate(modele, place, Quaternion.LookRotation(versRanch)).GetComponent<Bovin>();
                enCours.PreparerAchat(sexe, false, mains);
                enCours.name = nom;
                reglageEnCours = reglage;
                attente = 3;
            }
            EditorApplication.update += Suite;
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

        // Une mesure par seconde : John, le van, chaque bête d'essai (où, son âge : les fenêtres d'âge sont courtes, 1 mois = 1 min).
        static void Suivre()
        {
            if (!Application.isPlaying) { Arreter(); return; }
            if (EditorApplication.timeSinceStartup < prochaineMesure) return;
            prochaineMesure = EditorApplication.timeSinceStartup + 1.0;
            var joueur = Joueur.Actuel;
            string ligne = $"(mesure) argent {Argent.Solde} $, renommée {Renommee.ValeurDe(null):0}";
            if (joueur) ligne += $" ; John ({joueur.transform.position.x:0.0}, {joueur.transform.position.z:0.0})";
            if (van) ligne += $" ; van ({van.transform.position.x:0.0}, {van.transform.position.z:0.0}) porte {(van.PorteOuverte ? "ouverte" : "fermée")}";
            foreach (var b in betes)
            {
                if (!b) { ligne += " | (partie)"; continue; }
                var pos = b.transform.position;
                ligne += $" | {b.name} : {EssaiVenteBetes.Ou(b)}, {b.AgeMois:0.0} mois ({pos.x:0.0}, {pos.z:0.0})";
            }
            Noter(ligne);
        }

        static void Arreter()
        {
            EditorApplication.update -= Suivre;
            EditorApplication.update -= Attendre;
        }

        // Dans le journal du jeu (CommandesBetes : il l'ouvre et le vide au début du Play) ; les mesures, sans la console.
        static void Noter(string quoi)
        {
            if (!quoi.StartsWith("(")) { CommandesBetes.NoterJournal("[essai] " + quoi); return; }
            try { File.AppendAllText(Journal, $"[{Time.timeSinceLevelLoad:0.0} s] [essai] {quoi}\n"); } catch (System.Exception) { }
        }
    }
}
