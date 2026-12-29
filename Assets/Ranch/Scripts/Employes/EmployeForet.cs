using System;
using System.Collections;
using UnityEngine;

namespace Ranch
{
    // UN HOMME DU RANCH QUI COUPE OU QUI CONSTRUIT (essai du ranch dans la forêt, 2026-12-29, Docs/RanchForet.md).
    //  - ENVOYÉ DEPUIS LE PC à un travail (TravailRanch) : il y va, prend une place, donne ses coups, en prend une autre, jusqu'à la fin.
    //  - UN HOMME QUI CONSTRUIT NE COUPE PAS : envoyé à un chantier, il laisse sa forêt ; le chantier fini, il y retourne tout seul.
    //  - IL MANGE D'ABORD : chaque jour, au garde-manger. Rien à manger : il ne travaille pas ce jour-là, tant qu'il n'y a pas d'œufs. Ici il n'est pas payé.
    //  - ON VOIT CE QUI LUI MANQUE (2026-12-29, Benjamin : « j'ai aucun feedback, par exemple, quand mes employés, ils ont faim ») : une assiette au-dessus de sa tête, il
    //    attend devant le garde-manger, et il écrit au téléphone (un message par jour pour tout le ranch) ; trois points quand il n'a rien à faire.
    // Hors de la scène d'essai (ForetRanch.Actuelle null), rien de tout cela n'existe.
    public partial class Employe
    {
        TravailRanch travail, travailAvant;
        public TravailRanch Travail => travail;
        int jourRepas = -1;
        public bool AMange => jourRepas == Jour;

        bool VaTravailler => travail && !travail.Fini && travail.Pret;
        public bool TientSonOutil => VaTravailler && EnService && (DuVoisin ? !tire : Recrute && AMange && !AttendSaPaie && !EnLivraison);
        // (« Le ranch qui grandit » : ses hommes se paient ET mangent)
        public bool AttendSaPaie => ForetRanch.Actuelle && ForetRanch.Actuelle.Reglages.hommesPayes && Recrute && !PayeAujourdhui;

        public void EnvoyerAuTravail(TravailRanch t)
        {
            if (travail == t) return;
            travailAvant = t is Chantier && travail is MorceauForet ? travail : null;
            if (travail) travail.Quitter(this);
            travail = t;
            Evenement?.Invoke(this, t ? $"envoyé : {t.Nom}" : "retiré de son travail");
        }

        // Son travail est fini (par lui ou par un autre) : il retourne à sa forêt, ou il est libre.
        void SuivreSonTravail()
        {
            if (travail is null || (travail && !travail.Fini)) return;
            travail = travailAvant && !travailAvant.Fini ? travailAvant : null;
            travailAvant = null;
        }

        // En deux mots, pour le PC.
        public string EtatAuRanch => EnLivraison ? "En livraison" : !EnService ? "Journée finie" : AttendSaPaie ? "Attend sa paie" : !AMange ? "N'a pas mangé"
            : VaTravailler && travail is Chantier ? $"Construit {travail.Nom}" : VaTravailler && travail is ChampDeFoin ? $"Fauche {travail.Nom}" : VaTravailler ? $"Coupe {travail.Nom}" : taches.Exists(t => t.Complete) ? "À sa tâche" : "Libre";

        bool DoitManger => ForetRanch.Actuelle && Recrute && !EnLivraison && EnService && !AMange && !AttendSaPaie && ForetRanch.Actuelle.GardeManger.PeutNourrirUnHomme;

        // ───── Ce qui lui manque, au-dessus de sa tête ─────

        // Il a faim, et il n'y a pas assez d'œufs pour lui.
        public bool RienAManger => ForetRanch.Actuelle && Recrute && !EnLivraison && EnService && !AMange && !AttendSaPaie && !ForetRanch.Actuelle.GardeManger.PeutNourrirUnHomme;
        bool SansRienAFaire => ForetRanch.Actuelle && Recrute && !EnLivraison && EnService && AMange && !AttendSaPaie && !(travail && !travail.Fini) && !taches.Exists(t => t.Complete);

        IconeAppel iconeBesoin;
        bool iconeFaim;
        float faimDepuis = -1f, libreDepuis = -1f;

        void MontrerSonBesoin()
        {
            if (!ForetRanch.Actuelle) return;
            bool faim = Depuis(RienAManger, ref faimDepuis, ForetRanch.Actuelle.Reglages.delaiSigneFaim);
            bool libre = Depuis(SansRienAFaire, ref libreDepuis, ForetRanch.Actuelle.Reglages.delaiSigneLibre);
            if (iconeBesoin && (iconeFaim ? !faim : !libre)) { Destroy(iconeBesoin.gameObject); iconeBesoin = null; }
            if (iconeBesoin || !(faim || libre)) return;
            iconeFaim = faim;
            iconeBesoin = faim ? IconeAppel.Montrer(transform, IconesDessinees.Assiette(), KitPC.Orange)
                : IconeAppel.Montrer(transform, IconesBoucher.Points(), KitPC.Brun, calme: true);
            if (faim) MessagesFaim.Envoyer(this, Jour);
        }

        // Vrai depuis « delai » secondes ? (pas de signe qui clignote le temps d'aller manger)
        static bool Depuis(bool vrai, ref float debut, float delai)
        {
            if (!vrai) { debut = -1f; return false; }
            if (debut < 0f) debut = Time.time;
            return Time.time - debut >= delai;
        }

        // Pour une étape de l'essai : il a déjà mangé aujourd'hui.
        public void DejaMange() => jourRepas = Jour;
        public void DejaPaye() => jourPaye = Jour;

        IEnumerator Manger()
        {
            var foret = ForetRanch.Actuelle;
            var garde = foret.GardeManger;
            Activite = "va manger";
            yield return Rejoindre(garde.Devant(foret.Rang(this)), null, () => !DoitManger);
            if (!DoitManger) yield break;
            Regarder(garde.transform.position);
            yield return Attendre(0.6f, () => !DoitManger);
            if (!DoitManger || !garde.Prendre(foret.Reglages.oeufsParRepas)) yield break;
            jourRepas = Jour;
            foret.Noter($"{nom} a mangé ({foret.Reglages.oeufsParRepas} œufs, reste {garde.Oeufs})");
            Activite = "mange";
            yield return Attendre(2.5f, () => false);
        }

        IEnumerator Travailler()
        {
            var t = travail;
            Func<bool> arreter = () => !t || t.Fini || travail != t || Empeche();
            // ce qu'il portait pour une autre tâche retourne d'abord à sa place
            if (panier) { yield return RangerPanier(); yield break; }
            if (Seau && OuRanger()) { yield return RangerSeau(); yield break; }
            var outil = OutilEnMain.De(this);
            if (!t.Place(this, out var pied, out var vise))
            {
                Activite = "attend une place";
                yield return Attendre(0.7f, arreter);
                yield break;
            }
            EnTrainDe = t;
            Activite = $"va à son travail ({t.Nom})";
            yield return Rejoindre(pied, null, arreter);
            if (!arreter())
            {
                Regarder(vise);
                yield return Attendre(0.4f, arreter);
                Activite = t.CeQuIlFait;
                while (!arreter() && !t.PlaceFinie(this))
                    yield return outil.Coup(ForetRanch.Actuelle.Reglages.dureeCoup, () => { if (t && travail == t) t.Coup(this); }, arreter);
            }
            if (t && (travail != t || t.PlaceFinie(this) || t.Fini)) t.Quitter(this);
            EnTrainDe = null;
        }
    }
}
