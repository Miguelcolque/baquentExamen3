using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using examen_3.Models;

namespace examen_3.Data
{
    public class examen_3Context : DbContext
    {
        public examen_3Context (DbContextOptions<examen_3Context> options)
            : base(options)
        {
        }

        public DbSet<examen_3.Models.Proveedor> Proveedor { get; set; } = default!;
    }
}
