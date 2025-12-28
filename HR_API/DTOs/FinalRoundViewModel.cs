namespace HR_API.DTOs // Namespace HR_MVC.Models for the MVC project
{
    public class FinalRoundViewModel
    {
        public int ApplicantId { get; set; }
        public string Name { get; set; }
        public DateTime DOB { get; set; }

        // L1 Details
        public string L1Interviewer { get; set; }
        public string L1Feedback { get; set; } // Rating

        // L2 Details
        public string L2Interviewer { get; set; }
        public string L2Feedback { get; set; } // Rating

        // Final HR Input
        public decimal? CurrentLPA { get; set; } // To show if already saved
        public string HRStatus { get; set; }
    }
}