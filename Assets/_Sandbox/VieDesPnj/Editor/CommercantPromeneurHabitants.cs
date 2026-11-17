using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // LE COMMERÇANT ET LE PROMENEUR DEVIENNENT DES HABITANTS (2026-11-17, Benjamin : « le commerçant et le promeneur ne doivent plus
    // disparaître » ; Docs/Pnj.md : un PNJ ne disparaît jamais, chaque action se fait en vrai, visible, maisons ouvertes). Sur la scène
    // ouverte (la carte principale, ou le tutoriel qui en est une copie), hors Play :
    //  - LE COMMERÇANT (RoutineCommercant) reçoit un cerveau (CerveauPnj) et :
    //      · son LIEU DE TRAVAIL : un LieuActif privé « Travail : <boutique> » (sa place : le comptoir ; le passage d'entrée : PorteDehors →
    //        PorteDedans), avec l'action « Travailler », un HORAIRE À TENIR de heureDescente à heureCoucher de sa routine (ses heures
    //        réglées, recopiées) ; ce qu'il fait dans la boutique pendant ce temps reste à RoutineCommercant (ouvrir, s'occuper, fermer) ;
    //      · sa MAISON : les boutiques de Beckwood n'ont pas d'étage aménagé (Carte/CommercesOuverts.cs : « les étages restent pleins »),
    //        donc la maison LIBRE du quartier résidentiel la plus proche de sa porte, ouverte et meublée (OuvrirMaison, comme les
    //        habitants) ; il y va à pied (ou avec sa voiture si on lui en donne une : « Donner une voiture à chaque habitant ») ;
    //  - LE PROMENEUR (FlanerPnj) reçoit un cerveau et la maison libre la plus proche de lui ; sa promenade (FlanerPnj) est coupée : flâner
    //    est une action de son cerveau (rayon recopié) ; ses heures du soir (heureRentree → heureSortie) deviennent le créneau « Dormir »
    //    de sa maison.
    // Ses réglages sont gardés (apparence, fiche, nom, dialogue, témoin, horaires de la routine) : on ne fait qu'AJOUTER. Copie de la
    // scène d'abord (SauvegardeAvant, sujet « pnj-habitants ») : refus si elle échoue. Tout passe par Undo (Ctrl+Z défait tout) ; la scène
    // est marquée modifiée, PAS enregistrée (Ctrl+S). Relançable : un PNJ qui a déjà son cerveau, son travail et sa maison n'est pas
    // touché ; un lieu de travail déjà posé est repris (jamais en double).
    public static partial class ConstructeurScene
    {
        const string SujetPnjHabitants = "pnj-habitants";
        const string RacineLieuxAPart = "Vie des PNJ (commerçant et promeneur)";

        // Le commerçant et le promeneur deviennent des habitants : un cerveau, une vraie maison ouverte (et pour le commerçant, son
        // travail au comptoir aux mêmes heures). Ils ne disparaissent plus.
        [OutilRanch("Ranch/PNJ/Commerçant et promeneur : en faire des habitants")]
        public static void CommercantEtPromeneurHabitants()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError("PNJ : sortir du mode Play d'abord."); return; }
            var scene = EditorSceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(scene.path)) { Debug.LogError("PNJ : la scène ouverte n'est pas enregistrée (pas de fichier à copier) : rien n'est touché."); return; }

            // 1. ce qu'il y a à faire (rien n'est touché)
            var commercants = new List<RoutineCommercant>();
            foreach (var r in Object.FindObjectsByType<RoutineCommercant>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID))
                if (r.gameObject.scene == scene && CommercantACompleter(r)) commercants.Add(r);
            var promeneurs = new List<FlanerPnj>();
            foreach (var f in Object.FindObjectsByType<FlanerPnj>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID))
                if (f.gameObject.scene == scene && PromeneurACompleter(f)) promeneurs.Add(f);
            if (commercants.Count == 0 && promeneurs.Count == 0)
            {
                Debug.Log($"PNJ : rien à faire dans « {scene.name} » : pas de commerçant ni de promeneur sans cerveau (déjà des habitants, ou absents).");
                return;
            }
            if (QuartierResidentiel.Lots().Count == 0) { Debug.LogError("PNJ : pas de quartier résidentiel dans la scène (pas de maison où les loger) : rien n'est touché."); return; }
            // En batch (pas de dialogue) : une scène pas enregistrée n'est pas touchée, la copie ne la contiendrait pas (2026-11-17, relecture).
            if (scene.isDirty && Application.isBatchMode)
            {
                Debug.LogWarning("PNJ : la scène a des changements pas enregistrés et on est en batch (pas de confirmation possible) : rien n'est touché.");
                return;
            }
            if (scene.isDirty && !EditorUtility.DisplayDialog("Commerçant et promeneur : en faire des habitants",
                    "La scène a des changements pas enregistrés : la copie de sécurité est le fichier enregistré, elle ne les contiendra pas.\n\n"
                    + "Continuer quand même ? (Ctrl+Z défait tout ce que fait cet outil.)", "Continuer", "Annuler"))
                return;

            // 2. la copie de la scène, sinon rien
            string copie = SauvegardeAvant.Faire(SujetPnjHabitants, scene.path);
            if (copie == null) { Debug.LogError($"PNJ : copie de « {scene.path} » impossible : rien n'est touché."); return; }

            // 3. les habitants
            Undo.IncrementCurrentGroup();
            int groupe = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Commerçant et promeneur : en faire des habitants");
            var lieux = DossierDesLieux();
            var pris = LotsDejaHabites();
            var faits = new List<string>();
            foreach (var r in commercants) faits.Add(FaireCommercantHabitant(r, lieux, pris));
            foreach (var f in promeneurs) faits.Add(FairePromeneurHabitant(f, lieux, pris));
            Undo.CollapseUndoOperations(groupe);

            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log($"PNJ : en faire des habitants ({scene.name}) :\n - {string.Join("\n - ", faits)}\nCopie de la scène d'avant : {copie}. "
                      + "Ctrl+Z défait tout ; Ctrl+S pour garder. Essai : « TOUT LANCER : le commerçant ferme et rentre dormir ».");
        }

        static bool CommercantACompleter(RoutineCommercant r)
        {
            var c = r.GetComponent<CerveauPnj>();
            return !c || !c.Travail || !c.Maison;
        }

        static bool PromeneurACompleter(FlanerPnj f)
        {
            var c = f.GetComponent<CerveauPnj>();
            return !c || !c.Maison || f.enabled;
        }

        static string FaireCommercantHabitant(RoutineCommercant r, Transform lieux, HashSet<Transform> pris)
        {
            var go = r.gameObject;
            var commerce = r.Commerce;
            var piece = commerce ? commerce.Find("PieceRdc") : null;
            var comptoir = piece ? piece.Find("PlaceCommercant") : null;
            var dehors = piece ? piece.Find("PorteDehors") : null;
            var dedans = piece ? piece.Find("PorteDedans") : null;
            if (!comptoir) return $"{go.name} : sa boutique ({(commerce ? commerce.name : "aucune")}) n'a pas de pièce aménagée : PAS FAIT";

            var faits = new List<string>();
            var cerveau = go.GetComponent<CerveauPnj>();
            if (!cerveau) { cerveau = Undo.AddComponent<CerveauPnj>(go); faits.Add("cerveau"); }
            var sc = new SerializedObject(cerveau);

            // son lieu de travail (repris s'il existe déjà : un lieu dont « Travailler » a pour place ce comptoir)
            var travail = sc.FindProperty("travail");
            if (!travail.objectReferenceValue)
            {
                LieuActif lieu = null;
                foreach (var l in Object.FindObjectsByType<LieuActif>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    if (l.gameObject.scene == go.scene && l.PlaceDe("Travailler") == comptoir) { lieu = l; break; }
                if (lieu) faits.Add($"son lieu de travail déjà posé (« {lieu.name} »)");
                else
                {
                    var porteur = new GameObject($"Travail : {commerce.name}");
                    Undo.RegisterCreatedObjectUndo(porteur, "Lieu de travail");
                    porteur.transform.SetParent(lieux, false);
                    var repere = dehors ? dehors : comptoir;
                    porteur.transform.SetPositionAndRotation(repere.position, repere.rotation);
                    lieu = porteur.AddComponent<LieuActif>();
                    // ses heures : celles de sa routine (de son arrivée au comptoir à son départ), un horaire à tenir
                    lieu.Configurer(commerce.name, true, new List<Transform> { comptoir },
                        new OffreAction
                        {
                            nom = "Travailler", compagnie = 4f, place = comptoir, obligatoire = true,
                            creneaux = new[] { new Vector2(r.HeureDebut, r.HeureFin) }, bonusCreneau = 0f,
                        });
                    if (dehors && dedans) lieu.DefinirEntree(new List<Transform> { dehors, dedans });
                    faits.Add($"travail « Travailler » au comptoir de {Temps.FormatHeure(r.HeureDebut)} à {Temps.FormatHeure(r.HeureFin)}");
                }
                travail.objectReferenceValue = lieu;
            }

            // sa maison : la maison libre la plus proche de sa porte
            var maison = sc.FindProperty("maison");
            if (!maison.objectReferenceValue)
            {
                Vector3 depuis = dehors ? dehors.position : comptoir.position;
                var lieuMaison = NouvelleMaisonHabitant(go.name, depuis, lieux, pris, out string quoi);
                if (lieuMaison) maison.objectReferenceValue = lieuMaison;
                faits.Add(quoi);
            }
            sc.ApplyModifiedProperties();
            return $"{go.name} : {(faits.Count > 0 ? string.Join(", ", faits) : "rien à faire")}";
        }

        static string FairePromeneurHabitant(FlanerPnj f, Transform lieux, HashSet<Transform> pris)
        {
            var go = f.gameObject;
            var faits = new List<string>();
            var cerveau = go.GetComponent<CerveauPnj>();
            bool nouveau = !cerveau;
            if (nouveau) { cerveau = Undo.AddComponent<CerveauPnj>(go); faits.Add("cerveau"); }
            var sc = new SerializedObject(cerveau);
            // sa promenade : le même rayon (son réglage)
            if (nouveau) sc.FindProperty("rayonFlaner").floatValue = f.RayonPromenade;

            var maison = sc.FindProperty("maison");
            if (!maison.objectReferenceValue)
            {
                var lieuMaison = NouvelleMaisonHabitant(go.name, go.transform.position, lieux, pris, out string quoi);
                faits.Add(quoi);
                if (lieuMaison)
                {
                    maison.objectReferenceValue = lieuMaison;
                    // ses heures du soir (son réglage) : le créneau « Dormir » de sa maison
                    var sl = new SerializedObject(lieuMaison);
                    var actions = sl.FindProperty("actions");
                    for (int i = 0; i < actions.arraySize; i++)
                    {
                        var a = actions.GetArrayElementAtIndex(i);
                        if (a.FindPropertyRelative("nom").stringValue != "Dormir") continue;
                        var creneaux = a.FindPropertyRelative("creneaux");
                        creneaux.arraySize = 1;
                        creneaux.GetArrayElementAtIndex(0).vector2Value = new Vector2(f.HeureRentree, f.HeureSortie);
                        faits.Add($"« Dormir » de {Temps.FormatHeure(f.HeureRentree)} à {Temps.FormatHeure(f.HeureSortie)} (ses heures du soir)");
                    }
                    sl.ApplyModifiedProperties();
                }
            }
            sc.ApplyModifiedProperties();

            // sa promenade à part est coupée (le cerveau décide, flâner compris) ; le composant reste, désactivé (ses réglages gardés)
            if (f.enabled)
            {
                var sf = new SerializedObject(f);
                sf.FindProperty("m_Enabled").boolValue = false;
                sf.ApplyModifiedProperties();
                faits.Add("sa promenade à part coupée (FlanerPnj désactivé)");
            }
            return $"{go.name} : {string.Join(", ", faits)}";
        }

        // Une maison libre (la plus proche de « depuis »), ouverte et meublée, avec son lieu « Chez lui ». Null : aucune maison libre.
        static LieuActif NouvelleMaisonHabitant(string qui, Vector3 depuis, Transform lieux, HashSet<Transform> pris, out string quoi)
        {
            Transform lot = null;
            float meilleur = float.MaxValue;
            foreach (var l in QuartierResidentiel.Lots())
            {
                if (pris.Contains(l) || !AUneMaison(l)) continue;
                float d = Vector3.ProjectOnPlane(QuartierResidentiel.DevantPorte(l) - depuis, Vector3.up).magnitude;
                if (d < meilleur) { meilleur = d; lot = l; }
            }
            if (!lot) { quoi = "AUCUNE MAISON LIBRE dans le quartier résidentiel : pas de maison (il ne pourra pas dormir chez lui)"; return null; }

            var porteur = new GameObject($"Maison de {qui} ({lot.name})");
            Undo.RegisterCreatedObjectUndo(porteur, "Maison d'un habitant");
            porteur.transform.SetParent(lieux, false);
            porteur.transform.SetPositionAndRotation(QuartierResidentiel.DevantPorte(lot), Quaternion.LookRotation(-lot.forward));
            var lieu = porteur.AddComponent<LieuActif>();
            OuvrirMaison(lot, lieu, out bool ouverte);
            pris.Add(lot);

            // le temps de marche jusqu'à sa porte (1,3 × la distance à vol d'oiseau, 1,4 m/s : l'estimation du cerveau), en heures du jeu
            var reglages = ReglagesRanch.Charges;
            float minutesParJour = reglages ? reglages.minutesParJour : 15f;
            float secondes = meilleur * 1.3f / 1.4f;
            float heuresDuJeu = secondes / (minutesParJour * 60f / 24f);
            quoi = $"maison {lot.name} {(ouverte ? "ouverte et meublée" : "déjà ouverte")}, à {meilleur:0} m (≈ {secondes:0} s de marche = {heuresDuJeu:0.0} h du jeu)";
            if (heuresDuJeu > 1f) Debug.LogWarning($"PNJ : la maison de {qui} est à {meilleur:0} m : {heuresDuJeu:0.0} h du jeu de marche (1 h = {minutesParJour * 60f / 24f:0} s). "
                                                   + "Le matin, il arrivera en retard ; une voiture (« Donner une voiture à chaque habitant ») raccourcit le trajet.");
            return lieu;
        }

        static bool AUneMaison(Transform lot)
        {
            foreach (Transform enfant in lot)
                if (enfant.Find("Porche") && (enfant.Find("Murs") || enfant.Find("Interieur"))) return true;
            return false;
        }

        // Les lots dont la maison est déjà celle d'un habitant (un cerveau qui a sa maison).
        static HashSet<Transform> LotsDejaHabites()
        {
            var pris = new HashSet<Transform>();
            foreach (var c in Object.FindObjectsByType<CerveauPnj>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!c.Maison) continue;
                var lot = LotLePlusProche(c.Maison.transform.position);
                if (lot) pris.Add(lot);
            }
            return pris;
        }

        // Où ranger les nouveaux lieux : « Vie des PNJ/Lieux » s'il existe (posé par « Poser les habitants »), sinon un groupe à part
        // (créer « Vie des PNJ » empêcherait « Poser les habitants » de poser ses habitants).
        static Transform DossierDesLieux()
        {
            var vie = GameObject.Find("Vie des PNJ");
            if (!vie) vie = GameObject.Find(RacineLieuxAPart);
            if (!vie)
            {
                vie = new GameObject(RacineLieuxAPart);
                Undo.RegisterCreatedObjectUndo(vie, RacineLieuxAPart);
            }
            var lieux = vie.transform.Find("Lieux");
            if (!lieux)
            {
                lieux = new GameObject("Lieux").transform;
                Undo.RegisterCreatedObjectUndo(lieux.gameObject, "Lieux");
                Undo.SetTransformParent(lieux, vie.transform, "Lieux");
            }
            return lieux;
        }
    }
}
