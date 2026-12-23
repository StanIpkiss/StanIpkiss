using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Ranch
{
    // LA PANCARTE MONTRE LE PRÉ (2026-12-23, Benjamin : « tu vas sur la pancarte et après la caméra, elle s'oriente vers le pré et tu vois toutes les bêtes
    // avec leur santé, leur poids » ; « vraiment lisible… pas des trucs qui se chevauchent » ; Docs/Pancartes.md). La caméra du joueur monte devant la
    // barrière et recule juste assez pour que tout le pré tienne dans l'image. Au-dessus de chaque bête, une étiquette de taille fixe : son poids, sa santé, et
    // une icône seulement s'il y a quelque chose à savoir. La souris sur une bête : un anneau au sol et sa fiche. [E] ou Échap : retour.
    // Créée par Pancarte à l'ouverture, détruite quand la caméra est revenue. La vie du pré continue. Rien à sauver.
    public class VuePaturage : MonoBehaviour
    {
        const float DureeVol = 0.85f;
        const float HauteurEtiquette = 38f, LargeurEtiquette = 80f, LargeurIcone = 24f, LargeurBarre = 60f;   // (sur un écran de 1600 × 900)
        const float EcartEtiquettes = 8f, AuDessus = 34f, HautReserve = 74f, Bord = 10f;
        const float LargeurFiche = 250f;
        const float SanteBonne = 60f, SanteBasse = 35f;
        static readonly Color Rouge = new Color(0.8f, 0.24f, 0.17f);
        static readonly Color Papier = new Color(0.98f, 0.945f, 0.875f, 0.97f);

        public static VuePaturage Ouverte { get; private set; }
        public Paturage Paturage => paturage;

        // Pour le journal de l'essai : combien d'étiquettes, combien se touchent en ce moment, la plus loin de sa bête (unités d'écran).
        public int Etiquettes { get; private set; }
        public int Chevauchements { get; private set; }
        public float PlusLoin { get; private set; }
        public float Distance { get; private set; }

        class Etiquette
        {
            public Bovin bete;
            public RectTransform cadre, trait, point;
            public CanvasGroup voile, voileTrait;
            public TMP_Text poids;
            public Image sante, malade, etat;
            public float largeur;
            public Vector2 ancre, voulu, calcule, montre;   // dans le canvas, depuis le coin bas gauche
            public float rayon;
            public bool neuve, vue, sousLaFiche;
            public int kilos = -1;
        }

        Pancarte pancarte;
        Paturage paturage;
        Mains mains;
        System.Action fini;

        Transform camera, parent;
        Camera objectif;
        Vector3 positionBase, positionVue;
        Quaternion rotationBase, rotationVue;
        int masqueBase, imageOuverture;
        float vol;
        bool ferme, rendue;

        Canvas canvas;
        CanvasGroup voileGeneral;
        RectTransform racine, traits, cartes;
        TMP_Text compte;
        readonly List<Etiquette> etiquettes = new List<Etiquette>(), actives = new List<Etiquette>();
        readonly Stack<Etiquette> reserve = new Stack<Etiquette>();
        float prochainTexte;

        Etiquette survolee;
        RectTransform fiche;
        TMP_Text ficheNom, ficheType, ficheSante, ficheQualite, ficheAttente;
        Image ficheBarre;
        LineRenderer anneau;
        Material matiereAnneau;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() => Ouverte = null;

        public static VuePaturage Ouvrir(Pancarte pancarte, Paturage paturage, Mains mains, System.Action fini)
        {
            var vue = new GameObject("Vue du pâturage").AddComponent<VuePaturage>();
            vue.pancarte = pancarte;
            vue.paturage = paturage;
            vue.mains = mains;
            vue.fini = fini;
            vue.Commencer();
            return Ouverte = vue;
        }

        void Commencer()
        {
            imageOuverture = Time.frameCount;
            camera = mains.CameraJoueur;
            objectif = camera.GetComponent<Camera>();
            parent = camera.parent;
            positionBase = camera.localPosition;
            rotationBase = camera.localRotation;
            masqueBase = objectif.cullingMask;
            Cadrer();
            // (détachée, comme au PC : le corps de John reste où il est au lieu de suivre sa caméra)
            camera.SetParent(null, true);
            mains.Joueur.RegardBloque = true;
            InterfaceJeu.Masquer(true);
            SonsInterface.Sons.pancartes.prise.Jouer();
            Construire();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        // ───── Fermer ─────

        public void Fermer()
        {
            if (ferme) return;
            ferme = true;
            survolee = null;
            SonsInterface.Sons.pancartes.raccrochage.Jouer();
        }

        // Tout de suite, sans voler (la pancarte ou le pâturage s'en va).
        public void Couper()
        {
            Rendre();
            if (this) Destroy(gameObject);
        }

        void Rendre()
        {
            if (rendue) return;
            rendue = true;
            if (Ouverte == this) Ouverte = null;
            InterfaceJeu.Masquer(false);
            if (camera && parent)
            {
                camera.SetParent(parent, false);
                camera.localPosition = positionBase;
                camera.localRotation = rotationBase;
                if (objectif) objectif.cullingMask = masqueBase;
            }
            if (mains && mains.Joueur) mains.Joueur.RegardBloque = false;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            fini?.Invoke();
        }

        void OnDestroy()
        {
            Rendre();
            if (matiereAnneau) Destroy(matiereAnneau);
        }

        // ───── La caméra ─────

        static readonly RaycastHit[] touches = new RaycastHit[24];

        // De face d'abord, puis plus haut, puis d'un autre côté : la première vue que rien ne cache (une maison, un arbre), sinon la moins cachée.
        void Cadrer()
        {
            int mieux = int.MaxValue;
            foreach (var (tour, plongee) in new[] { (0f, 50f), (0f, 62f), (0f, 74f), (90f, 55f), (-90f, 55f), (180f, 55f) })
            {
                var rotation = Quaternion.Euler(plongee, paturage.transform.eulerAngles.y + tour, 0f);
                Vector3 position = Reculer(rotation);
                int cache = Caches(position);
                if (cache >= mieux) continue;
                mieux = cache;
                positionVue = position;
                rotationVue = rotation;
                if (cache == 0) break;
            }
            Distance = Vector3.Distance(positionVue, paturage.transform.position);
        }

        Vector3 Coin(int i, float part, float hauteur)
        {
            Vector2 d = paturage.Taille * (0.5f * part);
            Vector3 p = paturage.transform.TransformPoint(new Vector3((i & 1) == 0 ? -d.x : d.x, 0f, (i & 2) == 0 ? -d.y : d.y));
            p.y = TerrainJeu.Sol(p, paturage.transform.position.y) + hauteur;
            return p;
        }

        // La place la plus proche d'où ses quatre coins (au sol, et à hauteur de bête) tiennent dans l'image, avec de la marge pour les étiquettes.
        Vector3 Reculer(Quaternion rotation)
        {
            float v = Mathf.Tan(objectif.fieldOfView * 0.5f * Mathf.Deg2Rad), h = v * objectif.aspect;
            float cote = h * 0.9f, haut = v * 0.74f, bas = v * 0.9f;
            float droite = float.MinValue, gauche = float.MinValue, dessus = float.MinValue, dessous = float.MinValue;
            var inverse = Quaternion.Inverse(rotation);
            for (int i = 0; i < 8; i++)
            {
                Vector3 p = inverse * Coin(i, 1f, i < 4 ? 0f : 1.8f);
                droite = Mathf.Max(droite, p.x - cote * p.z);
                gauche = Mathf.Max(gauche, -p.x - cote * p.z);
                dessus = Mathf.Max(dessus, p.y - haut * p.z);
                dessous = Mathf.Max(dessous, -p.y - bas * p.z);
            }
            float z = Mathf.Min(-(droite + gauche) / (2f * cote), -(dessus + dessous) / (haut + bas));
            float x = (droite + cote * z - gauche - cote * z) / 2f;
            float y = (dessus + haut * z - dessous - bas * z) / 2f;
            return rotation * new Vector3(x, y, z);
        }

        // Combien de points du pré sont cachés vus de là (ni sa clôture ni une bête ne comptent).
        int Caches(Vector3 position)
        {
            int n = 0;
            for (int i = 0; i < 9; i++)
            {
                Vector3 p = i < 8 ? Coin(i, i < 4 ? 0.85f : 0.45f, 1.2f) : Coin(0, 0f, 1.2f);
                Vector3 vers = position - p;
                int combien = Physics.RaycastNonAlloc(p, vers.normalized, touches, vers.magnitude, ~0, QueryTriggerInteraction.Ignore);
                for (int t = 0; t < combien; t++)
                {
                    var c = touches[t].collider;
                    if (c.transform.IsChildOf(paturage.transform) || c.GetComponentInParent<Animal>() || c.GetComponentInParent<Joueur>()) continue;
                    n++;
                    break;
                }
            }
            return n;
        }

        void Voler()
        {
            vol = Mathf.MoveTowards(vol, ferme ? 0f : 1f, Time.unscaledDeltaTime / DureeVol);
            float k = Mathf.SmoothStep(0f, 1f, vol);
            Vector3 depart = parent.TransformPoint(positionBase);
            Vector3 p = Vector3.Lerp(depart, positionVue, k);
            p.y = Mathf.Lerp(depart.y, positionVue.y, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(vol * 1.25f)));   // (elle monte un peu avant d'avancer)
            camera.SetPositionAndRotation(p, Quaternion.Slerp(parent.rotation * rotationBase, rotationVue, k));
            // sa tête, cachée à sa propre caméra : d'en haut, on la voit
            int tete = LayerMask.NameToLayer(CorpsJoueur.CalqueTete);
            if (tete >= 0) objectif.cullingMask = vol > 0.25f ? masqueBase | (1 << tete) : masqueBase;
        }

        // ───── Chaque image ─────

        void Update()
        {
            if (rendue || ferme || Time.frameCount == imageOuverture) return;
            var clavier = Keyboard.current;
            if (clavier != null && (clavier.eKey.wasPressedThisFrame || clavier.escapeKey.wasPressedThisFrame)) Fermer();
        }

        void LateUpdate()
        {
            if (rendue) return;
            if (!pancarte || !paturage || !mains || !camera || !parent) { Couper(); return; }
            if (Time.frameCount == imageOuverture + 1) Cadrer();   // (John s'est arrêté : son champ de vue est revenu à la normale)
            Voler();
            Cursor.lockState = ferme ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !ferme;
            if (ferme && vol <= 0f) { Couper(); return; }

            float visible = ferme ? 0f : Mathf.InverseLerp(0.8f, 1f, vol);
            voileGeneral.alpha = Mathf.MoveTowards(voileGeneral.alpha, visible, Time.unscaledDeltaTime * 6f);
            bool ecrire = Time.unscaledTime >= prochainTexte;
            if (ecrire) { prochainTexte = Time.unscaledTime + 0.25f; Recenser(); }
            Vector2 ecran = new Vector2(Screen.width, Screen.height) / canvas.scaleFactor;
            Viser(ecran);
            Ecarter(ecran);
            Survoler(ecran);
            Poser();
        }

        // Ses bêtes : celles qui sont là ont une étiquette ; celles qui sont ailleurs (menées, dans un van, échappées) se comptent en haut.
        void Recenser()
        {
            int ailleurs = 0;
            for (int i = etiquettes.Count - 1; i >= 0; i--)
                if (!etiquettes[i].bete || etiquettes[i].bete.Paturage != paturage || !EstLa(etiquettes[i].bete)) Ranger(i);
            foreach (var b in Bovin.Toutes)
            {
                if (!b || b.Paturage != paturage) continue;
                if (!EstLa(b)) { ailleurs++; continue; }
                Etiquette e = null;
                foreach (var autre in etiquettes) if (autre.bete == b) { e = autre; break; }
                if (e == null)
                {
                    e = reserve.Count > 0 ? reserve.Pop() : Creer();
                    e.bete = b;
                    e.neuve = true;
                    e.kilos = -1;
                    etiquettes.Add(e);
                }
                Ecrire(e);
            }
            string texte = Langue.T($"{paturage.Occupants} / {paturage.CapaciteBetes} bêtes");
            if (ailleurs > 0) texte += $"   <size=75%>{Langue.T($"En dehors du pré : {ailleurs}")}</size>";
            if (compte.text != texte) compte.text = texte;
            if (survolee != null) EcrireFiche(survolee.bete);
        }

        bool EstLa(Bovin b) => !b.Transportee && paturage.Contient(b.transform.position, -2f);

        void Ranger(int i)
        {
            var e = etiquettes[i];
            if (survolee == e) survolee = null;
            e.bete = null;
            Montrer(e, false);
            etiquettes.RemoveAt(i);
            reserve.Push(e);
        }

        static void Montrer(Etiquette e, bool oui)
        {
            e.vue = oui;
            if (e.cadre.gameObject.activeSelf == oui) return;
            e.cadre.gameObject.SetActive(oui);
            e.trait.gameObject.SetActive(oui);
            e.point.gameObject.SetActive(oui);
        }

        // Où est chaque bête dans l'image, et où son étiquette voudrait être : juste au-dessus d'elle.
        void Viser(Vector2 ecran)
        {
            float echelle = canvas.scaleFactor;
            actives.Clear();
            foreach (var e in etiquettes)
            {
                Vector3 pied = e.bete.transform.position;
                float haut = Mathf.Lerp(1f, 1.65f, e.bete.PartCroissance);
                Vector3 s = objectif.WorldToScreenPoint(pied + Vector3.up * haut), m = objectif.WorldToScreenPoint(pied + Vector3.up * (haut * 0.5f));
                Montrer(e, s.z > 0.5f);
                if (!e.vue) { if (survolee == e) survolee = null; continue; }
                e.ancre = new Vector2(s.x, s.y) / echelle;
                e.rayon = Mathf.Max(22f, objectif.pixelHeight / (2f * m.z * Mathf.Tan(objectif.fieldOfView * 0.5f * Mathf.Deg2Rad)) / echelle * haut * 0.65f);
                e.voulu = Dedans(e, e.ancre + Vector2.up * AuDessus, ecran);
                if (e.neuve) { e.calcule = e.montre = e.voulu; e.neuve = false; }
                actives.Add(e);
            }
            Etiquettes = actives.Count;
        }

        static Vector2 Dedans(Etiquette e, Vector2 p, Vector2 ecran) => new Vector2(
            Mathf.Clamp(p.x, e.largeur / 2f + Bord, Mathf.Max(e.largeur / 2f + Bord, ecran.x - e.largeur / 2f - Bord)),
            Mathf.Clamp(p.y, HauteurEtiquette / 2f + Bord, ecran.y - HautReserve - HauteurEtiquette / 2f));

        // ───── Jamais deux étiquettes l'une sur l'autre ─────
        // Réglé par une simulation (18 bêtes dont 8 serrées au râtelier, 30 s, 3 tirages) : 0 image avec deux étiquettes qui se touchent, 16 à 27 unités entre une
        // étiquette et sa place idéale. 1) « calcule » : attirée par sa bête, écartée des autres ; deux étiquettes dont l'échange raccourcit les traits
        // s'échangent (sinon elles se bloquent quand leurs bêtes se croisent). 2) « montre » : glisse vers « calcule », sans jamais passer sur une autre.
        void Ecarter(Vector2 ecran)
        {
            float dt = Time.unscaledDeltaTime, attire = 1f - Mathf.Exp(-13f * dt);
            int n = actives.Count;
            for (int i = 0; i < n; i++) actives[i].calcule = Vector2.Lerp(actives[i].calcule, actives[i].voulu, attire);
            for (int i = 0; i < n; i++)
                for (int j = 0; j < i; j++)
                {
                    var a = actives[i];
                    var b = actives[j];
                    if (Vector2.Distance(a.voulu, b.calcule) + Vector2.Distance(b.voulu, a.calcule) + 24f < Vector2.Distance(a.voulu, a.calcule) + Vector2.Distance(b.voulu, b.calcule))
                        (a.calcule, b.calcule) = (b.calcule, a.calcule);
                }
            for (int tour = 0; tour < 30; tour++)
            {
                bool touche = false;
                for (int i = 0; i < n; i++)
                    for (int j = 0; j < i; j++) touche |= Separer(actives[i], actives[j], false);
                for (int i = 0; i < n; i++) actives[i].calcule = Dedans(actives[i], actives[i].calcule, ecran);
                if (!touche) break;
            }
            for (int i = 0; i < n; i++) actives[i].montre = Vector2.Lerp(actives[i].montre, actives[i].calcule, attire);
            for (int tour = 0; tour < 30; tour++)
            {
                bool touche = false;
                for (int i = 0; i < n; i++)
                    for (int j = 0; j < i; j++) touche |= Separer(actives[i], actives[j], true);
                for (int i = 0; i < n; i++) actives[i].montre = Dedans(actives[i], actives[i].montre, ecran);
                if (!touche) break;
            }

            Chevauchements = 0;
            PlusLoin = 0f;
            for (int i = 0; i < n; i++)
            {
                PlusLoin = Mathf.Max(PlusLoin, Vector2.Distance(actives[i].montre, actives[i].voulu));
                for (int j = 0; j < i; j++)
                {
                    Vector2 d = actives[i].montre - actives[j].montre;
                    if ((actives[i].largeur + actives[j].largeur) / 2f - Mathf.Abs(d.x) > 1f && HauteurEtiquette - Mathf.Abs(d.y) > 1f) Chevauchements++;
                }
            }
        }

        static bool Separer(Etiquette a, Etiquette b, bool affichees)
        {
            Vector2 d = affichees ? a.montre - b.montre : a.calcule - b.calcule;
            float ecart = affichees ? 3f : EcartEtiquettes, large = (a.largeur + b.largeur) / 2f;
            float px = large + ecart - Mathf.Abs(d.x), py = HauteurEtiquette + ecart - Mathf.Abs(d.y);
            if (px <= 0.4f || py <= 0.4f) return false;
            bool vertical = py <= px;
            if (affichees)
            {
                // en train de s'échanger : elles se contournent
                Vector2 but = a.calcule - b.calcule;
                if (d.x * but.x < 0f && Mathf.Abs(but.x) >= large) vertical = true;
                else if (d.y * but.y < 0f && Mathf.Abs(but.y) >= HauteurEtiquette) vertical = false;
            }
            Vector2 pousse = vertical ? new Vector2(0f, d.y >= 0f ? py / 2f : -py / 2f) : new Vector2(d.x >= 0f ? px / 2f : -px / 2f, 0f);
            if (affichees) { a.montre += pousse; b.montre -= pousse; }
            else { a.calcule += pousse; b.calcule -= pousse; }
            return true;
        }

        // ───── La souris sur une bête ─────

        void Survoler(Vector2 ecran)
        {
            Etiquette vise = null;
            var souris = Mouse.current;
            if (!ferme && vol >= 1f && souris != null)
            {
                Vector2 p = souris.position.ReadValue() / canvas.scaleFactor;
                float mieux = float.MaxValue;
                foreach (var e in actives)
                {
                    if (e.sousLaFiche && e != survolee) continue;
                    Vector2 d = p - e.montre;
                    if (Mathf.Abs(d.x) <= e.largeur / 2f && Mathf.Abs(d.y) <= HauteurEtiquette / 2f) { vise = e; break; }
                    float loin = Vector2.Distance(p, e.ancre + Vector2.down * (e.rayon * 0.6f)) / e.rayon;
                    if (e == survolee) loin *= 0.8f;   // (elle ne saute pas d'une bête à sa voisine)
                    if (loin < 1f && loin < mieux) { mieux = loin; vise = e; }
                }
            }
            if (vise != survolee)
            {
                survolee = vise;
                if (vise != null) { SonsInterface.Sons.commun.survol.Jouer(); EcrireFiche(vise.bete); }
            }
            fiche.gameObject.SetActive(survolee != null);
            anneau.enabled = survolee != null;
            var place = new Rect();
            if (survolee != null)
            {
                Vector2 taille = fiche.sizeDelta;
                float y = survolee.ancre.y + 16f;
                if (y + taille.y > ecran.y - HautReserve) y = Mathf.Max(Bord, survolee.ancre.y - survolee.rayon * 1.7f - taille.y);   // (tout en haut : sous elle)
                float x = Mathf.Clamp(survolee.ancre.x - taille.x / 2f, Bord, ecran.x - taille.x - Bord);
                fiche.anchoredPosition = new Vector2(x, y);
                place = new Rect(x - 4f, y - 4f, taille.x + 8f, taille.y + 8f);
                Entourer(survolee.bete);
            }
            float vite = Time.unscaledDeltaTime * 8f;
            foreach (var e in actives)
            {
                e.sousLaFiche = survolee != null && (e == survolee || place.Overlaps(new Rect(e.montre.x - e.largeur / 2f, e.montre.y - HauteurEtiquette / 2f, e.largeur, HauteurEtiquette)));
                float but = e.sousLaFiche ? 0f : survolee != null ? 0.55f : 1f;
                e.voile.alpha = e.sousLaFiche ? 0f : Mathf.MoveTowards(e.voile.alpha, but, vite);
                e.voileTrait.alpha = e.voile.alpha;
            }
        }

        void Entourer(Bovin b)
        {
            Vector3 c = b.transform.position;
            float rayon = Mathf.Lerp(0.9f, 1.55f, b.PartCroissance);
            int n = anneau.positionCount;
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n;
                Vector3 p = c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * rayon;
                p.y = Mathf.Max(TerrainJeu.Sol(p, c.y), c.y - 0.5f) + 0.12f;
                anneau.SetPosition(i, p);
            }
        }

        void Poser()
        {
            foreach (var e in actives)
            {
                e.cadre.anchoredPosition = e.montre;
                e.point.anchoredPosition = e.ancre;
                Vector2 vers = e.montre - e.ancre;
                e.trait.anchoredPosition = e.ancre;
                e.trait.sizeDelta = new Vector2(2f, vers.magnitude);
                e.trait.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(-vers.x, vers.y) * Mathf.Rad2Deg);
            }
        }

        // ───── Ce qui est écrit ─────

        static Color CouleurSante(float sante) => sante >= SanteBonne ? StyleRanch.Vert : sante >= SanteBasse ? StyleRanch.Or : Rouge;

        static void Remplir(Image barre, float largeur, float sante)
        {
            barre.rectTransform.sizeDelta = new Vector2(largeur * Mathf.Clamp01(sante / 100f), barre.rectTransform.sizeDelta.y);
            barre.color = CouleurSante(sante);
        }

        void Ecrire(Etiquette e)
        {
            var b = e.bete;
            int kilos = Mathf.FloorToInt(b.Poids);
            if (kilos != e.kilos) { e.kilos = kilos; e.poids.text = $"{kilos} kg"; }
            Remplir(e.sante, LargeurBarre, b.Sante);
            bool malade = b.Sante < SanteBasse, pleine = b.MinutesAvantNaissance > 0f, jeune = !b.EstAdulte;
            e.malade.gameObject.SetActive(malade);
            e.etat.gameObject.SetActive(pleine || jeune);
            if (pleine || jeune)
            {
                e.etat.sprite = pleine ? IconesBoucher.Bovin() : IconesBoucher.Fleche();
                e.etat.color = pleine ? StyleRanch.Brun : StyleRanch.Vert;
            }
            int icones = (malade ? 1 : 0) + (pleine || jeune ? 1 : 0);
            e.largeur = LargeurEtiquette + icones * LargeurIcone;
            e.cadre.sizeDelta = new Vector2(e.largeur, HauteurEtiquette);
            e.malade.rectTransform.anchoredPosition = new Vector2(LargeurEtiquette - 3f, 0f);
            e.etat.rectTransform.anchoredPosition = new Vector2(LargeurEtiquette - 3f + (malade ? LargeurIcone : 0f), 0f);
        }

        void EcrireFiche(Bovin b)
        {
            if (!b) return;
            bool male = b.SexeBete == Bovin.Sexe.Taureau;
            ficheNom.text = b.Nom;
            ficheType.text = Langue.T(b.EstAdulte ? (male ? "Taureau" : "Vache") : (male ? "Veau mâle" : "Veau femelle")) + $" · {Langue.T($"{b.AgeMois:0} mois")} · {Mathf.FloorToInt(b.Poids)} kg";
            ficheSante.text = $"{b.Sante:0}";
            Remplir(ficheBarre, LargeurFiche - 86f, b.Sante);
            var r = ReglagesRanch.Charges;
            var niveau = r ? r.NiveauElevageDe(b) : NiveauElevage.Moyen;
            ficheQualite.text = Langue.T(niveau == NiveauElevage.Excellent ? "Qualité excellente" : niveau == NiveauElevage.Bon ? "Bonne qualité"
                : niveau == NiveauElevage.Moyen ? "Qualité moyenne" : "Mauvaise qualité");
            string attente = b.MinutesAvantNaissance > 0f ? "Pleine : naissance dans " + Minutes(b.MinutesAvantNaissance) : b.MinutesAvantAdulte > 0f ? "Adulte dans " + Minutes(b.MinutesAvantAdulte) : null;
            ficheAttente.gameObject.SetActive(attente != null);
            if (attente != null) ficheAttente.text = Langue.T(attente);
            fiche.sizeDelta = new Vector2(LargeurFiche, attente != null ? 150f : 124f);
        }

        static string Minutes(float minutes)
        {
            int s = Mathf.CeilToInt(minutes * 60f);
            return $"{s / 60}:{s % 60:00}";
        }

        // ───── Les images ─────

        static void PlacerDepuis(RectTransform r, Vector2 ancre, Vector2 pivot, Vector2 position, Vector2 taille)
        {
            r.anchorMin = r.anchorMax = ancre;
            r.pivot = pivot;
            r.anchoredPosition = position;
            r.sizeDelta = taille;
        }

        static RectTransform Calque(string nom, Transform parent)
        {
            var r = FabriqueUI.Rect(nom, parent);
            FabriqueUI.Etirer(r);
            return r;
        }

        // Un papier clair et son ombre.
        static RectTransform Carte(Transform parent, string nom)
        {
            var cadre = FabriqueUI.Rect(nom, parent);
            var ombre = StyleRanch.Arrondi(cadre, "Ombre", new Color(0.12f, 0.08f, 0.04f, 0.35f), 3f).rectTransform;
            FabriqueUI.Etirer(ombre);
            ombre.offsetMin += new Vector2(-1f, -3f);
            ombre.offsetMax += new Vector2(1f, -1f);
            FabriqueUI.Etirer(StyleRanch.Arrondi(cadre, "Papier", Papier, 3f).rectTransform);
            return cadre;
        }

        static Image Barre(Transform parent, Vector2 ancre, Vector2 position, Vector2 taille)
        {
            var fond = FabriqueUI.Panneau(parent, "Barre", new Color(0.45f, 0.29f, 0.18f, 0.28f));
            PlacerDepuis(fond.rectTransform, ancre, new Vector2(0f, 0.5f), position, taille);
            var plein = FabriqueUI.Panneau(fond.transform, "Santé", StyleRanch.Vert);
            PlacerDepuis(plein.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, taille);
            return plein;
        }

        void Construire()
        {
            canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 44;
            var mise = gameObject.AddComponent<CanvasScaler>();
            mise.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            mise.referenceResolution = new Vector2(1600f, 900f);
            mise.matchWidthOrHeight = 0.5f;
            racine = Calque("Tout", transform);
            voileGeneral = racine.gameObject.AddComponent<CanvasGroup>();
            voileGeneral.alpha = 0f;
            traits = Calque("Traits", racine);
            cartes = Calque("Étiquettes", racine);

            var haut = Carte(racine, "Combien");
            PlacerDepuis(haut, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(200f, 44f));
            var ligne = haut.gameObject.AddComponent<HorizontalLayoutGroup>();
            ligne.padding = new RectOffset(22, 22, 6, 8);
            ligne.childAlignment = TextAnchor.MiddleCenter;
            ligne.childControlWidth = ligne.childControlHeight = true;
            ligne.childForceExpandWidth = ligne.childForceExpandHeight = false;
            foreach (Transform t in haut) t.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            haut.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            compte = FabriqueUI.Ligne(haut, "", 21, StyleRanch.Encre, StyleRanch.Titre, TextAlignmentOptions.Center, false);

            fiche = Carte(racine, "Fiche");
            PlacerDepuis(fiche, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(LargeurFiche, 124f));
            TMP_Text LigneFiche(int taille, Color couleur, TMP_FontAsset police, float y)
            {
                var t = FabriqueUI.Ligne(fiche, "", taille, couleur, police, TextAlignmentOptions.Left, false);
                PlacerDepuis(t.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, y), new Vector2(LargeurFiche - 32f, 26f));
                return t;
            }
            ficheNom = LigneFiche(21, StyleRanch.Encre, StyleRanch.Titre, -10f);
            ficheType = LigneFiche(16, StyleRanch.Brun, StyleRanch.Moyenne, -38f);
            var croix = FabriqueUI.Panneau(fiche, "Icône", StyleRanch.Brun);
            croix.sprite = IconesDessinees.Croix();
            PlacerDepuis(croix.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(16f, -78f), new Vector2(16f, 16f));
            ficheBarre = Barre(fiche, new Vector2(0f, 1f), new Vector2(38f, -78f), new Vector2(LargeurFiche - 86f, 9f));
            ficheSante = FabriqueUI.Ligne(fiche, "", 17, StyleRanch.Encre, StyleRanch.Grasse, TextAlignmentOptions.Right, false);
            PlacerDepuis(ficheSante.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(-16f, -78f), new Vector2(34f, 24f));
            ficheQualite = LigneFiche(16, StyleRanch.Encre, StyleRanch.Moyenne, -91f);
            ficheAttente = LigneFiche(16, StyleRanch.Brun, StyleRanch.Moyenne, -117f);
            fiche.gameObject.SetActive(false);

            var o = new GameObject("Anneau");
            o.transform.SetParent(transform, false);
            anneau = o.AddComponent<LineRenderer>();
            anneau.loop = true;
            anneau.useWorldSpace = true;
            anneau.positionCount = 48;
            anneau.widthMultiplier = 0.12f;
            anneau.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            anneau.receiveShadows = false;
            anneau.material = matiereAnneau = new Material(Shader.Find("Sprites/Default"));
            anneau.startColor = anneau.endColor = new Color(1f, 0.85f, 0.35f, 0.95f);
            anneau.enabled = false;
        }

        Etiquette Creer()
        {
            var e = new Etiquette();
            // le trait et le point, sous toutes les étiquettes
            var groupe = Calque("Trait", traits);
            e.voileTrait = groupe.gameObject.AddComponent<CanvasGroup>();
            e.trait = FabriqueUI.Panneau(groupe, "Trait", Papier).rectTransform;
            PlacerDepuis(e.trait, Vector2.zero, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(2f, 10f));
            var point = FabriqueUI.Panneau(groupe, "Point", Papier);
            point.sprite = IconesDessinees.Cercle();
            e.point = point.rectTransform;
            PlacerDepuis(e.point, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(7f, 7f));

            e.cadre = Carte(cartes, "Étiquette");
            PlacerDepuis(e.cadre, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(LargeurEtiquette, HauteurEtiquette));
            e.voile = e.cadre.gameObject.AddComponent<CanvasGroup>();
            e.poids = FabriqueUI.Ligne(e.cadre, "", 18, StyleRanch.Encre, StyleRanch.Grasse, TextAlignmentOptions.Center, false);
            PlacerDepuis(e.poids.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 5f), new Vector2(LargeurEtiquette, 24f));
            e.sante = Barre(e.cadre, new Vector2(0f, 0.5f), new Vector2((LargeurEtiquette - LargeurBarre) / 2f, -11f), new Vector2(LargeurBarre, 5f));
            Image Icone(string nom, Color couleur)
            {
                var i = FabriqueUI.Panneau(e.cadre, nom, couleur);
                i.preserveAspect = true;
                PlacerDepuis(i.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(19f, 19f));
                return i;
            }
            e.malade = Icone("Malade", Rouge);
            e.malade.sprite = IconesDessinees.Croix();
            e.etat = Icone("Pleine ou jeune", StyleRanch.Vert);
            return e;
        }
    }
}
