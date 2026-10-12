using System.Collections;
using UnityEngine;
using static Ranch.Tutoriel;

namespace Ranch
{
    // Une étape du tutoriel. Jouer() la déroule (répliques, objectifs, attentes) ;
    // Passer() règle ce que la suite attend quand on la saute avec [F9].
    // Pour modifier une étape, c'est sa classe ; pour l'ordre, c'est Tutoriel.Etapes().
    public abstract class EtapeTutoriel
    {
        internal Tutoriel tuto;
        protected Tutoriel t => tuto;

        public abstract IEnumerator Jouer();
        public virtual void Passer() { }

        // Le but final de l'étape : atteint (même par un autre chemin), les objectifs intermédiaires sont sautés.
        protected virtual bool Fini() => false;

        // Attendre un objectif intermédiaire, ou le but final.
        protected IEnumerator Attendre(System.Func<bool> condition) => t.Attendre(() => condition() || Fini());
    }

    // 1. Remplir le seau à la source et le vider dans l'abreuvoir.
    public class EtapeEau : EtapeTutoriel
    {
        public override IEnumerator Jouer()
        {
            t.abreuvoir.Restaurer(0f);
            t.seau.Vider(t.seau.Eau);
            yield return t.Parler(Walt, "Salut, petit ! Moi c'est Walt, ton voisin.",
                "Tes bêtes ont soif et l'abreuvoir est à sec. Va remplir ton seau à la source, puis vide-le dans l'abreuvoir.");
            t.Objectif("Remplis le seau à la source", t.source);
            yield return Attendre(() => t.seau.Remplissage >= 0.6f || t.abreuvoir.Eau >= 10f);
            t.Objectif("Vide le seau dans l'abreuvoir", t.abreuvoir.transform);
            yield return Attendre(() => t.abreuvoir.Eau >= 10f);
            yield return t.Parler(Walt, "Voilà, regarde-les boire. Une bête qui a soif, c'est une bête qui maigrit.");
        }

        protected override bool Fini() => t.abreuvoir.Eau >= 10f;

        public override void Passer() => t.abreuvoir.Restaurer(t.abreuvoir.Capacite);
    }

    // 2. Plus d'herbe : donner à manger avec le foin du stock (fourche, brouette, râtelier).
    public class EtapeNourrir : EtapeTutoriel
    {
        public override IEnumerator Jouer()
        {
            t.ranch.RestaurerHerbe(0f);
            yield return t.Parler(Walt, "Ton herbe est rase, il n'y a plus rien à brouter.",
                "Il te reste un peu de foin dans la grange : remplis la brouette à la fourche et va le mettre dans le râtelier.");
            t.Objectif("Remplis la brouette au stock de la grange, à la fourche", t.grange.transform);
            yield return Attendre(() => !t.brouette.Contenu.Vide);
            t.Objectif("Pousse la brouette jusqu'au râtelier et vide-la", t.ratelier.transform);
            yield return Attendre(() => !t.ratelier.Contenu.Vide);
            yield return t.Parler(Walt, "Parfait. Tant qu'il y a du foin dans le râtelier, elles n'auront pas faim.");
        }

        protected override bool Fini() => !t.ratelier.Contenu.Vide;

        public override void Passer() =>
            t.ratelier.Contenu.Ajouter(t.tasFoin.Nourriture, t.ratelier.CapacitePlace, 0f, t.ratelier.CapacitePlace);
    }

    // 3. Le stock est vide : aller en ville en pick-up, acheter du foin, rentrer, le verser dans le stock.
    public class EtapeFoin : EtapeTutoriel
    {
        float stockAuDepart;

        public override IEnumerator Jouer()
        {
            stockAuDepart = t.grange.Contenu.quantite;
            yield return t.Parler(Walt, "Ton stock est presque vide.",
                "Prends le pick-up et va en ville acheter du foin au magasin d'alimentation.");
            var benne = t.pickUp.Contenu;
            t.Objectif("Va au magasin d'alimentation, en ville, avec le pick-up", t.marchandFoin.transform);
            yield return Attendre(() => Proches(t.pickUp.transform, t.marchandFoin.transform, 30f) || t.tasFoin.Quantite > 0f || !benne.Vide);
            yield return t.AvancerSiBesoin(t.reglages.prixFoinTutoriel);
            t.Objectif($"Achète un stock de foin au marchand ({t.reglages.prixFoinTutoriel} €)", t.marchandFoin.transform);
            yield return Attendre(() => t.tasFoin.Quantite > 0f || !benne.Vide);
            t.Objectif("Gare le pick-up sur la planche et charge le foin dans la benne, à la fourche", t.tasFoin.transform);
            yield return Attendre(() => benne.quantite >= 40f || (t.tasFoin.Quantite <= 0f && !benne.Vide));
            yield return t.Parler(Walt, "Ça suffira. Rentre au ranch et verse le foin dans le stock de la grange.");
            t.Objectif("Rentre au ranch, gare le pick-up à côté du stock de la grange et verse le foin", t.grange.transform);
            yield return Attendre(Fini);
            yield return t.Parler(Walt, "Bien. Avec ça, tu tiendras un moment.");
        }

