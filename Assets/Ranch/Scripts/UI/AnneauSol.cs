using UnityEngine;

namespace Ranch
{
    // L'ENDROIT OÙ AMENER QUELQUE CHOSE (2026-11-14, Benjamin : « une fois la voiture ramenée, aucun endroit pour la poser » ; puis « je
    // n'ai aucun marquage de la zone à déposer ») : un ANNEAU JAUNE posé au sol (épais, qui pulse) et une FLÈCHE jaune qui flotte au-dessus,
    // tournée vers la caméra, plus grande de loin (comme l'icône d'appel d'un témoin). Des images dans le monde, pas de texte.
    // Le sol : pour chaque point, le premier sol trouvé à la hauteur du centre (pas un toit ou un auvent au-dessus).
    public class AnneauSol : MonoBehaviour
    {
        const int Points = 64;
        const float TailleFleche = 0.9f;   // m, de près

        LineRenderer ligne;
        Color couleur;
        Transform fleche, cameraJoueur;
        Vector3 centre;
        Material materiel;   // créé ici : détruit avec l'anneau

        public static AnneauSol Creer(Vector3 centre, float rayon, Color couleur)
        {
            var o = new GameObject("AnneauSol");
            o.transform.position = centre;
            var anneau = o.AddComponent<AnneauSol>();
            anneau.couleur = couleur;
            anneau.centre = centre;
            anneau.ligne = o.AddComponent<LineRenderer>();
            anneau.ligne.loop = true;
            anneau.ligne.useWorldSpace = true;
            anneau.ligne.positionCount = Points;
            anneau.ligne.widthMultiplier = 0.4f;
            anneau.ligne.alignment = LineAlignment.TransformZ;   // à plat sur le sol (l'objet est couché), pas un ruban tourné vers la caméra
            o.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            anneau.ligne.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            anneau.ligne.receiveShadows = false;
            anneau.ligne.material = anneau.materiel = new Material(Shader.Find("Sprites/Default"));
            int auSol = 0;
            for (int i = 0; i < Points; i++)
            {
                float a = i * Mathf.PI * 2f / Points;
                var p = centre + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * rayon;
                if (SolPres(ref p, centre.y)) auSol++;
                anneau.ligne.SetPosition(i, p + Vector3.up * 0.1f);
            }

            // la flèche qui flotte au-dessus (vers le bas)
            var f = new GameObject("Fleche").AddComponent<SpriteRenderer>();
            f.sprite = IconesBoucher.FlecheGauche();
            f.color = couleur;
            f.sortingOrder = 10;
            anneau.fleche = f.transform;
            Debug.Log($"[Livraison] anneau posé en {centre} (rayon {rayon} m) ; {auSol}/{Points} points sur un sol trouvé près de la hauteur du centre.");   // MESURE
            return anneau;
        }

        // Le sol sous ce point, le plus près de la hauteur voulue (un toit, une branche au-dessus ne comptent pas) ; faux : rien trouvé.
        static readonly RaycastHit[] touches = new RaycastHit[16];

        public static bool SolPres(ref Vector3 p, float hauteur)
        {
            int n = Physics.RaycastNonAlloc(new Vector3(p.x, hauteur + 1.2f, p.z), Vector3.down, touches, 4f, ~0, QueryTriggerInteraction.Ignore);
            float meilleur = float.MaxValue, y = hauteur;
            for (int i = 0; i < n; i++)
            {
                float ecart = Mathf.Abs(touches[i].point.y - hauteur);
                if (ecart < meilleur) { meilleur = ecart; y = touches[i].point.y; }
            }
            p.y = y;
            return n > 0;
        }

        void Update()
        {
            var c = couleur;
            c.a = Mathf.Lerp(0.55f, 1f, 0.5f + 0.5f * Mathf.Sin(Time.time * 3f));
            ligne.startColor = ligne.endColor = c;
        }

        void LateUpdate()
        {
            if (!fleche) return;
            if (!cameraJoueur) cameraJoueur = Camera.main ? Camera.main.transform : null;
            fleche.position = centre + Vector3.up * (2.6f + Mathf.Sin(Time.time * 2.5f) * 0.25f);
            float distance = 10f;
            if (cameraJoueur)
            {
                var vers = Vector3.ProjectOnPlane(fleche.position - cameraJoueur.position, Vector3.up);
                if (vers.sqrMagnitude > 0.001f) fleche.rotation = Quaternion.LookRotation(vers) * Quaternion.Euler(0f, 0f, 90f);   // « < » tourné : pointe vers le bas
                distance = Vector3.Distance(cameraJoueur.position, fleche.position);
            }
            var b = fleche.GetComponent<SpriteRenderer>().sprite.bounds.size;
            float m = Mathf.Max(0.0001f, Mathf.Max(b.x, b.y));
            fleche.localScale = Vector3.one * (TailleFleche / m) * Mathf.Clamp(distance / 10f, 1f, 5f);
        }

        void OnDestroy()
        {
            if (fleche) Destroy(fleche.gameObject);
            if (materiel) Destroy(materiel);
        }
    }
}
