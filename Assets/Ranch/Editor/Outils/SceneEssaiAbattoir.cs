using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // LE GRAND ABATTOIR de la scène de la négociation (2026-12-21, Docs/Abattoir.md) : le seul point de livraison des bêtes de Sam et du supermarché (AbattoirCentral).
    //  - le bâtiment, le long de la même rue que Sam, 60 m plus à l'est : dedans, à l'ouest, la chambre froide et sa porte de service ;
    //  - à l'est, l'enclos et son quai : son employé attend à la barrière ;
    //  - à l'ouest, la cour : le camion garé, l'arrière près de la porte de service, ses deux livreurs à côté ;
    //  - la tournée : la rue vers l'ouest (à droite : z 13,4), arrêt devant chez Sam, demi-tour au bout, retour par l'autre voie (z 10).
    public static partial class ConstructeurScene
    {
        const float XAbattoir = 60f, FacadeAbattoir = 21f;
        static readonly Vector2 LocalAbattoir = new Vector2(16f, 12f), EnclosAbattoir = new Vector2(26f, 12f);   // (36 bêtes : la plus grosse commande du supermarché)

        // Ses trois employés : fiche, corps et dialogue de base ; créés s'ils manquent, jamais retouchés.
        static GameObject[] EmployesDeLAbattoir() => new[]
        {
            PnjEssai("AbattoirReception", "Employé de l'abattoir", new[] { ("Amène tes bêtes ici, on s'occupe du reste.", new[] { "D'accord." }) }),
            PnjEssai("AbattoirChauffeur", "Chauffeur de l'abattoir", new[] { ("J'ai des caisses à livrer en ville.", new[] { "Bonne route." }) }),
            PnjEssai("AbattoirLivreur", "Livreur de l'abattoir", new[] { ("On livre les commerçants du coin.", new[] { "D'accord." }) }),
        };

        // La porte de service dans le mur de gauche du local, et la chambre froide derrière une cloison (aussi à l'abattoir de la carte : AbattoirCarte).
        static void PorteDeServiceAbattoir(Transform batiment, float l, float p)
        {
            const float Bas = 5f, Haut = 7.2f, H = 4.2f, HautPorte = 2.6f, E = 0.25f;
            var ancien = batiment.Find("Mur gauche");
            var mur = ancien.GetComponent<Renderer>().sharedMaterial;
            Object.DestroyImmediate(ancien.gameObject);
            Bloc(PrimitiveType.Cube, "Mur gauche (devant)", batiment, new Vector3(-l / 2f, H / 2f, Bas / 2f), new Vector3(E, H, Bas), mur);
            Bloc(PrimitiveType.Cube, "Mur gauche (derrière)", batiment, new Vector3(-l / 2f, H / 2f, (Haut + p) / 2f), new Vector3(E, H, p - Haut), mur);
            Bloc(PrimitiveType.Cube, "Au-dessus de la porte de service", batiment, new Vector3(-l / 2f, (H + HautPorte) / 2f, (Bas + Haut) / 2f), new Vector3(E, H - HautPorte, Haut - Bas), mur);
            Bloc(PrimitiveType.Cube, "Cloison de la chambre froide", batiment, new Vector3(-4.6f, H / 2f, p / 2f), new Vector3(0.15f, H, p), MateriauExistant("EtalBlanc", new Color(0.88f, 0.88f, 0.86f)));
        }

        // Rend son enclos. « rayonSupermarche » null : pas de supermarché (la boucle complète, SceneEssaiBoucle.cs).
        static Transform ConstruireAbattoir(Materiaux m, ReglagesRanch reglages, UnityEngine.SceneManagement.Scene scene, EssaiNegociation essai, VitrineBoucherie vitrineSam, VitrineBoucherie rayonSupermarche)
        {
            float l = LocalAbattoir.x, p = LocalAbattoir.y;
            Bloc(PrimitiveType.Cube, "Trottoir", null, new Vector3(XAbattoir, 0.06f, 18.5f), new Vector3(l + 4f, 0.12f, 5f), MateriauExistant("TrottoirEssai", new Color(0.62f, 0.6f, 0.56f)));
            var batiment = ConstruireLocalBoucherie(m, new Vector3(XAbattoir, 0f, FacadeAbattoir), out _, out _, "Abattoir", l, p);

            PorteDeServiceAbattoir(batiment, l, p);
            var froid = PileDeCaisses("Chambre froide (caisses prêtes)", batiment, new Vector3(-6.3f, 0.12f, 0.7f), Quaternion.identity, 4);

            var enclos = PoserEnclosVente("Enclos de l'abattoir", new Vector3(XAbattoir + l / 2f + 3f + EnclosAbattoir.x / 2f, 0f, 25f), EnclosAbattoir, 36);
            var quai = enclos.GetComponentInChildren<QuaiLivraison>();

            Transform Poser(GameObject prefab, string nom, Vector3 position, Vector3 face)
            {
                var objet = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                objet.name = nom;
                objet.transform.SetPositionAndRotation(position, Quaternion.LookRotation(face));
                return objet.transform;
            }
            var employes = EmployesDeLAbattoir();
            var reception = Poser(employes[0], "Employé de la barrière (abattoir)",
                enclos.TransformPoint(new Vector3(EnclosAbattoir.x / 2f + 0.9f, 0f, EnclosAbattoir.y / 2f - 0.5f)), quai.transform.forward);   // (du côté du portillon arrière, 19 m à faire au lieu de 31, et du bouton de la remorque, à gauche depuis le 2026-12-23)
            var livreurs = new[]
            {
                Poser(employes[1], "Chauffeur (abattoir)", new Vector3(50.6f, 0f, 22.4f), Vector3.left),
                Poser(employes[2], "Livreur (abattoir)", new Vector3(50.6f, 0f, 24f), Vector3.left),
            };
            var placeCamion = new Vector3(47.5f, 0f, 24.8f);
            Bloc(PrimitiveType.Cube, "Cour (gravier)", null, new Vector3(41f, 0.008f, 26f), new Vector3(19f, 0.016f, 19f), MateriauExistant("Gravier", new Color(0.55f, 0.52f, 0.47f)), false);
            var camion = Poser(PrefabCamionViande(reglages), "Camion de l'abattoir", placeCamion, Vector3.back);

            // ───── la tournée chez Sam ─────
            var racine = new GameObject("Grand abattoir").transform;
            Transform[] Trajet(string nom, params (float x, float z)[] points)
            {
                var parent = Vide(nom, racine, Vector3.zero);
                var liste = new Transform[points.Length];
                for (int i = 0; i < points.Length; i++) liste[i] = Vide($"{i + 1:00}", parent, new Vector3(points[i].x, 0f, points[i].z));
                return liste;
            }
            var aller = Trajet("Tournée : vers Sam", (47.3f, 18.8f), (44f, 14.6f), (38f, 13.4f), (28f, 13.4f), (18f, 13.4f), (9f, 14f), (2f, 14.3f));
            // (demi-tour juste après chez Sam, entre sa boutique et la maison : 114 m au lieu de 193)
            var retour = Trajet("Tournée : retour", (-3f, 14.2f), (-9.3f, 18.2f), (-12f, 18.9f), (-15.5f, 17.6f), (-17.4f, 14.4f), (-16.8f, 10.7f), (-13.9f, 8.2f), (-4f, 10f), (6f, 10f), (14f, 10f), (24f, 10.3f), (30f, 13f), (33f, 18.5f), (33.6f, 25f), (36f, 31f), (40.5f, 33.6f), (45f, 32f), (47.3f, 28.5f), (placeCamion.x, placeCamion.z));
            // le supermarché, à l'est : la voie de droite (z 10), demi-tour après lui (le même qu'après chez Sam, retourné), et il se gare dans l'autre sens, comme
            // chez Sam ; pour rentrer, toute la rue vers l'ouest, et la cour par son côté
            const float xs = XSupermarche;
            var allerSuper = Trajet("Tournée : vers le supermarché", (47.6f, 19.5f), (48.8f, 14.6f), (52f, 11.2f), (57f, 10f), (70f, 10f), (90f, 10f), (110f, 10f), (130f, 10f), (150f, 10f), (170f, 10f), (182f, 10f),
                (189f, 9.8f), (195.3f, 5.8f), (198f, 5.1f), (201.5f, 6.4f), (203.4f, 9.6f), (202.8f, 13.3f), (199.9f, 15.8f), (190f, 14f), (xs + 9f, 14f), (xs + 2f, 14.3f));
            var retourSuper = Trajet("Tournée : retour du supermarché", (xs - 8f, 13.6f), (150f, 13.4f), (130f, 13.4f), (110f, 13.4f), (90f, 13.4f), (70f, 13.4f), (55f, 13.4f), (46f, 13.4f), (39.5f, 14.2f), (35.2f, 17.4f), (33.7f, 22f), (33.9f, 26.5f), (36f, 31f), (40.5f, 33.6f), (45f, 32f), (47.3f, 28.5f), (placeCamion.x, placeCamion.z));
            // le transpalette, rangé au fond de la chambre froide, les fourches vers la rue ; celui qui le pousse sort par la porte de service (z 27,1)
            // et contourne l'arrière du camion ; au retour, il tourne à l'intérieur et finit à reculons
            var sortiePalette = Trajet("Transpalette : sortie", (54f, 30.6f), (54f, 27.1f), (51f, 27.1f), (49.9f, 30.6f));
            var retourPalette = Trajet("Transpalette : retour", (49.9f, 30.6f), (50.4f, 27.3f), (51.2f, 27.1f), (53f, 27.1f));
            sortiePalette[0].rotation = Quaternion.LookRotation(Vector3.back);
            var transpalette = Poser(PrefabTranspalette(), "Transpalette", sortiePalette[0].position + new Vector3(0f, 0.12f, -Transpalette.Recul), Vector3.back);
            Transform Repere(string nom, Vector3 position, Vector3 face)
            {
                var r = Vide(nom, racine, position);
                r.rotation = Quaternion.LookRotation(face);
                return r;
            }

            var abattoir = racine.gameObject.AddComponent<AbattoirCentral>();
            Lier(abattoir, "modelePalette", PrefabPalette().GetComponent<Palette>());
            Lier(abattoir, "enclos", enclos.GetComponent<EnclosVente>());
            Lier(abattoir, "batiment", batiment);
            Lier(abattoir, "receptionniste", reception);
            LierListe(abattoir, "livreurs", livreurs);
            Lier(abattoir, "camion", camion.GetComponent<CamionViande>());
            Lier(abattoir, "chambreFroide", froid);
            Lier(abattoir, "transpalette", transpalette.GetComponent<Transpalette>());
            LierListe(abattoir, "sortieTranspalette", sortiePalette);
            LierListe(abattoir, "retourTranspalette", retourPalette);
            Regler(abattoir, "caissesMax", v => v.intValue = 18);
            // Un client : tout ce qui est devant sa porte (à « x ») et dans sa boutique (« recule » : son fond est plus loin que chez Sam).
            void Client(int rang, string chez, VitrineBoucherie vitrine, float x, float recule, Transform[] aller2, Transform[] retour2) => Regler(abattoir, "clients", liste =>
            {
                // devant sa façade, à droite de sa porte ; la palette : dans l'axe de sa porte ; les vides : contre sa façade, à gauche de la porte
                var depose = PileDeCaisses($"Caisses devant {chez}", racine, new Vector3(x + 2.2f, 0.12f, 20.55f), Quaternion.Euler(0f, 180f, 0f), 2);
                var placePalette = Repere($"Palette devant {chez}", new Vector3(x, 0.12f, 18.6f), Vector3.forward);
                var placeVides = Repere($"Palettes vides : {chez}", new Vector3(x - 2.6f, 0.12f, 20.15f), Vector3.back);
                // SON transpalette : rangé à gauche en entrant, les fourches vers la rue ; la palette pleine va à droite du comptoir, au fond
                var rangement = Repere($"Transpalette rangé : {chez}", new Vector3(x - 4f, 0.12f, 24.1f), Vector3.back);
                var leSien = Poser(PrefabTranspalette(), $"Transpalette : {chez}", rangement.position + Vector3.back * Transpalette.Recul, Vector3.back);
                Lier(vitrine, "transpalette", leSien.GetComponent<Transpalette>());
                Lier(vitrine, "rangementTranspalette", rangement);
                Lier(vitrine, "demiTour", Repere($"Demi-tour du transpalette : {chez}", new Vector3(x + 0.6f, 0.12f, 24.1f), Vector3.right));
                Lier(vitrine, "placeStock", Repere($"Palette dans la réserve : {chez}", new Vector3(x + 1.5f, 0.12f, 28.9f + recule), Vector3.forward));

                liste.arraySize = rang + 1;
                var client = liste.GetArrayElementAtIndex(rang);
                client.FindPropertyRelative("commercant").objectReferenceValue = vitrine.Commercant;
                client.FindPropertyRelative("depose").objectReferenceValue = depose;
                client.FindPropertyRelative("placePalette").objectReferenceValue = placePalette;
                client.FindPropertyRelative("placeVides").objectReferenceValue = placeVides;
                void Points(string champ, Transform[] points)
                {
                    var q = client.FindPropertyRelative(champ);
                    q.arraySize = points.Length;
                    for (int i = 0; i < points.Length; i++) q.GetArrayElementAtIndex(i).objectReferenceValue = points[i];
                }
                Points("aller", aller2);
                Points("retour", retour2);
            });
            Client(0, "chez Sam", vitrineSam, 0f, 0f, aller, retour);
            if (rayonSupermarche) Client(1, "le supermarché", rayonSupermarche, xs, FondSupermarche - 9f, allerSuper, retourSuper);
            Lier(essai, "abattoir", abattoir);

            VerifierTournee(camion, aller, retour);
            if (rayonSupermarche) VerifierTournee(camion, allerSuper, retourSuper);
            foreach (var point in new[] { reception.position, livreurs[0].position, livreurs[1].position, new Vector3(XAbattoir, 0f, 17.5f), enclos.position, enclos.position + new Vector3(48f, 0f, 0f), new Vector3(66f, 0f, 37f), new Vector3(2.2f, 0f, 20.55f), new Vector3((rayonSupermarche ? xs : 0f) + 2.2f, 0f, 20.55f) })
                if (!Physics.Raycast(new Vector3(point.x, 3f, point.z), Vector3.down, 20f)) Debug.LogWarning($"Abattoir : pas de sol en {point} !");
            return enclos;
        }

        // Tout le long de la tournée : du sol dessous, et rien de solide dans la largeur du camion.
        static void VerifierTournee(Transform camion, params Transform[][] trajets)
        {
            Physics.SyncTransforms();
            var vus = new System.Collections.Generic.HashSet<Collider>();
            Vector3 avant = camion.position;
            foreach (var trajet in trajets)
                foreach (var but in trajet)
                {
                    Vector3 sens = but.position - avant;
                    for (float d = 0f; d < sens.magnitude; d += 1.5f)
                    {
                        Vector3 p = avant + sens.normalized * d;
                        if (!Physics.Raycast(p + Vector3.up * 3f, Vector3.down, 20f)) Debug.LogWarning($"Abattoir : pas de sol sous la tournée du camion en {p} !");
                        foreach (var c in Physics.OverlapBox(p + Vector3.up * 1.2f, new Vector3(1.25f, 0.9f, 1f), Quaternion.LookRotation(sens), ~0, QueryTriggerInteraction.Ignore))
                            if (!c.transform.IsChildOf(camion) && !(c is TerrainCollider) && vus.Add(c)) Debug.LogWarning($"Abattoir : « {c.name} » est sur la tournée du camion, en {p}.");
                    }
                    avant = but.position;
                }
        }
    }
}
