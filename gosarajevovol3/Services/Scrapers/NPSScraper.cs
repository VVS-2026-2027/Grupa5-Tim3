using System.Text.Json;
using System.Text.RegularExpressions;
using gosarajevovol2.Models.Enums;
using gosarajevovol3.Models;
using HtmlAgilityPack;
namespace gosarajevovol3.Services.Scrapers;

public class NPSScraper
{
    private readonly HttpClient _httpClient;
    private const string BaseUrl = "https://nps.ba/repertoar";


    // VVS projekat II - refaktoring (Replace a magic number with a named constant): konstante za GetPlayUrls4.
    private const string SiteRoot = "https://nps.ba";
    private const string RepertoireRootUrl = SiteRoot + "/repertoar";
    private const string RepertoireRootUrlWithSlash = RepertoireRootUrl + "/";
    private const string RepertoirePathMarker = "/repertoar/";
    private const string AnchorTag = "a";
    private const string HrefAttribute = "href";
    public NPSScraper() : this(new HttpClient())
    {
    }

    // Konstruktor za unit testove: prima HttpClient sa zamjenskim (lažnim) handlerom.
    public NPSScraper(HttpClient httpClient)
    {
        _httpClient = httpClient;
        _httpClient.DefaultRequestHeaders.Add("User-Agent",
            "Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36");
    }

    public async Task<List<string>> GetPlayUrls()
    {
        List<string> playUrls = new List<string>();
        try
        {
            string htmlContent = await _httpClient.GetStringAsync(BaseUrl);
            var doc = new HtmlDocument();
            doc.LoadHtml(htmlContent);
            var linkNodes = doc.DocumentNode.SelectNodes("//a[contains(@href, '/repertoar/')]");
            if (linkNodes != null)
            {
                foreach (HtmlNode node in linkNodes)
                {
                    string href = node.GetAttributeValue("href", string.Empty).Trim();
                    if (href.StartsWith("/")) href = "https://nps.ba" + href;

                    if (href != "https://nps.ba/repertoar" && href != "https://nps.ba/repertoar/" &&
                        !playUrls.Contains(href))
                    {
                        playUrls.Add(href);
                    }
                }
            }
        }
        catch
        {
        }

        return playUrls;
    }

    // VVS projekat II - code tuning, tehnika 1: TUNING PETLJE (minimiziranje posla unutar petlje).
    // playUrls.Contains(href) je linearna pretraga liste unutar petlje -> ukupno O(n^2).
    // Uveden je pomocni indeks HashSet<string> seenUrls: provjera duplikata je O(1), ukupno O(n).
    // Lista playUrls ostaje zbog redoslijeda i povratnog tipa.
    public async Task<List<string>> GetPlayUrls2()
    {
        List<string> playUrls = new List<string>();
        HashSet<string> seenUrls = new HashSet<string>();
        try
        {
            string htmlContent = await _httpClient.GetStringAsync(BaseUrl);
            var doc = new HtmlDocument();
            doc.LoadHtml(htmlContent);
            var linkNodes = doc.DocumentNode.SelectNodes("//a[contains(@href, '/repertoar/')]");
            if (linkNodes != null)
            {
                foreach (HtmlNode node in linkNodes)
                {
                    string href = node.GetAttributeValue("href", string.Empty).Trim();
                    if (href.StartsWith("/")) href = "https://nps.ba" + href;

                    if (href != "https://nps.ba/repertoar" && href != "https://nps.ba/repertoar/" &&
                        !seenUrls.Contains(href))
                    {
                        seenUrls.Add(href);
                        playUrls.Add(href);
                    }
                }
            }
        }
        catch
        {
        }

        return playUrls;
    }

    // VVS projekat II - code tuning, tehnika 2: TUNING LOGICKIH IZRAZA.
    // "Prekinuti testiranje kada je odgovor poznat" / uklanjanje dupliranog testa:
    // u GetPlayUrls2 se za svaki novi link hash racuna dva puta (seenUrls.Contains pa seenUrls.Add).
    // HashSet.Add vec vraca false kada element postoji, pa je test duplikata spojen sa dodavanjem u jedan poziv.
    // Redoslijed u && je zadrzan: jeftina poredjenja stringova (razlicita duzina -> odmah false) idu prije racunanja hash-a.
    public async Task<List<string>> GetPlayUrls3()
    {
        List<string> playUrls = new List<string>();
        HashSet<string> seenUrls = new HashSet<string>();
        try
        {
            string htmlContent = await _httpClient.GetStringAsync(BaseUrl);
            var doc = new HtmlDocument();
            doc.LoadHtml(htmlContent);
            var linkNodes = doc.DocumentNode.SelectNodes("//a[contains(@href, '/repertoar/')]");
            if (linkNodes != null)
            {
                foreach (HtmlNode node in linkNodes)
                {
                    string href = node.GetAttributeValue("href", string.Empty).Trim();
                    if (href.StartsWith("/")) href = "https://nps.ba" + href;

                    if (href != "https://nps.ba/repertoar" && href != "https://nps.ba/repertoar/" &&
                        seenUrls.Add(href))
                    {
                        playUrls.Add(href);
                    }
                }
            }
        }
        catch
        {
        }

        return playUrls;
    }

