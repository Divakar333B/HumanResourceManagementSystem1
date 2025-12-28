using Microsoft.AspNetCore.Mvc;
using HR_MVC.Models;
using System.Text.Json;
using System.Text;
using System.Net.Http.Headers;

namespace HRManagement.Web.Controllers
{
    public class AccountController : Controller
    {
        private readonly IHttpClientFactory _factory;
        public AccountController(IHttpClientFactory factory)
        {
            _factory = factory;
        }

        //[HttpGet]
        //public IActionResult Login(string returnUrl = null)
        //{
        //    ViewData["ReturnUrl"] = returnUrl;
        //    return View(new LoginViewModel());
        //}

        public IActionResult Login()
        {
           
            return View(new LoginViewModel());
        }
        [HttpPost]
        public async Task<IActionResult> Login(LoginViewModel model, string returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            if (!ModelState.IsValid) return View(model);

            var client = _factory.CreateClient("HRApi");

            var payload = new { Username = model.Username, Password = model.Password };
            var json = JsonSerializer.Serialize(payload);
            var res = await client.PostAsync("auth/login", new StringContent(json, Encoding.UTF8, "application/json"));

            if (!res.IsSuccessStatusCode)
            {
                var err = await res.Content.ReadFromJsonAsync<dynamic>().ConfigureAwait(false);
                ModelState.AddModelError("", err?.message ?? "Invalid credentials");
                return View(model);
            }

            var loginRes = await res.Content.ReadFromJsonAsync<LoginResponseDto>();

            // store token in http-only cookie
            Response.Cookies.Append("HRAuthToken", loginRes.Token, new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Lax,
                Expires = loginRes.ExpiresAt.ToUniversalTime()
            });

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            return RedirectToAction("Home", "Hr");
        }

        [HttpPost]
        public IActionResult Logout()
        {
            if (Request.Cookies.ContainsKey("HRAuthToken"))
            {
                Response.Cookies.Delete("HRAuthToken");
            }
            return RedirectToAction("Login");
        }

        // local DTO for reading login response
        private class LoginResponseDto
        {
            public string Token { get; set; }
            public DateTime ExpiresAt { get; set; }
        }
    }
}
