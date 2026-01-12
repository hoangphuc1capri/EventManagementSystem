namespace EventManagementSystem.Authorization
{
    /// <summary>
    /// Định nghĩa các Policy để quản lý quyền truy cập
    /// </summary>
    public static class Policies
    {
        // Event Management
        public const string CanManageEvents = "CanManageEvents";
        public const string CanCreateEvents = "CanCreateEvents";
        public const string CanEditOwnEvents = "CanEditOwnEvents";
        public const string CanViewAllEvents = "CanViewAllEvents";

        // Budget & Finance
        public const string CanManageBudget = "CanManageBudget";
        public const string CanViewFinance = "CanViewFinance";

        // Attendance & Check-in
        public const string CanManageAttendance = "CanManageAttendance";
        public const string CanCheckIn = "CanCheckIn";

        // Tasks & Staff
        public const string CanManageTasks = "CanManageTasks";
        public const string CanViewDashboard = "CanViewDashboard";

        // Equipment
        public const string CanManageEquipment = "CanManageEquipment";

        // Incidents
        public const string CanViewAllIncidents = "CanViewAllIncidents";

        // User Management
        public const string CanManageUsers = "CanManageUsers";
    }
}

