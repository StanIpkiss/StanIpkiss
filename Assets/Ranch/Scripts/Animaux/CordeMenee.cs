using UnityEngine;

namespace Ranch
{
    // La corde d'une bête qui suit le joueur (2026-12-18, Benjamin : « que ça passe par le lasso » ; « on ne sait plus qui suit ») : de son cou
    // à la main gauche du joueur, un peu détendue, dessinée tant qu'elle le suit (Bovin.MeneeParLeJoueur). Plusieurs bêtes : plusieurs
    // cordes, on voit d'un coup d'œil lesquelles sont avec lui. Ajoutée par Bovin.Prendre.
    public class CordeMenee : MonoBehaviour
    {
        const int Points = 14;
        Bovin bete;
        LineRenderer ligne;
        Transform main;
        Mains mainsVues;
        readonly Vector3[] points = new Vector3[Points];

        void Awake() => bete = GetComponent<Bovin>();

        void LateUpdate()
        {
            bool montrer = bete && bete.MeneeParLeJoueur && bete.Meneur && bete.Meneur.Joueur;
            if (!montrer)
            {
                if (ligne) ligne.enabled = false;
                return;
            }
            if (!ligne) Creer();
            var mains = bete.Meneur;
            if (mains != mainsVues)
            {
                mainsVues = mains;
                var corps = mains.Joueur.GetComponentInChildren<Animator>();
                main = corps && corps.isHuman ? corps.GetBoneTransform(HumanBodyBones.LeftHand) : null;
            }
            Vector3 depart = main && main.gameObject.activeInHierarchy ? main.position
                : mains.CameraJoueur ? mains.CameraJoueur.TransformPoint(new Vector3(-0.25f, -0.45f, 0.35f)) : mains.Joueur.transform.position + Vector3.up;
            Vector3 cou = Lasso.CouDeLaBete(bete);
            float longueur = (cou - depart).magnitude;
            // un peu détendue : elle pend d'autant plus qu'elle est courte (jamais sous le sol)
            float pend = Mathf.Lerp(0.45f, 0.12f, Mathf.InverseLerp(1.5f, 6f, longueur));
            if (mains.Joueur.Corde.Retient(bete)) pend *= 1f - mains.Joueur.Corde.Tension;
            for (int i = 0; i < Points; i++)
            {
                float t = i / (float)(Points - 1);
                Vector3 p = Vector3.Lerp(depart, cou, t) + Vector3.down * (pend * 4f * t * (1f - t));
                // (2026-12-19) sans terrain (scène d'essai), le sol est celui de ses pieds ; avant, la valeur de secours
                // (p.y + 1) remontait toute la corde d'un mètre : elle passait au-dessus de la tête du joueur
                float sol = TerrainJeu.Sol(p, bete.transform.position.y) + 0.03f;
                if (p.y < sol) p.y = sol;
                points[i] = p;
            }
            ligne.enabled = true;
            ligne.SetPositions(points);
        }

        void Creer()
        {
            var objet = new GameObject("Corde de la bête");
            objet.transform.SetParent(transform, false);
            ligne = objet.AddComponent<LineRenderer>();
            ligne.useWorldSpace = true;
            ligne.positionCount = Points;
            ligne.widthMultiplier = 0.022f;
            ligne.numCapVertices = 2;
            ligne.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Material materiau = null;
            foreach (var l in Lasso.Tous) if (l && l.MateriauCorde) { materiau = l.MateriauCorde; break; }
            if (materiau) ligne.sharedMaterial = materiau;
            else
            {
                ligne.sharedMaterial = MateriauxPartages.Trait();
                ligne.startColor = ligne.endColor = new Color(0.62f, 0.5f, 0.32f);
            }
        }
    }
}
