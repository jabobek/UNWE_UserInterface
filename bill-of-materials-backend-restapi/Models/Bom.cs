namespace bill_of_materials_backend_restapi.Models;

public class Bom
{
    public decimal ProductId { get; set; }
    public decimal MaterialId { get; set; }
    public decimal BomQty { get; set; }
}