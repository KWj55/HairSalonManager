using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HairSalonApp.Models
{
    public class DesignerService
    {
        [Key]
        public int DesignerId { get; set; }

        [ForeignKey("DesignerId")]
        public virtual HairDesigner? HairDesigner { get; set; }

        [Key]
        public int ServiceId { get; set; }

        [ForeignKey("ServiceId")]
        public virtual ServiceMenu? ServiceMenu { get; set; }

        [Required]
        [Column(TypeName = "decimal(10, 0)")]
        public decimal Price { get; set; }
    }
}
