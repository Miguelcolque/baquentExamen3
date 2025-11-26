using System.ComponentModel.DataAnnotations;

namespace examen_3.Models
{
    public class Proveedor
    {
        [Key]
        public int codigo { get; set; }
        public string nombre { get; set; }
        public string categoria { get; set; }
        public int calificacion { get; set; }
    }
}
