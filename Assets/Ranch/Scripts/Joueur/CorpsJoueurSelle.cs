using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // JOHN EN SELLE (2026-12-20, Benjamin : « il faudrait qu'on voie le corps du joueur… commence par l'étape 1 » : assis, le corps qui suit les allures ; ensuite les
    // rênes, puis le lasso et l'agitation, puis monter et descendre). Pose calculée après l'animation (comme PoseAssisePnj), pas de clip par allure :
    //  - le BASSIN est posé sur la selle (ou sur le dos, à cru) et bouge avec lui (Cheval.Dos, l'os spine_2) ;
    //  - le BUSTE se penche juste assez pour que la tête reste derrière la caméra : le cabrage, la glisse, le rodéo déplacent la caméra, il suit ; il se tourne
    //    vers le regard, jusqu'à `torsionEnSelle` ;
    //  - les JAMBES passent de chaque côté, au large du cheval et de la selle MESURÉS en montant (la peau, donc toutes les morphologies), et balancent un peu ;
    //  - les MAINS : la gauche sur le pommeau, la droite sur la cuisse ; un objet tenu (le lasso) est dans la main, comme à pied.
    // Journal : Logs/Tests/cavalier.txt. Rien à sauver : la pose se déduit du cheval monté.
    public partial class CorpsJoueur
    {
        [Header("En selle")]
        [Tooltip("Le bassin, par rapport au milieu de la selle sur le dos (m) : en hauteur, puis devant (négatif : plus en arrière).")]
        [SerializeField] Vector2 assiseEnSelle = new Vector2(0.17f, -0.06f);
        [Tooltip("À cru, le bassin est plus bas que sur la selle de tant (m).")]
        [SerializeField, Range(0f, 0.15f)] float plusBasACru = 0.07f;
        [Tooltip("Les cuisses vers l'avant (plus grand : genoux plus hauts et plus en avant).")]
        [SerializeField, Range(0.2f, 1.5f)] float cuissesDevant = 0.6f;
        [Tooltip("Les cuisses vers le bas.")]
        [SerializeField, Range(0.1f, 1.5f)] float cuissesBas = 0.6f;
        [Tooltip("Les mollets vers l'arrière (0 : tout droit vers le bas).")]
        [SerializeField, Range(-0.4f, 0.6f)] float molletsArriere = 0.15f;
        [Tooltip("Ce que les jambes laissent entre leur os et le cheval ou la selle (m). Plus petit : plus serrées.")]
        [SerializeField, Range(0f, 0.15f)] float margeJambes = 0.06f;
        [Tooltip("Le buste se tourne vers le regard de tant au plus (degrés).")]
        [SerializeField, Range(0f, 90f)] float torsionEnSelle = 60f;
        [Tooltip("Le balancement des mollets avec les allures (0 : aucun).")]
        [SerializeField, Range(0f, 3f)] float balancementJambes = 1f;

        Transform hanches, cuisseG, cuisseD, molletG, molletD, piedG, piedD, orteilsG, orteilsD;
        Quaternion rotationBuste = Quaternion.identity;
        float torsionSelle, hauteurLissee;

        // Assis, la montée finie.
        bool EnSelle => mains && mains.Monture && mains.Monture.EnSelle;

        // Les deux mains peuvent-elles travailler devant le regard ? En selle, pas quand il regarde derrière lui : le buste ne tourne pas jusque-là.
        public bool DeuxMainsDevant => !EnSelle || Mathf.Abs(Mathf.DeltaAngle(lacetCorps + torsionSelle, transform.eulerAngles.y)) < 30f;

        // L'animation de repos, à l'arrêt : la respiration reste, la pose se met par-dessus.
        void ReposEnSelle(float dt)
        {
            lacetCorps = mains.Monture.transform.eulerAngles.y;
            AnimerAuRepos();
            float voulue = Mathf.Clamp(Mathf.DeltaAngle(lacetCorps, transform.eulerAngles.y), -torsionEnSelle, torsionEnSelle);
            torsionSelle = Mathf.MoveTowards(torsionSelle, voulue, 300f * dt);
        }

        void AnimerAuRepos()
        {
            enVirage = false;
            etaitAuSol = true;
            enLAir = 0f;
            animator.SetFloat(Avant, 0f);
            animator.SetFloat(Cote, 0f);
            animator.SetBool(AccroupiP, false);
            animator.SetBool(AuSol, true);
            animator.SetFloat(EnLAir, 0f);
            animator.speed = 1f;
        }

        void PoserEnSelle()
        {
            var cheval = mains.Monture;
            corps.position -= avanceMainLibre;
            avanceMainLibre = Vector3.zero;
            avanceLissee = 0f;
            if (!TrouverJambes()) return;

            Transform dos = cheval.Dos;
            Vector3 centre = cheval.PlaceSelle;
            Vector3 avant = dos.forward, haut = dos.up, droite = dos.right;
            Quaternion repere = Quaternion.LookRotation(avant, haut);
            bool premiere = chevalMesure != cheval;
            if (premiere || selleMesuree != cheval.SelleSurLeDos) Mesurer(cheval, centre, droite, haut, avant);

            // ───── le bassin ─────
            corps.rotation = Quaternion.Euler(0f, dos.eulerAngles.y, 0f);
            hanches.rotation = repere * Quaternion.Inverse(corps.rotation) * hanches.rotation;
            float hauteur = assiseEnSelle.x - (cheval.EstSelle ? 0f : plusBasACru);
            hanches.position = centre + haut * hauteur + avant * assiseEnSelle.y;

            // ───── le buste : tourné vers le regard, puis penché pour que la tête soit derrière la caméra ─────
            float reste = 0f;
            foreach (var (os, part) in Colonne)
            {
                var t = animator.GetBoneTransform(os);
                if (!t) { reste += part; continue; }
                t.rotation = Quaternion.AngleAxis(torsionSelle * (part + reste), haut) * t.rotation;
                reste = 0f;
            }
            rotationBuste = Quaternion.AngleAxis(torsionSelle, haut) * repere;
            float penche = 0f;
            if (cameraJoueur && osTete && cameraJoueur.parent == transform)
            {
                float baisse = Mathf.Max(0f, Mathf.Sin(Mathf.DeltaAngle(0f, cameraJoueur.localEulerAngles.x) * Mathf.Deg2Rad));
                Vector3 voulue = cameraJoueur.position - transform.forward * (cameraDevantTete + 0.4f * avanceRegardBas * baisse);
                penche = Pencher(HumanBodyBones.Spine, voulue, 0.5f);
                penche += Pencher(HumanBodyBones.Chest, voulue, 1f);
                // la tête regarde où il regarde (son ombre, et les autres joueurs)
                float tourne = Mathf.Clamp(Mathf.DeltaAngle(lacetCorps + torsionSelle, transform.eulerAngles.y), -60f, 60f);
                osTete.rotation = Quaternion.AngleAxis(tourne, haut) * osTete.rotation;
            }

            // ───── les jambes ─────
            float dosHaut = centre.y - cheval.transform.position.y;
            hauteurLissee = premiere ? dosHaut : Mathf.Lerp(hauteurLissee, dosHaut, 1f - Mathf.Exp(-7f * Time.deltaTime));
            float balance = Mathf.Clamp((dosHaut - hauteurLissee) * 2.5f, -0.18f, 0.18f) * balancementJambes;
            Jambe(cuisseG, molletG, piedG, orteilsG, -1f, centre, droite, haut, avant, balance);
            Jambe(cuisseD, molletD, piedD, orteilsD, 1f, centre, droite, haut, avant, balance);

            // ───── les mains au repos, puis celles qui tiennent quelque chose ─────
            Vector3 pommeau = centre + haut * (cheval.EstSelle ? 0.23f : 0.13f) + avant * 0.2f - droite * 0.03f;
            Vector3 cuisse = Vector3.Lerp(cuisseD.position, molletD.position, 0.6f) + haut * 0.1f;
            Vector3 doigts = (avant - haut * 0.35f).normalized;
            PoserBras(brasGauche, pommeau - doigts * 0.07f, -1f, 1f);
            OrienterPaume(brasGauche[2], doigtGauche, pouceGauche, true, doigts + droite * 0.35f, -haut, 1f);
            PoserBras(brasDroit, cuisse - doigts * 0.07f, 1f, 1f - poidsDroit);
            OrienterPaume(brasDroit[2], doigtDroit, pouceDroit, false, doigts, (-haut - droite * 0.4f).normalized, 1f - poidsDroit);
            MainsSurObjet();
            AgiterLesMains();
            NoterCavalier(cheval, premiere, centre, droite, haut, penche);
        }

        // Tourne cet os pour amener la tête dans la direction de `voulue` (de « part » du chemin). Rend l'angle fait (degrés).
        float Pencher(HumanBodyBones os, Vector3 voulue, float part)
        {
            var t = animator.GetBoneTransform(os);
            if (!t) return 0f;
            var q = Quaternion.FromToRotation(osTete.position - t.position, voulue - t.position);
            q.ToAngleAxis(out float angle, out Vector3 axe);
            if (angle > 180f) angle -= 360f;
            if (Mathf.Abs(angle) < 0.01f) return 0f;
            angle = Mathf.Clamp(angle * part, -35f, 35f);
            t.rotation = Quaternion.AngleAxis(angle, axe) * t.rotation;
            return Mathf.Abs(angle);
        }

        bool TrouverJambes()
        {
            if (hanches) return cuisseG && cuisseD && molletG && molletD && piedG && piedD;
            Transform O(HumanBodyBones b) => animator.GetBoneTransform(b);
            hanches = O(HumanBodyBones.Hips);
            cuisseG = O(HumanBodyBones.LeftUpperLeg); cuisseD = O(HumanBodyBones.RightUpperLeg);
            molletG = O(HumanBodyBones.LeftLowerLeg); molletD = O(HumanBodyBones.RightLowerLeg);
            piedG = O(HumanBodyBones.LeftFoot); piedD = O(HumanBodyBones.RightFoot);
            orteilsG = O(HumanBodyBones.LeftToes); orteilsD = O(HumanBodyBones.RightToes);
            return hanches && cuisseG && cuisseD && molletG && molletD && piedG && piedD;
        }

        // Une jambe : la cuisse s'écarte juste assez pour que le genou passe au large, puis le mollet descend le long du flanc.
        void Jambe(Transform cuisse, Transform mollet, Transform pied, Transform orteils, float cote, Vector3 centre, Vector3 droite, Vector3 haut, Vector3 avant, float balance)
        {
            float lCuisse = (mollet.position - cuisse.position).magnitude, lMollet = (pied.position - mollet.position).magnitude;
            Vector3 dehors = droite * cote;
            float Cote(Vector3 p) => Vector3.Dot(p - centre, dehors);
            float Haut(Vector3 p) => Vector3.Dot(p - centre, haut);
            Vector3 hanche = cuisse.position, dCuisse = Vector3.zero, genou = hanche;
            for (float s = 0.2f; s <= 2.5f; s += 0.1f)
            {
                dCuisse = (dehors * s + avant * cuissesDevant - haut * cuissesBas).normalized;
                genou = hanche + dCuisse * lCuisse;
                if (Cote(genou) >= Largeur(Haut(genou)) + margeJambes) break;
            }
            Vector3 dMollet = -haut;
            for (float s = -0.35f; s <= 0.8f; s += 0.05f)
            {
                dMollet = (-haut + dehors * s - avant * (molletsArriere + balance)).normalized;
                Vector3 cheville = genou + dMollet * lMollet, milieu = genou + dMollet * (lMollet * 0.5f);
                if (Cote(cheville) >= Largeur(Haut(cheville)) + margeJambes && Cote(milieu) >= Largeur(Haut(milieu)) + margeJambes) break;
            }
            // le genou plie dans le plan de la jambe : son axe (la droite du corps, debout) est tourné avec elle
            Vector3 axeGenou = cuisse.InverseTransformDirection(droite);
            Viser(cuisse, mollet, dCuisse);
            Vector3 axe = Vector3.ProjectOnPlane(cuisse.TransformDirection(axeGenou), dCuisse), plan = Vector3.Cross(dCuisse, dMollet);
            if (axe.sqrMagnitude > 0.01f && plan.sqrMagnitude > 0.01f)
                cuisse.rotation = Quaternion.AngleAxis(0.8f * Vector3.SignedAngle(axe, plan, dCuisse), dCuisse) * cuisse.rotation;
            Viser(mollet, pied, dMollet);
            if (orteils) Viser(pied, orteils, avant + dehors * 0.25f - haut * 0.1f);
        }

        static void Viser(Transform os, Transform enfant, Vector3 direction)
        {
            Vector3 actuelle = enfant.position - os.position;
            if (actuelle.sqrMagnitude < 1e-6f || direction.sqrMagnitude < 1e-6f) return;
            os.rotation = Quaternion.FromToRotation(actuelle, direction) * os.rotation;
        }

        // ───── la demi-largeur du cheval et de sa selle, par tranches de 5 cm de haut (mesurée en montant, ou quand la selle change) ─────
        const int Tranches = 24;
        const float HautTranches = 0.2f, PasTranche = 0.05f;   // de +0,2 m à −1 m autour du milieu de la selle
        readonly float[] largeurs = new float[Tranches];
        Cheval chevalMesure;
        Selle selleMesuree;
        static readonly List<Vector3> sommetsCheval = new List<Vector3>();

        float Largeur(float hauteur)
        {
            int i = Mathf.FloorToInt((HautTranches - hauteur) / PasTranche);
            return i < 0 || i >= Tranches ? 0f : largeurs[i];
        }

        void Mesurer(Cheval cheval, Vector3 centre, Vector3 droite, Vector3 haut, Vector3 avant)
        {
            chevalMesure = cheval;
            selleMesuree = cheval.SelleSurLeDos;
            System.Array.Clear(largeurs, 0, Tranches);
            void Compter(float cote, float h)
            {
                int i = Mathf.FloorToInt((HautTranches - h) / PasTranche);
                if (i >= 0 && i < Tranches) largeurs[i] = Mathf.Max(largeurs[i], Mathf.Abs(cote));
            }
            // la peau du tronc, là où passent les jambes
            foreach (var peau in cheval.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (!peau.enabled) continue;
                PeauAnimee.Sommets(peau, sommetsCheval, null, os => os.name.StartsWith("spine") || os.name == "pelvis");
                foreach (var p in sommetsCheval)
                {
                    Vector3 v = p - centre;
                    float z = Vector3.Dot(v, avant);
                    if (z > -0.3f && z < 0.4f) Compter(Vector3.Dot(v, droite), Vector3.Dot(v, haut));
                }
            }
            bool vide = true;
            foreach (float l in largeurs) if (l > 0.05f) vide = false;
            if (vide) for (int i = 4; i < Tranches - 4; i++) largeurs[i] = 0.3f;   // (peau illisible : un cheval moyen)
            // la selle : les huit coins de chaque pièce
            if (selleMesuree)
                foreach (var r in selleMesuree.GetComponentsInChildren<MeshFilter>())
                {
                    if (!r.sharedMesh || !r.TryGetComponent<MeshRenderer>(out var rendu) || !rendu.enabled) continue;
                    Bounds b = r.sharedMesh.bounds;
                    float bas = float.MaxValue, dessus = float.MinValue, large = 0f;
                    for (int i = 0; i < 8; i++)
                    {
                        Vector3 v = r.transform.TransformPoint(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1))) - centre;
                        float h = Vector3.Dot(v, haut);
                        bas = Mathf.Min(bas, h);
                        dessus = Mathf.Max(dessus, h);
                        large = Mathf.Max(large, Mathf.Abs(Vector3.Dot(v, droite)));
                    }
                    for (float h = bas; h < dessus; h += PasTranche * 0.5f) Compter(large, h);
                }
        }

        // ───── le journal (une ligne en montant, puis toutes les 2 s) ─────
        float prochaineNoteCavalier;
        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        void NoterCavalier(Cheval cheval, bool premiere, Vector3 centre, Vector3 droite, Vector3 haut, float penche)
        {
            if (!premiere && Time.time < prochaineNoteCavalier) return;
            prochaineNoteCavalier = Time.time + 2f;
            string Point(Transform t) => $"({Vector3.Dot(t.position - centre, droite):0.00} ; {Vector3.Dot(t.position - centre, haut):0.00} ; {Vector3.Dot(t.position - centre, cheval.Dos.forward):0.00})";
            string texte = "";
            if (premiere)
            {
                texte = $"\n[{Time.time:0.0}] ===== EN SELLE : {cheval.name}, {(cheval.EstSelle ? "sellé" : "à cru")} · côté ; haut ; devant, depuis le milieu de la selle (m)\n   demi-largeurs de +0,2 vers le bas (tous les 5 cm) :";
                foreach (float l in largeurs) texte += $" {l:0.00}";
                texte += $"\n   cuisse {(molletD.position - cuisseD.position).magnitude:0.00}, mollet {(piedD.position - molletD.position).magnitude:0.00}, bassin-tête {(osTete.position - hanches.position).magnitude:0.00}\n";
            }
            texte += $"[{Time.time:0.0}] {cheval.Vitesse:0.0} m/s · bassin {Point(hanches)} tête {Point(osTete)} caméra {Point(cameraJoueur)} · genou D {Point(molletD)} pied D {Point(piedD)} · " +
                     $"penché {penche:0}° tourné {torsionSelle:0}° · main G {Point(brasGauche[2])} D {Point(brasDroit[2])}\n";
            try
            {
                string dossier = System.IO.Path.Combine(Application.dataPath, "..", "Logs", "Tests");
                System.IO.Directory.CreateDirectory(dossier);
                System.IO.File.AppendAllText(System.IO.Path.Combine(dossier, "cavalier.txt"), texte);
            }
            catch (System.Exception) { }
        }
    }
}
