using UnityEngine;

namespace Ranch
{
    // LE RECRUTEMENT DANS LA CARTE (2026-11-26, Benjamin : « on peut recruter n'importe quel PNJ » ; « quand on le recrute, il ne fait plus ce
    // qu'il faisait avant » ; Docs/Employes.md) : au lancement d'une scène, chaque HABITANT (un PNJ qui vit sa vie : CerveauPnj) qui n'a pas de
    // dialogue à lui (pas de métier : ni commerçant, ni banquier…) devient un candidat : on lui parle ([E]), et c'est le dialogue du recrutement
    // (ReglagesRanch > Employés > Dialogue Recrutement : « CandidatEmploye », jamais retouché). Un employé sans dialogue (l'ancien Marcel)
    // passe aussi par lui. Jamais un homme des Hill (sa fiche : clan Hill). Embauché, sa vie d'habitant s'arrête (Employe : son cerveau est coupé) ; renvoyé, elle reprend.
    // Rien n'est enregistré dans la scène : tout se pose au Play.
    public class RecrutementPnj : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Brancher() => PoseAutomatique.Abonner<RecrutementPnj>("Recrutement des PNJ", scene => FindAnyObjectByType<Mains>() != null);

        // Le PNJ peut-il être recruté ? (un habitant sans métier)
        public static bool Candidat(Component cerveau)
        {
            if (!cerveau || cerveau.GetComponentInParent<RoutineCommercant>() || cerveau.GetComponentInParent<Employe>()) return false;
            // un « vendeur » sans boutique (le promeneur) est un habitant comme un autre (2026-11-27 : [E] ne faisait rien sur lui)
            var vendeur = cerveau.GetComponentInParent<VendeurMenu>();
            if (vendeur && vendeur.ABoutique) return false;
            var apparence = cerveau.GetComponentInChildren<ApparencePnj>(true);
            if (apparence && apparence.Profil && apparence.Profil.dialogue) return false;   // il a son propre dialogue : un métier
            if (!Recrutable(cerveau)) return false;
            var dialogue = cerveau.GetComponentInChildren<DialoguePnj>(true);
            return !dialogue || dialogue.Noeud == NoeudRecrutement;
        }

        // Un homme des Hill ne se recrute jamais (2026-11-26, Benjamin : « évidemment ») ; les autres clans : à décider (ce qui changerait).
        public static bool Recrutable(Component pnj)
        {
            if (!pnj || pnj.GetComponentInParent<HommeDeMain>()) return false;
            var apparence = pnj.GetComponentInChildren<ApparencePnj>(true);
            if (!apparence) apparence = pnj.GetComponentInParent<ApparencePnj>();
            return !(apparence && apparence.Profil && apparence.Profil.clan == Clan.Hill);
        }

        static string NoeudRecrutement => ReglagesRanch.Charges && ReglagesRanch.Charges.dialogueRecrutement ? ReglagesRanch.Charges.dialogueRecrutement.Titre : "CandidatEmploye";

        void Start()
        {
            var r = ReglagesRanch.Charges;
            var graphe = r ? r.dialogueRecrutement : null;
            if (!graphe || !graphe.projet)
            {
                Debug.LogWarning("Ranch : recrutement : pas de dialogue du recrutement (ReglagesRanch > Employés > Dialogue Recrutement) : les habitants ne se recrutent pas.", this);
                return;
            }
            int habitants = 0, anciens = 0;
            // les habitants : ceux qui ont un cerveau, et ceux qui flânent (le promeneur, 2026-11-27)
            var vivants = new System.Collections.Generic.List<Component>();
            vivants.AddRange(FindObjectsByType<CerveauPnj>(FindObjectsSortMode.None));
            foreach (var f in FindObjectsByType<FlanerPnj>(FindObjectsSortMode.None)) if (!f.GetComponent<CerveauPnj>()) vivants.Add(f);
            foreach (var cerveau in vivants)
            {
                if (!Candidat(cerveau)) continue;
                var pnj = cerveau.gameObject;
                var dialogue = pnj.GetComponent<DialoguePnj>();
                if (!dialogue) dialogue = pnj.AddComponent<DialoguePnj>();
                dialogue.Regler(graphe.projet, graphe.Titre);
                if (!pnj.GetComponentInChildren<Collider>(true))
                {
                    // de quoi le viser ([E])
                    var capsule = pnj.AddComponent<CapsuleCollider>();
                    capsule.radius = 0.35f;
                    capsule.height = 1.8f;
                    capsule.center = new Vector3(0f, 0.9f, 0f);
                }
                var employe = pnj.GetComponent<Employe>();
                if (!employe) employe = pnj.AddComponent<Employe>();
                employe.Preparer(dialogue.Nom);
                habitants++;
            }
            // un employé posé à part (l'ancien Marcel) : le même dialogue, plus l'ancienne conversation écrite dans le code
            foreach (var employe in FindObjectsByType<Employe>(FindObjectsSortMode.None))
            {
                if (employe.DuVoisin || employe.GetComponentInChildren<DialoguePnj>(true)) continue;
                employe.gameObject.AddComponent<DialoguePnj>().Regler(graphe.projet, graphe.Titre);
                anciens++;
            }
            Debug.Log($"Ranch : recrutement : {habitants} habitant(s) et {anciens} employé(s) à part peuvent être recrutés (dialogue « {graphe.Titre} »).", this);
        }
    }
}
