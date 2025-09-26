using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MyEcom.Domain.Entities
{
    public class Product
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string Category { get; set; } = null!;
        public string ProductCode { get; set; } = null!; // unique e.g., P01
        public string Name { get; set; } = null!;
        public string ImagePath { get; set; } = null!;
        public decimal Price { get; set; }
        public int MinimumQuantity { get; set; }
        public double DiscountRate { get; set; }
    }
}
