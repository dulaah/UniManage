using Microsoft.AspNetCore.Identity;
using UniManage.Models;

namespace UniManage.Data
{
    public static class SeedData
    {
        public static async Task InitializeAsync(IServiceProvider services)
        {
            var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
            var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();

            string[] roles = { "Admin", "Lecturer", "Student" };
            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                    await roleManager.CreateAsync(new IdentityRole(role));
            }

            if (await userManager.FindByEmailAsync("admin@unimanage.com") == null)
            {
                var admin = new ApplicationUser
                {
                    UserName = "admin@unimanage.com",
                    Email = "admin@unimanage.com",
                    FullName = "System Admin",
                    Role = "Admin",
                    EmailConfirmed = true
                };
                await userManager.CreateAsync(admin, "Admin@123");
                await userManager.AddToRoleAsync(admin, "Admin");
            }

            if (await userManager.FindByEmailAsync("lecturer@unimanage.com") == null)
            {
                var lecturer = new ApplicationUser
                {
                    UserName = "lecturer@unimanage.com",
                    Email = "lecturer@unimanage.com",
                    FullName = "Dr. John Smith",
                    Role = "Lecturer",
                    EmailConfirmed = true
                };
                await userManager.CreateAsync(lecturer, "Lecturer@123");
                await userManager.AddToRoleAsync(lecturer, "Lecturer");
            }

            if (await userManager.FindByEmailAsync("student@unimanage.com") == null)
            {
                var student = new ApplicationUser
                {
                    UserName = "student@unimanage.com",
                    Email = "student@unimanage.com",
                    FullName = "Jane Doe",
                    Role = "Student",
                    EmailConfirmed = true
                };
                await userManager.CreateAsync(student, "Student@123");
                await userManager.AddToRoleAsync(student, "Student");
            }
        }
    }
}