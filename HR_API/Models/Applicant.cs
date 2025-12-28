namespace HR_API.Models
{
    public class Applicant
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public DateTime DOB { get; set; }
        public string Email { get; set; }
        public string Gender { get; set; }
        public string ExperienceType { get; set; }
        public string ResumeFileName { get; set; }
        public int PassOutYear { get; set; }
        public DateTime AppliedDate { get; set; }
        public string Status { get; set; } = "New";
    }

}
