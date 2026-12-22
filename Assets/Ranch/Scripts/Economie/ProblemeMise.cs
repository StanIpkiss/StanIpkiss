using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // METTRE SON ARGENT SUR LA TABLE (2026-12-22, Benjamin : « je mets mon argent sur la table » ; Docs/NegociationBoucherie.md) : la première approche
    // d'un commerçant tenu par les Hill. Le joueur choisit combien de bêtes il promet, et mise de l'argent dessus.
    //  - Ça ne se passe pas dans le dialogue (Benjamin : « le dialogue, c'est pas du tout agréable ») : la caméra se met devant le comptoir, John MONTRE son
    //    argent dans sa main et on choisit la somme (MenuMise).
    //  - Il pose ses liasses À LA MAIN sur le comptoir (MiseSurComptoir) ; le commerçant les ramasse et les empoche.
    //  - C'est une VRAIE VENTE (comme ProblemeNombreImpose) : même abattoir, même objectif, bêtes payées au prix normal.
    //  - Réussi : il remet les liasses sur le comptoir, le joueur les reprend ; il négocie, et plus la promesse était grosse, plus il lui fait confiance dès le départ.
    //  - Raté : rien n'est payé, les bêtes restent au joueur ; le commerçant garde les liasses (il le dit à leur conversation suivante). « On perd juste
    //    les sous et après on peut refaire » : dès le lendemain. La fidélité ne bouge pas.
    // Sa conversation est à part (Ranch > Dialogues, Systèmes, « La mise ») : elle remplace la sienne tant que ce n'est pas réglé.
    // Sauvé (2026-12-22) : où en est l'argent, la somme choisie, le jour où elle a été perdue.
    public class ProblemeMise : ProblemeCommercant
    {
        [System.Serializable]
        public struct Promesse
        {
            [Tooltip("Les bêtes promises.")]
            [Min(1)] public int betes;
            [Tooltip("L'argent posé sur le comptoir ($).")]
            [Min(0)] public int mise;
            [Tooltip("Ce qu'il pense du joueur si c'est réussi : 0 il s'en fiche (mais il négocie), 1 il te teste, 2 client.")]
            [Range(0, 3)] public int niveau;
            [Tooltip("Ce qu'il dit quand le joueur lui montre cette somme.")]
            public string reaction;
        }

        [Tooltip("Les trois promesses, de la plus petite à la plus grosse (l'écran en montre trois).")]
        [SerializeField] Promesse[] promesses =
        {
            new Promesse { betes = 2, mise = 500, niveau = 0, reaction = "C'est prudent. Mais c'est un début." },
            new Promesse { betes = 4, mise = 1000, niveau = 1, reaction = "Là, on commence à parler." },
            new Promesse { betes = 6, mise = 1500, niveau = 2, reaction = "Tout ça ? Les Hill n'ont jamais rien posé sur mon comptoir." },
        };
        [Tooltip("Où les liasses se posent, sur son comptoir.")]
        [SerializeField] Transform place;

        public const string Noeud = "MiseSurLaTable";

        // Où en est l'argent.
        public enum Argents { Aucun, EnJeu, Gagne, Perdu }
        public Argents Ou { get; private set; }

        int choisie, jourPerdu = -1;
        MiseSurComptoir liasses;

        public Promesse Celle(int i) => promesses.Length > 0 ? promesses[Mathf.Clamp(i, 0, promesses.Length - 1)] : default;
        public int Mise => Celle(choisie).mise;
        public int Combien => promesses.Length;
        public Vector3 Comptoir => place ? place.position : transform.position + transform.forward * 0.9f + Vector3.up * 1.1f;
        // Il est derrière son comptoir (sinon : ailleurs dans sa boutique, on fait ça debout, de la main à la main).
        public bool AuComptoir => Vector3.ProjectOnPlane(Comptoir - transform.position, Vector3.up).magnitude < MiseSurComptoir.BrasDuCommercant;

        public override bool Fait => false;   // (réglé par la vente elle-même)
        public override int Demande => Celle(choisie).betes;
        protected override string TexteObjectif => "";
        protected override Vector3 LieuObjectif => transform.position;
        protected override void Conclure() { }

        // Pour son dialogue.
        public string EtatMise => Regle ? "regle" : Commercant.ALivrer != null ? (Commercant.CompteBon ? "livre" : "attend") : Ou == Argents.Perdu ? "perdue" : Temps.JourActuel <= jourPerdu ? "demain" : "inconnu";
        public bool PeutMiser(int i) => EtatMise == "inconnu" && Argent.Solde >= Celle(i).mise;

        // Le joueur sort son argent (MenuMise) : rien n'est encore misé.
        public MiseSurComptoir Montrer(Mains mains)
        {
            if (liasses) Destroy(liasses.gameObject);
            return liasses = MiseSurComptoir.Creer(this, Comptoir, place ? place.rotation : transform.rotation, mains);
        }

        // Il pose cette somme : l'argent quitte sa poche, les bêtes sont promises. Faux : il n'a pas de quoi.
        public bool Miser(int i)
        {
            if (!liasses || !PeutMiser(i) || !Argent.Depenser(Celle(i).mise)) return false;
            choisie = Mathf.Clamp(i, 0, promesses.Length - 1);
            Accepter();
            liasses.Poser(transform);
            return true;
        }

        protected override void ALAcceptation()
        {
            Ou = Argents.EnJeu;
            Commercant.Promettre(Demande, Commercant.PrixHabituel, Mise);
            NegociationCommercant.Noter($"MISE : {Mise} $ chez {Commercant.Nom} ({(AuComptoir ? "au comptoir" : "debout, de la main à la main")}) pour {Demande} bêtes (il reste {Argent.Solde} $ au joueur)");
        }

        void OnEnable()
        {
            NegociationCommercant.VenteLivree += Livree;
            NegociationCommercant.VenteEnRetard += Loupee;
        }

        void OnDisable()
        {
            NegociationCommercant.VenteLivree -= Livree;
            NegociationCommercant.VenteEnRetard -= Loupee;
        }

        void Livree(NegociationCommercant c)
        {
            if (c != Commercant || Ou != Argents.EnJeu || Regle) return;
            Commercant.Atteindre(Celle(choisie).niveau, "promesse tenue");
            ReglerParLaVente();
            Gagner();
        }

        void Loupee(NegociationCommercant c)
        {
            if (c != Commercant || Ou != Argents.EnJeu || Regle) return;
            Ou = Argents.Perdu;
            jourPerdu = Temps.JourActuel;
            Reprendre();
            NegociationCommercant.Noter($"MISE PERDUE : {Mise} $ ; {Commercant.Nom} les garde");
        }

        // Les liasses sont de nouveau au joueur : le commerçant les remet sur le comptoir, il les y reprend lui-même.
        void Gagner()
        {
            Ou = Argents.Gagne;
            if (liasses) liasses.RendreAuJoueur();
            NegociationCommercant.Noter($"MISE GAGNÉE : {Mise} $ rendus sur le comptoir");
        }

        public void Reprise()
        {
            Ou = Argents.Aucun;
            Argent.Rembourser(Mise);
            MenuBoucher.JouerSonVente();
            NegociationCommercant.Noter($"mise reprise : {Mise} $ (le joueur a {Argent.Solde} $)");
        }

        // Raté : il garde l'argent, c'est dit (dialogue).
        public void Garder()
        {
            if (Ou != Argents.Perdu) return;
            Ou = Argents.Aucun;
            if (liasses) Destroy(liasses.gameObject);   // (elles étaient dans sa poche)
            NegociationCommercant.Noter($"{Commercant.Nom} garde la mise : {Mise} $");
        }

        // ───── La sauvegarde ─────

        [System.Serializable]
        class Reste { public Argents ou; public int choisie, jourPerdu; }

        public override string SauverLeReste() => JsonUtility.ToJson(new Reste { ou = Ou, choisie = choisie, jourPerdu = jourPerdu });

        protected override void RelireLeReste(string reste)
        {
            var r = JsonUtility.FromJson<Reste>(reste);
            if (liasses) Destroy(liasses.gameObject);
            liasses = null;
            Ou = r.ou;
            choisie = Mathf.Clamp(r.choisie, 0, Mathf.Max(0, promesses.Length - 1));
            jourPerdu = r.jourPerdu;
            if (Ou == Argents.Aucun) return;
            // l'argent est chez lui : les liasses reviennent dans sa poche ; gagné mais pas encore repris : il les remet sur le comptoir
            var mains = Joueur.Actuel ? Joueur.Actuel.GetComponentInChildren<Mains>() : null;
            if (!mains) return;
            Montrer(mains).EssaiDansSaPoche(transform, Mise);
            if (Ou == Argents.Gagne) liasses.RendreAuJoueur();
        }

        DialoguePnj dialogue;

        void Update()
        {
            // (essai : son problème réglé d'un coup par la fenêtre, l'argent est rendu)
            if (Regle && Ou == Argents.EnJeu && Commercant.ALivrer == null) Gagner();
            if (!dialogue)
            {
                var vendeur = GetComponentInChildren<VendeurMenu>();
                dialogue = vendeur ? vendeur.SonDialogue : null;
                if (!dialogue) return;
            }
            string voulu = Regle ? null : Noeud;
            // (un autre a pu imposer le sien : on ne retire que le nôtre)
            if (voulu != null ? string.IsNullOrEmpty(dialogue.NoeudImpose) : dialogue.NoeudImpose == Noeud) dialogue.NoeudImpose = voulu;
        }

        void OnDestroy()
        {
            if (liasses) Destroy(liasses.gameObject);
        }

        // ───── L'essai, étape par étape (EssaiNegociation.EssaiMise) ─────

        public void EssaiRemettre()
        {
            if (liasses) Destroy(liasses.gameObject);
            liasses = null;
            Ou = Argents.Aucun;
            jourPerdu = -1;
            choisie = 0;
            EssaiOublier();
        }

        // La mise est faite, il a l'argent.
        public void EssaiMiser(int i, Mains mains)
        {
            choisie = Mathf.Clamp(i, 0, promesses.Length - 1);
            Argent.Depenser(Mise);
            Montrer(mains).EssaiDansSaPoche(transform, Mise);
            Accepter();
        }

        // La mise a été perdue, et il l'a déjà dit : aujourd'hui, ou hier.
        public void EssaiPerdue(int i, bool aujourdhui)
        {
            Argent.Depenser(Celle(i).mise);
            jourPerdu = aujourdhui ? Temps.JourActuel : Temps.JourActuel - 1;
        }

        // La promesse a été tenue, la mise est reprise.
        public void EssaiTenue(int i)
        {
            Commercant.Atteindre(Celle(i).niveau, "essai : promesse tenue");
            ReglerParLaVente();
        }

        // En clair, pour la fenêtre d'essai.
        public string EnClair => Ou switch
        {
            Argents.EnJeu => $"{Negociation.Dollars(Mise)} dans la poche de {Commercant.Nom} pour {Demande} bêtes",
            Argents.Gagne => $"gagnée : reprends tes {Negociation.Dollars(Mise)} sur le comptoir ([E] sur les liasses)",
            Argents.Perdu => $"perdue : parle à {Commercant.Nom}, il garde tes {Negociation.Dollars(Mise)}",
            _ => Regle ? "terminée : il négocie" : EtatMise == "demain" ? "perdue : tu peux remiser demain" : $"rien de posé : parle à {Commercant.Nom}",
        };
}
}
