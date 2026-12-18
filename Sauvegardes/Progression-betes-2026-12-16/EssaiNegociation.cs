using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // L'ESSAI DE LA NÉGOCIATION (2026-12-16, Docs/NegociationBoucherie.md) : dans sa scène seulement. Tout le reste est le vrai jeu (bêtes,
    // pâturage, pick-up, van, enclos de vente). Ici :
    //  - le troupeau du pâturage : à chaque demande du commerçant il se complète, comme si John avait continué d'élever : de quoi livrer, mais
    //    pas toujours tout de suite (des jeunes, qui grandissent pour de vrai). C'est ce qui donne un sens au délai et au nombre ;
    //  - l'argent de départ, l'heure de départ (l'horloge tourne comme en jeu : on dort dans la maison), la vitesse du temps ; les bêtes ne meurent pas de faim pendant l'essai ;
    //  - le journal de ce qui arrive à chaque bête (où elle est), pour mesurer le temps d'une livraison.
    [DefaultExecutionOrder(-50)]
    public class EssaiNegociation : MonoBehaviour
    {
        [HideInInspector] public int version;   // de la scène générée (SceneEssaiNegociation : elle se reconstruit si elle est ancienne)
        [SerializeField] NegociationCommercant commercant;
        [SerializeField] Paturage paturage;
        [SerializeField] Bovin modeleVache, modeleTaureau;
        [Tooltip("L'argent de John au début de l'essai ($, fictif).")]
        [Min(0)] [SerializeField] int argentDepart = 1500;
        [Tooltip("L'heure au début de l'essai (ensuite, l'horloge tourne comme en jeu).")]
        [SerializeField, Range(0f, 24f)] float heure = 10f;

        public static EssaiNegociation Instance { get; private set; }
        public NegociationCommercant Commercant => commercant;
        public Paturage Paturage => paturage;
        public float Vitesse { get; private set; } = 1f;

        readonly Dictionary<Bovin, string> ou = new Dictionary<Bovin, string>();
        float prochainRegard;
        Vector3 placeJoueur, poste, posteFace;

        void Awake()
        {
            Instance = this;
            Argent.Restaurer(argentDepart);
            Bovin.Immortelles = true;
            NegociationCommercant.DemandeFaite += Completer;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            NegociationCommercant.DemandeFaite -= Completer;
            Bovin.Immortelles = false;
            Time.timeScale = 1f;
        }

        void Start()
        {
            var temps = FindAnyObjectByType<Temps>();
            if (temps) { temps.Restaurer(temps.Jour, heure); }
            poste = commercant.transform.position;
            posteFace = CorpsPnj.De(commercant.transform).Avant;
            if (Joueur.Actuel) placeJoueur = Joueur.Actuel.transform.position;
            for (int i = 0; i < 4; i++) Creer(0f, Random.Range(250f, 330f));   // (comme des bêtes achetées : maigres)
            AjouterBelle();   // (Benjamin : « mets-moi déjà une bête à 500 kg, les chiffres on verra plus tard »)
            Creer(Mathf.Lerp(commercant.MinutesPour(0), commercant.MinutesPour(1), 0.5f));
        }

        public void ChangerVitesse(float v)
        {
            Vitesse = Mathf.Clamp(v, 0.25f, 8f);
            Time.timeScale = Vitesse;
            NegociationCommercant.Noter($"essai : vitesse ×{Vitesse:0.#}");
        }

        // ───── Le troupeau ─────

        // Une vraie bête dans le pâturage, réglée comme une bête rechargée : adulte, ou jeune qui sera adulte dans ce nombre de minutes.
        void Creer(float minutes, float poids = 0f)
        {
            var modele = minutes <= 0f && Random.value < 0.35f ? modeleTaureau : modeleVache;
            float grandir = modele.MinutesCroissance;
            float age = minutes > 0f ? Mathf.Max(0f, grandir - minutes) : grandir + Random.Range(5f, 30f);
            var sauvee = new BeteSauvee
            {
                numero = Paturage.AttribuerNumero(), sexe = (int)(modele == modeleTaureau ? Bovin.Sexe.Taureau : Bovin.Sexe.Vache), paturage = paturage.name,
                position = paturage.PointAleatoire(), rotationY = Random.Range(0f, 360f),
                soif = 90f, faim = 90f, sante = 90f, ageMinutes = age,
                poids = poids > 0f ? poids : Mathf.Lerp(modele.PoidsNaissance, modele.PoidsDepart, age / Mathf.Max(0.1f, grandir)),
                cumulJauges = 70f * 100000f, minutesSuivies = 100000f,
            };
            var bete = Instantiate(modele, sauvee.position, Quaternion.Euler(0f, sauvee.rotationY, 0f));
            bete.PreparerRestauration(sauvee, paturage);
        }

        // Une nouvelle demande : de quoi la livrer dans son délai, plus juste pour demain (dans la limite du pâturage). Les bêtes créées ne
        // connaissent leur âge qu'à leur Start (l'image d'après) : on les compte ici à mesure.
        void Completer(NegociationCommercant c)
        {
            if (c != commercant) return;
            int voulu = c.EnCours.Demande.nombre, ajoutees = 0, au = 0;
            foreach (var b in Bovin.Toutes) if (b && b.AuJoueur) au++;
            int place = paturage.CapaciteBetes - au;
            int demain = voulu + (c.EnCours.Compte == Negociation.Besoin.Delai && Random.value < 0.3f ? -1 : Random.Range(0, 2));
            int plusTard = voulu + Random.Range(1, 3), tard = plusTard + Random.Range(2, 4);
            int[] deja = { c.Pretes(0), c.Pretes(1), c.Pretes(2) }, total = new int[3];
            void Jusqua(int combien, int delai, float minutes)
            {
                for (; deja[delai] + ajoutees < combien && place > 0; ajoutees++, place--) Creer(minutes);
                total[delai] = deja[delai] + ajoutees;
            }
            Jusqua(demain, 0, 0f);
            Jusqua(plusTard, 1, Mathf.Lerp(c.MinutesPour(0), c.MinutesPour(1), 0.5f));
            Jusqua(tard, 2, Mathf.Lerp(c.MinutesPour(1), c.MinutesPour(2), 0.4f));
            NegociationCommercant.Noter($"troupeau : {ajoutees} bêtes de plus au pâturage ; prêtes demain {total[0]}, dans {c.Jours(1)} jours {total[1]}, dans {c.Jours(2)} jours {total[2]}");
        }

        public void Ajouter(int n)
        {
            for (int i = 0; i < n; i++) Creer(0f);
        }

        // SAM TE PAYE, tout de suite (Benjamin : « un bouton pour tester, pour qu'il me donne l'argent ») : les deux sont mis en place, face à face
        // sur le trottoir, ou lui derrière son comptoir. Autant de fois qu'on veut.
        public void EssaiPaiement(bool auComptoir, int montant)
        {
            var joueur = Joueur.Actuel;
            var mains = joueur ? joueur.GetComponentInChildren<Mains>() : null;
            if (!mains || mains.Vehicule || mains.MiniJeuEnCours || MenuNegociation.Affichee) { Debug.LogWarning("Ranch : Sam ne peut pas te payer maintenant (descends du véhicule, ferme la négociation)."); return; }
            MenuDialogue.FermerMaintenant();
            Vector3 lui = auComptoir ? poste : new Vector3(placeJoueur.x, poste.y, placeJoueur.z + 1.6f);
            Vector3 face = auComptoir ? posteFace : Vector3.back;
            CorpsPnj.De(commercant.transform).Teleporter(lui, face);
            var controleur = joueur.GetComponent<CharacterController>();
            if (controleur) controleur.enabled = false;
            joueur.transform.position = lui + face * (auComptoir ? 1.8f : 1.6f) + Vector3.up * 0.05f;
            if (controleur) controleur.enabled = true;
            var camera = joueur.GetComponentInChildren<Camera>();
            if (camera)
            {
                camera.transform.rotation = Quaternion.LookRotation(-face) * Quaternion.Euler(10f, 0f, 0f);
                joueur.ReprendreRegard();
            }
            var corps = joueur.GetComponentInChildren<CorpsJoueur>();
            if (corps) corps.AlignerCorps();
            RemiseArgent.Donner(commercant.transform, montant);
        }

        // Une bête assez lourde pour le problème de Sam, sans attendre.
        public void AjouterBelle() => Creer(0f, PoidsVoulu + 10f);

        float PoidsVoulu => commercant.Probleme is ProblemeBetesMaigres p ? p.PoidsMin : 500f;

        // L'eau se remplit toute seule (l'essai porte sur le foin et la vente), et le poids des bêtes au journal, toutes les minutes.
        readonly HashSet<Bovin> lourdes = new HashSet<Bovin>();
        float prochainPoids;

        void SuivrePoids()
        {
            foreach (var a in paturage.Abreuvoirs) if (a && a.Eau < a.Capacite * 0.3f) a.Restaurer(a.Capacite);
            foreach (var b in Bovin.Toutes)
                if (b && b.AuJoueur && b.Poids >= PoidsVoulu && lourdes.Add(b))
                    NegociationCommercant.Noter($"{b.Nom} atteint {b.Poids:0} kg ({Time.time / 60f:0.0} min depuis le début)");
            if (Time.time < prochainPoids) return;
            prochainPoids = Time.time + 60f;
            var texte = new System.Text.StringBuilder();
            foreach (var b in Bovin.Toutes) if (b && b.AuJoueur) texte.Append($" {b.Nom} {b.Poids:0} kg (faim {b.Faim:0}),");
            NegociationCommercant.Noter($"poids à {Time.time / 60f:0} min :{texte} herbe {paturage.Herbe:0} %");
        }

        // ───── Le journal : chaque bête qui change de place ─────

        void Update()
        {
            if (Time.unscaledTime < prochainRegard) return;
            prochainRegard = Time.unscaledTime + 0.5f;
            SuivrePoids();
            foreach (var b in Bovin.Toutes)
            {
                if (!b || !b.AuJoueur) continue;
                string ici = EssaiVenteBetes.Ou(b);
                if (ici.StartsWith("dehors")) ici = "dehors";
                if (ou.TryGetValue(b, out var avant) && avant != ici) NegociationCommercant.Noter($"{b.Nom} : {avant} → {ici}");
                ou[b] = ici;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() => Instance = null;
    }
}
