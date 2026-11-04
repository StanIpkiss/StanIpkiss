#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using UnityEngine;

namespace Ranch.Tests
{
    // Les mèches du pelage se voient-elles dans Unity ? Même vue rapprochée (épaule, flanc) du cheval feutré, avec puis sans les mèches.
    public class ChevalPelageVisible : Scenario
    {
        public override string Description => "les mèches du pelage se voient (images avec / sans mèches, même vue)";
        public override float DureeMax => 20f;

        public override IEnumerator Jouer(Banc banc)
        {
            banc.Sol(300f);
            var objet = banc.Poser("Cheval", new Vector3(0f, 0.05f, 0f));
            var modele = objet.transform.Find("ModeleAnime");
            var visuel = modele.GetComponent<PelageModele>() ?? modele.gameObject.AddComponent<PelageModele>();
            var pelage = objet.GetComponent<Pelage>();
            var champ = typeof(Pelage).GetField("emmelement", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            champ.SetValue(pelage, new[] { 1f, 1f, 1f, 1f });
            var meches = modele.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(r => r.name.StartsWith("Pelage")).ToArray();
            banc.Note("rendus de mèches : " + string.Join(", ", meches.Select(r => $"{r.name} actif={r.enabled} ombres={r.shadowCastingMode}")));
            banc.CameraSuit("pres", objet.transform, new Vector3(2.6f, 1.7f, -0.6f), 1.4f, 35f);
            banc.CameraSuit("loin", objet.transform, new Vector3(5.5f, 2.0f, -1.5f), 1.2f, 35f);
            yield return banc.Attendre(1.5f);
            banc.Capturer("avec");
            // pose de repos (Animator coupé, os remis à la pose du FBX) : les mèches ressortent-elles ?
            var animator = modele.GetComponentInChildren<Animator>();
            animator.enabled = false;
            var crins = modele.GetComponent<RessortsCrins>(); if (crins) crins.enabled = false;
            var fbx = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Ranch/Modeles/Cheval/Cheval.fbx");
            var ref_ = fbx.GetComponentsInChildren<Transform>(true).ToDictionary(t => t.name);
            foreach (var t in animator.GetComponentsInChildren<Transform>(true))
                if (t != animator.transform && ref_.TryGetValue(t.name, out var r0)) { t.localPosition = r0.localPosition; t.localRotation = r0.localRotation; }
            yield return banc.Attendre(0.3f);
            banc.Capturer("avec_repos");
            animator.enabled = true;
            var corps = modele.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r => r.name == "Corps");
            corps.enabled = false;
            yield return banc.Attendre(0.3f);
            banc.Capturer("meches_seules");
            corps.enabled = true;
            foreach (var r in meches) banc.Note($"{r.name} : sommets {r.sharedMesh.vertexCount}, boîte {r.bounds.center} {r.bounds.size}, matériau {r.sharedMaterial?.name}/{r.sharedMaterial?.shader.name}");
            banc.Note($"Corps : boîte {corps.bounds.center} {corps.bounds.size}");
            foreach (var r in meches) r.enabled = false;
            yield return banc.Attendre(0.3f);
            banc.Capturer("sans");
        }
    }
}
#endif
