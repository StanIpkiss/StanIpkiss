using UnityEngine;

namespace Ranch
{
    // La cuve de la voiture citerne. Pour la remplir : prendre le tuyau, le mettre dans la source, puis
    // appuyer sur Marche (boutons sur le flanc) ; Arrêt coupe la pompe (elle s'arrête seule quand la cuve
    // est pleine), puis on range le tuyau. Tuyau dans la citerne d'un abreuvoir relié à la source, la
    // pompe la vide dedans (arrêt seul quand la cuve est vide ou la citerne de l'abreuvoir pleine).
    // Garée près d'un abreuvoir simple ou double (tuyau rangé), [E] la vide dedans à débit fixe.
    // On conduit la voiture en visant la cabine (son composant VoitureCiterne).
    public class Citerne : MonoBehaviour, IInteractif
    {
        [SerializeField] ReglagesRanch reglages;
        [SerializeField] Vehicule voiture;
        [SerializeField] TuyauCiterne tuyau;
        [Tooltip("Le bruit de la pompe (et de l'eau quand elle entre).")]
        [SerializeField] AudioSource sonPompe;
        [Tooltip("Distance max entre la cuve et l'abreuvoir où la vider (m).")]
        [SerializeField] float portee = 8f;

        [Header("Stockage")]
        [Tooltip("Eau que contient la cuve.")]
        [SerializeField] float contenance = 800f;
        [Tooltip("Secondes pour remplir la cuve vide à la pompe (tuyau dans la source).")]
        [SerializeField] float tempsRemplissage = 26.7f;
        [Tooltip("Secondes pour vider la cuve pleine dans un abreuvoir (sans compter ce que l'abreuvoir accepte).")]
        [SerializeField] float tempsVidage = 26.7f;
        [Tooltip("La jauge à l'arrière de la cuve : étirée en hauteur selon le niveau d'eau.")]
        [SerializeField] Transform jauge;

        Abreuvoir vidageVers;

        public float Eau { get; private set; }
        public float Capacite => contenance;
        public bool EstPleine => Eau >= Capacite - 0.01f;
        public bool PompeEnMarche { get; private set; }
        public TuyauCiterne Tuyau => tuyau;

        void Start()
        {
            // La voiture roule à travers ses propres pièces (cuve, support du tuyau, boutons) sans s'y bloquer.
            foreach (var c in voiture.GetComponentsInChildren<Collider>(true))
                if (c != voiture.Corps) Physics.IgnoreCollision(c, voiture.Corps, true);
            if (sonPompe)
            {
                sonPompe.clip = SonsEau.Ecoulement;
                sonPompe.loop = true;
            }
        }

        public void Restaurer(float eau) => Eau = Mathf.Clamp(eau, 0f, Capacite);

        // Les boutons de la pompe.
        public void Pompe(bool marche) => PompeEnMarche = marche && PeutPomper;

        // L'abreuvoir que la pompe remplit (tuyau dans sa citerne), sinon null : la pompe prend l'eau.
        public Abreuvoir AbreuvoirBranche => tuyau ? tuyau.AbreuvoirBranche : null;
        public bool EstVide => Eau <= 0.01f;

        // Tuyau dans un abreuvoir : il faut de l'eau et de la place chez lui ; sinon, de la place dans la cuve.
        public bool PeutPomper => AbreuvoirBranche ? !EstVide && !AbreuvoirBranche.CiternePleine : !EstPleine;

        // Les abreuvoirs qu'on vide avec [E]. Celui relié à la source se remplit par le tuyau et la pompe,
        // et on ne vide rien avec [E] tant que le tuyau est sorti.
        Abreuvoir AbreuvoirProche()
        {
            if (tuyau && tuyau.Sorti) return null;
            foreach (var abreuvoir in Abreuvoir.Tous)
                if (!abreuvoir.RelieALaSource && Vector3.Distance(abreuvoir.transform.position, transform.position) <= portee) return abreuvoir;
            return null;
        }

        public string Decrire(Mains mains, out bool peutAgir)
        {
            peutAgir = false;
            // Le niveau se lit sur la jauge : pas de chiffres à l'écran, et rien quand il n'y a rien à faire.
            if (vidageVers) return "La citerne se vide dans l'abreuvoir…";
            var abreuvoir = AbreuvoirProche();
            if (abreuvoir && Eau > 0.5f)
            {
                if (abreuvoir.EstPlein) return "L'abreuvoir est plein";
                peutAgir = true;
                return "Vider la citerne dans l'abreuvoir";
            }
            return null;
        }

        public void Interagir(Mains mains)
        {
            var abreuvoir = AbreuvoirProche();
            if (abreuvoir && Eau > 0.5f) vidageVers = abreuvoir;
        }

        void Update()
        {
            // On repart en voiture : l'eau s'arrête de couler et la pompe se coupe.
            if (voiture.EstConduite)
            {
                vidageVers = null;
                PompeEnMarche = false;
            }
            if (jauge) jauge.localScale = new Vector3(1f, Mathf.Max(0.001f, Eau / Mathf.Max(Capacite, 0.01f)), 1f);

            // Tuyau dans la source : la pompe prend l'eau. Dans la citerne d'un abreuvoir : elle la lui donne,
            // au plus lent des deux (la cuve qui se vide, la citerne de l'abreuvoir qui se remplit).
            // Dès qu'il n'y a plus rien à faire (cuve pleine, cuve vide, abreuvoir plein), elle s'arrête seule.
            float niveauRempli = -1f;
            var abreuvoirBranche = AbreuvoirBranche;
            if (PompeEnMarche && tuyau && tuyau.DansSource)
            {
                Eau = Mathf.Min(Capacite, Eau + contenance / Mathf.Max(0.1f, tempsRemplissage) * Time.deltaTime);
                niveauRempli = Eau / Capacite;
            }
            else if (PompeEnMarche && abreuvoirBranche)
            {
                float debit = Mathf.Min(contenance / Mathf.Max(0.1f, tempsVidage), abreuvoirBranche.DebitEntree) * Time.deltaTime;
                Eau -= abreuvoirBranche.Ajouter(Mathf.Min(debit, Eau));
                niveauRempli = abreuvoirBranche.StockCiterne / Mathf.Max(abreuvoirBranche.CapaciteCiterne, 0.01f);
            }
            if (PompeEnMarche && !PeutPomper) PompeEnMarche = false;
            if (sonPompe)
            {
                if (PompeEnMarche && !sonPompe.isPlaying) sonPompe.Play();
                if (!PompeEnMarche && sonPompe.isPlaying) sonPompe.Stop();
                // À vide, la pompe tourne aigu ; quand l'eau passe, la note monte avec le niveau de ce qu'on
                // remplit (comme une bouteille qu'on remplit).
                sonPompe.pitch = niveauRempli >= 0f ? Mathf.Lerp(0.8f, 1.2f, niveauRempli) : 1.5f;
            }

            if (vidageVers)
            {
                // Au plus lent des deux : la cuve qui se vide, l'abreuvoir qui se remplit.
                float debit = Mathf.Min(contenance / Mathf.Max(0.1f, tempsVidage), vidageVers.DebitEntree) * Time.deltaTime;
                float versee = vidageVers.Ajouter(Mathf.Min(debit, Eau));
                vidageVers.Agiter(0.5f * Time.deltaTime);
                Eau -= versee;
                if (Eau <= 0.01f || versee <= 0f) vidageVers = null;
            }
        }
    }
}
