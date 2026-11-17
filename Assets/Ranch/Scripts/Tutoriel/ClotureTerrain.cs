using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // La clôture du terrain acheté (suite du tutoriel) : à l'achat (PanneauTerrain), les piquets disparaissent et la clôture monte du
    // sol, section par section (un poteau et ses deux lisses jusqu'au poteau suivant) : elle « se forme ». Les poteaux sont posés
    // EXACTEMENT à la place des piquets (là où ils sont dans la scène, même déplacés à la main) ; un grand trou entre deux piquets
    // (ouverture du chemin, route) reste ouvert. Les sections sont construites à l'achat ; celles posées d'avance dans l'éditeur
    // (enfants de cet objet, par « Ton terrain : refaire… ») ne servent que de modèle de matériau, et sont remplacées.
    public class ClotureTerrain : MonoBehaviour
    {
        [Tooltip("Les piquets du terrain (cachés quand la clôture se forme).")]
        [SerializeField] GameObject piquets;
        [Tooltip("Secondes entre deux sections qui se mettent à monter.")]
        [SerializeField, Min(0f)] float delaiEntreSections = 0.07f;
        [Tooltip("Secondes que met une section à monter du sol.")]
        [SerializeField, Min(0.05f)] float dureeMontee = 0.4f;

        [Tooltip("Deux piquets plus éloignés que cela (m) ne sont pas reliés par des lisses.")]
        [SerializeField, Min(1f)] float ecartMaxLisses = 6f;

        [Header("Forme (m)")]
        [Tooltip("Le matériau (blanc) des poteaux et des lisses.")]
        [SerializeField] Material materiau;
        [SerializeField] Vector3 taillePoteau = new Vector3(0.15f, 1.3f, 0.15f);
        [Tooltip("Épaisseur et hauteur d'une lisse (sa longueur est celle qui sépare deux poteaux).")]
        [SerializeField] Vector2 sectionLisse = new Vector2(0.08f, 0.12f);
        [Tooltip("Hauteurs des lisses, depuis le sol.")]
        [SerializeField] float[] hauteursLisses = { 0.45f, 1.0f };

        [Tooltip("Pour vérifier : les piquets restent visibles quand la clôture se forme (les poteaux doivent être posés dessus).")]
        [SerializeField] bool garderLesPiquets;

        [Tooltip("Le portail dans l'ouverture du chemin d'entrée (deux poteaux « PoteauPortail » et la barrière ; 2026-11-17, Benjamin : " +
                 "« ajoute les clôtures du terrain avec une barrière ») : caché jusqu'à l'achat, ses poteaux reliés aux piquets voisins.")]
        [SerializeField] GameObject portail;

        readonly List<Transform> sections = new List<Transform>();

        public bool Formee { get; private set; }

        // Construite dans la carte (2026-11-17, Benjamin : « mets les clôtures du terrain ») : poteaux, lisses et portail sont dans la scène,
        // les piquets cachés ; en jeu elle est déjà là (Former ne fait rien).
        [SerializeField, HideInInspector] bool construiteDansLaCarte;
        public bool ConstruiteDansLaCarte => construiteDansLaCarte;

        // Sans cela, une clôture formée en cours de jeu ne se cacherait pas dans la scène avant l'achat : les sections sont
        // cachées au lancement.
        void Awake()
        {
            if (construiteDansLaCarte)
            {
                Formee = true;
                return;
            }
            foreach (Transform section in transform) section.gameObject.SetActive(false);
            if (portail && !Formee) portail.SetActive(false);
        }

        [Tooltip("Coché (2026-11-17, Benjamin : « mets les clôtures du terrain » ; « aucune barrière ») : la clôture et son portail sont posés dès " +
                 "le lancement, dans la carte principale comme dans le tutoriel (Stanley donne le terrain dès le début). Décoché : elle se forme " +
                 "quand le terrain est donné.")]
        [SerializeField] bool poseeAuLancement = true;

        void Start()
        {
            if (poseeAuLancement && !Formee) Former(immediat: true);
        }

#if UNITY_EDITOR
        // Construit la clôture DANS LA SCÈNE (outil de l'éditeur) : sur les piquets tels qu'ils sont, avec le portail ; les piquets sont cachés.
        // Relançable : l'ancienne construction est d'abord retirée. Rend les objets créés (pour l'annulation).
        public List<GameObject> ConstruireDansLaCarte()
        {
            var crees = new List<GameObject>();
            if (!piquets) piquets = GameObject.Find("Piquets Ton terrain");
            if (!piquets) return crees;
            foreach (var t in piquets.GetComponentsInChildren<Transform>(true))
                if (t && t.name == "Section") DestroyImmediate(t.gameObject);
            if (portail)
                foreach (var t in portail.GetComponentsInChildren<Transform>(true))
                    if (t && t.name == "SectionPortail") DestroyImmediate(t.gameObject);
            sections.Clear();
            ConstruireSurLesPiquets();
            if (!garderLesPiquets) CacherLesPiquets();
            if (portail) portail.SetActive(true);
            foreach (var section in sections)
            {
                if (!section) continue;
                section.localScale = Vector3.one;
                section.gameObject.SetActive(true);
                crees.Add(section.gameObject);
            }
            construiteDansLaCarte = true;
            return crees;
        }
#endif

        // « immediat » (le chargement d'une sauvegarde) : la clôture est là d'un coup, sans monter du sol.
        public void Former(bool immediat = false)
        {
            if (Formee) return;
            Formee = true;
            if (!piquets) piquets = GameObject.Find("Piquets Ton terrain");
            if (piquets) ConstruireSurLesPiquets();
            else Debug.LogWarning("Ranch : la clôture n'a pas trouvé les piquets du terrain : elle se forme à l'ancien emplacement.", this);
            if (piquets && !garderLesPiquets) CacherLesPiquets();
            if (portail) portail.SetActive(true);
            if (!immediat)
            {
                StartCoroutine(Monter());
                return;
            }
            if (sections.Count == 0) foreach (Transform section in transform) sections.Add(section);
            foreach (var section in sections)
            {
                section.localScale = Vector3.one;
                section.gameObject.SetActive(true);
            }
        }

        // Les poteaux sont posés SUR les piquets (enfants de chaque piquet) : on cache le bois et la tête des piquets, pas le piquet lui-même.
        void CacherLesPiquets()
        {
            foreach (Transform piquet in piquets.transform)
                foreach (Transform partie in piquet)
                    if (partie.name == "Bois" || partie.name == "Tete") partie.gameObject.SetActive(false);
        }

        // Là où le piquet se voit : le bois du piquet (le pied de son bois), pas l'origine de l'objet « Piquet » qui peut être ailleurs
        // (dans la scène, le bois et la tête sont décalés de plusieurs mètres de l'objet).
        static Vector3 PiedDuPiquet(Transform piquet)
        {
            var bois = piquet.Find("Bois");
            if (!bois) return piquet.position;
            return bois.position - Vector3.up * (bois.lossyScale.y * 0.5f);
        }

        // Un poteau par piquet, et deux lisses jusqu'au piquet suivant (dans l'ordre du contour) s'il est assez proche.
        void ConstruireSurLesPiquets()
        {
            var positions = new List<Vector3>();
            var supports = new List<Transform>();
            int decales = 0;
            foreach (Transform piquet in piquets.transform)
                if (piquet.name == "Piquet")
                {
                    positions.Add(PiedDuPiquet(piquet));
                    supports.Add(piquet);
                    var bois = piquet.Find("Bois");
                    if (bois && new Vector2(bois.localPosition.x, bois.localPosition.z).sqrMagnitude > 0.01f) decales++;
                }
            if (decales > 0)
                Debug.LogWarning($"Ranch : {decales} piquet(s) de « {piquets.name} » ont leur bois décalé de leur objet « Piquet » (créés par une ancienne version " +
                                 "du générateur) : la clôture se pose sur ce qu'on voit, au pied du bois.", this);
            if (positions.Count < 2)
            {
                Debug.LogWarning($"Ranch : « {piquets.name} » n'a que {positions.Count} piquet(s) : la clôture se forme à l'ancien emplacement.", this);
                return;
            }

            // Sans matériau réglé : celui des sections posées d'avance dans une ancienne scène, s'il y en a.
            var rendu = GetComponentInChildren<Renderer>(true);
            var materielCloture = materiau ? materiau : (rendu ? rendu.sharedMaterial : null);
            // Détachées d'abord : Destroy n'agit qu'en fin d'image, et Monter() compte les enfants tout de suite.
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var ancienne = transform.GetChild(i);
                ancienne.SetParent(null);
                if (Application.isPlaying) Destroy(ancienne.gameObject);
                else DestroyImmediate(ancienne.gameObject);
            }
            sections.Clear();

            for (int k = 0; k < positions.Count; k++)
            {
                Vector3 pied = positions[k], suivant = positions[(k + 1) % positions.Count];
                var section = new GameObject("Section").transform;
                // Enfant du piquet (il le suit), posé là où le piquet se VOIT.
                section.SetParent(supports[k], false);
                section.position = pied;
                sections.Add(section);
                Bloc("Poteau", section, Vector3.up * (taillePoteau.y * 0.5f), taillePoteau, Quaternion.identity, materielCloture);
                section.gameObject.SetActive(false);
                Vector3 vers = suivant - pied;
                if (vers.magnitude > ecartMaxLisses) continue;
                foreach (float hauteur in hauteursLisses)
                    Bloc("Lisse", section, vers / 2f + Vector3.up * hauteur, new Vector3(sectionLisse.x, sectionLisse.y, vers.magnitude),
                         Quaternion.LookRotation(vers.normalized), materielCloture);
            }
            // Le portail : chaque poteau relié par deux lisses au piquet le plus proche (le trou entre le portail et la clôture se ferme).
            if (portail)
                foreach (Transform poteau in portail.transform)
                {
                    if (poteau.name != "PoteauPortail") continue;
                    Vector3 pied = poteau.position - Vector3.up * (poteau.lossyScale.y * 0.5f);
                    int proche = -1;
                    float d = ecartMaxLisses;
                    for (int k = 0; k < positions.Count; k++)
                    {
                        float e = Vector3.Distance(Vector3.ProjectOnPlane(positions[k] - pied, Vector3.up), Vector3.zero);
                        if (e < d) { d = e; proche = k; }
                    }
                    if (proche < 0) continue;
                    var lien = new GameObject("SectionPortail").transform;
                    lien.SetParent(poteau.parent, false);
                    lien.position = pied;
                    sections.Add(lien);
                    Vector3 vers = positions[proche] - pied;
                    foreach (float hauteur in hauteursLisses)
                        Bloc("Lisse", lien, vers / 2f + Vector3.up * hauteur, new Vector3(sectionLisse.x, sectionLisse.y, vers.magnitude),
                             Quaternion.LookRotation(vers.normalized), materielCloture);
                    lien.gameObject.SetActive(false);
                }
            Debug.Log($"Ranch : clôture formée sur les {positions.Count} piquets de « {piquets.name} » (groupe en {piquets.transform.position}, " +
                      $"1er piquet en {positions[0]}, 1re section en {sections[0].position}).", this);
        }

        static void Bloc(string nom, Transform section, Vector3 decalage, Vector3 taille, Quaternion rotation, Material mat)
        {
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
            cube.name = nom;
            cube.SetParent(section, false);
            cube.position = section.position + decalage;
            cube.rotation = rotation;
            cube.localScale = taille;
            if (mat) cube.GetComponent<Renderer>().sharedMaterial = mat;
        }

        IEnumerator Monter()
        {
            if (sections.Count == 0) foreach (Transform section in transform) sections.Add(section);
            for (int i = 0; i < sections.Count; i++)
            {
                StartCoroutine(Lever(sections[i]));
                yield return new WaitForSeconds(delaiEntreSections);
            }
        }

        // Une section grandit depuis le sol (son pied est l'origine de la section).
        IEnumerator Lever(Transform section)
        {
            section.localScale = new Vector3(1f, 0.02f, 1f);
            section.gameObject.SetActive(true);
            for (float t = 0f; t < dureeMontee; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / dureeMontee);
                section.localScale = new Vector3(1f, Mathf.Max(0.02f, k), 1f);
                yield return null;
            }
            section.localScale = Vector3.one;
        }
    }
}
