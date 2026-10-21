using UnityEngine;

namespace Ranch
{
    // Le tutoriel, après l'arrivée : devant le poulailler, Stanley dit à John de prendre ce qu'il y a dans le coffre du
    // poulailler (un panier, un seau, un sac de graines de 5 kg). C'est là que [E] (sur le coffre) et l'inventaire se
    // débloquent. L'étape est finie quand les objets du coffre sont dans l'inventaire. [F9] : ils y arrivent d'office.
    public class EtapeCoffre : EtapeAvecStanley
    {
        [Header("Le coffre")]
        [Tooltip("Le coffre du poulailler, rempli au lancement.")]
        [SerializeField] Stockage coffre;
        [Tooltip("Le prefab du panier (Prefabs/Objets/Panier) : un panier vide est mis dans le coffre.")]
        [SerializeField] Panier modelePanier;
        [Tooltip("Ce que John doit prendre (et ce qui est mis dans le coffre au lancement).")]
        [SerializeField] TypeObjet[] objets = { TypeObjet.Panier, TypeObjet.Seau, TypeObjet.SacGraines5 };

        void Reset()
        {
            explication = new[]
            {
                new Replique("Stanley", "Bon. Tout ce qu'il te faut pour les poules est dans le coffre, là, contre le poulailler."),
                new Replique("Stanley", "Prends le panier, le seau et le sac de graines."),
            };
            rappels = new[]
            {
                new Replique("Stanley", "Le coffre, John. Juste là, contre le poulailler."),
                new Replique("Stanley", "Il te reste des choses à prendre dans le coffre."),
            };
            fin = new[] { new Replique("Stanley", "Parfait. Avec ça, tu as tout ce qu'il faut.") };
        }

        // Pas d'objets de débogage : c'est dans le coffre que John trouve ce qu'il lui faut. Le seau de départ (rangé),
        // un panier vide et les sacs y vont.
        protected override void Preparer()
        {
            if (mains.Inventaire.IgnorerDebogage())
                Debug.Log("Ranch : tutoriel : les cases de débogage de l'inventaire (« Deboguer Cases » sur le Joueur) sont ignorées ici.", this);
            if (!coffre) return;
            var inventaire = mains.Inventaire;
            foreach (var type in objets)
            {
                // Un objet qui ne se crée pas est signalé, sans bloquer les autres ni l'étape.
                try
                {
                    IObjetInventaire objet = type == TypeObjet.Seau ? DansLInventaire(type) : null;
                    if (objet != null) inventaire.Retirer(objet);
                    else if (type == TypeObjet.Panier && modelePanier) objet = modelePanier.Copier();
                    else objet = inventaire.Nouveau(type);
                    int libre = coffre.CaseLibre;
                    if (objet == null) Debug.LogWarning($"Ranch : tutoriel : « {ObjetAPoser.Nom(type)} » n'a pas pu être mis dans le coffre.", this);
                    else if (libre < 0) Debug.LogWarning($"Ranch : tutoriel : le coffre est plein, « {ObjetAPoser.Nom(type)} » n'y est pas.", this);
                    else coffre.Remplacer(libre, objet);
                }
                catch (System.Exception erreur)
                {
                    Debug.LogError($"Ranch : tutoriel : « {ObjetAPoser.Nom(type)} » n'a pas pu être mis dans le coffre : {erreur.Message}", this);
                }
            }
        }

        protected override void Debloquer()
        {
            ActionsJoueur.Permettre(coffre);
            ActionsJoueur.Inventaire = true;
        }

        IObjetInventaire DansLInventaire(TypeObjet type)
        {
            foreach (var objet in mains.Inventaire.Cases)
                if (objet != null && objet.Type == type) return objet;
            return null;
        }

        // Tout ce que le coffre avait de la liste est pris (un objet qui n'a pas pu y être mis n'est pas attendu).
        protected override bool Reussie()
        {
            foreach (var type in objets)
                if (DansLInventaire(type) == null && coffre.Contient(type)) return false;
            return true;
        }

        protected override Vector3 But => coffre.transform.position;
        protected override string Mission => "Prendre le panier, le seau et le sac de graines dans le coffre";

        // Ce qui reste dans le coffre arrive dans l'inventaire.
        protected override void Passer()
        {
            for (int i = 0; i < coffre.NombreCases; i++)
            {
                var objet = coffre.Case(i);
                if (objet == null || System.Array.IndexOf(objets, objet.Type) < 0 || !mains.Inventaire.APlace) continue;
                coffre.Remplacer(i, null);
                mains.Inventaire.Ajouter(objet, eclairer: false);
            }
        }
    }
}
