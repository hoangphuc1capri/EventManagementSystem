using Microsoft.AspNetCore.Mvc.Rendering;

public class UserViewModel
{
    public string Id { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public IList<string> Roles { get; set; } = new List<string>();
}

public class EditUserViewModel
{
    public string Id { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;

    public List<string> AllRoles { get; set; } = new List<string>(); // Sửa thành List<string>
    public List<string> SelectedRoles { get; set; } = new List<string>();
}