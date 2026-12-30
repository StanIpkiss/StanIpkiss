using UnityEngine;

namespace Ranch
{
    // ELLE MET BAS (2026-12-30, Docs/Croisement.md « La naissance ») : par-dessus l'animation, elle piétine et se balance, la queue levée sur le côté, regarde son
    // flanc ; puis elle se couche (Benjamin : « que la vache, elle se couche au sol ») ; quand elle pousse, le dos se creuse et les flancs se serrent ; puis elle regarde son veau. Commandé par Bovin (BovinNaissance), à chaque image.
    public partial class CorpsBovin
    {
        public struct Travail
        {
            public float agitation, queueLevee, pousse, regarde, ventre;   // de 0 à 1
            public bool couchee;
            public float cote;                                              // 1 : le veau et le joueur sont à sa droite ; −1 : à sa gauche
        }

        Travail travailVoulu, travail;
        int imageTravail = -10;
        bool flancsSerres;
        Vector3 ouvertureLocale;

        // Par où sort le veau (monde) ; elle suit son bassin.
        public Vector3 Ouverture => bassin ? bassin.TransformPoint(ouvertureLocale) : transform.TransformPoint(PlaceOuverture);
        static readonly Vector3 PlaceOuverture = new Vector3(0f, 1f, -0.93f);   // (mesurée sur la vache adulte, dans Blender)

        public void Travailler(Travail voulu)
        {
            imageTravail = Time.frameCount;
            travailVoulu = voulu;
            Coucher(voulu.couchee, Time.deltaTime);
        }

        void LierNaissance()
        {
            ouvertureLocale = bassin.InverseTransformPoint(transform.TransformPoint(PlaceOuverture));
            PreparerLeCoucher();
        }

        // ───── Se coucher, se relever : l'avant plie d'abord, puis l'arrière ; elle se relève par l'arrière ─────

        const float DureeCoucher = 2.6f, DureeSeRelever = 2.2f;
        float couchee;
        Transform[] pattesCouchees;
        Quaternion[] posesCouchees;
        // 1 : couchée ; 0 : debout.
        public float Couchee => couchee;

        void Coucher(bool oui, float dt) => couchee = Mathf.MoveTowards(couchee, oui ? 1f : 0f, dt / (oui ? DureeCoucher : DureeSeRelever));

        // Les pattes repliées, dans l'ordre avant, avant, arrière, arrière ; mises au point dans Blender (chaque os vise une direction).
        void PreparerLeCoucher()
        {
            pattesCouchees = new Transform[16];
            posesCouchees = new Quaternion[16];
            var avant = new Quaternion[16];
            var noms = new[] { "AV.L", "AV.R", "AR.L", "AR.R" };
            var vers = new[] { new Vector3(0.25f, -0.75f, -0.5f), new Vector3(0.1f, -0.25f, 1f), new Vector3(0f, 0.12f, -1f),
                               new Vector3(0.5f, -0.45f, 0.75f), new Vector3(0.15f, -0.45f, -1f), new Vector3(0.1f, -0.12f, 1f) };
            for (int i = 0; i < 4; i++)
            {
                int k = 0;
                foreach (var bout in new[] { "Haut_", "Milieu_", "Bas_", "Sabot_" }) pattesCouchees[i * 4 + k++] = Os(bout + noms[i]);
                float cote = Mathf.Sign(transform.InverseTransformPoint(pattesCouchees[i * 4].position).x);
                for (k = 0; k < 4; k++) avant[i * 4 + k] = pattesCouchees[i * 4 + k].localRotation;
                for (k = 0; k < 3; k++)
                {
                    Transform o = pattesCouchees[i * 4 + k];
                    Vector3 d = vers[(i / 2) * 3 + k];
                    d.x *= cote;
                    o.rotation = Quaternion.FromToRotation(pattesCouchees[i * 4 + k + 1].position - o.position, transform.TransformDirection(d)) * o.rotation;
                }
                if (i < 2) Tourner(pattesCouchees[i * 4 + 3], 60f, transform.right);
            }
            for (int i = 0; i < 16; i++)
            {
                posesCouchees[i] = pattesCouchees[i].localRotation;
                pattesCouchees[i].localRotation = avant[i];
            }
        }

        void PlierLesPattes()
        {
            float devant = Mathf.SmoothStep(0f, 1f, couchee / 0.6f), derriere = Mathf.SmoothStep(0f, 1f, (couchee - 0.32f) / 0.68f);
            for (int i = 0; i < 16; i++) pattesCouchees[i].localRotation = Quaternion.Slerp(pattesCouchees[i].localRotation, posesCouchees[i], i < 8 ? devant : derriere);
            // le corps descend jusqu'à ce que le plus bas touche, devant comme derrière (rayons mesurés sur le modèle)
            float Bas(int patte, int os, float rayon) => Mathf.Min(Haut(pattesCouchees[patte * 4 + os]), Haut(pattesCouchees[patte * 4 + 4 + os])) - rayon;
            float Haut(Transform o) => transform.InverseTransformPoint(o.position).y;
            float av = Mathf.Min(Bas(0, 3, Mathf.Lerp(0.139f, 0.067f, devant)), Bas(0, 2, 0.084f), Bas(0, 1, 0.126f), Haut(dos) - 0.58f);
            float ar = Mathf.Min(Bas(2, 3, Mathf.Lerp(0.132f, 0.044f, derriere)), Bas(2, 2, 0.086f), Bas(2, 1, 0.212f), Haut(bassin) - 0.58f);
            float part = Mathf.Clamp01(couchee * 8f);
            const float Arriere = -0.7f;
            var penche = Quaternion.Euler(Mathf.Atan2(av - ar, 1.06f) * Mathf.Rad2Deg * part, 0f, 0f);
            Vector3 ici = transform.InverseTransformPoint(osCorps.position);
            osCorps.position = transform.TransformPoint(penche * (ici + new Vector3(0f, -ar * part, -Arriere)) + new Vector3(0f, 0f, Arriere));
            osCorps.rotation = transform.rotation * penche * Quaternion.Inverse(transform.rotation) * osCorps.rotation;
            corpsEcrit = osCorps.localPosition;
            corpsDeplace = true;
        }

