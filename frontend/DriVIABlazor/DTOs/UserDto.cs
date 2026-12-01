namespace DriVIABlazor.Dtos;

public class UserDto
{
    public int UserId { get; set; }
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public string Role { get; set; } = "";
    public string Token { get; set; } = "";   // To match JWT from Tier 2:)
}