using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // La routine FIXE d'un commerçant de Beckwood (étape 1 de Docs/Pnj.md, choix de Benjamin du 2026-11-09 : il habite à l'étage de sa
    // boutique, pas de pause de midi mais il s'occupe dans sa boutique ; la personnalité viendra plus tard).
    //   avant heureDescente      : chez lui à l'étage (invisible)
    //   heureDescente            : il apparaît derrière son comptoir
    //   heureOuverture           : il va à la porte (il ouvre), revient au comptoir
    //   ouvert                   : au comptoir ; toutes les « intervalleTaches » il va s'occuper dans un coin de la boutique, puis revient
    //   heureFermeture           : il va à la porte (il ferme), revient au comptoir
    //   heureCoucher             : il monte chez lui (invisible)
    // L'heure vient de Temps (une journée = 15 min réelles). Si elle saute (le joueur dort, une heure figée qui repart), il se remet
    // aussitôt là où il doit être. Les repères viennent de la pièce du commerce (Migrations/CommercesOuverts.cs) : PlaceCommercant,
    // PorteDedans, et le sol de la pièce pour les coins où s'occuper.
    // Il se déplace par Chemin (A*, le même que les employés), sans corps physique.
    public class RoutineCommercant : MonoBehaviour
    {
        [Tooltip("Le bâtiment de sa boutique (un commerce de Beckwood avec sa pièce « PieceRdc »).")]
        [SerializeField] Transform commerce;

        [Header("Horaires (heures du jeu)")]
        [SerializeField] float heureDescente = 6.5f;
        [SerializeField] float heureOuverture = 7f;
        [SerializeField] float heureFermeture = 19f;
        [SerializeField] float heureCoucher = 19.5f;

        [Header("S'occuper dans la boutique (minutes du jeu)")]
        [Tooltip("Temps passé au comptoir entre deux occupations.")]
        [SerializeField] Vector2 intervalleTaches = new Vector2(30f, 50f);
        [Tooltip("Durée d'une occupation (ranger un rayon, regarder la vitrine…).")]
        [SerializeField] Vector2 dureeTache = new Vector2(10f, 20f);

        [Header("Marche")]
        [Tooltip("m/s réels (la marche du clip Walk_1 : 1,53).")]
        [SerializeField] float vitesse = 1.4f;
        [SerializeField] float rayon = 0.3f;
        [Tooltip("Vitesse de rotation (degrés par seconde).")]
        [SerializeField] float vitesseRotation = 360f;

        [Header("Lecture (pour l'essai)")]
        [SerializeField] string activite;

        enum Etat { EnHaut, Comptoir, Porte, Tache }

        Temps temps;
        Animator animator;
        Transform modele, place, porte;
        readonly List<Vector3> coins = new List<Vector3>();
        readonly List<Vector3> chemin = new List<Vector3>();
        Etat etat = Etat.EnHaut;
        float heurePrecedente = -1f;
        float finAttente;          // heure du jeu où l'occupation ou la station en cours finit
        float prochaineTache;      // heure du jeu de la prochaine occupation
        bool ouvert;               // l'ouverture du jour est faite
        bool ferme;                // la fermeture du jour est faite
        Quaternion regardFinal;
        System.Random hasard;

        Transform[] ignores;   // son propre collider (pour être visé) ne lui barre pas le chemin

        public Transform Commerce => commerce;

        void Start()
        {
            ignores = new[] { transform };
            temps = FindAnyObjectByType<Temps>();
            animator = GetComponentInChildren<Animator>();
            modele = animator ? animator.transform : transform;
            hasard = new System.Random(GetInstanceID());
            if (!commerce || !temps)
            {
                Debug.LogWarning($"PNJ {name} : pas de commerce ou pas d'horloge (Temps) : pas de routine.", this);
                enabled = false;
                return;
            }
            var piece = commerce.Find("PieceRdc");
            place = piece ? piece.Find("PlaceCommercant") : null;
            porte = piece ? piece.Find("PorteDedans") : null;
            if (!place || !porte)
            {
                Debug.LogWarning($"PNJ {name} : {commerce.name} n'a pas de pièce aménagée (lancer « Commerces : porte et pièce au rez-de-chaussée »).", this);
                enabled = false;
                return;
            }
            TrouverCoins(piece);
            Recaler(temps.Heure);
        }

        // Les coins où s'occuper : le long des murs de côté et devant les vitrines, là où un corps tient debout.
        void TrouverCoins(Transform piece)
        {
            var sol = piece.Find("Sol");
            if (!sol) return;
            Vector3 taille = sol.localScale;
            float demiX = taille.x / 2f - 0.9f, demiZ = taille.z / 2f;
            var candidats = new[]
            {
                new Vector3(-demiX, 0f, 0f), new Vector3(demiX, 0f, 0f),                       // les rayons, sur les côtés
                new Vector3(-demiX, 0f, demiZ - 1.5f), new Vector3(demiX, 0f, demiZ - 1.5f),   // devant les vitrines
                new Vector3(-demiX, 0f, -demiZ + 1.2f), new Vector3(demiX, 0f, -demiZ + 1.2f), // l'arrière-boutique
            };
            foreach (var c in candidats)
            {
                var monde = piece.TransformPoint(new Vector3(c.x + sol.localPosition.x, 0f, c.z + sol.localPosition.z));
                monde.y = place.position.y;
                if (Chemin.Libre(monde, rayon, ignores)) coins.Add(monde);
            }
        }

        void Update()
        {
            float h = temps.Heure;
            // l'heure a sauté (le joueur a dormi, l'heure a été réglée) : il se remet là où il doit être
            if (heurePrecedente >= 0f && (h < heurePrecedente - 0.01f || h - heurePrecedente > 0.5f)) Recaler(h);
            heurePrecedente = h;

            bool doitEtreEnBas = h >= heureDescente && h < heureCoucher;
            if (!doitEtreEnBas)
            {
                if (etat != Etat.EnHaut && chemin.Count == 0)
                {
                    if (Proche(place.position)) Monter();
                    else Aller(place.position, place.rotation, Etat.Comptoir, "rentre chez lui");
                }
            }
            else if (etat == Etat.EnHaut) Descendre();
            else if (chemin.Count == 0)
            {
                if (!ouvert && h >= heureOuverture && h < heureFermeture) { ouvert = true; Aller(porte.position, porte.rotation, Etat.Porte, "ouvre la boutique"); FinAttente(h, 2f); }
                else if (!ferme && h >= heureFermeture) { ferme = true; Aller(porte.position, porte.rotation, Etat.Porte, "ferme la boutique"); FinAttente(h, 2f); }
                else if ((etat == Etat.Porte || etat == Etat.Tache) && h >= finAttente)
                {
                    Aller(place.position, place.rotation, Etat.Comptoir, "retourne au comptoir");
                    prochaineTache = h + Tirer(intervalleTaches) / 60f;
                }
                else if (etat == Etat.Comptoir && ouvert && !ferme && h >= prochaineTache && coins.Count > 0)
                {
                    var coin = coins[hasard.Next(coins.Count)];
                    var regard = Quaternion.LookRotation(Vector3.ProjectOnPlane(coin - place.position, Vector3.up).normalized + Vector3.up * 0.001f);
                    Aller(coin, regard, Etat.Tache, "s'occupe dans la boutique");
                    FinAttente(h, Tirer(dureeTache));
                }
                else if (etat == Etat.Comptoir) activite = ouvert && !ferme ? "au comptoir (ouvert)" : "au comptoir (fermé)";
            }
            Marcher();
        }

        // La journée à l'heure h, sans marcher : en haut (invisible) ou au comptoir, l'ouverture et la fermeture déjà faites si leur heure est passée.
        void Recaler(float h)
        {
            chemin.Clear();
            regardFinal = place.rotation;
            ouvert = h >= heureOuverture;
            ferme = h >= heureFermeture;
            prochaineTache = h + Tirer(intervalleTaches) / 60f;
            if (h >= heureDescente && h < heureCoucher)
            {
                transform.SetPositionAndRotation(place.position, place.rotation);
                Montrer(true);
                etat = Etat.Comptoir;
                activite = "au comptoir";
            }
            else Monter();
            heurePrecedente = h;
        }

        void Descendre()
        {
            transform.SetPositionAndRotation(place.position, place.rotation);
            regardFinal = place.rotation;
            Montrer(true);
            etat = Etat.Comptoir;
            ouvert = false;
            ferme = false;
            prochaineTache = temps.Heure + Tirer(intervalleTaches) / 60f;
            activite = "descend de chez lui";
        }

        void Monter()
        {
            chemin.Clear();
            Montrer(false);
            etat = Etat.EnHaut;
            activite = "chez lui, à l'étage";
        }

        void Montrer(bool visible)
        {
            if (modele && modele != transform) modele.gameObject.SetActive(visible);
        }

        void Aller(Vector3 but, Quaternion regard, Etat apres, string quoi)
        {
            chemin.Clear();
            if (!Chemin.Trouver(transform.position, but, rayon, ignores, chemin)) { chemin.Clear(); chemin.Add(but); }
            regardFinal = regard;
            etat = apres;
            activite = quoi;
        }

        void FinAttente(float h, float minutes) => finAttente = h + minutes / 60f;

        [Tooltip("Après une conversation, minutes du jeu avant qu'il reparte s'occuper dans la boutique.")]
        [SerializeField] float pauseConversation = 15f;

        // Le joueur lui parle : il se tourne vers lui (s'il est à l'arrêt) et remet à plus tard sa prochaine occupation.
        public void Parler(Vector3 joueur)
        {
            if (etat == Etat.EnHaut || !enabled) return;
            var vers = Vector3.ProjectOnPlane(joueur - transform.position, Vector3.up);
            if (chemin.Count == 0 && vers.sqrMagnitude > 0.01f) regardFinal = Quaternion.LookRotation(vers.normalized);
            prochaineTache = Mathf.Max(prochaineTache, temps.Heure + pauseConversation / 60f);
            activite = "parle avec le joueur";
        }

        float Tirer(Vector2 plage) => Mathf.Lerp(plage.x, plage.y, (float)hasard.NextDouble());

        bool Proche(Vector3 p) => Vector3.ProjectOnPlane(transform.position - p, Vector3.up).sqrMagnitude < 0.05f;

        // Avance vers le prochain point du chemin (vitesse réelle, comme les employés), tourne vers où il va, puis vers son regard final.
        void Marcher()
        {
            float vitesseActuelle = 0f;
            if (chemin.Count > 0)
            {
                Vector3 cible = chemin[0];
                cible.y = transform.position.y;
                Vector3 ecart = cible - transform.position;
                float distance = ecart.magnitude;
                float pas = vitesse * Time.deltaTime;
                if (distance <= pas)
                {
                    transform.position = new Vector3(cible.x, chemin[0].y, cible.z);
                    chemin.RemoveAt(0);
                }
                else
                {
                    transform.position += ecart / distance * pas;
                    vitesseActuelle = vitesse;
                    var voulu = Quaternion.LookRotation(ecart / distance);
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, voulu, vitesseRotation * Time.deltaTime);
                }
            }
            else transform.rotation = Quaternion.RotateTowards(transform.rotation, regardFinal, vitesseRotation * Time.deltaTime);

            if (animator && animator.isActiveAndEnabled) animator.SetFloat("Avant", vitesseActuelle);
        }
    }
}
