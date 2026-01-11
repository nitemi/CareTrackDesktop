using CareTrackDesktop.Data;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System.Net.Http;
using System.Net.Http.Json;

namespace CareTrackDesktop.Api
{
    public class LocalApi
    {
        private IHost? _apiHost;
        private readonly HttpClient _httpClient = new HttpClient();
        private readonly string _remoteTransactionUrl = "https://caretrackkhealth-001-site1.site4future.com";
        private readonly string _remoteUserUrl = "https://caretrackkhealth-001-site1.site4future.com/api/Authentication/login";

        public async Task StartAsync()
        {
            var builder = WebApplication.CreateBuilder();

            // Increase form limits for logo uploads
            builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(options =>
            {
                options.MultipartBodyLengthLimit = 10 * 1024 * 1024; // 10MB
            });

            // Enable CORS for WebView2 (app.local)
            builder.Services.AddCors(options =>
            {
                options.AddPolicy("AllowWebView2", policy =>
                {
                    policy.WithOrigins("https://app.local")
                          .AllowAnyMethod()
                          .AllowAnyHeader();
                });
            });

            builder.WebHost.UseUrls("http://localhost:5000");

            var app = builder.Build();

            app.UseCors("AllowWebView2");

            // Login endpoint
            app.MapPost("/api/Authentication/login", (User loginUser) =>
            {
                using var db = new AppDbContext();
                var user = db.Users.FirstOrDefault(u =>
                    (u.UserId == loginUser.UserId || u.Email == loginUser.UserId) &&
                    u.Password == loginUser.Password);

                if (user != null)
                {
                    return Results.Ok(new { token = "offline-mode-token", user = user });
                }
                return Results.BadRequest("Invalid credentials");
            });

            // Dashboard Overview
            app.MapGet("/api/Dashboards/Overview", () => 
            {
                using var db = new AppDbContext();
                return new[]
                {
                    new { id = 1, title = "Total Doctors", activeCount = db.Doctors.Count(), inactiveCount = 0 },
                    new { id = 2, title = "Total Nurses", activeCount = db.Nurses.Count(), inactiveCount = 0 },
                    new { id = 3, title = "Total Patients", activeCount = db.Patients.Count(), inactiveCount = 0 },
                    new { id = 4, title = "Available Beds", activeCount = 10, inactiveCount = 2 }
                };
            });

            // Register endpoint (Handling multipart/form-data for offline)
            app.MapPost("/api/Authentication/Onboarding", async (HttpRequest request) =>
            {
                try 
                {
                    using var db = new AppDbContext();
                    var form = await request.ReadFormAsync();
                    
                    var email = form["email"].ToString();
                    var password = form["password"].ToString();
                    var hospitalName = form["Hospitalname"].ToString();
                    var phoneNumber = form["PhoneNumber"].ToString();

                    if (string.IsNullOrEmpty(email)) return Results.BadRequest("Email is required");

                    if (db.Users.Any(u => u.Email == email))
                        return Results.BadRequest("User already exists");

                    var newUser = new User
                    {
                        Email = email,
                        Password = password,
                        HospitalName = hospitalName,
                        PhoneNumber = phoneNumber,
                        UserId = email // Use email as default ID for offline
                    };

                    db.Users.Add(newUser);
                    db.SaveChanges();
                    
                    return Results.Ok(newUser);
                }
                catch (Exception ex)
                {
                    return Results.Problem(ex.Message);
                }
            });

            // Patients
            app.MapGet("/api/Dashboards/PatientDetails", () => 
            {
                using var db = new AppDbContext();
                return db.Patients.ToList();
            });

            app.MapPost("/api/Dashboards/PatientDetails", (Patient p) => 
            {
                using var db = new AppDbContext();
                db.Patients.Add(p);
                db.SaveChanges();
                return Results.Ok(p);
            });

            // Doctors
            app.MapGet("/api/Doctors", () => 
            {
                using var db = new AppDbContext();
                return db.Doctors.ToList();
            });
            
            // Nurses
            app.MapGet("/api/Nurses", () => 
            {
                using var db = new AppDbContext();
                return db.Nurses.ToList();
            });

            // Transactions
            app.MapGet("/api/transactions", () => 
            {
                using var db = new AppDbContext();
                return db.Transactions.ToList();
            });

            app.MapPost("/api/transactions", (Transaction t) =>
            {
                using var db = new AppDbContext();
                db.Transactions.Add(t);
                db.SaveChanges();
                return Results.Ok(t);
            });

            await app.StartAsync();

            _apiHost = app; // WebApplication implements IHost

            // Start background sync loop
            _ = Task.Run(SyncLoop);
        }

        //    public async Task StartAsync()
        //    {
        //        _apiHost = Host.CreateDefaultBuilder()
        //            .ConfigureWebHostDefaults(webBuilder =>
        //            {
        //    webBuilder.UseKestrel()
        //              .UseUrls("http://localhost:5000")
        //              .Configure(app =>
        //              {
        //                  var db = new AppDbContext();

