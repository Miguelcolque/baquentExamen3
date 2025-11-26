using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace examen_3.Models
{
    public class ProveedorOrdenCompra
    {
        [Key]
        public int Codigo { get; set; }
        public string Nombre { get; set; }
        public string Categoria { get; set; }
        public int Calificacion { get; set; }
        public List<OrdenCompra> OrdenesCompra { get; set; } = new List<OrdenCompra>();
        public decimal TotalGastado { get; set; }
        public int TotalProductosComprados { get; set; }
        public string Error { get; set; }
    }
}
