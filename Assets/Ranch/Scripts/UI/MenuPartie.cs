using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Ranch
{
    // Le menu de partie du Bac à sable, ouvert avec [F10] : sauvegarder la partie (on lui donne un nom), voir les infos de la
    // partie en cours, et charger une partie sauvegardée. Pour chacune, il montre l'argent de départ, l'argent dépensé,
    // l'argent gagné, le temps de jeu et ce qui a été acheté (tout vient du PlaytestTracker, rangé dans la sauvegarde).
    // C'est un menu de test : simple et lisible plutôt que beau (IMGUI). Il se pose tout seul dans la scène BacASable.
    // Il sauvegarde et charge avec le composant Sauvegarde de la scène (Ranch > Migrations > « Sauvegarde dans le Bac à
    // sable ») : sans lui, le menu le dit et ne propose rien. Charger recharge la scène puis relit la partie choisie.
    // Les poules, les poulaillers, les coffres et les employés ne sont pas dans la sauvegarde du jeu (voir Docs/Systeme.md).
    public class MenuPartie : MonoBehaviour
    {
        const Key ToucheMenu = Key.F10;

        // Se pose tout seul dans le Bac à sable (sans cela, il faudrait l'ajouter à la main).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        // (et dans la carte principale depuis le 2026-11-16 : la sauvegarde de la carte principale, pour tester la tranche jouable)
        static void Abonner() => PoseAutomatique.Abonner<MenuPartie>("MenuPartie", scene => scene.name == ScenesRanch.BacASable || ScenesRanch.EstCartePrincipale(scene.name));

        enum Onglet { Partie, Sauvegarder, Charger }

        bool ouvert;
        Onglet onglet;
        string nomSaisi = "", message = "";
        int choisie = -1;
        List<Sauvegarde.ResumePartie> parties = new List<Sauvegarde.ResumePartie>();
        Vector2 defilementListe, defilementAchats;
        Sauvegarde sauvegarde;
        // Le joueur figé pendant que le menu est ouvert (rendu à la fermeture).
        readonly JoueurFigePourMenu joueurFige = new JoueurFigePourMenu();

        void Update()
        {
            var clavier = Keyboard.current;
            if (clavier == null || !clavier[ToucheMenu].wasPressedThisFrame) return;
            if (ouvert) Fermer(); else Ouvrir();
        }

        void Ouvrir()
        {
            ouvert = true;
            dessin.enabled = true;
            onglet = Onglet.Partie;
            message = "";
            nomSaisi = Langue.T("Partie") + " " + DateTime.Now.ToString("HH:mm");
            aEcraser = -1;
            confirmerEcrasement = false;
            sauvegarde = FindAnyObjectByType<Sauvegarde>();
            joueurFige.Figer(this);
        }

        void Fermer()
        {
            if (!ouvert) return;
            ouvert = false;
            dessin.enabled = false;
            joueurFige.Rendre(this);
        }

        void OnDestroy()
        {
            if (ouvert) Pause.Liberer(this);
        }

        // La sauvegarde choisie pour être écrasée (-1 : aucune), et le second clic de confirmation.
        int aEcraser = -1;
        bool confirmerEcrasement;

        void ActualiserListe()
        {
            // (la sauvegarde [F5] en premier, puis les parties nommées : Sauvegarde.Lister)
            parties = Sauvegarde.Lister(SceneManager.GetActiveScene().name);
            choisie = parties.Count > 0 ? 0 : -1;
        }

        // ───── Le dessin ─────

        // Le dessin (IMGUI) est porté par un petit composant, actif seulement quand le menu est ouvert : un OnGUI permanent est appelé
        // plusieurs fois par image même quand il ne dessine rien.
        DessinIMGUI dessin;

        void Awake() => dessin = DessinIMGUI.Poser(gameObject, DessinerMenu);

        void DessinerMenu()
        {
            if (!ouvert) return;
            // Tout est agrandi : les petits textes d'IMGUI sont difficiles à lire.
            GUI.matrix = Matrix4x4.Scale(Vector3.one * 1.4f);
            float largeur = Screen.width / 1.4f, hauteur = Screen.height / 1.4f;
            GUILayout.BeginArea(new Rect(largeur * 0.1f, hauteur * 0.06f, largeur * 0.8f, hauteur * 0.88f), GUI.skin.box);
            GUILayout.Label(Langue.T("PARTIE"));   // sans « ([F10] pour fermer) » : règle « aucun texte d'aide » (audit 2026-11-17)
            ChoixLangue.Dessiner();
            var nouvel = (Onglet)GUILayout.Toolbar((int)onglet, new[] { Langue.T("Cette partie"), Langue.T("Sauvegarder"), Langue.T("Charger") }, GUILayout.Height(30f));
            if (nouvel != onglet)
            {
                onglet = nouvel;
                message = "";
                if (onglet == Onglet.Charger || onglet == Onglet.Sauvegarder) ActualiserListe();
                aEcraser = -1;
                confirmerEcrasement = false;
            }
            GUILayout.Space(6f);
            switch (onglet)
            {
                case Onglet.Partie: OngletPartie(); break;
                case Onglet.Sauvegarder: OngletSauvegarder(); break;
                case Onglet.Charger: OngletCharger(); break;
            }
            GUILayout.EndArea();
        }

        // Les infos de la partie en cours.
        void OngletPartie()
        {
            var tracker = PlaytestTracker.Instance;
            if (!tracker)
            {
                GUILayout.Label(Langue.T("Pas de suivi de partie (le PlaytestTracker n'est pas dans cette scène)."));
                return;
            }
            DessinerStats(tracker.SessionCourante);
        }

        void OngletSauvegarder()
        {
            if (!sauvegarde)
            {
                GUILayout.Label(Langue.T("Cette scène n'a pas de composant Sauvegarde : lance « Ranch > Migrations > Sauvegarde dans le Bac à sable »."));
                return;
            }
            GUILayout.Label(Langue.T("Nom de la sauvegarde"));
            nomSaisi = GUILayout.TextField(nomSaisi, 40);
            GUILayout.Space(6f);
            if (GUILayout.Button(Langue.T("Enregistrer comme nouvelle sauvegarde"), GUILayout.Height(34f)))
            {
                string fichier = sauvegarde.SauverSous(nomSaisi);
                message = fichier != null ? $"« {nomSaisi.Trim()} » sauvegardée." : "Échec de la sauvegarde (voir la console).";
                ActualiserListe();
                aEcraser = -1;
            }
            // Écraser une sauvegarde existante : on la choisit, puis un second clic confirme (l'ancienne reste en .bak).
            if (parties.Exists(p => !p.automatique))
            {
                GUILayout.Space(8f);
                GUILayout.Label(Langue.T("Ou remplacer une sauvegarde :"));
                defilementListe = GUILayout.BeginScrollView(defilementListe, GUILayout.MaxHeight(150f));
                for (int i = 0; i < parties.Count; i++)
                {
                    var p = parties[i];
                    if (p.automatique) continue;   // la sauvegarde [F5] : écrite par [F5], pas par ce menu
                    string texte = $"{p.nom}   ({p.date})  ·  {p.argent} €";
                    if (GUILayout.Toggle(aEcraser == i, texte, GUI.skin.button, GUILayout.Height(28f)) && aEcraser != i)
                    {
                        aEcraser = i;
                        confirmerEcrasement = false;
                        // Le nom de cette sauvegarde est proposé dans le champ (le garder, ou le changer).
                        nomSaisi = p.nom;
                    }
                }
                GUILayout.EndScrollView();
                if (aEcraser >= 0 && aEcraser < parties.Count)
                {
                    var cible = parties[aEcraser];
                    string bouton = confirmerEcrasement ? $"Cliquer encore pour écraser « {cible.nom} »" : $"Écraser « {cible.nom} » avec cette partie";
                    if (GUILayout.Button(Langue.T(bouton), GUILayout.Height(34f)))
                    {
                        if (!confirmerEcrasement) confirmerEcrasement = true;
                        else
                        {
                            string nom = string.IsNullOrWhiteSpace(nomSaisi) ? cible.nom : nomSaisi;
                            string fichier = sauvegarde.SauverSous(nom, cible.fichier);
                            message = fichier != null ? $"« {cible.nom} » écrasée." : "Échec de la sauvegarde (voir la console).";
                            ActualiserListe();
                            aEcraser = -1;
                            confirmerEcrasement = false;
                        }
                    }
                }
            }
            if (message.Length > 0) GUILayout.Label(Langue.T(message));
            GUILayout.Space(10f);
            GUILayout.Label(Langue.T("Ce qui sera sauvegardé :"));
            var tracker = PlaytestTracker.Instance;
            if (tracker) DessinerStats(tracker.SessionCourante);
        }

        void OngletCharger()
        {
            if (!sauvegarde)
            {
                GUILayout.Label(Langue.T("Cette scène n'a pas de composant Sauvegarde : lance « Ranch > Migrations > Sauvegarde dans le Bac à sable »."));
                return;
            }
            if (parties.Count == 0)
            {
                GUILayout.Label(Langue.T("Aucune partie sauvegardée. Va dans l'onglet « Sauvegarder »."));
                return;
            }
            GUILayout.BeginHorizontal();

            // À gauche : la liste des parties (la plus récente en haut).
            GUILayout.BeginVertical(GUILayout.Width(280f));
            defilementListe = GUILayout.BeginScrollView(defilementListe);
            for (int i = 0; i < parties.Count; i++)
            {
                var p = parties[i];
                // le temps de jeu de la partie (2026-11-18, Benjamin : « mes parties, tu vois le temps de jeu ? »)
                string temps = p.stats != null ? $"  ·  {Formats.Duree(p.stats.dureeJeuSecondes)}" : "";
                string texte = $"{p.nom}\n{p.date}  ·  {p.argent} €{temps}";
                if (GUILayout.Toggle(choisie == i, texte, GUI.skin.button, GUILayout.Height(44f))) choisie = i;
            }
            GUILayout.EndScrollView();
            GUILayout.EndVertical();

            // À droite : ce que contient la partie choisie, et les boutons.
            GUILayout.BeginVertical();
            if (choisie >= 0 && choisie < parties.Count)
            {
                var p = parties[choisie];
                GUILayout.Label($"{p.nom}   ({p.date})");
                if (p.stats != null) DessinerStats(p.stats);
                else GUILayout.Label(Langue.T($"Argent : {p.argent} €  (cette sauvegarde n'a pas de statistiques de playtest)."));
                GUILayout.Space(6f);
                GUILayout.BeginHorizontal();
                if (GUILayout.Button(Langue.T("Charger cette partie"), GUILayout.Height(34f))) Charger(p);
                if (!p.automatique && GUILayout.Button(Langue.T("Supprimer"), GUILayout.Height(34f), GUILayout.Width(110f)))
                {
                    Sauvegarde.Supprimer(p.fichier);
                    ActualiserListe();
                }
                GUILayout.EndHorizontal();
            }
            GUILayout.EndVertical();
            GUILayout.EndHorizontal();
        }

        // Argent de départ, dépensé, gagné (par source), temps de jeu, et la liste de ce qui a été acheté.
        void DessinerStats(SessionPlaytest s)
        {
            GUILayout.Label(Langue.T($"Argent de départ : {s.argentDepart} €"));
            GUILayout.Label(Langue.T($"Argent dépensé : {s.totalDepense} €"));
            GUILayout.Label(Langue.T($"Argent gagné : {s.totalGagne} €"));
            foreach (var g in s.gainsParSource) GUILayout.Label(Langue.T($"        {g.source} : {g.montant} €"));
            GUILayout.Label(Langue.T($"Temps de jeu : {Formats.Duree(s.dureeJeuSecondes)}   (temps réel : {Formats.Duree(s.dureeReelleSecondes)})"));
            GUILayout.Space(4f);
            GUILayout.Label(Langue.T($"Achats ({s.achats.Count}) :"));
            defilementAchats = GUILayout.BeginScrollView(defilementAchats, GUILayout.MinHeight(140f));
            if (s.achats.Count == 0) GUILayout.Label(Langue.T("        rien acheté pour l'instant"));
            foreach (var a in s.achats)
                GUILayout.Label(Langue.T($"        min {a.minuteJeu:0.0}  ·  {a.quantite} × {a.nom}  ({a.prixUnitaire} €)  =  {a.total} €   ·   reste {a.argentRestant} €"));
            GUILayout.EndScrollView();
        }


        // ───── Charger : la scène est rechargée, puis la partie choisie est relue ─────

        void Charger(Sauvegarde.ResumePartie partie)
        {
            Sauvegarde.DemanderChargement(partie.fichier);
            // Le suivi reprend avec les statistiques de cette partie (le tracker reste d'une scène à l'autre).
            if (partie.stats != null && PlaytestTracker.Instance) PlaytestTracker.Instance.Restaurer(partie.stats);
            Fermer();
            string scene = SceneManager.GetActiveScene().path;
#if UNITY_EDITOR
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(scene,
                new LoadSceneParameters(LoadSceneMode.Single));
#else
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
#endif
        }
    }
}