        // Fini quand le stock a reçu du foin acheté.
        protected override bool Fini() => t.grange.Contenu.quantite > stockAuDepart + 1f;

        public override void Passer() =>
            t.grange.AjouterAuStock(t.tasFoin.Nourriture, t.reglages.foinParAchat, 0f);
    }

    // 4. La vache va mettre bas (le compte à rebours part tout de suite) ; en attendant, on entretient le troupeau.
    public class EtapeVelage : EtapeTutoriel
    {
        public override IEnumerator Jouer()
        {
            Boeuf.GestationEnPause = false;
            yield return t.Parler(Walt, $"{t.vache.Nom} est pleine : son veau va bientôt naître.",
                "En attendant, veille à ce que tes bêtes ne manquent ni d'eau ni de foin.");
            while (!Fini())
            {
                int secondes = Mathf.CeilToInt(t.vache.MinutesAvantNaissance * 60f);
                t.Objectif($"Attends la naissance du veau de {t.vache.Nom} ({secondes / 60}:{secondes % 60:00})", t.vache.transform);
                yield return null;
            }
            t.veau = t.vache.DernierVeau;
            yield return t.Parler(Walt, "Et voilà ! Un beau veau, en pleine forme.");
        }

        protected override bool Fini() => t.vache.DernierVeau;

        public override void Passer()
        {
            Boeuf.GestationEnPause = false;
            t.veau = t.vache.DernierVeau ? t.vache.DernierVeau : t.vache.MettreBasMaintenant();
        }
    }

    // 5. Vendre le veau tout de suite à l'acheteur de bêtes ; après la vente, Walt explique qu'on peut attendre qu'il grandisse.
    public class EtapeVenteVeau : EtapeTutoriel
    {
        public override IEnumerator Jouer()
        {
            var r = t.reglages;
            int prix = r.prixVeauVenteMaintenant;
            t.acheteur.ImposerPrix(t.veau, prix);

            var veau = t.veau;
            // Chaque consigne est redite au moment où le joueur en a besoin.
            yield return t.Parler(Walt, $"Pour vendre {veau.Nom}, accroche d'abord la remorque à la camionnette.",
                "Ensuite, mets le veau dedans, puis va voir l'acheteur de bêtes, en ville.");
            t.Objectif("Recule le pick-up devant la remorque et accroche-la [E]", t.remorque.transform);
            yield return Attendre(() => t.remorque.Accrochee || !veau || veau.AvecLeJoueur);
            yield return t.Parler(Walt, $"Bien. Maintenant, prends {veau.Nom} au licol et fais-le monter dans la remorque.");
            t.Objectif($"Prends {veau.Nom} au licol", veau.transform);
            yield return Attendre(() => !veau || veau.AvecLeJoueur);
            t.Objectif("Fais-le monter dans la remorque", t.remorque.transform);
            yield return Attendre(() => !veau || veau.Transportee || Proches(veau.transform, t.acheteur.transform, 30f));
            yield return t.Parler(Walt, "Parfait. Va le vendre à l'acheteur de bêtes, en ville.");
            t.Objectif("Va le vendre à l'acheteur de bêtes, en ville", t.acheteur.transform);
            yield return Attendre(() => !veau);
            yield return t.Parler(Walt, $"{prix} € dans la poche. Pas mal pour un début !",
                $"La prochaine fois, tu pourras aussi attendre qu'il grandisse : un veau devenu adulte se vend plus cher, autour de {r.prixVeauVenteApres} €.");
        }

        protected override bool Fini() => !t.veau;

        public override void Passer()
        {
            if (!t.veau) return;
            t.argent.Ajouter(t.reglages.prixVeauVenteMaintenant);
            Object.Destroy(t.veau.gameObject);
        }
    }

    // 6. Acheter la parcelle voisine (celle de Walt) à l'agence foncière.
    public class EtapeParcelle : EtapeTutoriel
    {
        public override IEnumerator Jouer()
        {
            int prix = t.reglages.prixParcelleTutoriel;
            yield return t.Parler(Walt, "Dis donc, tu te débrouilles bien.",
                "Je me fais vieux : j'ai mis ma parcelle en vente à l'agence foncière. Elle est juste à côté de la tienne, et l'herbe y est fraîche.",
                $"Va la voir en ville : {prix} €.");
            yield return t.AvancerSiBesoin(prix);
            t.Objectif($"Achète la parcelle de Walt à l'agence foncière ({prix} €)", t.agence.transform);
            yield return Attendre(() => t.agence.Vendue);
            yield return t.Parler(Walt, "Elle est à toi. Prends-en soin, c'est de la bonne terre.");
        }

        protected override bool Fini() => t.agence.Vendue;

        public override void Passer() => t.agence.Vendre();
    }

