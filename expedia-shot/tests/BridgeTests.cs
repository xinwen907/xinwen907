using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;
using ExpediaShot;

internal static class BridgeTests
{
    private sealed class Fixture
    {
        public Dictionary<string, object> Model;
        public Dictionary<string, object> Arguments;
        public Dictionary<string, object> Outbound;
        public Dictionary<string, object> Inbound;
        public Dictionary<string, object> OutboundLeg;
        public Dictionary<string, object> InboundLeg;
        public Dictionary<string, object> PerPerson;
        public Dictionary<string, object> Total;
        public Dictionary<string, object> Price;
        public Dictionary<string, object> Option;
        public Dictionary<string, object> Response;
        public Dictionary<string, object> MetaOption;
        public Dictionary<string, object> ToolResult;
        public Dictionary<string, object> Item;
        public Dictionary<string, object> Event;
    }

    private static int passed;
    private static int failed;
    private static int fileNumber;
    private static readonly JavaScriptSerializer Serializer = new JavaScriptSerializer();
    private static readonly string FixtureDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "fixtures");

    private static Dictionary<string, object> D(params object[] pairs)
    {
        var result = new Dictionary<string, object>();
        for (int i = 0; i < pairs.Length; i += 2) result.Add((string)pairs[i], pairs[i + 1]);
        return result;
    }

    // Deliberately synthetic test data. No user image, account data, or captured provider URL.
    private static Fixture NewFixture()
    {
        var f = new Fixture();
        f.Model = D(
            "status", "candidate", "origin", "QAA", "destination", "QBB",
            "departure_date", "2030-01-12", "return_date", "2030-01-18",
            "travelers", 1, "cabin", "BUSINESS", "outbound_flight", "ZZ101",
            "inbound_flight", "ZZ102", "outbound_time", "10:15", "inbound_time", "13:40",
            "outbound_arrival_time", "11:45", "inbound_arrival_time", "15:10",
            "screenshot_amount", "999.99", "screenshot_currency", null,
            "selected_option_index", 0, "warnings", new object[] { "Synthetic fixture; year is explicit." });
        f.Arguments = D(
            "origin", "QAA", "destination", "QBB", "departure_date", "2030-01-12",
            "return_date", "2030-01-18", "adult_count", 1, "cabin_class", "BUSINESS",
            "number_of_stops", 0, "filter_nearby_airport", true);
        f.OutboundLeg = D("marketing_airline_code", "ZZ", "flight_number", "101", "cabin_class", "BUSINESS");
        f.InboundLeg = D("marketing_airline_code", "ZZ", "flight_number", "102", "cabin_class", "BUSINESS");
        f.Outbound = D(
            "direction", "outbound", "departure_airport_code", "QAA", "arrival_airport_code", "QBB",
            "departure_date", "2030-01-12", "departure_time", "10:15 AM", "arrival_time", "11:45 AM",
            "number_of_stops", 0, "legs", new object[] { f.OutboundLeg });
        f.Inbound = D(
            "direction", "inbound", "departure_airport_code", "QBB", "arrival_airport_code", "QAA",
            "departure_date", "2030-01-18", "departure_time", "1:40 PM", "arrival_time", "3:10 PM",
            "number_of_stops", 0, "legs", new object[] { f.InboundLeg });
        f.PerPerson = D("value", "123.45", "currency", "USD", "count", 1);
        f.Total = D("value", "123.45", "currency", "USD");
        f.Price = D("average_price_per_ticket", f.PerPerson, "total_price", f.Total);
        f.Option = D("slices", new object[] { f.Outbound, f.Inbound }, "price", f.Price,
            "fare_options", new object[0], "refund_penalties", new object[0]);
        f.Response = D("trip_type", "RoundTrip", "options", new object[] { f.Option }, "errors", new object[0]);
        f.MetaOption = D("slices", f.Option["slices"], "price", f.Price,
            "url", "https://www.expedia.com/synthetic-test-only");
        f.ToolResult = D("structured_content", f.Response, "isError", false,
            "_meta", D("response", D("options", new object[] { f.MetaOption })));
        f.Item = D("type", "mcp_tool_call", "server", "codex_apps", "tool", "expedia.search_flights",
            "status", "completed", "arguments", f.Arguments, "result", f.ToolResult, "error", null);
        f.Event = D("type", "item.completed", "item", f.Item);
        return f;
    }

    private static QuoteResult Verify(Fixture f, params string[] events)
    {
        Directory.CreateDirectory(FixtureDir);
        string prefix = Path.Combine(FixtureDir, (++fileNumber).ToString("D3"));
        string resultPath = prefix + ".model.json";
        string eventsPath = prefix + ".events.jsonl";
        try
        {
            File.WriteAllText(resultPath, Serializer.Serialize(f.Model), new UTF8Encoding(false));
            File.WriteAllLines(eventsPath, events.Length == 0 ? new[] { Serializer.Serialize(f.Event) } : events, new UTF8Encoding(false));
            return QuoteBridge.VerifyFiles(resultPath, eventsPath);
        }
        finally
        {
            // Exact test-created files only; never recursively remove directories.
            if (File.Exists(resultPath)) File.Delete(resultPath);
            if (File.Exists(eventsPath)) File.Delete(eventsPath);
        }
    }

    private static void Assert(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }

    private static void GoodQuote(QuoteResult r)
    {
        Assert(r.Verified, "A valid tool quote was not verified.");
        Assert(r.Status == "partial_match", "The result must not claim complete fare-product matching.");
        Assert(r.PerPersonPrice == "123.45" && r.Currency == "USD", "Price must come from provider data, never screenshot/model text.");
        Assert(r.Travelers == 1, "Traveler count changed.");
        Assert(r.Warnings.Any(w => w.Contains("付款前价格复核")), "Search-price caveat is missing.");
    }

    private static void NoQuote(QuoteResult r)
    {
        Assert(!r.Verified, "A non-success result retained a verification marker.");
        Assert(string.IsNullOrEmpty(r.PerPersonPrice), "A non-success result retained a provider price.");
        Assert(string.IsNullOrEmpty(r.Currency), "A non-success result retained provider currency.");
        Assert(string.IsNullOrEmpty(r.BookingUrl), "A non-success result retained a booking URL.");
        Assert(string.IsNullOrEmpty(r.Outbound) && string.IsNullOrEmpty(r.Inbound), "A non-success result retained verified flight text.");
        Assert(r.Details.Length == 0, "A non-success result retained verification details.");
    }

    private static void Reject(Fixture f, params string[] events)
    {
        QuoteResult result = null;
        try { result = Verify(f, events); }
        catch (InvalidDataException)
        {
            Assert(result == null, "A rejected candidate escaped as a result object.");
            return;
        }
        if (result != null) NoQuote(result);
        throw new Exception("Expected InvalidDataException for an unverifiable candidate.");
    }

    private static void Test(string name, Action body)
    {
        try { body(); passed++; Console.WriteLine("PASS " + name); }
        catch (Exception ex) { failed++; Console.Error.WriteLine("FAIL " + name + ": " + ex.Message); }
    }

    public static int Main()
    {
        Console.OutputEncoding = Encoding.UTF8;
        Test("valid round-trip uses actual tool price", delegate {
            var r = Verify(NewFixture()); GoodQuote(r);
            Assert(r.Outbound.Contains("ZZ101") && r.Inbound.Contains("ZZ102"), "Flight identity is missing.");
            Assert(r.BookingUrl == "https://www.expedia.com/synthetic-test-only", "Verified provider URL was lost.");
        });
        Test("valid one-way", delegate {
            var f = NewFixture(); f.Model["return_date"] = null; f.Model["inbound_flight"] = null; f.Model["inbound_time"] = null; f.Model["inbound_arrival_time"] = null;
            f.Arguments.Remove("return_date"); f.Option["slices"] = new object[] { f.Outbound }; f.Response["trip_type"] = "OneWay";
            var r = Verify(f); GoodQuote(r); Assert(string.IsNullOrEmpty(r.Inbound), "One-way quote has a return leg.");
        });
        Test("wrong outbound flight rejected", delegate { var f = NewFixture(); f.OutboundLeg["flight_number"] = "999"; Reject(f); });
        Test("wrong return flight rejected", delegate { var f = NewFixture(); f.InboundLeg["flight_number"] = "999"; Reject(f); });
        Test("wrong query traveler count rejected", delegate { var f = NewFixture(); f.Arguments["adult_count"] = 2; Reject(f); });
        Test("wrong model traveler count rejected", delegate { var f = NewFixture(); f.Model["travelers"] = 2; Reject(f); });
        Test("wrong quote traveler count rejected", delegate { var f = NewFixture(); f.PerPerson["count"] = 2; Reject(f); });
        Test("wrong query date rejected", delegate { var f = NewFixture(); f.Arguments["departure_date"] = "2030-01-13"; Reject(f); });
        Test("wrong provider departure date rejected", delegate { var f = NewFixture(); f.Outbound["departure_date"] = "2030-01-13"; Reject(f); });
        Test("wrong provider return date rejected", delegate { var f = NewFixture(); f.Inbound["departure_date"] = "2030-01-19"; Reject(f); });
        Test("wrong airport rejected", delegate { var f = NewFixture(); f.Outbound["arrival_airport_code"] = "QCC"; Reject(f); });
        Test("wrong departure time rejected", delegate { var f = NewFixture(); f.Outbound["departure_time"] = "10:35 AM"; Reject(f); });
        Test("wrong outbound arrival time rejected", delegate { var f = NewFixture(); f.Outbound["arrival_time"] = "12:05 PM"; Reject(f); });
        Test("wrong return arrival time rejected", delegate { var f = NewFixture(); f.Inbound["arrival_time"] = "3:30 PM"; Reject(f); });
        Test("wrong cabin rejected", delegate { var f = NewFixture(); f.OutboundLeg["cabin_class"] = "ECONOMY"; Reject(f); });
        Test("connecting itinerary rejected", delegate { var f = NewFixture(); f.Outbound["number_of_stops"] = 1; Reject(f); });
        Test("inconsistent quote currencies rejected", delegate { var f = NewFixture(); f.Total["currency"] = "EUR"; Reject(f); });
        Test("missing provider currency rejected", delegate { var f = NewFixture(); f.PerPerson.Remove("currency"); Reject(f); });
        Test("screenshot currency remains separate", delegate {
            var f = NewFixture(); f.Model["screenshot_currency"] = "CNY"; var r = Verify(f); GoodQuote(r);
            Assert(r.ScreenshotCurrency == "CNY" && r.Currency == "USD", "Screenshot currency overwrote the quote currency.");
        });
        Test("missing actual MCP call rejected", delegate { Reject(NewFixture(), "{}"); });
        Test("model text pretending to be a tool call rejected", delegate {
            var f = NewFixture(); f.Item["type"] = "agent_message"; Reject(f);
        });
        Test("wrong MCP server rejected", delegate { var f = NewFixture(); f.Item["server"] = "not_codex_apps"; Reject(f); });
        Test("wrong MCP action rejected", delegate { var f = NewFixture(); f.Item["tool"] = "expedia.search_hotels"; Reject(f); });
        Test("unfinished MCP call rejected", delegate { var f = NewFixture(); f.Item["status"] = "in_progress"; Reject(f); });
        Test("provider call error rejected", delegate { var f = NewFixture(); f.Item["error"] = D("message", "synthetic failure"); Reject(f); });
        Test("provider isError rejected", delegate { var f = NewFixture(); f.ToolResult["isError"] = true; Reject(f); });
        Test("structured provider errors rejected", delegate { var f = NewFixture(); f.Response["errors"] = new object[] { "synthetic failure" }; Reject(f); });
        Test("out-of-range option rejected", delegate { var f = NewFixture(); f.Model["selected_option_index"] = 1; Reject(f); });
        Test("in-range index selecting another flight rejected", delegate {
            var f = NewFixture(); var other = NewFixture(); other.OutboundLeg["flight_number"] = "999";
            f.Response["options"] = new object[] { f.Option, other.Option }; f.Model["selected_option_index"] = 1; Reject(f);
        });
        Test("negative option rejected", delegate { var f = NewFixture(); f.Model["selected_option_index"] = -1; Reject(f); });
        Test("null option rejected", delegate { var f = NewFixture(); f.Model["selected_option_index"] = null; Reject(f); });
        Test("only model and screenshot prices rejected", delegate {
            var f = NewFixture(); f.Option.Remove("price"); f.Model["price"] = "123.45"; f.Model["currency"] = "USD"; Reject(f);
        });
        Test("model price cannot override tool price", delegate {
            var f = NewFixture(); f.Model["price"] = "0.01"; f.Model["currency"] = "CNY"; GoodQuote(Verify(f));
        });
        Test("inconsistent total rejected", delegate { var f = NewFixture(); f.Total["value"] = "999.00"; Reject(f); });
        Test("zero price rejected", delegate { var f = NewFixture(); f.Total["value"] = "0"; f.PerPerson["value"] = "0"; Reject(f); });
        Test("invalid price text rejected", delegate { var f = NewFixture(); f.PerPerson["value"] = "not-a-number"; Reject(f); });
        Test("metadata for another quote cannot provide URL", delegate {
            var f = NewFixture(); f.MetaOption["price"] = D("total_price", D("value", "999.00", "currency", "USD"));
            var r = Verify(f); GoodQuote(r); Assert(r.BookingUrl == "", "Unmatched metadata URL escaped.");
        });
        Test("model URL ignored", delegate {
            var f = NewFixture(); f.ToolResult.Remove("_meta"); f.Model["booking_url"] = "https://evil.example/model-url";
            var r = Verify(f); GoodQuote(r); Assert(r.BookingUrl == "", "Model-authored booking URL escaped.");
        });
        foreach (string badUrl in new[] {
            "https://expedia.com.evil.example/quote", "https://notexpedia.com/quote", "https://evil.example/expedia.com",
            "https://user@www.expedia.com/quote", "http://www.expedia.com/quote", "javascript:alert(1)", "//www.expedia.com/quote"
        })
        {
            string url = badUrl;
            Test("unsafe booking URL blocked: " + url, delegate {
                var f = NewFixture(); f.MetaOption["url"] = url; var r = Verify(f); GoodQuote(r);
                Assert(string.IsNullOrEmpty(r.BookingUrl), "Unsafe URL escaped into a verified quote.");
                Assert(r.Warnings.Any(w => w.Contains("预订链接")), "Missing-booking-link warning is absent.");
            });
        }
        foreach (string state in new[] { "needs_input", "no_match", "unavailable", "error" })
        {
            string status = state;
            Test("non-success clears all quote fields: " + status, delegate {
                GoodQuote(Verify(NewFixture()));
                var f = NewFixture(); f.Model["status"] = status; f.Model["selected_option_index"] = null;
                f.Model["price"] = "0.01"; f.Model["verified"] = true; var r = Verify(f);
                Assert(r.Status == status, "Non-success status changed."); NoQuote(r);
            });
        }
        Test("needs_input requires no tool call and returns no quote", delegate {
            var f = NewFixture(); f.Model["status"] = "needs_input"; f.Model["selected_option_index"] = null;
            f.Model["warnings"] = new object[] { "Synthetic missing input." }; NoQuote(Verify(f, "{}"));
        });
        Test("failed candidate after success never reuses price", delegate {
            GoodQuote(Verify(NewFixture())); var f = NewFixture(); f.InboundLeg["flight_number"] = "999"; Reject(f);
        });
        Test("latest failed lookup cannot reuse earlier successful lookup", delegate {
            var good = NewFixture(); var bad = NewFixture(); bad.Item["status"] = "failed"; bad.Item["error"] = D("message", "synthetic failure");
            Reject(good, Serializer.Serialize(good.Event), Serializer.Serialize(bad.Event));
        });
        Test("latest different route cannot reuse earlier successful lookup", delegate {
            var good = NewFixture(); var other = NewFixture(); other.Arguments["destination"] = "QCC";
            Reject(good, Serializer.Serialize(good.Event), Serializer.Serialize(other.Event));
        });
        Test("unrelated JSONL progress does not invalidate actual call", delegate {
            var f = NewFixture(); GoodQuote(Verify(f, "not json", "{\"type\":\"turn.started\"}", Serializer.Serialize(f.Event)));
        });
        Console.WriteLine("\n" + passed + " passed; " + failed + " failed.");
        return failed == 0 ? 0 : 1;
    }
}
