using Overtime.Data.Entities.Catalog;

namespace Overtime.Data.Entities.Cart;

public class CartItem
{
    public int Id { get; set; }
    public Guid CartId { get; set; }
    public int ProductId { get; set; }
    public int Size { get; set; }
    public int Qty { get; set; }

    public Product? Product { get; set; }
}
