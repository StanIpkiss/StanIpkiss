using UnityEngine;

namespace Ranch
{
    // Mini-jeu du versement à l'abreuvoir : on tient le seau au bord du bac et
    // on règle sa hauteur et son inclinaison. L'eau ne sort que si le bord le
    // plus bas passe sous le niveau d'eau du seau ; plus on penche, plus le jet
    // est fort et va loin (mais l'eau ne fait que déborder : quelques m/s au plus). Le jet suit une vraie trajectoire en cloche : trop
    // faible il tombe devant le bac, trop fort il passe par-dessus. Seule l'eau
    // qui tombe dans le bac compte, le reste est perdu.
    [DefaultExecutionOrder(50)]
    public class Versement : PointEauMiniJeu
    {
        enum Impact { Bac, Bord, Sol }

        const float PasTrajectoire = 0.01f;

        [Header("Versement (repère : +Z = côté joueur, le bac est centré sur l'origine)")]
        [SerializeField] Abreuvoir abreuvoir;
        [SerializeField] LineRenderer jet;
        [Tooltip("Demi-largeur intérieure du bac (le long de Z du repère).")]
        [SerializeField] float demiLargeurInterieure = 0.4f;
        [Tooltip("Demi-largeur extérieure du bac, bords compris.")]
        [SerializeField] float demiLargeurExterieure = 0.5f;
        [SerializeField] float hauteurBords = 0.6f;
        [Tooltip("Hauteur d'eau (dans le seau) au-dessus du bord bas pour verser au maximum.")]
        [SerializeField] float chargeMax = 0.08f;
        [Tooltip("Unités d'eau par seconde au maximum.")]
        [SerializeField] float debitMax = 18f;
        [Tooltip("Multiplie la vitesse de sortie de l'eau (physique : racine(2 g × hauteur d'eau au-dessus du bord)).")]
        [SerializeField] float facteurVitesseJet = 1.6f;

        [Header("Ressenti du jet")]
        [Tooltip("Épaisseur au bord du seau (multipliée par la largeur du LineRenderer) ; le jet s'affine en tombant.")]
        [SerializeField] float epaisseurBord = 1.3f;
        [Tooltip("Le récipient tremble un peu pendant que l'eau sort (selon la force du jet).")]
        [SerializeField] float secousse = 0.4f;

        readonly Vector3[] trajectoire = new Vector3[80];

        void Start()
        {
            sonEau.clip = SonsEau.Ecoulement;
            sonEau.loop = true;
            sonEau.volume = 0f;
            sonEau.Play();
        }

        protected override string DecrireAvecRecipient(Recipient recipientDuJoueur, out bool peutAgir)
        {
            peutAgir = false;
            if (abreuvoir.EstPlein) return "Abreuvoir plein";
            string nom = recipientDuJoueur.Nom;
            if (recipientDuJoueur.EstVide) return $"{char.ToUpper(nom[0])}{nom.Substring(1)} est vide";
            peutAgir = true;
            return $"Vider {nom}";
        }

