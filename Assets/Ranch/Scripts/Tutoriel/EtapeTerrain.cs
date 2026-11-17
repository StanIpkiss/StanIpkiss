using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // La suite du tutoriel (carte principale), 1re étape : John arrive CHEZ STANLEY (repère « DepartChezStanley »), Stanley lui parle et lui
    // DONNE le terrain d'en face, de l'autre côté du chemin (2026-11-17, Benjamin ; plus d'achat ni de pancarte, plus de passage chez les
    // Fox pour ce terrain-là) : à la fin du dialogue, la clôture monte et la maison sort du sol (PanneauTerrain.AcheterGratuitement). John
    // repart de zéro (inventaire vidé) et reçoit de quoi acheter le reste (seau, panier, sac, poule). Sans Stanley relié (« stanley »
    // vide) : pas de dialogue, le terrain est donné tout de suite. C'est la première étape de la suite : elle ne commence que si la carte
    // s'est ouverte à la fin du tutoriel (« seulementApresLeTutoriel »). Réussie dès que le terrain est à lui.
    public class EtapeTerrain : EtapeAvecStanley
    {
        [Header("Le terrain")]
        [Tooltip("Le terrain donné (son PanneauTerrain : clôture et maison) ; sa pancarte n'est plus montrée.")]
        [SerializeField] PanneauTerrain panneau;
        [Tooltip("Euros donnés à John au tout début de l'étape (110 : le seau, le panier, le sac et la poule).")]
        [SerializeField, Min(0)] int argentRecu = 110;
        [Tooltip("Coché : l'inventaire est vidé au début de l'étape. Décoché (le tutoriel du 2026-11-17 : les achats sont faits AVANT, en ville " +
                 "avec Stanley) : John garde ce qu'il a acheté.")]
        [SerializeField] bool viderInventaire = true;

        [Header("Stanley donne le terrain")]
        [Tooltip("Au-delà de ces mètres de Stanley, John « s'en va » : Stanley l'interpelle et le dialogue l'attend.")]
        [SerializeField, Min(1f)] float distanceEcoute = 12f;
        [Tooltip("Le dialogue (prototype, à réécrire) : après la dernière réplique, le terrain d'en face est à John.")]
        [SerializeField] Replique[] paroles =
        {
            new Replique("Stanley", "Te voilà, fiston. Ils ne t'ont pas trop secoué, les Hill ?"),
            new Replique("John", "Ça va, papa. Ils voulaient juste me faire peur."),
            new Replique("Stanley", "Écoute-moi. Le terrain d'en face, de l'autre côté du chemin : il est à toi."),
            new Replique("Stanley", "Ce n'est pas grand-chose. Une petite maison, de quoi élever quelques poules. Mais c'est un début."),
            new Replique("John", "Merci, papa. Je vais en faire quelque chose."),
            new Replique("Stanley", "Va voir ta maison. Il y a un ordinateur pour gérer tout ça."),
        };
        [Tooltip("John s'éloigne pendant que Stanley parle.")]
        [SerializeField] Replique[] interpellations =
        {
            new Replique("Stanley", "Attends, John, je n'ai pas fini."),
        };

        protected override void Debloquer()
        {
            // Tout est permis dans la carte (les restrictions du tutoriel de la ferme ne la suivent pas).
            ActionsJoueur.ToutPermettre();
            if (viderInventaire) ViderLInventaire();
            if (argentRecu > 0)
            {
                // Un prêt (hors du bilan de la journée) : de l'argent pour démarrer, pas un gain.
                Argent.Preter(argentRecu);
                mains.Inventaire.Annoncer($"Tu reçois {argentRecu} €");
            }
        }

        // Stanley parle, puis le terrain est donné. Avec son DIALOGUE (DialoguePnj sur Stanley, écrit dans « Ranch > Dialogues » ; 2026-11-17,
        // Benjamin : « change le système de dialogue du tuto avec celui actuel ») : il aborde John dès qu'il est près de lui, et c'est la
        // carte Faire… « Donner Ton terrain au joueur » qui le donne ; conversation fermée avant : John lui reparle avec [E] (la boussole
        // mène à lui). Sans dialogue sur Stanley : les répliques « paroles » (l'ancien affichage), puis le terrain.
        protected override IEnumerator Deroulement()
        {
            var dialogue = stanley ? stanley.GetComponentInChildren<DialoguePnj>() : null;
            if (dialogue && dialogue.PeutParler)
            {
                bool aborde = false;
                while (!Reussie())
                {
                    if (!aborde && !DialoguePnj.UnDialogueEnCours && PresDeStanley(distanceAbord))
                    {
                        aborde = true;
                        Debug.Log("Ranch : tutoriel : Stanley aborde John (son dialogue).", this);
                        dialogue.Interagir(mains);
                    }
                    yield return null;
                }
                yield break;
            }
            if (stanley && paroles != null && paroles.Length > 0)
            {
                yield return Dire(paroles, () => PresDeStanley(distanceEcoute), interpellations);
                ui.Taire();
            }
            Donner();
        }

        [Tooltip("Avec son dialogue : Stanley aborde John quand il est à moins de ces mètres de lui (une fois).")]
        [SerializeField, Min(1f)] float distanceAbord = 5f;

        // Le terrain est donné (par le dialogue ou [F9]) : retenu ici, pas seulement sur la pancarte (2026-11-17 : la pancarte n'existe plus
        // dans la carte ; sans elle, l'étape se croyait finie dès le départ et Stanley ne parlait pas).
        bool donne;

        void Donner()
        {
            if (donne) return;
            donne = true;
            if (panneau && !panneau.Achete) panneau.AcheterGratuitement();
            mains.Inventaire.Annoncer("Stanley t'offre ce terrain !");
        }

        protected override bool PremiereDeLaSuite => true;

        // Pour le dialogue : le terrain de cette étape (celle de la scène).
        public static EtapeTerrain Courante => FindFirstObjectByType<EtapeTerrain>();
        public bool TerrainDonne => donne || (panneau && panneau.Achete);
        public void DonnerParLeDialogue() => Donner();

        protected override bool Reussie() => TerrainDonne;

        protected override string Mission => stanley && stanley.GetComponentInChildren<DialoguePnj>() && !DialoguePnj.UnDialogueEnCours
            ? "Parler à Stanley" : "Écouter Stanley";

        // La boussole montre Stanley pendant qu'il parle.
        protected override bool BoussoleVisible => stanley;

        protected override Vector3 But => stanley ? stanley.position : panneau ? panneau.transform.position : joueur.transform.position;

        protected override void Passer() => Donner();
    }

    // Ce que les dialogues du tutoriel peuvent vérifier et faire (cartes Si… / Faire… de « Ranch > Dialogues », catégorie « Le tutoriel »).
    public static class DialoguesTutoriel
    {
        // (la condition « Ton terrain est déjà au joueur » est retirée du catalogue le 2026-11-17 : c'est Stanley qui le donne, il n'y a
        // pas de cas « déjà donné » ; la fonction reste, sans étiquette, tant qu'un ancien .yarn l'appelle : sans elle, le projet de
        // dialogues ne se compilerait plus)
        [Yarn.Unity.YarnFunction("terrain_donne")]
        public static bool TerrainDonne()
        {
            var etape = EtapeTerrain.Courante;
            return !etape || etape.TerrainDonne;
        }

        [Yarn.Unity.YarnCommand("donner_terrain"), ActionDialogue("Donner Ton terrain au joueur (la clôture monte, la maison sort du sol)", Categorie = "Le tutoriel")]
        public static void DonnerTerrain()
        {
            var etape = EtapeTerrain.Courante;
            if (etape) etape.DonnerParLeDialogue();
        }
    }
}
