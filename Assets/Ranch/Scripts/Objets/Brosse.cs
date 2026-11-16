using UnityEngine;

namespace Ranch
{
    // La brosse du cheval : un objet qu'on prend ([E]) et qu'on tient devant soi, poils vers l'avant. En main, « Brosser » dans la colonne des actions du cheval lance le
    // même mini-jeu que le lavage (LavageCheval) avec la brosse à la place du pistolet : on brosse chaque partie du cheval (l'encolure, le dos, le flanc, la croupe) ;
    // sur le modèle animé, les mèches qu'elle touche se couchent (PelageModele) et elle frotte (un bruit de poils qui suit sa vitesse). [G] la laisse par terre.
    // Non sauvegardée. Les réglages du mini-jeu sont ici : le mini-jeu est créé par code, il n'a pas d'inspecteur.
    public class Brosse : ObjetTenu
    {
        public override TypeObjet Type => TypeObjet.Brosse;
        public override string Nom => "la brosse";

        [Header("Brossage (mini-jeu)")]
        [Tooltip("Rayon (m) de la brosse sur le cheval : ce qui est sous elle à l'écran (à cette distance du regard vers le point frotté) se brosse.")]
        [SerializeField, Min(0.02f)] float rayonPoils = 0.12f;
        [Tooltip("Part des mèches qu'on voit dans la partie qu'il faut coucher pour la finir (0,85 : 85 %) : plus petit, on brosse moins longtemps.")]
        [SerializeField, Range(0.3f, 1f)] float partFinie = 0.85f;
        [Tooltip("Distance (m) des yeux du joueur au poil, à l'horizontale : on se tient là pour brosser, à hauteur de ses yeux.")]
        [SerializeField, Range(0.3f, 2f)] float distanceAuCheval = 0.75f;
        [Tooltip("Pour le dos : de combien (m) les yeux montent au-dessus de leur hauteur normale (comme sur un marchepied ; à 0, on ne voit pas le dessus du dos).")]
        [SerializeField, Range(0f, 1f)] float rehausseDos = 0.5f;
        [Tooltip("Longueur (m) de la brosse pendant le brossage, à côté du cheval (une brosse de pansage fait ~20 cm).")]
        [SerializeField, Range(0.08f, 0.5f)] float longueurMiniJeu = 0.2f;
        [Tooltip("Sensibilité de la souris pendant le brossage, en plus des réglages généraux (1 : la même qu'ailleurs ; plus petit : la brosse bouge moins vite ; plus grand : plus vite).")]
        [SerializeField, Range(0.05f, 3f)] float sensibiliteSouris = 0.4f;
        [Tooltip("Secondes pour passer d'une partie à la suivante (la vue glisse).")]
        [SerializeField, Range(0.1f, 2f)] float dureeChangementVue = 0.7f;

        [Header("Son")]
        [Tooltip("Les bruits de la brosse sur le poil (autant que tu veux) : à chaque coup de brosse (on repart, ou on change de sens), un autre est tiré au hasard " +
                 "(jamais deux fois de suite le même), depuis un endroit au hasard du fichier, avec une hauteur et un volume un peu différents ; on passe de l'un à " +
                 "l'autre par un fondu. Vide : trois frottements provisoires fabriqués par le jeu.")]
        [SerializeField] AudioClip[] sonsFrottement = new AudioClip[0];
        [SerializeField, Range(0f, 1f)] float volumeFrottement = 0.7f;
        [Tooltip("Écart de hauteur d'un coup de brosse à l'autre (0,06 : ±6 %).")]
        [SerializeField, Range(0f, 0.3f)] float variationHauteur = 0.06f;
        [Tooltip("Écart de volume d'un coup de brosse à l'autre (0,15 : de 85 à 100 %).")]
        [SerializeField, Range(0f, 0.6f)] float variationVolume = 0.15f;
        [Tooltip("Secondes du fondu d'un son au suivant.")]
        [SerializeField, Range(0.01f, 0.5f)] float fonduVariantes = 0.12f;
        [Tooltip("Un long coup de brosse change quand même de son au bout de ce temps (s).")]
        [SerializeField, Range(0.3f, 5f)] float dureeMaxVariante = 1.5f;
        [Tooltip("Vitesse (m/s) de la brosse sur le poil à laquelle le frottement est à plein volume ; plus lente, il est plus doux ; immobile, il se tait.")]
        [SerializeField, Min(0.05f)] float vitessePleinVolume = 1.2f;
        [Tooltip("Hauteur du son quand la brosse va doucement / à pleine vitesse.")]
        [SerializeField] Vector2 hauteurSon = new Vector2(0.9f, 1.15f);

