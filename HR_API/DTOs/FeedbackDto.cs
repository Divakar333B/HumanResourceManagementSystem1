namespace HR_API.DTOs
{
    public class FeedbackDto
    {
        public int ApplicantId { get; set; }
        public string Rating { get; set; } // "Excellent", "Better", "Good", "Ok"
    }
}