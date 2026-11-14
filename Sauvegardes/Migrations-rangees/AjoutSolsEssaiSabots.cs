using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // Migration (scène ouverte : le bac à sable ; relançable : la piste déjà posée est remplacée) : une PISTE D'ESSAI DES SOLS pour écouter les sabots
    // (2026-11-02, Benjamin : « ajoute tous les différents sols pour tester les bruits de pas ; ajoute les routes »). Une bande par sol de TypeSol (terre,
    // herbe, sable, cailloux, bois, béton / route, boue, eau, neige), côte à côte, longues de `LongueurBande` pour y galoper, posées à plat sur le sol
    // devant le joueur de la scène et tournées comme lui. Chaque bande a un vrai collider (les rayons des sabots la touchent) et un SolSonore de son
    // type (elle sonne comme ce qu'elle est, quel que soit son matériau). La scène est marquée modifiée, pas enregistrée.
    public static partial class ConstructeurScene
    {
        const string NomPisteSols = "Piste d'essai des sols (sabots)";
        // Bandes jointives et larges (2026-11-02) : avec 1 m d'herbe entre des bandes de 5 m, le cheval qui déviait un peu (ou un sabot au galop) se posait
        // sur l'herbe (mesuré monté : 3 appuis en herbe sur 20 sur la route ; Benjamin : « il détecte l'herbe et le sol où je suis »).
        const float LongueurBande = 50f, LargeurBande = 8f, EcartBandes = 0f, EpaisseurBande = 0.1f;
        // Le dessus des bandes dépasse le sol de 2 cm (pas de scintillement, une marche que le cheval franchit sans s'en rendre compte).
        const float DessusBande = 0.02f;
        // À quelle distance devant le joueur commence la piste.
        const float DistancePiste = 12f;

        static readonly (TypeSol sol, string nom, Color couleur)[] BandesSols =
        {
            (TypeSol.Terre, "Terre", new Color(0.45f, 0.32f, 0.2f)),
            (TypeSol.Herbe, "Herbe", new Color(0.33f, 0.55f, 0.24f)),
            (TypeSol.Sable, "Sable", new Color(0.86f, 0.76f, 0.55f)),
            (TypeSol.Cailloux, "Cailloux", new Color(0.55f, 0.55f, 0.52f)),
            (TypeSol.Bois, "Bois", new Color(0.6f, 0.4f, 0.22f)),
            (TypeSol.Beton, "Route", new Color(0.22f, 0.22f, 0.24f)),
            (TypeSol.Boue, "Boue", new Color(0.27f, 0.2f, 0.13f)),
            (TypeSol.Eau, "Eau", new Color(0.25f, 0.45f, 0.7f)),
            (TypeSol.Neige, "Neige", new Color(0.94f, 0.95f, 0.97f)),
        };

        [MenuItem("Ranch/Migrations/Chevaux : piste d'essai des sols (bruit des sabots, bac à sable)")]
        public static void PoserPisteSols()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Ranch : quitte le mode Play avant cette migration.");
                return;
            }
            // Une piste déjà posée (par cette migration) est remplacée : seulement elle, rien d'autre de la scène.
            var ancienne = TrouverDansScene(t => t.name == NomPisteSols);
            if (ancienne) Undo.DestroyObjectImmediate(ancienne.gameObject);
            var joueur = Object.FindAnyObjectByType<Joueur>();
            Vector3 depart = joueur ? joueur.transform.position : Vector3.zero;
            Vector3 avant = joueur ? Vector3.ProjectOnPlane(joueur.transform.forward, Vector3.up).normalized : Vector3.forward;
            if (avant.sqrMagnitude < 0.5f) avant = Vector3.forward;
            Vector3 centre = depart + avant * (DistancePiste + LongueurBande / 2f);
            // Le sol sous la piste (le plus haut des points sous ses coins et son milieu : rien ne s'enfonce dedans).
            float sol = float.NegativeInfinity;
            var rotation = Quaternion.LookRotation(avant, Vector3.up);
            float demiLargeur = (BandesSols.Length * (LargeurBande + EcartBandes)) / 2f;
            foreach (var coin in new[] { Vector3.zero, new Vector3(-demiLargeur, 0f, -LongueurBande / 2f), new Vector3(demiLargeur, 0f, -LongueurBande / 2f),
                                         new Vector3(-demiLargeur, 0f, LongueurBande / 2f), new Vector3(demiLargeur, 0f, LongueurBande / 2f) })
            {
                var p = centre + rotation * coin;
                if (Physics.Raycast(p + Vector3.up * 50f, Vector3.down, out var h, 200f, ~0, QueryTriggerInteraction.Ignore)) sol = Mathf.Max(sol, h.point.y);
            }
            if (float.IsNegativeInfinity(sol)) sol = depart.y;
            centre.y = sol;

            var racine = new GameObject(NomPisteSols).transform;
            racine.SetPositionAndRotation(centre, rotation);
            for (int i = 0; i < BandesSols.Length; i++)
            {
                var (type, nom, couleur) = BandesSols[i];
                float x = -demiLargeur + (LargeurBande + EcartBandes) * (i + 0.5f);
                var bande = Bloc(PrimitiveType.Cube, "Bande " + nom, racine, new Vector3(x, DessusBande - EpaisseurBande / 2f, 0f),
                    new Vector3(LargeurBande, EpaisseurBande, LongueurBande), MateriauExistant("SolEssai" + nom, couleur));
                bande.AddComponent<SolSonore>().Type = type;
            }
            Undo.RegisterCreatedObjectUndo(racine.gameObject, "Piste d'essai des sols");
            EditorSceneManager.MarkSceneDirty(racine.gameObject.scene);
            Selection.activeTransform = racine;
            Debug.Log($"Ranch : piste d'essai des sols posée {DistancePiste:0} m devant le joueur ({BandesSols.Length} bandes de {LongueurBande:0} m, de gauche à droite : " +
                      $"{string.Join(", ", System.Array.ConvertAll(BandesSols, b => b.nom))}). Enregistre la scène pour la garder.");
        }
    }
}
