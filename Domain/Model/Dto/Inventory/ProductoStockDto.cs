namespace Domain.Model.Dto.Inventory
{
    public class ProductoStockDto
    {
        public int Id_Producto { get; set; }
        public int Stock { get; set; }
        public decimal? Precio_Compra { get; set; }
        public decimal? Precio_Venta { get; set; }
    }
}
