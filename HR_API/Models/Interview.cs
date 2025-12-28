using System.ComponentModel.DataAnnotations;

namespace HR_API.Models
{
    public class Interview
    {
        [Key]
        public int Id { get; set; }
        public int ApplicantId { get; set; } // Links to Applicant
        public string RoundName { get; set; } // "L1"
        public string InterviewerName { get; set; } // "TM1" or "TM2"
        public DateTime InterviewDate { get; set; }
        public string MeetingLink { get; set; }
        public string Status { get; set; } = "Scheduled";
        public string Rating { get; set; }
    }
}