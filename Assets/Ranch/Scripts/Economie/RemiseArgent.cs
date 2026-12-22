using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // UN COMMERÇANT PAYE LE JOUEUR DE LA MAIN À LA MAIN (2026-12-16, Benjamin : « il lui donne des liasses de billets à la main, et après ça va
    // dans la poche du joueur ») : RemiseArgent.Donner(pnj, montant). Posé tout seul sur le PNJ ; pour tout PNJ qui paye.
    //  1. il s'approche s'il est trop loin et que rien ne les sépare (un comptoir : il reste derrière) ;
    //  2. il sort ses liasses (une par `dollarsParLiasse`, arrondi, `liassesMax` au plus) dans sa main gauche ; le joueur tend la main, paume en haut ;
    //  3. il les donne une par une avec la droite (trop loin pour se toucher : il la lance dans sa main) ; elles s'empilent dans la main du joueur ;
    //  4. la main du joueur va à sa poche : l'argent est compté à ce moment-là (son, « +3 150 $ » : InterfaceJeu).
    // Les bras sont calculés (GestePnj.PoserBras, CorpsJoueur.MainDroiteSur), pas de clip. L'argent n'est JAMAIS perdu : coupé (le joueur s'en va,
    // monte en voiture, ouvre la négociation, pas de main libre), tout est payé tout de suite.
    [DefaultExecutionOrder(210)]   // après les mains du joueur (CorpsJoueur, 200)
    public class RemiseArgent : MonoBehaviour
    {
        [Tooltip("Une liasse pour tant de dollars (au moins une).")]
        [Min(1)] [SerializeField] int dollarsParLiasse = 1000;
        [Min(1)] [SerializeField] int liassesMax = 6;
        [Tooltip("Il s'approche du joueur à cette distance (m) si rien ne les sépare.")]
        [Range(0.7f, 2f)] [SerializeField] float distanceVoulue = 1f;
        [Tooltip("Le bras du JOUEUR, au plus : 1 = tendu à fond, 0,6 = coude bien plié.")]
        [Range(0.4f, 1f)] [SerializeField] float brasJoueur = 0.75f;
        [Tooltip("Le bras du COMMERÇANT, au plus : 1 = tendu à fond, 0,6 = coude bien plié.")]
        [Range(0.4f, 1f)] [SerializeField] float brasCommercant = 0.8f;
        [Tooltip("Temps (s) pour sortir les liasses de sa poche.")]
        [Min(0.05f)] [SerializeField] float tempsSortir = 0.55f;
        [Tooltip("Temps (s) pour tendre une liasse, puis pour revenir en prendre une autre.")]
        [Min(0.05f)] [SerializeField] float tempsTendre = 0.4f;
        [Min(0.05f)] [SerializeField] float tempsRevenir = 0.28f;
        [Tooltip("Temps (s) où le joueur garde les liasses en main avant de les empocher, puis pour les mettre dans sa poche.")]
        [Min(0f)] [SerializeField] float tempsRegarder = 0.35f;
        [Min(0.05f)] [SerializeField] float tempsPoche = 0.55f;
        [Tooltip("La main du joueur, depuis ses yeux (m) : X à droite, Y en hauteur (négatif : plus bas), Z devant.")]
        [SerializeField] Vector3 mainDuJoueur = new Vector3(0.1f, -0.2f, 0.55f);

        static readonly Vector3 Taille = new Vector3(0.068f, 0.018f, 0.152f);   // une liasse : en largeur, en hauteur, en longueur
        const float DistanceMax = 6f;
        const float TempsLire = 1.3f;   // sa phrase (« voilà ton argent ») se lit avant que le rectangle de dialogue s'efface

        // Le composant de ce PNJ (posé s'il manque) ; null sans PNJ.
        public static RemiseArgent Sur(Transform pnj)
        {
            var racine = pnj ? DialoguePnj.RacineDe(pnj) : null;
            if (!racine) return null;
            var r = racine.GetComponent<RemiseArgent>();
            return r ? r : racine.gameObject.AddComponent<RemiseArgent>();
        }

        public bool EnCours => enCours;

        public static void Donner(Transform pnj, int montant)
        {
            if (montant <= 0) return;
            var racine = pnj ? DialoguePnj.RacineDe(pnj) : null;
            if (!racine || !racine.gameObject.activeInHierarchy) { Argent.Ajouter(montant); MenuBoucher.JouerSonVente(); return; }
            var r = Sur(racine);
            r.Finir();   // (une remise encore en cours : payée tout de suite)
            r.aPayer = montant;
            r.Commencer();
        }

        int aPayer;
        bool enCours;
        Joueur joueur;
        Mains mains;
        CorpsJoueur corpsJoueur;
        CorpsPnj corps;
        Animator animator;
        Transform epauleD, coudeD, mainD, epauleG, coudeG, mainG, hanches;

        // Les bras du PNJ : où vont ses poignets, et de combien (0 : la pose de l'animation).
        Vector3 cibleD, cibleG;
        float poidsD, poidsG;
        // La main du joueur : tendue (0) → à sa poche (1).
        bool tendre;
        float versPoche, creux;

        readonly List<Transform> pilePnj = new List<Transform>(), pileJoueur = new List<Transform>();
        Transform enMain, enVol;
        Vector3 departVol;
        float debutVol, dureeVol;
        bool empochees;

        void Commencer()
        {
            joueur = Joueur.Actuel;
            mains = joueur ? joueur.GetComponentInChildren<Mains>() : null;
            corpsJoueur = joueur ? joueur.GetComponentInChildren<CorpsJoueur>() : null;
            animator = GetComponentInChildren<Animator>();
            corps = CorpsPnj.De(transform);
            enCours = true;
            if (!animator || !animator.isHuman || !corpsJoueur || !corpsJoueur.MainLibre || !corpsJoueur.MainLibreDisponible || Coupee) { Finir(); return; }
            epauleD = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            coudeD = animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
            mainD = animator.GetBoneTransform(HumanBodyBones.RightHand);
            epauleG = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            coudeG = animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            mainG = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            hanches = animator.GetBoneTransform(HumanBodyBones.Hips);
            if (!epauleD || !coudeD || !mainD || !epauleG || !coudeG || !mainG || !hanches) { Finir(); return; }
            StartCoroutine(Jouer());
        }

        bool Coupee => !joueur || !mains || mains.Vehicule || mains.MiniJeuEnCours || MenuNegociation.Affichee || VersJoueur.magnitude > DistanceMax;

        Vector3 VersJoueur => joueur ? Vector3.ProjectOnPlane(joueur.transform.position - transform.position, Vector3.up) : Vector3.zero;

        // Tout s'arrête : les liasses disparaissent, et ce qui n'a pas été payé l'est maintenant.
        void Finir()
        {
            if (!enCours) return;
            enCours = false;
            StopAllCoroutines();
            foreach (var l in pilePnj) if (l) Destroy(l.gameObject);
            foreach (var l in pileJoueur) if (l) Destroy(l.gameObject);
            pilePnj.Clear();
            pileJoueur.Clear();
            if (enMain) Destroy(enMain.gameObject);
            if (enVol) Destroy(enVol.gameObject);
            enMain = enVol = null;
            poidsD = poidsG = versPoche = creux = 0f;
            tendre = empochees = false;
            if (corps) corps.AvanceEnParlant = false;
            Payer();
        }

        void Payer()
        {
            if (aPayer <= 0) return;
            Argent.Ajouter(aPayer);
            aPayer = 0;
            MenuBoucher.JouerSonVente();
        }

        void OnDisable() => Finir();

        // ───── Le déroulé ─────

        IEnumerator Jouer()
        {
            int combien = Mathf.Clamp(Mathf.RoundToInt(aPayer / (float)dollarsParLiasse), 1, liassesMax);
            float debut = Time.time;
            allongeJoueurVue = allongePnjVue = 0f;

            // il s'approche
            var depart = transform.position;
            var face = corps.Avant;
            bool approche = VersJoueur.magnitude > distanceVoulue + 0.15f && RienEntre();
            if (approche)
            {
                var vers = VersJoueur;
                corps.AvanceEnParlant = true;
                corps.AllerA(transform.position + vers.normalized * (vers.magnitude - distanceVoulue), vers);
                yield return null;
                for (float limite = Time.time + 3f; !corps.Arrive && Time.time < limite; ) yield return null;
                corps.Arreter();
                corps.AvanceEnParlant = false;
            }

            while (MenuDialogue.Ouverte && Time.time < debut + TempsLire) yield return null;

            // il sort ses liasses ; le joueur tend la main
            for (float t = 0f; t < 1f; t += Time.deltaTime / tempsSortir)
            {
                poidsG = Douceur(Mathf.Clamp01(t * 2f));
                cibleG = Vector3.Lerp(PocheGauche, Pile, Douceur(Mathf.Clamp01(t * 2f - 1f)));
                if (t > 0.45f && pilePnj.Count == 0) for (int i = 0; i < combien; i++) pilePnj.Add(Liasse());
                cibleD = Prise;
                poidsD = Douceur(Mathf.Clamp01(t * 2f - 1f));
                if (t > 0.4f) tendre = true;
                yield return null;
            }
            poidsG = poidsD = 1f;
            for (float limite = Time.time + 0.8f; corpsJoueur.PoidsMainLibre < 0.85f && Time.time < limite; ) { cibleG = Pile; cibleD = Prise; yield return null; }

            // une par une
            for (int i = 0; i < combien; i++)
            {
                enMain = pilePnj[pilePnj.Count - 1];
                pilePnj.RemoveAt(pilePnj.Count - 1);
                for (float t = 0f; t < 1f; t += Time.deltaTime / tempsTendre)
                {
                    cibleG = Pile;
                    cibleD = Vector3.Lerp(Prise, Offre, Douceur(t));
                    yield return null;
                }
                while (enVol) yield return null;
                enVol = enMain;
                enMain = null;
                departVol = enVol.position;
                debutVol = Time.time;
                dureeVol = 0.07f + 0.24f * Vector3.Distance(departVol, DansLaPaume(pileJoueur.Count));
                for (float t = 0f; t < 1f; t += Time.deltaTime / tempsRevenir)
                {
                    cibleG = Pile;
                    cibleD = Vector3.Lerp(Offre, Prise, Douceur(t));
                    if (i == combien - 1) poidsD = poidsG = 1f - Douceur(t);
                    yield return null;
                }
            }
            poidsD = poidsG = 0f;
            while (enVol) yield return null;

            Mesurer(combien);
            // dans la poche
            yield return new WaitForSeconds(tempsRegarder);
            empochees = true;
            foreach (var l in pileJoueur) if (l && corpsJoueur.MainLibre) l.SetParent(corpsJoueur.MainLibre, true);
            for (float t = 0f; t < 1f; t += Time.deltaTime / tempsPoche)
            {
                versPoche = Douceur(t);
                yield return null;
            }
            versPoche = 1f;
            yield return new WaitForSeconds(0.12f);
            if (approche) corps.AllerA(depart, face);   // (la conversation finie, il reprend sa place)
            Finir();
        }

        static float Douceur(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }

        // Rien entre eux à la hauteur des hanches (un comptoir, une clôture).
        static readonly RaycastHit[] touches = new RaycastHit[16];
        bool RienEntre()
        {
            var vers = VersJoueur;
            int n = Physics.SphereCastNonAlloc(transform.position + Vector3.up * 0.8f, 0.2f, vers.normalized, touches, vers.magnitude, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
                if (!touches[i].transform.IsChildOf(transform) && !touches[i].transform.IsChildOf(joueur.transform)) return false;
            return true;
        }

        // ───── Les points (dans le monde, à chaque image) ─────

        Vector3 Avant => corps.Avant;
        Vector3 Droite => Vector3.Cross(Vector3.up, corps.Avant);
        Vector3 PocheGauche => hanches.position - Droite * 0.2f + Avant * 0.02f;
        // la pile, dans sa main gauche devant lui ; où la droite prend la liasse du dessus
        Vector3 Pile => hanches.position + Avant * 0.3f + Vector3.up * 0.17f - Droite * 0.12f;
        Vector3 Prise => Pile + Droite * 0.14f + Vector3.up * 0.05f;
        // sa main tendue vers celle du joueur, au bout de son bras
        Vector3 Offre
        {
            get
            {
                float bras = ((coudeD.position - epauleD.position).magnitude + (mainD.position - coudeD.position).magnitude) * brasCommercant;
                return epauleD.position + Vector3.ClampMagnitude(DansLaPaume(pileJoueur.Count) + Vector3.up * 0.05f - VersJoueur.normalized * 0.1f - epauleD.position, bras);
            }
        }

        Transform yeux;
        Vector3 Yeux
        {
            get
            {
                if (!yeux) { var c = joueur.GetComponentInChildren<Camera>(); if (c) yeux = c.transform; }
                return yeux ? yeux.position : joueur.transform.position + Vector3.up * 1.65f;
            }
        }

        Vector3 VersPnj => -VersJoueur.normalized;
        Vector3 DroiteJoueur => Vector3.Cross(Vector3.up, VersPnj) * (corpsJoueur.MainLibreGauche ? -1f : 1f);

        // Le sens de ses doigts : vers le PNJ, un peu vers l'intérieur (dans le prolongement de l'avant-bras).
        Vector3 Doigts => (VersPnj - DroiteJoueur * 0.3f).normalized;

        // Le poignet du joueur : vers le PNJ, dans son champ de vision, jamais plus loin que `brasJoueur` de son bras (le coude reste plié) ; puis à sa poche.
        Vector3 PoignetJoueur
        {
            get
            {
                var tendu = Yeux + VersPnj * (mainDuJoueur.z - 0.09f) + DroiteJoueur * mainDuJoueur.x + Vector3.up * (mainDuJoueur.y - creux);
                if (corpsJoueur.BrasMainLibre(out var epaule, out float longueur)) tendu = epaule + Vector3.ClampMagnitude(tendu - epaule, longueur * brasJoueur);
                var poche = Yeux + joueur.transform.right * (corpsJoueur.MainLibreGauche ? -0.24f : 0.24f) + Vector3.down * 0.78f;
                return Vector3.Lerp(tendu, poche, versPoche);
            }
        }

        Vector3 DansLaPaume(int rang)
        {
            var main = corpsJoueur.MainLibre;
            return (main ? main.position : PoignetJoueur) + Doigts * 0.1f + Vector3.up * (0.03f + rang * (Taille.y + 0.002f));
        }

        // ───── Chaque image ─────

        void Update()
        {
            if (!enCours) return;
            if (Coupee) { Finir(); return; }
            creux = Mathf.MoveTowards(creux, 0f, Time.deltaTime * 0.15f);
            if (!tendre) return;
            corpsJoueur.MainDroiteSur = PoignetJoueur;
            corpsJoueur.PaumeVers = Vector3.Slerp(Vector3.up, -DroiteJoueur, versPoche);
            corpsJoueur.DoigtsSens = Vector3.Slerp(Doigts, Vector3.down, versPoche);
            MenuDialogue.Effacer();   // (le rectangle est devant la main)
        }

        void LateUpdate()
        {
            if (!enCours || !mainD || !corpsJoueur) return;
            var repere = Quaternion.LookRotation(Avant);
            GestePnj.PoserBras(epauleG, coudeG, mainG, cibleG, repere * new Vector3(-0.6f, -0.7f, -0.2f), poidsG);
            GestePnj.PoserBras(epauleD, coudeD, mainD, cibleD, repere * new Vector3(0.6f, -0.7f, -0.2f), poidsD);

            if (tendre && versPoche <= 0f && corpsJoueur.BrasMainLibre(out var e, out float l) && corpsJoueur.MainLibre)
                allongeJoueurVue = Mathf.Max(allongeJoueurVue, Vector3.Distance(e, corpsJoueur.MainLibre.position) / l);
            if (enMain)
                allongePnjVue = Mathf.Max(allongePnjVue, Vector3.Distance(epauleD.position, mainD.position) / (Vector3.Distance(epauleD.position, coudeD.position) + Vector3.Distance(coudeD.position, mainD.position)));

            for (int i = 0; i < pilePnj.Count; i++)
                pilePnj[i].SetPositionAndRotation(mainG.position + Avant * 0.08f + Droite * 0.03f + Vector3.up * (0.03f + i * (Taille.y + 0.002f)), repere * Quaternion.Euler(0f, 35f + i * 4f, 0f));
            if (enMain) enMain.SetPositionAndRotation(mainD.position + (mainD.position - coudeD.position).normalized * 0.1f, repere);
            if (enVol)
            {
                float t = Mathf.Clamp01((Time.time - debutVol) / dureeVol);
                var but = DansLaPaume(pileJoueur.Count);
                float ecart = Vector3.Distance(departVol, but);
                enVol.SetPositionAndRotation(Vector3.Lerp(departVol, but, t) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * ecart * 0.22f), Quaternion.LookRotation(Doigts));
                if (t >= 1f)
                {
                    pileJoueur.Add(enVol);
                    enVol = null;
                    creux = 0.025f;   // la main fléchit un peu sous la liasse
                    SonLiasse();
                }
            }
            if (!empochees)
                for (int i = 0; i < pileJoueur.Count; i++)
                    pileJoueur[i].SetPositionAndRotation(DansLaPaume(i), Quaternion.LookRotation(Doigts) * Quaternion.Euler(0f, (i % 3 - 1) * 7f, 0f));
        }

        // Au journal de l'essai : les bras tendus de combien, et où la main tombe à l'écran (0,0 : en bas à gauche ; 1,1 : en haut à droite).
        float allongeJoueurVue, allongePnjVue;

        void Mesurer(int combien)
        {
#if UNITY_EDITOR
            var camera = joueur.GetComponentInChildren<Camera>();
            Vector3 ecran = camera ? camera.WorldToViewportPoint(DansLaPaume(0)) : Vector3.zero;
            NegociationCommercant.Noter($"remise de {combien} liasses à {VersJoueur.magnitude:0.00} m : bras du joueur tendu à {allongeJoueurVue * 100f:0} %, bras de {name} à {allongePnjVue * 100f:0} %, main du joueur à l'écran ({ecran.x:0.00} ; {ecran.y:0.00})");
#endif
        }

        // ───── Une liasse : des billets verts, une bande de papier au milieu ─────

        static Material billets, bande;

        public static Transform Liasse()
        {
            var l = new GameObject("Liasse de billets").transform;
            Pave(l, Taille, ref billets, new Color(0.33f, 0.5f, 0.3f));
            Pave(l, new Vector3(Taille.x + 0.002f, Taille.y + 0.002f, 0.032f), ref bande, new Color(0.9f, 0.85f, 0.7f));
            return l;
        }

        static void Pave(Transform parent, Vector3 taille, ref Material materiau, Color couleur)
        {
            var o = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(o.GetComponent<Collider>());
            o.transform.SetParent(parent, false);
            o.transform.localScale = taille;
            var rendu = o.GetComponent<Renderer>();
            if (!materiau) materiau = new Material(rendu.sharedMaterial) { color = couleur };
            rendu.sharedMaterial = materiau;
        }

        // Le claquement sourd d'une liasse dans la paume (fabriqué).
        static SonInterface son;
        public static void SonLiasse()
        {
            if (son == null || !son.clip)
            {
                const int frequence = 44100;
                int n = frequence / 8;
                var donnees = new float[n];
                var hasard = new System.Random(3);
                float grave = 0f, doux = 0f;
                for (int i = 0; i < n; i++)
                {
                    float t = i / (float)frequence, bruit = (float)hasard.NextDouble() * 2f - 1f;
                    doux += (bruit - doux) * 0.35f;      // le papier
                    grave += (bruit - grave) * 0.04f;    // la paume
                    donnees[i] = Mathf.Clamp(doux * 0.8f * Mathf.Exp(-t * 55f) + grave * 2.2f * Mathf.Exp(-t * 38f), -1f, 1f) * Mathf.Clamp01(t / 0.001f);
                }
                var clip = AudioClip.Create("Liasse (fabriqué)", n, 1, frequence, false);
                clip.SetData(donnees, 0);
                son = new SonInterface { clip = clip, volume = 0.7f, variation = 0.08f };
            }
            son.Jouer();
        }
    }
}
