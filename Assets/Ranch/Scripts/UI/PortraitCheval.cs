using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Ranch
{
    // Le portrait de la fiche : une photo du vrai cheval, tête et encolure, de trois quarts, prise à l'ouverture et détourée : il se tient dans le décor de la carte (Benjamin, 2026-11-05 : « pas une vidéo, juste une photo, qui ne bouge pas ») : pas
    // d'image à refaire pour chaque robe, crinière ou saleté. Le temps de la prise, les rendus du cheval passent sur une couche à part, la seule que voit sa caméra ; le joueur
    // continue de le voir, car sa caméra garde cette couche. Puis tout revient comme avant, et la caméra s'éteint : la photo reste dans sa texture.
    // Toujours la même photo, de trois quarts (Benjamin : quand il bouge, « ça fait bizarre ») : à la prise, ses os reçoivent la pose du clip de repos, par-dessus l'Animator, qui
    // reprend tout seul à l'image suivante : ce qu'il faisait ne change pas.
    // Photo par race (Benjamin, 2026-11-08) : Resources/Fiche/Portraits/<race>.png, faite par le menu « Ranch > Outils > Photographier les races de chevaux » avec ces mêmes
    // réglages (cible, caméra, pose, détourage : les méthodes static ci-dessous) ; quand elle existe, elle est affichée telle quelle, sans prise en jeu (la saleté ne s'y voit pas : accepté).
    public class PortraitCheval
    {
        // Une couche libre du projet (voir les réglages Tags and Layers).
        public const int Couche = 31;
        // La prise, deux fois plus grande que la photo : la réduire adoucit le contour du détourage.
        const int Largeur = 1024, Hauteur = 1150;
        public const int LargeurPhoto = Largeur / 2, HauteurPhoto = Hauteur / 2;
        const float ChampDeVision = 26f;
        // Images laissées à la caméra pour faire sa prise, avant de s'éteindre.
        public const int ImagesDePrise = 3;
        // La pose de la photo : ce clip, à cet instant.
        public const string ClipDePose = "idle_main";
        // L'image fixe du portrait, dans Resources/Fiche : quand elle est là, plus aucune prise en jeu.
        const string ImageFixe = "Portrait_Cheval";
        // Les photos de race, dans Resources : Fiche/Portraits/QuarterHorse, Fiche/Portraits/Paint…
        public const string DossierPhotosDeRace = "Fiche/Portraits";
        const float InstantDePose = 0f;
        // Où est la caméra, dans le repère du cheval : de trois quarts, devant lui, en gros plan sur la tête et l'encolure, comme sa référence (Benjamin, 2026-11-05). Le bas se fond dans la carte.
        static readonly Vector3 PlaceCamera = new Vector3(2.66f, 2.07f, 4.1f);
        // Où elle vise : l'encolure, pour que la tête et le cou soient au milieu de la carte.
        static readonly Vector3 Vise = new Vector3(0.26f, 1.85f, 1.27f);
        // Le fond de la prise, retiré ensuite : une couleur qu'aucune robe ne porte.
        static readonly Color Fond = new Color(1f, 0f, 1f);
        const int ToleranceFond = 14;

        readonly RawImage image;
        readonly List<(GameObject objet, int couche)> rendus = new List<(GameObject, int)>();
        Camera filmeur;
        RenderTexture cible;
        Texture2D brute, photo;
        // Le détourage se fait à côté du jeu (Task) : ces tampons servent à chaque photo, et la fiche ne fige pas.
        Color32[] prise, resultat;
        Task detourage;
        // Lecture asynchrone de la prise (AsyncGPUReadback). `generation` change à chaque ouverture et à chaque prise : une lecture qui revient avec un autre numéro est ignorée.
        // `sens` : l'ordre des lignes de la lecture asynchrone par rapport à ReadPixels, mesuré à la première photo (Comparer).
        enum SensLecture { Inconnu, Identique, Inverse, Inutilisable }
        SensLecture sens;
        int generation, lecturesEnCours;
        bool detruit;
        Cheval photographie;
        const float VitesseApparition = 8f;
        Camera cameraJoueur;
        int masqueJoueur, imagesRestantes;
        Transform corps;
        Animator animateur;
        AnimationClip pose;
        // Les photos de race déjà cherchées (null : pas de photo pour cette race), chargées une fois.
        readonly Dictionary<RaceCheval, Texture2D> photosDeRace = new Dictionary<RaceCheval, Texture2D>();

        public PortraitCheval(RawImage image) => this.image = image;

        public static string CheminPhotoDeRace(RaceCheval race) => DossierPhotosDeRace + "/" + race;

        // --- Partagé avec le menu des photos de race (éditeur) : mêmes réglages, même photo. ---

        public static RenderTexture NouvelleCible() => new RenderTexture(Largeur, Hauteur, 24, RenderTextureFormat.ARGB32) { name = "Portrait du cheval" };

        public static void ReglerCamera(Camera camera, RenderTexture cible)
        {
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Fond;
            camera.allowHDR = false;
            camera.allowMSAA = false;
            camera.cullingMask = 1 << Couche;
            camera.fieldOfView = ChampDeVision;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 30f;
            camera.targetTexture = cible;
        }

        // Le clip de pose dans le contrôleur du cheval, ou null.
        public static AnimationClip ClipDePoseDe(Animator animateur)
        {
            if (!animateur || !animateur.runtimeAnimatorController) return null;
            foreach (var clip in animateur.runtimeAnimatorController.animationClips)
                if (clip && clip.name.Contains(ClipDePose)) return clip;
            return null;
        }

        // La pose de repos sur les os, et la caméra placée devant le cheval.
        public static void Poser(Transform corps, Animator animateur, AnimationClip pose, Camera camera)
        {
            if (pose && animateur) pose.SampleAnimation(animateur.gameObject, InstantDePose);
            camera.transform.position = corps.TransformPoint(PlaceCamera);
            camera.transform.LookAt(corps.TransformPoint(Vise));
        }

        public static Texture2D NouvelleBrute() => new Texture2D(Largeur, Hauteur, TextureFormat.RGBA32, false);
        public static Color32[] NouvellePrise() => new Color32[Largeur * Hauteur];
        public static Color32[] NouveauResultat() => new Color32[LargeurPhoto * HauteurPhoto];

        public static Texture2D NouvellePhoto() =>
            new Texture2D(LargeurPhoto, HauteurPhoto, TextureFormat.RGBA32, false) { name = "Photo du cheval", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };

        // Lecture synchrone de la cible dans `prise` (ligne 0 en bas), par `brute`.
        public static void LireCible(RenderTexture cible, Texture2D brute, Color32[] prise)
        {
            var avant = RenderTexture.active;
            RenderTexture.active = cible;
            brute.ReadPixels(new Rect(0f, 0f, Largeur, Hauteur), 0, 0, false);
            RenderTexture.active = avant;
            brute.GetRawTextureData<Color32>().CopyTo(prise);
        }

        // La photo de cette race, si le menu l'a faite (cherchée une fois par race).
        Texture2D PhotoDeRace(RaceCheval race)
        {
            if (!photosDeRace.TryGetValue(race, out var photoRace))
            {
                photoRace = Resources.Load<Texture2D>(CheminPhotoDeRace(race));
                photosDeRace[race] = photoRace;
            }
            return photoRace;
        }

        // L'image fixe est utilisée : aucune prise en jeu.
        public bool EstFixe { get; private set; }

        public void Montrer(Cheval cheval, Camera joueur)
        {
            Cacher();
            // Une lecture encore en route d'une prise précédente ne servirait plus : elle écrirait dans `prise` pendant la nouvelle prise.
            generation++;
            detourage?.Wait();
            detourage = null;
            // La photo de sa race, si elle existe : affichée telle quelle, avec le fondu d'une nouvelle photo (pas de fondu si c'est déjà elle à l'écran).
            var deRace = PhotoDeRace(cheval.Race);
            if (deRace)
            {
                EstFixe = false;
                bool dejaLa = image.enabled && image.texture == deRace;
                image.texture = deRace;
                image.uvRect = new Rect(0f, 0f, 1f, 1f);
                if (!dejaLa) image.color = new Color(1f, 1f, 1f, 0f);
                image.enabled = true;
                return;
            }
            // Une image fixe, si elle existe : toujours la même, aucune prise en jeu (Benjamin, 2026-11-05).
            var fixe = Resources.Load<Texture2D>("Fiche/" + ImageFixe);
            EstFixe = fixe;
            if (fixe)
            {
                image.texture = fixe;
                image.enabled = true;
                return;
            }
            // Le même cheval : sa dernière photo tout de suite, remplacée dès que la nouvelle est prête. Un autre : rien tant qu'elle n'est pas détourée.
            bool dejaVu = photo && photographie == cheval;
            image.enabled = dejaVu;
            if (dejaVu) image.texture = photo;
            photographie = cheval;
            corps = cheval.transform;
            animateur = cheval.GetComponentInChildren<Animator>();
            pose = ClipDePoseDe(animateur);
            if (!pose) Debug.LogWarning($"Ranch : portrait : clip « {ClipDePose} » introuvable : la photo garde la pose du moment.", cheval);
            foreach (var rendu in cheval.GetComponentsInChildren<Renderer>(true))
            {
                rendus.Add((rendu.gameObject, rendu.gameObject.layer));
                rendu.gameObject.layer = Couche;
            }
            cameraJoueur = joueur;
            if (cameraJoueur)
            {
                masqueJoueur = cameraJoueur.cullingMask;
                cameraJoueur.cullingMask |= 1 << Couche;
            }
            if (!cible) cible = NouvelleCible();
            if (!filmeur)
            {
                filmeur = new GameObject("Camera du portrait").AddComponent<Camera>();
                ReglerCamera(filmeur, cible);
                filmeur.depth = -10f;
            }
            filmeur.gameObject.SetActive(true);
            imagesRestantes = ImagesDePrise;
            Poser();
        }

        // La pose de repos, et la caméra placée sur elle : à faire après l'Animator et les gestes calculés, avant le rendu (PlancheCheval passe après eux).
        void Poser() => Poser(corps, animateur, pose, filmeur);

        // Une image : la prise faite, tout revient comme avant ; la photo reste.
        public void Suivre()
        {
            Terminer();
            if (imagesRestantes <= 0) return;
            if (!corps)
            {
                Cacher();
                return;
            }
            imagesRestantes--;
            if (imagesRestantes > 0)
            {
                Poser();
                return;
            }
            Detourer();
            Cacher();
        }

        // La prise est demandée au GPU ici (lecture asynchrone : le jeu n'attend pas, la photo arrive quelques images plus tard, avec le fondu de Terminer) ; son fond s'efface à côté.
        // Les couches et la caméra sont rendues tout de suite par Suivre, sans attendre : la demande est déjà dans la file du GPU, avec le contenu de la cible à cet instant.
        // Sans lecture asynchrone, ou si elle échoue : l'ancienne lecture ReadPixels, qui bloque le jeu le temps de la copie.
        void Detourer()
        {
            var chrono = System.Diagnostics.Stopwatch.StartNew();
            if (prise == null)
            {
                prise = NouvellePrise();
                resultat = NouveauResultat();
            }
            // Annule toute lecture encore en route d'une prise précédente : elle écrirait dans `prise` sous les pieds du détourage.
            int numero = ++generation;
            if (sens == SensLecture.Inutilisable || !SystemInfo.supportsAsyncGPUReadback)
            {
                LireSynchrone();
                Journaliser(chrono);
                LancerDetourage();
                return;
            }
            // La première photo de la session : lue comme avant (la référence), et la lecture asynchrone sert à vérifier dans quel sens elle range ses lignes (voir Comparer).
            bool calibrage = sens == SensLecture.Inconnu;
            if (calibrage) LireSynchrone();
            lecturesEnCours++;
            AsyncGPUReadback.Request(cible, 0, TextureFormat.RGBA32, requete => ALaLecture(requete, numero, calibrage));
            Journaliser(chrono);
            if (calibrage) LancerDetourage();
        }

        // L'ancienne lecture : synchrone, du même ordre de lignes que la lecture asynchrone une fois Comparer passé (ligne 0 en bas).
        void LireSynchrone()
        {
            if (!brute) brute = NouvelleBrute();
            LireCible(cible, brute, prise);
        }

        static void Journaliser(System.Diagnostics.Stopwatch chrono)
        {
            if (chrono.ElapsedMilliseconds > 8) Debug.Log($"Ranch : photo du cheval lue en {chrono.ElapsedMilliseconds} ms.");
        }

        void LancerDetourage()
        {
            var pixels = prise;
            var sortie = resultat;
            detourage = Task.Run(() => Reduire(pixels, sortie));
        }

        // La prise est arrivée du GPU (sur le fil du jeu, quelques images après la demande).
        void ALaLecture(AsyncGPUReadbackRequest requete, int numero, bool calibrage)
        {
            lecturesEnCours--;
            // Détruit, ou une autre prise a commencé depuis (la fiche rouverte) : cette lecture ne sert plus.
            if (detruit || numero != generation) return;
            var chrono = System.Diagnostics.Stopwatch.StartNew();
            bool lisible = !requete.hasError;
            NativeArray<Color32> lu = default;
            if (lisible)
            {
                lu = requete.GetData<Color32>();
                lisible = lu.Length == Largeur * Hauteur;
            }
            if (calibrage)
            {
                // La photo est déjà en route (lue à l'ancienne) : on ne fait que juger la lecture asynchrone.
                sens = lisible ? Comparer(lu) : SensLecture.Inutilisable;
                if (sens == SensLecture.Inutilisable) Debug.LogWarning("Ranch : portrait : lecture asynchrone inutilisable, la photo garde ReadPixels.");
                return;
            }
            if (lisible) Copier(lu);
            else
            {
                // Erreur de lecture : ce que la cible contient est encore la prise (rien ne l'a refaite : même numéro), on la lit à l'ancienne, et on n'insiste plus.
                sens = SensLecture.Inutilisable;
                Debug.LogWarning("Ranch : portrait : lecture asynchrone en erreur, retour à ReadPixels.");
                LireSynchrone();
            }
            Journaliser(chrono);
            LancerDetourage();
        }

        // Les lignes de la lecture asynchrone sont-elles dans l'ordre de ReadPixels (ligne 0 en bas), ou à l'envers ? Selon l'API graphique, ça peut changer : on le mesure, sur la vraie prise,
        // en comparant des pixels répartis à ReadPixels. Ni l'un ni l'autre (ou les deux, image trop symétrique) : on ne sait pas, la prochaine photo essaie encore à l'ancienne.
        SensLecture Comparer(NativeArray<Color32> lu)
        {
            int total = 0, droit = 0, inverse = 0;
            for (int y = 0; y < Hauteur; y += 23)
                for (int x = 0; x < Largeur; x += 17)
                {
                    var reference = prise[y * Largeur + x];
                    total++;
                    if (Proche(lu[y * Largeur + x], reference)) droit++;
                    if (Proche(lu[(Hauteur - 1 - y) * Largeur + x], reference)) inverse++;
                }
            bool memeSens = droit >= total * 0.99f, retourne = inverse >= total * 0.99f;
            return memeSens && !retourne ? SensLecture.Identique : retourne && !memeSens ? SensLecture.Inverse : SensLecture.Inconnu;
        }

        static bool Proche(Color32 a, Color32 b) => System.Math.Abs(a.r - b.r) <= 2 && System.Math.Abs(a.g - b.g) <= 2 && System.Math.Abs(a.b - b.b) <= 2;

        // La lecture asynchrone dans `prise`, dans l'ordre de ReadPixels.
        void Copier(NativeArray<Color32> lu)
        {
            if (sens == SensLecture.Identique) lu.CopyTo(prise);
            else
                for (int y = 0; y < Hauteur; y++)
                    NativeArray<Color32>.Copy(lu, (Hauteur - 1 - y) * Largeur, prise, y * Largeur, Largeur);
        }

        // Le détourage fini : la photo remplace la précédente, et elle apparaît en douceur si c'est la première.
        void Terminer()
        {
            if (image.enabled && image.color.a < 1f)
            {
                var couleur = image.color;
                couleur.a = Mathf.MoveTowards(couleur.a, 1f, Time.deltaTime * VitesseApparition);
                image.color = couleur;
            }
            if (detourage == null || !detourage.IsCompleted) return;
            detourage = null;
            if (!photo) photo = NouvellePhoto();
            photo.SetPixels32(resultat);
            photo.Apply();
            if (!image.enabled) image.color = new Color(1f, 1f, 1f, 0f);
            image.texture = photo;
            image.uvRect = new Rect(0f, 0f, 1f, 1f);
            image.enabled = true;
        }

        // Le fond (la couleur d'un coin) s'efface, et chaque pixel de la photo fait la moyenne de quatre pixels de la prise, ce qui adoucit le contour. Hors du fil du jeu : rien d'Unity ici.
        public static void Reduire(Color32[] pixels, Color32[] sortie)
        {
            Color32 fond = pixels[0];
            int l = Largeur / 2, h = Hauteur / 2;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < l; x++)
                {
                    int r = 0, v = 0, b = 0, restes = 0;
                    for (int dy = 0; dy < 2; dy++)
                        for (int dx = 0; dx < 2; dx++)
                        {
                            Color32 p = pixels[(y * 2 + dy) * Largeur + x * 2 + dx];
                            if (EstLeFond(p, fond)) continue;
                            r += p.r;
                            v += p.g;
                            b += p.b;
                            restes++;
                        }
                    sortie[y * l + x] = restes > 0 ? new Color32((byte)(r / restes), (byte)(v / restes), (byte)(b / restes), (byte)(255 * restes / 4)) : default;
                }
        }

        static bool EstLeFond(Color32 p, Color32 fond) =>
            System.Math.Abs(p.r - fond.r) <= ToleranceFond && System.Math.Abs(p.g - fond.g) <= ToleranceFond && System.Math.Abs(p.b - fond.b) <= ToleranceFond;

        public void Cacher()
        {
            foreach (var (objet, couche) in rendus)
                if (objet) objet.layer = couche;
            rendus.Clear();
            if (cameraJoueur) cameraJoueur.cullingMask = masqueJoueur;
            cameraJoueur = null;
            if (filmeur) filmeur.gameObject.SetActive(false);
            imagesRestantes = 0;
        }

        public void Detruire()
        {
            detruit = true;
            Cacher();
            detourage?.Wait();
            if (filmeur) Object.Destroy(filmeur.gameObject);
            // La cible ne se libère pas tant qu'une lecture la vise : on attend les lectures en route (leurs retours, eux, s'ignorent : `detruit`).
            if (lecturesEnCours > 0) AsyncGPUReadback.WaitAllRequests();
            if (cible)
            {
                cible.Release();
                Object.Destroy(cible);
            }
            if (photo) Object.Destroy(photo);
            if (brute) Object.Destroy(brute);
        }
    }
}
