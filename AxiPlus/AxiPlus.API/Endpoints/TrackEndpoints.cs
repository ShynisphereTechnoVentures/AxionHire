using AxiPlus.Application.DTOs.Tracks;
using AxiPlus.API.Filters;
using AxiPlus.Domain.Entities;
using AxiPlus.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System.Reflection;

namespace AxiPlus.API.Endpoints;

public static class TrackEndpoints
{
    /// <summary>
    /// Maps track endpoints for TrackEndpoints.
    /// </summary>
    public static void MapTrackEndpoints(
        this WebApplication app)
    {
        var group = app.MapGroup("/api/tracks");
        group.AddEndpointFilter<FunctionTraceEndpointFilter>();

        // CREATE TRACK
        group.MapPost("/", async (
            CreateTrackDto dto,
            AppDbContext context) =>
       {
           var name = dto.Name.Trim();
           var exists = await context.Tracks
               .AnyAsync(x => x.Name.ToLower() == name.ToLower());

           if (exists)
           {
               return Results.BadRequest("Track already exists.");
           }

           var track = new Track
           {
               Name = name,

               Level = dto.Level.Trim(),

               Priority = dto.Priority,

               TargetJobRoles = dto.TargetJobRoles.Trim(),

               CourseDuration = dto.CourseDuration.Trim(),

               IsActive = true,

               CreatedAt = DateTime.UtcNow,

               BatchPrefix = dto.BatchPrefix.Trim().ToUpperInvariant()

           };

           context.Tracks.Add(track);

           await context.SaveChangesAsync();

           return Results.Ok();
       }).RequireAuthorization(policy => policy.RequireRole("Admin", "SuperAdmin"));

        // GET TRACKS
        group.MapGet("/", async (
            AppDbContext context) =>
       {
           var tracks = await context.Tracks
               .OrderBy(x => x.Priority == 0 ? int.MaxValue : x.Priority)
               .ThenBy(x => x.Name)
               .Select(x => new TrackDto
               {
                   Id = x.Id,

                   Name = x.Name,

                   Level = x.Level,

                   Priority = x.Priority,

                   TargetJobRoles = x.TargetJobRoles,

                   CourseDuration = x.CourseDuration,

                   IsActive = x.IsActive,

                   BatchPrefix = x.BatchPrefix
               })
               .ToListAsync();

           return Results.Ok(tracks);
       });
    }
}
