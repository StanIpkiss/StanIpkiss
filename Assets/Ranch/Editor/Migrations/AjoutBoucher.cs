using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Migration : ajoute le boucher dans les scènes générées qui n'en ont pas, sans les reconstruire : en ville sur le
    // trottoir est, ou à côté de l'abattoir dans une scène sans ville. Une scène qui a déjà un boucher n'est pas touchée.
    public static partial class ConstructeurScene
    {
        [MenuItem("Ranch/Migrations/Ajouter le boucher aux scènes")]
        public static void AjouterBoucherAuxScenes() =>
            ModifierScenesGenerees("boucher (prefab Prefabs/NPC/PnjBoucher)", _ =>
            {
                var faits = new List<string>();
                if (Object.FindAnyObjectByType<Boucher>(FindObjectsInactive.Include)) return faits;
                var abattoir = Object.FindAnyObjectByType<Abattoir>(FindObjectsInactive.Include);
                if (!abattoir)
                {
                    Debug.LogWarning("Ranch : pas d'abattoir dans cette scène, boucher non ajouté.");
                    return faits;
                }
                var reglages = ChargerOuCreerReglages();
                if (GameObject.Find("Ville"))
                    ConstruireBoucher(null, reglages, PositionBoucherVille, PositionBoucherVille + Vector3.left);
                else
                {
                    var t = abattoir.transform;
                    ConstruireBoucher(null, reglages, t.position + t.right * 3f, t.position + t.right * 3f + t.forward);
                }
                faits.Add("boucher ajouté");
                faits.AddRange(DonnerHorairesAuxCommercants());
                return faits;
            });
    }
}