        public float RayonPoils => rayonPoils;
        public float PartFinie => partFinie;
        public float SensibiliteSouris => sensibiliteSouris;
        public float DistanceAuCheval => distanceAuCheval;
        public float RehausseDos => rehausseDos;
        public float LongueurMiniJeu => longueurMiniJeu;

        // La plus grande dimension (m) de la brosse telle qu'elle est (ses maillages, à son échelle du moment).
        public float Longueur
        {
            get
            {
                float plus = 0f;
                foreach (var filtre in GetComponentsInChildren<MeshFilter>())
                {
                    if (!filtre.sharedMesh) continue;
                    Vector3 t = Vector3.Scale(filtre.sharedMesh.bounds.size, filtre.transform.lossyScale);
                    plus = Mathf.Max(plus, Mathf.Abs(t.x), Mathf.Abs(t.y), Mathf.Abs(t.z));
                }
                return plus;
            }
        }
        public float DureeChangementVue => dureeChangementVue;

        LavageCheval brossage;
        float niveau;
        // Deux voix : celle qui joue, et celle qui s'éteint pendant le fondu vers une autre variante.
        class Voix
        {
            public AudioSource source;
            public float gain, hauteur, fondu, but;
        }
        Voix[] voix;
        int voixActive = -1, derniereVariante = -1;
        float debutVariante;
        Vector3 dernierSens;
        // Le banc : les sons joués pendant le mini-jeu, dans l'ordre.
        public readonly System.Collections.Generic.List<string> VariantesJouees = new System.Collections.Generic.List<string>();
        public float VolumeActuel { get; private set; }

        AudioClip[] Sons => sonsFrottement != null && System.Array.Exists(sonsFrottement, s => s) ? System.Array.FindAll(sonsFrottement, s => s) : FrottementsProvisoires();

        // Brosse ce cheval : le mini-jeu de lavage (un objet à part, créé à la première fois : il déplace son propre repère, qui ne doit pas suivre la brosse) prend la brosse en
        // main et la promène sur le cheval.
        public void Brosser(Cheval cheval, Mains mains)
        {
            if (!brossage) brossage = new GameObject("BrossageCheval").AddComponent<LavageCheval>();
            brossage.Brosser(cheval, mains, this);
        }

        // ───── Le bruit ─────

        // À chaque image du mini-jeu : le déplacement de la brosse sur le poil (m/s, zéro : elle ne frotte pas). Le son monte vite et retombe un peu moins
        // vite ; un nouveau coup de brosse (on repart, on change de sens, ou un long coup dépasse `dureeMaxVariante`) passe à une autre variante.
        public void Frotter(Vector3 deplacement)
        {
            float vitesse = deplacement.magnitude;
            float but = Mathf.SmoothStep(0f, 1f, vitesse / vitessePleinVolume);
            niveau = Mathf.Lerp(niveau, but, 1f - Mathf.Exp(-(but > niveau ? 25f : 10f) * Time.deltaTime));
            if (but <= 0f && niveau < 0.005f)
            {
                Taire();
                return;
            }
            if (voix == null) CreerVoix();
            // Un nouveau coup de brosse ?
            Vector3 sens = vitesse > 0.05f ? deplacement / vitesse : dernierSens;
            bool repart = voixActive < 0 || !voix[voixActive].source.isPlaying;
            bool demiTour = vitesse > 0.05f && dernierSens != Vector3.zero && Vector3.Dot(sens, dernierSens) < -0.3f;
            if (repart || demiTour || Time.time - debutVariante > dureeMaxVariante) NouvelleVariante();
            if (vitesse > 0.05f) dernierSens = sens;
            // Les deux voix : la nouvelle monte, l'ancienne s'éteint, en `fonduVariantes`.
            float pas = Time.deltaTime / fonduVariantes;
            VolumeActuel = 0f;
            foreach (var v in voix)
            {
                v.fondu = Mathf.MoveTowards(v.fondu, v.but, pas);
                if (v.fondu <= 0f)
                {
                    if (v.source.isPlaying) v.source.Stop();
                    continue;
                }
                v.source.volume = volumeFrottement * niveau * v.gain * v.fondu;
                v.source.pitch = Mathf.Lerp(hauteurSon.x, hauteurSon.y, niveau) * v.hauteur;
                VolumeActuel += v.source.volume;
            }
        }

        void CreerVoix()
        {
            voix = new Voix[2];
            for (int i = 0; i < 2; i++)
            {
                var s = gameObject.AddComponent<AudioSource>();
                s.loop = true;
                s.playOnAwake = false;
                s.spatialBlend = 0.7f;
                s.minDistance = 1.5f;
                voix[i] = new Voix { source = s };
            }
        }

