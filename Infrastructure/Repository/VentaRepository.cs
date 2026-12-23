using Domain.Context;
using Domain.Model;
using Domain.Model.Dto.Venta;
using Infrastructure.Repository.InterfacesRepository;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.Data;
using Utilities.Shared;

namespace Infrastructure.Repository
{
    public class VentaRepository : IVentaRepository
    {
        private readonly OrderSistemaSupermercadoContext _context;

        public VentaRepository(OrderSistemaSupermercadoContext context)
        {
            _context = context;
        }

        public async Task<string> ObtenerNumeroDocumentoAsync()
        {
            string nuevoNumero = "00001";

            var ultimaCompra = await _context.Venta
                .OrderByDescending(c => c.IdVenta)
                .FirstOrDefaultAsync();

            if (ultimaCompra != null && !string.IsNullOrEmpty(ultimaCompra.NumeroDocumento))
            {
                if (int.TryParse(ultimaCompra.NumeroDocumento, out int numero))
                {
                    numero++;
                    nuevoNumero = numero.ToString("D5"); // 5 dígitos con ceros a la izquierda
                }
            }

            return nuevoNumero;
        }

        public async Task<Paginacion<Venta>> ListarVentasPaginacionAsync(int pageNumber, int pageSize, string filtro, IReadOnlyCollection<int> idsCliente, DateOnly? desde, DateOnly? hasta)
        {
            var consulta = _context.Venta.AsNoTracking();

            if (desde.HasValue)
            {
                var inicio = desde.Value.ToDateTime(TimeOnly.MinValue);
                consulta = consulta.Where(x => x.FechaVenta >= inicio);
            }

            if (hasta.HasValue)
            {
                var finExclusivo = hasta.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);
                consulta = consulta.Where(x => x.FechaVenta < finExclusivo);
            }

            if (!string.IsNullOrWhiteSpace(filtro))
            {
                var ids = idsCliente.ToList();
                consulta = consulta.Where(x => (x.NumeroDocumento != null && x.NumeroDocumento.Contains(filtro))
                    || (x.IdCliente != null && ids.Contains(x.IdCliente.Value)));
            }

            var total = await consulta.CountAsync();
            var items = await consulta
                .OrderByDescending(x => x.FechaVenta)
                .ThenByDescending(x => x.IdVenta)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return new Paginacion<Venta> { Items = items, TotalCount = total, PageNumber = pageNumber, PageSize = pageSize };
        }

        public async Task<VentaSpDto?> ObtenerVentaAsync(string numeroDocumento)
        {
            var resultado = await _context.Set<VentaSpDto>()
                .FromSqlRaw("EXEC PA_OBTENER_VENTA @Numero_Documento", new SqlParameter("@Numero_Documento", numeroDocumento))
                .AsNoTracking()
                .ToListAsync();

            return resultado.FirstOrDefault();
        }

        public async Task<List<DetalleVentaSpDto>> ObtenerDetallesVentaAsync(int idVenta)
        {
            return await _context.Set<DetalleVentaSpDto>()
                .FromSqlRaw("EXEC PA_OBTENER_DETALLES_VENTA @Id_Venta", new SqlParameter("@Id_Venta", idVenta))
                .AsNoTracking()
                .ToListAsync();
        }

        public async Task<bool> RegistrarVentaAsync(Ventas ventaDto)
        {
            string nuevoNumeroDocumento = await ObtenerNumeroDocumentoAsync();

            var tablaDetalle = new DataTable();
            tablaDetalle.Columns.Add("Id_Producto", typeof(int));
            tablaDetalle.Columns.Add("Precio_Venta", typeof(decimal));
            tablaDetalle.Columns.Add("Cantidad", typeof(int));
            tablaDetalle.Columns.Add("SubTotal", typeof(decimal));
            tablaDetalle.Columns.Add("Descuento", typeof(decimal));

            foreach (var item in ventaDto.Detalles)
            {
                tablaDetalle.Rows.Add(item.Id_Producto, item.Precio_Venta, item.Cantidad, item.SubTotal, item.Descuento);
            }

            var resultadoParam = new SqlParameter("@RESULTADO", SqlDbType.Bit)
            {
                Direction = ParameterDirection.Output
            };

            var parametros = new[]
            {
                new SqlParameter("@ID_USUARIO", ventaDto.Id_Usuario),
                new SqlParameter("@ID_SUCURSAL", ventaDto.Id_Sucursal),
                new SqlParameter("@ID_CLIENTE", ventaDto.Id_Cliente),
                new SqlParameter("@TIPO_DOCUMENTO", ventaDto.Tipo_Documento),
                new SqlParameter("@NUMERO_DOCUMENTO", ventaDto.Numero_Documento),
                //new SqlParameter("@NUMERO_DOCUMENTO",nuevoNumeroDocumento),
                new SqlParameter("@MONTO_PAGO", ventaDto.Monto_Pago),
                new SqlParameter("@MONTO_CAMBIO", ventaDto.Monto_Cambio),
                //new SqlParameter("@MONTO_TOTAL", ventaDto.Monto_Total),
                new SqlParameter("@DESCUENTO", ventaDto.Descuento),
                new SqlParameter("@DETALLE_VENTA", SqlDbType.Structured)
                {
                    TypeName = "TI_Detalle_Venta",
                    Value = tablaDetalle
                },
                resultadoParam
            };

            await _context.Database.ExecuteSqlRawAsync("EXEC PA_REGISTRAR_VENTA @ID_USUARIO, @ID_SUCURSAL, @ID_CLIENTE, @TIPO_DOCUMENTO, @NUMERO_DOCUMENTO, @MONTO_PAGO, @MONTO_CAMBIO, @DESCUENTO, @DETALLE_VENTA, @RESULTADO OUT", parametros);

            return (bool)resultadoParam.Value;
        }
    }
}
