using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // LE PERSONNEL D'UN COMMERCE POSSÉDÉ (2026-11-29, Benjamin : « un PC où on gère les employés, pour les payer, voir combien ils sont
    // payés » ; « on ne peut pas recruter 10 000 personnes : 2 employés maximum pour le proto ») :
    //  - une ÉQUIPE de `employesMax` (2) au plus : le commerçant d'origine (s'il y en a un) et les candidats embauchés au PC de la boutique ;
    //  - chacun : son salaire par semaine, ce qu'on lui DOIT (il s'accumule jour après jour dès que le commerce est au joueur), sa qualité ;
    //  - la RECETTE : rien sans employé à son poste ; avec un employé : la recette du commerce × sa qualité ; un 2e employé ajoute
    //    `partDeuxiemeEmploye` (50 %) × sa qualité (le meilleur compte en premier) ;
    //  - embaucher : un candidat (ReglagesRanch.candidatsCommerce) qui ne travaille pas déjà ailleurs ; il arrive à pied du bout de la rue ;
    //  - renvoyer : on lui paie d'abord ce qu'on lui doit ; il s'en va à pied.
    // Pas encore : ce que fait un employé pas payé.
    public partial class CommerceAVendre
    {
        public class EmployeBoutique
        {
            public Transform pnj;
            public string nom;
            public bool recrute;          // un candidat embauché (faux : le commerçant d'origine)
            public int salaire;
            public float qualite = 1f;
            public float du;
            public bool enRoute;
            // armé (2026-11-29 : possible à partir d'un seuil de renommée ; ReglagesRanch.renommeePourArmer) : il fait repartir ceux qui
            // viennent casser, et ne démissionne jamais
            public bool arme;
            // sa LOYAUTÉ (0 à 100 ; 2026-11-29 : c'est elle qui permet de l'armer, ReglagesRanch.loyautePourArmer)
            public float loyaute = 50f;
            public bool AuPoste => pnj && pnj.gameObject.activeInHierarchy && !enRoute;
            public int Du => Mathf.CeilToInt(du - 0.001f);
        }

        readonly List<EmployeBoutique> equipe = new List<EmployeBoutique>();
        bool equipePrete;

        // L'équipe (le commerçant d'origine y entre la première fois qu'on la lit).
        public IReadOnlyList<EmployeBoutique> Equipe { get { PreparerEquipe(); return equipe; } }

        void PreparerEquipe()
        {
            if (equipePrete) return;
            equipePrete = true;
            if (commercant && commercant.gameObject.activeInHierarchy)
                equipe.Add(new EmployeBoutique { pnj = commercant, nom = NomDe(commercant), salaire = salaireParSemaine, qualite = 1f });
        }

        public static string NomPnj(Transform pnj) => NomDe(pnj);

        static string NomDe(Transform pnj)
        {
            var apparence = pnj.GetComponentInChildren<ApparencePnj>();
            return apparence && apparence.Profil && !string.IsNullOrEmpty(apparence.Profil.nom) ? apparence.Profil.nom : pnj.name;
        }

        public bool ACommercant => Equipe.Count > 0;
        public bool CommercantAuPoste { get { foreach (var e in Equipe) if (e.AuPoste) return true; return false; } }
        // le commerçant d'origine (dans la scène), même parti : pour la scène d'essai
        public Transform Commercant => commercant;
        public bool EquipeComplete => Equipe.Count >= employesMax;
        public int SalairesParSemaine { get { int s = 0; foreach (var e in Equipe) s += e.salaire; return s; } }
        public int SalairesDus { get { int s = 0; foreach (var e in Equipe) s += e.Du; return s; } }

        // Ce PNJ travaille dans une boutique du joueur (un témoin qui ne fuit pas : TemoinPnj).
        public static bool EstEmployeDuJoueur(Transform pnj)
        {
            if (!pnj) return false;
            foreach (var c in Tous) if (c && c.Achete && c.EmployeDe(pnj) != null) return true;
            return false;
        }

        public EmployeBoutique EmployeDe(Transform pnj)
        {
            if (!pnj) return null;
            foreach (var e in Equipe) if (Meme(pnj, e.pnj)) return e;
            return null;
        }

        // La recette par semaine, dans la caisse : rien sans employé à son poste ; le meilleur × la recette, le 2e en plus × 50 % (réglable).
        public int RecetteParSemaine
        {
            get
            {
                int baseRecette = localVide ? (Type != null ? Type.recetteParSemaine : 0) : recetteParSemaine;
                var qualites = new List<float>();
                foreach (var e in Equipe) if (e.AuPoste) qualites.Add(e.qualite);
                if (qualites.Count == 0) return 0;
                qualites.Sort((a, b) => b.CompareTo(a));
                float part = qualites[0];
                for (int i = 1; i < qualites.Count; i++) part += partDeuxiemeEmploye * qualites[i];
                return Mathf.RoundToInt(baseRecette * part);
            }
        }

        // Il a peur (le racket, un commerçant pas armé) : il part, sans demander son reste.
        public void Demissionner(EmployeBoutique e)
        {
            if (e == null || !equipe.Remove(e)) return;
            if (e.pnj == commercant) commercant = null;
            StartCoroutine(PartirAPied(e.pnj, PointArrivee()));
        }

        void Update()
        {
            if (!Achete) return;
            float minutesParJour = R ? Mathf.Max(1f, R.minutesParJour) : 15f;
            float jours = Temps.MinutesEcoulees / minutesParJour;
            foreach (var e in Equipe)
            {
                if (!e.AuPoste) continue;
                e.du += e.salaire / 7f * jours;
                // on lui doit plus d'une semaine : il perd confiance, jour après jour
                if (e.du > e.salaire && R) ChangerLoyaute(e, -R.loyauteParJourImpaye * jours, null);
            }
        }

        public void ChangerLoyaute(EmployeBoutique e, float ecart, string pourquoi)
        {
            if (e == null) return;
            e.loyaute = Mathf.Clamp(e.loyaute + ecart, 0f, 100f);
            if (pourquoi != null) Noter($"loyauté de {e.nom} {(ecart >= 0 ? "+" : "")}{ecart:0} ({pourquoi}) → {e.loyaute:0}");
        }

        public void PayerSalaire(EmployeBoutique e)
        {
            if (e == null || e.Du <= 0) return;
            int somme = e.Du;
            if (!Argent.Depenser(somme)) { SonsInterface.Sons.commun.refus.Jouer(); return; }
            e.du = 0f;
            PlaytestTracker.NoterAchat($"Salaire : {e.nom}", 1, somme);
            MenuBoucher.JouerSonVente();
            Noter($"salaire payé à {e.nom} : {somme} $");
            if (R) ChangerLoyaute(e, R.loyautePaye, "payé");
        }

        // ───── Armer un employé (sa loyauté : 2026-11-29, « le seuil de loyauté, c'est le mieux ») ─────
        public static float SeuilArmer => R ? R.loyautePourArmer : 60f;
        public static int PrixArmer => R ? R.prixArmerEmploye : 300;
        public static bool AssezLoyal(EmployeBoutique e) => e != null && e.loyaute >= SeuilArmer;
        public bool PeutArmer(EmployeBoutique e) => e != null && !e.arme && AssezLoyal(e) && Argent.Solde >= PrixArmer;
        public bool EmployeArme { get { foreach (var e in Equipe) if (e.arme && e.AuPoste) return true; return false; } }
        // L'employé armé à son poste (le premier), ou null.
        public EmployeBoutique EmployeArmeAuPoste { get { foreach (var e in Equipe) if (e.arme && e.AuPoste) return e; return null; } }

        // SON PROFIL face au racket (2026-11-30, Benjamin : « c'est son caractère qui décide » ; profils validés) : d'après la peur et le
        // tempérament de son caractère (CaracterePnj), et sa loyauté envers le joueur (pas assez fidèle : il fait comme un peureux).
        public enum ProfilEmploye { Peureux, Prudent, Dur }

        public static ProfilEmploye ProfilDe(EmployeBoutique e)
        {
            if (e == null || !e.pnj) return ProfilEmploye.Peureux;
            var c = CaracterePnj.De(e.pnj);
            if (e.loyaute < (R ? R.loyautePourRisquerSaVie : 60f) || c.peur >= (R ? R.peurPeureux : 65)) return ProfilEmploye.Peureux;
            if (c.temperament >= (R ? R.temperamentDur : 60) && c.peur <= (R ? R.peurMaxDur : 40)) return ProfilEmploye.Dur;
            return ProfilEmploye.Prudent;
        }

        // Pourquoi ce profil (le journal, l'essai).
        public static string RaisonProfil(EmployeBoutique e)
        {
            if (e == null || !e.pnj) return "?";
            var c = CaracterePnj.De(e.pnj);
            bool infidele = e.loyaute < (R ? R.loyautePourRisquerSaVie : 60f);
            return $"peur {c.peur}, tempérament {c.temperament}, loyauté {e.loyaute:0}{(infidele ? " (pas assez fidèle)" : "")}";
        }

        public void Armer(EmployeBoutique e)
        {
            if (!PeutArmer(e)) { SonsInterface.Sons.commun.refus.Jouer(); return; }
            Argent.Depenser(PrixArmer);
            e.arme = true;
            PlaytestTracker.NoterAchat($"Arme : {e.nom}", 1, PrixArmer);
            MenuBoucher.JouerSonVente();
            Noter($"{e.nom} est armé ({PrixArmer} $)");
        }

        // DONNER UNE DE SES ARMES (2026-11-30, Benjamin : « je ne suis pas fan de payer pour armer l'employé ; une case où on peut ajouter
        // une arme ; évidemment, ce que le joueur possède ; quand le seuil de loyauté est atteint » ; le vrai système des armes viendra) : au
        // PC de la boutique, la case « Arme » de l'employé ; le joueur choisit une arme de son inventaire, elle quitte son inventaire et va à
        // l'employé ; il peut la reprendre (elle revient dans une case libre).
        public bool PeutRecevoirArme(EmployeBoutique e) => e != null && !e.arme && AssezLoyal(e);

        // Les armes que le joueur a dans son inventaire.
        public static List<Pistolet> ArmesDuJoueur(Mains mains)
        {
            var liste = new List<Pistolet>();
            if (mains && mains.Inventaire) foreach (var o in mains.Inventaire.Cases) if (o is Pistolet p && p) liste.Add(p);
            return liste;
        }

        public bool DonnerArme(EmployeBoutique e, Pistolet arme, Mains mains)
        {
            if (!PeutRecevoirArme(e) || !arme || !mains || !mains.Inventaire) { SonsInterface.Sons.commun.refus.Jouer(); return false; }
            var inventaire = mains.Inventaire;
            if (ReferenceEquals(inventaire.EnMain, arme)) arme.Ranger();
            inventaire.Retirer(arme);
            Destroy(arme.gameObject);
            e.arme = true;
            SonsInterface.Sons.commun.clic.Jouer();
            Noter($"le joueur donne son arme à {e.nom}");
            return true;
        }

        public bool ReprendreArme(EmployeBoutique e, Mains mains)
        {
            if (e == null || !e.arme || !mains || !mains.Inventaire || !mains.Inventaire.APlace) { SonsInterface.Sons.commun.refus.Jouer(); return false; }
            var arme = mains.Inventaire.NouveauPistolet();
            if (!arme || !mains.Inventaire.Ajouter(arme)) { if (arme) Destroy(arme.gameObject); SonsInterface.Sons.commun.refus.Jouer(); return false; }
            e.arme = false;
            if (e.pnj) ArmePnj.Sur(e.pnj)?.Ranger();
            SonsInterface.Sons.commun.clic.Jouer();
            Noter($"le joueur reprend l'arme de {e.nom}");
            return true;
        }

        public bool PeutRenvoyer(EmployeBoutique e) => e != null && !e.enRoute && Argent.Solde >= e.Du;

        public void Renvoyer(EmployeBoutique e)
        {
            if (!PeutRenvoyer(e)) { SonsInterface.Sons.commun.refus.Jouer(); return; }
            if (e.Du > 0) PayerSalaire(e);
            equipe.Remove(e);
            if (e.pnj == commercant) commercant = null;
            Noter($"{e.nom} est renvoyé : il s'en va");
            StartCoroutine(PartirAPied(e.pnj, PointArrivee()));
        }

        // Un candidat qui travaille déjà (ici ou dans une autre boutique) ne se présente pas deux fois.
        public static bool DejaEmploye(CandidatCommerce c)
        {
            foreach (var commerce in Tous)
                if (commerce) foreach (var e in commerce.Equipe) if (e.recrute && e.nom == c.nom) return true;
            return false;
        }

        public bool PeutEmbaucher(CandidatCommerce c) => Achete && !AAmenager && !EquipeComplete && c != null && c.prefab && !DejaEmploye(c);

        // Le candidat choisi arrive à pied du bout de la rue jusqu'à son poste ; il rapporte quand il y est.
        public void Embaucher(CandidatCommerce c)
        {
            if (!PeutEmbaucher(c)) { SonsInterface.Sons.commun.refus.Jouer(); return; }
            var poste = PostePosition(Equipe.Count, out var face);
            var depart = PointArrivee();
            var pnj = Instantiate(c.prefab, depart, Quaternion.LookRotation(Vector3.ProjectOnPlane(poste - depart, Vector3.up)));
            pnj.name = c.nom;
            var e = new EmployeBoutique { pnj = pnj.transform, nom = c.nom, recrute = true, salaire = c.salaire, qualite = c.qualite, loyaute = c.loyaute, enRoute = true };
            equipe.Add(e);
            Noter($"{c.nom} embauché ({c.salaire} $ par semaine, qualité {c.qualite:0.00}) : il arrive ({equipe.Count} / {employesMax})");
            StartCoroutine(VenirAuPoste(e, poste, face));
        }

        IEnumerator VenirAuPoste(EmployeBoutique e, Vector3 poste, Vector3 face)
        {
            yield return null;
            var corps = e.pnj ? CorpsPnj.De(e.pnj) : null;
            if (corps) corps.AllerA(poste, face);
            for (float limite = Time.time + 90f; e.pnj && corps && !corps.Arrive && Time.time < limite;) yield return new WaitForSeconds(0.25f);
            if (e.pnj && corps && !corps.Arrive) corps.Teleporter(poste, face);   // coincé en route : posé à son poste
            e.enRoute = false;
            if (e.pnj) Noter($"{e.nom} est à son poste");
        }

        IEnumerator PartirAPied(Transform pnj, Vector3 but)
        {
            if (!pnj) yield break;
            var corps = CorpsPnj.De(pnj);
            if (corps) corps.AllerA(but);
            for (float limite = Time.time + 60f; pnj && pnj.gameObject.activeInHierarchy && Time.time < limite;)
            {
                if ((!corps || corps.Arrive) && !VuParLeJoueur(pnj.position)) break;
                yield return new WaitForSeconds(0.25f);
            }
            while (pnj && pnj.gameObject.activeInHierarchy && VuParLeJoueur(pnj.position)) yield return new WaitForSeconds(0.25f);
            if (pnj) Destroy(pnj.gameObject);
        }

        // L'essai : une semaine d'un coup (la recette dans la caisse, les salaires dus).
        public void EssaiSemaine()
        {
            if (!Achete) return;
            if (caisse && caisse.Ouverte) caisse.AjouterSemaine();
            foreach (var e in Equipe) if (e.AuPoste) e.du += e.salaire;
        }

        Vector3 PointArrivee() => arriveeCandidat ? arriveeCandidat.position : transform.position - transform.forward * 2.4f - transform.right * 28f;

        // La place du n-ième employé : le poste du commerçant, les suivants 1,3 m à côté.
        Vector3 PostePosition(int rang, out Vector3 face)
        {
            face = -transform.forward;
            Vector3 p;
            if (posteCommercant) { face = posteCommercant.forward; p = posteCommercant.position; }
            else if (caisse) p = caisse.transform.position + transform.forward * 0.9f - Vector3.up * (caisse.transform.position.y - transform.position.y - 0.12f);
            else p = transform.position + transform.forward * 6f;
            // une place libre : la n-ième, en évitant celle du commerçant d'origine s'il est encore là
            return p + transform.right * 1.3f * rang;
        }

        // ───── Sauvegarde (Sauvegarde.Partie.commerces : son équipe) ─────

        [System.Serializable]
        public class EmployeSauve
        {
            public string nom;
            public bool recrute;
            public int salaire;
            public float du, qualite;
            public bool arme;
            public float loyaute = -1f;   // -1 : ancienne sauvegarde (celle de départ)
        }

        public List<EmployeSauve> SauverEquipe()
        {
            var liste = new List<EmployeSauve>();
            foreach (var e in Equipe) liste.Add(new EmployeSauve { nom = e.nom, recrute = e.recrute, salaire = e.salaire, du = e.du, qualite = e.qualite, arme = e.arme, loyaute = e.loyaute });
            return liste;
        }

        // Rechargée : le commerçant d'origine reste s'il est dans la liste (sinon il était parti) ; les candidats embauchés reviennent à leur poste.
        public void RestaurerEquipe(List<EmployeSauve> sauvee)
        {
            if (sauvee == null) return;
            PreparerEquipe();
            var origine = equipe.Find(e => !e.recrute);
            var sauveOrigine = sauvee.Find(s => !s.recrute);
            foreach (var e in equipe) if (e.recrute && e.pnj) Destroy(e.pnj.gameObject);
            equipe.Clear();
            if (origine != null)
            {
                if (sauveOrigine != null)
                {
                    origine.salaire = sauveOrigine.salaire;
                    origine.du = sauveOrigine.du;
                    origine.arme = sauveOrigine.arme;
                    if (sauveOrigine.loyaute >= 0f) origine.loyaute = sauveOrigine.loyaute;
                    equipe.Add(origine);
                }
                else if (origine.pnj)
                {
                    origine.pnj.gameObject.SetActive(false);
                    commercant = null;
                }
            }
            foreach (var s in sauvee)
            {
                if (!s.recrute) continue;
                var c = R ? R.TrouverCandidat(s.nom) : null;
                if (c == null || !c.prefab) continue;
                var poste = PostePosition(equipe.Count, out var face);
                var pnj = Instantiate(c.prefab, poste, Quaternion.LookRotation(face));
                pnj.name = c.nom;
                equipe.Add(new EmployeBoutique { pnj = pnj.transform, nom = c.nom, recrute = true, salaire = s.salaire, qualite = s.qualite > 0f ? s.qualite : c.qualite, du = s.du, arme = s.arme, loyaute = s.loyaute >= 0f ? s.loyaute : c.loyaute });
            }
        }
    }
}
