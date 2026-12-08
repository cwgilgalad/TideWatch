using System.Text.RegularExpressions;

namespace Tidewatch;

// Bundled universes + symbol→company names, ported verbatim from the HTML app.
public static class Universes
{
    public static readonly string[] Dow30 = {
        "AAPL","AMGN","AMZN","AXP","BA","CAT","CRM","CSCO","CVX","DIS","GS","HD","HON","IBM","JNJ",
        "JPM","KO","MCD","MMM","MRK","MSFT","NKE","NVDA","PG","SHW","TRV","UNH","V","VZ","WMT" };

    public static readonly string[] LargeCap = {
        "AAPL","MSFT","NVDA","AMZN","GOOGL","META","TSLA","AVGO","BRK.B","LLY","JPM","V","UNH","XOM",
        "MA","COST","HD","PG","JNJ","ABBV","WMT","NFLX","CRM","BAC","ORCL","KO","CVX","AMD","PEP","MRK",
        "TMO","ADBE","LIN","ACN","CSCO","MCD","ABT","WFC","PM","DHR","IBM","GE","TXN","QCOM","NOW","VZ",
        "INTU","CAT","AMGN","DIS","PFE","SPGI","GS","RTX","UBER","BKNG","UNP","HON","LOW","T","BLK",
        "SCHW","BA","AXP","ELV","SYK","PLD","MS","C","TJX","MDT","ADP","GILD","LMT","MMC","VRTX","CB",
        "REGN","PGR","ETN","ISRG","BSX","SLB","MU","SO","ZTS","BDX","CI","EOG","DUK","AON","APD","ITW",
        "CL","MO","NSC","FCX","GM","F","PYPL","SBUX","PLTR","GME","COIN","SHOP" };

    static readonly Dictionary<string, string> Names = new()
    {
        ["AAPL"]="Apple", ["MSFT"]="Microsoft", ["NVDA"]="NVIDIA", ["AMZN"]="Amazon",
        ["GOOGL"]="Alphabet (Google)", ["META"]="Meta Platforms", ["TSLA"]="Tesla", ["AVGO"]="Broadcom",
        ["BRK.B"]="Berkshire Hathaway", ["LLY"]="Eli Lilly", ["JPM"]="JPMorgan Chase", ["V"]="Visa",
        ["UNH"]="UnitedHealth Group", ["XOM"]="Exxon Mobil", ["MA"]="Mastercard", ["COST"]="Costco",
        ["HD"]="Home Depot", ["PG"]="Procter & Gamble", ["JNJ"]="Johnson & Johnson", ["ABBV"]="AbbVie",
        ["WMT"]="Walmart", ["NFLX"]="Netflix", ["CRM"]="Salesforce", ["BAC"]="Bank of America",
        ["ORCL"]="Oracle", ["KO"]="Coca-Cola", ["CVX"]="Chevron", ["AMD"]="Advanced Micro Devices",
        ["PEP"]="PepsiCo", ["MRK"]="Merck", ["TMO"]="Thermo Fisher Scientific", ["ADBE"]="Adobe",
        ["LIN"]="Linde", ["ACN"]="Accenture", ["CSCO"]="Cisco", ["MCD"]="McDonald's",
        ["ABT"]="Abbott Laboratories", ["WFC"]="Wells Fargo", ["PM"]="Philip Morris International",
        ["DHR"]="Danaher", ["IBM"]="IBM", ["GE"]="GE Aerospace", ["TXN"]="Texas Instruments",
        ["QCOM"]="Qualcomm", ["NOW"]="ServiceNow", ["VZ"]="Verizon", ["INTU"]="Intuit",
        ["CAT"]="Caterpillar", ["AMGN"]="Amgen", ["DIS"]="Walt Disney", ["PFE"]="Pfizer",
        ["SPGI"]="S&P Global", ["GS"]="Goldman Sachs", ["RTX"]="RTX (Raytheon)", ["UBER"]="Uber",
        ["BKNG"]="Booking Holdings", ["UNP"]="Union Pacific", ["HON"]="Honeywell", ["LOW"]="Lowe's",
        ["T"]="AT&T", ["BLK"]="BlackRock", ["SCHW"]="Charles Schwab", ["BA"]="Boeing",
        ["AXP"]="American Express", ["ELV"]="Elevance Health", ["SYK"]="Stryker", ["PLD"]="Prologis",
        ["MS"]="Morgan Stanley", ["C"]="Citigroup", ["TJX"]="TJX Companies", ["MDT"]="Medtronic",
        ["ADP"]="Automatic Data Processing", ["GILD"]="Gilead Sciences", ["LMT"]="Lockheed Martin",
        ["MMC"]="Marsh McLennan", ["VRTX"]="Vertex Pharmaceuticals", ["CB"]="Chubb", ["REGN"]="Regeneron",
        ["PGR"]="Progressive", ["ETN"]="Eaton", ["ISRG"]="Intuitive Surgical", ["BSX"]="Boston Scientific",
        ["SLB"]="SLB (Schlumberger)", ["MU"]="Micron Technology", ["SO"]="Southern Company", ["ZTS"]="Zoetis",
        ["BDX"]="Becton Dickinson", ["CI"]="Cigna Group", ["EOG"]="EOG Resources", ["DUK"]="Duke Energy",
        ["AON"]="Aon", ["APD"]="Air Products", ["ITW"]="Illinois Tool Works", ["CL"]="Colgate-Palmolive",
        ["MO"]="Altria", ["NSC"]="Norfolk Southern", ["FCX"]="Freeport-McMoRan", ["GM"]="General Motors",
        ["F"]="Ford Motor", ["PYPL"]="PayPal", ["SBUX"]="Starbucks", ["PLTR"]="Palantir",
        ["GME"]="GameStop", ["COIN"]="Coinbase", ["SHOP"]="Shopify", ["MMM"]="3M", ["NKE"]="Nike",
        ["SHW"]="Sherwin-Williams", ["TRV"]="Travelers",
    };

    public static string CompanyName(string sym) =>
        Names.TryGetValue((sym ?? "").ToUpperInvariant(), out var n) ? n : "";

    // split on anything that isn't a valid ticker character; de-dupe, preserve order
    public static List<string> ParseTickers(string? str)
    {
        var seen = new HashSet<string>(); var outp = new List<string>();
        foreach (var raw in Regex.Split((str ?? "").ToUpperInvariant(), @"[^A-Z0-9.\-]+"))
        {
            var t = raw.Trim();
            if (t.Length > 0 && seen.Add(t)) outp.Add(t);
        }
        return outp;
    }
}
