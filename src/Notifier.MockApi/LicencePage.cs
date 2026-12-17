namespace Notifier.MockApi;

/// <summary>
/// Lokalna HTML stranica koju mock služi na /licence, da bi klik na notifikaciju
/// (targetUrl) otvorio stranicu koja stvarno postoji umesto example.com placeholdera.
/// </summary>
public static class LicencePage
{
    public static string Build(LicenceSnapshot snapshot, int refreshSeconds)
    {
        var itemsHtml = snapshot.ItemIds.Count == 0
            ? """<p class="empty">Trenutno nema licenci koje ističu danas.</p>"""
            : """<div class="badges">"""
              + string.Join("", snapshot.ItemIds.Select(id => $"<span class=\"badge\">#{id}</span>"))
              + "</div>";

        var offlineHtml = snapshot.Available
            ? string.Empty
            : """<p class="offline">Simulirano stanje: servis je nedostupan (endpoint vraća 503).</p>""";

        return $$"""
        <!DOCTYPE html>
        <html lang="sr">
        <head>
          <meta charset="utf-8">
          <meta name="viewport" content="width=device-width, initial-scale=1">
          <meta http-equiv="refresh" content="{{refreshSeconds}}">
          <title>Licence: demo stranica</title>
          <style>
            :root { color-scheme: light; }
            * { box-sizing: border-box; }
            body {
              margin: 0;
              min-height: 100vh;
              display: grid;
              place-items: center;
              padding: 24px;
              font-family: "Segoe UI", system-ui, -apple-system, sans-serif;
              background: linear-gradient(135deg, #eff6ff 0%, #e0e7ff 100%);
              color: #0f172a;
            }
            .card {
              width: min(640px, 100%);
              background: #ffffff;
              border-radius: 18px;
              padding: 36px 40px;
              box-shadow: 0 20px 50px rgba(30, 41, 59, 0.18);
              border-top: 6px solid #2563eb;
            }
            .eyebrow {
              margin: 0 0 6px;
              font-size: 12px;
              font-weight: 700;
              letter-spacing: 0.12em;
              text-transform: uppercase;
              color: #2563eb;
            }
            h1 { margin: 0 0 8px; font-size: 26px; }
            .count {
              font-size: 64px;
              font-weight: 800;
              line-height: 1;
              color: #2563eb;
              margin: 10px 0 2px;
            }
            .subtitle { margin: 0 0 22px; color: #475569; }
            .badges { display: flex; flex-wrap: wrap; gap: 8px; margin-bottom: 22px; }
            .badge {
              padding: 6px 12px;
              border-radius: 999px;
              background: #dbeafe;
              color: #1e40af;
              font-weight: 700;
              font-size: 14px;
            }
            .empty { margin: 0 0 22px; color: #64748b; }
            .offline {
              margin: 0 0 18px;
              padding: 10px 14px;
              border-radius: 10px;
              background: #fee2e2;
              color: #991b1b;
              font-weight: 600;
            }
            .note {
              margin: 0;
              padding-top: 18px;
              border-top: 1px solid #e2e8f0;
              color: #64748b;
              font-size: 13px;
              line-height: 1.5;
            }
            .refresh-note {
              margin: 10px 0 0;
              color: #64748b;
              font-size: 13px;
              line-height: 1.5;
            }
            code { background: #f1f5f9; padding: 2px 6px; border-radius: 6px; }
          </style>
        </head>
        <body>
          <main class="card">
            <p class="eyebrow">Notifier.MockApi · demo stranica</p>
            <h1>Licence koje ističu danas</h1>
            <div class="count">{{snapshot.ItemIds.Count}}</div>
            <p class="subtitle">licenci u trenutnom skupu (mock podaci)</p>
            {{itemsHtml}}
            {{offlineHtml}}
            <p class="note">
              Ovo je lokalna demo stranica koju služi mock server na <code>GET /licence</code>.
              U pravoj aplikaciji ovo bi bila stranica Licence sa stvarnim podacima.
            </p>
            <p class="refresh-note">
              Stranica se osvežava svakih <strong>{{refreshSeconds}} s</strong>, koliko je podešeno kao
              interval provere u Licence Notifier aplikaciji (Podešavanja → Interval provere).
              Ako podešavanje nije sačuvano, koristi se podrazumevanih 60 s.
            </p>
          </main>
        </body>
        </html>
        """;
    }
}
