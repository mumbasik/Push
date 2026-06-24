using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using WebPush;

namespace Push
{
    public class Program
    {
        



        public class User
        {
            public int Id { get; set; }
            public string Name { get; set; } 


            public string Email { get; set; }



            public List<PushSubscriptionEntity> Subscriptions { get; set; } 
        }

        public class PushSubscriptionEntity
        {




            public int Id { get; set; }
            public int UserId { get; set; }

            public string Endpoint { get; set; } 
            public string P256dh { get; set; } 


            public string Auth { get; set; } 
        }

        public class AppDbContext : DbContext
        {
            public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }



            public DbSet<User> Users => Set<User>();



            public DbSet<PushSubscriptionEntity> PushSubscriptions => Set<PushSubscriptionEntity>();
        }







      
        public record CreateUserDto(
            [Required] string Name,


            [Required][EmailAddress] string Email
        );

        public record SubscribeDto(
            [Required] int UserId,

            [Required] string Endpoint,
            [Required] string P256dh,

            [Required] string Auth
        );

        public record NotificationPayload(string Title, string Message);

        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            
            builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlite("Data Source=pushnotifications.db"));



            builder.Services.AddLogging();

            var vapidKeys = VapidHelper.GenerateVapidKeys();

            const string VapidPublicKey = "BJn0S_kS6z67C7xXj9mB_H1nN9q99y9v6N_9g8M9FN8g9vN_xX9v_f8b9vN8g9vN_xX9v_f8b9vN8g9vN_xX9wA";
            const string VapidPrivateKey = "ANb0H0_X_fNf1m4N87q_qG8Vb9wR_7M_b93vM9fN8g8=";




            const string VapidSubject = "mailto:cinema_admin@test.com";

            var app = builder.Build();


          
            using (var scope = app.Services.CreateScope())
            {
                scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.EnsureCreated();
            }

            app.UseDefaultFiles(); 

            app.UseStaticFiles();

         
            async Task SendPushAsync(PushSubscriptionEntity sub, string payload, ILogger logger)
            {
                var pushSubscription = new PushSubscription(sub.Endpoint, sub.P256dh, sub.Auth);
                var vapidDetails = new VapidDetails(VapidSubject, VapidPublicKey, VapidPrivateKey);




                var webPushClient = new WebPushClient();

                try
                {
                    await webPushClient.SendNotificationAsync(pushSubscription, payload, vapidDetails);


                    logger.LogInformation("Notification sent to: {Endpoint}", sub.Endpoint);
                }
                catch (WebPushException ex)
                {
                    logger.LogError(ex, "Error sending push notification. Status: {StatusCode}", ex.StatusCode);




                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Unexpected error while working with Web Push API.");
                }
            }

           
            app.MapPost("/api/users", async (CreateUserDto dto, AppDbContext db, ILogger<Program> logger) =>
            {


                if (await db.Users.AnyAsync(u => u.Email == dto.Email))
                {
                    logger.LogWarning("Attempt to register duplicate Email: {Email}", dto.Email);





                    return Results.BadRequest("Email is already taken.");
                }

                var user = new User { Name = dto.Name, Email = dto.Email };


                db.Users.Add(user);
                await db.SaveChangesAsync();

                logger.LogInformation("Created new user: {Email} with ID {Id}", user.Email, user.Id);



                return Results.Ok(user);
            });

           
            app.MapPost("/api/push/subscribe", async (SubscribeDto dto, AppDbContext db, ILogger<Program> logger) =>
            {
                var userExists = await db.Users.AnyAsync(u => u.Id == dto.UserId);


                if (!userExists){



                    return Results.NotFound("User not found.");
                }

                
                var existingSub = await db.PushSubscriptions.FirstOrDefaultAsync(s => s.Endpoint == dto.Endpoint);

                if (existingSub == null)
                {
                    var sub = new PushSubscriptionEntity
                    {
                        UserId = dto.UserId,

                        Endpoint = dto.Endpoint,
                        P256dh = dto.P256dh,
                        Auth = dto.Auth
                    };
                    db.PushSubscriptions.Add(sub);


                    await db.SaveChangesAsync();
                    logger.LogInformation("User {UserId} successfully subscribed to push notifications.", dto.UserId);
                }



                return Results.Ok(new { message = "Subscription successfully created." });
            });

           
            app.MapPost("/api/push/send/{userId:int}", async (int userId, NotificationPayload payload, AppDbContext db, ILogger<Program> logger) =>
            {



                var subs = await db.PushSubscriptions.Where(s => s.UserId == userId).ToListAsync();
                if (!subs.Any()){
                    return Results.BadRequest("User has no active push subscriptions.");
                }

                string jsonPayload = System.Text.Json.JsonSerializer.Serialize(payload);




                foreach (var sub in subs)
                {
                    await SendPushAsync(sub, jsonPayload, logger);
                }



                return Results.Ok($"Started sending {subs.Count} notifications to user {userId}.");
            });

           
            app.MapPost("/api/push/broadcast", async (NotificationPayload payload, AppDbContext db, ILogger<Program> logger) =>
            {
                var subs = await db.PushSubscriptions.ToListAsync();



                if (!subs.Any()) {
                    return Results.Ok("No active subscribers for broadcast.");
                }

                string jsonPayload = System.Text.Json.JsonSerializer.Serialize(payload);



                foreach (var sub in subs)
                {
                    await SendPushAsync(sub, jsonPayload, logger);
                }



                return Results.Ok($"Broadcast started for {subs.Count} devices.");
            });

           
            app.MapGet("/api/push/vapid-public-key", () => Results.Ok(new { publicKey = VapidPublicKey }));

            app.Run();
        }
    }
}
