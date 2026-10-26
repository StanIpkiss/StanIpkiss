# Supprime les captures d'écran faites pour les tests, pour libérer de l'espace (voir « Façon de travailler » dans CLAUDE.md) :
#   - Logs\Tests (projet d'origine et miroir du banc) ;
#   - le dossier temporaire de Claude pour ce projet (rendus Blender, planches, captures), SAUF son dossier « images » (les images collées par Benjamin) ;
#   - jamais les signalements de Benjamin (Logs\Retours, touche F11).
# Ne touche jamais aux références (Horses\Reference), aux textures ni à Assets.
param(
    [string]$Original = "C:\Users\benja\DontTouchMyRanch",
    [string]$Miroir = "C:\Users\benja\DontTouchMyRanch_Banc",
    [string]$TempClaude = "C:\Users\benja\AppData\Local\Temp\claude\c--Users-benja-DontTouchMyRanch"
)
$extensions = "*.png", "*.jpg", "*.jpeg", "*.gif"
$racines = @("$Original\Logs", "$Miroir\Logs", $TempClaude) | Where-Object { Test-Path $_ }
$total = 0; $nombre = 0
foreach ($f in (Get-ChildItem $racines -Recurse -File -Include $extensions -ErrorAction SilentlyContinue)) {
    # Les images collées par Benjamin, et ses signalements [F11] (Logs\Retours) : jamais.
    if ($f.FullName -match '\\images\\|\\Retours\\') { continue }
    try { $taille = $f.Length; Remove-Item -LiteralPath $f.FullName -Force -ErrorAction Stop; $total += $taille; $nombre++ } catch { }
}
"{0} captures supprimées, {1:N0} Mo libérés" -f $nombre, ($total / 1MB)
