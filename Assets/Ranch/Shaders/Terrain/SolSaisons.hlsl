#ifndef RANCH_SOL_SAISONS_INCLUDED
#define RANCH_SOL_SAISONS_INCLUDED

// Les saisons du sol (Docs/Exterieur.md « Sol des saisons »), pour le shader de terrain Ranch/Terrain (copie de celui d'URP).
// - Herbe : le sol d'herbe prend la teinte de l'herbe 3D de la saison. Il est reconnu à sa couleur (le vert domine) : le terrain ne dit pas quelle couche est quoi.
// - Hiver : la neige (_NeigeSol, la texture Neige) se pose d'abord au plus bas, entre les cailloux (la hauteur des sols : bleu de leur masque), par plaques,
//   puis couvre tout ; les pentes raides restent en partie nues. Elle fond au printemps. Les autres sols ne changent pas.
// _SaisonPoids vient du script Saison (x printemps, y été, z automne, w hiver) ; sans lui, l'été. _SaisonFixe (matériau) : une saison figée, pour la vitrine.

TEXTURE2D(_NeigeSol);       SAMPLER(sampler_NeigeSol);
TEXTURE2D(_NeigeSolRelief);
float4 _SaisonPoids;
float4 _SaisonFixe;
float _NeigeTaille, _NeigeNiveau, _NeigeDouceur, _NeigeCailloux, _NeigePlaques, _NeigeTaillePlaques, _NeigePente, _NeigeTrous, _NeigeTailleTrous;
float4 _TeintePrintemps, _TeinteEte, _TeinteAutomne, _TeinteHiver;
float _HerbeSeuil;
// La prairie dorée (couche HerbeSeche, 2026-11-08 : « en printemps pourquoi le sol est jaune ») : pas reconnaissable à sa couleur (trop proche du sable
// et des chemins ocre) ; la couche est marquée par la 4e composante de son « Diffuse Remap Max » (diffuseRemapMax.w = 0,5, posé par CoucheRelief),
// réglage du terrain qui ne joue qu'avec 4 couches au plus sans mélange par la hauteur (jamais ici).
float4 _TeinteSechePrintemps, _TeinteSecheEte, _TeinteSecheAutomne, _TeinteSecheHiver;
// Les feuilles mortes (2026-11-08, Benjamin : « des feuilles d'automne par terre aux alentours des arbres ») : en automne, le tapis _FeuillesSol
// (texture Feuilles de texture_sol.py) là où la carte des arbres _FeuillesCarte le dit (posée par CarteFeuillesAutomne : une tache autour de chaque
// arbre ; _FeuillesZone = coin x, z du terrain, 1 / sa taille en x, z ; 0 : pas de carte), par plaques.
TEXTURE2D(_FeuillesSol);    SAMPLER(sampler_FeuillesSol);
TEXTURE2D(_FeuillesCarte);  SAMPLER(sampler_FeuillesCarte);
float4 _FeuillesZone;
float _FeuillesTaille, _FeuillesForce;

// La part de prairie dorée en ce point (poids des couches marquées), pour un paquet de 4 couches (normalisées).
half PoidsHerbeSeche(half4 poidsCouches)
{
    half4 marquees = half4(abs(_DiffuseRemapScale0.w - 0.5) < 0.1, abs(_DiffuseRemapScale1.w - 0.5) < 0.1,
                           abs(_DiffuseRemapScale2.w - 0.5) < 0.1, abs(_DiffuseRemapScale3.w - 0.5) < 0.1);
    return dot(poidsCouches, marquees);
}

float4 PoidsSaisonSol()
{
    float4 p = dot(_SaisonFixe, 1.0) > 0.001 ? _SaisonFixe : _SaisonPoids;
    return dot(p, 1.0) < 0.001 ? float4(0, 1, 0, 0) : p;
}

float HacheSol(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }

