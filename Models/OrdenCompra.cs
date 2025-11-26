using System.ComponentModel.DataAnnotations;

namespace examen_3.Models
{
    public class OrdenCompra
    {
        [Key]
        public int codigo { get; set; }
        public int proveedorCodigo { get; set; }
        public string fecha { get; set; }
        public string producto { get; set; }
        public int cantidad { get; set; }
        public decimal costoTotal { get; set; }
    }
}
