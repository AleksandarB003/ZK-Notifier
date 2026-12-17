using Notifier.MockApi;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<LicenceState>();
builder.Services.AddSingleton<AutoAddService>();

var app = builder.Build();

app.MapGet("/", () => Results.Ok(new
{
    name = "Licence Mock API",
    endpoints = new[]
    {
        "GET /api/notifications/licence",
        "GET /licence                        (lokalna demo HTML stranica za targetUrl)"
    },
    dev = new[]
    {
        "GET  /dev/licence/state",
        "POST /dev/licence/set            body: { \"itemIds\": [301,302], \"targetUrl\": \"https://...\" }",
        "POST /dev/licence/replace?remove=301&add=302",
        "POST /dev/licence/availability?available=false",
        "POST /dev/licence/autoadd?seconds=60&repeat=true   (svakih N sekundi dodaje novu licencu)",
        "POST /dev/licence/autoadd?enabled=false            (zaustavlja autoadd)",
        "POST /dev/reset"
    }
}));

// --- Lokalna demo stranica koju otvara klik na notifikaciju (targetUrl) ---
app.MapGet("/licence", (LicenceState state) =>
{
    var snapshot = state.Get();
    var refreshSeconds = ClientSettingsReader.GetRefreshIntervalSeconds();
    return Results.Content(LicencePage.Build(snapshot, refreshSeconds), "text/html; charset=utf-8");
});

// --- Zajednicki API ugovor (Licence deo) ---
app.MapGet("/api/notifications/licence", (LicenceState state) =>
{
    var snapshot = state.Get();

    if (!snapshot.Available)
        return Results.Json(new { error = "Servis je privremeno nedostupan (simulacija)." }, statusCode: 503);

    return Results.Ok(new NotificationResponse(
        snapshot.ItemIds.Count,
        snapshot.ItemIds,
        snapshot.TargetUrl));
});

// --- Dev rute za simulaciju (nisu deo ugovora) ---
app.MapGet("/dev/licence/state", (LicenceState state, AutoAddService autoAdd) =>
{
    var snapshot = state.Get();
    return Results.Ok(new
    {
        available = snapshot.Available,
        count = snapshot.ItemIds.Count,
        itemIds = snapshot.ItemIds,
        targetUrl = snapshot.TargetUrl,
        autoAddSeconds = autoAdd.ActiveSeconds,
        autoAddRepeat = autoAdd.Repeating
    });
});

// Automatsko dodavanje novih licenci (dev simulacija): svakih N sekundi ili jednom.
app.MapPost("/dev/licence/autoadd", (int? seconds, bool? repeat, bool? enabled, AutoAddService autoAdd) =>
{
    if (enabled == false)
    {
        autoAdd.Stop();
        return Results.Ok(new { autoAdd = false });
    }

    var interval = seconds ?? 60;
    if (interval < 1 || interval > 86400)
        return Results.BadRequest(new { error = "seconds mora biti izmedju 1 i 86400." });

    var repeating = repeat ?? true;
    autoAdd.Start(interval, repeating);
    return Results.Ok(new { autoAdd = true, seconds = interval, repeat = repeating });
});

app.MapPost("/dev/licence/set", (SetRequest? request, LicenceState state) =>
{
    if (request is null || (request.ItemIds is null && request.TargetUrl is null))
        return Results.BadRequest(new { error = "Posalji bar itemIds ili targetUrl." });

    state.Set(request.ItemIds, request.TargetUrl);
    var snapshot = state.Get();
    return Results.Ok(new
    {
        count = snapshot.ItemIds.Count,
        itemIds = snapshot.ItemIds,
        targetUrl = snapshot.TargetUrl
    });
});

app.MapPost("/dev/licence/replace", (long remove, long add, LicenceState state) =>
{
    var result = state.Replace(remove, add);
    return result switch
    {
        ReplaceResult.Ok => Results.Ok(new
        {
            removed = remove,
            added = add,
            state = state.Get()
        }),
        ReplaceResult.ItemNotFound => Results.Conflict(new { error = $"Stavka {remove} ne postoji u skupu." }),
        ReplaceResult.ItemAlreadyExists => Results.Conflict(new { error = $"Stavka {add} vec postoji u skupu." }),
        _ => Results.BadRequest(new { error = "remove i add moraju biti razliciti." })
    };
});

app.MapPost("/dev/licence/availability", (bool available, LicenceState state) =>
{
    state.SetAvailability(available);
    return Results.Ok(new { available });
});

app.MapPost("/dev/reset", (LicenceState state, AutoAddService autoAdd) =>
{
    autoAdd.Stop();
    state.Reset();
    return Results.Ok(new { reset = true });
});

app.Run();

public sealed record NotificationResponse(int Count, IReadOnlyList<long> ItemIds, string TargetUrl);

public sealed record SetRequest(IReadOnlyList<long>? ItemIds, string? TargetUrl);
