using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Un ballon de la séance « Diriger le troupeau » (SeanceTroupeau) : un vrai ballon, qui ne bouge que si le cheval le touche (Benjamin, 2026-11-05 : « un ballon n'avance pas tout
    // seul »). Le cheval le pousse selon sa vitesse ; il roule sur son élan et le sable le freine ; il cogne les autres ballons, rebondit sur les obstacles. Le long de la lice, le
    // sable remonte en pente douce : il redescend vers le milieu et ne s'y coince pas. Pas de collider : c'est lui qui s'écarte du cheval. Forme provisoire, en prefab depuis le
    // 2026-11-08 (exercice gardé) : Prefabs/Chevaux/Resources/SeancesCheval/BallonTroupeau, la même forme que le code (Construire), réglable là ; sans lui, la forme est faite par code.
    public class BallonTroupeau : MonoBehaviour
    {
        const float Rayon = 0.6f, DemiLongueurCheval = 1.1f, DemiLargeurCheval = 0.55f, PerteChoc = 0.8f;
        static readonly Color Couleur = new Color(0.9f, 0.82f, 0.68f), Rentre = new Color(0.35f, 0.85f, 0.4f), Bande = new Color(0.25f, 0.17f, 0.1f);

        [Tooltip("La boule, qui roule (les bandes en croix sont dedans) ; c'est elle qui passe au vert, rentrée.")]
        [SerializeField] Transform boule;
        [Tooltip("La matière de la boule une fois rentrée dans l'enclos. Vide : un vert fait par code.")]
        [SerializeField] Material materiauRentre;
        Renderer rendu;
        Carriere carriere;
        Vector3 vitesse;
        readonly RaycastHit[] impacts = new RaycastHit[8];

        public bool EstRentre { get; private set; }

        // Le nom de son prefab (Prefabs/Chevaux/Resources/SeancesCheval, créé par la migration « Chevaux : prefabs des objets des séances » ; tant qu'il manque, la forme
        // est faite par code, comme avant).
        public const string NomModele = "BallonTroupeau";
        // La couleur du ballon rentré (la migration en fait le matériau du prefab).
        public static Color CouleurRentre => Rentre;

        public static BallonTroupeau Creer(Carriere carriere, Vector3 place)
        {
            var modele = Resources.Load<BallonTroupeau>(ObjetEffrayant.DossierModeles + NomModele);
            var ballon = modele ? Instantiate(modele, carriere.transform, false) : Construire();
            ballon.name = "Ballon";
            ballon.transform.SetParent(carriere.transform, false);
            ballon.transform.localPosition = place + Vector3.up * Rayon;
            ballon.carriere = carriere;
            if (ballon.boule) ballon.rendu = ballon.boule.GetComponent<Renderer>();
            return ballon;
        }

        // Sa forme provisoire, au point zéro, sans parent (`materiau` : la matière de chaque couleur ; rien : MateriauxPartages). Sert aussi à la migration qui en fait le prefab.
        public static BallonTroupeau Construire(System.Func<Color, Material> materiau = null)
        {
            var o = new GameObject("Ballon");
            var ballon = o.AddComponent<BallonTroupeau>();
            // Deux bandes en croix : on le voit rouler.
            ballon.boule = ObjetEffrayant.Forme(PrimitiveType.Sphere, "Boule", o.transform, Vector3.zero, Vector3.one * Rayon * 2f, Couleur, materiau);
            var bande = ObjetEffrayant.Forme(PrimitiveType.Cylinder, "Bande", ballon.boule, Vector3.zero, new Vector3(1.02f, 0.03f, 1.02f), Bande, materiau);
            var croisee = ObjetEffrayant.Forme(PrimitiveType.Cylinder, "Bande", ballon.boule, Vector3.zero, new Vector3(1.02f, 0.03f, 1.02f), Bande, materiau);
            bande.localRotation = Quaternion.Euler(0f, 0f, 90f);
            croisee.localRotation = Quaternion.Euler(90f, 0f, 0f);
            if (materiau != null) ballon.materiauRentre = materiau(Rentre);
            return ballon;
        }

        // Il est dans l'enclos : il y reste compté, et y freine fort.
        public void Rentrer()
        {
            EstRentre = true;
            // Un matériau partagé (celui du prefab, sinon celui de cette couleur dans MateriauxPartages), pas une copie du sien par ballon.
            if (rendu) rendu.sharedMaterial = materiauRentre ? materiauRentre : MateriauxPartages.Lit(Rentre);
        }

        // Une image.
        public void Avancer(Cheval cheval, SeanceTroupeau reglages, List<BallonTroupeau> ballons, float dt)
        {
            Pousser(cheval, reglages);
            foreach (var autre in ballons)
                if (autre != this && GetInstanceID() < autre.GetInstanceID()) Cogner(autre);
            // La pente le long de la lice : il redescend vers le milieu.
            vitesse += carriere.RenvoiDesBords(transform.position, reglages.margeLice) * (reglages.penteLice * dt);
            vitesse = Vector3.ClampMagnitude(vitesse, reglages.vitesseMaxBallon);
            vitesse = Vector3.MoveTowards(vitesse, Vector3.zero, (EstRentre ? reglages.freinageEnclos : reglages.freinageSable) * dt);
            Deplacer(vitesse * dt, cheval, reglages);
            Rouler(dt);
        }

        // Le cheval, une capsule le long de son corps : ce qu'il touche, il le pousse, d'autant plus fort qu'il va vite, à l'opposé du point de contact.
        void Pousser(Cheval cheval, SeanceTroupeau reglages)
        {
            var corps = cheval.transform;
            Vector3 ecart = Vector3.ProjectOnPlane(transform.position - corps.position, Vector3.up);
            float avance = Mathf.Clamp(Vector3.Dot(ecart, corps.forward), -DemiLongueurCheval, DemiLongueurCheval);
            Vector3 normale = ecart - corps.forward * avance;
            float distance = normale.magnitude, contact = DemiLargeurCheval + Rayon;
            if (distance >= contact || distance < 0.01f) return;
            normale /= distance;
            // Il sort du cheval, et prend sa vitesse dans le sens du choc.
            Deplacer(normale * (contact - distance), cheval, reglages);
            float choc = Mathf.Abs(cheval.Vitesse) * reglages.poussee;
            float deja = Vector3.Dot(vitesse, normale);
            if (choc > deja) vitesse += normale * (choc - deja);
        }

        // Deux ballons qui se touchent : ils s'écartent et échangent leur élan.
        void Cogner(BallonTroupeau autre)
        {
            Vector3 ecart = Vector3.ProjectOnPlane(transform.position - autre.transform.position, Vector3.up);
            float distance = ecart.magnitude;
            if (distance >= Rayon * 2f || distance < 0.01f) return;
            Vector3 normale = ecart / distance;
            float recouvrement = (Rayon * 2f - distance) / 2f;
            transform.position += normale * recouvrement;
            autre.transform.position -= normale * recouvrement;
            float a = Vector3.Dot(vitesse, normale), b = Vector3.Dot(autre.vitesse, normale);
            if (a - b >= 0f) return;
            vitesse += normale * ((b - a) * PerteChoc);
            autre.vitesse += normale * ((a - b) * PerteChoc);
        }

        // Il avance jusqu'à ce qui l'arrête (la lice, un obstacle), et il rebondit. Pas le sol, ni le cheval, ni le joueur.
        void Deplacer(Vector3 pas, Cheval cheval, SeanceTroupeau reglages)
        {
            float longueur = pas.magnitude;
            if (longueur < 0.0001f) return;
            Vector3 sens = pas / longueur;
            int nombre = Physics.SphereCastNonAlloc(transform.position, Rayon * 0.9f, sens, impacts, longueur, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < nombre; i++)
            {
                var impact = impacts[i];
                if (impact.normal.y > 0.5f || impact.distance <= 0f || impact.collider.transform.IsChildOf(cheval.transform)) continue;
                var joueur = Joueur.Actuel;
                if (joueur && impact.collider.transform.IsChildOf(joueur.transform)) continue;
                pas = sens * impact.distance;
                Vector3 normale = Vector3.ProjectOnPlane(impact.normal, Vector3.up).normalized;
                vitesse = Vector3.Reflect(vitesse, normale) * reglages.rebond;
                break;
            }
            Vector3 suivante = transform.position + pas;
            if (carriere.Contient(suivante)) transform.position = suivante;
            else vitesse = -vitesse * reglages.rebond;
        }

        void Rouler(float dt)
        {
            float v = vitesse.magnitude;
            if (v < 0.01f || !boule) return;
            Vector3 axe = Vector3.Cross(Vector3.up, vitesse / v);
            boule.Rotate(axe, v / Rayon * Mathf.Rad2Deg * dt, Space.World);
        }
    }
}
