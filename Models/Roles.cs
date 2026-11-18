namespace InventorySystem.Models
{
    public static class Roles
    {
        public const string Analyst = "Analyst";
        public const string Admin = "Admin";
        public const string SuperAdmin = "SuperAdmin";

        public static readonly string[] All = { Analyst, Admin, SuperAdmin };
    }
}