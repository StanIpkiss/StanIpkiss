using System.Collections;
using UnityEngine;

namespace Ranch
{
    // L'ESSAI DES MISSIONS DU CONTRAT DES FOX DANS LE QUARTIER (scène Assets/Ranch/Scenes/Essais/DemenagementContrat.unity ; 2026-11-28/29,
    // Benjamin : « fais le bouton TOUT LANCER » ; jamais sur la carte principale, elle a figé Unity) : un petit quartier (« Quartier
    // résidentiel », 8 « Lot »), la dette, le VRAI contrat des Fox, le patron des Fox au bord de la rue. Au Play : les Fox rachètent la dette,
    // la secrétaire donne les services (sans dialogue), puis John et le pick-up sont amenés devant la maison de la mission choisie
    // (« amener ») : l'ancienne maison du locataire (le déménagement), ou celle d'un habitant qui doit de l'argent (faire payer ; l'argent
    // se remet au patron). La console dit les maisons ; journaux Logs/Tests/ ; état dans l'inspecteur de ce panneau.
    public class EssaiDemenagementContrat : MonoBehaviour
    {
        // (Reed, 2026-11-29 : la mission des Reed refaite simple ; la dette reste aux Hill, John est amené devant le chef des Reed)
        public enum Mission { Demenagement, FairePayer, Reed }

        [Tooltip("Devant quelle maison John est amené (le bouton TOUT LANCER le règle).")]
        [SerializeField] Mission amener = Mission.Demenagement;
        [Tooltip("Le pick-up amené à côté de John.")]
        [SerializeField] Vehicule pickUp;

        [Header("État (lecture en Play)")]
        [SerializeField] string etape = "pas commencé";
        [SerializeField] int maisonDepart = -1, maisonArrivee = -1;
        [SerializeField] string maisonsDebiteurs = "";

        public void Amener(Mission m) => amener = m;

        void Start() => StartCoroutine(Lancer());

        IEnumerator Lancer()
        {
            etape = "attend la dette";
            // la dette démarre avec l'horloge : on attend qu'elle ait un montant (3 s au plus)
            for (float limite = Time.time + 3f; Time.time < limite && (!Dette.Existe || Dette.Restant <= 0);) yield return null;
            if (amener == Mission.Reed)
            {
                // la mission des Reed : la dette reste aux Hill ; John devant le chef (on lui parle pour la mission)
                yield return null;
                var chef = VolReed.Chef;
                if (!chef) { etape = "ÉCHEC : pas de chef des Reed dans la scène (prefab ChefReed, son dialogue « ChefDesReed »)"; yield break; }
                var j = Joueur.Actuel;
                if (j)
                {
                    var c = j.GetComponent<CharacterController>();
                    if (c) c.enabled = false;
                    var devant = QuartierResidentiel.AuSol(chef.position + chef.forward * 3f, chef.position.y);
                    j.transform.SetPositionAndRotation(devant + Vector3.up * 0.05f, Quaternion.LookRotation(Vector3.ProjectOnPlane(chef.position - devant, Vector3.up)));
                    if (c) c.enabled = true;
                }
                etape = "en cours : parle au chef des Reed (« Les Hill me tiennent avec ma dette. »), récupère le pick-up, ramène-le dans l'anneau jaune";
                Debug.Log($"Ranch : essai des Reed : John devant le chef — {etape}.", this);
                yield break;
            }
            if (!ContratFox.Racheter()) { etape = "ÉCHEC : les Fox n'ont pas pu racheter la dette (voir la console)"; Debug.LogWarning("Ranch : essai du contrat : rachat impossible (dette ? contrat ?).", this); yield break; }
            ContratFox.DonnerServices();
            maisonDepart = ContratFox.DemenagementDepart;
            maisonArrivee = ContratFox.DemenagementArrivee;
            maisonsDebiteurs = string.Join(", ", ContratFox.MaisonsDebiteurs);
            int maison = amener == Mission.FairePayer ? (ContratFox.MaisonsDebiteurs.Count > 0 ? ContratFox.MaisonsDebiteurs[0] : -1) : maisonDepart;
            var lot = QuartierResidentiel.Lot(maison);
            if (!lot) { etape = $"ÉCHEC : pas de maison pour « {amener} » (voir la console : prefabs dans ReglagesRanch ?)"; yield break; }
            yield return null;
            // John sur le trottoir devant la maison, face à elle ; le pick-up garé à côté, dans la rue
            var joueur = Joueur.Actuel;
            if (joueur)
            {
                var controleur = joueur.GetComponent<CharacterController>();
                if (controleur) controleur.enabled = false;
                joueur.transform.SetPositionAndRotation(QuartierResidentiel.Trottoir(lot) + Vector3.up * 0.05f, Quaternion.LookRotation(-lot.forward, Vector3.up));
                if (controleur) controleur.enabled = true;
            }
            if (pickUp)
            {
                Vector3 rue = lot.TransformPoint(new Vector3(4f, 0f, 14f));
                pickUp.Restaurer(QuartierResidentiel.AuSol(rue, lot.position.y) + Vector3.up * 0.05f, Quaternion.LookRotation(lot.right, Vector3.up), -1);
            }
            etape = amener == Mission.FairePayer
                ? $"en cours : faire payer les habitants (maisons {maisonsDebiteurs}), puis rapporter l'argent au patron (au bout de la rue)"
                : $"en cours : déménager de la maison {maisonDepart} à la maison {maisonArrivee}";
            Debug.Log($"Ranch : essai du contrat (quartier) : John devant la maison n° {maison} ({lot.name}) — {etape}.", this);
        }
    }
}