        // Une autre variante : un son tiré au hasard (pas le même que le dernier s'il y en a plusieurs), depuis un endroit au hasard, sur l'autre voix.
        void NouvelleVariante()
        {
            var sons = Sons;
            if (sons.Length == 0) return;
            int choix = Random.Range(0, sons.Length);
            if (sons.Length > 1 && choix == derniereVariante) choix = (choix + 1 + Random.Range(0, sons.Length - 1)) % sons.Length;
            derniereVariante = choix;
            if (voixActive >= 0) voix[voixActive].but = 0f;
            voixActive = voixActive == 0 ? 1 : 0;
            var v = voix[voixActive];
            v.source.clip = sons[choix];
            v.source.time = Random.Range(0f, sons[choix].length * 0.9f);
            v.gain = 1f - Random.Range(0f, variationVolume);
            v.hauteur = 1f + Random.Range(-variationHauteur, variationHauteur);
            v.but = 1f;
            v.fondu = 0f;
            v.source.Play();
            debutVariante = Time.time;
            VariantesJouees.Add(sons[choix].name);
            if (VariantesJouees.Count > 64) VariantesJouees.RemoveAt(0);
        }

        // Plus un bruit (fin du mini-jeu).
        public void Taire()
        {
            niveau = 0f;
            VolumeActuel = 0f;
            voixActive = -1;
            dernierSens = Vector3.zero;
            if (voix == null) return;
            foreach (var v in voix)
            {
                v.fondu = v.but = 0f;
                if (v.source.isPlaying) v.source.Stop();
            }
        }

        static AudioClip[] frottementsProvisoires;

        // En attendant de vrais sons : trois frottements différents (graine, bande de fréquences et rythme des poils qui accrochent).
        static AudioClip[] FrottementsProvisoires()
        {
            if (frottementsProvisoires != null && frottementsProvisoires.Length == 3 && frottementsProvisoires[0]) return frottementsProvisoires;
            return frottementsProvisoires = new[]
            {
                FrottementProvisoire("Frottement provisoire 1", 7, 1200f, 6000f, 0.008f, 0.032f),
                FrottementProvisoire("Frottement provisoire 2", 23, 900f, 4500f, 0.012f, 0.05f),
                FrottementProvisoire("Frottement provisoire 3", 41, 1600f, 7500f, 0.006f, 0.022f),
            };
        }

        // 1,4 s de souffle de poils (bruit blanc filtré entre `bandeBasse` et `bandeHaute` Hz), avec des poils qui accrochent (petites rafales irrégulières,
        // une toutes les `grainMin` à `grainMin + grainEcart` s) ; la fin se fond dans le début : la boucle ne claque pas.
        static AudioClip FrottementProvisoire(string nom, int graine, float bandeBasse, float bandeHaute, float grainMin, float grainEcart)
        {
            const int frequence = 44100;
            int n = (int)(1.5f * frequence), fondu = (int)(0.1f * frequence);
            var hasard = new System.Random(graine);
            var brut = new float[n];
            float dt = 1f / frequence;
            float aHaut = 1f / (1f + 2f * Mathf.PI * bandeBasse * dt), aBas = 2f * Mathf.PI * bandeHaute * dt / (1f + 2f * Mathf.PI * bandeHaute * dt);
            float haut = 0f, bas = 0f, avant = 0f, grain = 0f, chute = Mathf.Exp(-1f / (0.012f * frequence));
            int prochainGrain = 0;
            for (int i = 0; i < n; i++)
            {
                float x = (float)(hasard.NextDouble() * 2.0 - 1.0);
                haut = aHaut * (haut + x - avant);
                avant = x;
                bas += aBas * (haut - bas);
                if (i >= prochainGrain)
                {
                    grain = 0.4f + 0.6f * (float)hasard.NextDouble();
                    prochainGrain = i + (int)(frequence * (grainMin + grainEcart * (float)hasard.NextDouble()));
                }
                grain *= chute;
                brut[i] = bas * (0.35f + grain);
            }
            var boucle = new float[n - fondu];
            float crete = 1e-6f;
            for (int i = 0; i < boucle.Length; i++)
            {
                boucle[i] = i < fondu ? brut[i] * (i / (float)fondu) + brut[n - fondu + i] * (1f - i / (float)fondu) : brut[i];
                crete = Mathf.Max(crete, Mathf.Abs(boucle[i]));
            }
            for (int i = 0; i < boucle.Length; i++) boucle[i] *= 0.8f / crete;
            var clip = AudioClip.Create(nom, boucle.Length, 1, frequence, false);
            clip.SetData(boucle, 0);
            return clip;
        }

        void OnDestroy()
        {
            if (brossage) Destroy(brossage.gameObject);
        }
    }
}
