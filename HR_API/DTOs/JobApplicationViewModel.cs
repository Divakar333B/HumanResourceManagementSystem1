namespace HR_API.DTOs
{
    public class JobApplicationViewModel
    {
       
            public int Id { get; set; }
            public string Name { get; set; }
            public DateTime DOB { get; set; }
            public string Email { get; set; }
            public string ResumeFileName { get; set; }
            public string Status { get; set; }

            // 👇 NEW FIELD TO SHOW FEEDBACK
            public string L1Rating { get; set; }
        public string L2Rating { get; set; }

    }
}
