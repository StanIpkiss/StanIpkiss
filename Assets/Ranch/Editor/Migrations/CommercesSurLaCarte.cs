using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // LES COMMERCES ACHETABLES SUR LA CARTE PRINCIPALE (2026-12-01, Benjamin : « finir les commerces, juste le proto » ; « n'importe quel
    // bâtiment sauf une boutique occupée ; la carte est encore en proto, il n'y a aucun asset, on verra à ce moment-là »).
    // « Ranch > Migrations > Commerces achetables sur la carte (carte ouverte) » : dans la carte ouverte, prend des LOCAUX LIBRES de Beckwood
    // (les prefabs « Commerce… » à pièce au rez-de-chaussée : Carte/CommercesOuverts.cs) où aucun commerçant ne travaille, et les équipe
    // comme ceux de l'essai : un objet « Commerces achetables / <nom> » posé à la porte (son avant vers l'intérieur) avec CommerceAVendre
    // (local vide : on choisit ce qu'il devient ; pancarte « À VENDRE », caisse et PC sur le comptoir, l'agent des Fox devant la porte, la
    // place du commerçant, la porte dehors / dedans) et, chez les Hill ou les Reed (son territoire), RacketClan (leurs hommes, le pick-up,
    // l'arrivée au bout de la rue, des REPÈRES : place du chef, du gros bras, du guetteur, de la caisse, arrêt de la voiture).
    // Copie de la scène avant (Sauvegardes/Avant-commerces-carte_…) ; Ctrl+Z défait tout ; relancée, elle ne refait pas un local déjà
    // équipé. Les repères se déplacent à la main dans la scène (vue Scene).
    public static partial class ConstructeurScene
    {
        const string RacineCommercesCarte = "Commerces achetables";
        // les locaux préférés (petits, sans rôle dans le jeu), dans l'ordre ; les autres libres viennent après
        static readonly string[] LocauxPreferes = { "BARBER", "BAKERY", "ANTIQUES", "TAILOR", "BOOKS", "PAWN SHOP", "TACKLE SHOP", "CAFE", "INSURANCE" };
        // jamais : ceux qui ont un rôle (banque, shérif, mairie, l'agence des Fox, la poste, le motel…)
        static readonly string[] LocauxInterdits = { "FOX", "BANK", "SHERIFF", "CITY HALL", "POST OFFICE", "LIBRARY", "HOTEL", "MOTEL", "GAS", "CAR WASH", "REED FEED", "HARDWARE", "BUTCHER", "SADDLE", "SELLERIE" };

        [OutilRanch("Ranch/Migrations/Commerces achetables sur la carte (carte ouverte)")]
        public static void CommercesAchetablesSurLaCarte()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError("Commerces sur la carte : sortir du mode Play d'abord."); return; }
            var scene = EditorSceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(scene.path)) { Debug.LogError("Commerces sur la carte : enregistre d'abord la scène ouverte."); return; }

            // les locaux : chaque pièce de rez-de-chaussée d'un commerce de la ville
            var deja = new HashSet<Transform>();
            foreach (var c in Object.FindObjectsByType<CommerceAVendre>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var so = new SerializedObject(c);
                var poste = so.FindProperty("posteCommercant").objectReferenceValue as Transform;
                if (poste && poste.parent) deja.Add(poste.parent);   // (la pièce déjà équipée)
            }
            // (1er essai, 2026-12-01 : tous les locaux « occupés » : je comparais la RACINE de la hiérarchie, la même pour toute la ville)
            // le bâtiment de chaque commerçant : celui qu'il désigne (ou son parent, s'il désigne une partie du bâtiment)
            var occupes = new List<Transform>();
            foreach (var r in Object.FindObjectsByType<RoutineCommercant>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (r.Commerce) occupes.Add(r.Commerce);
            bool Occupe(Transform batiment) => occupes.Any(c => c == batiment || c.IsChildOf(batiment));
            var marchands = new List<Vector3>();
            foreach (var v in Object.FindObjectsByType<VendeurMenu>(FindObjectsInactive.Include, FindObjectsSortMode.None)) marchands.Add(v.transform.position);
            foreach (var a in Object.FindObjectsByType<ApparencePnj>(FindObjectsInactive.Include, FindObjectsSortMode.None)) marchands.Add(a.transform.position);

            var libres = new List<(Transform piece, Transform batiment, string nom, Clan clan)>();
            var raisons = new List<string>();
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (t.name != "PieceRdc" || !t.parent) continue;
                var batiment = t.parent;
                string nom = EnseigneDe(batiment);
                if (deja.Contains(t)) { raisons.Add($"{nom} : déjà équipé"); continue; }
                if (!t.Find("PlaceCommercant") || !t.Find("PorteDehors") || !t.Find("PorteDedans") || !t.Find("Comptoir")) continue;
                if (LocauxInterdits.Any(n => nom.ToUpperInvariant().Contains(n))) { raisons.Add($"{nom} : un rôle dans le jeu"); continue; }
                if (Occupe(batiment)) { raisons.Add($"{nom} : occupé (un commerçant y travaille)"); continue; }
                var bornes = Bornes(batiment);
                if (marchands.Any(p => bornes.Contains(p))) { raisons.Add($"{nom} : occupé (un personnage dedans)"); continue; }
                libres.Add((t, batiment, nom, ClanDuTerritoire(t.Find("PlaceCommercant").position)));
            }
            if (libres.Count == 0) { Debug.LogWarning($"Commerces sur la carte : aucun local libre dans la scène ouverte ({string.Join(" ; ", raisons)})."); return; }

            // le choix : TOUS les locaux libres, dans tous les quartiers (2026-12-02, Benjamin : « tous les locaux libres » ; avant : 2 par clan,
            // Reed puis Hill) ; le racket seulement chez les Hill et les Reed (EquiperLocal) ; les préférés d'abord (l'ordre du bilan)
            int Rang(string n) { int i = System.Array.FindIndex(LocauxPreferes, p => n.ToUpperInvariant().Contains(p)); return i < 0 ? 100 : i; }
            var choisis = libres.OrderBy(l => Rang(l.nom)).ToList();

            // la copie de sécurité, puis l'équipement
            string copie = SauvegardeAvant.Faire("commerces-carte", scene.path);
            var racine = GameObject.Find(RacineCommercesCarte);
            if (!racine) { racine = new GameObject(RacineCommercesCarte); Undo.RegisterCreatedObjectUndo(racine, "Commerces achetables"); }
            var m = CreerMateriaux();
            var bilan = new List<string>();
            foreach (var l in choisis) bilan.Add(EquiperLocal(scene, m, racine.transform, l.piece, l.batiment, l.nom, l.clan));
            EditorSceneManager.MarkSceneDirty(scene);
            Selection.activeGameObject = racine;
            Debug.Log($"Ranch : commerces achetables sur la carte : {choisis.Count} équipé(s) : {string.Join(" ; ", bilan)}. " +
                      $"Par quartier : Hill {choisis.Count(l => l.clan == Clan.Hill)}, Reed {choisis.Count(l => l.clan == Clan.Reed)}, Fox {choisis.Count(l => l.clan == Clan.Fox)}, sans clan {choisis.Count(l => l.clan == Clan.Aucun)}. " +
                      $"Pas pris : {string.Join(" ; ", raisons)}. " +
                      $"Copie de la scène avant : {copie}. Ctrl+Z défait tout ; enregistre la scène pour garder.");
        }

        // Un local : son objet « commerce » à la porte, ses éléments, son racket.
        static string EquiperLocal(UnityEngine.SceneManagement.Scene scene, Materiaux m, Transform racine, Transform piece, Transform batiment, string nom, Clan clan)
        {
            var dehors = piece.Find("PorteDehors");
            var dedans = piece.Find("PorteDedans");
            var place = piece.Find("PlaceCommercant");
            var comptoir = piece.Find("Comptoir");
            Vector3 versRue = Vector3.ProjectOnPlane(dehors.position - dedans.position, Vector3.up).normalized;
            float sol = dedans.position.y - 0.1f;
            // l'objet du commerce : à la porte, au sol, son avant vers l'intérieur (comme la boutique de l'essai)
            var g = new GameObject(Titre(nom)).transform;
            Undo.RegisterCreatedObjectUndo(g.gameObject, "Commerce achetable");
            g.SetParent(racine, true);
            Vector3 porte = (dehors.position + dedans.position) * 0.5f;
            g.SetPositionAndRotation(new Vector3(porte.x, sol, porte.z), Quaternion.LookRotation(-versRue));
            Vector3 droite = g.right;

            var commerce = g.gameObject.AddComponent<CommerceAVendre>();
            commerce.nomCommerce = Titre(nom);
            commerce.prixDeBase = 3500;
            commerce.localVide = true;
            commerce.clanDuQuartier = clan == Clan.Aucun ? Clan.Hill : clan;
            Lier(commerce, "porteDehors", dehors);
            Lier(commerce, "porteDedans", dedans);
            Lier(commerce, "posteCommercant", place);
            var enseigne = EnseignePrincipale(batiment);
            if (enseigne) Lier(commerce, "enseigne", enseigne);

            // la pancarte « À VENDRE », sur la façade, à côté de la porte (lisible de la rue)
            var pancarte = new GameObject("Pancarte À VENDRE").transform;
            pancarte.SetParent(g, false);
            pancarte.localPosition = new Vector3(1.6f, 1.55f, -0.15f);   // (l'objet est sur le plan de la façade : juste devant)
            var panneau = Bloc(PrimitiveType.Cube, "Panneau", pancarte, Vector3.zero, new Vector3(1.1f, 0.7f, 0.06f), m.boisPeint ? m.boisPeint : m.boisSombre).transform;
            var ecriteau = new GameObject("À vendre");
            ecriteau.transform.SetParent(panneau, false);
            ecriteau.transform.localPosition = new Vector3(0f, 0f, -0.6f);
            ecriteau.transform.localScale = new Vector3(1f / 1.1f, 1f / 0.7f, 1f);
            var mots = ecriteau.AddComponent<TextMeshPro>();
            mots.text = "À LOUER";   // (2026-12-02, Benjamin : « le joueur doit comprendre qu'il peut LOUER des locaux »)
            mots.font = StyleRanch.Titre ? StyleRanch.Titre : mots.font;
            mots.fontSize = 2.6f;
            mots.alignment = TextAlignmentOptions.Center;
            mots.color = new Color(0.62f, 0.12f, 0.1f);
            mots.rectTransform.sizeDelta = new Vector2(1f, 0.6f);
            var lecture = pancarte.gameObject.AddComponent<PancarteCommerce>();
            Lier(lecture, "commerce", commerce);
            Lier(lecture, "panneauCommerce", panneau);
            var fiche = Object.FindAnyObjectByType<FichePancarte>(FindObjectsInactive.Include);
            if (fiche) Lier(lecture, "fiche", fiche);
            Lier(commerce, "pancarteAVendre", pancarte.gameObject);

            // sur le comptoir : la caisse et le petit PC de la boutique
            Vector3 dessus = comptoir.position + Vector3.up * (comptoir.lossyScale.y * 0.5f);
            var caisse = Bloc(PrimitiveType.Cube, "Caisse", g, Vector3.zero, new Vector3(0.5f, 0.3f, 0.4f), m.metal ? m.metal : m.boisSombre);
            caisse.transform.SetPositionAndRotation(dessus + Vector3.up * 0.15f - droite * 0.8f, Quaternion.LookRotation(versRue));
            Lier(commerce, "caisse", caisse.AddComponent<CaisseCommerce>());
            var pc = Bloc(PrimitiveType.Cube, "PC de la boutique", g, Vector3.zero, new Vector3(0.55f, 0.4f, 0.08f), m.metal ? m.metal : m.boisSombre);
            pc.transform.SetPositionAndRotation(dessus + Vector3.up * 0.2f + droite * 0.8f, Quaternion.LookRotation(versRue));
            Bloc(PrimitiveType.Cube, "Écran", pc.transform, new Vector3(0f, 0f, 0.6f), new Vector3(0.9f, 0.85f, 0.2f), MateriauExistant("EcranPCBoutique", new Color(0.55f, 0.75f, 0.85f)), false);
            pc.AddComponent<PCBoutique>();

            // d'où arrivent les candidats : sur le trottoir, 30 m plus loin
            var arrivee = new GameObject("Arrivée des candidats").transform;
            arrivee.SetParent(g, true);
            arrivee.position = SurLeSol(dehors.position + versRue * 1.5f + droite * 30f);
            Lier(commerce, "arriveeCandidat", arrivee);

            // l'agent des Fox, devant la porte à gauche, tourné vers la rue ; d'où la caméra regarde la façade
            var agentPrefab = PrefabDeLAgentCommerce(true);
            if (agentPrefab)
            {
                var agent = (GameObject)PrefabUtility.InstantiatePrefab(agentPrefab, scene);
                Undo.RegisterCreatedObjectUndo(agent, "Agent des Fox");
                agent.name = $"Agent des Fox ({Titre(nom)})";
                agent.transform.SetParent(g, true);
                agent.transform.SetPositionAndRotation(SurLeSol(g.position + versRue * 1.6f - droite * 2.2f), Quaternion.LookRotation(versRue));
                Lier(commerce, "agent", agent.transform);
            }
            var vue = new GameObject("Vue de la façade").transform;
            vue.SetParent(g, false);
            vue.position = g.position + versRue * 11f + Vector3.up * 2.6f;
            vue.rotation = Quaternion.LookRotation((enseigne ? enseigne.transform.position : g.position + Vector3.up * 3.5f) - vue.position);
            Lier(commerce, "vueFacade", vue);

            // le racket (Hill ou Reed : pas les Fox, Benjamin : « les Fox ne rackettent jamais »)
            string racketTexte = "pas de racket (ni Hill ni Reed)";
            if (clan == Clan.Hill || clan == Clan.Reed)
            {
                var hommes = clan == Clan.Hill
                    ? new[] { ("CarlVance", "Carl Vance"), ("WesTurner", "Wes Turner"), ("RoyMercer", "Roy Mercer") }
                    : new[] { ("BoReed", "Bo Reed"), ("JesseReed", "Jesse Reed"), ("TyReed", "Ty Reed") };
                var prefabs = new GameObject[hommes.Length];
                bool chefNeuf = !AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Ranch/Prefabs/NPC/PnjEssai_{hommes[0].Item1}.prefab");
                for (int i = 0; i < hommes.Length; i++)
                    prefabs[i] = PnjEssai(hommes[i].Item1, hommes[i].Item2, new[]
                    {
                        ("Tu parles au chef, pas à moi.", new[] { "D'accord.", "…" }),
                        ("Quoi encore ?", new[] { "Rien.", "…" }),
                    });
                if (chefNeuf) RepliquesDuChef($"Assets/_Sandbox/VieDesPnj/Dialogues/Graphes/Essai_{hommes[0].Item1}.asset", clan);
                var racket = g.gameObject.AddComponent<RacketClan>();
                var so = new SerializedObject(racket);
                so.FindProperty("commerce").objectReferenceValue = commerce;
                var liste = so.FindProperty("hommes");
                liste.arraySize = prefabs.Length;
                for (int i = 0; i < prefabs.Length; i++) liste.GetArrayElementAtIndex(i).objectReferenceValue = prefabs[i];
                so.FindProperty("voiture").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Ranch/Prefabs/Vehicules/PickUp4x4.prefab");
                // la voie la plus proche de Main Street : le trottoir (3,5 m) puis un quart de la chaussée (14 m)
                Vector3 arret = SurLeSol(dehors.position - versRue * 1.2f + versRue * (3.5f + 3.5f));
                Transform Repere(string n, Vector3 p, Vector3 regard)
                {
                    var t = new GameObject(n).transform;
                    t.SetParent(g, true);
                    t.SetPositionAndRotation(p, Quaternion.LookRotation(Vector3.ProjectOnPlane(regard, Vector3.up)));
                    return t;
                }
                var depart = Repere("Arrivée du clan", SurLeSol(arret - droite * 45f), droite);
                so.FindProperty("arrivee").objectReferenceValue = depart;
                so.FindProperty("repereArretVoiture").objectReferenceValue = Repere("Repère : arrêt de la voiture", arret, droite);
                Vector3 devantComptoir = new Vector3(comptoir.position.x, sol + 0.1f, comptoir.position.z) + versRue * 1.1f;
                so.FindProperty("repereChef").objectReferenceValue = Repere("Repère : le chef (au comptoir)", devantComptoir - droite * 0.5f, -versRue);
                so.FindProperty("repereGrosBras").objectReferenceValue = Repere("Repère : le gros bras (près de l'employé)", place.position - droite * 1.3f, droite);   // (de l'autre côté que le 2e employé)
                so.FindProperty("repereGuetteur").objectReferenceValue = Repere("Repère : le guetteur (à la porte)", dedans.position + droite * 0.9f, versRue);
                so.FindProperty("repereCaisse").objectReferenceValue = Repere("Repère : devant la caisse", new Vector3(caisse.transform.position.x, sol + 0.1f, caisse.transform.position.z) + versRue * 0.9f, -versRue);
                so.ApplyModifiedPropertiesWithoutUndo();
                racketTexte = $"racket des {Clans.Nom(clan)}";
            }
            return $"{Titre(nom)} ({racketTexte})";
        }

        // Le nom écrit sur un bâtiment : son enseigne principale (le plus long texte SUR UNE LIGNE ; l'enseigne verticale, une lettre par
        // ligne, est écartée) ; sinon son nom d'objet.
        static string EnseigneDe(Transform batiment)
        {
            var t = EnseignePrincipale(batiment);
            return t ? t.text.Trim() : batiment.name;
        }

        static TMP_Text EnseignePrincipale(Transform batiment) =>
            batiment.GetComponentsInChildren<TMP_Text>(true).Where(t => !string.IsNullOrWhiteSpace(t.text) && !t.text.Contains("\n"))
                .OrderByDescending(t => t.text.Length).FirstOrDefault();

        static string Titre(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            var mots = s.ToLowerInvariant().Split(' ');
            for (int i = 0; i < mots.Length; i++) if (mots[i].Length > 0) mots[i] = char.ToUpperInvariant(mots[i][0]) + mots[i].Substring(1);
            return string.Join(" ", mots);
        }

        // Les bornes d'un bâtiment (ses rendus), un peu agrandies.
        static Bounds Bornes(Transform batiment)
        {
            var rendus = batiment.GetComponentsInChildren<Renderer>(true);
            var b = rendus.Length > 0 ? rendus[0].bounds : new Bounds(batiment.position, Vector3.one * 8f);
            foreach (var r in rendus) b.Encapsulate(r.bounds);
            b.Expand(new Vector3(0.5f, 2f, 0.5f));
            return b;
        }

        // Le clan du territoire où est ce point (comme TerritoireClan.ClanEn, mais en dehors du jeu : la liste Tous ne se remplit qu'en Play).
        static Clan ClanDuTerritoire(Vector3 p)
        {
            Clan clan = Clan.Aucun;
            float plusPetite = float.MaxValue;
            foreach (var t in Object.FindObjectsByType<TerritoireClan>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!t.Contient(p)) continue;
                float aire = t.Aire();
                if (aire < plusPetite) { plusPetite = aire; clan = t.clan; }
            }
            return clan;
        }

        // Le point posé sur ce qu'il y a dessous (route, trottoir, terrain).
        static Vector3 SurLeSol(Vector3 p)
        {
            if (Physics.Raycast(p + Vector3.up * 6f, Vector3.down, out var touche, 20f, ~0, QueryTriggerInteraction.Ignore)) return touche.point + Vector3.up * 0.05f;
            return p;
        }
    }
}
