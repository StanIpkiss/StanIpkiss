using UnityEngine;

namespace Ranch
{
    // UNE VACHE DE RACE MET BAS (2026-12-30, Docs/Croisement.md « La naissance ») : à la fin de la gestation, elle va dans un coin dégagé, s'agite, meugle, se couche, et attend
    // le joueur aussi longtemps qu'il faut ; [E] sur elle lance le mini-jeu (NaissanceVeau), qui fait naître le veau. Les autres bêtes laissent la place.
    // Sans race (tout le reste du jeu) : rien ne change, le veau naît tout seul. PAS SAUVÉ tant que la mécanique n'est pas validée, comme les croisements.
    public partial class Bovin
    {
        public static event System.Action<Bovin> TravailCommence;

        const float ReculDuVeau = 2f, ReculDeLaCamera = 2.2f, CoteDeLaCamera = 2.1f;   // (derrière elle et sur le côté, en m)

        bool enTravail, enPlace, placeChoisie, arrivee;
        int essaisDePlace;
        NaissanceVeau naissance;
        Vector3 placeDuTravail, capDuTravail;
        float departVersLaPlace, prochainMeuglement, debutAgitation;

        public bool EnTravail => enTravail;
        // Elle a trouvé son coin : elle s'agite, puis se couche.
        public bool EnPlacePourMettreBas => enTravail && enPlace;
        // Ce qu'on fait en la regardant (null : pas maintenant).
        public NaissanceVeau Naissance => enTravail && enPlace && Tranquille && naissance && (naissance.Dehors || (CorpsVivant && CorpsVivant.Couchee >= 1f)) ? naissance : null;
        public RaceBovin RaceAttendue => raceDuVeau ? raceDuVeau : race;
        bool Tranquille => Libre && !Choisie;

        public CorpsBovin ModeleDuVeau(Sexe sonSexe)
        {
            var modele = ModelePour(sonSexe);
            var sa = (modele ? modele : this).GetComponent<CroissanceBovin>();
            return sa ? sa.ModeleVeauPour(sonSexe) : null;
        }

        // Faux : pas une bête de race, le veau naît tout seul.
        bool CommencerLeTravail()
        {
            if (!race || !CorpsVivant || !ModeleDuVeau(Sexe.Vache) || !ModeleDuVeau(Sexe.Taureau)) return false;
            enTravail = true;
            gestationRestante = 0.0001f;   // (toujours pleine jusqu'à la naissance)
            ReprendreSaPlace();
            CommencerErrance();
            essaisDePlace = 0;
            naissance = NaissanceVeau.Creer(this);
            TravailCommence?.Invoke(this);
            return true;
        }

        void ReprendreSaPlace() => enPlace = placeChoisie = arrivee = false;

        // Vrai : elle ne fait rien d'autre cette image.
        bool VivreLeTravail()
        {
            if (!enTravail) return false;
            if (!naissance) { enTravail = false; return false; }
            if (!Tranquille) { ReprendreSaPlace(); return false; }   // (au lasso, dans le van : elle cherchera une autre place)
            if (!enPlace && (naissance.Dehors || !paturage.Contient(transform.position))) return false;
            if (!enPlace) AllerASaPlace();
            else
            {
                // plus rien ne la bouge
                transform.SetPositionAndRotation(placeDuTravail, Quaternion.LookRotation(capDuTravail));
                tempsBloque = 0f;
            }
            bool attend = enPlace && !naissance.Dehors, aidee = attend && !naissance.Libre;
            if (attend && !aidee && Time.time > prochainMeuglement)
            {
                prochainMeuglement = Time.time + Random.Range(6f, 9f);
                AudioSource.PlayClipAtPoint(SonsBetes.Meuglement, transform.position + Vector3.up, 0.9f);
            }
            // couchée : le veau commence à sortir
            if (attend && !naissance.Installee && Naissance) naissance.SInstaller();
            bool seCouche = enPlace && !naissance.Leve && Time.time - debutAgitation > race.reglages.secondesDebout;
            if (CorpsVivant)
                CorpsVivant.Travailler(new CorpsBovin.Travail
                {
                    couchee = seCouche,
                    agitation = !enPlace ? 0f : naissance.Dehors ? 0f : aidee ? 0.25f : 1f,
                    queueLevee = attend ? 1f : naissance.Dehors ? 0.12f : 0.4f,
                    pousse = attend ? naissance.Pousse : 0f,
                    // elle se retourne vers son flanc de temps en temps, puis vers son veau
                    regarde = naissance.Dehors ? 1f : attend && !aidee && Mathf.Repeat(Time.time, 7f) < 2.2f ? 0.6f : 0f,
                    ventre = naissance.ResteAuVentre, cote = naissance.Cote
                });
            return true;
        }

        void AllerASaPlace()
        {
            if (!placeChoisie)
            {
                placeChoisie = true;
                departVersLaPlace = Time.time;
                ChoisirSaPlace();
            }
            if (!arrivee)
            {
                bool la = Avancer(placeDuTravail, AllureNaturelle(reglages.vitesseErrance), 0.35f);
                if (!la && tempsBloque < 1.2f && Time.time - departVersLaPlace < 20f) return;
                // (gênée en route, et pas la place ici pour le veau : elle cherche encore)
                if (MeilleurCap(transform.position, out capDuTravail) < Large && essaisDePlace++ < 4) { placeChoisie = false; tempsBloque = 0f; return; }
                arrivee = true;
                departVersLaPlace = Time.time;
            }
            Regarder(transform.position + capDuTravail * 5f);
            if (Vector3.Angle(transform.forward, capDuTravail) > 2f && Time.time - departVersLaPlace < 8f) return;
            capDuTravail = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
            placeDuTravail = transform.position;
            enPlace = true;
            prochainMeuglement = Time.time + 0.5f;
            debutAgitation = Time.time;
        }

