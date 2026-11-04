#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using UnityEngine;

namespace Ranch.Tests
{
    // Le pelage non brossé sur le modèle animé (PelageModele + shader Ranch/CouleurSommets) : le FBX a ses UV de pelage (teinte du corps,
    // tirage et zone des mèches) ; cheval feutré partout puis brossé partout : le désordre suit Pelage, le corps change de couleur, les
    // mèches disparaissent. Images de profil feutré / brossé ; mesure de la couleur moyenne du cheval à l'écran.
    public class ChevalPelage : Scenario
    {
        public override string Description => "le pelage non brossé suit Pelage : nuances du corps et mèches au feutré, robe de base au brossé";
        public override float DureeMax => 30f;

        public override IEnumerator Jouer(Banc banc)
        {
            banc.Sol(300f);
            var objet = banc.Poser("Cheval", new Vector3(0f, 0.05f, 0f));
            var pelage = objet.GetComponent<Pelage>();
            var modele = objet.transform.Find("ModeleAnime");
            banc.Verifier(pelage && modele, "le prefab Cheval a Pelage et son modèle animé");
            if (!pelage || !modele) yield break;
            var visuel = modele.GetComponent<PelageModele>();
            if (!visuel)
            {
                banc.Note("PelageModele absent du prefab (migration « Cheval : pelage non brossé (rendu et LOD) » pas lancée) : ajouté pour l'essai");
                visuel = modele.gameObject.AddComponent<PelageModele>();
            }
            var peaux = modele.GetComponentsInChildren<SkinnedMeshRenderer>(true).ToDictionary(r => r.name);
            banc.Verifier(peaux.ContainsKey("Pelage") && peaux.ContainsKey("Corps"), "le modèle a le corps et les mèches (Pelage)");
            if (!peaux.ContainsKey("Pelage")) yield break;
            // Les UV de pelage (Read/Write coupé à l'import : illisibles ici) sont vérifiées sur le FBX, côté Blender.

            banc.CameraSuit("profil", objet.transform, new Vector3(5f, 1.6f, 0f), 1.3f, 32f);
            // feutré partout : Fixer ne fait que baisser ; on passe par les valeurs sérialisées
            var champ = typeof(Pelage).GetField("emmelement", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            champ.SetValue(pelage, new[] { 1f, 1f, 1f, 1f });
            yield return banc.Attendre(1f);
            banc.Verifier(visuel.Desordre.x > 0.99f && visuel.Desordre.w > 0.99f, $"feutré : désordre donné au shader {visuel.Desordre}");
            banc.Capturer("feutre");
            for (int z = 0; z < Pelage.Zones; z++) pelage.Fixer(z, 0f);
            yield return banc.Attendre(1f);
            banc.Verifier(visuel.Desordre.magnitude < 0.01f, $"brossé : désordre donné au shader {visuel.Desordre}");
            banc.Capturer("brosse");
        }
    }
}
#endif
