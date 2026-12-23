using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Notifier.MockApi;

public static class ZkEndpoints
{
    private const string TargetUrl = "http://localhost:5170/zk";

    public static void MapZkEndpoints(this IEndpointRouteBuilder app)
    {
        var state = new ZkState(() => DateTimeOffset.Now);

        app.MapGet("/api/notifications/zk", () =>
        {
            var snapshot = state.Get();

            if (!snapshot.Available)
                return Results.Json(new { error = "Servis je privremeno nedostupan (simulacija)." }, statusCode: 503);

            return Results.Ok(new NotificationResponse(snapshot.ItemIds.Count, snapshot.ItemIds, TargetUrl));
        });

        app.MapGet("/zk", () => Results.Content(ZkPage.Build(state.Get()), "text/html; charset=utf-8"));

        app.MapGet("/dev/zk/state", () => Results.Ok(state.Get()));

        app.MapPost("/dev/zk/add", () =>
        {
            state.AddTaskForToday();
            return Results.Ok(state.Get());
        });

        app.MapPost("/dev/zk/remove", (long id) =>
            state.Remove(id)
                ? Results.Ok(state.Get())
                : Results.NotFound(new { error = $"Zadatak {id} ne postoji." }));

        app.MapPost("/dev/zk/next-day", () =>
        {
            state.NextDay();
            return Results.Ok(state.Get());
        });

        app.MapPost("/dev/zk/availability", (bool available) =>
        {
            state.SetAvailability(available);
            return Results.Ok(state.Get());
        });

        app.MapPost("/dev/zk/reset", () =>
        {
            state.Reset();
            return Results.Ok(state.Get());
        });
    }
}