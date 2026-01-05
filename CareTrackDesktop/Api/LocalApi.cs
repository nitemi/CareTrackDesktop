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
        private readonly string _remoteTransactionUrl = "https://caretrackkhealth-001-site1.site4future.com/api/transactions";
        private readonly string _remoteUserUrl = "https://caretrackkhealth-001-site1.site4future.com/api/users";

        public async Task StartAsync()
        {
            _apiHost = Host.CreateDefaultBuilder()
                .ConfigureWebHost(webBuilder =>
    {
        webBuilder.UseKestrel()
                  .UseUrls("http://localhost:5000")
                  .Configure(app =>
                  {
                      var db = new AppDbContext();

                      // Login endpoint
                      app.MapPost("/api/login", (User loginUser) =>
                      {
                          var user = db.Users.FirstOrDefault(u =>
                              u.Username == loginUser.Username &&
                              u.PasswordHash == loginUser.PasswordHash);

                          return user != null ? Results.Ok(user) : Results.BadRequest("Invalid credentials");
                      });

                      // Register endpoint
                      app.MapPost("/api/register", (User newUser) =>
                      {
                          if (db.Users.Any(u => u.Username == newUser.Username))
                              return Results.BadRequest("User exists");

                          db.Users.Add(newUser);
                          db.SaveChanges();
                          return Results.Ok(newUser);
                      });

                      // Transactions
                      app.MapGet("/api/transactions", () => db.Transactions.ToList());
                      app.MapPost("/api/transactions", (Transaction t) =>
                      {
                          db.Transactions.Add(t);
                          db.SaveChanges();
                          return Results.Ok(t);
                      });
                  });
    })
    .Build();


            await _apiHost.StartAsync();

            // Start background sync loop
            _ = Task.Run(SyncLoop);
        }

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