        protected override void FaireCoulerEau()
        {
            float volumeCible = 0f;
            jet.positionCount = 0;
            if (actif && recipient && !recipient.EstVide)
            {
                LireRecipient(out Vector2 ouverture, out Vector2 axe);
                Vector2 travers = new Vector2(axe.y, -axe.x);
                // Bord le plus bas de l'ouverture, et surface de l'eau telle qu'on la voit (à plat,
                // calculée par le seau) : l'eau sort quand elle dépasse ce bord.
                Vector2 bord = ouverture - travers * Mathf.Sign(Vector2.Dot(travers, Vector2.up)) * recipient.RayonOuverture;
                float niveau = Repere.InverseTransformPoint(new Vector3(Repere.position.x, recipient.NiveauEauMonde, Repere.position.z)).y;
                float charge = niveau - bord.y;
                if (axe.y <= 0f) charge = chargeMax;   // seau retourné : tout sort
                if (charge > 0f)
                {
                    float force = Mathf.Clamp01(charge / chargeMax);
                    // Pas plus vite que ce que l'abreuvoir accepte (son temps de remplissage).
                    float sortie = recipient.Vider(Mathf.Min(debitMax * force, abreuvoir.DebitEntree) * Time.deltaTime);
                    // L'eau déborde à la vitesse que lui donne la hauteur d'eau au-dessus du bord
                    // (Torricelli), vers l'extérieur ; seau tourné vers le bas, elle part vers le bas.
                    float vitesseSortie = Mathf.Sqrt(2f * Gravite * Mathf.Min(charge, chargeMax)) * facteurVitesseJet;
                    Vector2 direction = axe.y >= 0f ? new Vector2(Mathf.Sign(axe.x), 0f) : axe;
                    Vector2 vitesse = direction * vitesseSortie;
                    // Bonbonne : le jet part un peu plus haut, au niveau du bouchon.
                    var impact = TracerJet(bord + axe * recipient.RehausseVersement, vitesse, out int n);
                    jet.positionCount = n;
                    for (int i = 0; i < n; i++) jet.SetPosition(i, trajectoire[i]);
                    jet.widthMultiplier = 0.02f + 0.04f * force;
                    DessinerEpaisseur(jet, trajectoire, n, PasTrajectoire, vitesse, epaisseurBord);
                    recipient.Secouer(secousse * force);

                    Vector3 point = trajectoire[n - 1];
                    if (impact == Impact.Bac)
                    {
                        bool deborde = abreuvoir.Ajouter(sortie) < sortie - 0.0001f;
                        abreuvoir.Agiter(2.5f * force * Time.deltaTime);
                        Eclabousser(point, deborde ? 120f : 60f * force);
                        // Comme une bouteille qu'on remplit : plus le bac est plein, plus la note monte.
                        sonEau.pitch = Mathf.Lerp(0.8f, 1.45f, abreuvoir.Niveau);
                    }
                    else
                    {
                        Eclabousser(point, 100f * force);
                        sonEau.pitch = 0.7f;
                    }
                    volumeCible = 0.3f + 0.4f * force;
                }
            }
            sonEau.volume = Mathf.MoveTowards(sonEau.volume, volumeCible, Time.deltaTime * 4f);
        }

        // Trajectoire du jet depuis le bord du seau, arrêtée au premier obstacle :
        // la surface de l'eau du bac, le haut d'un bord du bac, ou le sol.
        Impact TracerJet(Vector2 depart, Vector2 vitesse, out int n)
        {
            float surface = abreuvoir.HauteurSurface - Repere.position.y;
            n = 0;
            trajectoire[n++] = VersMonde(depart);
            bool dansLeBac = false;
            Vector2 precedent = depart;
            for (int i = 1; i < trajectoire.Length; i++)
            {
                float t = i * PasTrajectoire;
                Vector2 p = depart + vitesse * t + new Vector2(0f, -0.5f * Gravite * t * t);

                // Passage à hauteur des bords : soit il entre dans le bac, soit il touche un bord.
                if (!dansLeBac && precedent.y > hauteurBords && p.y <= hauteurBords)
                {
                    float k = (precedent.y - hauteurBords) / (precedent.y - p.y);
                    float u = Mathf.Lerp(precedent.x, p.x, k);
                    if (Mathf.Abs(u) < demiLargeurInterieure) dansLeBac = true;
                    else if (Mathf.Abs(u) <= demiLargeurExterieure)
                    {
                        trajectoire[n++] = VersMonde(new Vector2(u, hauteurBords));
                        return Impact.Bord;
                    }
                }
                if (dansLeBac)
                {
                    // Dans le bac, l'eau descend le long des parois jusqu'à la surface.
                    p.x = Mathf.Clamp(p.x, -demiLargeurInterieure, demiLargeurInterieure);
                    if (p.y <= surface)
                    {
                        trajectoire[n++] = VersMonde(new Vector2(p.x, surface));
                        return Impact.Bac;
                    }
                }
                if (p.y <= 0f)
                {
                    trajectoire[n++] = VersMonde(new Vector2(p.x, 0f));
                    return Impact.Sol;
                }
                trajectoire[n++] = VersMonde(p);
                precedent = p;
                if (n == trajectoire.Length) break;
            }
            return dansLeBac ? Impact.Bac : Impact.Sol;
        }

    }
}
