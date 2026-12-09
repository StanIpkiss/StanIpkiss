using UnityEngine;

namespace Ranch
{
    // Base des mini-jeux où l'outil est le seau (sources, abreuvoir) : il faut
    // l'avoir en main, le mini-jeu le tient par le centre de son ouverture, et
    // chaque point d'eau décide seulement de la façon dont l'eau entre ou sort.
    public abstract class PointEauMiniJeu : MiniJeu
    {
        [Header("Eau")]
        [SerializeField] protected ParticleSystem eclaboussures;
        [SerializeField] protected AudioSource sonEau;

        [Header("Filet (l'eau qui coule se voit bouger)")]
        [Tooltip("Renflements qui descendent le long du filet (0 = filet lisse).")]
        [SerializeField, Range(0f, 0.5f)] protected float ondulation = 0.22f;
        [SerializeField] protected float frequenceOndulation = 30f;

        protected const float Gravite = 9.81f;

        float gerbes;
        readonly AnimationCurve courbeEpaisseur = new AnimationCurve();
        Keyframe[] clesEpaisseur;

        // Le récipient qui fait le geste : celui de l'employé qui s'en sert, sinon celui du joueur.
        protected Recipient recipient => utilisateur ? recipientEmploye : mains ? mains.Recipient : null;

        public sealed override string Decrire(Mains mainsDuJoueur, out bool peutAgir)
        {
            var tenu = mainsDuJoueur.Recipient;
            // Sans récipient en main, rien à faire ici : au plus un état (ce qui reste dans un abreuvoir).
            if (!tenu.EnMain)
            {
                peutAgir = false;
                return DecrireSansRecipient();
            }
            if (utilisateur)
            {
                peutAgir = false;
                return $"{utilisateur.Nom} s'en sert";
            }
            return DecrireAvecRecipient(tenu, out peutAgir);
        }

        // ───── Un employé s'en sert : les mêmes gestes (le même seau tenu, la même eau), sans caméra ni souris ─────

        Recipient recipientEmploye;

        // La hauteur et la distance auxquelles un employé commence son geste.
        protected virtual float HauteurDepartEmploye => hauteurDepart;
        protected virtual float DistanceEmploye => distanceOutil;

        // La pose du seau au début du geste (l'employé l'y amène avant de commencer).
        public void PoseDepart(Recipient seau, out Vector3 position, out Quaternion rotation) =>
            PoseDuSeau(seau, HauteurDepartEmploye, 0f, DistanceEmploye, out position, out rotation);

        public bool Utiliser(Employe employe, Recipient seau)
        {
            if (!Libre || !seau) return false;
            utilisateur = employe;
            recipientEmploye = seau;
            hauteur = HauteurDepartEmploye;
            inclinaison = 0f;
            distance = DistanceEmploye;
            QuandEmployeCommence();
            return true;
        }

        // Un employé commence son geste (pour remettre à zéro ce que le point d'eau retient de son geste précédent).
        protected virtual void QuandEmployeCommence() { }

        public void Liberer(Employe employe)
        {
            if (utilisateur != employe) return;
            utilisateur = null;
            recipientEmploye = null;
            QuandEmployeFinit();
        }

        // Un employé a fini son geste (pour remettre en place ce qu'il a ouvert).
        protected virtual void QuandEmployeFinit() { }

        // Chaque image où un employé s'en sert : il règle hauteur, inclinaison (et distance) comme le ferait la souris.
        protected virtual void PiloterEmploye() { }

        protected override void Update()
        {
            if (utilisateur && recipientEmploye)
            {
                PiloterEmploye();
                inclinaison = Mathf.Clamp(inclinaison, limitesInclinaison.x, limitesInclinaison.y);
                hauteur = Mathf.Clamp(hauteur, limitesHauteur.x, limitesHauteur.y);
                PoseDuSeau(recipientEmploye, hauteur, inclinaison, distance, out var position, out var rotation);
                recipientEmploye.transform.SetPositionAndRotation(position, rotation);
            }
            base.Update();
        }

        // Le seau tenu par le centre de son ouverture (à « h » et « d »), penché de « incl » degrés.
        void PoseDuSeau(Recipient seau, float h, float incl, float d, out Vector3 position, out Quaternion rotation)
        {
            float angle = incl * Mathf.Deg2Rad;
            Vector3 axe = new Vector3(0f, Mathf.Cos(angle), -Mathf.Sin(angle));
            position = Repere.TransformPoint(new Vector3(0f, h, d) - axe * seau.HauteurTotale);
            rotation = Repere.rotation * Quaternion.Euler(-incl, 0f, 0f);
        }

