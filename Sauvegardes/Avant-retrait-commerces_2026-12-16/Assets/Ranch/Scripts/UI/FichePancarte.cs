using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Ranch
{
    // La pancarte tenue en main : une planche verticale devant le joueur (enfant de la caméra),
    // avec un texte écrit dessus (canvas dans le monde) : le pâturage, ses bêtes sur le max,
    // puis les bêtes, quelques-unes à la fois : la molette fait défiler la liste. Pour un poulailler :
    // ses poules sur le max, les œufs dans les nids, ses mangeoires et abreuvoirs, puis les poules. Ou la fiche d'un cheval de box (PlancheCheval).
    // Pour TOUTES les pancartes : la planche se lève depuis les mains (elle monte, s'agrandit un peu, se penche légèrement) et flotte doucement comme portée à
    // deux mains, et toute l'interface du joueur (argent, heure, inventaire, boussole, viseur) est cachée tant qu'on la tient. La caméra, elle, plonge (voir Pancarte).
    public class FichePancarte : MonoBehaviour
    {
        [SerializeField] ReglagesRanch reglages;
        [Tooltip("La planche tenue en main (cachée quand on ne tient rien).")]
        [SerializeField] GameObject pancarteEnMain;
        [SerializeField] TMP_Text texte;
        [Tooltip("Nombre de bêtes écrites à la fois sur la pancarte.")]
        [SerializeField, Min(1)] int betesVisibles = 4;
        [Header("Fiche du cheval : elle est dense, on la lit de plus près")]
        [Tooltip("Où elle se tient devant la caméra (x, y, z) : plus z est petit, plus elle est grande à l'écran ; y la monte ou la descend.")]
        [SerializeField] Vector3 positionFicheCheval = new Vector3(0f, -0.01f, 0.43f);
        [Tooltip("Degrés dont elle penche : à 0, elle fait face à la caméra.")]
        [SerializeField, Range(0f, 20f)] float inclinaisonFicheCheval = 2f;

        readonly List<Bovin> betes = new List<Bovin>();
        Paturage paturage;
        Poulailler poulailler;
        int premiere;
        // Le mode « cheval » : la fiche d'un cheval de box (écrite par PlancheCheval).
        Cheval cheval;

        // La pose en main de la planche (avant qu'elle se lève), pour la remettre ; et l'interface cachée.
        Vector3 positionDepart, echelleDepart;
        Quaternion rotationDepart;
        bool leve, interfaceCachee;

        // La planche est éteinte dès le départ (rien de ce qu'elle porte ne tourne) : la fiche du cheval se prépare ici, pendant le chargement de la scène, pour que la prise soit immédiate.
        void Awake()
        {
            pancarteEnMain.SetActive(false);
            Planche().Preparer();
            SonsInterface.Sons.Precharger();
        }

        PlancheCheval Planche()
        {
            var planche = pancarteEnMain.GetComponent<PlancheCheval>();
            return planche ? planche : pancarteEnMain.AddComponent<PlancheCheval>();
        }

        // La planche se lève et l'interface se cache (à chaque pancarte prise).
        void Lever()
        {
            if (leve) return;
            leve = true;
            positionDepart = transform.localPosition;
            rotationDepart = transform.localRotation;
            echelleDepart = transform.localScale;
            if (!interfaceCachee)
            {
                interfaceCachee = true;
                InterfaceJeu.Masquer(true);
            }
        }

        void Baisser()
        {
            if (!leve) return;
            leve = false;
            transform.localPosition = positionDepart;
            transform.localRotation = rotationDepart;
            transform.localScale = echelleDepart;
            if (interfaceCachee)
            {
                interfaceCachee = false;
                InterfaceJeu.Masquer(false);
            }
        }

        // Chaque image : la planche glisse vers sa pose de lecture (un peu plus haut, plus loin et plus grande), avec un léger balancement.
        void TenirEnMain()
        {
            float k = 1f - Mathf.Exp(-10f * Time.deltaTime);
            float t = Time.time;
            Vector3 pose = cheval ? positionFicheCheval : new Vector3(0f, -0.06f, 0.5f);
            float inclinaison = cheval ? inclinaisonFicheCheval : 10f;
            var position = pose + new Vector3(Mathf.Sin(t * 0.7f) * 0.002f, Mathf.Sin(t * 1.4f) * 0.003f, 0f);
            var rotation = Quaternion.Euler(inclinaison + Mathf.Sin(t * 1.1f) * 0.6f, Mathf.Sin(t * 0.8f) * 0.5f, Mathf.Sin(t * 0.9f) * 0.4f);
            transform.localPosition = Vector3.Lerp(transform.localPosition, position, k);
            transform.localRotation = Quaternion.Slerp(transform.localRotation, rotation, k);
            transform.localScale = Vector3.Lerp(transform.localScale, Vector3.one * 1.15f, k);
        }

        // Jamais d'interface cachée pour toujours (scène quittée, objet détruit pendant la lecture).
        void OnDestroy()
        {
            if (!interfaceCachee) return;
            interfaceCachee = false;
            InterfaceJeu.Masquer(false);
        }

        public void Afficher(Paturage source)
        {
            Lever();
            texte.gameObject.SetActive(true);
            texteLibre = null;
            paturage = source;
            poulailler = null;
            premiere = 0;
            sourceEcrite = null;   // le texte est à écrire tout de suite
            pancarteEnMain.SetActive(true);
        }

        public void Afficher(Poulailler source)
        {
            Lever();
            texte.gameObject.SetActive(true);
            texteLibre = null;
            poulailler = source;
            paturage = null;
            premiere = 0;
            sourceEcrite = null;   // le texte est à écrire tout de suite
            pancarteEnMain.SetActive(true);
        }

        // Une planche qui écrit ce qu'on lui donne (2026-11-29 : la pancarte « À VENDRE » d'un commerce, PancarteCommerce) : « ecrire »
        // est rappelé au plus 4 fois par seconde (le prix suit le respect, la caisse…).
        System.Func<string> texteLibre;
        Object sourceLibre;

        public void Afficher(System.Func<string> ecrire, Object source)
        {
            Lever();
            texte.gameObject.SetActive(true);
            paturage = null;
            poulailler = null;
            cheval = null;
            texteLibre = ecrire;
            sourceLibre = source;
            sourceEcrite = null;
            pancarteEnMain.SetActive(true);
        }

        // La fiche d'un cheval de box : écrite sur la planche, avec la souris (voir PlancheCheval).
        public void Afficher(Cheval source, BoxCheval box, FicheCheval pancarte)
        {
            Lever();
            cheval = source;
            paturage = null;
            poulailler = null;
            pancarteEnMain.SetActive(true);
            Planche().Montrer(source, box, pancarte, texte);
        }

        // La pancarte du rond (PancarteRond) : la fiche du cheval qui y est ; plusieurs, d'abord le choix du cheval (voir PlancheCheval).
        public void Afficher(List<Cheval> chevaux, IEnclos rond, Pancarte pancarte)
        {
            Lever();
            cheval = chevaux[0];
            paturage = null;
            poulailler = null;
            pancarteEnMain.SetActive(true);
            Planche().MontrerRond(chevaux, rond, pancarte, texte);
        }

        // `fini` : appelé quand la fiche d'un cheval est revenue sur son panneau.
        public void Cacher(System.Action fini = null)
        {
            texteLibre = null;
            sourceLibre = null;
            paturage = null;
            poulailler = null;
            cheval = null;
            var planche = pancarteEnMain.GetComponent<PlancheCheval>();
            if (planche) planche.Cacher(texte, fini);
            else fini?.Invoke();
            Baisser();
            pancarteEnMain.SetActive(false);
        }

        // La molette fait défiler une liste de « total » lignes (vers le bas : les suivantes).
        void Defiler(int total)
        {
            var souris = Mouse.current;
            if (souris != null)
            {
                float molette = souris.scroll.ReadValue().y;
                if (molette < 0f) premiere++;
                else if (molette > 0f) premiere--;
            }
            premiere = Mathf.Clamp(premiere, 0, Mathf.Max(0, total - betesVisibles));
        }

        // Le texte de la planche (pâturage, poulailler) n'est refait qu'au plus 4 fois par seconde, ou tout de suite si la molette change la
        // page, si la planche change de sujet ou si la langue change : la lecture reste la même, sans réécrire tout le texte à chaque image.
        const float IntervalleEcriture = 0.25f;
        float prochaineEcriture;
        int premiereEcrite = -1;
        Object sourceEcrite;
        CodeLangue langueEcrite;

        bool EcritureDue(Object source)
        {
            var langue = Langue.Actuelle;
            if (Time.unscaledTime < prochaineEcriture && premiere == premiereEcrite && source == sourceEcrite && langue == langueEcrite) return false;
            prochaineEcriture = Time.unscaledTime + IntervalleEcriture;
            premiereEcrite = premiere;
            sourceEcrite = source;
            langueEcrite = langue;
            return true;
        }

        // Toujours dans le même ordre à l'écran (celui de leur création).
        static readonly System.Comparison<Bovin> ParInstance = (a, b) => a.GetInstanceID().CompareTo(b.GetInstanceID());

        void Update()
        {
            if (leve) TenirEnMain();
            // (La fiche d'un cheval s'écrit et se clique dans PlancheCheval.)
            if (cheval) return;
            if (texteLibre != null)
            {
                if (EcritureDue(sourceLibre)) texte.text = Langue.T(texteLibre());
                return;
            }
            if (poulailler)
            {
                EcrirePoulailler();
                return;
            }
            if (!paturage) return;
            // Les bêtes qui vivent ici (même celle qu'on mène au licol ou qui est dans la remorque).
            betes.Clear();
            for (int i = 0; i < Bovin.Toutes.Count; i++)
                if (Bovin.Toutes[i].Paturage == paturage) betes.Add(Bovin.Toutes[i]);
            betes.Sort(ParInstance);

            Defiler(betes.Count);
            if (!EcritureDue(paturage)) return;

            string nom = paturage.NomAffiche;
            var lignes = new StringBuilder();
            lignes.Append($"<b>{char.ToUpper(nom[0])}{nom.Substring(1)}</b>\nNiveau {paturage.Niveau} · {paturage.Occupants} / {paturage.CapaciteBetes} bêtes\n");
            if (betes.Count == 0) lignes.Append("\n<i>Aucune bête.</i>");
            int fin = Mathf.Min(betes.Count, premiere + betesVisibles);
            if (betes.Count > betesVisibles)
                // les flèches disent qu'il y en a d'autres ; pas de « molette pour défiler » (règle « aucun texte d'aide », audit 2026-11-17)
                lignes.Append($"<size=13>{(premiere > 0 ? "▲ " : "")}{premiere + 1}–{fin} sur {betes.Count}{(fin < betes.Count ? " ▼" : "")}</size>\n");
            for (int i = premiere; i < fin; i++)
            {
                var bete = betes[i];
                bool male = bete.SexeBete == Bovin.Sexe.Taureau;
                string type = bete.EstAdulte ? (male ? "Taureau" : "Vache") : (male ? "Veau mâle" : "Veau femelle");
                int secondes = Mathf.CeilToInt(bete.MinutesAvantNaissance * 60f);
                lignes.Append($"\n<b>{bete.Nom}</b> · {type}\n");
                // (2026-12-10) + sa santé : les missions la demandent (« Santé : 80 ou plus »), il faut pouvoir la lire
                lignes.Append($"{bete.Poids:0} kg · {bete.AgeMois:0} mois · santé {bete.Sante:0} · qualité {bete.Qualite:0} ({reglages.QualiteElevage(bete)})\n");
                if (secondes > 0) lignes.Append($"Pleine : naissance dans {secondes / 60}:{secondes % 60:00}\n");
                // (2026-12-07, Benjamin : « ajouter le temps que met une bête pour devenir adulte ») : même compte à rebours que la naissance
                int avantAdulte = Mathf.CeilToInt(bete.MinutesAvantAdulte * 60f);
                if (avantAdulte > 0) lignes.Append($"Adulte dans {avantAdulte / 60}:{avantAdulte % 60:00}\n");
            }
            texte.text = Langue.T(lignes.ToString());
        }

        // Le poulailler : ses poules sur le max, les œufs dans les nids, le niveau de chaque mangeoire et abreuvoir,
        // puis les poules, quelques-unes à la fois.
        void EcrirePoulailler()
        {
            var poules = poulailler.Poules;
            Defiler(poules.Count);
            if (!EcritureDue(poulailler)) return;
            var lignes = new StringBuilder();
            lignes.Append($"<b>Poulailler « {poulailler.name} »</b>\n{poulailler.NombreDePoules} / {poulailler.MaxPoules} poules · {poulailler.Oeufs} œufs dans les nids\n");
            var niveaux = new List<string>();
            foreach (var mangeoire in poulailler.Mangeoires)
                if (mangeoire) niveaux.Add($"mangeoire {Pourcent(mangeoire.Contenance > 0f ? mangeoire.Contenu.quantite / mangeoire.Contenance : 0f)}");
            foreach (var abreuvoir in poulailler.Abreuvoirs)
                if (abreuvoir) niveaux.Add($"abreuvoir {Pourcent(abreuvoir.Niveau)}");
            if (niveaux.Count > 0) lignes.Append($"<size=14>{string.Join(" · ", niveaux)}</size>\n");
            if (poules.Count == 0) lignes.Append("\n<i>Aucune poule.</i>");
            int fin = Mathf.Min(poules.Count, premiere + betesVisibles);
            if (poules.Count > betesVisibles)
                lignes.Append($"<size=13>{(premiere > 0 ? "▲ " : "")}{premiere + 1}–{fin} sur {poules.Count}{(fin < poules.Count ? " ▼" : "")}</size>\n");
            for (int i = premiere; i < fin; i++)
            {
                var poule = poules[i];
                if (!poule) continue;
                lignes.Append($"\n<b>{poule.Nom} {i + 1}</b> · {poule.Poids:0.0} kg · qualité {poule.Qualite:0}\n");
                lignes.Append($"faim {poule.Faim:0} · soif {poule.Soif:0} · santé {poule.Sante:0}\n");
            }
            texte.text = Langue.T(lignes.ToString());
        }

        static string Pourcent(float niveau) => $"{Mathf.RoundToInt(Mathf.Clamp01(niveau) * 100f)} %";
    }
}
