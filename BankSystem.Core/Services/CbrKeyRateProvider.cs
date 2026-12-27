using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Globalization;
using System.Text;
using System.Xml.Linq;
using System;
using System.Net.Http;
using System.Linq;
namespace BankSystem.Services;

public sealed class CbrKeyRateProvider : ICbrKeyRateProvider
{
    private const string Endpoint = "https://www.cbr.ru/DailyInfoWebServ/DailyInfo.asmx";
    private const string SoapAction = "http://web.cbr.ru/KeyRateXML";

    private readonly HttpClient _httpClient;
    private decimal? _cachedRate;
    private DateTime _cachedAt;

    public CbrKeyRateProvider(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<decimal> GetCurrentKeyRatePercentAsync(CancellationToken cancellationToken = default)
    {
        if (_cachedRate.HasValue && DateTime.UtcNow - _cachedAt < TimeSpan.FromHours(6))
        {
            return _cachedRate.Value;
        }

        var toDate = DateTime.UtcNow.Date;
        var fromDate = toDate.AddDays(-7);
        var envelope = BuildSoapEnvelope(fromDate, toDate);

        using var request = new HttpRequestMessage(HttpMethod.Post, Endpoint);
        request.Headers.Add("SOAPAction", $"\"{SoapAction}\"");
        request.Content = new StringContent(envelope, Encoding.UTF8, "text/xml");

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();

        var xml = await response.Content.ReadAsStringAsync(cancellationToken);
        var rate = ParseLatestRate(xml);

        _cachedRate = rate;
        _cachedAt = DateTime.UtcNow;
        return rate;
    }

    private static string BuildSoapEnvelope(DateTime fromDate, DateTime toDate)
    {
        var from = fromDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var to = toDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        return $"""
                <?xml version="1.0" encoding="utf-8"?>
                <soap:Envelope xmlns:soap="http://schemas.xmlsoap.org/soap/envelope/">
                  <soap:Body>
                    <KeyRateXML xmlns="http://web.cbr.ru/">
                      <fromDate>{from}</fromDate>
                      <ToDate>{to}</ToDate>
                    </KeyRateXML>
                  </soap:Body>
                </soap:Envelope>
                """;
    }

    private static decimal ParseLatestRate(string xml)
    {
        var document = XDocument.Parse(xml);
        var rates = document
            .Descendants()
            .Where(e => e.Name.LocalName == "Rate")
            .Select(e => decimal.Parse(e.Value, CultureInfo.InvariantCulture))
            .ToList();

        if (rates.Count == 0)
        {
            throw new InvalidOperationException("ЦБ РФ не вернул значение ключевой ставки.");
        }

        return rates[0];
    }
}