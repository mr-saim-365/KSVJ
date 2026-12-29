using System;
using System.Data;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

public partial class Default : System.Web.UI.Page
{
    protected void Page_Load(object sender, EventArgs e)
    {
        // Download link of a newsletter: Default.aspx?dl={id}
        // (one file, or a zip when it has several)
        string dl = Request.QueryString["dl"];

        if (!string.IsNullOrEmpty(dl))
        {
            if (!int.TryParse(dl, out int newsId) ||
                !NewsletterFiles.SendDownload(HttpContext.Current, newsId))
            {
                Response.StatusCode = 404;
                Response.Write("No document attached.");
                Response.End();
            }

            return;
        }

        LoadNewsLetters();
    }

    protected string GetDownloadUrl(object id)
    {
        return ResolveUrl("~/Default.aspx") + "?dl=" + Server.UrlEncode(Convert.ToString(id));
    }

    private const int NewsPageSize = 12;

    // The newsletter list is the same for every visitor: keep it for 60 seconds instead of asking the
    // database on every page view. Admin upload / delete clears it (NewsletterFiles.ClearPublicCache).
    private DataTable LoadNewsTable()
    {
        var cached = HttpRuntime.Cache[NewsletterFiles.PublicCacheKey] as DataTable;

        if (cached == null)
        {
            clsmembers obj = new clsmembers
            {
                CompanyID = "1"
            };

            DataSet ds = new DataSet();

            if (!obj.LoadNewsLetter(ref ds) || ds.Tables.Count == 0)
                return null;

            cached = ds.Tables[0];

            HttpRuntime.Cache.Insert(
                NewsletterFiles.PublicCacheKey,
                cached,
                null,
                DateTime.UtcNow.AddSeconds(60),
                System.Web.Caching.Cache.NoSlidingExpiration);
        }

        // each request works on its own copy (a shared DataTable is not safe to sort / filter concurrently)
        lock (cached)
        {
            return cached.Copy();
        }
    }

    private void LoadNewsLetters()
    {
        DataTable dt = LoadNewsTable();

        if (dt == null || dt.Rows.Count == 0)
        {
            pnlBulletins.Visible = false;
            pnlNewsletters.Visible = false;
            pnlNoNewsletters.Visible = true;
            return;
        }

        // Bullet News
        DataView bulletins = new DataView(dt);
        bulletins.RowFilter = "IsBulletNews = 1";
        bulletins.Sort = "ExecutionDate DESC";

        rptBulletins.DataSource = bulletins;
        rptBulletins.DataBind();

        pnlBulletins.Visible = bulletins.Count > 0;


        // Normal Newsletters: newest first, NewsPageSize per page (?p=2 ...)
        DataView newsletters = new DataView(dt);
        newsletters.RowFilter = "IsBulletNews = 0";
        newsletters.Sort = "UploadDate DESC, Id DESC";

        var paged = new PagedDataSource
        {
            DataSource = newsletters,
            AllowPaging = true,
            PageSize = NewsPageSize
        };

        int page;
        if (!int.TryParse(Request.QueryString["p"], out page))
            page = 1;

        page = Math.Max(1, Math.Min(page, Math.Max(1, paged.PageCount)));
        paged.CurrentPageIndex = page - 1;

        rptNewsletters.DataSource = paged;
        rptNewsletters.DataBind();

        litNewsPager.Text = BuildPager(page, paged.PageCount);

        pnlNewsletters.Visible = newsletters.Count > 0;

        pnlNoNewsletters.Visible =
            bulletins.Count == 0 &&
            newsletters.Count == 0;
    }

    private static string BuildPager(int page, int pageCount)
    {
        if (pageCount <= 1)
            return "";

        string prev = page > 1
            ? "<a class=\"pg-btn\" href=\"?p=" + (page - 1) + "#pnlNewsletters\">&laquo; Previous</a>"
            : "<span class=\"pg-btn pg-off\">&laquo; Previous</span>";

        string next = page < pageCount
            ? "<a class=\"pg-btn\" href=\"?p=" + (page + 1) + "#pnlNewsletters\">Next &raquo;</a>"
            : "<span class=\"pg-btn pg-off\">Next &raquo;</span>";

        return "<nav class=\"newsletter-pager\" aria-label=\"Newsletter pages\">" +
               prev + "<span class=\"pg-info\">Page " + page + " of " + pageCount + "</span>" + next +
               "</nav>";
    }

    protected string GetDocUrl(object docPath)
    {
        if (docPath == null || docPath == DBNull.Value)
            return "";

        string path = docPath.ToString().Trim().Replace("\\", "/").TrimStart('/');

        // Files live under /Admin/Documents/News/{id}/
        return path.Length == 0 ? "" : ResolveUrl("~/Admin/" + path);
    }

    // Download button when the newsletter has at least one file
    // (several files are downloaded together as one zip).
    protected bool HasAnyDoc(object id, object docPath)
    {
        return NewsletterFiles.GetFiles(Server, id, docPath).Count >= 1;
    }

    // One link per file, shown on the newsletter card.
    protected string GetFileLinksHtml(object id, object docPath)
    {
        return NewsletterFiles.LinksHtml(this, id, docPath);
    }


    protected string BuildModalJs(object title, object uploadDate, object description, object id, object docPath)
    {
        string t = (title == null || title == DBNull.Value)
            ? "" : title.ToString().Trim();

        if (t.Length == 0)
            t = "KSVJ Newsletter";

        string d = (uploadDate == null || uploadDate == DBNull.Value)
            ? "" : Convert.ToDateTime(uploadDate).ToString("dd-MMM-yyyy, HH:mm:ss");

        string desc = (description == null || description == DBNull.Value)
            ? "" : description.ToString().Trim();

        var urls =
            NewsletterFiles.GetFiles(Server, id, docPath)
                .Select(p => ResolveUrl("~/Admin/" + p));

        return
            "showNewsletterModal(" +
            "'" + HttpUtility.JavaScriptStringEncode(t) + "'," +
            "'" + HttpUtility.JavaScriptStringEncode(d) + "'," +
            "'" + HttpUtility.JavaScriptStringEncode(desc) + "'," +
            NewsletterFiles.ToJsArray(urls) +
            ");";
    }

    protected string GetNewsletterTitle(object value)
    {
        if (value == null || value == DBNull.Value)
            return "KSVJ Newsletter";

        string title = value.ToString().Trim();

        return string.IsNullOrWhiteSpace(title)
            ? "KSVJ Newsletter"
            : Server.HtmlEncode(title);
    }


    protected string GetNewsletterDescription(object value)
    {
        if (value == null || value == DBNull.Value)
            return "No description available.";

        string description = value.ToString().Trim();

        return string.IsNullOrWhiteSpace(description)
            ? "No description available."
            : Server.HtmlEncode(description);
    }



}
