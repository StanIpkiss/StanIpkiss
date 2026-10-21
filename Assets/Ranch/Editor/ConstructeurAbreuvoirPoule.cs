using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ranch.Editeur
{
    // L'abreuvoir des poules : un abreuvoir siphoïde (prefabs Poulailler/AbreuvoirPoule, AbreuvoirPouleMoyen,
    // AbreuvoirPouleGrand, créés une fois, jamais écrasés). Une cuve d'acier brossé sur trois pieds galvanisés, une
    // coupelle noire en dessous, reliées par un tube jaune et son flotteur. On ouvre le bouchon ([E] dessus :
    // BouchonAbreuvoir), puis on la remplit au seau par le trou du haut (mini-jeu Versement) ; la coupelle reste pleine tant que la cuve a de l'eau (Abreuvoir, case
    // « Siphoide »). Les trois tailles sont le même modèle à trois échelles.
    // Les prefabs d'avant (des bacs en métal) : Migrations/AbreuvoirsPoulesSiphon.
    public static partial class ConstructeurScene
    {
        const string PrefabAbreuvoirPoule = "AbreuvoirPoule";

        // Les trois abreuvoirs de poulailler : nom du prefab, échelle du modèle, stock d'eau, secondes pour le remplir.
        // Le simple est celui posé dans chaque poulailler ; les trois se vendent au magasin de matériel.
        static readonly (string nom, float echelle, float stock, float remplissage)[] AbreuvoirsPoules =
        {
            (PrefabAbreuvoirPoule, 1f, 20f, 1.5f),
            ("AbreuvoirPouleMoyen", 1.25f, 60f, 3f),
            ("AbreuvoirPouleGrand", 1.5f, 100f, 4f),
        };

        static GameObject PrefabAbreuvoirDesPoules(ReglagesRanch reglages) => PrefabAbreuvoirPouleDeRang(reglages, 0);

        static GameObject PrefabAbreuvoirPouleDeRang(ReglagesRanch reglages, int rang)
        {
            var (nom, echelle, stock, remplissage) = AbreuvoirsPoules[rang];
            return PrefabModele(nom, () => ConstruireModeleAbreuvoirPoule(reglages, nom, echelle, stock, remplissage), DossierPoulailler);
        }

        // Les trois prefabs (créés s'ils n'existent pas), listés dans les réglages avec leurs images si la liste est vide
        // (ils sont alors en vente au magasin de matériel). « faits » reçoit ce qui a été créé.
        static void PreparerAbreuvoirsPoules(ReglagesRanch reglages, List<string> faits)
        {
            var prefabs = new Abreuvoir[AbreuvoirsPoules.Length];
            for (int i = 0; i < prefabs.Length; i++)
            {
                if (!TrouverPrefab(AbreuvoirsPoules[i].nom)) faits.Add(AbreuvoirsPoules[i].nom);
                prefabs[i] = PrefabAbreuvoirPouleDeRang(reglages, i).GetComponent<Abreuvoir>();
            }
            var objet = new SerializedObject(reglages);
            var liste = objet.FindProperty("abreuvoirsPoules");
            if (liste.arraySize > 0) return;
            var images = objet.FindProperty("imagesAbreuvoirsPoules");
            liste.arraySize = images.arraySize = prefabs.Length;
            for (int i = 0; i < prefabs.Length; i++)
            {
                liste.GetArrayElementAtIndex(i).objectReferenceValue = prefabs[i];
                images.GetArrayElementAtIndex(i).objectReferenceValue = Photographier(prefabs[i].gameObject, AbreuvoirsPoules[i].nom);
            }
            objet.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(reglages);
            faits.Add("abreuvoirs de poulailler dans les réglages");
        }

        static Transform ConstruireModeleAbreuvoirPoule(ReglagesRanch reglages, string nom, float echelle, float stock, float remplissage)
        {
            var particules = AssetDatabase.LoadAssetAtPath<Material>(CheminMateriauParticules);
            var filet = AssetDatabase.LoadAssetAtPath<Material>(DossierMateriaux + "/FiletEau.mat");
            if (!filet && particules) filet = MateriauFilet(particules);

            var racine = new GameObject(nom);
            var t = racine.transform;
            var siphon = ConstruireSiphon(t, echelle);

            var abreuvoir = racine.AddComponent<Abreuvoir>();
            Lier(abreuvoir, "reglages", reglages);
            Regler(abreuvoir, "contenance", p => p.floatValue = stock);
            Regler(abreuvoir, "tempsRemplissage", p => p.floatValue = remplissage);
            ReglerAbreuvoirSiphon(abreuvoir, siphon);

            // Le versement au seau, par le trou du haut de la cuve.
            var objetJet = new GameObject("Jet");
            objetJet.transform.SetParent(t, false);
            var ligne = objetJet.AddComponent<LineRenderer>();
            if (filet) ligne.sharedMaterial = filet;
            ligne.useWorldSpace = true;
            ligne.numCapVertices = 3;
            ligne.startColor = ligne.endColor = new Color(0.6f, 0.82f, 1f, 0.9f);
            ligne.shadowCastingMode = ShadowCastingMode.Off;
            ligne.positionCount = 0;
            var eclaboussures = Particules("Eclaboussures", t, new Vector3(0f, siphon.hauteurTrou, 0f), particules,
                new Color(0.72f, 0.87f, 1f, 0.9f), duree: new Vector2(0.3f, 0.6f), vitesse: new Vector2(0.6f, 1.4f),
                taille: new Vector2(0.015f, 0.04f), gravite: 1.2f, angleCone: 35f, rayonCone: 0.03f, debit: 0f);
            var son = objetJet.AddComponent<AudioSource>();
            son.playOnAwake = false;
            son.spatialBlend = 0f;

            var versement = racine.AddComponent<Versement>();
            Lier(versement, "reglages", reglages);
            Lier(versement, "abreuvoir", abreuvoir);
            Lier(versement, "jet", ligne);
            Lier(versement, "eclaboussures", eclaboussures);
            Lier(versement, "sonEau", son);
            ReglerVersementSiphon(versement, siphon);
            CompleterSiphon(t, echelle, abreuvoir, versement, new List<string>());
            return t;
        }

        // ───── Le modèle ─────

        // Les mesures à l'échelle 1 (m). La coupelle : rayon, hauteur, épaisseur, hauteur de son fond au-dessus du sol.
        const float RayonCoupelleSiphon = 0.13f, HauteurCoupelleSiphon = 0.04f, EpaisseurCoupelleSiphon = 0.008f, BasCoupelleSiphon = 0.1f;
        // La cuve : hauteur de sa pointe au-dessus du sol, son rayon, le haut de son col (depuis sa pointe), le rayon du
        // trou où l'on verse, et le fond du col (où l'eau disparaît dans la cuve).
        const float BasCuveSiphon = 0.26f, RayonCuveSiphon = 0.14f, HautCuveSiphon = 0.38f, RayonTrouSiphon = 0.045f, FondColSiphon = 0.3f;
        // Le collier noir où s'accrochent les pieds (depuis la pointe de la cuve), et l'écart des pieds au sol.
        const float CollierSiphon = 0.19f, RayonPiedsAuSolSiphon = 0.25f;

        // Ce que le modèle construit, pour régler l'abreuvoir et le versement (mesures à l'échelle du modèle).
        class Siphon
        {
            public Transform surface;
            public float hauteurTrou, rayonTrou, rayonCuve, arrivee, surfaceVide, surfacePleine, diametreCoupelle;
        }

        // Le profil de la cuve (rayon, hauteur depuis sa pointe), tourné autour de son axe : la pointe d'où sort le tube,
        // le cône du bas, le corps, l'épaule, le col et le trou (on voit dedans quand le bouchon est ouvert).
        static readonly Vector2[] ProfilCuveSiphon =
        {
            new Vector2(0f, 0f), new Vector2(0.02f, 0f), new Vector2(0.13f, 0.07f), new Vector2(0.14f, 0.085f),
            new Vector2(0.14f, 0.29f), new Vector2(0.13f, 0.31f), new Vector2(0.06f, 0.372f), new Vector2(0.05f, 0.38f),
            new Vector2(RayonTrouSiphon, 0.38f), new Vector2(RayonTrouSiphon, FondColSiphon), new Vector2(0f, FondColSiphon),
        };

        // La coupelle : dessous, bord extérieur, lèvre, paroi intérieure, fond intérieur.
        static readonly Vector2[] ProfilCoupelleSiphon =
        {
            new Vector2(0f, 0f), new Vector2(RayonCoupelleSiphon, 0f), new Vector2(RayonCoupelleSiphon, HauteurCoupelleSiphon),
            new Vector2(RayonCoupelleSiphon - EpaisseurCoupelleSiphon, HauteurCoupelleSiphon),
            new Vector2(RayonCoupelleSiphon - EpaisseurCoupelleSiphon, EpaisseurCoupelleSiphon), new Vector2(0f, EpaisseurCoupelleSiphon),
        };

        // Le modèle sous « t », à l'échelle « k ». L'avant (où l'on se tient pour verser) est vers -Z : aucun pied de ce
        // côté, et le bouchon s'ouvre vers +Z (loin du seau).
        static Siphon ConstruireSiphon(Transform t, float k)
        {
            var acier = MateriauMetallique("AcierBrosse", new Color(0.78f, 0.79f, 0.8f), 0.85f, 0.55f);
            var galva = MateriauMetallique("AcierGalvanise", new Color(0.72f, 0.74f, 0.76f), 0.7f, 0.35f);
            var noir = MateriauMetallique("PlastiqueNoir", new Color(0.07f, 0.07f, 0.07f), 0f, 0.4f);
            var jaune = MateriauMetallique("PlastiqueJaune", new Color(0.95f, 0.78f, 0.1f), 0f, 0.45f);
            var eau = MateriauExistant("Eau", new Color(0.2f, 0.55f, 0.95f));

            float basCuve = BasCuveSiphon * k;
            PieceTournee("Cuve", t, MaillageTour("CuveSiphon", ProfilCuveSiphon), acier, new Vector3(0f, basCuve, 0f), k, true);
            PieceTournee("Coupelle", t, MaillageTour("CoupelleSiphon", ProfilCoupelleSiphon), noir, new Vector3(0f, BasCoupelleSiphon * k, 0f), k, true);
            // Le fond du col, sombre : on voit un trou, pas un couvercle.
            Bloc(PrimitiveType.Cylinder, "FondTrou", t, new Vector3(0f, basCuve + (FondColSiphon + 0.002f) * k, 0f),
                new Vector3(2f * (RayonTrouSiphon - 0.001f) * k, 0.001f * k, 2f * (RayonTrouSiphon - 0.001f) * k), noir, false);

            // Le collier noir autour du corps, où s'accrochent les pieds.
            float hautPieds = basCuve + CollierSiphon * k;
            Bloc(PrimitiveType.Cylinder, "Collier", t, new Vector3(0f, hautPieds, 0f),
                new Vector3(2f * (RayonCuveSiphon + 0.01f) * k, 0.015f * k, 2f * (RayonCuveSiphon + 0.01f) * k), noir, false);

            // Trois pieds en lame galvanisée, écartés vers le sol, chacun avec sa patte pliée et un bras qui tient la coupelle.
            float hauteurBras = (BasCoupelleSiphon + HauteurCoupelleSiphon * 0.5f) * k;
            foreach (float angle in new[] { 90f, 210f, 330f })
            {
                var sens = new Vector3(Mathf.Cos(angle * Mathf.Deg2Rad), 0f, Mathf.Sin(angle * Mathf.Deg2Rad));
                Vector3 haut = sens * (RayonCuveSiphon + 0.012f) * k + Vector3.up * hautPieds;
                Vector3 bas = sens * RayonPiedsAuSolSiphon * k + Vector3.up * 0.01f * k;
                var pied = Bloc(PrimitiveType.Cube, "Pied", t, (haut + bas) / 2f, new Vector3(0.025f * k, 0.006f * k, (haut - bas).magnitude), galva, false);
                pied.transform.localRotation = Quaternion.LookRotation(haut - bas, sens);
                var patte = Bloc(PrimitiveType.Cube, "Patte", t, bas + sens * 0.025f * k + Vector3.up * 0.003f * k,
                    new Vector3(0.025f * k, 0.006f * k, 0.05f * k), galva, false);
                patte.transform.localRotation = Quaternion.LookRotation(sens);

                // Le pied à hauteur de la coupelle, et le bras qui va du bord de la coupelle jusqu'à lui (avec sa molette).
                float part = Mathf.InverseLerp(bas.y, haut.y, hauteurBras);
                float rayonPied = Mathf.Lerp(RayonPiedsAuSolSiphon * k, (RayonCuveSiphon + 0.012f) * k, part);
                float rayonCoupelle = RayonCoupelleSiphon * k;
                var bras = Bloc(PrimitiveType.Cube, "Bras", t, sens * (rayonCoupelle + rayonPied) / 2f + Vector3.up * hauteurBras,
                    new Vector3(0.02f * k, 0.015f * k, rayonPied - rayonCoupelle + 0.01f * k), noir, false);
                bras.transform.localRotation = Quaternion.LookRotation(sens);
                Bloc(PrimitiveType.Cube, "Molette", t, sens * (rayonPied + 0.014f * k) + Vector3.up * hauteurBras,
                    new Vector3(0.022f * k, 0.022f * k, 0.012f * k), noir, false).transform.localRotation = Quaternion.LookRotation(sens);
            }

            // Le tube jaune de la pointe de la cuve à la coupelle, et le flotteur noir qui règle l'eau.
            float basTube = (BasCoupelleSiphon + HauteurCoupelleSiphon + 0.025f) * k;
            Bloc(PrimitiveType.Cylinder, "Tube", t, new Vector3(0f, (basCuve + basTube) / 2f, 0f),
                new Vector3(0.016f * k, (basCuve - basTube) / 2f, 0.016f * k), jaune, false);
            Bloc(PrimitiveType.Sphere, "Flotteur", t, new Vector3(0f, basTube - 0.005f * k, 0f), Vector3.one * 0.036f * k, noir, false);

            // L'eau de la coupelle (Abreuvoir la monte et la descend).
            float diametreEau = 2f * (RayonCoupelleSiphon - EpaisseurCoupelleSiphon - 0.003f) * k;
            float pleine = (BasCoupelleSiphon + HauteurCoupelleSiphon - 0.008f) * k;
            var surface = Bloc(PrimitiveType.Cylinder, "SurfaceEau", t, new Vector3(0f, pleine, 0f),
                new Vector3(diametreEau, 0.002f * k, diametreEau), eau, false);

            // Le bouchon et sa poignée, sur une charnière au bord du col, côté +Z : il s'ouvre ([E]) en se levant vers
            // l'arrière.
            float hauteurTrou = basCuve + HautCuveSiphon * k;
            var charniere = Vide("CharniereBouchon", t, new Vector3(0f, hauteurTrou, 0.05f * k));
            var bouchon = Vide("Bouchon", charniere, new Vector3(0f, 0f, -0.05f * k));
            Bloc(PrimitiveType.Cylinder, "Couvercle", bouchon, new Vector3(0f, 0.01f * k, 0f), new Vector3(0.11f * k, 0.01f * k, 0.11f * k), noir, false);
            foreach (float x in new[] { -0.02f, 0.02f })
                Bloc(PrimitiveType.Cube, "Montant", bouchon, new Vector3(x * k, 0.035f * k, 0f), new Vector3(0.008f * k, 0.03f * k, 0.012f * k), noir, false);
            Bloc(PrimitiveType.Cube, "Poignee", bouchon, new Vector3(0f, 0.052f * k, 0f), new Vector3(0.048f * k, 0.008f * k, 0.012f * k), noir, false);

            return new Siphon
            {
                surface = surface.transform,
                hauteurTrou = hauteurTrou,
                rayonTrou = RayonTrouSiphon * k,
                rayonCuve = RayonCuveSiphon * k,
                arrivee = basCuve + (FondColSiphon + 0.03f) * k,
                surfaceVide = (BasCoupelleSiphon + EpaisseurCoupelleSiphon + 0.003f) * k,
                surfacePleine = pleine,
                diametreCoupelle = 2f * RayonCoupelleSiphon * k,
            };
        }

        // Ce qu'un abreuvoir siphoïde a en plus de son modèle, posé s'il ne l'a pas encore (pour la création comme pour la
        // migration) : le bouchon qu'on ouvre d'un clic (BouchonAbreuvoir, sa prise et son contour blanc), le filet d'eau
        // qui coule dans la coupelle et son glouglou. « faits » reçoit ce qui a été ajouté.
        static void CompleterSiphon(Transform t, float k, Abreuvoir abreuvoir, Versement versement, List<string> faits)
        {
            var charniere = t.Find("CharniereBouchon");
            var bouchon = charniere ? charniere.Find("Bouchon") : null;
            if (charniere && bouchon)
            {
                var script = charniere.GetComponent<BouchonAbreuvoir>();
                if (!script)
                {
                    charniere.localRotation = Quaternion.identity;
                    script = charniere.gameObject.AddComponent<BouchonAbreuvoir>();
                    faits.Add("bouchon");
                }
                // Une prise un peu plus grosse que le bouchon et sa poignée (elle tourne avec lui) : on vise facilement.
                if (!bouchon.GetComponent<Collider>())
                {
                    var prise = bouchon.gameObject.AddComponent<BoxCollider>();
                    prise.center = new Vector3(0f, 0.03f * k, 0f);
                    prise.size = new Vector3(0.13f * k, 0.06f * k, 0.13f * k);
                }
                var contour = bouchon.Find("Contour");
                if (!contour)
                {
                    contour = ConstruireContour(bouchon, 0.003f * k);
                    faits.Add("contour du bouchon");
                }
                LierSiVide(script, "contour", contour.gameObject);
                LierSiVide(versement, "bouchon", script);
                MateriauContour(out bool repare);
                if (repare) faits.Add("contour réparé (seulement le bord, plus tout le bouchon)");
            }

            // Le seau tenu plus loin du trou (côté joueur), avec un jet assez fort pour l'atteindre en arc : seulement si
            // le versement a encore les valeurs de la première version (un réglage fait à la main n'est pas touché).
            var reglageVersement = new SerializedObject(versement);
            var distanceOutil = reglageVersement.FindProperty("distanceOutil");
            var jet = reglageVersement.FindProperty("facteurVitesseJet");
            if (distanceOutil != null && jet != null && Mathf.Approximately(jet.floatValue, JetSiphonV1)
                && Mathf.Approximately(distanceOutil.floatValue, RayonTrouSiphon * k + RayonSeau))
            {
                distanceOutil.floatValue = RayonTrouSiphon * k + RayonSeau + ReculSeauSiphon;
                jet.floatValue = JetSiphon;
                reglageVersement.ApplyModifiedPropertiesWithoutUndo();
                faits.Add("seau plus loin du trou");
            }

            // Le filet d'eau, du dessous du flotteur à la coupelle vide (montré seulement quand l'eau coule).
            var filet = t.Find("FiletCoupelle");
            if (!filet)
            {
                float haut = (BasCoupelleSiphon + HauteurCoupelleSiphon + 0.025f - 0.023f) * k;
                float bas = (BasCoupelleSiphon + EpaisseurCoupelleSiphon + 0.003f) * k;
                filet = Bloc(PrimitiveType.Cylinder, "FiletCoupelle", t, new Vector3(0f, (haut + bas) / 2f, 0f),
                    new Vector3(LargeurFiletSiphon * k, (haut - bas) / 2f, LargeurFiletSiphon * k), MateriauExistant("Eau", new Color(0.2f, 0.55f, 0.95f)), false).transform;
                filet.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                filet.gameObject.SetActive(false);
                faits.Add("filet d'eau");
            }
            // Le filet de la première version, trop fin pour être vu : élargi (sauf s'il a été réglé à la main).
            if (Mathf.Approximately(filet.localScale.x, LargeurFiletSiphonV1 * k))
            {
                filet.localScale = new Vector3(LargeurFiletSiphon * k, filet.localScale.y, LargeurFiletSiphon * k);
                faits.Add("filet d'eau plus épais");
            }
            LierSiVide(abreuvoir, "filetCoupelle", filet);

            // Les gouttes qui éclaboussent là où le filet touche l'eau.
            var gouttes = t.Find("GouttesCoupelle");
            if (!gouttes)
            {
                gouttes = Particules("GouttesCoupelle", t, new Vector3(0f, BasCoupelleSiphon * k, 0f),
                    AssetDatabase.LoadAssetAtPath<Material>(CheminMateriauParticules), new Color(0.72f, 0.87f, 1f, 0.9f),
                    duree: new Vector2(0.15f, 0.35f), vitesse: new Vector2(0.15f, 0.4f), taille: new Vector2(0.004f * k, 0.01f * k),
                    gravite: 1f, angleCone: 50f, rayonCone: 0.004f * k, debit: 0f).transform;
                faits.Add("gouttes");
            }
            LierSiVide(abreuvoir, "gouttesCoupelle", gouttes.GetComponent<ParticleSystem>());

            // La coupelle qui se remplissait en 4 s (première version) : plus lentement, on la voit se remplir.
            var temps = new SerializedObject(abreuvoir).FindProperty("secondesRemplissageCoupelle");
            if (temps != null && Mathf.Approximately(temps.floatValue, RemplissageCoupelleSiphonV1))
            {
                temps.floatValue = RemplissageCoupelleSiphon;
                temps.serializedObject.ApplyModifiedPropertiesWithoutUndo();
                faits.Add($"coupelle remplie en {RemplissageCoupelleSiphon:0} s au lieu de {RemplissageCoupelleSiphonV1:0}");
            }

            // Le glouglou, un son dans le monde, à la coupelle.
            var son = t.Find("SonCoupelle");
            if (!son)
            {
                son = Vide("SonCoupelle", t, new Vector3(0f, BasCoupelleSiphon * k, 0f));
                var source = son.gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 1f;
                source.minDistance = 1f;
                source.maxDistance = 12f;
                source.rolloffMode = AudioRolloffMode.Linear;
                faits.Add("glouglou");
            }
            LierSiVide(abreuvoir, "sonCoupelle", son.GetComponent<AudioSource>());
        }

        // Le contour blanc très léger d'un objet : une copie de chacune de ses formes, un peu plus grosse (« epaisseur »
        // de chaque côté), qui ne montre que ses faces arrière (on ne la voit qu'autour de l'objet). Cachée au départ.
        static Transform ConstruireContour(Transform objet, float epaisseur)
        {
            var formes = objet.GetComponentsInChildren<MeshFilter>(true);
            var contour = Vide("Contour", objet, Vector3.zero);
            var materiau = MateriauContour(out _);
            foreach (var forme in formes)
            {
                if (!forme.sharedMesh) continue;
                var piece = new GameObject(forme.name);
                piece.transform.SetParent(contour, false);
                piece.transform.localPosition = objet.InverseTransformPoint(forme.transform.position);
                piece.transform.localRotation = Quaternion.Inverse(objet.rotation) * forme.transform.rotation;
                Vector3 taille = forme.sharedMesh.bounds.size, echelle = forme.transform.lossyScale, echelleObjet = objet.lossyScale;
                piece.transform.localScale = new Vector3(
                    (echelle.x + 2f * epaisseur / Mathf.Max(taille.x, 0.0001f)) / echelleObjet.x,
                    (echelle.y + 2f * epaisseur / Mathf.Max(taille.y, 0.0001f)) / echelleObjet.y,
                    (echelle.z + 2f * epaisseur / Mathf.Max(taille.z, 0.0001f)) / echelleObjet.z);
                piece.AddComponent<MeshFilter>().sharedMesh = forme.sharedMesh;
                var rendu = piece.AddComponent<MeshRenderer>();
                rendu.sharedMaterial = materiau;
                rendu.shadowCastingMode = ShadowCastingMode.Off;
                rendu.receiveShadows = false;
            }
            contour.gameObject.SetActive(false);
            return contour;
        }

        // Le matériau des contours (Genere/Materiaux/Contour, créé une fois) : le shader Ranch/Contour (faces arrière
        // seulement, blanc transparent). Celui de la première version (URP Unlit, qui dessinait tout le bouchon en blanc)
        // passe sur ce shader ; « repare » dit si c'est arrivé.
        static Material MateriauContour(out bool repare)
        {
            repare = false;
            var shader = Shader.Find("Ranch/Contour");
            if (!shader)
            {
                Debug.LogError("Ranch : shader « Ranch/Contour » introuvable (Assets/Ranch/Shaders/Contour.shader) : laisse Unity l'importer, puis relance.");
                shader = Shader.Find("Universal Render Pipeline/Unlit");
            }
            string chemin = $"{DossierMateriaux}/Contour.mat";
            var materiau = AssetDatabase.LoadAssetAtPath<Material>(chemin);
            if (materiau && materiau.shader == shader) return materiau;
            if (materiau)
            {
                materiau.shader = shader;
                materiau.shaderKeywords = new string[0];
                materiau.renderQueue = -1;
                repare = true;
            }
            else
            {
                materiau = new Material(shader);
                AssetDatabase.CreateAsset(materiau, chemin);
            }
            materiau.SetColor("_BaseColor", new Color(1f, 1f, 1f, 0.5f));
            EditorUtility.SetDirty(materiau);
            return materiau;
        }

        // Pose le lien seulement s'il est vide (un lien déjà réglé n'est pas touché).
        static void LierSiVide(Object cible, string champ, Object valeur)
        {
            var propriete = new SerializedObject(cible).FindProperty(champ);
            if (propriete != null && propriete.objectReferenceValue) return;
            Lier(cible, champ, valeur);
        }

        // La coupelle qui reste pleine, et où dessiner son eau.
        static void ReglerAbreuvoirSiphon(Abreuvoir abreuvoir, Siphon siphon)
        {
            Regler(abreuvoir, "siphoide", p => p.boolValue = true);
            Lier(abreuvoir, "surfaceEau", siphon.surface);
            Regler(abreuvoir, "hauteurSurfaceVide", p => p.floatValue = siphon.surfaceVide);
            Regler(abreuvoir, "hauteurSurfacePleine", p => p.floatValue = siphon.surfacePleine);
            Regler(abreuvoir, "longueurAuge", p => p.floatValue = siphon.diametreCoupelle);
        }

        // Rayon de l'ouverture du seau du joueur (prefab Seau) et sa hauteur (ConstruireModeleSeau).
        const float RayonSeau = 0.1f, HauteurSeau = 0.22f;
        // Le seau tenu à tant (m) du trou, côté joueur (sa lèvre n'est pas au-dessus de la cuve), et la force du jet qui
        // l'y fait arriver en arc. La première version (lèvre au bord du trou, jet 0,4) mettait le seau sur la cuve.
        const float ReculSeauSiphon = 0.08f, JetSiphon = 0.8f, JetSiphonV1 = 0.4f;
        // Le filet d'eau sous le flotteur (épaisseur au plus fort, m) et le temps de remplissage de la coupelle (s), et
        // leurs valeurs de la première version (filet trop fin, coupelle remplie trop vite).
        const float LargeurFiletSiphon = 0.012f, LargeurFiletSiphonV1 = 0.006f;
        const float RemplissageCoupelleSiphon = 10f, RemplissageCoupelleSiphonV1 = 4f;

        // Le versement par le trou du haut : le repère sur l'axe de la cuve (on se tient côté -Z du modèle), le trou est
        // l'« intérieur du bac », la cuve le « bord » (l'eau qui tombe à côté du trou est perdue) ; le seau tenu juste
        // au-dessus, sa lèvre au bord du trou ; un jet doux (il faut viser) ; le jet s'arrête dans le col. On ne verse
        // que bouchon ouvert.
        static void ReglerVersementSiphon(Versement versement, Siphon siphon)
        {
            var repere = new SerializedObject(versement).FindProperty("repere").objectReferenceValue as Transform;
            if (!repere)
            {
                repere = Vide("RepereVersement", versement.transform, Vector3.zero);
                Lier(versement, "repere", repere);
            }
            repere.localPosition = Vector3.zero;
            repere.localRotation = Quaternion.Euler(0f, 180f, 0f);
            Regler(versement, "arriveeDansLeBac", p => p.floatValue = siphon.arrivee);
            Regler(versement, "demiLargeurInterieure", p => p.floatValue = siphon.rayonTrou);
            Regler(versement, "demiLargeurExterieure", p => p.floatValue = siphon.rayonCuve);
            Regler(versement, "hauteurBords", p => p.floatValue = siphon.hauteurTrou);
            Regler(versement, "limitesInclinaison", p => p.vector2Value = new Vector2(-30f, 150f));
            float depart = siphon.hauteurTrou + HauteurSeau + 0.04f;
            Regler(versement, "distanceOutil", p => p.floatValue = siphon.rayonTrou + RayonSeau + ReculSeauSiphon);
            Regler(versement, "hauteurDepart", p => p.floatValue = depart);
            Regler(versement, "limitesHauteur", p => p.vector2Value = new Vector2(siphon.hauteurTrou + HauteurSeau + 0.01f, depart + 0.3f));
            Regler(versement, "facteurVitesseJet", p => p.floatValue = JetSiphon);
            Regler(versement, "positionCadrage", p => p.vector3Value = new Vector3(-0.85f, depart + 0.3f, 0.05f));
            Regler(versement, "pointVise", p => p.vector3Value = new Vector3(0f, siphon.hauteurTrou + 0.08f, 0.05f));
        }

        // Une pièce faite d'un maillage tourné, à l'échelle « k », avec son collider s'il le faut.
        static GameObject PieceTournee(string nom, Transform parent, Mesh maillage, Material materiau, Vector3 position, float k, bool collider)
        {
            var objet = new GameObject(nom);
            objet.transform.SetParent(parent, false);
            objet.transform.localPosition = position;
            objet.transform.localScale = Vector3.one * k;
            objet.AddComponent<MeshFilter>().sharedMesh = maillage;
            objet.AddComponent<MeshRenderer>().sharedMaterial = materiau;
            if (collider) objet.AddComponent<MeshCollider>().sharedMesh = maillage;
            return objet;
        }

        // Un maillage de révolution : le profil (rayon, hauteur), tourné autour de l'axe Y (Genere/Maillages, créé une
        // fois). Arêtes vives d'un segment du profil à l'autre, lisse autour de l'axe. Le profil va de l'extérieur vers
        // l'intérieur dans le sens où ses faces regardent à sa droite (en montant : vers l'extérieur).
        static Mesh MaillageTour(string nom, Vector2[] profil, int cotes = 40)
        {
            string chemin = $"{DossierGenere}/Maillages/{nom}.asset";
            var existant = AssetDatabase.LoadAssetAtPath<Mesh>(chemin);
            if (existant) return existant;
            CreerDossier(DossierGenere, "Maillages");

            var sommets = new List<Vector3>();
            var normales = new List<Vector3>();
            var triangles = new List<int>();
            for (int s = 0; s < profil.Length - 1; s++)
            {
                Vector2 a = profil[s], b = profil[s + 1], d = b - a;
                var n = new Vector2(d.y, -d.x).normalized;
                int premier = sommets.Count;
                for (int i = 0; i <= cotes; i++)
                {
                    float u = i / (float)cotes * Mathf.PI * 2f;
                    float c = Mathf.Cos(u), si = Mathf.Sin(u);
                    sommets.Add(new Vector3(a.x * c, a.y, a.x * si));
                    sommets.Add(new Vector3(b.x * c, b.y, b.x * si));
                    var normale = new Vector3(n.x * c, n.y, n.x * si);
                    normales.Add(normale);
                    normales.Add(normale);
                }
                for (int i = 0; i < cotes; i++)
                {
                    int v00 = premier + 2 * i, v10 = v00 + 1, v01 = v00 + 2, v11 = v00 + 3;
                    triangles.AddRange(new[] { v00, v10, v01, v10, v11, v01 });
                }
            }
            var maillage = new Mesh { name = nom };
            maillage.SetVertices(sommets);
            maillage.SetNormals(normales);
            maillage.SetTriangles(triangles, 0);
            maillage.RecalculateBounds();
            AssetDatabase.CreateAsset(maillage, chemin);
            return maillage;
        }

        // Le matériau « nom » s'il existe déjà (rien n'est touché), sinon créé de cette couleur, avec cet éclat métallique
        // et ce poli.
        static Material MateriauMetallique(string nom, Color couleur, float metal, float poli)
        {
            bool nouveau = !AssetDatabase.LoadAssetAtPath<Material>($"{DossierMateriaux}/{nom}.mat");
            var materiau = MateriauExistant(nom, couleur);
            if (!nouveau) return materiau;
            if (materiau.HasProperty("_Metallic")) materiau.SetFloat("_Metallic", metal);
            if (materiau.HasProperty("_Smoothness")) materiau.SetFloat("_Smoothness", poli);
            EditorUtility.SetDirty(materiau);
            return materiau;
        }

        // L'abreuvoir du poulailler, dans l'enclos devant à droite (en face de la mangeoire), tourné pour qu'on
        // verse et qu'on regarde depuis l'intérieur de l'enclos. Posé sur un emplacement du poulailler, à sa place
        // exacte : le prefab imbriqué n'a aucune position à retenir.
        static void AjouterAbreuvoirPoule(Transform poulailler, Vector2 taille, GameObject modele)
        {
            var emplacement = Vide("EmplacementAbreuvoir", poulailler, new Vector3(taille.x / 2f - 0.6f, 0f, -taille.y / 2f + 0.6f));
            emplacement.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var abreuvoir = (GameObject)PrefabUtility.InstantiatePrefab(modele, emplacement);
            abreuvoir.name = PrefabAbreuvoirPoule;
        }
    }
}
