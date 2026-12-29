using System.Collections;
using UnityEngine;

namespace Ranch
{
    // UN SAPIN DU RANCH, à abattre (essai du 2026-12-29) : il tremble à chaque coup de hache, puis tombe du côté libre. Un grand laisse son tronc au sol (TroncRanch),
    // un petit ne laisse rien. Posé sur les vrais sapins (Prefabs/Exterieur/Arbres) par la scène d'essai.
    public class ArbreRanch : MonoBehaviour
    {
        [Tooltip("Un grand sapin : il donne un tronc.")]
        [SerializeField] bool grand = true;
        [Tooltip("Hauteur du sapin (m) : la place qu'il prend en tombant.")]
        [SerializeField, Min(1f)] float hauteur = 9f;

        public bool Grand => grand;
        public float Hauteur => hauteur;
        public bool Debout { get; private set; } = true;
        // L'homme qui l'abat.
        public Employe Bucheron { get; set; }

        int recus;
        float secousse;
        Vector3 axeSecousse, echelle;
        Quaternion repos;

        void Awake()
        {
            repos = transform.rotation;
            echelle = transform.localScale;
            enabled = false;   // (réveillé par un coup)
        }

        public void Coup(Vector3 depuis, MorceauForet morceau, int coupsQuIlFaut)
        {
            if (!Debout) return;
            recus++;
            Vector3 sens = transform.position - depuis;
            sens.y = 0f;
            axeSecousse = Vector3.Cross(Vector3.up, sens.normalized);
            secousse = 1f;
            enabled = true;
            if (recus >= coupsQuIlFaut) Tomber(morceau.SensDeChute(this, depuis), morceau, true);
        }

        void Update()
        {
            if (!Debout) { enabled = false; return; }
            secousse = Mathf.MoveTowards(secousse, 0f, Time.deltaTime * 2.2f);
            transform.rotation = Quaternion.AngleAxis(Mathf.Sin(secousse * 22f) * secousse * 1.6f, axeSecousse) * repos;
            if (secousse <= 0f) enabled = false;
        }

        // L'arbre plus bas qu'en vrai, le temps de poser quelque chose au PC (sinon il cache la place libre derrière lui).
        public void Aplatir(float part)
        {
            if (Debout) transform.localScale = new Vector3(echelle.x, echelle.y * Mathf.Lerp(1f, 0.22f, part), echelle.z);
        }

        public void Tomber(Vector3 sens, MorceauForet morceau, bool laisserLeTronc)
        {
            if (!Debout) return;
            Debout = false;
            transform.localScale = echelle;
            foreach (var c in GetComponentsInChildren<Collider>(true)) c.enabled = false;
            morceau.ArbreTombe(this);
            StartCoroutine(Chute(sens, laisserLeTronc));
        }

        // Tout de suite, sans rien montrer (une étape de l'essai).
        public void Enlever(MorceauForet morceau)
        {
            if (!Debout) return;
            Debout = false;
            morceau.ArbreTombe(this);
            gameObject.SetActive(false);
        }

        IEnumerator Chute(Vector3 sens, bool laisserLeTronc)
        {
            var foret = ForetRanch.Actuelle;
            Vector3 axe = Vector3.Cross(Vector3.up, sens);
            float duree = foret ? foret.Reglages.dureeChute : 1.5f;
            const float Couche = 87f;
            // il part lentement, puis de plus en plus vite
            for (float t = 0f; t < 1f; t += Time.deltaTime / duree)
            {
                transform.rotation = Quaternion.AngleAxis(Couche * t * t * t, axe) * repos;
                yield return null;
            }
            // un petit rebond au sol
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.35f)
            {
                transform.rotation = Quaternion.AngleAxis(Couche - Mathf.Sin(t * Mathf.PI) * 3.5f, axe) * repos;
                yield return null;
            }
            transform.rotation = Quaternion.AngleAxis(Couche, axe) * repos;
            if (foret && grand && laisserLeTronc) foret.NouveauTronc(transform.position, sens);
            // ses branches s'en vont : le tronc reste
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.6f)
            {
                float k = 1f - Mathf.SmoothStep(0f, 1f, t);
                transform.localScale = new Vector3(echelle.x * k, echelle.y * Mathf.Lerp(0.6f, 1f, k), echelle.z * k);
                yield return null;
            }
            gameObject.SetActive(false);
        }

#if UNITY_EDITOR
        public void Configurer(bool grandSapin, float hauteurSapin) { grand = grandSapin; hauteur = hauteurSapin; }
#endif
    }
}