        //                  // Login endpoint
        //                  app.MapPost("/api/login", (User loginUser) =>
        //                  {
        //                      var user = db.Users.FirstOrDefault(u =>
        //                          u.Username == loginUser.Username &&
        //                          u.PasswordHash == loginUser.PasswordHash);

        //                      return user != null ? Results.Ok(user) : Results.BadRequest("Invalid credentials");
        //                  });

        //                  // Register endpoint
        //                  app.MapPost("/api/register", (User newUser) =>
        //                  {
        //                      if (db.Users.Any(u => u.Username == newUser.Username))
        //                          return Results.BadRequest("User exists");

        //                      db.Users.Add(newUser);
        //                      db.SaveChanges();
        //                      return Results.Ok(newUser);
        //                  });

        //                  // Transactions
        //                  app.MapGet("/api/transactions", () => db.Transactions.ToList());
        //                  app.MapPost("/api/transactions", (Transaction t) =>
        //                  {
        //                      db.Transactions.Add(t);
        //                      db.SaveChanges();
        //                      return Results.Ok(t);
        //                  });
        //              });
        //})
        //.Build();


        //        await _apiHost.StartAsync();

        //        // Start background sync loop
        //        _ = Task.Run(SyncLoop);
        //    }

        private async Task SyncLoop()
        {
            while (true)
            {
                try
                {
                    var db = new AppDbContext();

                    // Sync transactions
                    var unsynced = db.Transactions.Where(t => !t.IsSynced).ToList();
                    foreach (var t in unsynced)
                    {
                        var response = await _httpClient.PostAsJsonAsync(_remoteTransactionUrl, t);
                        if (response.IsSuccessStatusCode)
                        {
                            t.IsSynced = true;
                            db.SaveChanges();
                        }
                    }

                    // Optional: sync users
                    var users = db.Users.ToList();
                    foreach (var u in users)
                    {
                        await _httpClient.PostAsJsonAsync(_remoteUserUrl, u);
                    }
                }
                catch
                {
                    // ignore, retry next cycle
                }

                await Task.Delay(5 * 60 * 1000); // 5 minutes
            }
        }

        public async Task StopAsync()
        {
            if (_apiHost is not null)
                await _apiHost.StopAsync();
        }
    }
}










































//using CareTrackDesktop.Data;
//using System;
//using System.Collections.Generic;
//using System.Linq;
//using System.Net.Http;
//using System.Text;
//using System.Threading.Tasks;

//namespace CareTrackDesktop.Api
//{
//    public class LocalApi
//    {
//        private IHost? _apiHost;
//        private readonly HttpClient _httpClient = new HttpClient();
//        private readonly string _remoteUrl = "https://caretrackkhealth-001-site1.site4future.com/api/transactions";

//        public void Start()
//        {
//            _apiHost = Host.CreateDefaultBuilder()
//                .ConfigureWebHostDefaults(webBuilder =>
//                {
//                    webBuilder.UseUrls("http://localhost:5000");
//                    webBuilder.Configure(app =>
//                    {
//                        var db = new AppDbContext();

//                        // Login
//                        app.MapPost("/api/login", (User loginUser) =>
//                        {
//                            var user = db.Users.FirstOrDefault(u => u.Username == loginUser.Username && u.PasswordHash == loginUser.PasswordHash);
//                            return user != null ? Results.Ok(user) : Results.BadRequest("Invalid credentials");
//                        });

//                        // Register
//                        app.MapPost("/api/register", (User newUser) =>
//                        {
//                            if (db.Users.Any(u => u.Username == newUser.Username))
//                                return Results.BadRequest("User already exists");

//                            db.Users.Add(newUser);
//                            db.SaveChanges();
//                            return Results.Ok(newUser);
//                        });

//                        // Transactions
//                        app.MapGet("/api/transactions", () => db.Transactions.ToList());
//                        app.MapPost("/api/transactions", (Transaction t) =>
//                        {
//                            db.Transactions.Add(t);
//                            db.SaveChanges();
//                            return Results.Ok(t);
//                        });
//                    });
//                })
//                    .Build();

//            _apiHost.StartAsync();

//            // Start background sync
//            Task.Run(() => SyncLoop());
//        }

//        private async Task SyncLoop()
//        {
//            while (true)
//            {
//                try
//                {
//                    var db = new AppDbContext();
//                    var unsynced = db.Transactions.Where(t => !t.IsSynced).ToList();

//                    foreach (var t in unsynced)
//                    {
//                        var response = await _httpClient.PostAsJsonAsync(_remoteUrl, t);
//                        if (response.IsSuccessStatusCode)
//                        {
//                            t.IsSynced = true;
//                            db.SaveChanges();
//                        }
//                    }
//                }
//                catch
//                {
//                    // ignore errors, will retry next cycle
//                }

//                await Task.Delay(5 * 60 * 1000); // retry every 5 minutes
//            }
//        }
//    }
//}