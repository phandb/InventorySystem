namespace InventorySystem.Models
{
    public class ItemMethod
    {
        public int ItemId { get; set; }

        public Item? Item { get; set; }

        public int MethodId { get; set; }

        public Method? Method { get; set; }
    }
}
