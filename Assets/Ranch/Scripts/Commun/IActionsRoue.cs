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
    }

    // Ce qu'on vise et qui propose plusieurs actions : un appui court sur [E] fait l'action habituelle (IInteractif), un appui long ouvre la roue
    // de ces actions. Voir Interaction et RoueActions.
    public interface IActionsRoue
    {
        List<ActionRoue> ActionsRoue(Mains mains);
    }
}
