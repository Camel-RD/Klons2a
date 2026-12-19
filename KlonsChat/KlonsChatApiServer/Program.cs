using KlonsChatApiServer.Services;
using KlonsChatDb.Models;
using KlonsChatDto.Models;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Logging;
using Microsoft.IdentityModel.Tokens;
using System;
using System.Net;
using System.Text;
using System.Threading.RateLimiting;
using System.Threading.Tasks;

namespace KlonsChatApiServer
{
    /// <summary>
    /// Chat API server (ASP.NET minimal API, SQLite, SignalR): configuration (connection string, admin GUID, JWT and
    /// rate-limit settings), forwarded headers from the nginx proxy, CORS, per-IP rate limiting, JWT for the
    /// support app's SignalR connection, and the
    /// endpoints /items, /item, /updatedchats, /clearchat, /markchatanswered, /login, /signalhub. The REST endpoints
    /// need no token: a user is identified by its GUID in the request, support by the admin GUID.
    /// </summary>
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            var connectionString =
                builder.Configuration.GetConnectionString("ChatConnection") ??
                    throw new InvalidOperationException("Connection string 'ChatConnection' not found.");

            DbOps.AdminGuid = builder.Configuration.GetRequiredSection("Admin:AdminId").Value;
            UserManager.TokenConfig = builder.Configuration.GetRequiredSection("JwtConfig").Get<UserManager.JwtConfig>();
            UserManager.RateLimiter = builder.Configuration.GetRequiredSection("RateLimiter").Get<UserManager.RateLimiterConfig>();


            builder.Services.AddDbContext<KlonsqDbContext>(options =>
            {
                options.UseSqlite(connectionString);
                //options.ConfigureWarnings(w => w.Throw(RelationalEventId.MultipleCollectionIncludeWarning));
            });

            builder.Services.AddScoped<DbOps>();

            // Behind nginx every connection comes from localhost; take the client IP (used by the rate limiter)
            // and scheme from X-Forwarded-For / X-Forwarded-Proto. The defaults trust these headers only from
            // loopback addresses (127.0.0.0/8, ::1), so a client connecting directly cannot forge its IP.
            builder.Services.Configure<ForwardedHeadersOptions>(options =>
            {
                options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            });

            builder.Services.AddCors(options =>
            {
                options.AddPolicy("AllowAll", builder =>
                {
                    builder.AllowAnyHeader()
                        .AllowAnyMethod()
                        .AllowAnyOrigin();
                });

                options.AddPolicy("Restricted", builder =>
                {
                    builder.AllowAnyHeader()
                        .WithMethods("GET", "POST", "PUT", "DELETE")
                        .WithOrigins("http://localhost", "https://localhost", "https://zbks.eu")
                        .AllowCredentials();
                });
            });

            builder.Services.AddRateLimiter(options => {
                options.RejectionStatusCode = (int)HttpStatusCode.TooManyRequests;
                options.OnRejected = async (context, token) =>
                {
                    await context.HttpContext.Response.WriteAsync(
                        "Too many requests.Please try again later.");
                };
                options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
                    RateLimitPartition.GetFixedWindowLimiter(
                        partitionKey: httpContext.Connection.RemoteIpAddress.ToString(),
                        factory: _ => new FixedWindowRateLimiterOptions
                        {
                            QueueLimit = UserManager.RateLimiter.QueueLimit,
                            PermitLimit = UserManager.RateLimiter.PermitLimit,
                            Window = TimeSpan.FromSeconds(UserManager.RateLimiter.Window)
                        }));
            });


            builder.Services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
            }).AddJwtBearer(options =>
            {
                options.SaveToken = true;
                options.RequireHttpsMetadata = false;
                options.TokenValidationParameters = new TokenValidationParameters()
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidAudience = UserManager.TokenConfig.Audience,
                    ValidIssuer = UserManager.TokenConfig.Issuer,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(UserManager.TokenConfig.Secret))
                };
                // Hook the SignalR event to check for the token in the query string
                options.Events = new JwtBearerEvents
                {
                    OnMessageReceived = context =>
                    {
                        var accessToken = context.Request.Query["access_token"];
                        var path = context.HttpContext.Request.Path;
                        if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/signalhub"))
                        {
                            context.Token = accessToken;
                        }
                        return Task.CompletedTask;
                    },
                    OnTokenValidated = context =>
                    {
                        return Task.CompletedTask;
                    },
                    OnAuthenticationFailed = context =>
                    {

                        return Task.CompletedTask;
                    },

                };
            });

            // full token and personal data in authentication error logs: only while developing
            if (builder.Environment.IsDevelopment())
            {
                IdentityModelEventSource.ShowPII = true;
                IdentityModelEventSource.LogCompleteSecurityArtifact = true;
            }

            builder.Services.AddAuthorization();
            builder.Services.AddSignalR();

            var app = builder.Build();

            app.UseForwardedHeaders(); // first, so everything after it sees the real client IP
            app.UseCors("Restricted");
            if (UserManager.RateLimiter.Enabled)
                app.UseRateLimiter();
            app.UseAuthentication();
            app.UseAuthorization();

            app.MapGet("/items/{userguid}/{lastid}", async (
                string userguid, int lastid, DbOps dbops) =>
            {
                var ret = await dbops.GetItems(userguid, lastid);
                return ret;
            });

            app.MapPost("/item", async (
                [FromBody] AddItemRequest reqdata, DbOps dbops) =>
            {
                var ret = await dbops.AddItem(reqdata);
                return ret;
            });

            app.MapGet("/updatedchats/{userguid}", async (
                string userguid, DbOps dbops) =>
            {
                var ret = await dbops.GetUpdatedChats(userguid);
                return ret;
            });

            app.MapGet("/clearchat/{userguid}", async (
                string userguid, DbOps dbops) =>
            {
                var ret = await dbops.ClearChat(userguid);
                return ret;
            });

            app.MapPost("/markchatanswered", async (
                [FromBody] MarkChatAnsweredRequest reqdata, DbOps dbops) =>
            {
                var ret = await dbops.MarkChatAnswered(reqdata);
                return ret;
            });

            app.MapGet("/login/{userguid}", (string userguid) =>
            {
                if (userguid != DbOps.AdminGuid)
                    return Results.Forbid();
                var token = UserManager.GenerateToken(userguid);
                return Results.Ok(token);
            });

            app.MapHub<SignalHub>("/signalhub");

            app.Run();
        }
    }
}
