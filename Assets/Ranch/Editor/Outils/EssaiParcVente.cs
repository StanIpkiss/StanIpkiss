using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // TOUT LANCER : LIVRER AU PARC DE VENTE (carte principale, 2026-12-07, Benjamin : « il faudrait qu'on puisse le tester dans la carte
    // principale »). Ouvre CartePrincipale (s'il faut), lance le Play, attend que la partie soit relue, puis :
    //  - le pick-up de John et le van accroché derrière, garés sur le parking du parc de vente, l'arrière du van devant la barrière de
    //    l'enclos du BOUCHER, la porte ouverte ;
    //  - dans le van : un taureau prêt pour le plus haut palier du boucher et une vache prête pour le premier (bêtes d'essai, à John comme
    //    des bêtes achetées : un [F5] les mettrait dans ta sauvegarde) ;
    //  - John à côté de la rampe, tourné vers le van ; si le boucher est fermé, l'heure passe à 9 h.
    // Journal : Logs/Tests/parc_vente.txt (où est chaque bête chaque seconde, le van, chaque vente) ; chaque changement aussi en console.
    // Le parc doit être posé avant (migration « Parc de vente des bêtes au sud de la ville »).
    [InitializeOnLoad]
    public static class EssaiParcVente
    {
        public const string NomParc = "Parc de vente des bêtes";
        const string CleEnAttente = "Ranch.EssaiParcVente.EnAttente";
        const string Journal = "Logs/Tests/parc_vente.txt";
        const float AttenteApresReprise = 2f;

        static double pretA = -1;
        static readonly List<Bovin> betes = new List<Bovin>();
        static readonly Dictionary<Bovin, string> etats = new Dictionary<Bovin, string>();
        static double prochaineMesure;
        static Remorque van;
        static EnclosVente enclos;

        static EssaiParcVente()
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

        [OutilRanch("Ranch/Essais/TOUT LANCER : livrer au parc de vente (carte principale)")]
        public static void ToutLancer()
        {
            if (Application.isPlaying)
            {
                if (EditorSceneManager.GetActiveScene().name != "CartePrincipale") { Debug.LogError("Parc de vente : arrête le Play, puis relance (il ouvre la carte principale)."); return; }
                pretA = EditorApplication.timeSinceStartup;
                EditorApplication.update -= Attendre;
                EditorApplication.update += Attendre;
                return;
            }
            if (EditorSceneManager.GetActiveScene().name != "CartePrincipale")
            {
                string chemin = AssetDatabase.FindAssets("CartePrincipale t:Scene").Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(p => Path.GetFileNameWithoutExtension(p) == "CartePrincipale");
                if (chemin == null) { Debug.LogError("Parc de vente : scène CartePrincipale introuvable."); return; }
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                EditorSceneManager.OpenScene(chemin);
            }
            // (2026-12-07, Benjamin : « le bouton tout lancer marche pas » : il demandait la migration d'abord) le parc se pose ici, une fois
            // (copie de la scène et du terrain avant) ; le premier parc (prototype) est remplacé par le parc propre ; la carte est enregistrée
            var parc = GameObject.Find(NomParc);
            if (!parc || !parc.transform.Find("Cour/RouteEntreeDebut"))
            {
                Debug.Log("[Parc de vente] le parc n'est pas encore (ou pas proprement) dans la carte : je le pose.");
                if (!ConstructeurScene.PoserParcVente()) { Debug.LogError("[Parc de vente] le parc n'a pas pu être posé : la raison est juste au-dessus dans la console."); return; }
                EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
                Debug.Log("[Parc de vente] parc posé et carte enregistrée.");
            }
            SessionState.SetBool(CleEnAttente, true);
            Debug.Log("[Parc de vente] Play lancé : le van et les bêtes arrivent au parc une fois la partie relue.");
            EditorApplication.isPlaying = true;
        }

        // Attendre la fin de la reprise de la sauvegarde, puis 2 s (sinon le chargement replacerait le pick-up).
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
            var parc = GameObject.Find(NomParc);
            var mains = Object.FindAnyObjectByType<Mains>();
            var boucher = parc ? Object.FindObjectsByType<Boucher>(FindObjectsSortMode.None).OrderBy(b => (b.transform.position - parc.transform.position).sqrMagnitude).FirstOrDefault() : null;
            enclos = boucher ? EnclosVente.Pres(boucher.transform.position) : null;
            van = Object.FindObjectsByType<Remorque>(FindObjectsSortMode.None).FirstOrDefault(r => r.EstUnVan);
            var pickUpObjet = GameObject.Find("Pick-up du joueur");
            var pickUp = pickUpObjet ? pickUpObjet.GetComponent<Vehicule>() : null;
            var manque = new List<string>();
            if (!parc) manque.Add("le parc (migration pas jouée ou scène pas enregistrée)");
            if (!mains) manque.Add("John");
            if (!boucher) manque.Add("le boucher");
            if (!enclos) manque.Add("l'enclos de vente du boucher (à moins de 50 m de lui)");
            if (!van) manque.Add("le van (la remorque à bétail avec sa porte)");
            if (!pickUp) manque.Add("le « Pick-up du joueur »");
            if (manque.Count > 0) { Debug.LogError($"[Parc de vente] il manque : {string.Join(", ", manque)}. Rien n'est fait."); return; }
            if (mains.BeteMenee) { Debug.LogError("[Parc de vente] John mène déjà une bête : relance après l'avoir lâchée."); return; }
            if (mains.Vehicule) mains.Vehicule.Descendre();

            Directory.CreateDirectory(Path.GetDirectoryName(Journal));
            File.WriteAllText(Journal, $"Essai du parc de vente (carte principale) — {System.DateTime.Now:yyyy-MM-dd HH:mm:ss}\n");

            // le van accroché au pick-up (s'il est accroché à autre chose : on le dit)
            if (!van.Accrochee && !van.AccrocherA(pickUp)) Noter("le van n'a pas pu s'accrocher au pick-up : on le place seul");
            bool attele = van.Accrochee && van.transform.parent == pickUp.transform;

            // la barrière de l'enclos (côté -Z de l'enclos) ; le pied de la rampe 1,5 m devant elle, côté parking ; le van face à l'opposé
            var tE = enclos.transform;
            Vector3 versParking = -tE.forward; versParking.y = 0f; versParking.Normalize();
            Vector3 barriere = tE.position + versParking * 3f;
            Vector3 pied = barriere + versParking * 1.5f;
            var rotation = Quaternion.LookRotation(versParking);
            Transform aBouger = attele ? pickUp.transform : van.transform;
            var rb = aBouger.GetComponent<Rigidbody>();
            aBouger.rotation = rotation;
            Physics.SyncTransforms();
            Vector3 ecart = pied - van.PiedDeRampe;
            ecart.y = 0f;
            Vector3 p = aBouger.position + ecart;
            p.y = TerrainJeu.Sol(p, p.y) + (attele ? 0.4f : 0.05f);
            aBouger.position = p;
            if (rb)
            {
                rb.position = p;
                rb.rotation = rotation;
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
            Physics.SyncTransforms();
            van.OuvrirPorteMaintenant();

            // le boucher ouvert
            var horaires = boucher.GetComponent<HorairesOuverture>();
            var temps = Object.FindAnyObjectByType<Temps>();
            if (horaires && !horaires.Ouvert && temps)
            {
                temps.Restaurer(temps.Jour, 9f);
                Noter("le boucher était fermé : l'heure passe à 9 h");
            }

            // John à côté de la rampe, tourné vers le van
            var cote = Vector3.Cross(Vector3.up, versParking).normalized;
            Vector3 john = pied + cote * 2.5f - versParking * 0.5f;
            john.y = TerrainJeu.Sol(john, john.y);
            PoserJoueur(mains, john, van.PiedDeRampe - john);

            Noter($"van {(attele ? "accroché au pick-up" : "seul")} ; pied de la rampe à {Vector3.Distance(Plat(van.PiedDeRampe), Plat(barriere)):0.0} m de la barrière de l'enclos ; " +
                  $"enclos à {Vector3.Distance(enclos.transform.position, boucher.transform.position):0} m du boucher");

            // les deux bêtes, une à la fois (PreparerAchat les met au licol de John ; elles montent dans le van après leur Start)
            betes.Clear();
            etats.Clear();
            var r = boucher.Reglages;
            var paliers = boucher.LesPaliers;
            if (paliers.Length == 0 || !r) { Noter("PAS DE BÊTES : le boucher n'a pas de paliers ou de réglages"); return; }
            var haut = paliers[paliers.Length - 1];
            var bas = paliers[0];
            var aCreer = new Queue<(string prefab, Bovin.Sexe sexe, string nom, (float, float, float, float) reglage)>();
            aCreer.Enqueue((EssaiMenuBoucher.PrefabTaureau, Bovin.Sexe.Taureau, "Taureau (prêt, haut palier)",
                (Mathf.Min(100f, haut.santeMin + 5f), haut.poidsMin + 30f, haut.ageMois.x + 0.2f, r.qualiteElevageExcellent + 4f)));
            aCreer.Enqueue((EssaiMenuBoucher.PrefabVache, Bovin.Sexe.Vache, "Vache (prête, premier palier)",
                (Mathf.Min(100f, bas.santeMin + 4f), bas.poidsMin + 20f, bas.ageMois.x + 0.2f, (r.qualiteElevageBon + r.qualiteElevageExcellent) / 2f)));

            Bovin enCours = null;
            (float, float, float, float) reglageEnCours = default;
            int attente = 0;
            void Suite()
            {
                if (!Application.isPlaying || !van || !mains) { EditorApplication.update -= Suite; return; }
                if (enCours)
                {
                    if (--attente > 0) return;
                    EssaiMenuBoucher.Regler(enCours, reglageEnCours, r);
                    if (!van.ChargerParPnj(enCours)) Noter($"{enCours.name} : le van est plein, elle reste à côté");
                    betes.Add(enCours);
                    enCours = null;
                }
                if (aCreer.Count == 0)
                {
                    EditorApplication.update -= Suite;
                    prochaineMesure = 0;
                    Acheteur.BeteVendue -= Vendue;
                    Acheteur.BeteVendue += Vendue;
                    EditorApplication.update -= Suivre;
                    EditorApplication.update += Suivre;
                    Noter($"prêt : {string.Join(", ", betes.Select(b => $"{b.name} « {b.Nom} »"))} dans le van, porte ouverte. Fais-les sortir et mène-les dans l'enclos du boucher.");
                    return;
                }
                var (prefab, sexe, nom, reglage) = aCreer.Dequeue();
                var modele = AssetDatabase.LoadAssetAtPath<GameObject>(prefab);
                if (!modele) { Noter($"prefab introuvable : {prefab}"); return; }
                Vector3 place = pied + versParking * 3f + cote * 4f;
                place.y = TerrainJeu.Sol(place, place.y) + 0.05f;
                enCours = Object.Instantiate(modele, place, Quaternion.LookRotation(-versParking)).GetComponent<Bovin>();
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

        // Chaque changement de chaque bête tout de suite (console et journal) ; une mesure par seconde dans le journal.
        static void Suivre()
        {
            if (!Application.isPlaying) { Arreter(); return; }
            foreach (var b in betes)
            {
                if (!b) continue;
                string e = EssaiVenteBetes.Ou(b);
                if (etats.TryGetValue(b, out var avant) && avant == e) continue;
                etats[b] = e;
                Noter($"{b.name} « {b.Nom} » : {e}");
            }
            if (EditorApplication.timeSinceStartup < prochaineMesure) return;
            prochaineMesure = EditorApplication.timeSinceStartup + 1.0;
            var joueur = Joueur.Actuel;
            string ligne = $"(mesure) argent {Argent.Solde} $";
            if (van) ligne += $" ; van ({van.transform.position.x:0.0}, {van.transform.position.z:0.0}) porte {(van.PorteOuverte ? "ouverte" : "fermée")}";
            if (joueur) ligne += $" ; John ({joueur.transform.position.x:0.0}, {joueur.transform.position.z:0.0})";
            foreach (var b in betes)
            {
                if (!b) { ligne += " | vendue"; continue; }
                var pos = b.transform.position;
                ligne += $" | {b.name} : {EssaiVenteBetes.Ou(b)} ({pos.x:0.0}, {pos.y:0.00}, {pos.z:0.0})";
                if (b.AvecLeJoueur && joueur && !b.Transportee && !b.DansLeCheminDuVan) ligne += $", {b.EcartAuCorps(joueur.transform.position):0.00} m de John";
            }
            Noter(ligne);
        }

        static void Vendue(Acheteur acheteur, Bovin bete, int prix) =>
            Noter($"VENTE : {(bete ? bete.name : "?")} à {(acheteur ? acheteur.NomAffiche : "?")} pour {prix} $");

        static void Arreter()
        {
            EditorApplication.update -= Suivre;
            EditorApplication.update -= Attendre;
            Acheteur.BeteVendue -= Vendue;
        }

        static void Noter(string quoi)
        {
            string ligne = $"[{Time.timeSinceLevelLoad:0.0} s] {quoi}";
            if (!quoi.StartsWith("(")) Debug.Log("[Parc de vente] " + ligne);
            try { File.AppendAllText(Journal, ligne + "\n"); } catch (System.Exception) { }
        }
    }
}
