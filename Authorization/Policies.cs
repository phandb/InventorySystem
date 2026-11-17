namespace InventorySystem.Authorization
{
    public static class Policies
    {
        public const string ItemAccess = "ItemAccess";
        public const string ManageReferenceData = "ManageReferenceData";
        public const string InventoryReports = "InventoryReports";
        public const string ViewAuditLog = "ViewAuditLog";
        public const string ManageAnalysts = "ManageAnalysts";
        public const string ManageAdmins = "ManageAdmins";
        public const string ManageSettings = "ManageSettings";
    }
}