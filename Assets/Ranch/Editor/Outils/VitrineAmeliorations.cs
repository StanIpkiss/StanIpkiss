using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // LA VITRINE DES AMÉLIORATIONS (2026-11-25, Benjamin : « une scène avec toutes les étapes d'amélioration possibles, les objets, les pâturages,
    // etc., pour que je puisse voir visuellement ») : Assets/Ranch/Scenes/Essais/Ameliorations.unity. Chaque famille en rang, ses étapes de gauche à
    // droite, chacune avec sa pancarte (nom, prix, ce qu'elle contient : lus dans ReglagesRanch et les prefabs quand la scène est construite) ;
    // au bout, ce qui n'a qu'une seule version aujourd'hui. Au Play, John s'y promène. Les véhicules sont exposés (VehiculeEnVitrine).
    // Les prefabs ne sont pas modifiés. « Refaire » la reconstruit (prix et prefabs à jour).
    public static partial class ConstructeurScene
    {
        const string CheminVitrineAmeliorations = "Assets/Ranch/Scenes/Essais/Ameliorations.unity";

        [OutilRanch("Ranch/Essais/TOUT LANCER : la vitrine des améliorations")]
        static void ToutLancerVitrineAmeliorations()
        {
            if (ApresLePlay(ToutLancerVitrineAmeliorations)) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (File.Exists(CheminVitrineAmeliorations))
            {
                EditorSceneManager.OpenScene(CheminVitrineAmeliorations);
                // la première version (2026-11-25) a enregistré des textes cassés : refaite
                var etiquette = Object.FindAnyObjectByType<EtiquetteVitrine>();
                if (!etiquette || string.IsNullOrEmpty(etiquette.Contenu)) ConstruireVitrineAmeliorations();
            }
            else ConstruireVitrineAmeliorations();
            EditorApplication.EnterPlaymode();
        }

        [OutilRanch("Ranch/Essais/Refaire la vitrine des améliorations")]
        static void RefaireVitrineAmeliorations()
        {
            if (ApresLePlay(RefaireVitrineAmeliorations)) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            ConstruireVitrineAmeliorations();
        }

        // Une étape d'une famille : le prefab, ce que dit sa pancarte, et ce qu'on règle sur l'instance.
        class EtapeVitrine
        {
            public string prefab, nom, detail;
            public float rotation;
            // un pâturage ou un bâtiment : posé à son origine (il n'est pas remonté sur le sol)
            public bool auSol;
            public System.Action<GameObject> regler;
        }

        class FamilleVitrine
        {
            public string nom;
            public bool nouvelleRangee;
            public List<EtapeVitrine> etapes = new List<EtapeVitrine>();
        }

        const float DebutRangeeVitrine = -23f, LargeurRangeeVitrine = 46f, EcartEtapes = 1.6f, EcartFamilles = 4f, EcartRangees = 5f;

        static void ConstruireVitrineAmeliorations()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // chargés APRÈS NewScene (elle décharge les assets)
            var reglages = ChargerOuCreerReglages();
            var m = CreerMateriaux();
            ConstruireEnvironnement(m, m.prairie, false);
            Bloc(PrimitiveType.Plane, "Sol", null, new Vector3(0f, 0f, 45f), new Vector3(18f, 1f, 15f), m.prairie);
            var limites = new GameObject("Limites").transform;
            MurInvisible(limites, new Vector3(0f, 2f, 119f), new Vector3(180f, 4f, 1f));
            MurInvisible(limites, new Vector3(0f, 2f, -29f), new Vector3(180f, 4f, 1f));
            MurInvisible(limites, new Vector3(89f, 2f, 45f), new Vector3(1f, 4f, 150f));
            MurInvisible(limites, new Vector3(-89f, 2f, 45f), new Vector3(1f, 4f, 150f));

            var temps = new GameObject("Temps").AddComponent<Temps>();
            Lier(temps, "reglages", reglages);
            ConstruireJourNuit(reglages, temps);
            ConstruireJoueur(m, reglages, new Vector3(0f, 0.05f, -8f), out _, out var mains, out var interaction);
            var interfaceJeu = ConstruireInterface(reglages, out var canvas);
            ConstruireInventaireJoueur(m, reglages, canvas, mains, interfaceJeu);
            ConstruirePoseObjets(m, reglages, mains, interfaceJeu, interaction);
            Lier(interaction, "interfaceJeu", interfaceJeu);
            BrancherClicsInterface();

            float x = DebutRangeeVitrine, z = 0f, profondeur = 0f;
            int etapes = 0;
            foreach (var famille in FamillesVitrine(reglages))
            {
                // les étapes de la famille, instanciées à l'origine pour mesurer leur taille
                var posees = new List<(EtapeVitrine etape, GameObject objet, Bounds boite)>();
                float largeur = 0f, fond = 0f;
                foreach (var etape in famille.etapes)
                {
                    var prefab = TrouverPrefab(etape.prefab);
                    if (!prefab) { Debug.LogWarning($"Vitrine des améliorations : pas de prefab {etape.prefab}."); continue; }
                    var objet = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                    objet.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, etape.rotation, 0f));
                    objet.SetActive(true);
                    etape.regler?.Invoke(objet);
                    if (objet.GetComponentInChildren<Vehicule>(true) || objet.GetComponentInChildren<Remorque>(true)) objet.AddComponent<VehiculeEnVitrine>();
                    var boite = BoiteVitrine(objet);
                    posees.Add((etape, objet, boite));
                    largeur += Mathf.Max(LargeurPancarte, boite.size.x) + EcartEtapes;
                    fond = Mathf.Max(fond, boite.size.z);
                }
                if (posees.Count == 0) continue;

                if (famille.nouvelleRangee || (x > DebutRangeeVitrine && x + largeur > DebutRangeeVitrine + LargeurRangeeVitrine))
                {
                    if (profondeur > 0f) z += profondeur + EcartRangees;
                    profondeur = 0f;
                    // une famille plus large qu'une rangée (les pâturages) : centrée
                    x = largeur > LargeurRangeeVitrine ? -largeur / 2f : DebutRangeeVitrine;
                }
                profondeur = Mathf.Max(profondeur, fond);

                float debut = x;
                foreach (var (etape, objet, boite) in posees)
                {
                    float place = Mathf.Max(LargeurPancarte, boite.size.x), centre = x + place / 2f;
                    // un petit objet est posé sur un socle
                    float socle = !etape.auSol && Mathf.Max(boite.size.x, boite.size.y, boite.size.z) < 1f ? 0.75f : 0f;
                    if (socle > 0f)
                        Bloc(PrimitiveType.Cube, "Socle", null, new Vector3(centre, socle / 2f, z + boite.size.z / 2f),
                            new Vector3(boite.size.x + 0.3f, socle, boite.size.z + 0.3f), m.boisSombre);
                    objet.transform.position += new Vector3(centre - boite.center.x, etape.auSol ? 0f : socle - boite.min.y, z - boite.min.z);
                    bool grand = boite.size.x > 6f;
                    PancarteVitrine(m, grand ? centre - boite.size.x * 0.3f : centre, z - (grand ? 1.2f : 0.7f), grand ? 1.8f : 1f, etape.nom, etape.detail);
                    x += place + EcartEtapes;
                    etapes++;
                }
                // le nom de la famille : derrière les petites, devant (et plus haut) les grandes
                bool grande = fond > 5f;
                TitreVitrine(m, (debut + x - EcartEtapes) / 2f, grande ? z - 2.6f : z + fond + 0.9f, grande ? 3.2f : 2.4f, famille.nom);
                x += EcartFamilles;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(CheminVitrineAmeliorations));
            EditorSceneManager.SaveScene(scene, CheminVitrineAmeliorations);
            Debug.Log($"Vitrine des améliorations : {etapes} étapes -> {CheminVitrineAmeliorations}");
        }

        // Toutes les améliorations du jeu. Une nouvelle étape : une ligne ici.
        static List<FamilleVitrine> FamillesVitrine(ReglagesRanch r)
        {
            var foin = AssetDatabase.LoadAssetAtPath<Nourriture>($"{DossierNourritures}/FoinMoyen.asset");
            T Composant<T>(string prefab) where T : Component { var p = TrouverPrefab(prefab); return p ? p.GetComponentInChildren<T>(true) : null; }
            string Prix(int prix) => $"{prix} $";
            EtapeVitrine E(string prefab, string nom, string detail, float rotation = 0f, bool auSol = false, System.Action<GameObject> regler = null) =>
                new EtapeVitrine { prefab = prefab, nom = nom, detail = detail, rotation = rotation, auSol = auSol, regler = regler };
            FamilleVitrine F(string nom, bool nouvelleRangee, params EtapeVitrine[] liste)
            {
                var f = new FamilleVitrine { nom = nom, nouvelleRangee = nouvelleRangee };
                f.etapes.AddRange(liste);
                return f;
            }
            void Eau(GameObject o) { foreach (var a in o.GetComponentsInChildren<Abreuvoir>(true)) Regler(a, "remplirAuDepart", p => p.boolValue = true); }
            System.Action<GameObject> Foin(int taille) => o =>
            {
                var ratelier = o.GetComponentInChildren<Ratelier>(true);
                Regler(ratelier, "amelioration", p => p.intValue = taille);
                Regler(ratelier, "debugPleinAuLancement", p => p.boolValue = true);
                if (foin) Lier(ratelier, "debugNourriture", foin);
            };
            string Litres(string prefab) { var c = Composant<Recipient>(prefab); return c ? $" · {c.Capacite:0} L" : ""; }
            string EauDe(string prefab) { var a = Composant<Abreuvoir>(prefab); return !a ? "" : a.RelieALaSource ? $" · {a.CapaciteCiterne:0} L + bac" : $" · {a.Capacite:0} L"; }
            string GrainesDe(string prefab) { var c = Composant<Mangeoire>(prefab); return c ? $" · {c.Contenance:0} kg" : ""; }
            // (pas Stockage.NombreCases ni Poulailler.MaxPoules sur un prefab : lus dans leurs champs)
            string Entier(Component c, string champ, string unite)
            {
                var p = c ? new SerializedObject(c).FindProperty(champ) : null;
                return p != null && p.intValue > 0 ? $" · {p.intValue} {unite}" : "";
            }
            string CasesDe(string prefab) => Entier(Composant<Coffre>(prefab), "nombreCases", "cases");
            string PoulesDe(string prefab)
            {
                var c = Composant<Poulailler>(prefab);
                if (!c) return "";
                var so = new SerializedObject(c);
                int max = so.FindProperty("maxPoules")?.intValue ?? 0;
                if (max <= 0) max = so.FindProperty("nids")?.arraySize ?? 0;
                return max > 0 ? $" · {max} poules" : "";
            }
            var brouette = Composant<Brouette>("Brouette");
            var quad = Composant<QuadFoin>("Quad");
            var citerne = Composant<Citerne>("VoitureCiterne");
            var remorque = Composant<Remorque>("Remorque");
            var panier = Composant<Panier>("Panier");

            var familles = new List<FamilleVitrine>
            {
                F("Transport de l'eau", true,
                    E("Seau", "Seau", Prix(r.prixSeau) + Litres("Seau")),
                    E("Bonbonne", "Bonbonne", Prix(r.prixBonbonne) + Litres("Bonbonne")),
                    E("VoitureCiterne", "Voiture citerne", Prix(r.prixCiterne) + (citerne ? $" · {citerne.Capacite:0} L" : ""), 180f, true)),
                F("Transport du foin", false,
                    E("Brouette", "Brouette", Prix(r.prixBrouette) + (brouette ? $" · {brouette.ContenanceSimple:0} de foin" : ""), 180f),
                    E("Brouette", "Brouette moyenne", Prix(r.prixBrouetteMoyenne) + (brouette ? $" · {brouette.ContenanceMoyenne:0} de foin" : ""), 180f, false,
                        o => o.transform.localScale = Vector3.one * 1.15f),
                    E("Quad", "Quad avec remorque", Prix(r.prixQuad) + (quad ? $" · {quad.Capacite:0} de foin" : ""), 180f, true)),
                F("Abreuvoirs de pâturage", true,
                    E("AbreuvoirSimple", "Simple", Prix(r.prixAbreuvoirSimple) + EauDe("AbreuvoirSimple"), 0f, false, Eau),
                    E("AbreuvoirDouble", "Double", Prix(r.prixAbreuvoirDouble) + EauDe("AbreuvoirDouble"), 0f, false, Eau),
                    E("AbreuvoirSource", "Relié à la source", Prix(r.prixAbreuvoirSource) + EauDe("AbreuvoirSource"), 0f, false, Eau)),
                F("Râteliers", false,
                    E("Ratelier", "Petit", "offert" + (Composant<Ratelier>("Ratelier") is { } p ? $" · {p.ContenancePetit:0} de foin" : ""), 0f, false, Foin(0)),
                    E("Ratelier", "Grand", Prix(r.prixGrandRatelier) + (Composant<Ratelier>("Ratelier") is { } g ? $" · {g.ContenanceGrand:0} de foin" : ""), 0f, false, Foin(1))),
                F("Coffres", true,
                    E("CoffrePetit", "Petit", Prix(r.PrixCoffre(0)) + CasesDe("CoffrePetit"), 180f),
                    E("Coffre", "Moyen", Prix(r.PrixCoffre(1)) + CasesDe("Coffre"), 180f),
                    E("CoffreGrand", "Grand", Prix(r.PrixCoffre(2)) + CasesDe("CoffreGrand"), 180f)),
                F("Abreuvoirs de poulailler", false,
                    E("AbreuvoirPoule", "Simple", Prix(r.PrixAbreuvoirPoule(0)) + EauDe("AbreuvoirPoule"), 0f, false, Eau),
                    E("AbreuvoirPouleMoyen", "Moyen", Prix(r.PrixAbreuvoirPoule(1)) + EauDe("AbreuvoirPouleMoyen"), 0f, false, Eau),
                    E("AbreuvoirPouleGrand", "Grand", Prix(r.PrixAbreuvoirPoule(2)) + EauDe("AbreuvoirPouleGrand"), 0f, false, Eau)),
                F("Mangeoires de poulailler", false,
                    E("Mangeoire", "Simple", Prix(r.PrixMangeoire(0)) + GrainesDe("Mangeoire")),
                    E("MangeoireMoyenne", "Moyenne", Prix(r.PrixMangeoire(1)) + GrainesDe("MangeoireMoyenne")),
                    E("MangeoireGrande", "Grande", Prix(r.PrixMangeoire(2)) + GrainesDe("MangeoireGrande"))),
                F("Sacs de graines", false,
                    E("SacGraines5kg", "5 kg", Prix(r.PrixObjet(TypeObjet.SacGraines5))),
                    E("SacGraines10kg", "10 kg", Prix(r.PrixObjet(TypeObjet.SacGraines10))),
                    E("SacGraines20kg", "20 kg", Prix(r.PrixObjet(TypeObjet.SacGraines20)))),
                F("Poulaillers", true,
                    E("PoulaillerPetit", "Petit", Prix(r.PrixPoulailler(1)) + PoulesDe("PoulaillerPetit"), 180f, true),
                    E("PoulaillerMoyen", "Moyen", Prix(r.PrixPoulailler(2)) + PoulesDe("PoulaillerMoyen"), 180f, true),
                    E("PoulaillerGrand", "Grand", Prix(r.PrixPoulailler(3)) + PoulesDe("PoulaillerGrand"), 180f, true)),
            };

            var paturages = F("Pâturages", true);
            for (int i = 1; i <= r.niveauxTerrain.Length; i++)
            {
                var n = r.Niveau(i);
                paturages.etapes.Add(E(NomPrefabTerrain(i), $"Niveau {i}", $"{n.prix} $ · {n.maxBetes} bêtes · {n.taille.x:0} × {n.taille.y:0} m", 0f, true, Eau));
            }


            familles.Add(F("Une seule version aujourd'hui", true,
                E("Panier", "Panier", Prix(r.prixPanier) + (panier ? $" · {panier.Contenance} œufs" : "")),
                E("Lasso", "Lasso", Prix(r.prixLasso)),
                E("Selle", "Selle", Prix(r.prixSelle)),
                E("Licol", "Licol", Prix(r.prixLicol)),
                E("Longe", "Longe", Prix(r.prixLonge)),
                E("Brosse", "Brosse", Prix(r.prixBrosse)),
                E("Armoire", "Armoire", "à la maison", 180f)));
            familles.Add(F("Une seule version aujourd'hui : bâtiments et véhicules", true,
                E("MaisonDepart", "Maison", "avec le terrain", 180f, true),
                E("Grange", "Grange", "stock de foin", 90f, true),
                E("Ecurie", "Écurie", "4 box", 180f, true),
                E("PickUp4x4", "Pick-up", "", 180f, true),
                E("Remorque", "Remorque à bétail", Prix(r.prixRemorqueBetail) + (remorque ? $" · {remorque.PlacesBetes} bêtes" : ""), 180f, true)));
            familles.Add(paturages);   // en dernier : ils barrent toute la largeur
            return familles;
        }

        // La boîte de ce qu'on voit (ni les particules, ni les jets d'eau, ni ce qui est caché).
        static Bounds BoiteVitrine(GameObject objet)
        {
            Physics.SyncTransforms();
            bool premier = true;
            var boite = new Bounds(objet.transform.position, Vector3.one * 0.3f);
            foreach (var r in objet.GetComponentsInChildren<Renderer>())
            {
                if (!(r is MeshRenderer || r is SkinnedMeshRenderer) || !r.enabled || r.bounds.size.sqrMagnitude < 0.000001f) continue;
                if (premier) { boite = r.bounds; premier = false; }
                else boite.Encapsulate(r.bounds);
            }
            return boite;
        }

        const float LargeurPancarte = 1.9f;

        // Une pancarte sur son poteau, tournée vers le sud : le nom, et une ligne (prix, contenance).
        static Transform PancarteVitrine(Materiaux m, float x, float z, float echelle, string nom, string detail)
        {
            var racine = new GameObject($"Pancarte {nom}").transform;
            racine.position = new Vector3(x, 0f, z);
            racine.localScale = Vector3.one * echelle;
            Bloc(PrimitiveType.Cube, "Poteau", racine, new Vector3(0f, 0.2f, 0.03f), new Vector3(0.06f, 0.4f, 0.04f), m.boisSombre, false);
            Bloc(PrimitiveType.Cube, "Planche", racine, new Vector3(0f, 0.55f, 0.02f), new Vector3(LargeurPancarte - 0.1f, 0.5f, 0.03f), m.boisSombre, false);
            TexteVitrine(racine, nom, new Vector3(0f, 0.66f, -0.005f), new Vector2(LargeurPancarte - 0.25f, 0.22f), 2.2f, StyleRanch.CremeClair, true);
            if (!string.IsNullOrEmpty(detail))
                TexteVitrine(racine, detail, new Vector3(0f, 0.43f, -0.005f), new Vector2(LargeurPancarte - 0.25f, 0.17f), 1.6f, StyleRanch.Creme, false);
            return racine;
        }

        // Le nom d'une famille, en grand, sur deux poteaux.
        static Transform TitreVitrine(Materiaux m, float x, float z, float hauteur, string nom)
        {
            var racine = new GameObject($"Titre {nom}").transform;
            racine.position = new Vector3(x, 0f, z);
            float largeur = Mathf.Max(3f, nom.Length * 0.22f + 0.6f);
            foreach (float cote in new[] { -1f, 1f })
                Bloc(PrimitiveType.Cube, "Poteau", racine, new Vector3(cote * (largeur / 2f - 0.15f), hauteur / 2f, 0.05f), new Vector3(0.1f, hauteur, 0.06f), m.boisSombre, false);
            Bloc(PrimitiveType.Cube, "Planche", racine, new Vector3(0f, hauteur, 0.03f), new Vector3(largeur, 0.6f, 0.04f), m.boisSombre, false);
            TexteVitrine(racine, nom, new Vector3(0f, hauteur, -0.005f), new Vector2(largeur - 0.3f, 0.5f), 4f, StyleRanch.CremeClair, true);
            return racine;
        }

        static void TexteVitrine(Transform parent, string contenu, Vector3 position, Vector2 taille, float tailleMax, Color couleur, bool titre)
        {
            var o = new GameObject("Texte");
            o.transform.SetParent(parent, false);
            // (assez en avant de la planche : de loin, le texte clignotait dedans)
            o.transform.localPosition = position + Vector3.back * 0.02f;
            var etiquette = o.AddComponent<EtiquetteVitrine>();
            Regler(etiquette, "contenu", p => p.stringValue = contenu);
            Regler(etiquette, "titre", p => p.boolValue = titre);
            Regler(etiquette, "taille", p => p.vector2Value = taille);
            Regler(etiquette, "tailleMax", p => p.floatValue = tailleMax);
            Regler(etiquette, "couleur", p => p.colorValue = couleur);
            etiquette.Refaire();
        }
    }
}