    // 7. Acheter un jeune veau au marchand de bêtes et le ramener au ranch.
    public class EtapeAchatVeau : EtapeTutoriel
    {
        public override IEnumerator Jouer()
        {
            int prix = t.reglages.prixJeuneVeauTutoriel;
            yield return t.Parler(Walt, "Avec plus d'herbe, tu peux nourrir une bête de plus.",
                $"Va acheter un jeune veau au marchand de bêtes, en ville ({prix} €), et ramène-le au ranch.");
            yield return t.AvancerSiBesoin(prix);
            t.Objectif($"Achète un jeune veau au marchand de bêtes ({prix} €)", t.marchandBetes);
            yield return Attendre(() => t.marche.DerniereAchetee);
            var veau = t.veauAchete = t.marche.DerniereAchetee;
            yield return null;
            t.Objectif($"Ramène {veau.Nom} au ranch (au licol ou dans la remorque) et lâche-le dans ton pâturage [G]", t.ranch.transform);
            yield return Attendre(() => !veau || !veau.AvecLeJoueur);
            yield return t.Parler(Walt, "Bienvenue au troupeau, petit !");
        }

        public override void Passer()
        {
            if (t.marche.DerniereAchetee) return;
            var veau = Object.Instantiate(t.modele, t.ranch.PointAleatoire(), Quaternion.identity);
            veau.PreparerNaissance(Random.value < 0.5f ? Boeuf.Sexe.Vache : Boeuf.Sexe.Taureau);
            veau.PreparerPaturage(t.ranch);
        }
    }

    // 8. Ouvrir la barrière ; Walt donne son chien, qui mène le troupeau vers l'herbe fraîche.
    public class EtapeTroupeau : EtapeTutoriel
    {
        public override IEnumerator Jouer()
        {
            yield return t.Parler(Walt, "Ta parcelle à toi est rase, la nouvelle est bien verte.",
                "Ouvre la barrière entre les deux pour que le troupeau puisse passer.");
            t.Objectif("Ouvre la barrière entre les deux parcelles", t.barriere.transform);
            yield return Attendre(() => t.barriere.Ouverte);
            DonnerLeChien();
            yield return t.Parler(Walt, "Et prends mon vieux chien. Il connaît le travail mieux que moi.",
                $"Regarde la nouvelle parcelle et appuie sur [{t.reglages.toucheChien}] (ou parle-lui avec [E]) : il y mènera le troupeau.");
            t.Objectif("Envoie le chien mener le troupeau dans la nouvelle parcelle", t.parcelle.transform);
            yield return Attendre(TroupeauArrive);
            yield return t.Parler(Walt, "Regarde-les se régaler. Tu as l'étoffe d'un vrai éleveur.");
        }

        void DonnerLeChien()
        {
            if (t.chien.gameObject.activeSelf) return;
            t.chien.transform.position = t.Joueur.position + t.Joueur.right * 1.5f;
            t.chien.gameObject.SetActive(true);
        }

        // Toutes les bêtes libres (ni au licol ni dans la remorque) vivent dans la parcelle.
        bool TroupeauArrive()
        {
            foreach (var bete in Object.FindObjectsByType<Boeuf>(FindObjectsSortMode.None))
                if (!bete.AvecLeJoueur && (bete.Paturage != t.parcelle || bete.EnConduite)) return false;
            return true;
        }

        public override void Passer()
        {
            t.barriere.Ouvrir();
            DonnerLeChien();
            foreach (var bete in Object.FindObjectsByType<Boeuf>(FindObjectsSortMode.None))
                if (!bete.AvecLeJoueur) bete.Conduire(t.parcelle);
        }
    }

    // 9. Fin : Beck arrive en pick-up noir, menace, et c'est la fin du tutoriel.
    public class EtapeFin : EtapeTutoriel
    {
        public override IEnumerator Jouer()
        {
            t.Objectif("Quelqu'un arrive…", t.pickUpBeck);
            var pickUp = t.pickUpBeck;
            pickUp.gameObject.SetActive(true);
            while (Vector3.Distance(pickUp.position, t.arretBeck.position) > 0.2f)
            {
                Vector3 direction = t.arretBeck.position - pickUp.position;
                pickUp.rotation = Quaternion.LookRotation(direction);
                pickUp.position = Vector3.MoveTowards(pickUp.position, t.arretBeck.position, 10f * Time.deltaTime);
                yield return null;
            }
            t.beck.SetActive(true);
            t.Objectif("Va voir l'homme au pick-up noir", t.beck.transform);
            yield return Attendre(() => Proches(t.Joueur, t.beck.transform, 6f));
            t.Objectif(null, null);
            yield return t.ParlerJusquauBout(Beck, "Alors c'est toi, le nouveau.",
                "Je m'appelle Beck. Mon patron voulait cette terre. Walt n'aurait jamais dû te la vendre.",
                "Dis-lui bien que ça ne restera pas sans suite.");
            yield return new WaitForSeconds(1.5f);
            Passer();
        }

        public override void Passer()
        {
            t.Objectif(null, null);
            t.mains.MiniJeuEnCours = true;
            t.ui.Fin("Fin du tutoriel");
        }
    }
}
