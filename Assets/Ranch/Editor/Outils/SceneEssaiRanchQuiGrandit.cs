using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ranch.Editeur
{
    // LE RANCH QUI GRANDIT (2026-12-29, Docs/RanchQuiGrandit.md ; Benjamin : « le joueur, il est tout seul. Et au fur et à mesure, il pourra grandir, donc recruter, etc. […]
    // j'aimerais qu'on puisse tester tout ensemble ») : Essais/RanchQuiGrandit.unity, générée. La carte de la livraison (SceneEssaiLivraison.cs), avec :
    //  - à la place du pâturage, le ranch dans la forêt (SceneEssaiRanchForet.cs), deux morceaux ouverts, un champ de foin mûr ;
    //  - en face, de l'autre côté de la route, le voisin : sa maison, ses trois hommes, son tas de foin vide ;
    //  - en ville, la rue de la boucle (Sam, l'abattoir), un acheteur d'œufs et des hommes à recruter.
    // La carte principale, la forêt seule et la boucle de livraison ne sont pas touchées ; ses fiches de construction sont à elle (« Grandir … »).
    public static partial class ConstructeurScene
    {
        const string CheminGrandir = "Assets/Ranch/Scenes/Essais/RanchQuiGrandit.unity";
        const int VersionGrandir = 1;   // à monter quand la scène générée change (la carte de la livraison comprise)
        internal const string NomMecaniqueGrandir = "Le ranch qui grandit";
        const string MorceauDejaOuvert = "la forêt du sud-ouest";

        // le milieu du ranch : son entrée (30 m au sud) donne sur la route de la livraison, au carrefour du départ (−272, −225)
        static readonly Vector3 PlaceRanchForet = new Vector3(-278f, 0f, -183f);
        // Tout l'ouest de la carte : la forêt du ranch, la cour, le voisin. Le décor de la livraison n'y plante rien.
        static bool DansLeRanchForet(Vector3 p) => p.x < -236f && p.z < -140f;

        [OutilRanch("Ranch/Essais/TOUT LANCER : le ranch qui grandit")]
        static void ToutLancerGrandir() => LancerGrandir(0);

        [OutilRanch("Ranch/Essais/Refaire la scène du ranch qui grandit")]
        static void RefaireGrandir()
        {
            if (ApresLePlay(RefaireGrandir)) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            ConstruireEssaiLivraison(true, true);
        }

        // En jeu dans la scène : tout de suite. Sinon la scène s'ouvre (la première fois elle se fabrique) et le Play part à cette étape.
        internal static void LancerGrandir(int etape)
        {
            FenetreEtapes.OuvrirSur(NomMecaniqueGrandir);
            LivraisonProtegee.ArmeVoulue = true;
            if (Application.isPlaying && EssaiRanchQuiGrandit.Instance) { EssaiRanchQuiGrandit.Instance.Aller(etape); return; }
            if (ApresLePlay(() => LancerGrandir(etape))) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (File.Exists(CheminGrandir)) EditorSceneManager.OpenScene(CheminGrandir);
            var dedans = Object.FindAnyObjectByType<LivraisonProtegee>();
            if ((!File.Exists(CheminGrandir) || !dedans || dedans.version != VersionGrandir) && !ConstruireEssaiLivraison(true, true)) return;
            SessionState.SetInt(EssaiRanchQuiGrandit.CleEtape, etape);
            Debug.Log("Ranch : le ranch qui grandit : Play. John est seul devant sa cabane. État et boutons : fenêtre « Étape par étape » ; journal Logs/Tests/ranch_qui_grandit.txt.");
            EditorApplication.EnterPlaymode();
        }

        // ───── Les prefabs et les fiches, AVANT la nouvelle scène ─────

        static bool PreparerPrefabsGrandir()
        {
            if (!PreparerPrefabsBoucle()) return false;
            foreach (var nom in new[] { NomMaisonDepart, "PoulaillerPetit", PrefabOuvrier, "Panier", "Seau", "SacGraines10kg", "Oeuf", "Source", "Brouette", "TerrainCloture1",
                         "Sapin_Dense_Grand", "Sapin_Ouvert_Grand", "Sapin_Dense_Petit", "Sapin_Ouvert_Petit" })
                if (!TrouverPrefab(nom)) { Debug.LogError($"Le ranch qui grandit : il manque le prefab {nom}."); return false; }
            if (!PnjVoisin() || !PnjAcheteurOeufs()) { Debug.LogError("Le ranch qui grandit : le voisin ou l'acheteur d'œufs n'a pas pu être créé."); return false; }
            return true;
        }

        static GameObject PnjVoisin() => PnjEssai("Voisin", "Hollis Boyd", new[]
        {
            ("Les Hill ont coupé l'eau. Plus rien ne pousse chez moi. Donne-moi du foin, mes gars t'ouvrent la forêt.", new[] { "Voyons ça.", "Plus tard." }),
            ("Alors, tu m'apportes du foin ?", new[] { "Voyons ça.", "Plus tard." }),
        });

        static GameObject PnjAcheteurOeufs() => PnjEssai("ClientOeufs", "Casey Webb", new[]
        {
            ("Des œufs frais ? Je t'en prends tous les jours.", new[] { "Regarde mes œufs.", "Au revoir." }),
            ("Tu m'as apporté des œufs ?", new[] { "Regarde mes œufs.", "Au revoir." }),
        });

        // Ses réglages et ses constructions : à cet essai seulement, créés une fois, jamais écrasés (Benjamin les règle).
        static ReglagesForet ReglagesGrandir(Materiaux m)
        {
            CreerDossier(DossierRanch, "Constructions");
            string chemin = $"{DossierConstructions}/ReglagesRanchQuiGrandit.asset";
            var deja = AssetDatabase.LoadAssetAtPath<ReglagesForet>(chemin);
            if (deja && deja.constructions != null && deja.constructions.Length >= 5) return deja;
            var fiches = new[]
            {
                FicheGrandir("Paturage", PrefabPaturageDuRanch(m), "Pâturage", "le pâturage", "3 bêtes, avec leur eau et leur foin", 300, 4, 40, 3, 0, 0, true, null),
                FicheGrandir("ChampDeFoin", PrefabChampDeFoin(), "Champ de foin", "le champ de foin", "4 bottes par jour : pour tes bêtes, et pour le voisin", 60, 0, 1, 1, 0, 0, false, null),
                FicheGrandir("Poulailler", TrouverPrefab("PoulaillerPetit"), "Poulailler", "le poulailler", "2 poules : des œufs pour tes hommes, et à vendre", 120, 4, 40, 2, 0, 2, false, "Construction Poulailler"),
                FicheGrandir("Logement", AssetDatabase.LoadAssetAtPath<GameObject>($"{DossierPrefabs}/Maisons/Montees/PetiteMaison.prefab"), "Logement", "le logement", "2 lits : deux hommes de plus", 250, 8, 60, 3, 2, 0, false, "Construction Logement"),
                FicheGrandir("Chalet", AssetDatabase.LoadAssetAtPath<GameObject>($"{DossierPrefabs}/Maisons/Montees/GrandeMaison.prefab"), "Chalet", "le chalet", "4 lits : une grande maison pour tes hommes", 900, 24, 180, 6, 4, 0, false, "Construction Chalet"),
            };
            if (System.Array.Exists(fiches, f => !f)) return null;
            var r = deja ? deja : ScriptableObject.CreateInstance<ReglagesForet>();
            if (!deja)
            {
                r.coupsGrandSapin = 20;
                r.coupsPetitSapin = 10;
                r.dureeCoup = 1.3f;
                r.litsDeDepart = 1;
                r.hommesMax = 8;
                r.foretAuVoisin = r.hommesRecrutes = r.hommesPayes = true;
            }
            r.constructions = fiches;
            if (!deja) AssetDatabase.CreateAsset(r, chemin);
            EditorUtility.SetDirty(r);
            AssetDatabase.SaveAssets();
            return r;
        }

        static ConstructionRanch FicheGrandir(string fichier, GameObject modele, string titre, string nom, string description, int prix, int troncs, int coups, int hommes, int lits, int poules, bool demiTour, string icone)
        {
            string chemin = $"{DossierConstructions}/Grandir_{fichier}.asset";
            var deja = AssetDatabase.LoadAssetAtPath<ConstructionRanch>(chemin);
            if (deja) return deja;
            if (!modele) { Debug.LogError($"Le ranch qui grandit : pas de modèle pour « {titre} »."); return null; }
            var c = ScriptableObject.CreateInstance<ConstructionRanch>();
            c.titre = titre;
            c.nom = nom;
            c.description = description;
            c.modele = modele;
            c.image = (icone != null ? IconeDeja(icone) : null) ?? Photographier(modele, $"Construction {titre}");
            c.prix = prix;
            c.troncs = troncs;
            c.coups = coups;
            c.hommesMax = hommes;
            c.lits = lits;
            c.poules = poules;
            c.demiTour = demiTour;
            AssetDatabase.CreateAsset(c, chemin);
            return c;
        }

        static Sprite IconeDeja(string nom)
        {
            var s = AssetDatabase.LoadAssetAtPath<Sprite>($"{DossierGenere}/Icones/{nom}.png");
            return s ? s : null;
        }

        // ───── La carte ─────

        class LieuxGrandir
        {
            public LieuxBoucle ville;
            public RanchEnForet ranch;
            public ReglagesForet reglages;
            public Transform john, versLePC, versLeVoisin, versLaVille;
        }

        // Avant les routes, comme les lieux de la boucle : le ranch, le voisin, la ville.
        static LieuxGrandir ConstruireLieuxGrandir(Materiaux m, ReglagesRanch reglages, Scene scene)
        {
            var l = new LieuxGrandir { ville = new LieuxBoucle { essai = new GameObject("Essai de la négociation").AddComponent<EssaiNegociation>() }, reglages = ReglagesGrandir(m) };
            if (!l.reglages) return null;

            // ───── le ranch ─────
            TasDeFoin tasDuRanch = null;
            ConstruireAilleurs(scene, PlaceRanchForet, () =>
            {
                // pas d'arbre sur la route et devant l'entrée, ni sur la première route de la livraison
                l.ranch = PoserLeRanchEnForet(m, scene, l.reglages, MorceauDejaOuvert, p => p.y < -32f || p.x > 38f);
                if (l.ranch != null) tasDuRanch = GarnirLeRanchForet(m, scene, l);
            });
            if (l.ranch == null) return null;
            l.ranch.devantPC += PlaceRanchForet;

            ConstruireLeVoisin(m, reglages, scene, l, tasDuRanch);

            // ───── la ville ─────
            ConstruireVilleBoucle(m, reglages, scene, l.ville);
            ConstruireAilleurs(scene, PlaceDeLaVille, () => PoserAcheteurOeufs(m, reglages, scene));
            var recrues = new[] { ("Boone", 26, -8.2f, 17f), ("Clint", 27, -7.1f, 17f), ("Mason", 28, -6f, 17f), ("Nate", 23, 8.6f, 17.4f), ("Tom", 24, 9.8f, 17.4f), ("Dean", 25, 11f, 17.4f) };
            foreach (var (nom, graine, x, z) in recrues)
                SalarieDeLaBoucle(reglages, scene, nom, graine, PlaceDeLaVille + new Vector3(x, x < 0f ? 0.12f : 0.03f, z), Vector3.back);
            l.versLaVille = Repere("Vers la ville (essai)", PlaceDeLaVille + new Vector3(-2f, 0.17f, 15.6f), Vector3.forward);

            // la saison et le vent de la carte : la couleur et le mouvement de l'herbe et des sapins
            Lier(new GameObject("Saison").AddComponent<Saison>(), "reglages", reglages);
            new GameObject("Vent").AddComponent<Vent>();
            return l;
        }

        static Transform Repere(string nom, Vector3 ou, Vector3 face)
        {
            var t = Vide(nom, null, ou);
            t.rotation = Quaternion.LookRotation(face);
            return t;
        }

        static GameObject PoserIci(Scene scene, GameObject modele, string nom, Vector3 position, float angle)
        {
            if (!modele) { Debug.LogError($"Le ranch qui grandit : il manque le prefab pour « {nom} »."); return null; }
            var o = (GameObject)PrefabUtility.InstantiatePrefab(modele, scene);
            o.name = nom;
            o.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, angle, 0f));
            return o;
        }

        // Ce qui s'ajoute au ranch de la forêt (autour de zéro) : le champ, le tas de foin, l'eau, de quoi nettoyer, ses deux outils.
        static TasDeFoin GarnirLeRanchForet(Materiaux m, Scene scene, LieuxGrandir l)
        {
            var champ = PoserIci(scene, PrefabChampDeFoin(), "Le champ de foin", new Vector3(-20f, 0f, -20f), 0f);
            Regler(champ.GetComponent<ChampDeFoin>(), "murAuDepart", p => p.boolValue = true);
            var tas = PoserIci(scene, PrefabTasDeFoin(m), "Le tas de foin", new Vector3(-7.4f, 0f, -25.6f), 90f).GetComponent<TasDeFoin>();
            Lier(tas, "zone", l.ranch.zone);
            PoserIci(scene, TrouverPrefab("Source"), "Source", new Vector3(8.6f, 0f, -20.2f), 0f);
            PoserIci(scene, TrouverPrefab("Seau"), "Seau", new Vector3(6.9f, 0.02f, -18.6f), 0f);
            PoserIci(scene, PrefabBacCompost(m), "Bac à compost", new Vector3(-28f, 0f, -28.4f), 0f);
            PoserIci(scene, TrouverPrefab("Brouette"), "Brouette", new Vector3(-25f, 0f, -28.2f), 0f);
            PoserIci(scene, PrefabFourche(m), "Fourche", new Vector3(-22f, 0.03f, -28f), 20f);
            PoserIci(scene, PrefabFauxDeJohn(m), "Faux", new Vector3(-11.6f, 0.03f, -21.4f), 160f);
            PoserIci(scene, PrefabMarteauDeJohn(m), "Marteau", new Vector3(3.4f, 0.03f, -21f), 35f);
            l.ranch.lasso.transform.position = new Vector3(-3.6f, 0.05f, -22f);
            Lier(l.ranch.foret, "modeleFaux", PrefabFaux(m));
            l.john = Repere("John au départ", new Vector3(0f, 0.05f, -27.2f), Vector3.forward);
            var devant = l.ranch.regardPC;
            devant.y = 0f;
            l.versLePC = Repere("Devant le PC (essai)", l.ranch.devantPC, devant);
            return tas;
        }

        // En face de l'entrée, de l'autre côté de la route (repère du monde).
        static void ConstruireLeVoisin(Materiaux m, ReglagesRanch reglages, Scene scene, LieuxGrandir l, TasDeFoin tasDuRanch)
        {
            var maison = PoserIci(scene, AssetDatabase.LoadAssetAtPath<GameObject>($"{DossierPrefabs}/Maisons/Montees/PetiteMaison.prefab"), "La maison du voisin", new Vector3(-300f, 0f, -256f), 0f);
            if (maison)
            {
                // la façade vers la route, son devant à z −249
                var boite = BoiteVitrine(maison);
                maison.transform.position += new Vector3(-300f - boite.center.x, 0f, -249f - boite.max.z);
            }
            var voisin = PoserIci(scene, PnjVoisin(), "Le voisin (Hollis Boyd)", new Vector3(-288f, 0f, -240.5f), 0f);
            voisin.AddComponent<MenuVoisin>().Configurer(reglages, "Chez Hollis Boyd", TrouverPrefab("Vache").GetComponent<Bovin>(), TrouverPrefab("Taureau").GetComponent<Bovin>(),
                IconeDeja("Morceau de forêt") ?? Photographier(TrouverPrefab("Sapin_Dense_Grand"), "Morceau de forêt"), IconeDeja("VeauFemelle"), IconeDeja("VeauMale"));
            l.versLeVoisin = Repere("Chez le voisin (essai)", new Vector3(-288f, 0.05f, -237.6f), Vector3.back);

            var chezEux = Repere("Les hommes du voisin", new Vector3(-281f, 0f, -245f), Vector3.forward);
            var tasDuVoisin = PoserIci(scene, PrefabTasDeFoin(m), "Le tas de foin du voisin", new Vector3(-272f, 0f, -250f), 0f).GetComponent<TasDeFoin>();
            var noms = new[] { "Wes", "Gus", "Ned" };
            var hommes = new Employe[noms.Length];
            for (int i = 0; i < noms.Length; i++)
                hommes[i] = SalarieDeLaBoucle(reglages, scene, noms[i], 61 + i, chezEux.position + new Vector3((i - 1) * 1.3f, 0f, 0f), Vector3.forward);
            var equipe = new GameObject("L'équipe du voisin").AddComponent<EquipeVoisin>();
            Regler(equipe, "hommes", p => { p.arraySize = hommes.Length; for (int i = 0; i < hommes.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = hommes[i]; });
            Lier(equipe, "chezEux", chezEux);
            Lier(equipe, "tasDuRanch", tasDuRanch);
            Lier(equipe, "tasDuVoisin", tasDuVoisin);

            // un champ sec à côté : plus rien ne pousse chez lui
            var sec = MateriauExistant("ChampSec", new Color(0.55f, 0.47f, 0.31f));
            Bloc(PrimitiveType.Cube, "Champ sec du voisin", null, new Vector3(-258f, 0.012f, -262f), new Vector3(22f, 0.02f, 18f), sec, false);
        }

        // L'acheteur d'œufs, derrière son comptoir, à gauche de la boutique de Sam (repère de la ville).
        static void PoserAcheteurOeufs(Materiaux m, ReglagesRanch reglages, Scene scene)
        {
            PoserIci(scene, PrefabComptoirOeufs(m), "Le comptoir à œufs", new Vector3(-12.5f, 0f, 17.4f), 180f);
            var pnj = PoserIci(scene, PnjAcheteurOeufs(), "L'acheteur d'œufs (Casey Webb)", new Vector3(-12.5f, 0f, 18.5f), 180f);
            pnj.AddComponent<AcheteurOeufs>().Configurer(reglages, "Œufs frais", 20, IconeDeja("Panier"));
        }

        // Quand John, l'interface, son pick-up et sa remorque sont là.
        static void FinirGrandir(LieuxGrandir l, ReglagesRanch reglages, Scene scene, Temps temps, Transform canvas, GameObject pickUp, GameObject remorque)
        {
            ConstruireAffichageHeure(temps);
            BrancherLaCabane(l.ranch, canvas, temps, reglages);
            BrancherLeCommercant(l.ville, pickUp, remorque);
            var nego = l.ville.essai;
            Regler(nego, "sansTroupeau", p => p.boolValue = true);
            Regler(nego, "argentDepart", p => p.intValue = 700);
            Regler(nego, "heure", p => p.floatValue = 7f);

            var essai = new GameObject("Essai du ranch qui grandit").AddComponent<EssaiRanchQuiGrandit>();
            Lier(essai, "foret", l.ranch.foret);
            Lier(essai, "poulailler", l.ranch.poulailler);
            Lier(essai, "modelePanier", TrouverPrefab("Panier").GetComponent<Panier>());
            Lier(essai, "modeleSeau", TrouverPrefab("Seau").GetComponent<Recipient>());
            Lier(essai, "modeleSac", TrouverPrefab("SacGraines10kg").GetComponent<SacGraines>());
            Lier(essai, "auRanch", l.john);
            Lier(essai, "auPC", l.versLePC);
            Lier(essai, "chezLeVoisin", l.versLeVoisin);
            Lier(essai, "enVille", l.versLaVille);
            Regler(essai, "ordre", p => { p.arraySize = l.ranch.ordre.Count; for (int i = 0; i < l.ranch.ordre.Count; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = l.ranch.ordre[i]; });
            var champs = new[] { "paturage", "champ", "poulaillerDePlus", "logement", "chalet" };
            for (int i = 0; i < champs.Length; i++) Lier(essai, champs[i], l.reglages.constructions[i]);
            EditorUtility.SetDirty(essai);

            // du sol partout où l'on marche, et rien au milieu des places où John arrive
            Physics.SyncTransforms();
            foreach (var t in new[] { l.john, l.versLePC, l.versLeVoisin, l.versLaVille })
            {
                if (!Physics.Raycast(t.position + Vector3.up * 1.5f, Vector3.down, 10f)) Debug.LogError($"Le ranch qui grandit : pas de sol à « {t.name} » !");
                foreach (var c in Physics.OverlapCapsule(t.position + Vector3.up * 0.5f, t.position + Vector3.up * 1.6f, 0.3f, ~0, QueryTriggerInteraction.Ignore))
                    Debug.LogWarning($"Le ranch qui grandit : « {c.name} » est sur « {t.name} ».");
            }
            foreach (float x in new[] { -30f, 0f, 30f })
                foreach (float z in new[] { -45f, -30f, 0f, 30f })
                    if (!Physics.Raycast(PlaceRanchForet + new Vector3(x, 40f, z), Vector3.down, 60f)) Debug.LogError($"Le ranch qui grandit : pas de sol au ranch, en ({x}, {z}) !");
        }

        // ───── Les objets de l'essai (prefabs créés une fois, jamais écrasés) ─────

        // Le petit pâturage (3 bêtes) : une variante de TerrainCloture1, avec le fumier et l'herbe qu'on broute.
        static GameObject PrefabPaturageDuRanch(Materiaux m) => PrefabModele("PaturageDuRanch", () =>
        {
            var o = (GameObject)PrefabUtility.InstantiatePrefab(TrouverPrefab("TerrainCloture1"));
            o.name = "PaturageDuRanch";
            var fumier = o.GetComponentInChildren<Paturage>(true).gameObject.AddComponent<FumierPaturage>();
            Lier(fumier, "fumier", FicheFumier());
            Lier(fumier, "modeleTas", PrefabTasFumier().GetComponent<TasFumier>());
            var herbe = PrefabHerbeDessinee();
            if (herbe) Lier(fumier.GetComponent<HerbePaturage>(), "modele", herbe.GetComponent<HerbeDessinee>());
            return o.transform;
        }, DossierPaturages);

        // Une touffe : une quarantaine de brins fins sur 2 × 2 m, hauts d'environ 1 m (le champ l'abaisse quand elle est coupée).
        static Mesh MaillageTouffe(int n)
        {
            var f = new Facettes($"TouffeFoin{n}");
            var hasard = new System.Random(300 + n);
            float H(float demi) => ((float)hasard.NextDouble() * 2f - 1f) * demi;
            for (int i = 0; i < 42; i++)
            {
                var pied = new Vector3(H(0.98f), -0.02f, H(0.98f));
                float haut = 0.8f + 0.35f * (float)hasard.NextDouble();
                f.Tube(pied, pied + new Vector3(H(0.2f), haut, H(0.2f)), 0.05f + 0.025f * (float)hasard.NextDouble(), 0.004f, 3, 0, 0);
            }
            return f.Enregistrer();
        }

        static GameObject PrefabChampDeFoin() => PrefabModele("ChampDeFoin", () =>
        {
            const int colonnes = 7, lignes = 6;
            const float cote = 2f;
            var taille = new Vector2(colonnes * cote, lignes * cote);
            var t = new GameObject("ChampDeFoin").transform;
            var terre = Bloc(PrimitiveType.Quad, "Terre", t, new Vector3(0f, 0.035f, 0f), new Vector3(taille.x, taille.y, 1f), MateriauExistant("TerreChamp", new Color(0.42f, 0.33f, 0.2f)), false);
            terre.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            terre.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var foin = MateriauExistant("FoinSurPied", Color.white);
            var formes = new[] { MaillageTouffe(1), MaillageTouffe(2), MaillageTouffe(3) };
            var hasard = new System.Random(12);
            var touffes = new Renderer[colonnes * lignes];
            for (int i = 0; i < touffes.Length; i++)
            {
                var o = ObjetMaillage("Touffe", t, formes[hasard.Next(formes.Length)], foin, foin);
                o.transform.localPosition = new Vector3((i % colonnes - (colonnes - 1) / 2f) * cote, 0.03f, (i / colonnes - (lignes - 1) / 2f) * cote);
                o.transform.localRotation = Quaternion.Euler(0f, 90f * hasard.Next(4), 0f);
                touffes[i] = o.GetComponent<Renderer>();
                touffes[i].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            t.gameObject.AddComponent<ChampDeFoin>().Configurer(taille, touffes);
            var d = t.gameObject.AddComponent<Deplacable>();
            Regler(d, "nom", p => p.stringValue = "le champ de foin");
            Regler(d, "centreEmprise", p => p.vector2Value = Vector2.zero);
            Regler(d, "emprise", p => p.vector2Value = taille);
            Regler(d, "description", p => p.stringValue = "Fauché, il repousse en un jour : 4 bottes.");
            Lier(d, "image", Photographier(t.gameObject, "Element le champ de foin", copie =>
            {
                var bloc = new MaterialPropertyBlock();
                bloc.SetColor("_BaseColor", new Color(0.86f, 0.7f, 0.33f));
                foreach (var r in copie.GetComponentsInChildren<Renderer>()) if (r.name == "Touffe") r.SetPropertyBlock(bloc);
            }));
            return t;
        }, "Paturage");

        // Un plancher bas : sa place se voit même vide. Les bottes sont celles du support d'un pâturage (même modèle, même matière).
        static GameObject PrefabTasDeFoin(Materiaux m) => PrefabModele("TasDeFoin", () =>
        {
            var t = new GameObject("TasDeFoin").transform;
            for (int i = 0; i < 9; i++) Bloc(PrimitiveType.Cube, "Planche", t, new Vector3(-2.12f + i * 0.53f, 0.03f, 0f), new Vector3(0.4f, 0.05f, 2.4f), m.boisSombre, false);
            foreach (float x in new[] { -2.3f, 2.3f })
                foreach (float z in new[] { -1.2f, 1.2f }) Bloc(PrimitiveType.Cube, "Piquet", t, new Vector3(x, 0.35f, z), new Vector3(0.1f, 0.7f, 0.1f), m.boisRatelier, false);
            var corps = t.gameObject.AddComponent<BoxCollider>();
            corps.enabled = false;
            var support = new SerializedObject(PrefabSupportFoinSeul(m).GetComponent<SupportFoin>());
            var modele = support.FindProperty("modele")?.objectReferenceValue as TextAsset;
            if (!modele) modele = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Ranch/Modeles/Foin/BotteFoin.bytes");
            var botte = support.FindProperty("botte")?.objectReferenceValue as MeshFilter;
            var matiere = botte && botte.TryGetComponent<MeshRenderer>(out var r) ? r.sharedMaterial : null;
            t.gameObject.AddComponent<TasDeFoin>().Configurer(modele, matiere ? matiere : m.foin, corps);
            var d = t.gameObject.AddComponent<Deplacable>();
            Regler(d, "nom", p => p.stringValue = "le tas de foin");
            Regler(d, "centreEmprise", p => p.vector2Value = Vector2.zero);
            Regler(d, "emprise", p => p.vector2Value = new Vector2(4.8f, 2.6f));
            Regler(d, "description", p => p.stringValue = "Le foin que tu as fauché : une botte par 240 kg.");
            Lier(d, "image", IconeDeja("Foin") ?? Photographier(t.gameObject, "Element le tas de foin"));
            return t;
        }, "Paturage");

        // La lame, courbée en deux segments : le tranchant part de la tête, le dos plus épais.
        static void LameDeFaux(Facettes f, Vector3 tete, Vector3 long_, Vector3 large, Vector3 epais)
        {
            var points = new[] { (0f, 0f, 0.075f), (0.4f, 0.03f, 0.065f), (0.78f, 0.12f, 0.006f) };   // (le long, le recul du dos, la largeur)
            for (int i = 0; i < 2; i++)
            {
                Vector3 P(int k, float cote, float e) => tete + long_ * points[k].Item1 - large * points[k].Item2 + large * (points[k].Item3 * cote) + epais * e;
                f.Bloc8(1, P(i, 0f, -0.004f), P(i, 1f, -0.0015f), P(i, 1f, 0.0015f), P(i, 0f, 0.004f),
                           P(i + 1, 0f, -0.004f), P(i + 1, 1f, -0.0015f), P(i + 1, 1f, 0.0015f), P(i + 1, 0f, 0.004f));
            }
        }

        // La faux d'un homme (accrochée à sa main droite) : pivot à la main, manche sur +Y, la lame part vers +Z au bout.
        static GameObject PrefabFaux(Materiaux m) => PrefabModele("Faux", () =>
        {
            var t = new GameObject("Faux").transform;
            var f = new Facettes("Faux");
            var tete = new Vector3(0f, 1.42f, 0f);
            f.Tube(new Vector3(0f, -0.12f, 0f), tete, 0.021f, 0.018f, 6, 0, 0);
            f.Tube(new Vector3(0f, 0.45f, 0f), new Vector3(0f, 0.47f, 0.15f), 0.015f, 0.017f, 6, 0, 0);   // (la poignée)
            LameDeFaux(f, tete, Vector3.forward, new Vector3(-0.65f, 0.76f, 0f), new Vector3(-0.76f, -0.65f, 0f));
            ObjetMaillage("Forme", t, f.Enregistrer(), m.boisRatelier, m.metal);
            return t;
        }, "Objets");

        // La même dans les mains de John : la tête au point zéro, le manche vers lui (−Z), la lame vers sa gauche, à plat.
        static GameObject PrefabFauxDeJohn(Materiaux m) => PrefabModele("FauxDeJohn", () =>
        {
            var racine = new GameObject("FauxDeJohn");
            var t = racine.transform;
            var f = new Facettes("FauxDeJohn");
            f.Tube(new Vector3(0f, 0f, -1.5f), Vector3.zero, 0.021f, 0.018f, 6, 0, 0);
            f.Tube(new Vector3(0f, 0f, -0.95f), new Vector3(0f, 0.14f, -0.95f), 0.015f, 0.017f, 6, 0, 0);
            LameDeFaux(f, Vector3.zero, Vector3.left, Vector3.forward, Vector3.up);
            ObjetMaillage("Forme", t, f.Enregistrer(), m.boisRatelier, m.metal);
            var prise = racine.AddComponent<BoxCollider>();
            prise.center = new Vector3(-0.3f, 0.04f, -0.72f);
            prise.size = new Vector3(0.95f, 0.16f, 1.7f);
            var image = Photographier(racine, "Faux", copie => copie.transform.rotation = Quaternion.Euler(-60f, 35f, 0f));
            racine.AddComponent<OutilDuJoueur>().Configurer(GenreOutil.Faux, new Vector3(0.15f, -0.62f, 1.45f), new Vector3(14f, -6f, 0f), 0.85f,
                new Vector3(0.05f, -0.35f, 0.15f), new Vector3(0f, 48f, 0f), new Vector3(0f, -52f, 0f), image, prise);
            // la main droite au bout du manche, la gauche vers le milieu (comme la fourche)
            racine.AddComponent<PriseEnMain>().Regler(null, new Vector3(0.05f, -0.03f, -1.38f), new Vector3(-0.04f, 0f, -1.32f), true, new Vector3(-0.05f, -0.03f, -0.98f));
            return t;
        }, "Objets");

        static GameObject PrefabMarteauDeJohn(Materiaux m) => PrefabModele("MarteauDeJohn", () =>
        {
            var racine = new GameObject("MarteauDeJohn");
            var t = racine.transform;
            ObjetMaillage("Forme", t, PrefabMarteau(m).GetComponentInChildren<MeshFilter>(true).sharedMesh, m.boisRatelier, m.metal);
            var prise = racine.AddComponent<BoxCollider>();
            prise.center = new Vector3(0f, 0.11f, -0.01f);
            prise.size = new Vector3(0.14f, 0.42f, 0.26f);
            var image = Photographier(racine, "Marteau", copie => copie.transform.rotation = Quaternion.Euler(0f, 60f, -25f));
            racine.AddComponent<OutilDuJoueur>().Configurer(GenreOutil.Marteau, new Vector3(0.28f, -0.32f, 0.55f), new Vector3(25f, -10f, 0f), 0.6f,
                new Vector3(0.28f, -0.45f, 0.25f), new Vector3(-50f, 0f, 0f), new Vector3(35f, 0f, 0f), image, prise);
            racine.AddComponent<PriseEnMain>().Regler(null, new Vector3(0.06f, 0f, -0.04f), new Vector3(-0.04f, 0.01f, 0.03f), false, Vector3.zero);
            return t;
        }, "Objets");

        // Un comptoir de planches, son auvent rayé, deux paniers dessus. Devant : +Z.
        static GameObject PrefabComptoirOeufs(Materiaux m) => PrefabModele("ComptoirOeufs", () =>
        {
            var t = new GameObject("ComptoirOeufs").transform;
            Bloc(PrimitiveType.Cube, "Caisse", t, new Vector3(0f, 0.45f, 0f), new Vector3(2.2f, 0.9f, 0.6f), m.boisRatelier);
            Bloc(PrimitiveType.Cube, "Plateau", t, new Vector3(0f, 0.93f, 0f), new Vector3(2.4f, 0.06f, 0.75f), m.boisSombre, false);
            foreach (float x in new[] { -1.12f, 1.12f }) Bloc(PrimitiveType.Cube, "Montant", t, new Vector3(x, 1.2f, -0.25f), new Vector3(0.08f, 2.4f, 0.08f), m.boisSombre);
            var clair = MateriauExistant("AuventClair", new Color(0.92f, 0.88f, 0.78f));
            var rouge = MateriauExistant("AuventRouge", new Color(0.62f, 0.2f, 0.16f));
            var auvent = Vide("Auvent", t, new Vector3(0f, 2.38f, 0.1f));
            auvent.localRotation = Quaternion.Euler(14f, 0f, 0f);
            for (int i = 0; i < 8; i++) Bloc(PrimitiveType.Cube, "Bande", auvent, new Vector3((i - 3.5f) * 0.32f, 0f, 0f), new Vector3(0.32f, 0.04f, 1.4f), i % 2 == 0 ? rouge : clair, false);
            var coquille = TrouverPrefab("Oeuf").GetComponentInChildren<MeshRenderer>(true);
            foreach (float x in new[] { -0.6f, 0.55f })
            {
                Bloc(PrimitiveType.Cylinder, "Panier", t, new Vector3(x, 1.02f, 0.08f), new Vector3(0.42f, 0.07f, 0.42f), m.foin, false);
                for (int i = 0; i < 7; i++)
                {
                    float a = i * Mathf.PI / 3f, d = i == 6 ? 0f : 0.12f;
                    Bloc(PrimitiveType.Sphere, "Œuf", t, new Vector3(x + Mathf.Cos(a) * d, 1.12f, 0.08f + Mathf.Sin(a) * d), new Vector3(0.075f, 0.1f, 0.075f), coquille ? coquille.sharedMaterial : clair, false);
                }
            }
            return t;
        }, "Commerces");
    }
}
