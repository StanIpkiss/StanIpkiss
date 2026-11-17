using UnityEngine;

namespace Ranch
{
    // Un son d'interface, réglé dans l'inspecteur. Sans clip : le silence. Le silence au début du clip est sauté tout seul (Benjamin, 2026-11-05 : rien à régler).
    [System.Serializable]
    public class SonInterface
    {
        public AudioClip clip;
        [Range(0f, 1f)] public float volume = 0.7f;
        [Tooltip("De combien la hauteur varie à chaque fois, pour que le son ne soit pas mécanique. 0 : toujours pareil.")]
        [Range(0f, 0.3f)] public float variation = 0.03f;

        // Le clip prêt dès le chargement de la scène : un clip non préchargé fait attendre son premier clic.
        public void Precharger()
        {
            if (clip) clip.LoadAudioData();
        }

        // Ce son, ou `sinon` si sa case est vide.
        public void JouerOu(SonInterface sinon)
        {
            if (clip) Jouer();
            else sinon.Jouer();
        }

        public void Jouer()
        {
            if (!clip) return;
            var source = SonsInterface.Source;
            source.clip = clip;
            source.volume = volume;
            source.pitch = 1f + Random.Range(-variation, variation);
            source.timeSamples = Mathf.RoundToInt(Debut() * clip.frequency);
            source.Play();
        }

        // À partir de quelle part du pic le son a vraiment commencé (mesuré sur ses clips : un souffle, puis le coup vers 25 ms, à 10 % du pic) ; et un rien avant lui, pour ne pas couper l'attaque.
        const float PartDuPic = 0.1f, MargeAvant = 0.002f;

        [System.NonSerialized] AudioClip analyse;
        [System.NonSerialized] float debutTrouve;

        // Où le son commence vraiment dans le clip : calculé une fois, à la première écoute.
        float Debut()
        {
            if (analyse == clip) return debutTrouve;
            if (clip.loadState != AudioDataLoadState.Loaded && !clip.LoadAudioData()) return 0f;
            if (clip.loadState != AudioDataLoadState.Loaded) return 0f;
            analyse = clip;
            debutTrouve = 0f;
            var donnees = new float[clip.samples * clip.channels];
            if (!clip.GetData(donnees, 0))
            {
                Debug.LogWarning($"Ranch : son « {clip.name} » : son silence de début ne peut pas être retiré : mettre son Load Type sur Decompress On Load.", clip);
                return 0f;
            }
            float pic = 0f;
            foreach (float valeur in donnees) pic = Mathf.Max(pic, Mathf.Abs(valeur));
            float seuil = pic * PartDuPic;
            for (int i = 0; i < donnees.Length; i++)
            {
                if (Mathf.Abs(donnees[i]) < seuil) continue;
                debutTrouve = Mathf.Max(0f, (float)(i / clip.channels) / clip.frequency - MargeAvant);
                Debug.Log($"Ranch : son « {clip.name} » : démarre à {debutTrouve * 1000f:0} ms.");
                break;
            }
            return debutTrouve;
        }
    }

    // Un menu joue ses sons sans rien connaître d'autre : SonsInterface.Sons.commun.clic.Jouer(). Ils sont dans ReglagesRanch > Son > Sons Interface.
    public static class SonsInterface
    {
        static readonly SonsDeLInterface Vides = new SonsDeLInterface();
        // Plusieurs sources : un clic ne coupe pas le survol qui sonne encore.
        const int NombreSources = 4;
        static readonly AudioSource[] sources = new AudioSource[NombreSources];
        static int suivante;

        // Sans réglages chargés (scène de test), des sons vides : le silence.
        public static SonsDeLInterface Sons => ReglagesRanch.Charges ? ReglagesRanch.Charges.sonsInterface : Vides;

        // L'ouverture et la fermeture d'un menu : les sons de pancarte, comme les commerces (MenuCommerce, MenuBoucher, MenuRappelVehicule).
        public static void Ouverture() => Sons.pancartes.prise.Jouer();
        public static void Fermeture() => Sons.pancartes.raccrochage.Jouer();

        // Les sons d'un bouton Unity (anciens panneaux de magasin, vente, bilan) : survol s'il répond, clic (si « clic »), refus s'il est
        // grisé. clic faux : le menu joue lui-même le son de son action (la vente, l'achat). Appelé une fois par bouton, AVANT ses autres
        // AddListener : le clic sonne même si l'action ferme le menu. Le rappeler ne double rien.
        public static void Brancher(UnityEngine.UI.Button bouton, bool clic = true)
        {
            if (!bouton || bouton.GetComponent<SonsBouton>()) return;
            bouton.gameObject.AddComponent<SonsBouton>().bouton = bouton;
            if (clic) bouton.onClick.AddListener(() => Sons.commun.clic.Jouer());
        }

        // Une source en 2D, qui survit aux scènes et joue même en pause : une libre, sinon la plus ancienne.
        public static AudioSource Source
        {
            get
            {
                if (!sources[0])
                {
                    var objet = new GameObject("Sons de l'interface");
                    Object.DontDestroyOnLoad(objet);
                    for (int i = 0; i < NombreSources; i++)
                    {
                        var nouvelle = objet.AddComponent<AudioSource>();
                        nouvelle.playOnAwake = false;
                        nouvelle.spatialBlend = 0f;
                        nouvelle.ignoreListenerPause = true;
                        sources[i] = nouvelle;
                    }
                }
                foreach (var libre in sources)
                    if (!libre.isPlaying) return libre;
                suivante = (suivante + 1) % NombreSources;
                return sources[suivante];
            }
        }
    }

    // Le survol et le refus d'un bouton Unity, posé par SonsInterface.Brancher (jamais dans une scène). Seulement l'entrée, l'appui et le
    // clic : pas d'EventTrigger, qui prendrait aussi la molette et empêcherait la liste autour de défiler.
    public class SonsBouton : MonoBehaviour, UnityEngine.EventSystems.IPointerEnterHandler, UnityEngine.EventSystems.IPointerDownHandler,
        UnityEngine.EventSystems.IPointerClickHandler
    {
        [System.NonSerialized] public UnityEngine.UI.Button bouton;
        // L'état du bouton à l'appui : un clic qui le grise (achat du dernier exemplaire) ne joue pas en plus le refus.
        bool actifAAppui;

        public void OnPointerEnter(UnityEngine.EventSystems.PointerEventData _)
        {
            if (bouton && bouton.IsInteractable()) SonsInterface.Sons.commun.survol.Jouer();
        }

        public void OnPointerDown(UnityEngine.EventSystems.PointerEventData _) => actifAAppui = bouton && bouton.IsInteractable();

        // Grisé : le bouton ne fait rien, on entend le refus (le clic, lui, est joué par son onClick).
        public void OnPointerClick(UnityEngine.EventSystems.PointerEventData evenement)
        {
            if (!bouton || evenement.button != UnityEngine.EventSystems.PointerEventData.InputButton.Left) return;
            if (!actifAAppui && !bouton.IsInteractable()) SonsInterface.Sons.commun.refus.Jouer();
        }
    }
}
