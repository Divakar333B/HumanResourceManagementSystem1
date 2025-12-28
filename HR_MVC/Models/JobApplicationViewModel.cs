namespace HR_MVC.Models
{
    public class JobApplicationViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public DateTime DOB { get; set; }  // Matches API property name
        public string Email { get; set; }
        public string Gender { get; set; }
        public string ExperienceType { get; set; }
        public string ResumeFileName { get; set; }
        public int PassOutYear { get; set; }
        public DateTime AppliedDate { get; set; }
        public string Status { get; set; }
        public string L1Rating { get; set; }
        public string L2Rating { get; set; }
    }

}

