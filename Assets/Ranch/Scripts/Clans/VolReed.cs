using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Les REED EFFACENT LA DETTE contre une voiture volée (Docs/VolReed.md ; validé le 2026-11-14, ClansMecaniques.md bloc ★) :
    //  - le joueur DEMANDE de l'aide pour sa dette au CHEF des Reed (son dialogue : « Les Reed confient le vol d'une voiture ») ;
    //  - ils désignent une voiture garée devant une maison des résidences, tirée au hasard ; elle devient conduisible (VoitureVolee) ; un
    //    habitant qui fait sa vie est posé tout près (`temoinsVolReed` : un témoin possible) ;
    //  - 1er objectif « Voler la voiture » : coché quand il monte dedans (2026-11-14, Benjamin) ;
    //  - 2e objectif « Ramener la voiture au chef des Reed » : un ANNEAU JAUNE au sol devant le chef montre où la garer ; garée dedans (il en
    //    est descendu) : elle est LIVRÉE ; le chef le dit dans son dialogue (« Selon le vol… » : Voiture livrée) et la prend (« Les Reed
    //    prennent la voiture ») : TOUTE la dette est effacée (Dette.EffacerParReed), Reed + `gainReedVolVoiture`, l'objectif se coche ;
    //  - chaque tâche a son lieu sur la boussole (Objectifs.Placer) : la voiture, puis la place devant le chef ;
    //  - un TÉMOIN qui le voit voler appelle (TemoinPnj, Delits) : Fox − `perteFoxVolVoitureVu`. Pas d'échec pour autant ;
    //  - la dette payée ou rachetée autrement avant : le vol est annulé.
    // Posé tout seul dans les scènes de la dette.
    public class VolReed : MonoBehaviour
    {
        // (sauvé en nombre : toujours ajouter à la fin)
        public enum Etat { Aucun, AVoler, Reussi, Annule, ARamener, Livree }

        const string CleVoler = "reed_voler", TexteVoler = "Voler la voiture";
        const string CleRamener = "reed_ramener", TexteRamener = "Ramener la voiture au chef des Reed";

        static VolReed instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() => instance = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Brancher() => PoseAutomatique.Abonner<VolReed>("Vol pour les Reed", scene =>
        {
            var r = ReglagesRanch.Charges;
            return r && r.scenesAvecDette != null && System.Array.IndexOf(r.scenesAvecDette, scene.name) >= 0;
        });

        [Header("État (lecture en Play)")]
        [SerializeField] Etat etat;
        [Tooltip("La maison (numéro du « Lot » du quartier résidentiel) devant laquelle est garée la voiture.")]
        [SerializeField] int maison = -1;

        VoitureVolee voiture;
        // L'habitant posé près de la voiture (PoserTemoin) : suivi pour n'en poser qu'un, et le retirer si la mission recommence.
        GameObject temoin;
        Transform chef;
        AnneauSol anneau;
        Vector3 place;

        static ReglagesRanch Reglages => ReglagesRanch.Charges;

        // ───── Ce que le reste du jeu lit ─────

        public static Etat EtatActuel => instance ? instance.etat : Etat.Aucun;
        // Les Reed peuvent proposer le vol : il a encore une dette envers les Hill (pas rachetée), et rien n'est déjà en cours ou fait.
        public static bool PeutConfier => instance && instance.etat == Etat.Aucun && Dette.Existe && !Dette.Finie;
        public static bool Livree => instance && instance.etat == Etat.Livree;

        // Le chef des Reed confie le vol (dialogue) : une voiture garée au hasard dans les résidences.
        public static bool Confier()
        {
            if (!PeutConfier) return false;
            var lots = QuartierResidentiel.Lots();
            var candidats = new List<int>();
            for (int i = 0; i < lots.Count; i++) if (QuartierResidentiel.VoitureGaree(lots[i])) candidats.Add(i);
            while (candidats.Count > 0)
            {
                int k = Random.Range(0, candidats.Count);
                int numero = candidats[k];
                candidats.RemoveAt(k);
                if (!instance.PoserVoiture(numero)) continue;
                instance.maison = numero;
                instance.etat = Etat.AVoler;
                Objectifs.Ajouter(CleVoler, TexteVoler);
                instance.PoserTemoin(lots, numero);
                return true;
            }
            Debug.LogWarning("Ranch : vol pour les Reed : aucune voiture garée qu'on puisse déplacer dans le quartier résidentiel.");
            return false;
        }

        // Le chef prend la voiture garée devant lui (son dialogue) : la dette est effacée.
        public static bool PrendreVoiture()
        {
            if (!Livree) return false;
            instance.Reussir();
            return true;
        }

        bool PoserVoiture(int numero)
        {
            var lot = QuartierResidentiel.Lot(numero);
            var modele = lot ? QuartierResidentiel.VoitureGaree(lot) : null;
            var r = Reglages;
            var delit = new Delit(GenreDelit.VolVoiture, Clan.Fox, r ? r.perteFoxVolVoitureVu : 15f, 12f);   // forcer une portière s'entend à 12 m
            if (modele) { modelePosition = modele.position; modeleRotation = modele.rotation; }
            voiture = VoitureVolee.Fabriquer(modele, delit);
            return voiture;
        }

        Vector3 modelePosition;
        Quaternion modeleRotation;

        // La voiture redevient le décor de sa maison, à sa place d'origine.
        void RendreVoitureALaMaison()
        {
            if (!voiture) return;
            var lot = QuartierResidentiel.Lot(maison);
            var modele = voiture.Modele;
            if (modele)
            {
                modele.SetParent(lot, true);
                modele.SetPositionAndRotation(modelePosition, modeleRotation);
                foreach (var c in modele.GetComponentsInChildren<Collider>(true)) c.enabled = true;
            }
            Destroy(voiture.gameObject);
            voiture = null;
        }

        // Un habitant qui fait sa vie, sur le trottoir de la maison voisine la plus proche (2026-11-14, Benjamin : « aucun PNJ aux
        // alentours : mets-en un avec la voiture que je dois voler »).
        void PoserTemoin(List<Transform> lots, int numero)
        {
            var r = Reglages;
            var modeles = r ? r.temoinsVolReed : null;
            if (modeles == null || modeles.Length == 0 || !modeles[0])
            {
                Debug.LogWarning("Ranch : vol pour les Reed : aucun habitant à poser près de la voiture (ReglagesRanch > Les Reed > Temoins Vol Reed ; Ranch > PNJ > Créer le prefab PromeneurResidences l'y ajoute).");
                return;
            }
            var lot = lots[numero];
            Transform voisin = null;
            float meilleur = float.MaxValue;
            foreach (var l in lots)
            {
                if (l == lot) continue;
                float d = (l.position - lot.position).sqrMagnitude;
                if (d < meilleur) { meilleur = d; voisin = l; }
            }
            var ou = QuartierResidentiel.Trottoir(voisin ? voisin : lot);
            var modele = modeles[Random.Range(0, modeles.Length)];
            if (!modele) return;
            RetirerTemoin();   // jamais deux (une mission confiée de nouveau)
            temoin = Instantiate(modele, ou, Quaternion.LookRotation(-(voisin ? voisin : lot).forward, Vector3.up));
            temoin.name = modele.name + " (vol des Reed)";
        }

        // Retire l'habitant posé pour le vol (la mission recommence). Mission finie (réussie, annulée) : il reste, il fait sa vie dans le
        // quartier (un PNJ ne disparaît pas sous les yeux du joueur) ; il n'est pas sauvé, il ne revient donc pas au chargement.
        void RetirerTemoin()
        {
            if (temoin) Destroy(temoin);
            temoin = null;
        }

        // ───── Chaque image ─────

        void Awake()
        {
            if (instance && instance != this) { Destroy(this); return; }
            instance = this;
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        void Update()
        {
            if (etat != Etat.AVoler && etat != Etat.ARamener && etat != Etat.Livree) return;
            if (Dette.Finie) { Annuler(); return; }
            if (!voiture) return;

            if (etat == Etat.AVoler)
            {
                Viser(voiture.transform.position);
                if (voiture.EstConduite)
                {
                    // il est dedans : volée ; maintenant, la ramener
                    Objectifs.Cocher(CleVoler);
                    Objectifs.Ajouter(CleRamener, TexteRamener);
                    etat = Etat.ARamener;
                }
                return;
            }

            if (!TrouverChef()) return;
            if (!anneau) anneau = AnneauSol.Creer(place, RayonPlace, new Color(1f, 0.85f, 0.2f));   // où garer la voiture
            bool garee = !voiture.EstConduite && Vector3.ProjectOnPlane(voiture.transform.position - place, Vector3.up).magnitude <= RayonPlace;
            if (etat == Etat.ARamener)
            {
                Viser(voiture.EstConduite ? place : voiture.transform.position);
                if (garee)
                {
                    // ramenée : l'objectif se coche tout de suite (2026-11-14, Benjamin : « une fois la voiture dedans, le joueur coche la
                    // mission ») ; le chef la voit, vient vers le joueur et lui parle (« il se passe rien »)
                    etat = Etat.Livree;
                    Objectifs.Cocher(CleRamener);
                    VenirVoir();
                }
            }
            else
            {
                // (livrée : la tâche est cochée, le chef vient vers le joueur ; plus de repère sur la boussole)
                if (!garee)
                {
                    // il est reparti avec : de nouveau à ramener
                    etat = Etat.ARamener;
                    aborde = true;
                    Objectifs.Ajouter(CleRamener, TexteRamener);
                }
                else if (!aborde) Aborder();
            }
        }

        // ───── Le chef vient voir la voiture ─────

        bool aborde;
        float venuA;

        Transform Joueur
        {
            get
            {
                var mains = FindAnyObjectByType<Mains>();
                return mains ? (mains.Joueur ? mains.Joueur.transform : mains.transform) : null;
            }
        }

        // Il marche jusqu'à 1,6 m du joueur (CorpsPnj : la base des déplacements), face à lui.
        void VenirVoir()
        {
            aborde = false;
            venuA = Time.time;
            var joueur = Joueur;
            if (!joueur) return;
            var vers = Vector3.ProjectOnPlane(chef.position - joueur.position, Vector3.up);
            if (vers.magnitude < 2.2f) return;   // déjà tout près
            var but = joueur.position + vers.normalized * 1.6f;
            but.y = chef.position.y;
            CorpsPnj.De(chef).AllerA(but, -vers);
        }

        // Arrivé (ou au bout de 10 s), le joueur assez près et libre : il lui parle (son dialogue : « Voiture garée devant le chef »).
        void Aborder()
        {
            var corps = CorpsPnj.De(chef);
            if (!corps.Arrive && Time.time - venuA < 10f) return;
            var mains = FindAnyObjectByType<Mains>();
            var joueur = Joueur;
            if (!mains || !joueur || mains.Vehicule) return;
            float distance = Vector3.ProjectOnPlane(joueur.position - chef.position, Vector3.up).magnitude;
            if (distance > (Reglages ? Reglages.distanceConversation + 1.5f : 4f)) return;
            var dialogue = chef.GetComponentInChildren<DialoguePnj>();
            if (!dialogue || !dialogue.PeutParler) return;
            aborde = true;
            var vendeur = chef.GetComponent<VendeurMenu>();
            if (vendeur) vendeur.Aborder(mains);
            else dialogue.Interagir(mains);
        }

        float RayonPlace => Reglages ? Reglages.rayonPlaceChefReed : 3.5f;

        // Le chef des Reed : le PNJ dont le dialogue est `dialogueChefReed` ; sa place (l'anneau jaune) devant lui.
        bool TrouverChef()
        {
            if (chef) return true;
            string titre = Reglages ? Reglages.dialogueChefReed : "ChefDesReed";
            foreach (var d in FindObjectsByType<DialoguePnj>(FindObjectsSortMode.None))
            {
                if (d.Noeud != titre) continue;
                chef = DialoguePnj.RacineDe(d.transform);
                break;
            }
            if (!chef) return false;
            var avant = OrientationPnj.Avant(chef.GetComponentInChildren<Animator>(), chef);
            // le sol devant lui, à sa hauteur (pas un toit ou un auvent au-dessus)
            place = chef.position + avant * (Reglages ? Reglages.distancePlaceChefReed : 7f);
            AnneauSol.SolPres(ref place, chef.position.y);
            return true;
        }

        // Le lieu de la tâche en cours, sur la boussole (2026-11-18 : les tâches suivies ont chacune leur repère, Objectifs.Placer ; avant :
        // la flèche unique Boussole.Viser) : la voiture à voler, puis la place devant le chef (la voiture, s'il en est descendu ailleurs).
        void Viser(Vector3 point) => Objectifs.Placer(etat == Etat.AVoler ? CleVoler : CleRamener, point);

        void Finir()
        {
            if (anneau) Destroy(anneau.gameObject);
            anneau = null;
        }

        void Reussir()
        {
            etat = Etat.Reussi;
            Finir();
            Dette.EffacerParReed();
            if (Objectifs.Affiche(CleRamener) && !Objectifs.Coche(CleRamener)) Objectifs.Cocher(CleRamener);   // (déjà coché à la livraison d'habitude)
            if (voiture) voiture.Rendue = true;   // les Reed la gardent : on ne monte plus dedans
            var r = Reglages;
            var joueur = FindAnyObjectByType<Mains>();
            if (joueur) StatutSocial.Changer(joueur, Clan.Reed, r ? r.gainReedVolVoiture : 10f);
            Debug.Log("Ranch : les Reed ont la voiture : dette effacée.");
        }

        void Annuler()
        {
            etat = Etat.Annule;
            Finir();
            Objectifs.Retirer(CleVoler);
            Objectifs.Retirer(CleRamener);
            if (voiture && !voiture.EstConduite) RendreVoitureALaMaison();   // elle reprend sa place de décor
        }

        // ───── Essais, étape par étape (VolReedEditeur : boutons dans l'inspecteur, en Play ; 2026-11-14, Benjamin : « mets les étapes
        // de la mission pour que je puisse tester chaque étape ») ─────

        public string EssaiResume
        {
            get
            {
                string s = $"État : {etat}";
                if (maison >= 0) s += $" ; maison {maison}";
                s += voiture ? (voiture.Fermee ? " ; voiture fermée" : " ; voiture ouverte") : " ; pas de voiture";
                s += TrouverChef() ? " ; chef trouvé" : $" ; PAS de chef (aucun PNJ au dialogue « {(Reglages ? Reglages.dialogueChefReed : "ChefDesReed")} »)";
                s += Dette.Existe ? $" ; dette {Dette.Restant} $" + (Dette.EffaceeParReed ? " (effacée par les Reed)" : Dette.Rachetee ? " (rachetée par les Fox)" : "") : " ; pas de dette ici";
                return s;
            }
        }

        static Mains EssaiMains => FindAnyObjectByType<Mains>();

        // Pose le joueur ici (il descend de son véhicule d'abord).
        static void EssaiPoserJoueur(Vector3 position, Vector3 regard)
        {
            var mains = EssaiMains;
            if (!mains || !mains.Joueur) return;
            if (mains.Vehicule) mains.Vehicule.Descendre();
            var corps = mains.Joueur.GetComponent<CharacterController>();
            if (corps) corps.enabled = false;
            mains.Joueur.transform.position = position + Vector3.up * 0.05f;
            regard = Vector3.ProjectOnPlane(regard, Vector3.up);
            if (regard.sqrMagnitude > 0.001f) mains.Joueur.transform.rotation = Quaternion.LookRotation(regard);
            if (corps) corps.enabled = true;
        }

        // 1. Le chef confie le vol (comme son dialogue) ; la dette remise si elle était finie.
        public void EssaiConfier()
        {
            if (etat != Etat.Aucun) EssaiRecommencer();
            if (Dette.Finie) Dette.EssaiRemettre();
            if (!Confier()) Debug.LogWarning("Ranch : essai : les Reed n'ont pas pu confier le vol (voir les messages au-dessus).");
        }

        // 2a. Aller à côté de la voiture, côté conducteur (pour forcer la portière, voir le témoin).
        public void EssaiAllerALaVoiture()
        {
            if (!voiture) EssaiConfier();
            if (!voiture) return;
            var t = voiture.transform;
            EssaiPoserJoueur(QuartierResidentiel.AuSol(t.position - t.right * 2.4f, t.position.y), t.right);
        }

        // 2b. Un témoin qui se promène à 10 m devant le joueur (il le voit tout de suite).
        public void EssaiTemoinIci()
        {
            var mains = EssaiMains;
            var r = Reglages;
            if (!mains || !mains.Joueur || r == null || r.temoinsVolReed == null || r.temoinsVolReed.Length == 0 || !r.temoinsVolReed[0])
            {
                Debug.LogWarning("Ranch : essai : pas de témoin à poser (ReglagesRanch > Temoins Vol Reed).");
                return;
            }
            var j = mains.Joueur.transform;
            var avant = Vector3.ProjectOnPlane(j.forward, Vector3.up).normalized;
            var ou = QuartierResidentiel.AuSol(j.position + avant * 10f, j.position.y);
            var habitant = Instantiate(r.temoinsVolReed[0], ou, Quaternion.LookRotation(-avant, Vector3.up));
            habitant.name = r.temoinsVolReed[0].name + " (essai)";
        }

        // 3. La voiture volée : ouverte, à côté du joueur ; 1er objectif coché, « Ramener la voiture au chef des Reed ».
        public void EssaiVoitureVolee()
        {
            if (!voiture) EssaiConfier();
            if (!voiture) return;
            voiture.OuvrirSansForcer();
            var mains = EssaiMains;
            if (mains && mains.Joueur && !voiture.EstConduite)
            {
                var j = mains.Joueur.transform;
                var droite = Vector3.ProjectOnPlane(j.right, Vector3.up).normalized;
                var avant = Vector3.ProjectOnPlane(j.forward, Vector3.up).normalized;
                voiture.Restaurer(QuartierResidentiel.AuSol(j.position + droite * 4f, j.position.y), Quaternion.LookRotation(avant), -1);
            }
            if (etat == Etat.AVoler)
            {
                Objectifs.Cocher(CleVoler);
                Objectifs.Ajouter(CleRamener, TexteRamener);
                etat = Etat.ARamener;
            }
        }

        // 4. La voiture garée dans l'anneau devant le chef, le joueur à côté : le chef vient lui parler.
        public void EssaiGarerDevantChef()
        {
            if (etat == Etat.Aucun || etat == Etat.AVoler || !voiture) EssaiVoitureVolee();
            if (!voiture) return;
            if (!TrouverChef()) { Debug.LogWarning("Ranch : essai : pas de chef des Reed dans la scène."); return; }
            var mains = EssaiMains;
            if (mains && mains.Vehicule == voiture) voiture.Descendre();
            var vers = Vector3.ProjectOnPlane(place - chef.position, Vector3.up).normalized;
            var cote = Vector3.Cross(Vector3.up, vers);
            voiture.Restaurer(place, Quaternion.LookRotation(cote), -1);
            EssaiPoserJoueur(QuartierResidentiel.AuSol(place - vers * 1.5f, place.y), chef.position - place);
            etat = Etat.ARamener;   // l'image suivante la voit garée : « livrée », le chef vient
        }

        // 5. Le chef prend la voiture (comme son dialogue) : dette effacée, Reed +.
        public void EssaiChefPrend()
        {
            if (etat == Etat.Reussi) return;
            if (!voiture) EssaiVoitureVolee();
            if (Dette.Finie && !Dette.EffaceeParReed) Dette.EssaiRemettre();
            Reussir();
        }

        // Tout remettre comme avant la mission : la voiture à sa maison, objectifs retirés, la dette de départ.
        public void EssaiRecommencer()
        {
            var mains = EssaiMains;
            if (mains && voiture && mains.Vehicule == voiture) voiture.Descendre();
            Finir();
            Objectifs.Retirer(CleVoler);
            Objectifs.Retirer(CleRamener);
            RendreVoitureALaMaison();
            RetirerTemoin();
            etat = Etat.Aucun;
            maison = -1;
            aborde = false;
            if (Dette.EffaceeParReed || Dette.Finie) Dette.EssaiRemettre();
        }

        // ───── La sauvegarde ─────

        // état, maison (null : rien ici)
        public static int[] Instantane() => instance ? new[] { (int)instance.etat, instance.maison } : null;

        public static void Restaurer(int[] valeurs)
        {
            if (!instance || valeurs == null || valeurs.Length < 2) return;
            instance.etat = (Etat)valeurs[0];
            instance.maison = valeurs[1];
            if (instance.etat == Etat.AVoler || instance.etat == Etat.ARamener || instance.etat == Etat.Livree)
            {
                // la voiture revient devant sa maison, fermée : il faut la voler de nouveau ; l'habitant témoin revient aussi, près d'elle
                // (comme quand le chef confie le vol ; 2026-11-17, audit : il n'était pas reposé)
                instance.etat = Etat.AVoler;
                if (instance.PoserVoiture(instance.maison))
                {
                    Objectifs.Ajouter(CleVoler, TexteVoler);
                    var lots = QuartierResidentiel.Lots();
                    if (instance.maison >= 0 && instance.maison < lots.Count) instance.PoserTemoin(lots, instance.maison);
                }
                else instance.etat = Etat.Aucun;
            }
            else if (instance.etat == Etat.Reussi)
            {
                // la voiture est chez les Reed : plus dans l'allée
                var lot = QuartierResidentiel.Lot(instance.maison);
                var modele = lot ? QuartierResidentiel.VoitureGaree(lot) : null;
                if (modele) modele.gameObject.SetActive(false);
            }
        }
    }
}
