namespace bill_of_materials_backend_restapi.Models;

public class Product
{
    public decimal ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string? ProductDescription { get; set; }
}