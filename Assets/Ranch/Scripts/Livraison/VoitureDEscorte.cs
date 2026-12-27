using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // UNE VOITURE À JOHN QUI L'ESCORTE (2026-12-27, Benjamin : « un homme de main qui est en voiture, par exemple ? Genre qui nous suit, tout qui nous
    // protège », « je sais pas combien on pourra se faire escorter, donc faut qu'on teste »). Un pick-up bleu, un conducteur et un tireur ; une ou deux.
    //  - ELLE SUIT, derrière la remorque (PiloteTraqueHill, Escorte) ; le tireur tire par sa fenêtre (TirPassager).
    //  - Un Hill poursuit John de près : elle lui fonce dedans, son moteur cale (Repartir, Carambolages) ; puis elle reprend sa place.
    //  - John est arrêté et ça tire : les deux descendent et se battent (TireurHill). Il repart, ou il n'y a plus personne : ils remontent et le rattrapent.
    //  - Le conducteur meurt au volant : la voiture dérive et s'arrête, elle est perdue pour cette livraison ; le tireur descend et se bat là.
    // LivraisonProtegee la crée à chaque départ. Devant John plutôt que derrière, combien, la blessure grave pour eux : pas décidé. Rien à sauver.
    public class VoitureDEscorte : MonoBehaviour
    {
        enum Etape { Roule, Descendus, Remontent, EnPanne }

        const float Course = 6.5f, Arrete = 0.7f, JohnEstParti = 18f;   // m/s ; s ; m
        static readonly Color Bleu = new Color(0.13f, 0.33f, 0.62f);

        public VehiculeAMoteur PickUp { get; private set; }
        public IReadOnlyList<HommeDeMain> Hommes => hommes;
        public PiloteTraqueHill Pilote { get; private set; }

        LivraisonProtegee mission;
        HommeDeMain[] hommes;
        Transform assiseConducteur, assisePassager, mainGauche, mainDroite;
        Etape etape = Etape.Roule;
        float arretDepuis, panneDepuis;
        int rang;

        static Vector3 Plat(Vector3 v) { v.y = 0f; return v; }
        static Vector3 AuSol(Vector3 p) { p.y = TrajetVoiture.HauteurSol(p, p.y); return p; }
        void Dire(string quoi) => LivraisonProtegee.Noter($"{name} : {quoi}");

        // « modele » : un groupe des Hill (leur pick-up, deux hommes) ; on lui prend sa voiture et ses hommes. « rang » : 0, juste derrière la remorque.
        public static VoitureDEscorte Creer(LivraisonProtegee m, GuetHill modele, int rang)
        {
            Transform john = m.PickUp.transform;
            Vector3 p = AuSol(john.position - john.forward * Derriere(m, rang)) + Vector3.up * 0.03f;
            var g = Instantiate(modele, p, john.rotation);   // (éteint, comme le modèle)
            var racine = g.gameObject;
            racine.name = rang == 0 ? "Escorte" : $"Escorte {rang + 1}";
            var e = racine.AddComponent<VoitureDEscorte>();
            e.mission = m;
            e.rang = rang;
            e.PickUp = g.PickUp;
            e.hommes = new List<HommeDeMain>(g.Hommes).ToArray();
            DestroyImmediate(g);   // (plus rien d'un groupe des Hill)
            e.Peindre();
            racine.SetActive(true);
            for (int i = 0; i < e.hommes.Length; i++)
            {
                var h = e.hommes[i];
                h.name = $"{racine.name}, {(i == 0 ? "conducteur" : "tireur")}";
                h.AvecJohn = true;
                h.Corps.AllureCourse = Course;
                var apparence = h.GetComponentInChildren<ApparencePnj>();
                if (apparence) apparence.Habiller(21 + rang * 2 + i);
            }
            e.Preparer();
            return e;
        }

        const float DerriereRemorque = 9f, EntreElles = 8f;   // m, de milieu à milieu (PiloteTraqueHill.DerriereRemorque)
        static float Derriere(LivraisonProtegee m, int rang) => m.LongueurConvoi + DerriereRemorque + EntreElles * rang;

        void Preparer()
        {
            Pilote = PiloteTraqueHill.De(PickUp);
            Pilote.Escorte = true;
            Pilote.Proie = mission.PickUp;
            Pilote.Piste = mission.Piste;
            Pilote.Remorque = mission.CaisseRemorque;
            Pilote.LongueurConvoi = mission.LongueurConvoi + EntreElles * rang;
            Pilote.Reglages = mission.Reglages;
            Pilote.VoitLaProie = true;
            Pilote.Dire = Dire;
            PickUp.HorsService = "C'est le pick-up de tes hommes";
            PareChocs.De(PickUp);
            assiseConducteur = PassagerVehicule.AssiseConducteur(PickUp, out mainGauche, out mainDroite);
            assisePassager = PassagerVehicule.Assise(PickUp);
            foreach (var h in hommes) h.transform.SetParent(transform, true);
        }

        // Une image après Creer (leurs Start d'abord).
        public void Embarquer()
        {
            for (int i = 0; i < hommes.Length; i++) { Traversable(hommes[i]); Asseoir(hommes[i], i == 0); }
        }

        void Asseoir(HommeDeMain h, bool auVolant)
        {
            if (h.AuSol || h.Assis) return;
            TireurHill.De(h, mission, true).Finir();
            h.Asseoir(PickUp.transform, auVolant ? assiseConducteur : assisePassager, auVolant ? mainGauche : null, auVolant ? mainDroite : null);
        }

        // D'un coup derrière le convoi (la fenêtre d'essai a déplacé John).
        public void Replacer()
        {
            if (etape == Etape.EnPanne) return;
            StopAllCoroutines();
            Transform john = mission.PickUp.transform;
            if (PickUp.Corps) PickUp.Corps.enabled = false;
            PickUp.transform.SetPositionAndRotation(AuSol(john.position - john.forward * Derriere(mission, rang)) + Vector3.up * 0.03f, john.rotation);
            if (PickUp.Corps) PickUp.Corps.enabled = true;
            PickUp.Arreter();
            PareChocs.De(PickUp).Calmer();
            Remplir();
        }

        public void Retirer()
        {
            foreach (var h in hommes) if (h) Destroy(h.gameObject);
            Destroy(gameObject);
        }

        // La partie est perdue : plus là, pour la scène de la poubelle.
        public void Cacher()
        {
            StopAllCoroutines();
            foreach (var h in hommes) if (h) h.gameObject.SetActive(false);
            gameObject.SetActive(false);
        }

        // ───── Chaque image ─────

        void Update()
        {
            if (!mission || Time.deltaTime <= 0f) return;
            bool enRoute = mission.EnCours == LivraisonProtegee.Moment.Route;
            if (!enRoute && mission.EnCours != LivraisonProtegee.Moment.Gagnee) { Pilote.Donner(PiloteTraqueHill.Consigne.Arret); return; }
            foreach (var h in hommes) if (!h.AuSol && h.EnBagarre) CombattantPnj.De(h.transform).Cesser("il a une arme");
            if (etape != Etape.EnPanne && ConducteurMort) TomberEnPanne();
            switch (etape)
            {
                case Etape.Roule: Rouler(); break;
                case Etape.Descendus: SeBattre(); break;
                case Etape.EnPanne: ResterLa(); break;
            }
        }

        float Loin => Plat(mission.PickUp.transform.position - PickUp.transform.position).magnitude;
        bool JohnArrete => !mission.AuVolant || Mathf.Abs(mission.PickUp.Vitesse) < 1.3f;

        void Rouler()
        {
            if (Pilote.Ordre == PiloteTraqueHill.Consigne.Arret) Pilote.Donner(PiloteTraqueHill.Consigne.Fermer);   // (qui percute qui : LivraisonProtegee.Roles)
            foreach (var h in hommes) if (h.Assis && !h.AuSol && Cote(h) > 0f) TirPassager.De(h, mission, true).Couvrir(PickUp);
            bool la = JohnArrete && Mathf.Abs(PickUp.Vitesse) < 3f && Loin < Derriere(mission, rang) + 12f && mission.Cibles(true).Count > 0;
            arretDepuis = la ? arretDepuis + Time.deltaTime : 0f;
            if (arretDepuis > Arrete) Descendre();
        }

        void Descendre()
        {
            etape = Etape.Descendus;
            arretDepuis = 0f;
            Pilote.Donner(PiloteTraqueHill.Consigne.Arret);
            foreach (var h in hommes) Sortir(h);
            Dire("John est arrêté : ils descendent se battre");
        }

        void SeBattre()
        {
            bool reste = false;
            foreach (var h in hommes) if (!h.AuSol && !h.Assis) reste |= TireurHill.De(h, mission, true).Combattre();
            bool parti = mission.AuVolant && Mathf.Abs(mission.PickUp.Vitesse) > 3f && Loin > Mathf.Min(JohnEstParti, Derriere(mission, rang));
            if (!parti && (reste || !mission.AuVolant)) return;
            Dire(parti ? "John repart : ils remontent" : "plus personne : ils remontent");
            Remplir();
        }

        // ───── Monter, descendre ─────

        void Remplir()
        {
            etape = Etape.Remontent;
            StartCoroutine(Remonter());
        }

        // Le conducteur à terre : l'autre prend le volant.
        IEnumerator Remonter()
        {
            var montent = new List<Coroutine>();
            bool volant = true;
            foreach (var h in hommes)
            {
                if (h.AuSol) continue;
                montent.Add(StartCoroutine(Monter(h, volant)));
                volant = false;
            }
            foreach (var m in montent) yield return m;
            bool conduit = false;
            foreach (var h in hommes) conduit |= h.Assis && !h.AuSol && Cote(h) < 0f;
            if (conduit) { etape = Etape.Roule; yield break; }
            // (celui du volant est tombé en courant) il reste quelqu'un : il recommence
            foreach (var h in hommes) Sortir(h);
            etape = Vivants ? Etape.Descendus : Etape.EnPanne;
        }

        IEnumerator Monter(HommeDeMain h, bool auVolant)
        {
            if (h.Assis) yield break;
            TireurHill.De(h, mission, true).Finir();
            Vector3 portiere = AuSol(PickUp.transform.TransformPoint(new Vector3(auVolant ? -1.55f : 1.55f, 0f, 0.4f)));
            float limite = Time.time + 7f, ordre = 0f;
            while (!h.AuSol && Time.time < limite && Plat(h.transform.position - portiere).magnitude > 1.1f)
            {
                if (Time.time >= ordre) { ordre = Time.time + 0.5f; h.Suivre(mission.Hommes.Autour(h.transform.position, portiere), true); }
                yield return null;
            }
            if (h.AuSol) yield break;
            yield return new WaitForSeconds(0.2f);
            Asseoir(h, auVolant);
        }

        float Cote(HommeDeMain h) => PickUp.transform.InverseTransformPoint(h.transform.position).x;

        void Sortir(HommeDeMain h)
        {
            if (!h.Assis || h.AuSol) return;   // (mort sur son siège, il y reste)
            float cote = Cote(h) < 0f ? -1f : 1f;
            Vector3 dehors = PickUp.transform.TransformPoint(new Vector3(cote * 1.6f, 0f, 0.3f));
            if (!mission.Hommes.Libre(dehors)) dehors = mission.Hommes.Dehors(dehors);
            h.SeLever(AuSol(dehors), PickUp.transform.right * cote);
            h.Corps.AllureCourse = Course;
            Traversable(h);
        }

        // Aucune voiture ne bute sur lui (HommesEtVoitures le tient dehors). À refaire quand ses colliders reviennent.
        void Traversable(HommeDeMain h)
        {
            foreach (var c in h.GetComponentsInChildren<Collider>(true))
                foreach (var v in mission.Voitures()) if (v.Corps) Physics.IgnoreCollision(c, v.Corps, true);
        }

        // ───── Le conducteur est mort ─────

        bool Vivants { get { foreach (var h in hommes) if (!h.AuSol) return true; return false; } }
        bool ConducteurMort { get { foreach (var h in hommes) if (h.Assis && h.AuSol && Cote(h) < 0f) return true; return false; } }

        void TomberEnPanne()
        {
            StopAllCoroutines();
            etape = Etape.EnPanne;
            panneDepuis = Time.time;
            Pilote.Donner(PiloteTraqueHill.Consigne.Derive);
            Dire($"le conducteur est mort, à {PickUp.Vitesse * 3.6f:0} km/h : la voiture est perdue");
        }

        void ResterLa()
        {
            if (Time.time - panneDepuis < 0.8f || (Mathf.Abs(PickUp.Vitesse) > 0.8f && Time.time - panneDepuis < 9f)) return;
            foreach (var h in hommes)
            {
                Sortir(h);
                if (!h.AuSol && !h.Assis) TireurHill.De(h, mission, true).Combattre();
            }
        }

        // ───── La peinture ─────

        // La même voiture que les Hill, en bleu : une copie de sa palette (4 × 4 cases), la case de la peinture changée.
        static Texture2D palette;
        static readonly Dictionary<Material, Material> repeints = new Dictionary<Material, Material>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() { palette = null; repeints.Clear(); }

        void Peindre()
        {
            foreach (var r in PickUp.GetComponentsInChildren<MeshRenderer>(true))
            {
                var m = r.sharedMaterials;
                bool change = false;
                for (int i = 0; i < m.Length; i++)
                    if (m[i] && m[i].name.StartsWith("M_Ranch_Palette")) { m[i] = Repeint(m[i]); change = true; }
                if (change) r.sharedMaterials = m;
            }
        }

        static Material Repeint(Material origine)
        {
            if (repeints.TryGetValue(origine, out var deja) && deja) return deja;
            var copie = new Material(origine) { name = "Peinture de l'escorte" };
            if (!palette && origine.mainTexture) palette = Bleue(origine.mainTexture);
            if (palette) copie.mainTexture = palette;
            return repeints[origine] = copie;
        }

        static Texture2D Bleue(Texture source)
        {
            int l = source.width, h = source.height;
            // (la texture n'est pas lisible : recopiée par la carte graphique)
            var rt = RenderTexture.GetTemporary(l, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var avant = RenderTexture.active;
            Graphics.Blit(source, rt);
            RenderTexture.active = rt;
            var t = new Texture2D(l, h, TextureFormat.RGBA32, false) { name = "Palette de l'escorte", filterMode = source.filterMode, wrapMode = source.wrapMode };
            t.ReadPixels(new Rect(0f, 0f, l, h), 0, 0);
            RenderTexture.active = avant;
            RenderTexture.ReleaseTemporary(rt);
            // la peinture : deuxième colonne, troisième ligne en partant du bas
            for (int y = h / 2; y < h * 3 / 4; y++) for (int x = l / 4; x < l / 2; x++) t.SetPixel(x, y, Bleu);
            t.Apply();
            return t;
        }
    }
}
