using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Ce qu'ont en commun les récipients d'eau qu'on porte (seau, bonbonne) : en main, il se remplit aux
    // sources et se vide dans l'abreuvoir, chaque fois par un mini-jeu (PointEauMiniJeu) qui le tient
    // directement dans le monde ; le reste du temps il suit la caméra en se balançant. On peut le poser
    // au sol (il garde son eau) et le reprendre avec [E], ou le ranger dans l'inventaire.
    // L'eau reste à plat quelle que soit l'inclinaison (shader EauDansRecipient) et ballotte quand on bouge.
    // Chaque récipient ajoute ce qui lui est propre dans son script (Seau, Bonbonne).
    // Exécuté après les mini-jeux pour suivre la caméra une fois qu'elle a bougé.
    [DefaultExecutionOrder(100)]
    public abstract class Recipient : MonoBehaviour, IInteractif, IObjetInventaire
    {
        [SerializeField] protected ReglagesRanch reglages;
        [Tooltip("Sert au balancement quand on marche (vide : le corps du joueur qui le tient, trouvé tout seul).")]
        [SerializeField] CharacterController porteur;
        [Tooltip("Position dans les mains, par rapport à la caméra (en bas à droite de l'écran). Réglée ici, sur le " +
                 "récipient : elle ne dépend pas de sa place dans le prefab du joueur.")]
        [SerializeField] Vector3 positionEnMain = new Vector3(0.3f, -0.42f, 0.62f);

        [Header("Stockage")]
        [Tooltip("Eau qu'il contient.")]
        [SerializeField] float contenance = 40f;
        [Tooltip("Secondes pour le remplir vide sous le filet de la source (bien placé).")]
        [SerializeField] float tempsRemplissage = 3.3f;

        [Header("Ouverture (utilisée par les mini-jeux pour savoir où l'eau entre et sort)")]
        [Tooltip("Hauteur de l'ouverture depuis le fond.")]
        [SerializeField] float hauteurOuverture = 0.22f;
        [SerializeField] float rayonOuverture = 0.1f;

        [Header("Eau visible")]
        [Tooltip("Le volume d'eau (cylindre, shader EauDansRecipient) : tout l'intérieur, coupé à plat selon le remplissage.")]
        [SerializeField] Transform volumeEau;
        [Tooltip("Hauteur du fond intérieur.")]
        [SerializeField] float fondEau = 0.02f;
        [Tooltip("Hauteur de l'eau quand il est plein.")]
        [SerializeField] float hautEau = 0.2f;

        [Tooltip("Collider activé seulement quand il est posé, pour pouvoir le viser et le reprendre.")]
        [SerializeField] Collider prise;
        [Tooltip("Coché : il se range (caché) dès le lancement. Sert au modèle des exemplaires achetés.")]
        [SerializeField] bool rangeAuDepart;

        [Header("Ressenti (secondes)")]
        [SerializeField] float dureeApproche = 0.3f;
        [SerializeField] float dureeRetour = 0.3f;
        [Tooltip("Ballottement de l'eau quand on bouge.")]
        [SerializeField] float ballottement = 0.6f;
        [Tooltip("L'eau entraînée quand on le fait tourner (degrés d'inclinaison par degré/seconde).")]
        [SerializeField] float entrainementRotation = 0.04f;
        [Tooltip("Tremblement (m) quand un jet le frappe.")]
        [SerializeField] float amplitudeTremblement = 0.0025f;

        float phasePas;
        float poidsMonde;              // 0 = en main, 1 = sur la cible dans le monde
        Vector3 cibleMonde;
        Quaternion rotationMonde = Quaternion.identity;
        Vector3 positionPrecedente, vitessePrecedente;
        Quaternion rotationPrecedente = Quaternion.identity;
        Vector2 inclinaisonEau, vitesseInclinaison;
        float secousseRecue;
        Transform main;
        Renderer rendusEau;
        MaterialPropertyBlock proprietesEau;

        // Tous les récipients (en main, rangés ou posés).
        static readonly List<Recipient> tous = new List<Recipient>();
        public static IReadOnlyList<Recipient> Tous => tous;

        // Ce que chaque récipient dit de lui-même.
        public abstract TypeObjet Type { get; }
        // Avec son article, pour les messages (« le seau », « la bonbonne »).
        public abstract string Nom { get; }
        // Pour accorder les messages (« pose-la », « pleine »).
        public bool Feminin => Nom.StartsWith("la ");

        public int Niveau => 0;
        public float Eau { get; private set; }
        public float Capacite => contenance;
        // Eau qui entre par seconde quand il est bien placé sous un filet : de vide à plein en « temps de remplissage ».
        public float DebitRemplissage => contenance / Mathf.Max(0.1f, tempsRemplissage);
        public float Remplissage => contenance > 0f ? Eau / contenance : 0f;
        public bool EstPlein => Eau >= contenance - 0.01f;
        public bool EstVide => Eau <= 0.01f;
        public float HauteurTotale => hauteurOuverture;
        public float RayonOuverture => rayonOuverture;
        // Rayon de ce qui dépasse sous l'ouverture : le jet qui passe dans ce rayon tape sur le récipient.
        public virtual float RayonExterieur => rayonOuverture;
        // Quand on verse, le jet part de cette hauteur au-dessus de l'ouverture.
        public virtual float RehausseVersement => 0f;
        // Hauteur de la surface de l'eau depuis le fond (là où le jet s'arrête dedans).
        public float HauteurEau => Mathf.Lerp(fondEau, hautEau, Remplissage);

        // Faux quand il est posé au sol ou rangé dans l'inventaire.
        public bool EnMain { get; private set; } = true;
        // Vrai pendant un geste : pas d'autre interaction ni de déplacement.
        public bool Occupe { get; private set; }
        // Vrai pendant qu'un mini-jeu le tient dans le monde.
        protected bool TenuParMiniJeu { get; private set; }
        public bool EstPose => !EnMain && gameObject.activeSelf && !transform.parent;

        protected virtual void Awake()
        {
            tous.Add(this);
            main = transform.parent;
            // Sous la caméra du joueur : remis à sa place en main (sa position dans la scène ou le prefab ne compte pas).
            if (main) transform.localPosition = positionEnMain;
            if (!porteur) porteur = GetComponentInParent<CharacterController>(true);
            positionPrecedente = transform.position;
            rotationPrecedente = transform.rotation;
            if (reglages.seauPleinAuDepart) Eau = contenance;
            // dans personne (posé tout seul dans une scène) : il est au sol, on peut le prendre ; sinon, en main
            if (!main) EnMain = false;
            if (prise) prise.enabled = !main;
            if (rangeAuDepart) Ranger();
        }

        void OnDestroy() => tous.Remove(this);

        // ───── Inventaire, sol ─────

        // Un nouvel exemplaire, vide et rangé (acheté au magasin) : une copie de ce récipient.
        public Recipient Copier()
        {
            var copie = Instantiate(this, main);
            copie.gameObject.SetActive(true);
            // Le modèle peut être posé au sol : la copie reprend sa place en main, pas la sienne.
            copie.main = main;
            copie.positionEnMain = positionEnMain;
            copie.transform.localPosition = positionEnMain;
            copie.transform.localRotation = Quaternion.identity;
            copie.name = name;
            copie.Vider(copie.Eau);
            copie.Ranger();
            return copie;
        }

        // Posé debout sur le sol, devant le joueur. Il garde son eau.
        public void Poser()
        {
            if (!EnMain || Occupe) return;
            Vector3 devant = porteur.transform.position + porteur.transform.forward * 0.8f + Vector3.up;
            Vector3 sol = Physics.Raycast(devant, Vector3.down, out RaycastHit impact, 3f, ~0, QueryTriggerInteraction.Ignore)
                ? impact.point : devant + Vector3.down;
            transform.SetParent(null, true);
            transform.SetPositionAndRotation(sol, Quaternion.Euler(0f, porteur.transform.eulerAngles.y, 0f));
            EnMain = false;
            if (prise) prise.enabled = true;
        }

        // Posé au sol à cet endroit (sauvegarde).
        public void PoserA(Vector3 position, float rotationY)
        {
            gameObject.SetActive(true);
            transform.SetParent(null, true);
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, rotationY, 0f));
            EnMain = false;
            if (prise) prise.enabled = true;
        }

        // Porté par un employé : dans sa main (« main », son repère), visible ; il reste à lui jusqu'à ce que le joueur
        // le reprenne dans son inventaire (Ranger le remet alors du côté du joueur).
        public void Porter(Transform mainEmploye)
        {
            gameObject.SetActive(true);
            transform.SetParent(mainEmploye, false);
            transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            EnMain = false;
            if (prise) prise.enabled = false;
        }

        // Dans les mains (depuis le sol ou l'inventaire).
        public void Sortir(Mains mains)
        {
            // Accroché au point de tenue (sous la caméra) : le corps le rapproche si la main ne l'atteint pas (Docs/Objets.md « Prise en main »).
            // (posé dans la scène, ou copié d'un prefab : il n'était à personne, il est maintenant à ce joueur)
            if (mains && (!main || main == mains.CameraJoueur)) main = mains.PointDeTenue;
            if (!porteur && mains) porteur = mains.GetComponentInParent<CharacterController>(true);
            gameObject.SetActive(true);
            transform.SetParent(main, false);
            transform.localPosition = positionEnMain;
            poidsMonde = 0f;
            EnMain = true;
            if (prise) prise.enabled = false;
        }

        // Rangé dans l'inventaire : caché, il garde son eau.
        public void Ranger()
        {
            transform.SetParent(main, false);
            transform.localPosition = positionEnMain;
            EnMain = false;
            if (prise) prise.enabled = false;
            gameObject.SetActive(false);
        }

        public string Decrire(Mains mains, out bool peutAgir)
        {
            // Ce qu'on tient (la brouette) est rangé pour le prendre ; pas avec la pancarte ou une bête.
            peutAgir = !EnMain && !mains.BeteMenee && !mains.Pancarte && mains.Inventaire.APlace;
            if (mains.Pancarte) return "Les mains sont prises par la pancarte (remets-la sur son poteau)";
            if (mains.BeteMenee) return $"Les mains sont prises par le licol de {mains.BeteMenee.Nom}";
            if (!mains.Inventaire.APlace) return "Inventaire plein";
            return $"Prendre {Nom}";
        }

        public void Interagir(Mains mains) => mains.Inventaire.Prendre(this);

        // ───── L'eau ─────

        // Sauvegarde : l'eau qu'il contenait.
        public void RestaurerEau(float eau) => Eau = Mathf.Clamp(eau, 0f, contenance);

        // Retourne la quantité réellement entrée (il ne déborde pas au-delà de sa contenance).
        public float Remplir(float quantite)
        {
            float ajoutee = Mathf.Min(quantite, contenance - Eau);
            Eau += ajoutee;
            return ajoutee;
        }

        // Retourne la quantité réellement sortie.
        public float Vider(float quantite)
        {
            float sortie = Mathf.Min(quantite, Eau);
            Eau -= sortie;
            return sortie;
        }

        // ───── Les mini-jeux ─────

        // Le mini-jeu en cours le place lui-même, chaque frame.
        public void Tenir(Vector3 position, Quaternion rotation)
        {
            TenuParMiniJeu = true;
            Occupe = true;
            cibleMonde = position;
            rotationMonde = rotation;
        }

        public void Lacher()
        {
            if (!TenuParMiniJeu) return;
            TenuParMiniJeu = false;
            StartCoroutine(RevenirEnMain());
        }

        IEnumerator RevenirEnMain()
        {
            float depart = poidsMonde;
            yield return Transition(dureeRetour, t => poidsMonde = depart * (1f - t));
            Occupe = false;
        }

        // Un jet qui le frappe le fait trembler un peu (à rappeler chaque frame).
        public void Secouer(float force) => secousseRecue = Mathf.Max(secousseRecue, force);

        // ───── Chaque frame ─────

        // En main (suit la caméra, reste droit) mélangé à une cible dans le monde pendant les gestes.
        // Après Update pour suivre la caméra.
        protected virtual void LateUpdate()
        {
            if (!EnMain)
            {
                AnimerSurface();
                return;
            }
            if (TenuParMiniJeu) poidsMonde = Mathf.MoveTowards(poidsMonde, 1f, Time.deltaTime / Mathf.Max(dureeApproche, 0.0001f));
            Transform parent = transform.parent;
            Vector3 vitesse = porteur ? porteur.velocity : Vector3.zero;
            float allure = Mathf.Clamp01(new Vector2(vitesse.x, vitesse.z).magnitude / 5f);
            phasePas += allure * Time.deltaTime * 9f;
            Vector3 balancement = new Vector3(Mathf.Cos(phasePas) * 0.012f, -Mathf.Abs(Mathf.Sin(phasePas)) * 0.02f, 0f) * allure;

            // Porté à bout de bras par l'anse (Docs/Objets.md « Prise en main ») : il suit la direction du regard mais pas son inclinaison
            // (en baissant les yeux, il restait accroché au regard et passait devant le joueur, bras tendu).
            Quaternion rotationMain = Quaternion.Euler(0f, parent.eulerAngles.y, 0f);
            Vector3 positionMain = parent.position + rotationMain * (positionEnMain + balancement);
            float t = Mathf.SmoothStep(0f, 1f, poidsMonde);
            transform.SetPositionAndRotation(
                Vector3.Lerp(positionMain, cibleMonde, t) + Tremblement(),
                Quaternion.Slerp(rotationMain, rotationMonde, t));

            AnimerSurface();
        }

        Vector3 Tremblement()
        {
            if (secousseRecue <= 0f) return Vector3.zero;
            float temps = Time.time * 15f;
            var bruit = new Vector3(Mathf.PerlinNoise(temps, 0.3f), Mathf.PerlinNoise(1.7f, temps), Mathf.PerlinNoise(temps, 4.1f)) - Vector3.one * 0.5f;
            Vector3 decalage = bruit * (2f * amplitudeTremblement * secousseRecue);
            secousseRecue = Mathf.MoveTowards(secousseRecue, 0f, Time.deltaTime * 6f);
            return decalage;
        }

        // L'eau penche à l'opposé des accélérations (ressort amorti) : le récipient a du poids.
        void AnimerSurface()
        {
            float dt = Mathf.Max(Time.deltaTime, 0.0001f);
            Vector3 vitesse = (transform.position - positionPrecedente) / dt;
            Vector3 acceleration = Vector3.ClampMagnitude((vitesse - vitessePrecedente) / dt, 30f);
            positionPrecedente = transform.position;
            vitessePrecedente = vitesse;

            Vector3 locale = transform.InverseTransformDirection(acceleration);
            Vector2 cible = new Vector2(locale.z, -locale.x) * ballottement;

            // Quand on le fait tourner, l'eau est un peu entraînée puis revient à plat.
            (transform.rotation * Quaternion.Inverse(rotationPrecedente)).ToAngleAxis(out float angle, out Vector3 axe);
            rotationPrecedente = transform.rotation;
            if (angle > 180f) angle -= 360f;
            if (!float.IsNaN(axe.x) && !float.IsInfinity(axe.x))
            {
                Vector3 rotationLocale = transform.InverseTransformDirection(axe * (angle / dt));
                cible += new Vector2(rotationLocale.x, rotationLocale.z) * entrainementRotation;
            }
            vitesseInclinaison += (cible - inclinaisonEau) * 120f * dt - vitesseInclinaison * 8f * dt;
            inclinaisonEau += vitesseInclinaison * dt;
            inclinaisonEau = Vector2.ClampMagnitude(inclinaisonEau, 12f);

            AnimerEau();
        }

        // Le cylindre d'eau remplit tout l'intérieur ; le shader EauDansRecipient le coupe par un plan
        // horizontal (qui ballotte), placé à la hauteur qui garde la bonne quantité d'eau.
        void AnimerEau()
        {
            if (!volumeEau) return;
            volumeEau.gameObject.SetActive(!EstVide);
            if (EstVide) return;
            float hauteur = hautEau - fondEau;
            volumeEau.localPosition = new Vector3(0f, fondEau + hauteur / 2f, 0f);
            volumeEau.localScale = new Vector3(volumeEau.localScale.x, hauteur / 2f, volumeEau.localScale.z);

            Vector3 normale = Quaternion.AngleAxis(inclinaisonEau.x, transform.right)
                * Quaternion.AngleAxis(inclinaisonEau.y, transform.forward) * Vector3.up;
            Vector3 point = volumeEau.parent.TransformPoint(0f, fondEau, 0f);
            point.y = NiveauEauMonde;
            if (!rendusEau) rendusEau = volumeEau.GetComponent<Renderer>();
            proprietesEau ??= new MaterialPropertyBlock();
            rendusEau.GetPropertyBlock(proprietesEau);
            proprietesEau.SetVector("_PlanPoint", point);
            proprietesEau.SetVector("_PlanNormale", normale);
            rendusEau.SetPropertyBlock(proprietesEau);
        }

        // Hauteur (monde) de la surface de l'eau, selon son inclinaison : on cherche le plan horizontal
        // sous lequel se trouve la part « Remplissage » du cylindre intérieur.
        public float NiveauEauMonde
        {
            get
            {
                Transform forme = volumeEau ? volumeEau.parent : transform;
                float hauteur = hautEau - fondEau;
                float rayon = volumeEau ? volumeEau.localScale.x / 2f : RayonExterieur;
                float cos = Vector3.Dot(forme.up, Vector3.up);
                float sin = Mathf.Sqrt(Mathf.Max(0f, 1f - cos * cos));
                float bas = Mathf.Min(0f, hauteur * cos) - rayon * sin, haut = Mathf.Max(0f, hauteur * cos) + rayon * sin;
                for (int i = 0; i < 14; i++)
                {
                    float milieu = (bas + haut) / 2f;
                    if (PartSous(milieu, hauteur, rayon, cos, sin) < Remplissage) bas = milieu;
                    else haut = milieu;
                }
                return forme.TransformPoint(0f, fondEau, 0f).y + (bas + haut) / 2f;
            }
        }

        // Part du cylindre (penché de cos/sin, fond à la hauteur 0) sous la hauteur « niveau » :
        // somme de tranches, chacune un disque coupé par une corde.
        static float PartSous(float niveau, float hauteur, float rayon, float cos, float sin)
        {
            const int tranches = 16;
            float somme = 0f;
            for (int k = 0; k < tranches; k++)
            {
                float centre = (k + 0.5f) / tranches * hauteur * cos;
                float u = sin > 0.0001f ? Mathf.Clamp((niveau - centre) / (rayon * sin), -1f, 1f) : (niveau >= centre ? 1f : -1f);
                somme += (Mathf.PI - Mathf.Acos(u) + u * Mathf.Sqrt(1f - u * u)) / Mathf.PI;
            }
            return somme / tranches;
        }

        static IEnumerator Transition(float duree, Action<float> etape)
        {
            for (float t = 0f; t < 1f; t += Time.deltaTime / Mathf.Max(duree, 0.0001f))
            {
                etape(t);
                yield return null;
            }
            etape(1f);
        }
    }
}
