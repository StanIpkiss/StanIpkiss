using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Les PNJ qui ne font que PARLER (tout passe par leur dialogue, Benjamin 2026-11-13 : « quand il y a un dialogue, tout se fait dans le
    // système dialogue ») : un prefab dans Prefabs/NPC, créé la première fois, jamais écrasé ensuite (c'est le sien) : une capsule à son
    // collider (couleur de sa tenue) et VendeurMenu (« Parler ») ; habillé avec le créateur (« Pour : <nom> ») et sa fiche à dialogue,
    // [E] lance SON dialogue.
    //  - Banquier (la dette des Hill, Docs/Dette.md) : à poser dans la HILL NATIONAL BANK.
    //  - PatronFox (le patron des Fox, Docs/ContratFox.md) : dans son bureau ; on le rencontre par la secrétaire.
    public static partial class ConstructeurScene
    {
        [OutilRanch("Ranch/PNJ/Créer le prefab Banquier")]
        public static void CreerBanquier() => CreerPnjQuiParle("Banquier", "CostumeBanquier", new Color(0.32f, 0.33f, 0.36f), "la HILL NATIONAL BANK");

        [OutilRanch("Ranch/PNJ/Créer le prefab PatronFox")]
        public static void CreerPatronFox() => CreerPnjQuiParle("PatronFox", "CostumePatronFox", new Color(0.55f, 0.3f, 0.12f), "son bureau");

        // Un habitant des résidences qui doit de l'argent aux Fox (DebiteurFox ; Docs/ContratFox.md) : un prefab, une fiche par habitant.
        // Le chef des Reed (Docs/VolReed.md) : on lui demande de l'aide pour la dette ; à poser à leur ranch du désert.
        [OutilRanch("Ranch/PNJ/Créer le prefab ChefReed")]
        public static void CreerChefReed() => CreerPnjQuiParle("ChefReed", "TenueChefReed", new Color(0.45f, 0.32f, 0.2f), "le ranch des Reed, dans le désert");

        // Un habitant qui fait sa vie dans les résidences (FlanerPnj) : témoin (TemoinPnj) ; à poser sur un trottoir du quartier.
        // Il va aussi dans ReglagesRanch > temoinsVolReed (le vol des Reed en pose un près de la voiture), même s'il existe déjà.
        [OutilRanch("Ranch/PNJ/Créer le prefab PromeneurResidences")]
        public static void CreerPromeneurResidences()
        {
            CreerPnjQuiParle("PromeneurResidences", "TenuePromeneur", new Color(0.42f, 0.5f, 0.38f),
                "un trottoir du quartier résidentiel (il s'y promène tout seul)", t => { t.gameObject.AddComponent<FlanerPnj>(); t.gameObject.AddComponent<TemoinPnj>(); });
            AjouterAuxReglages("PromeneurResidences", "temoinsVolReed");
        }

        // Ajoute ce prefab à une liste de ReglagesRanch s'il n'y est pas (rien d'autre n'est touché).
        static void AjouterAuxReglages(string nomPrefab, string champ)
        {
            var prefab = TrouverPrefab(nomPrefab);
            var reglages = ReglagesRanch.Charges;
            if (!prefab || !reglages) return;
            var so = new SerializedObject(reglages);
            var liste = so.FindProperty(champ);
            for (int i = 0; i < liste.arraySize; i++) if (liste.GetArrayElementAtIndex(i).objectReferenceValue == prefab) return;
            liste.arraySize++;
            liste.GetArrayElementAtIndex(liste.arraySize - 1).objectReferenceValue = prefab;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(reglages);
            AssetDatabase.SaveAssets();
            Debug.Log($"Ranch : {nomPrefab} ajouté à ReglagesRanch > {champ}.");
        }

        // LES HABITANTS QUI DOIVENT DE L'ARGENT AUX FOX (DebiteurFox ; 2026-11-29, Benjamin : la mission « Faire payer des habitants », rendue
        // jouable) : comme ceux des œufs, de VRAIS personnages, chacun son prefab, sa fiche (nom, look) et son dialogue de base ; le contrat
        // les pose lui-même devant une maison au hasard (ReglagesRanch > habitantsDebiteursFox, rempli ici). Relançable : ne fait que ce qui manque.
        static readonly (string prefab, string nom)[] HabitantsDebiteurs =
        {
            ("HabitantDebiteurFox", "Vern Tucker"),
            ("HabitantDebiteurFox2", "Lyle Barnes"),
        };

        [OutilRanch("Ranch/PNJ/Créer le prefab HabitantDebiteurFox")]
        public static void CreerHabitantDebiteurFox()
        {
            for (int i = 0; i < HabitantsDebiteurs.Length; i++)
                CreerHabitantDeMission(HabitantsDebiteurs[i].prefab, HabitantsDebiteurs[i].nom, 10 + i, "habitantsDebiteursFox",
                    "TenueHabitant", new Color(0.35f, 0.42f, 0.5f), t => t.gameObject.AddComponent<DebiteurFox>(), DialogueHabitantDebiteur);
        }

        // Son dialogue de base (créé seulement s'il n'existe pas ; Benjamin le réécrit) :
        //   il doit encore → « Vous venez pour l'argent des Fox ? » → « Oui : @SommeDueFox. » → il paie → « Tenez… » / « Non, rien. » → fin
        //   déjà payé → « J'ai déjà payé. Laissez-moi tranquille. » ; sinon → « Bonjour. »
        static GrapheDialogue DialogueHabitantDebiteur(ProfilPnj fiche, string titre) =>
            DialogueDeMission(fiche, titre, "doit_aux_fox", "Vous venez pour l'argent des Fox ?", "Oui. Vous leur devez @SommeDueFox.",
                "habitant_paie_fox", "Tenez. Et dites-leur de me laisser tranquille.", "Non, rien.",
                "a_paye_fox", "J'ai déjà payé. Laissez-moi tranquille.");

        // Un habitant d'une mission : son prefab (VendeurMenu « Parler » + son rôle), dans la liste des réglages, sa fiche, son dialogue,
        // habillé. Ne fait que ce qui manque.
        static void CreerHabitantDeMission(string nomPrefab, string nom, int rang, string champReglages, string materiau, Color couleur,
            System.Action<Transform> role, System.Func<ProfilPnj, string, GrapheDialogue> dialogue)
        {
            CreerPnjQuiParle(nomPrefab, materiau, couleur, "rien : le contrat des Fox le pose lui-même devant une maison au hasard", role);
            AjouterAuxReglages(nomPrefab, champReglages);
            var prefab = TrouverPrefab(nomPrefab);
            if (!prefab) return;
            var fiche = FichePersonnage($"Assets/Ranch/CreatorPersonnages/{nomPrefab}.asset", nom, rang, prefab);
            if (!fiche) return;
            if (!fiche.dialogue) { fiche.dialogue = dialogue(fiche, nomPrefab); EditorUtility.SetDirty(fiche); }
            if (fiche.porteur != prefab) { fiche.porteur = prefab; EditorUtility.SetDirty(fiche); }
            AssetDatabase.SaveAssetIfDirty(fiche);
            HabillagePrefab.Appliquer(fiche);   // le corps « Apparence » avec la fiche ; la capsule cachée (collider et rôle gardés)
            Debug.Log($"Ranch : {nomPrefab} = « {fiche.nom} » (dialogue « {(fiche.dialogue ? fiche.dialogue.titre : "-")} »). Retouche-le dans le créateur, ses répliques dans Ranch > Dialogues.", prefab);
        }

        // Le dialogue de base d'un habitant de mission (créé seulement s'il n'existe pas) :
        //   Si « siMission » → « question » → choix « oui » → Faire « action » (caché/grisé par ses règles) → « merci » → fin ; choix « non » → fin
        //   sinon Si « siFait » → « dejaFait » → fin ; sinon « Bonjour. » → fin
        static GrapheDialogue DialogueDeMission(ProfilPnj fiche, string titre, string siMission, string question, string oui, string action,
            string merci, string non, string siFait, string dejaFait)
        {
            string chemin = $"Assets/_Sandbox/VieDesPnj/Dialogues/Graphes/{titre}.asset";
            var g = AssetDatabase.LoadAssetAtPath<GrapheDialogue>(chemin);
            if (g) return g;
            g = ScriptableObject.CreateInstance<GrapheDialogue>();
            g.titre = titre;
            g.personnage = fiche;
            var T = GrapheDialogue.TypeCarte.Replique;
            var debut = g.Debut;
            var si = g.Ajouter(GrapheDialogue.TypeCarte.Si, Vector2.zero);
            si.lignes.Add(new GrapheDialogue.Ligne { fonction = siMission });
            var demande = g.Ajouter(T, Vector2.zero);
            demande.texte = question;
            var faire = g.Ajouter(GrapheDialogue.TypeCarte.Faire, Vector2.zero);
            faire.lignes.Add(new GrapheDialogue.Ligne { fonction = action });
            var reponse = g.Ajouter(T, Vector2.zero);
            reponse.texte = merci;
            var fin = g.Ajouter(GrapheDialogue.TypeCarte.Fin, Vector2.zero);
            demande.choix.Add(new GrapheDialogue.Choix { texte = oui, suivante = faire.id });
            demande.choix.Add(new GrapheDialogue.Choix { texte = non, suivante = fin.id });
            faire.suivante = reponse.id;
            reponse.suivante = fin.id;
            var siFaitCarte = g.Ajouter(GrapheDialogue.TypeCarte.Si, Vector2.zero);
            siFaitCarte.lignes.Add(new GrapheDialogue.Ligne { fonction = siFait });
            var deja = g.Ajouter(T, Vector2.zero);
            deja.texte = dejaFait;
            deja.suivante = fin.id;
            var bonjour = g.Ajouter(T, Vector2.zero);
            bonjour.texte = "Bonjour.";
            bonjour.suivante = fin.id;
            debut.suivante = si.id;
            si.suivante = demande.id;
            si.sinon = siFaitCarte.id;
            siFaitCarte.suivante = deja.id;
            siFaitCarte.sinon = bonjour.id;
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(chemin));
            AssetDatabase.CreateAsset(g, chemin);
            RangementCartes.Ranger(g, null, RangementCartes.TailleEstimee);   // jamais de cartes empilées
            EditorUtility.SetDirty(g);
            AssetDatabase.SaveAssetIfDirty(g);
            ExportYarn.Ecrire(g);
            return g;
        }

        // Un habitant qui attend des œufs des Fox (ClientOeufsFox ; 2026-11-28) : le contrat le pose lui-même sur le porche d'une maison
        // au hasard ; le prefab va dans ReglagesRanch > habitantsOeufsFox (ajouté s'il n'y est pas). Un 2e : dupliquer, autre fiche, ajouter.
        // (2026-11-28, Benjamin : « arrête d'utiliser des personnages en blockout, on a des personnages fonctionnels ! » ; et sans fiche,
        // [E] ne lançait rien) : il reçoit aussi une VRAIE fiche (corps modulable tiré au hasard, à retoucher dans le créateur) et son
        // dialogue de base, chacun créé seulement s'il n'existe pas (jamais retouchés ensuite).
        // (2026-11-28, Benjamin : « faut qu'ils aient tous un nom et un look différents ! c'est important ») : UN prefab, UNE fiche et UN
        // dialogue par habitant (le nom de qui parle vient de la fiche du dialogue) ; le contrat en pose un différent par maison.
        static readonly (string prefab, string nom)[] HabitantsOeufs =
        {
            ("HabitantOeufsFox", "Martha Cole"),
            ("HabitantOeufsFox2", "Earl Dawson"),
            ("HabitantOeufsFox3", "Walt Harper"),
        };

        [OutilRanch("Ranch/PNJ/Créer le prefab HabitantOeufsFox")]
        public static void CreerHabitantOeufsFox()
        {
            for (int i = 0; i < HabitantsOeufs.Length; i++) CreerUnHabitantOeufs(HabitantsOeufs[i].prefab, HabitantsOeufs[i].nom, i);
        }

        static void CreerUnHabitantOeufs(string nomPrefab, string nom, int rang)
        {
            CreerPnjQuiParle(nomPrefab, "TenueHabitantOeufs", new Color(0.55f, 0.45f, 0.32f),
                "rien : le contrat des Fox le pose lui-même devant une maison au hasard", t => t.gameObject.AddComponent<ClientOeufsFox>());
            AjouterAuxReglages(nomPrefab, "habitantsOeufsFox");
            var prefab = TrouverPrefab(nomPrefab);
            if (!prefab) return;
            var fiche = FichePersonnage($"Assets/Ranch/CreatorPersonnages/{nomPrefab}.asset", nom, rang, prefab);
            if (!fiche) return;
            if (!fiche.dialogue)
            {
                fiche.dialogue = DialogueHabitantOeufs(fiche, nomPrefab);
                EditorUtility.SetDirty(fiche);
            }
            if (fiche.porteur != prefab)
            {
                fiche.porteur = prefab;
                EditorUtility.SetDirty(fiche);
            }
            AssetDatabase.SaveAssetIfDirty(fiche);
            HabillagePrefab.Appliquer(fiche);   // le corps « Apparence » avec la fiche ; la capsule cachée (collider et rôle gardés)
            Debug.Log($"Ranch : {nomPrefab} = « {fiche.nom} » (dialogue « {(fiche.dialogue ? fiche.dialogue.titre : "-")} »). Retouche-le dans le créateur, ses répliques dans Ranch > Dialogues.", prefab);
        }

        // Une fiche de personnage (apparence au hasard, catalogue d'une autre fiche ; « rang » change la graine : deux fiches faites dans
        // la même milliseconde n'ont pas le même look) ; jamais écrasée.
        // (2026-11-29 : le créateur RENOMME la fiche avec le nom du personnage — « Martha Cole.asset » — : chercher seulement par le chemin
        // de départ en créait une 2e, au look tiré au hasard, à chaque relance de l'outil) : d'abord la fiche qui habille déjà ce prefab,
        // puis une fiche de ce nom, puis le chemin de départ ; sinon une neuve.
        static ProfilPnj FichePersonnage(string chemin, string nom, int rang = 0, GameObject porteur = null)
        {
            ProfilPnj duNom = null;
            foreach (var guid in AssetDatabase.FindAssets("t:ProfilPnj"))
            {
                var f = AssetDatabase.LoadAssetAtPath<ProfilPnj>(AssetDatabase.GUIDToAssetPath(guid));
                if (!f) continue;
                if (porteur && f.porteur == porteur) return f;
                if (!duNom && f.nom == nom) duNom = f;
            }
            if (duNom) return duNom;
            var fiche = AssetDatabase.LoadAssetAtPath<ProfilPnj>(chemin);
            if (fiche) return fiche;
            CataloguePiecesPnj catalogue = null;
            foreach (var guid in AssetDatabase.FindAssets("t:ProfilPnj"))
            {
                var autre = AssetDatabase.LoadAssetAtPath<ProfilPnj>(AssetDatabase.GUIDToAssetPath(guid));
                if (autre && autre.catalogue) { catalogue = autre.catalogue; break; }
            }
            if (!catalogue) { Debug.LogError($"Ranch : aucune fiche de personnage avec un catalogue de pièces : impossible de faire « {nom} »."); return null; }
            fiche = ScriptableObject.CreateInstance<ProfilPnj>();
            fiche.nom = nom;
            fiche.identifiant = System.Guid.NewGuid().ToString("N").Substring(0, 12);
            fiche.catalogue = catalogue;
            fiche.TirerAuHasard(System.Environment.TickCount + rang * 7919);
            fiche.caractere = new CaracterePnj();
            AssetDatabase.CreateAsset(fiche, chemin);
            return fiche;
        }

        // Son dialogue de base (créé seulement s'il n'existe pas) :
        //   il attend ses œufs → « Vous m'apportez les œufs des Fox ? » → « Les voici. » (grisé sans assez d'œufs) → il les prend → merci ;
        //                                                                 « Pas encore. » → fin
        //   déjà livré → « Merci encore pour les œufs. » ; sinon → « Bonjour. »
        static GrapheDialogue DialogueHabitantOeufs(ProfilPnj fiche, string titre)
        {
            string chemin = $"Assets/_Sandbox/VieDesPnj/Dialogues/Graphes/{titre}.asset";
            var g = AssetDatabase.LoadAssetAtPath<GrapheDialogue>(chemin);
            if (g) return g;
            g = ScriptableObject.CreateInstance<GrapheDialogue>();
            g.titre = titre;
            g.personnage = fiche;
            var T = GrapheDialogue.TypeCarte.Replique;
            var debut = g.Debut;
            var siAttend = g.Ajouter(GrapheDialogue.TypeCarte.Si, Vector2.zero);
            siAttend.lignes.Add(new GrapheDialogue.Ligne { fonction = "attend_oeufs_fox" });
            var demande = g.Ajouter(T, Vector2.zero);
            demande.texte = "Ah, vous m'apportez les œufs des Fox ?";
            var livrer = g.Ajouter(GrapheDialogue.TypeCarte.Faire, Vector2.zero);
            livrer.lignes.Add(new GrapheDialogue.Ligne { fonction = "livrer_oeufs_fox" });
            var merci = g.Ajouter(T, Vector2.zero);
            merci.texte = "Parfait, merci. Dites aux Fox que c'est reçu.";
            var fin = g.Ajouter(GrapheDialogue.TypeCarte.Fin, Vector2.zero);
            demande.choix.Add(new GrapheDialogue.Choix { texte = "Les voici.", suivante = livrer.id });
            demande.choix.Add(new GrapheDialogue.Choix { texte = "Pas encore.", suivante = fin.id });
            livrer.suivante = merci.id;
            merci.suivante = fin.id;
            var siRecu = g.Ajouter(GrapheDialogue.TypeCarte.Si, Vector2.zero);
            siRecu.lignes.Add(new GrapheDialogue.Ligne { fonction = "a_recu_oeufs_fox" });
            var dejaRecu = g.Ajouter(T, Vector2.zero);
            dejaRecu.texte = "Merci encore pour les œufs.";
            dejaRecu.suivante = fin.id;
            var bonjour = g.Ajouter(T, Vector2.zero);
            bonjour.texte = "Bonjour.";
            bonjour.suivante = fin.id;
            debut.suivante = siAttend.id;
            siAttend.suivante = demande.id;
            siAttend.sinon = siRecu.id;
            siRecu.suivante = dejaRecu.id;
            siRecu.sinon = bonjour.id;
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(chemin));
            AssetDatabase.CreateAsset(g, chemin);
            RangementCartes.Ranger(g, null, RangementCartes.TailleEstimee);   // jamais de cartes empilées
            EditorUtility.SetDirty(g);
            AssetDatabase.SaveAssetIfDirty(g);
            ExportYarn.Ecrire(g);
            return g;
        }

        static void CreerPnjQuiParle(string nom, string materiau, Color couleur, string ou, System.Action<Transform> enPlus = null)
        {
            if (TrouverPrefab(nom))
            {
                Debug.Log($"Ranch : le prefab {nom} existe déjà (jamais écrasé) : rien n'est touché.");
                Selection.activeObject = TrouverPrefab(nom);
                return;
            }
            var prefab = PrefabModele(nom, () =>
            {
                var t = new GameObject(nom).transform;
                Bloc(PrimitiveType.Capsule, "Corps", t, new Vector3(0f, 1f, 0f), new Vector3(0.9f, 1f, 0.9f), MateriauExistant(materiau, couleur));
                var vendeur = t.gameObject.AddComponent<VendeurMenu>();
                var so = new SerializedObject(vendeur);
                so.FindProperty("invite").stringValue = "Parler";
                so.ApplyModifiedPropertiesWithoutUndo();
                enPlus?.Invoke(t);
                return t;
            }, DossierPnj);
            Selection.activeObject = prefab;
            EditorGUIUtility.PingObject(prefab);
            Debug.Log($"Ranch : prefab {nom} créé dans Prefabs/{DossierPnj}. Habille-le avec le créateur (« Pour : {nom} »), crée son dialogue (Ranch > Dialogues), puis pose-le dans {ou}.");
        }
    }
}
