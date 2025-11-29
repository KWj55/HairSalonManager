using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace HairSalonApp.Models
{
    public class HairDesigner
    {
        [Key]
        public int DesignerId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Position { get; set; } = string.Empty;
        public string? AvailableServices { get; set; }
        public virtual ICollection<HairReservation>? HairReservation { get; set; }
        public virtual ICollection<DesignerService>? DesignerService { get; set; }
    }
}