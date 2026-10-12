namespace Ranch
{
    // Le seau en bois : un récipient ouvert (voir Recipient), on voit l'eau par le haut.
    public class Seau : Recipient
    {
        public override TypeObjet Type => TypeObjet.Seau;
        public override string Nom => "le seau";
    }
}
