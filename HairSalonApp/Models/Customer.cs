using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace HairSalonApp.Models
{
    public class Customer
    {
        [Key]
        public int CustomerId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public DateTime RegisteredDate { get; set; }
        public int Point { get; set; }
        public virtual ICollection<HairReservation>? HairReservation { get; set; }
    }
}