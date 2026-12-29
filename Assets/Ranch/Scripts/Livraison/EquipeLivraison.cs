using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // SON ÉQUIPE POUR LIVRER (2026-12-28, Benjamin : « il choisit ses employés, il peut choisir l'arme qu'ils utilisent […] les véhicules, c'est pareil […] si la
    // voiture est à l'avant ou alors à l'arrière, ou les deux »). Qui, à quelle place, avec ou sans pistolet, et quelles voitures partent. Réglé sur le PC du
    // ranch (PageLivraison) ; appliqué par LivraisonProtegee.AppliquerLEquipe.
    // LE GARAGE (2026-12-28, Benjamin : « le joueur, après, il aura des voitures différentes. Donc, il pourra choisir la voiture qu'il veut ») : le jeu n'a qu'un
    // modèle de voiture qui roule, le pick-up ; en attendant les autres, le même en quatre couleurs. Même vitesse, deux places.
    // CE SONT LES SALARIÉS DU RANCH (2026-12-28, Benjamin : « ils peuvent tout faire, […] il pourra décider qui fait le transport ») : la liste suit Employe.Tous
    // (Synchroniser). Une place dans une voiture : « C'est prêt », il lâche tout et il y est (EmployeLivraison) ; au retour il reprend ses tâches. Tué : « perdu pour de bon », il faut en recruter un autre.
    // Des pistolets pour tous (2026-12-29, Benjamin : « ajouter des pistolets à qui je veux ») et ces quatre pick-up donnés d'office. Pas décidé : acheter armes et véhicules ; un salarié pas payé part quand même.
    // Retenue d'un lancement à l'autre (PlayerPrefs), pas dans la sauvegarde du jeu.
    public class EquipeLivraison
    {
        public enum Place { Ranch, ACoteDeToi, DevantVolant, DevantTireur, DerriereVolant, DerriereTireur }

        [Serializable]
        public class Homme
        {
            public string nom;
            public int visage;      // un numéro à lui : ses petites différences, et sa tête s'il n'est pas encore habillé
            public bool arme;       // son pistolet : le seul équipement qui sert pour l'instant
            public int principale, objet;   // le reste (0 : rien ; sinon son numéro dans ArmoireLivraison, plus un)
            public Place place;
            [NonSerialized] public Employe employe;   // qui c'est, au ranch
            [NonSerialized] public Transform corps;   // dans la voiture (caché tant qu'il n'y est pas monté : EmployeLivraison)
            [NonSerialized] public Vie vie;       // son corps, quand il est dans la partie
            [NonSerialized] public bool mort;
            [NonSerialized] public Sprite photo;
            [NonSerialized] public Transform doublure;   // sa copie, pour la vue 3D du PC (SceneConvoi)

            public void Suivre(Vie v)
            {
                vie = v;
                corps = v.transform;
                if (employe && !employe.EnLivraison) CorpsCache.Cacher(corps);
                v.Meurt += () =>
                {
                    if (vie != v || mort) return;
                    mort = true;
                    LivraisonProtegee.Noter($"{nom} est mort ({place}) : perdu pour de bon");
                    if (employe) employe.Mourir();
                };
            }

            // Un autre corps (dans la voiture, sur la photo), avec sa tête et ses habits.
            public void Habiller(ApparencePnj corps)
            {
                if (!corps) return;
                var lui = employe ? employe.GetComponentInChildren<ApparencePnj>(true) : null;
                if (!corps.Comme(lui)) corps.Habiller(visage);
            }
            public float PartDeVie => mort ? 0f : vie ? vie.Part : 1f;
        }

        public class Voiture
        {
            public readonly string nom;
            public readonly Color couleur;
            public Voiture(string nom, Color couleur) { this.nom = nom; this.couleur = couleur; }
        }
        public static readonly Voiture[] Garage =
        {
            new Voiture("Pick-up bleu", new Color(0.13f, 0.33f, 0.62f)),
            new Voiture("Pick-up rouge", new Color(0.62f, 0.14f, 0.11f)),
            new Voiture("Pick-up blanc", new Color(0.86f, 0.85f, 0.81f)),
            new Voiture("Pick-up noir", new Color(0.09f, 0.09f, 0.1f)),
        };

        // Ce qu'il porte (null : rien). Le pistolet est le vrai ; le reste est un proto (ArmoireLivraison).
        public static ArmoireLivraison.Arme Porte(Homme h, ArmoireLivraison.Genre genre)
        {
            var armes = ArmoireLivraison.Armes;
            if (genre == ArmoireLivraison.Genre.Pistolet)
            {
                if (h.arme) foreach (var a in armes) if (a.genre == genre) return a;
                return null;
            }
            int n = (genre == ArmoireLivraison.Genre.Arme ? h.principale : h.objet) - 1;
            return n >= 0 && n < armes.Count && armes[n].genre == genre ? armes[n] : null;
        }

        // Au volant, d'une seule main (2026-12-28, Benjamin : « le siège conducteur, il peut avoir que des petites armes, il peut pas avoir des fusils d'assaut »).
        public static bool PeutPorter(Homme h, ArmoireLivraison.Arme a) => !AuVolant(h.place) || !a.ADeuxMains;

        // Il passe au volant : il laisse son fusil.
        static void Ajuster(Homme h)
        {
            var a = Porte(h, ArmoireLivraison.Genre.Arme);
            if (a != null && !PeutPorter(h, a)) h.principale = 0;
        }

        // Il la prend (à la place de celle du même genre) ; s'il l'a déjà, il la rend.
        public void PrendreOuRendre(Homme h, int numero)
        {
            var a = ArmoireLivraison.Armes[numero];
            if (!PeutPorter(h, a)) return;
            int n = Porte(h, a.genre) == a ? 0 : numero + 1;
            if (a.genre == ArmoireLivraison.Genre.Pistolet) Armer(h, n > 0);
            else if (a.genre == ArmoireLivraison.Genre.Arme) h.principale = n;
            else h.objet = n;
        }

        // (devant, derriere : le numéro de la voiture dans le garage ; -1 : la place est vide)
        [Serializable]
        // (absents : ceux d'avant qu'on n'a pas encore retrouvés parmi les salariés)
        class Sauve { public List<Homme> hommes = new List<Homme>(), absents = new List<Homme>(); public int devant = -1, derriere = -1; }

        const string Cle = "livraison_equipe_3";

        Sauve s = new Sauve();
        public IReadOnlyList<Homme> Hommes => s.hommes;

        public static EquipeLivraison Charger()
        {
            var e = new EquipeLivraison();
            string json = PlayerPrefs.GetString(Cle, "");
            if (json.Length > 0) e.s = JsonUtility.FromJson<Sauve>(json) ?? new Sauve();
            e.s.absents.AddRange(e.s.hommes);
            e.s.hommes.Clear();
            e.Synchroniser(out _);
            return e;
        }

        // La liste suit les salariés : un nouveau attend au ranch (ou retrouve sa place d'avant) ; renvoyé ou parti, il n'y est plus. Vrai : elle a changé ;
        // « convoi » : une place des voitures aussi. (un mort reste jusqu'à EnleverLesMorts)
        public bool Synchroniser(out bool convoi)
        {
            convoi = false;
            bool change = false;
            for (int i = s.hommes.Count - 1; i >= 0; i--)
            {
                var h = s.hommes[i];
                if (h.mort || (h.employe && h.employe.Recrute)) continue;
                convoi |= h.place != Place.Ranch;
                Enlever(i);
                change = true;
            }
            foreach (var e in Employe.Tous)
            {
                if (!e || !e.Recrute || s.hommes.Exists(x => x.employe == e)) continue;
                var h = s.absents.Find(x => x.nom == e.Nom);
                if (h != null) s.absents.Remove(h);
                else h = new Homme { nom = e.Nom, visage = 1 + Numero(e.Nom) };
                h.employe = e;
                if (A(h.place) != null) h.place = Place.Ranch;
                Ajuster(h);
                s.hommes.Add(h);
                convoi |= h.place != Place.Ranch;
                change = true;
            }
            return change;
        }

        // (GetHashCode change d'un lancement à l'autre)
        static int Numero(string nom)
        {
            int n = 0;
            foreach (char c in nom) n = (n * 31 + c) % 997;
            return n;
        }

        void Enlever(int i)
        {
            if (s.hommes[i].doublure) UnityEngine.Object.Destroy(s.hommes[i].doublure.gameObject);
            s.hommes.RemoveAt(i);
        }

        public void Sauver() => PlayerPrefs.SetString(Cle, JsonUtility.ToJson(s));

        public Homme A(Place p) => p == Place.Ranch ? null : s.hommes.Find(h => h.place == p);
        public static bool AuVolant(Place p) => p == Place.DevantVolant || p == Place.DerriereVolant;
        static Place Volant(bool devant) => devant ? Place.DevantVolant : Place.DerriereVolant;
        static Place Tireur(bool devant) => devant ? Place.DevantTireur : Place.DerriereTireur;
        public int Modele(bool devant) => devant ? s.devant : s.derriere;
        public bool AUneVoiture(bool devant) => Modele(devant) >= 0;
        // Sans conducteur, elle reste au ranch.
        public bool Part(bool devant) => AUneVoiture(devant) && A(Volant(devant)) != null;
        // Dans cette voiture : le conducteur, puis le tireur (null : la place est vide).
        public Homme[] ABord(bool devant) => new[] { A(Volant(devant)), A(Tireur(devant)) };

        public bool UnMort(bool devant) { foreach (var h in ABord(devant)) if (h != null && h.mort) return true; return false; }

        // La place est prise : ils échangent.
        public void Mettre(Homme h, Place p)
        {
            var autre = A(p);
            if (autre == h) return;
            if (autre != null) autre.place = h.place;
            h.place = p;
            Ajuster(h);
            if (autre != null) Ajuster(autre);
        }

        // Cette voiture à cette place (-1 : aucune, ses hommes restent au ranch). Déjà à l'autre place : elles échangent. Les hommes gardent leur place.
        public void MettreVoiture(bool devant, int modele)
        {
            if (modele >= 0 && Modele(!devant) == modele) Garer(!devant, Modele(devant));
            Garer(devant, modele);
        }

        void Garer(bool devant, int modele)
        {
            if (devant) s.devant = modele; else s.derriere = modele;
            if (modele < 0) foreach (var h in ABord(devant)) if (h != null) h.place = Place.Ranch;
        }

        // Une voiture qui n'est pas à l'autre place.
        public void AjouterUneVoiture(bool devant) => MettreVoiture(devant, Modele(!devant) == 0 ? 1 : 0);
        public static bool EstDevant(Place p) => p == Place.DevantVolant || p == Place.DevantTireur;
        // Cette place existe : à côté de lui, ou dans une voiture qui est là.
        public bool Existe(Place p) => p != Place.Ranch && (p == Place.ACoteDeToi || AUneVoiture(EstDevant(p)));

        public void Armer(Homme h, bool oui) => h.arme = oui;

        // Cette voiture est choisie, mais personne ne la conduit : elle resterait au ranch.
        public bool SansConducteur(bool devant) => AUneVoiture(devant) && A(Volant(devant)) == null;

        // Tout d'un coup (les boutons de la fenêtre d'essai) : les places se remplissent, les tireurs armés d'abord.
        public void Composer(bool homme, bool devant, bool derriere)
        {
            if (!homme && A(Place.ACoteDeToi) != null) A(Place.ACoteDeToi).place = Place.Ranch;
            if (devant && !AUneVoiture(true)) AjouterUneVoiture(true); else if (!devant) MettreVoiture(true, -1);
            if (derriere && !AUneVoiture(false)) AjouterUneVoiture(false); else if (!derriere) MettreVoiture(false, -1);
            if (homme) Remplir(Place.ACoteDeToi);
            if (devant) { Remplir(Place.DevantVolant); Remplir(Place.DevantTireur); }
            if (derriere) { Remplir(Place.DerriereVolant); Remplir(Place.DerriereTireur); }
            foreach (var p in new[] { Place.ACoteDeToi, Place.DevantTireur, Place.DerriereTireur, Place.DevantVolant, Place.DerriereVolant })
            {
                var h = A(p);
                if (h != null) Armer(h, true);
            }
        }

        void Remplir(Place p)
        {
            if (A(p) != null) return;
            var libre = s.hommes.Find(h => h.place == Place.Ranch && !h.mort);
            if (libre != null) libre.place = p;
        }

        // Ce que LivraisonProtegee lit au moment de former le convoi.
        public void Choisir()
        {
            LivraisonProtegee.HommeVoulu = A(Place.ACoteDeToi) != null;
            LivraisonProtegee.DevantVoulu = Part(true);
            LivraisonProtegee.EscorteVoulue = (Part(true) ? 1 : 0) + (Part(false) ? 1 : 0);
        }

        // Revenu au ranch : les morts ne sont plus là, leur place est vide. Vrai : il manque quelqu'un. Le tireur prend le volant si son conducteur est mort.
        public bool EnleverLesMorts()
        {
            bool change = false;
            for (int i = s.hommes.Count - 1; i >= 0; i--)
                if (s.hommes[i].mort) { Enlever(i); change = true; }
            if (!change) return false;
            foreach (bool devant in new[] { true, false })
                if (SansConducteur(devant) && A(Tireur(devant)) != null) Mettre(A(Tireur(devant)), Volant(devant));
            Sauver();
            return true;
        }

        // Pour savoir si quelque chose a changé.
        public string Forme => JsonUtility.ToJson(s);
    }
}
