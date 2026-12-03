namespace CreditoAmbar.Client.Models;

public class ClientModel
{
    public int Id { get; set; }

    public string FullName { get; set; } = string.Empty;

    public string Phone { get; set; } = string.Empty;

    public string Status { get; set; } = "Activo";

    public string PhotoUrl { get; set; }
        = "https://i.pravatar.cc/50";
}