using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // UN HOMME DE MAIN À JOHN (2026-12-27, 15e essai de Benjamin : « j'aimerais qu'on attaque avec les hommes de main avec nous et qui nous aident », « qu'on
    // ressente la différence »). Première version : un seul, armé, à la place passager. Il fait comme John, sans qu'on lui donne d'ordre :
    //  - John conduit : il tire par SA fenêtre (TirPassager), à droite, là où John ne peut pas tirer.
    //  - John descend : il descend, se met à l'abri derrière le pick-up ou la remorque, et tire sur les Hill (TireurHill).
    //  - John remonte : il court à sa portière et remonte. John part sans lui : il court derrière, puis il reste là.
    // Les Hill peuvent le viser, et le tuer, jamais d'une seule balle : il encaisse comme John (ArmePnj). Touché dans le pick-up, il rentre et se plie en
    // deux quelques secondes ; sa vie s'affiche (EcranHomme), et remonte quand on ne lui tire plus dessus : à John de le mettre à l'abri. Ni les balles de John ni les siennes ne touchent un ami (HommeDeMain.AvecJohn).
    // BLESSÉ GRAVEMENT (19e essai : « à une limite […] il fasse tomber son arme, et il peut plus tirer », « du sang sur lui », « il se tenait le ventre ») :
    // sous Grave, son arme tombe, il ne tire plus de toute la livraison ; plié, les mains sur la blessure. Dans le pick-up il y reste, même si John descend ;
    // à pied il va se cacher, moins vite, et remonte quand John remonte. Sa vie ne remonte plus (Benjamin : « c'est pas ouf que sa vie, elle se régénère au bout de 3 balles »). Les Hill visent plutôt John.
    // LA BOUCLE COMPLÈTE (LivraisonBoucle) : au ranch, il reste assis (ResteAssis) : John charge. Partout ailleurs, il descend avec lui et le protège (GardeDuCorps).
    // Qui c'est, et s'il a un pistolet : EquipeLivraison (la page « Livraison » du PC). Sans arme, il reste assis. LivraisonProtegee le crée. Rien à sauver.
    public class HommeDeJohn : MonoBehaviour
    {
        const int Visage = 7;   // toujours le même homme (ApparencePnj)
        const float Course = 6.5f, Abandonne = 60f, PresDeJohn = 4.5f;

        LivraisonProtegee mission;
        float prochainOrdre, porteA = -1f;
        bool laisse;

        public HommeDeMain Homme { get; private set; }

        public static HommeDeJohn Creer(LivraisonProtegee m, HommeDeMain modele)
        {
            var place = PassagerVehicule.Dehors(m.PickUp);
            var h = Instantiate(modele, place, m.PickUp.transform.rotation);
            h.name = "Homme de John";
            h.AvecJohn = true;
            h.gameObject.SetActive(true);
            var apparence = h.GetComponentInChildren<ApparencePnj>();
            var fiche = m.Equipe?.A(EquipeLivraison.Place.ACoteDeToi);
            if (fiche != null) fiche.Habiller(apparence);
            else if (apparence) apparence.Habiller(Visage);
            var j = h.gameObject.AddComponent<HommeDeJohn>();
            j.Fiche = fiche;
            j.SansArme = fiche != null && !fiche.arme;
            if (j.SansArme) ArmePnj.De(h.transform).Desarme = true;
            j.mission = m;
            j.Homme = h;
            h.Corps.AllureCourse = Course;
            j.vie = Vie.De(h);
            j.vie.Touche += j.Touche;
            fiche?.Suivre(j.vie);
            j.ecran = EcranHomme.Creer(j.vie);
            return j;
        }

        const float SeCache = 3.5f;   // s
        Vie vie;
        EcranHomme ecran;
        float touche = -100f;

        const float Grave = 30f, CourseBlesse = 3.6f;
        public bool Blesse { get; private set; }
        public EquipeLivraison.Homme Fiche { get; private set; }
        public bool SansArme { get; private set; }

        void BlesserGravement(Transform par)
        {
            Blesse = true;
            vie.RemonteJusqua = 0f;
            var arme = ArmePnj.De(transform);
            if (!SansArme) arme.Lacher(par ? Plat(transform.position - par.position).normalized * 0.8f : Vector3.zero);
            arme.Desarme = true;
            TenirLeVentre.De(transform);
            Homme.Corps.AllureCourse = CourseBlesse;
            LivraisonProtegee.Noter("Homme de John blessé gravement : il ne tire plus");
        }

        void Touche(float degats, Transform par)
        {
            touche = Time.time;
            LivraisonProtegee.Noter($"Homme de John touché : il lui reste {vie.Valeur:0}");
            if (Homme.Assis && !SansArme) TirPassager.De(Homme, mission, true).SeBaisser(SeCache);
            Saigner();
            if (!Blesse && vie.Valeur > 0f && vie.Valeur <= Grave) BlesserGravement(par);
        }

        // À chaque balle : une giclée du côté de John, et le sang en plus sur lui (TacheDeSang : bras, poitrine, puis partout).
        int saigne;
        void Saigner()
        {
            Vector3 buste = ArmePnj.PointVise(transform);
            var oeil = Camera.main;
            if (oeil) buste += (oeil.transform.position - buste).normalized * 0.22f;
            EffetCoup.Sang(buste);
            for (int voulu = vie.Valeur <= Grave ? 3 : vie.Part < 0.6f ? 2 : 1; saigne < voulu;) TacheDeSang.Poser(transform, ++saigne);
        }

        void OnDestroy() { if (ecran) Destroy(ecran.gameObject); }

        static Vector3 Plat(Vector3 v) { v.y = 0f; return v; }
        float Loin(Vector3 p) => Plat(p - transform.position).magnitude;
        VehiculeAMoteur PickUp => mission.PickUp;

        // Il traverse les véhicules pour la physique (John, lui, bute dessus : « je peux traverser son corps ») ; HommesEtVoitures le tient dehors. (à refaire quand ses colliders reviennent)
        public void Traversable()
        {
            foreach (var c in GetComponentsInChildren<Collider>(true))
            {
                if (PickUp.Corps) Physics.IgnoreCollision(c, PickUp.Corps, true);
                foreach (var g in mission.Groupes) if (g && g.PickUp.Corps) Physics.IgnoreCollision(c, g.PickUp.Corps, true);
            }
        }

        public void Asseoir()
        {
            var place = PassagerVehicule.Assise(PickUp);
            if (!place || Homme.Assis || Homme.AuSol) return;
            TireurHill.De(Homme, mission, true).Finir();
            Homme.Asseoir(PickUp.transform, place, null, null);
            porteA = remonteDepuis = -1f;
            laisse = false;
        }

        void Update()
        {
            if (!mission || Time.deltaTime <= 0f || Homme.AuSol) return;
            if (mission.EnCours != LivraisonProtegee.Moment.Route && mission.EnCours != LivraisonProtegee.Moment.Gagnee && mission.EnCours != LivraisonProtegee.Moment.Ranch) return;
            if (Homme.EnBagarre) CombattantPnj.De(transform).Cesser("il a une arme");
            if (Homme.Assis)
            {
                if (TryGetComponent(out PoseAssisePnj pose)) { pose.Choc = 1.8f; pose.Plie = !Blesse && Time.time - touche < SeCache ? 1f : 0f; pose.Souffre = Blesse ? 1f : 0f; }
                if (Blesse || (SansArme && !mission.GardeJohn)) return;
                if (mission.AuVolant && SansArme) return;
                if (mission.AuVolant) TirPassager.De(Homme, mission, true).Couvrir(PickUp);
                else if (!mission.EstArrache && !mission.ResteAssis && Mathf.Abs(PickUp.Vitesse) < 3f) Descendre();
                return;
            }
            if (mission.AuVolant) Remonter();
            else if (SansArme && !Blesse && mission.Cibles(true).Count == 0) ResterAvecJohn();
            else if (Blesse || SansArme) SeCacher();
            else if (!TireurHill.De(Homme, mission, true).Combattre()) ResterAvecJohn();
        }

        void Descendre()
        {
            var porte = PassagerVehicule.Portiere(PickUp);
            if (porteA < 0f) { porteA = Time.time; if (porte) porte.Ouvrir(); return; }
            if (Time.time - porteA < 0.3f) return;
            porteA = -1f;
            Vector3 dehors = PassagerVehicule.Dehors(PickUp);
            if (!mission.Hommes.Libre(dehors)) dehors = mission.Hommes.Dehors(dehors);   // (une voiture est collée à sa portière)
            Homme.SeLever(dehors, PickUp.transform.right);
            Traversable();
            Homme.Corps.AllureCourse = Course;
            prochainOrdre = 0f;
            if (porte) porte.FermerDoucement();
        }

        float remonteDepuis = -1f;
        void Remonter()
        {
            var tireur = TireurHill.De(Homme, mission, true);
            Vector3 place = PassagerVehicule.Dehors(PickUp);
            float loin = Loin(place);
            if (loin > Abandonne)
            {
                if (!laisse) { laisse = true; Homme.Corps.Arreter(); LivraisonProtegee.Noter("John est parti sans son homme"); }
                if (!Blesse && !SansArme) tireur.Combattre();
                return;
            }
            laisse = false;
            tireur.Finir();
            // (personne ne se bat : John ne l'oublie pas en repartant ; comme VoitureDEscorte.Monter)
            if (remonteDepuis < 0f) remonteDepuis = Time.time;
            if (mission.EnCours == LivraisonProtegee.Moment.Gagnee && Time.time - remonteDepuis > 5f) { Asseoir(); return; }
            if (loin < 1.3f && Mathf.Abs(PickUp.Vitesse) < 3f)
            {
                var porte = PassagerVehicule.Portiere(PickUp);
                if (porteA < 0f) { porteA = Time.time; Homme.Corps.Arreter(); if (porte) porte.Ouvrir(); return; }
                if (Time.time - porteA < 0.35f) return;
                Asseoir();
                if (porte) porte.FermerDoucement();
                return;
            }
            if (porteA >= 0f) { porteA = -1f; var porte = PassagerVehicule.Portiere(PickUp); if (porte) porte.FermerDoucement(); }   // (reparti sans l'attendre)
            Aller(place, true);
        }

        // Blessé, à pied : là où le moins de Hill le voient, près du pick-up ou de la remorque.
        void SeCacher()
        {
            TireurHill.De(Homme, mission, true).Finir();
            Transform pres = null;
            var eux = mission.Cibles(true);
            foreach (var t in eux) if (!pres || Loin(t.position) < Loin(pres.position)) pres = t;
            if (!pres || Time.time < prochainOrdre) { if (!pres) ResterAvecJohn(); return; }
            if (!mission.Hommes.Abri(transform.position, pres, true, p => false, out var cache, out _, out _, eux)) { ResterAvecJohn(); return; }
            if (Loin(cache) > 0.7f) Aller(cache, true);
        }

        void ResterAvecJohn()
        {
            remonteDepuis = -1f;
            if (mission.GardeJohn) { GardeDuCorps.De(Homme, mission).Garder(); return; }
            var john = mission.Joueur.transform;
            if (Loin(john.position) > PresDeJohn) Aller(john.position - john.forward * 1.4f + john.right * 1.4f, Loin(john.position) > 8f);
        }

        void Aller(Vector3 ou, bool courir)
        {
            if (Time.time < prochainOrdre) return;
            prochainOrdre = Time.time + 0.35f;
            Homme.Suivre(mission.Hommes.Autour(transform.position, ou), courir);
        }
    }
}
