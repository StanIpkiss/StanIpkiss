using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Ranch
{
    // L'habillage d'un PNJ : tire une tenue dans son catalogue et colle chaque pièce sur le squelette du modèle (mêmes os, mêmes noms :
    // les pièces suivent toutes les animations). Tire aussi la morphologie (MorphologiePnj) avec le même hasard.
    // Graine 0 = une tenue différente à chaque partie (prototype) ; une graine fixe = toujours le même PNJ.
    // Hors Play (2026-11-10, Benjamin : le boucher habillé ne se voyait pas dans son prefab) : un PNJ qui a une fiche est habillé en
    // APERÇU dans la scène et dans l'éditeur de prefab (pièces DontSave, jamais enregistrées ; sans morphologie) ; sans fiche, rien.
    [ExecuteAlways]
    public class ApparencePnj : MonoBehaviour
    {
        [SerializeField] CataloguePiecesPnj catalogue;
        [Tooltip("L'objet qui porte l'Animator et le squelette.")]
        [SerializeField] Transform modele;
        [Tooltip("Un personnage créé à la main (sa fiche) : il prend ses pièces, ses couleurs et sa morphologie au lieu du hasard. Vide = au hasard.")]
        [SerializeField] ProfilPnj profil;
        [Tooltip("0 = une tenue au hasard à chaque partie ; sinon toujours la même (sans fiche).")]
        [SerializeField] int graine;
        [Tooltip("Ce qui a été tiré (lecture seule, pour l'essai).")]
        [SerializeField, TextArea(2, 4)] string tenueTiree;

        readonly List<GameObject> pieces = new List<GameObject>();
        Dictionary<string, Transform> os;

        public int GraineTiree { get; private set; }

        // Pour l'essai : la teinte de peau n° (dans le catalogue) au lieu du hasard ; -1 = au hasard.
        public int PeauImposee { get; set; } = -1;
        public int NombreDeTeintes => catalogue && catalogue.peaux != null ? catalogue.peaux.Length : 0;

        void Awake()
        {
            if (!Application.isPlaying) return;   // hors Play : OnEnable (aperçu)
            TrouverModele();
            if (profil) HabillerSelonFiche();
            else Habiller(graine);
        }

        void TrouverModele()
        {
            if (modele) return;
            var animator = GetComponentInChildren<Animator>();
            if (animator) modele = animator.transform;
        }

        // L'aperçu hors Play : posé à l'activation (rien ne reste dans la scène ni dans le prefab : pièces DontSave). Les pièces d'un
        // aperçu d'avant (après un rechargement des scripts, la liste est vide mais elles sont encore là) sont retirées d'abord.
        void OnEnable()
        {
            if (Application.isPlaying) return;
            TrouverModele();
            if (modele)
                foreach (var t in modele.GetComponentsInChildren<Transform>(true))
                    if (t && t != modele && (t.gameObject.hideFlags & HideFlags.DontSaveInEditor) != 0 && !pieces.Contains(t.gameObject))
                        DestroyImmediate(t.gameObject);
            if (profil) HabillerSelonFiche();
        }

        public CataloguePiecesPnj Catalogue => profil && profil.catalogue ? profil.catalogue : catalogue;

        public ProfilPnj Profil
        {
            get => profil;
            set { profil = value; TrouverModele(); if (profil) HabillerSelonFiche(); }
        }

        int versionVue = -1;

        // La fiche retouchée dans l'inspecteur (créateur de personnages, en Play) : il se rhabille aussitôt.
        void Update()
        {
            if (profil && profil.Version != versionVue) HabillerSelonFiche();
        }

        // Les pièces, couleurs et morphologie de sa fiche (un personnage créé à la main).
        public void HabillerSelonFiche()
        {
            if (!profil || !modele) return;
            var cat = profil.catalogue ? profil.catalogue : catalogue;
            if (!cat) { Debug.LogWarning($"PNJ {name} : sa fiche « {profil.nom} » n'a pas de catalogue.", this); return; }
            catalogue = cat;
            versionVue = profil.Version;
            Retirer();
            if (os == null) os = OsDuSquelette();
            peau = profil.Peau();
            cheveux = profil.couleurCheveux.a > 0f ? profil.couleurCheveux : catalogue.cheveuxDuPack;
            var noms = new List<string>();
            // (2026-12-03) un homme de clan : sa TENUE DE CLAN complète (tête comprise), telle qu'elle est (ses matériaux, ses tatouages)
            if (profil.tenueDeClan)
            {
                Porter(profil.tenueDeClan, Color.clear, true);
                noms.Add(profil.tenueDeClan.name);
            }
            else
                foreach (var piece in profil.Pieces)
                {
                    if (!piece) continue;
                    Porter(piece, profil.CouleurDe(piece));
                    noms.Add(piece.name);
                }
            // hors Play (aperçu dans la scène ou le prefab) : les habits seulement ; la morphologie change l'échelle des os, qui serait
            // enregistrée avec la scène ou le prefab, elle attend le Play
            if (!Application.isPlaying) return;
            tenueTiree = $"fiche « {profil.nom} » : " + string.Join(", ", noms);
            if (TryGetComponent(out MorphologiePnj morphologie))
                morphologie.Imposer(profil.taille, profil.corpulence, profil.carrure, profil.muscle, profil.tailleTete);
            var animator = modele.GetComponent<Animator>();
            if (animator) animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        }

        // Habillé exactement comme lui : sa fiche, sinon son tirage (un salarié dans une voiture de la livraison). Faux : il n'est pas encore habillé.
        public bool Comme(ApparencePnj autre)
        {
            if (!autre || (!autre.profil && autre.GraineTiree == 0)) return false;
            TrouverModele();
            profil = autre.profil;
            if (autre.catalogue) catalogue = autre.catalogue;
            PeauImposee = autre.PeauImposee;
            if (profil) HabillerSelonFiche();
            else Habiller(autre.GraineTiree);
            return true;
        }

        // Retire la tenue en place et en tire une autre (graine 0 : au hasard).
        public void Habiller(int graineVoulue)
        {
            if (profil) { HabillerSelonFiche(); return; }
            if (!catalogue || !modele)
            {
                Debug.LogWarning($"PNJ {name} : pas de catalogue ou de modèle, il reste sans habits.", this);
                return;
            }
            GraineTiree = graineVoulue != 0 ? graineVoulue : Random.Range(1, int.MaxValue);
            var hasard = new System.Random(GraineTiree);

            Retirer();
            if (os == null) os = OsDuSquelette();
            var tenue = catalogue.Tirer(hasard);
            // la peau (son n°), puis des cheveux qui vont avec (les peaux foncées ont leur liste)
            int nPeaux = catalogue.peaux != null ? catalogue.peaux.Length : 0;
            int indexPeau = nPeaux > 0 ? hasard.Next(nPeaux) : -1;
            if (PeauImposee >= 0 && nPeaux > 0) indexPeau = PeauImposee % nPeaux;
            peau = indexPeau >= 0 ? catalogue.peaux[indexPeau] : catalogue.peauDuPack;
            cheveux = CataloguePiecesPnj.Une(catalogue.CheveuxPourPeau(indexPeau), hasard, catalogue.cheveuxDuPack);
            var noms = new List<string>();
            foreach (var piece in tenue)
            {
                var liste = catalogue.CouleursPour(piece);
                var habit = CataloguePiecesPnj.Une(liste, hasard, Color.clear);
                Porter(piece, habit);
                noms.Add(liste != null ? $"{piece.name} #{ColorUtility.ToHtmlStringRGB(habit)}" : piece.name);
            }
            tenueTiree = $"graine {GraineTiree} : peau #{ColorUtility.ToHtmlStringRGB(peau)}, cheveux #{ColorUtility.ToHtmlStringRGB(cheveux)}, "
                         + string.Join(", ", noms);

            if (TryGetComponent(out MorphologiePnj morphologie)) morphologie.Tirer(hasard);

            // Toujours animé : l'Animator juge la visibilité sur les maillages qu'il trouve au démarrage ; le squelette nu n'en a aucun
            // (les pièces viennent après), il se croyait invisible et n'animait jamais (PNJ figés en pose A, 2026-11-09).
            // À revoir pour 30 PNJ (simulation allégée hors champ, étape 11 de Docs/Pnj.md).
            var animator = modele.GetComponent<Animator>();
            if (animator) animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        }

        // Les os du modèle par leur nom, et leur place au repos (dans le repère du modèle) : relevée à l'Awake, avant la première animation.
        Dictionary<string, Transform> OsDuSquelette()
        {
            var table = new Dictionary<string, Transform>();
            reposOs.Clear();
            var versModele = modele.worldToLocalMatrix;
            int sansRepos = 0;
            foreach (var t in modele.GetComponentsInChildren<Transform>(true))
            {
                if (table.ContainsKey(t.name)) continue;
                table.Add(t.name, t);
                // la vraie pose de repos (catalogue) ; à défaut, la pose de départ du modèle
                if (catalogue.ReposDe(t.name, out var repos)) reposOs[t] = repos;
                else { reposOs[t] = versModele * t.localToWorldMatrix; sansRepos++; }
            }
            if (catalogue.osAuRepos == null || catalogue.osAuRepos.Length == 0)
                Debug.LogWarning($"PNJ {name} : le catalogue n'a pas la pose de repos du squelette : relancer « Ranch > PNJ > Préparer l'essai des apparences ».", this);
            return table;
        }

        readonly Dictionary<Transform, Matrix4x4> reposOs = new Dictionary<Transform, Matrix4x4>();

        // La pièce est instanciée à l'origine, ses maillages passent sous le modèle (même place qu'ils avaient sous leur racine) et
        // reprennent les os du modèle par leur nom ; le reste de la pièce (son propre squelette) est détruit.
        // Les repères de liaison (bindposes) sont RECALCULÉS sur les os du modèle au repos : le FBX du joueur (réexporté par Blender, en
        // mètres) et les pièces du pack (en centimètres) n'ont pas la même échelle d'os ; garder ceux de la pièce écrasait chaque
        // morceau sur son os (2026-11-09). Les deux squelettes ont les mêmes articulations au repos (vérifié sous Blender).
        // « telleQuelle » (une tenue de clan) : ses couleurs et matériaux d'origine, rien n'est recolorié.
        void Porter(GameObject modelePiece, Color habit, bool telleQuelle = false)
        {
            // la copie est posée SOUS le modèle (même scène que lui : la scène d'aperçu des portraits n'écrit rien dans la scène ouverte),
            // à sa place de repère ; chaque maillage garde la place qu'il avait sous la racine de la pièce
            var copie = Instantiate(modelePiece, modele, false);
            copie.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            copie.transform.localScale = Vector3.one;
            var premier = copie.GetComponentInChildren<SkinnedMeshRenderer>(true);
            if (premier && premier.sharedMesh && !premier.sharedMesh.isReadable)
                Debug.LogWarning($"PNJ : {modelePiece.name} n'est pas en Read/Write : ses couleurs ne peuvent pas changer (relancer le menu).", modelePiece);
            foreach (var rendu in copie.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var t0 = rendu.transform;
                var dansLaPiece = copie.transform.worldToLocalMatrix * t0.localToWorldMatrix;
                Vector3 position = dansLaPiece.GetColumn(3), echelle = dansLaPiece.lossyScale;
                Quaternion rotation = dansLaPiece.rotation;
                t0.SetParent(modele, false);
                t0.localPosition = position;
                t0.localRotation = rotation;
                t0.localScale = echelle;
                var maillageVersModele = Matrix4x4.TRS(position, rotation, echelle);

                var anciens = rendu.bones;
                var nouveaux = new Transform[anciens.Length];
                var liaisons = new Matrix4x4[anciens.Length];
                // UNE TENUE DE CLAN (2026-12-03, Benjamin : « les personnages sont complètement buggés » ; mesure : dans Clans.fbx chaque
                // personnage est décalé sur le côté, 4,1 m pour Hill_01, 8,2 m pour Reed_01…, et certains sont plus petits, bassin à 0,861 m
                // au lieu de 0,907) : elle garde SES liaisons d'origine (chaque sommet dans le repère de son os : ni le décalage ni la taille
                // ne comptent) quand ses os sont orientés comme ceux du modèle (même squelette, 86 os) ; sinon, recalculées comme une pièce.
                var origine = telleQuelle && rendu.sharedMesh ? rendu.sharedMesh.bindposes : null;
                int recalculees = 0;
                int perdus = 0;
                for (int i = 0; i < anciens.Length; i++)
                {
                    if (anciens[i] && os.TryGetValue(anciens[i].name, out var t))
                    {
                        nouveaux[i] = t;
                        liaisons[i] = reposOs[t].inverse * maillageVersModele;
                        if (origine != null && i < origine.Length)
                        {
                            // la sienne place-t-elle le maillage dans le même sens que le modèle au repos ?
                            float ecart = Quaternion.Angle((reposOs[t] * origine[i]).rotation, maillageVersModele.rotation);
                            if (ecart < 10f) liaisons[i] = origine[i];
                            else recalculees++;
                        }
                    }
                    else
                    {
                        perdus++;
                        liaisons[i] = Matrix4x4.identity;
                    }
                }
                if (perdus > 0) Debug.LogWarning($"PNJ {name} : {perdus} os de {modelePiece.name} introuvables sur le modèle.", this);
                if (recalculees > 0) Debug.LogWarning($"PNJ {name} : tenue {modelePiece.name} : {recalculees} os orientés autrement que ceux du modèle (liaisons recalculées).", this);
                // une copie du maillage par pièce portée : on ne touche jamais au maillage du FBX
                var maillage = Instantiate(rendu.sharedMesh);
                maillage.name = rendu.sharedMesh.name;
                maillage.bindposes = liaisons;
                if (telleQuelle) { }
                else if (catalogue.EstCowboy(modelePiece)) GarderSesCouleurs(maillage, rendu, habit);   // couleurs propres dans ses sommets (feutre teint si une couleur est choisie)
                else Colorier(maillage, rendu, catalogue.EstTete(modelePiece), habit);
                if (!telleQuelle && catalogue.SurLeVisage(modelePiece))
                    rendu.shadowCastingMode = catalogue.ombreCheveuxBarbesChapeaux
                        ? UnityEngine.Rendering.ShadowCastingMode.On
                        : UnityEngine.Rendering.ShadowCastingMode.Off;
                rendu.sharedMesh = maillage;
                maillages.Add(maillage);
                rendu.bones = nouveaux;
                if (rendu.rootBone && os.TryGetValue(rendu.rootBone.name, out var racine)) rendu.rootBone = racine;

                // Un bras levé sort de la boîte du maillage au repos : on l'élargit pour qu'il ne disparaisse pas (comme le joueur).
                // 0,3 m dans le monde : la pièce est à l'échelle 0,01 (centimètres), la marge est donc convertie dans son repère.
                var boite = rendu.localBounds;
                float echelleMonde = Mathf.Max(1e-4f, rendu.transform.lossyScale.x);
                boite.extents += Vector3.one * (0.3f / echelleMonde);
                rendu.localBounds = boite;
                rendu.gameObject.name = modelePiece.name;
                if (!Application.isPlaying)
                {
                    // aperçu hors Play : jamais enregistré dans la scène ni dans le prefab
                    rendu.gameObject.hideFlags = HideFlags.DontSave;
                    maillage.hideFlags = HideFlags.DontSave;
                }
                pieces.Add(rendu.gameObject);
            }
            Detruire(copie);
        }

        Color peau, cheveux;
        static bool paletteIlisibleSignalee;

        // Les couleurs dans les SOMMETS de la copie du maillage (shader Ranch/CouleurSommets, en linéaire) : chaque sommet lit sa couleur
        // d'origine dans la palette (ses UV), puis :
        //  - peau du pack -> peau tirée (sur une tête, tout ce qui n'est ni yeux ni cheveux suit la peau, lèvres et joues gardent leur
        //    nuance relative) ;
        //  - cheveux du pack -> cheveux tirés (cheveux, barbe, sourcils, cheveux sous le chapeau) ;
        //  - la couleur principale d'un vêtement (la plus fréquente, hors peau et cheveux) -> la couleur tirée ; les détails gardent la leur.
        void Colorier(Mesh maillage, SkinnedMeshRenderer rendu, bool tete, Color habit)
        {
            var palette = catalogue.palette;
            if (!palette || !catalogue.materiauCouleurs)   // sans réglage : couleurs du pack (matériau à palette)
            {
                Diagnostic($"{rendu.name} : ARRÊT, palette ou matériau absent");
                return;
            }
            Color peauPack = catalogue.peauDuPack, cheveuxPack = catalogue.cheveuxDuPack;
            if (peauPack.a <= 0f)
            {
                if (!paletteIlisibleSignalee) Debug.LogWarning("PNJ : le catalogue n'a pas la peau du pack mesurée : relancer le menu.", catalogue);
                paletteIlisibleSignalee = true;
                return;
            }
            if (!palette.isReadable)
            {
                if (!paletteIlisibleSignalee) Debug.LogWarning("PNJ : la palette du catalogue n'est pas lisible (Read/Write) : relancer le menu.", palette);
                paletteIlisibleSignalee = true;
                return;
            }
            var uv = maillage.uv;
            if (uv == null || uv.Length != maillage.vertexCount)
            {
                Diagnostic($"{rendu.name} : ARRÊT, uv {(uv == null ? "null" : uv.Length.ToString())} / sommets {maillage.vertexCount}");
                return;
            }
            var origine = new Color[uv.Length];
            for (int i = 0; i < uv.Length; i++)
            {
                int x = Mathf.Clamp(Mathf.FloorToInt(Mathf.Repeat(uv[i].x, 1f) * palette.width), 0, palette.width - 1);
                int y = Mathf.Clamp(Mathf.FloorToInt(Mathf.Repeat(uv[i].y, 1f) * palette.height), 0, palette.height - 1);
                origine[i] = palette.GetPixel(x, y);
            }

            // couleur principale du vêtement : la plus fréquente qui n'est ni peau ni cheveux
            Color principale = Color.clear;
            if (habit.a > 0f && !tete)
            {
                var comptes = new Dictionary<Color32, int>();
                foreach (var c in origine)
                {
                    if (Proche(c, peauPack) || Proche(c, cheveuxPack)) continue;
                    Color32 k = c;
                    comptes[k] = comptes.TryGetValue(k, out int n) ? n + 1 : 1;
                }
                if (comptes.Count > 0) principale = comptes.OrderByDescending(kv => kv.Value).First().Key;
            }

            var couleurs = new Color[origine.Length];
            for (int i = 0; i < origine.Length; i++)
            {
                var c = origine[i];
                Color resultat;
                if (Proche(c, cheveuxPack)) resultat = cheveux;
                else if (Proche(c, peauPack)) resultat = peau;
                else if (tete && !EstGrise(c)) resultat = peau;   // lèvres, bouche : UNE seule teinte de peau par corps (Benjamin)
                // (sur une tête, les couleurs grises restent : blanc #F9E5DA et pupilles #37342D des yeux)
                else if (principale.a > 0f && Proche(c, principale)) resultat = habit;
                else resultat = c;
                couleurs[i] = resultat.linear;
            }
            maillage.colors = couleurs;
            var materiaux = rendu.sharedMaterials;
            for (int m = 0; m < materiaux.Length; m++) materiaux[m] = catalogue.materiauCouleurs;
            rendu.sharedMaterials = materiaux;
        }

        // Un coloriage abandonné le dit (une fois par partie) au lieu d'échouer en silence.
        static bool abandonSignale;
        void Diagnostic(string ligne)
        {
            if (abandonSignale) return;
            abandonSignale = true;
            Debug.LogWarning($"PNJ {name} : couleurs non appliquées — {ligne}", this);
        }

        static bool Proche(Color a, Color b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) < 0.03f;

        // Chapeau de cowboy : ses couleurs sont déjà dans ses sommets (export_chapeaux_pnj.py). Chaque partie (un matériau dans Blender =
        // une partie du maillage) prend le matériau mat à couleurs de sommets, sauf les métaux, reconnus à leur couleur, qui prennent leur
        // vrai matériau (reflet de l'argent et de l'or ; demande de Benjamin, 2026-11-09 : « le taureau ne brille pas en argent »).
        void GarderSesCouleurs(Mesh maillage, SkinnedMeshRenderer rendu, Color feutre)
        {
            if (!catalogue.materiauCouleurs) return;
            var couleurs = maillage.colors;
            var materiaux = new Material[maillage.subMeshCount];
            int partieFeutre = -1, plusGrande = 0;
            for (int s = 0; s < materiaux.Length; s++)
            {
                var indices = maillage.GetIndices(s);
                Material metal = null;
                if (indices.Length > 0 && couleurs.Length > indices[0]) metal = catalogue.MateriauMetal(couleurs[indices[0]]);
                materiaux[s] = metal ? metal : catalogue.materiauCouleurs;
                if (!metal && indices.Length > plusGrande) { plusGrande = indices.Length; partieFeutre = s; }
            }
            // un coloris choisi (2026-11-12) : le FEUTRE (la plus grande partie qui n'est pas du métal : calotte + bord) prend sa couleur ;
            // les ORNEMENTS (les autres parties hors métal : ruban, tresse, cuir, cordon, concho) prennent la sienne en gardant leurs
            // nuances (chaque sommet garde son rapport de clarté avec la plus grande d'entre elles : brins clairs/foncés, tranches) ;
            // le métal garde le sien
            if (feutre.a > 0f && partieFeutre >= 0 && couleurs.Length == maillage.vertexCount)
            {
                var lineaire = new Color(feutre.r, feutre.g, feutre.b, 1f).linear;
                foreach (int i in maillage.GetIndices(partieFeutre)) couleurs[i] = lineaire;
                var ornement = catalogue.OrnementCowboy(feutre);
                if (ornement.a > 0f)
                {
                    // la partie d'ornement de référence : la plus grande hors feutre et métal
                    int reference = -1, taille = 0;
                    for (int s = 0; s < materiaux.Length; s++)
                    {
                        if (s == partieFeutre || materiaux[s] != catalogue.materiauCouleurs) continue;
                        int n = maillage.GetIndices(s).Length;
                        if (n > taille) { taille = n; reference = s; }
                    }
                    if (reference >= 0)
                    {
                        var cible = new Color(ornement.r, ornement.g, ornement.b, 1f).linear;
                        float clarteRef = Mathf.Max(1e-4f, Clarte(couleurs[maillage.GetIndices(reference)[0]]));
                        for (int s = 0; s < materiaux.Length; s++)
                        {
                            if (s == partieFeutre || materiaux[s] != catalogue.materiauCouleurs) continue;
                            foreach (int i in maillage.GetIndices(s))
                            {
                                float k = Clarte(couleurs[i]) / clarteRef;
                                couleurs[i] = new Color(Mathf.Min(1f, cible.r * k), Mathf.Min(1f, cible.g * k), Mathf.Min(1f, cible.b * k), couleurs[i].a);
                            }
                        }
                    }
                }
                maillage.colors = couleurs;
            }
            rendu.sharedMaterials = materiaux;
        }

        // Clarté d'une couleur linéaire (luminance).
        static float Clarte(Color c) => 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;

        // Peu saturée (blanc, gris, noir) : le blanc et la pupille des yeux du pack (saturation ~0,06-0,08 ; lèvres et joues ~0,4).
        static bool EstGrise(Color c)
        {
            Color.RGBToHSV(c, out _, out float s, out _);
            return s < 0.2f;
        }

        readonly List<Mesh> maillages = new List<Mesh>();

        // Destroy en jeu, DestroyImmediate dans l'éditeur (portraits des PNJ faits hors Play).
        static void Detruire(Object o)
        {
            if (!o) return;
            if (Application.isPlaying) Destroy(o);
            else DestroyImmediate(o);
        }

        // Retire la tenue et les copies de maillages (aussi appelé par les portraits de l'éditeur avant de jeter le personnage).
        public void Retirer()
        {
            foreach (var piece in pieces) Detruire(piece);
            pieces.Clear();
            foreach (var maillage in maillages) Detruire(maillage);
            maillages.Clear();
        }

        // Les pièces partent avec le personnage (ce sont ses enfants) ; seules les copies de maillages sont à jeter.
        void OnDestroy()
        {
            foreach (var maillage in maillages) Detruire(maillage);
            maillages.Clear();
        }
    }
}
