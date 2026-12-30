using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // L'ABATTOIR DE LA CARTE PRINCIPALE (2026-12-29, Benjamin : « ajoute l'abattoir comme on avait fait dans les tests […] qu'on peut reculer et tout », « mets
    // juste l'abattoir ») : le même quai, le même enclos, le même employé, mais aucun commerçant derrière. C'est donc l'abattoir qui paye :
    //  - il prend ce que prend son `acheteur` (Abattoir : 350 kg au moins, un veau à prix fixe), aux prix déjà réglés ; les trop légères restent au joueur ;
    //  - tout est entré : l'employé vient dire combien il y en a et ce que ça fait, et l'argent tombe ; puis il les fait entrer dans le bâtiment ;
    //  - une mission de bêtes prise chez l'abattoir se remplit toute seule (CommandesBetes) ;
    //  - le joueur part avant d'être payé : elles attendent dans l'enclos, encore à lui (donc sauvées), et l'employé le paye à son retour.
    // Il n'y a ni camion ni livreurs : ils ne servaient qu'aux commerçants.
    public partial class AbattoirCentral
    {
        [Header("Sans commerçant (la carte principale)")]
        [Tooltip("Ce qu'il prend, ses prix et ses missions. Ne sert que s'il n'a aucun client : l'abattoir paye alors lui-même.")]
        [SerializeField] Abattoir acheteur;

        bool Direct => acheteur && clients.Length == 0;

        // Cette bête a sa place dans cet enclos (un enclos qui n'est pas à un abattoir : toujours).
        public static bool LaPrend(EnclosVente e, Bovin b)
        {
            var a = De(e);
            return !a || b.Pour || (a.Direct && a.acheteur.RefusPour(b) == null);
        }

        readonly List<Bovin> aPayer = new List<Bovin>();                   // comptées à la barrière, pas encore payées
        readonly List<List<Bovin>> payees = new List<List<Bovin>>();       // à faire entrer dans le bâtiment

        HashSet<Bovin> RefuserLesLegeres(List<Bovin> betes)
        {
            var refusees = new HashSet<Bovin>();
            foreach (var b in betes)
                if (acheteur.RefusPour(b) != null) { refusees.Add(b); Refuser(b); }
            return refusees;
        }

        void Refuser(Bovin b)
        {
            if (aDire == NegociationCommercant.Refus.Aucun) aRefuser.Clear();
            aRefuser[b] = aDire = NegociationCommercant.Refus.Legere;
            Dire($"{b.Nom}, {b.Poids:0} kg : {(b.Race ? acheteur.RefusPour(b) : "trop légère")}");
        }

        // Elle vient de passer la barrière. Vrai : c'est une de plus.
        bool CompterDirect(Bovin b)
        {
            if (acheteur.RefusPour(b) != null || !comptees.Add(b)) return false;
            if (!aPayer.Contains(b)) aPayer.Add(b);
            return true;
        }

        bool ToujoursLa(Bovin b) => b && b.AuJoueur && !b.AvecLeJoueur && (b.VaDansEnclos == enclos || enclos.Contient(b.transform.position));

        // Le prix de chacune : celui de la mission tant qu'il lui en manque, sinon celui de l'abattoir.
        List<(Bovin bete, int prix, Boucher.Palier palier)> Chiffrer(out int total)
        {
            var mission = CommandesBetes.PalierPour(acheteur);
            int reste = mission != null ? mission.LaCommande.Reste : 0;
            var liste = new List<(Bovin, int, Boucher.Palier)>();
            total = 0;
            foreach (var b in aPayer)
            {
                bool pourElle = reste > 0 && mission.Atteint(b);
                // (elle n'allait qu'à la mission, et la mission a son compte)
                if (!pourElle && acheteur.Refus(b) != null) { Refuser(b); continue; }
                if (pourElle) reste--;
                int prix = pourElle ? mission.Prix : acheteur.Prix(b);
                total += prix;
                liste.Add((b, prix, pourElle ? mission : null));
            }
            return liste;
        }

        // Il vient dire le compte et le prix, puis il paye.
        IEnumerator PayerDirect()
        {
            aPayer.RemoveAll(b => !ToujoursLa(b));
            var vendues = Chiffrer(out int total);
            aPayer.RemoveAll(b => !vendues.Exists(v => v.bete == b));
            aParle = true;
            if (vendues.Count == 0) yield break;
            DernierBilan = vendues.Count > 1 ? string.Format(Langue.T("J'ai {0} bêtes. Ça te fait {1} $."), vendues.Count, total)
                : string.Format(Langue.T("J'ai une bête. Ça te fait {0} $."), total);
            Dire($"bilan : {DernierBilan}");
            yield return AllerParler(NoeudBilan);
            if (!aParle) yield break;
            var betes = new List<Bovin>();
            foreach (var (bete, prix, palier) in vendues)
            {
                aPayer.Remove(bete);
                if (!ToujoursLa(bete)) continue;
                acheteur.Vendre(bete, prix, palier, true);
                Dire($"{bete.Nom}, {bete.Poids:0} kg : payée {prix} $");
                if (arriere) { bete.VendreA(arriere); betes.Add(bete); }
                else Destroy(bete.gameObject);
            }
            if (betes.Count > 0) payees.Add(betes);
        }

        IEnumerator RentrerDirect(List<Bovin> betes)
        {
            recoit = true;
            if (quai) quai.Refermer();
            yield return arriere.Emmener(receptionniste, "l'employé de l'abattoir", betes);
            yield return MainPnj.Aller(receptionniste, faceReception, posteReception);
            recoit = false;
        }

        string AvertissementDirect() => AvertissementDeRace() ?? (aRefuser.Count > 1
            ? string.Format(Langue.T("{0} bêtes sont trop légères, tu les gardes. Reviens quand elles feront {1} kg."), aRefuser.Count, acheteur.PoidsMin.ToString("0"))
            : string.Format(Langue.T("Une bête est trop légère, tu la gardes. Reviens quand elle fera {0} kg."), acheteur.PoidsMin.ToString("0")));

        // Des bêtes de race (Docs/Croisement.md) : trop jeunes ou malades, jamais trop légères. Null : aucune n'en est.
        string AvertissementDeRace()
        {
            int jeunes = 0, malades = 0;
            foreach (var b in aRefuser.Keys)
                if (b && b.Race) { if (!b.EstAdulte) jeunes++; else malades++; }
            if (jeunes + malades == 0) return null;
            string s = jeunes == 0 ? null : Langue.T(jeunes > 1 ? "Je ne prends pas les veaux, tu les gardes." : "Je ne prends pas les veaux, tu le gardes.");
            string m = malades == 0 ? null : Langue.T(malades > 1 ? "Des bêtes ne sont pas en bonne santé, tu les gardes." : "Une bête n'est pas en bonne santé, tu la gardes.");
            return s == null ? m : m == null ? s : s + " " + m;
        }
    }
}
