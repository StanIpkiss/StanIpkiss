using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // SES VOITURES ET SES HOMMES EN 3D, POUR LE PC (2026-12-28, Benjamin : « j'aimerais que ça soit en vrai »). Dehors, devant son ranch, le vrai. DEUX VUES :
    //  - LES VOITURES : celle de devant à gauche et un peu plus près, son pick-up AU MILIEU de l'image, celle de derrière à droite et un peu plus loin. Alignées sur ce
    //    qu'on voit (« la voiture au centre, elle est un peu trop à gauche ») : le même écart de chaque côté de la sienne, et chacune tournée pareil vers la caméra ;
    //  - DEDANS (« on rentre dans la voiture et on a les sièges ») : la caméra glisse jusque devant le pare-brise ; la vitre et le tableau de bord disparaissent, on voit
    //    les deux sièges. Le conducteur est à droite de l'image.
    // Ses hommes sont assis à leur place (PoseHomme) : on les voit aussi de loin, à travers les vitres.
    // Ce sont des copies (CopieVisuelle), là seulement pendant que la page est ouverte ; ses vrais véhicules sont cachés pendant ce temps, pour ne pas les voir
    // deux fois. Filmé du côté opposé à sa maison : le ranch est derrière. Commandé par PageLivraison, qui y pose ses noms et ses « + » (SurImage, Siege).
    public class SceneConvoi : MonoBehaviour
    {
        const float ADroite = 2.1f, Avance = 14f, VersNous = 20.3f;                // m : à droite de la route ; du ranch au milieu de la vue ; de la route à la caméra
        // Les voitures : le champ (degrés), la caméra (m, degrés) ; de la caméra à la sienne, d'une voiture à l'autre (m) ; vues un peu de côté (degrés) ; l'écart
        // entre elles sur l'image (part de sa largeur).
        const float Champ = 30f, Hauteur = 3f, Plonge = 8.2f, Loin = 15.5f, Profondeur = 1.6f, EnBiais = 14f, Ecart = 0.05f;
        // Dedans (repère de la voiture) : la caméra, ce qu'elle vise ; tout ce qui est plus près n'est pas dessiné ; elle se décale vers le siège choisi (m).
        static readonly Vector3 OeilDedans = new Vector3(0f, 1.78f, 1.85f), ViseDedans = new Vector3(0f, 1.33f, 0.1f);
        const float ChampDedans = 40.8f, PresDedans = 0.98f, VersLeSiege = 0.1f, Glisse = 0.7f;   // (Glisse : s)
        // La voiture choisie : la caméra s'en approche (m, degrés). Sous la souris, elle grossit ; choisie ou changée, elle rebondit sur ses roues (m).
        const float PresDElle = 10f, PlongePres = 13f, Grossie = 1.06f, Rebond = 0.12f, Tombe = 0.35f;
        const float Sorti = 0.7f;                                                  // à cette part du trajet, la vitre et le tableau de bord s'effacent
        static readonly Vector3 Dossier = new Vector3(0.3675f, 1.53f, 0.1f);       // le milieu du dossier

        class UnVehicule
        {
            public Transform racine;       // son repère, posé sur la route
            public Transform copie;
            public Bounds boite;           // dans son repère
            public Vector3 volant;
            public int modele = -1;
            public Rect image;             // sa place dans la vue des trois voitures (de 0 à 1, y vers le haut)
            public Vector3 sol;            // où elle est posée
            public float rebondDepuis = -10f, rebond;
            public readonly List<Renderer> devant = new List<Renderer>();   // ce qui cache les sièges
            public MeshFilter interieur;
            public Mesh entier;
        }

        // Quelqu'un d'assis : depuis quelle image il est dans la vue.
        class UnAssis { public int depuis; public bool visible; }

        LivraisonProtegee mission;
        GuetHill modeleVoiture;
        UnVehicule devant, john, derriere, dedans;
        Transform lui;
        UnAssis luiAssis;
        readonly Dictionary<EquipeLivraison.Homme, UnAssis> assis = new Dictionary<EquipeLivraison.Homme, UnAssis>();
        Camera camera_, silhouette;
        RenderTexture masque;
        Transform surligne;
        Light lampe, plafonnier;
        RenderTexture image;
        Vector3 milieu, sens, droite, deLoin, ici;
        Quaternion versLoin, versIci;      // (ici : la caméra dans la vue des voitures)
        int construit;
        float cote;        // de quel côté est la caméra (1 : à droite du convoi)
        bool montree, ouvert;
        float zoom, decale;
        readonly List<Renderer> caches = new List<Renderer>();
        readonly Dictionary<Material, Material> deuxFaces = new Dictionary<Material, Material>();
        Mesh sansTableau, sansTableauDe;
        float prochainMenage;

        public Texture Image => image;
        // Ce qui est sous la souris, seul, sur du vide : la page en dessine le contour (null : rien).
        public Texture Silhouette => surligne ? masque : null;
        public bool Prete => john != null;
        public bool DeLoin => zoom <= 0f;       // on voit les trois voitures
        public bool Dedans => zoom >= 1f;       // on est arrivé dans la voiture
        Vector3 Vers => droite * cote;                                 // vers la caméra
        Vector3 ADroiteDeLImage => Vector3.Cross(Vector3.up, -Vers);

        // « comme » : la caméra de la vue du ranch, pour les mêmes réglages.
        public static SceneConvoi Creer(LivraisonProtegee m, Camera comme, Vector3 maison)
        {
            var s = new GameObject("Le convoi, vu du PC").AddComponent<SceneConvoi>();
            s.mission = m;
            s.modeleVoiture = m.ModeleDeVoiture;
            m.Carte.PlaceDAttente(0, out _, out s.sens);
            s.droite = Vector3.Cross(Vector3.up, s.sens);
            s.milieu = m.Carte.Ranch + s.sens * Avance + s.droite * ADroite;
            s.cote = Vector3.Dot(maison - s.milieu, s.droite) > 0f ? -1f : 1f;
            s.camera_ = new GameObject("Camera").AddComponent<Camera>();
            s.camera_.transform.SetParent(s.transform, false);
            s.camera_.CopyFrom(comme);
            s.camera_.targetTexture = null;
            s.camera_.rect = new Rect(0f, 0f, 1f, 1f);
            s.camera_.orthographic = false;
            s.camera_.farClipPlane = 600f;
            s.camera_.cullingMask |= 1 << PortraitCheval.Couche;
            s.camera_.enabled = false;
            s.silhouette = new GameObject("Silhouette").AddComponent<Camera>();
            s.silhouette.transform.SetParent(s.transform, false);
            s.silhouette.clearFlags = CameraClearFlags.SolidColor;
            s.silhouette.backgroundColor = Color.clear;
            s.silhouette.cullingMask = 1 << PortraitCheval.Couche;
            s.silhouette.farClipPlane = 60f;
            s.silhouette.allowHDR = false;
            s.silhouette.enabled = false;
            s.lampe = Lampe(s.transform, "Lampe de nuit", 45f);
            s.plafonnier = Lampe(s.transform, "Plafonnier", 4f);
            return s;
        }

        static Light Lampe(Transform parent, string nom, float portee)
        {
            var l = new GameObject(nom).AddComponent<Light>();
            l.transform.SetParent(parent, false);
            l.type = LightType.Point;
            l.range = portee;
            l.color = new Color(1f, 0.93f, 0.8f);
            l.enabled = false;
            return l;
        }

        void OnDestroy()
        {
            Rendre();
            Vider();
            foreach (var m in deuxFaces.Values) if (m) Destroy(m);
            if (sansTableau) Destroy(sansTableau);
            if (image) { image.Release(); Destroy(image); }
            if (masque) { masque.Release(); Destroy(masque); }
        }

        // ───── Montrer, cacher ─────

        // La page est à l'écran (« pixels » : sa place, en pixels de l'écran du jeu). « dans » : la voiture où il entre (-1 : devant, 0 : la sienne, 1 : derrière ;
        // null : on les voit toutes) ; « siege » : -1 le conducteur, 1 le passager, 0 aucun ; « choisie », « dessus » : la voiture choisie, celle sous la souris ;
        // « vise » : l'homme sous la souris.
        public void Montrer(Vector2 pixels, EquipeLivraison equipe, int? dans, float siege, int? choisie, int? dessus, EquipeLivraison.Place vise)
        {
            int l = Mathf.Max(16, Mathf.RoundToInt(pixels.x)), h = Mathf.Max(16, Mathf.RoundToInt(pixels.y));
            if (!image || image.width != l || image.height != h)
            {
                camera_.targetTexture = null;
                if (image) { image.Release(); Destroy(image); }
                image = new RenderTexture(l, h, 24) { name = "Le convoi", antiAliasing = Mathf.Max(4, QualitySettings.antiAliasing) };
                camera_.targetTexture = image;
                camera_.aspect = l / (float)h;
            }
            if (!montree)
            {
                montree = true;
                zoom = decale = 0f;
                dedans = null;
                gameObject.SetActive(true);
                Construire();
                ici = deLoin;
                versIci = versLoin;
            }
            camera_.enabled = true;
            if (Time.unscaledTime >= prochainMenage) { prochainMenage = Time.unscaledTime + 0.5f; CacherLesVrais(); }
            if (Choisir(devant, true, equipe) | Choisir(derriere, false, equipe)) Aligner();
            for (int g = -1; g <= 1; g++) Bouger(Du(g), dans == null && dessus == g);
            foreach (var homme in equipe.Hommes) Presenter(homme, equipe.Existe(homme.place), homme.place == vise);
            if (lui && Tenir(lui, john, true, luiAssis, 0f)) PoseHomme.De(lui).Asseoir(0, john.racine, john.volant, true, null, mission.ADesArmes ? ArmoireLivraison.Pistolet : null, null);
            Approcher(dans ?? choisie);
            Filmer(dans.HasValue ? Du(dans.Value) : null, siege);
            Eclairer();

            Transform sous = null;
            if (dans == null && dessus is int d && Du(d).copie) sous = Du(d).racine;
            foreach (var x in equipe.Hommes) if (dans != null && x.place == vise && assis.TryGetValue(x, out var a) && a.visible) sous = x.doublure;
            Surligner(sous);
        }

        // Lui seul dans une image à part, vu par la même caméra.
        void Surligner(Transform objet)
        {
            if (surligne && surligne != objet) foreach (var t in surligne.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 0;
            surligne = objet;
            silhouette.enabled = objet;
            if (!objet) return;
            foreach (var t in objet.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = PortraitCheval.Couche;   // (son arme vient peut-être de changer)
            if (!masque || masque.width != image.width || masque.height != image.height)
            {
                silhouette.targetTexture = null;
                if (masque) { masque.Release(); Destroy(masque); }
                masque = new RenderTexture(image.width, image.height, 24, RenderTextureFormat.ARGB32) { name = "Silhouette", antiAliasing = 4 };
                silhouette.targetTexture = masque;
            }
            silhouette.aspect = camera_.aspect;
            silhouette.fieldOfView = camera_.fieldOfView;
            silhouette.nearClipPlane = camera_.nearClipPlane;
            silhouette.transform.SetPositionAndRotation(camera_.transform.position, camera_.transform.rotation);
        }

        public void Cacher(EquipeLivraison equipe)
        {
            if (!montree) return;
            montree = false;
            Surligner(null);
            Rendre();
            // (les doublures de ses hommes servent encore : elles retournent dans leur réserve)
            if (equipe != null) foreach (var h in equipe.Hommes) if (h.doublure) PhotosHommes.Ranger(h.doublure);
            Vider();
            camera_.enabled = false;
            gameObject.SetActive(false);
        }

        void CacherLesVrais()
        {
            Eteindre(mission.PickUp.transform);
            Eteindre(mission.Remorque.transform);
            foreach (var h in mission.Amis) if (h) Eteindre(h.transform);
            foreach (var e in mission.Escorte) if (e) Eteindre(e.transform);
        }

        void Eteindre(Transform t)
        {
            foreach (var r in t.GetComponentsInChildren<Renderer>())
            {
                if (r.forceRenderingOff) continue;
                r.forceRenderingOff = true;
                caches.Add(r);
            }
        }

        void Rendre()
        {
            foreach (var r in caches) if (r) r.forceRenderingOff = false;
            caches.Clear();
            prochainMenage = 0f;
        }

        void Vider()
        {
            if (lui) Destroy(lui.gameObject);
            lui = null;
            assis.Clear();
            foreach (var v in new[] { devant, john, derriere }) if (v != null && v.racine) Destroy(v.racine.gameObject);
            devant = john = derriere = dedans = null;
            ouvert = false;
        }

        // ───── Les véhicules ─────

        UnVehicule Du(int groupe) => groupe < 0 ? devant : groupe > 0 ? derriere : john;

        UnVehicule Neuf(string nom)
        {
            var v = new UnVehicule { racine = new GameObject(nom).transform };
            v.racine.SetParent(transform, false);
            return v;
        }

        // Ni la remorque, ni ceux qui sont assis dedans : ils ont leur propre copie.
        static bool AutreChose(Transform t) => t.GetComponent<Remorque>() || t.GetComponent<HommeDeMain>() || t.GetComponent<Joueur>();

        // Ses propres pièces, sans ce qu'il a chargé dans sa benne : sinon, son pick-up ne serait plus au milieu.
        static bool DeLaVoiture(Transform t) => t.name == "Lights" || t.name == "Tailgate" || t.name.StartsWith("Door_") || t.name.StartsWith("Wheel_");

        void Copier(UnVehicule v, Transform source)
        {
            v.racine.localScale = Vector3.one;
            v.copie = CopieVisuelle.De(source, v.racine, AutreChose);
            v.copie.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            v.boite = CopieVisuelle.Boite(v.racine, v.copie, DeLaVoiture);
            if (v.boite.size == Vector3.zero) v.boite = CopieVisuelle.Boite(v.racine, v.copie);   // (un autre modèle)
            v.devant.Clear();
            v.interieur = null;
            foreach (var t in v.copie.GetComponentsInChildren<Transform>())
            {
                if (t.name == "SteeringWheel") v.volant = v.racine.InverseTransformPoint(t.position);
                else if (t.name == "Interior" && t.TryGetComponent(out MeshFilter forme)) { v.interieur = forme; v.entier = forme.sharedMesh; }
                else if ((t.name == "Glass" || t.name == "GloveBox" || t.name == "GearLever") && t.TryGetComponent(out Renderer r)) v.devant.Add(r);
            }
        }

        // Vue de l'intérieur, la carrosserie n'a pas d'envers : ses matières se voient des deux côtés.
        void DeuxFaces(UnVehicule v)
        {
            foreach (var r in v.copie.GetComponentsInChildren<MeshRenderer>(true))
            {
                var m = r.sharedMaterials;
                bool change = false;
                for (int i = 0; i < m.Length; i++)
                {
                    if (!m[i] || !m[i].HasProperty("_Cull") || m[i].renderQueue > 2500) continue;
                    if (!deuxFaces.TryGetValue(m[i], out var d) || !d)
                    {
                        deuxFaces[m[i]] = d = new Material(m[i]) { name = m[i].name + " (deux faces)" };
                        d.SetFloat("_Cull", 0f);
                    }
                    m[i] = d;
                    change = true;
                }
                if (change) r.sharedMaterials = m;
            }
        }

        void Construire()
        {
            Vider();
            john = Neuf("Son pick-up");
            Copier(john, mission.PickUp.transform);
            DeuxFaces(john);
            devant = Neuf("Voiture de devant");
            derriere = Neuf("Voiture de derrière");
            devant.boite = derriere.boite = john.boite;   // (la taille d'une place vide)

            deLoin = Sol(milieu + Vers * (VersNous - Loin)) + Vers * Loin + Vector3.up * Hauteur;
            versLoin = Quaternion.LookRotation(-Vers) * Quaternion.Euler(Plonge, 0f, 0f);
            Aligner();
            construit = Time.frameCount;

            // lui, comme il est habillé
            var corps = mission.Joueur.GetComponentInChildren<CorpsJoueur>(true);
            if (!corps || !corps.Animateur) return;
            lui = CopieVisuelle.De(corps.Animateur.transform, john.racine, null, true);
            luiAssis = new UnAssis { depuis = Time.frameCount };
            Voir(lui, luiAssis, false);
        }

        static Vector3 Sol(Vector3 p)
        {
            p.y = TrajetVoiture.HauteurSol(p, p.y);
            return p;
        }

        // La sienne au milieu de l'image ; les autres, au même écart de ses deux côtés.
        void Aligner()
        {
            camera_.transform.SetPositionAndRotation(deLoin, versLoin);
            camera_.fieldOfView = Champ;
            foreach (int g in new[] { 0, -1, 1 })
            {
                var v = Du(g);
                float loin = Loin + g * Profondeur, largeur = 2f * loin * Mathf.Tan(Champ * 0.5f * Mathf.Deg2Rad) * camera_.aspect, x = g * 0.3f * largeur;
                for (int i = 0; ; i++)
                {
                    Poser(v, x, loin);
                    if (i == 6) break;
                    x += largeur * (g == 0 ? 0.5f - v.image.center.x : g < 0 ? john.image.xMin - Ecart - v.image.xMax : john.image.xMax + Ecart - v.image.xMin);
                }
            }
        }

        // À « loin » de la caméra, « x » à droite de l'image. Tournée pareil par rapport au regard : elles ont toutes la même allure.
        void Poser(UnVehicule v, float x, float loin)
        {
            var tourne = Quaternion.LookRotation(Quaternion.AngleAxis(EnBiais + Mathf.Atan2(x, loin) * Mathf.Rad2Deg, Vector3.up) * Vers);
            Vector3 centre = Sol(deLoin - Vector3.up * Hauteur - Vers * loin + ADroiteDeLImage * x);
            v.racine.localScale = Vector3.one;
            v.sol = centre - tourne * new Vector3(0f, 0f, v.boite.center.z) + Vector3.up * (0.03f - v.boite.min.y);
            v.racine.SetPositionAndRotation(v.sol, tourne);
            v.image = Cadre(v);
        }

        // Le rectangle qu'elle occupe dans l'image.
        Rect Cadre(UnVehicule v)
        {
            Vector2 min = Vector2.one * float.MaxValue, max = Vector2.one * float.MinValue;
            for (int i = 0; i < 8; i++)
            {
                var coin = v.boite.center + Vector3.Scale(v.boite.extents, new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
                Vector2 p = camera_.WorldToViewportPoint(v.racine.TransformPoint(coin));
                min = Vector2.Min(min, p);
                max = Vector2.Max(max, p);
            }
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        // La voiture choisie pour cette place. Vrai : elle a changé.
        bool Choisir(UnVehicule v, bool enTete, EquipeLivraison equipe)
        {
            int voulu = equipe.Modele(enTete);
            if (v.modele == voulu) return false;
            v.modele = voulu;
            if (v.copie) Destroy(v.copie.gameObject);
            v.copie = null;
            v.devant.Clear();
            v.interieur = null;
            if (voulu < 0) return true;
            Copier(v, modeleVoiture.PickUp.transform);
            PeintureVoiture.Peindre(v.copie, EquipeLivraison.Garage[voulu].couleur);
            DeuxFaces(v);
            if (Time.frameCount != construit) Rebondir(v, Tombe);   // (elle arrive)
            return true;
        }

        static void Rebondir(UnVehicule v, float haut)
        {
            v.rebond = haut;
            v.rebondDepuis = Time.unscaledTime;
        }

        // Un clic sur elle : elle réagit.
        public void Toucher(int groupe) { if (john != null) Rebondir(Du(groupe), Rebond); }

        static void Bouger(UnVehicule v, bool dessus)
        {
            float k = Mathf.Lerp(v.racine.localScale.x, dessus ? Grossie : 1f, 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime));
            v.racine.localScale = Vector3.one * (Mathf.Abs(k - 1f) < 0.0005f && !dessus ? 1f : k);
            float t = Time.unscaledTime - v.rebondDepuis;
            // (choisie : elle part du sol ; qui arrive : elle tombe de haut)
            float saut = t > 1f ? 0f : v.rebond * Mathf.Exp(-5f * t) * Mathf.Abs(v.rebond == Tombe ? Mathf.Cos(10f * t) : Mathf.Sin(10f * t));
            v.racine.position = v.sol + Vector3.up * saut;
        }

        // ───── Ses hommes, assis ─────

        void Presenter(EquipeLivraison.Homme h, bool la, bool vise)
        {
            if (!h.doublure) return;
            if (!la)
            {
                if (assis.Remove(h)) PhotosHommes.Ranger(h.doublure);
                return;
            }
            bool sien = h.place == EquipeLivraison.Place.ACoteDeToi, conduit = EquipeLivraison.AuVolant(h.place);
            var v = sien ? john : EquipeLivraison.EstDevant(h.place) ? devant : derriere;
            if (!v.copie) return;
            if (!assis.TryGetValue(h, out var a))
            {
                assis[h] = a = new UnAssis { depuis = Time.frameCount };
                h.doublure.SetParent(v.racine, false);
                h.doublure.gameObject.SetActive(true);
                Voir(h.doublure, a, false);
            }
            if (h.doublure.parent != v.racine) h.doublure.SetParent(v.racine, false);
            if (!Tenir(h.doublure, v, conduit, a, h.visage * 0.37f % 1f)) return;
            var pose = PoseHomme.De(h.doublure);
            pose.Attentif = vise;
            pose.Asseoir(h.visage, v.racine, v.volant, conduit, EquipeLivraison.Porte(h, ArmoireLivraison.Genre.Arme), EquipeLivraison.Porte(h, ArmoireLivraison.Genre.Pistolet), EquipeLivraison.Porte(h, ArmoireLivraison.Genre.Grenade));
        }

        // Face à l'avant de la voiture. Le corps ne regarde pas forcément l'avant de son objet (OrientationPnj) : mesuré quand son animation a commencé ; jusque-là
        // il est debout, on ne le montre pas. « moment » : chacun respire à son tour. Vrai : il peut s'asseoir.
        bool Tenir(Transform corps, UnVehicule v, bool conduit, UnAssis a, float moment)
        {
            var anime = corps.GetComponentInChildren<Animator>();
            int images = Time.frameCount - a.depuis;
            if (images == 1 && anime) anime.Play(0, 0, moment);
            float biais = images < 3 ? 0f : OrientationPnj.BiaisGarde(corps, anime);
            corps.SetLocalPositionAndRotation(new Vector3(conduit ? v.volant.x : -v.volant.x, 0f, 0f), Quaternion.Euler(0f, -biais, 0f));
            if (images >= 6 && !a.visible) Voir(corps, a, true);
            return images >= 4;
        }

        static void Voir(Transform corps, UnAssis a, bool oui)
        {
            a.visible = oui;
            foreach (var r in corps.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = !oui;
        }

        // ───── La caméra, la lumière ─────

        // Les trois voitures, ou de plus près celle qui est choisie.
        void Approcher(int? groupe)
        {
            Vector3 ou = deLoin;
            var vers = versLoin;
            if (groupe is int g)
            {
                var v = Du(g);
                var centre = v.sol + v.racine.forward * v.boite.center.z;
                var recul = Vector3.ProjectOnPlane(deLoin - centre, Vector3.up).normalized;
                ou = centre + recul * PresDElle + Vector3.up * Hauteur;
                vers = Quaternion.LookRotation(-recul) * Quaternion.Euler(PlongePres, 0f, 0f);
            }
            float k = 1f - Mathf.Exp(-7f * Time.unscaledDeltaTime);
            ici = Vector3.Lerp(ici, ou, k);
            versIci = Quaternion.Slerp(versIci, vers, k);
        }

        void Filmer(UnVehicule vers, float siege)
        {
            if (vers != null && vers != dedans) { Ouvrir(false); dedans = vers; }
            zoom = Mathf.MoveTowards(zoom, vers != null ? 1f : 0f, Time.unscaledDeltaTime / Glisse);
            if (zoom <= 0f || dedans == null)
            {
                Ouvrir(false);
                dedans = null;
                decale = 0f;
                camera_.transform.SetPositionAndRotation(ici, versIci);
                camera_.fieldOfView = Champ;
                camera_.nearClipPlane = 0.3f;
                return;
            }
            decale = Mathf.Lerp(decale, siege * VersLeSiege, 1f - Mathf.Exp(-9f * Time.unscaledDeltaTime));
            var cote_ = new Vector3(decale, 0f, 0f);
            Vector3 oeil = dedans.racine.TransformPoint(OeilDedans + cote_), vise = dedans.racine.TransformPoint(ViseDedans + cote_);
            float k = Mathf.SmoothStep(0f, 1f, zoom);
            Ouvrir(k > Sorti);
            camera_.transform.SetPositionAndRotation(Vector3.Lerp(ici, oeil, k), Quaternion.Slerp(versIci, Quaternion.LookRotation(vise - oeil), k));
            camera_.fieldOfView = Mathf.Lerp(Champ, ChampDedans, k);
            camera_.nearClipPlane = Mathf.Lerp(0.3f, PresDedans, k);
        }

        // La vitre et le tableau de bord de la voiture où l'on entre : effacés, ou rendus.
        void Ouvrir(bool oui)
        {
            if (dedans == null || ouvert == oui) return;
            ouvert = oui;
            foreach (var r in dedans.devant) if (r) r.enabled = !oui;
            if (dedans.interieur) dedans.interieur.sharedMesh = oui ? SansTableau(dedans) : dedans.entier;
        }

        // L'intérieur sans ce qui est devant les sièges. (Le modèle doit être lisible : « Read/Write » de son import. Sinon il reste entier.)
        Mesh SansTableau(UnVehicule v)
        {
            if (!v.entier || !v.entier.isReadable) return v.entier;
            if (sansTableau && sansTableauDe == v.entier) return sansTableau;
            if (sansTableau) Destroy(sansTableau);
            sansTableauDe = v.entier;
            sansTableau = Instantiate(v.entier);
            sansTableau.name = "Intérieur sans tableau de bord";
            var points = v.entier.vertices;
            var m = v.racine.worldToLocalMatrix * v.interieur.transform.localToWorldMatrix;
            for (int i = 0; i < points.Length; i++) points[i] = m.MultiplyPoint3x4(points[i]);
            var garde = new List<int>();
            for (int s = 0; s < v.entier.subMeshCount; s++)
            {
                var t = v.entier.GetTriangles(s);
                garde.Clear();
                for (int i = 0; i < t.Length; i += 3)
                {
                    var c = (points[t[i]] + points[t[i + 1]] + points[t[i + 2]]) / 3f;
                    if (c.z > 0.5f && c.y > 0.78f) continue;
                    garde.Add(t[i]);
                    garde.Add(t[i + 1]);
                    garde.Add(t[i + 2]);
                }
                sansTableau.SetTriangles(garde, s);
            }
            return sansTableau;
        }

        // La nuit, et toujours un peu : on voit ses voitures, et le visage de ses hommes.
        void Eclairer()
        {
            float heure = Temps.Horloge ? Temps.Horloge.Heure : 12f;
            bool nuit = heure < 7f || heure > 18.5f;
            lampe.enabled = true;
            lampe.intensity = nuit ? 110f : 28f;
            lampe.transform.position = deLoin - Vers * 3.3f + Vector3.up * 1.4f;
            plafonnier.enabled = dedans != null;
            if (dedans == null) return;
            plafonnier.intensity = (nuit ? 1.8f : 1.2f) * zoom;
            plafonnier.transform.position = dedans.racine.TransformPoint(new Vector3(0f, 2f, 1.5f));
        }

        // ───── Où c'est dans l'image (de 0 à 1, y vers le haut) ─────

        // (-1 : devant, 0 : la sienne, 1 : derrière) La place d'une voiture, en ce moment.
        public Rect SurImage(int groupe) => Cadre(Du(groupe));

        // À côté de sa tête, vers le milieu de la voiture : la place de sa bulle.
        public Vector2 PresDeLaTete(bool conducteur) => dedans == null ? Vector2.zero : (Vector2)camera_.WorldToViewportPoint(dedans.racine.TransformPoint(new Vector3(conducteur ? -0.13f : 0.13f, 1.7f, 0.1f)));

        // Le milieu du dossier, dans la voiture où l'on est.
        public Vector2 Siege(bool conducteur) => dedans == null ? Vector2.zero : (Vector2)camera_.WorldToViewportPoint(dedans.racine.TransformPoint(new Vector3(conducteur ? -Dossier.x : Dossier.x, Dossier.y, Dossier.z)));
    }
}
