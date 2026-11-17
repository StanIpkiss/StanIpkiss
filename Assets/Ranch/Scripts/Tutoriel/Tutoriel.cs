using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Ranch
{
    // Le tutoriel : joue les étapes une par une (voir EtapesTutoriel.cs). Chaque étape fait parler
    // un personnage, affiche un objectif avec un marqueur sur la cible, puis attend que le joueur
    // l'ait atteint. [F9] passe l'étape en cours (elle règle d'abord ce que la suite attend).
    // Pendant le tutoriel, pas de reproduction naturelle et les bêtes ne peuvent pas mourir.
    // (passe après les autres scripts : son Start règle le départ une fois leurs Start faits)
    [DefaultExecutionOrder(1000)]
    public class Tutoriel : MonoBehaviour
    {
        // Les étapes, dans l'ordre : pour réordonner, ajouter ou retirer une étape, c'est ici.
        static List<EtapeTutoriel> Etapes() => new List<EtapeTutoriel>
        {
            new EtapeEau(),
            new EtapeNourrir(),
            new EtapeFoin(),
            new EtapeVelage(),
            new EtapeVenteVeau(),
            new EtapeParcelle(),
            new EtapeAchatVeau(),
            new EtapeTroupeau(),
            new EtapeFin(),
        };

        public const string Walt = "Walt";
        public const string Beck = "Beck";

        [SerializeField] internal ReglagesRanch reglages;
        [SerializeField] internal InterfaceTutoriel ui;
        [SerializeField] internal MarqueurObjectif marqueur;

        [Header("Le ranch")]
        [SerializeField] internal Mains mains;
        [Tooltip("L'horloge : l'heure est figée pendant le tutoriel (les commerces ne ferment pas en plein milieu).")]
        [SerializeField] internal Temps temps;
        [SerializeField] internal Seau seau;
        [SerializeField] internal Transform source;
        [SerializeField] internal Abreuvoir abreuvoir;
        [SerializeField] internal Ratelier ratelier;
        [SerializeField] internal Paturage ranch;
        [SerializeField] internal Paturage parcelle;
        [SerializeField] internal Barriere barriere;
        [SerializeField] internal Grange grange;
        [SerializeField] internal Brouette brouette;
        [SerializeField] internal Camionnette pickUp;
        [SerializeField] internal Remorque remorque;
        [SerializeField] internal Bovin vache;
        [Tooltip("Prefab de la bête (pour le veau, si on passe l'étape d'achat).")]
        [SerializeField] internal Bovin modele;

        [Header("La ville")]
        [SerializeField] internal MarchandFoin marchandFoin;
        [SerializeField] internal Fournisseur tasFoin;
        [SerializeField] internal Acheteur acheteur;
        [SerializeField] internal MenuMarche marche;
        [SerializeField] internal Transform marchandBetes;
        [SerializeField] internal VenteParcelle agence;

        [Header("Personnages")]
        [SerializeField] internal Transform walt;
        [Tooltip("Le pick-up noir de Beck (caché jusqu'à la fin).")]
        [SerializeField] internal Transform pickUpBeck;
        [Tooltip("Où le pick-up de Beck s'arrête.")]
        [SerializeField] internal Transform arretBeck;
        [SerializeField] internal GameObject beck;

        // Le veau né au vêlage, puis celui acheté au marchand de bêtes.
        internal Bovin veau;
        internal Bovin veauAchete;

        List<EtapeTutoriel> etapes;
        int index = -1;

        internal Transform Joueur => mains.Joueur.transform;

        IEnumerator Start()
        {
            Bovin.ReproductionNaturelle = false;
            Bovin.GestationEnPause = true;
            Bovin.Immortelles = true;
            Bovin.EvasionsPossibles = false;
            // L'heure ne tourne pas pendant le tutoriel : il ne peut pas être bloqué par un commerce fermé ou par minuit.
            if (!temps) temps = FindAnyObjectByType<Temps>();
            if (temps) temps.HeureFigee = true;
            // Le départ du tutoriel est réglé DANS ce Start, pas une image plus tard (2026-11-17, audit : réglé une image après, il tombait
            // en même temps que la reprise d'une sauvegarde (Sauvegarde.Start) et pouvait écraser l'argent, la grange et la vache qu'elle
            // venait de remettre). Les autres Start (stock de départ de la grange…) sont déjà passés : ce script est réglé pour passer
            // après eux (DefaultExecutionOrder). La sauvegarde, elle, relit son fichier une image plus tard : elle passe donc toujours
            // après, et c'est elle qui gagne. (Sauvegarde.Reprise ne suffit pas : il n'est vrai que pendant la reprise, qui peut tenir
            // dans une seule image.)
            Argent.Restaurer(reglages.argentDepartTutoriel);
            // Un peu de foin dans la grange pour le premier repas (étape « nourrir »).
            grange.Contenu.quantite = 0f;
            grange.AjouterAuStock(tasFoin.Nourriture, reglages.stockDepartTutoriel, 0f);
            vache.RendrePleine(vache.MinutesGestation);
            marchandFoin.ImposerPrix(reglages.prixFoinTutoriel);
            agence.ImposerPrix(reglages.prixParcelleTutoriel);
            marche.ImposerPrixVeaux(reglages.prixJeuneVeauTutoriel);
            pickUpBeck.gameObject.SetActive(false);
            beck.SetActive(false);

            // Une image : tout le monde a fini de se mettre en place avant la première étape (comme avant).
            yield return null;
            etapes = Etapes();
            EtapeSuivante();
        }

        void OnDestroy()
        {
            Bovin.ReproductionNaturelle = true;
            Bovin.GestationEnPause = false;
            Bovin.Immortelles = false;
            Bovin.EvasionsPossibles = true;
            if (temps) temps.HeureFigee = false;
        }

        void Update()
        {
            var clavier = Keyboard.current;
            if (etapes == null || index >= etapes.Count - 1 || clavier == null || !clavier[reglages.touchePasserEtape].wasPressedThisFrame) return;
            // Passer : on arrête l'étape en cours (et ses dialogues), elle règle ce que la suite attend.
            StopAllCoroutines();
            dialogue = null;
            repliquesAVenir.Clear();
            etapes[index].Passer();
            EtapeSuivante();
        }

        void EtapeSuivante()
        {
            index++;
            if (index >= etapes.Count)
            {
                // Tutoriel terminé : la journée reprend son cours.
                if (temps) temps.HeureFigee = false;
                return;
            }
            etapes[index].tuto = this;
            StartCoroutine(Jouer(etapes[index]));
        }

        IEnumerator Jouer(EtapeTutoriel etape)
        {
            yield return etape.Jouer();
            EtapeSuivante();
        }

        // ───── Outils pour les étapes ─────

        internal void Objectif(string texte, Transform cible)
        {
            ui.Objectif(texte);
            marqueur.Suivre(cible);
        }

        readonly Queue<(string qui, string replique)> repliquesAVenir = new Queue<(string, string)>();
        Coroutine dialogue;

        // Les répliques défilent en parallèle : l'étape continue tout de suite (objectif affiché, le joueur
        // peut agir). De nouvelles répliques remplacent celles pas encore dites ; la réplique affichée finit
        // juste son court temps de lecture. La dernière reste affichée.
        internal IEnumerator Parler(string qui, params string[] repliques)
        {
            repliquesAVenir.Clear();
            foreach (var replique in repliques) repliquesAVenir.Enqueue((qui, replique));
            if (dialogue == null) dialogue = StartCoroutine(Defiler());
            yield break;
        }

        // Pour la fin : on attend que tout soit dit.
        internal IEnumerator ParlerJusquauBout(string qui, params string[] repliques)
        {
            yield return Parler(qui, repliques);
            while (dialogue != null) yield return null;
        }

        IEnumerator Defiler()
        {
            while (repliquesAVenir.Count > 0)
            {
                var (qui, replique) = repliquesAVenir.Dequeue();
                ui.Dire(qui, replique);
                yield return new WaitForSeconds(Mathf.Clamp(1f + replique.Length * 0.03f, 1.5f, 4f));
            }
            dialogue = null;
        }

        internal IEnumerator Attendre(Func<bool> condition)
        {
            while (!condition()) yield return null;
        }

        // Le tutoriel ne doit jamais bloquer faute d'argent : Walt avance ce qui manque.
        internal IEnumerator AvancerSiBesoin(int prix)
        {
            int manque = prix - Argent.Solde;
            if (manque <= 0) yield break;
            yield return Parler(Walt, $"Il te manque {manque} €. Tiens, je te les avance, tu me les rendras plus tard.");
            Argent.Preter(manque);
        }

        internal static bool Proches(Transform a, Transform b, float distance) =>
            a && b && Vector3.Distance(a.position, b.position) <= distance;
    }
}
