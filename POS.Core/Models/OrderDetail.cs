namespace POS.Core.Models;

public class OrderDetail
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public int MenuItemId { get; set; }
    public int Quantity { get; set; }
    public decimal Price { get; set; }
    public bool IsCombo { get; set; }
    public string? ItemName { get; set; }
}
