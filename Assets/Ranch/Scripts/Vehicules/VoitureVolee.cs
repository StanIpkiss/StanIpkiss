using UnityEngine;

namespace Ranch
{
    // Une VOITURE À VOLER (Docs/VolReed.md ; 2026-11-14, Benjamin : « prends une voiture qui peut être conduite ») : une voiture GARÉE du
    // quartier (un modèle de décor) devient, le temps de la mission, un vrai véhicule (Vehicule : on monte, on conduit). Elle est
    // FERMÉE : [E] côté conducteur, il FORCE la portière en restant à côté (l'anneau au milieu de l'écran se remplit ; plus long de jour) ;
    // ensuite, [E] pour monter ; [E] pendant qu'il force : il arrête. Tant qu'il force (le crochetage), c'est un DÉLIT en cours (Delits) :
    // un témoin qui le voit appelle (TemoinPnj).
    public class VoitureVolee : Vehicule
    {
        const float HeureNuitDebut = 20.5f, HeureNuitFin = 6f, PorteeForcer = 2.6f;

        [Header("Le vol (lecture en Play)")]
        [SerializeField] bool fermee = true;
        [SerializeField, Range(0f, 1f)] float forcage;

        Delit delit;
        ActeDelit acte;
        Mains forcant;
        float finActeA = -1f;

        public bool Fermee => fermee;
        public Transform Modele { get; private set; }
        // Les Reed l'ont prise : on ne peut plus y monter.
        public bool Rendue { get; set; }

        // Fait une voiture à voler de ce modèle garé (null : il ne peut pas bouger, regroupé avec le décor par Unity).
        public static VoitureVolee Fabriquer(Transform modele, Delit delit)
        {
            if (!modele) return null;
            foreach (var r in modele.GetComponentsInChildren<Renderer>())
                if (r.isPartOfStaticBatch) return null;
            var racine = new GameObject("Voiture volee (" + modele.name + ")");
            racine.transform.SetPositionAndRotation(modele.position, modele.rotation);
            modele.SetParent(racine.transform, true);
            // son corps : celui du véhicule (comme le pick-up : ConstructeurScene.AjouterConduite) ; les colliders du modèle se taisent
            foreach (var c in modele.GetComponentsInChildren<Collider>()) c.enabled = false;
            var corps = racine.AddComponent<CharacterController>();
            corps.radius = 1.1f;
            corps.height = 2.4f;
            corps.center = new Vector3(0f, 1.2f, 0f);
            corps.stepOffset = 0.3f;
            corps.minMoveDistance = 0f;
            var siege = new GameObject("Siege").transform;
            siege.SetParent(racine.transform, false);
            siege.localPosition = new Vector3(-0.45f, 0.35f, 1.2f);
            var voiture = racine.AddComponent<VoitureVolee>();
            voiture.Equiper(siege, "la voiture");
            voiture.delit = delit;
            voiture.Modele = modele;
            return voiture;
        }

        bool Nuit
        {
            get
            {
                var temps = FindAnyObjectByType<Temps>();
                if (!temps) return false;
                float h = temps.Heure % 24f;
                return h >= HeureNuitDebut || h < HeureNuitFin;
            }
        }

        // Essai (EssaiTemoins) : de nouveau fermée, rien de forcé.
        public void Refermer()
        {
            if (EstConduite) Descendre();
            fermee = true;
            forcage = 0f;
            forcant = null;
            Rendue = false;
            if (acte != null && !acte.fini) acte.Finir();
            acte = null;
        }

        // Essai (VolReedEditeur) : la portière déjà forcée, sans délit.
        public void OuvrirSansForcer()
        {
            fermee = false;
            forcage = 1f;
            forcant = null;
            if (acte != null && !acte.fini) acte.Finir();
        }

        public override string Decrire(Mains mains, out bool peutAgir)
        {
            if (Rendue) { peutAgir = false; return ""; }
            if (!fermee) return base.Decrire(mains, out peutAgir);
            if (forcant == mains) { peutAgir = true; return "Arrêter de forcer"; }   // [E] de nouveau : il arrête (pas affiché)
            string refus = Refus(mains) ?? (CoteConducteur(mains) ? null : "Passe côté conducteur");
            peutAgir = refus == null && forcant == null;
            return refus ?? "Forcer la portière";   // (pas affiché : aucun texte d'aide)
        }

        public override void Interagir(Mains mains)
        {
            if (Rendue) return;
            if (!fermee) { Monter(mains); return; }
            if (forcant) { ArreterDeForcer(); return; }
            if (Time.frameCount == arretA) return;   // le même appui vient de l'arrêter (lu dans Forcer) : pas de reprise
            forcant = mains;
            debutForcage = Time.frameCount;
            finActeA = -1f;
            if (acte == null || acte.fini) acte = Delits.Commencer(delit, mains.Joueur ? mains.Joueur.transform : mains.transform, transform);
        }

        int debutForcage, arretA = -1;

        // Il arrête (ce qui est fait reste fait) ; le délit se voit encore un instant.
        void ArreterDeForcer()
        {
            forcant = null;
            arretA = Time.frameCount;
            finActeA = Time.time + 2f;
        }

        protected override void Update()
        {
            base.Update();
            if (forcant) Forcer();
            // le délit, c'est le CROCHETAGE (2026-11-14, Benjamin : « j'ai fini de crocheter, mais il appelle quand même ») : il finit
            // un instant après qu'il s'arrête ; une fois ouverte, plus rien à voir (un témoin qui appelait déjà va au bout : il a vu)
            if (acte != null && !acte.fini && finActeA >= 0f && Time.time >= finActeA) acte.Finir();
        }

        void Forcer()
        {
            // [E] de nouveau : il arrête (2026-11-14, Benjamin). Lu ici : collé à la portière, la caméra est DANS le corps de la voiture
            // et ne la vise plus (l'interaction ne lui arrive pas). Pas l'appui qui vient de commencer.
            var clavier = UnityEngine.InputSystem.Keyboard.current;
            if (clavier != null && Time.frameCount != debutForcage && clavier.eKey.wasPressedThisFrame) { ArreterDeForcer(); return; }
            // un témoin vient lui parler (il le confronte) : il arrête
            if (DialoguePnj.UnDialogueEnCours) { ArreterDeForcer(); return; }
            var joueur = forcant.Joueur ? forcant.Joueur.transform.position : forcant.transform.position;
            var portiere = transform.position - transform.right * 1.4f;
            if (forcant.Vehicule || Vector3.ProjectOnPlane(joueur - portiere, Vector3.up).magnitude > PorteeForcer)
            {
                ArreterDeForcer();   // il s'éloigne
                return;
            }
            float duree = reglages ? (Nuit ? reglages.tempsForcerNuit : reglages.tempsForcerJour) : 8f;
            forcage = Mathf.Clamp01(forcage + Time.deltaTime / Mathf.Max(0.1f, duree));
            AnneauAction.Montrer(forcage);
            if (forcage >= 1f)
            {
                fermee = false;
                forcant = null;
                if (acte != null && !acte.fini) acte.Finir();   // ouverte : le délit est fini
            }
        }
        void OnDestroy()
        {
            if (acte != null && !acte.fini) acte.Finir();
        }
    }
}
