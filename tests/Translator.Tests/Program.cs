using System.Net;
using System.Text;
using Translator.Core;

var en = new Dil("en", "İngilizce");
var tr = new Dil("tr", "Türkçe");
var testler = new (string Ad, Func<Task> Calistir)[]
{
    ("Başarılı çeviri, URL kodlaması ve HTML karakterleri", async () =>
    {
        using var client = new HttpClient(new SahteSunucu((istek, _) =>
        {
            Esit("https://api.mymemory.translated.net/get?q=A%20%26%20B&langpair=en%7Ctr",
                istek.RequestUri!.AbsoluteUri);
            return Task.FromResult(Json("""{"responseStatus":200,"responseData":{"translatedText":"A &amp; B "}}"""));
        }));
        Esit("A & B", await new CeviriServisi(client).CevirAsync(" A & B ", en, tr));
    }),
    ("Boş metin isteği sunucuya gönderilmez", () => GirdiHatasi("  ", tr, "Enter some text")),
    ("Aynı dil isteği sunucuya gönderilmez", () => GirdiHatasi("Hello", en, "Choose different source and target languages")),
    ("500 bayt sınırı UTF-8 üzerinden hesaplanır", async () =>
    {
        Esit<string?>(null, CeviriServisi.GirdiyiDogrula(new string('ş', 250), en, tr));
        await GirdiHatasi(new string('ş', 251), tr, "exceeds 500 bytes");
    }),
    ("Ağ hatası", () => HataBekle(
        (_, _) => throw new HttpRequestException("Ağ kapalı"), "Check your internet connection")),
    ("Zaman aşımı", () => HataBekle(
        (_, _) => throw new TaskCanceledException("Zaman aşımı"), "timed out")),
    ("HTTP 503", () => HataBekle(
        (_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)), "is unavailable")),
    ("HTTP 429", () => HataBekle(
        (_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.TooManyRequests)), "usage limit")),
    ("JSON içindeki kota hatası", () => HataBekle(
        (_, _) => Task.FromResult(Json("""{"responseStatus":"429","responseData":null}""")), "usage limit")),
    ("Bozuk JSON", () => HataBekle(
        (_, _) => Task.FromResult(Json("invalid")), "could not be read")),
    ("Eksik çeviri", () => HataBekle(
        (_, _) => Task.FromResult(Json("""{"responseStatus":200,"responseData":{}}""")), "returned no translation")),
    ("İstek iptal edilebilir", async () =>
    {
        using var kaynak = new CancellationTokenSource();
        using var client = new HttpClient(new SahteSunucu(async (_, iptal) =>
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, iptal);
            throw new InvalidOperationException("İptal bekleniyordu.");
        }));
        Task<string> ceviri = new CeviriServisi(client).CevirAsync("Hello", en, tr, kaynak.Token);
        await kaynak.CancelAsync();
        try
        {
            await ceviri;
        }
        catch (OperationCanceledException)
        {
            return;
        }
        throw new InvalidOperationException("İstek iptal edilmedi.");
    })
};

int basarili = 0;
foreach (var test in testler)
{
    try
    {
        await test.Calistir();
        Console.WriteLine($"[OK] {test.Ad}");
        basarili++;
    }
    catch (Exception hata)
    {
        Console.Error.WriteLine($"[HATA] {test.Ad}: {hata.Message}");
    }
}
Console.WriteLine($"{basarili}/{testler.Length} test başarılı.");
return basarili == testler.Length ? 0 : 1;

async Task GirdiHatasi(string metin, Dil hedef, string beklenen)
{
    using var client = new HttpClient(new SahteSunucu((_, _) =>
        throw new InvalidOperationException("Geçersiz girdi için HTTP isteği gönderildi.")));
    await MesajiDogrula(() => new CeviriServisi(client).CevirAsync(metin, en, hedef), beklenen);
}

async Task HataBekle(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> yanit, string beklenen)
{
    using var client = new HttpClient(new SahteSunucu(yanit));
    await MesajiDogrula(() => new CeviriServisi(client).CevirAsync("Hello", en, tr), beklenen);
}

static async Task MesajiDogrula(Func<Task<string>> cevir, string beklenen)
{
    try
    {
        await cevir();
    }
    catch (CeviriHatasi hata) when (hata.Message.Contains(beklenen, StringComparison.Ordinal))
    {
        return;
    }
    throw new InvalidOperationException($"Beklenen hata mesajı: {beklenen}");
}

static HttpResponseMessage Json(string icerik) =>
    new(HttpStatusCode.OK) { Content = new StringContent(icerik, Encoding.UTF8, "application/json") };

static void Esit<T>(T beklenen, T gercek)
{
    if (!EqualityComparer<T>.Default.Equals(beklenen, gercek))
        throw new InvalidOperationException($"Beklenen: {beklenen}, alınan: {gercek}");
}

sealed class SahteSunucu(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> yanit)
    : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage istek, CancellationToken iptal) =>
        yanit(istek, iptal);
}
