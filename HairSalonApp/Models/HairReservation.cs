using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HairSalonApp.Models
{
    public class HairReservation
    {
        [Key]
        public int ReservationId { get; set; }

        public DateTime ReservationDate { get; set; }

        public string? StyleMemo { get; set; }

        [Column(TypeName = "decimal(10, 0)")]
        public decimal Cost { get; set; }

        public string Status { get; set; } = "Booked";

        [Required]
        public int CustomerId { get; set; }

        [ForeignKey("CustomerId")]
        public virtual Customer? Customer { get; set; }

        [Required]
        public int DesignerId { get; set; }

        [ForeignKey("DesignerId")]
        public virtual HairDesigner? HairDesigner { get; set; }
    }
}
