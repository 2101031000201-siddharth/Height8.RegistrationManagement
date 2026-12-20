
using Height8.RegistrationManagement.Models;
using Microsoft.EntityFrameworkCore;

namespace Height8.RegistrationManagement.Data
{
    public static class DbSeeder
    {
        public static async Task SeedStatesAndCitiesAsync(
            ApplicationDbContext context)
        {
            // Check whether states already exist
            if (await context.States.AnyAsync())
            {
                return;
            }

            var states = new List<State>
            {
                new State
                {
                    Name = "Gujarat",
                    Cities = new List<City>
                    {
                        new City { Name = "Ahmedabad" },
                        new City { Name = "Surat" },
                        new City { Name = "Vadodara" },
                        new City { Name = "Rajkot" }
                    }
                },
                new State
                {
                    Name = "Maharashtra",
                    Cities = new List<City>
                    {
                        new City { Name = "Mumbai" },
                        new City { Name = "Pune" },
                        new City { Name = "Nagpur" }
                    }
                },
                new State
                {
                    Name = "Rajasthan",
                    Cities = new List<City>
                    {
                        new City { Name = "Jaipur" },
                        new City { Name = "Udaipur" },
                        new City { Name = "Jodhpur" }
                    }
                }
            };

            await context.States.AddRangeAsync(states);
            await context.SaveChangesAsync();
        }
    }
}
