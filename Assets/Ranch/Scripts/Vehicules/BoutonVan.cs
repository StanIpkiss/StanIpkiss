using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // LE BOUTON À L'INTÉRIEUR DU VAN (2026-12-17, Benjamin : « ajoute un bouton à l'intérieur du van où il faut interagir avec celui-ci ») :
    // un gros bouton rouge sur sa plaque, dans le coin droit de l'entrée. [E] ouvre sa colonne : faire DESCENDRE les bêtes, toutes ou
    // une (RemorqueDescente ; plus pour les faire monter depuis le 2026-12-19). Il s'éclaire quand on le vise, s'enfonce quand on choisit.
    // Créé par la remorque au lancement (blockout) ; le quai de déchargement a le même (QuaiLivraison).
    public class BoutonVan : MonoBehaviour, IInteractif, IActionsColonne
    {
        const float Portee = 5f;   // du pied de la rampe
        static readonly Color Rouge = new Color(0.78f, 0.12f, 0.08f), Eclaire = new Color(1f, 0.42f, 0.25f), Eteint = new Color(0.3f, 0.12f, 0.1f);

        // La remorque qu'il commande (celui du quai : celle qui est à quai ; null : il ne fait rien).
        public Remorque Van { get; set; }
        Transform tete;
        Material matiere;
        Vector3 repos;
        float appui = -10f;
        int imageVisee = -10;

        public static BoutonVan Creer(Remorque van, Transform parent, Vector3 position, Quaternion rotation)
        {
            var o = new GameObject("BoutonBetes");
            o.transform.SetParent(parent, false);
            o.transform.localPosition = position;
            o.transform.localRotation = rotation;
            var b = o.AddComponent<BoutonVan>();
            b.Van = van;
            // (un peu plus grand que la plaque : facile à viser)
            var prise = o.AddComponent<BoxCollider>();
            prise.size = new Vector3(0.4f, 0.5f, 0.2f);
            Piece(PrimitiveType.Cube, o.transform, Vector3.zero, new Vector3(0.3f, 0.4f, 0.06f), new Color(0.16f, 0.16f, 0.17f));
            b.tete = Piece(PrimitiveType.Cylinder, o.transform, new Vector3(0f, 0f, -0.06f), new Vector3(0.2f, 0.035f, 0.2f), Rouge);
            b.tete.localRotation = Quaternion.Euler(90f, 0f, 0f);
            b.repos = b.tete.localPosition;
            b.matiere = b.tete.GetComponent<Renderer>().material;
            return b;
        }

        static Transform Piece(PrimitiveType forme, Transform parent, Vector3 position, Vector3 taille, Color couleur)
        {
            var o = GameObject.CreatePrimitive(forme);
            DestroyImmediate(o.GetComponent<Collider>());
            o.transform.SetParent(parent, false);
            o.transform.localPosition = position;
            o.transform.localScale = taille;
            o.GetComponent<Renderer>().material.color = couleur;
            return o.transform;
        }

        // Le bouton que ce regard touche en premier (rien devant) ; null : aucun.
        public static BoutonVan Vise(Ray regard) =>
            Physics.Raycast(regard, out var touche, Portee, ~0, QueryTriggerInteraction.Ignore) ? touche.collider.GetComponent<BoutonVan>() : null;

        public string Decrire(Mains mains, out bool peutAgir)
        {
            imageVisee = Time.frameCount;
            peutAgir = false;
            if (Van) Van.BoutonVise();
            return null;   // (que des lignes « Faire descendre… » : ActionsColonne)
        }

        public void Interagir(Mains mains) { }

        // Toujours la colonne, même pour une seule ligne : le joueur choisit, ou « Retour ».
        public bool ColonneMemeSeule => true;
        public List<ActionColonne> ActionsColonne(Mains mains) => Van ? Van.ActionsDuBouton(mains) : rien;
        static readonly List<ActionColonne> rien = new List<ActionColonne>();

        public void Appuyer() => appui = Time.time;

        void Update()
        {
            float enfonce = Mathf.Clamp01(1f - Mathf.Abs(Time.time - appui - 0.1f) / 0.12f);
            tete.localPosition = repos + Vector3.forward * (0.03f * enfonce);
            matiere.color = !Van ? Eteint : imageVisee >= Time.frameCount - 2 ? Eclaire : Rouge;
        }

        void OnDestroy()
        {
            if (matiere) Destroy(matiere);
        }
    }
}
