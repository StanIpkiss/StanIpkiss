using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Les chevaux. Pour l'instant : le cheval qu'on monte (prefab Chevaux/Cheval : Cheval + AnimationCheval) et une
    // carrière pour le monter (prefab Chevaux/Carriere : sol de sable, lisses, un cavaletti et un vertical), posés dans le
    // bac à sable. Prefabs créés une fois, jamais écrasés. Pour un bac à sable déjà construit : Migrations/AjoutCarriereCheval.
    public static partial class ConstructeurScene
    {
        const string DossierChevaux = "Chevaux", PrefabCheval = "Cheval", PrefabCarriere = "Carriere";
        // Dans le bac à sable, au nord des pâturages, l'entrée au sud (vers la cour).
        static readonly Vector3 PositionCarriereBac = new Vector3(-7f, 0f, 30f);
        // La carrière : longueur (le long de X) et largeur (m).
        static readonly Vector2 TailleCarriere = new Vector2(36f, 20f);
        // Le cheval, dans le repère de la carrière : près de l'entrée, tourné vers la longueur, sur le sable (5 cm).
        static readonly Vector3 ChevalDansCarriere = new Vector3(0f, 0.05f, -5f);

        // La carrière et un cheval dans la scène ouverte, s'ils n'y sont pas ; « faits » reçoit ce qui est posé.
        static void PoserCarriereEtCheval(List<string> faits)
        {
            var carriere = TrouverDansScene(t => t.name == PrefabCarriere);
            if (!carriere)
            {
                carriere = InstancierPrefab(PrefabCarriere, ConstruireModeleCarriere, PositionCarriereBac, Quaternion.identity, DossierChevaux);
                carriere.name = PrefabCarriere;
                faits.Add("carrière");
            }
            // Le cheval à monter (un cheval sauvage ne compte pas).
            bool chevalAMonter = false;
            foreach (var c in Object.FindObjectsByType<Cheval>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var sauvage = c.GetComponent<BeteSauvage>();
                if (!sauvage || !sauvage.Sauvage) chevalAMonter = true;
            }
            if (!chevalAMonter)
            {
                var cheval = InstancierPrefab(PrefabCheval, ConstruireModeleChevalMonte, carriere.TransformPoint(ChevalDansCarriere),
                    carriere.rotation * Quaternion.LookRotation(Vector3.right), DossierChevaux);
                cheval.name = PrefabCheval;
                faits.Add("cheval");
            }
        }

        // ───── Le cheval ─────

        // Un cheval bai sellé, pivot au sol, la tête vers +Z. Tout ce qui bouge est articulé : le corps (« Modele »,
        // pivot au milieu du dos), les quatre jambes (pivot à l'épaule ou à la hanche, puis au genou), le cou (avec la
        // tête et les rênes), la queue. Les yeux du cavalier sont au-dessus de la selle. Pas de collider sur le modèle :
        // son corps est le CharacterController (il buterait sur ses propres pièces).
        static Transform ConstruireModeleChevalMonte()
        {
            var r = new GameObject(PrefabCheval).transform;
            var robe = MateriauExistant("RobeCheval", new Color(0.45f, 0.26f, 0.14f));
            var crins = MateriauExistant("CrinsCheval", new Color(0.12f, 0.08f, 0.06f));
            var sabot = MateriauExistant("SabotCheval", new Color(0.2f, 0.17f, 0.15f));
            var cuir = MateriauExistant("CuirSelle", new Color(0.33f, 0.19f, 0.1f));
            var tapis = MateriauExistant("TapisSelle", new Color(0.55f, 0.13f, 0.1f));
            var metal = MateriauExistant("MetalEtrier", new Color(0.62f, 0.62f, 0.64f));

            var modele = Vide("Modele", r, new Vector3(0f, 1.35f, 0f));
            Boite(modele, "Corps", 0f, 0f, 0f, 0.66f, 0.74f, 1.8f, robe);
            Boite(modele, "Croupe", 0f, 0.06f, -0.72f, 0.7f, 0.7f, 0.5f, robe);
            Boite(modele, "Poitrail", 0f, 0f, 0.8f, 0.62f, 0.7f, 0.3f, robe);

            // La selle western : tapis, siège, pommeau, troussequin, étrivières et étriers.
            Boite(modele, "Tapis", 0f, 0.38f, -0.05f, 0.76f, 0.04f, 0.8f, tapis);
            Boite(modele, "Selle", 0f, 0.43f, -0.05f, 0.56f, 0.08f, 0.62f, cuir);
            Boite(modele, "Pommeau", 0f, 0.51f, 0.24f, 0.16f, 0.14f, 0.1f, cuir);
            Boite(modele, "Troussequin", 0f, 0.5f, -0.33f, 0.46f, 0.12f, 0.06f, cuir);
            foreach (float c in new[] { -1f, 1f })
            {
                Boite(modele, "Etriviere", c * 0.36f, 0.1f, -0.02f, 0.03f, 0.6f, 0.05f, cuir);
                Boite(modele, "Etrier", c * 0.36f, -0.22f, -0.02f, 0.05f, 0.06f, 0.14f, metal);
            }

            // Les jambes : AvG, AvD, ArG, ArD (l'ordre d'AnimationCheval).
            var jambes = new Transform[4];
            var canons = new Transform[4];
            var places = new[] { ("AvG", -0.2f, 0.66f), ("AvD", 0.2f, 0.66f), ("ArG", -0.2f, -0.72f), ("ArD", 0.2f, -0.72f) };
            for (int k = 0; k < 4; k++)
            {
                var (nom, x, z) = places[k];
                bool arriere = k >= 2;
                jambes[k] = Vide("Jambe" + nom, modele, new Vector3(x, -0.25f, z));
                Boite(jambes[k], arriere ? "Cuisse" : "AvantBras", 0f, -0.25f, arriere ? -0.03f : 0f, arriere ? 0.2f : 0.17f, 0.62f, arriere ? 0.3f : 0.2f, robe);
                canons[k] = Vide("Canon" + nom, jambes[k], new Vector3(0f, -0.55f, 0f));
                Boite(canons[k], "Canon", 0f, -0.25f, 0f, 0.12f, 0.5f, 0.13f, robe);
                Boite(canons[k], "Sabot", 0f, -0.5f, 0.02f, 0.16f, 0.1f, 0.18f, sabot);
            }

            // Le cou, la tête, les oreilles, les rênes (du mors aux mains du cavalier, devant le pommeau).
            var cou = Vide("Cou", modele, new Vector3(0f, 0.22f, 0.78f));
            Boite(cou, "Encolure", 0f, 0.37f, 0.26f, 0.3f, 0.95f, 0.44f, robe).transform.localRotation = Quaternion.Euler(35f, 0f, 0f);
            Boite(cou, "Criniere", 0f, 0.48f, 0.1f, 0.08f, 0.9f, 0.12f, crins).transform.localRotation = Quaternion.Euler(35f, 0f, 0f);
            Boite(cou, "Tete", 0f, 0.49f, 0.7f, 0.26f, 0.28f, 0.62f, robe).transform.localRotation = Quaternion.Euler(55f, 0f, 0f);
            Boite(cou, "BoutDuNez", 0f, 0.26f, 0.86f, 0.24f, 0.2f, 0.14f, sabot).transform.localRotation = Quaternion.Euler(55f, 0f, 0f);
            foreach (float c in new[] { -1f, 1f })
            {
                Boite(cou, "Oreille", c * 0.08f, 0.85f, 0.5f, 0.05f, 0.15f, 0.06f, robe).transform.localRotation = Quaternion.Euler(-10f, 0f, -c * 12f);
                Laniere(cou, "Rene", new Vector3(c * 0.14f, 0.27f, 0.84f), new Vector3(c * 0.12f, 0.4f, -0.46f), cuir);
            }

            var queue = Vide("Queue", modele, new Vector3(0f, 0.25f, -0.95f));
            queue.localRotation = Quaternion.Euler(20f, 0f, 0f);
            Boite(queue, "Crins", 0f, -0.36f, 0f, 0.13f, 0.75f, 0.13f, crins);

            var yeux = Vide("YeuxCavalier", modele, new Vector3(0f, 1.25f, -0.1f));

            // Le corps : une capsule debout de 1,9 m (elle bute sur les clôtures, passe les petites marches).
            var corps = r.gameObject.AddComponent<CharacterController>();
            corps.height = 1.9f;
            corps.radius = 0.55f;
            corps.skinWidth = 0.04f;
            corps.center = new Vector3(0f, corps.height / 2f + corps.skinWidth, 0f);
            corps.stepOffset = 0.45f;
            corps.slopeLimit = 45f;
            // Les petits pas comptent (au pas, il avance de moins d'un millimètre par image).
            corps.minMoveDistance = 0f;

            var poussiere = PoussiereSabots(r);
            var cheval = r.gameObject.AddComponent<Cheval>();
            var animation = r.gameObject.AddComponent<AnimationCheval>();
            // Peut être sauvage (case « Sauvage », décochée : un cheval à monter).
            r.gameObject.AddComponent<BeteSauvage>();
            Lier(cheval, "reglages", ChargerOuCreerReglages());
            AjouterSalissure(r.gameObject);
            Lier(cheval, "yeuxCavalier", yeux);
            Lier(cheval, "animationCheval", animation);
            Lier(animation, "cheval", cheval);
            Lier(animation, "modele", modele);
            Lier(animation, "cou", cou);
            Lier(animation, "queue", queue);
            LierListe(animation, "jambes", jambes);
            LierListe(animation, "canons", canons);
            if (poussiere) Lier(animation, "poussiere", poussiere);
            return r;
        }

        // Une fine lanière (rêne, longe) de « a » à « b », dans le repère de « parent ».
        static void Laniere(Transform parent, string nom, Vector3 a, Vector3 b, Material materiau)
        {
            Vector3 milieu = (a + b) / 2f;
            var laniere = Boite(parent, nom, milieu.x, milieu.y, milieu.z, 0.025f, 0.025f, (b - a).magnitude, materiau);
            laniere.transform.localRotation = Quaternion.LookRotation(b - a);
        }

        // La poussière des sabots : de petites bouffées claires, lâchées au fil des mètres parcourus (AnimationCheval
        // règle le débit et la couleur selon le sol), qui montent un peu, grossissent et s'effacent.
        static ParticleSystem PoussiereSabots(Transform parent)
        {
            var materiau = AssetDatabase.LoadAssetAtPath<Material>(CheminMateriauParticules);
            if (!materiau)
            {
                Debug.LogWarning($"Ranch : matériau de particules URP introuvable ({CheminMateriauParticules}) : le cheval n'aura pas de poussière.");
                return null;
            }
            var systeme = SystemePoussiere("PoussiereSabots", parent, new Vector3(0f, 0.1f, 0f), new Vector3(0.8f, 0.1f, 1.6f), materiau,
                new Color(0.82f, 0.72f, 0.55f, 0.45f), new Vector2(1f, 2.2f), new Vector2(0.35f, 0.8f), 400, true);
            var vitesse = systeme.velocityOverLifetime;
            vitesse.x = new ParticleSystem.MinMaxCurve(-0.5f, 0.5f);
            vitesse.y = new ParticleSystem.MinMaxCurve(0.2f, 0.9f);
            vitesse.z = new ParticleSystem.MinMaxCurve(-0.5f, 0.5f);
            return systeme;
        }

        // ───── La carrière ─────

        // Une carrière de 36 × 20 m : un sol de sable (SolPoussiereux : les sabots soulèvent la poussière), une lice
        // blanche de trois lisses (1,4 m : on ne la saute pas), une entrée de 4 m au milieu du côté sud, et sur la ligne
        // du milieu deux obstacles : un cavaletti (45 cm) et un vertical (95 cm).
        static Transform ConstruireModeleCarriere()
        {
            var r = new GameObject(PrefabCarriere).transform;
            var sable = MateriauExistant("SableArene", new Color(0.78f, 0.66f, 0.48f));
            var blanc = MateriauExistant("ClotureBlanche", new Color(0.95f, 0.95f, 0.93f));
            float x = TailleCarriere.x / 2f, z = TailleCarriere.y / 2f;

            var sol = Boite(r, "Sable", 0f, 0.025f, 0f, TailleCarriere.x, 0.05f, TailleCarriere.y, sable, true);
            sol.AddComponent<SolPoussiereux>();

            void Lice(Vector3 a, Vector3 b)
            {
                Vector3 ab = b - a;
                var rotation = Quaternion.LookRotation(ab.normalized);
                foreach (float h in new[] { 0.45f, 0.9f, 1.35f })
                    Bloc(PrimitiveType.Cube, "Lisse", r, (a + b) / 2f + Vector3.up * h, new Vector3(0.08f, 0.14f, ab.magnitude), blanc)
                        .transform.localRotation = rotation;
                int n = Mathf.Max(1, Mathf.RoundToInt(ab.magnitude / 2.5f));
                for (int i = 0; i <= n; i++)
                    Bloc(PrimitiveType.Cube, "Poteau", r, Vector3.Lerp(a, b, i / (float)n) + Vector3.up * 0.75f, new Vector3(0.16f, 1.5f, 0.16f), blanc);
            }
            const float demiEntree = 2f;
            Lice(new Vector3(-x, 0f, -z), new Vector3(-demiEntree, 0f, -z));
            Lice(new Vector3(demiEntree, 0f, -z), new Vector3(x, 0f, -z));
            Lice(new Vector3(-x, 0f, z), new Vector3(x, 0f, z));
            Lice(new Vector3(-x, 0f, -z), new Vector3(-x, 0f, z));
            Lice(new Vector3(x, 0f, -z), new Vector3(x, 0f, z));

            PoserObstacle(r, "Cavaletti", new Vector3(-9f, 0f, 0f), 0.45f, blanc, MateriauExistant("BarreRouge", new Color(0.75f, 0.12f, 0.1f)));
            PoserObstacle(r, "Vertical", new Vector3(9f, 0f, 0f), 0.95f, blanc, MateriauExistant("BarreBleue", new Color(0.15f, 0.3f, 0.7f)));
            AjouterSeanceSautALaCarriere(r);
            return r;
        }

        // La séance de Saut (2026-10-30) : le composant Carriere (son emprise, ses réglages) et sa pancarte, sur la lice à droite de l'entrée, côté intérieur.
        // Rien si c'est déjà là ; vrai si quelque chose a été ajouté.
        static bool AjouterSeanceSautALaCarriere(Transform carriere)
        {
            bool change = false;
            if (!carriere.GetComponent<Carriere>())
            {
                var c = carriere.gameObject.AddComponent<Carriere>();
                Regler(c, "taille", p => p.vector2Value = TailleCarriere);
                change = true;
            }
            if (!carriere.Find(PrefabPancarteCarriere))
            {
                var prefab = PrefabModele(PrefabPancarteCarriere, ConstruireModelePancarteCarriere, DossierChevaux);
                var pancarte = (GameObject)PrefabUtility.InstantiatePrefab(prefab, carriere);
                pancarte.transform.SetLocalPositionAndRotation(new Vector3(3.5f, 1.1f, -TailleCarriere.y / 2f + 0.07f), Quaternion.identity);
                change = true;
            }
            return change;
        }

        [MenuItem("Ranch/Migrations/Chevaux : séance de saut (carrière et sa pancarte)")]
        public static void AjouterSeanceSaut()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Ranch : quitte le mode Play avant cette migration.");
                return;
            }
            var prefab = TrouverPrefab(PrefabCarriere);
            if (!prefab)
            {
                Debug.LogWarning("Ranch : pas de prefab Carriere : lance d'abord « Carrière et cheval (bac à sable) ».");
                return;
            }
            bool change = false;
            ModifierPrefab(AssetDatabase.GetAssetPath(prefab), contenu => change = AjouterSeanceSautALaCarriere(contenu.transform));
            AssetDatabase.SaveAssets();
            Debug.Log(change ? "Ranch : la carrière a sa séance de saut (composant Carriere) et sa pancarte (prefab Chevaux/PancarteCarriere). Elles apparaissent dans les scènes."
                             : "Ranch : la carrière a déjà sa séance de saut et sa pancarte.");
        }

        // Un obstacle (ObstacleSaut), barre en travers de la longueur de la carrière : deux chandeliers et leurs taquets,
        // une barre blanche à bandes de couleur posée dessus à « hauteur » (m), qui tombe si le cheval la touche.
        static void PoserObstacle(Transform parent, string nom, Vector3 position, float hauteur, Material blanc, Material couleur)
        {
            var obstacle = Vide(nom, parent, position);
            const float longueur = 3.6f;
            foreach (float c in new[] { -1f, 1f })
            {
                var chandelier = Vide("Chandelier", obstacle, new Vector3(0f, 0f, c * (longueur / 2f + 0.12f)));
                Boite(chandelier, "Montant", 0f, 0.75f, 0f, 0.14f, 1.5f, 0.14f, blanc, true);
                Boite(chandelier, "Pied", 0f, 0.04f, 0f, 0.7f, 0.08f, 0.14f, blanc, true);
                Boite(chandelier, "Taquet", 0f, hauteur - 0.08f, -c * 0.1f, 0.1f, 0.05f, 0.12f, couleur, true);
            }
            var barre = Boite(obstacle, "Barre", 0f, hauteur, 0f, 0.1f, 0.1f, longueur, blanc, true);
            // Les bandes de couleur, enfants de la barre (elles tombent avec elle) : tailles rapportées à son échelle.
            foreach (float bz in new[] { -1.2f, 0f, 1.2f })
                Boite(barre.transform, "Bande", 0f, 0f, bz / longueur, 1.05f, 1.05f, 0.4f / longueur, couleur);
            var corps = barre.AddComponent<Rigidbody>();
            corps.mass = 6f;
            corps.isKinematic = true;
            corps.interpolation = RigidbodyInterpolation.Interpolate;
            Lier(obstacle.gameObject.AddComponent<ObstacleSaut>(), "barre", corps);
        }
    }
}
