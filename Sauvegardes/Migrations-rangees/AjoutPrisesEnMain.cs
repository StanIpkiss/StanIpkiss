using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Migration (relançable : une prise déjà posée n'est pas touchée) : les objets tenus reçoivent leur PriseEnMain (où va le poignet du joueur),
    // voir CLAUDE.md « Les objets tenus sont dans la main du joueur ». Un objet à la fois (demande de Benjamin, 2026-10-26) :
    //  - Lasso : le poignet droit sous le bas du rouleau (la corde part du haut), dans le repère du lasso (pas du rouleau, qui tourne).
    // Lancée seule une fois par machine, et depuis le menu.
    public static partial class ConstructeurScene
    {
        static string ClePrisesEnMain => "Ranch.PrisesEnMain14." + Application.dataPath.GetHashCode();

        [InitializeOnLoadMethod]
        static void LancerPrisesEnMainSiPret()
        {
            EditorApplication.delayCall += PrisesEnMainQuandPret;
        }

        // Pas pendant une compilation, un import ou le mode Play : on réessaie à l'image suivante de l'éditeur.
        static void PrisesEnMainQuandPret()
        {
            if (Application.isBatchMode || EditorPrefs.GetBool(ClePrisesEnMain, false)) return;
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += PrisesEnMainQuandPret;
                return;
            }
            if (!TrouverPrefab("Lasso")) return;
            EditorPrefs.SetBool(ClePrisesEnMain, true);
            AjouterPrisesEnMain();
        }

        [MenuItem("Ranch/Migrations/Objets : prises en main (lasso)")]
        public static void AjouterPrisesEnMain()
        {
            var prefab = TrouverPrefab("Lasso");
            if (!prefab)
            {
                Debug.LogError("Ranch : prise en main du lasso impossible : prefab Objets/Lasso introuvable.");
                return;
            }
            string resultat = "rien";
            ModifierPrefab(AssetDatabase.GetAssetPath(prefab), contenu =>
            {
                // Une prise déjà réglée à la main (avec la direction des doigts) n'est pas touchée ; celle de la v1 (poignet seul) est complétée.
                var prise = contenu.GetComponent<PriseEnMain>();
                if (prise && prise.OrienteDoigtsDroits)
                {
                    resultat = "le lasso a déjà sa prise en main, rien n'est touché";
                    return false;
                }
                var lasso = contenu.GetComponent<Lasso>();
                var so = lasso ? new SerializedObject(lasso) : null;
                var rouleau = so?.FindProperty("rouleau")?.objectReferenceValue as Transform;
                float rayon = so?.FindProperty("rayonRouleau")?.floatValue ?? 0.13f;
                // Le poignet 6 cm sous le bas du rouleau (la corde part de +Z, le haut), les doigts vers son centre : la main, verticale, le
                // tient par le bas (essayé au banc : doigts vers le bord = main trop couchée).
                Vector3 Point(float z) => rouleau
                    ? contenu.transform.InverseTransformPoint(rouleau.TransformPoint(new Vector3(0f, 0f, z)))
                    : new Vector3(0f, 0f, z);
                Vector3 poignet = Point(-rayon - 0.06f), doigts = Point(0f);
                if (!prise) prise = contenu.AddComponent<PriseEnMain>();
                prise.Regler(null, poignet, doigts, false, Vector3.zero);
                resultat = $"lasso : poignet droit à {poignet}, doigts vers {doigts} (repère du lasso)";
                return true;
            });
            // La poule dans les bras : contre la poitrine (avant : au milieu de la vue, collée à la caméra une fois le corps visible). Seulement
            // si sa place est encore celle d'origine.
            var poule = TrouverPrefab("Poule");
            if (poule)
                ModifierPrefab(AssetDatabase.GetAssetPath(poule), contenu =>
                {
                    var script = contenu.GetComponent<Poule>();
                    var champ = script ? new SerializedObject(script).FindProperty("positionDansLesBras") : null;
                    bool change = false;
                    if (champ != null && (champ.vector3Value - new Vector3(0f, -0.35f, 0.55f)).sqrMagnitude < 1e-6f)
                    {
                        champ.vector3Value = new Vector3(0f, -0.6f, 0.3f);
                        champ.serializedObject.ApplyModifiedPropertiesWithoutUndo();
                        resultat += " ; poule dans les bras : (0 ; -0,35 ; 0,55) -> (0 ; -0,6 ; 0,3)";
                        change = true;
                    }
                    // Sa prise : deux mains sous le ventre, de chaque côté, les doigts vers le haut du corps ; mesurée sur son maillage (la boîte
                    // du rendu animé est élargie : 1,1 m de large).
                    if (!contenu.GetComponent<PriseEnMain>())
                    {
                        var peau = contenu.GetComponentInChildren<SkinnedMeshRenderer>(true);
                        if (peau && peau.sharedMesh)
                        {
                            var b = new Bounds(contenu.transform.InverseTransformPoint(peau.transform.TransformPoint(peau.sharedMesh.bounds.center)), Vector3.zero);
                            var m = peau.sharedMesh.bounds;
                            for (int i = 0; i < 8; i++)
                                b.Encapsulate(contenu.transform.InverseTransformPoint(peau.transform.TransformPoint(m.center + Vector3.Scale(m.extents,
                                    new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1)))));
                            Vector3 c = b.center, e = b.extents;
                            var prisePoule = contenu.AddComponent<PriseEnMain>();
                            prisePoule.Regler(null, new Vector3(c.x + e.x * 0.6f, c.y - e.y * 0.5f, c.z), new Vector3(c.x + e.x * 0.2f, c.y + e.y * 0.2f, c.z),
                                              true, new Vector3(c.x - e.x * 0.6f, c.y - e.y * 0.5f, c.z));
                            resultat += $" ; poule : prise à deux mains (corps {b.size:F2} m)";
                            change = true;
                        }
                    }
                    return change;
                });
            // La cigarette : au repos, à 11 cm devant les yeux, la main venait se coller à la caméra (« la main est énorme ») -> à hauteur de
            // poitrine, côté droit. Sa prise : le poignet sous le filtre, les doigts vers elle (tenue entre deux doigts).
            var cigarette = TrouverPrefab("Cigarette");
            if (cigarette)
                ModifierPrefab(AssetDatabase.GetAssetPath(cigarette), contenu =>
                {
                    var script = contenu.GetComponent<Cigarette>();
                    if (!script) return false;
                    bool change = false;
                    var champ = new SerializedObject(script).FindProperty("positionEnMain");
                    if (champ != null && (champ.vector3Value - new Vector3(0.08f, -0.06f, 0.11f)).sqrMagnitude < 1e-6f)
                    {
                        champ.vector3Value = new Vector3(0.16f, -0.26f, 0.38f);
                        champ.serializedObject.ApplyModifiedPropertiesWithoutUndo();
                        resultat += " ; cigarette au repos : (0,08 ; -0,06 ; 0,11) -> (0,16 ; -0,26 ; 0,38)";
                        change = true;
                    }
                    // Le poignet à droite et un peu sous la cigarette, les doigts vers elle (vers la gauche) : portée à la bouche, la main arrive
                    // par le côté. La v1 (poignet juste dessous) faisait monter les doigts devant les yeux. Une prise réglée à la main est gardée.
                    var priseCig = contenu.GetComponent<PriseEnMain>();
                    Vector3 poignetActuel = priseCig ? contenu.transform.InverseTransformPoint(priseCig.PoignetDroit) : Vector3.zero;
                    // v3 (« la main cache la cigarette en fumant, baisse-la un peu ») : le poignet plus bas sous la cigarette, les doigts remontent
                    // vers elle ; elle dépasse au-dessus des doigts.
                    bool ancienne = priseCig && ((poignetActuel - new Vector3(0f, -0.08f, -0.02f)).sqrMagnitude < 1e-6f
                                                 || (poignetActuel - new Vector3(0.08f, -0.05f, -0.02f)).sqrMagnitude < 1e-6f
                                                 || (poignetActuel - new Vector3(0.07f, -0.025f, -0.03f)).sqrMagnitude < 1e-6f
                                                 || (poignetActuel - new Vector3(0.045f, -0.085f, -0.01f)).sqrMagnitude < 1e-6f
                                                 || (poignetActuel - new Vector3(0.11f, -0.04f, 0f)).sqrMagnitude < 1e-6f);
                    if (!priseCig || ancienne)
                    {
                        // v4 : doigts qui remontaient vers elle = bouts des doigts au-dessus d'elle (mesuré : main à 28 % de l'écran, cigarette
                        // à 21 %). Les doigts passent SOUS elle, presque à l'horizontale : elle repose dessus et dépasse.
                        if (!priseCig) priseCig = contenu.AddComponent<PriseEnMain>();
                        // (v4 à −0,04 : la main presque sous l'écran, 2 % ; un cran plus haut pour la voir aussi)
                        priseCig.Regler(null, new Vector3(0.11f, -0.022f, 0f), new Vector3(-0.02f, -0.015f, 0.02f), false, Vector3.zero);
                        resultat += " ; cigarette : les doigts sous elle";
                        change = true;
                    }
                    // La chaleur de la braise « trop imposante » (2026-10-26) : sa lumière éclairait en rouge tout ce qui est près (portée 0,6 m,
                    // jusqu'à 0,8) et son éclat faisait un gros halo : lumière 0,25 au plus, portée 0,3 m ; éclat 4 -> 1,6.
                    var reglagesCig = new SerializedObject(script);
                    var intensite = reglagesCig.FindProperty("intensiteLueur");
                    if (intensite != null && (intensite.vector2Value - new Vector2(0.05f, 0.8f)).sqrMagnitude < 1e-6f)
                    {
                        intensite.vector2Value = new Vector2(0.02f, 0.25f);
                        resultat += " ; braise : lumière 0,8 -> 0,25";
                        change = true;
                    }
                    var couleur = reglagesCig.FindProperty("couleurBraise");
                    if (couleur != null && Mathf.Approximately(couleur.colorValue.r, 4f))
                    {
                        couleur.colorValue = new Color(1.6f, 0.36f, 0.06f, 1f);
                        resultat += " ; braise : éclat 4 -> 1,6";
                        change = true;
                    }
                    reglagesCig.ApplyModifiedPropertiesWithoutUndo();
                    var lumiere = (reglagesCig.FindProperty("lueur").objectReferenceValue as Light);
                    if (lumiere && Mathf.Approximately(lumiere.range, 0.6f))
                    {
                        lumiere.range = 0.3f;
                        resultat += " ; portée de la lumière 0,6 -> 0,3 m";
                        change = true;
                    }
                    // À la bouche, la main était dans le plan de coupe de la caméra (découpée : « elle traverse la caméra ») : la cigarette
                    // à la bouche un peu avancée et plus basse, la main reste devant la caméra et se voit en bas de l'écran.
                    var bouche = new SerializedObject(script).FindProperty("positionBouche");
                    // Mesuré : à 0,13 m, le pouce était à 6,1 cm de la caméra (plan de coupe 5 cm) : 0,16 m.
                    if (bouche != null && ((bouche.vector3Value - new Vector3(0.004f, -0.05f, 0.055f)).sqrMagnitude < 1e-6f
                                           || (bouche.vector3Value - new Vector3(0.01f, -0.075f, 0.13f)).sqrMagnitude < 1e-6f))
                    {
                        bouche.vector3Value = new Vector3(0.01f, -0.085f, 0.16f);
                        bouche.serializedObject.ApplyModifiedPropertiesWithoutUndo();
                        resultat += " ; cigarette à la bouche -> (0,01 ; -0,085 ; 0,16)";
                        change = true;
                    }
                    return change;
                });
            // (la valeur de `positionEnMain` dans Recipient.cs)
            var placeParDefaut = new Vector3(0.3f, -0.42f, 0.62f);
            // Le seau et la bonbonne tenus par l'anse / la poignée (Benjamin, 2026-10-26), pendus le long de la jambe droite : le poignet juste
            // au-dessus de l'anse, les doigts refermés dessus ; leur place en main (la racine, dans le repère de la caméra) se déduit de
            // l'anse pour que la main tombe dessus, à hauteur de hanche. Avant : prise automatique, tenus par-dessous devant la poitrine.
            foreach (var (nom, anse) in new[] { ("Seau", "AnseHaut"), ("Bonbonne", "Poignee") })
            {
                var prefabRecipient = TrouverPrefab(nom);
                if (!prefabRecipient) continue;
                ModifierPrefab(AssetDatabase.GetAssetPath(prefabRecipient), contenu =>
                {
                    if (contenu.GetComponent<PriseEnMain>()) return false;   // déjà réglé (à la main ou par cette migration)
                    var recipient = contenu.GetComponent<Recipient>();
                    var poignee = contenu.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == anse);
                    if (!recipient || !poignee) return false;
                    // Le haut de la poignée (son maillage), dans le repère de la racine.
                    var filtre = poignee.GetComponent<MeshFilter>();
                    Vector3 haut = filtre && filtre.sharedMesh
                        ? poignee.TransformPoint(filtre.sharedMesh.bounds.center + Vector3.up * filtre.sharedMesh.bounds.extents.y)
                        : poignee.position;
                    Vector3 poignet = contenu.transform.InverseTransformPoint(haut + Vector3.up * 0.05f);
                    Vector3 doigts = contenu.transform.InverseTransformPoint(haut + new Vector3(0f, -0.03f, 0.02f));
                    contenu.AddComponent<PriseEnMain>().Regler(null, poignet, doigts, false, Vector3.zero);
                    // La main à hauteur de hanche, à droite, un peu devant : la racine en dessous, d'autant.
                    Vector3 main = new Vector3(0.24f, -0.72f, 0.12f);
                    Vector3 decalage = Vector3.Scale(contenu.transform.InverseTransformPoint(haut + Vector3.up * 0.05f), contenu.transform.lossyScale);
                    var place = new SerializedObject(recipient).FindProperty("positionEnMain");
                    // Seulement si la place en main vaut encore celle du script (une place réglée par Benjamin est gardée : la prise est posée, la
                    // place est signalée à revoir).
                    if ((place.vector3Value - placeParDefaut).sqrMagnitude > 1e-6f)
                    {
                        resultat += $" ; {nom} : tenu par {anse} ; place en main {place.vector3Value:F2} gardée (réglée à la main ; proposée : {main - decalage:F2})";
                        return true;
                    }
                    place.vector3Value = main - decalage;
                    place.serializedObject.ApplyModifiedPropertiesWithoutUndo();
                    resultat += $" ; {nom} : tenu par {anse}, en main à {place.vector3Value:F2}";
                    return true;
                });
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"Ranch : prises en main : {resultat}.");
        }
    }
}
