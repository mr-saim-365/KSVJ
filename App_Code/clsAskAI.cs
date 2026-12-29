using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.Script.Serialization;

// ============================================================================
// clsAskAI  -  "Ask Your Data": plain-language question -> one read-only SELECT on the vAI_* views -> table
// (C# port of AHDenim's clsAskAI.vb)
//
//   Page : Admin\AskData.aspx          SQL : SQL\ask_ai.sql
//
//   What is sent to Claude : the question, the list of allowed views with their columns and descriptions, today's date and (for a
//                            follow-up) the previous question and its SQL.  NO rows of data are sent unless the user presses
//                            "Summarise these rows" (then at most 40 rows, each cell cut to 60 characters).
//   What runs on the server: only a single SELECT that passes ValidateSql, on a connection whose session carries the company id
//                            (every view filters on it), 30 second timeout, at most 500 rows read.
//   Catalog, usage counts and the log go through stored procedures (AI_Ask_Catalog, AI_Ask_Usage, AI_Ask_Log_Ins).
//   Calls the API with raw HTTPS (no SDK needed).
//
//   Settings (Web.config appSettings):
//     Anthropic_ApiKey           required  (an environment variable ANTHROPIC_API_KEY also works)
//     Anthropic_Model            default claude-sonnet-5-5   (AskAI_Model overrides it for this page only)
//     Anthropic_MonthlyCallLimit default 3000 calls a month for the whole website, 0 = no limit
//     AskAI_Effort               default medium   (low / medium / high / xhigh / max)
//     AskAI_ApiVersion           default 2026-10-21
//     AskAI_Fallbacks            default on       (server-side fallback if a safety classifier declines the request)
//     AskAI_DailyLimit           default 100      questions per user per day
//     AskAI_ConnectionString     optional         a SELECT-only login for running the generated query (see SQL\ask_ai.sql)
// ============================================================================

public class AskView
{
    public string Name;
    public string Description;
    public List<string> Columns = new List<string>();     // "Name type"
}

public class AskResult
{
    public bool Ok;
    public string Message = "";          // shown to the user when Ok = false
    public string Title = "";
    public string Explanation = "";
    public string Assumptions = "";
    public string Sql = "";
    public DataTable Table;
    public bool Truncated;
    public int InputTokens;
    public int OutputTokens;
    public int Ms;
}

public class clsAskAI : cls_Database
{
    public const int MAX_ROWS = 500;
    private const string API_URL = "https://api.anthropic.com/v1/messages";     // AskAI_ApiUrl overrides it (used only for testing)

    // ------------------------------------------------------------------ settings
    private static string Setting(string key, string dflt)
    {
        string v = ConfigurationManager.AppSettings[key];
        return string.IsNullOrWhiteSpace(v) ? dflt : v.Trim();
    }

    public static string ApiKey()
    {
        string k = ConfigurationManager.AppSettings["Anthropic_ApiKey"];
        if (string.IsNullOrWhiteSpace(k)) k = ConfigurationManager.AppSettings["AnthropicApiKey"];
        if (string.IsNullOrWhiteSpace(k)) k = Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY");
        return (k ?? "").Trim();
    }

    public static string ModelName()
    {
        return Setting("AskAI_Model", Setting("Anthropic_Model", "claude-sonnet-5-5"));
    }

    public static int MonthlyLimit()
    {
        int n;
        if (int.TryParse(ConfigurationManager.AppSettings["Anthropic_MonthlyCallLimit"], out n)) return n;    // 0 = no limit
        return 3000;
    }

    public static int DailyLimit()
    {
        int n;
        if (int.TryParse(Setting("AskAI_DailyLimit", "100"), out n) && n > 0) return n;
        return 100;
    }

