using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Les bêtes sauvages du bac à sable. Chaque bête qui peut être sauvage (prefabs Bovin, Cheval, TaureauNoir) a le
    // composant BeteSauvage et sa case « Sauvage » (décochée sur les prefabs : une bête à quelqu'un). Au nord-est, dans
    // la prairie libre, des bêtes ordinaires dont la case est cochée : un taureau, une vache, un cheval et le taureau
    // noir. Pour un bac à sable déjà construit : Migrations/AjoutBetesSauvages.
    public static partial class ConstructeurScene
    {
        const string NomTaureauSauvage = "Taureau sauvage", NomVacheSauvage = "Vache sauvage", NomChevalSauvage = "Cheval sauvage",
            NomTaureauNoirSauvage = "Taureau noir sauvage", PrefabTaureauNoir = "TaureauNoir";
        static readonly string[] NomsBetesSauvages = { NomTaureauSauvage, NomVacheSauvage, NomChevalSauvage, NomTaureauNoirSauvage };

        // Chaque bête sauvage du bac à sable, posée si elle n'y est pas encore (par son nom) ; « faits » reçoit ce qui est posé.
        static void PoserBetesSauvages(List<string> faits)
        {
            var bovin = TrouverPrefab("Bovin");
            if (!bovin || !bovin.GetComponent<Bovin>()) Debug.LogWarning("Ranch : pas de prefab Animaux/Bovin : ni taureau ni vache sauvages.");
            else
            {
                PoserBoeufSauvage(bovin, NomTaureauSauvage, Bovin.Sexe.Taureau, new Vector3(30f, 0f, 30f), 200f, faits);
                PoserBoeufSauvage(bovin, NomVacheSauvage, Bovin.Sexe.Vache, new Vector3(36f, 0f, 20f), 140f, faits);
            }

            if (!TrouverDansScene(t => t.name == NomChevalSauvage))
            {
                var cheval = InstancierPrefab(PrefabCheval, ConstruireModeleChevalMonte, new Vector3(22f, 0f, 28f),
                    Quaternion.Euler(0f, 250f, 0f), DossierChevaux);
                cheval.name = NomChevalSauvage;
                var sauvage = RendreSauvage(cheval.gameObject);
                // Un cheval fuit plus vite et de plus loin qu'un bœuf : au galop.
                Regler(sauvage, "vitesseFuite", p => p.floatValue = 8f);
                Regler(sauvage, "distanceFuite", p => p.floatValue = 10f);
                faits.Add("cheval sauvage");
            }

            if (!TrouverDansScene(t => t.name == NomTaureauNoirSauvage))
            {
                var modele = TrouverPrefab(PrefabTaureauNoir);
                if (!modele) Debug.LogWarning($"Ranch : pas de prefab Animaux/{PrefabTaureauNoir} : pas de taureau noir sauvage.");
                else
                {
                    var taureau = (GameObject)PrefabUtility.InstantiatePrefab(modele);
                    taureau.transform.SetPositionAndRotation(new Vector3(40f, 0f, 38f), Quaternion.Euler(0f, 160f, 0f));
                    taureau.name = NomTaureauNoirSauvage;
                    var sauvage = RendreSauvage(taureau);
                    Regler(sauvage, "nom", p => p.stringValue = "le taureau noir");
                    faits.Add("taureau noir sauvage");
                }
            }
        }

        static void PoserBoeufSauvage(GameObject prefab, string nom, Bovin.Sexe sexe, Vector3 position, float angle, List<string> faits)
        {
            if (TrouverDansScene(t => t.name == nom)) return;
            var bete = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            bete.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, angle, 0f));
            bete.name = nom;
            Regler(bete.GetComponent<Bovin>(), "sexe", p => p.enumValueIndex = (int)sexe);
            RendreSauvage(bete);
            faits.Add(nom.ToLowerInvariant());
        }

        // Coche la case « Sauvage » de la bête (son composant vient de son prefab ; ajouté s'il lui manque).
        static BeteSauvage RendreSauvage(GameObject bete)
        {
            var sauvage = bete.GetComponent<BeteSauvage>();
            if (!sauvage) sauvage = bete.AddComponent<BeteSauvage>();
            Regler(sauvage, "sauvage", p => p.boolValue = true);
            return sauvage;
        }
    }
}
