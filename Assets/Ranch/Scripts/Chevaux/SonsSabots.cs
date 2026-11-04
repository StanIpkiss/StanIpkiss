using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    public enum AllureSabots { Pas, Trot, Galop }

    // Les bruits des sabots (Assets/Ranch/Sons/Cheval/SonsSabots.asset, lu par SabotsCheval). Dans chaque liste d'allure, deux sortes de fichiers,
    // reconnues à leur durée (`dureeMaxCoup`, réglable : 1,5 s avec le pack « All In One Horse ») :
    //  - un COUP (court : un seul sabot, comme Grass1/Grass2 de Benjamin) : joué à chaque sabot qui se pose ;
    //  - une FOULÉE ENTIÈRE (plus longue, découpée dans un enregistrement : le « ta-ga-dam » du galop…) : jouée une fois par foulée, calée dessus.
    //  - Une liste qui mélange les deux : ses foulées sont jouées, ses coups ignorés (avant, le premier fichier décidait pour toute la liste).
    //  - Une allure vide prend celle du même sol en Terre ; sinon les COUPS d'une autre allure (jamais une foulée d'une autre allure : son rythme serait
    //    faux). Avec deux coups dans Terre > Pas, le cheval sonne donc partout, à toutes les allures.
    //  - `impacts` (facultatif) : des coups pour ce qui n'est pas une allure (réception d'un saut, cabrage, piétinement) ; sans eux, les coups du pas.
    //  - Le fichier précédent (pour « dans l'ordre ») est gardé par chaque cheval, pas ici : ce fichier est partagé par tous les chevaux.
    [CreateAssetMenu(menuName = "Ranch/Sons des sabots", fileName = "SonsSabots")]
    public class SonsSabots : ScriptableObject
    {
        [Serializable]
        public class SonsDuSol
        {
            [HideInInspector] public string nom;   // le titre de la ligne dans l'inspecteur
            [HideInInspector] public TypeSol sol;
            [Tooltip("Au pas : des coups (un sabot, moins de 0,3 s : joués à chaque sabot posé) ou des foulées entières (4 coups, commençant au " +
                     "premier coup sans silence avant).")]
            public AudioClip[] pas = new AudioClip[0];
            [Tooltip("Au trot : des coups, ou des foulées entières (2 temps : les diagonales tapent ensemble).")]
            public AudioClip[] trot = new AudioClip[0];
            [Tooltip("Au galop : des coups, ou des foulées entières (« ta-ga-dam » puis la suspension, commençant au premier coup APRÈS la suspension).")]
            public AudioClip[] galop = new AudioClip[0];
            [Tooltip("Facultatif : des coups pour la réception d'un saut, le cabrage, le piétinement (sans eux : les coups du pas).")]
            public AudioClip[] impacts = new AudioClip[0];
            [Tooltip("Volume de ce sol (1 : normal) : l'herbe étouffe, le béton claque.")]
            [Range(0f, 2f)] public float volume = 1f;
            [Tooltip("Coché : les sons de ce sol sont joués comme avant le pack : ni couche de poids, ni coupure des aigus, ni hauteur générale, et les " +
                     "variantes d'origine (volume 5 %, hauteur 2 %) (2026-11-02 : l'herbe revenue aux sons de Benjamin).")]
            public bool sonsBruts;
            [Tooltip("Pour ce sol : un fichier plus court que ça (s) est un coup, plus long une foulée entière. 0 : la valeur générale (`Duree Max Coup`).")]
            [Min(0f)] public float dureeMaxCoup;
        }

        [Tooltip("Le volume de tous les sabots (1 : celui des fichiers).")]
        [SerializeField, Range(0f, 2f)] float volumeGeneral = 1f;
        [Tooltip("Coché : les sons d'une liste sont joués dans l'ordre (son 1, son 2, son 1, son 2… : choix de Benjamin). Décoché : au hasard.")]
        [SerializeField] bool dansLOrdre = true;
        [Tooltip("Un fichier plus court que ça (s) est un COUP (un sabot, joué à chaque sabot posé) ; plus long, une FOULÉE ENTIÈRE (jouée une fois par " +
                 "foulée). 0,3 pour des coups secs ; 1,5 pour le pack « All In One Horse » (2026-11-02) : ses pas sont des appuis d'un sabot avec une longue " +
                 "traîne de sable ou de terre (0,3 à 1,2 s), pas des foulées.")]
        [SerializeField, Min(0.05f)] float dureeMaxCoup = 0.3f;
        [Tooltip("Une ligne par sol (toutes créées d'office).")]
        [SerializeField] SonsDuSol[] sols = new SonsDuSol[0];
        [Header("Volume par allure")]
        [SerializeField, Range(0f, 1f)] float volumePas = 0.8f;
        [SerializeField, Range(0f, 1f)] float volumeTrot = 0.9f;
        [SerializeField, Range(0f, 1f)] float volumeGalop = 1f;
        [SerializeField, Range(0f, 1f)] float volumeImpacts = 0.8f;
        [Header("Calage et variation")]
        [Tooltip("Une foulée est accélérée ou ralentie au plus de cette part pour durer une foulée de l'animation (0,15 : de 85 % à 115 % de sa vitesse ; " +
                 "plus, le son change de hauteur).")]
        [SerializeField, Range(0f, 0.4f)] float ecartVitesseMax = 0.15f;
        [Tooltip("Volume tiré entre 1 - x et 1 (fois le volume du sol et de l'allure).")]
        [SerializeField, Range(0f, 0.5f)] float variationVolume = 0.05f;
        [Tooltip("Hauteur d'un coup tirée entre 1 - x et 1 + x (pas les foulées : leur vitesse sert au calage).")]
        [SerializeField, Range(0f, 0.3f)] float variationHauteurImpacts = 0.02f;
        [Header("Pattes avant et arrière (coups et foulées)")]
        [Tooltip("Hauteur (1 : celle du fichier) et volume des sons des pattes avant.")]
        [SerializeField, Range(0.7f, 1.3f)] float hauteurAnterieurs = 1f;
        [SerializeField, Range(0f, 1.5f)] float volumeAnterieurs = 1f;
        [Tooltip("Hauteur et volume des sons des pattes arrière.")]
        [SerializeField, Range(0.7f, 1.3f)] float hauteurPosterieurs = 1f;
        [SerializeField, Range(0f, 1.5f)] float volumePosterieurs = 1f;
        // Benjamin, 2026-11-02 : « trop aigu, il n'y a pas de poids, ça semble trop léger quand il court ». Mesuré : les pas du pack « All In One Horse » ont
        // 3 à 5 % de leur énergie sous 250 Hz (65 à 72 % au-dessus de 2 kHz) ; ses anciens coups d'herbe (Sabots/Herbe/Herbe_Coup*), 64 %.
        [Header("Poids et timbre")]
        [Tooltip("Une COUCHE DE POIDS jouée en même temps que chaque coup (des coups sourds, graves : le « boum » d'un animal de 500 kg). Vide : rien.")]
        [SerializeField] AudioClip[] couchePoids = new AudioClip[0];
        [Tooltip("Volume de la couche de poids (fois celui du coup).")]
        [SerializeField, Range(0f, 2f)] float volumePoids = 0.8f;
        [Tooltip("Hauteur de la couche de poids (plus bas : plus lourd).")]
        [SerializeField, Range(0.5f, 1.3f)] float hauteurPoids = 1f;
        [Tooltip("Les aigus des coups sont coupés au-dessus de cette fréquence (Hz) : moins de claquement sec. 0 : rien de coupé.")]
        [SerializeField, Range(0f, 22000f)] float coupureAigus = 0f;
        [Tooltip("Hauteur de tous les coups (moins de 1 : plus grave, plus lourd).")]
        [SerializeField, Range(0.6f, 1.3f)] float hauteurGenerale = 1f;

        // Les variantes d'un sol « sons bruts » : celles d'avant le pack.
        public const float VariationVolumeBrute = 0.05f, VariationHauteurBrute = 0.02f;

        public float VolumePoids => volumePoids;
        public float HauteurPoids => hauteurPoids;
        public float CoupureAigus => coupureAigus;
        public float HauteurGenerale => hauteurGenerale;

        // Un coup de la couche de poids (jamais le même deux fois de suite à partir de 2), null s'il n'y en a pas.
        public AudioClip ChoisirPoids(ref AudioClip dernier)
        {
            var liste = Remplis(couchePoids);
            if (liste == null) return null;
            int i = UnityEngine.Random.Range(0, liste.Length);
            if (liste.Length > 1 && liste[i] == dernier) i = (i + 1) % liste.Length;
            return dernier = liste[i];
        }

        [Header("Distance (seulement pour un cheval sans sources dans son prefab : sinon, Min / Max Distance de ses Audio Source)")]
        [Tooltip("En dessous de cette distance (m), le son est à plein volume ; au-delà, il baisse comme 1 / distance (à 2 fois cette distance : moitié " +
                 "moins fort). Petite : on entend d'où vient chaque sabot ; grande : ils sonnent tous pareil de près.")]
        [SerializeField, Min(0.1f)] float distanceMin = 2f;
        [Tooltip("Au-delà de cette distance (m), on n'entend plus les sabots (et ils ne sont plus calculés).")]
        [SerializeField, Min(1f)] float distanceMax = 40f;

        public float DistanceMin => distanceMin;
        public float DistanceMax => distanceMax;
        public float EcartVitesseMax => ecartVitesseMax;
        public float VariationHauteurImpacts => variationHauteurImpacts;
        public float Hauteur(bool anterieur) => anterieur ? hauteurAnterieurs : hauteurPosterieurs;
        public float Volume(bool anterieur) => anterieur ? volumeAnterieurs : volumePosterieurs;

        // Un fichier plus court que `dureeMaxCoup` (celle du sol s'il en a une) est un coup (un sabot) ; plus long, une foulée entière.
        public bool EstUnCoup(AudioClip clip, SonsDuSol ligne = null) =>
            clip && clip.length <= (ligne != null && ligne.dureeMaxCoup > 0f ? ligne.dureeMaxCoup : dureeMaxCoup);

        // Les sons de ce sol sont-ils joués tels quels (sans poids, filtre, hauteur générale ni variantes) ? Le sol qui joue vraiment : le sien, ou la
        // Terre s'il n'a rien pour cette allure.
        public bool Bruts(TypeSol sol, AllureSabots? allure)
        {
            var ligne = allure.HasValue ? Resoudre(sol, allure.Value).ligne : Ligne(sol);
            return ligne != null && ligne.sonsBruts;
        }

        // Ce qui se joue pour un sol et une allure, calculé une fois (et recalculé quand le fichier change dans l'inspecteur) : des foulées OU des coups.
        class Choix
        {
            public AudioClip[] foulees, coups;
            public SonsDuSol ligne;
        }

        readonly Dictionary<(TypeSol, AllureSabots), Choix> parAllure = new Dictionary<(TypeSol, AllureSabots), Choix>();
        readonly Dictionary<TypeSol, Choix> parSolImpacts = new Dictionary<TypeSol, Choix>();
        static readonly AllureSabots[][] AutresAllures =
        {
            new[] { AllureSabots.Trot, AllureSabots.Galop }, new[] { AllureSabots.Pas, AllureSabots.Galop }, new[] { AllureSabots.Trot, AllureSabots.Pas },
        };

        // Des coups (un fichier par sabot) pour ce sol et cette allure ? (Sinon des foulées, ou rien.)
        public bool CoupsPour(TypeSol sol, AllureSabots allure)
        {
            var c = Resoudre(sol, allure);
            return c.foulees == null && c.coups != null;
        }

        // Le son à jouer pour ce sol et cette allure (une foulée s'il y en a, sinon un coup) et son volume ; null s'il n'y a rien. `dernier` : le
        // fichier joué juste avant par CE cheval (pour l'ordre, et pour ne pas répéter au hasard).
        public AudioClip Choisir(TypeSol sol, AllureSabots allure, ref AudioClip dernier, out float volume)
        {
            var c = Resoudre(sol, allure);
            float vAllure = allure == AllureSabots.Pas ? volumePas : allure == AllureSabots.Trot ? volumeTrot : volumeGalop;
            return Tirer(c.foulees ?? c.coups, c.ligne, vAllure, ref dernier, out volume);
        }

        // Un coup pour ce qui n'est pas une allure, sur ce sol : ses impacts, sinon les coups de son pas, sinon pareil en Terre ; null s'il n'y en a pas.
        public AudioClip ChoisirImpact(TypeSol sol, ref AudioClip dernier, out float volume)
        {
            if (!parSolImpacts.TryGetValue(sol, out var c))
            {
                c = new Choix();
                foreach (var s in sol == TypeSol.Terre ? new[] { sol } : new[] { sol, TypeSol.Terre })
                {
                    var ligne = Ligne(s);
                    var liste = Remplis(ligne?.impacts) ?? Coups(Remplis(ligne?.pas), ligne);
                    if (liste == null) continue;
                    c.coups = liste;
                    c.ligne = ligne;
                    break;
                }
                parSolImpacts[sol] = c;
            }
            return Tirer(c.coups, c.ligne, volumeImpacts, ref dernier, out volume);
        }

        // Toutes les foulées entières du fichier (pour les préparer à l'avance).
        public IEnumerable<AudioClip> Foulees()
        {
            foreach (var l in sols)
                if (l != null)
                    foreach (var liste in new[] { l.pas, l.trot, l.galop })
                        if (liste != null)
                            foreach (var c in liste) if (c && !EstUnCoup(c, l)) yield return c;
        }

        // La liste à jouer : celle de l'allure sur ce sol, sinon en Terre ; sinon (des COUPS seulement : leur rythme vient des sabots) les coups d'une
        // autre allure, la plus proche, sur ce sol puis en Terre. Une foulée d'une autre allure n'est jamais prise : son rythme serait faux.
        Choix Resoudre(TypeSol sol, AllureSabots allure)
        {
            if (parAllure.TryGetValue((sol, allure), out var connu)) return connu;
            var c = new Choix();
            var lesSols = sol == TypeSol.Terre ? new[] { sol } : new[] { sol, TypeSol.Terre };
            foreach (var s in lesSols)
            {
                var ligne = Ligne(s);
                var liste = Remplis(ligne, allure);
                if (liste == null) continue;
                c.ligne = ligne;
                c.foulees = Remplis(Array.FindAll(liste, x => !EstUnCoup(x, ligne)));
                c.coups = c.foulees == null ? Coups(liste, ligne) : null;
                break;
            }
            if (c.ligne == null)
                foreach (var s in lesSols)
                {
                    foreach (var a in AutresAllures[(int)allure])
                    {
                        var ligne = Ligne(s);
                        var coups = Coups(Remplis(ligne, a), ligne);
                        if (coups == null) continue;
                        c.ligne = ligne;
                        c.coups = coups;
                        break;
                    }
                    if (c.ligne != null) break;
                }
            parAllure[(sol, allure)] = c;
            return c;
        }

        AudioClip Tirer(AudioClip[] liste, SonsDuSol ligne, float vAllure, ref AudioClip dernier, out float volume)
        {
            volume = 0f;
            if (liste == null) return null;
            int i;
            if (dansLOrdre) i = (Array.IndexOf(liste, dernier) + 1) % liste.Length;   // le suivant dans la liste (le premier au début)
            else
            {
                i = UnityEngine.Random.Range(0, liste.Length);
                // Au hasard : jamais le même deux fois de suite, à partir de 3 fichiers.
                if (liste.Length > 2 && liste[i] == dernier) i = (i + 1 + UnityEngine.Random.Range(0, liste.Length - 1)) % liste.Length;
            }
            dernier = liste[i];
            float variation = ligne.sonsBruts ? VariationVolumeBrute : variationVolume;
            volume = volumeGeneral * vAllure * ligne.volume * UnityEngine.Random.Range(1f - variation, 1f);
            return liste[i];
        }

        SonsDuSol Ligne(TypeSol sol)
        {
            foreach (var l in sols) if (l != null && l.sol == sol) return l;
            return null;
        }

        static AudioClip[] Remplis(SonsDuSol ligne, AllureSabots allure) =>
            ligne == null ? null : Remplis(allure == AllureSabots.Pas ? ligne.pas : allure == AllureSabots.Trot ? ligne.trot : ligne.galop);

        // La liste sans ses cases vides ; null si rien.
        static AudioClip[] Remplis(AudioClip[] liste)
        {
            var remplis = liste == null ? null : Array.FindAll(liste, c => c);
            return remplis != null && remplis.Length > 0 ? remplis : null;
        }

        AudioClip[] Coups(AudioClip[] liste, SonsDuSol ligne) => liste == null ? null : Remplis(Array.FindAll(liste, c => EstUnCoup(c, ligne)));

        void OnEnable() => Oublier();

        void Oublier()
        {
            parAllure.Clear();
            parSolImpacts.Clear();
        }

        // Une ligne par sol, dans l'ordre de TypeSol, chacune titrée du nom de son sol ; les choix calculés sont oubliés (un son a pu changer).
        void OnValidate()
        {
            var types = (TypeSol[])Enum.GetValues(typeof(TypeSol));
            var complet = new SonsDuSol[types.Length];
            for (int i = 0; i < types.Length; i++)
            {
                complet[i] = Ligne(types[i]) ?? new SonsDuSol { sol = types[i] };
                complet[i].nom = types[i].ToString();
            }
            sols = complet;
            Oublier();
        }

        void Reset() => OnValidate();
    }
}