float BruitSol(float2 p)
{
    float2 i = floor(p), f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(HacheSol(i), HacheSol(i + float2(1, 0)), f.x), lerp(HacheSol(i + float2(0, 1)), HacheSol(i + 1.0), f.x), f.y);
}

// hauteur : celle des sols mélangés en ce point (0 le fond, 1 le haut des pierres) ; normaleWS : la normale du sol, relief compris.
void AppliquerSaisonSol(float3 positionWS, half3 normaleWS, half hauteur, half seche, inout half3 albedo, inout half3 normalTS)
{
    float4 p = PoidsSaisonSol();

    half herbe = saturate((albedo.g - max(albedo.r, albedo.b)) * _HerbeSeuil);
    half3 teinte = _TeintePrintemps.rgb * p.x + _TeinteEte.rgb * p.y + _TeinteAutomne.rgb * p.z + _TeinteHiver.rgb * p.w;
    albedo *= lerp(half3(1, 1, 1), teinte, herbe);
    half3 teinteSeche = _TeinteSechePrintemps.rgb * p.x + _TeinteSecheEte.rgb * p.y + _TeinteSecheAutomne.rgb * p.z + _TeinteSecheHiver.rgb * p.w;
    albedo *= lerp(half3(1, 1, 1), teinteSeche, saturate(seche));

    // les feuilles mortes autour des arbres, en automne (elles arrivent et partent avec la saison ; la neige les couvre en hiver)
    if (p.z > 0.001 && _FeuillesZone.z > 0.0)
    {
        float2 uvCarte = (positionWS.xz - _FeuillesZone.xy) * _FeuillesZone.zw;
        if (all(uvCarte >= 0.0) && all(uvCarte <= 1.0))
        {
            half pres = SAMPLE_TEXTURE2D(_FeuillesCarte, sampler_FeuillesCarte, uvCarte).r;
            float2 q = positionWS.xz / 3.0;
            half taches = BruitSol(q + 53.0) * 0.6 + BruitSol(q * 2.6 + 11.0) * 0.4;
            half part = saturate((pres * _FeuillesForce - (1.0 - taches) * 0.6) / 0.15) * p.z;
            half3 feuilles = SAMPLE_TEXTURE2D(_FeuillesSol, sampler_FeuillesSol, positionWS.xz / max(_FeuillesTaille, 0.01)).rgb;
            albedo = lerp(albedo, feuilles, part);
        }
    }

    if (p.w <= 0.001) return;
    float2 uv = positionWS.xz / max(_NeigeTaille, 0.01);
    half3 couleurNeige = SAMPLE_TEXTURE2D(_NeigeSol, sampler_NeigeSol, uv).rgb;
    half3 reliefNeige = UnpackNormal(SAMPLE_TEXTURE2D(_NeigeSolRelief, sampler_NeigeSol, uv));
    float2 q = positionWS.xz / max(_NeigeTaillePlaques, 0.01);
    float plaques = BruitSol(q) * 0.6 + BruitSol(q * 2.7 + 17.0) * 0.4;
    half pente = saturate((_NeigePente - normaleWS.y) / 0.25);
    // Ranch (2026-11-08, Benjamin) : jamais tout blanc : quelques petits trous de terre, au hasard, même en plein hiver
    float2 t = positionWS.xz / max(_NeigeTailleTrous, 0.01);
    float bruitTrous = BruitSol(t + 41.0) * 0.65 + BruitSol(t * 2.3 + 7.0) * 0.35;
    half trou = smoothstep(1.0 - _NeigeTrous - 0.04, 1.0 - _NeigeTrous + 0.04, bruitTrous);
    float fond = hauteur * _NeigeCailloux + plaques * _NeigePlaques + pente * 0.6 + trou * 2.0;
    half neige = saturate((p.w * _NeigeNiveau - fond) / max(_NeigeDouceur, 0.001));
    albedo = lerp(albedo, couleurNeige, neige);
    normalTS = normalize(lerp(normalTS, reliefNeige, neige));
}

#endif
