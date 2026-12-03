using UnityEngine;

namespace Ranch
{
    // LA CAISSE DE LIVRAISON d'une commande d'œufs acceptée (CommandesOeufs, 2026-12-03) : posée devant chez le client, sur le trottoir.
    // [E] avec des œufs dans ses paniers : ils y vont (au plus ce qui reste à livrer), en une ou plusieurs fois. Le viseur ne s'allume que
    // s'il a des œufs (aucun texte d'aide). Une caisse de bois en blocs (le vrai modèle viendra) ; elle s'en va avec la commande.
    public class PointLivraison : MonoBehaviour, IInteractif
    {
        [SerializeField] int commande;
        static Material bois, planche;

        public static PointLivraison Creer(Vector3 point, Vector3 regard, int idCommande)
        {
            var racine = new GameObject($"Caisse de livraison (commande {idCommande})");
            Vector3 vers = Vector3.ProjectOnPlane(regard - point, Vector3.up);
            racine.transform.SetPositionAndRotation(point, vers.sqrMagnitude > 0.01f ? Quaternion.LookRotation(-vers) : Quaternion.identity);
            if (!bois) bois = Materiau(new Color(0.55f, 0.38f, 0.22f));
            if (!planche) planche = Materiau(new Color(0.42f, 0.28f, 0.16f));
            Bloc(racine.transform, "Caisse", new Vector3(0f, 0.25f, 0f), new Vector3(0.8f, 0.5f, 0.55f), bois);
            for (int i = -1; i <= 1; i += 2)
                Bloc(racine.transform, "Latte", new Vector3(0f, 0.25f, i * 0.285f), new Vector3(0.84f, 0.12f, 0.03f), planche);
            Bloc(racine.transform, "Paille", new Vector3(0f, 0.505f, 0f), new Vector3(0.72f, 0.02f, 0.47f), Materiau(new Color(0.85f, 0.75f, 0.45f)));
            var col = racine.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.3f, 0f);
            col.size = new Vector3(0.9f, 0.6f, 0.65f);
            var p = racine.AddComponent<PointLivraison>();
            p.commande = idCommande;
            return p;
        }

        static void Bloc(Transform parent, string nom, Vector3 position, Vector3 taille, Material m)
        {
            var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
            b.name = nom;
            Destroy(b.GetComponent<Collider>());
            b.transform.SetParent(parent, false);
            b.transform.localPosition = position;
            b.transform.localScale = taille;
            b.GetComponent<MeshRenderer>().sharedMaterial = m;
        }

        static Material Materiau(Color c)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var m = new Material(shader ? shader : Shader.Find("Standard"));
            m.color = c;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            return m;
        }

        public string Decrire(Mains mains, out bool peutAgir)
        {
            var c = CommandesOeufs.DeLaCaisse(commande);
            peutAgir = c != null && c.Reste > 0 && ContratFox.OeufsDuJoueur(mains) > 0;
            return c == null ? "" : $"Livrer des œufs ({c.livres}/{c.quantite})";   // (pas affiché : le viseur s'entoure)
        }

        public void Interagir(Mains mains)
        {
            int n = CommandesOeufs.Livrer(commande, mains);
            if (n > 0) SonsInterface.Sons.commun.clic.Jouer();
            else SonsInterface.Sons.commun.refus.Jouer();
        }
    }
}
