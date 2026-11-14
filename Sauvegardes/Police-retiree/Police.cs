using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // La POLICE (Docs/Police.md ; 2026-11-14, Benjamin : « quand un PNJ appelle, les policiers viennent… selon la situation (armé ou pas,
    // plus tard) la police réagit différemment… ils nous mettent les menottes, on réapparaît au comico, on a une amende »). Validé :
    //  - un délit DÉNONCÉ (Delits.Denonce) va au CASIER du joueur, et la police vient : le policier libre le plus proche déjà sur la carte
    //    (à moins de `distanceRenfortPolice`) ; sinon un policier ARRIVE À PIED (`prefabPolicier`) au bout de `delaiArriveePolice`, hors de la
    //    vue du joueur (la voiture de police : plus tard, avec la conduite des PNJ) ;
    //  - le joueur est RECHERCHÉ tant qu'un policier le poursuit ; il peut le SEMER (Policier : `tempsPourSemer` sans le voir) ;
    //  - ATTRAPÉ (ou K.O. devant un policier) : les menottes (`dureeMenottes`), l'écran au noir, il réapparaît devant le BUREAU DU SHÉRIF ;
    //    des heures passent (selon les délits) ; l'AMENDE (somme des délits du casier) est payée avec son argent, le reste est DÛ (objectif
    //    « Payer l'amende au shérif »).
    // (Armé, plus tard : la police réagira autrement : Docs/Police.md.)
    public class Police : MonoBehaviour
    {
        const string CleAmende = "amende_sherif", TexteAmende = "Payer l'amende au shérif";

        static Police instance;
        static readonly List<ActeDelit> casier = new List<ActeDelit>();
        static readonly List<Policier> poursuivants = new List<Policier>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier()
        {
            instance = null;
            casier.Clear();
            poursuivants.Clear();
            AmendeDue = 0;
            Arrete = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Brancher()
        {
            Delits.Denonce -= SurDenonce;
            Delits.Denonce += SurDenonce;
        }

        static ReglagesRanch R => ReglagesRanch.Charges;

        // ───── ce que le reste du jeu lit ─────

        // Un policier le poursuit.
        public static bool Recherche => poursuivants.Count > 0;
        // Les menottes sont mises (le joueur ne bouge plus : Interaction).
        public static bool Arrete { get; private set; }
        // Ce qu'il doit encore au shérif ($).
        public static int AmendeDue { get; private set; }
        public static int DelitsAuCasier => casier.Count;

        // ───── un délit dénoncé : la police vient ─────

        static void SurDenonce(ActeDelit acte, TemoinPnj temoin)
        {
            if (acte == null || casier.Contains(acte)) return;
            casier.Add(acte);
            Envoyer(acte.auteur, temoin ? DialoguePnj.RacineDe(temoin.transform).position : (acte.auteur ? acte.auteur.position : Vector3.zero));
        }

        // Le policier libre le plus proche répond ; personne : un policier arrive à pied.
        static void Envoyer(Transform joueur, Vector3 lieu)
        {
            if (!joueur || Arrete) return;
            if (poursuivants.Count > 0) return;   // déjà quelqu'un sur lui
            Policier meilleur = null;
            float distance = R ? R.distanceRenfortPolice : 200f;
            foreach (var p in Policier.Tous)
            {
                if (!p || !p.Libre) continue;
                float d = Vector3.Distance(p.transform.position, joueur.position);
                if (d < distance) { distance = d; meilleur = p; }
            }
            if (meilleur) { meilleur.Poursuivre(joueur); return; }
            Instance.FaireArriver(joueur, R ? R.delaiArriveePolice : 8f);
        }

        static Police Instance
        {
            get
            {
                if (!instance) instance = new GameObject("Police").AddComponent<Police>();
                return instance;
            }
        }

        Transform attendu;
        float arriveeA = -1f;

        void FaireArriver(Transform joueur, float delai)
        {
            attendu = joueur;
            arriveeA = Time.time + delai;
        }

        void Update()
        {
            if (arriveeA < 0f || Time.time < arriveeA) return;
            arriveeA = -1f;
            if (!attendu || Arrete || poursuivants.Count > 0) return;
            var modele = R ? R.prefabPolicier : null;
            if (!modele)
            {
                Debug.LogWarning("Ranch : la police est appelée, mais il n'y a pas de policier à faire venir (ReglagesRanch > Police > Prefab Policier : Ranch > PNJ > Créer le prefab Policier).");
                return;
            }
            var ou = PointHorsDeVue(attendu.position);
            var policier = Instantiate(modele, ou, Quaternion.LookRotation(Vector3.ProjectOnPlane(attendu.position - ou, Vector3.up) + Vector3.forward * 0.001f));
            policier.name = modele.name + " (appelé)";
            var p = policier.GetComponentInChildren<Policier>();
            if (!p) p = policier.AddComponent<Policier>();
            p.VenuPourLAppel = true;
            p.Poursuivre(attendu);
        }

        // Un point libre à `distanceArriveePolice` du joueur, que sa caméra ne voit pas (derrière lui de préférence).
        static Vector3 PointHorsDeVue(Vector3 joueur)
        {
            float d = R ? R.distanceArriveePolice : 35f;
            var cam = Camera.main ? Camera.main.transform : null;
            var derriere = cam ? -Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized : Vector3.back;
            foreach (float angle in new[] { 0f, 40f, -40f, 80f, -80f, 120f, -120f, 180f })
            {
                var p = joueur + Quaternion.AngleAxis(angle, Vector3.up) * derriere * d;
                p = QuartierResidentiel.AuSol(p, joueur.y);
                if (Chemin.Libre(p, 0.35f, new Transform[0])) return p;
            }
            return QuartierResidentiel.AuSol(joueur + derriere * d, joueur.y);
        }

        // ───── la poursuite ─────

        public static void Commence(Policier p)
        {
            if (p && !poursuivants.Contains(p)) poursuivants.Add(p);
        }

        public static void Finit(Policier p) => poursuivants.Remove(p);

        // ───── l'arrestation ─────

        // Le policier le tient : les menottes, puis le poste.
        public static void Arreter(Policier p, Mains mains)
        {
            if (Arrete || !mains) return;
            Arrete = true;
            Instance.StartCoroutine(Instance.Menottes(p, mains));
        }

        System.Collections.IEnumerator Menottes(Policier p, Mains mains)
        {
            if (mains.Vehicule) mains.Vehicule.Descendre();
            yield return new WaitForSeconds(R ? R.dureeMenottes : 2f);
            EcranCombat.Noir(true);
            yield return new WaitForSeconds(1.2f);
            AuPoste(mains);
            foreach (var q in new List<Policier>(poursuivants)) if (q) q.Rentrer();
            poursuivants.Clear();
            yield return new WaitForSeconds(0.6f);
            Arrete = false;
            EcranCombat.Noir(false);
        }

        // Le poste : l'heure avance, l'amende est payée (le reste est dû), le joueur devant le bureau du shérif, la vie revenue.
        static void AuPoste(Mains mains)
        {
            int amende = 0;
            float heures = 0f;
            foreach (var acte in casier)
            {
                amende += Amende(acte.delit != null ? acte.delit.genre : GenreDelit.Vol);
                heures += Heures(acte.delit != null ? acte.delit.genre : GenreDelit.Vol);
            }
            casier.Clear();
            amende += AmendeDue;
            int payee = Mathf.Min(amende, Mathf.Max(0, Argent.Solde));
            if (payee > 0) Argent.Depenser(payee);
            AmendeDue = amende - payee;
            if (AmendeDue > 0) Objectifs.Ajouter(CleAmende, TexteAmende);
            Debug.Log($"Ranch : arrêté. Amende {amende} $ (payé {payee} $, dû {AmendeDue} $), {heures:0.#} h au poste.");

            var temps = FindAnyObjectByType<Temps>();
            if (temps && heures > 0f)
            {
                float h = temps.Heure + heures;
                int jours = Mathf.FloorToInt(h / 24f);
                temps.Restaurer(temps.Jour + jours, h - jours * 24f);
            }
            var joueur = mains.Joueur ? mains.Joueur.transform : mains.transform;
            var corps = joueur.GetComponent<CharacterController>();
            if (corps) corps.enabled = false;
            joueur.position = DevantLeSherif(joueur.position) + Vector3.up * 0.05f;
            if (corps) corps.enabled = true;
            var vie = joueur.GetComponent<Vie>();
            if (vie) vie.Remettre();
        }

        public static int Amende(GenreDelit genre)
        {
            var r = R;
            if (!r) return 100;
            switch (genre)
            {
                case GenreDelit.VolVoiture: return r.amendeVolVoiture;
                case GenreDelit.Agression: return r.amendeAgression;
                case GenreDelit.Meurtre: return r.amendeMeurtre;
                default: return r.amendeVol;
            }
        }

        static float Heures(GenreDelit genre)
        {
            var h = R ? R.heuresPoste : null;
            int i = (int)genre;
            return h != null && i < h.Length ? h[i] : 2f;
        }

        // Devant le bureau du shérif : le bâtiment « SHERIFF » (ou ce qui porte la pastille « Bureau du shérif »), 6 m devant sa façade.
        static Vector3 DevantLeSherif(Vector3 repli)
        {
            Transform bureau = null;
            foreach (var r in FindObjectsByType<RepereCarte>(FindObjectsSortMode.None))
                if (r.nom == "Bureau du shérif") { bureau = r.transform; break; }
            if (!bureau) { var o = GameObject.Find("SHERIFF"); bureau = o ? o.transform : null; }
            if (!bureau) { Debug.LogWarning("Ranch : pas de bureau du shérif dans la scène : le joueur reste où il est."); return repli; }
            var p = bureau.position + Vector3.ProjectOnPlane(bureau.forward, Vector3.up).normalized * 6f;
            return QuartierResidentiel.AuSol(p, bureau.position.y);
        }

        // ───── l'amende due (plus tard : la payer dans le dialogue du shérif) ─────

        public static bool PayerAmende()
        {
            if (AmendeDue <= 0 || !Argent.Depenser(AmendeDue)) return false;
            AmendeDue = 0;
            Objectifs.Cocher(CleAmende);
            return true;
        }

        // Essai : plus de casier, plus d'amende, plus de poursuite.
        public static void EssaiOublier()
        {
            casier.Clear();
            AmendeDue = 0;
            Objectifs.Retirer(CleAmende);
            foreach (var q in new List<Policier>(poursuivants)) if (q) q.Rentrer();
            poursuivants.Clear();
        }
    }
}
