using HR_API.Data;
using HR_API.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;

var builder = WebApplication.CreateBuilder(args);


builder.Services.AddControllers();


builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));


builder.Services.AddSingleton<OtpService>();
builder.Services.AddScoped<EmailService>();

// CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowLocalMVC", policy =>
    {
        policy
            .WithOrigins("https://localhost:7232") // Api URL
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

app.UseCors("AllowLocalMVC");

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();


// ? ENABLE STATIC FILES FOR RESUME VIEWING
var resumePath = Path.Combine(
    builder.Configuration["ResumeSettings:RootPath"],
    builder.Configuration["ResumeSettings:ResumeFolder"]
);

// EX: C:\Users\mersa\Documents\Path\Resumefile
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(resumePath),
    RequestPath = "/Resumefile"   // final URL: https://localhost:7232/Resumefile/file.pdf
});


app.UseAuthorization();

app.MapControllers();

app.Run();
