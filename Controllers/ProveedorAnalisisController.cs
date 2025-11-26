using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using examen_3.Models;
using examen_3.Services;

namespace examen_3.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ProveedorAnalisisController : ControllerBase
    {
        private readonly IProveedorService _proveedorService;

        public ProveedorAnalisisController(IProveedorService proveedorService)
        {
            _proveedorService = proveedorService;
        }

        [HttpGet("proveedor/{id}")]
        public async Task<ActionResult<ProveedorOrdenCompra>> GetProveedorConOrdenes(int id)
        {
            var resultado = await _proveedorService.GetProveedorConOrdenesAsync(id);
            
            if (!string.IsNullOrEmpty(resultado.Error))
            {
                return NotFound(new { error = resultado.Error });
            }

            return Ok(resultado);
        }

        [HttpGet("mejor-proveedor")]
        public async Task<ActionResult<ProveedorOrdenCompra>> GetMejorProveedor()
        {
            try
            {
                var proveedores = await _proveedorService.GetProveedoresAsync();
                var ordenes = await _proveedorService.GetOrdenesCompraAsync();

                if (!proveedores.Any() || !ordenes.Any())
                {
                    return NotFound(new { error = "No hay suficientes datos para determinar el mejor proveedor" });
                }

                var proveedoresConOrdenes = proveedores.Select(proveedor => new ProveedorOrdenCompra
                {
                    Codigo = proveedor.codigo,
                    Nombre = proveedor.nombre,
                    Categoria = proveedor.categoria,
                    Calificacion = proveedor.calificacion,
                    OrdenesCompra = ordenes.Where(o => o.proveedorCodigo == proveedor.codigo).ToList(),
                    TotalGastado = ordenes.Where(o => o.proveedorCodigo == proveedor.codigo).Sum(o => o.costoTotal),
                    TotalProductosComprados = ordenes.Where(o => o.proveedorCodigo == proveedor.codigo).Sum(o => o.cantidad)
                }).Where(p => p.OrdenesCompra.Any()).ToList();

                if (!proveedoresConOrdenes.Any())
                {
                    return NotFound(new { error = "No se encontraron órdenes de compra para ningún proveedor" });
                }

                // Ordenar por calificación (mayor primero) y luego por costo total (menor primero)
                var mejorProveedor = proveedoresConOrdenes
                    .OrderByDescending(p => p.Calificacion)
                    .ThenBy(p => p.TotalGastado)
                    .First();

                return Ok(mejorProveedor);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = $"Error al determinar el mejor proveedor: {ex.Message}" });
            }
        }
    }
}