        // Après la lutte, avant les virages et les pattes.
        void MettreBas(float dt)
        {
            bool enTravail = Time.frameCount - imageTravail <= 1;
            var v = enTravail ? travailVoulu : new Travail { cote = travail.cote };
            if (!enTravail) Coucher(false, dt);   // (partie au lasso, ou son veau est né)
            if (couchee > 0f && osCorps) PlierLesPattes();
            travail.agitation = Mathf.MoveTowards(travail.agitation, v.agitation, 1.5f * dt);
            travail.queueLevee = Mathf.MoveTowards(travail.queueLevee, v.queueLevee, 1.2f * dt);
            travail.pousse = Mathf.Lerp(travail.pousse, v.pousse, 1f - Mathf.Exp(-12f * dt));
            travail.regarde = Mathf.MoveTowards(travail.regarde, v.regarde, 0.9f * dt);
            travail.ventre = Mathf.MoveTowards(travail.ventre, v.ventre, 0.5f * dt);
            travail.cote = Mathf.MoveTowards(travail.cote, v.cote, 3f * dt);
            SerrerLesFlancs();
            if (!osCorps || travail.agitation + travail.queueLevee + travail.pousse + travail.regarde < 0.005f) return;

            float t = Time.time, taille = hauteur * Mathf.Abs(transform.lossyScale.y);
            Vector3 droite = transform.right, haut = transform.up, devant = transform.forward;
            float surPied = 1f - couchee, balance = Mathf.Sin(t * 1.9f) * travail.agitation * surPied, regard = Mathf.SmoothStep(0f, 1f, travail.regarde) * travail.cote;
            osCorps.position += (droite * (0.022f * balance) - haut * (0.018f * travail.pousse * surPied)) * taille;
            Tourner(osCorps, 2.2f * balance, devant);
            corpsEcrit = osCorps.localPosition;
            corpsDeplace = true;

            Tourner(bassin, (5f * travail.queueLevee + 5f * travail.pousse) * (1f - 0.8f * couchee), droite);
            Tourner(dos, -2.5f * travail.pousse * couchee, droite);
            Tourner(cou, 7f * travail.pousse + 5f * travail.agitation * Mathf.Sin(t * 1.3f), droite);
            Tourner(osTete, -5f * travail.pousse, droite);
            Tourner(cou, 28f * regard, haut);
            Tourner(cou2, 34f * regard, haut);
            Tourner(osTete, 34f * regard, haut);

            float bat = travail.agitation * Mathf.Sin(t * 3.1f);
            if (queue) { Tourner(queue, 62f * travail.queueLevee, droite); Tourner(queue, 35f * travail.queueLevee * travail.cote, haut); }
            if (queue2) { Tourner(queue2, -25f * travail.queueLevee, droite); Tourner(queue2, 14f * bat, devant); }
            if (queue3) Tourner(queue3, 18f * travail.agitation * Mathf.Sin(t * 3.1f - 0.8f), devant);
        }

        // Elle ne tient pas en place : un sabot après l'autre, surtout derrière.
        Vector3 Pietiner(int i, float taille)
        {
            if (travail.agitation < 0.05f) return Vector3.zero;
            bool derriere = i >= 2;
            float u = Mathf.Repeat(Time.time / (derriere ? 1.9f : 4.3f) + (i % 2) * 0.5f, 1f) / (derriere ? 0.22f : 0.1f);
            return u >= 1f ? Vector3.zero : transform.up * (Mathf.Sin(u * Mathf.PI) * (derriere ? 0.07f : 0.045f) * travail.agitation * taille);
        }

        // Le ventre rond d'une vache pleine, les flancs qui se serrent quand elle pousse (les deux formes de FormeRace).
        void SerrerLesFlancs()
        {
            bool serre = travail.ventre > 0.002f || travail.pousse > 0.002f;
            if (formeGrosse < 0 || (!serre && !flancsSerres)) return;
            flancsSerres = serre;
            peau.SetBlendShapeWeight(formeGrosse, Mathf.Min(100f, 100f * Mathf.Max(0f, gras) + 40f * travail.ventre));
            peau.SetBlendShapeWeight(formeMaigre, Mathf.Min(100f, 100f * Mathf.Max(0f, -gras) + 55f * travail.pousse));
        }
    }
}
