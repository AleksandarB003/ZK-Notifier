using System.Globalization;

namespace Notifier.MockApi;

public static class ZkPage
{
    public static string Build(ZkSnapshot snapshot)
    {
        var items = string.Concat(snapshot.ItemIds.Select(id => $"<li>Zadatak #{id}</li>"));
        var date = snapshot.Today.ToString("dd.MM.yyyy.", CultureInfo.InvariantCulture);

        return $"""
            <!doctype html>
            <html lang="sr-Latn">
            <head>
              <meta charset="utf-8">
              <title>ZK demo</title>
            </head>
            <body>
              <h1>Zadaci kojima danas ističe rok: {snapshot.ItemIds.Count}</h1>
              <p>Datum na serveru: {date}</p>
              <ul>{items}</ul>
            </body>
            </html>
            """;
    }
}