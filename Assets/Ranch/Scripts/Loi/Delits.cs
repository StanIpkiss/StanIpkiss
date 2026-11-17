using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Les sortes de délits (toujours ajouter à la FIN : enum sérialisé).
    public enum GenreDelit { Vol, VolVoiture, Agression, Meurtre }

    // Ce qu'un délit coûte quand un témoin le DÉNONCE (réglé sur sa source : la voiture volée, plus tard l'arme…).
    [System.Serializable]
    public class Delit
    {
        public GenreDelit genre = GenreDelit.Vol;
        [Tooltip("Le clan qui en veut au joueur quand c'est dénoncé (la victime est à lui).")]
        public Clan clanVictime = Clan.Fox;
        [Tooltip("Statut perdu chez ce clan quand un témoin le dénonce.")]
        [Min(0f)] public float perteStatut = 15f;
        [Tooltip("Le bruit qu'il fait (m) : plus près que ça, un témoin l'ENTEND et se retourne, même dos à l'auteur (forcer une portière : 12).")]
        [Min(0f)] public float bruit = 12f;

        public Delit() { }
        public Delit(GenreDelit genre, Clan clan, float perte, float bruit = 12f) { this.genre = genre; clanVictime = clan; perteStatut = perte; this.bruit = bruit; }
    }

    // Un délit EN TRAIN de se faire (forcer une portière, s'enfuir avec la voiture…) ou d'un coup (un coup de feu) : les témoins regardent
    // l'auteur tant qu'il dure.
    public class ActeDelit
    {
        public Delit delit;
        public Transform auteur;    // le joueur (son corps) : ce que le témoin doit VOIR
        public Transform objet;     // ce qu'il vole (la voiture) : le voir avec l'auteur compte aussi
        public Transform victime;   // celui qui le subit (une agression) : lui ne réagit pas en témoin, il se défend
        public float debut;
        public bool fini;
        public bool denonce;        // un témoin a déjà appelé (une seule fois par acte)
        public readonly List<TemoinPnj> temoins = new List<TemoinPnj>();

        public void Finir() => Delits.Finir(this);
    }

    // Les DÉLITS et leurs TÉMOINS (Docs/Loi.md ; 2026-11-14, Benjamin : « un système de témoin, qui va servir pour un meurtre, etc. » ;
    // « un PNJ qui fait sa vie, et s'il voit le joueur il passe un coup de fil »). Comme les bruits (Bruits.Emettre) : la SOURCE déclare
    // l'acte sans savoir qui est là ; chaque PNJ (TemoinPnj) décide seul s'il le voit. Un témoin qui voit appelle (un coup de fil, en
    // geste) ; l'appel fini, le délit est DÉNONCÉ : le clan de la victime en veut au joueur (Delit.perteStatut), et `Denonce` prévient
    // le reste du jeu (le shérif, plus tard).
    public static class Delits
    {
        static readonly List<ActeDelit> enCours = new List<ActeDelit>();
        static readonly HashSet<object> connus = new HashSet<object>();   // les affaires dénoncées (la renommée, une fois chacune)
        public static IReadOnlyList<ActeDelit> EnCours => enCours;

        // Un délit dénoncé (l'acte, le témoin) : le shérif, plus tard.
        public static event System.Action<ActeDelit, TemoinPnj> Denonce;

        // Combien de délits ont été dénoncés (la partie) : pour le shérif, plus tard.
        public static int Denonces { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void RemettreAZero()
        {
            enCours.Clear();
            connus.Clear();
            Denonce = null;
            Fini = null;
            Denonces = 0;
        }

        // Une scène qui en remplace une autre (fin du tutoriel, [F10] > Charger) : les actes de l'ancienne n'ont plus d'auteur ni de témoin,
        // et le petit objet qui finissait les délits ponctuels est parti avec elle (2026-11-17, audit : un délit ponctuel restait « en
        // cours » pour toujours). Ils sont oubliés, sans prévenir `Fini` (ses abonnés étaient dans l'ancienne scène). Les dénonciations et
        // les affaires connues restent (la partie).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Brancher()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= SceneChargee;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += SceneChargee;
        }

        static void SceneChargee(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
        {
            if (mode != UnityEngine.SceneManagement.LoadSceneMode.Single) return;
            foreach (var acte in enCours) acte.fini = true;
            enCours.Clear();
        }

        // Un délit commence (il dure jusqu'à Finir).
        public static ActeDelit Commencer(Delit delit, Transform auteur, Transform objet = null)
        {
            var acte = new ActeDelit { delit = delit, auteur = auteur, objet = objet, debut = Time.time };
            enCours.Add(acte);
            return acte;
        }

        // Un délit d'un coup (un coup de feu, un meurtre) : visible pendant `duree` secondes.
        public static ActeDelit Ponctuel(Delit delit, Transform auteur, float duree = 1.5f, Transform victime = null)
        {
            var acte = Commencer(delit, auteur, victime);
            acte.victime = victime;
            Fin.Apres(acte, duree);
            return acte;
        }

        public static void Finir(ActeDelit acte)
        {
            if (acte == null || acte.fini) return;
            acte.fini = true;
            enCours.Remove(acte);
            Fini?.Invoke(acte);
        }

        // Un délit est fini (la scène d'essai des témoins écrit alors ce qu'a fait chaque témoin).
        public static event System.Action<ActeDelit> Fini;

        // Le témoin a fini son appel : le délit est dénoncé (une fois par acte).
        public static void Denoncer(ActeDelit acte, TemoinPnj temoin)
        {
            if (acte == null || acte.denonce) return;
            acte.denonce = true;
            Denonces++;
            var joueur = acte.auteur ? acte.auteur.GetComponentInChildren<Mains>() : null;
            if (!joueur) joueur = Object.FindAnyObjectByType<Mains>();
            if (joueur && acte.delit != null && acte.delit.perteStatut > 0f)
                StatutSocial.Changer(joueur, acte.delit.clanVictime, -acte.delit.perteStatut);
            // un « coup qui se sait » : la renommée monte (validé, ClansMecaniques.md bloc ★), une fois par affaire (la même voiture, la même
            // victime)
            object cle = acte.objet ? (object)acte.objet : acte;
            if (joueur && connus.Add(cle))
            {
                var r = ReglagesRanch.Charges;
                Renommee.Changer(joueur, r ? r.renommeeDelitDenonce : 1f);
            }
            Debug.Log($"Ranch : {acte.delit?.genre} dénoncé par {(temoin ? temoin.name : "?")} : {acte.delit?.clanVictime} -{acte.delit?.perteStatut}.");
            Denonce?.Invoke(acte, temoin);
        }

        // (finit un délit ponctuel après sa durée, sans MonoBehaviour à poser)
        class Fin : MonoBehaviour
        {
            static Fin instance;

            readonly List<(ActeDelit acte, float quand)> aFinir = new List<(ActeDelit, float)>();

            public static void Apres(ActeDelit acte, float duree)
            {
                if (!instance)
                {
                    instance = new GameObject("Delits (fin des actes)").AddComponent<Fin>();
                    instance.gameObject.hideFlags = HideFlags.HideInHierarchy;
                }
                instance.aFinir.Add((acte, Time.time + duree));
            }

            void Update()
            {
                for (int i = aFinir.Count - 1; i >= 0; i--)
                    if (Time.time >= aFinir[i].quand) { Finir(aFinir[i].acte); aFinir.RemoveAt(i); }
            }
        }
    }
}