    // ------------------------------------------------------------------ catalog (views the AI may use)
    public bool LoadCatalog(out List<AskView> views)
    {
        views = new List<AskView>();
        try
        {
            var ds = new DataSet();
            if (!GetDataSet(ref ds, "exec AI_Ask_Catalog") || ds.Tables.Count == 0) return false;
            AskView cur = null;
            foreach (DataRow r in ds.Tables[0].Rows)
            {
                string nm = Convert.ToString(r["ViewName"]);
                if (cur == null || cur.Name != nm)
                {
                    cur = new AskView { Name = nm, Description = Convert.ToString(r["Description"]) };
                    views.Add(cur);
                }
                cur.Columns.Add(Convert.ToString(r["ColName"]) + " " + Convert.ToString(r["TypeName"]));
            }
            return views.Count > 0;
        }
        catch (Exception e)
        {
            ErrMessage = e.Message;
            return false;
        }
        finally
        {
            CloseDatabase();
        }
    }

    // every table / view / procedure / function name in the database (lower case), cached for 10 minutes
    private HashSet<string> AllObjectNames()
    {
        var cached = HttpRuntime.Cache["AskAI_AllObjects"] as HashSet<string>;
        if (cached != null) return cached;
        var names = new HashSet<string>();
        try
        {
            var dt = new DataTable();
            if (GetDataTable(ref dt, "SELECT name FROM sys.objects WHERE type IN ('U','V','P','FN','IF','TF','AF','FS','FT','PC','X','SN')"))
                foreach (DataRow r in dt.Rows) names.Add(Convert.ToString(r[0]).ToLowerInvariant());
        }
        catch { }
        finally { CloseDatabase(); }
        if (names.Count > 0)
            HttpRuntime.Cache.Insert("AskAI_AllObjects", names, null, DateTime.UtcNow.AddMinutes(10), System.Web.Caching.Cache.NoSlidingExpiration);
        return names;
    }

    // ------------------------------------------------------------------ prompt
    public static string BuildSystemPrompt(List<AskView> views, DateTime today)
    {
        var sb = new StringBuilder();
        sb.AppendLine("You are the data assistant inside the website of KSVJ, a community welfare organisation (jamat) in Karachi, Pakistan. Amounts are in Pakistani rupees.");
        sb.AppendLine("The user asks a question about members, member fees, vouchers and accounts. Write ONE read-only T-SQL SELECT (SQL Server) that answers it, using ONLY the views listed below.");
        sb.AppendLine();
        sb.AppendLine("Rules");
        sb.AppendLine("- One SELECT statement (it may start with WITH). No semicolon, no comments, no variables, no temp tables, no stored procedures, no other tables or views.");
        sb.AppendLine("- Each view already contains only the signed-in company's rows. Never filter on CompanyId.");
        sb.AppendLine("- Put the most relevant rows first with ORDER BY. Use TOP 200 unless the question clearly needs more.");
        sb.AppendLine("- Give columns short readable aliases, for example [Membership No], [Member], [Mobile]. Round rupee amounts to 0 decimals.");
        sb.AppendLine("- Today is " + today.ToString("dddd d MMMM yyyy", CultureInfo.InvariantCulture) + ". 'This month', 'last month', 'this year' mean calendar periods up to today unless the user gives dates.");
        sb.AppendLine("- Match names with LIKE (for example MemberName LIKE '%ahmed%'), because spellings vary.");
        sb.AppendLine("- The user may write in English, Urdu or Roman Urdu. Write 'title' and 'explanation' in the language the user wrote in.");
        sb.AppendLine("- If the views cannot answer the question, set can_answer to false, leave sql empty and say in one sentence what is missing. Do not guess.");
        sb.AppendLine("- 'explanation' is one or two sentences saying what the table shows. 'assumptions' lists any assumption you made about the question, or is empty.");
        sb.AppendLine();
        sb.AppendLine("Views");
        foreach (AskView v in views)
        {
            sb.AppendLine();
            sb.AppendLine(v.Name + " - " + v.Description);
            sb.AppendLine("  columns: " + string.Join(", ", v.Columns.ToArray()));
        }
        return sb.ToString();
    }

