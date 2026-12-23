using Domain.Model;
using Domain.Model.Dto.Compra;
using Utilities.Shared;

namespace Infrastructure.Repository.InterfacesRepository
{
    public interface ICompraRepository
    {
        Task<string> ObtenerNumeroDocumentoAsync();
        Task<Paginacion<Compra>> ListarComprasPaginacionAsync(int pageNumber, int pageSize, string filtro, IReadOnlyCollection<int> idsProveedor, DateOnly? desde, DateOnly? hasta);
        Task<CompraSpDto?> ObtenerCompraAsync(string numeroDocumento);
        Task<List<DetalleCompraSpDto>> ObtenerDetallesCompraAsync(int idCompra);
        Task<bool> RegistrarCompraAsync(Compras compraDto);
    }
}
