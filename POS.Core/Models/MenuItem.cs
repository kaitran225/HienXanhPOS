namespace POS.Core.Models;

public class MenuItem : Item
{
    public decimal? CostPrice { get; set; }
    public decimal? CostOverride { get; set; }
    public string? ImagePath { get; set; }
    public string? Description { get; set; }
    public string? EnglishName { get; set; }
    public string? Code { get; set; }
    public string? Barcode { get; set; }
    public bool IsFeatured { get; set; }
    public bool IsAvailable { get; set; } = true;
    public bool IsPlaceholder { get; set; }
    public int CategoryId { get; set; }
    public Category? Category { get; set; }
    public Discount? Discount { get; set; }
}
