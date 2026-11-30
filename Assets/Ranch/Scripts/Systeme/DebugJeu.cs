#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Ranch
{
    // LA FENÊTRE DE DEBUG EN JEU (2026-11-29, Benjamin : « une fenêtre de debug en jeu où je peux tout faire moi-même : me téléporter,
    // tester les missions… ; ça ne doit pas compter dans la sauvegarde, c'est juste pour débuguer ») : [F8] l'ouvre et la ferme (souris
    // libre, le joueur ne bouge plus). Éditeur et builds de développement seulement : elle n'existe pas dans le jeu final. Posée toute
    // seule dans chaque scène : rien à poser.
    //  - Onglets : Aller (se téléporter : point visé, lieux nommés, maisons du quartier, PNJ qui parlent, véhicules ; une recherche),
    //    Missions (contrat des Fox : rachat, services, chaque mission faite d'un clic, aller à ses maisons ; la dette), Partie (argent, heure,
    //    jour suivant).
    //  - RIEN NE PASSE DANS LA SAUVEGARDE : dès qu'une action de la fenêtre change la partie, la sauvegarde ([F5], menu [F10]) est
    //    REFUSÉE jusqu'à la fin du Play (Sauvegarde le vérifie : Utilise) ; la fenêtre le dit en rouge. La fenêtre elle-même n'a rien de sauvé.
    public class DebugJeu : MonoBehaviour
    {
        const Key Touche = Key.F8;

        // Vrai dès qu'une action a changé la partie : la sauvegarde est refusée jusqu'à la fin du Play.
        public static bool Utilise { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() => Utilise = false;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Creer()
        {
            if (FindAnyObjectByType<DebugJeu>()) return;
            var objet = new GameObject("DebugJeu (F8)");
            objet.AddComponent<DebugJeu>();
            DontDestroyOnLoad(objet);
        }

        bool ouvert;
        int onglet;
        string recherche = "";
        Vector2 defilement;
        Rect fenetre = new Rect(20f, 20f, 560f, 640f);   // (560 : les lignes de l'onglet Commerces)
        readonly List<(string groupe, string nom, Transform cible)> lieux = new List<(string, string, Transform)>();
        string dernier = "";
        float heureVoulue = 8f;
        CursorLockMode verrouAvant;
        bool curseurAvant;

        // (2026-11-29, Benjamin : « ajoute une catégorie et mets le commerce dedans ») : « Commerces » (l'essai de l'achat d'un commerce et le racket)
        // (2026-11-30) « Arme » : l'essai du pistolet
        static readonly string[] Onglets = { "Aller", "Missions", "Partie", "Commerces", "Arme" };
        // Les lieux nommés de la carte (s'ils existent dans la scène).
        static readonly string[] NomsLieux = { "HILL NATIONAL BANK", "REED FEED & SUPPLY", "GENERAL STORE", "STOCKMAN DINER" };

        Mains Mains => Joueur.Actuel ? Joueur.Actuel.GetComponent<Mains>() : null;

        void Update()
        {
            var clavier = Keyboard.current;
            if (clavier != null && clavier[Touche].wasPressedThisFrame) Basculer();
        }

        void Basculer()
        {
            ouvert = !ouvert;
            var mains = Mains;
            if (ouvert)
            {
                verrouAvant = Cursor.lockState;
                curseurAvant = Cursor.visible;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                if (mains && mains.Joueur) mains.Joueur.RegardBloque = true;
                if (mains) mains.MiniJeuEnCours = true;   // il ne marche plus et n'interagit plus (taper dans la recherche ne le fait pas avancer)
                RelireLieux();
            }
            else
            {
                Cursor.lockState = verrouAvant;
                Cursor.visible = curseurAvant;
                if (mains && mains.Joueur) mains.Joueur.RegardBloque = false;
                if (mains) mains.MiniJeuEnCours = false;
            }
        }

        void OnGUI()
        {
            if (!ouvert) return;
            fenetre = GUILayout.Window(84211, fenetre, Dessiner, "Debug [F8]");
        }

        void Dessiner(int id)
        {
            if (Utilise)
            {
                var avant = GUI.color;
                GUI.color = new Color(1f, 0.45f, 0.4f);
                GUILayout.Label("Debug utilisé : la sauvegarde est bloquée jusqu'à la fin du Play.");
                GUI.color = avant;
            }
            onglet = GUILayout.Toolbar(onglet, Onglets);
            defilement = GUILayout.BeginScrollView(defilement);
            if (onglet == 0) OngletAller();
            else if (onglet == 1) OngletMissions();
            else if (onglet == 2) OngletPartie();
            else if (onglet == 3) EssaiAchatCommerce.DessinerOnglet();
            else EssaiArme.DessinerOnglet();
            GUILayout.EndScrollView();
            if (!string.IsNullOrEmpty(dernier)) GUILayout.Label(dernier);
            GUI.DragWindow();
        }

        // ───── Aller ─────

        void RelireLieux()
        {
            lieux.Clear();
            // le bureau des Fox (la secrétaire, dans l'agence près de la villa ; « FOX REALTY » est la boutique de Main Street)
            var bureau = ContratFox.LieuDuBureau();
            if (bureau) lieux.Add(("Lieux", "Agence des Fox (la secrétaire)", bureau));
            var chefReed = VolReed.Chef;
            if (chefReed) lieux.Add(("Lieux", "Ranch des Reed (le chef)", chefReed));
            foreach (var nom in NomsLieux)
            {
                var o = GameObject.Find(nom);
                if (o) lieux.Add(("Lieux", nom, o.transform));
            }
            var lots = QuartierResidentiel.Lots();
            for (int i = 0; i < lots.Count; i++) lieux.Add(("Maisons du quartier", $"Maison {i} ({lots[i].name})", lots[i]));
            foreach (var v in FindObjectsByType<VendeurMenu>(FindObjectsSortMode.None))
                lieux.Add(("Personnages qui parlent", NomDe(v.transform), v.transform));
            foreach (var v in FindObjectsByType<Vehicule>(FindObjectsSortMode.None))
                lieux.Add(("Véhicules", v.name, v.transform));
            // groupés dans l'ordre où ils ont été trouvés, triés par nom dans chaque groupe
            var ordre = new List<string>();
            foreach (var l in lieux) if (!ordre.Contains(l.groupe)) ordre.Add(l.groupe);
            lieux.Sort((a, b) =>
            {
                int g = ordre.IndexOf(a.groupe).CompareTo(ordre.IndexOf(b.groupe));
                return g != 0 ? g : string.Compare(a.nom, b.nom, System.StringComparison.CurrentCultureIgnoreCase);
            });
        }

        static string NomDe(Transform pnj)
        {
            var apparence = pnj.GetComponentInChildren<ApparencePnj>(true);
            return apparence && apparence.Profil ? $"{apparence.Profil.nom} ({pnj.name})" : pnj.name;
        }

        void OngletAller()
        {
            var j = Joueur.Actuel;
            GUILayout.Label(j ? $"John : ({j.transform.position.x:0}, {j.transform.position.y:0}, {j.transform.position.z:0})" : "Pas de joueur dans la scène.");
            if (GUILayout.Button("Au point visé (là où regarde la caméra)")) AuPointVise();
            GUILayout.BeginHorizontal();
            GUILayout.Label("Chercher", GUILayout.Width(60f));
            recherche = GUILayout.TextField(recherche);
            if (GUILayout.Button("Relire", GUILayout.Width(60f))) RelireLieux();
            GUILayout.EndHorizontal();
            string groupe = null;
            foreach (var (g, nom, cible) in lieux)
            {
                if (!cible) continue;
                if (recherche.Length > 0 && nom.IndexOf(recherche, System.StringComparison.CurrentCultureIgnoreCase) < 0) continue;
                if (g != groupe) { groupe = g; GUILayout.Label($"— {g} —"); }
                if (GUILayout.Button(nom)) AllerA(cible, nom);
            }
        }

        void AuPointVise()
        {
            var mains = Mains;
            var camera = mains ? mains.CameraJoueur : Camera.main ? Camera.main.transform : null;
            if (!camera) { dernier = "Pas de caméra."; return; }
            if (Physics.Raycast(camera.position, camera.forward, out var impact, 2000f, ~0, QueryTriggerInteraction.Ignore))
                Teleporter(impact.point + impact.normal * 0.3f, camera.forward, "au point visé");
            else dernier = "Rien de visé (le ciel ?).";
        }

        // Juste devant ce qu'on vise (2,5 m, sur le sol), tourné vers lui.
        void AllerA(Transform cible, string nom)
        {
            Vector3 devant = cible.position + cible.forward * 2.5f;
            // un lot : sur son trottoir ; un véhicule : à côté, côté conducteur
            if (cible.name.StartsWith("Lot")) devant = QuartierResidentiel.Trottoir(cible);
            else if (cible.GetComponent<Vehicule>()) devant = cible.position - cible.right * 2.5f;
            devant = QuartierResidentiel.AuSol(devant, cible.position.y);
            Vector3 regard = cible.position - devant;
            Teleporter(devant, regard, nom);
        }

        void Teleporter(Vector3 ou, Vector3 regard, string nom)
        {
            var j = Joueur.Actuel;
            var mains = Mains;
            if (!j) { dernier = "Pas de joueur."; return; }
            if (mains && (mains.Vehicule || mains.Monture)) { dernier = "Descends d'abord du véhicule ou du cheval."; return; }
            regard.y = 0f;
            var controleur = j.GetComponent<CharacterController>();
            if (controleur) controleur.enabled = false;
            j.transform.SetPositionAndRotation(ou + Vector3.up * 0.1f, regard.sqrMagnitude > 0.01f ? Quaternion.LookRotation(regard) : j.transform.rotation);
            if (controleur) controleur.enabled = true;
            Marquer($"Téléporté : {nom}");
        }

        // ───── Missions ─────

        void OngletMissions()
        {
            GUILayout.Label($"Dette : {(Dette.Existe ? $"{Dette.Montant(Dette.Restant)} $ restants, {Dette.Montant(Dette.ResteCetteSemaine)} $ cette semaine{(Dette.Rachetee ? " (rachetée par les Fox)" : "")}" : "aucune dans cette scène")}");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Payer l'échéance")) { Argent.Ajouter(Dette.ResteCetteSemaine); Dette.PayerEcheance(); Marquer("Échéance payée."); }
            if (GUILayout.Button("Tout rembourser")) { Argent.Ajouter(Dette.Restant); Dette.ToutRembourser(); Marquer("Dette remboursée."); }
            GUILayout.EndHorizontal();

            // les Hill : les saisies (2026-11-29 : dès la 2e échéance manquée de suite, ils viennent prendre la bête la plus chère)
            GUILayout.Label($"Hill : échéances manquées de suite {Dette.ManquesDeSuite} ; saisies en attente {VolsDesHill.SaisiesDemandees}"
                            + (VolsDesHill.Instance && VolsDesHill.Instance.EnCours ? $" ; en cours : {VolsDesHill.Instance.Etat}" : ""));
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Semaine suivante sans payer")) { Dette.EssaiSemaineSuivanteSansPayer(); Marquer("Dette : semaine suivante, échéance manquée."); }
            GUI.enabled = VolsDesHill.Instance && !VolsDesHill.Instance.EnCours;
            if (GUILayout.Button("Saisie maintenant")) { string refus = VolsDesHill.Instance.EssaiSaisie(); Marquer(refus == null ? "Hill : saisie lancée." : $"Hill : saisie refusée ({refus})."); }
            if (GUILayout.Button("Vol maintenant")) { string refus = VolsDesHill.Instance.EssaiLancer(); Marquer(refus == null ? "Hill : vol lancé." : $"Hill : vol refusé ({refus})."); }
            GUI.enabled = true;
            GUILayout.EndHorizontal();

            // les Reed : leur ramener la voiture (VolReed, refaite simple le 2026-11-29)
            GUILayout.Space(6f);
            var reed = FindAnyObjectByType<VolReed>();
            GUILayout.Label($"Contrat des Reed : {ContratReed.EtatActuel}{(ContratReed.EnCours ? $", services {ContratReed.Faits}/3, jour limite {ContratReed.JourLimite}" : "")}"
                            + (ContratsDesClans.EnCoursChez != Clan.Aucun ? $" — contrat en cours chez : {ContratsDesClans.EnCoursChez}" : ""));
            if (reed) GUILayout.Label($"La voiture : {reed.EssaiResume}");
            GUILayout.BeginHorizontal();
            GUI.enabled = ContratReed.PeutAccepter;
            if (GUILayout.Button("Le chef confie le contrat")) { ContratReed.Accepter(); Marquer("Reed : contrat accepté."); }
            GUI.enabled = ContratReed.EnCours;
            if (GUILayout.Button("Annuler (Reed)")) { ContratReed.Annuler(); Marquer("Reed : contrat annulé."); }
            GUI.enabled = true;
            var chef = VolReed.Chef;
            if (chef && GUILayout.Button("Aller au chef")) AllerA(chef, "le chef des Reed");
            GUILayout.EndHorizontal();
            if (ContratReed.EnCours)
            {
                GUILayout.BeginHorizontal();
                foreach (ServiceReed s in System.Enum.GetValues(typeof(ServiceReed)))
                {
                    GUI.enabled = !ContratReed.Fait(s);
                    if (GUILayout.Button($"{s} : fait")) { ContratReed.EssaiFaire(s); Marquer($"Reed : service {s} fait."); }
                }
                GUI.enabled = true;
                GUILayout.EndHorizontal();
                // les livraisons : y aller
                GUILayout.BeginHorizontal();
                if (ContratReed.DepartArmes && GUILayout.Button("Aux caisses")) AllerA(ContratReed.DepartArmes, "les caisses d'armes");
                if (ContratReed.ZoneArmes && GUILayout.Button("À l'acheteur")) AllerA(ContratReed.ZoneArmes, "la zone de l'acheteur");
                if (ContratReed.DepartPieces && GUILayout.Button("Aux pièces")) AllerA(ContratReed.DepartPieces, "les pièces de la casse");
                if (ContratReed.ZonePieces && GUILayout.Button("Zone des pièces")) AllerA(ContratReed.ZonePieces, "la zone des pièces");
                GUILayout.EndHorizontal();
                if (reed)
                {
                    GUILayout.BeginHorizontal();
                    if (VolReed.Voiture && GUILayout.Button("Aller à la voiture")) { reed.EssaiAllerALaVoiture(); Marquer("Reed : à côté de la voiture."); }
                    if (GUILayout.Button("Garer devant le chef")) { reed.EssaiGarerDevantChef(); Marquer("Reed : voiture garée devant le chef."); }
                    GUILayout.EndHorizontal();
                }
            }
            if (reed && GUILayout.Button("Tout recommencer (Reed)")) { reed.EssaiRecommencer(); Marquer("Reed : tout recommencé."); }

            GUILayout.Space(6f);
            GUILayout.Label($"Contrat des Fox : {ContratFox.EtatActuel}{(ContratFox.EnCours ? $", services {ContratFox.ServicesFaits}/{ContratFox.ServicesDus}{(ContratFox.Donnes ? "" : ", pas encore donnés")}, jour limite {ContratFox.JourLimite}" : "")}");
            GUILayout.BeginHorizontal();
            GUI.enabled = ContratFox.PeutRacheter;
            if (GUILayout.Button("Le patron accepte le contrat")) { ContratFox.Racheter(); Marquer("Fox : contrat accepté."); }
            GUI.enabled = ContratFox.PeutDonner;
            if (GUILayout.Button("La secrétaire donne les services")) { ContratFox.DonnerServices(); Marquer("Services donnés."); }
            GUI.enabled = ContratFox.EnCours;
            if (GUILayout.Button("Annuler (Fox)")) { ContratFox.Annuler(); Marquer("Fox : contrat annulé."); }
            GUI.enabled = true;
            GUILayout.EndHorizontal();
            if (!ContratFox.EnCours || !ContratFox.Donnes) return;

            Mission("Faire payer des habitants", GenreServiceFox.Habitant, ContratFox.MaisonsDebiteurs);
            Mission("Livrer des œufs", GenreServiceFox.Oeufs, ContratFox.MaisonsOeufs);
            var dem = new List<int>();
            if (ContratFox.DemenagementDepart >= 0) dem.Add(ContratFox.DemenagementDepart);
            if (ContratFox.DemenagementArrivee >= 0) dem.Add(ContratFox.DemenagementArrivee);
            Mission("Déménagement (départ, arrivée)", GenreServiceFox.Demenagement, dem);

            GUILayout.Space(4f);
            // l'étape finale
            GUILayout.Label("Voir la secrétaire pour les missions : " + (ContratFox.VoirSecretaireAffiche ? "À FAIRE (objectif affiché)"
                : !ContratFox.ArgentARemettre ? "pas d'argent des habitants porté"
                : $"pas encore (reste {ContratFox.ServicesRestants} service(s))"));
            GUILayout.Label($"Argent des habitants porté pour les Fox : {Dette.Montant(ContratFox.ArgentPorte)} $");
            GUILayout.BeginHorizontal();
            GUI.enabled = ContratFox.ArgentARemettre;
            if (GUILayout.Button("Remettre l'argent au patron")) { ContratFox.RemettreArgent(); Marquer("Argent remis au patron."); }
            GUI.enabled = true;
            var bureau = ContratFox.LieuDuBureau();
            if (bureau && GUILayout.Button("Aller à la secrétaire")) AllerA(bureau, "la secrétaire des Fox");
            GUILayout.EndHorizontal();
        }

        void Mission(string nom, GenreServiceFox genre, IReadOnlyList<int> maisons)
        {
            GUILayout.Space(4f);
            int restants = ContratFox.RestantsDe(genre);
            GUILayout.Label($"{nom} : {(restants > 0 ? $"{restants} à faire" : "fait")}");
            GUILayout.BeginHorizontal();
            GUI.enabled = restants > 0;
            if (GUILayout.Button("Une de faite", GUILayout.Width(110f)))
            {
                // faire payer : un vrai habitant paie (l'argent est porté pour les Fox, comme dans son dialogue) ; les autres : le service compte
                if (genre == GenreServiceFox.Habitant && ContratFox.EssaiFairePayerUn()) Marquer($"{nom} : un habitant a payé (argent porté).");
                else { ContratFox.ServiceReussi(genre); Marquer($"{nom} : une de faite."); }
            }
            GUI.enabled = true;
            foreach (int m in maisons)
            {
                var lot = QuartierResidentiel.Lot(m);
                if (lot && GUILayout.Button($"Maison {m}")) AllerA(lot, $"maison {m}");
            }
            GUILayout.EndHorizontal();
        }

        // ───── Partie ─────

        void OngletPartie()
        {
            GUILayout.Label($"Argent : {Argent.Solde} $");
            GUILayout.BeginHorizontal();
            foreach (int somme in new[] { 100, 1000, 10000 })
                if (GUILayout.Button($"+{somme} $")) { Argent.Ajouter(somme); Marquer($"+{somme} $"); }
            GUILayout.EndHorizontal();

            var temps = FindAnyObjectByType<Temps>();
            GUILayout.Space(6f);
            if (!temps) { GUILayout.Label("Pas d'horloge dans cette scène."); return; }
            GUILayout.Label($"Jour {temps.Jour}, {Temps.FormatHeure(temps.Heure)}");
            GUILayout.BeginHorizontal();
            GUILayout.Label($"Heure : {heureVoulue:0.0} h", GUILayout.Width(90f));
            heureVoulue = GUILayout.HorizontalSlider(heureVoulue, 0f, 23.9f);
            if (GUILayout.Button("Régler", GUILayout.Width(60f))) { temps.Restaurer(temps.Jour, heureVoulue); Marquer($"Heure réglée : {heureVoulue:0.0} h"); }
            GUILayout.EndHorizontal();
            if (GUILayout.Button("Jour suivant (comme une nuit au lit)")) { temps.Dormir(); Marquer("Jour suivant."); }
        }

        // Une action a changé la partie : la sauvegarde est refusée jusqu'à la fin du Play.
        void Marquer(string quoi)
        {
            if (!Utilise) Debug.Log("Ranch : debug [F8] utilisé : la sauvegarde est bloquée jusqu'à la fin du Play.");
            Utilise = true;
            dernier = quoi;
            Debug.Log($"Ranch : debug [F8] : {quoi}");
        }
    }
}
#endif
