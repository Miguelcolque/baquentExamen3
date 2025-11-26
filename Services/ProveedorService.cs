using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using examen_3.Models;
using Microsoft.Extensions.Configuration;

namespace examen_3.Services
{
    public interface IProveedorService
    {
        Task<ProveedorOrdenCompra> GetProveedorConOrdenesAsync(int codigoProveedor);
        Task<List<Proveedor>> GetProveedoresAsync();
        Task<List<OrdenCompra>> GetOrdenesCompraAsync();
    }

    public class ProveedorService : IProveedorService
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _configuration;
        private readonly string _proveedoresBaseUrl;
        private readonly string _ordenesCompraBaseUrl;

        public ProveedorService(IHttpClientFactory httpClientFactory, IConfiguration configuration)
        {
            _httpClientFactory = httpClientFactory;
            _configuration = configuration;
            _proveedoresBaseUrl = _configuration["ExternalApis:ProveedoresUrl"] ?? "https://programacionweb2examen3-production.up.railway.app/api/Proveedores";
            _ordenesCompraBaseUrl = _configuration["ExternalApis:OrdenesCompraUrl"] ?? "https://programacionweb2examen3-production.up.railway.app/api/OrdenCompras";
        }

        public async Task<List<Proveedor>> GetProveedoresAsync()
        {
            var client = _httpClientFactory.CreateClient();
            var response = await client.GetAsync($"{_proveedoresBaseUrl}/Listar");
            response.EnsureSuccessStatusCode();
            var content = await response.Content.ReadAsStringAsync();
            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            return JsonSerializer.Deserialize<List<Proveedor>>(content, options) ?? new List<Proveedor>();
        }

        public async Task<List<OrdenCompra>> GetOrdenesCompraAsync()
        {
            var client = _httpClientFactory.CreateClient();
            var response = await client.GetAsync($"{_ordenesCompraBaseUrl}/Listar");
            response.EnsureSuccessStatusCode();
            var content = await response.Content.ReadAsStringAsync();
            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            return JsonSerializer.Deserialize<List<OrdenCompra>>(content, options) ?? new List<OrdenCompra>();
        }

        public async Task<ProveedorOrdenCompra> GetProveedorConOrdenesAsync(int codigoProveedor)
        {
            try
            {
                var proveedoresTask = GetProveedoresAsync();
                var ordenesTask = GetOrdenesCompraAsync();

                await Task.WhenAll(proveedoresTask, ordenesTask);

                var proveedores = await proveedoresTask;
                var ordenes = await ordenesTask;

                var proveedor = proveedores.Find(p => p.codigo == codigoProveedor);
                if (proveedor == null)
                {
                    return new ProveedorOrdenCompra 
                    { 
                        Error = $"No se encontró el proveedor con código {codigoProveedor}" 
                    };
                }

                var ordenesProveedor = ordenes.FindAll(o => o.proveedorCodigo == codigoProveedor);
                
                return new ProveedorOrdenCompra
                {
                    Codigo = proveedor.codigo,
                    Nombre = proveedor.nombre,
                    Categoria = proveedor.categoria,
                    Calificacion = proveedor.calificacion,
                    OrdenesCompra = ordenesProveedor,
                    TotalGastado = ordenesProveedor.Sum(o => o.costoTotal),
                    TotalProductosComprados = ordenesProveedor.Sum(o => o.cantidad)
                };
            }
            catch (Exception ex)
            {
                return new ProveedorOrdenCompra 
                { 
                    Error = $"Error al obtener la información del proveedor: {ex.Message}" 
                };
            }
        }
    }
}
