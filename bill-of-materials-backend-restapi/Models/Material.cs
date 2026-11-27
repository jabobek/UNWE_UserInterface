namespace bill_of_materials_backend_restapi.Models;

public class Material
{
    public decimal MaterialId { get; set; }
    public string MaterialName { get; set; } = string.Empty;
    public string? MaterialDescription { get; set; }
    public string? MaterialMeasure { get; set; }
    public decimal? LatestPrice { get; set; }
    public bool IsUsedInBom { get; set; }
}