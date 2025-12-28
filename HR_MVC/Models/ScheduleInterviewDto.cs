namespace HR_MVC.Models
{
    // This is a local copy so the MVC Controller can understand the data
    public class ScheduleInterviewDto
    {
        public int ApplicantId { get; set; }
        public string InterviewerName { get; set; } // "TM1" or "TM2"
    }
}