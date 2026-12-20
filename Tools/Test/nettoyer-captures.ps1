# Supprime les captures d'écran faites pour les tests, pour libérer de l'espace (voir « Façon de travailler » dans CLAUDE.md) :
#   - Logs (projet d'origine et miroir du banc), SAUF Logs\Retours (signalements [F11] de Benjamin), Logs\Vitrine et Logs\Verification ;
#   - Captures\ : seulement les vues de « Captures des routes » (<endroit>-sud/nord/pres-sud/pres-nord.png), rien d'autre ;
#   - le dossier temporaire de Claude pour ce projet (rendus Blender, planches, captures), SAUF son dossier « images » (les images collées par Benjamin).
#   - (2026-12-20) les captures de Blender gardées par Claude dans ses dossiers de session (tool-results\mcp-blender-blob-*) : les plus nombreuses.
# Lancement : « & .\Tools\Test\nettoyer-captures.ps1 » (pas « powershell -File … » depuis Claude : accès refusé, rien ne se supprime).
# Ne touche jamais aux références (Horses\Reference), aux textures ni à Assets.
# Chemins : le projet est retrouvé depuis l'emplacement du script (Tools\Test\..\..) ; le miroir est « <projet>_Banc ».
param(
    [string]$Original = "",
    [string]$Miroir = "",
    [string]$TempClaude = "C:\Users\benja\AppData\Local\Temp\claude\c--Users-benja-DontTouchMyRanch",
    [string]$SessionsClaude = "C:\Users\benja\.claude\projects\c--Users-benja-DontTouchMyRanch"
)
if (-not $Original) {
    if (-not $PSScriptRoot) { Write-Error "Lance le script depuis son fichier (ou donne -Original <dossier du projet>) : rien n'est supprimé."; exit 1 }
    $Original = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
}
# garde-fou : ce doit être le projet Unity (sinon on pourrait balayer n'importe quel dossier)
if (-not $Original -or -not (Test-Path (Join-Path $Original "Assets")) -or -not (Test-Path (Join-Path $Original "ProjectSettings"))) {
    Write-Error "« $Original » n'est pas le projet Unity : rien n'est supprimé."; exit 1
}
if (-not $Miroir) { $Miroir = "${Original}_Banc" }
$extensions = "*.png", "*.jpg", "*.jpeg", "*.gif"
$total = 0; $nombre = 0; $refus = 0

function Supprimer($f) {
    try { $taille = $f.Length; Remove-Item -LiteralPath $f.FullName -Force -ErrorAction Stop; $script:total += $taille; $script:nombre++ } catch { $script:refus++ }
}

# Logs et dossier temporaire de Claude : toutes les images, sauf les dossiers protégés
$racines = @("$Original\Logs", "$Miroir\Logs", $TempClaude) | Where-Object { $_ -and (Test-Path $_) }
if ($racines) {
    foreach ($f in (Get-ChildItem -LiteralPath $racines -Recurse -File -ErrorAction SilentlyContinue)) {
        if ($extensions -notcontains ("*" + $f.Extension.ToLowerInvariant())) { continue }
        # Les images collées par Benjamin, ses signalements [F11] (Logs\Retours), la vitrine et la vérification du projet : jamais.
        if ($f.FullName -match '\\images\\|\\CarteVueDuCiel\\|\\Retours\\|\\Logs\\Vitrine\\|\\Logs\\Verification\\') { continue }
        Supprimer $f
    }
}

# Les captures de Blender des sessions de Claude sur ce projet : seulement les fichiers « mcp-blender-blob-* »
if (Test-Path $SessionsClaude) {
    foreach ($f in (Get-ChildItem -LiteralPath $SessionsClaude -Recurse -File -Filter "mcp-blender-blob-*" -ErrorAction SilentlyContinue)) {
        if ($f.FullName -match '\\tool-results\\' -and $extensions -contains ("*" + $f.Extension.ToLowerInvariant())) { Supprimer $f }
    }
}

# Captures\ : seulement les vues de CapturesRoutes
$captures = Join-Path $Original "Captures"
if (Test-Path $captures) {
    foreach ($f in (Get-ChildItem -LiteralPath $captures -File -Filter *.png -ErrorAction SilentlyContinue)) {
        if ($f.Name -match '-(sud|nord|pres-sud|pres-nord)\.png$') { Supprimer $f }
    }
}
"{0} captures supprimées, {1:N0} Mo libérés" -f $nombre, ($total / 1MB)
if ($refus) { "ATTENTION : $refus captures n'ont pas pu être supprimées" }
