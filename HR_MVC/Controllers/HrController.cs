using HR_MVC.Models; // Ensure you have this for ApplicantViewModel
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Net.Http.Headers;

namespace HRManagement.Web.Controllers
{
    [Authorize] 
    public class HrController : Controller
    {
        // 1. Declare the HttpClient field
        private readonly HttpClient _client;

        // 2. Initialize it in the Constructor
        public HrController(IHttpClientFactory factory)
        {
            _client = factory.CreateClient("HRApi");
        }

        [Authorize(Roles = "HR,TeamLeader,ProjectManager")]
        public IActionResult Home()
        {
            return View();
        }


        // 3. Action to View the List (Only "New" people)
        [Authorize(Roles = "HR")]
        [HttpGet]
        public async Task<IActionResult> NewApplications()
        {
            // Get the JWT token from the cookie
            var token = Request.Cookies["HRAuthToken"];

            // Attach the token to the request header
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            // Call the API to get ONLY 'New' status people
            // Make sure your API is running and this endpoint exists
            var response = await _client.GetAsync("application/list/New");

            if (response.IsSuccessStatusCode)
            {
                var data = await response.Content.ReadFromJsonAsync<List<JobApplicationViewModel>>();
                return View(data);
            }

            // If API fails or no data, return empty list
            return View(new List<JobApplicationViewModel>());
        }


        // 4. Action to Reject

        [HttpPost]
        public async Task<IActionResult> RejectAction(int id)
        {
            var token = Request.Cookies["HRAuthToken"];
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            // Call the API reject endpoint
            var response = await _client.PostAsync($"application/reject/{id}", null);

            if (response.IsSuccessStatusCode)
            {
                return Ok(new { success = true });
            }
            return BadRequest(new { success = false });
        }




        // 1. Action to Promote (Select Button Logic)
       
        [HttpPost]
        public async Task<IActionResult> SelectAction(int id)
        {
            var token = Request.Cookies["HRAuthToken"];
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            // Call the API endpoint we just created
            var response = await _client.PostAsync($"application/promote-to-l1/{id}", null);

            if (response.IsSuccessStatusCode)
            {
                return Ok(new { success = true });
            }
            return BadRequest(new { success = false });
        }



        // 2. Action to Load "Shortlist L1" Page
        [Authorize(Roles = "HR,TeamLeader")]
        [HttpGet]
        public async Task<IActionResult> ShortlistL1()
        {
            var token = Request.Cookies["HRAuthToken"];
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            // Fetch only people with status "L1"
            var response = await _client.GetAsync("application/list/L1");

            if (response.IsSuccessStatusCode)
            {
                var data = await response.Content.ReadFromJsonAsync<List<JobApplicationViewModel>>();
                return View(data);
            }
            return View(new List<JobApplicationViewModel>());
        }





        // Ensure this is at the top

        // ... inside the class ...
        [Authorize(Roles = "HR,TeamLeader")]
        [HttpPost]
    public async Task<IActionResult> ScheduleAction([FromBody] ScheduleInterviewDto dto)
    {
        var token = Request.Cookies["HRAuthToken"];
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // We send the MVC DTO, but the API receives it as JSON, 
        // so the API understands it perfectly fine.
        var response = await _client.PostAsJsonAsync("application/schedule-l1", dto);

        if (response.IsSuccessStatusCode)
        {
            return Ok(new { success = true });
        }

        var msg = await response.Content.ReadAsStringAsync();
        return BadRequest(new { success = false, detail = msg });
    }






        [Authorize(Roles = "HR")]
        [HttpPost]
        public async Task<IActionResult> RejectL1Action(int id)
        {
            var token = Request.Cookies["HRAuthToken"];
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            // Call the API endpoint
            var response = await _client.PostAsync($"application/reject-l1/{id}", null);

            if (response.IsSuccessStatusCode)
            {
                return Ok(new { success = true });
            }

            return BadRequest(new { success = false, detail = "Failed to reject candidate." });
        }




        [HttpPost]
        public async Task<IActionResult> FeedbackAction([FromBody] FeedbackDto dto)
        {
            var token = Request.Cookies["HRAuthToken"];
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            var response = await _client.PostAsJsonAsync("application/submit-feedback", dto);

            if (response.IsSuccessStatusCode)
            {
                return Ok(new { success = true });
            }

            var msg = await response.Content.ReadAsStringAsync();
            return BadRequest(new { success = false, detail = msg });
        }






