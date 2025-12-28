using Microsoft.AspNetCore.Mvc;
using HR_API.DTOs;
using HR_API.Services;
using HR_API.Data;
using HR_API.Models;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;

namespace HR_API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ApplicationController : ControllerBase
    {
        private readonly EmailService _emailService;
        private readonly OtpService _otpService;
        private readonly ApplicationDbContext _db;
        private readonly IConfiguration _config;
        private readonly IWebHostEnvironment _env;

        public ApplicationController(EmailService emailService, OtpService otpService,
            ApplicationDbContext db, IConfiguration config, IWebHostEnvironment env)
        {
            _emailService = emailService;
            _otpService = otpService;
            _db = db;
            _config = config;
            _env = env;
        }


        [HttpPost("send-otp")]
        public async Task<IActionResult> SendOtp([FromBody] JobApplyDto model)
        {
            if (model == null || string.IsNullOrWhiteSpace(model.Email))
                return BadRequest(new { message = "Email is required." });

            string otp = _otpService.GenerateOtp(model.Email);

            try
            {
                await _emailService.SendOtpToEmail(model.Email, otp);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Failed to send OTP email.", detail = ex.Message });
            }

            return Ok(new { Message = "OTP sent to email." });
        }


        [HttpPost("verify-otp")]
        public IActionResult VerifyOtp([FromBody] OtpVerifyDto dto)
        {
            if (dto == null || string.IsNullOrWhiteSpace(dto.Email) || string.IsNullOrWhiteSpace(dto.Otp))
                return BadRequest(new { success = false, message = "Invalid payload." });

            bool isValid = _otpService.ValidateOtp(dto.Email, dto.Otp);
            return Ok(new { success = isValid });
        }



        [HttpPost("submit")]
        public async Task<IActionResult> Submit([FromForm] JobApplyDto dto, IFormFile resume)
        {
            if (dto == null) return BadRequest(new { message = "Invalid form data." });
            if (string.IsNullOrWhiteSpace(dto.Email)) return BadRequest(new { message = "Email is required." });
            if (resume == null || resume.Length == 0) return BadRequest(new { message = "Resume file is required." });

            string root = _config["ResumeSettings:RootPath"] ?? _env.ContentRootPath;
            string folderName = _config["ResumeSettings:ResumeFolder"] ?? "Resumefile";
            string finalFolder = Path.IsPathRooted(folderName) ? folderName : Path.Combine(root, folderName);

            try
            {
                if (!Directory.Exists(finalFolder))
                    Directory.CreateDirectory(finalFolder);

                string fileName = $"{Guid.NewGuid()}_{Path.GetFileName(resume.FileName)}";
                string path = Path.Combine(finalFolder, fileName);

                using (var stream = new FileStream(path, FileMode.Create))
                {
                    await resume.CopyToAsync(stream);
                }

                var applicant = new Applicant
                {
                    Name = dto.Name,
                    DOB = DateTime.TryParse(dto.Dob, out var d) ? d : DateTime.MinValue,
                    Email = dto.Email,
                    Gender = dto.Gender,
                    ExperienceType = dto.ExperienceType,
                    ResumeFileName = fileName,
                    PassOutYear = dto.PassOutYear,
                    AppliedDate = DateTime.UtcNow
                };

                _db.Applicants.Add(applicant);
                await _db.SaveChangesAsync();

                return Ok(new { Message = "Applicant saved." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Failed to save applicant.", detail = ex.Message });
            }
        }



        

        [HttpPost("reject/{id}")]
        public async Task<IActionResult> RejectApplicant(int id)
        {
            // 1. Find the person
            var applicant = await _db.Applicants.FindAsync(id);
            if (applicant == null) return NotFound(new { message = "Applicant not found" });

            // 2. Change Status (This hides them from the "New" list later)
            applicant.Status = "Rejected";

            // 3. Send Polite Email
            string subject = "Update regarding your Job Application";
            string body = $@"
        Dear {applicant.Name},<br><br>
        Thank you for your interest in our company. We have reviewed your application.<br>
        Unfortunately, we have decided not to move forward with your profile at this time.<br>
        We will keep your resume in our database for future openings.<br><br>
        Best Regards,<br>HR Team";

            try
            {
                // Use your existing EmailService
                await _emailService.SendEmailAsync(applicant.Email, subject, body);
            }
            catch
            {
                // If email fails, do we stop? Usually no, we still reject them in DB.
                // Just logging it (optional)
            }

            // 4. Save to Database
            await _db.SaveChangesAsync();

            return Ok(new { message = "Rejected and Email Sent" });
        }



        [HttpGet("list/{status}")]
        public async Task<IActionResult> GetByStatus(string status)
        {
            IQueryable<Applicant> query = _db.Applicants;

            // 1. Filter Logic
            if (status == "L1")
            {
                query = query.Where(a => a.Status == "L1" || a.Status == "L1 Scheduled");
            }
            else if (status == "L2") // 👇 NEW LOGIC FOR L2
            {
                query = query.Where(a => a.Status == "L2" || a.Status == "L2 Scheduled");
            }
            else
            {
                query = query.Where(a => a.Status == status);
            }

            // 2. Select Data
            var list = await query
                .Select(a => new JobApplicationViewModel
                {
                    Id = a.Id,
                    Name = a.Name,
                    DOB = a.DOB,
                    Email = a.Email,
                    ResumeFileName = a.ResumeFileName,
                    Status = a.Status,
                    // Fetch L1 Rating
                    L1Rating = _db.Interviews.Where(i => i.ApplicantId == a.Id && i.RoundName == "L1").Select(i => i.Rating).FirstOrDefault() ?? "Pending",
                    // 👇 Fetch L2 Rating
                    L2Rating = _db.Interviews.Where(i => i.ApplicantId == a.Id && i.RoundName == "L2").Select(i => i.Rating).FirstOrDefault() ?? "Pending"
                })
                .OrderByDescending(a => a.Id)
                .ToListAsync();

            return Ok(list);
        }





        [HttpPost("promote-to-l1/{id}")]
        public async Task<IActionResult> PromoteToL1(int id)
        {
            var applicant = await _db.Applicants.FindAsync(id);
            if (applicant == null) return NotFound(new { message = "Applicant not found" });

            // 1. Update Status (This "erases" them from the New list logically)
            applicant.Status = "L1";

            // 2. Send the "Shortlisted" Email
            string subject = "Update on your Job Application - Shortlisted";
            string body = $@"
        Dear {applicant.Name},<br><br>
        We are pleased to inform you that your resume has been shortlisted for the next stage of our recruitment process.<br><br>
        We will be scheduling your <b>Level 1 Technical Interview</b> shortly. Please keep an eye on your email for further details.<br><br>
        Best regards,<br>HR Team";

            try
            {
                await _emailService.SendEmailAsync(applicant.Email, subject, body);
            }
            catch
            {
                // Email failed, but we still save the status update
            }

            // 3. Save changes to Database
            await _db.SaveChangesAsync();

            return Ok(new { message = "Promoted to L1" });
        }



        // POST: api/application/schedule-l1
        [HttpPost("schedule-l1")]
        public async Task<IActionResult> ScheduleL1([FromBody] ScheduleInterviewDto dto)
        {
            // 1. Find Applicant
            var app = await _db.Applicants.FindAsync(dto.ApplicantId);
            if (app == null) return NotFound(new { message = "Applicant not found" });

            // 2. CHECK IF ALREADY SCHEDULED (Prevent Double Email)
            bool exists = await _db.Interviews.AnyAsync(i => i.ApplicantId == dto.ApplicantId && i.RoundName == "L1");
            if (exists)
            {
                return BadRequest(new { message = "This candidate is already scheduled for L1. Emails sent previously." });
            }

            // 3. MAP TM1/TM2 TO REAL EMAILS
            string interviewerEmail = "";
            if (dto.InterviewerName == "TM1") interviewerEmail = "hrmember111@gmail.com";
            else if (dto.InterviewerName == "TM2") interviewerEmail = "hrmember222@gmail.com";
            else return BadRequest(new { message = "Invalid Interviewer." });

            // 4. GENERATE RANDOM DATE & LINK
            Random rnd = new Random();
            int days = rnd.Next(2, 6); // 2-5 days later
            int hour = rnd.Next(10, 16); // 10am - 4pm
            DateTime date = DateTime.Now.AddDays(days).Date.AddHours(hour);

            string[] codes = { "abc", "xyz", "pqr", "uvw" };
            string link = $"https://meet.google.com/{codes[rnd.Next(0, 4)]}-{codes[rnd.Next(0, 4)]}-{codes[rnd.Next(0, 4)]}";

            // 5. SAVE TO DB (Interview Table)
            var interview = new Interview
            {
                ApplicantId = dto.ApplicantId,
                RoundName = "L1",
                InterviewerName = dto.InterviewerName,
                InterviewDate = date,
                MeetingLink = link,
                Status = "Scheduled"
            };
            _db.Interviews.Add(interview);

            // Update Applicant status purely for HR visibility
            app.Status = "L1 Scheduled";

            // 6. SEND EMAIL TO INTERVIEWER
            string intSubject = $"New L1 Interview Assigned: {app.Name}";
            string intBody = $@"
        Hello {dto.InterviewerName},<br><br>
        You are scheduled to interview <b>{app.Name}</b> for the Level 1 Technical Test.<br>
        <b>Mode:</b> Online<br>
        <b>Date:</b> {date:dddd, dd MMM yyyy at hh:mm tt}<br>
        <b>Link:</b> <a href='{link}'>{link}</a><br><br>
        Please review the candidate's details before the meeting.<br>
        Regards,<br>HR Team";

            await _emailService.SendEmailAsync(interviewerEmail, intSubject, intBody);

            // 7. SEND EMAIL TO APPLICANT
            string appSubject = "Congratulations! Level 1 Technical Interview Selection";
            string appBody = $@"
        Dear {app.Name},<br><br>
        Congratulations! We are pleased to inform you that you have been selected for the <b>Level 1 Technical Test</b>.<br>
        <b>Interview Mode:</b> Online<br>
        <b>Date:</b> {date:dddd, dd MMM yyyy at hh:mm tt}<br>
        <b>Link:</b> <a href='{link}'>{link}</a><br><br>
        Please ensure you have a stable connection and join 5 minutes early.<br>
        Best Regards,<br>HR Team";

            await _emailService.SendEmailAsync(app.Email, appSubject, appBody);

            await _db.SaveChangesAsync();

            return Ok(new { message = "Scheduled successfully." });
        }







        [HttpPost("reject-l1/{id}")]
        public async Task<IActionResult> RejectL1(int id)
        {
            // 1. Find the Applicant
            var app = await _db.Applicants.FindAsync(id);
            if (app == null) return NotFound(new { message = "Applicant not found" });

            // 2. Update Status in Database (Hides them from the list)
            app.Status = "Rejected";

            // 3. Update the Interview Table (if an interview existed)
            // We mark the interview result as "Failed" or "Cancelled"
            var interview = await _db.Interviews
                .FirstOrDefaultAsync(i => i.ApplicantId == id && i.RoundName == "L1");

            if (interview != null)
            {
                interview.Status = "Rejected"; // Or "Failed"
            }

            // 4. Send Professional Rejection Email
            string subject = "Update regarding your Level 1 Technical Assessment";
            string body = $@"
        Dear {app.Name},<br><br>
        Thank you for giving us the opportunity to review your profile and for participating in our <b>Level 1 Technical Assessment</b>.<br><br>
        We genuinely appreciate the time and effort you invested in this process. You performed well during the assessment; however, the competition was very strong, and we have decided to move forward with other candidates who more closely align with our current specific requirements.<br><br>
        This was a difficult decision, and please know that we will keep your resume in our active database. If a suitable opening matches your profile in the future, we will reach out to you immediately.<br><br>
        We wish you the very best in your career endeavors.<br><br>
        Sincerely,<br>
        <b>Talent Acquisition Team</b><br>
        HR Department";

            try
            {
                await _emailService.SendEmailAsync(app.Email, subject, body);
            }
            catch (Exception ex)
            {
                // Log error, but don't stop the rejection process
            }

            // 5. Save Changes
            await _db.SaveChangesAsync();

            return Ok(new { message = "Candidate rejected successfully." });
        }




        [HttpPost("submit-feedback")]
        public async Task<IActionResult> SubmitFeedback([FromBody] FeedbackDto dto)
        {
            // 1. Find the specific L1 interview for this applicant
            var interview = await _db.Interviews
                .FirstOrDefaultAsync(i => i.ApplicantId == dto.ApplicantId && i.RoundName == "L1");

            if (interview == null)
            {
                return BadRequest(new { message = "No interview found for this candidate. Please Schedule first." });
            }

            // 2. Update the Rating
            interview.Rating = dto.Rating;

            // Optional: You might want to update Status to "Completed"
            interview.Status = "Completed";

            await _db.SaveChangesAsync();

            return Ok(new { message = "Feedback saved successfully." });
        }








        [HttpPost("promote-to-l2/{id}")]
        public async Task<IActionResult> PromoteToL2(int id)
        {
            var app = await _db.Applicants.FindAsync(id);
            if (app == null) return NotFound("Applicant not found");

            // 1. Validate: Did they actually get a good rating? (Optional safety check)
            // You can remove this check if you want HR to have full power.
            var l1Interview = await _db.Interviews
                .FirstOrDefaultAsync(i => i.ApplicantId == id && i.RoundName == "L1");

            if (l1Interview == null || string.IsNullOrEmpty(l1Interview.Rating))
            {
                return BadRequest(new { message = "Cannot promote: No feedback/rating found for L1." });
            }

            // 2. Update Status to L2
            app.Status = "L2";

            // 3. Update Interview Status to "Passed"
            l1Interview.Status = "Passed";

            // 4. Send Email (Optional - "You passed L1!")
            // ... email code here ...

            await _db.SaveChangesAsync();
            return Ok(new { message = "Promoted to L2 List" });
        }






        [HttpPost("schedule-l2")]
        public async Task<IActionResult> ScheduleL2([FromBody] ScheduleInterviewDto dto)
        {
            var app = await _db.Applicants.FindAsync(dto.ApplicantId);
            if (app == null) return NotFound(new { message = "Applicant not found" });

            // 1. Check for Duplicate
            bool exists = await _db.Interviews.AnyAsync(i => i.ApplicantId == dto.ApplicantId && i.RoundName == "L2");
            if (exists) return BadRequest(new { message = "L2 Interview already scheduled." });

            // 2. Map PM/TL Emails (FIXED SPELLING HERE)
            string interviewerEmail = "";
            if (dto.InterviewerName == "Project Manager")
            {
                interviewerEmail = "hrprojectmanager123@gmail.com"; // Fixed: @gmail.com
            }
            else if (dto.InterviewerName == "Team Leader")
            {
                interviewerEmail = "hrteamleader123@gmail.com"; // Fixed: @gmail.com
            }
            else
            {
                return BadRequest(new { message = "Invalid Interviewer." });
            }

            // 3. Generate Date/Link
            Random rnd = new Random();
            DateTime date = DateTime.Now.AddDays(rnd.Next(2, 6)).Date.AddHours(rnd.Next(10, 16));
            string link = $"https://meet.google.com/l2-{rnd.Next(100, 999)}-test";

            // 4. Save to DB
            var interview = new Interview
            {
                ApplicantId = dto.ApplicantId,
                RoundName = "L2",
                InterviewerName = dto.InterviewerName,
                InterviewDate = date,
                MeetingLink = link,
                Status = "Scheduled"
            };
            _db.Interviews.Add(interview);
            app.Status = "L2 Scheduled";

            // 5. Email to Interviewer (PM/TL)
            string intSubject = $"Interview Assignment: Level 2 - {app.Name}";
            string intBody = $@"
        Hello {dto.InterviewerName},<br><br>
        You have been assigned to conduct the <b>Level 2 (Managerial) Round</b>.<br>
        <b>Candidate:</b> {app.Name}<br>
        <b>Mode:</b> Online<br>
        <b>Date:</b> {date:f}<br>
        <b>Link:</b> <a href='{link}'>{link}</a><br><br>
        Regards,<br>HR Admin";

            // Added Try-Catch specifically for email to debug if it fails again
            try
            {
                await _emailService.SendEmailAsync(interviewerEmail, intSubject, intBody);
            }
            catch (Exception ex)
            {
                // This will help us know if there is a password/login issue
                return StatusCode(500, new { message = "Database saved, but Email failed: " + ex.Message });
            }

            // 6. Email to Applicant
            string appSubject = "Update: Level 2 Interview Invitation";
            string appBody = $@"
        Dear {app.Name},<br><br>
        Congratulations on clearing Level 1! We are excited to invite you to the <b>Level 2 Interview</b>.<br><br>
        <b>Mode:</b> Online<br>
        <b>Date:</b> {date:f}<br>
        <b>Link:</b> <a href='{link}'>{link}</a><br><br>
        Please be ready 10 minutes prior.<br>
        Best Regards,<br>HR Team";

            try
            {
                await _emailService.SendEmailAsync(app.Email, appSubject, appBody);
            }
            catch { /* Ignore applicant email failure if needed, or log it */ }

            await _db.SaveChangesAsync();
            return Ok(new { message = "L2 Scheduled and Emails Sent." });
        }




        // Feedback for L2
        [HttpPost("submit-feedback-l2")]
        public async Task<IActionResult> SubmitFeedbackL2([FromBody] FeedbackDto dto)
        {
            var interview = await _db.Interviews.FirstOrDefaultAsync(i => i.ApplicantId == dto.ApplicantId && i.RoundName == "L2");
            if (interview == null) return BadRequest(new { message = "Schedule L2 first." });

            interview.Rating = dto.Rating;
            interview.Status = "Completed";
            await _db.SaveChangesAsync();
            return Ok(new { message = "L2 Feedback saved." });
        }

        // Reject from L2
        [HttpPost("reject-l2/{id}")]
        public async Task<IActionResult> RejectL2(int id)
        {
            var app = await _db.Applicants.FindAsync(id);
            if (app == null) return NotFound("Not found");

            app.Status = "Rejected";

            var interview = await _db.Interviews.FirstOrDefaultAsync(i => i.ApplicantId == id && i.RoundName == "L2");
            if (interview != null) interview.Status = "Rejected";

            // Send Rejection Email
            string body = $"Dear {app.Name},<br>Thank you for completing Level 2. Unfortunately, we have decided not to proceed further at this stage. We wish you the best.<br>HR Team";
            try { await _emailService.SendEmailAsync(app.Email, "Interview Update", body); } catch { }

            await _db.SaveChangesAsync();
            return Ok(new { message = "Rejected." });
        }

        // Promote to Final Result (Hired)
        [HttpPost("promote-to-final/{id}")]
        public async Task<IActionResult> PromoteToFinal(int id)
        {
            var app = await _db.Applicants.FindAsync(id);
            if (app == null) return NotFound("Not found");

            app.Status = "Hired"; // Or "Final Round"
            await _db.SaveChangesAsync();
            return Ok(new { message = "Promoted to Final." });
        }









        // 1. GET FINAL LIST (Complex Join)
        [HttpGet("final-list")]
        public async Task<IActionResult> GetFinalList()
        {
            // Fetch applicants who passed L2 (Status = "Hired")
            var list = await _db.Applicants
                .Where(a => a.Status == "Hired" || a.Status == "Offer Pending")
                .Select(a => new FinalRoundViewModel
                {
                    ApplicantId = a.Id,
                    Name = a.Name,
                    DOB = a.DOB,

                    // Sub-query to get L1 Details
                    L1Interviewer = _db.Interviews
                        .Where(i => i.ApplicantId == a.Id && i.RoundName == "L1")
                        .Select(i => i.InterviewerName).FirstOrDefault() ?? "N/A",

                    L1Feedback = _db.Interviews
                        .Where(i => i.ApplicantId == a.Id && i.RoundName == "L1")
                        .Select(i => i.Rating).FirstOrDefault() ?? "N/A",

                    // Sub-query to get L2 Details
                    L2Interviewer = _db.Interviews
                        .Where(i => i.ApplicantId == a.Id && i.RoundName == "L2")
                        .Select(i => i.InterviewerName).FirstOrDefault() ?? "N/A",

                    L2Feedback = _db.Interviews
                        .Where(i => i.ApplicantId == a.Id && i.RoundName == "L2")
                        .Select(i => i.Rating).FirstOrDefault() ?? "N/A",

                    // Sub-query to get existing LPA if saved
                    CurrentLPA = _db.FinalSelection
                        .Where(f => f.ApplicantId == a.Id)
                        .Select(f => (decimal?)f.OfferedLPA).FirstOrDefault(),

                    HRStatus = a.Status
                })
                .ToListAsync();

            return Ok(list);
        }

        // 2. SAVE LPA (Draft Mode)
        // 1. Ensure DTO has { get; set; } (This fixes the '0' issue)
        public class LpaDto
        {
            public int ApplicantId { get; set; }
            public decimal Lpa { get; set; }
        }

        [HttpPost("save-lpa")]
        public async Task<IActionResult> SaveLpa([FromBody] LpaDto dto)
        {
            // A. FETCH THE APPLICANT FIRST (To get Name & DOB)
            var app = await _db.Applicants.FindAsync(dto.ApplicantId);
            if (app == null) return NotFound(new { message = "Applicant not found" });

            // B. Check if FinalSelection row exists
            var selection = await _db.FinalSelection.FirstOrDefaultAsync(f => f.ApplicantId == dto.ApplicantId);

            if (selection == null)
            {
                // C. CREATE NEW ROW WITH NAME & DOB
                selection = new FinalSelection
                {
                    ApplicantId = dto.ApplicantId,
                    Name = app.Name,  // Copy Name from Applicant Table
                    DOB = app.DOB,    // Copy DOB from Applicant Table
                    OfferedLPA = dto.Lpa,
                    HRStatus = "Pending"
                };
                _db.FinalSelection.Add(selection);
            }
            else
            {
                // D. UPDATE EXISTING ROW
                selection.OfferedLPA = dto.Lpa;
                // Ensure Name is up to date (optional)
                selection.Name = app.Name;
            }

            // Update main status
            app.Status = "Offer Pending";

            await _db.SaveChangesAsync();
            return Ok(new { message = "LPA Saved" });
        }



        // DTO to catch the Final Send Request
        public class OfferRequestDto
        {
            public int ApplicantId { get; set; }
            public decimal LPA { get; set; }
        }

        [HttpPost("send-offer")]
        public async Task<IActionResult> SendOffer([FromBody] OfferRequestDto dto)
        {
            var app = await _db.Applicants.FindAsync(dto.ApplicantId);
            if (app == null) return NotFound("Applicant not found");

            // 1. SALARY BREAKDOWN LOGIC (The Math)
            // Formula: LPA to Monthly Gross -> Breakdown
            decimal annualCTC = dto.LPA * 100000; // 5.5 -> 5,50,000
            decimal monthlyGross = annualCTC / 12;

            // Standard Industry Breakdown (Approximate)
            decimal basic = Math.Round(monthlyGross * 0.40m, 2); // 40% of Gross
            decimal hra = Math.Round(monthlyGross * 0.20m, 2);   // 20% of Gross
            decimal da = Math.Round(monthlyGross * 0.10m, 2);    // 10% of Gross
            decimal specialAllowance = Math.Round(monthlyGross - (basic + hra + da), 2); // Balancing figure

            // Deductions
            decimal pf = Math.Round(basic * 0.12m, 2); // 12% of Basic
            decimal profTax = 200; // Standard PT
            decimal totalDeductions = pf + profTax;

            decimal netSalary = monthlyGross - totalDeductions;

            // 2. Generate Professional Offer Letter HTML
            string subject = "Job Offer - Software Engineer - HR Management Inc.";
            string body = $@"
    <div style='font-family: Arial, sans-serif; color: #333;'>
        <h2>Congratulations {app.Name}!</h2>
        <p>We are delighted to extend this offer of employment for the position of <b>Software Engineer</b> at <b>HR Management Inc.</b></p>
        
        <p>Based on your performance in the interviews, we are pleased to offer you an annual <b>Cost to Company (CTC) of ₹{dto.LPA} Lakhs</b>.</p>
        
        <h3>Salary Breakdown (Monthly Estimate)</h3>
        <table border='1' cellpadding='10' cellspacing='0' style='border-collapse: collapse; width: 100%; max-width: 600px;'>
            <tr style='background-color: #f2f2f2;'><th>Component</th><th style='text-align:right;'>Amount (INR)</th></tr>
            <tr><td>Basic Salary</td><td style='text-align:right;'>{basic:N2}</td></tr>
            <tr><td>HRA (House Rent Allowance)</td><td style='text-align:right;'>{hra:N2}</td></tr>
            <tr><td>DA (Dearness Allowance)</td><td style='text-align:right;'>{da:N2}</td></tr>
            <tr><td>Special Allowance</td><td style='text-align:right;'>{specialAllowance:N2}</td></tr>
            <tr style='font-weight:bold; background-color: #e6f7ff;'><td>Gross Salary</td><td style='text-align:right;'>{monthlyGross:N2}</td></tr>
            <tr><td colspan='2'><b>Deductions</b></td></tr>
            <tr><td>Provident Fund (PF)</td><td style='text-align:right; color:red;'>-{pf:N2}</td></tr>
            <tr><td>Professional Tax</td><td style='text-align:right; color:red;'>-{profTax:N2}</td></tr>
            <tr style='background-color: #d4edda; font-size: 1.1em;'><th>Net Salary (In Hand)</th><th style='text-align:right;'>{netSalary:N2}</th></tr>
        </table>

        <p>Please reply to this email to accept this offer. We look forward to having you on our team!</p>
        <br>
        Regards,<br>
        <b>Human Resources Team</b>
    </div>";

            // 3. Send Email
            await _emailService.SendEmailAsync(app.Email, subject, body);

            // 4. Update Database Status
            app.Status = "Offer Sent";

            var finalSelection = await _db.FinalSelection.FirstOrDefaultAsync(f => f.ApplicantId == dto.ApplicantId);
            if (finalSelection != null)
            {
                finalSelection.HRStatus = "Offer Sent";
                finalSelection.OfferedLPA = dto.LPA; // Ensure final value is saved
            }

            await _db.SaveChangesAsync();

            return Ok(new { message = "Offer Letter Sent Successfully" });
        }











        [HttpPost("reject-final/{id}")]
        public async Task<IActionResult> RejectFinal(int id)
        {
            var app = await _db.Applicants.FindAsync(id);
            if (app == null) return NotFound("Applicant not found");

            // 1. Polite Professional Rejection Content
            string subject = "Update regarding your Final Interview";
            string body = $@"
    <div style='font-family: Arial, sans-serif; color: #333;'>
        <p>Dear {app.Name},</p>
        
        <p>Thank you for giving us the opportunity to consider you for employment. We have genuinely appreciated the time you spent meeting with our team and discussing your qualifications.</p>
        
        <p>It was a pleasure getting to know you. However, after careful consideration of your final round interview, we have decided to move forward with another candidate whose experience is slightly more aligned with our current specific needs for this role.</p>
        
        <p>This does not reflect on your skills or potential. We were impressed with your background, and we will keep your resume in our active file for future openings that may be a better fit.</p>
        
        <p>We wish you the very best in your career and job search.</p>
        <br>
        Sincerely,<br>
        <b>Talent Acquisition Team</b>
    </div>";

            // 2. Send Email
            try { await _emailService.SendEmailAsync(app.Email, subject, body); } catch { }

            // 3. Update Status
            app.Status = "Rejected";

            var finalSelection = await _db.FinalSelection.FirstOrDefaultAsync(f => f.ApplicantId == id);
            if (finalSelection != null) finalSelection.HRStatus = "Rejected";

            await _db.SaveChangesAsync();
            return Ok(new { message = "Final Rejection Sent" });
        }













    }
}