    private static Dictionary<string, object> ResponseSchema()
    {
        var props = new Dictionary<string, object>();
        props["can_answer"] = new Dictionary<string, object> { { "type", "boolean" } };
        props["title"] = new Dictionary<string, object> { { "type", "string" } };
        props["sql"] = new Dictionary<string, object> { { "type", "string" } };
        props["explanation"] = new Dictionary<string, object> { { "type", "string" } };
        props["assumptions"] = new Dictionary<string, object> { { "type", "string" } };
        var schema = new Dictionary<string, object>();
        schema["type"] = "object";
        schema["properties"] = props;
        schema["required"] = new string[] { "can_answer", "title", "sql", "explanation", "assumptions" };
        schema["additionalProperties"] = false;
        return schema;
    }

    // ------------------------------------------------------------------ API call
    // returns the text of the first text block; fills token counts and a friendly error
    private bool CallClaude(string system, string userText, bool structured, int maxTokens,
                            out string text, out int inTok, out int outTok, out string err)
    {
        text = ""; err = ""; inTok = 0; outTok = 0;
        string key = ApiKey();
        if (key == "")
        {
            err = "The AI key is not set up yet. Add Anthropic_ApiKey to Web.config on the server and try again.";
            return false;
        }
        try
        {
            ServicePointManager.SecurityProtocol = ServicePointManager.SecurityProtocol | (SecurityProtocolType)3072;    // TLS 1.2

            var body = new Dictionary<string, object>();
            body["model"] = ModelName();
            body["max_tokens"] = maxTokens;
            body["system"] = system;
            var msg = new Dictionary<string, object>();
            msg["role"] = "user"; msg["content"] = userText;
            body["messages"] = new object[] { msg };
            var oc = new Dictionary<string, object>();
            oc["effort"] = Setting("AskAI_Effort", "medium");
            if (structured)
            {
                var fmt = new Dictionary<string, object>();
                fmt["type"] = "json_schema"; fmt["schema"] = ResponseSchema();
                oc["format"] = fmt;
            }
            body["output_config"] = oc;
            bool useFallback = Setting("AskAI_Fallbacks", "on").ToLowerInvariant() != "off";
            if (useFallback) body["fallbacks"] = "default";

            var ser = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
            byte[] bytes = Encoding.UTF8.GetBytes(ser.Serialize(body));

            var req = (HttpWebRequest)WebRequest.Create(Setting("AskAI_ApiUrl", API_URL));
            req.Method = "POST";
            req.ContentType = "application/json";
            req.Timeout = 120000;
            req.ReadWriteTimeout = 120000;
            req.Headers.Add("x-api-key", key);
            req.Headers.Add("anthropic-version", Setting("AskAI_ApiVersion", "2026-10-21"));
            if (useFallback) req.Headers.Add("anthropic-beta", "server-side-fallback-2026-07-01");
            req.ContentLength = bytes.Length;
            using (Stream s = req.GetRequestStream())
                s.Write(bytes, 0, bytes.Length);

            string json;
            using (var resp = (HttpWebResponse)req.GetResponse())
            using (var sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                json = sr.ReadToEnd();

            var root = ser.DeserializeObject(json) as Dictionary<string, object>;
            if (root == null) { err = "The AI service sent an unreadable answer."; return false; }
            var usage = GetVal(root, "usage") as Dictionary<string, object>;
            if (usage != null)
            {
                inTok = ToInt(GetVal(usage, "input_tokens")); outTok = ToInt(GetVal(usage, "output_tokens"));
            }
            if (Convert.ToString(GetVal(root, "stop_reason")) == "refusal")
            {
                err = "The AI service declined this request. Try asking it differently.";
                return false;
            }
            var content = GetVal(root, "content") as System.Collections.IEnumerable;
            if (content != null)
            {
                foreach (object blk in content)
                {
                    var d = blk as Dictionary<string, object>;
                    if (d != null && Convert.ToString(GetVal(d, "type")) == "text")
                    {
                        text = Convert.ToString(GetVal(d, "text"));
                        break;
                    }
                }
            }
            if (text == "")
            {
                err = Convert.ToString(GetVal(root, "stop_reason")) == "max_tokens"
                    ? "The answer was cut short. Try a simpler question."
                    : "The AI service sent no answer. Please try again.";
                return false;
            }
            return true;
        }
        catch (WebException wex)
        {
            err = FriendlyWebError(wex);
            return false;
        }
        catch (Exception ex)
        {
            err = "Could not reach the AI service: " + ex.Message;
            return false;
        }
    }

    private static string FriendlyWebError(WebException wex)
    {
        int status = 0; string detail = "";
        try
        {
            var r = wex.Response as HttpWebResponse;
            if (r != null)
            {
                status = (int)r.StatusCode;
                using (var sr = new StreamReader(r.GetResponseStream(), Encoding.UTF8))
                {
                    var root = new JavaScriptSerializer().DeserializeObject(sr.ReadToEnd()) as Dictionary<string, object>;
                    var e = root == null ? null : GetVal(root, "error") as Dictionary<string, object>;
                    if (e != null) detail = Convert.ToString(GetVal(e, "message"));
                }
            }
        }
        catch { }
        switch (status)
        {
            case 401: return "The AI key was not accepted. Check Anthropic_ApiKey in Web.config.";
            case 403: return "The AI key does not have access to this model.";
            case 404: return "The AI model name is not available. Check Anthropic_Model." + (detail != "" ? " (" + detail + ")" : "");
            case 429: return "The AI service is busy or the usage limit was reached. Please try again in a minute.";
            case 400: return "The AI service rejected the request: " + detail;
            case 529: case 500: case 502: case 503: return "The AI service is temporarily unavailable. Please try again.";
        }
        if (status == 0) return "Could not reach the AI service (" + wex.Message + "). Check that the server can open https://api.anthropic.com.";
        return "The AI service returned an error (" + status + ")." + (detail != "" ? " " + detail : "");
    }

    private static object GetVal(Dictionary<string, object> d, string key)
    {
        object v;
        if (d != null && d.TryGetValue(key, out v)) return v;
        return null;
    }

    private static int ToInt(object o)
    {
        int n;
        if (o != null && int.TryParse(Convert.ToString(o), out n)) return n;
        return 0;
    }

    // ------------------------------------------------------------------ SQL check
    // Returns "" when the statement may run, otherwise a plain-language reason.
    public static string ValidateSql(string sqlIn, HashSet<string> allowedViews, HashSet<string> allObjects, HashSet<string> columnNames)
    {
        if (string.IsNullOrWhiteSpace(sqlIn)) return "No query was produced.";
        string sql = sqlIn.Trim();
        if (sql.EndsWith(";")) sql = sql.Substring(0, sql.Length - 1).Trim();
        if (sql.Length > 6000) return "The query is too long.";

        // text inside quotes is data, not code: replace each literal by 0 before looking at anything else
        string bare = Regex.Replace(sql, "'(?:[^']|'')*'", "0");
        if (bare.IndexOf('\'') >= 0) return "The query has an unclosed quote.";
        if (bare.IndexOf(';') >= 0) return "Only a single statement is allowed.";
        if (bare.Contains("--") || bare.Contains("/*") || bare.Contains("*/")) return "Comments are not allowed in the query.";
        if (bare.Contains("@")) return "Variables are not allowed in the query.";
        if (bare.Contains("\"") || bare.Contains("`")) return "The query uses a character that is not allowed.";

        string head = Regex.Match(bare, @"^\s*(\w+)").Groups[1].Value.ToUpperInvariant();
        if (head != "SELECT" && head != "WITH") return "Only SELECT queries are allowed.";

        string[] banned = { "INSERT", "UPDATE", "DELETE", "MERGE", "DROP", "ALTER", "CREATE", "TRUNCATE", "EXEC", "EXECUTE", "GRANT", "REVOKE", "DENY",
                            "OPENROWSET", "OPENQUERY", "OPENDATASOURCE", "OPENXML", "BULK", "BACKUP", "RESTORE", "WAITFOR", "SHUTDOWN", "DBCC", "KILL",
                            "RECONFIGURE", "USE", "DECLARE", "SET", "INTO", "PRINT", "RAISERROR", "THROW", "TRY", "CATCH", "GOTO", "BEGIN", "COMMIT", "ROLLBACK",
                            "SAVE", "TRANSACTION", "TRAN", "CURSOR", "FETCH", "OUTPUT", "OFFLINE", "SESSION_CONTEXT" };
        var lower = new HashSet<string>();
        foreach (Match m in Regex.Matches(bare, "[A-Za-z_][A-Za-z0-9_]*"))
        {
            string t = m.Value;
            string lt = t.ToLowerInvariant();
            lower.Add(lt);
            if (Array.IndexOf(banned, t.ToUpperInvariant()) >= 0) return "'" + t + "' is not allowed in a question query.";
            if (lt.StartsWith("sys") || lt.StartsWith("xp_") || lt.StartsWith("sp_") || lt.StartsWith("fn_") || lt.StartsWith("dm_") || lt == "information_schema")
                return "System objects cannot be used.";
        }
        foreach (string db in new[] { "master", "msdb", "tempdb", "model", "ksvjclone", "ksvj" })
            if (lower.Contains(db)) return "Other databases cannot be used.";

        // names the query defines itself: common table expressions (usable after FROM / JOIN) and column / table aliases (not)
        var cte = new HashSet<string>();
        foreach (Match m in Regex.Matches(bare, @"(?:\bWITH|,)\s*\[?([A-Za-z_][A-Za-z0-9_]*)\]?\s+AS\s*\(", RegexOptions.IgnoreCase))
            cte.Add(m.Groups[1].Value.ToLowerInvariant());
        var own = new HashSet<string>(cte);
        foreach (Match m in Regex.Matches(bare, @"\bAS\s+\[?([A-Za-z_][A-Za-z0-9_]*)\]?", RegexOptions.IgnoreCase))
            own.Add(m.Groups[1].Value.ToLowerInvariant());
        foreach (Match m in Regex.Matches(bare, @"\b(?:FROM|JOIN|APPLY)\s+(?:\[?dbo\]?\.)?\[?([A-Za-z_][A-Za-z0-9_]*)\]?\s+(?!(?:AS|ON|WHERE|GROUP|ORDER|INNER|LEFT|RIGHT|FULL|CROSS|OUTER|JOIN|UNION|EXCEPT|INTERSECT|HAVING|WITH|OPTION)\b)([A-Za-z_][A-Za-z0-9_]*)", RegexOptions.IgnoreCase))
            own.Add(m.Groups[2].Value.ToLowerInvariant());

        // comma-joins, dbo.<name> and name( are checked strictly, because a view column can share its name with a table
        if (Regex.IsMatch(bare, @"\bFROM\s+(?:\[?dbo\]?\s*\.\s*)?\[?\w+\]?(?:\s+(?:AS\s+)?\[?\w+\]?)?\s*,", RegexOptions.IgnoreCase)) return "Use JOIN instead of a comma between tables.";
        foreach (Match m in Regex.Matches(bare, @"\bdbo\s*\.\s*\[?(\w+)\]?", RegexOptions.IgnoreCase))
            if (!allowedViews.Contains(m.Groups[1].Value.ToLowerInvariant())) return "'" + m.Groups[1].Value + "' is not one of the data views the assistant may use.";
        foreach (Match m in Regex.Matches(bare, @"\b(\w+)\s*\("))
        {
            string fn = m.Groups[1].Value.ToLowerInvariant();
            if (allObjects.Contains(fn) && !allowedViews.Contains(fn)) return "'" + m.Groups[1].Value + "' is not one of the data views the assistant may use.";
        }

        // everything after FROM / JOIN must be an allowed view or a CTE this query defines
        bool usesView = false;
        foreach (Match m in Regex.Matches(bare, @"\b(?:FROM|JOIN)\s+(?:\[?dbo\]?\s*\.\s*)?\[?([A-Za-z_][A-Za-z0-9_]*)\]?", RegexOptions.IgnoreCase))
        {
            string nm = m.Groups[1].Value.ToLowerInvariant();
            if (allowedViews.Contains(nm)) usesView = true;
            else if (!cte.Contains(nm) && nm != "select") return "'" + m.Groups[1].Value + "' is not one of the data views the assistant may use.";
        }
        // any other real database object named anywhere in the query is refused (a view's own column names and the query's own aliases are fine)
        foreach (string lt in lower)
            if (allObjects.Contains(lt) && !allowedViews.Contains(lt) && !own.Contains(lt) && !columnNames.Contains(lt))
                return "'" + lt + "' is not one of the data views the assistant may use.";
        if (!usesView) return "The query does not read any of the allowed data views.";
        return "";
    }

    // ------------------------------------------------------------------ run the query
    private string ExecutionConnectionString()
    {
        string cs = ConfigurationManager.AppSettings["AskAI_ConnectionString"];
        if (!string.IsNullOrWhiteSpace(cs)) return cs;
        if (OpenDatabase())
        {
            string s = ConnectionString;
            CloseDatabase();
            return s;
        }
        return "";
    }

    public bool RunQuery(string companyId, string sql, out DataTable dt, out bool truncated, out string err)
    {
        dt = null; truncated = false; err = "";
        int co;
        if (!int.TryParse(companyId, out co) || co <= 0) { err = "No company is selected."; return false; }
        string cs = ExecutionConnectionString();
        if (cs == "") { err = "Could not open the database: " + ErrMessage; return false; }
        try
        {
            using (var cn = new SqlConnection(cs))
            {
                cn.Open();
                // the views read this value; it cannot be changed again in this session
                using (var c0 = new SqlCommand("SET NOCOUNT ON; SET TRANSACTION ISOLATION LEVEL READ UNCOMMITTED; SET LOCK_TIMEOUT 8000; " +
                                               "EXEC sp_set_session_context @key = N'CompanyId', @value = " + co.ToString(CultureInfo.InvariantCulture) + ", @read_only = 1;", cn))
                {
                    c0.CommandTimeout = 15;
                    c0.ExecuteNonQuery();
                }
                using (var cmd = new SqlCommand(sql, cn))
                {
                    cmd.CommandTimeout = 30;
                    using (SqlDataReader rd = cmd.ExecuteReader())
                    {
                        var t = new DataTable("Result");
                        for (int i = 0; i < rd.FieldCount; i++)
                        {
                            string name = rd.GetName(i);
                            if (name == "") name = "Column " + (i + 1);
                            string baseName = name; int k = 2;
                            while (t.Columns.Contains(name)) { name = baseName + " " + k; k++; }
                            t.Columns.Add(name, typeof(object));
                        }
                        while (rd.Read())
                        {
                            if (t.Rows.Count >= MAX_ROWS) { truncated = true; break; }
                            var vals = new object[rd.FieldCount];
                            rd.GetValues(vals);
                            t.Rows.Add(vals);
                        }
                        if (truncated) cmd.Cancel();
                        dt = t;
                    }
                }
            }
            return true;
        }
        catch (SqlException sx)
        {
            err = "The database could not run the query: " + sx.Message;
            return false;
        }
        catch (Exception ex)
        {
            err = "The query failed: " + ex.Message;
            return false;
        }
    }

    // ------------------------------------------------------------------ log + daily limit
    private bool Usage(string userName, out int today, out int month)
    {
        today = 0; month = 0;
        try
        {
            var ds = new DataSet();
            if (!GetDataSet(ref ds, "exec AI_Ask_Usage @UserName=" + modGeneral.gFixQuotes(userName))) return false;
            if (ds.Tables.Count > 0 && ds.Tables[0].Rows.Count > 0)
            {
                today = Convert.ToInt32(ds.Tables[0].Rows[0]["QuestionsToday"]);
                month = Convert.ToInt32(ds.Tables[0].Rows[0]["CallsThisMonth"]);
            }
            return true;
        }
        catch { return false; }
        finally { CloseDatabase(); }
    }

    public int QuestionsToday(string userName)
    {
        int t, m;
        Usage(userName, out t, out m);
        return t;
    }

    // AI calls made this calendar month by the whole website (questions and summaries), from the audit log
    public int CallsThisMonth()
    {
        int t, m;
        Usage("", out t, out m);
        return m;
    }

    public void WriteLog(string companyId, string userName, string question, string sql, int rows,
                         int ms, int inTok, int outTok, string status, string err)
    {
        try
        {
            int co;
            Execute("exec AI_Ask_Log_Ins"
                  + " @CompanyId=" + (int.TryParse(companyId, out co) ? co.ToString(CultureInfo.InvariantCulture) : "NULL")
                  + ",@UserName=" + modGeneral.gFixQuotes(string.IsNullOrEmpty(userName) ? "-" : userName)
                  + ",@Question=N" + modGeneral.gFixQuotes(Left(question, 1000))
                  + ",@GeneratedSql=N" + modGeneral.gFixQuotes(sql)
                  + ",@RowsReturned=" + rows + ",@Ms=" + ms + ",@InputTokens=" + inTok + ",@OutputTokens=" + outTok
                  + ",@Status=" + modGeneral.gFixQuotes(status)
                  + ",@Error=N" + modGeneral.gFixQuotes(Left(err, 500)));
        }
        catch
        {
            // a logging failure must never stop an answer
        }
        finally { CloseDatabase(); }
    }

    private static string Left(string s, int n)
    {
        s = s ?? "";
        return s.Length <= n ? s : s.Substring(0, n);
    }

    // ------------------------------------------------------------------ the whole question
    public AskResult Ask(string companyId, string userName, string question, string prevQuestion, string prevSql)
    {
        var res = new AskResult();
        var sw = System.Diagnostics.Stopwatch.StartNew();
        question = (question ?? "").Trim();
        if (question == "") { res.Message = "Please type a question."; return res; }
        if (question.Length > 800) { res.Message = "Please keep the question under 800 characters."; return res; }

        int today, month;
        Usage(userName, out today, out month);
        if (today >= DailyLimit())
        {
            res.Message = "You have used today's limit of " + DailyLimit() + " questions. It resets tomorrow.";
            WriteLog(companyId, userName, question, "", 0, 0, 0, 0, "limit", res.Message);
            return res;
        }
        if (MonthlyLimit() > 0 && month >= MonthlyLimit())
        {
            res.Message = "The monthly AI call limit (Anthropic_MonthlyCallLimit = " + MonthlyLimit() + ") has been reached. It starts again next month, or ask your administrator to raise it.";
            WriteLog(companyId, userName, question, "", 0, 0, 0, 0, "limit", res.Message);
            return res;
        }

        List<AskView> views;
        if (!LoadCatalog(out views))
        {
            res.Message = "The data views are not set up yet. Run SQL\\ask_ai.sql on the database. " + ErrMessage;
            return res;
        }
        var allowed = new HashSet<string>();
        foreach (AskView v in views) allowed.Add(v.Name.ToLowerInvariant());

        string userText = "Question: " + question;
        if (!string.IsNullOrWhiteSpace(prevQuestion) && !string.IsNullOrWhiteSpace(prevSql))
            userText = "Previous question: " + prevQuestion + "\n" + "Previous query: " + prevSql + "\n" +
                       "The new question may refer to the previous one (for example 'same for last month' or 'only the active ones')." + "\n\n" + userText;

        string text, err; int inTok, outTok;
        if (!CallClaude(BuildSystemPrompt(views, DateTime.Today), userText, true, 8000, out text, out inTok, out outTok, out err))
        {
            res.Message = err; res.InputTokens = inTok; res.OutputTokens = outTok;
            WriteLog(companyId, userName, question, "", 0, (int)sw.ElapsedMilliseconds, inTok, outTok, "error", err);
            return res;
        }
        res.InputTokens = inTok; res.OutputTokens = outTok;

        Dictionary<string, object> parsed = null;
        try { parsed = new JavaScriptSerializer().DeserializeObject(text) as Dictionary<string, object>; } catch { }
        if (parsed == null)
        {
            res.Message = "The assistant's answer could not be read. Please try again.";
            WriteLog(companyId, userName, question, "", 0, (int)sw.ElapsedMilliseconds, inTok, outTok, "error", "unreadable json");
            return res;
        }
        res.Title = Convert.ToString(GetVal(parsed, "title"));
        res.Explanation = Convert.ToString(GetVal(parsed, "explanation"));
        res.Assumptions = Convert.ToString(GetVal(parsed, "assumptions"));
        res.Sql = (Convert.ToString(GetVal(parsed, "sql")) ?? "").Trim();
        bool canAnswer = string.Equals(Convert.ToString(GetVal(parsed, "can_answer")), "True", StringComparison.OrdinalIgnoreCase);

        if (!canAnswer || res.Sql == "")
        {
            res.Message = res.Explanation != "" ? res.Explanation : "The data views cannot answer this question.";
            WriteLog(companyId, userName, question, "", 0, (int)sw.ElapsedMilliseconds, inTok, outTok, "refused", res.Message);
            return res;
        }

        var colNames = new HashSet<string>();
        foreach (AskView v in views)
            foreach (string cdef in v.Columns)
                colNames.Add(cdef.Split(' ')[0].ToLowerInvariant());
        string why = ValidateSql(res.Sql, allowed, AllObjectNames(), colNames);
        if (why != "")
        {
            res.Message = "The assistant wrote a query that was not allowed to run (" + why + "). Please rephrase the question.";
            WriteLog(companyId, userName, question, res.Sql, 0, (int)sw.ElapsedMilliseconds, inTok, outTok, "blocked", why);
            return res;
        }

        DataTable dt; bool trunc;
        if (!RunQuery(companyId, res.Sql.TrimEnd(';'), out dt, out trunc, out err))
        {
            res.Message = err;
            WriteLog(companyId, userName, question, res.Sql, 0, (int)sw.ElapsedMilliseconds, inTok, outTok, "error", err);
            return res;
        }
        res.Table = dt; res.Truncated = trunc; res.Ok = true;
        res.Ms = (int)sw.ElapsedMilliseconds;
        WriteLog(companyId, userName, question, res.Sql, dt.Rows.Count, res.Ms, inTok, outTok, "ok", "");
        return res;
    }

    // ------------------------------------------------------------------ optional: plain-language summary of the rows on screen
    // Sends at most 40 rows (each cell cut to 60 characters). Only runs when the user presses the button.
    public bool Summarise(string companyId, string userName, string question, DataTable dt, out string text, out string err)
    {
        text = ""; err = "";
        if (MonthlyLimit() > 0 && CallsThisMonth() >= MonthlyLimit()) { err = "The monthly AI call limit has been reached."; return false; }
        if (dt == null || dt.Rows.Count == 0) { err = "There are no rows to summarise."; return false; }
        var sb = new StringBuilder();
        foreach (DataColumn c in dt.Columns) sb.Append(c.ColumnName.Replace("\t", " ")).Append('\t');
        sb.AppendLine();
        int n = 0;
        foreach (DataRow r in dt.Rows)
        {
            n++;
            if (n > 40) break;
            foreach (DataColumn c in dt.Columns)
            {
                string v = r[c] == DBNull.Value ? "" : Convert.ToString(r[c], CultureInfo.InvariantCulture).Replace("\t", " ").Replace("\r", " ").Replace("\n", " ");
                if (v.Length > 60) v = v.Substring(0, 60);
                sb.Append(v).Append('\t');
            }
            sb.AppendLine();
        }
        string sys = "You summarise a small table for the office bearers of a community welfare organisation. Write 3 to 5 short plain-language bullet points (each line starting with '- '): the main finding, the largest or most urgent items, and anything that looks unusual. Use the same language the question was asked in. Do not repeat the whole table and do not invent numbers that are not in it.";
        string user = "Question: " + question + "\nThe table below shows " + Math.Min(40, dt.Rows.Count) + " of " + dt.Rows.Count + " rows (tab separated):\n" + sb;
        int inTok, outTok;
        bool ok = CallClaude(sys, user, false, 4000, out text, out inTok, out outTok, out err);
        WriteLog(companyId, userName, "[summary] " + question, "", Math.Min(40, dt.Rows.Count), 0, inTok, outTok, ok ? "summary" : "error", err);
        return ok;
    }
}
