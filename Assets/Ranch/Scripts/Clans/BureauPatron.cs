using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Le BUREAU d'un patron de clan (2026-11-13, Benjamin : « la secrétaire va dans le bureau du patron, on la suit ; une fois qu'on entre,
    // elle retourne à son poste » ; Docs/ContratFox.md). Sur l'intérieur (prefab InterieurAgenceFox) :
    //  - Accompagner(pnj, joueur) (carte de dialogue « Accompagner le joueur chez le patron ») : le PNJ suit le chemin jusqu'au bureau ;
    //    dès que le joueur est DANS le bureau, il refait le chemin à l'envers jusqu'à son poste, et le dialogue du patron (le PNJ qui
    //    parle, posé dans le bureau) démarre. Le joueur ne suit pas (plus de `distanceAbandon` m) : le PNJ revient.
    //  (Plus de porte invisible : retirée le 2026-11-13, Benjamin : « elle sert à rien ».)
    // Les PNJ glissent (pas encore d'animations de marche, Docs/Pnj.md).
    public class BureauPatron : MonoBehaviour
    {
        public static readonly List<BureauPatron> Tous = new List<BureauPatron>();

        [Tooltip("Le clan du patron (pour plus tard : les Hill et les Reed auront le leur).")]
        [SerializeField] Clan clan = Clan.Fox;
        [Tooltip("Le chemin du poste de la secrétaire jusque dans le bureau (dans l'ordre).")]
        [SerializeField] Transform[] chemin;
        [Tooltip("Le bureau, dans le repère de cet objet : centre et taille de la pièce (le joueur y est-il ?).")]
        [SerializeField] Vector3 centreBureau = new Vector3(0f, 1.2f, 8.25f);
        [SerializeField] Vector3 tailleBureau = new Vector3(11.6f, 2.4f, 3.3f);
        [Tooltip("Le joueur ne suit pas : plus loin que ça (m) du PNJ, la visite est abandonnée.")]
        [SerializeField] float distanceAbandon = 25f;
        [Tooltip("Le PNJ rentre à son poste : au plus tard après ces secondes, la visite est finie (coincé en route), on peut en refaire une.")]
        [SerializeField, Min(1f)] float retourMax = 20f;
        [Tooltip("L'aller : au plus tard après ces secondes (PNJ coincé en route, ou joueur qui n'entre pas dans le bureau), la visite est " +
                 "abandonnée et le PNJ rentre à son poste.")]
        [SerializeField, Min(1f)] float allerMax = 60f;

        public Clan Clan => clan;
        bool visite;

        void OnEnable() => Tous.Add(this);

        // L'intérieur désactivé en pleine visite (2026-11-17, relecture) : la visite est arrêtée et finie (sinon `visite` restait vrai et
        // plus personne ne pouvait accompagner le joueur).
        void OnDisable()
        {
            Tous.Remove(this);
            StopAllCoroutines();
            visite = false;
        }

        public static BureauPatron PlusProche(Vector3 position, Clan clan)
        {
            BureauPatron meilleur = null;
            float d = float.MaxValue;
            foreach (var b in Tous)
            {
                if (b.clan != clan) continue;
                float e = (b.transform.position - position).sqrMagnitude;
                if (e < d) { d = e; meilleur = b; }
            }
            return meilleur;
        }

        public bool Dedans(Vector3 position)
        {
            var local = transform.InverseTransformPoint(position) - centreBureau;
            return Mathf.Abs(local.x) <= tailleBureau.x / 2f && Mathf.Abs(local.y) <= tailleBureau.y / 2f && Mathf.Abs(local.z) <= tailleBureau.z / 2f;
        }

        public void Accompagner(Transform pnj, Mains mains)
        {
            if (visite || !pnj || !mains) return;
            StartCoroutine(Visite(pnj, mains));
        }

        static Vector3 PositionJoueur(Mains mains) => mains.Joueur ? mains.Joueur.transform.position : mains.transform.position;

        // La visite ne donne que des ORDRES au corps (CorpsPnj, la base des déplacements : marche, virages, portes, conversation…).
        IEnumerator Visite(Transform pnj, Mains mains)
        {
            var corps = CorpsPnj.De(pnj);
            if (!corps)
            {
                Debug.LogWarning($"Ranch : {pnj.name} n'a pas de corps (CorpsPnj) : il ne peut pas accompagner le joueur chez le patron.", this);
                yield break;
            }
            visite = true;
            Vector3 poste = pnj.position;
            Vector3 faceAuPoste = corps.Avant;

            // 1. elle y va (le joueur suit) ; 2. elle attend qu'il entre. Les deux ensemble : `allerMax` secondes au plus (2026-11-17,
            // relecture : sans délai, un PNJ coincé ou un joueur resté à la porte gardaient la visite ouverte pour toujours). Le PNJ ou le
            // joueur disparus : abandon aussi.
            var aller = new List<Vector3>();
            foreach (var point in chemin) if (point) aller.Add(point.position);
            corps.SuivreChemin(aller);
            float limiteAller = Time.time + allerMax;
            bool Abandonner() => !pnj || !corps || !mains || Time.time > limiteAller
                                 || Vector3.Distance(PositionJoueur(mains), pnj.position) > distanceAbandon;
            bool abandon;
            while (!(abandon = Abandonner()) && !corps.Arrive) yield return null;
            if (!abandon)
                while (!(abandon = Abandonner()) && !Dedans(PositionJoueur(mains))) yield return null;
            if (abandon && Time.time > limiteAller)
                Debug.LogWarning($"Ranch : visite chez le patron abandonnée après {allerMax:0} s (PNJ pas arrivé, ou joueur pas entré dans le bureau).", this);
            if (!pnj || !corps)
            {
                visite = false;
                yield break;
            }
            // 3. elle retourne à son poste (par le chemin à l'envers) ; le patron parle
            var retour = new List<Vector3>();
            for (int i = aller.Count - 2; i >= 0; i--) retour.Add(aller[i]);
            retour.Add(poste);
            corps.SuivreChemin(retour, faceAuPoste);
            if (!abandon)
            {
                yield return new WaitForSeconds(0.4f);
                var patron = Patron(pnj);
                if (patron && !MenuDialogue.Ouverte) patron.Aborder(mains);   // c'est lui qui parle le premier (sans « être tout près »)
                else if (!patron) Debug.LogWarning("Ranch : aucun PNJ qui parle dans le bureau du patron (poser le PatronFox dans la pièce).", this);
            }
            // elle rentre à son poste ; coincée en route (porte, obstacle) ou disparue, la visite se termine quand même au bout de
            // `retourMax` secondes (2026-11-17, audit : sans délai, `visite` restait vrai et plus personne ne pouvait accompagner le joueur)
            float limite = Time.time + retourMax;
            while (pnj && corps && !corps.Arrive && Time.time < limite) yield return null;
            if (pnj && corps && !corps.Arrive)
                Debug.LogWarning($"Ranch : {pnj.name} n'est pas revenu(e) à son poste en {retourMax:0} s : visite terminée quand même.", this);
            visite = false;
        }

        // Le patron : le PNJ qui parle posé dans le bureau (pas celui qui accompagne).
        VendeurMenu Patron(Transform accompagnateur)
        {
            foreach (var v in FindObjectsByType<VendeurMenu>(FindObjectsSortMode.None))
                if (v.transform != accompagnateur && Dedans(v.transform.position)) return v;
            return null;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(1f, 0.6f, 0.1f, 0.35f);
            Gizmos.DrawCube(centreBureau, tailleBureau);
            Gizmos.matrix = Matrix4x4.identity;
            Gizmos.color = Color.yellow;
            for (int i = 0; chemin != null && i < chemin.Length - 1; i++)
                if (chemin[i] && chemin[i + 1]) Gizmos.DrawLine(chemin[i].position, chemin[i + 1].position);
        }
    }
}
