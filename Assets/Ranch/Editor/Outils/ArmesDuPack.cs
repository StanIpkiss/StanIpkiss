using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // LE PACK D'ARMES « Low Poly Weapons VOL.1 » (2026-11-29, donné par Benjamin : « répare les textures ; le pack, c'est juste un proto, on le
    // changera après ») : ses matériaux sont faits pour l'ancien rendu d'Unity (shader Standard : rose dans notre URP). Ils passent en
    // « Universal Render Pipeline/Lit », leur texture en BaseMap (sinon la texture du pack, Textures_Guns.png), un peu mat.
    // Une seule fois, tout seul à l'ouverture de l'éditeur (relancé : rien ne change, ils sont déjà en URP) ; aussi un bouton dans la fenêtre.
    public static class ArmesDuPack
    {
        const string Dossier = "Assets/Low Poly Weapons VOL.1";

        [InitializeOnLoadMethod]
        static void Planifier() => EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || !AssetDatabase.IsValidFolder(Dossier)) return;
            Reparer(false);
        };

        [OutilRanch("Ranch/Objets/Armes du pack : réparer les matériaux (URP)")]
        public static void ReparerDepuisLaFenetre() => Reparer(true);

        static void Reparer(bool direTout)
        {
            if (!AssetDatabase.IsValidFolder(Dossier)) { if (direTout) Debug.LogWarning($"Armes du pack : le dossier « {Dossier} » n'existe pas."); return; }
            var urp = Shader.Find("Universal Render Pipeline/Lit");
            if (!urp) { Debug.LogError("Armes du pack : le shader « Universal Render Pipeline/Lit » est introuvable."); return; }
            var texturePack = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Dossier}/Textures_Guns.png");
            int faits = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { Dossier }))
            {
                var chemin = AssetDatabase.GUIDToAssetPath(guid);
                var mat = AssetDatabase.LoadAssetAtPath<Material>(chemin);
                if (!mat || mat.shader == urp) continue;
                var texture = mat.HasProperty("_MainTex") ? mat.GetTexture("_MainTex") : null;
                if (!texture) texture = texturePack;
                var couleur = mat.HasProperty("_Color") ? mat.GetColor("_Color") : Color.white;
                mat.shader = urp;
                if (texture) mat.SetTexture("_BaseMap", texture);
                mat.SetColor("_BaseColor", couleur);
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.25f);
                if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.1f);
                EditorUtility.SetDirty(mat);
                faits++;
            }
            if (faits > 0) AssetDatabase.SaveAssets();
            if (faits > 0 || direTout) Debug.Log($"Armes du pack : {faits} matériau(x) passé(s) en URP (texture : {(texturePack ? texturePack.name : "celle du matériau")}).");
        }
    }
}