        // Un endroit de son pâturage où le veau et le joueur ont la place, derrière elle : le meilleur, sans aller loin.
        void ChoisirSaPlace()
        {
            placeDuTravail = transform.position;
            float mieux = MeilleurCap(placeDuTravail, out _);
            foreach (float rayon in new[] { 1.5f, 3f, 5f, 8f })
                for (int k = 0; k < 8; k++)
                {
                    Vector3 p = transform.position + Quaternion.Euler(0f, 45f * k, 0f) * Vector3.forward * rayon;
                    if (!paturage.Contient(p, 1.3f)) continue;
                    float note = MeilleurCap(p, out _) - 0.2f * rayon;
                    if (note <= mieux) continue;
                    mieux = note;
                    placeDuTravail = p;
                }
        }

        float MeilleurCap(Vector3 ici, out Vector3 cap)
        {
            float mieux = float.MinValue;
            cap = transform.forward;
            for (int k = 0; k < 12; k++)
            {
                Vector3 vers = Quaternion.Euler(0f, 30f * k, 0f) * Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized, droite = Vector3.Cross(Vector3.up, vers);
                Vector3 camera = ici - vers * ReculDeLaCamera;
                float note = -Mathf.Abs(Mathf.DeltaAngle(0f, 30f * k)) / 180f;
                // tout le chemin du veau, jusqu'au bout de son nez : ni clôture, ni poteau, ni abreuvoir
                int libres = 0;
                foreach (float recul in cheminDuVeau) if (paturage.Contient(ici - vers * recul, 0.7f) && Degage(ici - vers * recul, 0.55f)) libres++;
                note += libres == cheminDuVeau.Length ? Large + 1f : libres;
                bool d = PlacePourVoir(camera + droite * CoteDeLaCamera), g = PlacePourVoir(camera - droite * CoteDeLaCamera);
                note += d || g ? 3f : 0f;
                note += paturage.Contient(ici + vers * 1.5f, 0.2f) ? 2f : 0f;
                if (note <= mieux) continue;
                mieux = note;
                cap = vers;
            }
            return mieux;
        }

        static readonly float[] cheminDuVeau = { 1.5f, 2.2f, 2.9f, 3.6f, 4.1f };
        const float Large = 10f;   // (la note d'un endroit où le veau a toute la place)

        // Derrière elle, jusqu'où on peut tirer les pattes du veau sans toucher la clôture (m).
        public float LongueurLibre()
        {
            float l = 2.4f;
            while (l < 3.4f && PlacePourVoir(transform.position - transform.forward * (l + 0.35f))) l += 0.1f;
            return l;
        }

        public bool PlacePourVoir(Vector3 p) => paturage && paturage.Contient(p, 0.25f) && Degage(p, 0.3f);

        static readonly Collider[] autour = new Collider[16];
        // Rien de posé là (les bêtes et le joueur bougent : ils ne comptent pas).
        static bool Degage(Vector3 p, float rayon)
        {
            int n = Physics.OverlapSphereNonAlloc(p + Vector3.up * (rayon + 0.15f), rayon, autour, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
                if (!autour[i].GetComponentInParent<Animal>() && !autour[i].GetComponentInParent<Joueur>()) return false;
            return true;
        }

        // Une autre vache met bas tout près : on s'écarte.
        bool FaireDeLaPlace()
        {
            if (!race || !Tranquille) return false;
            foreach (var n in NaissanceVeau.Toutes)
            {
                if (!n || !n.Mere || n.Mere == this || !n.Mere.enPlace || n.Mere.paturage != paturage) continue;
                Vector3 centre = n.Dehors ? n.PlaceDuVeau : n.Mere.transform.position - n.Mere.transform.forward * ReculDuVeau;
                Vector3 ecart = Vector3.ProjectOnPlane(transform.position - centre, Vector3.up);
                if (ecart.magnitude > 2.7f) continue;
                Vector3 vers = ecart.sqrMagnitude > 0.01f ? ecart.normalized : -n.Mere.transform.forward;
                foreach (float angle in new[] { 0f, 45f, -45f, 90f, -90f })
                {
                    Vector3 but = centre + Quaternion.Euler(0f, angle, 0f) * vers * 3.4f;
                    if (!paturage.Contient(but, 1f)) continue;
                    if (activite != Activite.Errance) CommencerErrance();
                    Avancer(but, AllureNaturelle(reglages.vitesseErrance * 1.4f), 0.2f);
                    return true;
                }
            }
            return false;
        }

        // Le mini-jeu est fini : le vrai veau prend la place de celui qu'on a vu naître.
        public Bovin FaireNaitre(Sexe sonSexe, Vector3 ou, Quaternion sens, Material robe)
        {
            enTravail = false;
            naissance = null;
            var veau = MettreBas(sonSexe, ou, sens);
            if (veau.croissance && robe) veau.croissance.GarderRobe(robe);
            return veau;
        }
    }
}
