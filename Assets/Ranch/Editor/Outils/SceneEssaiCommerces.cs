using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // LES DEUX GROS ACHETEURS de la scène de la négociation (2026-12-17, Benjamin : « un commerce qui demande plus de bêtes et un supermarché
    // qui demande minimum 10 bêtes ; ajoute des pâturages avec des bêtes pour que je voie et teste »). À l'est de la boucherie, le long de la
    // même rue ; chacun son local, son gérant, son enclos et son quai ; au sud, deux pâturages déjà pleins de bêtes.
    //  - L'ABATTOIR : 6 à 10 bêtes de 350 kg et plus (son seuil déjà choisi par Benjamin, et le prix de ses missions) : beaucoup, moins cher.
    //  - LE SUPERMARCHÉ : 10 bêtes au moins, 500 kg et plus.
    // Les chiffres (fictifs) sont ensuite sur leurs PREFABS (NegociationCommercant) : refaire la scène ne les touche pas. Pas de problème à
    // résoudre pour eux (à trouver avec Benjamin) : ils négocient tout de suite.
    public static partial class ConstructeurScene
    {
        const string CleAbattoirNego = "AbattoirNego", CleSupermarcheNego = "SupermarcheNego";
        static readonly Vector3 PlaceCamion = new Vector3(36f, 0f, -8f);

        // L'enclos de vente et son quai (côté est, 28 m d'allée) ; plus grand que le prefab EnclosVente.
        static Transform PoserEnclosVente(string nom, Vector3 position, Vector2 taille, int capacite)
        {
            var enclos = ConstruireModeleEnclosVente(taille.x, taille.y, 3f, 5.4f);
            enclos.name = nom;
            enclos.SetPositionAndRotation(position, Quaternion.identity);
            var regles = new SerializedObject(enclos.GetComponent<EnclosVente>());
            regles.FindProperty("taille").vector2Value = taille;
            regles.FindProperty("capacite").intValue = capacite;
            regles.ApplyModifiedPropertiesWithoutUndo();
            return enclos;
        }

        static void ConstruireGrosCommerces(Materiaux m, ReglagesRanch reglages, UnityEngine.SceneManagement.Scene scene, EssaiNegociation essai, NegociationCommercant sam)
        {
            var trottoir = MateriauExistant("TrottoirEssai", new Color(0.62f, 0.6f, 0.56f));

            NegociationCommercant Commerce(GameObject prefab, string nom, float x, Vector2 local, Vector2 enclos, int places)
            {
                Bloc(PrimitiveType.Cube, "Trottoir", null, new Vector3(x, 0.06f, 18.5f), new Vector3(local.x + 4f, 0.12f, 5f), trottoir);
                ConstruireLocalBoucherie(m, new Vector3(x, 0f, 21f), out _, out var poste, nom, local.x, local.y);
                var gerant = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                gerant.name = $"Gérant ({nom})";
                gerant.transform.SetPositionAndRotation(poste.position, poste.rotation);
                PoserEnclosVente($"Enclos de vente ({nom})", new Vector3(x + local.x / 2f + 3f + enclos.x / 2f, 0f, 25f), enclos, places);
                return gerant.GetComponent<NegociationCommercant>();
            }
            // (les places : sa plus grosse demande, et les 3 bêtes de plus qu'on peut lui proposer)
            const float xAbattoir = 74f, xSupermarche = 146f;
            var abattoir = Commerce(AcheteurAbattoir(), "Abattoir", xAbattoir, new Vector2(14f, 11f), new Vector2(18f, 10f), 14);
            var supermarche = Commerce(AcheteurSupermarche(), "Supermarché", xSupermarche, new Vector2(22f, 13f), new Vector2(22f, 12f), 20);
            var rayon = m.metal ? m.metal : m.boisSombre;
            for (int i = 0; i < 3; i++)
                Bloc(PrimitiveType.Cube, "Rayon", null, new Vector3(xSupermarche + 3.5f + i * 2.6f, 0.95f, 27f), new Vector3(0.7f, 1.7f, 6f), rayon);

            // les deux pâturages pleins : 24 m de recul devant leur barrière pour le camion
            Paturage Plein(int niveau, string nom, float x)
            {
                var objet = (GameObject)PrefabUtility.InstantiatePrefab(TrouverPrefab(NomPrefabTerrain(niveau)), scene);
                objet.name = nom;
                objet.transform.SetPositionAndRotation(new Vector3(x, 0f, -16f - reglages.Niveau(niveau).taille.y / 2f), Quaternion.Euler(0f, 180f, 0f));
                objet.SetActive(true);
                var herbe = PrefabHerbeDessinee();
                if (herbe && objet.TryGetComponent<HerbePaturage>(out var brins)) Lier(brins, "modele", herbe.GetComponent<HerbeDessinee>());
                return objet.GetComponent<Paturage>();
            }
            var grand = Plein(4, "Pâturage des bêtes lourdes", 68f);
            var moyen = Plein(3, "Pâturage des bêtes légères", 106f);

            Regler(essai, "commercants", p =>
            {
                p.arraySize = 3;
                p.GetArrayElementAtIndex(0).objectReferenceValue = sam;
                p.GetArrayElementAtIndex(1).objectReferenceValue = abattoir;
                p.GetArrayElementAtIndex(2).objectReferenceValue = supermarche;
            });
            Regler(essai, "devantures", p =>
            {
                p.arraySize = 3;
                for (int i = 0; i < 3; i++) p.GetArrayElementAtIndex(i).vector3Value = new Vector3(new[] { 0f, xAbattoir, xSupermarche }[i], 0.2f, 17.5f);
            });
            Regler(essai, "troupeaux", p =>
            {
                p.arraySize = 2;
                void Troupeau(int i, Paturage paturage, int betes, Vector2 poids)
                {
                    var t = p.GetArrayElementAtIndex(i);
                    t.FindPropertyRelative("paturage").objectReferenceValue = paturage;
                    t.FindPropertyRelative("betes").intValue = betes;
                    t.FindPropertyRelative("poids").vector2Value = poids;
                }
                Troupeau(0, grand, 18, new Vector2(505f, 560f));
                Troupeau(1, moyen, 12, new Vector2(360f, 470f));
            });

            // le sol partout où l'on marche, pose ou conduit, jusqu'au bout des allées des quais (scene-essai-sol-verifie)
            Physics.SyncTransforms();
            foreach (var p in new[] { abattoir.transform.position, supermarche.transform.position, new Vector3(xAbattoir, 0f, 17.5f), new Vector3(xSupermarche, 0f, 17.5f),
                         new Vector3(93f, 0f, 25f), new Vector3(130f, 0f, 25f), new Vector3(171f, 0f, 25f), new Vector3(212f, 0f, 25f), new Vector3(212f, 0f, 12f), PlaceCamion, PlaceCamion + Vector3.back * 16f })
                if (!Physics.Raycast(new Vector3(p.x, 3f, p.z), Vector3.down, 20f)) Debug.LogWarning($"Négociation : pas de sol en {p} !");
            foreach (var paturage in new[] { grand, moyen })
            {
                var bornes = new Bounds(paturage.transform.position, Vector3.zero);
                foreach (var rendu in paturage.GetComponentsInChildren<Renderer>()) bornes.Encapsulate(rendu.bounds);
                if (bornes.min.z < 2f - DemiSolCommerces.y) Debug.LogWarning($"Négociation : « {paturage.name} » dépasse le sol des essais ({bornes.min} → {bornes.max}).");
            }
        }

        // ───── Les deux gérants : créés s'ils manquent, jamais retouchés ensuite ─────

        static GameObject AcheteurAbattoir() => AcheteurEnGros(CleAbattoirNego, "Gérant de l'abattoir", "Assets/Ranch/CreatorPersonnages/Abatoir1.asset",
            "NegocierAbattoir", "Plus qu'un boucher : six au minimum, d'au moins 350 kg.", n =>
            {
                Entiers(n, "offreDeDepart", 650, 700, 750, 800);
                Plages(n, "betesDemandees", new Vector2Int(6, 7), new Vector2Int(7, 8), new Vector2Int(8, 9), new Vector2Int(9, 10));
                n.FindProperty("betesContrat").vector2IntValue = new Vector2Int(16, 18);
                n.FindProperty("reglesContrat").FindPropertyRelative("betesEnPlusMax").intValue = 6;
                n.FindProperty("reglesContrat").FindPropertyRelative("betesEnPlusAutrement").intValue = 3;
                n.FindProperty("regles").FindPropertyRelative("betesEnPlusMax").intValue = 5;
                n.FindProperty("regles").FindPropertyRelative("betesEnPlusAutrement").intValue = 2;
                n.FindProperty("humeurs").GetArrayElementAtIndex(2).FindPropertyRelative("plusMax").intValue = 150;
                n.FindProperty("humeurs").GetArrayElementAtIndex(3).FindPropertyRelative("plusMax").intValue = 250;
                n.FindProperty("poidsMin").floatValue = 350f;
                n.FindProperty("livrerA").stringValue = "à l'abattoir";
                n.FindProperty("designation").stringValue = "le gérant de l'abattoir";
                Phrases(n, "accrochesPresse", "Ma chaîne est à l'arrêt.", "J'ai un camion à remplir.");
                Phrases(n, "accrochesNombre", "J'ai de la place pour un gros lot.");
                Phrases(n, "accrochesPrix", "Les Hill viennent de baisser leurs prix.");
            });

        static GameObject AcheteurSupermarche() => AcheteurEnGros(CleSupermarcheNego, "Gérant du supermarché", null,
            "NegocierSupermarche", "Dix au minimum, d'au moins 500 kg. En dessous, ça ne remplit pas mes rayons.", n =>
            {
                Plages(n, "betesDemandees", new Vector2Int(10, 11), new Vector2Int(11, 12), new Vector2Int(12, 14), new Vector2Int(14, 16));
                n.FindProperty("betesContrat").vector2IntValue = new Vector2Int(24, 28);
                n.FindProperty("reglesContrat").FindPropertyRelative("betesEnPlusMax").intValue = 6;
                n.FindProperty("reglesContrat").FindPropertyRelative("betesEnPlusAutrement").intValue = 3;
                n.FindProperty("regles").FindPropertyRelative("betesEnPlusMax").intValue = 5;
                n.FindProperty("regles").FindPropertyRelative("betesEnPlusAutrement").intValue = 2;
                n.FindProperty("livrerA").stringValue = "au supermarché";
                n.FindProperty("designation").stringValue = "le gérant du supermarché";
                Phrases(n, "accrochesPresse", "Mon rayon viande est vide.");
                Phrases(n, "accrochesNombre", "J'ai une grosse promotion ce week-end.");
                Phrases(n, "accrochesPrix", "Mes clients ne regardent que le prix.");
            });

        static void Entiers(SerializedObject o, string champ, params int[] valeurs)
        {
            var p = o.FindProperty(champ);
            p.arraySize = valeurs.Length;
            for (int i = 0; i < valeurs.Length; i++) p.GetArrayElementAtIndex(i).intValue = valeurs[i];
        }

        static void Plages(SerializedObject o, string champ, params Vector2Int[] valeurs)
        {
            var p = o.FindProperty(champ);
            p.arraySize = valeurs.Length;
            for (int i = 0; i < valeurs.Length; i++) p.GetArrayElementAtIndex(i).vector2IntValue = valeurs[i];
        }

        static void Phrases(SerializedObject o, string champ, params string[] valeurs)
        {
            var p = o.FindProperty(champ);
            p.arraySize = valeurs.Length;
            for (int i = 0; i < valeurs.Length; i++) p.GetArrayElementAtIndex(i).stringValue = valeurs[i];
        }

        // Sa fiche (copiée d'une fiche du jeu, sinon tirée au hasard), son dialogue, son prefab et ses chiffres.
        static GameObject AcheteurEnGros(string cle, string nom, string ficheModele, string titre, string combien, System.Action<SerializedObject> regler)
        {
            string cheminPrefab = $"Assets/Ranch/Prefabs/NPC/PnjEssai_{cle}.prefab", cheminFiche = $"Assets/Ranch/CreatorPersonnages/Essai_{cle}.asset";
            string cheminGraphe = $"Assets/_Sandbox/VieDesPnj/Dialogues/Graphes/{titre}.asset";
            var deja = AssetDatabase.LoadAssetAtPath<GameObject>(cheminPrefab);
            var g = AssetDatabase.LoadAssetAtPath<GrapheDialogue>(cheminGraphe);
            if (deja && g && deja.GetComponent<NegociationCommercant>()) return deja;
            if (!g) g = CreerDialogueAcheteur(cheminGraphe, titre, combien);
            var fiche = AssetDatabase.LoadAssetAtPath<ProfilPnj>(cheminFiche);
            if (!fiche && ficheModele != null && AssetDatabase.LoadAssetAtPath<ProfilPnj>(ficheModele) && AssetDatabase.CopyAsset(ficheModele, cheminFiche))
            {
                fiche = AssetDatabase.LoadAssetAtPath<ProfilPnj>(cheminFiche);
                fiche.nom = nom;
                fiche.identifiant = System.Guid.NewGuid().ToString("N").Substring(0, 12);
                fiche.porteur = null;
                fiche.dialogue = g;
                EditorUtility.SetDirty(fiche);
                AssetDatabase.SaveAssetIfDirty(fiche);
            }
            if (!fiche) fiche = FicheDeMarchand(cheminFiche, nom, cheminGraphe, g.titre, new (string, string[])[0]);
            if (g.personnage != fiche)
            {
                g.personnage = fiche;
                EditorUtility.SetDirty(g);
                AssetDatabase.SaveAssetIfDirty(g);
                ExportYarn.Ecrire(g);
            }
            var prefab = PrefabDeMarchand(cheminPrefab, $"PnjEssai_{cle}", fiche, nom, contenu => null);
            if (!prefab || prefab.GetComponent<NegociationCommercant>()) return prefab;
            var ouvert = PrefabUtility.LoadPrefabContents(cheminPrefab);
            try
            {
                var n = new SerializedObject(ouvert.AddComponent<NegociationCommercant>());
                regler(n);
                n.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(ouvert, cheminPrefab);
            }
            finally { PrefabUtility.UnloadPrefabContents(ouvert); }
            return AssetDatabase.LoadAssetAtPath<GameObject>(cheminPrefab);
        }

        // Le même accueil que Sam une fois son problème réglé : négocier, combien il en prend, livrer, conclure.
        static GrapheDialogue CreerDialogueAcheteur(string chemin, string titre, string combien)
        {
            var g = ScriptableObject.CreateInstance<GrapheDialogue>();
            g.titre = titre;
            g.projet = AssetDatabase.LoadAssetAtPath<Yarn.Unity.YarnProject>(CheminProjetDialogues);
            GrapheDialogue.Carte Replique(string texte, float x, float y)
            {
                var c = g.Ajouter(GrapheDialogue.TypeCarte.Replique, new Vector2(x, y));
                c.texte = texte;
                return c;
            }
            GrapheDialogue.Carte Faire(string fonction, float x, float y)
            {
                var c = g.Ajouter(GrapheDialogue.TypeCarte.Faire, new Vector2(x, y));
                c.lignes.Add(new GrapheDialogue.Ligne { fonction = fonction });
                return c;
            }
            void Choix(GrapheDialogue.Carte c, string texte, GrapheDialogue.Carte vers) => c.choix.Add(new GrapheDialogue.Choix { texte = texte, suivante = vers.id });

            var fin = g.Ajouter(GrapheDialogue.TypeCarte.Fin, new Vector2(1800f, 500f));
            var selon = g.Ajouter(GrapheDialogue.TypeCarte.Selon, new Vector2(300f, 300f));
            selon.selon = "nego_etat";
            g.Debut.suivante = selon.id;
            var libre = Replique("Salut. Qu'est-ce que je peux faire pour toi ?", 600f, 100f);
            var retard = Replique("Tu m'avais promis des bêtes. Je ne les ai pas toutes eues.", 600f, 400f);
            var attend = Replique("Alors, mes bêtes ? Il m'en manque encore @NegoReste.", 600f, 700f);
            var livre = Replique("Elles sont toutes là.", 600f, 1000f);
            var negocier = Faire("negocier", 1200f, 100f);
            var taille = Replique(combien, 1200f, 400f);
            var autre = Replique("Autre chose ?", 1500f, 300f);
            var conclure = Faire("nego_conclure", 1200f, 1000f);
            var paye = Replique("Belles bêtes. Voilà ton argent.", 1500f, 1000f);
            foreach (var c in new[] { libre, retard, autre }) Choix(c, "J'ai des bêtes à vendre.", negocier);
            foreach (var c in new[] { libre, retard }) Choix(c, "Tu en prends combien ?", taille);
            foreach (var c in new[] { libre, retard, autre }) Choix(c, "Au revoir.", fin);
            Choix(attend, "Elles arrivent.", fin);
            Choix(livre, "Marché conclu.", conclure);
            taille.suivante = autre.id;
            conclure.suivante = paye.id;
            paye.suivante = autre.id;
            void Cas(string valeur, GrapheDialogue.Carte carte) => selon.choix.Add(new GrapheDialogue.Choix { texte = valeur, suivante = carte.id });
            Cas("libre", libre);
            Cas("attend", attend);
            Cas("livre", livre);
            Cas("retard", retard);
            selon.sinon = libre.id;

            AssetDatabase.CreateAsset(g, chemin);
            RangerDialogue(g);
            AssetDatabase.SaveAssets();
            ExportYarn.Ecrire(g);
            Debug.Log($"Ranch : dialogue créé : {chemin} (Ranch > Dialogues).");
            return g;
        }
    }
}
