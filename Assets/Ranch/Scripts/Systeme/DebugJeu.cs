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
        // (2026-12-08, Benjamin : « dans l'autre carte, des parties de debug où je peux sauvegarder ce que j'ai fait en debug ») : sur la
        // carte de debug (ScenesRanch.CarteDebug, copie de la carte principale), le debug ne bloque pas la sauvegarde ; partout ailleurs, si.
        public static bool BloqueLaSauvegarde => Utilise && !ScenesRanch.EstCarteDebug;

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
        int sousOnglet;
        string recherche = "";
        Vector2 defilement;
        Rect fenetre = new Rect(20f, 20f, 780f, 720f);
        // les sections repliables (▾ ouverte, ▸ fermée) : ce qui sert souvent est ouvert, le détail fermé
        bool voirEtapes = true, voirPermis = true, voirMissions = true, voirQui, voirDetail, voirTerrains, voirVehicules;
        readonly List<(string groupe, string nom, Transform cible)> lieux = new List<(string, string, Transform)>();
        string dernier = "";
        float heureVoulue = 8f;
        CursorLockMode verrouAvant;
        bool curseurAvant;

        // (2026-11-29, Benjamin : « ajoute une catégorie et mets le commerce dedans ») : « Commerces » (l'essai de l'achat d'un commerce et le racket)
        // (2026-11-30) « Arme » : l'essai du pistolet
        // (2026-12-01) « Clans » : le moteur des clans (chaque jour, chaque clan tire s'il t'attaque)
        // (2026-12-02, Benjamin : « dans le debug je dois pouvoir spawn n'importe quel véhicule ») « Véhicules »
        // (2026-12-02) « Viande » : le prototype du marché de la viande des Hill (MarcheViande)
        // (2026-12-07) « Progression » : l'essai de chaque étape (EssaiProgression)
        // (2026-12-08, Benjamin : « beaucoup trop de boutons, c'est vraiment pas lisible, réorganise tout » ; « enlève rien ») : 11 onglets
        // devenus 5. VENDRE (les étapes de la progression, les permis, les missions d'œufs et de bêtes ; le détail replié), PARTIE (argent,
        // heure, terrains, véhicules), ALLER, CLANS, et les essais plus anciens rangés dans AUTRES ESSAIS (un second rang d'onglets).
        static readonly string[] Onglets = { "Vendre", "Partie", "Aller", "Clans", "Autres essais" };
        // (même jour, Benjamin : « supprime l'onglet viande et boucle » : retirés du menu ; MarcheViande et BoucleClans restent dans le jeu)
        static readonly string[] AutresEssais = { "Dette et contrats", "Commerces", "Arme" };
        public const int OngletProgression = 0;   // (le TOUT LANCER de la progression ouvre « Vendre »)

        // Ouvre la fenêtre sur cet onglet (le TOUT LANCER de la progression).
        public static void OuvrirSur(int onglet)
        {
            var d = FindAnyObjectByType<DebugJeu>();
            if (!d) return;
            d.onglet = Mathf.Clamp(onglet, 0, Onglets.Length - 1);
            // plus grande : les lignes de la progression sont longues
            d.fenetre.width = Mathf.Max(d.fenetre.width, Mathf.Min(860f, Screen.width - 40f));
            d.fenetre.height = Mathf.Max(d.fenetre.height, Mathf.Min(820f, Screen.height - 40f));
            if (!d.ouvert) d.Basculer();
        }
        // Les lieux nommés de la carte (s'ils existent dans la scène).
        static readonly string[] NomsLieux = { "HILL NATIONAL BANK", "REED FEED & SUPPLY", "GENERAL STORE", "STOCKMAN DINER" };

        Mains Mains => Joueur.Actuel ? Joueur.Actuel.GetComponent<Mains>() : null;

        void Update()
        {
            var clavier = Keyboard.current;
            if (clavier != null && clavier[Touche].wasPressedThisFrame) Basculer();
        }

        // La fenêtre est dessinée par un composant à part, allumé seulement quand elle est ouverte (un OnGUI permanent est appelé plusieurs
        // fois par image même sans rien dessiner) ; la lecture de [F8] reste dans Update.
        DessinIMGUI dessin;

        void Awake() => dessin = DessinIMGUI.Poser(gameObject, DessinerFenetre);

        void Basculer()
        {
            ouvert = !ouvert;
            if (dessin) dessin.enabled = ouvert;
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

        void DessinerFenetre()
        {
            if (!ouvert) return;
            var avant = GUI.skin;
            GUI.skin = StyleDebug.Skin;
            fenetre.width = Mathf.Min(fenetre.width, Screen.width - 20f);
            fenetre.height = Mathf.Min(fenetre.height, Screen.height - 20f);
            fenetre = GUILayout.Window(84211, fenetre, Dessiner, GUIContent.none, StyleDebug.Skin.window);
            GUI.skin = avant;
        }

        void Dessiner(int id)
        {
            GUI.skin = StyleDebug.Skin;
            // l'en-tête : le titre, la sauvegarde bloquée, fermer (on déplace la fenêtre en la tirant par là)
            GUILayout.BeginHorizontal();
            GUILayout.Label("Debug", StyleDebug.Titre);
            if (BloqueLaSauvegarde) GUILayout.Label("SAUVEGARDE BLOQUÉE JUSQU'À LA FIN DU PLAY", StyleDebug.Badge);
            else if (ScenesRanch.EstCarteDebug) GUILayout.Label("CARTE DE DEBUG : [F5] SAUVE TOUT", StyleDebug.Vert);
            GUILayout.FlexibleSpace();
            GUILayout.Label("[F8]", StyleDebug.Doux, GUILayout.ExpandWidth(false));
            bool fermer = GUILayout.Button("×", StyleDebug.Fermer);
            GUILayout.EndHorizontal();
            GUILayout.Space(6f);

            onglet = GUILayout.Toolbar(onglet, Onglets, StyleDebug.Onglet);
            if (onglet == 4) sousOnglet = GUILayout.Toolbar(Mathf.Clamp(sousOnglet, 0, AutresEssais.Length - 1), AutresEssais, StyleDebug.SousOnglet);
            GUILayout.Space(6f);
            defilement = GUILayout.BeginScrollView(defilement);
            if (onglet == 0) OngletVendre();
            else if (onglet == 1) OngletPartie();
            else if (onglet == 2) OngletAller();
            else if (onglet == 3) OngletClans();
            else if (sousOnglet == 0) OngletMissions();
            else if (sousOnglet == 1) EssaiAchatCommerce.DessinerOnglet();
            else EssaiArme.DessinerOnglet();
            GUILayout.EndScrollView();
            if (!string.IsNullOrEmpty(dernier)) GUILayout.Label(dernier, StyleDebug.Doux);
            GUI.DragWindow(new Rect(0f, 0f, 10000f, 44f));
            if (fermer) Basculer();
        }

        // ───── Outils de dessin communs ─────

        // Une section : son titre (un clic la replie : « − » ouverte, « + » fermée), puis son contenu dans une carte.
        static void Section(string titre, ref bool ouverte, System.Action contenu)
        {
            if (GUILayout.Button($"{(ouverte ? "−" : "+")}    {titre}", StyleDebug.Section)) ouverte = !ouverte;
            if (!ouverte) return;
            GUILayout.BeginVertical(StyleDebug.CarteStyle);
            contenu();
            GUILayout.EndVertical();
        }

        // Une ligne verte (ouvert, obtenu) ou rouge (fermé, manque).
        public static void Ligne(string texte, bool bon) => GUILayout.Label(texte, bon ? StyleDebug.Vert : StyleDebug.Rouge);

        // Une précision en plus petit, plus pâle (ce qu'un permis débloque, « aucune offre »…).
        public static void Note(string texte) => GUILayout.Label(texte, StyleDebug.Doux);

        // Un petit titre à l'intérieur d'une section (ŒUFS, BÊTES…).
        public static void SousTitre(string texte)
        {
            GUILayout.Space(4f);
            GUILayout.Label($"<b>{texte}</b>");
        }

        // ───── Vendre ─────

        void OngletVendre()
        {
            if (!Joueur.Actuel) { GUILayout.Label("Pas de joueur dans la scène."); return; }
            float renommee = Renommee.ValeurDe(null);
            // la ligne de l'état : renommée (son palier), argent
            GUILayout.BeginHorizontal(StyleDebug.CarteStyle);
            GUILayout.Label($"<b>Renommée {renommee:0}</b>  ({Renommee.NomPalier(Renommee.PalierDe(renommee))}, missions du paquet {Renommee.Paquet(null)})        <b>{Argent.Solde} $</b>");
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("−10", GUILayout.Width(50f))) PoserRenommee(renommee - 10f);
            if (GUILayout.Button("+10", GUILayout.Width(50f))) PoserRenommee(renommee + 10f);
            GUILayout.EndHorizontal();

            Section("ÉTAPES DE LA PROGRESSION", ref voirEtapes, EssaiProgression.DessinerEtapes);
            Section("PERMIS", ref voirPermis, BureauDuComte.DessinerPermis);
            Section("MISSIONS", ref voirMissions, () =>
            {
                CommandesOeufs.DessinerMissions();
                GUILayout.Space(10f);
                CommandesBetes.DessinerMissions();
                GUILayout.Space(10f);
                CommandesChevaux.DessinerMissions();
                GUILayout.Space(10f);
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Remplir mes paniers d'œufs")) EssaiProgression.RemplirPaniers();
                if (GUILayout.Button("Me donner les bêtes des commandes acceptées")) EssaiProgression.DonnerBetes();
                GUILayout.EndHorizontal();
            });
            Section("QUI T'ACHÈTE, ET POURQUOI PAS ENCORE", ref voirQui, EssaiProgression.DessinerOuvertures);
            Section("DÉTAIL DES CLIENTS (lieux, distances, enclos)", ref voirDetail, () =>
            {
                CommandesOeufs.DessinerClients();
                GUILayout.Space(10f);
                CommandesBetes.DessinerClients();
            });
        }

        // La renommée posée (le plafond ignoré, comme l'essai de la progression).
        void PoserRenommee(float valeur)
        {
            var ren = Renommee.De(Joueur.Actuel);
            if (!ren) { dernier = "Pas de renommée sur le joueur."; return; }
            ren.Poser(valeur);
            Marquer($"Renommée : {Renommee.ValeurDe(null):0}");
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
            // (2026-12-02, Benjamin : « ajoute tous les terrains vendables pour que je puisse me déplacer ») : devant leur pancarte ; achetés :
            // devant leur maison
            foreach (var t in TerrainAVendre.Tous)
            {
                if (!t) continue;
                string taille = $"{t.taille.x:0} × {t.taille.y:0} m";
                if (t.Achete && t.Maison) lieux.Add(("Terrains à vendre", $"{t.nomTerrain} ({taille}, acheté : sa maison)", t.Maison.transform));
                else lieux.Add(("Terrains à vendre", $"{t.nomTerrain} ({taille}{(t.Achete ? ", acheté" : "")})", t.transform));
            }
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
                if (g != groupe) { groupe = g; DebugJeu.SousTitre(g.ToUpperInvariant()); }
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

        bool voirArgent = true, voirHeure = true;

        void OngletPartie()
        {
            Section($"ARGENT : {Argent.Solde} $", ref voirArgent, () =>
            {
                GUILayout.BeginHorizontal();
                foreach (int somme in new[] { 100, 1000, 10000, 100000 })
                    if (GUILayout.Button($"+{somme} $")) { Argent.Ajouter(somme); Marquer($"+{somme} $"); }
                GUILayout.EndHorizontal();
            });

            var temps = FindAnyObjectByType<Temps>();
            Section(temps ? $"HEURE : jour {temps.Jour}, {Temps.FormatHeure(temps.Heure)}" : "HEURE", ref voirHeure, () =>
            {
                if (!temps) { GUILayout.Label("Pas d'horloge dans cette scène."); return; }
                GUILayout.BeginHorizontal();
                GUILayout.Label($"{heureVoulue:0.0} h", GUILayout.Width(60f));
                heureVoulue = GUILayout.HorizontalSlider(heureVoulue, 0f, 23.9f, GUILayout.ExpandWidth(true));
                if (GUILayout.Button("Régler", GUILayout.Width(80f))) { temps.Restaurer(temps.Jour, heureVoulue); Marquer($"Heure réglée : {heureVoulue:0.0} h"); }
                GUILayout.EndHorizontal();
                if (GUILayout.Button("Jour suivant (comme une nuit au lit)")) { temps.Dormir(); Marquer("Jour suivant."); }
            });

            Section("VÉHICULES (en faire apparaître un devant John)", ref voirVehicules, OngletVehicules);

            // (2026-12-02, Benjamin : « débloquer un terrain, celui que je veux, plus rapidement ») : chaque terrain de l'agence des Fox,
            // acheté d'un clic sans payer (sa maison est livrée comme à l'agence), et y aller.
            Section("TERRAINS DE L'AGENCE DES FOX", ref voirTerrains, () =>
            {
                foreach (var t in TerrainAVendre.Tous)
                {
                    if (!t) continue;
                    GUILayout.BeginHorizontal();
                    if (t.Achete) Ligne($"{t.nomTerrain} ({t.taille.x:0} × {t.taille.y:0} m) : à toi", true);
                    else GUILayout.Label($"{t.nomTerrain} ({t.taille.x:0} × {t.taille.y:0} m)");
                    if (!t.Achete && GUILayout.Button("Débloquer", GUILayout.Width(100f)))
                    {
                        t.Acheter();
                        ProprietesJoueur.Invalider();
                        RelireLieux();
                        Marquer($"Terrain débloqué : {t.nomTerrain}");
                    }
                    if (GUILayout.Button("Y aller", GUILayout.Width(80f)))
                        AllerA(t.Achete && t.Maison ? t.Maison.transform : t.transform, t.nomTerrain);
                    GUILayout.EndHorizontal();
                }
            });
        }

        // LE MOTEUR DES CLANS (2026-12-01) : pour chaque clan, ce qu'il pense de toi, sa chance de t'attaquer aujourd'hui et pourquoi, l'heure
        // de son tirage, ce qui s'est passé ; régler son respect, tirer ou attaquer tout de suite.
        void OngletClans()
        {
            // (2026-12-03) la patrouille des Hill devant le commerce qui rachète les œufs (PatrouillesClans)
            var patrouilles = PatrouillesClans.Instance;
            if (patrouilles)
            {
                GUILayout.Label($"VOITURES DES HILL EN VILLE : {patrouilles.Etat}   ·   {(patrouilles.Heure ? "c'est leur heure" : "pas leur heure")}"
                                + (PatrouilleClan.JoueurTranquille ? "   ·   tu es tranquille (racketté ou échappé : pas de racket pour l'instant)" : ""));
                for (int k = 0; k < patrouilles.Voitures.Count; k++)
                {
                    var p = patrouilles.Voitures[k];
                    GUILayout.BeginHorizontal();
                    if (!p) GUILayout.Label($"     voiture {k + 1} : pas en ville");
                    else
                    {
                        GUILayout.Label($"     voiture {k + 1} : {p.EtapeEnCours}, vers {(p.Commerce ? ProfilPnj.NomDe(p.Commerce) : "?")}{(p.Bloquee != null ? $", BLOQUÉE par {p.Bloquee}" : "")} ; paniers pris {p.PaniersPris}, œufs {p.OeufsPris}");
                        if (p.Voiture && GUILayout.Button("Y aller", GUILayout.Width(70f))) AllerA(p.Voiture.transform, $"la voiture des Hill {k + 1}");
                    }
                    GUILayout.EndHorizontal();
                }
                for (int k = 0; k < patrouilles.Groupes.Count; k++)
                {
                    var g = patrouilles.Groupes[k];
                    GUILayout.BeginHorizontal();
                    if (!g) GUILayout.Label($"     à pied {k + 1} : pas en ville");
                    else
                    {
                        GUILayout.Label($"     à pied {k + 1} : {g.EtapeEnCours}, vers {(g.Commerce ? ProfilPnj.NomDe(g.Commerce) : "?")} ; paniers pris {g.PaniersPris}, œufs {g.OeufsPris}");
                        var chef = g.Chef;
                        if (chef && GUILayout.Button("Y aller", GUILayout.Width(70f))) AllerA(chef.transform, $"les Hill à pied {k + 1}");
                    }
                    GUILayout.EndHorizontal();
                }
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Les Hill en ville maintenant (voitures et à pied)"))
                {
                    string refus = patrouilles.EssaiLancer();
                    Marquer(refus == null ? "les voitures des Hill arrivent" : $"pas de voiture : {refus}");
                }
                if (patrouilles.EnCours && GUILayout.Button("Les retirer")) { patrouilles.EssaiRetirer(); Marquer("voitures des Hill retirées"); }
                // (2026-12-03) la poursuite tout de suite : les Hill les plus proches font comme s'il avait refusé (monte dans un véhicule pour
                // la chasse en voiture)
                if (PatrouilleClan.JoueurTranquille && GUILayout.Button("Racket possible tout de suite")) { PatrouilleClan.OublierLimite(); Marquer("limite du racket oubliée"); }
                if (GUILayout.Button("Essai : chasse en voiture (au volant)"))
                {
                    string refus = patrouilles.EssaiChasse();
                    Marquer(refus == null ? "chasse en voiture lancée : une voiture des Hill arrive derrière toi" : $"pas de chasse : {refus}");
                }
                if (GUILayout.Button("Essai : les plus proches me poursuivent"))
                {
                    string refus = patrouilles.EssaiPoursuite();
                    Marquer(refus == null ? "poursuite lancée" : $"pas de poursuite : {refus}");
                }
                GUILayout.EndHorizontal();
                GUILayout.Space(8);
            }
            var moteur = MoteurClans.Instance;
            if (!moteur) { GUILayout.Label("Pas de moteur des clans dans cette scène (il est posé dans les scènes de la dette : la carte principale)."); return; }
            var temps = FindAnyObjectByType<Temps>();
            moteur.ActualiserChances();
            float taille = MoteurClans.Taille(out string detail);
            GUILayout.Label($"Ta taille : {taille:0.00} ({detail})   ·   Renommée : {Renommee.ValeurDe(Joueur.Actuel):0}   ·   Jour {(temps ? temps.Jour : 0)}, {(temps ? temps.HeureAffichee : "?")}");
            foreach (var e in moteur.Etats)
            {
                GUILayout.Space(6);
                float respect = Joueur.Actuel ? StatutSocial.ValeurDe(Joueur.Actuel, e.clan) : 0f;
                GUILayout.Label($"{Clans.Nom(e.clan).ToUpperInvariant()} : respect {respect:0} ; chance de t'attaquer aujourd'hui {e.chance:P0}");
                GUILayout.Label($"     pourquoi : {e.pourquoi}");
                string tirage = e.dernierTirage == (temps ? temps.Jour : -1) ? "fait aujourd'hui" : e.heureDuTirage >= 0f ? $"vers {Temps.FormatHeure(e.heureDuTirage)}" : "pas encore fixé";
                GUILayout.Label($"     tirage du jour : {tirage} ; dernière attaque : {(e.derniereAttaque < 0 ? "jamais" : $"jour {e.derniereAttaque}")}");
                GUILayout.Label($"     dernier résultat : {e.dernierResultat}");
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Respect −30")) { StatutSocial.Changer(Joueur.Actuel, e.clan, -30f); Marquer($"respect {Clans.Nom(e.clan)} −30"); }
                if (GUILayout.Button("Respect +30")) { StatutSocial.Changer(Joueur.Actuel, e.clan, 30f); Marquer($"respect {Clans.Nom(e.clan)} +30"); }
                if (GUILayout.Button("Tirer maintenant")) { moteur.Tirer(e, false); Marquer($"tirage forcé ({Clans.Nom(e.clan)})"); }
                if (GUILayout.Button("Attaque maintenant")) { moteur.Tirer(e, true); Marquer($"attaque forcée ({Clans.Nom(e.clan)})"); }
                GUILayout.EndHorizontal();
                if (e.clan == Clan.Fox)
                {
                    float h = MoteurClans.HausseFox;
                    GUILayout.BeginHorizontal();
                    GUILayout.Label(h > 0f ? $"     hausse des fournisseurs : +{h:P0} jusqu'au jour {MoteurClans.JourFinHausseFox} (compris)" : "     hausse des fournisseurs : aucune");
                    if (h > 0f && GUILayout.Button("Arrêter la hausse", GUILayout.Width(140))) { MoteurClans.ArreterHausseFox(); Marquer("hausse des Fox arrêtée"); }
                    GUILayout.EndHorizontal();
                    foreach (var c in CommerceAVendre.Tous)
                        if (c && c.Achete)
                            GUILayout.Label($"       {c.nomCommerce} : recette {c.RecetteParSemaine} $ / semaine, hausse − {c.HausseFoxParSemaine} $, caisse {(c.Caisse ? c.Caisse.Argent : 0f):0} $");
                }
            }
        }

        // ───── Véhicules ─────

        // Tous les prefabs de Prefabs/Vehicules (véhicules, remorque), lus une fois ; un clic en pose un à 8 m devant John, dans son sens.
        List<GameObject> modelesVehicules;

        void OngletVehicules()
        {
#if UNITY_EDITOR
            if (modelesVehicules == null)
            {
                modelesVehicules = new List<GameObject>();
                foreach (var guid in UnityEditor.AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Ranch/Prefabs/Vehicules" }))
                {
                    var p = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(UnityEditor.AssetDatabase.GUIDToAssetPath(guid));
                    if (p && (p.GetComponentInChildren<Vehicule>(true) || p.GetComponentInChildren<Remorque>(true))) modelesVehicules.Add(p);
                }
                modelesVehicules.Sort((a, b) => string.Compare(a.name, b.name, System.StringComparison.CurrentCultureIgnoreCase));
            }
            foreach (var modele in modelesVehicules)
                if (modele && GUILayout.Button(modele.name)) FaireApparaitre(modele);
#else
            GUILayout.Label("Seulement dans l'éditeur.");
#endif
        }

        void FaireApparaitre(GameObject modele)
        {
            var j = Joueur.Actuel;
            if (!j) { dernier = "Pas de joueur."; return; }
            var mains = Mains;
            if (mains && (mains.Vehicule || mains.Monture)) { dernier = "Descends d'abord du véhicule ou du cheval."; return; }
            Vector3 avant = j.transform.forward;
            avant.y = 0f;
            avant = avant.sqrMagnitude > 0.01f ? avant.normalized : Vector3.forward;
            // (2026-12-02 : la remorque était posée sur le toit de la maison, touché par un rayon lancé de 30 m) : sur le VRAI sol (relief,
            // route : TerrainJeu.SolOuRoute, sous les toits), à la première place libre devant John (8, 12, 16, 5 m ; puis à côté)
            var rotation = Quaternion.LookRotation(avant);
            Vector3 droite = Vector3.Cross(Vector3.up, avant);
            Vector3 ou = j.transform.position + avant * 8f;
            bool trouve = false;
            foreach (float d in new[] { 8f, 12f, 16f, 5f })
            {
                foreach (float cote in new[] { 0f, 5f, -5f })
                {
                    Vector3 p = j.transform.position + avant * d + droite * cote;
                    p.y = TerrainJeu.SolOuRoute(p, j.transform.position.y);
                    bool libre = true;
                    foreach (var c in Physics.OverlapBox(p + Vector3.up * 1.4f, new Vector3(1.4f, 1.1f, 3f), rotation, ~0, QueryTriggerInteraction.Ignore))
                        if (!(c is TerrainCollider) && !c.transform.IsChildOf(j.transform)) { libre = false; break; }
                    if (!libre) continue;
                    ou = p;
                    trouve = true;
                    break;
                }
                if (trouve) break;
            }
            if (!trouve) ou.y = TerrainJeu.SolOuRoute(ou, j.transform.position.y);
            var v = Instantiate(modele, ou + Vector3.up * 0.1f, rotation);
            v.name = modele.name;
            Marquer($"Véhicule posé : {modele.name}");
        }

        // Pour les onglets dessinés ailleurs (CommandesBetes…) : une action qui change la partie bloque aussi la sauvegarde.
        public static void MarquerUtilise(string quoi)
        {
            if (!Utilise) DireUtilise();
            Utilise = true;
            Debug.Log($"Ranch : debug [F8] : {quoi}");
        }

        static void DireUtilise() => Debug.Log(ScenesRanch.EstCarteDebug
            ? "Ranch : debug [F8] utilisé sur la carte de debug : la sauvegarde reste permise."
            : "Ranch : debug [F8] utilisé : la sauvegarde est bloquée jusqu'à la fin du Play.");

        // Une action a changé la partie : la sauvegarde est refusée jusqu'à la fin du Play (sauf sur la carte de debug).
        void Marquer(string quoi)
        {
            if (!Utilise) DireUtilise();
            Utilise = true;
            dernier = quoi;
            Debug.Log($"Ranch : debug [F8] : {quoi}");
        }
    }
}
#else
namespace Ranch
{
    // Le jeu final : pas de fenêtre de debug ; ce que les autres scripts en appellent ne fait rien.
    public static class DebugJeu
    {
        public static bool Utilise => false;
        public static bool BloqueLaSauvegarde => false;
        public const int OngletProgression = 0;
        public static void OuvrirSur(int onglet) { }
        public static void MarquerUtilise(string quoi) { }
        public static void Ligne(string texte, bool bon) => UnityEngine.GUILayout.Label(texte);
        public static void Note(string texte) => UnityEngine.GUILayout.Label(texte);
        public static void SousTitre(string texte) => UnityEngine.GUILayout.Label(texte);
    }
}
#endif
