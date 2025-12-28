using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HR_API.Models
{
    public class FinalSelection
    {
        [Key]
        public int Id { get; set; }
        public int ApplicantId { get; set; }
        public string Name { get; set; }
        public DateTime DOB { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal OfferedLPA { get; set; }
        public string HRStatus { get; set; } = "Pending";
        public DateTime ActionDate { get; set; } = DateTime.Now;
    }
}