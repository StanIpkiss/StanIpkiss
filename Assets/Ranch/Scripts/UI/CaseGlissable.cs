using UnityEngine;
using UnityEngine.EventSystems;

namespace Ranch
{
    // Une case du menu d'un rangement (MenuStockage) : celles du rangement, et celles de la barre d'inventaire pendant
    // que le menu est ouvert. On en fait glisser l'objet (clic gauche maintenu) et on le lâche sur une autre case ;
    // un simple clic sur un objet du rangement le reprend dans l'inventaire.
    public class CaseGlissable : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler, IPointerClickHandler
    {
        public MenuStockage menu;
        // Vrai : une case du rangement ; faux : une case de l'inventaire.
        public bool duStockage;
        // Vrai : la case « dans les mains » (l'objet porté à deux mains : carton, meuble ; menu d'un coffre de véhicule).
        public bool deLaMain;
        public int index;

        public void OnBeginDrag(PointerEventData evenement) => menu.Commencer(this, evenement);
        public void OnDrag(PointerEventData evenement) => menu.Glisser(evenement);
        public void OnDrop(PointerEventData evenement) => menu.Deposer(this);
        public void OnEndDrag(PointerEventData evenement) => menu.Finir();
        // Unity n'envoie pas de clic après un glisser : seul un vrai clic arrive ici.
        public void OnPointerClick(PointerEventData evenement) => menu.Cliquer(this, evenement);
    }
}
