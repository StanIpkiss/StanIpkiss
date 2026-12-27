using UnityEngine;

namespace Ranch
{
    // JOHN AU VOLANT, LE BRAS DEHORS (2026-12-27, TirParLaVitre). Au volant, son corps reste caché ; il se montre seulement le temps de tirer par la fenêtre.
    // Comme en selle, la pose est calculée après l'animation : la tête derrière la caméra, le bassin dessous, le buste tourné vers ce qu'il vise, la main droite
    // au volant, la gauche qui tient le pistolet dehors. Dessinée d'abord avec les vrais modèles pour tous les regards (PoseFenetre).
    public partial class CorpsJoueur
    {
        static readonly Vector3 AuDessusDuSiege = new Vector3(-0.3675f, 1.79f, -0.05f), MainAuVolant = new Vector3(-0.19f, 1.35f, 0.5f);   // m, repère du véhicule
        TirParLaVitre vitre;

        bool TireAuVolant
        {
            get
            {
                if (!mains || !mains.Vehicule) return false;
                if (!vitre) vitre = GetComponent<TirParLaVitre>();
                return vitre && vitre.Visible;
            }
        }

        void ReposAuVolant()
        {
            lacetCorps = mains.Vehicule.transform.eulerAngles.y;
            AnimerAuRepos();
        }

        void PoserAuVolant()
        {
            corps.position -= avanceMainLibre;
            avanceMainLibre = Vector3.zero;
            avanceLissee = 0f;
            if (!TrouverJambes() || !cameraJoueur || !osTete) return;
            var v = mains.Vehicule;
            Vector3 avant = v.transform.forward, droite = v.transform.right, haut = Vector3.up;

            // ───── la tête derrière la caméra, le bassin dessous : il se penche de 30° au plus, le reste vient des hanches ─────
            corps.rotation = Quaternion.Euler(0f, v.transform.eulerAngles.y, 0f);
            Vector3 tete = cameraJoueur.position - transform.forward * cameraDevantTete - haut * 0.087f;
            Vector3 penche = Vector3.ProjectOnPlane(tete - v.DansLaCabine(AuDessusDuSiege), haut);
            float angle = Mathf.Min(30f * Mathf.Deg2Rad, penche.magnitude * 1.2f);
            Vector3 dos = haut * Mathf.Cos(angle) + penche.normalized * Mathf.Sin(angle);
            hanches.position = tete - dos * (osTete.position - hanches.position).magnitude;
            Pencher(HumanBodyBones.Spine, tete, 1f);
            float reste = 0f;
            foreach (var (os, part) in Colonne)
            {
                var t = animator.GetBoneTransform(os);
                if (!t) { reste += part; continue; }
                t.rotation = Quaternion.AngleAxis(vitre.Buste * (part + reste), haut) * t.rotation;
                reste = 0f;
            }
            Pencher(HumanBodyBones.Spine, tete, 1f);
            // (son ombre regarde où il regarde)
            float tourne = Mathf.Clamp(Mathf.DeltaAngle(lacetCorps + vitre.Buste, transform.eulerAngles.y), -70f, 70f);
            osTete.rotation = Quaternion.AngleAxis(tourne, haut) * osTete.rotation;

            // ───── les jambes sous le volant ─────
            JambeAssise(cuisseG, molletG, piedG, orteilsG, avant - haut * 0.1f - droite * 0.12f, avant, haut);
            JambeAssise(cuisseD, molletD, piedD, orteilsD, avant - haut * 0.1f + droite * 0.12f, avant, haut);

            // ───── la main droite au volant, la gauche dehors avec l'arme ─────
            PoserBras(brasDroit, v.DansLaCabine(MainAuVolant), 1f, 1f, droite * 0.6f - haut - avant * 0.2f);
            OrienterPaume(brasDroit[2], doigtDroit, pouceDroit, false, avant - droite * 0.4f + haut * 0.2f, -haut - droite * 0.3f, 1f);
            if (brasGauche[0] == null || brasGauche[1] == null || brasGauche[2] == null) return;
            float longueur = (brasGauche[1].position - brasGauche[0].position).magnitude + (brasGauche[2].position - brasGauche[1].position).magnitude;
            vitre.PlacerArme(brasGauche[0].position, longueur * 0.985f);
            var arme = vitre.Arme;
            // le coude vers le bas, dehors et en arrière de ce qu'il vise : il ne rentre pas dans la portière
            PoserBras(brasGauche, arme.transform.TransformPoint(arme.PoignetGaucheSeul), -1f, 1f, haut * -0.55f - arme.transform.forward * 0.6f - droite * 0.5f);
            OrienterMain(brasGauche[2], doigtGauche, pouceGauche, arme.transform.TransformPoint(arme.DoigtsGaucheSeul), 1f, haut * 0.2f - arme.transform.forward);
            FermerLaMainGauche();
        }

        // Les doigts se referment sur la crosse (degrés, de la paume vers le bout) ; l'index reste vers la détente.
        static readonly float[] PliIndex = { 15f, 45f, 25f }, PliDoigts = { 60f, 75f, 35f };
        static readonly HumanBodyBones[] DoigtsGauches =
        {
            HumanBodyBones.LeftIndexProximal, HumanBodyBones.LeftIndexIntermediate, HumanBodyBones.LeftIndexDistal,
            HumanBodyBones.LeftMiddleProximal, HumanBodyBones.LeftMiddleIntermediate, HumanBodyBones.LeftMiddleDistal,
            HumanBodyBones.LeftRingProximal, HumanBodyBones.LeftRingIntermediate, HumanBodyBones.LeftRingDistal,
            HumanBodyBones.LeftLittleProximal, HumanBodyBones.LeftLittleIntermediate, HumanBodyBones.LeftLittleDistal,
        };

        void FermerLaMainGauche()
        {
            var main = brasGauche[2];
            if (!doigtGauche || !pouceGauche) return;
            Vector3 doigts = doigtGauche.position - main.position, paume = -Vector3.Cross(doigts, pouceGauche.position - main.position);
            Vector3 axe = Vector3.Cross(doigts, paume);
            if (axe.sqrMagnitude < 1e-10f) return;
            axe.Normalize();
            for (int i = 0; i < DoigtsGauches.Length; i++)
            {
                var os = animator.GetBoneTransform(DoigtsGauches[i]);
                if (os) os.rotation = Quaternion.AngleAxis((i < 3 ? PliIndex : PliDoigts)[i % 3], axe) * os.rotation;
            }
        }

        void JambeAssise(Transform cuisse, Transform mollet, Transform pied, Transform orteils, Vector3 versGenou, Vector3 avant, Vector3 haut)
        {
            Viser(cuisse, mollet, versGenou);
            Viser(mollet, pied, avant * 0.3f - haut);
            if (orteils) Viser(pied, orteils, avant - haut * 0.15f);
        }
    }
}
