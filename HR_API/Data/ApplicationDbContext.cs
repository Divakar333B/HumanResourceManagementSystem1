using HR_API.Models;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;

namespace HR_API.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

        public DbSet<Applicant> Applicants { get; set; }
        public DbSet<Interview> Interviews { get; set; }
        public DbSet<FinalSelection> FinalSelection { get; set; }
    }

}
