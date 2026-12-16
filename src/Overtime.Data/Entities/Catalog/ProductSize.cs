namespace Overtime.Data.Entities.Catalog;

public class ProductSize
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public int Size { get; set; }
    public int StockQty { get; set; }
}
