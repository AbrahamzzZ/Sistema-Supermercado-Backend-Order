using Microsoft.Extensions.Logging;

namespace Infrastructure.Services
{
    /// <summary>
    /// Utilidades compartidas por los historiales paginados de ventas y compras.
    /// </summary>
    internal static class HistorialHelper
    {
        public const int TamanioMaximoPagina = 100;

        public static string NombreCompleto(string? nombres, string? apellidos)
            => $"{nombres} {apellidos}".Trim();

        /// <summary>
        /// Indica si una persona (cliente o proveedor) coincide con el texto buscado por nombres, apellidos, nombre completo o cédula.
        /// </summary>
        public static bool Coincide(string filtro, string? nombres, string? apellidos, string? cedula)
        {
            return Contiene(nombres, filtro) || Contiene(apellidos, filtro) || Contiene(cedula, filtro)
                || Contiene(NombreCompleto(nombres, apellidos), filtro);
        }

        private static bool Contiene(string? valor, string filtro)
            => valor is not null && valor.Contains(filtro, StringComparison.OrdinalIgnoreCase);

        /// <summary>
        /// Consulta en paralelo cada id distinto (> 0) y devuelve un diccionario id → resultado.
        /// Si una consulta falla se registra y el nombre queda vacío: el historial no debe caerse por un maestro no disponible.
        /// </summary>
        public static async Task<Dictionary<int, T?>> ObtenerPorIdAsync<T>(IEnumerable<int?> ids, Func<int, Task<T?>> obtener, ILogger logger, string maestro)
            where T : class
        {
            var distintos = ids.Where(id => id is > 0).Select(id => id!.Value).Distinct().ToList();

            var tareas = distintos.Select(async id =>
            {
                try
                {
                    return (id, valor: await obtener(id));
                }
                catch (Exception ex)
                {
                    logger.LogWarning(ex, "No se pudo obtener el {Maestro} {Id} para el historial", maestro, id);
                    return (id, valor: (T?)null);
                }
            });

            var resultados = await Task.WhenAll(tareas);
            return resultados.ToDictionary(r => r.id, r => r.valor);
        }

        public static T? Buscar<T>(Dictionary<int, T?> mapa, int? id) where T : class
            => id.HasValue && mapa.TryGetValue(id.Value, out var valor) ? valor : null;
    }
}