        [HttpPost]
        public async Task<IActionResult> PromoteToL2Action(int id)
        {
            var token = Request.Cookies["HRAuthToken"];
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            var response = await _client.PostAsync($"application/promote-to-l2/{id}", null);

            if (response.IsSuccessStatusCode)
            {
                return Ok(new { success = true });
            }

            var msg = await response.Content.ReadAsStringAsync();
            return BadRequest(new { success = false, detail = msg });
        }





        [Authorize(Roles = "HR,ProjectManager")]
        [HttpGet]
        public async Task<IActionResult> ShortlistL2()
        {
            var token = Request.Cookies["HRAuthToken"];
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            var response = await _client.GetAsync("application/list/L2");
            if (response.IsSuccessStatusCode)
            {
                var data = await response.Content.ReadFromJsonAsync<List<JobApplicationViewModel>>();
                return View(data);
            }
            return View(new List<JobApplicationViewModel>());
        }


        [Authorize(Roles = "HR,ProjectManager")]
        [HttpPost]
        public async Task<IActionResult> ScheduleL2Action([FromBody] ScheduleInterviewDto dto)
        {
            var token = Request.Cookies["HRAuthToken"];
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            var response = await _client.PostAsJsonAsync("application/schedule-l2", dto);
            return response.IsSuccessStatusCode ? Ok(new { success = true }) : BadRequest(new { success = false, detail = await response.Content.ReadAsStringAsync() });
        }

        [HttpPost]
        public async Task<IActionResult> FeedbackL2Action([FromBody] FeedbackDto dto)
        {
            var token = Request.Cookies["HRAuthToken"];
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            var response = await _client.PostAsJsonAsync("application/submit-feedback-l2", dto);
            return response.IsSuccessStatusCode ? Ok(new { success = true }) : BadRequest();
        }

        [Authorize(Roles = "HR")]
        [HttpPost]
        public async Task<IActionResult> RejectL2Action(int id)
        {
            var token = Request.Cookies["HRAuthToken"];
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            var response = await _client.PostAsync($"application/reject-l2/{id}", null);
            return response.IsSuccessStatusCode ? Ok(new { success = true }) : BadRequest();
        }

        [HttpPost]
        public async Task<IActionResult> PromoteToFinalAction(int id)
        {
            var token = Request.Cookies["HRAuthToken"];
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            var response = await _client.PostAsync($"application/promote-to-final/{id}", null);
            return response.IsSuccessStatusCode ? Ok(new { success = true }) : BadRequest();
        }



        [Authorize(Roles = "HR")]
        [HttpGet]
        public async Task<IActionResult> FinalResult()
        {
            var token = Request.Cookies["HRAuthToken"];
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            var response = await _client.GetAsync("application/final-list");
            if (response.IsSuccessStatusCode)
            {
                var data = await response.Content.ReadFromJsonAsync<List<HR_MVC.Models.FinalRoundViewModel>>();
                return View(data);
            }
            return View(new List<HR_MVC.Models.FinalRoundViewModel>());
        }

        [HttpPost]
        public async Task<IActionResult> SaveLpaAction(int id, decimal lpa)
        {
            var token = Request.Cookies["HRAuthToken"];
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            var payload = new { ApplicantId = id, Lpa = lpa };
            var response = await _client.PostAsJsonAsync("application/save-lpa", payload);

            return response.IsSuccessStatusCode ? Ok(new { success = true }) : BadRequest();
        }



        [Authorize(Roles = "HR")]
        [HttpPost]
        public async Task<IActionResult> SendOfferAction(int id, decimal lpa)
        {
            var token = Request.Cookies["HRAuthToken"];
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            // Create the payload
            var payload = new { ApplicantId = id, LPA = lpa };

            // Send to API
            var response = await _client.PostAsJsonAsync("application/send-offer", payload);

            if (response.IsSuccessStatusCode)
            {
                return Ok(new { success = true });
            }

            // Read the actual error from the API (e.g., "Applicant not found")
            var errorJson = await response.Content.ReadAsStringAsync();
            return BadRequest(new { success = false, detail = errorJson });
        }

        [HttpPost]
        public async Task<IActionResult> RejectFinalAction(int id)
        {
            var token = Request.Cookies["HRAuthToken"];
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            var response = await _client.PostAsync($"application/reject-final/{id}", null);

            return response.IsSuccessStatusCode ? Ok(new { success = true }) : BadRequest();
        }



    }
}