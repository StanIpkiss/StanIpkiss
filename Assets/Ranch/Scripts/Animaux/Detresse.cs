using UnityEngine;

namespace Ranch
{
    // Ce que montre une bête qui perd de la santé faute d'eau ou de nourriture (Animal l'appelle à chaque perte) :
    // elle rougit un instant, chancelle la tête basse, et pousse un cri plaintif (meuglement ou caquètement, fabriqués
    // par SonsBetes). Sur le prefab de chaque bête ; s'il manque, Animal l'ajoute au lancement avec ces valeurs.
    public class Detresse : MonoBehaviour
    {
        public enum Cri { Auto, Meuglement, Caquetement }

        [Header("Flash")]
        [Tooltip("La couleur qu'elle prend un instant.")]
        [SerializeField] Color couleurFlash = new Color(1f, 0.08f, 0.04f);
        [Tooltip("Part de cette couleur au plus fort du flash (0 : rien, 1 : toute de cette couleur).")]
        [SerializeField, Range(0f, 1f)] float forceFlash = 0.75f;
        [Tooltip("Secondes du flash.")]
        [SerializeField, Min(0.05f)] float dureeFlash = 0.5f;

        [Header("Chancelle")]
        [Tooltip("Angle (degrés) dont elle penche de chaque côté, et vers l'avant (la tête basse).")]
        [SerializeField, Range(0f, 30f)] float angleChancelle = 10f;
        [Tooltip("Secondes pendant lesquelles elle tangue.")]
        [SerializeField, Min(0.1f)] float dureeChancelle = 1.2f;

        [Header("Cri")]
        [Tooltip("Auto : un meuglement pour un bœuf, un caquètement pour une poule.")]
        [SerializeField] Cri cri;
        [SerializeField, Range(0f, 1f)] float volumeCri = 0.8f;
        [Tooltip("Au-delà de cette distance (m), on ne l'entend plus.")]
        [SerializeField, Min(1f)] float distanceCri = 20f;

        static readonly int CouleurBase = Shader.PropertyToID("_BaseColor");
        static readonly int CouleurAncienne = Shader.PropertyToID("_Color");

        // Chaque matériau des rendus de la bête : sa couleur et la propriété qui la porte (prises au début du flash :
        // la robe d'un bœuf est posée sur son matériau au lancement).
        Renderer[] rendus;
        Color[][] couleurs;
        int[][] proprietes;
        MaterialPropertyBlock bloc;
        AudioSource source;
        float debut;
        bool enCours, penchee;

        public void Souffrir()
        {
            if (!enCours) PrendreCouleurs();
            debut = Time.time;
            enCours = true;
            Crier();
        }

        void PrendreCouleurs()
        {
            if (rendus != null && System.Array.Exists(rendus, r => !r)) rendus = null;   // (elle a grandi : un autre corps)
            if (rendus == null)
            {
                var tous = GetComponentsInChildren<Renderer>(true);
                var gardes = new System.Collections.Generic.List<Renderer>();
                foreach (var rendu in tous)
                    if (rendu is MeshRenderer || rendu is SkinnedMeshRenderer) gardes.Add(rendu);
                rendus = gardes.ToArray();
                couleurs = new Color[rendus.Length][];
                proprietes = new int[rendus.Length][];
                bloc = new MaterialPropertyBlock();
            }
            for (int i = 0; i < rendus.Length; i++)
            {
                var materiaux = rendus[i] ? rendus[i].sharedMaterials : new Material[0];
                couleurs[i] = new Color[materiaux.Length];
                proprietes[i] = new int[materiaux.Length];
                for (int j = 0; j < materiaux.Length; j++)
                {
                    var m = materiaux[j];
                    int propriete = !m ? -1 : m.HasProperty(CouleurBase) ? CouleurBase : m.HasProperty(CouleurAncienne) ? CouleurAncienne : -1;
                    proprietes[i][j] = propriete;
                    couleurs[i][j] = propriete >= 0 ? m.GetColor(propriete) : Color.white;
                }
            }
        }

        void Crier()
        {
            var clip = (cri == Cri.Auto ? (GetComponent<Poule>() ? Cri.Caquetement : Cri.Meuglement) : cri) == Cri.Caquetement
                ? SonsBetes.Caquetement : SonsBetes.Meuglement;
            if (!source)
            {
                source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 1f;
                source.rolloffMode = AudioRolloffMode.Linear;
                source.minDistance = 1f;
                source.dopplerLevel = 0f;
            }
            source.maxDistance = distanceCri;
            source.pitch = Random.Range(0.92f, 1.08f);
            source.PlayOneShot(clip, volumeCri);
        }

        void LateUpdate()
        {
            if (!enCours) return;
            float t = Time.time - debut;

            // Le flash : monte d'un coup, puis s'éteint.
            float flash = t < dureeFlash ? forceFlash * Mathf.Clamp01(t / 0.06f) * (1f - t / dureeFlash) : 0f;
            Colorer(flash);

            // Elle tangue deux fois de chaque côté, penchée en avant, puis se redresse (pas dans les bras ni dans
            // une remorque : seulement libre, sans parent).
            if (t < dureeChancelle && !transform.parent)
            {
                float u = t / dureeChancelle, enveloppe = Mathf.Sin(Mathf.PI * u);
                float roulis = angleChancelle * enveloppe * Mathf.Sin(u * Mathf.PI * 4f);
                float tangage = angleChancelle * 0.6f * enveloppe;
                transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f) * Quaternion.Euler(tangage, 0f, roulis);
                penchee = true;
            }
            else if (penchee)
            {
                transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
                penchee = false;
            }

            if (t >= dureeFlash && t >= dureeChancelle)
            {
                Colorer(0f);
                enCours = false;
            }
        }

        // 0 : ses couleurs à elle (aucune surcharge).
        void Colorer(float part)
        {
            for (int i = 0; i < rendus.Length; i++)
            {
                var rendu = rendus[i];
                if (!rendu) continue;
                for (int j = 0; j < proprietes[i].Length; j++)
                {
                    if (proprietes[i][j] < 0) continue;
                    // Un bloc vide : plus aucune surcharge, le matériau reprend la main.
                    bloc.Clear();
                    if (part > 0f) bloc.SetColor(proprietes[i][j], Color.Lerp(couleurs[i][j], couleurFlash, part));
                    rendu.SetPropertyBlock(bloc, j);
                }
            }
        }

        void OnDisable()
        {
            if (!enCours) return;
            Colorer(0f);
            if (penchee) transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            enCours = penchee = false;
        }
    }
}