    // VVS projekat II - code tuning, tehnika 3: CODE TUNING SPECIFICAN ZA .NET, nakon toga REFAKTORING.
    // Tuning: XPath zamijenjen rucnim obilaskom DOM-a (eksplicitni stek, bez alokacija iteratora),
    // StartsWith("/") (kulturno-osjetljivo) zamijenjen sa StartsWith('/') (ordinalno).
    // Refaktoring: metoda je podijeljena na male, imenovane metode (vidi izvjestaj, poglavlje 4).
    public async Task<List<string>> GetPlayUrls4()
    {
        try
        {
            HtmlDocument repertoire = await LoadDocumentAsync(BaseUrl);
            return ExtractPlayUrls(repertoire);
        }
        catch
        {
            return new List<string>();
        }
    }

    private async Task<HtmlDocument> LoadDocumentAsync(string url)
    {
        string html = await _httpClient.GetStringAsync(url);
        var document = new HtmlDocument();
        document.LoadHtml(html);
        return document;
    }

    /// <summary>Jedinstvene apsolutne adrese predstava, redoslijedom kojim se linkovi pojavljuju na stranici.</summary>
    internal static List<string> ExtractPlayUrls(HtmlDocument document)
    {
        var playUrls = new List<string>();
        var seenUrls = new HashSet<string>();
        foreach (HtmlNode anchor in AnchorsInDocumentOrder(document.DocumentNode))
        {
            if (!LinksToRepertoire(anchor)) continue;

            string url = ToAbsoluteUrl(anchor.GetAttributeValue(HrefAttribute, string.Empty).Trim());
            if (!IsRepertoireRoot(url) && seenUrls.Add(url))
            {
                playUrls.Add(url);
            }
        }

        return playUrls;
    }

    /// <summary>Svi &lt;a&gt; elementi u redoslijedu iz dokumenta (isti redoslijed kao XPath "//a").</summary>
    private static IEnumerable<HtmlNode> AnchorsInDocumentOrder(HtmlNode root)
    {
        var stack = new Stack<HtmlNode>();
        stack.Push(root);
        while (stack.Count > 0)
        {
            HtmlNode node = stack.Pop();
            PushChildrenInReverseOrder(node, stack);
            if (node.Name == AnchorTag) yield return node;
        }
    }

    private static void PushChildrenInReverseOrder(HtmlNode node, Stack<HtmlNode> stack)
    {
        HtmlNodeCollection children = node.ChildNodes;
        for (int i = children.Count - 1; i >= 0; i--)
        {
            stack.Push(children[i]);
        }
    }

    /// <summary>Isto kao XPath contains(@href, '/repertoar/'): gleda se PRVI href atribut elementa.</summary>
    private static bool LinksToRepertoire(HtmlNode anchor)
    {
        string? firstHref = FirstHrefValue(anchor);
        return firstHref != null && firstHref.Contains(RepertoirePathMarker, StringComparison.Ordinal);
    }

    private static string? FirstHrefValue(HtmlNode element)
    {
        HtmlAttributeCollection attributes = element.Attributes;
        for (int i = 0; i < attributes.Count; i++)
        {
            if (attributes[i].Name == HrefAttribute) return attributes[i].Value;
        }

        return null;
    }

    private static string ToAbsoluteUrl(string href)
    {
        return href.StartsWith('/') ? SiteRoot + href : href;
    }

    private static bool IsRepertoireRoot(string url)
    {
        return url == RepertoireRootUrl || url == RepertoireRootUrlWithSlash;
    }

