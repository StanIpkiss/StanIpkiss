using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // LA FENÊTRE DE DEBUG des PNJ et de la circulation (2026-11-16, Benjamin : « crée-moi une fenêtre de debug où tu regroupes tout ce qui
    // me permet de debug, une fenêtre explicite »). « Ranch > Debug PNJ et circulation ». Quatre parties, chacune dit à quoi elle sert :
    //  1. ESSAI « un PNJ prend sa voiture » : TOUT LANCER, son étape en direct, Voir, la caméra qui le suit ;
    //  2. HABITANTS : ce que fait chacun, ses besoins, Voir / Suivre ;
    //  3. CE QUI SE DESSINE dans la vue Scene : voies, bandes d'arrêt, places, accès, itinéraires, activités au-dessus des têtes ;
    //  4. PRÉPARER LA CARTE : les menus à lancer (hors Play), dans l'ordre, et les journaux de mesure à ouvrir.
    // (Fichier et classe gardent leur ancien nom, FenetreReseauRoutier : Unity a déjà ignoré un nouveau fichier une fois.)
    public class FenetreReseauRoutier : EditorWindow
    {
        static bool voies = true, places = true, acces = true, stops = true, activites = true;
        static float portee = 250f;
        static bool suivre = true;
        static bool ouvertEssai = true, ouvertHabitants = true, ouvertDessins = true, ouvertPreparer = true;
        Vector2 defil;

        [OutilRanch("Ranch/Debug PNJ et circulation", false, 0)]
        [OutilRanch("Ranch/PNJ/Circulation : voir le réseau routier")]
        [OutilRanch("Ranch/Circulation : fenêtre de l'essai et du réseau routier")]
        static void Ouvrir() => GetWindow<FenetreReseauRoutier>("Debug PNJ");

        // ───── L'essai « un PNJ prend sa voiture » (EssaiConduite, ConducteurPnj) ─────
        const string MenuAuto = "Ranch/Circulation : essai PNJ en voiture à chaque Play";
        static bool Auto => EditorPrefs.GetBool(Ranch.EssaiConduite.CleAuto, false);

        [OutilRanch(MenuAuto, Coche = nameof(Auto))]
        static void BasculerAuto()
        {
            bool oui = !EditorPrefs.GetBool(Ranch.EssaiConduite.CleAuto, false);
            EditorPrefs.SetBool(Ranch.EssaiConduite.CleAuto, oui);
        }

        static bool CocheAuto()
        {
            Menu.SetChecked(MenuAuto, EditorPrefs.GetBool(Ranch.EssaiConduite.CleAuto, false));
            return true;
        }

        // UN bouton qui lance tout : hors Play, il lance le Play et le JEU lance l'essai au démarrage (EssaiConduite.AuDemarrage : une
        // fois) ; en Play, tout de suite. John est amené à côté de la voiture ; la caméra du jeu suit le PNJ.
        [OutilRanch("Ranch/Circulation : TOUT LANCER (PNJ en voiture)")]
        static void LancerEssai()
        {
            if (!Application.isPlaying)
            {
                EditorPrefs.SetBool(Ranch.EssaiConduite.CleUneFois, true);
                Debug.Log("Circulation : Play lancé ; l'essai « PNJ en voiture » démarre avec la partie.");
                EditorApplication.EnterPlaymode();
                return;
            }
            var c = Ranch.EssaiConduite.Lancer();
            if (c) Selection.activeGameObject = c.gameObject;
        }

        // Les essais de la CIRCULATION (2026-11-16, Benjamin : « une vraie circulation avec priorité à droite ; ajoute d'autres
        // automobilistes ; fais des tests ») : hors Play, le Play démarre et le jeu lance l'essai (EssaiConduite.AuDemarrage, CleMode).
        [OutilRanch("Ranch/Circulation : TOUT LANCER la circulation (8 automobilistes)")]
        static void LancerCirculation() => LancerMode("circulation", () => Ranch.EssaiConduite.LancerCirculation(8));

        [OutilRanch("Ranch/Circulation : TOUT LANCER un habitant qui prend sa voiture")]
        static void LancerHabitant() => LancerMode("habitant", Ranch.EssaiConduite.LancerHabitant);

        [OutilRanch("Ranch/Circulation : TOUT LANCER l'essai du carrefour (priorité à droite)")]
        static void LancerCarrefour() => LancerMode("carrefour", Ranch.EssaiConduite.LancerCarrefour);

        // L'essai « le commerçant ferme et rentre dormir » (2026-11-17, Benjamin : « le commerçant et le promeneur ne doivent plus
        // disparaître ») : hors Play, le Play démarre et le jeu lance l'essai (EssaiCommercantHabitant.CleUneFois) ; en Play, tout de suite.
        // L'heure est mise 10 min avant sa fermeture, John devant le comptoir, la caméra le suit ; il ferme, part à pied et se couche chez lui.
        [OutilRanch("Ranch/PNJ/TOUT LANCER : le commerçant ferme et rentre dormir")]
        static void LancerCommercant()
        {
            if (!Application.isPlaying)
            {
                Ranch.EssaiCommercantHabitant.DemanderAuProchainPlay();   // (la demande ne vaut que 2 minutes)
                Debug.Log("Essai commerçant : Play lancé ; l'essai « le commerçant ferme et rentre dormir » démarre avec la partie.");
                EditorApplication.EnterPlaymode();
                return;
            }
            Ranch.EssaiCommercantHabitant.Lancer();
        }

        static void LancerMode(string mode, System.Action enPlay)
        {
            if (!Application.isPlaying)
            {
                EditorPrefs.SetBool(Ranch.EssaiConduite.CleUneFois, true);
                EditorPrefs.SetString(Ranch.EssaiConduite.CleMode, mode);
                Debug.Log($"Circulation : Play lancé ; l'essai « {mode} » démarre avec la partie.");
                EditorApplication.EnterPlaymode();
                return;
            }
            enPlay();
        }

        // la vue Scene suit le PNJ conducteur (le premier qui n'est pas fini)
        void Update()
        {
            if (!Application.isPlaying || !suivre) return;
            var vue = SceneView.lastActiveSceneView;
            if (!vue) return;
            foreach (var c in Object.FindObjectsByType<ConducteurPnj>(FindObjectsSortMode.InstanceID))
            {
                if (c.EtapeEnCours == ConducteurPnj.Etape.DansBoutique || c.EtapeEnCours == ConducteurPnj.Etape.Echec) continue;
                vue.pivot = Vector3.Lerp(vue.pivot, c.transform.position + Vector3.up, 0.15f);
                vue.Repaint();
                break;
            }
        }

        void OnEnable() => SceneView.duringSceneGui += Dessiner;
        void OnDisable() => SceneView.duringSceneGui -= Dessiner;
        void OnInspectorUpdate() { if (Application.isPlaying) Repaint(); }

        static GUIStyle explication;
        static void Explique(string texte)
        {
            if (explication == null) explication = new GUIStyle(EditorStyles.wordWrappedMiniLabel) { richText = true };
            EditorGUILayout.LabelField(texte, explication);
        }

        static bool Partie(bool ouvert, string titre)
        {
            EditorGUILayout.Space(6f);
            var r = EditorGUILayout.GetControlRect(false, 22f);
            EditorGUI.DrawRect(r, new Color(0.22f, 0.3f, 0.4f, 0.55f));
            return EditorGUI.Foldout(r, ouvert, "  " + titre, true, new GUIStyle(EditorStyles.foldout) { fontStyle = FontStyle.Bold, fontSize = 13 });
        }

        void OnGUI()
        {
            defil = EditorGUILayout.BeginScrollView(defil);
            EditorGUILayout.HelpBox(Application.isPlaying
                ? "En Play. Les boutons « Voir » amènent John à côté du PNJ ; « Suivre » met la caméra du jeu derrière lui."
                : "Hors Play. « TOUT LANCER » démarre le Play et l'essai. Les menus de préparation (partie 4) se lancent hors Play, dans CartePrincipale.", MessageType.None);

            // ── 1. L'essai ──
            ouvertEssai = Partie(ouvertEssai, "1. Essai : un PNJ prend sa voiture");
            if (ouvertEssai)
            {
                Explique("Un pick-up garé près de John et un PNJ à côté : il va à la portière, s'assoit, conduit (voie de droite, flèches, bandes d'arrêt), se gare sur un vrai parking, descend et entre dans une boutique. Chaque étape va aussi dans la console (« Circulation (PNJ en voiture) »).");
                var gros = new GUIStyle(GUI.skin.button) { fontSize = 14, fontStyle = FontStyle.Bold };
                if (GUILayout.Button(Application.isPlaying ? "TOUT LANCER (relancer remplace l'essai en cours)" : "TOUT LANCER (démarre le Play)", gros, GUILayout.Height(40f)))
                    LancerEssai();
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("Circulation : 8 automobilistes", GUILayout.Height(28f))) LancerCirculation();
                    if (GUILayout.Button("Carrefour : priorité à droite", GUILayout.Height(28f))) LancerCarrefour();
                }
                bool auto = EditorPrefs.GetBool(Ranch.EssaiConduite.CleAuto, false);
                bool nouveau = EditorGUILayout.ToggleLeft("Le lancer tout seul à chaque Play de CartePrincipale", auto);
                if (nouveau != auto) EditorPrefs.SetBool(Ranch.EssaiConduite.CleAuto, nouveau);
                suivre = EditorGUILayout.ToggleLeft("La vue Scene suit le conducteur", suivre);
                CaseCamera();
                if (Application.isPlaying)
                {
                    var conducteurs = Object.FindObjectsByType<ConducteurPnj>(FindObjectsSortMode.InstanceID);
                    if (conducteurs.Length == 0) Explique("<i>Aucun essai en cours.</i>");
                    foreach (var c in conducteurs)
                    {
                        using (new EditorGUILayout.HorizontalScope(EditorStyles.helpBox))
                        {
                            using (new EditorGUILayout.VerticalScope())
                            {
                                var style = new GUIStyle(EditorStyles.boldLabel);
                                if (c.EtapeEnCours == ConducteurPnj.Etape.Echec) style.normal.textColor = new Color(1f, 0.45f, 0.4f);
                                EditorGUILayout.LabelField($"Étape : {NomEtape(c.EtapeEnCours)}", style);
                                EditorGUILayout.LabelField(c.Detail ?? "", EditorStyles.wordWrappedLabel);
                                var pilote = c.vehicule ? c.vehicule.GetComponent<PiloteVehicule>() : null;
                                if (pilote && pilote.Actif)
                                    EditorGUILayout.LabelField($"Au volant : {c.vehicule.Vitesse * 3.6f:0} km/h, {pilote.Etat}, écart à sa voie {pilote.EcartVoie:+0.0;-0.0} m"
                                                               + (string.IsNullOrEmpty(pilote.Obstacle) ? "" : $", obstacle « {pilote.Obstacle} »"), EditorStyles.wordWrappedMiniLabel);
                            }
                            using (new EditorGUILayout.VerticalScope(GUILayout.Width(60f)))
                            {
                                if (GUILayout.Button("Voir")) { Ranch.EssaiConduite.Voir(c); Selectionner(c.gameObject); }
                                if (GUILayout.Button("Suivre")) CameraSuiviPnj.Suivre(c);
                            }
                        }
                    }
                }
            }

            // ── 2. Les habitants ──
            ouvertHabitants = Partie(ouvertHabitants, "2. Habitants (leur cerveau)");
            if (ouvertHabitants)
            {
                Explique("Ce que fait chaque habitant et pourquoi : son action, où, jusqu'à quelle heure, et ses besoins (0 = urgent, 100 = comblé). Le détail de chaque choix est dans le journal (partie 4).");
                // l'essai du commerçant : il ferme sa boutique, rentre à pied chez lui et s'y couche, sans jamais disparaître
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    Explique("<b>Essai : le commerçant ferme et rentre dormir.</b> L'heure est mise 10 min avant sa fermeture, John devant le comptoir, la caméra le suit. Journal : Logs/Tests/commercant_habitant.txt.");
                    var grosEssai = new GUIStyle(GUI.skin.button) { fontSize = 13, fontStyle = FontStyle.Bold };
                    if (GUILayout.Button(Application.isPlaying ? "TOUT LANCER : le commerçant (relancer remplace l'essai)" : "TOUT LANCER : le commerçant (démarre le Play)", grosEssai, GUILayout.Height(32f)))
                        LancerCommercant();
                    var essai = Application.isPlaying ? Ranch.EssaiCommercantHabitant.EnCours : null;
                    if (essai)
                    {
                        var style = new GUIStyle(EditorStyles.boldLabel) { wordWrap = true };
                        if (essai.Disparu) style.normal.textColor = new Color(1f, 0.45f, 0.4f);
                        else if (essai.Reussi) style.normal.textColor = new Color(0.45f, 0.85f, 0.45f);
                        EditorGUILayout.LabelField($"Étape : {essai.Etape}", style);
                        EditorGUILayout.LabelField(essai.Detail, EditorStyles.wordWrappedMiniLabel);
                        if (essai.Cerveau)
                            using (new EditorGUILayout.HorizontalScope())
                            {
                                if (GUILayout.Button("Voir")) { AmenerJohn(essai.Cerveau.transform); Selectionner(essai.Cerveau.gameObject); }
                                if (GUILayout.Button("Suivre")) CameraSuiviPnj.Suivre(essai.Cerveau.transform);
                                if (GUILayout.Button("Journal")) Ouvrir("Logs/Tests/commercant_habitant.txt");
                            }
                    }
                }
                if (!Application.isPlaying) Explique("<i>En Play seulement.</i>");
                else
                {
                    var cerveaux = Object.FindObjectsByType<CerveauPnj>(FindObjectsSortMode.InstanceID);
                    if (cerveaux.Length == 0) Explique("<i>Aucun habitant à cerveau dans la scène (partie 4 : « Poser les habitants »).</i>");
                    foreach (var c in cerveaux)
                        using (new EditorGUILayout.HorizontalScope(EditorStyles.helpBox))
                        {
                            using (new EditorGUILayout.VerticalScope())
                            {
                                EditorGUILayout.LabelField($"{c.name} : {c.Activite}", EditorStyles.boldLabel);
                                string fin = c.FinAction >= 0f ? $" jusqu'à {Temps.FormatHeure(c.FinAction % 24f)}" : "";
                                // un commerçant au travail : ce qu'il fait dans sa boutique (sa routine)
                                var routine = c.GetComponent<RoutineCommercant>();
                                string boutique = routine && routine.EnService ? $" — dans la boutique : {routine.Activite}" : "";
                                EditorGUILayout.LabelField($"{c.ActionEnCours} @ {c.LieuEnCours}{fin}{boutique}", EditorStyles.wordWrappedMiniLabel);
                                using (new EditorGUILayout.HorizontalScope())
                                    foreach (Besoin b in System.Enum.GetValues(typeof(Besoin)))
                                        EditorGUI.ProgressBar(EditorGUILayout.GetControlRect(false, 16f), c.Niveau(b) / 100f, $"{b} {c.Niveau(b):0}");
                            }
                            using (new EditorGUILayout.VerticalScope(GUILayout.Width(60f)))
                            {
                                if (GUILayout.Button("Voir")) { AmenerJohn(c.transform); Selectionner(c.gameObject); }
                                if (GUILayout.Button("Suivre")) CameraSuiviPnj.Suivre(c.transform);
                            }
                        }
                }
            }

            // ── 3. Ce qui se dessine dans la vue Scene ──
            ouvertDessins = Partie(ouvertDessins, "3. Ce qui se dessine dans la vue Scene");
            if (ouvertDessins)
            {
                EditorGUI.BeginChangeCheck();
                voies = EditorGUILayout.ToggleLeft(new GUIContent("Voies : bleu = voie de droite (tout droit, à droite), pointillé clair = voie de gauche (pour tourner à gauche) ; gris = axe ; cercle jaune = carrefour"), voies, EditorStyles.wordWrappedLabel);
                stops = EditorGUILayout.ToggleLeft("Bandes d'arrêt (rouge) : où l'avant de la voiture s'arrête", stops, EditorStyles.wordWrappedLabel);
                places = EditorGUILayout.ToggleLeft("Places de parking : cyan = parking, orange = allée d'une maison (le trait = l'avant de la voiture)", places, EditorStyles.wordWrappedLabel);
                acces = EditorGUILayout.ToggleLeft("Accès des places (pointillé blanc : d'où la voiture entre)", acces, EditorStyles.wordWrappedLabel);
                activites = EditorGUILayout.ToggleLeft("En Play : l'activité au-dessus de chaque habitant ; l'itinéraire des voitures (violet) et le point visé", activites, EditorStyles.wordWrappedLabel);
                portee = EditorGUILayout.Slider("Autour de la caméra (m)", portee, 50f, 1500f);
                if (EditorGUI.EndChangeCheck()) SceneView.RepaintAll();
                var r = ReseauRoutier.Charge;
                if (r)
                {
                    int parking = 0, allee = 0, bandes = 0;
                    foreach (var p in r.places) if (p.genre == ReseauRoutier.GenrePlace.Allee) allee++; else parking++;
                    foreach (var t in r.troncons) bandes += (t.stopA ? 1 : 0) + (t.stopB ? 1 : 0);
                    Explique($"Réseau : {r.noeuds.Count} carrefours et bouts de route, {r.troncons.Count} tronçons, {bandes} bandes d'arrêt, {parking} places de parking, {allee} allées.");
                }
                else Explique("<b>Pas encore de réseau routier</b> : partie 4, « Générer le réseau routier ».");
            }

            // ── 4. Préparer la carte ──
            ouvertPreparer = Partie(ouvertPreparer, "4. Préparer la carte (hors Play, CartePrincipale) et journaux");
            if (ouvertPreparer)
            {
                Explique("À relancer quand la carte change. Chacun écrit ce qu'il a fait dans la console ; penser à Ctrl+S.");
                using (new EditorGUI.DisabledScope(Application.isPlaying))
                {
                    Bouton("Générer le réseau routier", "voies, bandes d'arrêt, places de parking (refait à chaque fois, rien dans la scène)", ConstructeurScene.GenererReseauRoutier);
                    Bouton("Routes : ajouter les collisions", "les pieds et les roues se posent sur la route et le trottoir", ConstructeurScene.AjouterCollisionsRoutes);
                    Bouton("Poser les habitants et leurs lieux", "4 habitants, leurs maisons, le diner, les bancs (une fois)", PoserHabitants.Poser);
                    Bouton("Ouvrir les maisons des habitants", "porte, pièce, lit, table, fauteuil, passage d'entrée", ConstructeurScene.OuvrirMaisonsHabitants);
                    Bouton("Commerçant et promeneur : habitants", "un cerveau, une vraie maison ouverte, le travail au comptoir aux mêmes heures : ils ne disparaissent plus (une fois)", ConstructeurScene.CommercantEtPromeneurHabitants);
                    Bouton("Refaire le lieu du diner", "ses places dans la salle", PoserHabitants.RefaireDiner);
                    Bouton("Donner un personnage aux habitants sans fiche", "une fiche tirée au hasard pour chacun", PoserHabitants.DonnerDesPersonnages);
                }
                EditorGUILayout.Space(4f);
                Explique("Les journaux de mesure (écrits pendant le Play) :");
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("Journal de conduite")) Ouvrir("Logs/Tests/conduite_pnj.txt");
                    if (GUILayout.Button("Journal des habitants")) Ouvrir("Logs/Tests/cerveau_pnj.txt");
                }
            }
            EditorGUILayout.EndScrollView();
        }

        static void CaseCamera()
        {
            using (new EditorGUI.DisabledScope(!Application.isPlaying))
            {
                bool camera = Application.isPlaying && CameraSuiviPnj.Active;
                bool voulu = EditorGUILayout.ToggleLeft("Caméra du jeu qui suit le PNJ (décocher : la vue de John revient)", camera);
                if (voulu == camera) return;
                if (!voulu) { CameraSuiviPnj.Arreter(); return; }
                ConducteurPnj cible = null;
                foreach (var c in Object.FindObjectsByType<ConducteurPnj>(FindObjectsSortMode.InstanceID)) { cible = c; if (c.EtapeEnCours != ConducteurPnj.Etape.DansBoutique) break; }
                if (cible) CameraSuiviPnj.Suivre(cible);
                else Debug.LogWarning("Debug PNJ : pas de PNJ conducteur à suivre (TOUT LANCER d'abord, ou « Suivre » sur un habitant).");
            }
        }

        static string NomEtape(ConducteurPnj.Etape e) => e switch
        {
            ConducteurPnj.Etape.VersPortiere => "marche vers la portière",
            ConducteurPnj.Etape.Ouvre => "ouvre la portière",
            ConducteurPnj.Etape.Monte => "s'assoit au volant",
            ConducteurPnj.Etape.Roule => "conduit",
            ConducteurPnj.Etape.Descend => "descend",
            ConducteurPnj.Etape.VersBoutique => "marche vers la boutique",
            ConducteurPnj.Etape.DansBoutique => "dans la boutique (fini)",
            ConducteurPnj.Etape.Echec => "ÉCHEC",
            _ => e.ToString(),
        };

        static void Bouton(string titre, string quoi, System.Action action)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button(titre, GUILayout.Width(250f))) action();
                EditorGUILayout.LabelField(quoi, EditorStyles.wordWrappedMiniLabel);
            }
        }

        static void Ouvrir(string chemin)
        {
            if (System.IO.File.Exists(chemin)) EditorUtility.OpenWithDefaultApp(System.IO.Path.GetFullPath(chemin));
            else Debug.LogWarning($"Debug PNJ : {chemin} n'existe pas encore (il s'écrit pendant le Play).");
        }

        static void Selectionner(GameObject g)
        {
            Selection.activeGameObject = g;
            if (SceneView.lastActiveSceneView) SceneView.lastActiveSceneView.FrameSelected();
        }

        // John à côté de ce PNJ, face à lui
        static void AmenerJohn(Transform pnj)
        {
            var joueur = Object.FindAnyObjectByType<Joueur>();
            if (joueur) Ranch.EssaiConduite.AmenerJoueur(joueur, pnj.position - pnj.forward * 3f + pnj.right * 1.5f, pnj.position);
        }

        static void Dessiner(SceneView vue)
        {
            var r = ReseauRoutier.Charge;
            if (!r || !vue.camera) return;
            Vector3 camera = vue.camera.transform.position;
            bool Pres(Vector3 p) => Vector3.ProjectOnPlane(p - camera, Vector3.up).sqrMagnitude < portee * portee;
            var haut = Vector3.up * 0.3f;

            for (int i = 0; voies && i < r.troncons.Count; i++)
            {
                var t = r.troncons[i];
                if (!Pres(t.axe[0]) && !Pres(t.axe[t.axe.Count - 1]) && !Pres(t.axe[t.axe.Count / 2])) continue;
                Handles.color = new Color(0.6f, 0.6f, 0.6f, 0.8f);
                for (int k = 0; k + 1 < t.axe.Count; k++) Handles.DrawLine(t.axe[k] + haut, t.axe[k + 1] + haut);
                if (!voies) continue;
                if (r.DeuxVoies(t))
                    foreach (bool versB in new[] { true, false })
                    {
                        // la voie de gauche (pour tourner à gauche), en pointillé clair
                        Handles.color = new Color(0.55f, 0.8f, 1f, 0.8f);
                        for (float s = 0f; s + 4f <= t.longueur; s += 4f)
                            Handles.DrawDottedLine(r.SurVoie(i, versB, s, r.DecalageGauche(t)) + haut, r.SurVoie(i, versB, s + 4f, r.DecalageGauche(t)) + haut, 3f);
                    }
                foreach (bool versB in new[] { true, false })
                {
                    var voie = r.VoieDroite(i, versB);
                    Handles.color = versB ? new Color(0.25f, 0.55f, 1f) : new Color(0.15f, 0.35f, 0.85f);
                    for (int k = 0; k + 1 < voie.Count; k++)
                    {
                        Handles.DrawLine(voie[k] + haut, voie[k + 1] + haut, 2f);
                        if (k % 3 == 1)
                        {
                            Vector3 d = (voie[k + 1] - voie[k]).normalized, g = new Vector3(-d.z, 0f, d.x);
                            Vector3 bout = voie[k + 1] + haut;
                            Handles.DrawLine(bout, bout - d * 1.2f + g * 0.6f, 2f);
                            Handles.DrawLine(bout, bout - d * 1.2f - g * 0.6f, 2f);
                        }
                    }
                }
            }
            Handles.color = Color.yellow;
            if (voies) foreach (var n in r.noeuds) if (Pres(n.position)) Handles.DrawWireDisc(n.position + haut, Vector3.up, 2f);

            // les bandes d'arrêt : un trait rouge en travers de la voie de droite, là où s'arrête l'avant de la voiture
            if (stops)
                for (int i = 0; i < r.troncons.Count; i++)
                {
                    var t = r.troncons[i];
                    foreach (bool versB in new[] { true, false })
                    {
                        if (!(versB ? t.stopB : t.stopA)) continue;
                        float s = versB ? t.longueur - t.retraitB : t.retraitA;
                        Vector3 centre = r.SurVoie(i, versB, s, r.Decalage(t) * 0.5f + r.DecalageGauche(t) * 0.5f);
                        if (!Pres(centre)) continue;
                        r.SurAxe(i, s, out var d);
                        if (!versB) d = -d;
                        Vector3 cote = new Vector3(d.z, 0f, -d.x);
                        Vector3 a0 = r.SurVoie(i, versB, s, 0.3f), a1 = r.SurVoie(i, versB, s, t.demiChaussee);
                        Handles.color = new Color(1f, 0.2f, 0.15f);
                        Handles.DrawLine(a0 + haut, a1 + haut, 4f);
                    }
                }

            // les habitants : leur activité au-dessus de la tête
            if (activites && Application.isPlaying)
                foreach (var c in Object.FindObjectsByType<CerveauPnj>(FindObjectsSortMode.None))
                    if (Pres(c.transform.position))
                        Handles.Label(c.transform.position + Vector3.up * 2.2f, $"{c.name} : {c.Activite}", EditorStyles.whiteBoldLabel);

            // les voitures conduites par un PNJ : leur itinéraire (violet) et le point visé
            if (Application.isPlaying && activites)
                foreach (var pilote in Object.FindObjectsByType<PiloteVehicule>(FindObjectsSortMode.None))
                {
                    if (!pilote.Actif || pilote.Points.Count < 2) continue;
                    Handles.color = new Color(0.85f, 0.2f, 1f);
                    for (int k = 0; k + 1 < pilote.Points.Count; k++) Handles.DrawLine(pilote.Points[k] + haut * 2f, pilote.Points[k + 1] + haut * 2f, 3f);
                    Handles.DrawWireDisc(pilote.Vise + haut * 2f, Vector3.up, 0.6f);
                    Handles.DrawLine(pilote.transform.position + Vector3.up, pilote.Vise + haut * 2f);
                }

            if (!places) return;
            foreach (var p in r.places)
            {
                if (!Pres(p.position)) continue;
                Handles.color = p.genre == ReseauRoutier.GenrePlace.Rue ? Color.green : p.genre == ReseauRoutier.GenrePlace.Parking ? Color.cyan : new Color(1f, 0.6f, 0.1f);
                var rot = p.Rotation;
                Vector3 c = p.position + haut, x = rot * Vector3.right * 1.05f, z = rot * Vector3.forward * 2.5f;
                Handles.DrawPolyLine(c - x - z, c + x - z, c + x + z, c - x + z, c - x - z);
                Handles.DrawLine(c, c + z * 1.2f, 3f);
                if (acces)
                {
                    Handles.color = Color.white;
                    Handles.DrawDottedLine(c, p.acces + haut, 3f);
                }
            }
        }
    }
}
