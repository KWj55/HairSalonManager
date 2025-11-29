using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HairSalonApp.Models
{
    public class ServiceMenu
    {
        [Key]
        public int ServiceId { get; set; }

        [Required]
        [StringLength(50)]
        public string ServiceName { get; set; } = string.Empty;

        [Required]
        [Column(TypeName = "decimal(10, 0)")]
        public decimal BasePrice { get; set; }

        public virtual ICollection<DesignerService>? DesignerService { get; set; }
    }
}