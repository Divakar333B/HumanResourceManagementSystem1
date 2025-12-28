 using HR_MVC.Models;
using Microsoft.AspNetCore.Mvc;
using System.Net.Http.Headers;

namespace HRManagement.Web.Controllers
{
    public class ApplicationController : Controller
    {
        private readonly HttpClient _client;

        public ApplicationController(IHttpClientFactory factory)
        {
            _client = factory.CreateClient("HRApi");
        }

        public IActionResult JobForm() => View();


        [HttpPost]
        public async Task<IActionResult> SendOtp([FromBody] JobApplicationViewModel model)
        {

            var response = await _client.PostAsJsonAsync("application/send-otp", new
            {

                model.Name,
                Dob = model.DOB,
                model.Email,
                model.Gender,
                model.ExperienceType,
                model.PassOutYear
            });

            var content = await response.Content.ReadFromJsonAsync<dynamic>();
            return StatusCode((int)response.StatusCode, content);
        }

        [HttpPost]
        public async Task<IActionResult> VerifyOtp([FromBody] OtpVerifyVM model)
        {
            var response = await _client.PostAsJsonAsync("application/verify-otp", model);
            var content = await response.Content.ReadFromJsonAsync<dynamic>();
            return StatusCode((int)response.StatusCode, content);
        }




        // This action receives the form (form-data) from the browser and forwards it to API submit endpoint
        [HttpPost]
        public async Task<IActionResult> Submit()
        {
            // read form data from the request
            var form = await Request.ReadFormAsync();

            var name = form["Name"].ToString();
            var dob = form["Dob"].ToString();
            var email = form["Email"].ToString();
            var gender = form["Gender"].ToString();
            var experienceType = form["ExperienceType"].ToString();
            var passOutYear = form["PassOutYear"].ToString();

            var file = form.Files.FirstOrDefault();

            var formData = new MultipartFormDataContent();

           
            formData.Add(new StringContent(name ?? string.Empty), "Name");
            formData.Add(new StringContent(dob ?? string.Empty), "Dob");
            formData.Add(new StringContent(email ?? string.Empty), "Email");
            formData.Add(new StringContent(gender ?? string.Empty), "Gender");
            formData.Add(new StringContent(experienceType ?? string.Empty), "ExperienceType");
            formData.Add(new StringContent(passOutYear ?? "0"), "PassOutYear");

            if (file != null && file.Length > 0)
            {
                var stream = file.OpenReadStream();
                var fileContent = new StreamContent(stream);
                fileContent.Headers.ContentDisposition = new ContentDispositionHeaderValue("form-data")
                {
                    Name = "resume",
                    FileName = file.FileName
                };
                if (!string.IsNullOrWhiteSpace(file.ContentType))
                    fileContent.Headers.ContentType = new MediaTypeHeaderValue(file.ContentType);
                formData.Add(fileContent, "resume", file.FileName);
            }

            var response = await _client.PostAsync("application/submit", formData);

            if (response.IsSuccessStatusCode)
            {
                // Return success so client-side JS can redirect
                return Ok(new { success = true });
            }

            var responseBody = await response.Content.ReadAsStringAsync();
            return StatusCode((int)response.StatusCode, new { success = false, detail = responseBody });
        }

        public IActionResult Success() => View();





















































    }
}
