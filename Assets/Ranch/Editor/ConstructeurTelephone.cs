using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Le téléphone de John (2026-11-18, tranche jouable étape 2 ; Docs/Telephone.md) : un outil prépare tout, sans toucher à aucune scène.
    //  - le prefab Objets/Telephone (créé une fois, jamais écrasé) : une coque sombre, l'écran sur la face -Z (vers les yeux), le point de prise ;
    //  - le message de Stanley : un graphe de Ranch > Dialogues (StanleyMessage.asset, prototype, jamais écrasé) dont les répliques sont les
    //    bulles du message. (L'ancien appel, StanleyAppel.asset, n'est plus utilisé : il n'est pas touché, à supprimer si on veut.)
    //  - les liens dans ReglagesRanch > Téléphone (prefab, message), seulement s'ils sont vides.
    public static partial class ConstructeurScene
    {
        const string PrefabTelephone = "Telephone";
        const string DossierGraphes = "Assets/_Sandbox/VieDesPnj/Dialogues/Graphes";
        const string CheminMessageStanley = DossierGraphes + "/StanleyMessage.asset";
        const string CheminMessageRecrutement = DossierGraphes + "/StanleyRecrutement.asset";
        // Dimensions de la coque (m) : largeur, hauteur, épaisseur.
        static readonly Vector3 TailleTelephone = new Vector3(0.07f, 0.145f, 0.009f);

        [OutilRanch("Ranch/Téléphone : préparer (prefab + message de Stanley)")]
        static void PreparerTelephone()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("Ranch : quitte le Play d'abord."); return; }
            var faits = new System.Collections.Generic.List<string>();

            // 1. le prefab
            bool existait = TrouverPrefab(PrefabTelephone);
            var prefab = PrefabModele(PrefabTelephone, ConstruireModeleTelephone, DossierObjets);
            faits.Add(existait ? "prefab Telephone déjà là (pas touché)" : $"prefab Telephone CRÉÉ ({DossierPrefabs}/{DossierObjets})");

            // 2. le texte du message (un graphe de dialogue : ses répliques)
            var reglages = AssetDatabase.LoadAssetAtPath<ReglagesRanch>(CheminReglages);
            var graphe = reglages ? reglages.messageStanley : null;
            if (!graphe) graphe = AssetDatabase.LoadAssetAtPath<GrapheDialogue>(CheminMessageStanley);
            if (!graphe)
            {
                graphe = NouveauMessageStanley();
                AssetDatabase.CreateAsset(graphe, CheminMessageStanley);
                var projet = AssetDatabase.LoadAssetAtPath<Yarn.Unity.YarnProject>(CheminProjetDialogues);
                if (projet) graphe.projet = projet;
                AssetDatabase.SaveAssets();
                faits.Add($"message de Stanley CRÉÉ ({CheminMessageStanley}, à réécrire dans Ranch > Dialogues)");
            }
            else faits.Add($"message de Stanley : {AssetDatabase.GetAssetPath(graphe)} (gardé tel quel)");

            // 2 bis. le message du recrutement (2026-11-18 : au 2e poulailler acheté)
            var recrutement = reglages ? reglages.messageRecrutement : null;
            if (!recrutement) recrutement = AssetDatabase.LoadAssetAtPath<GrapheDialogue>(CheminMessageRecrutement);
            if (!recrutement)
            {
                recrutement = NouveauMessage("StanleyRecrutement", new[]
                {
                    "Deux poulaillers, fiston ? Tu ne vas plus t'en sortir tout seul.",
                    "Tu peux embaucher quelqu'un pour t'aider. Marcel cherche du travail : il traîne devant le diner, en ville.",
                    "Ensuite, tu lui dis quoi faire depuis ton ordinateur.",
                });
                AssetDatabase.CreateAsset(recrutement, CheminMessageRecrutement);
                var projetDialogues = AssetDatabase.LoadAssetAtPath<Yarn.Unity.YarnProject>(CheminProjetDialogues);
                if (projetDialogues) recrutement.projet = projetDialogues;
                AssetDatabase.SaveAssets();
                faits.Add($"message du recrutement CRÉÉ ({CheminMessageRecrutement}, à réécrire dans Ranch > Dialogues)");
            }
            else faits.Add($"message du recrutement : {AssetDatabase.GetAssetPath(recrutement)} (gardé tel quel)");

            // 3. les réglages (seulement ce qui est vide)
            if (reglages)
            {
                Undo.RecordObject(reglages, "Réglages du téléphone");
                if (!reglages.prefabTelephone && prefab) { reglages.prefabTelephone = prefab.GetComponent<Telephone>(); faits.Add("prefab relié aux réglages"); }
                if (!reglages.messageStanley) { reglages.messageStanley = graphe; faits.Add("message relié aux réglages"); }
                if (!reglages.messageRecrutement) { reglages.messageRecrutement = recrutement; faits.Add("message du recrutement relié aux réglages"); }
                EditorUtility.SetDirty(reglages);
                AssetDatabase.SaveAssets();
            }
            else faits.Add($"PAS de ReglagesRanch ({CheminReglages}) : rien relié");

            Selection.activeObject = graphe;
            Debug.Log($"Ranch : téléphone : {string.Join(" ; ", faits)}.");
        }

        // Ouvre l'éditeur de dialogues sur le message de Stanley (chaque réplique = une bulle).
        [OutilRanch("Ranch/Téléphone : écrire le message de Stanley")]
        static void EcrireMessageStanley()
        {
            var reglages = AssetDatabase.LoadAssetAtPath<ReglagesRanch>(CheminReglages);
            var graphe = reglages && reglages.messageStanley ? reglages.messageStanley : AssetDatabase.LoadAssetAtPath<GrapheDialogue>(CheminMessageStanley);
            if (!graphe)
            {
                Debug.LogWarning("Ranch : téléphone : pas encore de message de Stanley : lance d'abord « Téléphone : préparer (prefab + message de Stanley) ».");
                return;
            }
            FenetreDialogues.OuvrirSur(graphe);
        }

        // Essai : en Play, le message de Stanley arrive tout de suite ; hors Play, le Play est lancé sur la scène ouverte et il faut recliquer.
        [OutilRanch("Ranch/Téléphone : recevoir le message de Stanley maintenant")]
        static void EssaiMessageStanley()
        {
            if (!EditorApplication.isPlaying)
            {
                Debug.Log("Ranch : téléphone : lance le Play sur la carte principale, puis reclique ce bouton.");
                EditorApplication.EnterPlaymode();
                return;
            }
            TelephoneJoueur.EssaiMessageStanley();
        }

        // Pivot au centre de la coque ; l'écran sur la face -Z (celle que regardent les yeux) ; le point de prise sous le bas, derrière.
        static Transform ConstruireModeleTelephone()
        {
            var coque = MateriauExistant("CoqueTelephone", new Color(0.12f, 0.12f, 0.13f));
            var ecran = MateriauExistant("EcranTelephone", new Color(0.05f, 0.07f, 0.1f));
            var racine = new GameObject(PrefabTelephone);
            var t = racine.transform;
            Bloc(PrimitiveType.Cube, "Coque", t, Vector3.zero, TailleTelephone, coque, false);
            Bloc(PrimitiveType.Cube, "Ecran", t, new Vector3(0f, 0.002f, -TailleTelephone.z / 2f - 0.0004f),
                new Vector3(TailleTelephone.x - 0.006f, TailleTelephone.y - 0.016f, 0.0008f), ecran, false);
            var prise = Vide("PointDePrise", t, new Vector3(0f, -TailleTelephone.y / 2f - 0.02f, 0.02f));
            var telephone = racine.AddComponent<Telephone>();
            var so = new SerializedObject(telephone);
            so.FindProperty("pointDePrise").objectReferenceValue = prise;
            so.ApplyModifiedPropertiesWithoutUndo();
            return t;
        }

        // Le message de départ (prototype, Benjamin le réécrit) : les répliques de Stanley, une bulle chacune.
        static GrapheDialogue NouveauMessageStanley() => NouveauMessage("StanleyMessage", new[]
        {
            "Salut fiston. Bien dormi ?",
            "Avec des œufs, tu ne paieras pas la banque à temps.",
            "En ville, des familles ont du travail à donner. Va les voir.",
        });

        // LE MESSAGE DU 2e PÂTURAGE (2026-11-27, Benjamin) : son graphe créé une fois s'il n'existe pas, avec sa phrase, et relié aux réglages
        // s'ils sont vides (jamais retouché ensuite : il se réécrit dans Ranch > Dialogues).
        const string CheminMessagePaturage = DossierGraphes + "/StanleyPaturage.asset";

        [InitializeOnLoadMethod]
        static void PreparerMessagePaturage()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode || SessionState.GetBool("Ranch.MessagePaturage", false)) return;
                SessionState.SetBool("Ranch.MessagePaturage", true);
                var reglages = AssetDatabase.LoadAssetAtPath<ReglagesRanch>(CheminReglages);
                if (!reglages || reglages.messagePaturage) return;
                var graphe = AssetDatabase.LoadAssetAtPath<GrapheDialogue>(CheminMessagePaturage);
                if (!graphe)
                {
                    graphe = NouveauMessage("StanleyPaturage", new[]
                    {
                        "Si tu vois que tu t'en sors pas trop tout seul, tu peux aller recruter une personne pour ton terrain.",
                    });
                    AssetDatabase.CreateAsset(graphe, CheminMessagePaturage);
                    var projet = AssetDatabase.LoadAssetAtPath<Yarn.Unity.YarnProject>(CheminProjetDialogues);
                    if (projet) graphe.projet = projet;
                }
                Undo.RecordObject(reglages, "Message du 2e pâturage");
                reglages.messagePaturage = graphe;
                EditorUtility.SetDirty(reglages);
                AssetDatabase.SaveAssets();
                Debug.Log($"Ranch : téléphone : le message de Stanley au 2e pâturage est prêt ({CheminMessagePaturage}) et relié aux réglages.");
            };
        }

        // Ouvre l'éditeur de dialogues sur le message du 2e pâturage (chaque réplique = une bulle).
        [OutilRanch("Ranch/Téléphone : écrire le message du 2e pâturage")]
        static void EcrireMessagePaturage()
        {
            var reglages = AssetDatabase.LoadAssetAtPath<ReglagesRanch>(CheminReglages);
            var graphe = reglages && reglages.messagePaturage ? reglages.messagePaturage : AssetDatabase.LoadAssetAtPath<GrapheDialogue>(CheminMessagePaturage);
            if (graphe) FenetreDialogues.OuvrirSur(graphe);
            else Debug.LogWarning("Ranch : téléphone : le message du 2e pâturage n'existe pas encore (il se crée tout seul au chargement des scripts).");
        }

        // Ouvre l'éditeur de dialogues sur le message du recrutement (chaque réplique = une bulle).
        [OutilRanch("Ranch/Téléphone : écrire le message du recrutement")]
        static void EcrireMessageRecrutement()
        {
            var reglages = AssetDatabase.LoadAssetAtPath<ReglagesRanch>(CheminReglages);
            var graphe = reglages && reglages.messageRecrutement ? reglages.messageRecrutement : AssetDatabase.LoadAssetAtPath<GrapheDialogue>(CheminMessageRecrutement);
            if (!graphe)
            {
                Debug.LogWarning("Ranch : téléphone : pas encore de message du recrutement : lance d'abord « Téléphone : préparer (prefab + message de Stanley) ».");
                return;
            }
            FenetreDialogues.OuvrirSur(graphe);
        }

        // Un message (graphe linéaire) : une réplique par bulle, du Début à la Fin.
        static GrapheDialogue NouveauMessage(string titre, string[] repliques)
        {
            var g = ScriptableObject.CreateInstance<GrapheDialogue>();
            g.titre = titre;
            var debut = g.Debut;
            debut.position = new Vector2(40f, 260f);
            GrapheDialogue.Carte avant = debut;
            for (int i = 0; i < repliques.Length; i++)
            {
                var c = g.Ajouter(GrapheDialogue.TypeCarte.Replique, new Vector2(300f + i * 300f, 260f));
                c.texte = repliques[i];
                avant.suivante = c.id;
                avant = c;
            }
            var fin = g.Ajouter(GrapheDialogue.TypeCarte.Fin, new Vector2(300f + repliques.Length * 300f, 260f));
            avant.suivante = fin.id;
            return g;
        }
    }
}
