using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Une action proposée par la roue (RoueActions) : son nom, son image, et si le joueur peut la faire (sinon elle est grisée, avec la raison).
    public class ActionRoue
    {
        public string nom;
        public Sprite icone;
        public bool possible = true;
        public string raison;
        public Action agir;
        // Une action d'état : survolée, la roue montre ces jauges à côté d'elle, sous ce titre ; relâcher dessus ne fait rien (pas d'« agir »).
        public string titre;
        public List<JaugeRoue> jauges;
    }

    // Une jauge (0-100) montrée par un anneau qui se remplit autour de son image : le panneau d'état de la roue, et les jauges du cheval monté (JaugesMonture).
    // Rouge au plus bas (≤ 20), orange sous le seuil. Le nom ne s'affiche pas (l'image suffit) : il nomme les objets d'interface.
    public class JaugeRoue
    {
        public string nom;
        public Sprite icone;
        public Func<float> valeur;
        public float seuil;
    }

    // Ce qu'on vise et qui propose plusieurs actions : un appui court sur [E] fait l'action habituelle (IInteractif), un appui long ouvre la roue
    // de ces actions. Voir Interaction et RoueActions.
    public interface IActionsRoue
    {
        List<ActionRoue> ActionsRoue(Mains mains);
    }
}
