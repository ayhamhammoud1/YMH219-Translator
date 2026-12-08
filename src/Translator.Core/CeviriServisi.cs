using System.Net;
using System.Text;
using System.Text.Json;

namespace Translator.Core;

public sealed record Dil(string Kod, string Ad, bool SagdanSola = false)
{
    public override string ToString() => Ad;
}

public sealed class CeviriHatasi(string message, Exception? innerException = null)
    : Exception(message, innerException);

public sealed class CeviriServisi(HttpClient istemci)
{
    public const int BaytSiniri = 500;

    public async Task<string> CevirAsync(
        string metin, Dil kaynak, Dil hedef, CancellationToken iptal = default)
    {
        string? girdiHatasi = GirdiyiDogrula(metin, kaynak, hedef);
        if (girdiHatasi is not null)
            throw new CeviriHatasi(girdiHatasi);

        var dilCifti = Uri.EscapeDataString($"{kaynak.Kod}|{hedef.Kod}");
        var sorgu = Uri.EscapeDataString(metin.Trim());
        var adres = $"https://api.mymemory.translated.net/get?q={sorgu}&langpair={dilCifti}";

        try
        {
            using var yanit = await istemci.GetAsync(adres, iptal);
            if (yanit.StatusCode == HttpStatusCode.TooManyRequests)
                throw KotaHatasi();

            if (!yanit.IsSuccessStatusCode)
                throw new CeviriHatasi("The translation service is unavailable. Try again later.");

            await using var akis = await yanit.Content.ReadAsStreamAsync(iptal);
            using var belge = await JsonDocument.ParseAsync(akis, cancellationToken: iptal);
            return CeviriyiOku(belge.RootElement);
        }
        catch (HttpRequestException hata)
        {
            throw new CeviriHatasi("Unable to connect. Check your internet connection and try again.", hata);
        }
        catch (OperationCanceledException hata) when (!iptal.IsCancellationRequested)
        {
            throw new CeviriHatasi("The translation request timed out. Try again.", hata);
        }
        catch (JsonException hata)
        {
            throw new CeviriHatasi("The service response could not be read. Try again later.", hata);
        }
    }

    public static string? GirdiyiDogrula(string metin, Dil kaynak, Dil hedef)
    {
        if (string.IsNullOrWhiteSpace(metin))
            return "Enter some text to translate.";
        if (kaynak.Kod == hedef.Kod)
            return "Choose different source and target languages.";
        if (Encoding.UTF8.GetByteCount(metin.Trim()) > BaytSiniri)
            return $"The text exceeds {BaytSiniri} bytes. Shorten it and try again.";
        return null;
    }

    private static string CeviriyiOku(JsonElement kok)
    {
        if (kok.ValueKind != JsonValueKind.Object || !kok.TryGetProperty("responseStatus", out var durum))
            throw new CeviriHatasi("The service returned an unexpected response.");

        if (!int.TryParse(durum.ToString(), out int kod))
            throw new CeviriHatasi("The service returned an unexpected response.");

        if (kod is 403 or 429)
            throw KotaHatasi();
        if (kod != 200)
            throw new CeviriHatasi("The service could not translate this request. Try another language pair or edit the text.");

        if (kok.TryGetProperty("responseData", out var veri) &&
            veri.ValueKind == JsonValueKind.Object &&
            veri.TryGetProperty("translatedText", out var metin) &&
            metin.ValueKind == JsonValueKind.String)
        {
            string sonuc = WebUtility.HtmlDecode(metin.GetString()!).Trim();
            if (sonuc.Length > 0)
                return sonuc;
        }

        throw new CeviriHatasi("The service returned no translation. Edit the text and try again.");
    }

    private static CeviriHatasi KotaHatasi() =>
        new("The translation service has reached its usage limit. Try again later.");
}
