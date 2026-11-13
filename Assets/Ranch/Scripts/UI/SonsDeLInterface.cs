using UnityEngine;

namespace Ranch
{
    // Les sons de l'interface, rangés par catégories : ReglagesRanch > Son > Sons Interface (Benjamin, 2026-11-05). Une catégorie = un groupe repliable dans l'inspecteur. Une catégorie
    // de plus (magasins, vêtements...) : une classe ici et son champ, au moment de la brancher. Docs/UI.md.
    [System.Serializable]
    public class SonsDeLInterface
    {
        [System.Serializable]
        public class Commun
        {
            [Tooltip("La souris arrive sur un bouton ou une carte.")]
            public SonInterface survol = new SonInterface();
            [Tooltip("Un clic sur un bouton.")]
            public SonInterface clic = new SonInterface();
            [Tooltip("Un clic qui change d'onglet (Compétition, Particulier...). Vide : le son du clic.")]
            public SonInterface onglet = new SonInterface();
            [Tooltip("Un clic refusé : compétence déjà maîtrisée, séance impossible, onglet pas encore ouvert.")]
            public SonInterface refus = new SonInterface();
        }

        [System.Serializable]
        public class Pancartes
        {
            [Tooltip("On prend une pancarte.")]
            public SonInterface prise = new SonInterface();
            [Tooltip("On raccroche une pancarte.")]
            public SonInterface raccrochage = new SonInterface();
        }

        [System.Serializable]
        public class Commerces
        {
            [Tooltip("Une vente conclue (la transaction). Vide : un petit « cling » de pièces fabriqué par le jeu.")]
            public SonInterface vente = new SonInterface();
        }

        public void Precharger()
        {
            foreach (var son in new[] { commun.survol, commun.clic, commun.onglet, commun.refus, pancartes.prise, pancartes.raccrochage, commerces.vente })
                son.Precharger();
        }

        [Tooltip("Les sons de tous les menus.")]
        public Commun commun = new Commun();
        [Tooltip("Toutes les pancartes.")]
        public Pancartes pancartes = new Pancartes();
        [Tooltip("Les commerces (vente au boucher…).")]
        public Commerces commerces = new Commerces();
    }
}