    public async Task<Event?> ScrapePlayDetails(string url)
    {
        try
        {
            string htmlContent = await _httpClient.GetStringAsync(url);
            var doc = new HtmlDocument();
            doc.LoadHtml(htmlContent);
            var root = doc.DocumentNode;

            var nameNode = root.SelectSingleNode("//h1");
            string eventName = "Unknown title";
            if (nameNode != null)
            {
                string cistoIme = nameNode.InnerText;
                cistoIme = cistoIme.Replace("Drama", "").Replace("Opera", "").Replace("Balet", "");
                eventName = HtmlEntity.DeEntitize(cistoIme).Trim();
            }

            string photoUrl = "No image";
            var posterNode =
                root.SelectSingleNode("//link[@rel='preload' and @as='image' and contains(@href, '/performance/')]")
                ?? root.SelectSingleNode("//img[contains(@src, '/performance/')]")
                ?? root.SelectSingleNode("//meta[@property='og:image']");
            if (posterNode != null)
            {
                string src = posterNode.Name switch
                {
                    "meta" => posterNode.GetAttributeValue("content", string.Empty),
                    "link" => posterNode.GetAttributeValue("href", string.Empty),
                    _ => posterNode.GetAttributeValue("src", string.Empty)
                };

                src = src.Trim();
                if (src.StartsWith("/")) photoUrl = "https://nps.ba" + src;
                else if (!src.StartsWith("http")) photoUrl = "https://nps.ba/" + src;
                else photoUrl = src;
            }

            string eventDescription = "No description";
            var textContainer = root.SelectSingleNode("//*[@id='learn_more']/..")
                                ?? root.SelectSingleNode("//article")
                                ?? root.SelectSingleNode("//div[contains(@class, 'eft')]")
                                ?? root.SelectSingleNode("//main");

            if (textContainer != null)
            {
                var pNodes = textContainer.SelectNodes(".//p");
                if (pNodes != null)
                {
                    var sb = new System.Text.StringBuilder();
                    foreach (var p in pNodes)
                    {
                        string pText = HtmlEntity.DeEntitize(p.InnerText).Trim();
                        string parentClass = p.ParentNode?.GetAttributeValue("class", "").ToLower() ?? "";
                        string pClass = p.GetAttributeValue("class", "").ToLower();

                        if (string.IsNullOrEmpty(pText) ||
                            pText == "Drama Opera Balet" ||
                            pText.Equals(eventName, StringComparison.OrdinalIgnoreCase) ||
                            pText.StartsWith("Kupi ulaznicu") ||
                            parentClass.Contains("nav") ||
                            pClass.Contains("nav") ||
                            p.GetAttributeValue("style", "").Contains("text-align: right"))
                        {
                            continue;
                        }

                        sb.Append(pText + " ");
                    }

                    string kompletanTekst = Regex.Replace(sb.ToString(), @"\s+", " ").Trim();
                    if (!string.IsNullOrEmpty(kompletanTekst))
                    {
                        eventDescription = kompletanTekst.Length > 250
                            ? kompletanTekst.Substring(0, 247) + "..."
                            : kompletanTekst;
                    }
                }
            }

            DateTime startDate = DateTime.Now;
            var scriptNodes = root.SelectNodes("//script[@type='application/ld+json']");
            if (scriptNodes != null)
            {
                foreach (var script in scriptNodes)
                {
                    try
                    {
                        using (JsonDocument jsonDoc = JsonDocument.Parse(script.InnerText))
                        {
                            JsonElement jsonRoot = jsonDoc.RootElement;
                            if (jsonRoot.TryGetProperty("startDate", out JsonElement startDateElement))
                            {
                                string? dateString = startDateElement.GetString();
                                if (!string.IsNullOrEmpty(dateString) &&
                                    DateTime.TryParse(dateString, out DateTime parsedDate))
                                {
                                    startDate = parsedDate;
                                    break;
                                }
                            }
                        }
                    }
                    catch
                    {
                    }
                }
            }

            int durationMinutes = 90;
            var allText = root.InnerText;
            var durationMatch = Regex.Match(allText, @"(\d+)\s*min");
            if (durationMatch.Success)
            {
                int.TryParse(durationMatch.Groups[1].Value, out durationMinutes);
            }

            DateTime endDate = startDate.AddMinutes(durationMinutes);

            return new Event
            {
                EventName = eventName,
                EventDescription = eventDescription,
                StartDate = startDate,
                EndDate = endDate,
                Type = EventType.Theater,
                PhotoUrl = photoUrl,
                WebUrl = url,
                LocationAddress = "National Theatre Sarajevo",
                Coordinates = new Coordinates
                {
                    Latitude = 43.85680752699714,
                    Longitude = 18.42070239669496
                }
            };
        }
        catch(Exception ex)
        { 
            return null;
        }
    }
}