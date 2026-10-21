using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Le tutoriel, après la vente des œufs : le retour à la ferme (EtapeRetour), l'arrivée des Hill (EtapeHillALaFerme)
    // et la visite de leur domaine (EtapeVisiteHill). Les personnages (le chef, deux gardes), leur voiture et tous les
    // points (chemins, places, arrêts de la visite) sont sous « Tutoriel » : on les déplace dans la vue Scene, ils sont
    // gardés quand on reconstruit le tutoriel.
    public static partial class ConstructeurScene
    {
        // ───── Le retour à la ferme ─────

        static EtapeRetour PoserEtapeRetour(Transform tutoriel, CinematiqueArrivee arrivee, EtapeMarche marche)
        {
            var depuisMarche = new SerializedObject(marche);
            var depuisArrivee = new SerializedObject(arrivee);
            var etape = PoserEtape<EtapeRetour>(tutoriel, "EtapeRetour", arrivee, marche);
            Lier(etape, "camionnette", depuisMarche.FindProperty("camionnette").objectReferenceValue);
            // La même zone que l'aller : la route entre la ferme et le magasin.
            var zone = depuisMarche.FindProperty("zone").objectReferenceValue;
            if (zone) Lier(etape, "zone", zone);

            Vector3 centre = FermeStanleyCarte.Centre;
            var racine = Vide("PointsRetour", etape.transform, Vector3.zero);
            Lier(etape, "cour", Point(racine, "Cour", AuSol((Plan(CourZone[0].x, CourZone[0].y) + Plan(CourZone[1].x, CourZone[1].y)) / 2f)));
            var parking = Point(racine, "ParkingFerme", AuSol(centre + CamionnetteDansFerme));
            parking.rotation = Quaternion.LookRotation(Horizontal(centre + new Vector3(0f, 0f, -ClotureFermeStanley.y / 2f) - parking.position));
            Lier(etape, "parking", parking);
            var pied = depuisArrivee.FindProperty("piedDesMarches").objectReferenceValue;
            if (pied) Lier(etape, "piedDesMarches", pied);
            var marcheStanley = depuisArrivee.FindProperty("marcheStanley");
            if (marcheStanley.arraySize > 1) Lier(etape, "devantLaPorte", marcheStanley.GetArrayElementAtIndex(1).objectReferenceValue);
            return etape;
        }

        // ───── Les Hill ─────

        // Le chemin de la voiture des Hill jusqu'à la ferme (en coordonnées du plan) : comme la voiture qui a déposé John,
        // elle vient de Main Street par la route de Stanley et s'arrête devant la barrière.
        static Vector2[] HillVersFerme => Joindre(new[] { new Vector2(449, 360) }, ArriveeFermeCarte);
        // De la ferme au domaine des Hill : demi-tour, la route de Stanley, Main Street, 2nd Avenue vers le nord, Oak Street,
        // puis la route qui monte au domaine (RouteHillCarte, sans son dernier point). La fin (l'entrée du domaine) est
        // ajoutée d'après l'arche.
        static Vector2[] FermeVersHill => Joindre(DemiTourFermeCarte, new[]
        {
            new Vector2(449, 420), new Vector2(570, 420), new Vector2(570, 392), new Vector2(570, 245),
        }, RouteHillCarte[..^1]);
        // Le centre de Beckwood, que Hill montre du haut de son domaine.
        static readonly Vector2 CentreBeckwood = new Vector2(530, 430);

        static void PoserEtapesHill(Transform tutoriel, CinematiqueArrivee arrivee, MomentTutoriel precedent)
        {
            var m = CreerMateriaux();
            var depuisArrivee = new SerializedObject(arrivee);
            var lesHill = Vide("LesHill", tutoriel, Vector3.zero);

            // Les personnages : le chef (costume clair) et deux gardes en noir. Cachés jusqu'à leur arrivée.
            var piedObjet = depuisArrivee.FindProperty("piedDesMarches").objectReferenceValue as Transform;
            Vector3 pied = piedObjet ? piedObjet.position : AuSol(FermeStanleyCarte.Centre);
            var habitChef = MateriauExistant("HabitChefHill", new Color(0.86f, 0.8f, 0.68f));
            var habitGarde = MateriauExistant("HabitGardeHill", new Color(0.09f, 0.09f, 0.1f));
            var chef = ConstruirePnj(m, "ChefHill", pied, pied + Vector3.forward, habitChef).transform;
            chef.SetParent(lesHill, true);
            var gardes = new Transform[2];
            for (int i = 0; i < gardes.Length; i++)
            {
                gardes[i] = ConstruirePnj(m, "GardeHill", pied, pied + Vector3.forward, habitGarde).transform;
                gardes[i].name = $"GardeHill{i + 1}";
                gardes[i].SetParent(lesHill, true);
            }

            // Leur voiture (prefab VoitureHill : noire, un garde au volant).
            var cheminArrivee = PointsDuPlan(lesHill, "CheminArrivee", HillVersFerme);
            var voiture = InstancierPrefab("VoitureHill", () => ConstruireModeleVoitureCinematique("VoitureHill",
                    MateriauExistant("CarrosserieHill", new Color(0.07f, 0.07f, 0.08f)), habitGarde),
                cheminArrivee[0].position, Quaternion.identity, DossierVehicules);
            voiture.name = "VoitureHill";
            voiture.SetParent(lesHill, true);

            // Au pied du porche : Hill face au porche, un garde de chaque côté, un pas en arrière.
            Vector3 barriereMilieu = arrivee ? BarriereDeLaFerme(depuisArrivee) : pied + Vector3.back * 10f;
            Vector3 versBarriere = Horizontal(barriereMilieu - pied).normalized;
            Vector3 cote = Vector3.Cross(Vector3.up, versBarriere);
            var placeChef = Point(lesHill, "PlaceChef", AuSol(pied + versBarriere * 3f));
            placeChef.rotation = Quaternion.LookRotation(-versBarriere);
            var placesGardes = new[]
            {
                Point(lesHill, "PlaceGarde1", AuSol(pied + versBarriere * 4.5f + cote * 1.6f)),
                Point(lesHill, "PlaceGarde2", AuSol(pied + versBarriere * 4.5f - cote * 1.6f)),
            };

            // L'enveloppe que Stanley tend à Hill.
            var enveloppe = Bloc(PrimitiveType.Cube, "Enveloppe", lesHill, pied, new Vector3(0.22f, 0.02f, 0.12f),
                MateriauExistant("PapierEnveloppe", new Color(0.93f, 0.9f, 0.8f)), false).transform;

            // Le domaine : l'arche (tournée vers la route), la maison, la grange.
            var domaine = TrouverDansScene(t => t.name == DomaineHillCarte.nom);
            Transform DansDomaine(string nom) => domaine ? TrouverSous(domaine, nom) : null;
            var arche = DansDomaine("ArcheHill");
            if (!domaine || !arche)
            {
                Debug.LogError("Ranch : pas de domaine des Hill (ou pas d'arche « ArcheHill ») dans la carte : les étapes des Hill ne sont pas posées.");
                return;
            }
            Vector3 dehors = Horizontal(arche.forward).normalized;
            var cheminDomaine = PointsDuPlan(lesHill, "CheminDomaine", FermeVersHill);
            var fin = Vide("EntreeDomaine", lesHill, Vector3.zero);
            Point(fin, "DevantArche", AuSol(arche.position + dehors * 10f));
            Point(fin, "Arche", AuSol(arche.position));
            var arret = Point(fin, "Arret", AuSol(arche.position - dehors * 14f));
            var tout = new System.Collections.Generic.List<Transform>(cheminDomaine);
            foreach (Transform t in fin) tout.Add(t);

            // John descend côté passager, face à la maison ; Hill et ses gardes l'attendent devant lui.
            var maison = DansDomaine("GrandeMaison");
            Vector3 versDedans = -dehors, droite = Vector3.Cross(Vector3.up, versDedans);
            var descente = Point(lesHill, "DescenteDomaine", AuSol(arret.position + droite * 1.8f));
            Vector3 regardDescente = Horizontal((maison ? maison.position : arret.position + versDedans * 10f) - descente.position);
            descente.rotation = Quaternion.LookRotation(regardDescente);
            var placeChefDomaine = Point(lesHill, "PlaceChefDomaine", AuSol(descente.position + regardDescente.normalized * 3f));
            placeChefDomaine.rotation = Quaternion.LookRotation(-regardDescente);
            var placesGardesDomaine = new[]
            {
                Point(lesHill, "PlaceGarde1Domaine", AuSol(descente.position - regardDescente.normalized * 2f + droite * 1.2f)),
                Point(lesHill, "PlaceGarde2Domaine", AuSol(descente.position - regardDescente.normalized * 2f - droite * 1.2f)),
            };

            var depuisMains = depuisArrivee.FindProperty("mains").objectReferenceValue;
            var ui = depuisArrivee.FindProperty("ui").objectReferenceValue;

            var etape = PoserEtape<EtapeHillALaFerme>(tutoriel, "EtapeHillALaFerme", arrivee, precedent);
            Lier(etape, "chef", chef);
            LierListe(etape, "gardes", gardes);
            Lier(etape, "placeChef", placeChef);
            LierListe(etape, "placesGardes", placesGardes);
            if (piedObjet) Lier(etape, "piedDesMarches", piedObjet);
            Lier(etape, "enveloppe", enveloppe);
            var barriere = depuisArrivee.FindProperty("barriere").objectReferenceValue;
            if (barriere) Lier(etape, "barriere", barriere);
            var temps = depuisArrivee.FindProperty("temps").objectReferenceValue;
            if (temps) Lier(etape, "temps", temps);
            Lier(etape, "voiture", voiture);
            Lier(etape, "siegePassager", voiture.Find("SiegePassager"));
            LierListe(etape, "cheminArrivee", cheminArrivee);
            LierListe(etape, "cheminDomaine", tout.ToArray());
            Lier(etape, "descenteDomaine", descente);
            Lier(etape, "placeChefDomaine", placeChefDomaine);
            LierListe(etape, "placesGardesDomaine", placesGardesDomaine);

            // La visite : les arrêts, et la zone du domaine.
            var visite = PoserEtape<EtapeVisiteHill>(tutoriel, "EtapeVisiteHill", arrivee, etape);
            Lier(visite, "chef", chef);
            LierListe(visite, "gardes", gardes);
            var points = Vide("ArretsVisite", visite.transform, Vector3.zero);
            Transform Devant(string nom, Vector3 cible, float recul)
            {
                Vector3 versArche = Horizontal(arche.position - cible).normalized;
                var p = Point(points, nom, AuSol(cible + versArche * recul));
                p.rotation = Quaternion.LookRotation(Horizontal(cible - p.position));
                return p;
            }
            float Rayon(Transform objet)
            {
                var rendus = objet ? objet.GetComponentsInChildren<Renderer>() : new Renderer[0];
                if (rendus.Length == 0) return 5f;
                var bornes = rendus[0].bounds;
                foreach (var r in rendus) bornes.Encapsulate(r.bounds);
                return Mathf.Max(bornes.extents.x, bornes.extents.z);
            }
            var grange = DansDomaine("GrangeRouge");
            Quaternion versEntree = Quaternion.LookRotation(dehors);
            Vector3 pickups = domaine.TransformPoint(DansLeDomaine(versEntree, -7f, 2f));
            Vector3 versVille = Horizontal(Plan(CentreBeckwood.x, CentreBeckwood.y) - domaine.position).normalized;
            float demiCote = Mathf.Min(DomaineHillCarte.Taille.x, DomaineHillCarte.Taille.y) / 2f;
            var belvedere = Point(points, "Belvedere", AuSol(domaine.position + versVille * (demiCote - 6f)));
            belvedere.rotation = Quaternion.LookRotation(versVille);
            var arrets = new (Transform point, Replique[] repliques)[]
            {
                (Devant("Maison", maison ? maison.position : domaine.position, Rayon(maison) + 4f), new[]
                {
                    new Replique("Hill", "Cette maison, mon grand-père l'a bâtie quand le tien comptait encore ses poules."),
                    new Replique("Hill", "Quatorze pièces. Ton père pourrait loger toute sa ferme dans mon salon."),
                }),
                (Devant("PickUps", pickups, 6f), new[]
                {
                    new Replique("Hill", "Des pick-ups neufs. Je les change tous les ans."),
                    new Replique("Hill", "La camionnette de ton père, elle a quel âge ? Vingt ans ? Trente ?"),
                }),
                (Devant("Grange", grange ? grange.position : domaine.position, Rayon(grange) + 4f), new[]
                {
                    new Replique("Hill", "Rien que dans cette grange, il y a plus de foin que ton père n'en verra de sa vie."),
                }),
                (belvedere, new[]
                {
                    new Replique("Hill", "Et maintenant, regarde en bas. Beckwood."),
                    new Replique("Hill", "Chaque rue, chaque commerce me paie quelque chose. La banque porte mon nom."),
                    new Replique("Hill", "Ici, rien ne bouge sans que les Hill le décident. Ni le shérif, ni le maire. Ni ton père."),
                }),
            };
            Regler(visite, "arrets", p =>
            {
                p.arraySize = arrets.Length;
                for (int i = 0; i < arrets.Length; i++)
                {
                    var element = p.GetArrayElementAtIndex(i);
                    element.FindPropertyRelative("point").objectReferenceValue = arrets[i].point;
                    var repliques = element.FindPropertyRelative("repliques");
                    repliques.arraySize = arrets[i].repliques.Length;
                    for (int r = 0; r < arrets[i].repliques.Length; r++)
                    {
                        repliques.GetArrayElementAtIndex(r).FindPropertyRelative("qui").stringValue = arrets[i].repliques[r].qui;
                        repliques.GetArrayElementAtIndex(r).FindPropertyRelative("texte").stringValue = arrets[i].repliques[r].texte;
                    }
                }
            });

            // La zone du domaine (désactivée : la visite l'active) : un tronçon d'un bout à l'autre du domaine.
            var zone = new GameObject("ZoneDomaineHill").AddComponent<ZoneTutoriel>();
            zone.transform.SetParent(visite.transform, false);
            zone.enabled = false;
            Lier(zone, "mains", depuisMains);
            Lier(zone, "ui", ui);
            Vector2 taille = DomaineHillCarte.Taille;
            bool large = taille.x >= taille.y;
            Vector3 axe = large ? Vector3.right : Vector3.forward;
            float demiLong = (large ? taille.x : taille.y) / 2f - 6f, demiLarge = (large ? taille.y : taille.x) / 2f;
            var a = Point(zone.transform, "A", AuSol(domaine.position - axe * demiLong));
            var b = Point(zone.transform, "B", AuSol(domaine.position + axe * demiLong));
            Regler(zone, "troncons", p =>
            {
                p.arraySize = 1;
                var element = p.GetArrayElementAtIndex(0);
                element.FindPropertyRelative("a").objectReferenceValue = a;
                element.FindPropertyRelative("b").objectReferenceValue = b;
                element.FindPropertyRelative("rayon").floatValue = demiLarge;
            });
            Regler(zone, "remarques", p =>
            {
                var remarques = new[]
                {
                    new Replique("Garde du corps", "Pas par là. Tu suis le patron."),
                    new Replique("Garde du corps", "On reste dans la propriété, petit."),
                };
                p.arraySize = remarques.Length;
                for (int i = 0; i < remarques.Length; i++)
                {
                    p.GetArrayElementAtIndex(i).FindPropertyRelative("qui").stringValue = remarques[i].qui;
                    p.GetArrayElementAtIndex(i).FindPropertyRelative("texte").stringValue = remarques[i].texte;
                }
            });
            Lier(visite, "zone", zone);

            // Le poing de John (vu à la première personne, la manche de sa veste derrière), caché hors du coup.
            var poing = Vide("PoingJohn", visite.transform, Vector3.zero);
            Bloc(PrimitiveType.Cube, "Poing", poing, Vector3.zero, new Vector3(0.1f, 0.09f, 0.13f),
                MateriauExistant("PeauJohn", new Color(0.86f, 0.66f, 0.52f)), false);
            Bloc(PrimitiveType.Cube, "Manche", poing, new Vector3(0f, -0.01f, -0.25f), new Vector3(0.12f, 0.12f, 0.38f),
                MateriauExistant("VesteJohn", new Color(0.3f, 0.24f, 0.18f)), false);
            poing.gameObject.SetActive(false);
            Lier(visite, "poing", poing);

            // La musique du générique (écran noir et titre, à la fin de la visite).
            var musique = visite.gameObject.AddComponent<AudioSource>();
            musique.playOnAwake = false;
            musique.loop = false;
            musique.spatialBlend = 0f;
            musique.volume = 0.8f;
            musique.clip = MusiqueGenerique();
            Lier(visite, "musique", musique);
            Debug.Log("Ranch : étapes des Hill posées (Tutoriel > LesHill, EtapeHillALaFerme, EtapeVisiteHill).");
        }

        // Le milieu de la barrière de la ferme (celle de la cinématique d'arrivée).
        static Vector3 BarriereDeLaFerme(SerializedObject depuisArrivee)
        {
            var barriere = depuisArrivee.FindProperty("barriere").objectReferenceValue as Barriere;
            return barriere ? barriere.Milieu : AuSol(FermeStanleyCarte.Centre + new Vector3(0f, 0f, -ClotureFermeStanley.y / 2f));
        }

        // Le premier objet sous « racine » (actif ou non) dont le nom contient « nom ».
        static Transform TrouverSous(Transform racine, string nom)
        {
            foreach (var t in racine.GetComponentsInChildren<Transform>(true))
                if (t != racine && t.name.Contains(nom)) return t;
            return null;
        }
    }
}
