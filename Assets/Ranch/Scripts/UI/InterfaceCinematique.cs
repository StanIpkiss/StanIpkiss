using System.Collections;
using TMPro;
using UnityEngine;

namespace Ranch
{
    // L'affichage d'une cinématique : deux bandes noires (haut et bas) qui entrent et sortent, la réplique du
    // personnage en bas (son nom, puis le texte qui s'écrit lettre par lettre), une petite flèche quand on attend le
    // joueur, et un écran noir pour les fondus.
    public class InterfaceCinematique : MonoBehaviour
    {
        [SerializeField] RectTransform bandeHaut;
        [SerializeField] RectTransform bandeBas;
        [SerializeField] GameObject panneauReplique;
        [SerializeField] TMP_Text nom;
        [SerializeField] TMP_Text texte;
        [Tooltip("La flèche qui clignote quand la réplique attend le joueur.")]
        [SerializeField] GameObject suite;
        [SerializeField] CanvasGroup ecranNoir;
        [Tooltip("Le titre (le nom du jeu) qui apparaît sur l'écran noir, et sa ligne en dessous.")]
        [SerializeField] CanvasGroup groupeTitre;
        [SerializeField] TMP_Text titre;
        [SerializeField] TMP_Text sousTitre;

        [Tooltip("Hauteur des bandes noires (unités de l'interface).")]
        [SerializeField, Min(0f)] float hauteurBandes = 90f;
        [Tooltip("Secondes pour que les bandes entrent ou sortent.")]
        [SerializeField, Min(0.01f)] float dureeBandes = 0.6f;
        [Tooltip("Lettres écrites par seconde.")]
        [SerializeField, Min(1f)] float lettresParSeconde = 45f;

        float bandes, bandesVoulues;
        float lettres;
        bool attend;

        // La réplique est entièrement écrite.
        public bool ToutEcrit => texte.maxVisibleCharacters >= texte.textInfo.characterCount;

        void Awake()
        {
            Taire();
            Bandes(false, immediat: true);
            ecranNoir.alpha = 0f;
            ecranNoir.gameObject.SetActive(false);
            if (groupeTitre)
            {
                groupeTitre.alpha = 0f;
                groupeTitre.gameObject.SetActive(false);
            }
        }

        // Le titre apparaît en fondu par-dessus l'écran noir (« sous » : la ligne en dessous, vide pour aucune).
        public IEnumerator Titre(string texteTitre, string sous, float duree)
        {
            if (!groupeTitre) yield break;
            titre.text = Langue.T(texteTitre);
            if (sousTitre) sousTitre.text = Langue.T(sous ?? "");
            groupeTitre.gameObject.SetActive(true);
            for (float t = 0f; t < duree; t += Time.deltaTime)
            {
                groupeTitre.alpha = Mathf.SmoothStep(0f, 1f, t / duree);
                yield return null;
            }
            groupeTitre.alpha = 1f;
        }

        public void Bandes(bool visibles, bool immediat = false)
        {
            bandesVoulues = visibles ? 1f : 0f;
            if (immediat) bandes = bandesVoulues;
            PlacerBandes();
        }

        // « attendre » : la flèche clignote une fois la réplique écrite (le joueur la passe).
        public void Dire(string qui, string replique, bool attendre)
        {
            panneauReplique.SetActive(true);
            nom.text = Langue.T(qui);
            texte.text = Langue.T(replique);
            texte.maxVisibleCharacters = 0;
            texte.ForceMeshUpdate();
            lettres = 0f;
            attend = attendre;
            suite.SetActive(false);
        }

        // Toute la réplique d'un coup (le joueur est pressé).
        public void EcrireTout() => lettres = texte.textInfo.characterCount;

        public void Taire()
        {
            panneauReplique.SetActive(false);
            attend = false;
        }

        public void Noir(float opacite)
        {
            ecranNoir.alpha = opacite;
            ecranNoir.gameObject.SetActive(opacite > 0f);
        }

        public IEnumerator Fondu(float vers, float duree)
        {
            float depart = ecranNoir.alpha;
            ecranNoir.gameObject.SetActive(true);
            for (float t = 0f; t < duree; t += Time.deltaTime)
            {
                ecranNoir.alpha = Mathf.Lerp(depart, vers, Mathf.SmoothStep(0f, 1f, t / duree));
                yield return null;
            }
            Noir(vers);
        }

        void Update()
        {
            bandes = Mathf.MoveTowards(bandes, bandesVoulues, Time.deltaTime / dureeBandes);
            PlacerBandes();
            if (!panneauReplique.activeSelf) return;
            lettres += lettresParSeconde * Time.deltaTime;
            texte.maxVisibleCharacters = Mathf.FloorToInt(lettres);
            suite.SetActive(attend && ToutEcrit && Mathf.Repeat(Time.time, 1f) < 0.6f);
        }

        void PlacerBandes()
        {
            float hauteur = hauteurBandes * Mathf.SmoothStep(0f, 1f, bandes);
            bandeHaut.sizeDelta = new Vector2(bandeHaut.sizeDelta.x, hauteur);
            bandeBas.sizeDelta = new Vector2(bandeBas.sizeDelta.x, hauteur);
        }
    }
}