        protected virtual string DecrireSansRecipient() => null;

        protected virtual string DecrireAvecRecipient(Recipient recipientDuJoueur, out bool peutAgir)
        {
            peutAgir = !recipientDuJoueur.EstPlein;
            string nom = recipientDuJoueur.Nom;
            return peutAgir ? $"Remplir {nom}" : $"{char.ToUpper(nom[0])}{nom.Substring(1)} est déjà plein{(recipientDuJoueur.Feminin ? "e" : "")}";
        }

        // Le point réglé est le centre de l'ouverture : le seau pivote autour, comme quand on vise.
        protected override void PlacerOutil()
        {
            float angle = inclinaison * Mathf.Deg2Rad;
            Vector3 axe = new Vector3(0f, Mathf.Cos(angle), -Mathf.Sin(angle));
            Vector3 ouverture = new Vector3(0f, hauteur, distance);
            recipient.Tenir(Repere.TransformPoint(ouverture - axe * recipient.HauteurTotale),
                Repere.rotation * Quaternion.Euler(-inclinaison, 0f, 0f));
        }

        protected override void Terminer()
        {
            recipient.Lacher();
        }

        protected override void MettreAJour() => FaireCoulerEau();

        // Ce que fait l'eau de ce point d'eau cette frame (et ce qui entre ou sort du seau).
        protected abstract void FaireCoulerEau();

        // Le seau tel qu'il est réellement placé, dans le plan du point d'eau
        // (u = Z local, v = Y local) : centre de l'ouverture et axe (vers l'ouverture).
        protected void LireRecipient(out Vector2 ouverture, out Vector2 axe)
        {
            Vector3 b = Repere.InverseTransformPoint(recipient.transform.TransformPoint(0f, recipient.HauteurTotale, 0f));
            Vector3 a = Repere.InverseTransformDirection(recipient.transform.up);
            ouverture = new Vector2(b.z, b.y);
            axe = new Vector2(a.z, a.y).normalized;
        }

        protected void Eclabousser(Vector3 position, float parSeconde)
        {
            Emettre(eclaboussures, position, parSeconde, ref gerbes);
        }

        // Épaisseur d'un filet tracé en cloche (point i à l'instant i × pas) : il s'affine en
        // accélérant (même débit, eau plus rapide) et des renflements descendent avec l'eau.
        // Après le point « entree » (s'il y en a un), il s'affine encore : il est dans le récipient.
        // Retourne la position de l'entrée le long du filet (0 à 1).
        protected float DessinerEpaisseur(LineRenderer ligne, Vector3[] points, int n, float pas, Vector2 vitesseDepart,
            float epaisseur, int entree = -1, float epaisseurDedans = 1f)
        {
            if (n < 2) return 1f;
            float longueurTotale = 0f;
            for (int i = 1; i < n; i++) longueurTotale += Vector3.Distance(points[i - 1], points[i]);
            if (longueurTotale <= 0f) return 1f;

            // (le même tableau d'une image à l'autre : « keys » en copie le contenu ; il n'est refait que si le nombre de points change)
            if (clesEpaisseur == null || clesEpaisseur.Length != n) clesEpaisseur = new Keyframe[n];
            var cles = clesEpaisseur;
            float longueur = 0f, fractionEntree = 1f;
            float vitesseInitiale = Mathf.Max(vitesseDepart.magnitude, 0.01f);
            for (int i = 0; i < n; i++)
            {
                if (i > 0) longueur += Vector3.Distance(points[i - 1], points[i]);
                float fraction = i == n - 1 ? 1f : longueur / longueurTotale;
                if (i == entree) fractionEntree = fraction;
                float t = i * pas;
                float vitesse = (vitesseDepart + new Vector2(0f, -Gravite * t)).magnitude;
                float affinement = Mathf.Sqrt(vitesseInitiale / Mathf.Max(vitesse, 0.01f));
                float renflement = 1f + ondulation * Mathf.Sin((Time.time - t) * frequenceOndulation);
                float dedans = entree >= 0 && i > entree ? epaisseurDedans : 1f;
                cles[i] = new Keyframe(fraction, epaisseur * affinement * renflement * dedans);
            }
            courbeEpaisseur.keys = cles;
            ligne.widthCurve = courbeEpaisseur;
            return fractionEntree;
        }
    }
}
