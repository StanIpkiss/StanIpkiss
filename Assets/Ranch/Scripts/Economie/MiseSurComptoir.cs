using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // LES LIASSES DE LA MISE (2026-12-22 ; ProblemeMise, MenuMise), de la main du joueur à la poche du commerçant. Les gestes sont calculés comme ceux de
    // RemiseArgent (main du joueur : CorpsJoueur.MainDroiteSur ; bras du PNJ : GestePnj.PoserBras).
    //  1. Il les MONTRE, dans sa main ouverte devant lui ; une autre somme : la main va à sa poche et revient avec.
    //  2. Il les POSE : la main se retourne, paume vers le comptoir, les liasses dessous (Benjamin : « la paume, elle est retournée vers soi »).
    //  3. Le commerçant s'approche, les RAMASSE et les empoche (Benjamin : « une fois que l'argent est posé, il faudrait qu'il la récupère »). Il n'est pas à
    //     son comptoir : il les prend directement dans la main du joueur.
    //  4. Gagné, il les remet sur son comptoir et le joueur les reprend ([E] en les regardant). Perdu, il les garde.
    // Un geste coupé (il s'éloigne, monte en voiture, pas de main libre) finit tout de suite : l'argent n'est jamais compté deux fois.
    [DefaultExecutionOrder(210)]   // après les mains du joueur (CorpsJoueur, 200)
    public class MiseSurComptoir : MonoBehaviour, IInteractif
    {
        public const float BrasDuCommercant = 1.4f;   // plus loin de son comptoir (m), il n'y touche pas
        const int DollarsParLiasse = 500, LiassesMax = 8;
        const float Portee = 3f;                      // plus loin (m), le geste du joueur s'arrête
        const float TempsPoche = 0.22f, TempsMain = 0.45f, Epaisseur = 0.021f;
        const float PresDeLArgent = 0.72f;            // le commerçant s'approche jusque-là pour ramasser (m)
        // La paume du joueur (degrés) : 0 vers le ciel, 90 vers l'intérieur (la main sur la tranche), 180 vers le sol.
        const float PaumeEnPosant = 180f, PaumeEnPoche = 90f;

        ProblemeMise mise;
        BoxCollider prise;
        readonly List<Transform> liasses = new List<Transform>();
        enum Lieu { MainJoueur, Comptoir, MainLui, PocheLui }
        Lieu ou = Lieu.MainJoueur;

        CorpsJoueur corps;
        Mains mains;
        // La main du joueur : ce qu'elle montre (nombre de liasses voulu), et sa place entre devant lui (0) et sa poche (1).
        bool montre, geste;
        int voulues;
        float versPoche = 1f, paume;
        Vector3? poignet;
        bool debout;   // le commerçant n'est pas à son comptoir : la distance au comptoir ne compte pas tant qu'on se donne l'argent

        Transform lui, epaule, coude, main, hanches, doigtLui, pouceLui;
        Vector3 cibleLui;
        float poidsLui;

        // Le geste est fini : le commerçant a l'argent.
        public bool Prise { get; private set; }

        public static MiseSurComptoir Creer(ProblemeMise mise, Vector3 position, Quaternion rotation, Mains mains)
        {
            var o = new GameObject("Mise sur le comptoir");
            o.transform.SetPositionAndRotation(position, rotation);
            var m = o.AddComponent<MiseSurComptoir>();
            m.mise = mise;
            m.mains = mains;
            m.corps = mains && mains.Joueur ? mains.Joueur.GetComponentInChildren<CorpsJoueur>() : null;
            m.montre = true;
            m.debout = !mise.AuComptoir;
            // (plus grand que les liasses : facile à viser ; seulement quand elles sont de nouveau au joueur)
            m.prise = o.AddComponent<BoxCollider>();
            m.prise.size = new Vector3(0.3f, 0.18f, 0.3f);
            m.prise.center = Vector3.up * 0.09f;
            m.prise.enabled = false;
            return m;
        }

        // ───── Les places ─────

        // Sur le comptoir : une pile, chaque liasse un peu de travers.
        Vector3 Place(int i) => transform.position + Vector3.up * (0.01f + i * Epaisseur);
        Quaternion Sens(int i) => transform.rotation * Quaternion.Euler(0f, (i % 3 - 1) * 7f, 0f);

        Transform Yeux => mains.CameraJoueur;
        Transform Corps => mains.Joueur.transform;
        float Cote => corps.MainLibreGauche ? -1f : 1f;
        Vector3 Devant => Corps.forward;
        Vector3 Poche => Yeux.position + Corps.right * (0.24f * Cote) + Vector3.down * 0.78f;
        // devant lui, un peu sous son regard, le coude plié
        Vector3 Presentee
        {
            get
            {
                var p = Yeux.position + Devant * 0.44f + Corps.right * (0.1f * Cote) + Vector3.down * 0.22f;
                if (corps.BrasMainLibre(out var e, out float longueur)) p = e + Vector3.ClampMagnitude(p - e, longueur * 0.8f);
                return p;
            }
        }
        Vector3 VersPile => Vector3.ProjectOnPlane(transform.position - Corps.position, Vector3.up);
        // Le poignet quand sa main, paume en bas, est sur la pile.
        Vector3 SurLaPile => transform.position - VersPile.normalized * 0.11f + Vector3.up * (0.04f + liasses.Count * Epaisseur);

        // Où regarde sa paume, et ses doigts (vers le bas en allant à la poche).
        Vector3 SensPaume => (Vector3.up * Mathf.Cos(paume * Mathf.Deg2Rad) - Corps.right * (Cote * Mathf.Sin(paume * Mathf.Deg2Rad))).normalized;
        float doigtsBas;
        Vector3 SensDoigts => Vector3.Slerp((Devant - Corps.right * (0.15f * Cote)).normalized, (Vector3.down + Devant * 0.2f).normalized, doigtsBas);

        bool PeutContinuer => mains && mains.Joueur && corps && !mains.Vehicule && (!mains.MiniJeuEnCours || MenuMise.Affiche) && corps.MainLibre && corps.MainLibreDisponible && (debout || VersPile.magnitude < Portee);

        static float Douceur(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }

        // Pendant « duree » secondes : « pas » reçoit l'avancement adouci (0 à 1).
        static IEnumerator Durant(float duree, System.Action<float> pas, System.Func<bool> continuer)
        {
            for (float t = 0f; t < 1f && continuer(); t += Time.deltaTime / duree) { pas(Douceur(t)); yield return null; }
            if (continuer()) pas(1f);
        }

        // ───── 1. Il montre son argent ─────

        public void MontrerSomme(int dollars) => voulues = Mathf.Clamp(Mathf.RoundToInt(dollars / (float)DollarsParLiasse), 1, LiassesMax);

        // Il s'en va sans rien poser : l'argent retourne dans sa poche.
        public void Ranger()
        {
            if (!montre) return;
            voulues = 0;
            StartCoroutine(PuisDisparaitre());
        }

        IEnumerator PuisDisparaitre()
        {
            for (float fin = Time.time + 1f; liasses.Count > 0 && PeutContinuer && Time.time < fin; ) yield return null;
            Destroy(gameObject);
        }

        void Remplir(int combien)
        {
            while (liasses.Count > combien)
            {
                Destroy(liasses[liasses.Count - 1].gameObject);
                liasses.RemoveAt(liasses.Count - 1);
            }
            while (liasses.Count < combien) liasses.Add(RemiseArgent.Liasse());
        }

        // ───── 2 et 3. Il les pose, le commerçant les prend ─────

        public void Poser(Transform commercant)
        {
            montre = false;
            StopAllCoroutines();
            // (la main n'a pas fini d'aller les chercher, ou elle est prise : le compte y est quand même)
            Remplir(voulues);
            StartCoroutine(Donner(commercant));
        }

        // Partie rechargée (ProblemeMise) : l'argent est déjà dans la poche du commerçant.
        public void DansSaPoche(Transform commercant, int dollars)
        {
            MontrerSomme(dollars);
            montre = debout = false;
            Remplir(voulues);
            TrouverSonBras(commercant);
            Empocher();
            Prise = true;
        }

        IEnumerator Donner(Transform commercant)
        {
            bool bras = TrouverSonBras(commercant);
            if (debout)
            {
                // debout : sa main vient prendre les liasses dans celle du joueur
                geste = PeutContinuer;
                if (geste && bras)
                {
                    yield return Durant(TempsMain, t => { poignet = Presentee; paume = 0f; cibleLui = Atteint(liasses[0].position + Vector3.up * 0.05f); poidsLui = t; }, () => PeutContinuer);
                    yield return DansSaMain(() => { if (PeutContinuer) poignet = Presentee; });
                }
                debout = false;
                StartCoroutine(MainALaPoche());
            }
            else
            {
                if (PeutContinuer)
                {
                    geste = true;
                    Vector3 depart = poignet ?? Presentee;
                    float dePaume = paume, deDoigts = doigtsBas;
                    // la main se retourne en allant au comptoir : l'argent est sous la paume
                    yield return Durant(TempsMain, t => { poignet = Vector3.Lerp(depart, SurLaPile, t) + Vector3.up * (0.08f * Mathf.Sin(t * Mathf.PI)); paume = Mathf.Lerp(dePaume, PaumeEnPosant, t * 1.3f); doigtsBas = Mathf.Lerp(deDoigts, 0f, t); }, () => PeutContinuer);
                    // (le bras arrive en douceur : on attend qu'il y soit)
                    yield return Durant(0.2f, t => poignet = SurLaPile, () => PeutContinuer);
                }
                yield return SurLeComptoir();
                RemiseArgent.SonLiasse();
                yield return Durant(0.12f, t => { if (geste && PeutContinuer) poignet = SurLaPile; }, () => true);
                StartCoroutine(MainALaPoche());
                yield return new WaitForSeconds(0.2f);
                if (bras) yield return IlRamasse();
            }
            Empocher();
            Prise = true;
            yield return Relever();
        }

        // La main du joueur, vide, redescend.
        IEnumerator MainALaPoche()
        {
            if (geste && PeutContinuer && poignet.HasValue)
            {
                Vector3 depart = poignet.Value;
                float dePaume = paume;
                yield return Durant(0.4f, t => { poignet = Vector3.Lerp(depart, Poche, t); paume = Mathf.Lerp(dePaume, PaumeEnPoche, t); doigtsBas = t; }, () => PeutContinuer);
            }
            geste = false;
            poignet = null;
        }

        IEnumerator SurLeComptoir()
        {
            // (dans la main, la première est contre la paume : c'est celle du dessus)
            if (ou == Lieu.MainJoueur && paume > 90f) liasses.Reverse();
            ou = Lieu.Comptoir;
            var de = new List<Pose>();
            foreach (var l in liasses) { l.gameObject.SetActive(true); de.Add(new Pose(l.position, l.rotation)); }
            yield return Durant(0.1f, t => { for (int i = 0; i < liasses.Count; i++) liasses[i].SetPositionAndRotation(Vector3.Lerp(de[i].position, Place(i), t), Quaternion.Slerp(de[i].rotation, Sens(i), t)); }, () => true);
        }

        // ───── Le bras du commerçant ─────

        bool TrouverSonBras(Transform pnj)
        {
            lui = pnj;
            var animator = pnj ? pnj.GetComponentInChildren<Animator>() : null;
            if (!animator || !animator.isHuman) return false;
            epaule = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            coude = animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
            main = animator.GetBoneTransform(HumanBodyBones.RightHand);
            hanches = animator.GetBoneTransform(HumanBodyBones.Hips);
            doigtLui = animator.GetBoneTransform(HumanBodyBones.RightMiddleProximal);
            pouceLui = animator.GetBoneTransform(HumanBodyBones.RightThumbProximal);
            return epaule && coude && main && hanches;
        }

        Vector3 VersLui => Vector3.ProjectOnPlane(transform.position - lui.position, Vector3.up);
        Vector3 PaumeLui => main.position + Vector3.ProjectOnPlane(main.position - epaule.position, Vector3.up).normalized * 0.1f + Vector3.down * 0.03f;
        Vector3 SaPoche => hanches.position + Vector3.Cross(Vector3.up, VersLui.normalized) * 0.22f;

        // Le point le plus proche que son poignet peut toucher À CETTE HAUTEUR (sinon son bras tendu s'arrête en l'air, au-dessus du comptoir).
        Vector3 Atteint(Vector3 point)
        {
            float bras = ((coude.position - epaule.position).magnitude + (main.position - coude.position).magnitude) * 0.96f;
            float h = point.y - epaule.position.y;
            Vector3 plat = Vector3.ProjectOnPlane(point - epaule.position, Vector3.up);
            float loin = Mathf.Sqrt(Mathf.Max(0.01f, bras * bras - h * h));
            var p = epaule.position + plat.normalized * Mathf.Min(Mathf.Max(0.05f, plat.magnitude - 0.1f), loin);
            p.y = point.y;
            return p;
        }

        // Il fait un pas vers le comptoir, tire la pile à lui et l'emporte à sa poche.
        IEnumerator IlRamasse()
        {
            yield return SApprocher();
            Vector3 Dessus() => Atteint(transform.position + Vector3.up * (0.05f + liasses.Count * Epaisseur));
            yield return Durant(0.4f, t => { cibleLui = Dessus(); poidsLui = t; }, () => lui);
            yield return DansSaMain(() => cibleLui = Dessus());
        }

        CorpsPnj corpsLui;
        Vector3 departLui, faceLui;
        bool avance;

        IEnumerator SApprocher()
        {
            corpsLui = CorpsPnj.De(lui);
            float loin = VersLui.magnitude;
            if (!corpsLui || loin <= PresDeLArgent + 0.05f) yield break;
            departLui = lui.position;
            faceLui = corpsLui.Avant;
            avance = true;
            corpsLui.AvanceEnParlant = true;
            corpsLui.AllerA(lui.position + VersLui.normalized * (loin - PresDeLArgent), VersLui);
            yield return null;
            for (float fin = Time.time + 1.2f; !corpsLui.Arrive && Time.time < fin; ) yield return null;
        }

        // Les liasses glissent jusque dans sa main, puis la suivent jusqu'à sa poche.
        IEnumerator DansSaMain(System.Action tenir)
        {
            var de = new List<Vector3>();
            foreach (var l in liasses) de.Add(l.position);
            ou = Lieu.Comptoir;   // (elles ne suivent plus la main du joueur)
            yield return Durant(0.25f, t => { tenir(); for (int i = 0; i < liasses.Count; i++) liasses[i].position = Vector3.Lerp(de[i], PaumeLui + Vector3.down * ((liasses.Count - 1 - i) * Epaisseur), t); }, () => lui);
            ou = Lieu.MainLui;
            RemiseArgent.SonLiasse();
            Vector3 depart = cibleLui;
            yield return Durant(0.5f, t => { cibleLui = Vector3.Lerp(depart, SaPoche, t); poidsLui = 1f; }, () => lui);
        }

        void Empocher()
        {
            ou = Lieu.PocheLui;
            foreach (var l in liasses) l.gameObject.SetActive(false);
        }

        // Son bras revient, il retourne à sa place.
        IEnumerator Relever()
        {
            float de = poidsLui;
            if (avance && corpsLui)
            {
                corpsLui.AvanceEnParlant = false;
                corpsLui.AllerA(departLui, faceLui);
            }
            avance = false;
            yield return Durant(0.35f, t => poidsLui = de * (1f - t), () => lui);
            poidsLui = 0f;
        }

        // ───── 4. Gagné : il les remet sur le comptoir, le joueur les reprend ─────

        public void RendreAuJoueur()
        {
            StopAllCoroutines();
            geste = false;
            poignet = null;
            Empocher();
            StartCoroutine(IlRend());
        }

        IEnumerator IlRend()
        {
            // (il finit de payer les bêtes, et il est à son comptoir)
            var remise = mise ? mise.GetComponent<RemiseArgent>() : null;
            yield return null;
            while ((remise && remise.EnCours) || (lui && VersLui.magnitude > BrasDuCommercant)) yield return null;
            if (lui && main)
            {
                yield return SApprocher();
                yield return Durant(0.3f, t => { cibleLui = SaPoche; poidsLui = t; }, () => lui);
                ou = Lieu.MainLui;
                foreach (var l in liasses) l.gameObject.SetActive(true);
                yield return Durant(0.5f, t => { cibleLui = Vector3.Lerp(SaPoche, Atteint(transform.position + Vector3.up * (0.05f + liasses.Count * Epaisseur)), t); poidsLui = 1f; }, () => lui);
            }
            // il les pousse vers le joueur
            yield return SurLeComptoir();
            RemiseArgent.SonLiasse();
            prise.enabled = true;
            yield return Relever();
        }

        public string Decrire(Mains m, out bool peutAgir)
        {
            peutAgir = prise.enabled && !geste;
            return peutAgir ? "Reprendre ta mise" : null;
        }

        public void Interagir(Mains m)
        {
            Decrire(m, out bool peutAgir);
            if (!peutAgir) return;
            prise.enabled = false;
            StartCoroutine(Reprendre());
        }

        IEnumerator Reprendre()
        {
            if (PeutContinuer)
            {
                geste = true;
                yield return Durant(TempsMain, t => { poignet = Vector3.Lerp(Poche, SurLaPile, t); paume = Mathf.Lerp(PaumeEnPoche, PaumeEnPosant, t); doigtsBas = 1f - t; }, () => PeutContinuer);
                yield return Durant(0.2f, t => poignet = SurLaPile, () => PeutContinuer);
                liasses.Reverse();
                ou = Lieu.MainJoueur;
                RemiseArgent.SonLiasse();
                yield return MainALaPoche();
            }
            if (mise) mise.Reprise();
            Destroy(gameObject);
        }

        // ───── Chaque image ─────

        void Update()
        {
            if (!PeutContinuer) return;
            if (montre)
            {
                bool changer = voulues != liasses.Count;
                versPoche = Mathf.MoveTowards(versPoche, changer ? 1f : 0f, Time.deltaTime / TempsPoche);
                if (changer && versPoche >= 1f)
                {
                    Remplir(voulues);
                    if (voulues > 0) RemiseArgent.SonLiasse();
                }
                float t = Douceur(versPoche);
                poignet = Vector3.Lerp(Presentee, Poche, t);
                paume = t * PaumeEnPoche;
                doigtsBas = t;
            }
            if ((!montre && !geste) || !poignet.HasValue) return;
            corps.MainDroiteSur = poignet.Value;
            corps.PaumeVers = SensPaume;
            corps.DoigtsSens = SensDoigts;
        }

        void LateUpdate()
        {
            if (lui && main && poidsLui > 0f)
            {
                GestePnj.PoserBras(epaule, coude, main, cibleLui, lui.rotation * new Vector3(0.6f, -0.7f, -0.2f), poidsLui);
                // sa paume aussi vers le comptoir
                CorpsJoueur.OrienterPaume(main, doigtLui, pouceLui, false, VersLui.normalized, Vector3.down, poidsLui);
            }
            if (ou == Lieu.MainJoueur && PeutContinuer)
            {
                // contre sa paume, de son côté
                Vector3 n = SensPaume, doigts = Vector3.ProjectOnPlane(SensDoigts, n).normalized;
                Vector3 p = corps.MainLibre.position + doigts * 0.11f + n * 0.03f;
                var sens = Quaternion.LookRotation(doigts, n);
                for (int i = 0; i < liasses.Count; i++) liasses[i].SetPositionAndRotation(p + n * (i * Epaisseur), sens * Quaternion.Euler(0f, (i % 3 - 1) * 7f, 0f));
            }
            else if (ou == Lieu.MainLui && lui && main)
                for (int i = 0; i < liasses.Count; i++) liasses[i].SetPositionAndRotation(PaumeLui + Vector3.down * ((liasses.Count - 1 - i) * Epaisseur), Quaternion.LookRotation(VersLui) * Quaternion.Euler(0f, (i % 3 - 1) * 7f, 0f));
        }

        void OnDestroy()
        {
            if (avance && corpsLui) corpsLui.AvanceEnParlant = false;
            foreach (var l in liasses) if (l) Destroy(l.gameObject);
        }
    }
}
